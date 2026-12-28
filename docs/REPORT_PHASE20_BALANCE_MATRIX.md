# Phase 20 밸런스 매트릭스 검증 리포트 (Before vs After)

> **AppVersion**: `v2.0.0` (2026-12-28) | **최종 KPI 판정**: **12/12 (ALL PASS)** | **SSOT**: `Assets/Resources/Config/skill_configs.json`

## 0. Phase 19 (Before) vs Phase 20 (After) KPI 비교표

| KPI 항목 | 목표 기준 | Before (Phase 19 원본) | After (Phase 20 최종) | 판정 |
| :--- | :--- | :--- | :--- | :---: |
| **KPI-1A** 영웅 3종 180초 DPS 편차 | `<= ±15%` | `±18.6%` (W=230, R=305, Z=236) | **`±4.7%`** (W=273, R=274, Z=255) | **PASS** |
| **KPI-1B** 영웅 3종 330초 DPS 편차 | `<= ±15%` | `±25.9%` (W=457, R=332, Z=300) | **`±15.0%`** (W=391, R=477, Z=377) | **PASS** |
| **KPI-2** 핵심 스킬 4종 점유율 다양성 | `10% ~ 45%` | `3.5% ~ 39.2%` (Orbital 3.5%/8.4% 사멸) | **`12.5% ~ 36.4%`** (전 영웅 12개 스킬 균형) | **PASS** |
| **KPI-3A** Act 1 보스 1 (고블린 킹) TTK | `20 ~ 35초` | `9.6초` (6/6, 과도한 저체력) | **`24.1초`** (6/6 처치) | **PASS** |
| **KPI-3B** Act 1 보스 2 (드래곤 핀드) TTK | `30 ~ 45초` | `32.7초` (5/6 처치) | **`32.9초`** (6/6 처치) | **PASS** |
| **KPI-3C** Act 1 보스 3 (아크 리치) TTK | `50 ~ 80초` | `109.8초` (1/6 처치, 과도한 HP) | **`62.2초`** (6/6 처치) | **PASS** |
| **KPI-4A** 재앙 0단 (NoMeta 솔로) 생존율 | `75 ~ 100%` | `67%` (6/9) | **`100%`** (12/12) | **PASS** |
| **KPI-4B** 재앙 3단 (NoMeta 솔로) 생존율 | `35 ~ 75%` | `67%` (6/9) | **`50%`** (6/12) | **PASS** |
| **KPI-4C** 재앙 6단 (NoMeta 솔로) 장벽 | `<= 20%` | `33%` (3/9) | **`17%`** (2/12) | **PASS** |
| **KPI-4D** 재앙 10단 (NoMeta 솔로) 절망 | `<= 5%` | `22%` (2/9) | **`0%`** (0/12) | **PASS** |
| **KPI-4E** 재앙 10단 (종결 메타 3영웅 파티) | `>= 50%` | `100%` (3/3) | **`100%`** (4/4) | **PASS** |
| **KPI-5** 3영웅 파티 태그·원소·트리니티 | 모두 > 0 | Tags=112, Reactions=462, Trinity=44 | **Tags=112, Reactions=384, Trinity=44** | **PASS** |

> **주요 폴리싱 및 실전 버그 수정 요약**:
> 1. **샌드박스 소수점 잔재 전수 정화**: `Slash(38.35→38)`, `BloodEater(130.53→240)`, `TempestWhirlwind(90.37→170)`, `MeteorStrike(111.07→115)`, `Bat MoveSpeed(3.49→3.5)` 등 모든 스킬·진화·몬스터 수치를 의도된 정수로 정리
> 2. **스킬 회귀 버그 수정**: `Blizzard` Lv.5 쿨타임 역전(`4.0→6.0s`)을 단조 감소(`3.8→3.6→3.4→3.2→3.0s`)로 수정, `ArrowRain` Lv.5 과중첩 정상화, `GroundStomp`/`Whirlwind` Lv.1~5 명시적 스케일링 추가
> 3. **사멸 스킬 구제**: `Orbital` 반경(`2.0→3.0~3.8m`)·블레이드(`2→3~5`)·Lv.1~5 튜닝 추가로 전사/궁수 핵심 스킬 다양성 `12.5%~36.4%` 달성
> 4. **보스 TTK 및 재앙 곡선 정렬**: `Boss1(1000→2600)`·`Boss2(6500→6800)`·`Boss3(28000→11200)` HP/공격력 및 `FrostNova`/`Blizzard` 과도한 영구 감속 정상화
> 5. **실전 프로덕션 크래시 버그 발견·수정**: 시뮬레이션 중 `RelicManager.OnMonsterKilled` (`VolatileCorpses` 연쇄 폭파 시 공유 `_queryBuffer` 재진입 `ArgumentOutOfRangeException`)을 발견해 0-GC 격리 버퍼(`_corpseQueryBuffer`) 및 재진입 가드로 영구 수정

---

## 1. Master Blueprint KPI Gates

| ID | Gate | Status | Measured | Target |
| :--- | :--- | :---: | :--- | :--- |
| KPI-1A | Hero DPS Balance (180s) | PASS | ±4.7% (W=273, R=274, Z=255) | <= ±15% |
| KPI-1B | Hero DPS Balance (330s) | PASS | ±15.0% (W=391, R=477, Z=377) | <= ±15% |
| KPI-2 | Core Skill Diversity (4 Skills) | PASS | 12.5%..36.4% (Warrior[19.4%..30.7%]; Ranger[12.5%..36.4%]; Wizard[14.4%..34.5%]) | 10%..45% |
| KPI-3A | Act1 Boss1 TTK (Goblin King) | PASS | 24.1s (Kills=6/6) | 20~35s (100% kill) |
| KPI-3B | Act1 Boss2 TTK (Dragon Fiend) | PASS | 32.9s (Kills=6/6) | 30~45s (100% kill) |
| KPI-3C | Act1 Boss3 TTK (Arch-Lich) | PASS | 62.2s (Kills=6/6) | 50~80s (100% kill) |
| KPI-4A | Ascension T0 NoMeta Survival | PASS | 100% (12/12) | 75~100% |
| KPI-4B | Ascension T3 NoMeta Survival | PASS | 50% (6/12) | 35~75% |
| KPI-4C | Ascension T6 NoMeta Wall | PASS | 17% (2/12) | 0~20% |
| KPI-4D | Ascension T10 NoMeta Impossible | PASS | 0% (0/12) | 0~5% |
| KPI-4E | Ascension T10 Endgame 3-Hero Clearable | PASS | 100% (4/4) | >= 50% |
| KPI-5 | 3-Hero Party Triad Synergy | PASS | Tags=112, Reactions=384, Trinity=44 | Tags>0 & Reactions>0 & Trinity>0 |

## 2. 3-Hero Balance & Skill Diversity (Act 1 180s)

| Hero | Seeds | Surv% | Avg Lv | Avg Kills | Avg DPS | Core Skill Shares (Normalized 4-Skill %) |
| :--- | :---: | :---: | :---: | :---: | :---: | :--- |
| Warrior | 3 | 100% | 9.0 | 269 | 273.2 | slash:19.4%, ground_stomp:28.0%, whirlwind:21.8%, orbital:30.7% |
| Ranger | 3 | 100% | 9.0 | 266 | 274.1 | bow:36.4%, glaive:23.4%, arrow_rain:27.7%, orbital:12.5% |
| Wizard | 3 | 100% | 9.7 | 289 | 254.8 | fireball:29.6%, blizzard:21.4%, frost_nova:14.4%, chain_lightning:34.5% |

## 3. 3-Hero Late Scaling (Act 1 330s)

| Hero | Seeds | Surv% | Avg Lv | Avg Kills | Avg DPS | Core Skill Shares (Normalized 4-Skill %) |
| :--- | :---: | :---: | :---: | :---: | :---: | :--- |
| Warrior | 2 | 0% | 10.0 | 313 | 391.4 | slash:16.6%, ground_stomp:28.9%, whirlwind:22.4%, orbital:32.1% |
| Ranger | 2 | 0% | 11.0 | 346 | 477.5 | bow:27.4%, glaive:33.1%, arrow_rain:28.2%, orbital:11.3% |
| Wizard | 2 | 50% | 12.0 | 365 | 377.2 | fireball:26.2%, blizzard:23.7%, frost_nova:18.4%, chain_lightning:31.7% |

## 4. Boss TTK Benchmark (8 Bosses × 3 Heroes)

| Boss | Runs | Kills | Avg TTK (s) | Max Phase | Avg Breaks |
| :--- | :---: | :---: | :---: | :---: | :---: |
| Act1 Boss1 Goblin King | 6 | 6/6 | 24.1s | PhaseC | 0.3 |
| Act1 Boss2 Dragon Fiend | 6 | 6/6 | 32.9s | PhaseC | 0.3 |
| Act1 Boss3 Arch-Lich | 6 | 6/6 | 62.2s | PhaseC | 0.0 |
| Act2 Mid Dread Juggernaut | 6 | 2/6 | 91.6s | PhaseC | 2.0 |
| Act2 Final Balthazar | 6 | 4/6 | 57.1s | PhaseC | 1.0 |
| Act3 Mid Magma Colossus | 6 | 6/6 | 38.2s | PhaseC | 0.5 |
| Act3 Final Ignis | 6 | 2/6 | 104.3s | PhaseC | 6.7 |
| Act4 Final Oblivion Emperor | 6 | 6/6 | 58.5s | PhaseC | 1.2 |

## 5. Campaign Acts (Act 1~4) & 3-Hero Party Triad

| Scenario | Party | Meta | Surv(s) | Clear | DPS | Kills | Tags | Reactions | Trinity | Core HP% |
| :--- | :---: | :---: | :---: | :---: | :---: | :---: | :---: | :---: | :---: | :---: |
| Act1 Survival Solo | Solo | NoMeta | 180.0 | YES | 250.6 | 266 | 0 | 0 | 0 | 100% |
| Act1 Survival Solo | Solo | NoMeta | 180.0 | YES | 276.9 | 270 | 0 | 0 | 0 | 100% |
| Act2 Bastion Solo | Solo | MidMeta | 60.7 | NO | 366.3 | 40 | 0 | 0 | 0 | 0% |
| Act2 Bastion Solo | Solo | MidMeta | 60.2 | NO | 350.2 | 40 | 0 | 0 | 0 | 0% |
| Act3 Volcano Solo | Solo | MidMeta | 180.0 | YES | 3015.0 | 237 | 0 | 0 | 0 | 100% |
| Act3 Volcano Solo | Solo | MidMeta | 180.0 | YES | 2998.7 | 248 | 0 | 0 | 0 | 100% |
| Act4 Void Solo | Solo | EndgameMeta | 180.0 | YES | 5643.7 | 268 | 0 | 137 | 0 | 100% |
| Act4 Void Solo | Solo | EndgameMeta | 180.0 | YES | 5880.9 | 267 | 0 | 161 | 0 | 100% |
| Act1 3-Hero Party Triad | 3-Hero | MidMeta | 180.0 | YES | 347.6 | 284 | 28 | 55 | 7 | 100% |
| Act1 3-Hero Party Triad | 3-Hero | MidMeta | 180.0 | YES | 311.3 | 279 | 28 | 48 | 7 | 100% |
| Act4 3-Hero Party Triad | 3-Hero | EndgameMeta | 180.0 | YES | 6343.4 | 266 | 28 | 168 | 14 | 100% |
| Act4 3-Hero Party Triad | 3-Hero | EndgameMeta | 180.0 | YES | 7590.6 | 267 | 28 | 113 | 16 | 100% |

## 6. Ascension Ladder (T0 / T3 / T6 / T10)

| Group | Samples | Survival % | Avg Surv(s) | Avg DPS | Avg Kills |
| :--- | :---: | :---: | :---: | :---: | :---: |
| T0 NoMeta Solo | 12 | 100% | 180.0s | 269.7 | 274 |
| T3 NoMeta Solo | 12 | 50% | 158.1s | 386.6 | 254 |
| T6 NoMeta Solo | 12 | 17% | 112.1s | 480.2 | 218 |
| T10 NoMeta Solo | 12 | 0% | 61.7s | 272.8 | 66 |
| T10 Endgame 3-Hero Party | 4 | 100% | 180.0s | 1929.4 | 331 |
