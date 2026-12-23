# 🗺️ HappyShoot 중장기 업그레이드 마스터 로드맵 (PC-First, Mobile-Ready)

> **작성 일자**: 2026-12-20 (최종 갱신: 2026-12-23)  
> **기준 버전**: `v1.0.0` (Phase 0~7 전 과정 완료, 383/383 ALL PASS!)  
> **확정 전략**:
> 1. **PC-First, Mobile-Ready**: 개발·플레이테스트는 PC(Windows) 위주로 빠르게 진행하되, **4대 모바일 호환 가드레일(① New Input System 액션 추상화, ② 앵커 + SafeArea, ③ 번들 TMP 한국어 폰트 + 아이콘, ④ 모바일급 0-GC/O(1)/Unlit/No-Blur 성능 예산)**을 상시 준수합니다.
> 2. **무료/상용 에셋 팩 도입**: Phase 1에서 2D 판타지 아트·VFX·SFX·BGM 에셋 팩을 도입하고 `ScriptableObject`/`Prefab`/`SpriteAtlas` 기반 교체 친화 구조로 전환합니다.
> 3. **킬러 컨셉 — 3인 원정대 실시간 리더 스위칭 + 클래스별 성장**: 마법사·전사·궁수 3명이 함께 싸우며 리더(주인공)를 실시간 스위칭하고, 각 클래스 전용 성좌 스킬트리/무기 룬 및 원정대 공용 성장을 모두 육성합니다.

---

## 단계별 로드맵 (Phase 0 ~ Phase 7)

| 단계 | 핵심 목표 | 주요 과업 | 상태 |
| :--- | :--- | :--- | :---: |
| **Phase 0** | **지혈 & 위생 정리** | P0 치명 전투/진행/오디오 버그 10종 수정, `TimeScaleManager` 중앙화, Dev/Sandbox 프로덕션 격리, `Resources/` 34.26 MB 정리, `ProjectSettings`·`docs/`·`APP_MAP` 정비 | **완료 (2026-12-20)** |
| **Phase 1** | **전투 손맛 & 에셋 팩 대격변** | 무료/상용 SFX·BGM 에셋 + `AudioMixer` + 상황별 BGM, 타격감 4대장(예고·히트스톱·카메라 쉐이크 분리·마차 배경 스크롤), Sorting Layer 6단계 + Y-sorting, 2D 아트 에셋 팩 교체 + `SpriteAtlas` + URP Unlit/HDR OFF | **완료 (2026-12-20)** |
| **Phase 2** | **성장·밸런스·경제 & 3영웅 리더 스위칭** | 원소 각성 36노드 + 3클래스 54노드 성좌 트리 부활, 룬 12종 완전 구현 + 진화 승계 + Lv.10 상한, 실시간 3영웅 리더 스위칭(`1/2/3`/`Tab`/`LB`/`RB`/터치 + 태그-인 스킬 + 3초 시너지 버프 + 마법사 AI 동료), 패시브 6슬롯 & 2.5x 시너지 가중치, 골드 소비처(레벨업 리롤/200G 보석 교환/공용강화 부활), 통합 세이브 매니저(Schema v2 원자적 저장) | **완료 (2026-12-20)** |
| **Phase 3** | **UI/UX & 모바일 완전 대응** | TextMeshPro + 번들 한국어 SDF 폰트(`Pretendard-Bold/ExtraBold`), 52종 이모지→스프라이트 아이콘(`Atlas_UiIcons` + `TMP_SpriteAsset`), 4계층 Master Canvas 통합(`UiCanvasManager`), `Screen.safeArea` 전 화면 적용(Blur UI 0, 노치 시뮬레이터), 무손실 다중 레벨업 큐(`LevelUpQueue`), 30초 4단계 온보딩 튜토리얼(+다시 보기), PC/모바일 입력 프롬프트 자동 전환 및 48dp+ 터치 타겟 | **완료 (2026-12-20)** |
| **Phase 4** | **아키텍처 현대화 & 60fps 최적화** | View 18곳의 전투/충돌 로직 Pure C# Domain 환원(7대 Combat Resolver), `GameSessionEntity` Act/Mode 상태 머신, O(1) `Stack<T>` 풀링(`PooledActiveList<T>`) + 0-GC 이벤트 기반 HUD + `F3` Dev 성능 진단 HUD, `SpatialGrid2D` 빈 셀 정리 & 내부 버킷 풀링, 500줄 초과 18개 파일 분할(전 파일 <= 500줄), 275/275 테스트 100% PASS + Fast-Track PR CI & Android IL2CPP ARM64 빌드 파이프라인 | **완료 (2026-12-21)** |
| **Phase 5** | **차별화 콘텐츠 & Act 3~4 확장** | Act 1↔2 정식 연결 및 4-Act 빌드 유지 연속 출격(`Schema v3`), 원소 반응 콤보(융해/과부하/초전도 + 공명 태그 보너스 ①), 동료 탱/딜/서폿 트라이니티 역할 분담, 필드 인터랙션 오브젝트 4종, 결과창 딜 미터기(+MVP/칭호 보너스 ③), 도전과제 15종 & 무한 생존 모드, Act 3(화산 심연·이그니스) & Act 4(공허 성채·오블리비온) 확장 + 전장 알림 배너(보너스 ②), 306/306 테스트 100% ALL PASS | **완료 (2026-12-22)** |
| **Phase 6** | **Game Juice (타격감) 대격변 (`v0.9.5`)** | 4단 타격감 프리셋·5티어 무게 분류, 지수 감쇠 물리 넉백·무게 저항·포이즈·넉백 볼링, URP 17.7 유휴 0ms Zero-Blur GPU 쇼크웨이브, 로컬 히트스톱 진동·방향성 파편·처치 날아감/데칼·머즐/트레이서, 마무리 슬로 모션·콤보 피치 오디오, 타격감 놀이터 23종 실시간 튜닝, 324/324 테스트 100% ALL PASS ([`PLAN_PHASE6_GAME_JUICE_OVERHAUL.md`](./PLAN_PHASE6_GAME_JUICE_OVERHAUL.md)) | **완료 (2026-12-22)** |
| **Phase 7** | **캐릭터 비주얼 & 호쾌한 모션 대격변 (`v1.0.0`)** | **안 A(하이브리드 2D 파츠 리깅 + 키 스미어/절차적 검기 리본) · Stage A~F 풀 코스 · 아기자기 귀염톤 유지**: 0ms 선행 예비동작 + 3영웅 4박자 시그니처 안무 + AI 동료 풀 모션(**Stage A**), 3영웅 5방향 파츠 아트 42종·고화질 3단 진화 무기 19종·`Atlas_Characters` 단일 패킹·양손 IK·상하체 독립 보행(**Stage B**), 0-GC Verlet 망토/모자/깃털·5종 눈 표정·3색 대시(마법사 블링크 0.055s 모자 낙하)·바이옴 발걸음 먼지·4초 대기 이스터에그·살아있는 메인 메뉴(**Stage C**), 3영웅 태그-인 강림/공명선·진화 오라/공전 룬/대장간 광택·원소 무기 전이·전술/보스/승리 3영웅 합동 세리머니(**Stage D**), `HeroChibiUnlit.shader`(Zero-Blur 1px 림라이트/무기 광택/전단)·2.5D 동적 그림자·검압 반응 먼지·16슬롯 일섬 컷라인(**Stage E**), 몬스터/보스 호응 파츠 모션·경고 눈빛·`🎭 모션 놀이터` 29종 튜닝 랩(**Stage F 완료, 383/383 ALL PASS**) ([`PLAN_PHASE7_CHARACTER_MOTION_OVERHAUL.md`](./PLAN_PHASE7_CHARACTER_MOTION_OVERHAUL.md)) | **완료 (`v1.0.0`, 2026-12-23)** |
