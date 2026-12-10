using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using Jeomseon.Unity.AssetUsage.Editor.Scope;
using UnityEditor;

namespace Jeomseon.Unity.AssetUsage.Editor.Index
{
    /// <summary>
    /// 에셋별 직접 의존(GUID 기준)을 메모리에 보관하고, 변경된 항목만 다시 계산합니다.
    /// 도메인 리로드 시 비워지며 디스크에 기록하지 않습니다.
    /// </summary>
    internal sealed class AssetReferenceIndex
    {
        private static readonly HashSet<string> NoDependencyExtensions = new(StringComparer.OrdinalIgnoreCase)
        {
            ".cs", ".asmdef", ".asmref", ".dll"
        };

        private static readonly string[] EmptyGuids = Array.Empty<string>();

        internal static AssetReferenceIndex Shared { get; } = new();

        private readonly Dictionary<string, string[]> _forwardByGuid = new(StringComparer.Ordinal);
        private readonly HashSet<string> _dirtyGuids = new(StringComparer.Ordinal);
        private List<string> _assetPaths;

        internal int Count => _forwardByGuid.Count;

        internal DateTime BuiltAtUtc { get; private set; }

        internal void Clear()
        {
            _forwardByGuid.Clear();
            _dirtyGuids.Clear();
            _assetPaths = null;
        }

        /// <summary>
        /// import·삭제·이동된 경로를 받아 해당 항목을 다음 질의에서 다시 계산하도록 표시합니다.
        /// 이 메서드는 표시만 하며 어떤 에셋도 쓰지 않습니다.
        /// </summary>
        internal void MarkChanged(string[] importedAssets, string[] deletedAssets, string[] movedAssets)
        {
            var importedCount = importedAssets?.Length ?? 0;
            var deletedCount = deletedAssets?.Length ?? 0;
            var movedCount = movedAssets?.Length ?? 0;
            if (importedCount + deletedCount + movedCount == 0)
            {
                return;
            }

            _assetPaths = null;
            if (deletedCount > 0)
            {
                PruneMissingEntries();
            }

            MarkDirty(importedAssets);
            MarkDirty(movedAssets);
        }

        internal string[] GetForward(string guid, string path, ref AssetIndexStats stats)
        {
            var isDirty = _dirtyGuids.Contains(guid);
            if (!isDirty && _forwardByGuid.TryGetValue(guid, out var cached))
            {
                return cached;
            }

            var stopwatch = Stopwatch.StartNew();
            if (_forwardByGuid.Count == 0)
            {
                BuiltAtUtc = DateTime.UtcNow;
            }

            var dependencies = ComputeForward(guid, path);
            if (isDirty)
            {
                _dirtyGuids.Remove(guid);
                if (_forwardByGuid.ContainsKey(guid))
                {
                    stats.DirtyRefreshed++;
                }
            }

            _forwardByGuid[guid] = dependencies;
            stats.Computed++;
            stats.ElapsedMilliseconds += stopwatch.ElapsedMilliseconds;
            return dependencies;
        }

        /// <summary>
        /// 범위 안 모든 에셋(폴더 제외)의 정방향 항목을 보장하고 (경로, GUID) 목록을 반환합니다.
        /// </summary>
        internal List<(string Path, string Guid)> CollectScope(IReadOnlyList<string> scopes, ref AssetIndexStats stats)
        {
            var result = new List<(string Path, string Guid)>();
            foreach (var path in GetAssetPaths(ref stats))
            {
                if (!AssetScope.Contains(scopes, path))
                {
                    continue;
                }

                var guid = AssetDatabase.AssetPathToGUID(path, AssetPathToGUIDOptions.OnlyExistingAssets);
                if (string.IsNullOrEmpty(guid))
                {
                    continue;
                }

                GetForward(guid, path, ref stats);
                result.Add((path, guid));
            }

            return result;
        }

        private List<string> GetAssetPaths(ref AssetIndexStats stats)
        {
            if (_assetPaths != null)
            {
                return _assetPaths;
            }

            var stopwatch = Stopwatch.StartNew();
            var paths = new List<string>();
            foreach (var path in AssetDatabase.GetAllAssetPaths())
            {
                if (!AssetDatabase.IsValidFolder(path))
                {
                    paths.Add(path);
                }
            }

            paths.Sort(StringComparer.Ordinal);
            _assetPaths = paths;
            stats.ElapsedMilliseconds += stopwatch.ElapsedMilliseconds;
            return paths;
        }

        private void MarkDirty(string[] paths)
        {
            if (paths == null)
            {
                return;
            }

            foreach (var path in paths)
            {
                var guid = AssetDatabase.AssetPathToGUID(path);
                if (!string.IsNullOrEmpty(guid) && _forwardByGuid.ContainsKey(guid))
                {
                    _dirtyGuids.Add(guid);
                }
            }
        }

        private void PruneMissingEntries()
        {
            var missingGuids = new List<string>();
            foreach (var guid in _forwardByGuid.Keys)
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                if (string.IsNullOrEmpty(path) ||
                    AssetDatabase.AssetPathToGUID(path, AssetPathToGUIDOptions.OnlyExistingAssets) != guid)
                {
                    missingGuids.Add(guid);
                }
            }

            foreach (var guid in missingGuids)
            {
                _forwardByGuid.Remove(guid);
                _dirtyGuids.Remove(guid);
            }
        }

        private static string[] ComputeForward(string guid, string path)
        {
            if (NoDependencyExtensions.Contains(Path.GetExtension(path)))
            {
                return EmptyGuids;
            }

            var dependencyPaths = AssetDatabase.GetDependencies(path, false);
            var guids = new List<string>(dependencyPaths.Length);
            foreach (var dependencyPath in dependencyPaths)
            {
                var dependencyGuid = AssetDatabase.AssetPathToGUID(dependencyPath);
                if (!string.IsNullOrEmpty(dependencyGuid) && dependencyGuid != guid && !guids.Contains(dependencyGuid))
                {
                    guids.Add(dependencyGuid);
                }
            }

            return guids.Count == 0 ? EmptyGuids : guids.ToArray();
        }
    }
}
