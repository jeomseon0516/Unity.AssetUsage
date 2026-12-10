using UnityEditor;

namespace Jeomseon.Unity.AssetUsage.Editor.Index
{
    /// <summary>
    /// import 결과를 받아 메모리 색인의 변경 항목을 표시합니다. 에셋을 수정하지 않습니다.
    /// </summary>
    internal sealed class AssetReferenceIndexInvalidator : AssetPostprocessor
    {
        private static void OnPostprocessAllAssets(
            string[] importedAssets,
            string[] deletedAssets,
            string[] movedAssets,
            string[] movedFromAssetPaths,
            bool didDomainReload)
        {
            AssetReferenceIndex.Shared.MarkChanged(importedAssets, deletedAssets, movedAssets);
        }
    }
}
