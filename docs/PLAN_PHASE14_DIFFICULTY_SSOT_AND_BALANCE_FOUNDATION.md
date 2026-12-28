# 📋 Phase 14 구현 계획서: 통합 난이도 SSOT · 전 모드 스케일링 연동 · 타임라인/수치 정화 · 단독 출격 스타터 부스트

> **작성일**: `2026-12-28`  
> **상위 설계도**: [DESIGN_GAME_CONTENT_MASTER.md](file:///k:/unityprojects/shoot1/shoot1/docs/DESIGN_GAME_CONTENT_MASTER.md) (`v2.1 확정본`)  
> **선행 기준**: Phase 13 완료 (`522/522 ALL PASS`, CI 가드레일 `8/8 PASS`, 뷰 싱글톤 `8개`, 파일 `<= 500줄`)

---

## 1. Phase 14 목표 및 범위

마스터 컨텐츠 설계도(Phase 14~20)의 첫 번째 기반 단계로서, **모든 후속 컨텐츠 업그레이드(스킬·몬스터·보스·이벤트·재앙)가 흔들리지 않는 단일 수학적 토대**를 구축합니다.

1. **통합 난이도 엔진 (`DifficultyCurveResolver`) SSOT 신설**: Act 1~4 및 Endless가 하나의 0-GC Pure C# 스케일링 수식을 공유합니다.
2. **Act 2 · Act 3 · Act 4 · Endless 실전 스케일링 및 `WavePressureBalancer` 연동**: `1.0f, 1.0f` 하드코딩을 전면 제거하고, 재앙 계약(`AscensionContract`)과 원거리 상한 치환·순환 방위 스폰을 전 모드에 적용합니다. (무한 모드 보스 중복 누적 방지 포함)
3. **Act 1 Phase 1 타임라인 정렬 & `skill_configs.json` 수치 정화**: 90초 Boss 1 이전에 골렘(`Golem`)이 정상 출현하도록 `Act1Phase1` 타임라인을 정비하고, `skill_configs.json`의 샌드박스 소수점 15자리 잔재와 극단적 수치 이중화(`DarkKnight`/`Boss2`/`Boss3`/`StellarRain`)를 정화합니다.
4. **Act 2~4 단독 출격 "선발 원정대 스타터 부스트 (`ExpeditionStarterBoost`)"**: 허브 포탈에서 Act 2/3/4를 단독 출격할 때 Lv.7 / Lv.13 / Lv.19 기준 레벨·시작 스킬 강화·초기 성물·무중단 연속 카드 드래프트(`LevelUpQueue`)를 제공해, 후반 Act 본연의 스케일과 빌드 실험 재미를 동시에 확보합니다.

---

## 2. 세부 작업 계획 (파일 단위 설계 · 전 파일 <= 500줄 · 0-GC 준수)

### Step 14-A. Pure C# 통합 난이도 엔진 신설 (`HappyShoot.Domain`)

| 파일 | 작업 | 핵심 설계 |
| :--- | :---: | :--- |
| `Assets/src/HappyShoot.Domain/LevelDesign/DifficultyCurveResolver.cs` | **신규** (`~190줄`) | `DifficultyScalingSnapshot` (`readonly struct`: `HpMultiplier`, `DamageMultiplier`, `SpeedMultiplier`, `ActBaselineLevel`, `EffectiveCap`).<br/>- Act별 기준선 정적 배열 (`O(1)`, `0-GC`):<br/>  · `Act1`: BaseLv `1`, HpBase `1.00f`, DmgBase `1.00f`, Cap `6.0f`<br/>  · `Act2`: BaseLv `7`, HpBase `1.08f`, DmgBase `1.06f`, Cap `7.0f`<br/>  · `Act3`: BaseLv `13`, HpBase `1.12f`, DmgBase `1.10f`, Cap `8.0f`<br/>  · `Act4`: BaseLv `19`, HpBase `1.16f`, DmgBase `1.14f`, Cap `9.0f`<br/>  *(Act 2~4 몬스터가 이미 높은 `BaseMaxHealth`를 보유하므로 과도한 이중 곱셈을 방지하고 보스 TTK `55~85s`를 유지하는 정밀 보정값 적용)*<br/>- `ComputeCampaignScaling(GameAct, elapsedSec, playerLevel, in AscensionContract, expHpRatio, maxCap, isBoss)`<br/>- `ComputeEndlessScaling(currentWave, in AscensionContract, isBoss)` — 기존 다항식(`1 + 0.22w + 0.03w²`) × 재앙 배율 정식 결합.<br/>- 보스 HP 과팽창 방지: `isBoss == true`일 때 Act 2~4 기준선 및 레벨 계수를 부드럽게 감쇠(`BossSoftScale`)해 스펀지화 차단. |
| `Assets/src/HappyShoot.Domain/LevelDesign/WavePacingDirector.cs` | **수정** | `ComputeEffectiveMobHpScale(...)` 기존 시그니처와 반환값을 100% 보존(기존 Phase 10 테스트 무회귀)하되, 내부 수식 상수를 `DifficultyCurveResolver`와 단일 소스로 정렬. |

### Step 14-B. Act 1 타임라인 정렬 & `skill_configs.json` 수치 정화

| 파일 | 작업 | 핵심 설계 |
| :--- | :---: | :--- |
| `Assets/src/HappyShoot.Domain/Waves/WaveScheduleModels.cs` | **수정** | `CampaignWaveSchedules.Act1Phase1` 시간대 정렬:<br/>- `a1_p1_early`: `0s` (`Slime 70% / Bat 30%`, `0.80s`)<br/>- `a1_p1_mid`: `30s` (`Slime 40% / Bat 35% / Skeleton 25%`, `0.55s`)<br/>- `a1_p1_late`: `60s` (`Slime 28% / Bat 24% / Skeleton 26% / Golem 22%`, `0.36s`, `triggerBossType: Boss`)<br/>→ Boss 1(`90s`) 출현 전 `60~90s` 구간에서 `Golem`을 확실히 조우! |
| `Assets/src/HappyShoot.Domain/Waves/Act1WaveDirector.cs` | **수정** | `GetBaseSpawnInterval`의 `55s/70s/175s` 레거시 분기를 `0~90s` 실제 Phase 1 길이에 맞게 부드럽게 정돈(결정론 시드 테스트 및 `Boss1SpawnTime = 90f` 계약 100% 유지). |
| `Assets/Resources/Config/skill_configs.json` | **수정** | 1) 소수점 15자리 슬라이더 노이즈 일괄 정화 (깔끔한 1~2자리 의도적 수치로 정리).<br/>2) 몬스터 수치 이중화 해소: `DarkKnight` HP `145 → 420`, `ToxicSpider` HP `130 → 240`, `Boss2` HP `3500 → 6500`, `Boss3` HP `10000 → 28000`으로 `MonsterArchetypeCatalog` 및 Phase 14 TTK 목표와 정합성 확보.<br/>3) `StellarRain` 무한 중첩 OP 정상화 (`ArrowCount 81→48`, `Duration 6.0→4.0`, `Cooldown 1.71→2.8`).<br/>*(참고: `ArchitectureContractTests.MonsterGoldenSnapshots`는 `new MonsterTuningConfigData()` 기본값 검증이므로 회귀 0건!)* |

### Step 14-C. 단독 출격 "선발 원정대 스타터 부스트" (`ExpeditionStarterBoost`)

| 파일 | 작업 | 핵심 설계 |
| :--- | :---: | :--- |
| `Assets/src/HappyShoot.Domain/LevelDesign/ExpeditionStarterBoost.cs` | **신규** (`~160줄`) | `ExpeditionStarterProfile` (`readonly struct`) + `ExpeditionStarterBoost` 정적 도메인 서비스:<br/>- `GetProfile(GameAct act, GamePlayMode mode, bool isCarryOver)`:<br/>  · 연속 출격(`isCarryOver == true`) · Act 1 · Endless · Sandbox → 부스트 없음(`Lv.1`)<br/>  · **Act 2 단독**: `Lv.7`, 시작 스킬 `Lv.3`, 드래프트 카드 `3회`, 초기 성물 `0`, 보급 골드 `+120G`<br/>  · **Act 3 단독**: `Lv.13`, 시작 스킬 `Lv.5`, 드래프트 카드 `5회`, 초기 성물 `1종`, 보급 골드 `+250G`<br/>  · **Act 4 단독**: `Lv.19`, 시작 스킬 `Lv.6`, 드래프트 카드 `6회`, 초기 성물 `2종`, 보급 골드 `+400G`<br/>- `ApplyToRun(...)`: `LevelSystem.Reset(profile.StartingLevel)` + 파티 시작 스킬 레벨업(`SkillLevelHook` 연동) + 초기 해금 성물 자동 장착 + 보급 골드 지급 + 반환값 `BonusRewardPicks` 전달. |
| `Assets/src/HappyShoot.View/Flow/GameFlowDirector.cs` | **수정** | `LaunchExpedition(request)`에서 `isCarryOver: false` 및 `!request.IsSandboxMode`일 때 `ExpeditionStarterBoost.ApplyToRun(...)` 실행 → `BonusRewardPicks > 0`이면 기존 `LevelUpView`의 무중단 `LevelUpQueue`에 드래프트 픽을 큐잉하고 전장 입장 배너로 안내! (`<= 500줄` 유지) |

### Step 14-D. 전 모드(Act 2 · Act 3 · Act 4 · Endless) 통합 스케일링 & `WavePressureBalancer` 연동

| 파일 | 작업 | 핵심 설계 |
| :--- | :---: | :--- |
| `Assets/src/HappyShoot.View/Monsters/MonsterScalingCalculator.cs` | **수정** | `ActiveContract` 저장 및 `GetCampaignScaling(GameAct, LevelSystem, elapsedSec, isBoss)` / `GetEndlessScaling(currentWave, isBoss)` 헬퍼 추가. 기존 메서드 하위 호환 100% 유지. |
| `Assets/src/HappyShoot.View/Monsters/MonsterSpawnerView.cs` | **수정** | `SpawnSiegeMonster(MonsterType, Vector2D, float elapsedSeconds = 0f)`가 `MonsterScalingCalculator.GetCampaignScaling(GameAct.Act2, ...)`를 적용하도록 개선. `SpawnScaledMonster(..., float speedMultiplier = 1.0f)` 오버로드(기본값)로 재앙 이동속도 배율 일관 반영. |
| `Assets/src/HappyShoot.View/Bastion/BastionDefenseController.cs` | **수정** | `SpawnSiegeWave` 호출 시 `_timeline.WaveTimer`를 전달해 Act 2 요새 수호에서도 시간·레벨·재앙 스케일링이 정상 작동하도록 연결. |
| `Assets/src/HappyShoot.View/Modes/Act3VolcanoModeController.cs` | **수정** | `1.0f, 1.0f` 하드코딩 제거 → `MonsterScalingCalculator.GetCampaignScaling(GameAct.Act3, _levelSystem, _sim.ElapsedTime, isBoss)` 적용 + `WavePressureBalancer` 도입(원거리 `CinderWyvern` 과밀 치환 + 6초 순환 방위 140° 탈출로 스폰). |
| `Assets/src/HappyShoot.View/Modes/Act4VoidCitadelModeController.cs` | **수정** | `1.0f, 1.0f` 하드코딩 제거 → `MonsterScalingCalculator.GetCampaignScaling(GameAct.Act4, _levelSystem, _sim.ElapsedTime, isBoss)` 적용 + `WavePressureBalancer` 도입(원거리 `RiftWeaver` 과밀 치환 + 6초 순환 방위 스폰). |
| `Assets/src/HappyShoot.View/Modes/EndlessModeController.cs` | **수정** | `MonsterScalingCalculator.GetEndlessScaling(_sim.CurrentWave, isBoss)` 연동(재앙 배율 곱연산 적용) + `WavePressureBalancer` 원거리 치환 + **동시 보스 상한 2기 대기 큐** 추가(보스 무한 중첩 방지). |
| `Assets/src/HappyShoot.View/Bootstrap/GameBootstrapCampaignFactory.cs` | **수정** | Act 3 / Act 4 컨트롤러에 `LevelSystem` 참조 주입 (기존 `Initialize` 오버로드 기본값 `null`로 테스트 하위 호환 유지). |

---

## 3. 성능 · 회귀 방지 · 테스트 검증 계획

### 🛡️ 성능 & 아키텍처 가드레일 체크
- **0-GC 핫패스**: `DifficultyCurveResolver`, `ExpeditionStarterBoost`, `WavePressureBalancer` 전부 `readonly struct` / 정적 배열 / 할당 0바이트로 설계 (단위 테스트에서 `GC.GetAllocatedBytesForCurrentThread() == 0` 단언!).
- **파일 크기**: 수정/신규 전 파일 `<= 500줄` 엄수 (CI 가드레일 #1).
- **View 싱글톤**: 신규 싱글톤 `0개` (`<= 8` 래칫 유지).
- **UI Blur**: `0건` 유지.
- **기존 테스트 무회귀**: 기존 `522/522` 테스트(특히 `ArchitectureContractTests`, `Stage3ModeFlowGuardTests`, `Stage4DataDrivenMonsterAndWaveTests`, `Phase10LevelDesignAndPacingTests`, `Phase12CombatPacingAndCounterplayTests`) 전원 통과 보장.

### 🧪 신규 테스트 & 검증 절차
1. **Domain 단위 테스트 신설**: `Assets/tests/HappyShoot.Domain.Tests/Phase14DifficultyAndStarterBoostTests.cs`
   - `DifficultyCurveResolver`: Act 1~4 및 Endless 전 구간 단조 증가 · 재앙 0/5/10단 정확성 · 보스 소프트 캡 · `0-GC` 검증.
   - `Act1WaveDirector`: `60~89s` 구간 `Golem` 실제 등장 + 시드 결정론 유지 검증.
   - `ExpeditionStarterBoost`: Act 1/2/3/4/Endless 단독 출격 프로필, 연속 출격 미적용, 시작 스킬 레벨업·성물·골드 지급 검증.
2. **View 통합 테스트 신설**: `Assets/tests/HappyShoot.View.Tests/Phase14ScalingAndStarterViewTests.cs`
   - `MonsterScalingCalculator` 재앙 배율 연동(Act 2/3/4/Endless).
   - `GameFlowDirector.LaunchExpedition`으로 Act 3 단독 출격 시 스타터 부스트(`Lv.13`, 스킬 강화, 드래프트 큐) 정상 작동 및 Act 1 출격 시 `Lv.1` 유지 검증.
3. **자동 검증 커맨드**:
   - `pwsh -NoProfile -File scripts/ci_run_domain_tests.ps1` (8대 CI 가드레일 + Domain 전체 PASS)
   - `pwsh -NoProfile -File scripts/ci_run_view_tests.ps1` (Unity 6 Batchmode EditMode 전체 PASS)
   - `pwsh -NoProfile -File scripts/run_balance_sim.ps1 -DurationSeconds 180 -Seeds 3` (밸런스 변화 비교 측정)
4. **문서 & 인덱스 마무리**:
   - 결과 보고서: `docs/TEST_RESULTS_PHASE14_DIFFICULTY_SSOT.txt`
   - 서브 맵 업데이트: `docs/app_map/DOMAIN_META_MAP.md`, `VIEW_CORE_AND_MODES_MAP.md`, `TESTS_AND_TOOLS_MAP.md`, `DOCS_AND_HISTORY_MAP.md`
