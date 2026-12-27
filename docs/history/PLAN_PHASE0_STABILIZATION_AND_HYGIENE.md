# 🩹 Phase 0 구현 계획 및 완료 보고서: 지혈 & 위생 정리

> **작성 일자**: 2026-12-20  
> **대상 버전**: `v0.3.13` ➔ `v0.4.0`  
> **원칙**: 전사/궁수 클래스·스킬·성좌 트리 자산은 3인 원정대 리더 스위칭을 위해 보존, 900줄 초과 파일 0개, 0-GC/성능 우선, 기존 테스트 리그레션 0건.

---

## 세부 구현 항목 (Step 0-1 ~ Step 0-7)

### Step 0-1. 중앙 `TimeScaleManager` 도입 & 일시정지/메뉴/정산 안정화
- `Assets/src/HappyShoot.View/Utils/TimeScaleManager.cs` 신규 생성 (Pause Reason Stack, HitStop/Base 배속 통합, 씬 로드 자동 리셋).
- `GameBootstrap.cs` 조기 `StartGame()` 제거 ➔ 게임 시작 콜백 내부에서 호출.
- `PauseMenuUiView`, `CharacterSelectUiView`, `LevelUpUiView`, `TreasureChestPopupView`, `CompanionUnlockPopupView`, `StageVictoryUiView`, `GameOverResultUiView`, `HitStopManager`, `DevCheatButtonHelper`의 `Time.timeScale` 직접 대입 일원화.
- `StageVictoryUiView`·`GameOverResultUiView`에 `_hasSettled` 중복 정산 방지 및 `SetVictory()`/`SetGameOver()` 호출 추가.
- `SettingsDialogUiView.IsVisible` 추가 및 `PauseMenuUiView` ESC 가드 강화.

### Step 0-2. P0 핵심 전투 버그 5종 복구
- `CompositeSkill.cs`: 플레이어 `Stats.CooldownReduction` (최대 75% 캡) + 룬 배율 통합 적용.
- `MonsterType.cs`: `FromConfig(type, cfg)`에 Phase 3 4종(`Wraith`, `Necromancer`, `Abomination`, `Reaper`) + `PursuitGargoyle` 분기 추가.
- `MonsterEntity.cs` & `MonsterSpawner.cs`: `IsBoss`에 `Boss2`/`BossDreadJuggernaut`/`BossBerserkBalthazar` 포함, `SpawnBoss()`에 `Boss2` 분기 추가.
- `BossLaserBeamManagerView.cs`: 가짜 이벤트 직접 발행 대신 `entity.TakeDamage(dmg)` 호출.
- `PlayerEntity.cs`, `PlayerClassFactory.cs`, `PlayerDashController.cs`: 피격 i-frame(`HitInvincibilityDuration = 0.45f`), `GrantInvincibility()`, 대시 무적·가드·효과음, 코어 수호 오라 버프(`SetAuraBuff`) 추가.
- `MonsterView.cs`: 폭탄 고블린 `IsPrimingExplosion` 점멸 경고 덮어쓰기 방지.

### Step 0-3. 동료 리바인딩(리더 스위칭 기반) & 메인 메뉴 스킬트리 해금
- `CompanionEntity.cs`: `RebindOwner(PlayerEntity)` 추가.
- `CompanionManagerView.cs`: `CreateCompanion`에 `_eventBus` 주입 + `RebindOwner()` 추가 (`GameBootstrap`에서 `SetClassType` 직후 호출 + `hudView.UpdateAllUi(true)`).
- `CompanionTacticsButtonView.cs`: `_buttonRoot`/`_buttonRt` 분리 제어, 중앙 투명 링 스프라이트 분리, New Input System `T` 키 + 일시정지 가드.
- `CharacterSelectUiView.cs`: 메인 메뉴 스킬트리 버튼 `ClearCount >= 1` 조건 해금 및 `RefreshSkillTreeButtonState()` 연동.

### Step 0-4. Act 2 (요새 수호 · 마차 탈출) & SideScroll 치명 버그 복구
- `ArcaneCoreView.cs`: 슈퍼노바 실제 범위/전멸 데미지 + 넉백, 5.5m 수호 오라 버프(+20% ATK/+15% SPD/+5 HP/s) 적용/해제, 포탑 0-GC 재사용 버퍼 + 캐시된 스포너 참조.
- `BastionDefenseController.cs`: 마차 전환/코어 파괴 시 `IsAct2Active = false`, `SetActiveCore(null)`, `SetAuraBuff(false)` 정리.
- `DimensionalCarriageEntity.cs`: `rawDamage <= 0f` 0뎀 가드.
- `DimensionalCarriageView.cs`: `ChassisVisual` 자식 분리로 `(0,0)` 텔레포트 버그 해결.
- `RailShooterEscapeController.cs`, `CompanionView.cs`, `EnemyProjectileManagerView.cs`: 탑승 중 이동 잠금(`IsInputLocked`/`IsMountedOnCarriage`), 추격 몹 접촉 피격 + 적 투사체 마차 피격 연동 + `ClearAll()`.
- `ProjectileEntity`, `GreatswordSlashEffect`, `ChainLightningEffect`, `FireballSkillManagerView`, `ArcaneCoreView`: 4인자 `TakeDamage(..., sourcePos)` 전달로 철갑 방패병 방패 기믹 활성화.
- `SideScrollModeController.cs` & `MonsterSpawnerView.cs`: 2회 추락 탈락 시 GameOver 처리, 배너 타이머, 종료 시 입력/스탯/카메라(9.0f)/비활성 동료(`FindObjectsInactive.Include`) 완전 복원, Void Core 유령 포탈 방지.

### Step 0-5. 오디오 치명 버그 수정
- `ProceduralAudioHelper.cs`: `CreateRetroBgmTrack()` 루프 밖으로 `arpMultipliers` 호이스팅(352,800회 할당 / ~14MB 부팅 GC 제거), `SoundEffectType.Victory` 팡파르 추가.
- `SoundManagerView.cs`: 모든 BGM 볼륨 변경을 `ApplySettingsVolume()` + `_bgmStateMultiplier`로 일원화(음소거 무시 버그 해결), `_bgmSource.priority = 0`, 명명 핸들러 구독 해제 + 동적 `AudioClip` 파괴.

### Step 0-6. 프로덕션 보안 · 설정 · `Resources/` 34.26MB 정리 · `ProjectSettings`
- `CharacterSelectUiView.cs` & `GameBootstrap.cs`: Dev/Sandbox UI를 `#if UNITY_EDITOR || DEVELOPMENT_BUILD`로 격리.
- `SkillConfigRepository.cs`: 로컬 `k:\` 하드코딩 경로 제거 + 릴리즈 빌드 `Resources` 우선 로드.
- `Assets/Resources/` 미참조 36개 PNG (34.26 MB) ➔ `ArtArchive/` 안전 아카이브 (`Resources/` 61.70 MB ➔ 27.44 MB, 55.5% 감축, orphan `.meta` 0건).
- `blizzard_icicle_ready.png` ↔ `blizzard_vortex_ready.png` 파일명 정상화 및 `BlizzardSpriteHelper.cs` 일치.
- `ProjectSettings.asset` (`HappyShootStudio` / `HappyShoot` / `com.happyshoot.game` / `0.4.0`) 및 `AppVersion.cs` (`v0.4.0`, `2026-12-20`) 동기화.

### Step 0-7. 문서 · `APP_MAP` · Git 위생 & 전수 테스트 검증
- 만료 계획서 21개 `docs/history/` 이동, `APP_MAP.md` 및 서브 맵 30+2건 동기화 + 유령 파일 1건 제거, `.gitignore` 및 Git 추적 정리.
- `Phase0StabilizationTests.cs` 6종 추가 + Domain/View(Release+Editor) 0-에러 컴파일 + NUnit 전수 테스트 결과 기록(`docs/TEST_RESULTS_PHASE0_STABILIZATION.txt`).
