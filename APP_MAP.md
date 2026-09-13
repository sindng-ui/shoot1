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
        GB --> SV[SoundManagerView & 32-Ch Pool]
        GB --> PAH[ProceduralAudioHelper]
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
        GB --> CSU[CharacterSelectUiView]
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
        GB --> BDC[BastionDefenseController (Act 2 Timeline, Wave Manager & Boss Phase Transitions)]
        BDC --> ACV[ArcaneCoreView (Central Bastion Crystal)]
        ACV --> AARV[ArcaneCoreAuraRingView (5m Rotating Guardian Aura)]
        ACV --> ACHB[ArcaneCoreHealthBarView (World Floating Canvas & Catch-up Fill)]
        HUD --> ACWV[ArcaneCoreWarningVignetteView (Core HP < 30% Warning Siren 0-GC Radial Glow)]
        BDC --> BBP[BalthazarBossPatternController (Tank Flamethrower/SiegeLaser & Berserk Leap/Whirlwind)]
        BBP --> BSH[BalthazarSpriteHelper (Procedural 28x28 Tank & 24x24 Warlord Sprites)]
        GB --> RSEC[RailShooterEscapeController (Moving Rail-Shooter Escape Finale)]
        BDC -.->|Boss Defeated| RSEC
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
        ACE[ArcaneCoreEntity (HP 3000, Armor 12, Aura 5.5m, i-frame 0.15s)]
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
| **🌐 Domain Layer** | [**`docs/app_map/DOMAIN_MAP.md`**](file:///k:/unityprojects/shoot1/shoot1/docs/app_map/DOMAIN_MAP.md) | • **엔티티 & 스탯**: `PlayerEntity`, `CompanionEntity`, `MonsterEntity`, `ArcaneCoreEntity`, **`DimensionalCarriageEntity` (Act 2 Step 5 차원 마차: HP 3,000, 방어력 10, 45초 탈출 타임라인, 영웅 3인 탑승 앵커 트래킹)**<br>• **공성 몬스터 & 보스 & 추격 괴수**: `MonsterTargetType`, 공성 4종, 보스 발타자르 2단 페이즈(전차 & 본체), **`PursuitGargoyle` 20 (공중 추격 가고일 HP 450, 이속 5.0, 마차 급습 AI)**<br>• **도메인 이벤트**: `EventBus`, `CarriageDamagedEvent`, `CarriageDestroyedEvent`, `CarriageProgressUpdatedEvent`, `CarriageEscapedEvent` 등 |
| **🎮 Presentation Layer** | [**`docs/app_map/VIEW_MAP.md`**](file:///k:/unityprojects/shoot1/shoot1/docs/app_map/VIEW_MAP.md) | • **Act 2 피날레 차원 마차 레일슈터 (Act 2 Step 5)**: **`RailShooterEscapeController` (45초 초고속 탈출전 시퀀서, 편대 급습 ➔ 탄막 폭격 ➔ 엘리트 가고일 돌진 ➔ 차원 포탈 돌입 ➔ 승리 연출)** + **`DimensionalCarriageView` (마차 본체, 듀얼 바퀴 초고속 회전 애니메이션, 도로 럼블 진동, 3인 원정대 탑승 앵커 동기화, 피격 플래시)** + **`DimensionalCarriageSpriteHelper` (32x24 섀시, 12x12 룬 바퀴, 속도선 0-GC 텍스처)** + **`CarriageEscapeProgressBarView` (화면 상단 탈출 진행도 0~100% 바, 미니 마차 아이콘 포탈 이동, 마차 내구도 HP 표기)**<br>• **요새 수호 & 보스전**: `BastionDefenseController` (발타자르 격파 시 마차 탈출전으로 핸드오프), `BalthazarBossPatternController`, `ArcaneCoreWarningVignetteView`, `ArcaneCoreView`, `CompanionTacticsButtonView`, `MonsterView`, `DevCheatButtonHelper` (Row 14 마차 탈출전 시작 & 수리 버튼) |
| **🗺️ Roadmap & Design** | [**`docs/PLAN_ACT_EXPANSION_ACT1_TO_ACT4.md`**](file:///k:/unityprojects/shoot1/shoot1/docs/PLAN_ACT_EXPANSION_ACT1_TO_ACT4.md)<br>[**`docs/PLAN_ACT2_BASTION_DEFENSE_DETAILED.md`**](file:///k:/unityprojects/shoot1/shoot1/docs/PLAN_ACT2_BASTION_DEFENSE_DETAILED.md)<br>[**`docs/PLAN_ACT2_STEP5_WAGON_RAIL_SHOOTER.md`**](file:///k:/unityprojects/shoot1/shoot1/docs/PLAN_ACT2_STEP5_WAGON_RAIL_SHOOTER.md) | • **Act 1~4 대서사 로드맵 & Act 2 5대 단계 전체 완성**: Step 1(아케인 코어) ➔ Step 2(공성 4종) ➔ Step 3(동료 전술 지휘) ➔ Step 4(보스 발타자르 2단 페이즈) ➔ **Step 5(피날레 차원 마차 레일슈터 탈출전) 전체 100% 구현 완료!** |
| **🧪 Tests & Pipeline** | [**`docs/app_map/TESTS_AND_TOOLS_MAP.md`**](file:///k:/unityprojects/shoot1/shoot1/docs/app_map/TESTS_AND_TOOLS_MAP.md) | • **단위 테스트**: **`DimensionalCarriageTests` 6종 + `BalthazarBossTests` 4종 + `ArcaneCoreEntityTests` 7종 + `SiegeMonsterAiTests` 4종 + `CompanionTacticsTests` 4종 (총 25종 ALL PASS: `docs/TEST_RESULTS_ACT2_STEP5_WAGON.txt`)**<br>• **빌드/검증 도구**: `scratch/build_and_run_direct_tests.sh` (25개 테스트 검증), `scratch/check_view_compile.sh` (View 레이어 0 컴파일 에러 빌드 검증) |

---

## 📌 문서 유지보수 규칙

> **개발자 작업 규칙**:
> 1. 신규 기능, UI 컴포넌트, 도메인 로직이 추가되거나 변경될 경우 해당 레이어의 서브 문서([`DOMAIN_MAP.md`](file:///k:/unityprojects/shoot1/shoot1/docs/app_map/DOMAIN_MAP.md), [`VIEW_MAP.md`](file:///k:/unityprojects/shoot1/shoot1/docs/app_map/VIEW_MAP.md), [`TESTS_AND_TOOLS_MAP.md`](file:///k:/unityprojects/shoot1/shoot1/docs/app_map/TESTS_AND_TOOLS_MAP.md))에 즉시 반영하고 사용자에게 보고합니다.
> 2. 최상위 아키텍처나 주요 레이어 간 흐름에 변경이 있을 경우 본 `APP_MAP.md`의 Mermaid 다이어그램 및 링크 인덱스를 갱신합니다.
