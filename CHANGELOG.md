# 변경 기록

## [0.1.0] - 2026-12-11

- 에셋의 정방향 의존과 범위 안 역방향 사용처를 찾는 읽기 전용 C# API(`AssetUsageFinder`, `AssetUsageQuery`, `AssetUsageResult`)를 추가했습니다.
- MCP for Unity 10.3.x가 설치된 프로젝트에서 `find_asset_references` 도구를 제공합니다. MCP for Unity가 없으면 어댑터 어셈블리만 제외됩니다.
- 결과에 확인하지 못하는 참조 경로(`unknownSources`)를 항상 포함합니다.
- 범위 안 텍스트 직렬화 파일과 `.meta`의 GUID 문자열로 직접 참조를 대조하는 `text-guid` 옵션을 추가했습니다.
- 선택한 에셋의 결과를 Console에 출력하는 Debug Tool Sample을 추가했습니다.
