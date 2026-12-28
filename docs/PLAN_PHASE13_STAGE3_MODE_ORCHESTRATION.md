# 🧭 Phase 13 · Stage 3 구현 계획서: Phase & 게임 모드 오케스트레이션 통일 (`IGameMode` + `GameFlowDirector`) + 보너스 A/B

> **상위 마스터 계획**: [`docs/PLAN_PHASE13_ARCHITECTURE_REFACTORING_MASTER.md`](PLAN_PHASE13_ARCHITECTURE_REFACTORING_MASTER.md)  
> **작성 일자**: 2026-12-27  
> **상태**: ✅ **완료 (CI 6대 정적 가드레일 PASS · Fast-Track Domain CI 397/397 PASS · Unity 6 Batchmode EditMode 503/503 100% ALL PASS · View 싱글톤 23→11개 LIVE PASS)**

---

## 🎯 목표

`int startPhase` (1~7 매직 넘버), 23개 전역 싱글톤 얽힘, 그리고 Act 1 웨이브/보스 로직까지 떠안은 `MonsterSpawnerView` God-Spawner 구조를 해체합니다.  
**전 9개 게임 모드**를 공통 생명주기(`IGameModeController`) 아래 단일 **`GameFlowDirector`**로 원자적 전환되도록 통일하고, **View 싱글톤을 23개 → 11개 (`<= 12` 래칫)**로 감축하며, 형님 승인에 따라 **보너스 A(씬 리로드 없는 즉시 허브 복귀 `ReturnToHub`)**와 **보너스 B(F3 성능 HUD 현재 모드/전환 텔레메트리)**를 함께 반영했습니다.

---

## 📋 완료 구현 항목

1. **Step 1 — Domain 타입 안전 출격 모델 & 이벤트/리셋 API (`HappyShoot.Domain`)**:
   - `Session/ExpeditionLaunchRequest.cs` (208줄, NEW): `Act1StartPhase`(`Phase1`~`Phase3`) 및 불변 `readonly struct ExpeditionLaunchRequest` (`TargetAct`, `TargetMode`, `Act1StartPhase`, `StartingLeader`, `WizardStartSkillId`, `AscensionTier`, `IsDevMode`, `IsSandboxMode`, `UnlockAllHeroes`, 샌드박스 정규화 및 팩토리).
   - `Events/SessionEvents.cs` (170줄): `BiomeThemeChangedEvent(GameAct)` 추가(배경↔오디오/먼지 VFX 디커플링).
   - `Session/GameSessionEntity.cs` (321줄): `ResetForHubReturn()` 추가(기존 `EnterHubSanctuary()` 계약 100% 보존).
   - `Leveling/LevelSystem.cs` (90줄) & `Gems/GemManager.cs` (420줄): `Reset()` 및 `ClearAll()` 추가.
2. **Step 2 — `HappyShoot.View.Flow` 오케스트레이션 엔진 (비-싱글톤)**:
   - `Flow/GameRuntimeContext.cs` (103줄, NEW): 부트스트랩 1회 생성 경량 DI 컨텍스트.
   - `Flow/IGameModeController.cs` (50줄, NEW): `readonly struct ModeTransitionContext` (`in` 전달 0-GC) + `IGameModeController` (`ModeId`, `DefaultAct`, `IsModeActive`, `Enter`, `Tick`, `Exit`, `ResetForNewRun`).
   - `Flow/GameFlowDirector.cs` (348줄, NEW): 고정 크기 `IGameModeController[10]` O(1) 0-GC 레지스트리, 단일 활성 모드 `Tick(dt)` 구동, 원자적 전환 파이프라인(`Exit → SharedCleanup → SessionSync → BiomeSync → Enter`), `EnterHub()`, `LaunchExpedition(ExpeditionLaunchRequest)`, `ContinueToNextAct(GameAct)`, `TransitionToSideScroll()`, `TransitionBastionToEscape()`, **보너스 A `ReturnToHub()`(0-리로드 즉시 성역 귀환)**.
3. **Step 3 — `MonsterSpawnerView` 해체 & 전 9개 모드 `IGameModeController` 통일**:
   - `Monsters/MonsterSpawnerView.cs` (`418줄 → 319줄`): Act 1 웨이브/보스/차원문/모드 싱글톤 조회 전면 추출 → 순수 1,200슬롯 풀 + `SpatialGrid2D` + 뷰 동기화 + 명시적 스폰 API + `OnMonstersCleared` 이벤트만 유지 (`MonsterView.cs` EditMode 멱등 지연 `Awake` 방어 포함).
   - `Modes/Act1SurvivalModeController.cs` (262줄, NEW): Act 1 웨이브/보스/차원문/`WavePressureBalancer`/전 모드 공용 보스 처치 타격감(HitStop·ZoomPunch·Shake) 소유.
   - `Modes/Act3VolcanoModeController.cs` (239줄, NEW) & `Modes/Act4VoidCitadelModeController.cs` (281줄, NEW): 구 `Act3Act4CampaignController.cs` 분리 및 삭제.
   - `Modes/SandboxModeController.cs` (80줄, NEW): 훈련 허수아비 5기 + Dev 스킬 튜닝 UI 생명주기 분리.
   - 기존 5개 모드 어댑팅 + 싱글톤 제거: `HubSanctuaryController`, `BastionDefenseController`, `RailShooterEscapeController`, `EndlessModeController`, `SideScrollModeController` (`FindObjectsByType` 0건, `Invoke` 제거 → `Tick(dt)` 타이머, `SideScrollPlatformManager` 명시 주입).
   - `HubExpeditionPreferences.cs` & `SettingsDevTabBuilder.cs`: `int startPhase` 전면 제거 → `Act1StartPhase` + `ExpeditionLaunchRequest`.
4. **Step 4 — 배경↔오디오 디커플링, View 싱글톤 23→11 감축 & 보너스 A/B UI 연결**:
   - **제거된 싱글톤 12종**: `BastionDefenseController`, `RailShooterEscapeController`, `Act3Act4CampaignController`(분리), `EndlessModeController`, `SideScrollModeController`, `SideScrollPlatformManager`, `HubSanctuaryController`, `BiomeAmbiencePlayer`, `SoundManagerView`, `BackgroundManager`, `ImpactCutLineVfxView`(미사용), `VacuumBannerTextView`(미사용) → **잔존 11개 (`<= 12` 래칫 통과)**.
   - `BackgroundManager.SetBiomeTheme` → `BiomeThemeChangedEvent` → `BattleAudioEventCoordinator` & `FootstepDustPoolView` 이벤트 구독 + 허브 진입 시 `HubSanctuary` 앰비언스 비덮어쓰기 보장.
   - **보너스 A**: `PauseMenuUiView`(성역으로 귀환 버튼 추가)·`StageVictoryUiView`·`GameOverResultUiView`를 `GameFlowDirector.ReturnToHub()`에 연결(씬 리로드 없이 풀·아틀라스 재사용 즉시 복귀).
   - **보너스 B**: `PerformanceDiagnosticsHudView`(`F3`)에 0-GC `Flow: Act/Mode | Tx:{count}` 텔레메트리 라인 추가.
5. **Step 5 — 아키텍처 가드 테스트 & 래칫 하향**:
   - `ViewArchitectureGuardTests.cs`: `MaxAllowedViewSingletons` **`23 → 12`** 하향 (실측 **11개** PASS).
   - `Stage3ExpeditionLaunchRequestTests.cs` (Domain 3종) & `Stage3ModeFlowGuardTests.cs` (View 5종) 신설 → 총 **503/503 ALL PASS** (`Domain 397 + View 106`).
