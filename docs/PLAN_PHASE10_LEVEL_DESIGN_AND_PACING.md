# 🎯 Phase 10: 레벨 디자인 · 페이싱 · 반전 이벤트 · 리플레이 동기 마스터 플랜

> **작성일**: 2026-12-24  
> **목표**: 초고속 만렙·자석 남발·단조로운 파밍을 근본적으로 해결하고, **긴장-이완 파동 웨이브 · 6대 룰 브레이커 돌발 이벤트 · 스파이크 성장(희귀도/성물/잭팟) · 장기 리플레이 루프(재앙 0~10단/현상금/메타 해금 상한)**를 완성합니다.

---

## 1. Phase 10A — 핵심 페이싱 · Vacuum 희소화 · 6대 룰 브레이커 · 피버
1. **3단 S-커브 경험치 & 리밸런싱** (`LevelSystem.cs`, `skill_configs.json`):
   - Lv.1~6 후킹 구간 유지, Lv.7~18 `1.08x~1.96x`, Lv.19+ `2.06x+` 점진 가속 + `ExpGrowthFactor: 0.95`, `MobHpScalingRatio: 0.14`.
   - 진화 게이트: `MinEvolutionPlayerLevel = 12` (보스/엘리트 보물상자 예외).
2. **Vacuum 희소화** (`GemManager.cs`, `FieldObjectManager.cs`):
   - `VacuumDropChanceDenominator: 200 → 900` + `75초 글로벌 쿨다운` + `동시 존재 최대 1개`.
   - `GoldMagnetObelisk` 스폰 비중 `15% → 6%` & `14m` 국소 흡인(`TriggerRadiusVacuum`).
3. **5.5분 파동 웨이브 & 수식어 엘리트 4종** (`WavePacingDirector.cs`, `WavePhaseController.cs`, `BossSpawnCoordinator.cs`, `EliteAffixType.cs`):
   - Act 1 보스 타임라인: Boss1 `90s` → Boss2 `+105s` → Boss3 `+120s`.
   - `Calm → SwarmRush → EliteHunt → WildEvent → BossShowdown` 파동 리듬 + `Molten / Splitter / Barrage / Gilded` 엘리트.
4. **6대 룰 브레이커 이벤트 + 3분 이상기후** (`BattleEventDirector.cs`, `EnemyProjectileSimulation.cs`):
   - `MirrorReflector` (10초 적 탄막 2.5배 유도 역반사), `OverdriveFrenzy` (8초 쿨감/이속/투사체 폭주), `ChronoStasis` (6초 적/탄막 90% 감속 + 누적 피해 50% 지연 폭파), `SingularityCore` (5초 12m 블랙홀 + 초신성), `TreasureGoblinRush` (20초 도주 고블린 추격), `CursedShrine` (엘리트 3체 계약 돌파 시 성물/+2Lv 보상), `BloodMoon` / `MeteorShower` 날씨 이벤트.
5. **킬 스트릭 피버 게이지** (`FeverGaugeSystem.cs`): 처치 게이지 100% 시 10초 [각성 피버] 발동.

## 2. Phase 10B — 파워 스파이크 & 빌드 변주
1. **레벨업 카드 4단계 희귀도 (`Common / Rare / Epic / Legendary`)** + 6회 천장 보장 (`SkillRewardManager.RarityAndRelics.cs`, `LevelUpCardViewBuilder.cs`).
2. **보스 황금 잭팟 상자** (`TreasureChestEntity.cs`, `TreasureChestPopupView.cs`): 1성/3성/5성 잭팟 롤 + 순차 슬롯 공개 연출.
3. **고대 성물(Relic) 12종 + 3슬롯** (`RelicModels.cs`, `RelicManager.cs`): 초기 4종 + 업적/재앙/반사/현상금으로 8종 순차 해금.

## 3. Phase 10C — 장기 반복 플레이 동기 & 허브 연동
1. **재앙(승천) 난이도 계약 `0~10단계`** (`AscensionContract.cs`, `HubAscensionSectionBuilder.cs`, `HubPortalGateUiView.cs`).
2. **출격 현상금 미션 3종** (`RunBountyModels.cs`, `RunBountyManager.cs`, `Phase10HudOverlayView.cs`).
3. **메타 상점 단계별 상한 해방** (`MetaShopManager.EffectiveMaxLevelResolver`, `UnifiedSaveData` Schema v4).

## 4. 검증 계획
- `Phase10LevelDesignAndPacingTests.cs`: 6분 가상 전투 페이싱 시뮬레이터 포함 Domain 단위 테스트 12종+.
- `Phase10LevelDesignViewTests.cs`: Zero-Blur, HUD 마운트, 희귀도 카드, 반사 투사체 틴트 View 테스트 4종.
- `scripts/ci_run_domain_tests.ps1`: 전 `.cs <= 500줄`, View 전투 누수 `0`, UI Blur `0`, 전체 Domain 테스트 100% PASS.
