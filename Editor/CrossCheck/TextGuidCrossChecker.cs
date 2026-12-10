using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;

namespace Jeomseon.Unity.AssetUsage.Editor.CrossCheck
{
    /// <summary>
    /// 범위 안 텍스트 직렬화 파일과 <c>.meta</c>에서 대상 GUID 문자열을 찾아 색인 직접 참조와 비교합니다.
    /// 파일을 읽기만 합니다.
    /// </summary>
    internal static class TextGuidCrossChecker
    {
        internal const string ModeName = "text-guid";

        private static readonly HashSet<string> YamlExtensions = new(StringComparer.OrdinalIgnoreCase)
        {
            ".unity", ".prefab", ".asset", ".mat", ".controller", ".overrideController", ".anim",
            ".physicMaterial", ".physicsMaterial2D", ".mask", ".playable", ".spriteatlas", ".spriteatlasv2",
            ".lighting", ".preset", ".signal", ".terrainlayer", ".guiskin", ".fontsettings", ".mixer",
            ".flare", ".renderTexture", ".cubemap", ".giparams", ".brush", ".vfx", ".vfxoperator", ".vfxblock"
        };

        private static readonly HashSet<string> PlainTextExtensions = new(StringComparer.OrdinalIgnoreCase)
        {
            ".uxml", ".uss", ".tss", ".shadergraph", ".shadersubgraph", ".inputactions", ".asmdef", ".asmref"
        };

        private static readonly byte[] YamlHeader = Encoding.ASCII.GetBytes("%YAML");

        internal static AssetUsageCrossCheckResult Run(
            string targetGuid,
            string targetPath,
            IEnumerable<string> scopeAssetPaths,
            ICollection<string> directReferrerPaths)
        {
            var matched = new HashSet<string>(StringComparer.Ordinal);
            var binarySkipped = 0;
            var filesScanned = 0;

            foreach (var assetPath in scopeAssetPaths)
            {
                if (assetPath == targetPath)
                {
                    continue;
                }

                var physicalPath = FileUtil.GetPhysicalPath(assetPath);
                var extension = Path.GetExtension(assetPath);
                var isYaml = YamlExtensions.Contains(extension);
                if (isYaml || PlainTextExtensions.Contains(extension))
                {
                    if (isYaml && !HasYamlHeader(physicalPath))
                    {
                        binarySkipped++;
                    }
                    else if (ContainsGuid(physicalPath, targetGuid, ref filesScanned))
                    {
                        matched.Add(assetPath);
                    }
                }

                if (!matched.Contains(assetPath) && ContainsGuid(physicalPath + ".meta", targetGuid, ref filesScanned))
                {
                    matched.Add(assetPath);
                }
            }

            var textOnly = new List<string>();
            foreach (var path in matched)
            {
                if (!directReferrerPaths.Contains(path))
                {
                    textOnly.Add(path);
                }
            }

            var indexOnly = new List<string>();
            foreach (var path in directReferrerPaths)
            {
                if (!matched.Contains(path))
                {
                    indexOnly.Add(path);
                }
            }

            textOnly.Sort(StringComparer.Ordinal);
            indexOnly.Sort(StringComparer.Ordinal);
            return new AssetUsageCrossCheckResult(ModeName, textOnly, indexOnly, binarySkipped, filesScanned);
        }

        private static bool HasYamlHeader(string physicalPath)
        {
            if (!File.Exists(physicalPath))
            {
                return false;
            }

            using var stream = new FileStream(physicalPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            var buffer = new byte[YamlHeader.Length];
            var read = stream.Read(buffer, 0, buffer.Length);
            if (read != buffer.Length)
            {
                return false;
            }

            for (var i = 0; i < buffer.Length; i++)
            {
                if (buffer[i] != YamlHeader[i])
                {
                    return false;
                }
            }

            return true;
        }

        private static bool ContainsGuid(string physicalPath, string guid, ref int filesScanned)
        {
            if (!File.Exists(physicalPath))
            {
                return false;
            }

            filesScanned++;
            foreach (var line in File.ReadLines(physicalPath))
            {
                if (line.Contains(guid, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
