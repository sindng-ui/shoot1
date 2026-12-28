# Phase 18 구현 계획서: Act 3·4 풀 확장 · 바이옴 오브젝트/날씨 · 전략 이벤트 3종 · 횡스크롤 포탈 · 무한 변이 · 🏕️ 중간 야영지

> **작성일**: 2026-12-28  
> **상태**: 형님 승인 대기 (Proceed 전 코딩 착수 금지)  
> **상위 설계도**: [`DESIGN_GAME_CONTENT_MASTER.md`](file:///k:/unityprojects/shoot1/shoot1/docs/DESIGN_GAME_CONTENT_MASTER.md) (§7 캠페인/횡스크롤/무한 확장 · §8 바이옴 오브젝트/날씨 & 전략 선택 이벤트 3종 · §10~11 킬러 기능 #3 🏕️ 중간 야영지)  
> **현재 베이스라인**: **564/564 ALL PASS** (Domain 432 + View 132 · CI 가드레일 8/8 PASS · View 싱글톤 `8 <= 8`)

---

## 1. 목표 & 핵심 가치

Phase 17까지 전투·영웅·몬스터·보스의 핵심 재미가 완성되었다면, **Phase 18은 캠페인 전 구간의 볼륨 밀도와 "인런 전략 의사결정(골드 소비·리스크 감수·야영 정비·무한 변이 선택)"을 완성하는 단계**입니다.

1. **Act 3(4.5분) · Act 4(5.0분) 3페이즈 풀 확장**: 단기전(90~100초)이던 후반부 2개 막을 Act 1 본편급 3페이즈 호흡(중간보스 → 기믹 고조 → 최종 보스)으로 확장합니다.
2. **바이옴 특화 필드 오브젝트 4종 & 날씨 2종 + 보스전 오브 선별**: 각 Act마다 전장 정체성을 살리는 전용 전술 오브젝트와 이상기후를 배치하고, 보스전 중에는 역전형 룰브레이커 오브만 선별 출현시킵니다.
3. **전략적 선택 이벤트 3종 (Risk-Reward Decision)**: **🛒 방랑 마법 상인(인런 골드 싱크)** · **🗿 시련의 비석(15초 영역 사수)** · **🩸 피의 계약 제단(최대체력 희생↔영구 화력)**을 신설합니다.
4. **횡스크롤 차원 회랑 공식 브릿지 & 허브 포탈 개방**: 3회차 클리어 뒤에 숨겨져 있던 횡스크롤 모드를 2회차부터 개방하고 허브 포탈에서 언제든 단독 출격할 수 있게 합니다.
5. **무한 모드 5웨이브 변이 드래프트 (3택 1)**: 매 5웨이브마다 "적 강화 ↔ 강력한 영웅/보상 이득" 3지선다 변이를 제공해 무한 모드의 빌드 다양성과 중독성을 끌어올립니다.
6. **🏕️ 킬러 기능 #3 — 연속 출격 간 중간 야영지 (`Campfire Intermission`)**: Act 1→2→3→4 연속 출격 전환 시 15초 야영 정비(무료 전원 회복/부활 + 야영 골드 상점 + 다음 Act 보스 정찰 브리핑)를 제공합니다.

---

## 2. SOLID 아키텍처 원칙 & 불변 가드레일 보호 전략

| 아키텍처 가드레일 | 리스크 요인 | Phase 18 SOLID 해결 전략 |
| :--- | :--- | :--- |
| **`BattleEventManagerView.cs` 500줄 한계** | 현재 493줄로 추가 코드를 덧붙이면 CI 가드레일 #1(`<= 500줄`) 초과 위험 | 전략 이벤트 3종은 `BattleEventManagerView`에 섞지 않고 **독립 SRP 모듈(`StrategicEventDirector` + `StrategicEventWorldView` + `StrategicEventUiView`)**로 완전 분리 |
| **9모드 상태 머신(`ArchitectureContractTests`)** | `GameSessionEntity_Full9ModeCycle` 및 `ModeSlotCount == 10` 고정 | 중간 야영지(`CampfireIntermissionUiView`)는 10번째 `GamePlayMode`가 아닌 **`UiLayer.Popup` 인터미션 오버레이**로 구현. 단위 테스트에서 `_ctx.CampfireView == null`이면 기존 `ContinueToNextAct`가 즉시 전환되어 100% 하위 호환 |
| **Act 3·4 결정론 테스트(`Stage4DataDrivenMonsterAndWaveTests`)** | Act 3(60초 `> 40`마리), Act 4(70초 `> 50`마리), 무한(100초 `> 80`마리) 스폰 수량 단언 | Act 3(270s)·Act 4(300s) 3페이즈 확장 시에도 Wave 1 스폰 간격(`0.88s` / `0.86s`) 유지로 결정론·수량 단언 100% 통과 |
| **인런 골드 소비 vs 정산 워터마크 무결성** | `GameSessionEntity`에서 골드 차감 시 `ConsumeUnsettledGold()` 정산 오차 가능성 | `GameSessionEntity.TrySpendGold(int amount)` 추가 시 `GoldEarned` 차감과 동시에 `_settledGold = Math.Min(_settledGold, GoldEarned)` 안전 클램핑 보장 |
| **View 싱글톤 `<= 8` · Zero-Blur · 0-GC** | 신규 모달/월드 뷰 4종 추가 시 싱글톤/Blur/GC 유입 위험 | 신규 View 4종(`StrategicEventWorldView`, `StrategicEventUiView`, `EndlessMutatorDraftUiView`, `CampfireIntermissionUiView`) 전원 **비-싱글톤 DI**, **Zero-Blur 9-Slice**, 고정 배열/풀 **0-GC** |

---

## 3. 단계별 세부 구현 계획 (Step 18-A ~ 18-F)

### Step 18-A — Act 3(4.5분) · Act 4(5.0분) 3페이즈 캠페인 풀 확장

1. **수정 [`Act3VolcanoSimulation.cs`](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.Domain/Combat/Act3VolcanoSimulation.cs)**:
   - 3페이즈 확장 타임라인: `Phase 1 (0~90s)` → `Phase 2 (90~180s, MidBossSpawnTime = 115.0f 마그마 콜로서스)` → `Phase 3 (180~270s, BossSpawnTime = 240.0f 이그니스)`.
   - `Act3VolcanoStepResult`에 `bool PhaseAdvanced` 추가(하위 호환 기본값 `false`).
   - `ResolveMagmaPoolTick`: 플레이어가 `HasMagmaImmunity` 활성(냉각 수정 버프) 중이면 플레이어 화상 피해 무효화 + 몬스터 화상은 정상 적용!
2. **수정 [`Act4VoidSimulation.cs`](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.Domain/Combat/Act4VoidSimulation.cs)**:
   - 3페이즈 확장 타임라인: `Phase 1 (0~100s)` → `Phase 2 (100~200s, MidBossSpawnTime = 130.0f 공허 집행관)` → `Phase 3 (200~300s, BossSpawnTime = 265.0f 오블리비온)`.
   - `Act4VoidStepResult`에 `bool PhaseAdvanced` 추가(하위 호환 기본값 `false`).
   - `WeakenActiveRifts(float hpRatio)` 헬퍼 추가(Act 4 차원 안정기 오브젝트 연동).
3. **수정 [`WaveScheduleModels.cs`](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.Domain/Waves/WaveScheduleModels.cs), [`Act3VolcanoModeController.cs`](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.View/Modes/Act3VolcanoModeController.cs), [`Act4VoidCitadelModeController.cs`](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.View/Modes/Act4VoidCitadelModeController.cs)**:
   - `CampaignWaveSchedules.Act3Volcano` (`0/90/180s`, 간격 `0.88/0.68/0.54s`) 및 `Act4Void` (`0/100/200s`, 간격 `0.86/0.66/0.52s`) 정렬.
   - Phase 2/3 진입 시 시네마틱 전환 배너 발행.

---

### Step 18-B — 바이옴 특화 필드 오브젝트 4종 & 날씨 2종 + 보스전 오브 선별

1. **바이옴 특화 필드 오브젝트 4종 확장**:
   - 수정 [`FieldObjectEvents.cs`](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.Domain/Events/FieldObjectEvents.cs):
     - `AncientLightningRod = 4` (Act 1): `0.8s` 채널링 → `7.5m` 광역 번개 방전(감전 + 원소반응 트리거).
     - `CoreRepairKit = 5` (Act 2): `1.0s` 채널링 → 아케인 코어 최대체력 `+18%` 즉시 수리(코어 미존재 시 파티 `+25%` 회복).
     - `CoolingCrystal = 6` (Act 3): `0.8s` 채널링 → `6.5m` 8초 냉기 오라(주변 몬스터 빙결/오한 + 플레이어 **용암 장판 피해 면역 `HasMagmaImmunity`**).
     - `DimensionalStabilizer = 7` (Act 4): `0.8s` 채널링 → 활성 공허 균열 체력 `-50%` 약화 + 파티 태그-인 쿨다운 `-4.0s` 단축 + 피버 `+15%`.
   - 수정 [`FieldObjectEntity.cs`](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.Domain/World/FieldObjectEntity.cs), [`FieldObjectManager.cs`](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.Domain/World/FieldObjectManager.cs) (Act별 25% 확률 특화 스폰, 선택적 `ArcaneCoreEntity` 인자 지원), [`FieldObjectSpriteHelper.cs`](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.View/World/FieldObjectSpriteHelper.cs) (4종 GPU-Only 프로시저럴 픽셀아트 스프라이트 & 고유 악센트 색), [`FieldObjectManagerView.cs`](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.View/World/FieldObjectManagerView.cs).
2. **바이옴 전용 날씨 2종 & 보스전 룰브레이커 선별**:
   - 수정 [`BattleEventModels.cs`](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.Domain/LevelDesign/BattleEventModels.cs): `AshStorm = 3` (Act 3 화산재 폭풍: 적 주기 화상 부여 + 보상 `1.35x`), `VoidEclipse = 4` (Act 4 공허 일식: 적 탄속 `-25%` + 피버/태그 가속 + 보상 `1.40x`).
   - 수정 [`BattleEventDirector.cs`](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.Domain/LevelDesign/BattleEventDirector.cs) & [`BattleEventDirector.WeatherAndEffects.cs`](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.Domain/LevelDesign/BattleEventDirector.WeatherAndEffects.cs):
     - `TriggerRandomWildEvent(Vector2D playerPos, bool isBossActive = false)`: 보스전 중 `CursedShrine`·`TreasureGoblinRush` 억제, 역전형 오브(`MirrorReflector`/`OverdriveFrenzy`/`ChronoStasis`) 선별 출현.
     - `UpdateWeather`에 `GameAct activeAct = GameAct.Act1` 지원해 Act 3에서는 `AshStorm`, Act 4에서는 `VoidEclipse`가 날씨 순환에 자연스럽게 합류.

---

### Step 18-C — 전략적 선택 이벤트 3종 (`StrategicEventDirector` + 전용 World/UI View)

1. **신규 [`Assets/src/HappyShoot.Domain/Events/StrategicEventEvents.cs`](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.Domain/Events/StrategicEventEvents.cs)** (~85줄):
   - `StrategicEventKind { WanderingMerchant = 0, TrialMonolith = 1, BloodPactAltar = 2 }`
   - `MerchantOfferKind { RandomRelic = 0, SkillLevelBoost = 1, PartyFullHealAndRevive = 2, EvolutionPassiveSupply = 3 }`
   - `StrategicEventSpawnedEvent`, `StrategicEventCompletedEvent`, `MerchantModalRequestedEvent`, `BloodPactModalRequestedEvent` (`readonly struct : IDomainEvent`, 0-GC).
2. **신규 [`Assets/src/HappyShoot.Domain/LevelDesign/StrategicEventDirector.cs`](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.Domain/LevelDesign/StrategicEventDirector.cs)** (~280줄, OCP `IStrategicEventPolicy`, 0-GC):
   - **🛒 방랑 마법 상인**: Phase 2 돌입 시(`90~100s`) 1회 확정 스폰, `25s` 체류, 3종 골드 상품 제공(`300G` 랜덤 성물 / `200G` 보유 스킬 `+2Lv` / `120G` 파티 풀회복+부활 또는 `220G` 진화 패시브 보급).
   - **🗿 시련의 비석**: 반경 `6.0m` 내 `15초` 사수(범위 이탈 시 천천히 감쇠, 즉실패 X). 완료 시 전설 보상 카드 + 3색 보석 3개 + **보너스 B `8.0m` 정화 충격파 & 반경 진공 흡인**!
   - **🩸 피의 계약 제단**: 런당 1회 수락 가능 — 최대 체력 `-20%` 영구 희생 ↔ 공격력 `+28%` · 치명타 확률 `+12%` 영구 획득.
3. **도메인 지원 메서드**:
   - 수정 [`GameSessionEntity.cs`](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.Domain/Session/GameSessionEntity.cs): `TrySpendGold(int amount)` 추가.
   - 수정 [`PlayerEntity.CombatModifiers.cs`](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.Domain/Entities/PlayerEntity.CombatModifiers.cs): `ApplyBloodPact(float maxHpLossRatio, float apBonus, float critBonus)`, `HasMagmaImmunity` / `SetMagmaImmunity(float duration)`, `SetCampfireWarmthBuff(float duration)`.
4. **신규 전용 View (비-싱글톤, Zero-Blur 9-Slice)**:
   - [`Assets/src/HappyShoot.View/LevelDesign/StrategicEventWorldView.cs`](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.View/LevelDesign/StrategicEventWorldView.cs) (~210줄): 3종 비콘·사수 진행 링 렌더링 및 근접 상호작용 트리거.
   - [`Assets/src/HappyShoot.View/LevelDesign/StrategicEventUiView.cs`](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.View/LevelDesign/StrategicEventUiView.cs) (~240줄): 상인 3상품 구매 / 피의 계약 수락·거절 모달(`TimeScaleManager.PushPause("strategic_event")`, `ReturnToHub` 정리).

---

### Step 18-D — 횡스크롤 차원 회랑 공식 브릿지 & 허브 포탈 개방

- 수정 [`MainMenuLaunchTarget.cs`](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.View/UI/MainMenuLaunchTarget.cs): `SideScroll = 6` 추가.
- 수정 [`ExpeditionLaunchRequest.cs`](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.Domain/Session/ExpeditionLaunchRequest.cs): `CreateForSideScroll(...)` 팩토리 추가.
- 수정 [`HubExpeditionPreferences.cs`](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.View/Hub/HubExpeditionPreferences.cs): Act 1 1회 이상 클리어(`ClearCount >= 1` 또는 `Act2` 해금) 시 `SideScroll` 해금, 표시명 `"차원 회랑"`, 악센트 컬러 시안-퍼플.
- 수정 [`HubPortalGateUiView.cs`](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.View/Hub/HubPortalGateUiView.cs): 5→6개 목적지 버튼(`bw = 114f, gap = 8f`, 790px 프레임 내 깔끔 정렬, Zero-Blur).
- 수정 [`BossSpawnCoordinator.cs`](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.View/Monsters/BossSpawnCoordinator.cs): Act 1 보스 3 격파 시 차원문 개방 조건을 `ClearCount >= 2`(3회차) → `ClearCount >= 1`(2회차)로 완화해 공식 브릿지 접근성 확대.

---

### Step 18-E — 무한 모드 5웨이브 변이 드래프트 (3택 1 Risk-Reward)

1. **신규 [`Assets/src/HappyShoot.Domain/Combat/EndlessMutatorSystem.cs`](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.Domain/Combat/EndlessMutatorSystem.cs)** (~220줄, OCP, 0-GC):
   - 8종 변이 카탈로그(`GlassCannon`, `SwarmProtocol`, `VolatileCorpses`, `ArcaneSurge`, `TitanBounty`, `HyperTempo`, `ElementalChaos`, `RelicOverload`).
   - 5웨이브마다(`Wave 5, 10, 15, ...`) 결정론 3택 1 드래프트(`RollDraftChoices(IRandomSource, Span/Array)`), 선택 시 `EndlessMutatorModifiers` 누적(적 HP/피해/스폰/탄속 배율 ↔ 영웅 공격력/치명타/쿨감/이속/보상/보스 보석 보너스).
2. **수정 [`EndlessModeSimulation.cs`](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.Domain/Combat/EndlessModeSimulation.cs)** & **[`EndlessModeController.cs`](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.View/Modes/EndlessModeController.cs)**:
   - `EndlessStepResult`에 `bool ShouldOfferMutatorDraft` 추가(하위 호환 생성자 유지).
   - 변이 드래프트 발동 시 `EndlessMutatorDraftUiView` 표시 및 선택 결과를 스케일링·영웅 스탯·보스 보석 드랍에 실시간 반영.
3. **신규 [`Assets/src/HappyShoot.View/UI/EndlessMutatorDraftUiView.cs`](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.View/UI/EndlessMutatorDraftUiView.cs)** (~210줄): 비-싱글톤 Zero-Blur 9-Slice 3카드 드래프트 모달(`TimeScaleManager.PushPause("endless_mutator")`).

---

### Step 18-F — 🏕️ 킬러 기능 #3: 연속 출격 간 중간 야영지 (`CampfireIntermissionDirector` + `CampfireIntermissionUiView`)

1. **신규 [`Assets/src/HappyShoot.Domain/Session/CampfireIntermissionDirector.cs`](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.Domain/Session/CampfireIntermissionDirector.cs)** (~210줄, Pure Domain, 0-GC):
   - `BeginIntermission(GameAct nextAct, GameSessionEntity session, ExpeditionParty party)`:
     - **무료 모닥불 휴식**: 파티 전원 HP 100% 회복 + 다운 동료 부활 + **보너스 A 20초 「모닥불의 온기」 출발 버프**(`+15% 이속 · +25% 피버 충전`).
     - **야영 보급 상점 (3종, 인런 골드 소비)**: 랜덤 고대 성물(`280G`) / 보유 스킬 강화 `+2Lv`(`180G`) / 보너스 보석 팩 `+2개`(`150G`).
     - **다음 Act 정찰 브리핑**: `CampfireActBriefing` (`ActNameKo`, `MidBossNameKo`, `FinalBossNameKo`, `TacticalTipKo` — Act 2/3/4 정찰 정보).
     - `15.0f` 카운트다운 또는 `ConfirmDepartNow()` 즉시 출발 지원.
2. **신규 [`Assets/src/HappyShoot.View/UI/CampfireIntermissionUiView.cs`](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.View/UI/CampfireIntermissionUiView.cs)** (~250줄):
   - 비-싱글톤 Zero-Blur 9-Slice 따뜻한 앰버 테마 모달(`UiLayer.Popup`, `TimeScaleManager.PushPause("campfire")`).
   - 15초 카운트다운 표시 + 야영 상점 3버튼 + 다음 Act 보스 정찰 카드 + **"즉시 출격"** 버튼.
3. **배선 (`GameRuntimeContext.cs`, `GameFlowDirector.cs`, `GameBootstrapUiFactory.cs`)**:
   - `GameFlowDirector.ContinueToNextAct(GameAct nextAct)`: `_ctx.CampfireView != null`이면 중간 야영지를 열고 완료 콜백에서 `ProceedToNextActImmediate(nextAct)` 실행! (`_ctx.CampfireView == null`인 기존 자동화 테스트에서는 즉시 전환되어 100% 하위 호환!)
   - `ReturnToHub()`에서 `CampfireView`, `StrategicEventUiView`, `EndlessMutatorDraftView` 모두 깔끔히 `ResetAndHide()`.

---

## 4. 형님께 드리는 2가지 추가 보너스 제안 (구현 전 확정 요청)

1. **보너스 A — 「모닥불의 온기」 20초 출발 버프 + 리더 각오 대사**: 야영지 정비를 마치고 다음 Act로 출발할 때 리더가 다음 Act 전용 각오를 외치며 첫 20초 동안 **이속 `+15%` · 피버 충전 `+25%`** 출발 버프를 받아 연속 출격 초반 템포가 확 살아납니다.
2. **보너스 B — 시련의 비석 완료 8m 정화 충격파 + 즉시 진공 흡인**: 15초 영역 사수에 성공하는 순간 주변 `8.0m` 적을 밀쳐내는 정화 폭발과 함께 바닥의 EXP/보석을 한 번에 회수해 카타르시스를 극대화합니다.

---

## 5. 검증 계획 & 완료 기준 (Acceptance Criteria)

### 신규 테스트 스위트
1. **Domain 테스트** — `Assets/tests/HappyShoot.Domain.Tests/Phase18CampaignEventsAndCampfireTests.cs` (7~8개):
   - Act 3(270s) · Act 4(300s) 3페이즈 전환(`PhaseAdvanced`) · 중간보스(115s/130s) · 최종보스(240s/265s) 타임라인 검증.
   - 바이옴 특화 필드 오브젝트 4종(`AncientLightningRod`, `CoreRepairKit`, `CoolingCrystal` 용암 면역, `DimensionalStabilizer` 균열 약화) & 날씨 2종(`AshStorm`, `VoidEclipse`) + 보스전 오브 필터링 검증.
   - `StrategicEventDirector` 3종(방랑 상인 골드 소비 & 워터마크 안전성, 시련의 비석 15초 사수 + 보너스 B 충격파/진공, 피의 계약 `-20% MaxHP ↔ +28% AP / +12% Crit`) 검증.
   - `EndlessMutatorSystem` 5웨이브 드래프트 3택 1 & 8종 변이 누적 보정 검증.
   - `CampfireIntermissionDirector` 무료 회복/온기 버프, 야영 상점 3종 구매, 15초 자동 출발 & 정찰 브리핑 검증.
   - 정상 상태(`StrategicEventDirector.Update` + `CampfireIntermissionDirector.Tick` + `EndlessMutatorSystem` 조회) **0-GC (0 bytes)** 검증.
2. **View 테스트** — `Assets/tests/HappyShoot.View.Tests/Phase18EventsMutatorAndCampfireViewTests.cs` (4~5개):
   - `FieldObjectSpriteHelper` 8종 전체 GPU-Only(`isReadable==false`) 로드 검증.
   - `HubPortalGateUiView` 6버튼(`SideScroll` 포함) 해금·선택·Zero-Blur 검증.
   - `StrategicEventUiView` & `EndlessMutatorDraftUiView` Zero-Blur · 구매/선택 인터랙션 검증.
   - `CampfireIntermissionUiView` + `GameFlowDirector.ContinueToNextAct` 야영지 인터미션 경유 → 다음 Act 전환 & `ReturnToHub` 0-리로드 정리 검증.

### 전체 CI & 밸런스 게이트
- `pwsh scripts/ci_run_domain_tests.ps1` → **8/8 정적 CI 가드레일 PASS + 439+ 도메인 ALL PASS**
- `pwsh scripts/ci_run_view_tests.ps1` → **575+ Unity 6 Batchmode EditMode ALL PASS (View 싱글톤 `<= 8`)**
- `pwsh scripts/run_balance_sim.ps1 -DurationSeconds 180 -Seeds 3` → 3직업 생존율/DPS 회귀 0
- 완료 후 결과서 `docs/TEST_RESULTS_PHASE18_CAMPAIGN_EVENTS_AND_CAMPFIRE.txt` 저장 및 `APP_MAP` 서브맵 동기화.
