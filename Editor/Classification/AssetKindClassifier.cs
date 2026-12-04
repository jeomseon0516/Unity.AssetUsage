using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Jeomseon.Unity.AssetUsage.Editor.Classification
{
    /// <summary>
    /// 결과 항목의 <see cref="AssetUsageEntry.Kind"/>를 정합니다.
    /// </summary>
    internal static class AssetKindClassifier
    {
        internal const string Scene = "scene";
        internal const string Prefab = "prefab";
        internal const string PrefabVariant = "prefab-variant";
        internal const string ScriptableObject = "scriptable-object";
        internal const string Material = "material";
        internal const string AnimatorController = "animator-controller";
        internal const string AnimationClip = "animation-clip";
        internal const string Script = "script";
        internal const string ProjectSettings = "project-settings";
        internal const string Other = "other";

        internal static string Classify(string path, Type mainType)
        {
            if (path.StartsWith("ProjectSettings/", StringComparison.Ordinal))
            {
                return ProjectSettings;
            }

            switch (Path.GetExtension(path).ToLowerInvariant())
            {
                case ".unity":
                    return Scene;
                case ".prefab":
                    return IsPrefabVariant(path) ? PrefabVariant : Prefab;
                case ".mat":
                    return Material;
                case ".controller":
                case ".overridecontroller":
                    return AnimatorController;
                case ".anim":
                    return AnimationClip;
                case ".cs":
                    return Script;
            }

            if (mainType != null && typeof(UnityEngine.ScriptableObject).IsAssignableFrom(mainType))
            {
                return ScriptableObject;
            }

            return Other;
        }

        private static bool IsPrefabVariant(string path)
        {
            var asset = AssetDatabase.LoadMainAssetAtPath(path);
            return asset != null && PrefabUtility.GetPrefabAssetType(asset) == PrefabAssetType.Variant;
        }
    }
}
