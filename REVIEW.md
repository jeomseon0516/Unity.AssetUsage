# Review guide

- 이 패키지는 읽기 전용입니다. `Editor/`와 `Samples~/`에서 다음 API를 호출하지 않는지 확인합니다:
  `AssetDatabase.Refresh`, `ImportAsset`, `SaveAssets`, `SaveAssetIfDirty`, `CreateAsset`, `DeleteAsset`,
  `MoveAsset`, `CopyAsset`, `RenameAsset`, `ForceReserializeAssets`, `StartAssetEditing`,
  `EditorUtility.SetDirty`, `File.Write*`, `File.Delete`, `PlayerSettings`·`EditorBuildSettings` setter.
  `Tests/`의 fixture 생성 코드만 예외입니다.
- `AssetPostprocessor`는 색인 무효화 표시만 하고 어떤 쓰기도 하지 않아야 합니다.
- 결과에 `unknownSources`가 항상 하나 이상 포함되는지, 새 제한 사항이 생기면 사유 코드와 README 표가 함께 갱신되는지 확인합니다.
- MCP 어댑터는 JSON 변환만 담당합니다. 질의 로직은 `AssetUsageFinder`에만 둡니다.
- 핵심 어셈블리는 MCP for Unity·Newtonsoft를 참조하지 않아야 합니다.
- Unity 6000.6 API를 사용하고, 6000.5 이하 호환 분기를 추가하지 않습니다.
- 네임스페이스는 asmdef `rootNamespace` + 폴더 경로와 일치해야 합니다.
