# ROADMAP

## 0.1.0

- [x] 읽기 전용 C# 질의 API와 메모리 색인(변경 항목만 재계산)
- [x] MCP for Unity `find_asset_references` 어댑터(선택적 의존, `[10.3.0,11.0.0)`)
- [x] `unknownSources`, `text-guid` 대조, Debug Tool Sample
- [x] Unity 6000.6.0f1 컴파일과 EditMode 테스트(MCP for Unity 설치·미설치 프로젝트 모두)
- [ ] 통합 fixture로 정확도·cold/warm 시간 실측

## 0.2 후보

- Addressables 그룹 등록 여부 신호
- Unity Search `ref:` 결과와의 교차검증
- `Library/` 디스크 캐시(cold build 실측 결과에 따라 결정)
- 폴더 대상 질의
- 긴 색인 작업의 polling 응답(`PendingResponse`)

## 최종 문서화 단계에 반영할 항목

- 공개 타입별 수명·예외 계약 상세, Debug Tool 출력 캡처 이미지
- `ProjectSettings` 범위에서 실제로 잡히는 참조 종류(실측 후)
- MCP 응답 전체 예시 JSON
