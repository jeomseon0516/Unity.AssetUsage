# Jeomseon Unity Asset Usage

에셋이 의존하는 에셋(정방향)과, 지정한 범위 안에서 그 에셋을 참조하는 에셋(역방향)을 찾는 **읽기 전용** Editor 패키지입니다.
[MCP for Unity](https://github.com/CoplayDev/unity-mcp)가 설치돼 있으면 같은 기능을 `find_asset_references` 도구로 제공합니다.

- 최소 Unity 버전: **6000.6.0f1**
- Runtime 어셈블리가 없습니다. Player 빌드에 포함되지 않습니다.
- 에셋, `.meta`, 프로젝트 설정을 수정하지 않습니다. AssetDatabase Refresh·Import·Save를 호출하지 않습니다.

## 설치

OpenUPM scoped registry에 `com.jeomseon` scope를 추가하고 패키지를 설치합니다.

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

MCP 도구를 쓰려면 `com.coplaydev.unity-mcp` **10.3.0 이상 11.0.0 미만**을 별도로 설치합니다(`com.coplaydev.unity-mcp` scope 추가).
이 패키지는 MCP for Unity를 의존성으로 강제하지 않습니다. 설치돼 있지 않거나 버전 범위 밖이면 MCP 어댑터 어셈블리만 컴파일에서 빠지고 C# API는 그대로 동작합니다.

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

| 타입 | 책임 |
|---|---|
| `AssetUsageFinder` | `Find(query)` 질의 실행, `InvalidateIndex()` 메모리 색인 폐기 |
| `AssetUsageQuery` | 대상(경로 또는 GUID), 방향, 범위, 재귀, 역참조 깊이(1~5), 목록 상한(1~5000), 대조 방식 |
| `AssetUsageResult` | 정방향·역방향 목록, 신호, unknown 사유, 대조 결과, 색인 상태 |
| `AssetUsageQueryException` | 질의 실패. `Code`는 `AssetUsageErrorCode` 상수 |

- 메인 스레드에서만 호출합니다. Editor가 컴파일·import 중이면 `editor_busy`로 실패하며, 완료 후 다시 시도할 수 있습니다.
- 범위는 `Assets`, `Assets/<sub>`, `Packages/<packageName>`, `ProjectSettings`만 허용합니다. 절대 경로, `..`, `Library` 등은 `invalid_scope`입니다.
- 대상이 폴더이면 `target_is_folder`입니다. 0.1에서는 폴더 대상을 지원하지 않습니다.

## MCP 도구 `find_asset_references`

| 파라미터 | 타입 | 기본값 |
|---|---|---|
| `target` | string (필수) | 경로 또는 32자리 GUID |
| `direction` | string | `both` (`forward`/`reverse`/`both`) |
| `scopes` | string[] | `["Assets"]` |
| `recursive` | boolean | `false` |
| `reverseDepth` | integer | `1` |
| `limit` | integer | `500` |
| `crossCheck` | string | `none` (`none`/`text-guid`) |
| `rebuildIndex` | boolean | `false` |

snake_case 이름(`reverse_depth` 등)도 받습니다. 성공 응답의 `data`는 `schemaVersion: 1` 객체이고, 실패 응답의 `code`는 C# API의 오류 코드와 같습니다.

## 결과 해석과 제한

- **역참조 목록이 비어 있어도 "사용되지 않음"을 뜻하지 않습니다.** 결과의 `unknownSources`에 이 질의가 확인하지 못하는 경로가 항상 포함됩니다.

| code | 포함 조건 | 의미 |
|---|---|---|
| `code-dynamic-load` | 항상 | `Resources.Load`, `AssetDatabase.LoadAssetAtPath` 등 코드의 문자열 경로 로드 |
| `addressables-keys` | Addressables 설치 시 | 코드가 사용하는 Addressables key·label |
| `serializereference-type-usage` | 대상이 스크립트 | `[SerializeReference]`는 스크립트 GUID 대신 타입 이름을 저장 |
| `add-component-by-code` | 대상이 스크립트 | `AddComponent<T>()` 등 코드로 추가한 컴포넌트 |
| `scope-excluded` | 범위가 `Assets`와 `ProjectSettings`를 모두 포함하지 않을 때 | 범위 밖 폴더·패키지·프로젝트 설정의 참조 |
| `asset-bundle-or-external-data` | 항상 | AssetBundle 매핑, JSON·CSV 등 외부 데이터 안의 경로 문자열 |

- 참조 단위는 **에셋 파일**(`granularity: asset-file`)입니다. sub-asset은 구분하지 않습니다.
- 정적 직렬화 참조는 `AssetDatabase.GetDependencies`를 기준으로 합니다. `crossCheck: text-guid`는 범위 안 텍스트 직렬화 파일과 `.meta`에서 GUID 문자열을 찾아 직접 참조와 비교하며, 다르면 경고로만 보고합니다(색인이 기준).
- 색인은 메모리에만 있습니다. 에셋이 import·삭제·이동되면 해당 항목만 다음 질의에서 다시 계산하고, 도메인 리로드 후 첫 질의에서 다시 만듭니다(`index.state`).

## Sample

Package Manager에서 **Debug Tool** Sample을 Import한 뒤 Project 창에서 에셋을 선택하고 `Jeomseon/Tool/Asset Usage/Log Selected Asset Usage`를 실행하면 결과가 Console에 출력됩니다.

## 라이선스

MIT
