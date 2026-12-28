# 구현 계획서: 각성 FEVER 페이싱, 상용 게임식 스킬 가속(Ability Haste), Act 1 보스 3 차원문 림보 수정

> 작성일: `2026-12-29` | 적용 범위: `HappyShoot.Domain`, `HappyShoot.View`, `Assets/Resources/Config/skill_configs.json`, NUnit 테스트  
> 승인 사항: 핵심 수정 3종 + 보너스 ①(각성 충격파), ②(차원문 개방 시 전리품 자동 회수), ③(일시정지 창 스킬 가속/실효 쿨감 요약) 전체 포함

---

## 1. 근본 원인 분석

1. **각성 FEVER 상시 발동 현상**
   - 기존 `FeverGaugeSystem`은 일반 몬스터 1킬당 `2.2%`(단 46킬)로 충전되고, 피버 종료 후 쿨다운이 0초이며 발동 횟수별 요구량 점증도 없었음.
   - `ElementalConduit` 성물이 내부 쿨다운(ICD) 없이 원소 반응마다 `+4%`를 충전하고 `FeverCatalyst`가 `1.4x` 가속을 부여해 후반 웨이브에서 3~6초 만에 재발동.
2. **공속/쿨다운 핵 수준 폭주 현상**
   - `CharacterStats.CooldownReduction`(최대 75%) + 임시 버프(`PlayerEntity.EffectiveCooldownReduction`, 최대 85%) + `CompositeSkill` 바닥값 `0.15f`가 선형 합연산(`1 - CDR`)으로 쌓여 시전 속도가 쌍곡선($\frac{1}{1-\text{CDR}}$)으로 최대 **6.67배속**(템포 룬 포함 ~8배속)까지 폭주.
3. **Act 1 8~15분 구간 무보스·미종료 림보 현상**
   - 2회차(`ClearCount >= 1`)에서 보스 3(아크리치 말라카르) 처치 후 `Act1WavePhase.StageClear`로 전환되며 `DimensionPortal`이 열리지만:
     1) `Act1SurvivalModeController.Tick()`이 `StageClear`/포탈 활성 중에도 스폰을 멈추지 않아 무한 `Wraith` + 3페이즈 스쿼드 재스폰,
     2) `SpawnDimensionPortal()`에 안내 배너 부재,
     3) `OffscreenIndicatorOverlayView`가 차원문 위치를 추적하지 않아 화면 밖 이탈 시 영구 유실,
     4) `DimensionPortalView`가 `Default` 소팅 레이어(`order 8~15`)에 그려져 블리자드/프로스트 노바 VFX 아래 매몰,
     5) `BossSpawnCoordinator`에 보스 1·2 사망 안전망은 있으나 보스 3 안전망 누락.

---

## 2. 구현 명세

### ① 상용 게임식 스킬 가속(Ability Haste) 점감 공식 SSOT
- 신규 [`CooldownHastePolicy.cs`](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.Domain/Combat/CooldownHastePolicy.cs) (`0-GC` 순수 C#):
  - $\text{EffectiveCDR}(H) = \min\left(0.62,\; \frac{H}{100 + H}\right)$ (기존 방어력 공식 `100/(100+Armor)`와 통일, +100 가속마다 시전 속도 정확히 +1.0배 선형 증가)
  - 영구 스탯 상한 `MaxPermanentRawHaste = 1.00f`(가속 100 → 실효 50%), 최종 쿨감 상한 `0.62f`(2.63배속), 룬 포함 최저 배율 `0.35f`(최대 2.86배속), 일반 액티브 스킬 절대 최소 쿨타임 `0.22초`(기본 0.20초 오비탈 유지).
- [`CharacterStats.cs`](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.Domain/Entities/CharacterStats.cs), [`PlayerEntity.cs`](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.Domain/Entities/PlayerEntity.cs), [`PlayerEntity.CombatModifiers.cs`](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.Domain/Entities/PlayerEntity.CombatModifiers.cs), [`CompositeSkill.cs`](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.Domain/Skills/CompositeSkill.cs), [`CompanionEntity.cs`](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.Domain/Entities/CompanionEntity.cs), [`BattleEventDirector.cs`](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.Domain/LevelDesign/BattleEventDirector.cs), [`SkillTuningRowConfigurator.cs`](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.View/UI/SkillTuningRowConfigurator.cs) 일괄 적용.
- `skill_configs.json`: 스킬 가속 점감 전환에 따라 마법사 중후반(Lv.2~5) `fireball`/`frost_nova`/`blizzard`/`chain_lightning` 데미지를 정수로 소폭 보정하여 밸런스 매트릭스 **12/12 KPI ALL PASS** 유지.

### ② 각성 FEVER 소중함 복원 + 보너스 ① 각성 충격파
- [`FeverGaugeSystem.cs`](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.Domain/LevelDesign/FeverGaugeSystem.cs):
  - 종료 후 `18.0초` 재충전 냉각(`PostFeverCooldownSeconds`) 추가 → 즉시 재충전 루프 원천 차단.
  - 킬당 충전량 조정(`일반 0.85 / 정예 6.5 / 보스 25.0`), 발동 횟수별 요구량 점증($100 \times (1 + \min(1.5, 0.25n))$, 최대 `250`), 비전투 감쇠 완화(`3.0/s`).
  - **보너스 ①**: 발동 순간 0-GC 사전 할당 버퍼로 반경 `5.5m` 내 적에게 `HitWeightTier.Heavy` 넉백(`12.0`)·포이즈(`35`)·소규모 피해를 가하는 각성 충격파 발동 (`ActiveMonsterGrid`를 `GameBootstrapLevelDesignFactory` 및 `HeadlessBalanceSimulator.RunnerV2`에서 주입).
- [`RelicManager.cs`](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.Domain/LevelDesign/RelicManager.cs): `ElementalConduit` `+2.5` + `1.0초 ICD`, `FeverCatalyst` `+25% / +2초`.
- [`Phase10HudOverlayView.cs`](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.View/LevelDesign/Phase10HudOverlayView.cs): 냉각 중 스틸블루 바 + `"피버 냉각 중 Xs"` 표시(5Hz 더티 체크, Zero-Blur).

### ③ Act 1 보스 3 이후 림보 수정 + 보너스 ② 자동 전리품 회수 + 보너스 ③ 일시정지 스탯 요약
- [`Act1SurvivalModeController.cs`](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.View/Modes/Act1SurvivalModeController.cs) & [`BossSpawnCoordinator.cs`](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.View/Monsters/BossSpawnCoordinator.cs) & [`BattleEventManagerView.cs`](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.View/LevelDesign/BattleEventManagerView.cs):
  - `StageClear` 또는 차원문 활성 시 일반 몹·스쿼드·어픽스 정예·야생 이벤트 스폰 즉시 차단(`IsSpawningSuppressed = true`).
  - 보스 3 사망/비활성 안전망(failsafe) 추가 및 `EnsureStageClearResolution()` 가드 도입.
  - `SpawnDimensionPortal()`에서 보라색 5초 배너·사운드 발행 + **보너스 ②** `GemManager.TriggerScreenVacuum(null)`로 필드 보석/경험치 0-GC 일괄 자석 회수.
- [`DimensionPortalView.cs`](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.View/SideScroll/DimensionPortalView.cs): `SortingLayerHelper` 적용(그림자 `GroundDecalId`, 글로우/코어/프레임 `VfxProjectilesId 20~24`, 상단 부유 TMP `"▼ 차원문 진입 (Act 2)"` `WorldUiId 50`).
- [`OffscreenIndicatorOverlayView.cs`](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.View/UI/OffscreenIndicatorOverlayView.cs): 0-GC `WorldPositionProvider` 델리게이트로 차원문을 최우선 순위(#0, 보라색 맥동 아이콘) 추적.
- [`PauseMenuUiView.cs`](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.View/UI/PauseMenuUiView.cs) (**보너스 ③**): 일시정지 팝업 오픈 시(매 프레임 0-부하, Zero-Blur) `스킬 가속 · 실효 쿨감(상한 62%) · 시전 배속` 요약 배지 표시 (`GameBootstrapUiFactory.cs` DI 연결).
