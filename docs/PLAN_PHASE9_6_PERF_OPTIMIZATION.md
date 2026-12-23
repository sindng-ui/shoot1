# Phase 9.6 성능 정밀 진단 & 최적화 계획서

- **작성일**: 2026-12-24
- **대상**: HappyShoot 2D (Unity `6000.7.1f1`, URP 17 2D RenderGraph)

## 1. 진단된 핵심 병목 6가지
1. **전역 `Time.timeScale` 히트스탑 과다 발동**: 일반 잡몹 치명타마다 `LightDebounceCooldown = 0.18초`로 `Time.timeScale = 0.20x` 히트스탑 + 3초마다 슬로우모션이 연발되어 조작이 뚝뚝 끊기는 체감 유발.
2. **`ShockwaveDistortion` 풀스크린 RenderGraph 패스 상시 토글**: 일반 화염구/그라운드스톰프/일반 치명타 킬마다 `0.08초` 간격으로 `requiresIntermediateTexture = true` 풀스크린 Blit을 켜고 끄며 URP RenderGraph 재컴파일 히치 유발 + 카메라 감쇠 속도 누적 저하 버그.
3. **SpriteAtlas 페이지 폭발 & 배칭 붕괴**: `Atlas_Monsters`/`Atlas_SkillsVfx`가 `maxTextureSize: 2048` + `padding: 4` + `enableTightPacking: 0` + `generateMipMaps: 0`으로 인해 10+ 페이지로 쪼개짐 + 박쥐 날개 별도 머티리얼 인터리빙 + 피격 시 MPB로 URP SRP Batcher 파괴.
4. **군집(200~500+마리) CPU & 광역 VFX 스파이크**: 4개 전투 VFX 매니저 프레임당 스폰 버짓 부재 + 몬스터 전원 매 프레임 Transform/젤리 이중 연산 + `GetVisualScale` 반복 조회.
5. **프레임 페이싱 · 에임 레티클 리빌드 · 영웅 MPB 버그**: 데스크톱 60fps 하드캡, 정지 마우스 시 `UI_Layer3_System` 매 프레임 Canvas 리빌드, 영웅 피격 종료 시 `ClearFlash`로 `HeroChibiUnlit` MPB 유실.
6. **후반 웨이브 경험치 젬 누적 & 유저용 성능 프리셋 UI 부재**.

## 2. 적용된 최적화 항목 (Steps 1–5 + Bonus 1 & 2)
- **Step 1 (히트스탑/흔들림)**: `HitStopManager` 쿨다운 상향(`0.65s`/`0.85s`/`6.0s`), `CriticalHitVfxManagerView` 일반 잡몹 전역 히트스탑 제거 및 프레임 버짓(`8`), `CameraFollowView` 감쇠 누적 버그 수정, 반복 스킬 `isHeavy: false` 분류.
- **Step 2 (쇼크웨이브)**: `ShockwaveDistortionManagerView` 보스 사망·초신성·어스셰이커·태그 공명·포이즈 브레이크 전용으로 정교화(`0.35s` 디바운스).
- **Step 3 (아틀라스/SRP 배칭/날개 LOD)**: `Atlas_Monsters`/`Atlas_SkillsVfx` `4096 + Mipmap + Padding 8 + TightPacking` 단일 페이지 통합, `HitFlashMaterialHelper.ApplyPresetFlash` (공유 프리셋 머티리얼로 MPB 0 + SRP Batcher 100% 유지), `MonsterMotionChoreographer` 머티리얼 통일 및 `IsCrowdLodActive` 군집 LOD.
- **Step 4 (군집 CPU/VFX 버짓)**: 4개 VFX 매니저 프레임당 스폰 상한 적용, `MonsterSpawnerView` 스케일 배열 캐싱 및 120마리+(쾌적 프리셋 60마리+) 교대 프레임 `simplifyAnim` LOD + `MonsterView` Transform 변경 시에만 기록.
- **Step 5 (프레임 페이싱/에임/F3 HUD)**: `AimReticleView` 변경 시에만 기록, `PlayerHitFeedbackView` `ClearFlashPreservingBlock` 수정, `GameBootstrap` 데스크톱 주사율 대응(`60~120fps`), `PerformanceDiagnosticsHudView` F3에 `Peak ms` · `ProfilerRecorder(Draw/Batch/SetPass)` · `TimeScale` · `Shock` · `PerfPreset` 표시.
- **Bonus 1 (자동 경험치 젬 병합)**: `ExpGemEntity.MergeExp`/`ForceDespawn`, `GemManager.CompactExcessGems`(250개 이상 시 4m 셀 무손실 병합, 자석 젬 보호), `ExpGemView` 병합 티어 시각화(50+ 골드 틴트).
- **Bonus 2 (설정창 성능/연출 프리셋)**: `GameSettings.PerformancePreset`(0: 쾌적 / 1: 밸런스 / 2: 풀연출) + `ApplyPerformancePresetToRuntime` + `SettingsDialogUiView` 게임플레이 탭 1클릭 전환 UI.
