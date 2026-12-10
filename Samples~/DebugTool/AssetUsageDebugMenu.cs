using System.Text;
using Jeomseon.Unity.AssetUsage.Editor;
using UnityEditor;
using UnityEngine;

namespace Jeomseon.Samples.AssetUsage
{
    /// <summary>
    /// Project 창에서 선택한 에셋의 정방향 의존과 역방향 사용처를 Console에 출력합니다.
    /// </summary>
    internal static class AssetUsageDebugMenu
    {
        private const string MenuPath = "Jeomseon/Tool/Asset Usage/Log Selected Asset Usage";

        [MenuItem(MenuPath)]
        private static void LogSelectedAssetUsage()
        {
            var path = AssetDatabase.GetAssetPath(Selection.activeObject);
            try
            {
                var result = AssetUsageFinder.Find(new AssetUsageQuery(path)
                {
                    Direction = AssetUsageDirection.Both,
                    Recursive = true,
                    ReverseDepth = 2,
                    CrossCheck = AssetUsageCrossCheckMode.TextGuid
                });
                Debug.Log(Format(result), Selection.activeObject);
            }
            catch (AssetUsageQueryException exception)
            {
                Debug.LogWarning($"[Asset Usage] {exception.Code}: {exception.Message}");
            }
        }

        [MenuItem(MenuPath, true)]
        private static bool CanLogSelectedAssetUsage()
        {
            var path = AssetDatabase.GetAssetPath(Selection.activeObject);
            return !string.IsNullOrEmpty(path) && !AssetDatabase.IsValidFolder(path);
        }

        private static string Format(AssetUsageResult result)
        {
            var builder = new StringBuilder();
            builder.AppendLine($"[Asset Usage] {result.Target.Path} ({result.Target.Kind}, {result.Target.Guid})");

            builder.AppendLine($"Forward direct ({result.Forward.Direct.Count}{Truncated(result.Forward.Truncated)}):");
            foreach (var entry in result.Forward.Direct)
            {
                builder.AppendLine($"  - {entry.Path} [{entry.Kind}]");
            }

            builder.AppendLine($"Forward recursive ({result.Forward.Recursive.Count}):");
            foreach (var entry in result.Forward.Recursive)
            {
                builder.AppendLine($"  - {entry.Path} [{entry.Kind}]");
            }

            builder.AppendLine($"Referenced by in [{string.Join(", ", result.Reverse.Scopes)}] ({result.Reverse.ReferencedBy.Count}{Truncated(result.Reverse.Truncated)}):");
            foreach (var entry in result.Reverse.ReferencedBy)
            {
                builder.AppendLine($"  - {entry.Path} [{entry.Kind}] distance {entry.Distance}");
            }

            builder.AppendLine($"Cross check: text only {result.CrossCheck.TextOnly.Count}, index only {result.CrossCheck.IndexOnly.Count}, binary skipped {result.CrossCheck.BinarySkipped}");
            foreach (var path in result.CrossCheck.TextOnly)
            {
                builder.AppendLine($"  ? text only: {path}");
            }

            builder.AppendLine("Not tracked (an empty list does not mean unused):");
            foreach (var source in result.UnknownSources)
            {
                builder.AppendLine($"  - {source.Code}: {source.Reason}");
            }

            builder.Append($"Index: {result.Index.State}, assets {result.Index.AssetCount}, build {result.Index.BuildMs} ms, query {result.Index.QueryMs} ms");
            return builder.ToString();
        }

        private static string Truncated(bool truncated)
        {
            return truncated ? ", truncated" : string.Empty;
        }
    }
}
