# 💥 Phase 6 구현 계획 및 완료 보고서: Game Juice (타격감) 대격변

> **작성 일자**: 2026-12-22  
> **참고 자료**: [밥따뚜 Game Juice 놀이터](https://game.bobthief.com/game-juice/play) · [유튜브 쇼츠 `ToSc-hfQ7fM`](https://www.youtube.com/shorts/ToSc-hfQ7fM)  
> **대상 버전**: `v0.9.0` ➔ `v0.9.5` (`bundleVersion: 0.9.5`, `AndroidBundleVersionCode: 4`)  
> **원칙**: 0-GC 핫패스 · O(1) 풀링 · URP 17.7 Unlit / HDR OFF / **Zero-Blur** · 전 `.cs` 파일 500줄 이하 · View 전투 누수 0건 · 기존 306개 테스트 리그레션 0건

---

## 1. 구현 완료 항목 요약 (7+1 핵심 기법 + 보너스 4종)

### Step 1. Pure C# Domain 타격감 코어 (`HappyShoot.Domain`)
- **`GameJuiceConfig.cs`**: `GameJuicePreset`(`Off`/`Subtle`/`Standard`/`Overdrive`), `HitWeightTier`(`Dot`/`Light`/`Medium`/`Heavy`/`Ultimate`), `[Serializable] GameJuiceConfigData`, `GameJuiceRuntime.ActiveConfig`, `HitWeightClassifier` 구현.
- **`MonsterEntity.PhysicsAndPoise.cs`**:
  - **지수 감쇠 물리 넉백**: `KnockbackVelocity` + `exp(-14 * dt)` 감쇠, 횡스크롤 X축 전용 보호.
  - **몬스터 무게 저항 & 포이즈(강인도)**: 일반(`1.0`, 포이즈 0) / 중형(`0.72`, 포이즈 28) / 정예(`0.38`, 포이즈 75) / 보스(`0.10`, 포이즈 220), 포이즈 파괴 시 `1.55x` 넉백 + 강경직 + 3초 후 자동 재생.
  - **보너스 ② 넉백 볼링(Bowling)**: 초속 `4.0 m/s` 이상 강넉백 충돌 시 인접 몬스터에 원 피해 `25%` 연쇄 충격 + `0.55x` 2차 넉백 (`MonsterSpawner.Update` 비동기 물리 처리, 프레임당 최대 8회 캡 & `0.18s` 쿨다운 0-GC 가드).
- **`MonsterEvents.cs` / `MonsterEntity.cs` / `CombatHitResolver.cs`**: `HitDirection`, `WasBlockedByShield`, `IsPoiseBreak`, `IsKillingBlow`, `WeightTier`, `DeathImpulseDir`, `WasCriticalKill`, `IsElite` 확장 (기존 생성자 100% 하위 호환).
- **`DamageTextEntity.cs` / `DamageTextManager.cs`**: 포물선 팝업 물리(초기 상향+좌우 확산 + 중력 감속) 및 방패 가드/무게 티어 전달.
- **`GameSettings.cs` / `SkillConfigModels.cs` / `AppVersion.cs`**: `ShockwaveEnabled`, `GameJuiceIntensity`(낮음/표준/강함) 영속화, `SkillConfigData.GameJuice` 추가, "센 공격에만 짧게" 원칙에 따라 중/강공격·궁극기 기본 `CameraShakeScale`(`18~62f`) 정상화 및 `v0.9.5` 갱신.

### Step 2. URP 17.7 제로-오버헤드 GPU 쇼크웨이브 왜곡 (`HappyShoot.View` + Shader)
- **`Assets/Resources/Shaders/ScreenShockwaveDistortion.shader`**: URP `Core.hlsl` + `Blit.hlsl` 기반 **Zero-Blur 1-tap UV 방사형 굴절** 풀스크린 셰이더(동시 최대 4개 링 버퍼 + 종횡비 보정 + 마루 엣지 하이라이트).
- **`ShockwaveDistortionState.cs` & `ShockwaveDistortionRendererFeature.cs`**: 활성 쇼크웨이브 0개 또는 설정 OFF 시 `AddRenderPasses` 즉시 반환(**유휴 GPU 오버헤드 0.00ms!**). `BeforeRenderingPostProcessing` 삽입으로 2D 월드만 일렁이고 UI Overlay는 선명 유지.
- **`ShockwaveDistortionManagerView.cs`**: 보스 처치·슈퍼노바·원소 반응·지면강타·어스셰이커·화염구 폭발·포이즈 파괴·강타 크리티컬 처치 이벤트 구독(`0.08s` 디바운스).
- **`Assets/Editor/Phase6GameJuicePipelineTool.cs`**: `Assets/Settings/Renderer2D.asset`에 `ShockwaveDistortionRendererFeature` 멱등 등록 및 셰이더 컴파일 검증 완료.

### Step 3. 피격 비주얼 대폭 강화
- **`MonsterView.cs`**: DoT 틱 필터링, `unscaledDeltaTime` 기반 **로컬 히트스톱 미세 직각 진동(`0.04~0.075s`)**, 타격 방향 반동 틸트, 백→황금 2단 크리 플래시, 방패 가드 청백 플래시, 포이즈 파괴 강조.
- **`HitImpactParticleManagerView.cs`** (96슬롯 O(1) 풀): 타격 방향 부채꼴 `±50°` 속도 스트레치 방향성 스파크/파편 (속성·치명타·방패 가드별 컬러 분기).
- **`CorpseLaunchAndDecalView.cs`** (보너스 ④, 잔상 24 + 데칼 32 O(1) 풀): 처치 몹 스프라이트 회전 날아감(`0.21s`) + 바닥 그을음/서리/전격/균열 데칼(`1.8s` 페이드).
- **`DamageTextView.cs`**: 일반(`1.22x`)/원소반응(`1.42x`)/크리티컬(`1.65x`, 동적 틸트) 3단 탄성 팝인 & 방패 가드 저피해 스타일.

### Step 4. 마무리 슬로 모션 · 카메라 방향성 킥 · 콤보 피치 오디오 · 원거리 발사 주스
- **`TimeScaleManager.cs` & `HitStopManager.cs`**: `SlowMotion` 레이어 분리(`Pause > HitStop > SlowMotion > Base`) + SmoothStep Ease-Out 회복 `TriggerFinisherSlowMo`. 보스 처치 3단 시네마틱 피날레(히트스톱 → 슬로 모션 `0.22x/0.52s` + 대형 쇼크웨이브 + 줌 펀치 + 방향성 킥) + 정예 크리티컬 처치 미니 슬로 모션(`3.0s` 쿨다운).
- **`CameraFollowView.cs` + 주요 스킬 뷰**: `HeavyShakeOnly` / `GameJuiceIntensity` 연동 및 대검·지면강타·화염구·메테오·보스 처치 `TriggerDirectionalKick` 확대.
- **`SoundManagerView.cs` & `SoundTensionController.cs`**: 전 전투 SFX 14종 피치 변주 확장 + `0.75s` 연속 히트/킬 **콤보 피치 상승(최대 +0.18)** + 방패 가드 `ShieldBlock` 재생.
- **`MuzzleAndTracerVfxView.cs`** (보너스 ③, 플래시 24 + 트레이서 32 O(1) 풀): 궁수 활끝 머즐 스파크 & 화살 빛줄기 트레이서 + 마법사 지팡이 끝 속성 캐스팅 섬광.

### Step 5. "타격감 놀이터 (Game Juice Lab)" 샌드박스 & 환경설정 통합 (보너스 ①)
- **`SkillTuningGameJuiceConfigurator.cs`**: `SkillTuningUiView` (`⚙️ 시스템` ➔ **`💥 타격감 놀이터`**)에 4단 원클릭 프리셋(`전부 끄기`/`약하게`/`표준`/`과하게`) + 23종 실시간 ON/OFF·슬라이더 핫리로드 및 JSON 영구 저장.
- **`SettingsDialogUiView.cs`**: 디스플레이 탭에 `타격감 강도 (낮음/표준/강함)` 및 `쇼크웨이브 왜곡 (ON/OFF)` 추가(Zero-Blur).
- **`GameBootstrapSystemsFactory.cs`**: 신규 4종 VFX 매니저 생성·구독 배선 및 `GameJuiceRuntime.ActiveConfig` 초기화.

---

## 2. 검증 결과 요약
- **Fast-Track CI (`scripts/ci_run_domain_tests.ps1`)**: 전 `.cs <= 500줄` PASS, View 전투 누수 0건 PASS, UI Blur 0건 PASS, Domain NUnit **309/309 ALL PASS**.
- **Unity `6000.7.1f1` 헤드리스 베이크**: `Phase6GameJuicePipelineTool.EnsureShockwaveFeatureRegistered` ExitCode 0, `Renderer2D.asset` 등록 완료, `HappyShoot/ScreenShockwaveDistortion` `isSupported=True`.
- **Unity `6000.7.1f1` EditMode Test Runner**: **324/324 100% ALL PASS (Domain 309 + View 15, FAILED 0, SKIPPED 0, 0.381s)**.
