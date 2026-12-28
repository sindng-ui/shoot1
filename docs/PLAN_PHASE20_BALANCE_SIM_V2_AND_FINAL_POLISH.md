# 📋 Phase 20 상세 구현 계획서 — `HeadlessBalanceSimulator v2` 전 구간 매트릭스 KPI 검증 & 최종 밸런스 수치 폴리싱

> **작성일**: `2026-12-28`  
> **기준 설계도**: [`DESIGN_GAME_CONTENT_MASTER.md`](file:///k:/unityprojects/shoot1/shoot1/docs/DESIGN_GAME_CONTENT_MASTER.md) (`v2.1` 확정본 · 9장 밸런스 KPI & 10장 Phase 20)  
> **현재 베이스라인**: Phase 14~19 완료 — Unity 6 Batchmode EditMode **`587/587 ALL PASS`** (Domain `446` + View `141`), 정적 CI 가드레일 **`8/8 PASS`**, View 싱글톤 **`8 <= 8`**, `APP_MAP.md` `68줄` (`<= 250줄`)  
> **사전 숙지 결과**: `important/` 폴더는 현재 워크스페이스에 미존재함을 확인했으며, [`APP_MAP.md`](file:///k:/unityprojects/shoot1/shoot1/APP_MAP.md), `docs/app_map/` 7대 서브맵, [`DESIGN_GAME_CONTENT_MASTER.md`](file:///k:/unityprojects/shoot1/shoot1/docs/DESIGN_GAME_CONTENT_MASTER.md), [`TEST_RESULTS_PHASE19_ASCENSION_ECONOMY_CODEX_AND_CHALLENGE.txt`](file:///k:/unityprojects/shoot1/shoot1/docs/TEST_RESULTS_PHASE19_ASCENSION_ECONOMY_CODEX_AND_CHALLENGE.txt) 및 Domain/View 핵심 소스를 전수 분석했습니다. (`docs/PLAN_*.md` 중 7일 경과 문서는 오늘 기준 0건 — 최장 6일 `2026-12-22`)

---

## 0. 현행 시뮬레이터(v1) & 밸런스 테이블 X-Ray 진단

실제 코드([`HeadlessBalanceSimulator.cs`](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.Domain/Simulation/HeadlessBalanceSimulator.cs), [`skill_configs.json`](file:///k:/unityprojects/shoot1/shoot1/Assets/Resources/Config/skill_configs.json))를 전수 점검한 결과, Phase 20에서 반드시 해결해야 할 **6대 핵심 공백**이 확인되었습니다.

| # | 진단 영역 | 현행 상태 (As-Is) | Phase 20 해결 방향 (To-Be) |
| :-: | :--- | :--- | :--- |
| **1** | **Config SSOT 분리 괴리** | `HeadlessBalanceSimulator v1`이 `CreateSkillById()`에 하드코딩된 구 수치로만 스킬을 생성해 `skill_configs.json` 튜닝이 시뮬레이터에 반영되지 않음. | Pure C# 무의존 **`SkillBalanceJsonReader`**로 `Assets/Resources/Config/skill_configs.json`을 직접 로드 + `LevelTunings` 적용 (Unity `JsonUtility` 1:1 정합성 테스트 포함). |
| **2** | **단일 모드·무스케일링** | Act 1 Phase 1만 `hpMultiplier = 1.0f` 고정으로 시뮬레이션. `DifficultyCurveResolver`, `WavePacingDirector`, `WavePressureBalancer`, `SquadFormationDirector`, 보스 1~3, Act 2~4 미연동. | **Act 1(330s 3Phase/3Boss) · Act 2(120s 요새+보스) · Act 3(270s 3Phase+중간/최종보스) · Act 4(300s 3Phase+균열+중간/최종보스)** 전 구간 드라이버 구축. |
| **3** | **적 탄막·보스·재앙 누락** | 적 원거리 투사체(`EnemyProjectileSimulation`), 보스 패턴(`BossCombatResolver`), 재앙 1~10단 변이(`AscensionMutatorRules` · `AscensionBossPhasePolicy`)가 미적용되어 생존율이 항상 `100%`. | 실제 적 투사체·엘리트 수식어(이중 수식어 포함)·보스 3페이즈/브레이크/장판·재앙 0/3/6/10단 누적 규칙 및 2스택 대시·탄막 소거 전면 통합. |
| **4** | **파티·진화·원소 미반영** | 솔로 1영웅·기본 스킬만 테스트. 3영웅 `ExpeditionParty`, 태그-인, AI 동료 2인(`CompanionCombatResolver`/`CompanionRoleResolver`), `SkillEvolutionManager`(Lv.12 진화), `FeverGaugeSystem`, `TrinityBurstSystem` 미측정. | **3영웅 파티 모드(`PartyTriad`)** + 패시브/Lv.12 궁극 진화 + 원소 반응/피버/트라이니티 버스트 실전 검증. |
| **5** | **`skill_configs.json` 잔여 이상치** | 샌드박스 소수점 잔재(`Slash 38.35 / Arc 159.96`, `Glaive 69.65 / Lv1 27.83`, `BloodEater 130.53`, `MeteorStrike 111.07` 등), **`Blizzard` Lv.5 쿨타임 역전(`4.0s → 6.0s`)**, **`ArrowRain` Lv.5 과중첩(`Duration 6.0s / CD 1.8s`)**, `StellarRain` 즉발+낙하 이중 판정 편차 존재. | 매트릭스 실측 후 소수점 전량 반올림 정화 + `Blizzard`/`ArrowRain`/`StellarRain` 및 전 영웅·보스 수치 KPI 합격선까지 정밀 폴리싱. |
| **6** | **자동 KPI 판정 부재** | 콘솔 표 출력만 존재하고, 마스터 설계도 9장의 5대 합격 게이트 통과 여부를 자동 판정·리포트하는 시스템이 없음. | **`BalanceKpiEvaluator`** + CLI `-Matrix` / `-GateCheck` / `-ReportOut` 자동 합격 판정 및 마크다운/CSV 대시보드 생성. |

---

## 1. SOLID 설계 원칙 · 0-GC · 가드레일 준수 전략

```mermaid
flowchart TB
    CFG["Assets/Resources/Config/skill_configs.json (SSOT)"]
    READER["SkillBalanceJsonReader<br/>(Pure C# 무의존 파서)"]
    BUILD["BalanceBuildCatalog<br/>(IBalanceBuildPolicy · 11기본/11진화/9패시브/메타)"]
    BRAIN["BalanceActorBrain<br/>(IBalanceActorBrain · 카이팅/대시/3영웅 태그/동료)"]
    DRV1["BalanceScenarioDrivers<br/>(Act 1 · Act 2 요새 · 적 탄막 디스패처)"]
    DRV2["BalanceLateActAndBossDrivers<br/>(Act 3 화산 · Act 4 공허 · 보스 TTK 아레나)"]
    FACADE["HeadlessBalanceSimulator<br/>(v1 100% 하위호환 + v2 매트릭스 파사드)"]
    KPI["BalanceKpiEvaluator & ReportFormatter<br/>(IBalanceKpiPolicy · 5대 KPI 게이트 · MD/CSV)"]
    CLI["scripts/run_balance_sim.ps1<br/>(-Matrix · -GateCheck · -ReportOut · -CsvOut)"]

    CFG --> READER --> BUILD --> FACADE
    BRAIN --> FACADE
    DRV1 --> FACADE
    DRV2 --> FACADE
    FACADE --> KPI --> CLI
```

1. **SOLID 확장성**:
   - **SRP (8파일 경량 분할, 전 파일 `<= 400줄`)**: 모델, JSON 파서, 빌드 카탈로그, 액터/파티 브레인, Act 1~2 드라이버, Act 3~4/보스 아레나 드라이버, 시뮬레이터 파사드, KPI 평가/리포터를 단일 책임으로 엄격 분리해 **500줄 CI 가드레일을 여유 있게 준수**합니다.
   - **OCP / DIP**: `IBalanceBuildPolicy`, `IBalanceActorBrain`, `IBalanceScenarioDriver`, `IBalanceKpiPolicy` 인터페이스 도입으로 향후 4번째 영웅·신규 Act·시즌 챌린지를 기존 엔진 수정 없이 확장 가능하게 설계합니다.
   - **LSP & 하위호환**: 기존 `HeadlessBalanceSimulator.Run(BalanceSimulationOptions)` 및 `RunAllHeroes(durationSeconds, seeds, baseSeed)` 시그니처와 동작을 **100% 보존**해 `Stage5HeroAndSkillPipelineTests` 리그레션 0건을 보장합니다.
2. **성능 & 0-GC 핫패스**:
   - 시뮬레이션 스텝 루프(`UpdateKitingAndAim`, `TickDashAndEvasion`, `DispatchPendingRangedAttacks`, `TickPartyAndCompanions`, `IBalanceScenarioDriver.Tick`)는 사전 할당 배열/리스트(`List<T>`, 고정 배열)만 사용하여 정상 상태 **`0 bytes` GC**를 강제하고 단위 테스트로 검증합니다.
   - `DamageMeterTracker.ActiveTracker`, `WavePressureBalancer.GlobalBonusRangedCap`, `MonsterEntity.GlobalChronoStasisActive`, `DifficultyCurveResolver.ActivePolicy` 등 전역 상태는 `try ... finally`로 100% 원복해 테스트 격리를 보장합니다.
3. **무결성 & 골든 스냅샷 보호**:
   - **`MonsterArchetypeCatalog.cs` 29종 골든 스냅샷 불변** (`ArchitectureContractTests.cs` 100% 보존).
   - **`HeroClassCatalog.cs` 기본 스탯 골든 스냅샷 불변** (`Stage5HeroAndSkillPipelineTests.cs` 100% 보존).
   - **실제 밸런스 수치 폴리싱은 Content SSOT(`Assets/Resources/Config/skill_configs.json` — 스킬/패시브/레벨 튜닝/몬스터 `Monsters` & `Overrides`) 중심**으로 수행하여 게임 런타임과 시뮬레이터가 동일 수치를 공유합니다.
   - **Blur 0건**, **View 싱글톤 추가 0건 (`8 <= 8`)**, **Pure C# Domain `noEngineReferences: true` 유지**.

---

## 2. 단계별 상세 구현 계획 (Step 20-A ~ Step 20-F)

### 📦 Step 20-A — 모델 · Pure C# Config SSOT 로더 · 빌드/진화 카탈로그

- **신규 파일 3종** (`Assets/src/HappyShoot.Domain/Simulation/`):
  1. **`BalanceSimulationModels.cs`** (~240줄):
     - `BalanceScenarioKind`: `Act1Survival`, `Act2Bastion`, `Act3Volcano`, `Act4VoidCitadel`, `BossArena`, `PartyTriadAct1`, `PartyTriadAct4`.
     - `BalanceMetaTier`: `NoMeta` (무메타 표준 검증), `MidMeta` (Act 2 클리어·룬 Lv.3·메타샵 65%), `EndgameMeta` (풀 메타·성좌·룬 Lv.10+초월·성물 3슬롯 — 재앙 10단 클리어 가능성 검증).
     - `BalanceSimulationV2Options`: 영웅 클래스, 시작 스킬 ID, 시나리오, 지속시간, 시드, 재앙 단계(`0~10`), 3영웅 파티 여부, 메타 티어, 보스 아레나 대상(`MonsterType`, `BossVariantId`, 기준 레벨/시간), `SkillConfigData` 주입(null 시 SSOT 자동 로드/폴백).
     - `BossTtkRecord` (`BossName`, `BossType`, `Variant`, `SpawnedAtSec`, `DefeatedAtSec`, `TtkSeconds`, `Defeated`, `HighestPhase`, `GroggyCount`), `SkillShareRecord` (`SkillId`, `TotalDamage`, `SharePercent`, `CoreSkillSharePercent`), 확장된 `BalanceSimulationReport` (기존 v1 필드 전부 보존 + `Act`, `AscensionTier`, `IsPartyMode`, `BossRecords`, `SkillShares`, `ReactionCount`, `TagSwitchCount`, `TrinityBurstCount`, `FeverCount`, `CoreHpPercent`).
     - `BalanceMatrixReport`: 5대 매트릭스 결과(클래스 180s/330s, 스킬 다양성, 보스 TTK 8종, Act 1~4 + 3영웅 파티, 재앙 0/3/6/10단) 통합 컨테이너.
  2. **`SkillBalanceJsonReader.cs`** (~280줄):
     - 외부 NuGet/`UnityEngine` 의존성 0건의 순수 C# 경량 JSON 파서.
     - `Assets/Resources/Config/skill_configs.json` 전체 섹션(11 기본 스킬, 11 진화 스킬, `Passives`, `Exp`, `Monsters` + `Overrides`, `CritStat`, `LevelTunings`, `Companion`, `Dash`)을 `SkillConfigData`로 정확히 역직렬화.
     - `ApplyLevelTuning(ISkill skill, int level, SkillConfigData cfg)` 제공 (View `SkillConfigRepository.ApplyConfigToSkillLevel`과 1:1 동일 규칙 + `SolarWheel` 포함 전 스킬 대응).
  3. **`BalanceBuildCatalog.cs`** (~310줄):
     - `IBalanceBuildPolicy` / `DefaultBalanceBuildPolicy`: `SkillConfigData`를 사용해 11종 기본 스킬, 11종 궁극 진화(`SkillEvolutionManager`), 9종 패시브를 등록·생성.
     - 레벨업 시 실제 게임과 동일한 우선순위(① Lv.12+ 진화 레시피 완성 → ② 코어 4스킬 균등 육성 → ③ 진화 재료 패시브 확보/강화 → ④ 패시브 보조 강화)로 결정론적 빌드업.
     - `ApplyMetaProfile(PlayerEntity, BalanceMetaTier, RelicManager, FeverGaugeSystem)`: `NoMeta` / `MidMeta` / `EndgameMeta` 스탯·성물 프로파일 적용.

---

### 🧠 Step 20-B — 0-GC 액터 브레인 · 대시/회피 · 3영웅 파티/동료 오케스트레이션

- **신규 파일 1종** (`Assets/src/HappyShoot.Domain/Simulation/BalanceActorBrain.cs`, ~350줄):
  - `IBalanceActorBrain` / `DefaultBalanceActorBrain` (사전 할당 버퍼 기반 0-GC):
    - **실전 이동 & 카이팅**: 아레나 소프트 반경(`18m`) 유지, 근접 위협 반발 + 적 탄막/보스 장판 회피 벡터 + 시드 기반 인간형 미세 지터(과도한 100% 무피격 봇 방지, 재앙 단계별 현실적 생존 분산 재현).
    - **2스택 대시(`DashConfigData`)**: 위기 시(근접 포위 또는 탄막 접근) 대시 발동 → `0.30s` 무적 + `2.2m` 적 탄막 소거(`EnemyProjectileSimulation.ClearEnemyProjectilesInRadius`) + 탄막 소거 시 `0.8s` 쿨타임 환급.
    - **3영웅 파티 (`ExpeditionParty`) & AI 동료 2인**:
      - 주기적 리더 교대(`6.5s` 주기 또는 리더 HP `< 35%` 긴급 교대) → `ExpeditionParty.TrySwitchToSlot`으로 태그-인 강림기 + 3초 태그 공명 발동.
      - 오프필드 2영웅에 대응하는 `CompanionEntity` 2기가 `CompanionCombatResolver`(Slash/GroundStomp/Whirlwind/ChainLightning/PiercingArrow) + `CompanionRoleResolver`(탱커 도발/수호막 `-12%`, 딜러 약점표식 `+25%`/처형, 서폿 회복 `8%`/비전가속/원소각인)를 0-GC로 실행.
      - `ElementalReactionTriggeredEvent` 구독으로 `TrinityBurstSystem`(태그 공명 3연쇄 / 피버 태그-인 합동 필살기) 및 `FeverGaugeSystem` 실시간 연동.

---

### 🌍 Step 20-C — 전 Act(1~4) · 보스 TTK 아레나 · 재앙 0/3/6/10단 시나리오 드라이버 & 파사드

- **신규 파일 2종 + 기존 파사드 확장**:
  1. **`BalanceScenarioDrivers.cs`** (~340줄):
     - `IBalanceScenarioDriver` & `BalanceScenarioContext` (공유 이벤트버스·그리드·스포너·적 탄막 시뮬레이터·보스 TTK 트래커).
     - **`EnemyRangedSimDispatcher`**: `MonsterRangedDispatchHelper`와 동일하게 `MonsterArchetypeCatalog.RangedProfile`·`Barrage` 3연발·`ObsidianGolem` 사망 4방향 파편·재앙 `EnemyProjectileSpeedMult`·비-보스 탄막 Soft Cap(`18` + `0.22s` 예산)을 Pure C#에서 0-GC 디스패치.
     - **`Act1ScenarioDriver`** (330s / 5.5분): `Act1WaveDirector` + `DifficultyCurveResolver` + `WavePacingDirector`(재앙 T1/T2/T4/T8 변이) + `WavePressureBalancer`(T3 원거리 상한+2) + `SquadFormationDirector`(T4 가속) + `BattleEventDirector`(T5 혈월 주기/이속) + `FieldObjectManager`(T7 간격+25%) + **Boss 1(`90s` Goblin King) / Boss 2(`+105s` Dragon Fiend) / Boss 3(`+120s` Malakar)** 3페이즈·장판·탄막·T9 호위 정예까지 완전 시뮬레이션.
     - **`Act2BastionScenarioDriver`** (`120s` 공성 + 보스전): `ExpeditionStarterBoost`(단독 Lv.7) + `ArcaneCoreEntity` + `BastionDefenseTimeline` + `BastionCombatResolver`(수호 오라·수정 포탑·영혼 슈퍼노바) + **Dread Juggernaut → Iron Warlord Balthazar** (`BossCombatResolver` 레이저 바디블록·도약 충격파).
  2. **`BalanceLateActAndBossDrivers.cs`** (~310줄):
     - **`Act3VolcanoScenarioDriver`** (270s / 4.5분): `ExpeditionStarterBoost`(단독 Lv.13) + `Act3VolcanoSimulation` 3 Phase + 용암 분출 장판(`ResolveMagmaPoolTick`, 아군 피해 + 적 화상) + 중간보스 **`MagmaColossus`(`115s`)** + 최종보스 **`BossIgnisLord`(`240s`)** 3페이즈 패턴.
     - **`Act4VoidScenarioDriver`** (300s / 5.0분): `ExpeditionStarterBoost`(단독 Lv.19) + `Act4VoidSimulation` 3 Phase + 파괴형 공허 균열(`DamageVoidRiftsNear` → 태그-인 쿨 초기화 + 충격파 + 보스 브레이크) + 중간보스 **`VoidExecutor`(`130s`)** + 최종보스 **`BossOblivionEmperor`(`265s`)** 3페이즈 + 안전링 붕괴 패턴.
     - **`BossArenaScenarioDriver`**: 마스터 설계도 9장의 **표준 빌드 기준 보스 TTK 벤치마크** 전용 드라이버 — 지정 레벨/빌드(예: Act 1 Boss 1 Lv.7 / Boss 2 Lv.12 / Boss 3 Lv.17 + 진화 1~2종, Act 2 Lv.11, Act 3 Mid Lv.15 / Ignis Lv.18, Act 4 Mid Lv.21 / Oblivion Lv.24)로 보스 1체 + 호위 소수 스폰 후 **TTK, 페이즈 도달(A→B→C), 브레이크/그로기 횟수, 플레이어 생존 여부**를 정밀 측정.
  3. **`HeadlessBalanceSimulator.cs`** (확장, ~340줄):
     - 기존 `Run(BalanceSimulationOptions)` & `RunAllHeroes(...)` 100% 보존.
     - 신규 v2 API:
       - `RunV2(BalanceSimulationV2Options options)`
       - `RunHeroComparison(float durationSeconds, int seeds, int baseSeed, int ascensionTier = 0, SkillConfigData config = null)`
       - `RunBossTtkMatrix(int seeds = 2, int baseSeed = 2001, SkillConfigData config = null)`
       - `RunCampaignActMatrix(int seeds = 2, int baseSeed = 3001, SkillConfigData config = null)` (Act 1~4 + 3영웅 파티)
       - `RunAscensionLadder(int[] tiers, int seeds = 4, int baseSeed = 4001, BalanceMetaTier metaTier = BalanceMetaTier.NoMeta, bool partyMode = false, SkillConfigData config = null)`
       - `RunFullMatrix(int seeds = 3, int baseSeed = 1001, SkillConfigData config = null)`

---

### 📊 Step 20-D — 5대 합격 KPI 게이트 평가기 & CLI v2 대시보드

- **신규 파일 1종**: **`Assets/src/HappyShoot.Domain/Simulation/BalanceKpiEvaluator.cs`** (~330줄):
  - `IBalanceKpiPolicy` / `MasterBlueprintKpiPolicy` (마스터 설계도 9장 기준 정밀 구현):

| KPI 게이트 | 검증 대상 | 합격 기준 (Master Blueprint Ch.9) |
| :-: | :--- | :--- |
| **KPI #1** | **클래스 균형** (Warrior / Ranger / Wizard) | 180s & 330s 3영웅 평균 DPS 편차 **`<= ±15%`** (최대/최소 대 평균 편차 모두 15% 이내) |
| **KPI #2** | **스킬 다양성** (각 클래스 코어 4스킬 풀 빌드) | 단일 스킬 딜 점유율 **`<= 45%`**, 최하위 활성 스킬 **`>= 10%`** (사장 스킬 0개) |
| **KPI #3** | **보스 TTK 준수** (표준 빌드 기준) | Act 1 **Boss 1 `20~35s`**, **Boss 2 `30~45s`**, **Boss 3 `50~80s`** (+ Act 2~4 중간보스 `20~45s` / 최종보스 `45~90s` 감시) |
| **KPI #4** | **재앙 계단 검증** (무메타 솔로 기준 + T10 엔드게임 비교) | 재앙 **0단 생존율 `75~90%`** / **3단 `45~65%`** / **6단 무메타 `< 20%`** / **10단 무메타 `<= 5%`** (+ 10단 풀메타 3영웅 파티 클리어 가능) |
| **KPI #5** | **성능 & CI 가드레일** | 시뮬레이션 틱 `0 bytes` GC + 정적 CI `8/8 PASS` (`<= 500줄`, Blur 0, 싱글톤 `<= 8`, `APP_MAP <= 250줄`) + Unity EditMode 100% ALL PASS |

- **스크립트 확장**: **`scripts/run_balance_sim.ps1`** (기존 `-DurationSeconds`, `-Seeds`, `-BaseSeed`, `-CsvOut` 100% 하위호환 유지 + 신규 스위치 추가):
  - `-Matrix`: 전 영웅(180s/330s) · 스킬 다양성 · Act 1~4 · 보스 TTK 8종 · 3영웅 파티 · 재앙 0/3/6/10단(무메타 vs 풀메타) 통합 실행
  - `-GateCheck`: KPI 게이트 1건이라도 FAIL 시 ExitCode `2` 반환 (CI 연동 가능)
  - `-ReportOut <path>`: 마크다운 밸런스 대시보드(`docs/REPORT_PHASE20_BALANCE_MATRIX.md`) 자동 생성

---

### 🎯 Step 20-E — 매트릭스 실측 기반 최종 밸런스 수치 폴리싱 (Data-Driven Polish)

> **원칙**: 감으로 건드리지 않고, Step 20-A~D 완성 직후 **Before 베이스라인 전체 매트릭스를 실측**한 뒤 이탈 지표만 최소 침습으로 정밀 조율합니다.

1. **`Assets/Resources/Config/skill_configs.json` 전면 정화 & 밸런스 폴리싱**:
   - **샌드박스 소수점 잔재 전량 정화**: `Slash(38.35 → 38, Radius 2.96 → 3.0, Arc 159.96 → 160)`, `Glaive(69.65 → 34 베이스 정렬, Lv1~5 깔끔한 등차 스케일)`, `ArrowRain(CD 2.62 → 2.6, Lv5 Duration 6.0/CD 1.8 과중첩 해소)`, `Blizzard(Lv5 CD 6.0 → 3.2 역전 버그 수정)`, `Fireball/ChainLightning/FrostNova/Bow/BloodEater/TempestWhirlwind/MeteorStrike` 소수점 잔재 반올림 정리.
   - **KPI #1 & #2 수렴 튜닝**: 3클래스 180s/330s DPS 편차가 `±15%` 이내로 들어오고, 각 클래스의 4개 코어 스킬(`Warrior: Slash/GroundStomp/Whirlwind/Orbital`, `Ranger: Bow/Glaive/ArrowRain/Orbital`, `Wizard: Fireball/Blizzard/FrostNova/ChainLightning`) 중 어느 하나도 `45%` 초과 독주하거나 `10%` 미만 사장되지 않도록 데미지·쿨타임·범위 미세 조율.
   - **KPI #3 보스 TTK 수렴 튜닝**: `skill_configs.json`의 `Monsters` (`Boss`, `Boss2`, `Boss3` 및 `Overrides` 내 Act 2~4 보스) HP를 실측 TTK에 맞춰 `Boss 1: 20~35s`, `Boss 2: 30~45s`, `Boss 3: 50~80s`, Act 3/4 중간·최종 보스 권장 구간으로 수렴. *(단, `MonsterArchetypeCatalog.cs`의 29종 골든 스냅샷은 무수정 보존!)*
   - **KPI #4 재앙 계단 수렴 확인**: `DifficultyCurveResolver` / `AscensionContract` / 몬스터 공격력 커브를 실측 검증해 T0 `75~90%`, T3 `45~65%`, T6 무메타 `< 20%`, T10 무메타 `<= 5%` & 엔드게임 파티 돌파 가능 확인.
2. **Before / After 비교표 기록**:
   - 폴리싱 전후 매트릭스 수치를 `docs/REPORT_PHASE20_BALANCE_MATRIX.md`에 나란히 기록해 모든 수치 변경의 근거를 투명하게 증빙합니다.

---

### 🧪 Step 20-F — 자동화 테스트 · 최종 증빙 · `APP_MAP` 동기화

1. **신규 테스트 스위트 2종** (총 +11 케이스, 기존 587개 + 신규 → **598+ ALL PASS**):
   - **`Assets/tests/HappyShoot.Domain.Tests/Phase20BalanceMatrixKpiTests.cs`** (Domain 8개):
     1. `SkillBalanceJsonReader_ParsesResourcesConfigSsot_WithCleanRoundedValuesAndNoBlizzardLv5Regression`
     2. `HeadlessBalanceSimulatorV2_All3Heroes_MeetClassBalanceAndSkillDiversityKpi` (결정론 시드 180s/330s DPS 편차 `<= ±15%` & 4스킬 점유율 `10~45%`)
     3. `HeadlessBalanceSimulatorV2_BossArena_Act1Boss1To3_MeetMasterBlueprintTtkRanges` (Boss 1 `20~35s`, Boss 2 `30~45s`, Boss 3 `50~80s`, 3페이즈·브레이크 작동)
     4. `HeadlessBalanceSimulatorV2_CampaignAct2To4_RunWithStarterBoostAndCoreMechanics` (Act 2 요새/코어/발타자르, Act 3 용암/중간보스/이그니스, Act 4 균열/중간보스/오블리비온)
     5. `HeadlessBalanceSimulatorV2_PartyTriadMode_TriggersTagInReactionsCompanionsAndTrinityBurst` (3영웅 파티 교대·동료·원소반응·트라이니티 버스트 동작 및 솔로 대비 화력 우위)
     6. `HeadlessBalanceSimulatorV2_AscensionLadder_T0T3T6T10_SatisfiesSurvivalStaircaseAndEndgameClearability` (T0 `75~90%`, T3 `45~65%`, T6 `< 20%`, T10 무메타 `< T6` & 풀메타 파티 생존/돌파)
     7. `HeadlessBalanceSimulatorV2_HotTickLoop_AllocatesZeroBytesAndRestoresGlobalState` (시뮬레이터 틱 `0 bytes` GC + 전역 상태 완벽 원복 + 동일 시드 비트 결정론)
     8. `BalanceKpiEvaluator_CustomPolicyInjection_FollowsOcpAndFormatsMarkdownCsvReport` (OCP 정책 주입 및 리포트 포매터 검증)
   - **`Assets/tests/HappyShoot.View.Tests/Phase20ConfigParityAndGuardViewTests.cs`** (View 3개):
     1. `SkillBalanceJsonReader_MatchesUnityJsonUtility_FieldByFieldOnResourcesSsot` (Pure C# JSON 파서 vs Unity `JsonUtility` 100% 수치 일치 검증!)
     2. `SkillConfigsJson_PostPhase20Polish_PreservesAllCoreContractsAndCleanNumbers` (`SkillConfigRepository` 로드 + 소수점 잔재 0건 + Lv.5 쿨 역전 0건)
     3. `Phase20Guard_ViewSingletonRatchetZeroBlurAndAllFilesUnder500Lines` (싱글톤 `8 <= 8`, Blur 0건 최종 확인)
2. **문서 & 지도 동기화**:
   - `docs/PLAN_PHASE20_BALANCE_SIM_V2_AND_FINAL_POLISH.md` (본 계획서)
   - `docs/REPORT_PHASE20_BALANCE_MATRIX.md` (Before/After 전체 매트릭스 KPI 대시보드 리포트)
   - `docs/TEST_RESULTS_PHASE20_BALANCE_SIM_AND_POLISH.txt` (CI 8/8 + Domain Fast-Track + Unity 6 EditMode + CLI v2 `-Matrix -GateCheck` 전체 실측 로그)
   - `APP_MAP.md` (`<= 250줄` 경량 유지), `docs/app_map/DOMAIN_CORE_MAP.md`, `docs/app_map/TESTS_AND_TOOLS_MAP.md`, `docs/app_map/DOCS_AND_HISTORY_MAP.md` 최신화 + `walkthrough.md` 작성.

---

## 3. ✨ 형님께 제안드리는 Phase 20 보너스 아이디어 3선

1. **보너스 A — 📊 원클릭 마크다운/CSV 밸런스 대시보드 자동 생성기 (`-Matrix -ReportOut`)**:
   - `scripts/run_balance_sim.ps1 -Matrix -ReportOut docs/REPORT_PHASE20_BALANCE_MATRIX.md -CsvOut ...` 한 줄 실행으로 **전 영웅 · Act 1~4 · 보스 8종 TTK · 3영웅 파티 · 재앙 0/3/6/10단 매트릭스 + 5대 KPI PASS/FAIL 배지 + 스킬 점유율 시각화 표**를 자동 출력합니다. 추후 4번째 영웅이나 신규 스킬 추가 시 영구적인 밸런스 QA 대시보드로 활용할 수 있습니다.
2. **보너스 B — 🛡️ `SkillBalanceJsonReader` ↔ Unity `JsonUtility` 1:1 정합성 가드 + CLI `-GateCheck` CI 스모크 게이트**:
   - View 테스트에서 Pure C# JSON 파서와 Unity 런타임 `JsonUtility`의 역직렬화 결과를 필드 단위로 교차 검증해 **"시뮬레이터 수치 ≠ 실제 인게임 수치" 드리프트를 영구 차단**하고, CLI `-GateCheck` ExitCode(`0=PASS / 2=KPI FAIL`)로 향후 패치 시 밸런스 회귀를 즉시 탐지합니다.
3. **보너스 C (선택 제안) — 🏁 마스터 컨텐츠 설계도(Phase 14~20) 완결 기념 `AppVersion` `v1.1.1 → v2.0.0` 승격**:
   - 기존 모든 `AppVersion` 테스트가 단조 증가(`>=`) 계약으로 작성되어 있어 `v2.0.0` (`2026-12-28`) 승격 시 리그레션 0건입니다. Phase 14~20 대장정 완결 기념으로 `v2.0.0`으로 올릴지, 현행 `v1.1.1`을 유지할지 함께 결정해 주세요!

---

## 4. 최종 검증 명령 & 합격 게이트

```powershell
# 1. Fast-Track Domain CI + 8대 정적 아키텍처 가드레일 (<= 500줄, Blur 0, APP_MAP <= 250줄 등)
pwsh -NoProfile -ExecutionPolicy Bypass -File scripts/ci_run_domain_tests.ps1

# 2. Unity 6 Batchmode EditMode 전체 스위트 (Domain + View + 싱글톤 <= 8 래칫)
pwsh -NoProfile -ExecutionPolicy Bypass -File scripts/ci_run_view_tests.ps1

# 3. Phase 20 HeadlessBalanceSimulator v2 전체 매트릭스 + 5대 KPI 게이트 + 리포트 출력
pwsh -NoProfile -ExecutionPolicy Bypass -File scripts/run_balance_sim.ps1 -Matrix -GateCheck -Seeds 3 -ReportOut docs/REPORT_PHASE20_BALANCE_MATRIX.md

# 4. 기존 v1 호환 180s 3영웅 회귀 체크
pwsh -NoProfile -ExecutionPolicy Bypass -File scripts/run_balance_sim.ps1 -DurationSeconds 180 -Seeds 3
```

### ⚠️ 주요 리스크 & 방어선 (Pitfalls)
- **`MonsterArchetypeCatalog.cs` 29종 골든 스냅샷**: `ArchitectureContractTests.cs`가 `GetDefinition(null)` 및 `FromConfig(defaultCfg)` 스탯을 엄격히 고정하고 있으므로, 몬스터/보스 수치 폴리싱은 반드시 `Assets/Resources/Config/skill_configs.json`의 `Monsters` / `Overrides` 레이어에서만 수행합니다.
- **500줄 CI 제한**: 신규 시뮬레이션 파일 8종과 테스트 파일 2종 모두 `<= 400줄`을 목표로 설계하여 500줄 캡 위반을 원천 차단합니다.
- **Pure C# Domain 무의존성**: `HappyShoot.Domain.asmdef`는 `noEngineReferences: true`, 외부 패키지 0건이므로 `System.Text.Json`을 절대 사용하지 않고 순수 BCL 파서(`SkillBalanceJsonReader`)를 사용합니다.
- **결정론 & 전역 상태 격리**: `DamageMeterTracker.ActiveTracker`, `WavePressureBalancer.GlobalBonusRangedCap`, `MonsterEntity.GlobalChronoStasisActive`, `DifficultyCurveResolver.ActivePolicy`는 `try/finally`에서 반드시 원복합니다.

---

> 형님! 위 Phase 20 상세 구현 계획서 검토 부탁드립니다.  
> **Proceed** 버튼을 눌러 주시거나 승인(및 보너스 A/B/C 포함 여부 의견)을 주시면 즉시 코딩과 전체 매트릭스 KPI 검증·밸런스 폴리싱에 착수하겠습니다! 🚀
