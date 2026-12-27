# 🗺️ HappyShoot Application Map (APP_MAP)

> **프로젝트 개요**: Pure C# Domain Layer와 Unity Presentation Layer가 완벽히 분리된 고성능 2D 탑다운 Survivors-like 액션 슈팅 게임

---

## 🏛️ 아키텍처 구조 (Clean Architecture)

```mermaid
graph TD
    subgraph Unity Presentation [HappyShoot.View]
        GB[GameBootstrap] --> BGM[BackgroundManager (Act1-4 Biomes, 48-Slot Props, Atmosphere Shader & Dust)]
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
        GB --> SV[SoundManagerView (AudioMixer 4-Bus, AudioPackCatalog, 32+4 Pool, Tension Audio, Impact Ducking)]
        SV --> BGMP[BgmCrossfadePlayer (Dual-Source Equal-Power Crossfade + Hub/Act3/Act4 BGM)]
        SV --> BAP[BiomeAmbiencePlayer & Phase11DAudioCoordinator (5-Biome Ambience Bus + Phase 10/UI SFX)]
        GB --> PAH[ProceduralAudioHelper & Phase11DAudioSynthHelper]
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
        UCM --> FSK[FantasyUiSkinHelper, UiMotionHelper & HpBarDamageTrailView (9-Slice GPU Skins + Spring/Shimmer + HP Trail)]
        UCM --> STV2[ScreenTransitionView & BossIntroBannerView (Zero-Blur Mode Reveal Fade + 1.35s Boss Slash Cut-In)]
        HUD --> OSIO[OffscreenIndicatorOverlayView (0-GC 6-Slot Boss/Goblin/Chest/Orb/Shrine Arrows)]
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
        GB --> HSC[HubSanctuaryController & HubSanctuarySessionHelper & HubExpeditionPreferences (Phase 9/12 Instant Portal Hub)]
        HSC --> HWB[HubWorldVisualBuilder & HubCosmicVoid.shader (URP HLSL Parallax + Act Portal Aura Sync)]
        HSC --> HSH[HubSanctuaryHudView & HubHudTopBarBuilder & HubUiSkinHelper (9-Slice Zero-Blur Hub GUI)]
        HSC --> HPG[HubPortalGateUiView (Slim Act/Ascension) & HubSquadLoadoutUiView (Campfire Squad/Skill)]
        HSC --> HCN[HubCampNpcView & HubInteractableView (3-Hero Camp + 8 Facility Slots)]
        GB --> CSU[CharacterSelectUiView (Legacy Compat Facade)]
        CSU --> SSS[StartSkillSelectorView]
        CSU --> CSP[CompanionSelectPreviewHelper (Clickable Leader Cards)]
        CSU --> MFV[MagicForgeUiView (Modal + Gem Exchange)]
        MFV --> RTV[RuneInscriptionTabView (3-Class Tabs, Lv.10 Cap)]
        GB --> CM[CompanionManagerView (Warrior, Ranger & Wizard AI)]
        CM --> CV[CompanionView & HeroCharacterRigView (4-Beat Shared Rig)]
        CV --> CSBV[CompanionSpeechBubbleView & HeroCombatBanterController (3-Hero Contextual Banter)]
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
        GSE[GameSessionEntity (Act/Mode/HubSanctuary State Machine & 0-GC Time Format)]
        HSS[HubSanctuaryState & HubFacilityRegistry & HubWalkableRegion (Phase 9 0-GC Hub Domain)]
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
| **🌐 Domain Layer** | [**`docs/app_map/DOMAIN_MAP.md`**](file:///k:/unityprojects/shoot1/shoot1/docs/app_map/DOMAIN_MAP.md) | • **⚔️ Phase 12 전투 페이싱·탄막 예산·대시 돌파 도메인 (`2026-12-27`)**: `WavePressureBalancer`(동시 원거리 잡몹 상한 Phase1:5/Phase2:7/Phase3:8/보스전:4 근접 치환 + 6초 순환 방위 집중 공세 스폰), `MonsterEntity`/`MonsterEntity.AiAndStatus`(시야 사거리 `11.5m`/보스 `15.5m` 밖 발사 차단 + 최종 `0.35s` `IsRangedWindupActive`), `MonsterType`/`EliteAffix`(`DarkKnight 3.4s`/`Necromancer 3.2s`/`Barrage 3.4s`), `EnemyProjectileSimulation`(비-보스 탄막 Soft Cap `18` + 글로벌 교대 발사 `0.22s` + 보스 우선권 + 0-GC `ClearEnemyProjectilesInRadius`), `WavePacingDirector`(`Calm 0.55`/`SwarmRush 1.35`/`BossShowdown 0.28`), `DashConfigData`(2스택·`3.2s` 쿨·`0.30s` 무적)<br>• **🎧 Phase 11D 오디오·QoL·3영웅 전투 밴터 도메인 (`2026-12-25`)**: `AudioEvents`(`HubSanctuary`/`Act3Volcano`/`Act4Void` BGM 3종 + `FeverActivate`/`RelicPickup`/`RuleBreakerTrigger`/`JackpotFanfare`/`ReactionBlast`/`UiPopupOpen` SFX 6종), `GameSettings`(`AmbienceVolume`/`SkillVfxOpacity` 20~100%/`CombatBanterEnabled`), `HeroBanterDirector`(Pure C# 0-GC 3영웅×8상황 50+종 대사·쿨다운·동료 호응)<br>• **🔥 Phase 11B 위생 정비 (`2026-12-25`)**: `AscensionContract.GetMetaUpgradeCap` 정수 백분율 연산 전환(Mono/.NET 9 반올림 정합성 100% 확보)<br>• **🎨 Phase 11A 전장 바이옴 테마 & 무한 프롭 도메인 (`2026-12-25`)**: `BiomeThemeCatalog`(Act 1~4 불변 `BiomeThemeProfile`·입자 모드 4종·무한 모드 2웨이브 순환 `ResolveEndlessBiome`), `InfiniteBiomePropLayout`(0-GC `8m` 셀 해시 배치·Act 2 코어 `4.6m` 안전 여백·마차 탈출 중앙 레인 비움+협곡 가장자리 부스트·`PerformancePreset` 밀도 스케일링)<br>• **🎯 Phase 10 레벨 디자인·페이싱·룰 브레이커·리플레이 동기 대격변 (`v1.1.1`, `2026-12-24`)**: **`AppVersion v1.1.1`**, `LevelSystem` 3단 S-커브 경험치 & `skill_configs.json` 리밸런싱, `GemManager` Vacuum 희소화(`1/900`+75초쿨+동시1개) & `TriggerRadiusVacuum`, `FieldObjectManager` 오벨리스크 6%/14m 국소화, `WavePacingDirector` 파동 웨이브 & `EliteAffixType`(4종) + `MonsterEntity.EliteAffix`, `EnemyProjectileSimulation` **거울 반사 역유도**, `PlayerEntity.CombatModifiers`, `BattleEventDirector`(**6대 룰 브레이커** `MirrorReflector`/`OverdriveFrenzy`/`ChronoStasis`/`SingularityCore`/`TreasureGoblinRush`/`CursedShrine` + `BloodMoon`/`MeteorShower` 날씨), `FeverGaugeSystem`, `RelicManager`(고대 성물 12종·3슬롯), `SkillRewardManager.RarityAndRelics`(4단계 희귀도+천장+Lv12 진화게이트), `TreasureChestEntity.OpenJackpot`(1/3/5성 잭팟), `AscensionContract`(재앙 0~10단+메타 상한), `RunBountyManager`(출격 현상금 3종), `UnifiedSaveData` Schema v4<br>• **Phase 9.6 성능·체감 최적화 (`v1.1.0`, `2026-12-24`)**: **`AppVersion v1.1.0`**, `ExpGemEntity.MergeExp`/`ForceDespawn`, `GemManager.CompactExcessGems`(250개+ 무손실 자동 4m 셀 병합), `GameSettings.PerformancePreset`(0:쾌적/1:밸런스/2:풀연출) & `ApplyPerformancePresetToRuntime`<br>• **Phase 9 플레이어블 허브 성역 도메인 (`2026-12-23`)**: `HubFacilityDefinition`/`HubFacilityRegistry`(데이터 주도형 8슬롯+플러그인 확장), `HubWalkableRegion`(0-GC 부유섬·별빛다리 클램프 & 동적 위성섬 확장), `HubSanctuaryState`(0-GC 근접 탐색·해금/알림 배지·10초 이동평균 DPS 링버퍼), `GamePlayMode.HubSanctuary`, `GameSessionEntity.EnterHubSanctuary()`, `PlayerEntity.SuppressSkills`<br>• **3단계 성능·안정화 완료 (`2026-12-23`)**: `EventBus` 0-GC 재진입 지연 압축 가드, `MonsterSpawner`/`ProjectileManager`(256 상한) O(1) swap-back, `ElementalAwakeningProcessor` 0.25s 미스 백오프, `MonsterDefinition` 정적/튜닝 캐시, `PlayerEntity.IsActiveFieldLeader` 오프필드 해동 가드, 스킬·동료 리졸버 0-GC 버퍼 재사용 + **1·2단계**: `GameSessionEntity` 연속 출격 정산 워터마크, `DamageTextManager` 64 상한·예산, `GemManager` O(1) swap-back, `OrbitingBladesEffect` 0-GC 타임스탬프<br>• **Phase 7 Stage A~F 완료 (`v1.0.0`, 2026-12-23)**: **`AppVersion v1.0.0`, `MonsterStageFMotionMath.cs` (6대 몬스터/보스 아키타입 모션·경고·그림자 분리), `HeroStageEShaderMath.cs`, `HeroStageDPartyMath.cs`, `HeroStageCMotionMath.cs` (`VerletChain4Solver`, `HeroExpressionResolver`), `HeroWeaponVisualTier.cs`, `MotionEvents.cs`, `CharacterMotionConfig.cs` (Stage A~F 전체 설정), `CooldownTrigger.RemainingSeconds`, `CompositeSkill` 0ms 선행 예비동작, `CompanionSkillInstance.TryConsumeAnticipation`**<br>• **타격감(Game Juice) 대격변 (Phase 6, `v0.9.5`)**: `GameJuiceConfigData`/`GameJuiceRuntime`/`HitWeightClassifier`, `MonsterEntity.PhysicsAndPoise`, `MonsterDamagedEvent`/`MonsterDiedEvent`, `DamageTextEntity`, `GameSettings`<br>• **차별화 콘텐츠 & Act 3~4 확장 (Phase 5, `v0.9.0`)**: `ElementalReactionResolver`, `CompanionRoleResolver`, `FieldObjectManager`, `DamageMeterTracker`, `AchievementManager`, `EndlessModeSimulation`, `Act3VolcanoSimulation`, `Act4VoidSimulation`, `UnifiedSaveData` Schema v3<br>• **아키텍처·성장·UI (Phase 2~4)**: 7대 Combat Resolvers, `SpatialGrid2D` 내부 버킷 풀, `ExpeditionParty`, `UnifiedSaveManager`, `CombatHitResolver`, `RuneManager` |
| **🎮 Presentation Layer** | [**`docs/app_map/VIEW_MAP.md`**](file:///k:/unityprojects/shoot1/shoot1/docs/app_map/VIEW_MAP.md) | • **🏰 Phase 12 허브 9-Slice GUI 리뉴얼·차원문 즉시 출격·대시 탄막 베기·원거리 전조 (`2026-12-27`)**: `HubUiSkinHelper`(GPU-Only 9-Slice 4종 `RoyalHeaderBanner`/`GemCapsuleFrame`/`CrystalPillButton`/`OrnateModalFrame`), `HubHudTopBarBuilder` + `HubSanctuaryHudView`(보석·코인 스프라이트 캡슐·로열 리본 타이틀·클릭형 `[전장 ▾]`/`[선발 ▾]` 칩·좌하단 미니멀 조작 힌트·모달 오픈 시 프롬프트 겹침 숨김), `HubExpeditionPreferences` + `HubSquadLoadoutUiView`(모닥불 원정대 편성) + `HubPortalGateUiView` 슬림화(전장·재앙 전용) + `SettingsDevTabBuilder`(Editor/Dev 전용 설정 4번째 `[개발자]` 탭) + `HubWorldVisualBuilder.SetPortalDestinationTheme`(선택 전장별 포탈 오라 색상 실시간 동기화) + `HubSanctuaryController`(포탈 진입/`[E]`/`빠른출격` 즉시 출격, `[R]` 전장 변경), `MonsterRangedDispatchHelper` + `MonsterRangedTelegraphVisual`(발사 0.35s 전 붉은 별빛 전조) + `PlayerDashController`(대시 1.85m 탄막 소거 & 0.8s 쿨 환급)<br>• **🎧 Phase 11D 앰비언스 버스·전용 BGM/SFX·덕킹·아군 VFX 투명도·9-Slice 설정·3영웅 밴터 (`2026-12-25`)**: `Phase11DAudioSynthHelper`(전용 BGM 3종·Phase 10/UI SFX 6종·심리스 바이옴 앰비언스 5종 합성), `BiomeAmbiencePlayer`(듀얼 Equal-Power 크로스페이드 버스 + 무한 모드 바이옴 연동), `Phase11DAudioCoordinator` + `SoundManagerView` 임팩트 오디오 덕킹, `SkillVfxOpacityHelper`(아군 대형 스킬 VFX 8종만 투명화 · 적 공격 100% 보존), `SettingsDialogUiBuilder`/`SettingsDialogUiView`(9-Slice 리팩토링 + 앰비언스/스킬투명도/밴터 3종 추가), `HeroCombatBanterController` + `CompanionView.ShowBanter`<br>• **✨ Phase 11C 9-Slice 판타지 UI 스킨·연출·상단 HUD 비겹침·오프스크린 화살표·보스 컷인/화면 전환 (`2026-12-25`)**: `FantasyUiSkinHelper`(GPU 전용 `isReadable=false` 9-Slice 스킨 7종), `UiMotionHelper`(`UiSpringScaleAnim` + Zero-Blur `UiCardShimmerEffect`), `HpBarDamageTrailView`(플레이어·보스 HP 지연 데미지 트레일), `OffscreenIndicatorOverlayView`(0-GC 6슬롯 보스/황금고블린/보물상자/오브/성소 방향 화살표), `BossIntroBannerView`(비차단 1.35s 보스 슬래시 컷인), `ScreenTransitionView`(Zero-Blur 허브↔전투/Act3~4/사이드스크롤 리빌 페이드), 상단 중앙 HUD 6요소 비겹침 재정렬 + `Phase10HudOverlayView` 3슬롯 비주얼 성물 아이콘 + `BossHealthBarView` 50% 광폭화 눈금 마커 + `TreasureChestPopupView` 잭팟 골든 플래시<br>• **🔥 Phase 11B 아트 편차 해소·엘리트 오라·전장 무드·기믹 VFX 대격변 (`2026-12-25`)**: `Phase11BArtLoader` + **고해상도 시안 C PNG 20종**(Act 3~4 몬스터·보스 8종 + 필드 오브젝트 4종 + 룰 브레이커·거울방패·공허균열·용암웅덩이 8종, 전량 GPU 전용 `isReadable=false`), `MonsterEliteAffixVisual`(지연 생성 0-GC 엘리트 오라 링·황금 왕관·공전 구체 + `MonsterView` 1프레임 틴트 소실 버그 수정), `BattleMoodVignetteView`(Zero-Blur Nested Sub-Canvas 혈월/유성우/시간정지/폭주/피버 비네트 + 코너 스피드라인, 유휴 0% Overdraw), `BattleEventVisualHelper`(4슬롯 사선 낙하 유성우 + 오브 전용 글로우), `ElementalReactionSpriteFactory` & `ElementalReactionVfxManagerView`(융해·과부하·초전도 3종 시그니처 파편 VFX 분화), `Act3Act4CampaignController`/`FieldObjectManagerView` 고화질 연동<br>• **🎨 Phase 11A 전장 배경·Act 1~4 바이옴 테마·무한 프롭·사이드스크롤 대격변 (`2026-12-25`)**: `BiomeArtLoader` + `Assets/Resources/Biomes/` **고해상도 시안 C PNG 28종**(Act 1~4 심리스 바닥 타일 8종 + 환경 프롭 16종 + 사이드스크롤 랜드마크 4종, 전량 GPU 전용 `isReadable=false`), `BattleBiomeAtmosphere.shader`(1-DrawCall Zero-Blur URP 2D HLSL `Background -2` 햇살/비전광택/용암열기/공허오로라), `BiomeAtmosphereOverlayView`, `BiomePropSystemView`(48슬롯 0-GC 비차폐 `GroundDecal` 풀 + 마차 협곡 스크롤), `BackgroundManager`/`BackgroundTileView`/`BackgroundSpriteHelper`/`BackgroundAmbientDustView`(회전·반전 심리스 타일·바이옴 입자 4종·성능 프리셋 연동), `SideScrollBackgroundView`(`HubCosmicVoid.shader` + 3중 패럴랙스), `EndlessModeController` 2웨이브 바이옴 순환<br>• **🎯 Phase 10 레벨 디자인·반전 이벤트·잭팟·재앙 UI 연동 (`2026-12-24`)**: `GameBootstrapPhase10Factory`, `BattleEventManagerView`(6대 룰 브레이커 오브·거울 반사 프리즘 링·블랙홀·유성우 0-GC 풀 렌더링), `Phase10HudOverlayView`(Zero-Blur 피버 게이지·활성 버프 필·3슬롯 성물·현상금 트래커), `EnemyProjectileManagerView` 반사 탄막 청록 틴트·회전, `WavePhaseController`/`BossSpawnCoordinator`/`MonsterScalingCalculator`/`MonsterSpawnerView` Act 1 5.5분 파동 웨이브·수식어 엘리트·황금고블린, `LevelUpCardViewBuilder`/`LevelUpUiView` 4단계 희귀도·성물 카드, `TreasureChestPopupView` 1/3/5성 황금 잭팟 순차 슬롯 연출, `HubAscensionSectionBuilder`/`HubPortalGateUiView` 재앙 0~10단계 선택기, `MetaShopUiView` 상한 해방 표기<br>• **Phase 9.6 전투 체감·군집 배칭·프레임 페이싱 대최적화 (`2026-12-24`)**: `HitStopManager` 쿨다운 상향(`0.65s`/`0.85s`/`6.0s`), `CriticalHitVfxManagerView` 일반 잡몹 전역 히트스탑 제거 & 프레임 버짓(8), `CameraFollowView` 감쇠 누적 버그 수정 + 반복 스킬 `isHeavy:false`, `ShockwaveDistortionManagerView` 보스/초신성/어스셰이커/공명/포이즈 전용화(`0.35s`), `Atlas_Monsters`/`Atlas_SkillsVfx` `4096+Mipmap+TightPacking+Padding8` 단일 페이지 통합, `HitFlashMaterialHelper.ApplyPresetFlash`(SRP Batcher 100% 공유 프리셋), `MonsterMotionChoreographer.IsCrowdLodActive` 날개 LOD, `MonsterSpawnerView`/`MonsterView` 120+ 교대 프레임 LOD & Transform 변경 가드, 4개 VFX 프레임 버짓, `AimReticleView` 0-리빌드, `PlayerHitFeedbackView` MPB 보존, `GameBootstrap` 주사율 대응(`60~120fps`), `PerformanceDiagnosticsHudView` F3 `ProfilerRecorder`(Draw/Batch/SetPass)+Peak ms, `ExpGemView` 50+ 병합 골드 티어, `SettingsDialogUiView` 1클릭 성능/연출 프리셋<br>• **Phase 9 / 9.5 경계의 세계수 섬 플레이어블 허브 & 시안 C 원화급 비주얼 대격변 (`2026-12-24`)**: `HubCustomArtLoader` + `Assets/Resources/Hub/` **고해상도 시안 C 픽셀아트 투명 PNG 9종**(통합 부유섬·2아치 별빛다리 지형 + 대장간/마차/성좌제단/정령나무/게시판/모닥불/허수아비/확장석단, 전량 GPU 전용 `isReadable=false`), `HubCosmicVoid.shader`(URP HLSL Zero-Blur 1~2px 핀포인트 3층 패럴랙스 별빛+성운), `HubSanctuaryHudView`(`UiLayer.Popup` `subPriority 5` 1920x1080 무클리핑), `HubInteractableView`(다크 필 라벨+근접 부제목), `MonsterView.SetCustomSpriteOverride`(짚단 허수아비 오버라이드), `HubWorldVisualBuilder`, `HubCampNpcView`, `HubPortalGateUiView`, `HubSanctuaryController`+`HubSanctuarySessionHelper`(0.65s 포탈 흡입 출격, 허브 줌 `9.6f`)<br>• **3단계 성능·셰이더·회귀 완료 (`2026-12-23`)**: `SpriteUnlitHitFlash`/`HeroChibiUnlit` URP HLSL(`Core2D.hlsl`+`UnityPerMaterial`+mip0 림) 전환, 미사용 `DamageTextOutline.shader` 제거, `ShockwaveDistortionRendererFeature` 1-Pass `cameraColor` 스왑, 44개 파일 123개소 `Texture2D.Apply(false, true)` 전환, Native 누수 정리, `SlashHitVfx` DoT 필터, `ProceduralSlashRibbonMesh` 단일 GPU 업로드, `CompanionView` 10Hz 타게팅+0-클로저, `MonsterSpawnerView` `cellSize=3.5f`, `Motion Lab` 슬로우모션/프리뷰 격리, `PlayerDashController.CancelDash`, `LevelUpUiView` 모달 가드, 싱글톤 `OnDestroy`·`SpeedBoostRing` 원복·메인메뉴/리셋 수정 + **1·2단계**: `NonDrawingGraphic`, HUD Sub-Canvas·Overdraw 0%, MPB 배칭 복구, 0-GC 파츠 캐시, 몬스터 오프스크린 컬링, 정지 젬 스킵, 태그-인 Post-Sync·보스/마차/사이드스크롤 복구<br>• **Phase 7 Stage A~F 캐릭터·몬스터 모션 대격변 완료 (`v1.0.0`, 2026-12-23)**: **`MonsterMotionChoreographer`, `SkillTuningMotionLabConfigurator`** + Stage A~E `HeroChibiUnlit.shader` + `HeroChibiShaderController`, `HeroDynamicShadowView`, `HeroStageDEVisualCoordinator`, `BackgroundAmbientDustView.ApplyWindImpulse`, `ImpactCutLineVfxView`, `PartyTagInChoreographer`, `PartyTacticsAndCeremonyView`, `HeroVisualEvolutionController`, `ElementalWeaponInfusionView`, `HeroStageCCharmBundle`, `HeroSecondaryPhysics`, `HeroEyeExpressionView`, `HeroClassDashChoreographer`, `HeroIdleCharmController`, `FootstepDustPoolView`, `MainMenuHeroPreviewAnimator`, `HeroPartSpriteCatalog`, `HeroDualHandRigController`, `HeroCharacterRigView`, `Warrior`/`Wizard`/`RangerCombatChoreographer`, `ProceduralSlashRibbonMesh`<br>• **타격감(Game Juice) 대격변 뷰 (Phase 6, `v0.9.5`)**: `ShockwaveDistortionRendererFeature` + `ShockwaveDistortionManagerView`, `MonsterView`, `HitImpactParticleManagerView`, `CorpseLaunchAndDecalView`, `MuzzleAndTracerVfxView`, `TimeScaleManager`/`HitStopManager`, `SkillTuningGameJuiceConfigurator`<br>• **Phase 1~5 뷰**: Phase 5 반응/필드오브젝트/딜미터기/Act 3~4, Phase 4 O(1) 풀링·0-GC HUD, Phase 3 TMP SDF·SafeArea·52아이콘, Phase 1~2 오디오/아틀라스/파티 |
| **🗺️ Roadmap & Design** | [**`docs/PLAN_PHASE12_COMBAT_PACING_AND_HUB_UX_OVERHAUL.md`**](file:///k:/unityprojects/shoot1/shoot1/docs/PLAN_PHASE12_COMBAT_PACING_AND_HUB_UX_OVERHAUL.md)<br>[**`docs/PLAN_PHASE11D_AUDIO_QOL_AND_BANTER.md`**](file:///k:/unityprojects/shoot1/shoot1/docs/PLAN_PHASE11D_AUDIO_QOL_AND_BANTER.md)<br>[**`docs/PLAN_PHASE11C_UI_SKIN_AND_NAVIGATION.md`**](file:///k:/unityprojects/shoot1/shoot1/docs/PLAN_PHASE11C_UI_SKIN_AND_NAVIGATION.md)<br>[**`docs/PLAN_PHASE11B_ART_AND_VFX_OVERHAUL.md`**](file:///k:/unityprojects/shoot1/shoot1/docs/PLAN_PHASE11B_ART_AND_VFX_OVERHAUL.md)<br>[**`docs/PLAN_PHASE11A_BIOME_BACKGROUNDS.md`**](file:///k:/unityprojects/shoot1/shoot1/docs/PLAN_PHASE11A_BIOME_BACKGROUNDS.md)<br>[**`docs/PLAN_PHASE10_LEVEL_DESIGN_AND_PACING.md`**](file:///k:/unityprojects/shoot1/shoot1/docs/PLAN_PHASE10_LEVEL_DESIGN_AND_PACING.md)<br>[**`docs/PLAN_PHASE9_6_PERF_OPTIMIZATION.md`**](file:///k:/unityprojects/shoot1/shoot1/docs/PLAN_PHASE9_6_PERF_OPTIMIZATION.md)<br>[**`docs/PLAN_PHASE9_5_HUB_ART_AND_UI_OVERHAUL.md`**](file:///k:/unityprojects/shoot1/shoot1/docs/PLAN_PHASE9_5_HUB_ART_AND_UI_OVERHAUL.md)<br>[**`docs/PLAN_PHASE9_PLAYABLE_HUB_SANCTUARY.md`**](file:///k:/unityprojects/shoot1/shoot1/docs/PLAN_PHASE9_PLAYABLE_HUB_SANCTUARY.md)<br>[**`docs/PLAN_PHASE7_CHARACTER_MOTION_OVERHAUL.md`**](file:///k:/unityprojects/shoot1/shoot1/docs/PLAN_PHASE7_CHARACTER_MOTION_OVERHAUL.md)<br>[**`docs/PLAN_PHASE6_GAME_JUICE_OVERHAUL.md`**](file:///k:/unityprojects/shoot1/shoot1/docs/PLAN_PHASE6_GAME_JUICE_OVERHAUL.md)<br>[**`docs/PLAN_MASTER_UPGRADE_ROADMAP.md`**](file:///k:/unityprojects/shoot1/shoot1/docs/PLAN_MASTER_UPGRADE_ROADMAP.md)<br>[**`docs/PLAN_PHASE5_CONTENT_AND_EXPANSION.md`**](file:///k:/unityprojects/shoot1/shoot1/docs/PLAN_PHASE5_CONTENT_AND_EXPANSION.md)<br>[**`docs/PLAN_PHASE4_ARCHITECTURE_AND_PERF.md`**](file:///k:/unityprojects/shoot1/shoot1/docs/PLAN_PHASE4_ARCHITECTURE_AND_PERF.md)<br>[**`docs/PLAN_PHASE3_UI_UX_AND_MOBILE.md`**](file:///k:/unityprojects/shoot1/shoot1/docs/PLAN_PHASE3_UI_UX_AND_MOBILE.md)<br>[**`docs/history/`**](file:///k:/unityprojects/shoot1/shoot1/docs/history/) *(7일 경과 계획서 아카이브: Phase 0~2)* | • **⚔️🏰 Phase 12 전투 페이싱·탄막 공방·허브 GUI 9-Slice·차원문 즉시 출격 완료 (`2026-12-27`)**<br>• **⚡ Phase 9.6 전투 체감·배칭·군집 LOD·자동 젬 병합·성능 프리셋 대최적화 완료 (`2026-12-24`)**<br>• **🎨 Phase 9.5 경계의 세계수 섬 원화급 PNG 9종·심우주 셰이더·HUD 대격변 완료 (`2026-12-24`)** |
| **🧪 Tests & Pipeline** | [**`docs/app_map/TESTS_AND_TOOLS_MAP.md`**](file:///k:/unityprojects/shoot1/shoot1/docs/app_map/TESTS_AND_TOOLS_MAP.md)<br>[**`docs/TEST_RESULTS_PHASE12_COMBAT_PACING_AND_HUB_UX.txt`**](file:///k:/unityprojects/shoot1/shoot1/docs/TEST_RESULTS_PHASE12_COMBAT_PACING_AND_HUB_UX.txt)<br>[**`docs/TEST_RESULTS_PHASE11D_AUDIO_QOL_AND_BANTER.txt`**](file:///k:/unityprojects/shoot1/shoot1/docs/TEST_RESULTS_PHASE11D_AUDIO_QOL_AND_BANTER.txt)<br>[**`docs/TEST_RESULTS_PHASE11C_UI_SKIN_AND_NAVIGATION.txt`**](file:///k:/unityprojects/shoot1/shoot1/docs/TEST_RESULTS_PHASE11C_UI_SKIN_AND_NAVIGATION.txt)<br>[**`docs/TEST_RESULTS_PHASE11B_ART_AND_VFX.txt`**](file:///k:/unityprojects/shoot1/shoot1/docs/TEST_RESULTS_PHASE11B_ART_AND_VFX.txt)<br>[**`docs/TEST_RESULTS_PHASE11A_BIOME_BACKGROUNDS.txt`**](file:///k:/unityprojects/shoot1/shoot1/docs/TEST_RESULTS_PHASE11A_BIOME_BACKGROUNDS.txt)<br>[**`docs/TEST_RESULTS_PHASE10_LEVEL_DESIGN.txt`**](file:///k:/unityprojects/shoot1/shoot1/docs/TEST_RESULTS_PHASE10_LEVEL_DESIGN.txt)<br>[**`docs/TEST_RESULTS_PHASE9_6_PERF_OPTIMIZATION.txt`**](file:///k:/unityprojects/shoot1/shoot1/docs/TEST_RESULTS_PHASE9_6_PERF_OPTIMIZATION.txt)<br>[**`docs/TEST_RESULTS_PHASE9_5_HUB_VISUAL_OVERHAUL.txt`**](file:///k:/unityprojects/shoot1/shoot1/docs/TEST_RESULTS_PHASE9_5_HUB_VISUAL_OVERHAUL.txt)<br>[**`docs/TEST_RESULTS_PHASE9_PLAYABLE_HUB.txt`**](file:///k:/unityprojects/shoot1/shoot1/docs/TEST_RESULTS_PHASE9_PLAYABLE_HUB.txt)<br>[**`docs/TEST_RESULTS_STAGE3_OPTIMIZATION.txt`**](file:///k:/unityprojects/shoot1/shoot1/docs/TEST_RESULTS_STAGE3_OPTIMIZATION.txt)<br>[**`docs/TEST_RESULTS_PERF_AND_REGRESSION_FIX.txt`**](file:///k:/unityprojects/shoot1/shoot1/docs/TEST_RESULTS_PERF_AND_REGRESSION_FIX.txt)<br>[**`docs/TEST_RESULTS_PHASE7_STAGE_F.txt`**](file:///k:/unityprojects/shoot1/shoot1/docs/TEST_RESULTS_PHASE7_STAGE_F.txt)<br>[**`docs/TEST_RESULTS_PHASE7_STAGE_E.txt`**](file:///k:/unityprojects/shoot1/shoot1/docs/TEST_RESULTS_PHASE7_STAGE_E.txt)<br>[**`docs/TEST_RESULTS_PHASE7_STAGE_D.txt`**](file:///k:/unityprojects/shoot1/shoot1/docs/TEST_RESULTS_PHASE7_STAGE_D.txt)<br>[**`docs/TEST_RESULTS_PHASE7_STAGE_C.txt`**](file:///k:/unityprojects/shoot1/shoot1/docs/TEST_RESULTS_PHASE7_STAGE_C.txt)<br>[**`docs/TEST_RESULTS_PHASE7_STAGE_B.txt`**](file:///k:/unityprojects/shoot1/shoot1/docs/TEST_RESULTS_PHASE7_STAGE_B.txt)<br>[**`docs/TEST_RESULTS_PHASE7_STAGE_A.txt`**](file:///k:/unityprojects/shoot1/shoot1/docs/TEST_RESULTS_PHASE7_STAGE_A.txt)<br>[**`docs/TEST_RESULTS_PHASE6_GAME_JUICE.txt`**](file:///k:/unityprojects/shoot1/shoot1/docs/TEST_RESULTS_PHASE6_GAME_JUICE.txt)<br>[**`docs/TEST_RESULTS_PHASE5_CONTENT_AND_EXPANSION.txt`**](file:///k:/unityprojects/shoot1/shoot1/docs/TEST_RESULTS_PHASE5_CONTENT_AND_EXPANSION.txt)<br>[**`docs/TEST_RESULTS_PHASE4_ARCHITECTURE_AND_PERF.txt`**](file:///k:/unityprojects/shoot1/shoot1/docs/TEST_RESULTS_PHASE4_ARCHITECTURE_AND_PERF.txt)<br>[**`docs/TEST_RESULTS_PHASE3_UI_UX_AND_MOBILE.txt`**](file:///k:/unityprojects/shoot1/shoot1/docs/TEST_RESULTS_PHASE3_UI_UX_AND_MOBILE.txt)<br>[**`docs/TEST_RESULTS_PHASE2_PROGRESSION_AND_PARTY.txt`**](file:///k:/unityprojects/shoot1/shoot1/docs/TEST_RESULTS_PHASE2_PROGRESSION_AND_PARTY.txt)<br>[**`docs/TEST_RESULTS_PHASE1_GAMEFEEL_AND_ASSETS.txt`**](file:///k:/unityprojects/shoot1/shoot1/docs/TEST_RESULTS_PHASE1_GAMEFEEL_AND_ASSETS.txt) | • **⚔️🏰 Phase 12 전투 페이싱·허브 GUI·즉시 출격 검증 (`2026-12-27`)**: **Fast-Track Domain CI 394/394 100% ALL PASS (신규 Domain 6종 PASS) + Domain/View/View.Tests 통합 컴파일 0에러 (신규 View 테스트 5종 포함 총 484개 테스트, 전 `.cs <= 500줄`, View 전투 누수 0, Blur UI 0)**<br>• **🎧 Phase 11D 앰비언스·BGM/SFX·스킬 투명도·3영웅 밴터 검증 (`2026-12-25`)**: **Unity 6 EditMode 473/473 100% ALL PASS (Domain 388 + View 85, 신규 Phase 11D Domain 6 + View 6 = 12/12 PASS, 0 Fail!) + Fast-Track Domain CI 388/388 PASS (전 `.cs <= 500줄`, View 전투 누수 0, Blur UI 0)**<br>• **✨ Phase 11C UI 스킨·연출·오프스크린 내비게이션 검증 (`2026-12-25`)**: **Unity 6 EditMode 461/461 100% ALL PASS (Domain 382 + View 79, 신규 Phase 11C View 7/7 PASS, 0 Fail!) + Fast-Track Domain CI 382/382 PASS (9-Slice GPU 전용, 상단 HUD 비겹침, 전 `.cs <= 500줄`, Blur UI 0)**<br>• **🔥 Phase 11B 아트·VFX·엘리트 오라 검증 (`2026-12-25`)**: **Unity 6 EditMode 454/454 100% ALL PASS (Domain 382 + View 72, 0 Fail!) + Fast-Track Domain CI 382/382 PASS (20종 PNG GPU 전용, 전 `.cs <= 500줄`, Blur UI 0)**<br>• **🎨 Phase 11A 전장 바이옴 배경 검증 (`2026-12-25`)**: **Fast-Track Domain CI 382/382 ALL PASS + Unity 6 EditMode View 66/66 ALL PASS (Phase 11A 신규 Domain 6 + View 6 = 12/12 PASS, 28종 PNG GPU 전용 & `BattleBiomeAtmosphere` 0에러, 전 `.cs <= 500줄`, Blur UI 0)**<br>• **🎯 Phase 10 레벨 디자인 검증 (`v1.1.1`, `2026-12-24`)**: **Fast-Track Domain CI 376/376 ALL PASS (6분 가상 페이싱 시뮬레이터 포함 신규 Domain 13종 + View 4종 추가, 전 `.cs <= 500줄`, View 전투 누수 0, Blur UI 0)**<br>• **Phase 9.6 성능 최적화 검증 (`v1.1.0`, `2026-12-24`)**: **Fast-Track Domain CI 363/363 ALL PASS (신규 Domain 4종 + View 3종 테스트 추가, 전 `.cs` 파일 <= 500줄, View 전투 누수 0, Blur UI 0)**<br>• **CI/CD & 에셋 스크립트**: Fast-Track PR CI(`scripts/ci_run_domain_tests.ps1`), 크로마키 PNG 정제 파이프라인(`scripts/process_hub_sprites.ps1`, `scripts/split_hub_sheet.ps1`), Windows + Android IL2CPP ARM64 자동 빌드 |

---

## 📌 문서 유지보수 규칙

> **개발자 작업 규칙**:
> 1. 신규 기능, UI 컴포넌트, 도메인 로직이 추가되거나 변경될 경우 해당 레이어의 서브 문서([`DOMAIN_MAP.md`](file:///k:/unityprojects/shoot1/shoot1/docs/app_map/DOMAIN_MAP.md), [`VIEW_MAP.md`](file:///k:/unityprojects/shoot1/shoot1/docs/app_map/VIEW_MAP.md), [`TESTS_AND_TOOLS_MAP.md`](file:///k:/unityprojects/shoot1/shoot1/docs/app_map/TESTS_AND_TOOLS_MAP.md))에 즉시 반영하고 사용자에게 보고합니다.
> 2. 최상위 아키텍처나 주요 레이어 간 흐름에 변경이 있을 경우 본 `APP_MAP.md`의 Mermaid 다이어그램 및 링크 인덱스를 갱신합니다.
