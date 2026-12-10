using System;
using System.Collections.Generic;
using UnityEditor;

namespace Jeomseon.Unity.AssetUsage.Editor.Scope
{
    /// <summary>
    /// 역방향 색인 범위를 검증·정규화하고 경로 포함 여부를 판정합니다.
    /// </summary>
    internal static class AssetScope
    {
        internal const string AssetsRoot = "Assets";
        internal const string PackagesRoot = "Packages";
        internal const string ProjectSettingsRoot = "ProjectSettings";

        internal static List<string> Normalize(IReadOnlyList<string> scopes)
        {
            var normalized = new List<string>();
            if (scopes == null || scopes.Count == 0)
            {
                normalized.Add(AssetsRoot);
                return normalized;
            }

            foreach (var scope in scopes)
            {
                var value = NormalizeOne(scope);
                if (!normalized.Contains(value))
                {
                    normalized.Add(value);
                }
            }

            // 다른 범위에 포함되는 범위는 중복이므로 제거합니다.
            normalized.RemoveAll(candidate => normalized.Exists(other => other != candidate && IsUnder(candidate, other)));
            normalized.Sort(StringComparer.Ordinal);
            return normalized;
        }

        internal static bool Contains(IReadOnlyList<string> scopes, string assetPath)
        {
            foreach (var scope in scopes)
            {
                if (IsUnder(assetPath, scope))
                {
                    return true;
                }
            }

            return false;
        }

        internal static bool CoversWholeProject(IReadOnlyList<string> scopes)
        {
            var hasAssets = false;
            var hasProjectSettings = false;
            foreach (var scope in scopes)
            {
                hasAssets |= scope == AssetsRoot;
                hasProjectSettings |= scope == ProjectSettingsRoot;
            }

            return hasAssets && hasProjectSettings;
        }

        private static string NormalizeOne(string scope)
        {
            if (string.IsNullOrWhiteSpace(scope))
            {
                throw Invalid(scope, "Scope must not be empty.");
            }

            var value = scope.Trim().Replace('\\', '/').TrimEnd('/');
            if (value.Length == 0 || value.StartsWith("/", StringComparison.Ordinal) || value.Contains(':'))
            {
                throw Invalid(scope, "Absolute paths are not allowed.");
            }

            var segments = value.Split('/');
            foreach (var segment in segments)
            {
                if (segment.Length == 0 || segment == "." || segment == "..")
                {
                    throw Invalid(scope, "Relative segments ('.', '..') and empty segments are not allowed.");
                }
            }

            switch (segments[0])
            {
                case AssetsRoot:
                    if (segments.Length > 1 && !AssetDatabase.IsValidFolder(value))
                    {
                        throw NotFound(value);
                    }

                    return value;
                case PackagesRoot:
                    if (segments.Length < 2)
                    {
                        throw Invalid(scope, "Use 'Packages/<packageName>' instead of the whole 'Packages' root.");
                    }

                    if (!AssetDatabase.IsValidFolder(value))
                    {
                        throw NotFound(value);
                    }

                    return value;
                case ProjectSettingsRoot:
                    if (segments.Length > 1)
                    {
                        throw Invalid(scope, "Use 'ProjectSettings' without a sub path.");
                    }

                    return value;
                default:
                    throw Invalid(scope, "Allowed roots are 'Assets', 'Packages/<packageName>' and 'ProjectSettings'.");
            }
        }

        private static bool IsUnder(string path, string scope)
        {
            return path.Length == scope.Length
                ? string.Equals(path, scope, StringComparison.Ordinal)
                : path.Length > scope.Length && path[scope.Length] == '/' && path.StartsWith(scope, StringComparison.Ordinal);
        }

        private static AssetUsageQueryException Invalid(string scope, string reason)
        {
            return new AssetUsageQueryException(AssetUsageErrorCode.InvalidScope, $"Invalid scope '{scope}'. {reason}");
        }

        private static AssetUsageQueryException NotFound(string scope)
        {
            return new AssetUsageQueryException(AssetUsageErrorCode.ScopeNotFound, $"Scope '{scope}' does not exist.");
        }
    }
}
