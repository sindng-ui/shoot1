# 🏗️ Phase 13 구조적 리팩토링 종합 완료 보고서 (Stage 0 ~ Stage 5)

> **수행 일자**: `2026-12-27 ~ 2026-12-28`  
> **기준 마스터 계획**: [`docs/PLAN_PHASE13_ARCHITECTURE_REFACTORING_MASTER.md`](file:///k:/unityprojects/shoot1/shoot1/docs/PLAN_PHASE13_ARCHITECTURE_REFACTORING_MASTER.md)  
> **최종 상태**: **Stage 0 ~ Stage 5 (+ 보너스 A/B 전체) 100% 완료 · 회귀 0건 · 522/522 ALL PASS**

---

## 1. 핵심 성과 (Before vs After)

| 지표 | Before (Phase 12 직후) | After (Phase 13 완료) | 개선 효과 |
| :--- | :---: | :---: | :--- |
| **View 싱글톤 수** | 23개 | **8개** (`<= 8` 래칫) | **-65.2%** (전역 결합 대폭 해소) |
| **개별 스킬 매니저 뷰** | 11개 (+모델 2종) | **4개 비-싱글톤 아키타입** | 구 13 `.cs` + 13 `.meta` 완전 삭제 |
| **`MonsterType.cs` switch** | 57건 | **0건** (전역 **-79.2%**, 134+ 분기 제거) | 29종 O(1) 정적 카탈로그 SSOT |
| **`PlayerView` 스킬 구독** | 20개+ 개별 이벤트 | **1개** (`SkillVisualTriggerEvent`) | `CasterId` 필터 단일 리그 구동 |
| **게임 모드 오케스트레이션** | `int startPhase` & God-Spawner | **9개 `IGameModeController` + `GameFlowDirector`** | 원자적 전환 & 0-리로드 성역 귀환 |
| **에디터 디스크 PNG 로더** | 5중 중복 (Native 누수 3곳) | **`UnifiedSpriteLoader` 단일화** | 누수 봉합 & 4대 `Resources/` 경로 표준화 |
| **설정 파일 & Dead Code** | 중복 `skill_configs.json`, 스텁/레거시 UI | **단일 SSOT (`Resources/Config/`)** | 드리프트·죽은 코드 0건 |
| **정적 CI 가드레일** | 3개 | **8개** (전량 fail-fast) | `APP_MAP` 경량화·구 스킬뷰 재유입 차단 |
| **자동화 테스트** | 484개 (77파일) | **522개 (85파일, 2.09s)** | **+38개 아키텍처 가드 테스트** |
| **밸런스 검증 속도** | Unity 에디터 수동 플레이 | **Pure C# CLI 몇 초 실행** | `scripts/run_balance_sim.ps1` |

---

## 2. 아키텍처 진화 흐름

```mermaid
flowchart LR
    S0["Stage 0<br/>회귀 방지 안전망<br/>(가드 테스트·싱글톤<=23)"] --> S1["Stage 1<br/>위생 정비 & SSOT<br/>(중복 Config·Dead Code 제거)"]
    S1 --> S2["Stage 2<br/>통합 아트 레지스트리<br/>(누수 봉합·Resources 표준화)"]
    S2 --> S3["Stage 3<br/>모드 오케스트레이션<br/>(GameFlowDirector·싱글톤 23->11)"]
    S3 --> S4["Stage 4<br/>데이터 주도 몬스터/웨이브<br/>(카탈로그 29종·보스 7종 통합)"]
    S4 --> S5["Stage 5<br/>데이터 주도 영웅/스킬<br/>(4종 VFX·싱글톤 11->8·CLI Sim)"]
```

---

## 3. 단계별 완료 요약 및 문서 링크

| 단계 | 핵심 변경 내용 | 문서 / 검증 로그 |
| :--- | :--- | :--- |
| **Stage 0** | `ArchitectureContractTests`(4) + `ViewArchitectureGuardTests`(5), `ci_run_view_tests.ps1` 구축, 프로덕션 변경 0줄 | [`PLAN`](file:///k:/unityprojects/shoot1/shoot1/docs/PLAN_PHASE13_STAGE0_SAFETY_NET.md) · [`TEST`](file:///k:/unityprojects/shoot1/shoot1/docs/TEST_RESULTS_PHASE13_STAGE0.txt) |
| **Stage 1** | 중복 `Assets/Config/skill_configs.json` 제거, 빈 스텁·`WaveTimeline`·`CharacterSelectUiView` 제거, `Camera/` 통합, `Campaign`/`LevelDesign` 팩토리 리네이밍, CI 5대 가드레일 FAIL 승격 | [`PLAN`](file:///k:/unityprojects/shoot1/shoot1/docs/PLAN_PHASE13_STAGE1_HYGIENE_AND_SSOT.md) · [`TEST`](file:///k:/unityprojects/shoot1/shoot1/docs/TEST_RESULTS_PHASE13_STAGE1.txt) |
| **Stage 2** | `EditorDiskTextureLoader`, `UnifiedSpriteLoader`, `MonsterVisualRegistry`(29종), `BattleVfxArtCatalog`, `BiomeVisualRegistry`, `ProceduralFallback/` 격리, 오디오 역할 네이밍, 4대 `Resources/` 경로(`Drops`/`Skills`/`Vfx/Battle`/`Monsters/DarkKnight`) GUID 100% 보존 이동 | [`PLAN`](file:///k:/unityprojects/shoot1/shoot1/docs/PLAN_PHASE13_STAGE2_UNIFIED_ASSET_REGISTRY.md) · [`TEST`](file:///k:/unityprojects/shoot1/shoot1/docs/TEST_RESULTS_PHASE13_STAGE2.txt) |
| **Stage 3** | `ExpeditionLaunchRequest`, `BiomeThemeChangedEvent`, `HappyShoot.View.Flow`(`GameRuntimeContext`, `IGameModeController`, `GameFlowDirector` 9모드), `Act1SurvivalModeController`/`Act3VolcanoModeController`/`Act4VoidCitadelModeController`/`SandboxModeController` 분리, 싱글톤 23→11, 보너스 A(`ReturnToHub` 0-리로드) · 보너스 B(F3 `Flow` 텔레메트리) | [`PLAN`](file:///k:/unityprojects/shoot1/shoot1/docs/PLAN_PHASE13_STAGE3_MODE_ORCHESTRATION.md) · [`TEST`](file:///k:/unityprojects/shoot1/shoot1/docs/TEST_RESULTS_PHASE13_STAGE3.txt) |
| **Stage 4** | `IRandomSource`/`SeededRandomSource`, `CampaignWaveSchedules`, `Act1WaveDirector`(구 `WavePhaseController` 이관), `MonsterArchetypeCatalog`(29종 O(1)) & JSON `Overrides`, `IBossPatternController` + `BossPatternDispatcher`(7/7 보스), 보너스 A(전 29종 3페이지 샌드박스 UI) · 보너스 B(무한 5대 보스 연동) | [`PLAN`](file:///k:/unityprojects/shoot1/shoot1/docs/PLAN_PHASE13_STAGE4_DATA_DRIVEN_MONSTERS_AND_WAVES.md) · [`TEST`](file:///k:/unityprojects/shoot1/shoot1/docs/TEST_RESULTS_PHASE13_STAGE4.txt) |
| **Stage 5** | `SkillIds`(33종 SSOT), `HeroClassCatalog`, 동적 `ExpeditionParty`+`PartyMemberSlot`(4인+ 확장), `IHeroCombatChoreographer` 3전략 + `SkillVisualTriggerEvent`, Pure C# `SkillFieldSimulation` + 4종 비-싱글톤 VFX 렌더러(`CometExplosion`/`PersistentZone`/`RadialSlashWave`/`ChainBoomerang`), 싱글톤 11→8, 보너스 A(`HeadlessBalanceSimulator` CLI) · 보너스 B(F3 `Fields:` 텔레메트리 & CI 가드레일 #7) | [`PLAN`](file:///k:/unityprojects/shoot1/shoot1/docs/PLAN_PHASE13_STAGE5_DATA_DRIVEN_HEROES_AND_SKILLS.md) · [`TEST`](file:///k:/unityprojects/shoot1/shoot1/docs/TEST_RESULTS_PHASE13_STAGE5.txt) |

---

## 4. 잔존 필수 View 싱글톤 8종 (최소 코어)

1. `UiCanvasManager` — 4계층 전역 UI 캔버스 루트
2. `ScreenTransitionView` — 씬/모드 간 전역 페이드 베일
3. `CameraFollowView` — 메인 카메라 추적·쉐이크·줌 펀치
4. `HitStopManager` — 전역 히트스톱 조율
5. `SkillConfigRepository` — JSON 설정 SSOT 저장소
6. `AttackTelegraphManagerView` — 공용 공격 예고 링 풀
7. `FootstepDustPoolView` — 공용 발걸음 먼지/스파크 풀
8. `BackgroundAmbientDustView` — 전장 부유 먼지/검압 충격파 풀

---

## 5. 실전 OCP 확장 레시피 (앞으로 콘텐츠 추가하는 법)

- **새 영웅 추가 (4번째+ 멤버)**:
  1. `HeroClassCatalog.cs`에 `HeroClassDefinition`(스탯·시작스킬·동료풀·`HeroTagInSpec`) 등록
  2. `IHeroCombatChoreographer` 구현체 작성 후 `HeroRigStrategyRegistry.RegisterFactory` 연결
  3. 런타임에는 `ExpeditionParty.AddMember(hero, unlocked: true, customMemberKey: "...")`로 동적 합류
- **새 몬스터 / 보스 추가**:
  1. `MonsterArchetypeCatalog.cs`에 `MonsterArchetypeSpec` 추가 + `MonsterVisualRegistry.cs`에 스펙 등록
  2. `skill_configs.json` `Overrides`로 수치 실시간 튜닝 (코드 분기 수정 불필요)
  3. 보스인 경우 `IBossPatternController` 구현체를 `BossPatternDispatcher`에 등록(무한 모드 보스 러시 자동 포함)
- **새 스킬 / VFX 추가**:
  1. `SkillIds.cs`에 상수 추가 → `SkillEffect`에서 `SkillVisualTriggerEvent` 발행
  2. `SkillVfxSpecCatalog.cs`에 비주얼/쉐이크 스펙 추가 후 4대 통합 VFX 중 맞는 아키타입에 연결 (새 싱글톤 매니저 생성 금지 — CI #7 차단)
- **새 게임 모드 추가**:
  1. `IGameModeController` 구현 → `GameBootstrapUiFactory`에서 `flowDirector.RegisterMode(...)` 호출
- **헤드리스 밸런스 검증 실행**:
  ```powershell
  pwsh -File scripts/run_balance_sim.ps1 -DurationSeconds 180 -Seeds 3 -CsvOut docs/balance_report.csv
  ```

---

## 6. 문서 구조 경량화 (`2026-12-28`)

- 기존 거대 단일 문서(`APP_MAP.md` 49 KB, `VIEW_MAP.md` 95 KB, `DOMAIN_MAP.md` 43 KB)를 **초경량 메인 허브(`APP_MAP.md`) + 7대 카테고리 서브 맵(`docs/app_map/*`)**으로 전면 분리했습니다.
- 구 `DOMAIN_MAP.md` / `VIEW_MAP.md`는 중복 방지를 위해 삭제했고, 7일 경과 계획서(`PLAN_PHASE3_UI_UX_AND_MOBILE.md`)는 `docs/history/`로 이동했으며, `scripts/ci_run_domain_tests.ps1` **가드레일 #8**로 `APP_MAP.md <= 250줄` · `<= 15 KB`를 자동 감시합니다.
