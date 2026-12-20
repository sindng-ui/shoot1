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
        GB --> MSU[MetaShopUiView]
        GB --> PHB[PlayerHealthBarView]
        GB --> PM[PauseMenuUiView]
        GB --> GOR[GameOverResultUiView]
        GB --> SVU[StageVictoryUiView]
        GB --> CUP[CompanionUnlockPopupView]
        SVU --> CUP
        GB --> SV[SoundManagerView (AudioMixer 4-Bus, AudioPackCatalog, 32+4 Pool, Tension Audio)]
        SV --> BGMP[BgmCrossfadePlayer (Dual-Source Equal-Power Crossfade)]
        GB --> PAH[ProceduralAudioHelper]
        GB --> TSM[TimeScaleManager (Pause Stack & HitStop Coordinator)]
        GB --> ATM[AttackTelegraphManagerView (0-GC Circle/Line/Cone Pools)]
        GB --> SLH[SortingLayerHelper (6-Tier Layers & 5cm Y-Sorting)]
        GB --> SAP[SpriteAtlasProvider & ArtPackCatalogAsset (4x SpriteAtlas v2)]
        GB --> HFM[HitFlashMaterialHelper & SpriteUnlitHitFlash.shader (LDR 0-GC)]
        GB --> PV[PlayerView]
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
        GB --> WV[WaveTimelineView]
        GB --> EV[EvolutionPopupView]
        GB --> STU[SkillTuningUiView]
        STU --> STCSC[SkillTuningCharacterScaleConfigurator]
        STU --> STWSC[SkillTuningWizardStaffConfigurator (8-Direction Precision Staff Tuning)]
        STU --> STMHEC[SkillTuningMagicHitEffectConfigurator]
        STU --> STUSC[SkillTuningUiScaleConfigurator]
        STU --> STMC[SkillTuningMagnetConfigurator (Vacuum Drop Rate)]
        STU --> STPH[SkillTuningPersistenceHelper (Save & Load)]
        STU --> STRC[SkillTuningResetController (Data Reset)]
        GB --> DSU[DevSkillSelectorUiView]
        GB --> CSU[CharacterSelectUiView (Act 1 Adventure & Act 2 Bastion Dual Launch Buttons)]
        CSU --> SSS[StartSkillSelectorView]
        CSU --> CSP[CompanionSelectPreviewHelper]
        CSU --> MFV[MagicForgeUiView (Modal)]
        MFV --> RTV[RuneInscriptionTabView]
        GB --> CM[CompanionManagerView]
        CM --> CV[CompanionView (Warrior & Ranger)]
        CV --> CSE[CompanionSlashEffect]
        CV --> CSBV[CompanionSpeechBubbleView (Overhead Tactical Speech Popups)]
        HUD --> CTBV[CompanionTacticsButtonView (One-touch Stance Toggle & 'T' Key)]
        GB --> SSM[SideScrollModeController & Parallax View]
        SSM --> SPM[SideScrollPlatformManager (Variable Heights & Chasm)]
        MV --> DPV[DimensionPortalView (3rd Clear Portal)]
        DPV --> SSM
        SSM --> SVU
        CRSL[CustomResourceSpriteLoader (Gems/Coin/Portal)] -.-> DPV
        CRSL -.-> GV
        GB --> STV[SkillTreeUiView (360° Arcane Dial)]
        GB --> IGC[InGameGemCounterHudView (Gold & 3-Gems)]
        GB --> TJV[TouchJoystickView (Mobile Floating)]
        GB --> BDC[BastionDefenseController (Act 2 120s Dynamic Timeline, Energy Harvesting & Supernova Transition)]
        BDC --> ACV[ArcaneCoreView (Central Bastion Crystal, 3 Orbiting Turrets, 10m Supernova Shockwave VFX)]
        ACV --> AARV[ArcaneCoreAuraRingView (5m Rotating Guardian Aura)]
        ACV --> ACHB[ArcaneCoreHealthBarView (HP + Purple Supernova Mana Gauge & 100% Blink Alert)]
        HUD --> ACWV[ArcaneCoreWarningVignetteView (Core HP < 30% Warning Siren 0-GC Radial Glow)]
        GB --> RSEC[RailShooterEscapeController (Moving Rail-Shooter Escape Finale)]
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
        GSE[GameSessionEntity]
        PE[PlayerEntity & Passives]
        CE[CompanionEntity & CompanionTacticsMode (Assault / DefendCore)]
        ACE[ArcaneCoreEntity (HP 3000, Armor 12, Aura 5.5m, Supernova Energy Gauge 0~1.0, TryReleaseSupernova, ForceSupernova)]
        DCE[DimensionalCarriageEntity (HP 3000, Armor 10, Progress 45s)]
        ME[MonsterEntity & Status Effects]
        BDEF[MonsterDefinition: Dread Juggernaut, Berserk Balthazar & Pursuit Gargoyle]
        MS[MonsterSpawner]
        TCE[TreasureChestEntity]
        TCMgr[TreasureChestManager]
        GMgr[GemManager & VacuumOrbEntity]
        MSM[MetaShopManager]
        STMgr[SkillTreeManager]
        RNM[RuneManager & 12 RuneDefs]
        RNMOD[RuneModifiers (Zero-Alloc Struct)]
        FSD[ForgeSaveData]
        SG[SpatialGrid2D]
        CS[CompositeSkill]
        LS[LevelSystem]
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
| **🌐 Domain Layer** | [**`docs/app_map/DOMAIN_MAP.md`**](file:///k:/unityprojects/shoot1/shoot1/docs/app_map/DOMAIN_MAP.md) | • **엔티티 & 스탯**: `PlayerEntity`, `CompanionEntity`, `MonsterEntity`, `ArcaneCoreEntity`, `DimensionalCarriageEntity`<br>• **오디오 & 설정 (Phase 1)**: **`BgmTrackType` (8종 상황별 BGM), `SoundEffectType` (31종), `SetBgmTensionEvent`, `GameSettings.HitStopEnabled`, `AppVersion v0.5.0`**<br>• **도메인 이벤트**: `EventBus`, `PlayBgmEvent` (트랙 타입/페이드 오버로드), `ArcaneCoreEnergyChangedEvent`, `ArcaneCoreSupernovaEvent`, `CarriageDamagedEvent` 등 |
| **🎮 Presentation Layer** | [**`docs/app_map/VIEW_MAP.md`**](file:///k:/unityprojects/shoot1/shoot1/docs/app_map/VIEW_MAP.md) | • **오디오 대격변 (Phase 1)**: **`SoundManagerView` (`HappyShootMixer.mixer` 4버스 + `AudioPackCatalogAsset` + Low-HP 심박/긴장도 피치), `BgmCrossfadePlayer` (듀얼 크로스페이드), 31 SFX + 6 BGM WAV 팩**<br>• **타격감 4대장 + 줌 펀치**: **`AttackTelegraphManagerView` (원형/직선/부채꼴 0-GC 풀), 계층형 `HitStopManager` (`Light`/`Heavy`/`Dramatic`), 드리프트 분리 `CameraFollowView` (`trauma²` Perlin + 방향성 킥 + 보스 처치 줌 펀치), 마차 탈출 고속 배경 스크롤(`BackgroundManager`/`BackgroundAmbientDustView`)**<br>• **렌더링 & 아트 팩**: **6단계 Sorting Layer + `SortingLayerHelper` Y-Sorting, `SpriteUnlitHitFlash.shader` + `HitFlashMaterialHelper` (LDR 0-GC), `ArtPackCatalogAsset` + `SpriteAtlasProvider` + 4대 `SpriteAtlas` v2 + 23종 2D 판타지 아트 팩 + URP Unlit / HDR OFF** |
| **🗺️ Roadmap & Design** | [**`docs/PLAN_MASTER_UPGRADE_ROADMAP.md`**](file:///k:/unityprojects/shoot1/shoot1/docs/PLAN_MASTER_UPGRADE_ROADMAP.md)<br>[**`docs/PLAN_PHASE1_GAMEFEEL_AND_ASSETS.md`**](file:///k:/unityprojects/shoot1/shoot1/docs/PLAN_PHASE1_GAMEFEEL_AND_ASSETS.md)<br>[**`docs/PLAN_PHASE0_STABILIZATION_AND_HYGIENE.md`**](file:///k:/unityprojects/shoot1/shoot1/docs/PLAN_PHASE0_STABILIZATION_AND_HYGIENE.md) | • **PC-First, Mobile-Ready 마스터 로드맵**: **Phase 0 완료 (`v0.4.0`) + Phase 1 전투 손맛 & 에셋 팩 대격변 완료 (`v0.5.0`, 2026-12-20)** |
| **🧪 Tests & Pipeline** | [**`docs/app_map/TESTS_AND_TOOLS_MAP.md`**](file:///k:/unityprojects/shoot1/shoot1/docs/app_map/TESTS_AND_TOOLS_MAP.md)<br>[**`docs/TEST_RESULTS_PHASE1_GAMEFEEL_AND_ASSETS.txt`**](file:///k:/unityprojects/shoot1/shoot1/docs/TEST_RESULTS_PHASE1_GAMEFEEL_AND_ASSETS.txt) | • **단위 테스트 & 에디터 파이프라인**: **`Phase1AssetPipelineTool.cs` (Unity 6 배치모드 믹서/아틀라스/카탈로그 자동 베이크 ExitCode 0)** + **`Phase1GameFeelAndAudioTests` 6종 포함 41개 파일 198케이스 중 193 PASS (신규 6/6 PASS, 회귀 0건)**<br>• **컴파일 검증**: `HappyShoot.Domain.dll` + `HappyShoot.View.dll` (Release & Editor/Dev 양쪽 0 에러) |

---

## 📌 문서 유지보수 규칙

> **개발자 작업 규칙**:
> 1. 신규 기능, UI 컴포넌트, 도메인 로직이 추가되거나 변경될 경우 해당 레이어의 서브 문서([`DOMAIN_MAP.md`](file:///k:/unityprojects/shoot1/shoot1/docs/app_map/DOMAIN_MAP.md), [`VIEW_MAP.md`](file:///k:/unityprojects/shoot1/shoot1/docs/app_map/VIEW_MAP.md), [`TESTS_AND_TOOLS_MAP.md`](file:///k:/unityprojects/shoot1/shoot1/docs/app_map/TESTS_AND_TOOLS_MAP.md))에 즉시 반영하고 사용자에게 보고합니다.
> 2. 최상위 아키텍처나 주요 레이어 간 흐름에 변경이 있을 경우 본 `APP_MAP.md`의 Mermaid 다이어그램 및 링크 인덱스를 갱신합니다.
