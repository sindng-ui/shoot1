# ⚔️ Phase 1 구현 계획 및 완료 보고서: 전투 손맛 & 에셋 팩 대격변

> **작성 일자**: 2026-12-20  
> **대상 버전**: `v0.4.0` ➔ `v0.5.0`  
> **원칙**: PC-First / Mobile-Ready 4대 가드레일(0-GC, O(1), URP Unlit + HDR OFF, No-Blur), 900줄 초과 파일 0개, 기존 테스트 리그레션 0건, 보너스 제안 2종(보스 처치 줌 펀치 + 긴장도 다이내믹 오디오) 포함 완료.

---

## 세부 구현 항목 (Step 1-1 ~ Step 1-7)

### Step 1-1. 오디오 대격변: 레이어드 SFX·BGM 에셋 팩 + `AudioMixer` + 상황별 BGM + 긴장도 오디오
- **도메인 확장 (`AudioEvents.cs`, `GameSettings.cs`, `AppVersion.cs`)**:
  - `BgmTrackType` 8종(`TitleMenu`, `Act1Battle`, `BossBattle`, `Act2Bastion`, `Act2Escape`, `SideScrollRush`, `Victory`, `GameOver`) 및 `PlayBgmEvent` 오버로드(기존 `string` 생성자 100% 하위 호환 유지).
  - `SoundEffectType` 9종 추가(`DashWhoosh`, `UiClick`, `TelegraphWarning`, `CritHit`, `BossRoar`, `SupernovaBlast`, `ShieldBlock`, `CarriageImpact`, `HeartbeatLowHp`) ➔ 총 31종.
  - `SetBgmTensionEvent` 및 `GameSettings.HitStopEnabled` 추가 + `SettingsDialogUiView` 디스플레이 탭 토글 연동.
- **실제 오디오 에셋 팩 + Unity `AudioMixer`**:
  - `Assets/Resources/Audio/SFX/` 31종 다층 레이어드 44.1kHz WAV (ADPCM / DecompressOnLoad / Mono 최적화).
  - `Assets/Resources/Audio/BGM/` 6종 상황별 심리스 루프 스테레오 WAV (`bgm_title`, `bgm_act1_battle`, `bgm_boss_battle`, `bgm_act2_bastion`, `bgm_act2_escape`, `bgm_sidescroll_rush`, Vorbis Streaming 최적화).
  - `Assets/Resources/Audio/HappyShootMixer.mixer`: `Master` ➔ `BGM` / `SFX` / `UI` 4그룹, 노출 dB 파라미터(`MasterVolumeDb`, `BgmVolumeDb`, `SfxVolumeDb`, `UiVolumeDb`), `Normal` / `Paused` 스냅샷 구성.
  - `AudioPackCatalogAsset.cs` (`ScriptableObject`, `Assets/Resources/Audio/AudioPackCatalog.asset`) + `BgmCrossfadePlayer.cs` (듀얼 `AudioSource` `unscaledDeltaTime` 이퀄파워 크로스페이드) + `SoundManagerView.cs` 업그레이드 (3단 안전 폴백, 동적 클립만 선택 파괴, 4채널 UI SFX 풀, **보너스: HP 25% 미만 심박 경고음 및 최종 러시 긴장도 BGM 피치 연동**).
  - 상황별 BGM 자동 연동: `GameBootstrap`, `MonsterSpawnerView`, `BastionDefenseController`, `RailShooterEscapeController`, `SideScrollModeController`, `PlayerDashController`.

### Step 1-2. 타격감 4대장 + 보너스 보스 처치 줌 펀치
- **① 공격 예고 시스템 (`AttackTelegraphManagerView.cs`)**: 0-GC 고정 풀(원형 채움 AoE 16개, 직선 라인 12개, 부채꼴 콘 8개) + 종료 직전 0.15s 백색 섬광 예고. `BalthazarBossPatternController`(도약 4.5m 착지 링·화염방사 140° 콘·8방향 참격·공성 레이저 공유 머티리얼 누수 제거 및 충격파), `ArchLichPatternController`(영혼 탄막·3연발 참격 조준선·언데드 소환진), `BossLaserBeamManagerView`(발사 펀치), `MonsterView`(폭탄 고블린 2.5m 자폭 반경 예고) 전면 연동.
- **② 계층형 히트스톱 (`HitStopManager.cs`)**: `HitStopTier`(`Light` / `Heavy` / `Dramatic`) 우선순위 가드 + `GameSettings.HitStopEnabled` 연동. 보스 처치(`Dramatic`), 슈퍼노바(`Dramatic`), 메테오·빙하 대격변 파쇄·지면 강타·플레이어 강피격(`Heavy`), 치명타(`Light`) 전방위 확장.
- **③ 카메라 쉐이크 분리 & 보스 줌 펀치 (`CameraFollowView.cs`)**: `_basePosition` / `_shakeOffset` / `_kickOffset` 완전 분리로 카메라 드리프트 0% 달성. `trauma²` Perlin Noise (`Time.unscaledDeltaTime`), `TriggerDirectionalKick()`, `SnapToTarget()`, **보너스: 보스 처치 시 `TriggerZoomPunch(0.55f, 0.45f)`** 적용.
- **④ 마차 탈출 고속 배경 스크롤 (`BackgroundManager.cs`, `BackgroundAmbientDustView.cs`, `RailShooterEscapeController.cs`, `DimensionalCarriageView.cs`)**: 탈출 구간 `-14 m/s ➔ -22 m/s` 가속 스크롤 + 먼지 1.35x 패럴랙스 + 마차 피격 쉐이크/좌측 킥/전용 피격음 + 종료 시 `Vector2.zero` 안전 복원.

### Step 1-3. Sorting Layer 6단계 공식화 & 동적 Y-Sorting
- `ProjectSettings/TagManager.asset`: `Background`, `GroundDecal`, `Drops`, `Actors`, `VfxProjectiles`, `WorldUi` 6단계 공식 등록.
- `SortingLayerHelper.cs`: 정적 `SortingLayer.NameToID` 캐싱 + 5cm 해상도 `ComputeYSortOrder(worldY, subOffset)` 0-GC 구현.
- 전 주요 월드/액터/드롭/투사체/이펙트/월드 UI View 일괄 마이그레이션 및 `Actors` 레이어 동적 Y-Sorting 적용 (`WizardWeaponPlacementHelper` `15/17` 계약 100% 보존).

### Step 1-4. 2D 아트 에셋 팩 + 4대 `SpriteAtlas` + URP `Unlit` / `HDR OFF` + LDR 히트 플래시
- **URP 2D 최적화**: `Renderer2D.asset`(`m_DefaultMaterialType: 1 Unlit`), `UniversalRP.asset`(`HDR OFF`, `Shadows OFF`, `LightCookies OFF`, `LensFlare OFF`), `SampleScene.unity`(`Camera HDR/Shadows OFF`, `Global Light 2D` 비활성화), `GameBootstrap`(`allowHDR=false`, `allowMSAA=false`).
- **LDR 히트 플래시 셰이더 (`SpriteUnlitHitFlash.shader` + `HitFlashMaterialHelper.cs`)**: URP HDR OFF 환경에서도 선명한 백색/황금 피격 플래시를 0-GC `MaterialPropertyBlock`으로 구현 (`MonsterView`, `PlayerHitFeedbackView`, `ArcaneCoreView`, `DimensionalCarriageView`).
- **2D 판타지 아트 에셋 팩 (`Assets/Art/Packs/DefaultFantasy/`)**: Phase 3 몬스터 4종, Act 2 공성/보스 7종, 심리스 이소메트릭 타일 4종, 아케인 코어 2종, 차원 마차 2종, 텔레그래프/임팩트 VFX 4종(총 23종 PNG) 제작 및 패키징.
- **`ArtPackCatalogAsset.cs` & `SpriteAtlasProvider.cs` + 4대 `SpriteAtlas` v2**: `Atlas_Characters`, `Atlas_Monsters`, `Atlas_SkillsVfx`, `Atlas_WorldDrops` (PC=BC7 / Android=ASTC 6x6) + 11종 스프라이트 로더 아틀라스 최우선 참조 통합(프로덕션 `File.ReadAllBytes` 제거).

### Step 1-5 ~ 1-7. 에디터 파이프라인 베이크 · 전수 테스트 · 문서 & 커밋
- `Assets/Editor/Phase1AssetPipelineTool.cs` 작성 및 Unity `6000.3.22f1` 헤드리스 `-batchmode` 실행 성공 (ExitCode 0, 0 에러, 0 경고).
- `Phase1GameFeelAndAudioTests.cs` 6종 추가 + Domain/View(Release+Editor)/Domain.Tests Roslyn 0-에러 컴파일 + NUnit 41개 파일 198개 테스트 중 193 PASS (신규 6/6 PASS, 회귀 0건).
- `docs/TEST_RESULTS_PHASE1_GAMEFEEL_AND_ASSETS.txt`, `docs/PLAN_MASTER_UPGRADE_ROADMAP.md`, `APP_MAP.md` 및 서브 맵 3종 동기화 완료.
