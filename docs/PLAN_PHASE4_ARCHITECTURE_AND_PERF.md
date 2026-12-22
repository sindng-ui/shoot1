# 🏗️ Phase 4 구현 계획서: 아키텍처 현대화 & 60fps 최적화 (`v0.7.0` → `v0.8.0`)

> **작성 일자**: 2026-12-21  
> **기준 문서**: [`PLAN_MASTER_UPGRADE_ROADMAP.md`](file:///k:/unityprojects/shoot1/shoot1/docs/PLAN_MASTER_UPGRADE_ROADMAP.md)  
> **대상 버전**: `v0.8.0` (`AppVersion.cs`, `ProjectSettings.asset` `bundleVersion: 0.8.0`, `AndroidBundleVersionCode: 2`)  
> **목표**: Pure C# Domain 경계 복원, 0-GC/O(1) 60fps 핫패스 최적화, 전 소스 파일 500줄 이하 모듈화, 100% ALL PASS 단위 테스트 및 Fast-Track CI + Android IL2CPP ARM64 빌드 파이프라인 완성

---

## 🎯 핵심 목표 6대 기둥 + 보너스 업그레이드 3종

### 1. View 18곳 전투/충돌 로직의 Pure C# Domain 환원
View 계층에 남아 있던 직접 `TakeDamage`/`ApplyChill`/`ApplyBurn`/`ApplyShock`/`ApplyFreeze` 호출 및 충돌 판정 18곳을 `Assets/src/HappyShoot.Domain/Combat/`의 Pure C# Domain 리졸버 7종으로 전면 이관합니다.
- [`SkillCombatResolver.cs`](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.Domain/Combat/SkillCombatResolver.cs): 메테오 폭발, 블리자드/글레이셜 카타클리즘 틱·중력 흡인·거대 빙하창·파쇄 폭발, 화살비/스텔라 레인, 윈드/팬텀 글레이브, 폭풍의 활 충격파
- [`CompanionCombatResolver.cs`](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.Domain/Combat/CompanionCombatResolver.cs): 동료 타겟팅(전술 지휘 가중치), 전사/궁수/마법사 동료 스킬 타격
- [`BastionCombatResolver.cs`](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.Domain/Combat/BastionCombatResolver.cs): 아케인 코어 포탑 사격, 5.5m 수호 오라 버프, 슈퍼노바 광역 피해/넉백, 차원 마차 추격 충돌 판정
- [`BastionTimelineSimulation.cs`](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.Domain/Combat/BastionTimelineSimulation.cs): Act 2 120초 요새 수호 공성 웨이브 타임라인 및 마력 충전 시뮬레이션
- [`EnemyProjectileSimulation.cs`](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.Domain/Combat/EnemyProjectileSimulation.cs): 적 투사체(뼈 화살, 암흑 검기, 공성 박격포탄) 이동 및 플레이어/코어/마차 충돌 판정
- [`BossCombatResolver.cs`](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.Domain/Combat/BossCombatResolver.cs): 보스 장판, 아크리치 영혼 탄막/참격파, 발타자르 화염방사·저격 레이저(바디블록 분산)·지진파 도약·휠윈드 돌진
- [`SideScrollCombatResolver.cs`](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.Domain/Combat/SideScrollCombatResolver.cs): 횡스크롤 차원 모드 불안정 공허 수정 폭발, 피버 가속 링 로드킬, 차원 핵 근접 타격

### 2. `GameSessionEntity` Act/Mode 상태 머신 & 0-GC 타이머 포맷팅
- [`SessionEvents.cs`](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.Domain/Events/SessionEvents.cs): `GameAct` (`Act1Survival`, `Act2Bastion`, `Sandbox`), `GamePlayMode` (`TopDownSurvival`, `SideScrollTrial`, `BastionDefense`, `CarriageEscape`, `Sandbox`), `GameModeChangedEvent`, `PlayerLoadoutChangedEvent` 신설
- [`GameSessionEntity.cs`](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.Domain/Session/GameSessionEntity.cs): `CurrentAct`, `CurrentMode`, `AllowPartySwitching`, `AllowStandardSpawning` 중앙 상태 전이(`StartGame`, `EnterSideScrollMode`, `ExitSideScrollMode`, `StartBastionDefense`, `StartCarriageEscape`, `EnterSandboxMode`, `ResetSession`) 및 초 단위 캐싱 `GetFormattedTime()` 0-GC 구현
- `PlayerEntity.cs` & `SkillRewardManager.cs`: 스킬/패시브/레벨 변경 시 `PlayerLoadoutChangedEvent` 발행으로 HUD 폴링 제거

### 3. 전 View 매니저 O(1) `Stack<T>` 풀링 + 0-GC 이벤트 기반 HUD
- [`ViewObjectPool.cs`](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.View/Utils/ViewObjectPool.cs): `PooledActiveList<T>` 제네릭 O(1) 풀 + 스왑-백(Swap-Back) 활성 리스트 구현 (`Acquire`/`ReleaseAt`/`Rent`/`ReturnAt`/`Prewarm`/`ActiveItems`)
- 28개 View 풀 전면 업그레이드(`MonsterSpawnerView`, `GemManagerView`, `ProjectileManagerView`, `DamageTextManagerView`, `BloodEaterManagerView`, `WhirlwindManagerView`, `GroundStompManagerView`, `PlayerHitFeedbackView`, `PlayerDashController`, `TreasureChestManagerView` 등) + `TreasureChestManagerView` 매 프레임 중복 `Bind` 버그 수정
- [`UiZeroGcFormatHelper.cs`](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.View/UI/Core/UiZeroGcFormatHelper.cs): `"Lv.0".."Lv.99"`, `"0".."2048"`, `"0.0".."30.0"` 사전 캐시 테이블 + `TMP_Text.SetText` 헬퍼
- `InGameHudView`, `PartyHudView`, `PlayerHealthBarView`, `BossHealthBarView`, `InGameGemCounterHudView`, `ArcaneCoreHealthBarView`, `CarriageEscapeProgressBarView`: 이벤트 기반 갱신, `CooldownTrigger[]` 캐시, `OnDestroy` 전체 구독 해제

### 4. `SpatialGrid2D` 빈 셀 즉시 정리 + 보너스 ① 내부 버킷 풀링
- [`SpatialGrid2D.cs`](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.Domain/Spatial/SpatialGrid2D.cs):
  - 내부 `Stack<List<T>>` 버킷 풀 (최대 상한 512)로 `new List<T>()` GC 0화
  - O(1) 스왑-백 제거 + 빈 셀 즉시 프루닝(`OccupiedCellCount`, `PooledBucketCount`, `PruneEmptyCells()`, `Clear()` 버킷 재활용)
  - 멱등적 `Register` 보장

### 5. 500줄 초과 18개 파일 전면 분할 (전 프로젝트 <= 500줄 달성)
`Assets/` 하위 모든 `.cs` 파일이 500줄 이하가 되도록 단일 책임 원칙에 따라 18개 대형 파일을 분할합니다:
1. `GlacialCataclysmManagerView.cs` + `GlacialCataclysmVisualModels.cs`
2. `CompanionView.cs` + `CompanionVisualAnimator.cs`
3. `MonsterSpawnerView.cs` + `MonsterScalingCalculator.cs` + `BossSpawnCoordinator.cs`
4. `SoundManagerView.cs` + `SoundClipCatalogResolver.cs` + `SoundTensionController.cs`
5. `ElementalAwakeningProcessor.cs` + `ElementalAwakeningProcessor.OnHit.cs` (`partial class`)
6. `MonsterEntity.cs` + `MonsterEntity.AiAndStatus.cs` (`partial class`)
7. `GameBootstrap.cs` + `GameBootstrapSystemsFactory.cs` + `GameBootstrapUiFactory.cs`
8. `LevelUpUiView.cs` + `LevelUpCardViewBuilder.cs`
9. `MonsterView.cs` + `MonsterVisualPresetHelper.cs`
10. `PlayerView.cs` + `PlayerWeaponAnimator.cs`
11. `SkillConfigModels.cs` + `SkillTuningAuxiliaryModels.cs`
12. `SkillTuningUiView.cs` + `SkillTuningToolbarHelper.cs`
13. `SkillTuningRowConfigurator.cs` + `SkillTuningMonsterRowConfigurator.cs`
14. `SkillLiveApplier.cs` + `SkillLiveEvolutionApplier.cs`
15. `Phase3UiIconGenerator.cs` + `Phase3UiIconDrawPrimitives.cs`
16. `Phase1AssetPipelineTool.cs` + `Phase1AudioPipelineBuilder.cs`
17. `Phase3UiAssetPipelineTool.cs` + `Phase3TmpFontBaker.cs`
18. `Phase2ProgressionAndPartyTests.cs` → `Phase2ProgressionTests.cs` + `Phase2PartyAndCombatTests.cs`

### 6. 테스트 100% ALL PASS + CI 자동 테스트 + Android IL2CPP ARM64 빌드
- 기존 실패하던 레거시 Domain 테스트 5건 및 구형 View 테스트(`WizardStaffPlacementTests.cs`) 전면 수정
- 신규 Phase 4 단위 테스트 26종 추가:
  - [`Phase4SpatialAndSessionTests.cs`](file:///k:/unityprojects/shoot1/shoot1/Assets/tests/HappyShoot.Domain.Tests/Phase4SpatialAndSessionTests.cs) (13종)
  - [`Phase4DomainCombatTests.cs`](file:///k:/unityprojects/shoot1/shoot1/Assets/tests/HappyShoot.Domain.Tests/Phase4DomainCombatTests.cs) (13종)
- [`BuildScript.cs`](file:///k:/unityprojects/shoot1/shoot1/Assets/Editor/BuildScript.cs): Android `ScriptingImplementation.IL2CPP` + `AndroidArchitecture.ARM64` 강제 적용 및 `0.8.0` / `versionCode 2` 로그 검증
- [`.github/workflows/ci-tests.yml`](file:///k:/unityprojects/shoot1/shoot1/.github/workflows/ci-tests.yml) 신설 & [`.github/workflows/build.yml`](file:///k:/unityprojects/shoot1/shoot1/.github/workflows/build.yml) Unity `6000.7.1f1` Windows + Android (`apk`/`aab`) 자동 빌드·릴리스 업그레이드

### 7. 보너스 업그레이드 3종
- **보너스 ①**: `SpatialGrid2D` 내부 `Stack<List<T>>` 버킷 풀 (cap 512) + O(1) 스왑-백
- **보너스 ②**: [`PerformanceDiagnosticsHudView.cs`](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.View/UI/PerformanceDiagnosticsHudView.cs) (`#if UNITY_EDITOR || DEVELOPMENT_BUILD`, Zero Blur, `UiLayer.System`, `F3` 토글, 0.25초 주기 `TMP_Text.SetText` 기반 FPS/ms, GC Heap MB, 활성 몬스터, `MonsterGrid.OccupiedCellCount`, 보석, 투사체, Act/Mode 실시간 진단)
- **보너스 ③**: 라이선스 불필요 ~30초 초고속 PR CI ([`scripts/ci_run_domain_tests.ps1`](file:///k:/unityprojects/shoot1/shoot1/scripts/ci_run_domain_tests.ps1), [`scripts/ci_run_domain_tests.sh`](file:///k:/unityprojects/shoot1/shoot1/scripts/ci_run_domain_tests.sh)) — 정적 가드레일(500줄 제한·View 전투 누수 0·Blur UI 0) + Pure C# Domain 전체 NUnit 스위트 자동 검증

---

## ✅ 완료 검증 기준
1. `scripts/ci_run_domain_tests.ps1`: 정적 가드레일 3종 PASS + Domain NUnit **260/260 PASS**
2. Unity `6000.7.1f1` EditMode Test Runner: **275/275 ALL PASS (FAILED 0, SKIPPED 0)** & `.meta` 무결성 0에러
3. 로컬 Android Release IL2CPP ARM64 APK 빌드 (`Builds/Android/HappyShoot.apk`) 성공
4. 전 `.cs` 파일 500줄 이하, Zero Blur UI, 0-GC HUD `Update()` 확인
