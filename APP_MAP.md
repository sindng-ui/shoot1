# 🗺️ HappyShoot Application Map (APP_MAP)

> **프로젝트 개요**: Pure C# Domain Layer와 Unity Presentation Layer가 완벽히 분리된 고성능 2D 탑다운 Survivors-like 액션 슈팅 게임

---

## 🏛️ 아키텍처 구조 (Clean Architecture)

```mermaid
graph TD
    subgraph Unity Presentation [HappyShoot.View]
        GB[GameBootstrap] --> BGM[BackgroundManager & 3x3 Infinite Grid]
        GB --> HUD[InGameHudView]
        HUD --> PDV[PlayerDamageVignetteView]
        GB --> BB[BossHealthBarView]
        GB --> TCM[TreasureChestManagerView]
        GB --> TCP[TreasureChestPopupView]
        GB --> OBV[OrbitingBladeView]
        GB --> MSU[MetaShopUiView (Restored Expedition Upgrades)]
        GB --> FSS[FileUnifiedSaveStorage (.tmp -> .bak Atomic Save)]
        GB --> EPB[ExpeditionPartyBuilder (3-Hero Party Bootstrap)]
        GB --> PSC[PartySwitchController (1/2/3, Tab, LB/RB)]
        HUD --> PHV[PartyHudView (3-Hero Portraits & Tag-In Banner)]
        GB --> PHB[PlayerHealthBarView]
        GB --> PM[PauseMenuUiView]
        GB --> GOR[GameOverResultUiView]
        GB --> SVU[StageVictoryUiView]
        GB --> CUP[CompanionUnlockPopupView]
        SVU --> CUP
        GB --> SV[SoundManagerView (AudioMixer 4-Bus, AudioPackCatalog, 32+4 Pool, Tension Audio)]
        SV --> BGMP[BgmCrossfadePlayer (Dual-Source Equal-Power Crossfade)]
        GB --> PAH[ProceduralAudioHelper]
        GB --> TSM[TimeScaleManager (Pause Stack, HitStop & SlowMotion Coordinator)]
        GB --> SWM[ShockwaveDistortionManagerView & URP ShockwaveDistortionRendererFeature (Zero-Blur 1-Pass UV Swap)]
        GB --> HIP[HitImpactParticleManagerView (96-Slot Directional Sparks)]
        GB --> CLD[CorpseLaunchAndDecalView (24 Corpse Launch + 32 Ground Decals)]
        GB --> MTV[MuzzleAndTracerVfxView (24 Muzzle Flashes + 32 Arrow Tracers)]
        GB --> UCM[UiCanvasManager (4-Tier Master Overlay: Hud/Popup/Overlay/System + Notch Guide)]
        UCM --> SAF[SafeAreaFitter (0-GC Screen.safeArea + Sim Presets)]
        UCM --> UTF[UiTextFactory & UiIconProvider/UiIconRichText (TMP KR SDF + 52 Sprite Icons)]
        UCM --> IDPH[InputDevicePromptHelper (PC Keyboard/Mouse <-> Mobile Touch Auto-Switch)]
        UCM --> UZGF[UiZeroGcFormatHelper & NonDrawingGraphic (0-GC HUD + 0-Overdraw Touch Zones)]
        UCM --> PDHUD[PerformanceDiagnosticsHudView (Dev/Editor F3 Zero-Blur Telemetry)]
        GB --> VOP[ViewObjectPool (PooledActiveList O(1) Stack + Swap-Back)]
        GB --> OTV[OnboardingTutorialUiView (Non-Blocking 30s 4-Step Tutorial)]
        GB --> ATM[AttackTelegraphManagerView (0-GC Circle/Line/Cone Pools)]
        GB --> SLH[SortingLayerHelper (6-Tier Layers & 5cm Y-Sorting)]
        GB --> SAP[SpriteAtlasProvider & ArtPackCatalogAsset (4x SpriteAtlas v2)]
        GB --> HFM[HitFlashMaterialHelper & SpriteUnlitHitFlash.shader (URP HLSL SRP-Batcher 0-GC)]
        GB --> PV[PlayerView & HeroCharacterRigView]
        PV --> PHF[PlayerHitFeedbackView]
        PV --> PDC[PlayerDashController & GhostTrail]
        PV --> DCI[PlayerDashChargeIndicatorView]
        HUD --> MDTZ[MobileDashTouchZoneView]
        GB --> MV[MonsterSpawnerView]
        MV --> SVU
        GB --> PJV[ProjectileManagerView]
        GB --> MSMV[MagicSkillManagerView]
        GB --> MSV[MeteorStrikeManagerView]
        GB --> BZM[BlizzardManagerView (Decal, Vortex On/Off, Icicles, SideScroll Decal Suppression)]
        GB --> GCM[GlacialCataclysmManagerView (Evolved: Pull, Giant Spike, Shatter, SideScroll Decal Suppression)]
        GCM --> GCSF[GlacialCataclysmShatterFxView (Flash, Shockwave Ring, 16 Shards)]
        GB --> GV[GemManagerView]
        GV --> VOV[VacuumOrbView (Screen Magnet Orb)]
        VOV --> VOSF[VacuumOrbSpriteFactory (Procedural Visuals)]
        GV --> VBTV[VacuumBannerTextView (Impact Text Popup)]
        GB --> DTV[DamageTextManagerView]
        GB --> LV[LevelUpUiView]
        GB --> EV[EvolutionPopupView]
        GB --> STU[SkillTuningUiView]
        STU --> STCSC[SkillTuningCharacterScaleConfigurator]
        STU --> STWSC[SkillTuningWizardStaffConfigurator (8-Direction Precision Staff Tuning)]
        STU --> STMHEC[SkillTuningMagicHitEffectConfigurator]
        STU --> STUSC[SkillTuningUiScaleConfigurator]
        STU --> STMC[SkillTuningMagnetConfigurator (Vacuum Drop Rate)]
        STU --> STGJ[SkillTuningGameJuiceConfigurator (Game Juice Lab 4-Presets + 23 Controls)]
        STU --> STML[SkillTuningMotionLabConfigurator (Motion Lab 8-Dir Turntable + SlowMo + 29 Controls)]
        STU --> STPH[SkillTuningPersistenceHelper (Save & Load)]
        STU --> STRC[SkillTuningResetController (Data Reset)]
        GB --> DSU[DevSkillSelectorUiView]
        GB --> CSU[CharacterSelectUiView (Act 1/2 Launch, Starting Leader Select, MetaShop)]
        CSU --> SSS[StartSkillSelectorView]
        CSU --> CSP[CompanionSelectPreviewHelper (Clickable Leader Cards)]
        CSU --> MFV[MagicForgeUiView (Modal + Gem Exchange)]
        MFV --> RTV[RuneInscriptionTabView (3-Class Tabs, Lv.10 Cap)]
        GB --> CM[CompanionManagerView (Warrior, Ranger & Wizard AI)]
        CM --> CV[CompanionView & HeroCharacterRigView (4-Beat Shared Rig)]
        CV --> CSBV[CompanionSpeechBubbleView (Overhead Tactical Speech Popups)]
        HUD --> CTBV[CompanionTacticsButtonView (One-touch Stance Toggle & 'T' Key)]
        GB --> SSM[SideScrollModeController & Parallax View]
        SSM --> SPM[SideScrollPlatformManager (Variable Heights & Chasm)]
        MV --> DPV[DimensionPortalView (3rd Clear Portal)]
        DPV --> SSM
        SSM --> SVU
        CRSL[CustomResourceSpriteLoader (Gems/Coin/Portal)] -.-> DPV
        CRSL -.-> GV
        GB --> STV[SkillTreeUiView (3-Class 54-Node Arcane Dial & Exchange)]
        GB --> IGC[InGameGemCounterHudView (Gold & 3-Gems)]
        GB --> TJV[TouchJoystickView (Mobile Floating)]
        GB --> BDC[BastionDefenseController (Act 2 120s Dynamic Timeline, Energy Harvesting & Supernova Transition)]
        BDC --> ACV[ArcaneCoreView (Central Bastion Crystal, 3 Orbiting Turrets, 10m Supernova Shockwave VFX)]
        ACV --> AARV[ArcaneCoreAuraRingView (5m Rotating Guardian Aura)]
        ACV --> ACHB[ArcaneCoreHealthBarView (HP + Purple Supernova Mana Gauge & 100% Blink Alert)]
        HUD --> ACWV[ArcaneCoreWarningVignetteView (Core HP < 30% Warning Siren 0-GC Radial Glow)]
        GB --> RSEC[RailShooterEscapeController (Moving Rail-Shooter Escape Finale)]
        GB --> P5F[GameBootstrapPhase5Factory (Reactions/FieldObjects/Meter/Achievements/Endless/Act3-4)]
        P5F --> ERV[ElementalReactionVfxManagerView (Melt/Overload/Superconduct/Resonance)]
        P5F --> FOMV[FieldObjectManagerView (Barrel/Shrine/Pylon/Obelisk O(1) Pool)]
        P5F --> BBNV[BattleBannerNotificationView (0-GC SafeArea Overlay Banner)]
        P5F --> AUI[AchievementToastView & AchievementDialogUiView (15 Milestones)]
        P5F --> EMC[EndlessModeController & EndlessHudView (Wave/5-Boss Rush)]
        P5F --> A34C[Act3Act4CampaignController (Volcano Ignis & Void Oblivion)]
        SVU --> DMP[DamageMeterPanelView (Top 6 Skills, Hero Split, MVP & Titles)]
        GOR --> DMP
        CSU --> MMAS[MainMenuActSelectorHelper (Act 1-4 / Endless / Achievements)]
        BDC -.->|120s Supernova Wipeout| RSEC
        RSEC --> DCV[DimensionalCarriageView (Animated Wheels, Rumble, Hero Mount)]
        DCV --> DCSH[DimensionalCarriageSpriteHelper (32x24 Chassis, 12x12 Wheels, SpeedLines)]
        HUD --> CEPB[CarriageEscapeProgressBarView (Timeline Progress % & Carriage HP)]
        RSEC --> SVU
    end

    subgraph Event & Decoupling
        EB[EventBus]
    end

    subgraph Pure C# Domain [HappyShoot.Domain]
        GSE[GameSessionEntity (Act/Mode State Machine & 0-GC Time Format)]
        EP[ExpeditionParty (3-Hero Leader Switching, Tag-In & 3s Synergy)]
        PE[PlayerEntity & Passives]
        CE[CompanionEntity (Warrior/Ranger/Wizard) & CompanionTacticsMode]
        ACE[ArcaneCoreEntity (HP 3000, Armor 12, Aura 5.5m, Supernova Energy Gauge 0~1.0, TryReleaseSupernova, ForceSupernova)]
        DCE[DimensionalCarriageEntity (HP 3000, Armor 10, Progress 45s)]
        ME[MonsterEntity & Status Effects & Damped Knockback/Poise/Bowling]
        BDEF[MonsterDefinition: Dread Juggernaut, Berserk Balthazar & Pursuit Gargoyle]
        MS[MonsterSpawner]
        TCE[TreasureChestEntity]
        TCMgr[TreasureChestManager]
        GMgr[GemManager & VacuumOrbEntity]
        MSM[MetaShopManager (Shared Unified Gold Wallet)]
        USM[UnifiedSaveManager & UnifiedSaveData (Schema v2)]
        STMgr[SkillTreeManager (54 Nodes & 200G->Gem Exchange)]
        EAP[ElementalAwakeningProcessor (36 Elemental Nodes, 0-GC)]
        RNM[RuneManager (12 Runes, Lv.10 Cap, Evo Fallback)]
        RNMOD[RuneModifiers (Zero-Alloc Struct)]
        CHR[CombatHitResolver (Central Crit/Pierce/Leech/Chain/Detonate/HitWeight Pipeline)]
        GJC[GameJuiceConfig & HitWeightClassifier (4-Preset Game Juice Runtime)]
        DCR[7x Pure C# Combat Resolvers (Skill/Companion/Bastion/Timeline/EnemyProj/Boss/SideScroll)]
        ERR[ElementalReactionResolver (Melt/Overload/Superconduct + Tag Resonance)]
        CRR[CompanionRoleResolver (Tank Taunt/Aegis, DPS Mark/Execute, Support Surge/Prime)]
        FOM[FieldObjectManager (16-Slot Pool: Barrel/Shrine/Pylon/Obelisk)]
        DMT[DamageMeterTracker (0-GC Skill/Hero/Reaction/MVP Analytics)]
        ACHM[AchievementManager & Registry (15 Milestones, Unified Wallet)]
        A34S[EndlessModeSimulation, Act3VolcanoSimulation & Act4VoidSimulation]
        FSD[ForgeSaveData]
        SG[SpatialGrid2D (O(1) Bucket Pool cap 512, Empty-Cell Pruning & Swap-Back)]
        CS[CompositeSkill]
        LS[LevelSystem]
        LUQ[LevelUpQueue (Lossless Multi-Level-Up FIFO)]
        OTT[OnboardingTutorialTracker (4-Step 30s State Machine)]
        SAC[SafeAreaCalculator (Pure C# Normalized SafeArea & Notch Presets)]
        SRM[SkillRewardManager]
        SEM[SkillEvolutionManager]
        WTM[WaveTimelineManager]
        SCR[SkillConfigRepository]
    end

    Unity Presentation -->|Observe Events / Bind| Pure C# Domain
    Pure C# Domain -->|Publish Events| EB
    EB -->|Notify| Unity Presentation
```

---

## 📂 대분류 서브 문서 맵 (Sub Maps)

`APP_MAP.md`의 세부 파일 및 컴포넌트 명세는 아래 3대 핵심 서브 문서로 모듈화되어 관리됩니다. 세부 항목 조회를 원하실 경우 각 링크를 클릭해 주십시오.

| 레이어 | 서브 문서 링크 | 주요 관리 내용 |
| :--- | :--- | :--- |
| **🌐 Domain Layer** | [**`docs/app_map/DOMAIN_MAP.md`**](file:///k:/unityprojects/shoot1/shoot1/docs/app_map/DOMAIN_MAP.md) | • **3단계 성능·안정화 완료 (`2026-12-23`)**: `EventBus` 0-GC 재진입 지연 압축 가드, `MonsterSpawner`/`ProjectileManager`(256 상한) O(1) swap-back, `ElementalAwakeningProcessor` 0.25s 미스 백오프, `MonsterDefinition` 정적/튜닝 캐시, `PlayerEntity.IsActiveFieldLeader` 오프필드 해동 가드, 스킬·동료 리졸버 0-GC 버퍼 재사용 + **1·2단계**: `GameSessionEntity` 연속 출격 정산 워터마크, `DamageTextManager` 64 상한·예산, `GemManager` O(1) swap-back, `OrbitingBladesEffect` 0-GC 타임스탬프<br>• **Phase 7 Stage A~F 완료 (`v1.0.0`, 2026-12-23)**: **`AppVersion v1.0.0`, `MonsterStageFMotionMath.cs` (6대 몬스터/보스 아키타입 모션·경고·그림자 분리), `HeroStageEShaderMath.cs`, `HeroStageDPartyMath.cs`, `HeroStageCMotionMath.cs` (`VerletChain4Solver`, `HeroExpressionResolver`), `HeroWeaponVisualTier.cs`, `MotionEvents.cs`, `CharacterMotionConfig.cs` (Stage A~F 전체 설정), `CooldownTrigger.RemainingSeconds`, `CompositeSkill` 0ms 선행 예비동작, `CompanionSkillInstance.TryConsumeAnticipation`**<br>• **타격감(Game Juice) 대격변 (Phase 6, `v0.9.5`)**: `GameJuiceConfigData`/`GameJuiceRuntime`/`HitWeightClassifier`, `MonsterEntity.PhysicsAndPoise`, `MonsterDamagedEvent`/`MonsterDiedEvent`, `DamageTextEntity`, `GameSettings`<br>• **차별화 콘텐츠 & Act 3~4 확장 (Phase 5, `v0.9.0`)**: `ElementalReactionResolver`, `CompanionRoleResolver`, `FieldObjectManager`, `DamageMeterTracker`, `AchievementManager`, `EndlessModeSimulation`, `Act3VolcanoSimulation`, `Act4VoidSimulation`, `UnifiedSaveData` Schema v3<br>• **아키텍처·성장·UI (Phase 2~4)**: 7대 Combat Resolvers, `SpatialGrid2D` 내부 버킷 풀, `ExpeditionParty`, `UnifiedSaveManager`, `CombatHitResolver`, `RuneManager` |
| **🎮 Presentation Layer** | [**`docs/app_map/VIEW_MAP.md`**](file:///k:/unityprojects/shoot1/shoot1/docs/app_map/VIEW_MAP.md) | • **3단계 성능·셰이더·회귀 완료 (`2026-12-23`)**: `SpriteUnlitHitFlash`/`HeroChibiUnlit` URP HLSL(`Core2D.hlsl`+`UnityPerMaterial`+mip0 림) 전환, 미사용 `DamageTextOutline.shader` 제거, `ShockwaveDistortionRendererFeature` 1-Pass `cameraColor` 스왑, 44개 파일 123개소 `Texture2D.Apply(false, true)` 전환, Native 누수 정리, `SlashHitVfx` DoT 필터, `ProceduralSlashRibbonMesh` 단일 GPU 업로드, `CompanionView` 10Hz 타게팅+0-클로저, `MonsterSpawnerView` `cellSize=3.5f`, `Motion Lab` 슬로우모션/프리뷰 격리, `PlayerDashController.CancelDash`, `LevelUpUiView` 모달 가드, 싱글톤 `OnDestroy`·`SpeedBoostRing` 원복·메인메뉴/리셋 수정 + **1·2단계**: `NonDrawingGraphic`, HUD Sub-Canvas·Overdraw 0%, MPB 배칭 복구, 0-GC 파츠 캐시, 몬스터 오프스크린 컬링, 정지 젬 스킵, 태그-인 Post-Sync·보스/마차/사이드스크롤 복구<br>• **Phase 7 Stage A~F 캐릭터·몬스터 모션 대격변 완료 (`v1.0.0`, 2026-12-23)**: **`MonsterMotionChoreographer`, `SkillTuningMotionLabConfigurator`** + Stage A~E `HeroChibiUnlit.shader` + `HeroChibiShaderController`, `HeroDynamicShadowView`, `HeroStageDEVisualCoordinator`, `BackgroundAmbientDustView.ApplyWindImpulse`, `ImpactCutLineVfxView`, `PartyTagInChoreographer`, `PartyTacticsAndCeremonyView`, `HeroVisualEvolutionController`, `ElementalWeaponInfusionView`, `HeroStageCCharmBundle`, `HeroSecondaryPhysics`, `HeroEyeExpressionView`, `HeroClassDashChoreographer`, `HeroIdleCharmController`, `FootstepDustPoolView`, `MainMenuHeroPreviewAnimator`, `HeroPartSpriteCatalog`, `HeroDualHandRigController`, `HeroCharacterRigView`, `Warrior`/`Wizard`/`RangerCombatChoreographer`, `ProceduralSlashRibbonMesh`<br>• **타격감(Game Juice) 대격변 뷰 (Phase 6, `v0.9.5`)**: `ShockwaveDistortionRendererFeature` + `ShockwaveDistortionManagerView`, `MonsterView`, `HitImpactParticleManagerView`, `CorpseLaunchAndDecalView`, `MuzzleAndTracerVfxView`, `TimeScaleManager`/`HitStopManager`, `SkillTuningGameJuiceConfigurator`<br>• **Phase 1~5 뷰**: Phase 5 반응/필드오브젝트/딜미터기/Act 3~4, Phase 4 O(1) 풀링·0-GC HUD, Phase 3 TMP SDF·SafeArea·52아이콘, Phase 1~2 오디오/아틀라스/파티 |
| **🗺️ Roadmap & Design** | [**`docs/PLAN_PHASE7_CHARACTER_MOTION_OVERHAUL.md`**](file:///k:/unityprojects/shoot1/shoot1/docs/PLAN_PHASE7_CHARACTER_MOTION_OVERHAUL.md)<br>[**`docs/PLAN_PHASE6_GAME_JUICE_OVERHAUL.md`**](file:///k:/unityprojects/shoot1/shoot1/docs/PLAN_PHASE6_GAME_JUICE_OVERHAUL.md)<br>[**`docs/PLAN_MASTER_UPGRADE_ROADMAP.md`**](file:///k:/unityprojects/shoot1/shoot1/docs/PLAN_MASTER_UPGRADE_ROADMAP.md)<br>[**`docs/PLAN_PHASE5_CONTENT_AND_EXPANSION.md`**](file:///k:/unityprojects/shoot1/shoot1/docs/PLAN_PHASE5_CONTENT_AND_EXPANSION.md)<br>[**`docs/PLAN_PHASE4_ARCHITECTURE_AND_PERF.md`**](file:///k:/unityprojects/shoot1/shoot1/docs/PLAN_PHASE4_ARCHITECTURE_AND_PERF.md)<br>[**`docs/PLAN_PHASE3_UI_UX_AND_MOBILE.md`**](file:///k:/unityprojects/shoot1/shoot1/docs/PLAN_PHASE3_UI_UX_AND_MOBILE.md)<br>[**`docs/PLAN_PHASE2_PROGRESSION_AND_PARTY.md`**](file:///k:/unityprojects/shoot1/shoot1/docs/PLAN_PHASE2_PROGRESSION_AND_PARTY.md)<br>[**`docs/PLAN_PHASE1_GAMEFEEL_AND_ASSETS.md`**](file:///k:/unityprojects/shoot1/shoot1/docs/PLAN_PHASE1_GAMEFEEL_AND_ASSETS.md)<br>[**`docs/PLAN_PHASE0_STABILIZATION_AND_HYGIENE.md`**](file:///k:/unityprojects/shoot1/shoot1/docs/PLAN_PHASE0_STABILIZATION_AND_HYGIENE.md) | • **🏆 Phase 7 캐릭터 비주얼 & 모션 대격변: Stage A~F 풀 코스 완료 (`v1.0.0`, 2026-12-23)**<br>• **PC-First, Mobile-Ready Phase 0~7 전체 마스터 로드맵 100% 완주!** |
| **🧪 Tests & Pipeline** | [**`docs/app_map/TESTS_AND_TOOLS_MAP.md`**](file:///k:/unityprojects/shoot1/shoot1/docs/app_map/TESTS_AND_TOOLS_MAP.md)<br>[**`docs/TEST_RESULTS_STAGE3_OPTIMIZATION.txt`**](file:///k:/unityprojects/shoot1/shoot1/docs/TEST_RESULTS_STAGE3_OPTIMIZATION.txt)<br>[**`docs/TEST_RESULTS_PERF_AND_REGRESSION_FIX.txt`**](file:///k:/unityprojects/shoot1/shoot1/docs/TEST_RESULTS_PERF_AND_REGRESSION_FIX.txt)<br>[**`docs/TEST_RESULTS_PHASE7_STAGE_F.txt`**](file:///k:/unityprojects/shoot1/shoot1/docs/TEST_RESULTS_PHASE7_STAGE_F.txt)<br>[**`docs/TEST_RESULTS_PHASE7_STAGE_E.txt`**](file:///k:/unityprojects/shoot1/shoot1/docs/TEST_RESULTS_PHASE7_STAGE_E.txt)<br>[**`docs/TEST_RESULTS_PHASE7_STAGE_D.txt`**](file:///k:/unityprojects/shoot1/shoot1/docs/TEST_RESULTS_PHASE7_STAGE_D.txt)<br>[**`docs/TEST_RESULTS_PHASE7_STAGE_C.txt`**](file:///k:/unityprojects/shoot1/shoot1/docs/TEST_RESULTS_PHASE7_STAGE_C.txt)<br>[**`docs/TEST_RESULTS_PHASE7_STAGE_B.txt`**](file:///k:/unityprojects/shoot1/shoot1/docs/TEST_RESULTS_PHASE7_STAGE_B.txt)<br>[**`docs/TEST_RESULTS_PHASE7_STAGE_A.txt`**](file:///k:/unityprojects/shoot1/shoot1/docs/TEST_RESULTS_PHASE7_STAGE_A.txt)<br>[**`docs/TEST_RESULTS_PHASE6_GAME_JUICE.txt`**](file:///k:/unityprojects/shoot1/shoot1/docs/TEST_RESULTS_PHASE6_GAME_JUICE.txt)<br>[**`docs/TEST_RESULTS_PHASE5_CONTENT_AND_EXPANSION.txt`**](file:///k:/unityprojects/shoot1/shoot1/docs/TEST_RESULTS_PHASE5_CONTENT_AND_EXPANSION.txt)<br>[**`docs/TEST_RESULTS_PHASE4_ARCHITECTURE_AND_PERF.txt`**](file:///k:/unityprojects/shoot1/shoot1/docs/TEST_RESULTS_PHASE4_ARCHITECTURE_AND_PERF.txt)<br>[**`docs/TEST_RESULTS_PHASE3_UI_UX_AND_MOBILE.txt`**](file:///k:/unityprojects/shoot1/shoot1/docs/TEST_RESULTS_PHASE3_UI_UX_AND_MOBILE.txt)<br>[**`docs/TEST_RESULTS_PHASE2_PROGRESSION_AND_PARTY.txt`**](file:///k:/unityprojects/shoot1/shoot1/docs/TEST_RESULTS_PHASE2_PROGRESSION_AND_PARTY.txt)<br>[**`docs/TEST_RESULTS_PHASE1_GAMEFEEL_AND_ASSETS.txt`**](file:///k:/unityprojects/shoot1/shoot1/docs/TEST_RESULTS_PHASE1_GAMEFEEL_AND_ASSETS.txt) | • **최종 단위 테스트 & 1~3단계 성능/리그레션 검증 (`2026-12-23`)**: **Unity `6000.7.1f1` EditMode Test Runner 400/400 100% ALL PASS (FAILED 0, Domain 354 + View 46, 성능·회귀 자동 가드 17종 포함, URP HLSL 셰이더 컴파일 에러 0) + 전 `.cs` 파일 <= 500줄 + View 전투 누수 0 + Blur UI 0**<br>• **CI/CD & 빌드 파이프라인**: Fast-Track PR CI(`scripts/ci_run_domain_tests.ps1`/`.sh`), Windows + Android IL2CPP ARM64 자동 빌드 |

---

## 📌 문서 유지보수 규칙

> **개발자 작업 규칙**:
> 1. 신규 기능, UI 컴포넌트, 도메인 로직이 추가되거나 변경될 경우 해당 레이어의 서브 문서([`DOMAIN_MAP.md`](file:///k:/unityprojects/shoot1/shoot1/docs/app_map/DOMAIN_MAP.md), [`VIEW_MAP.md`](file:///k:/unityprojects/shoot1/shoot1/docs/app_map/VIEW_MAP.md), [`TESTS_AND_TOOLS_MAP.md`](file:///k:/unityprojects/shoot1/shoot1/docs/app_map/TESTS_AND_TOOLS_MAP.md))에 즉시 반영하고 사용자에게 보고합니다.
> 2. 최상위 아키텍처나 주요 레이어 간 흐름에 변경이 있을 경우 본 `APP_MAP.md`의 Mermaid 다이어그램 및 링크 인덱스를 갱신합니다.
