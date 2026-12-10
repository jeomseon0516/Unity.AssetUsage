using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text.RegularExpressions;
using Jeomseon.Unity.AssetUsage.Editor.Classification;
using Jeomseon.Unity.AssetUsage.Editor.CrossCheck;
using Jeomseon.Unity.AssetUsage.Editor.Index;
using Jeomseon.Unity.AssetUsage.Editor.Scope;
using Jeomseon.Unity.AssetUsage.Editor.Signals;
using UnityEditor;

namespace Jeomseon.Unity.AssetUsage.Editor
{
    /// <summary>
    /// 에셋의 정방향 의존과 역방향 사용처를 찾는 읽기 전용 진입점입니다.
    /// 메인 스레드에서만 호출합니다. 에셋, <c>.meta</c>, 프로젝트 설정을 수정하지 않습니다.
    /// </summary>
    public static class AssetUsageFinder
    {
        private static readonly Regex GuidPattern = new("^[0-9a-fA-F]{32}$", RegexOptions.Compiled);

        /// <summary>
        /// 질의를 실행합니다.
        /// </summary>
        /// <exception cref="ArgumentNullException"><paramref name="query"/>가 <see langword="null"/>입니다.</exception>
        /// <exception cref="AssetUsageQueryException">
        /// 대상·범위·옵션이 잘못됐거나 Editor가 컴파일·import 중입니다. <see cref="AssetUsageQueryException.Code"/>를 확인합니다.
        /// </exception>
        public static AssetUsageResult Find(AssetUsageQuery query)
        {
            if (query == null)
            {
                throw new ArgumentNullException(nameof(query));
            }

            var total = Stopwatch.StartNew();
            if (EditorApplication.isCompiling || EditorApplication.isUpdating)
            {
                throw new AssetUsageQueryException(AssetUsageErrorCode.EditorBusy,
                    "The editor is compiling or importing assets. Retry after it finishes.");
            }

            ValidateOptions(query);
            var (targetPath, targetGuid) = ResolveTarget(query.Target);
            var scopes = AssetScope.Normalize(query.Scopes);

            var index = AssetReferenceIndex.Shared;
            if (query.RebuildIndex)
            {
                index.Clear();
            }

            index.PruneIfRequested();
            var wasEmpty = index.Count == 0;
            var stats = new AssetIndexStats();
            AssetUsageForward forward = null;
            AssetUsageReverse reverse = null;
            AssetUsageCrossCheckResult crossCheck = null;

            try
            {
                if (query.Direction != AssetUsageDirection.Reverse)
                {
                    forward = BuildForward(index, targetGuid, targetPath, query, ref stats);
                }

                if (query.Direction != AssetUsageDirection.Forward || query.CrossCheck != AssetUsageCrossCheckMode.None)
                {
                    var scoped = index.CollectScope(scopes, ref stats);
                    var allReferrers = CollectReferrers(index, scoped, targetGuid, query.ReverseDepth, ref stats);

                    if (query.Direction != AssetUsageDirection.Forward)
                    {
                        reverse = BuildReverse(scopes, query, allReferrers);
                    }

                    if (query.CrossCheck == AssetUsageCrossCheckMode.TextGuid)
                    {
                        crossCheck = RunCrossCheck(targetGuid, targetPath, scoped, allReferrers);
                    }
                }
            }
            catch (Exception exception) when (exception is not AssetUsageQueryException)
            {
                throw new AssetUsageQueryException(AssetUsageErrorCode.IndexBuildFailed,
                    $"Failed to build the asset reference index: {exception.Message}", exception);
            }

            var targetType = AssetDatabase.GetMainAssetTypeAtPath(targetPath);
            var signals = new AssetUsageSignals(
                IsInResourcesFolder(targetPath),
                IsInBuildScenes(targetGuid),
                IsAddressablesInstalled(),
                targetType == typeof(MonoScript));

            var state = stats.Computed == 0
                ? AssetUsageIndexInfo.StateWarm
                : wasEmpty ? AssetUsageIndexInfo.StateColdBuilt : AssetUsageIndexInfo.StateRefreshed;
            var indexInfo = new AssetUsageIndexInfo(state, index.BuiltAtUtc, index.Count, stats.ElapsedMilliseconds,
                total.ElapsedMilliseconds, stats.DirtyRefreshed);

            return new AssetUsageResult(
                CreateEntry(targetPath, targetGuid, 0),
                targetPath.StartsWith("Packages/", StringComparison.Ordinal),
                forward,
                reverse,
                signals,
                UnknownSourceDetector.Detect(signals, scopes),
                crossCheck,
                indexInfo);
        }

        /// <summary>
        /// 메모리 색인을 버립니다. 다음 질의에서 다시 만듭니다. 디스크와 AssetDatabase는 변경하지 않습니다.
        /// </summary>
        public static void InvalidateIndex()
        {
            AssetReferenceIndex.Shared.Clear();
        }

        private static void ValidateOptions(AssetUsageQuery query)
        {
            if (!Enum.IsDefined(typeof(AssetUsageDirection), query.Direction))
            {
                throw InvalidParameter($"Unknown direction '{query.Direction}'.");
            }

            if (!Enum.IsDefined(typeof(AssetUsageCrossCheckMode), query.CrossCheck))
            {
                throw InvalidParameter($"Unknown cross check mode '{query.CrossCheck}'.");
            }

            if (query.ReverseDepth < AssetUsageQuery.MinReverseDepth || query.ReverseDepth > AssetUsageQuery.MaxReverseDepth)
            {
                throw InvalidParameter(
                    $"reverseDepth must be between {AssetUsageQuery.MinReverseDepth} and {AssetUsageQuery.MaxReverseDepth}.");
            }

            if (query.Limit < AssetUsageQuery.MinLimit || query.Limit > AssetUsageQuery.MaxLimit)
            {
                throw InvalidParameter($"limit must be between {AssetUsageQuery.MinLimit} and {AssetUsageQuery.MaxLimit}.");
            }
        }

        private static (string Path, string Guid) ResolveTarget(string target)
        {
            if (string.IsNullOrWhiteSpace(target))
            {
                throw new AssetUsageQueryException(AssetUsageErrorCode.TargetRequired, "target is required.");
            }

            var value = target.Trim();
            string path;
            if (GuidPattern.IsMatch(value))
            {
                path = AssetDatabase.GUIDToAssetPath(value.ToLowerInvariant());
            }
            else
            {
                path = value.Replace('\\', '/');
                if (path.StartsWith("/", StringComparison.Ordinal) || path.Contains(':') || path.Contains("/../") ||
                    path.StartsWith("../", StringComparison.Ordinal) || path.EndsWith("/..", StringComparison.Ordinal))
                {
                    throw TargetNotFound(target);
                }
            }

            if (string.IsNullOrEmpty(path))
            {
                throw TargetNotFound(target);
            }

            if (AssetDatabase.IsValidFolder(path))
            {
                throw new AssetUsageQueryException(AssetUsageErrorCode.TargetIsFolder,
                    $"'{path}' is a folder. Folder targets are not supported.");
            }

            var guid = AssetDatabase.AssetPathToGUID(path, AssetPathToGUIDOptions.OnlyExistingAssets);
            if (string.IsNullOrEmpty(guid))
            {
                throw TargetNotFound(target);
            }

            // 대소문자만 다른 경로도 조회될 수 있으므로, 이후 Ordinal 비교가 맞도록 정식 경로로 바꿉니다.
            var canonicalPath = AssetDatabase.GUIDToAssetPath(guid);
            return (string.IsNullOrEmpty(canonicalPath) ? path : canonicalPath, guid);
        }

        private static AssetUsageForward BuildForward(
            AssetReferenceIndex index,
            string targetGuid,
            string targetPath,
            AssetUsageQuery query,
            ref AssetIndexStats stats)
        {
            var directEntries = new List<AssetUsageEntry>();
            foreach (var guid in index.GetForward(targetGuid, targetPath, ref stats))
            {
                var path = GetExistingPath(guid);
                if (path != null)
                {
                    directEntries.Add(CreateEntry(path, guid, 0));
                }
            }

            directEntries.Sort((left, right) => string.CompareOrdinal(left.Path, right.Path));
            var truncated = Truncate(directEntries, query.Limit);

            List<AssetUsageEntry> recursiveEntries = null;
            if (query.Recursive)
            {
                var recursivePaths = AssetDatabase.GetDependencies(targetPath, true);
                Array.Sort(recursivePaths, StringComparer.Ordinal);
                recursiveEntries = new List<AssetUsageEntry>();
                foreach (var path in recursivePaths)
                {
                    if (path == targetPath)
                    {
                        continue;
                    }

                    var guid = AssetDatabase.AssetPathToGUID(path);
                    if (!string.IsNullOrEmpty(guid))
                    {
                        recursiveEntries.Add(CreateEntry(path, guid, 0));
                    }
                }

                truncated |= Truncate(recursiveEntries, query.Limit);
            }

            return new AssetUsageForward(directEntries, recursiveEntries, truncated);
        }

        /// <summary>
        /// 범위 안 정방향 항목으로 역방향 그래프를 만들고 대상에서 너비 우선으로 거리를 계산합니다.
        /// 방문 집합으로 순환을 차단합니다. 반환 목록은 잘리지 않은 전체이며 거리·경로 순으로 정렬됩니다.
        /// </summary>
        private static List<(string Path, string Guid, int Distance)> CollectReferrers(
            AssetReferenceIndex index,
            List<(string Path, string Guid)> scoped,
            string targetGuid,
            int depth,
            ref AssetIndexStats stats)
        {
            var referrersByDependency = new Dictionary<string, List<int>>(StringComparer.Ordinal);
            for (var i = 0; i < scoped.Count; i++)
            {
                var (path, guid) = scoped[i];
                foreach (var dependency in index.GetForward(guid, path, ref stats))
                {
                    if (!referrersByDependency.TryGetValue(dependency, out var referrers))
                    {
                        referrers = new List<int>();
                        referrersByDependency.Add(dependency, referrers);
                    }

                    referrers.Add(i);
                }
            }

            var visited = new HashSet<string>(StringComparer.Ordinal) { targetGuid };
            var result = new List<(string Path, string Guid, int Distance)>();
            var frontier = new List<string> { targetGuid };
            for (var distance = 1; distance <= depth && frontier.Count > 0; distance++)
            {
                var next = new List<string>();
                foreach (var current in frontier)
                {
                    if (!referrersByDependency.TryGetValue(current, out var referrers))
                    {
                        continue;
                    }

                    foreach (var referrerIndex in referrers)
                    {
                        var (path, guid) = scoped[referrerIndex];
                        if (visited.Add(guid))
                        {
                            result.Add((path, guid, distance));
                            next.Add(guid);
                        }
                    }
                }

                frontier = next;
            }

            result.Sort((left, right) => left.Distance != right.Distance
                ? left.Distance.CompareTo(right.Distance)
                : string.CompareOrdinal(left.Path, right.Path));
            return result;
        }

        private static AssetUsageReverse BuildReverse(
            List<string> scopes,
            AssetUsageQuery query,
            List<(string Path, string Guid, int Distance)> referrers)
        {
            var count = Math.Min(referrers.Count, query.Limit);
            var entries = new List<AssetUsageEntry>(count);
            for (var i = 0; i < count; i++)
            {
                var (path, guid, distance) = referrers[i];
                entries.Add(CreateEntry(path, guid, distance));
            }

            return new AssetUsageReverse(scopes, query.ReverseDepth, entries, referrers.Count > query.Limit);
        }

        private static AssetUsageCrossCheckResult RunCrossCheck(
            string targetGuid,
            string targetPath,
            List<(string Path, string Guid)> scoped,
            List<(string Path, string Guid, int Distance)> referrers)
        {
            var directReferrers = new HashSet<string>(StringComparer.Ordinal);
            foreach (var (path, _, distance) in referrers)
            {
                if (distance == 1)
                {
                    directReferrers.Add(path);
                }
            }

            var scopePaths = new List<string>(scoped.Count);
            foreach (var (path, _) in scoped)
            {
                scopePaths.Add(path);
            }

            return TextGuidCrossChecker.Run(targetGuid, targetPath, scopePaths, directReferrers);
        }

        private static AssetUsageEntry CreateEntry(string path, string guid, int distance)
        {
            var mainType = AssetDatabase.GetMainAssetTypeAtPath(path);
            return new AssetUsageEntry(path, guid, mainType?.FullName, AssetKindClassifier.Classify(path, guid, mainType), distance);
        }

        private static string GetExistingPath(string guid)
        {
            var path = AssetDatabase.GUIDToAssetPath(guid);
            if (string.IsNullOrEmpty(path))
            {
                return null;
            }

            // 삭제된 에셋은 색인에 남아 있을 수 있으므로 실제 존재 여부를 다시 확인합니다.
            return AssetDatabase.AssetPathToGUID(path, AssetPathToGUIDOptions.OnlyExistingAssets) == guid ? path : null;
        }

        private static bool Truncate(List<AssetUsageEntry> entries, int limit)
        {
            if (entries.Count <= limit)
            {
                return false;
            }

            entries.RemoveRange(limit, entries.Count - limit);
            return true;
        }

        private static bool IsInResourcesFolder(string path)
        {
            var segments = path.Split('/');
            for (var i = 0; i < segments.Length - 1; i++)
            {
                if (segments[i] == "Resources")
                {
                    return true;
                }
            }

            return false;
        }

        private static bool IsInBuildScenes(string guid)
        {
            foreach (var scene in EditorBuildSettings.scenes)
            {
                if (scene.guid.ToString() == guid)
                {
                    return true;
                }
            }

            return false;
        }

        private static bool IsAddressablesInstalled()
        {
#if JEOMSEON_ASSET_USAGE_ADDRESSABLES
            return true;
#else
            return false;
#endif
        }

        private static AssetUsageQueryException InvalidParameter(string message)
        {
            return new AssetUsageQueryException(AssetUsageErrorCode.InvalidParameter, message);
        }

        private static AssetUsageQueryException TargetNotFound(string target)
        {
            return new AssetUsageQueryException(AssetUsageErrorCode.TargetNotFound, $"No asset found for '{target}'.");
        }
    }
}
