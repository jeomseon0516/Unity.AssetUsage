using System.Collections.Generic;
using Jeomseon.Unity.AssetUsage.Editor.Scope;

namespace Jeomseon.Unity.AssetUsage.Editor.Signals
{
    /// <summary>
    /// 결과에 붙일 unknown 사유를 정합니다. "역참조 0건"이 "미사용"으로 읽히지 않도록 항상 하나 이상을 반환합니다.
    /// </summary>
    internal static class UnknownSourceDetector
    {
        internal static List<AssetUsageUnknownSource> Detect(AssetUsageSignals signals, IReadOnlyList<string> scopes)
        {
            var sources = new List<AssetUsageUnknownSource>
            {
                new(AssetUsageUnknownSource.CodeDynamicLoad, signals.InResourcesFolder
                    ? "The target is inside a Resources folder and may be loaded by Resources.Load with a string path. Code string-path loads are not tracked."
                    : "Resources/AssetDatabase string-path loads in code are not tracked.")
            };

            if (signals.AddressablesInstalled)
            {
                sources.Add(new(AssetUsageUnknownSource.AddressablesKeys,
                    "Addressables is installed; string keys and labels loaded from code cannot be resolved statically."));
            }

            if (signals.IsMonoScript)
            {
                sources.Add(new(AssetUsageUnknownSource.SerializeReferenceTypeUsage,
                    "[SerializeReference] instances store the type name, not the script GUID, so they are not listed as references."));
                sources.Add(new(AssetUsageUnknownSource.AddComponentByCode,
                    "Components added by code (AddComponent<T>, generated objects) are not tracked."));
            }

            if (!AssetScope.CoversWholeProject(scopes))
            {
                sources.Add(new(AssetUsageUnknownSource.ScopeExcluded,
                    $"Only [{string.Join(", ", scopes)}] was scanned. References from other folders, packages or ProjectSettings (render pipeline asset, build scenes) are excluded unless added to scopes."));
            }

            sources.Add(new(AssetUsageUnknownSource.AssetBundleOrExternalData,
                "AssetBundle mappings and path strings inside external data (JSON, CSV, etc.) are not tracked."));
            return sources;
        }
    }
}
