using System;
using System.Collections.Generic;
using System.Globalization;
using MCPForUnity.Editor.Helpers;
using MCPForUnity.Editor.Tools;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace Jeomseon.Unity.AssetUsage.Editor.Mcp
{
    /// <summary>
    /// MCP for Unity custom tool <c>find_asset_references</c>입니다. JSON 파라미터를
    /// <see cref="AssetUsageQuery"/>로 바꾸고 <see cref="AssetUsageResult"/>를 JSON으로 바꾸는 일만 합니다.
    /// </summary>
    [McpForUnityTool(ToolName,
        Description = "Read-only. Lists assets a target asset depends on (forward) and assets in the given scopes that reference it (reverse). " +
                      "Static serialized references at asset-file granularity only; dynamic loads (Resources, Addressables keys, code) are reported in unknownSources. " +
                      "An empty reverse list does not mean the asset is unused.",
        Group = "core")]
    public static class FindAssetReferencesTool
    {
        /// <summary>등록되는 도구 이름입니다.</summary>
        public const string ToolName = "find_asset_references";

        /// <summary>
        /// MCP 파라미터 스키마입니다. 프로퍼티 이름이 그대로 JSON 파라미터 이름으로 노출되므로
        /// 이 클래스에 한해 camelCase 프로퍼티 이름을 사용합니다.
        /// </summary>
        public sealed class Parameters
        {
            [ToolParameter("Asset path (Assets/..., Packages/<name>/...) or 32-character hex GUID.")]
            public string target { get; set; }

            [ToolParameter("forward | reverse | both.", Required = false, DefaultValue = "both")]
            public string direction { get; set; }

            [ToolParameter("Reverse index roots: 'Assets', 'Assets/<sub>', 'Packages/<packageName>', 'ProjectSettings'.", Required = false, DefaultValue = "[\"Assets\"]")]
            public string[] scopes { get; set; }

            [ToolParameter("Also return recursive forward dependencies.", Required = false, DefaultValue = "false")]
            public bool recursive { get; set; }

            [ToolParameter("Reverse transitive depth (1-5).", Required = false, DefaultValue = "1")]
            public int reverseDepth { get; set; }

            [ToolParameter("Maximum items per list (1-5000).", Required = false, DefaultValue = "500")]
            public int limit { get; set; }

            [ToolParameter("none | text-guid. Compares direct referrers with a text GUID scan of scoped files and .meta files.", Required = false, DefaultValue = "none")]
            public string crossCheck { get; set; }

            [ToolParameter("Discard the in-memory index before the query. Does not reimport assets.", Required = false, DefaultValue = "false")]
            public bool rebuildIndex { get; set; }
        }

        public static object HandleCommand(JObject @params)
        {
            @params ??= new JObject();

            AssetUsageQuery query;
            try
            {
                query = ParseQuery(@params);
            }
            catch (AssetUsageQueryException exception)
            {
                return Error(exception);
            }

            try
            {
                var result = AssetUsageFinder.Find(query);
                return new SuccessResponse($"Found {Describe(result)} for '{result.Target.Path}'.", ToJson(result));
            }
            catch (AssetUsageQueryException exception)
            {
                return Error(exception);
            }
        }

        private static AssetUsageQuery ParseQuery(JObject @params)
        {
            var query = new AssetUsageQuery(GetString(@params, "target"));

            var direction = GetString(@params, "direction");
            if (!string.IsNullOrEmpty(direction))
            {
                query.Direction = direction.ToLowerInvariant() switch
                {
                    "forward" => AssetUsageDirection.Forward,
                    "reverse" => AssetUsageDirection.Reverse,
                    "both" => AssetUsageDirection.Both,
                    _ => throw InvalidParameter($"direction must be forward, reverse or both (got '{direction}').")
                };
            }

            var scopesToken = GetToken(@params, "scopes");
            if (scopesToken != null && scopesToken.Type != JTokenType.Null)
            {
                query.Scopes = ParseScopes(scopesToken);
            }

            query.Recursive = GetBool(@params, "recursive", false);
            query.ReverseDepth = GetInt(@params, "reverseDepth", query.ReverseDepth);
            query.Limit = GetInt(@params, "limit", query.Limit);
            query.RebuildIndex = GetBool(@params, "rebuildIndex", false);

            var crossCheck = GetString(@params, "crossCheck");
            if (!string.IsNullOrEmpty(crossCheck))
            {
                query.CrossCheck = crossCheck.ToLowerInvariant() switch
                {
                    "none" => AssetUsageCrossCheckMode.None,
                    "text-guid" => AssetUsageCrossCheckMode.TextGuid,
                    _ => throw InvalidParameter($"crossCheck must be none or text-guid (got '{crossCheck}').")
                };
            }

            return query;
        }

        private static List<string> ParseScopes(JToken token)
        {
            var scopes = new List<string>();
            switch (token.Type)
            {
                case JTokenType.Array:
                    foreach (var item in (JArray)token)
                    {
                        if (item.Type != JTokenType.String)
                        {
                            throw InvalidParameter("scopes must be an array of strings.");
                        }

                        scopes.Add(item.Value<string>());
                    }

                    break;
                case JTokenType.String:
                    // 일부 클라이언트는 배열을 JSON 문자열이나 쉼표 구분 문자열로 보냅니다.
                    var text = token.Value<string>().Trim();
                    if (text.StartsWith("[", StringComparison.Ordinal))
                    {
                        JArray parsed;
                        try
                        {
                            parsed = JArray.Parse(text);
                        }
                        catch (JsonException)
                        {
                            throw InvalidParameter("scopes must be an array of strings.");
                        }

                        return ParseScopes(parsed);
                    }

                    foreach (var part in text.Split(','))
                    {
                        scopes.Add(part.Trim());
                    }

                    break;
                default:
                    throw InvalidParameter("scopes must be an array of strings.");
            }

            return scopes;
        }

        private static JObject ToJson(AssetUsageResult result)
        {
            var target = ToJson(result.Target, includeDistance: false);
            target["isInPackage"] = result.TargetIsInPackage;
            return new JObject
            {
                ["schemaVersion"] = result.SchemaVersion,
                ["target"] = target,
                ["granularity"] = result.Granularity,
                ["forward"] = result.Forward == null
                    ? null
                    : new JObject
                    {
                        ["direct"] = ToJson(result.Forward.Direct, includeDistance: false),
                        ["recursive"] = result.Forward.Recursive == null ? null : ToJson(result.Forward.Recursive, includeDistance: false),
                        ["truncated"] = result.Forward.Truncated
                    },
                ["reverse"] = result.Reverse == null
                    ? null
                    : new JObject
                    {
                        ["scopes"] = new JArray(result.Reverse.Scopes),
                        ["depth"] = result.Reverse.Depth,
                        ["referencedBy"] = ToJson(result.Reverse.ReferencedBy, includeDistance: true),
                        ["truncated"] = result.Reverse.Truncated
                    },
                ["signals"] = new JObject
                {
                    ["inResourcesFolder"] = result.Signals.InResourcesFolder,
                    ["inBuildSettingsScenes"] = result.Signals.InBuildSettingsScenes,
                    ["addressablesInstalled"] = result.Signals.AddressablesInstalled,
                    ["isMonoScript"] = result.Signals.IsMonoScript
                },
                ["unknownSources"] = ToJson(result.UnknownSources),
                ["crossCheck"] = result.CrossCheck == null
                    ? null
                    : new JObject
                    {
                        ["mode"] = result.CrossCheck.Mode,
                        ["textOnly"] = new JArray(result.CrossCheck.TextOnly),
                        ["indexOnly"] = new JArray(result.CrossCheck.IndexOnly),
                        ["binarySkipped"] = result.CrossCheck.BinarySkipped,
                        ["filesScanned"] = result.CrossCheck.FilesScanned
                    },
                ["index"] = new JObject
                {
                    ["state"] = result.Index.State,
                    ["builtAtUtc"] = result.Index.BuiltAtUtc.ToString("o"),
                    ["assetCount"] = result.Index.AssetCount,
                    ["buildMs"] = result.Index.BuildMs,
                    ["queryMs"] = result.Index.QueryMs,
                    ["dirtyEntriesRefreshed"] = result.Index.DirtyEntriesRefreshed
                },
                ["context"] = new JObject
                {
                    ["projectPath"] = System.IO.Path.GetDirectoryName(Application.dataPath)?.Replace('\\', '/'),
                    ["unityVersion"] = Application.unityVersion
                }
            };
        }

        private static JArray ToJson(IReadOnlyList<AssetUsageEntry> entries, bool includeDistance)
        {
            var array = new JArray();
            foreach (var entry in entries)
            {
                array.Add(ToJson(entry, includeDistance));
            }

            return array;
        }

        private static JObject ToJson(AssetUsageEntry entry, bool includeDistance)
        {
            var json = new JObject
            {
                ["path"] = entry.Path,
                ["guid"] = entry.Guid,
                ["mainType"] = entry.MainType,
                ["kind"] = entry.Kind
            };

            if (includeDistance)
            {
                json["distance"] = entry.Distance;
            }

            return json;
        }

        private static JArray ToJson(IReadOnlyList<AssetUsageUnknownSource> sources)
        {
            var array = new JArray();
            foreach (var source in sources)
            {
                array.Add(new JObject { ["code"] = source.Code, ["reason"] = source.Reason });
            }

            return array;
        }

        private static string Describe(AssetUsageResult result)
        {
            var forward = result.Forward == null ? "-" : result.Forward.Direct.Count.ToString();
            var reverse = result.Reverse == null ? "-" : result.Reverse.ReferencedBy.Count.ToString();
            return $"{forward} direct dependencies and {reverse} referencing assets";
        }

        private static ErrorResponse Error(AssetUsageQueryException exception)
        {
            return new ErrorResponse(exception.Code, new JObject
            {
                ["code"] = exception.Code,
                ["message"] = exception.Message,
                ["retryable"] = exception.Code == AssetUsageErrorCode.EditorBusy
            });
        }

        private static AssetUsageQueryException InvalidParameter(string message)
        {
            return new AssetUsageQueryException(AssetUsageErrorCode.InvalidParameter, message);
        }

        /// <summary>camelCase 이름과 snake_case 이름을 모두 받습니다.</summary>
        private static JToken GetToken(JObject @params, string camelCaseName)
        {
            return @params[camelCaseName] ?? @params[ToSnakeCase(camelCaseName)];
        }

        private static string GetString(JObject @params, string name)
        {
            var token = GetToken(@params, name);
            return token == null || token.Type == JTokenType.Null ? null : token.ToString();
        }

        private static bool GetBool(JObject @params, string name, bool defaultValue)
        {
            var token = GetToken(@params, name);
            if (token == null || token.Type == JTokenType.Null)
            {
                return defaultValue;
            }

            if (token.Type == JTokenType.Boolean)
            {
                return token.Value<bool>();
            }

            return bool.TryParse(token.ToString(), out var value)
                ? value
                : throw InvalidParameter($"{name} must be a boolean.");
        }

        private static int GetInt(JObject @params, string name, int defaultValue)
        {
            var token = GetToken(@params, name);
            if (token == null || token.Type == JTokenType.Null)
            {
                return defaultValue;
            }

            // 정수 토큰도 문자열로 해석해 int 범위를 벗어난 값을 OverflowException 대신 파라미터 오류로 돌려줍니다.
            return int.TryParse(token.ToString(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var value)
                ? value
                : throw InvalidParameter($"{name} must be an integer.");
        }

        private static string ToSnakeCase(string camelCaseName)
        {
            var builder = new System.Text.StringBuilder(camelCaseName.Length + 4);
            foreach (var character in camelCaseName)
            {
                if (char.IsUpper(character))
                {
                    builder.Append('_').Append(char.ToLowerInvariant(character));
                }
                else
                {
                    builder.Append(character);
                }
            }

            return builder.ToString();
        }
    }
}
