# 🗺️ HappyShoot 중장기 업그레이드 마스터 로드맵 (PC-First, Mobile-Ready)

> **작성 일자**: 2026-12-20  
> **기준 버전**: `v0.7.0` (Phase 3 완료 기준)  
> **확정 전략**:
> 1. **PC-First, Mobile-Ready**: 개발·플레이테스트는 PC(Windows) 위주로 빠르게 진행하되, **4대 모바일 호환 가드레일(① New Input System 액션 추상화, ② 앵커 + SafeArea, ③ 번들 TMP 한국어 폰트 + 아이콘, ④ 모바일급 0-GC/O(1)/Unlit/No-Blur 성능 예산)**을 상시 준수합니다.
> 2. **무료/상용 에셋 팩 도입**: Phase 1에서 2D 판타지 아트·VFX·SFX·BGM 에셋 팩을 도입하고 `ScriptableObject`/`Prefab`/`SpriteAtlas` 기반 교체 친화 구조로 전환합니다.
> 3. **킬러 컨셉 — 3인 원정대 실시간 리더 스위칭 + 클래스별 성장**: 마법사·전사·궁수 3명이 함께 싸우며 리더(주인공)를 실시간 스위칭하고, 각 클래스 전용 성좌 스킬트리/무기 룬 및 원정대 공용 성장을 모두 육성합니다.

---

## 단계별 로드맵 (Phase 0 ~ Phase 5)

| 단계 | 핵심 목표 | 주요 과업 | 상태 |
| :--- | :--- | :--- | :---: |
| **Phase 0** | **지혈 & 위생 정리** | P0 치명 전투/진행/오디오 버그 10종 수정, `TimeScaleManager` 중앙화, Dev/Sandbox 프로덕션 격리, `Resources/` 34.26 MB 정리, `ProjectSettings`·`docs/`·`APP_MAP` 정비 | **완료 (2026-12-20)** |
| **Phase 1** | **전투 손맛 & 에셋 팩 대격변** | 무료/상용 SFX·BGM 에셋 + `AudioMixer` + 상황별 BGM, 타격감 4대장(예고·히트스톱·카메라 쉐이크 분리·마차 배경 스크롤), Sorting Layer 6단계 + Y-sorting, 2D 아트 에셋 팩 교체 + `SpriteAtlas` + URP Unlit/HDR OFF | **완료 (2026-12-20)** |
| **Phase 2** | **성장·밸런스·경제 & 3영웅 리더 스위칭** | 원소 각성 36노드 + 3클래스 54노드 성좌 트리 부활, 룬 12종 완전 구현 + 진화 승계 + Lv.10 상한, 실시간 3영웅 리더 스위칭(`1/2/3`/`Tab`/`LB`/`RB`/터치 + 태그-인 스킬 + 3초 시너지 버프 + 마법사 AI 동료), 패시브 6슬롯 & 2.5x 시너지 가중치, 골드 소비처(레벨업 리롤/200G 보석 교환/공용강화 부활), 통합 세이브 매니저(Schema v2 원자적 저장) | **완료 (2026-12-20)** |
| **Phase 3** | **UI/UX & 모바일 완전 대응** | TextMeshPro + 번들 한국어 SDF 폰트(`Pretendard-Bold/ExtraBold`), 52종 이모지→스프라이트 아이콘(`Atlas_UiIcons` + `TMP_SpriteAsset`), 4계층 Master Canvas 통합(`UiCanvasManager`), `Screen.safeArea` 전 화면 적용(Blur UI 0, 노치 시뮬레이터), 무손실 다중 레벨업 큐(`LevelUpQueue`), 30초 4단계 온보딩 튜토리얼(+다시 보기), PC/모바일 입력 프롬프트 자동 전환 및 48dp+ 터치 타겟 | **완료 (2026-12-20)** |
| **Phase 4** | **아키텍처 현대화 & 60fps 최적화** | View 15곳의 전투/충돌 로직 Domain 환원, `GameSessionEntity` Act/Mode 상태 머신, O(1) `Stack<T>` 풀링 + 0-GC 이벤트 기반 HUD, `SpatialGrid2D` 빈 셀 정리, 500줄 초과 파일 분할, CI 자동 테스트 + Android 빌드 | 대기 |
| **Phase 5** | **차별화 콘텐츠 & Act 3~4 확장** | Act 1↔2 정식 연결, 원소 반응 콤보, 동료 탱/딜/서폿 역할 분담, 필드 인터랙션 오브젝트, 결과창 딜 미터기, 도전과제/무한 모드, Act 3~4 순차 확장 | 대기 |
