# 📋 Phase 15 구현 계획서: 영웅·스킬·진화·원소 반응 개편 · 1회차 게스트 동료 · 🔥 트라이니티 버스트

> **작성일**: `2026-12-28`  
> **상위 설계도**: [DESIGN_GAME_CONTENT_MASTER.md](file:///k:/unityprojects/shoot1/shoot1/docs/DESIGN_GAME_CONTENT_MASTER.md) (`v2.1 확정본`)  
> **선행 기준**: Phase 14 완료 (`533/533 ALL PASS`, CI 가드레일 `8/8 PASS`, 뷰 싱글톤 `8개`, 파일 `<= 500줄`)  
> **설계 원칙**: SOLID (SRP · OCP · LSP · ISP · DIP) + `0-GC` 핫패스 + Zero-Blur + 기존 `533/533` 무회귀

---

## 1. Phase 15 목표 및 핵심 산출물

Phase 14에서 수학적 난이도 토대(`DifficultyCurveResolver`)를 세웠으므로, Phase 15에서는 **플레이어가 손끝으로 느끼는 영웅·스킬·원소·파티 전투의 핵심 재미**를 대폭 업그레이드합니다.

1. **전 클래스 시작 스킬 3~4종 선택 개방**: 마법사만 4종이던 비대칭을 해소하고 전사(3종)·궁수(3종)·마법사(4종) 모두 허브 선발 편성에서 시작 무기를 선택·저장해 출격합니다.
2. **스킬·패시브·진화 결손 해소**:
   - 신규 공용 궁극 진화 **`SolarWheel` (태양륜의 수호검)** 신설: `Orbital + PassiveIgnition(미사용 해소)` → 6검날 고속 공전 + 화상(원소 기폭) + **0.85s 주기 적 투사체 1발 자동 소거**.
   - **`FrostNova` (서리 폭발)** 공식 재개방 + `BlizzardNova` 레시피 복구 및 `CombatHitResolver` 통합(원소 반응·딜미터기·룬 연동).
   - **전 클래스 원소 태그 개방**: 진화 스킬(`BloodEater` 화상 / `TempestWhirlwind` 감전 / `StormBow` 감전 / `PhantomGlaive` 오한 / `StellarRain` 화상 / `SolarWheel` 화상) 및 궁수 태그-인(`TagRanger` 감전)에 원소 부여 → 어느 영웅 조합이든 융해·과부하·초전도 시너지 폭파.
3. **궁수 DPS 균형 정상화 (`KPI: 3영웅 DPS 편차 <= ±15%`)**: Phase 14 시뮬레이터에서 측정된 궁수 열세(`137.3` vs 전사 `172.9`)를 `PiercingArrowEffect` · `WindGlaiveEffect` · `HeroClassCatalog` · `skill_configs.json` 정밀 조율로 해결.
4. **1회차 게스트 동료 합류 체험 (`GuestCompanionTrialDirector`)**: 1회차(`ClearCount == 0`) Act 1 Boss 1(고블린 킹) 격파 직후, 영구 세이브 오염 없이 해당 런 한정으로 전사 동료가 합류해 첫 판부터 태그-인 & 원소 공명을 체험합니다.
5. **🔥 킬러 기능 #1 — 3영웅 합동 필살기 "트라이니티 버스트 (`TrinityBurstSystem`)"**: 태그 공명 3연쇄 또는 피버 활성 중 태그-인 교대 시, **전사(중력 집결) → 마법사(화염+전격 원소 대폭발) → 궁수(성운 확정 치명 폭격 + 파티 15% 회복)** 3단 합동 필살기를 0-GC로 실행하고 3색 충격파·히트스톱·줌펀치로 연출합니다.

---

## 2. SOLID 파일별 상세 구현 계획 (전 파일 <= 500줄 · 0-GC)

### Step 15-A. 전 클래스 시작 스킬 개방 (OCP Data-Driven)

| 파일 | 작업 | SOLID 설계 세부 내용 |
| :--- | :---: | :--- |
| `Assets/src/HappyShoot.Domain/Entities/HeroClassCatalog.cs` | **수정** | - `WarriorDef.SelectableStartSkillIds = { Slash, GroundStomp, Whirlwind }` (`CreateWarriorStartingSkill(startSkillId)` 3종 생성, 미지정 시 `Slash` 기본값 유지 → 기존 골든 테스트 100% 무회귀).<br/>- `RangerDef.SelectableStartSkillIds = { Bow, Glaive, ArrowRain }` (`CreateRangerStartingSkill(startSkillId)` 3종 생성, 미지정 시 `Bow` 기본값 유지).<br/>- `WizardDef.SelectableStartSkillIds = { Fireball, Blizzard, ChainLightning, FrostNova }` (기존 4종 유지). |
| `Assets/src/HappyShoot.Domain/Save/UnifiedSaveData.cs` + `UnifiedSaveManager.cs` | **수정** | - `SelectedWarriorStartSkill = "slash"`, `SelectedRangerStartSkill = "bow"` 필드 추가 (`SchemaVersion 4` 무손실 확장, 기존 `SelectedWizardStartSkill` 및 레거시 `FrostNova→Blizzard` 마이그레이션 100% 보존).<br/>- `GetStartSkillForClass(CharacterClassType)` / `SetStartSkillForClass(CharacterClassType, string)` 추가. |
| `Assets/src/HappyShoot.Domain/Session/ExpeditionLaunchRequest.cs` | **수정** | - 기존 생성자 시그니처 100% 하위 호환 유지 + 선택적 `leaderStartSkillId` / `ResolveStartSkillFor(CharacterClassType)` 추가. |
| `Assets/src/HappyShoot.View/Bootstrap/ExpeditionPartyBuilder.cs` | **수정** | - `BuildParty(...)`가 선택적 `leaderStartSkillId`를 받아 `startingLeader` 클래스(전사/궁수/마법사)에 정확한 시작 스킬을 적용. |
| `Assets/src/HappyShoot.View/UI/StartSkillSelectorView.cs` + `HubSquadLoadoutUiView.cs` + `HubSanctuaryController.cs` | **수정** | - `StartSkillSelectorView`를 클래스별 데이터 주도 옵션 카탈로그(`SetActiveHeroClass(CharacterClassType, string)`)로 리팩토링.<br/>- 허브 모닥불 편성 모달에서 리더 변경 시 해당 클래스의 시작 스킬 3~4종 선택 UI 즉시 전환 (Zero-Blur 9-Slice 유지). |

### Step 15-B. 공용 궁극 진화 `SolarWheel` · `FrostNova` 재개방 · 원소 개방 · 궁수 DPS 균형

| 파일 | 작업 | SOLID 설계 세부 내용 |
| :--- | :---: | :--- |
| `Assets/src/HappyShoot.Domain/Skills/SkillIds.cs` | **수정** | - `public const string SolarWheel = "solar_wheel";` (`TryGetBaseSkillId` → `Orbital` 매핑 → `RuneManager` 자동 룬 승계!).<br/>- `public const string TrinityBurst = "trinity_burst";` (딜미터기 기록용 ID). |
| `Assets/src/HappyShoot.Domain/Skills/Effects/SolarWheelEffect.cs` | **신규** (`~110줄`) | - `SolarWheelEffect : OrbitingBladesEffect` (**LSP 준수** — 기존 공전/0-GC 계약 상속·확장):<br/>  · 6검날, 반경 `2.6m`, 회전 `5.6 rad/s`, 기본 위력 `48f`, **`DamageType.Fireball` + 4초 화상(Burn)** 부여.<br/>  · **`0.85s` 주기 `SolarWheelInterceptPulseEvent` 발행** → `EnemyProjectileManagerView`가 반경 내 적 투사체 1발을 0-GC 자동 소거. |
| `Assets/src/HappyShoot.Domain/Skills/Effects/BlizzardNovaEffect.cs` | **수정** | - 직접 `monster.TakeDamage` 대신 `CombatHitResolver.ResolveHit(..., DamageType.Ice, ...)` 경유로 업그레이드 → 원소 반응·룬·딜미터기·각성 100% 연동. |
| `BloodEaterEffect.cs`, `TempestWhirlwindEffect.cs`, `ExpeditionParty.TagIn.cs`, `StormArrowEffect.cs`, `SkillFieldSimulation.cs` | **수정** | - 전 클래스 원소 태그 개방:<br/>  · `BloodEaterEffect`: 적중 시 3초 화상(`ApplyBurn`)<br/>  · `TempestWhirlwindEffect`: 적중 시 3초 감전(`ApplyShock`)<br/>  · `TagRanger` (`PiercingFanVolley`): 부채꼴 화살 적중 시 3초 감전(`ApplyShock`)<br/>  · `StormArrowEffect` 감전 / `PhantomGlaive` 오한 / `StellarRain` 화상 부여 (`SkillFieldSimulation` 내 0-GC 적용) |
| `PiercingArrowEffect.cs`, `WindGlaiveEffect.cs`, `HeroClassCatalog.cs`, `HeadlessBalanceSimulator.cs`, `Assets/Resources/Config/skill_configs.json` | **수정** | - **궁수 DPS 균형 조정 (`KPI: 3영웅 DPS 편차 <= ±15%`)**: `PiercingArrowEffect` (`BaseDamage 22→29`, 쿨 `1.20s→0.95s` 레벨 성장 보강) · `WindGlaiveEffect` (`28→32`) · JSON/시뮬레이터 동기화. |
| `Assets/src/HappyShoot.View/Bootstrap/SkillRegistryHelper.cs` | **수정** | - `FrostNova` 마법사 보상 풀 공식 재등록 + `BlizzardNova` (`FrostNova + PassiveHeart`) 레시피 등록.<br/>- `SolarWheel` (`Orbital + PassiveIgnition → 태양륜의 수호검`) 레시피 등록 + `PassiveIgnition` 시너지에 `Orbital` 연결. |
| `PlayerView.cs`, `OrbitingBladeView.cs`, `EnemyProjectileManagerView.cs`, `RewardIconHelper.cs` | **수정** | - `SolarWheel` 황금 화염 6검날 비주얼, 투사체 1발 0-GC 요격, `solar_wheel` 아이콘 매핑. |

### Step 15-C. 1회차 게스트 동료 합류 체험 (`GuestCompanionTrialDirector`)

| 파일 | 작업 | SOLID 설계 세부 내용 |
| :--- | :---: | :--- |
| `Assets/src/HappyShoot.Domain/Party/GuestCompanionTrialDirector.cs` | **신규** (`~110줄`) | - `IGuestCompanionPolicy` + `DefaultGuestCompanionPolicy` (**OCP/DIP**, 0-GC).<br/>- 1회차(`permanentClearCount == 0`) Act 1 Boss 1(고블린 킹) 격파 시 영구 세이브 무오염 상태로 해당 런 한정 `Warrior` 임시 해금 + 풀회복 + 쿨 초기화 + `GuestCompanionJoinedEvent` & 축하 배너 발행. |
| `Assets/src/HappyShoot.Domain/Events/PartyEvents.cs` | **수정** | - `GuestCompanionJoinedEvent` 및 `TrinityBurstExecutedEvent` (`readonly struct`, 0-GC) 추가. |
| `Assets/src/HappyShoot.View/Modes/Act1SurvivalModeController.cs` | **수정** | - Boss 1 격파 시 `GuestCompanionTrialDirector` 호출 + `PartySwitchController.SyncAfterPartyStateChanged()` 연동. |

### Step 15-D. 🔥 3영웅 합동 필살기 — "트라이니티 버스트 (`TrinityBurstSystem`)"

| 파일 | 작업 | SOLID 설계 세부 내용 |
| :--- | :---: | :--- |
| `Assets/src/HappyShoot.Domain/Combat/TrinityBurstSystem.cs` | **신규** (`~220줄`) | - `ITrinityBurstPolicy` + `DefaultTrinityBurstPolicy` (**OCP/DIP**, 0-GC pre-allocated `List<ISpatialEntity>` buffer).<br/>- 2가지 발동 조건: ① 태그 공명 3연쇄 (`RequiredResonanceChain = 3`, 2인+ 해금 파티) 또는 ② 피버 활성 중 태그-인 강림 (쿨다운 `18.0s`).<br/>- 3단 합동 콤보:<br/>  1) **전사 — 중력 집결**: 반경 `8.5m` 흡인 + `1.5s` 동결 + `160 × AP` 물리 충격<br/>  2) **마법사 — 원소 대폭발**: 반경 `7.5m` 화염+전격 복합(`260 × AP`, `Burn`+`Shock` 부여 → 원소 반응 대연쇄)<br/>  3) **궁수 — 성운 일제사격**: 최고 체력/보스 우선 `8.5m` 확정 치명타(`180 × AP`, 보스/엘리트 `+35%`) + 파티 전원 `15%` 회복 & 태그 쿨 초기화.<br/>- 모든 피해 `CombatHitResolver.ResolveHit(..., SkillIds.TrinityBurst)` 경유 (딜미터기 자동 집계). |
| `PartySwitchController.cs` + `GameBootstrapUiFactory.cs` | **수정** | - `TrinityBurstSystem` 보유·틱(`FeverGaugeSystem` 주입, 신규 싱글톤 0개). |
| `PartyTagInChoreographer.cs` | **수정** | - `TrinityBurstExecutedEvent` 수신 시 3영웅 강림/승리 포즈 + 3색 동심원 충격파 + `HitStopTier.Dramatic` + 카메라 줌 펀치 + 배너 + `SupernovaBlast` SFX. |

---

## 3. 성능 · 회귀 · 테스트 검증 계획

- **0-GC & 가드레일**: `TrinityBurstSystem`, `SolarWheelEffect`, `GuestCompanionTrialDirector`, `HeroClassCatalog` 핫패스 `0 bytes` 할당 검증 · 전 파일 `<= 500줄` · View 싱글톤 `<= 8` · Blur `0건`.
- **신규 테스트**:
  - `Assets/tests/HappyShoot.Domain.Tests/Phase15HeroSkillEvolutionAndTrinityTests.cs`
  - `Assets/tests/HappyShoot.View.Tests/Phase15StartSkillAndTrinityViewTests.cs`
- **전체 게이트 검증**:
  - `pwsh -NoProfile -File scripts/ci_run_domain_tests.ps1` (8대 가드레일 + Domain ALL PASS)
  - `pwsh -NoProfile -File scripts/ci_run_view_tests.ps1` (Unity 6 EditMode `533+` ALL PASS)
  - `pwsh -NoProfile -File scripts/run_balance_sim.ps1 -DurationSeconds 180 -Seeds 3` (**3영웅 DPS 편차 `<= ±15%` KPI 달성 검증**)
  - 결과 저장: `docs/TEST_RESULTS_PHASE15_HERO_SKILLS_AND_TRINITY.txt` + `APP_MAP` 서브 맵 갱신.
