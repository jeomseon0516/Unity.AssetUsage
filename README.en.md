# Jeomseon Unity Asset Usage

A **read-only** editor package that lists the assets a target asset depends on (forward) and the assets in given scopes that reference it (reverse).
When [MCP for Unity](https://github.com/CoplayDev/unity-mcp) is installed, the same query is exposed as the `find_asset_references` tool.

- Minimum Unity version: **6000.6.0f1**
- No runtime assembly; nothing is included in Player builds.
- Never modifies assets, `.meta` files or project settings, and never calls AssetDatabase Refresh/Import/Save.

## Installation

Add the `com.jeomseon` scope to the OpenUPM scoped registry and install the package.

```json
{
  "scopedRegistries": [
    { "name": "OpenUPM", "url": "https://package.openupm.com", "scopes": ["com.jeomseon"] }
  ],
  "dependencies": {
    "com.jeomseon.unity.asset-usage": "0.1.0"
  }
}
```

To use the MCP tool, install `com.coplaydev.unity-mcp` **>= 10.3.0 and < 11.0.0** separately (add the `com.coplaydev.unity-mcp` scope).
This package does not force MCP for Unity as a dependency. If it is missing or outside the version range, only the MCP adapter assembly is excluded from compilation; the C# API keeps working.

## C# API

```csharp
using Jeomseon.Unity.AssetUsage.Editor;

var result = AssetUsageFinder.Find(new AssetUsageQuery("Assets/Art/Mat_A.mat")
{
    Direction = AssetUsageDirection.Both,
    Scopes = new[] { "Assets", "ProjectSettings" },
    ReverseDepth = 2
});

foreach (var entry in result.Reverse.ReferencedBy)
{
    UnityEngine.Debug.Log($"{entry.Path} ({entry.Kind}) distance {entry.Distance}");
}
```

| Type | Responsibility |
|---|---|
| `AssetUsageFinder` | `Find(query)` runs a query; `InvalidateIndex()` discards the in-memory index |
| `AssetUsageQuery` | Target (path or GUID), direction, scopes, recursive, reverse depth (1-5), list limit (1-5000), cross check mode |
| `AssetUsageResult` | Forward/reverse lists, signals, unknown sources, cross check result, index state |
| `AssetUsageQueryException` | Query failure. `Code` is an `AssetUsageErrorCode` constant |

- Call on the main thread only. While the editor is compiling or importing, the query fails with `editor_busy` and can be retried later.
- Scopes accept only `Assets`, `Assets/<sub>`, `Packages/<packageName>` and `ProjectSettings`. Absolute paths, `..`, `Library`, etc. fail with `invalid_scope`.
- A folder target fails with `target_is_folder`; folder targets are not supported in 0.1.

## MCP tool `find_asset_references`

| Parameter | Type | Default |
|---|---|---|
| `target` | string (required) | path or 32-character GUID |
| `direction` | string | `both` (`forward`/`reverse`/`both`) |
| `scopes` | string[] | `["Assets"]` |
| `recursive` | boolean | `false` |
| `reverseDepth` | integer | `1` |
| `limit` | integer | `500` |
| `crossCheck` | string | `none` (`none`/`text-guid`) |
| `rebuildIndex` | boolean | `false` |

snake_case names (`reverse_depth`, ...) are accepted too. A success response carries a `schemaVersion: 1` object in `data`; an error response's `code` matches the C# API error code.

## Interpreting results and limitations

- **An empty reverse list does not mean the asset is unused.** `unknownSources` always lists the paths this query cannot see.

| code | Included when | Meaning |
|---|---|---|
| `code-dynamic-load` | always | String-path loads in code such as `Resources.Load` or `AssetDatabase.LoadAssetAtPath` |
| `addressables-keys` | Addressables installed | Addressables keys and labels used from code |
| `serializereference-type-usage` | target is a script | `[SerializeReference]` stores the type name, not the script GUID |
| `add-component-by-code` | target is a script | Components added by code, e.g. `AddComponent<T>()` |
| `scope-excluded` | scopes do not include both `Assets` and `ProjectSettings` | References from folders, packages or project settings outside the scopes |
| `asset-bundle-or-external-data` | always | AssetBundle mappings and path strings inside external data such as JSON or CSV |

- References are reported per **asset file** (`granularity: asset-file`); sub-assets are not distinguished.
- Static serialized references come from `AssetDatabase.GetDependencies`. `crossCheck: text-guid` searches scoped text-serialized files and `.meta` files for the GUID string and compares them with direct referrers; differences are warnings only (the index is authoritative).
- The index lives in memory only. Imported, deleted or moved assets are recomputed on the next query, and the index is rebuilt on the first query after a domain reload (`index.state`).

## Sample

Import the **Debug Tool** sample from the Package Manager, select an asset in the Project window and run `Jeomseon/Tool/Asset Usage/Log Selected Asset Usage` to print the result to the Console.

## License

MIT
