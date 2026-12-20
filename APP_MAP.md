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
        GB --> CSU[CharacterSelectUiView (Act 1/2 Launch, Starting Leader Select, MetaShop)]
        CSU --> SSS[StartSkillSelectorView]
        CSU --> CSP[CompanionSelectPreviewHelper (Clickable Leader Cards)]
        CSU --> MFV[MagicForgeUiView (Modal + Gem Exchange)]
        MFV --> RTV[RuneInscriptionTabView (3-Class Tabs, Lv.10 Cap)]
        GB --> CM[CompanionManagerView (Warrior, Ranger & Wizard AI)]
        CM --> CV[CompanionView (Warrior, Ranger & Wizard)]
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
        GB --> STV[SkillTreeUiView (3-Class 54-Node Arcane Dial & Exchange)]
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
        EP[ExpeditionParty (3-Hero Leader Switching, Tag-In & 3s Synergy)]
        PE[PlayerEntity & Passives]
        CE[CompanionEntity (Warrior/Ranger/Wizard) & CompanionTacticsMode]
        ACE[ArcaneCoreEntity (HP 3000, Armor 12, Aura 5.5m, Supernova Energy Gauge 0~1.0, TryReleaseSupernova, ForceSupernova)]
        DCE[DimensionalCarriageEntity (HP 3000, Armor 10, Progress 45s)]
        ME[MonsterEntity & Status Effects]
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
        CHR[CombatHitResolver (Central Crit/Pierce/Leech/Chain/Detonate Pipeline)]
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
| **🌐 Domain Layer** | [**`docs/app_map/DOMAIN_MAP.md`**](file:///k:/unityprojects/shoot1/shoot1/docs/app_map/DOMAIN_MAP.md) | • **3영웅 파티 & 통합 세이브 (Phase 2)**: **`ExpeditionParty`, `PartyEvents`, `CompanionType.Wizard`, `UnifiedSaveManager` / `UnifiedSaveData` (Schema v2 단일 골드 지갑), `AppVersion v0.6.0`**<br>• **성장·룬·전투 파이프라인 (Phase 2)**: **`ElementalAwakeningProcessor` (36 원소 각성 0-GC), 3클래스 54노드 `SkillTreeRegistry`, `SkillTreeManager.TryBuyGemWithGold(200G)`, `CombatHitResolver` (치명타/관통/흡혈/연쇄/폭발 중앙화), `RuneManager` (`MaxLevel=10`, 진화 승계/폴백), `SkillRewardManager` (패시브 6슬롯/2.5x 시너지/풀빌드 폴백/리롤)**<br>• **엔티티·오디오 & 이벤트**: `PlayerEntity`, `MonsterEntity` (`ApplyFreeze`, `ShockDamageAmplify`, `MonsterThawedEvent`), `ArcaneCoreEntity`, `DimensionalCarriageEntity`, `BgmTrackType` (8종), `SoundEffectType` (31종) |
| **🎮 Presentation Layer** | [**`docs/app_map/VIEW_MAP.md`**](file:///k:/unityprojects/shoot1/shoot1/docs/app_map/VIEW_MAP.md) | • **3영웅 스위칭 & 성장 UI (Phase 2)**: **`ExpeditionPartyBuilder`, `PartySwitchController` (`1/2/3`/`Tab`/`LB`/`RB`), `PartyHudView` (터치/클릭 초상화 + 태그-인 배너, No-Blur), `FileUnifiedSaveStorage` (`.tmp→.bak` 원자적 저장 + 레거시 자동 이관), `SkillTreeUiView` 3클래스 탭 + `SkillTreeExchangePopupView` (200G→보석 & 2:1 교환), `RuneInscriptionTabView` 3클래스 탭/`Lv.10 MAX`, `LevelUpUiView` 인런 골드 리롤(50/100/150G `[R]`), `CharacterSelectUiView` 시작 리더 선택 + `MetaShopUiView` 원정대 공용강화 부활**<br>• **오디오·타격감 & 아트 팩 (Phase 1)**: `SoundManagerView` (`HappyShootMixer.mixer` 4버스 + `AudioPackCatalogAsset`), `BgmCrossfadePlayer`, `AttackTelegraphManagerView`, 계층형 `HitStopManager`, 드리프트 분리 `CameraFollowView` + 줌 펀치, 6단계 `SortingLayerHelper`, `SpriteUnlitHitFlash.shader`, 4대 `SpriteAtlas` v2 + URP Unlit/HDR OFF |
| **🗺️ Roadmap & Design** | [**`docs/PLAN_MASTER_UPGRADE_ROADMAP.md`**](file:///k:/unityprojects/shoot1/shoot1/docs/PLAN_MASTER_UPGRADE_ROADMAP.md)<br>[**`docs/PLAN_PHASE2_PROGRESSION_AND_PARTY.md`**](file:///k:/unityprojects/shoot1/shoot1/docs/PLAN_PHASE2_PROGRESSION_AND_PARTY.md)<br>[**`docs/PLAN_PHASE1_GAMEFEEL_AND_ASSETS.md`**](file:///k:/unityprojects/shoot1/shoot1/docs/PLAN_PHASE1_GAMEFEEL_AND_ASSETS.md)<br>[**`docs/PLAN_PHASE0_STABILIZATION_AND_HYGIENE.md`**](file:///k:/unityprojects/shoot1/shoot1/docs/PLAN_PHASE0_STABILIZATION_AND_HYGIENE.md) | • **PC-First, Mobile-Ready 마스터 로드맵**: **Phase 0 (`v0.4.0`) + Phase 1 (`v0.5.0`) + Phase 2 성장·밸런스·경제 & 3영웅 리더 스위칭 완료 (`v0.6.0`, 2026-12-20)** |
| **🧪 Tests & Pipeline** | [**`docs/app_map/TESTS_AND_TOOLS_MAP.md`**](file:///k:/unityprojects/shoot1/shoot1/docs/app_map/TESTS_AND_TOOLS_MAP.md)<br>[**`docs/TEST_RESULTS_PHASE2_PROGRESSION_AND_PARTY.txt`**](file:///k:/unityprojects/shoot1/shoot1/docs/TEST_RESULTS_PHASE2_PROGRESSION_AND_PARTY.txt)<br>[**`docs/TEST_RESULTS_PHASE1_GAMEFEEL_AND_ASSETS.txt`**](file:///k:/unityprojects/shoot1/shoot1/docs/TEST_RESULTS_PHASE1_GAMEFEEL_AND_ASSETS.txt) | • **단위 테스트 & 컴파일 검증**: **Unity `6000.7.1f1` 배치모드 컴파일 & `.meta` 0에러 + Roslyn 4타겟 0에러** + **`Phase2ProgressionAndPartyTests` 20종 포함 42개 파일 218케이스 중 213 PASS (신규 20/20 PASS, 회귀 0건)**<br>• **에디터 파이프라인**: `BuildScript.cs`, `Phase1AssetPipelineTool.cs` |

---

## 📌 문서 유지보수 규칙

> **개발자 작업 규칙**:
> 1. 신규 기능, UI 컴포넌트, 도메인 로직이 추가되거나 변경될 경우 해당 레이어의 서브 문서([`DOMAIN_MAP.md`](file:///k:/unityprojects/shoot1/shoot1/docs/app_map/DOMAIN_MAP.md), [`VIEW_MAP.md`](file:///k:/unityprojects/shoot1/shoot1/docs/app_map/VIEW_MAP.md), [`TESTS_AND_TOOLS_MAP.md`](file:///k:/unityprojects/shoot1/shoot1/docs/app_map/TESTS_AND_TOOLS_MAP.md))에 즉시 반영하고 사용자에게 보고합니다.
> 2. 최상위 아키텍처나 주요 레이어 간 흐름에 변경이 있을 경우 본 `APP_MAP.md`의 Mermaid 다이어그램 및 링크 인덱스를 갱신합니다.
