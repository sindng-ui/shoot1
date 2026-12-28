# 🧬 Phase 13 · Stage 4 구현 계획서: 데이터 주도형 몬스터 & 웨이브 시스템 + 보너스 A/B

> **상위 마스터 계획**: [`docs/PLAN_PHASE13_ARCHITECTURE_REFACTORING_MASTER.md`](PLAN_PHASE13_ARCHITECTURE_REFACTORING_MASTER.md)  
> **작성 일자**: 2026-12-27  
> **상태**: ✅ **완료 (CI 6대 정적 가드레일 PASS · Fast-Track Domain CI 401/401 PASS · Unity 6 Batchmode EditMode 512/512 100% ALL PASS · View 싱글톤 11개 `<= 12` 유지 · `MonsterType` 분기 134+개소 제거)**

---

## 🎯 목표

신규 몬스터·보스·Act 웨이브 추가 시 C# `switch`/`if` 분기 10여 곳을 수정해야 하는 OCP 병목을 해소하여, **데이터 테이블 항목 1줄 추가 + 보스 패턴 플러그인 등록**만으로 확장 가능한 Pure C# Domain + View 아키텍처를 구축했습니다.  
형님 승인에 따라 **보너스 A(샌드박스 UI 3페이지 Act 1~4 전 29종 몬스터 실시간 튜닝)**와 **보너스 B(무한 모드 5대 보스 러시에 통합 `BossPatternDispatcher` 연동)**를 함께 반영했습니다.

---

## 📋 완료 구현 항목

1. **Step 1 — 결정론적 난수(`IRandomSource`) & 통합 데이터 주도형 웨이브 시스템 Pure C# Domain 이관**:
   - `Domain/Common/IRandomSource.cs` (NEW): 0-GC `IRandomSource`, `SystemRandomSource`, `SeededRandomSource`(`Reset()` 재현 지원).
   - `Domain/Waves/WaveScheduleModels.cs` (NEW): `WeightedMonsterEntry`, `WeightedMonsterPool`(사전 합산 0-GC `Roll`), `WavePhaseDefinition`, `ActWaveSchedule`, `CampaignWaveSchedules`(Act 1~4 + Endless 전 웨이브 확률·스폰 주기·Act 2 공성 스쿼드 데이터 테이블).
   - `Domain/Waves/Act1WaveDirector.cs` (NEW): 구 View `WavePhaseController.cs`를 Pure C# Domain으로 완전 이관 (`Act1WavePhase` 11단계, `IRandomSource` 주입, `UnityEngine.Random` 제거, 기본 스폰 주기/상한 테이블 내장).
   - `Act3VolcanoSimulation.cs`, `Act4VoidSimulation.cs`, `EndlessModeSimulation.cs`, `BastionTimelineSimulation.cs`: `IRandomSource` 생성자 추가(기존 `int? seed = null` 100% 하위 호환) + `CampaignWaveSchedules` 기반 롤링 + `ResetBossPatternState()` + `GetSiegeSquad(wave)` 추가.
   - `Act1SurvivalModeController.cs`, `BossSpawnCoordinator.cs`, `MonsterScalingCalculator.cs`, `BastionDefenseController.cs` 이관 완료 후 구 View `WavePhaseController.cs`(+ `.meta`) 삭제.
2. **Step 2 — 통합 `MonsterArchetypeCatalog` (Domain) + 전 29종 JSON `Overrides` 튜닝 + `MonsterType` 분기 대폭 축소**:
   - `Domain/Entities/MonsterArchetypeModels.cs` (NEW): `MonsterMovementArchetype`, `MonsterRangedProjectileKind`, `RangedTuningBinding`, `RangedAttackProfile`, `MonsterArchetypeSpec`(행동 메타데이터 + 이중 골든 스냅샷 `BaseDefinition`/`NullConfigDefinition` 보존).
   - `Domain/Entities/MonsterArchetypeCatalog.cs` (NEW): 고정 `MonsterArchetypeSpec[29]` O(1) 정적 배열 테이블 + 0-GC `_tuningCache[29]` (`DefaultTargetType` 보존 캐싱).
   - `Domain/Entities/MonsterTuningConfig.cs`: `MonsterTuningOverrideEntry` + `List<MonsterTuningOverrideEntry> Overrides` 추가 (`UnityEngine.JsonUtility` 100% 호환, 기존 `skill_configs.json` 무손실 하위 호환, Act 1~4 전 29종 HP/속도/공격력/경험치/골드/시각스케일/투사체 스탯 JSON 튜닝 지원).
   - `Domain/Entities/MonsterType.cs`: 퍼블릭 API 100% 유지하면서 57개 `switch` 케이스 → **0건**으로 축소.
   - Domain(`MonsterEntity`, `AiAndStatus`, `PhysicsAndPoise`, `MonsterStageFMotionMath`, `WavePressureBalancer`, `MonsterSpawner`) & View(`MonsterVisualRegistry`, `MonsterVisualPresetHelper`, `MonsterRangedDispatchHelper`, `MonsterMotionChoreographer`, `MonsterDeathFxManagerView`, `MonsterSpawnerView`) 전반의 `MonsterType` 분기 **134+개소 제거** (전역 `switch` 케이스 125건 → 26건, -79.2%).
3. **Step 3 — 보스 패턴 인터페이스 통일(`IBossPatternController` + `BossPatternDispatcher`) & 보너스 B**:
   - `View/Monsters/IBossPatternController.cs` (NEW) & `BossPatternDispatcher.cs` (NEW, 비-싱글톤 0-GC 29슬롯 다중 패턴 컴포지션 레지스트리).
   - 전 7종 보스 패턴 통일: `Act1ClassicBossPatternController`(NEW, `Boss`/`Boss2`/`Boss3` 광선·장판 래퍼 + `DrivenExternally` 이중 틱 방지), `ArchLichPatternController`(`Boss3`), `BalthazarBossPatternController`(`BossDreadJuggernaut`/`BossBerserkBalthazar`), `IgnisBossPatternController`(NEW, Act 3 분리), `OblivionBossPatternController`(NEW, Act 4 분리).
   - **보너스 B**: `GameBootstrapUiFactory`에서 공용 `BossPatternDispatcher`(7/7 보스 등록)를 `GameRuntimeContext`, `Act1`, `Act3`, `Act4`, `EndlessModeController`에 주입 → 무한 모드 60초 5대 보스 러시에서도 각 보스 시그니처 패턴이 그대로 작동하며 `GameFlowDirector.ClearSharedArenaState()` 및 모드 `Exit()`에서 일괄 정리.
4. **Step 4 — 보너스 A: 샌드박스 UI Act 1~4 전 29종 몬스터 실시간 튜닝 탭 확장**:
   - `View/UI/SkillTuningMonsterTabBuilder.cs` (NEW, Zero-Blur): `[Act 1 기본 (11)]`, `[Act1후반·Act2 (11)]`, `[Act 3~4 (8)]` 3페이지 구성으로 전 29종 `MonsterType` + 차원의 핵 총 30종을 기존 헤더 영역(`-151f..-221f`) 내 무겹침 배치.
   - `SkillTuningMonsterRowConfigurator.cs`: `ConfigureOverrideMonsterRows` 추가 (`Overrides` 기반 HP/속도/공격력/경험치/골드/시각스케일/원거리 투사체 실시간 슬라이더 및 JSON 저장 연동).
   - `SkillTuningUiBuilder.cs` & `SkillTuningUiView.cs` 슬림화 (모두 500줄 규율 여유 통과).
5. **Step 5 — 아키텍처 가드 테스트 & 4중 회귀 검증**:
   - `Stage4DataDrivenMonsterAndWaveTests.cs` (Domain 4종) & `Stage4BossPatternAndVisualGuardTests.cs` (View 5종) 신설 → **512/512 100% ALL PASS** (`Domain 401 + View 111`).
