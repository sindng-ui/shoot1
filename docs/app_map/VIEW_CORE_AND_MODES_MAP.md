# 🧭 HappyShoot View Core, Modes, Rigs & Bosses Map (`VIEW_CORE_AND_MODES_MAP`)

> [← 전체 지도 (`APP_MAP.md`)](../../APP_MAP.md) · 관련 맵: [Domain Core](DOMAIN_CORE_MAP.md) · [View VFX & Assets](VIEW_VFX_AUDIO_ASSETS_MAP.md) · [View UI & Sandbox](VIEW_UI_AND_SANDBOX_MAP.md)

> **경로**: `Assets/src/HappyShoot.View/{Bootstrap,Flow,Modes,Hub,Bastion,SideScroll,Player,CharacterMotion,Companion,Monsters,Save}`  
> **범위**: 부트스트랩·`GameFlowDirector` 9모드 오케스트레이션·허브/요새/마차/횡스크롤·영웅/동료 리그 전략·몬스터 & 7종 보스 패턴 디스패처

---

## 1. Bootstrap, DI Flow & 9 `IGameModeController`

| 파일명 | 핵심 클래스 | 요약 |
| :--- | :--- | :--- |
| `Bootstrap/GameBootstrap.cs` + `SystemsFactory` + `UiFactory` + `CampaignFactory` + `LevelDesignFactory` | `GameBootstrap`, `BootstrappedSystems` | 단일 진입점(5분할 <= 500줄). `SkillFieldSimulation` + 4종 통합 VFX + `BossPatternDispatcher` + `GameRuntimeContext` + `GameFlowDirector` 일괄 조립 |
| `Bootstrap/SkillRegistryHelper.cs`, `ExpeditionPartyBuilder.cs` | `SkillRegistryHelper`, `ExpeditionPartyBuilder` | `SkillIds` 기반 스킬/패시브/**11대 진화(`FrostNova`·`BlizzardNova`·`SolarWheel` 포함, `PassiveIgnition` 시너지 연결)** 등록 & 리더별 시작 스킬 원정대 빌더 |
| `Save/FileUnifiedSaveStorage.cs` | `FileUnifiedSaveStorage` | `.tmp → .bak → replace` 원자적 파일 세이브 + 구 PlayerPrefs 자동 마이그레이션 |
| `Flow/GameRuntimeContext.cs`, `IGameModeController.cs`, `GameFlowDirector.cs`, `Phase19RunCoordinator.cs`, `LevelDesign/AscensionRuntimeApplier.cs`, `LevelDesign/StrategicEventWorldView.cs` | `GameRuntimeContext`, `IGameModeController`, `GameFlowDirector`, `Phase19RunCoordinator`, `AscensionRuntimeApplier`, `StrategicEventWorldView` | **Stage 3/5 · Phase 14 · Phase 18~19 (비-싱글톤)**: 9개 모드 O(1) 단일 `Tick(dt)` + `SkillFieldSimulation.Tick`, 0-리로드 `ReturnToHub()`, Act 2~4 스타터 드래프트, 전략 이벤트 월드 오브젝트 뷰, **Phase 19 재앙 1~10단 런타임 적용·Act별 보석 분포 동기화·도감 보너스/저장 플러시·재앙 클리어·시드 챌린지 정산** |

### 등록된 9개 `IGameModeController`
| 모드 | 컨트롤러 및 주요 보조 파일 | 핵심 기능 |
| :--- | :--- | :--- |
| **HubSanctuary** | `Hub/HubSanctuaryController.cs` + `SessionHelper`, `WorldVisualBuilder`, `CampNpcView`, `InteractableView`, `HudView`, `HudTopBarBuilder`, `PortalGateUiView`, `HubAscensionSectionBuilder`, `SquadLoadoutUiView`, `ExpeditionPreferences`, `CustomArtLoader`, `TerrainSpriteFactory`, `FacilitySpriteFactory` | 경계의 세계수 섬(시안 C 9종 PNG, 9-Slice HUD, 6목적지 포탈 + **Phase 19 전장별 보석 힌트·재앙 선택 섹션·무한 보석 축복·시드 챌린지 진입·확장 석단/`[B]` 도감 오픈**) |
| **Act1Survival** | `Modes/Act1SurvivalModeController.cs` | Act 1 웨이브·3페이즈 보스·**2026-12-29 `StageClear`/차원문 활성 시 스폰 즉시 억제·보스 3 안전망·안내 배너·`GemManager.TriggerScreenVacuum(null)` 자동 전리품 회수·`TryGetActiveDimensionPortalPosition` 0-GC 노출**·게스트 전사·전술 스쿼드 |
| **SideScroll** | `SideScroll/SideScrollModeController.cs` + `PlatformManager`, `BackgroundView`, `MonsterSpawner`, `DimensionPortalView`, `UnstableVoidCrystalView`, `SpeedBoostRingView`, `SideScrollGoldCoinView`, `DimensionalVoidCoreView` | 300m 횡스크롤 차원 회랑(**`DimensionPortalView` `SortingLayerHelper` `GroundDecalId`/`VfxProjectilesId`/`WorldUiId` 부유 안내 라벨 적용으로 VFX 매몰 방지**, 허브 단독 출격, `FindObjectsByType`/`Invoke` 0건, 5단 발판, 2목숨, 차원의 핵 보스) |
| **BastionDefense** | `Bastion/BastionDefenseController.cs` + `ArcaneCoreView`, `AuraRingView`, `HealthBarView`, `SpriteFactory`, `WarningVignetteView` | Act 2 120초 요새 수호, 3공전 포탑, 5.5m 오라 버프, 슈퍼노바 전환 |
| **CarriageEscape** | `Bastion/RailShooterEscapeController.cs` + `DimensionalCarriageView`, `SpriteHelper`, `CarriageEscapeProgressBarView` | Act 2 45초 레일슈터 마차 탈출 피날레 |
| **Act3Volcano** | `Modes/Act3VolcanoModeController.cs` | **Phase 18 Act 3 4.5분 3페이즈 풀 확장**(0/90/180s · 115s 중간보스 「마그마 콜로서스」 · 240s 이그니스 · 냉각 수정 용암 면역 · 화산재 폭풍) |
| **Act4VoidCitadel** | `Modes/Act4VoidCitadelModeController.cs` | **Phase 18 Act 4 5.0분 3페이즈 풀 확장**(0/100/200s · 130s 중간보스 「공허 집행관」 · 265s 오블리비온 · 차원 안정기 균열 약화 · 공허 일식) |
| **EndlessSurvival** | `Modes/EndlessModeController.cs` + `UI/EndlessHudView.cs` + `UI/EndlessMutatorDraftUiView.cs` | 무한 생존(30s 웨이브/60s 5보스 러시 + **Phase 18 매 5웨이브 3택 1 변이 드래프트 8종** + 전술 스쿼드) |
| **Sandbox** | `Modes/SandboxModeController.cs` | 훈련 허수아비 5기 & 실시간 스킬 튜닝 샌드박스 |

---

## 2. Player, Rig Strategy Pattern & Companions

| 영역 | 주요 파일 | 요약 |
| :--- | :--- | :--- |
| **Player** | `Player/PlayerView.cs`, `PlayerInputHandler.cs`, `PlayerDashController.cs`, `PlayerDashGhostTrail.cs`, `PlayerDashChargeIndicatorView.cs`, `PlayerHitFeedbackView.cs`, `PlayerHealthBarView.cs`, `WizardWeaponPlacementHelper.cs`, `Projectiles/OrbitingBladeView.cs`, `Projectiles/EnemyProjectileManagerView.cs` | **Stage 5 · Phase 15**: 통합 `SkillVisualTriggerEvent` 단일 구독, 대시 탄막 소거, **태양륜(`SolarWheel`) 황금 6검날 비주얼 & `SolarWheelInterceptPulseEvent` 적 탄막 1발 자동 요격** |
| **Rig Strategy** | `CharacterMotion/HeroCharacterRigView.cs`, `IHeroCombatChoreographer.cs`, `WarriorRigStrategy.cs`, `RangerRigStrategy.cs`, `WizardRigStrategy.cs` | **Stage 5B**: `HeroRigStrategyRegistry` + 3클래스 전략 분리(부착물/전투 안무 격리, 불변 자식 계층 `BodyVisual`/`BlobShadow`/`WeaponPivot/WeaponVisual` 유지) |
| **Choreography & Parts** | `Warrior/Wizard/RangerCombatChoreographer.cs`, `ProceduralSlashRibbonMesh.cs`, `HeroPartSpriteCatalog.cs`, `HeroDualHandRigController.cs`, `HeroLocomotionAndFlipAnimator.cs`, `CharacterMotionPose.cs` | 4박자 안무, 0-GC 커브드 검기 리본(고정 44버텍스 버퍼·조건부 인덱스 업로드·1프레임 잔상 차단), `Atlas_Characters` 76종 0-GC 파츠 캐시, 2.5D 페이퍼 플립 |
| **Stage C~E Polish** | `HeroStageCCharmBundle.cs`, `HeroSecondaryPhysics.cs`, `HeroEyeExpressionView.cs`, `HeroClassDashChoreographer.cs`, `HeroIdleCharmController.cs`, `HeroStageDEVisualCoordinator.cs`, `HeroVisualEvolutionController.cs`, `ElementalWeaponInfusionView.cs`, `HeroChibiShaderController.cs`, `HeroDynamicShadowView.cs`, `HeroStageDActionAnimator.cs`, `PartyTagInChoreographer.cs`, `PartyTacticsAndCeremonyView.cs` | 2중 Verlet 망토/모자, 발광 눈 5표정, 3색 대시, 진화 오라/공전 룬, 원소 무기 전이, **`HeroChibiUnlit` MPB(통합 월드 피벗 `_ShearPivotWS` 동기화·전단 스무딩·정지 시 0-쓰기)**, 태그-인 강림/승리 세리머니 + **Phase 15 `TrinityBurstExecutedEvent` 3색 충격파·Dramatic 히트스톱·줌펀치** |
| **Companions & Party** | `Companion/CompanionManagerView.cs`, `CompanionView.cs`, `CompanionLocomotionHelper.cs`, `CompanionSkillExecutor.cs`, `CompanionSpeechBubbleView.cs`, `HeroCombatBanterController.cs`, `PartySwitchController.cs` | **Stage 5 · Phase 15 · 2026-12-29 이동 안정화**: 글레이브 귀환 연동, 10Hz 타겟 스캔, **0-GC `CompanionLocomotionHelper`(전사 근접 추격 `1.65/1.25m` 히스테리시스·O(1) 리더/동료 대열 분리·부드러운 가감속 램핑·수직 이동 X축 플립 데드존·18m 워프 `Entity.Position` 즉시 동기화)**, 3영웅 밴터, `1/2/3/Tab/LB/RB` 교대 + **`TrinityBurstSystem`·`FeverGaugeSystem` 연동(신규 싱글톤 0개)** |

---

## 3. Monsters & 9-Boss Pattern Dispatcher

| 파일명 | 핵심 클래스 | 요약 |
| :--- | :--- | :--- |
| `Monsters/MonsterSpawnerView.cs`, `MonsterTacticalHazardView.cs`, `MonsterSquadSpawnHelper.cs` | `MonsterSpawnerView`, `MonsterTacticalHazardView`, `MonsterSquadSpawnHelper` | 1,200슬롯 풀 + `SpatialGrid2D` + `SpawnBossVariant` + 24슬롯 Zero-Blur 해저드 뷰 + 전 Act 공용 스쿼드 스폰 헬퍼 |
| `Monsters/MonsterView.cs`, `MonsterVisualPresetHelper.cs`, `MonsterMotionChoreographer.cs`, `MonsterEliteAffixVisual.cs`, `MonsterDeathFxManagerView.cs`, `MonsterTrainingDummyHelper.cs` | `MonsterView`, `MonsterVisualPresetHelper`, `MonsterMotionChoreographer`, `MonsterEliteAffixVisual` | SRP Batcher 프리셋 플래시, 120+ 군집 LOD, 아키타입 6분기 모션, 6종 엘리트 비주얼, **Phase 17 Variant 스케일/틴트 & 그로기 황금 펄스** |
| `Monsters/MonsterRangedDispatchHelper.cs`, `MonsterRangedTelegraphVisual.cs`, `MonsterScalingCalculator.cs`, `BossSpawnCoordinator.cs` | `MonsterRangedDispatchHelper`, `MonsterRangedTelegraphVisual`, `MonsterScalingCalculator`, `BossSpawnCoordinator` | `RangedAttackProfile` 0-switch + `FireDeathShardBurst` + 전조 텔레그래프 + `DifficultyCurveResolver` 브리지 + **보스 1·2·3 사망 안전망(`onBoss3FailsafeDefeated`) & 차원문 `3.0m` 오프셋** |
| `Monsters/IBossPatternController.cs`, `BossPatternDispatcher.cs` | `IBossPatternController`, `IBossVariantPatternController`, `BossPatternDispatcher` | **Stage 4 · Phase 17 (비-싱글톤, 0-GC)**: 29슬롯 보스 레지스트리 + **ISP `IBossVariantPatternController` 우선 디스패치** |
| `GoblinKingPatternController.cs`, `DragonFiendPatternController.cs`, `MidBossPatternController.cs`, `Act1ClassicBossPatternController.cs`, `ArchLichPatternController.cs`, `BalthazarBossPatternController.cs`, `IgnisBossPatternController.cs`, `OblivionBossPatternController.cs` | 8개 컨트롤러(9/9 보스) | **Phase 17 전 9보스 3페이즈·그로기 정지 완성**: 고블린 킹(점프 슬램/황금 폭탄), 드래곤 핀드(브레스/활공 차단 카운터), 마그마 콜로서스, 공허 집행관, 아크리치, 발타자르(몸빵 브레이크), 이그니스, 오블리비온 |
| `Projectiles/BossHazardZoneManagerView.cs`, `BossLaserBeamManagerView.cs` | `BossHazardZoneManagerView`, `BossLaserBeamManagerView` | 보스 마그마 장판(1.2s 전조→2.0s) 및 레이저 빔 0-GC 풀링 |
