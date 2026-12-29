# 🧪 HappyShoot Tests, Tools & Skills Map (`TESTS_AND_TOOLS_MAP`)

> [← 전체 지도 (`APP_MAP.md`)](../../APP_MAP.md) · 관련 맵: [Domain Core](DOMAIN_CORE_MAP.md) · [View Core & Modes](VIEW_CORE_AND_MODES_MAP.md) · [Docs & History](DOCS_AND_HISTORY_MAP.md)

> **경로**: `Assets/tests/`, `Assets/Editor/`, `scripts/`, `.github/workflows/`, `.agents/skills/`, `important/`  
> **현황**: NUnit **615케이스 (103파일: Domain 460 + View 155)** · CI 8대 가드레일 PASS · 밸런스 매트릭스 12/12 KPI PASS · View 싱글톤 `<= 8` 래칫 LIVE PASS

---

## 1. NUnit 단위 테스트 스위트 (`Assets/tests/`, 103파일 · 615케이스)

| 테스트 스위트 파일 | 대상 모듈 | 핵심 검증 범위 & 결과서 |
| :--- | :--- | :--- |
| `CooldownHasteAndFeverPacingTests.cs` + `PortalAndPauseHudFixViewTests.cs` | `CooldownHastePolicy`, `FeverGaugeSystem`, `DimensionPortalView`, `Act1SurvivalModeController`, `PauseMenuUiView` | 스킬 가속 점감(62% 상한/0.35x/0.22s), 피버 18s 쿨/충격파, Act 1 차원문 레이어/보석 회수/포인터, Pause HUD 요약 (`TEST_RESULTS_FEVER_HASTE_AND_ACT1_PORTAL_FIX.txt`) |
| `HeroRigVisualIntegrityTests.cs` | `HeroChibiUnlit.shader`, `HeroChibiShaderController`, `CompanionLocomotionHelper`, `CompanionView` | 원거리 `_ShearPivotWS` 피벗 동기화/0-전단, 동료 근접 히스테리시스·가감속·플립 데드존·18m 워프 동기화 (`TEST_RESULTS_HERO_SHADER_SPLIT_AND_COMPANION_JITTER_FIX.txt`) |
| `RuntimeConsoleFixGuardTests.cs` | `HappyShootMixer.mixer`, `SoundManagerView`, `ProceduralSlashRibbonMesh` | 4버스 AudioMixer 노출 파라미터 GUID 정합성·무경고 SetFloat, 44버텍스 검기 리본 연속 슬래시/잔상 차단 (`TEST_RESULTS_CONSOLE_AUDIO_AND_SLASH_RIBBON_FIX.txt`) |
| `Phase20BalanceMatrixKpiTests.cs` + `Phase20ConfigParityAndGuardViewTests.cs` | `HeadlessBalanceSimulator`, `SkillBalanceJsonReader`, `Balance*`, `RelicManager`, `SkillConfigRepository` | `AppVersion v2.0.0`, 12/12 KPI 매트릭스(3영웅·8보스 TTK·Act 1~4·파티·재앙 0~10), `JsonUtility` 1:1 동치, 0-GC 재진입 가드 (`TEST_RESULTS_PHASE20_BALANCE_SIM_AND_POLISH.txt`) |
| `Phase19AscensionEconomyCodexChallengeTests.cs` + `Phase19CodexChallengeForgeAndPortalViewTests.cs` | `AscensionMutatorRules`, `ActTargetedGemDropPolicy`, `RelicManager`, `Codex*`, `RuneTranscendencePolicy`, `SeededChallengeDirector`, View 5종 | 재앙 1~10단 변이, Act별 보석 파밍/무한 축복, 성물 18종, 도감 11진화/29몬스터, 룬 초월 ★+1~+5, 시드 챌린지, Schema v4 (`TEST_RESULTS_PHASE19_ASCENSION_ECONOMY_CODEX_AND_CHALLENGE.txt`) |
| `Phase18CampaignEventsAndCampfireTests.cs` + `Phase18EventsMutatorAndCampfireViewTests.cs` | `Act3VolcanoSimulation`, `Act4VoidSimulation`, `FieldObjectManager`, `StrategicEventDirector`, `EndlessMutatorSystem`, `CampfireIntermissionDirector` | Act 3·4 3페이즈, 바이옴 오브젝트 4종/날씨 2종, 전략 이벤트 3종, 횡스크롤 포탈, 무한 8변이, 야영지 정비 (`TEST_RESULTS_PHASE18_CAMPAIGN_EVENTS_AND_CAMPFIRE.txt`) |
| `Phase17BossPhaseBreakAndFinisherTests.cs` + `Phase17BossPatternsAndFinisherViewTests.cs` | `BossPhaseAndBreakPolicy`, `BossEncounterCatalog`, `BossFinisherResolver`, 보스 패턴 컨트롤러, `BossHealthBarView` | 보스 3페이즈(65%/30%)·숨고르기, 브레이크/3.5s 그로기, 중간보스 2종, 처형 컷인/보너스 보석, HUD 비겹침 (`TEST_RESULTS_PHASE17_BOSS_3PHASE_AND_FINISHER.txt`) |
| `Phase16MonsterRolesAndSquadTests.cs` + `Phase16TacticalVisualAndSquadViewTests.cs` | `MonsterArchetypeCatalog`, `MonsterEntity.TacticalBehavior`, `MonsterHazardZoneSimulation`, `SquadFormationDirector` | 전 29종 8역할군, 고유 전술 AI·전조 캔슬, 24슬롯 해저드 풀, 엘리트 6종(`Aegis`/`PhaseBlink`), 4대 스쿼드 포메이션 (`TEST_RESULTS_PHASE16_MONSTER_ROLES_AND_SQUADS.txt`) |
| `Phase15HeroSkillEvolutionAndTrinityTests.cs` + `Phase15StartSkillAndTrinityViewTests.cs` | `HeroClassCatalog`, `SolarWheelEffect`, `BlizzardNovaEffect`, `GuestCompanionTrialDirector`, `TrinityBurstSystem`, `StartSkillSelectorView` | 전 클래스 시작 스킬 3~4종, `SolarWheel` 6검날/탄막 요격, `BlizzardNova` 통합, 게스트 동료, 트라이니티 버스트 (`TEST_RESULTS_PHASE15_HERO_SKILLS_AND_TRINITY.txt`) |
| `Phase14DifficultyAndStarterBoostTests.cs` + `Phase14ScalingAndStarterViewTests.cs` | `DifficultyCurveResolver`, `ExpeditionStarterBoost`, `WavePressureBalancer`, `MonsterScalingCalculator`, `GameFlowDirector` | 통합 난이도 SSOT 0-GC, Act 1~4/무한 스케일링, OCP/DIP 정책 주입, Act 2~4 단독 출격 스타터 부스트 (`TEST_RESULTS_PHASE14_DIFFICULTY_SSOT.txt`) |
| `Architecture/Stage5HeroAndSkillPipelineTests.cs` + `Architecture/Stage5RigAndVfxArchetypeGuardTests.cs` | `SkillIds`, `HeroClassCatalog`, `ExpeditionParty`, `SkillFieldSimulation`, 4종 통합 VFX, `PerformanceDiagnosticsHudView` | 33종 `SkillIds`, 동적 파티, 6패밀리 스킬 필드 결정론, 4종 비-싱글톤 VFX, 구 11매니저 삭제 & 싱글톤 `<= 8` (`TEST_RESULTS_PHASE13_STAGE5.txt`) |
| `Architecture/Stage4DataDrivenMonsterAndWaveTests.cs` + `Architecture/Stage4BossPatternAndVisualGuardTests.cs` | `SeededRandomSource`, `CampaignWaveSchedules`, `MonsterArchetypeCatalog`, `BossPatternDispatcher`, `MonsterVisualRegistry` | 시드 결정론 웨이브, 29종 카탈로그/JSON `Overrides`, 7보스 패턴 통일, 무한 보스 러시, 샌드박스 3페이지 (`TEST_RESULTS_PHASE13_STAGE4.txt`) |
| `Architecture/Stage3ExpeditionLaunchRequestTests.cs` + `Architecture/Stage3ModeFlowGuardTests.cs` | `ExpeditionLaunchRequest`, `BiomeThemeChangedEvent`, `GameFlowDirector`, `SideScrollModeController` | 9모드 순환 전환, `ReturnToHub()` 0-리로드, `FindObjectsByType` 0건, 싱글톤 래칫 `<= 12`, F3 Flow 텔레메트리 (`TEST_RESULTS_PHASE13_STAGE3.txt`) |
| `Architecture/Stage2AssetRegistryGuardTests.cs` | `UnifiedSpriteLoader`, `MonsterVisualRegistry`, `BattleVfxArtCatalog`, `BiomeVisualRegistry` | 29종 몬스터 0-GC 조회, 표준 4대 `Resources/` GPU-Only & `.meta` GUID 보존, `ClearAllCaches()` (`TEST_RESULTS_PHASE13_STAGE2.txt`) |
| `Architecture/ArchitectureContractTests.cs` + `Architecture/ViewArchitectureGuardTests.cs` | `MonsterDefinition`, `BiomeThemeCatalog`, `GameSessionEntity`, `skill_configs.json`, `HeroCharacterRigView`, `HappyShoot.View` | 29종 스탯/비주얼 골든 스냅샷, 9모드 불변식/워터마크, SSOT JSON, 불변 자식 계층, 싱글톤 래칫 (`TEST_RESULTS_PHASE13_STAGE0/1.txt`) |
| `Phase12CombatPacingAndCounterplayTests.cs` + `Phase12HubUxAndSkinViewTests.cs` | `EnemyProjectileSimulation`, `WavePressureBalancer`, `DashConfigData`, `HubUiSkinHelper`, `HubPortalGateUiView` | 원거리 전조 0.35s, 탄막 Soft Cap 18/교대 예산, 2스택 탄막 소거 대시, 허브 9-Slice GPU-Only (`TEST_RESULTS_PHASE12_COMBAT_PACING_AND_HUB_UX.txt`) |
| `Phase11DAudioSettingsAndBanterTests.cs` + `Phase11DAudioVfxAndBanterViewTests.cs` | `AudioEvents`, `GameSettings`, `HeroBanterDirector`, `SoundClipCatalogResolver`, `BiomeAmbiencePlayer`, `SkillVfxOpacityHelper` | 신규 BGM/SFX/앰비언스, 스킬 투명도 20~100%, 3영웅 전투 밴터 쿨다운·로테이션 (`TEST_RESULTS_PHASE11D_AUDIO_QOL_AND_BANTER.txt`) |
| `Phase11CUiAndNavigationViewTests.cs` | `FantasyUiSkinHelper`, `HpBarDamageTrailView`, `OffscreenIndicatorOverlayView`, `BossIntroBannerView`, `ScreenTransitionView` | 9-Slice GPU-Only 7종, 상단 HUD 6요소 비겹침, HP 트레일, 오프스크린 6슬롯, 보스 컷인/페이드 (`TEST_RESULTS_PHASE11C_UI_SKIN_AND_NAVIGATION.txt`) |
| `Phase11BArtAndVfxViewTests.cs` | `Phase11BArtLoader`, `MonsterEliteAffixVisual`, `BattleMoodVignetteView`, `ElementalReactionVfxManagerView` | 20종 PNG GPU-Only, 엘리트 오라/리바인드 복구, 무드 비네트 Overdraw 0%, 원소 반응 3종 분화 (`TEST_RESULTS_PHASE11B_ART_AND_VFX.txt`) |
| `Phase11ABiomeBackgroundTests.cs` + `Phase11ABiomeBackgroundViewTests.cs` | `BiomeThemeCatalog`, `InfiniteBiomePropLayout`, `BattleBiomeAtmosphere.shader`, `BiomeArtLoader`, `BackgroundManager` | Act 1~4 바이옴/무한 순환, 결정론 프롭·안전 여백, 28종 PNG GPU-Only, URP 셰이더 (`TEST_RESULTS_PHASE11A_BIOME_BACKGROUNDS.txt`) |
| `Phase10LevelDesignAndPacingTests.cs` + `Phase10LevelDesignViewTests.cs` | `LevelSystem`, `GemManager`, `BattleEventDirector`, `FeverGaugeSystem`, `RelicManager`, `AscensionContract`, `RunBountyManager` | 6분 페이싱 시뮬, 3단 S-커브, Vacuum 희소화, 6대 룰 브레이커, 성물 12종, 재앙 0~10단 (`TEST_RESULTS_PHASE10_LEVEL_DESIGN.txt`) |
| `Phase9PerformanceOptimizationTests.cs` + `Phase9PerformanceOptimizationViewTests.cs` | `GemManager`, `GameSettings`, `HitFlashMaterialHelper`, `HitImpactParticleManagerView`, `MonsterMotionChoreographer` | 250+ 젬 무손실 병합, `PerformancePreset`, 무-MPB 프리셋 플래시, 50동시 타격 프레임 예산, 군집 LOD (`TEST_RESULTS_PHASE9_6_PERF_OPTIMIZATION.txt`) |
| `Phase9HubSanctuaryTests.cs` + `Phase9HubSanctuaryViewTests.cs` | `HubWalkableRegion`, `HubFacilityRegistry`, `HubSanctuaryState`, `HubCosmicVoid.shader`, `HubCustomArtLoader`, `HubWorldVisualBuilder` | 플레이어블 허브 부유섬 클램프, 8시설 레지스트리, 시안 C 9종 PNG GPU-Only, 짚단 허수아비 (`TEST_RESULTS_PHASE9_PLAYABLE_HUB.txt`) |
| `Phase8PerfAndRegressionTests.cs` + `Phase8PerfAndRegressionViewTests.cs` | `GameSessionEntity`, `DamageTextManager`, `OrbitingBladesEffect`, `EventBus`, `HitFlashMaterialHelper`, `HeroPartSpriteCatalog`, `NonDrawingGraphic` | 0-GC 실측 가드, `EventBus` 재진입, O(1) swap-back 풀, MPB 배칭 복구, URP 셰이더 3종 (`TEST_RESULTS_PERF_AND_REGRESSION_FIX.txt`) |
| `Phase7Stage{A..F}*Tests.cs` (11파일) | `CooldownTrigger`, `HeroWeaponTierResolver`, `VerletChain4Solver`, `HeroStageDResolver`, `HeroChibiUnlit`, `MonsterStageFMotionMath` | Stage A~F 모션 코어, 파츠 리깅/무기 19종, 2차 물리/표정, 파티 연출, 셰이더/컷라인, 모션 놀이터 (`TEST_RESULTS_PHASE7_STAGE_{A..F}.txt`) |
| `Phase6GameJuiceTests.cs` | `GameJuiceConfigData`, `HitWeightClassifier`, `MonsterEntity.PhysicsAndPoise`, `CombatHitResolver` | 4단 프리셋, 5티어 무게, 물리 넉백/포이즈/볼링 연쇄, 방향성 피격/처치 (`TEST_RESULTS_PHASE6_GAME_JUICE.txt`) |
| `Phase5ElementalAndRoleTests.cs` + `Phase5WorldMeterAndModesTests.cs` | `ElementalReactionResolver`, `CompanionRoleResolver`, `FieldObjectManager`, `DamageMeterTracker`, `AchievementManager`, Act 3~4/무한 | 융해/과부하/초전도·공명 태그, 동료 트라이니티 역할, 필드 오브젝트, 딜 미터기, 도전과제 15종 (`TEST_RESULTS_PHASE5_CONTENT_AND_EXPANSION.txt`) |
| `Phase4SpatialAndSessionTests.cs` + `Phase4DomainCombatTests.cs` | `SpatialGrid2D<T>`, `GameSessionEntity`, 7대 Domain Combat Resolver | 버킷 풀 512/프루닝, 9모드 전이, 7대 순수 C# 전투 리졸버 통합 검증 |
| `Phase3UiUxAndMobileTests.cs` · `Phase2ProgressionTests.cs` + `Phase2PartyAndCombatTests.cs` · `Phase1GameFeelAndAudioTests.cs` · `Phase0StabilizationTests.cs` | `SafeAreaCalculator`, `LevelUpQueue`, `OnboardingTutorialTracker`, `SkillTreeManager`, `RuneManager`, `ExpeditionParty`, `AudioEvents` | 노치/레벨업 큐/온보딩/Raw 이모지 0건, 성좌 54노드/룬/3영웅 교대, 오디오/히트스톱, Phase 0 회귀 (`TEST_RESULTS_PHASE0~3.txt`) |
| Act 2 & 개별 도메인 스위트 (`DimensionalCarriageTests`, `BalthazarBossTests`, `SiegeMonsterAiTests`, `CompanionTacticsTests`, `ArcaneCoreEntityTests`, `SandboxResetTests`, `RuneSystemTests`, `WizardStaffPlacementTests`, `Warrior/Wizard/Ranger*SkillsTests`, `GreatswordSlashTests`, `OrbitingBladesTests`, `SkillEvolutionTests`, `PassiveItemsTests`, `CriticalStrikeTests`, `StatusEffectTests`, `LevelSystemTests`, `MonsterVarietyTests`, `TreasureChestTests`, `GameSessionTests`, `MetaShopTests`, `MetaSaveDataTests`, `AudioEventsTests`, 기타 Core 16종) | Act 2 요새/마차/발타자르, 스킬/진화/패시브/상태이상, 메타/세션/공간분할/풀 | 코어·마차·공성 AI·동료 전술, 샌드박스 초기화, 룬/지팡이 8방향, 직업 스킬·진화·크리·상태이상·세이브·이벤트버스·공간그리드 핵심 단위 테스트 |

---

## 2. Editor Build & Asset Automation (`Assets/Editor/`, 12파일)

| 파일명 | 주요 클래스 | 기능 요약 |
| :--- | :--- | :--- |
| `BuildScript.cs` | `BuildScript` | Windows 64-bit / Android IL2CPP ARM64 (APK/AAB) 원클릭 에디터 & 배치모드 빌드 |
| `Phase1AssetPipelineTool.cs`, `Phase1AudioPipelineBuilder.cs` | `Phase1AssetPipelineTool`, `Phase1AudioPipelineBuilder` | 71 스프라이트/`SpriteAtlas` v2/`ArtPackCatalog` 및 4버스 `AudioMixer`/오디오 카탈로그 일괄 베이크 |
| `Phase3UiIconGenerator.cs`, `Phase3UiIconDrawPrimitives.cs`, `Phase3UiAssetPipelineTool.cs`, `Phase3TmpFontBaker.cs` | `Phase3UiIconGenerator`, `Phase3UiAssetPipelineTool`, `Phase3TmpFontBaker` | 52종 판타지 UI 아이콘·`Pretendard` TMP SDF 폰트·`Atlas_UiIcons`·`UiIconCatalog` 결정론적 베이크 |
| `Phase6GameJuicePipelineTool.cs` | `Phase6GameJuicePipelineTool` | URP `Renderer2D.asset`에 `ShockwaveDistortionRendererFeature` 멱등 등록 및 셰이더 검증 |
| `Phase7CharacterArtPipelineTool.cs`, `Phase7WeaponArtGenerator.cs`, `Phase7HeroPartsGenerator.cs`, `Phase7PixelArtCanvas.cs` | `Phase7CharacterArtPipelineTool`, `Phase7WeaponArtGenerator`, `Phase7HeroPartsGenerator` | 무기 19종 & 관절 파츠 42종 세그멘테이션·외곽선 생성 및 `Atlas_Characters.spriteatlasv2` 베이크 |

---

## 3. CI/CD, Scripts, Guardrails & Agent Skills (`scripts/`, `.github/`, `.agents/`, `important/`)

| 파일 경로 | 구분 | 역할 및 핵심 인터페이스 |
| :--- | :--- | :--- |
| `scripts/ci_run_domain_tests.ps1` | Fast-Track CI (Windows) | 8대 정적 가드레일(500줄·전투누수 0·Blur 0·스텁 0·SSOT·Resources·구 스킬뷰 0·`check_app_map.ps1`) + Pure C# Domain NUnit 전체 실행 |
| `scripts/ci_run_domain_tests.sh` | Fast-Track CI (Linux) | GitHub Actions용 8대 정적 가드레일(1~8번 `.ps1` 1:1 동기화) + `dotnet test` Domain NUnit 전체 실행 |
| `scripts/check_app_map.ps1` | APP_MAP 검증기 | 허브(`<= 120줄/12 KB`)·하위 맵(`<= 150줄/30 KB`)·`file:///` 0건·상대 링크·고아 맵·복귀 링크·인프라/도구 커버리지 자동 검증 |
| `scripts/ci_run_view_tests.ps1` | Unity EditMode CI | Unity 6 Batchmode EditMode 실행 + 에디터 잠금 시 오프라인 4-어셈블리 통합 컴파일 자동 폴백 (`-RequireUnityRunner`) |
| `scripts/run_balance_sim.ps1` | 밸런스 시뮬레이터 CLI | v1(`-DurationSeconds`) + v2(`-Matrix -GateCheck -Seeds -ReportOut`) 12/12 KPI 게이트 검증(실패 ExitCode `2`) |
| `scripts/archive_old_plans.ps1` | 계획서 아카이버 | `docs/` 루트 7일 경과 `*plan*.md`를 `docs/history/`로 자동 이관 (`-Days 7`, `-DryRun` 지원) |
| `scripts/process_biome_tiles.ps1`, `scripts/process_hub_sprites.ps1`, `scripts/split_hub_sheet.ps1` | 아트 전처리 파이프라인 | 바이옴 타일/프롭 리사이즈 및 크로마키 BFS 플러드필·Despill·2×2 시트 자동 분할 |
| `.github/workflows/ci-tests.yml`, `.github/workflows/build.yml`, `.github/workflows/activation.yml` | GitHub Actions | PR Fast-Track Domain CI + Unity EditMode 테스트, Windows/Android IL2CPP 자동 빌드·릴리스, `.alf` 라이선스 활성화 ([설정 매뉴얼](../GITHUB_ACTIONS_SETUP.md)) |
| `.agents/skills/final-check/SKILL.md` | Agent Skill | `"최종 점검 해줘"` 트리거: Unity/C# 4축(Zero-GC·CPU·Rendering/UI·Architecture/Regression) 정밀 감사 & 자동 검증 스킬 |
| `important/performance_and_arch_guardrails.md` | 필수 숙지 가드레일 | 새 대화/날짜 변경 시 자동 숙지되는 HappyShoot 4대 성능·아키텍처 불변식 1페이지 SSOT |
| `.antigravityignore` | 컨텍스트 최적화 | Unity 대용량 캐시/빌드 디렉터리(`Library/`, `Logs/`, `Builds/`, `Temp/`, `obj/` 등) 에이전트 스캔 제외 |
