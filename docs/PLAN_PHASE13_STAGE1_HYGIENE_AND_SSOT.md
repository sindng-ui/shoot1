# 🧹 Phase 13 · Stage 1 구현 계획서: 위생 정비, 설정 SSOT 복구 & 레거시 제거

> **상위 마스터 계획**: [`docs/PLAN_PHASE13_ARCHITECTURE_REFACTORING_MASTER.md`](PLAN_PHASE13_ARCHITECTURE_REFACTORING_MASTER.md)  
> **작성 일자**: 2026-12-27  
> **상태**: ✅ **완료 (CI 5대 가드레일 전량 기본 FAIL 승격 · Gate 1 394/394 ALL PASS · Gate 2/3 4-어셈블리 통합 컴파일 0에러 PASS)**

---

## 🎯 목표

드리프트가 발생한 중복 `skill_configs.json`, 1줄 빈 잔재 파일, 미사용 레거시 `WaveTimeline`과 부팅 시 숨겨진 채 메모리만 차지하던 `CharacterSelectUiView`를 제거하고, `Camera/` 폴더 통합 및 부트스트랩 연대기 네이밍 정리를 통해 Stage 2~5 리팩토링의 노이즈를 완전히 소거합니다.

---

## 📋 구현 항목 (사전 보강 제안 4종 반영)

1. **설정 파일 SSOT 단일화 (`skill_configs.json`)**:
   - `Assets/Config/skill_configs.json` (구 Phase 9 드리프트본, `Exp` 섹션만 차이) 및 빈 `Assets/Config/` 폴더(`.meta` 포함) 제거 → `Assets/Resources/Config/skill_configs.json`을 유일한 프로젝트 SSOT로 확정.
   - `Assets/src/HappyShoot.View/Config/SkillConfigRepository.cs`에서 `GetConfigFilePath()` 이중 읽기·쓰기 경로 제거 (Editor 저장은 `Assets/Resources/Config/skill_configs.json` 단일 저장 + 런타임 `persistentDataPath`/`PlayerPrefs` 백업 유지, `456줄 → 417줄`).
2. **Dead Code & 1줄 빈 잔재 파일 제거**:
   - 1줄 빈 스텁 삭제: `ArcaneExplosionEffect.cs`, `ArcaneExplosionManagerView.cs` (+ `.meta`).
   - 미사용 레거시 웨이브 삭제: `Domain/Waves/WaveStep.cs`, `WaveTimelineManager.cs`, `View/Timeline/WaveTimelineView.cs`, `Domain.Tests/Waves/WaveTimelineTests.cs` (4개 죽은 테스트, `.meta` 및 빈 폴더 포함).
3. **레거시 `CharacterSelectUiView` 부트 분리 & 미사용 UI 3종 정리**:
   - `Assets/src/HappyShoot.View/UI/MainMenuLaunchTarget.cs` 신설 (`MainMenuLaunchTarget` enum만 `HappyShoot.View.UI` 네임스페이스 유지하며 추출).
   - `GameBootstrapUiFactory.cs`, `GameBootstrap.cs`, `GameBootstrapCampaignFactory.cs`, `SkillTuningResetController.cs`에서 `CharacterSelectUI` 생성·참조 제거 (`achDialog.OnClosed` 콜백은 `HubSanctuaryController.Instance?.RefreshProgressVisuals()`로 이전).
   - 참조 0건 확인 후 `CharacterSelectUiView.cs`, `CompanionSelectPreviewHelper.cs`, `MainMenuActSelectorHelper.cs` (+ `.meta`) 삭제 (`StartSkillSelectorView.cs`·`MainMenuHeroPreviewAnimator.cs`는 활성 사용/테스트로 안전 보존).
4. **폴더 통합 & 부트스트랩 연대기 네이밍 정리**:
   - `Assets/src/HappyShoot.View/Camera/CameraFollowView.cs` (+ `.meta`, GUID `336fb8689e10d1c46a18a1bd22290efc` 보존) → `Assets/src/HappyShoot.View/Cameras/CameraFollowView.cs` 이동 및 빈 `Camera/` 제거.
   - `GameBootstrapPhase5Factory` → `GameBootstrapCampaignFactory` (`BootstrappedCampaignContext`, `CreateAndWireCampaign`, `ui.Campaign`), `GameBootstrapPhase10Factory` → `GameBootstrapLevelDesignFactory` (`BootstrappedLevelDesignContext`, `CreateAndWireLevelDesign`, `ui.LevelDesign`) 리네이밍(`.meta` GUID 보존) 및 `HubSanctuaryController`/`HubSanctuarySessionHelper` 동기화.
5. **CI 5대 가드레일 기본 `FAIL` 영구 승격 & SSOT 회귀 테스트 추가**:
   - `scripts/ci_run_domain_tests.ps1` & `scripts/ci_run_domain_tests.sh`: 가드레일 (4) 빈 스텁 / (5) 중복 `Assets/Config/skill_configs.json` 기본 실행에서 즉시 `FAIL`되도록 승격.
   - `ViewArchitectureGuardTests.cs`에 `SkillConfigRepository` SSOT 로드 및 중복 파일 부재 검증 테스트 추가 (`View` 테스트 `95 → 96`).
