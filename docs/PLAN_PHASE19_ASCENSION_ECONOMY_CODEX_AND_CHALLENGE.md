# 📋 Phase 19 상세 구현 계획서 — 재앙 1~10단 실전 변이 · Act별 보석 파밍 · 고대 성물 18종 · 📖 진화/몬스터 도감 · 룬 초월 · 🌱 일일/주간 시드 챌린지

> **작성일**: `2026-12-28`  
> **기준 설계도**: [`DESIGN_GAME_CONTENT_MASTER.md`](file:///k:/unityprojects/shoot1/shoot1/docs/DESIGN_GAME_CONTENT_MASTER.md) (`v2.1` 확정본)  
> **현재 베이스라인**: Phase 18 완료 — `575/575 ALL PASS` (Domain `439/439` + View `136/136`), 정적 CI 가드레일 `8/8 PASS`, View 싱글톤 `8 <= 8`, 180s 밸런스 3클래스 100% 생존

---

## 0. SOLID 설계 원칙 · 성능 & 무결성 가드

1. **SOLID 확장성**:
   - **SRP**: 각 신규 시스템을 독립 Pure C# 도메인 클래스(`AscensionMutatorRules`, `GemDropDistributionPolicy`, `CodexCatalog`, `CodexProgressTracker`, `RuneTranscendencePolicy`, `SeededChallengeDirector`)로 분리합니다.
   - **500줄 캡 선제 방어**: 500줄에 근접한 기존 파일(`BattleEventManagerView.cs` 498줄, `HubSanctuaryController.cs` 494줄, `PlayerEntity.cs` 491줄, `UnifiedSaveManager.cs` 474줄)은 비대화를 원천 차단하고 전용 헬퍼(`AscensionRuntimeApplier`, `CodexTabContentBuilder`)로 추출합니다.
   - **OCP / DIP**: `IAscensionMutatorPolicy`, `AscensionBossPhasePolicy : IBossPhasePolicy`(Phase 17 보스 정책 무수정 데코레이터), `IGemDropPolicy`, `IRuneTranscendencePolicy`, `ISeededChallengePolicy`.
2. **성능 & UI 원칙**:
   - 전투 핫패스(`Update`, 킬/드랍/도감 카운팅) **0-GC** (`int[29]` 킬 버퍼, `readonly struct` 정책 스냅샷, 고정 배열).
   - 신규 UI 전량 **비-싱글톤** (싱글톤 래칫 `8 <= 8` 유지) & **Blur 컴포넌트 0건** (Zero-Blur).
3. **세이브 Schema v4 100% 하위호환**:
   - `UnifiedSaveData.CurrentSchemaVersion = 4` 유지 (기존 `Phase10LevelDesignAndPacingTests` 계약 보존) + 신규 필드는 `EnsureIntegrityAndMigrateSchema()`에서 안전 초기화.
4. **골든 계약 보호**:
   - `MonsterType` 29종 불변, `GamePlayMode` 9모드 불변, `HubFacilityRegistry` 기본 8시설 불변.
   - `Phase10LevelDesignAndPacingTests.cs:357`의 성물 총 개수 단언만 `12 → 18`로 갱신.

---

## 1. 단계별 상세 구현 계획 (Step 19-A ~ Step 19-F)

### 🔥 Step 19-A — 재앙 계약 (Ascension 0~10단) 실전 전장 변이 10종

| 단계 | 명칭 | 신규 누적 전장 규칙 변이 (`AscensionMutatorRules`) | 연동 대상 |
| :-: | :--- | :--- | :--- |
| **1** | 짙어지는 그림자 | `SwarmRush` 스폰 밀도 `+15%` (`1.35x → 1.50x`) | `WavePacingDirector` |
| **2** | 정예의 행진 | 엘리트 빈도 `+25%` + **출격 초반 호위 정예 1체 동반** | `WavePacingDirector` · `AscensionRuntimeApplier` |
| **3** | 탄막 폭풍 | 적 탄속 `+12%+` + **원거리 동시 상한 `+2`** | `WavePressureBalancer` · `EnemyProjectileManagerView` |
| **4** | 광란의 무리 | **`Calm` 구간 `-4초` 단축** (`20s → 16s`) + 스쿼드 압박 강화 | `WavePacingDirector` |
| **5** | 혈월의 서약 | **날씨 주기 `-30%`** (`150s → 105s`) + 혈월 중 적 이속 `+10%` | `BattleEventDirector` |
| **6** | 심연의 가호 | **보스 브레이크 게이지 `+25%`** + **Phase B `65% → 72%` 조기화** | `AscensionBossPhasePolicy` (`IBossPhasePolicy` 데코레이터) |
| **7** | 불사의 군단 | **회복 효율 `-25%`** (`0.75x`) + 필드 오브젝트 스폰 간격 `+25%` | `PlayerEntity.Heal` · `FieldObjectManager` |
| **8** | 공허의 압박 | **엘리트 이중 수식어(Dual Affix) 확률 `35%`** | `WavePacingDirector` · `MonsterEntity.ApplySecondaryEliteAffix` |
| **9** | 파멸의 전조 | **보스 Phase C `30% → 38%` 조기화** + **보스 Phase B 진입 시 호위 정예 1체 소환** | `AscensionBossPhasePolicy` · `AscensionRuntimeApplier` |
| **10** | 종말의 심연 | 저주 제단 골드 보상 `1.5x` + **출격 시 전설 성물 1종 무료 지급** + **황금 칭호/오라 해금** | `BattleEventDirector` · `AscensionRuntimeApplier` |

- **신규 파일**:
  - `Assets/src/HappyShoot.Domain/LevelDesign/AscensionMutatorRules.cs` (`IAscensionMutatorPolicy`, `DefaultAscensionMutatorPolicy`, `AscensionMutatorRules`, `AscensionBossPhasePolicy : IBossPhasePolicy`)
  - `Assets/src/HappyShoot.View/LevelDesign/AscensionRuntimeApplier.cs` — `BattleEventManagerView.cs`(498줄)에서 재앙 적용 로직을 SRP 분리하여 `BattleEventManagerView.cs`를 `~475줄`로 경량화!
- **수정 파일**:
  - `AscensionContract.cs` (기존 8-인자 생성자·`ForTier(0)/(5)` 계약 보존, `Mutators` 및 단계별 핵심 변이 요약 제공)
  - `WavePacingDirector.cs`, `WavePressureBalancer.cs`, `BattleEventDirector.cs`, `BattleEventDirector.WeatherAndEffects.cs`, `FieldObjectManager.cs`, `PlayerEntity.CombatModifiers.cs`, `PlayerEntity.cs` (`Heal()` 1줄 반영), `MonsterSpawner.cs`, `MonsterSpawnerView.cs`.

---

### 💎 Step 19-B — Act별 3색 보석 타겟 파밍 & 무한 모드 "보석 축복 지정"

- **신규 파일**:
  - `Assets/src/HappyShoot.Domain/Gems/GemDropDistributionPolicy.cs` (`IGemDropPolicy`, `ActTargetedGemDropPolicy`, `GemDropWeights`, 0-GC):
    - **Act 1**: 루비 `34%` / 에메랄드 `33%` / 자수정 `33%` (균등 입문)
    - **Act 2**: **루비 `60%`** / 에메랄드 `20%` / 자수정 `20%`
    - **Act 3**: **루비 `45%`** / 에메랄드 `10%` / **자수정 `45%`**
    - **Act 4**: 루비 `10%` / **에메랄드 `45%`** / **자수정 `45%`**
    - **Endless**: **선택 축복 보석 `65%`** / 나머지 각 `17.5%` (미지정 시 균등)
    - `GetActFarmingHint(act, mode, endlessBlessing)` 제공
- **수정 파일**:
  - `GemManager.cs`: `DropPolicy`, `ActiveAct`, `ActiveMode`, `EndlessGemBlessing`, `RollDropGemType()` 통합 (기본값 균등 폴백으로 하위호환 보장).
  - `UnifiedSaveData.cs`: `SelectedEndlessGemBlessing = -1` (`-1: None`, `0: Ruby`, `1: Emerald`, `2: Amethyst`).
  - `HubPortalGateUiView.cs`: 각 전장 버튼에 주력 보석 배지 표시 + 무한 모드 선택 시 3색 보석 축복 토글 행 표시.
  - `GameFlowDirector.cs`: 모드 진입 시 `GemManager`의 `ActiveAct`, `ActiveMode`, `EndlessGemBlessing` 자동 동기화.

---

### 🏺 Step 19-C — 신규 고대 성물 6종 추가 (12종 → 18종)

| ID | 성물명 | 등급 | 효과 (0-GC 훅) | 해금 조건 |
| :--- | :--- | :---: | :--- | :--- |
| `elemental_conduit` | **원소 공명 도관** | 일반 | 원소 반응 피해 `+35%` & 반응 발동 시 피버 `+4` 충전 | 누적 원소 반응 150회 |
| `tag_resonance_bell` | **교대 공명의 종** | 일반 | 영웅 교대 쿨타임 `-0.8s` & 교대 후 4초간 공격력 `+22%` | 영웅 교대 30회 |
| `shatter_core_ring` | **파쇄핵 반지** | 일반 | 보스 브레이크 게이지 축적 `+35%` & 그로기 보스 추가 피해 `+20%` | Act 2 클리어 |
| `phoenix_ember_feather` | **불사조 잿빛 깃털** | 전설 | 치명 피해 시 런당 1회 HP 45% 부활 + 6m 화염 충격파 | Act 3 클리어 |
| `arcane_overclock_coil` | **비전 과부하 코일** | 일반 | 쿨타임 감소 `+12%` & 15초마다 주변 5체 무료 연쇄 번개 방전 | Act 4 클리어 |
| `calamity_sovereign_crown` | **종말 군주의 왕관** | 전설 | 공격력 `+18%` · 이속 `+10%` · 최대 HP `+20%` · 보석 드랍 `+2%` | 재앙 5단계 클리어 (또는 재앙 10단 시작 지급) |

- **수정 파일**:
  - `RelicModels.cs` (`RelicRarity`: `Standard` / `Legendary` + 6종 상수), `RelicManager.cs` (18종 등록, 해금 조건, 0-GC 신규 훅), `PlayerEntity.CombatModifiers.cs`, `ExpeditionParty.cs`, `ElementalReactionResolver.cs`, `BattleEventManagerView.cs`.
  - `Phase10LevelDesignAndPacingTests.cs:357`: 성물 총 개수 단언 `12 → 18` 갱신.

---

### 📖 Step 19-D — 진화 레시피(11종) & 몬스터 도감(29종) + 킬 마일스톤 보너스

- **신규 Domain 파일**:
  - `Assets/src/HappyShoot.Domain/Codex/CodexCatalog.cs`:
    - **진화 레시피 11종 SSOT** (`Slash/Whirlwind/GroundStomp/Bow/Glaive/ArrowRain/Fireball/Blizzard/ChainLightning/FrostNova/Orbital` — 클래스·기본 스킬·재료 패시브·진화 무기·원소 태그·효과 요약).
    - **몬스터 도감 29종 SSOT** (소속 Act, 8대 전술 역할군, 고유 행동/파훼 팁, 3단 마일스톤 일반 `25/100/300`, 보스 `1/3/10`).
  - `Assets/src/HappyShoot.Domain/Codex/CodexProgressTracker.cs`:
    - `EventBus`의 `MonsterDiedEvent`, `SkillEvolvedEvent` 구독 → `int[29]` 메모리 캐시 0-GC 누적 후 `FlushToSave(UnifiedSaveData)` 일괄 영속화.
    - `ComputeMilestoneBonuses()`: 상한 캡 영구 보너스(`MaxHp <= +12%`, `AttackPower <= +8%`, `GoldGain <= +15%`) 산출 → `ExpeditionPartyBuilder` 출격 스탯 연동.
- **신규 View 파일 (비-싱글톤, Zero-Blur)**:
  - `Assets/src/HappyShoot.View/UI/CodexUiView.cs` + `Assets/src/HappyShoot.View/UI/CodexTabContentBuilder.cs`:
    - **탭 1: ⚔️ 진화 레시피 (11종)** — 인게임 일시정지 중 열면 현재 파티 보유 스킬/패시브 실시간 하이라이트 + **"진화 임박!"** 최상단 정렬!
    - **탭 2: 🧬 몬스터 도감 (29종)** — 3단 마일스톤 진행 바, 전술 파훼 팁, 누적 영구 보너스 헤더.
    - **탭 3: 🏺 고대 성물 (18종)** — 해금 상태, 해금 조건 힌트, 현재 장착 강조.
- **접근 경로**:
  - 허브 `expansion_slot_1` (`HubFacilityType.ExpansionSlot` 계약 유지) 인터랙션 + 허브 단축키 `[B]` + `PauseMenuUiView.cs` `📖 도감 / 진화표` 버튼.
- **저장 필드 (`UnifiedSaveData.cs`, Schema v4 유지)**:
  - `BestiaryKills` (`SerializableDict`), `DiscoveredEvolutionIds` (`List<string>`).

---

### 🌟 Step 19-E — 엔드게임 룬 초월 (Rune Transcendence Lv.1~5) 골드 + 보석 싱크

- **신규 Domain 파일**:
  - `Assets/src/HappyShoot.Domain/Forge/RuneTranscendencePolicy.cs`:
    - `MaxTranscendenceTier = 5` (룬 `Lv.10` 도달 시 해금).
    - 비용: 골드 `1,500G × (tier + 1)` + 주력 보석 `8 + tier × 4` + 보조 2색 보석 각 `3 + tier × 2`.
    - 효과(기존 하드 캡 엄수): 초월 1단당 피해 `+4%`, 범위 `+2.5%`, 쿨감 `+1.5%p` (`Damage <= 3.0x`, `Area <= 2.5x`, `Cooldown >= 0.25x`).
- **수정 파일**:
  - `ForgeSaveData.cs` (`RuneTranscendenceLevels` + 헬퍼), `RuneManager.cs` (`GetTranscendenceLevel`, `CanTranscendRune`, `TryTranscendRune`, `GetModifiersForSkill` 자동 반영), `UnifiedSaveManager.cs` (최소 초기화/리셋), `RuneInscriptionTabView.cs` (`Lv.10` 도달 시 **`🌟 초월 강화 (+1~+5)`** 버튼 전환 및 카드 `★+N` 배지).

---

### 🌱 Step 19-F — 일일/주간 고정 시드 챌린지 런 ("오늘의 차원 균열")

- **신규 Domain 파일**:
  - `Assets/src/HappyShoot.Domain/LevelDesign/SeededChallengeModels.cs`: `ChallengeCadence` (`Daily`/`Weekly`), `SeededChallengeDescriptor`, `ChallengeRunScoreBreakdown`, `ChallengeRank` (`S/A/B/C`).
  - `Assets/src/HappyShoot.Domain/LevelDesign/SeededChallengeDirector.cs`:
    - 플랫폼 독립 FNV-1a 32-bit 결정론 해시로 `CreateDailyChallenge(utcDate)` (`D-YYYYMMDD`) / `CreateWeeklyChallenge(utcDate)` (`W-YYYY-Www`) / `CreateCustomChallenge(int customSeed)` 생성.
    - 고정 시드 + 대상 Act + 추천 영웅 + 고정 변이 2종(`EndlessMutatorSystem` 재사용) + 300초(5분) 목표 + 첫 클리어 보상(일일 `400G + 보석 3`, 주간 `1,200G + 보석 9`).
    - `EvaluateScore(...)` (S/A/B/C 랭크) & `RecordResultToSave(...)` (최고 점수 및 1회 보상 중복 방지 영속화).
- **신규 View 파일 (비-싱글톤, Zero-Blur)**:
  - `Assets/src/HappyShoot.View/UI/SeededChallengeUiView.cs`: 일일 / 주간 / 커스텀 시드 입력 3모드 카드, 시드 코드 & 2중 변이 배지, 최고 점수/랭크, 보상 상태, 즉시 출격 버튼.
- **수정 파일**:
  - `ExpeditionLaunchRequest.cs` (`DeterministicSeed`, `ChallengeId`, `ChallengeMutator1`, `ChallengeMutator2`, `IsSeededChallenge`, `CreateForSeededChallenge`), `UnifiedSaveData.cs` (일일/주간 ID·최고 점수·보상 수령 여부), `HubPortalGateUiView.cs` (`🌱 오늘의 차원 균열` 진입 버튼), `GameFlowDirector.cs` / `GameRuntimeContext.cs` / `GameBootstrapUiFactory.cs`.

---

## 2. ✨ 형님께 제안드리는 Phase 19 보너스 아이디어 2선

1. **보너스 A — 🏆 재앙 10단 정복자 황금 칭호 & 진화 임박 자동 정렬**:
   - 재앙 10단 클리어 시 허브 및 도감 상단에 **`[종말의 정복자]` 황금 배지**가 점등되며, 인게임 일시정지 중 도감의 진화 레시피 탭을 열면 **현재 파티가 보유한 스킬/패시브와 일치하는 레시피가 최상단으로 자동 정렬 + `"진화 임박!"` / `"재료 보유"` 하이라이트**되어 1초 만에 다음 빌드 방향을 잡을 수 있습니다.
2. **보너스 B — 🔢 시드 챌린지 커스텀 시드 입력 & 시드 코드 표시**:
   - 일일/주간 고정 시드 외에도 `SeededChallengeUiView`에서 **시드 코드 표시(예: `D-20261228 #482910`) + 커스텀 숫자 시드 입력창**을 제공해, 재미있었던 판을 동일 시드로 재도전하거나 밸런스 비교 테스트에 즉시 활용할 수 있습니다.

---

## 3. 자동화 테스트 & 최종 검증 계획

1. **신규 테스트 스위트 2종**:
   - `Assets/tests/HappyShoot.Domain.Tests/Phase19AscensionEconomyCodexChallengeTests.cs` (재앙 1~10단 변이·`AscensionBossPhasePolicy`·T7 회복 감쇠·T8 이중 수식어, Act 1~4/무한 보석 타겟 분포, 18종 성물 해금/신규 훅 0-GC, 도감 11진화/29몬스터 마일스톤 & 캡, 룬 초월 비용/스탯 캡, 일일/주간/커스텀 시드 결정론 & 점수/보상 중복 방지, Schema v4 하위호환/리셋).
   - `Assets/tests/HappyShoot.View.Tests/Phase19CodexChallengeForgeAndPortalViewTests.cs` (`CodexUiView` 3탭 & 진화 하이라이트 Zero-Blur, `SeededChallengeUiView` 일일/주간/커스텀 시드 Zero-Blur, `HubPortalGateUiView` 보석 힌트 & 무한 보석 축복, `RuneInscriptionTabView` Lv.10 초월 전환, `PauseMenuUiView` 도감 버튼).
2. **필수 검증 명령**:
   - `pwsh -NoProfile -ExecutionPolicy Bypass -File scripts/ci_run_domain_tests.ps1` → **8/8 정적 가드레일 PASS + Domain 447+ ALL PASS**
   - `pwsh -NoProfile -ExecutionPolicy Bypass -File scripts/ci_run_view_tests.ps1` → **Unity 6 EditMode 588+ ALL PASS** (View 싱글톤 `8 <= 8`)
   - `pwsh -NoProfile -ExecutionPolicy Bypass -File scripts/run_balance_sim.ps1 -DurationSeconds 180 -Seeds 3` → **3클래스 100% 생존 & DPS 리그레션 0건**
3. **증빙 & 지도 동기화**:
   - `docs/TEST_RESULTS_PHASE19_ASCENSION_ECONOMY_CODEX_AND_CHALLENGE.txt` 저장, `APP_MAP.md` 및 관련 서브맵 전부 동기화, `walkthrough.md` 작성.
