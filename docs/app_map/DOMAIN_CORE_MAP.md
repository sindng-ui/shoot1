# ⚙️ HappyShoot Domain Core Map (`DOMAIN_CORE_MAP`)

> [← 전체 지도 (`APP_MAP.md`)](../../APP_MAP.md) · 관련 맵: [Domain Meta](DOMAIN_META_MAP.md) · [View Core & Modes](VIEW_CORE_AND_MODES_MAP.md) · [Tests & Tools](TESTS_AND_TOOLS_MAP.md)

> **경로**: `Assets/src/HappyShoot.Domain` (`noEngineReferences: true`)  
> **범위**: 엔티티·파티·몬스터/웨이브·스킬·`SkillFieldSimulation`·전투 리졸버·`HeadlessBalanceSimulator`·이벤트·공간분할

---

## 1. Entities, Party & World Objects

| 영역 | 주요 파일 | 핵심 클래스 / 구조체 | 요약 |
| :--- | :--- | :--- | :--- |
| **Player** | `Entities/PlayerEntity.cs` + `.CombatModifiers.cs` | `PlayerEntity` (`partial`), `ISpatialEntity` | 이동·스탯/패시브·i-frame·수호 오라·크리티컬·`AwakeningProcessor`·거울반사/피버/성물 + Phase 18 용암면역/피의계약/모닥불온기/무한변이 + Phase 19 재앙 7단 회복효율(-25%)·신규 성물 6종 + **스킬 가속(`RawCooldownHasteRatio`/`TotalSkillHastePoints`)·`CooldownHastePolicy` 점감 쿨감(상한 62%)** |
| **Stats** | `Entities/CharacterStats.cs`, `DashConfigData.cs` | `CharacterStats`, `DashConfigData` | 기본 스탯 모델(영구 가속 상한 `1.00f`=100 Haste) + 대시 2스택·`3.2s` 쿨·`0.30s` 무적 설정 |
| **Hero Catalog** | `Entities/HeroClassCatalog.cs`, `PlayerClassFactory.cs` | `HeroClassCatalog`, `HeroClassDefinition`, `HeroTagInSpec`, `HeroTagInKind`, `PlayerClassFactory`, `CharacterClassType` | **Stage 5 · Phase 15**: 전사(3종)·궁수(3종)·마법사(4종) 클래스별 시작 스킬 카탈로그(`IsValidStartSkillForClass`), 기본 스탯·동료 스킬 풀·태그-인 스펙 O(1) 0-GC SSOT |
| **Party** | `Entities/ExpeditionParty.cs` + `.TagIn.cs`, `PartyMemberSlot.cs`, `Party/HeroBanterDirector.cs`, `Party/GuestCompanionTrialDirector.cs` | `ExpeditionParty` (`partial`), `PartyMemberSlot`, `HeroBanterDirector`, `GuestCompanionTrialDirector`, `IGuestCompanionPolicy` | **Stage 5 · Phase 15**: 동적 `List<PartyMemberSlot>`(4인+ 지원) + 태그-인 3초 시너지(궁수 태그-인 감전/Lightning 부여) + 0-GC 3영웅 밴터 + **1회차 Act 1 Boss 1 격파 게스트 전사 합류 체험(영구 세이브 무오염)** |
| **Companions** | `Entities/CompanionEntity.cs`, `CompanionTacticsMode.cs`, `CompanionSkillInstance.cs` | `CompanionEntity`, `CompanionType`, `CompanionTacticsMode`, `CompanionSkillInstance` | AI 동료 3종(`Assault`/`DefendCore`), `RebindOwner`, 패시브 1/3 스케일링(`CooldownHastePolicy` 점감 연동), `TryConsumeAnticipation` 0ms 예비동작 |
| **Bastion / Wagon** | `Entities/ArcaneCoreEntity.cs`, `DimensionalCarriageEntity.cs` | `ArcaneCoreEntity`, `DimensionalCarriageEntity` | Act 2 아케인 코어(HP 3000, 5.5m 오라, 슈퍼노바) 및 피날레 차원 마차(HP 3000, 45초 탈출 타임라인) |
| **Gems & Chests** | `Gems/ExpGemEntity.cs`, `GemStoneEntity.cs`, `VacuumOrbEntity.cs`, `GemManager.cs`, `Gems/GemDropDistributionPolicy.cs`, `Chests/TreasureChestEntity.cs`, `TreasureChestManager.cs` | `ExpGemEntity`, `GemStoneEntity`, `VacuumOrbEntity`, `GemManager`, `IGemDropPolicy`, `ActTargetedGemDropPolicy`, `TreasureChestManager` | 0-GC O(1) swap-back 보석 풀, 250개+ 4m 셀 무손실 병합, 진공 오브 희소화(`1/900`), **Phase 19 Act별 3색 보석 타겟 파밍(Act 2 루비·Act 3 루비+자수정·Act 4 에메+자수정·무한 65% 선택 축복)**, 1/3/5성 잭팟 상자 |
| **Projectiles** | `Projectiles/ProjectileEntity.cs`, `ProjectileManager.cs` | `ProjectileEntity`, `ProjectileManager` | 관통·미니 AoE(`CombatHitResolver` 경유), **Phase 15 `StormBow`/`TagRanger` 감전(`ApplyShock`+`DamageType.Lightning`) 부여**, 활성 상한 256 캡 + O(1) swap-back |

---

## 2. Monsters & Deterministic Waves

| 영역 | 주요 파일 | 핵심 클래스 / 구조체 | 요약 |
| :--- | :--- | :--- | :--- |
| **Monster Entity** | `Entities/MonsterEntity.cs` + `.AiAndStatus.cs` + `.PhysicsAndPoise.cs` + `.EliteAffix.cs` + `.TacticalBehavior.cs` + `.BossPhaseAndBreak.cs` | `MonsterEntity` (`partial`) | 6분할(코어/피격/스쿼드 · AI/상태이상 · 넉백/포이즈/볼링 · 엘리트 수식어 6종 · 고유 전술 AI · **Phase 17 보스 3페이즈 65%/30%, 0.6s 숨고르기, 골든 브레이크/3.5s 그로기 +40% 피증, `BossVariantId` 오버라이드**) |
| **Catalog & SSOT** | `Entities/MonsterType.cs`, `MonsterArchetypeModels.cs`, `MonsterArchetypeCatalog.cs`, `BossEncounterCatalog.cs`, `MonsterTuningConfig.cs` | `MonsterType`, `MonsterDefinition`, `MonsterArchetypeSpec`, `BossEncounterCatalog`, `BossVariantSpec` | **Stage 4 · Phase 16~17**: 전 29종 O(1) 정적 배열 + 8대 전술 역할군 + **OCP 중간보스 카탈로그(`MagmaColossus`·`VoidExecutor`, 29종 스냅샷 100% 보존)** |
| **Spawner & Hazards** | `Entities/MonsterSpawner.cs`, `Combat/MonsterHazardZoneSimulation.cs` | `MonsterSpawner`, `MonsterHazardZoneSimulation` | 1,280 풀링, O(1) swap-back, `SpawnBossVariant`, **Phase 19 `ActiveBossPhasePolicy` 재앙 보스 정책 주입**, 24슬롯 0-GC 해저드 풀, 소환수 상한, 사망 기믹, 지휘관 격파 취약 |
| **Random & Waves** | `Common/IRandomSource.cs`, `Waves/WaveScheduleModels.cs`, `Waves/Act1WaveDirector.cs`, `Waves/SquadFormationDirector.cs` | `IRandomSource`, `SeededRandomSource`, `CampaignWaveSchedules`, `Act1WaveDirector`, `SquadFormationDirector`, `ISquadFormationPolicy` | **Stage 4 · Phase 16**: 시드 결정론 웨이브 + **4대 전술 스쿼드 포메이션(`EncirclementRing`/`PhalanxEscort`/`CrossCharge`/`SiegeWave`, 0-GC, 보스전 자동 억제, Act 1~4/무한 공용)** |

---

## 3. Skills, Passives & Evolutions

| 분류 | 파일명 | 요약 |
| :--- | :--- | :--- |
| **SSOT & 코어** | `Skills/SkillIds.cs`, `CompositeSkill.cs`, `CombatHitResolver.cs`, `ISkillComponents.cs`, `AlwaysTrigger.cs`, `CooldownTrigger.cs`, `ClosestEnemyTargeter.cs`, `SelfTargeter.cs`, `MultiShotEffect.cs` | **Stage 5 · Phase 15 · 스킬 가속 SSOT**: 기본 11·진화 11(`SolarWheel` 포함)·패시브 9·태그-인/궁극기 4(`TrinityBurst` 포함) 상수 및 0-GC 진화→기본 매핑(`SolarWheel→Orbital` 룬 자동 승계), `CompositeSkill` `CooldownHastePolicy` 최저 배율 `0.35x`/최소 쿨 `0.22s` 적용, 0-GC 중앙 타격 파이프라인(`CombatHitResolver`) |
| **설정 & 진화** | `Skills/SkillConfigModels.cs`, `SkillTuningAuxiliaryModels.cs`, `Evolution/SkillEvolutionManager.cs`, `Evolution/SkillEvolutionRecipe.cs` | 스킬/몬스터/스케일/UI 설정 직렬화 모델 & **11대 진화 합성(`BlizzardNova`·`SolarWheel` 포함, 기존 장착 룬 자동 승계)** |
| **마법사 (8)** | `Effects/FireballEffect.cs`, `BlizzardEffect.cs`, `FrostNovaEffect.cs`, `ChainLightningEffect.cs`, `MeteorStrikeEffect.cs`, `GigastormLightningEffect.cs`, `GlacialCataclysmEffect.cs`, `BlizzardNovaEffect.cs` | 기본 4종(**Phase 15 서리폭발 공식 재개방**) + 진화 4종(`BlizzardNova` `CombatHitResolver`·동결·원소반응 통합) |
| **전사 (6)** | `Effects/GreatswordSlashEffect.cs`, `WhirlwindEffect.cs`, `GroundStompEffect.cs`, `BloodEaterEffect.cs`, `TempestWhirlwindEffect.cs`, `EarthshakerEffect.cs` | 기본 3종 + 진화 3종(**Phase 15 `BloodEater` 화상/화염 · `TempestWhirlwind` 감전/번개 원소 태그 개방**) |
| **궁수 (6)** | `Effects/PiercingArrowEffect.cs`, `WindGlaiveEffect.cs`, `ArrowRainEffect.cs`, `StormArrowEffect.cs`, `PhantomGlaiveEffect.cs`, `StellarRainEffect.cs` | 기본 3종(DPS 균형 조율) + 진화 3종(**Phase 15 `StormBow` 감전 · `PhantomGlaive` 오한 · `StellarRain` 화상 원소 태그 개방**) |
| **공통 (2)** | `Effects/OrbitingBladesEffect.cs`, `Effects/SolarWheelEffect.cs` | 공전 수호의 검 + **Phase 15 공용 궁극 진화 `SolarWheel`(LSP 상속, 6검날·화염/화상·0.85s 적 투사체 1발 자동 요격 펄스)** |

---

## 4. Combat Simulation, Resolvers & Motion Math

| 파일명 | 핵심 클래스 | 요약 |
| :--- | :--- | :--- |
| `Combat/CooldownHastePolicy.cs` | `CooldownHastePolicy` | **2026-12-29 상용 게임식 스킬 가속 SSOT (0-GC)**: $H/(100+H)$ 점감 공식, 영구 가속 상한 `100`, 최종 쿨감 상한 `62%`(`2.63x`), 룬 포함 최저 배율 `0.35x`(`2.86x`), 일반 액티브 최소 쿨 `0.22s` |
| `Combat/SkillFieldModels.cs` + `SkillFieldSimulation.cs` + `.StormsAndRain.cs` | `SkillFieldSimulation`, `ActiveCometField`, `ActiveStormZoneField`, `ActiveGiantSpikeField`, `ActiveArrowRainZoneField`, `ActiveBoomerangField` | **Stage 5C**: 화염구·메테오·블리자드·글레이셜 카타클리즘(중력 흡인·빙하창·파쇄)·화살비/스텔라 레인·윈드/팬텀 글레이브(동료 귀환) 0-GC Pure C# 시뮬레이션 |
| `Simulation/HeadlessBalanceSimulator.cs` + `.RunnerV2.cs` + `BalanceSimulationModels.cs` + `SkillBalanceJsonReader.cs` + `BalanceBuildCatalog.cs` + `BalanceActorBrain.cs` + `BalanceScenarioDrivers.cs` + `BalanceLateActAndBossDrivers.cs` + `BalanceKpiEvaluator.cs` | `HeadlessBalanceSimulator`, `SkillBalanceJsonReader`, `IBalanceBuildPolicy`, `IBalanceActorBrain`, `IBalanceScenarioDriver`, `IBalanceKpiPolicy`, `MasterBlueprintKpiPolicy`, `BalanceReportFormatter` | **Phase 20 `HeadlessBalanceSimulator v2` (0-GC SOLID · `AppVersion v2.0.0`)**: v1 API 100% 보존 + Pure C# `skill_configs.json` SSOT 파서(Unity `JsonUtility` 1:1 동치), 전 영웅 180s/330s 비교, 8종 보스 TTK 아레나, Act 1~4 시나리오, 3영웅 파티 트라이어드(태그-인+AI 동료 2인+원소반응+트라이니티), 재앙 0/3/6/10단 래더, 마스터 설계도 12개 KPI 자동 판정 & Markdown/CSV 대시보드 생성. `Stats/DamageMeterTracker.cs`(`BuildAllSkillSummaries`·`SolarWheel`/`TrinityBurst` 표시명 추가) 및 `LevelDesign/RelicManager.cs`(`VolatileCorpses` 연쇄 폭파 0-GC `_corpseQueryBuffer` 재진입 가드 수정) 포함 |
| `Combat/SkillCombatResolver.cs` | `SkillCombatResolver` | 스킬 AoE·폭발·틱·흡인·빙하창·파쇄·부메랑 스윕 중앙 판정(`IRandomSource` 오버로드 지원) |
| `Combat/CompanionCombatResolver.cs`, `CompanionRole.cs`, `CompanionRoleResolver.cs` | `CompanionCombatResolver`, `CompanionRoleResolver` | 동료 전술 타겟팅/스킬 타격 + 탱(도발/방패)·딜(표식/처형)·서폿(가속/회복/각인) |
| `Combat/BastionCombatResolver.cs`, `BastionTimelineSimulation.cs` | `BastionCombatResolver`, `BastionTimelineSimulation` | Act 2 코어 포탑/오라/슈퍼노바/마차 접촉 판정 & 120초 공성 타임라인 |
| `Combat/EnemyProjectileSimulation.cs` | `EnemyProjectileSimulation` | 적 탄막 이동/충돌, Soft Cap `18` + `0.22s` 교대 예산, 보스 우선권, 거울 반사 역유도, 0-GC 대시 탄막 소거 & **Phase 15 `TryInterceptSingleEnemyProjectile`(태양륜 1발 자동 요격)** |
| `Combat/TrinityBurstSystem.cs` | `TrinityBurstSystem`, `ITrinityBurstPolicy`, `DefaultTrinityBurstPolicy` | **Phase 15 킬러 기능 #1 (0-GC SOLID)**: 태그 공명 3연쇄 또는 피버 중 태그-인 시 3영웅 합동 필살기(전사 중력 집결→마법사 원소 대폭발→궁수 성운 일제사격 + 파티 15% 회복·태그 쿨 초기화, 18s 쿨) |
| `Combat/BossCombatResolver.cs`, `BossPhaseAndBreakPolicy.cs`, `BossFinisherResolver.cs`, `SideScrollCombatResolver.cs` | `BossCombatResolver`, `IBossPhasePolicy`, `DefaultBossPhasePolicy`, `BossFinisherResolver`, `SideScrollCombatResolver` | **Phase 17**: 보스 3페이즈·브레이크 정책(과부하 2x·강타 1.6x·몸빵/균열 카운터) & **보스 처형 리졸버(`GroggyBreak`/`Fever`/`Transcendent` +1~2 보석)** + 보스 장판/레이저/횡스크롤 판정 |
| `Combat/ElementalReactionResolver.cs`, `ElementalReactionEvents.cs` | `ElementalReactionResolver` | 융해(+65%)·과부하(3.5m 폭발/가드파쇄)·초전도(4체 동결/연쇄) + 태그 공명(+35% & 교대 -1.0s) |
| `Combat/GameJuiceConfig.cs`, `CharacterMotionConfig.cs`, `HeroWeaponVisualTier.cs` | `GameJuiceRuntime`, `HitWeightClassifier`, `CharacterMotionRuntime`, `HeroWeaponTierResolver` | 4단 타격감 프리셋, 무게/포이즈 분류, Stage A~F 모션 설정, 3단 진화 무기/원소 지팡이 티어 |
| `Combat/HeroStageCMotionMath.cs`, `HeroStageDPartyMath.cs`, `HeroStageEShaderMath.cs`, `MonsterStageFMotionMath.cs` | `VerletChain4Solver`, `HeroExpressionResolver`, `HeroStageDResolver`, `HeroStageEShaderMath`, `MonsterStageFMotionMath` | 0-GC 4노드 Verlet·표정·룬 광택/원소 전이·그림자/검압/컷라인·몬스터 6대 아키타입 모션 수학 |
| `Events/DamageTextEntity.cs`, `DamageTextManager.cs` | `DamageTextEntity`, `DamageTextManager` | 0-GC 64상한·프레임 예산제 포물선 데미지 텍스트 풀 |

---

## 5. Events, Spatial & Pooling

- **EventBus**: `Events/EventBus.cs` (`_dispatchDepth` 재진입 지연 압축 0-GC)
- **핵심 도메인 이벤트**:
  - `MotionEvents.cs`: `SkillAnticipationEvent`, **`SkillVisualTriggerEvent` (Stage 5 통합)**
  - `SkillFieldEvents.cs`: `SkillCometExplodedEvent`, `CataclysmGiantSpikeImpactEvent`, `CataclysmShatterEvent`, `GlaiveCaughtEvent`, `SkillZoneLiveTuningEvent`
  - `SessionEvents.cs`: `GameAct`, `GamePlayMode`, `GameModeChangedEvent`, `BiomeThemeChangedEvent`
  - 기타: `AudioEvents.cs`, `MagicEvents.cs`, `PlayerEvents.cs`, `PartyEvents.cs`, `MonsterEvents.cs`, `BossEvents.cs`, `ChestEvents.cs`, `ArcaneCoreEvents.cs`, `CarriageEvents.cs`, `CompanionEvents.cs`, `CompanionTacticsEvents.cs`, `EvolutionEvents.cs`, `LevelEvents.cs`, `GemStoneEvents.cs`
- **Spatial / Pool / Time**: `Spatial/SpatialGrid2D.cs`(O(1) 버킷 풀 cap 512 + 빈 셀 프루닝 + swap-back), `SpatialTypes.cs`(`Vector2D`, `ISpatialEntity`), `Pool/ObjectPool.cs`, `IPoolable.cs`, `Time/ITimeProvider.cs`, `VirtualTimeProvider.cs`
