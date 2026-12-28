# 🏗️ Phase 13 Stage 5: 데이터 주도형 영웅 & 스킬 파이프라인 구축 완료 보고서

> **마스터 로드맵**: [`docs/PLAN_PHASE13_ARCHITECTURE_REFACTORING_MASTER.md`](file:///k:/unityprojects/shoot1/shoot1/docs/PLAN_PHASE13_ARCHITECTURE_REFACTORING_MASTER.md)  
> **완료 일자**: `2026-12-27`  
> **상태**: **Phase 13 전체(Stage 0 ~ Stage 5 + 보너스 A/B) 100% 완료 & 4대 검증 게이트 통과**

---

## 🎯 목표 및 달성 요약

1. **Stage 5A — `SkillIds` SSOT, `HeroClassCatalog`, 동적 `ExpeditionParty`**
   - 도메인·뷰 전역에 흩어져 있던 33종 스킬/진화/패시브/태그-인 매직 문자열을 [`SkillIds.cs`](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.Domain/Skills/SkillIds.cs) 단일 진실 공급원(SSOT)으로 통합하고, 진화→기본 스킬 0-GC 매핑(`TryGetBaseSkillId`, `ResolveBaseSkillId`, `IsEvolvedSkill`)을 `RuneManager`와 공유했습니다.
   - [`HeroClassCatalog.cs`](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.Domain/Entities/HeroClassCatalog.cs)를 도입하여 영웅 3종의 기본 스탯·시작 스킬·동료 스킬 풀·태그-인 스펙(`HeroTagInSpec`)·비주얼 프로필 키를 O(1) 0-GC 데이터 테이블로 통합했습니다.
   - [`ExpeditionParty.cs`](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.Domain/Entities/ExpeditionParty.cs) + [`ExpeditionParty.TagIn.cs`](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.Domain/Entities/ExpeditionParty.TagIn.cs) + [`PartyMemberSlot.cs`](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.Domain/Entities/PartyMemberSlot.cs)를 `List<PartyMemberSlot>` 기반 동적 구조(4인+ 영웅 확장 `AddMember`/`TrySwitchToSlot`)로 리팩토링하면서도 기존 3영웅 생성자·API 100% 하위 호환을 유지했습니다.
   - `SkillLiveApplier.ApplyPassivesLive`의 하드코딩 기본 스탯 드리프트(마법사 HP 80 vs 85 등)를 `HeroClassCatalog` 직접 참조로 해소했습니다.

2. **Stage 5B — 영웅 리그 전략 분리 & 통합 `SkillVisualTriggerEvent`**
   - [`IHeroCombatChoreographer.cs`](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.View/CharacterMotion/IHeroCombatChoreographer.cs) 인터페이스 및 `HeroRigStrategyRegistry`를 신설하고, 3개 클래스 전략([`WarriorRigStrategy.cs`](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.View/CharacterMotion/WarriorRigStrategy.cs), [`RangerRigStrategy.cs`](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.View/CharacterMotion/RangerRigStrategy.cs), [`WizardRigStrategy.cs`](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.View/CharacterMotion/WizardRigStrategy.cs))으로 부착물(SlashRibbon/Bowstring/StaffOrb)·전투 안무를 완전 분리했습니다.
   - [`MotionEvents.cs`](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.Domain/Events/MotionEvents.cs)에 통합 0-GC `SkillVisualTriggerEvent`를 추가하고 14개 액티브 스킬 이펙트에서 발행하도록 연결하여 [`PlayerView.cs`](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.View/Player/PlayerView.cs)의 20여 개 개별 스킬 이벤트 구독을 단 1개의 `CasterId` 필터 구독으로 단순화했습니다.

3. **Stage 5C — Pure C# 도메인 `SkillFieldSimulation` & 4종 통합 비-싱글톤 VFX 렌더러**
   - 6대 지연/지속 스킬 패밀리(화염구, 메테오, 블리자드, 글레이셜 카타클리즘, 화살비/스텔라 레인, 윈드/팬텀 글레이브)의 비행 타이머·충돌·중력 흡인·거대 빙하창·파쇄 폭발·부메랑 궤적을 Pure C# 0-GC [`SkillFieldSimulation.cs`](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.Domain/Combat/SkillFieldSimulation.cs) + [`SkillFieldSimulation.StormsAndRain.cs`](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.Domain/Combat/SkillFieldSimulation.StormsAndRain.cs)로 완전 이관했습니다.
   - 11개 개별 스킬 매니저 뷰 + 2개 구 비주얼 모델 파일(총 13개 `.cs` + 13개 `.meta`)을 삭제하고, 4대 아키타입 비-싱글톤 VFX 렌더러로 통합했습니다:
     1. [`CometExplosionVfxView.cs`](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.View/Projectiles/CometExplosionVfxView.cs) (화염구·메테오·폭풍의 활)
     2. [`PersistentZoneVfxView.cs`](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.View/Projectiles/PersistentZoneVfxView.cs) + [`PersistentZoneVisualModels.cs`](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.View/Projectiles/PersistentZoneVisualModels.cs) (블리자드·글레이셜 카타클리즘·화살비·스텔라 레인)
     3. [`RadialSlashWaveVfxView.cs`](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.View/Projectiles/RadialSlashWaveVfxView.cs) + [`RadialSlashWaveVfxView.Spawners.cs`](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.View/Projectiles/RadialSlashWaveVfxView.Spawners.cs) + [`RadialWaveVisualModels.cs`](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.View/Projectiles/RadialWaveVisualModels.cs) (지면강타·어스셰이커·휠윈드·템페스트·블러드이터·서리폭발·블리자드노바·빙결파쇄)
     4. [`ChainBoomerangVfxView.cs`](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.View/Projectiles/ChainBoomerangVfxView.cs) (윈드/팬텀 글레이브·연쇄번개·기가스톰)
   - [`SkillVfxSpecCatalog.cs`](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.View/Projectiles/SkillVfxSpecCatalog.cs)에 비주얼·카메라 쉐이크 스펙을 집중 배치하고, 라이브 튜닝을 `SkillZoneLiveTuningEvent` 이벤트로 디커플링하여 **View 싱글톤을 11개 → 8개로 감축(`ViewArchitectureGuardTests` 래칫 `<= 8` LIVE PASS)**했습니다.

4. **보너스 A & 보너스 B**
   - **보너스 A — 헤드리스 밸런스 시뮬레이터 CLI**: [`HeadlessBalanceSimulator.cs`](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.Domain/Simulation/HeadlessBalanceSimulator.cs) + [`scripts/run_balance_sim.ps1`](file:///k:/unityprojects/shoot1/shoot1/scripts/run_balance_sim.ps1). Unity 없이 순수 C# 도메인으로 3영웅 다중 시드 시뮬레이션·DPS/생존율 테이블·CSV 내보내기를 몇 초 만에 실행합니다.
   - **보너스 B — F3 스킬 필드 텔레메트리 & CI 가드레일 #7**: [`PerformanceDiagnosticsHudView.cs`](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.View/UI/PerformanceDiagnosticsHudView.cs)에 0-GC `Fields: C:{0} Z:{1} R:{2} G:{3}` 라인 추가, [`scripts/ci_run_domain_tests.ps1`](file:///k:/unityprojects/shoot1/shoot1/scripts/ci_run_domain_tests.ps1)에 삭제된 11개 구 스킬 매니저 재유입 차단 가드레일 #7 등록.

---

## 📊 Phase 13 전체 싱글톤 감축 성과 (Stage 0 → Stage 5)

| 단계 | View 싱글톤 수 | 래칫 상한 | 핵심 감축 내용 |
| :--- | :---: | :---: | :--- |
| Stage 0 (베이스라인) | 23 | `<= 23` | 회귀 방지 안전망 구축 |
| Stage 3 (모드 오케스트레이션) | 11 | `<= 12` | 모드/컨트롤러 12종 `GameRuntimeContext` DI 전환 |
| **Stage 5 (스킬 파이프라인)** | **8** | **`<= 8`** | **Blizzard/GlacialCataclysm/WindGlaive 싱글톤 3종 제거** |

**잔존 필수 8종 View 싱글톤**: `BackgroundAmbientDustView`, `CameraFollowView`, `SkillConfigRepository`, `AttackTelegraphManagerView`, `FootstepDustPoolView`, `ScreenTransitionView`, `UiCanvasManager`, `HitStopManager`.

---

## ✅ 4대 검증 게이트 결과

상세 로그는 [`docs/TEST_RESULTS_PHASE13_STAGE5.txt`](file:///k:/unityprojects/shoot1/shoot1/docs/TEST_RESULTS_PHASE13_STAGE5.txt)에 기록되어 있습니다.

1. **Gate 1 (`scripts/ci_run_domain_tests.ps1`)**: **7/7 정적 가드레일 PASS + Domain NUnit 406/406 ALL PASS (0 Fail)**
2. **Gate 2 (`scripts/ci_run_view_tests.ps1`)**: **Unity 6 Batchmode EditMode 522/522 ALL PASS (`Domain 406` + `View 116`, 2.09s, View 싱글톤 8개 `<= 8` LIVE PASS)**
3. **Gate 3 (`scripts/run_balance_sim.ps1 -DurationSeconds 60 -Seeds 2`)**: **Exit 0, 전사 176.0 DPS / 궁수 150.5 DPS / 마법사 168.1 DPS (전원 60초 100% 생존)**
4. **Gate 4 (성능 & 회귀 감사)**: 신규·수정 전 `.cs` 파일 `<= 458줄` (500줄 한도 준수), `HeroClassCatalog.Get` / `ExpeditionParty.Update` / `SkillFieldSimulation.Tick` 실측 `0 bytes` GC, Blur UI 0건, 기존 512개 테스트 회귀 0건.
