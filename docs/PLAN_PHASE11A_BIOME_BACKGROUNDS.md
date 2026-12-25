# 🎨 Phase 11A 구현 계획서: 전장 배경 & Act 1~4 바이옴 테마 · 무한 환경 프롭 · 분위기 대격변

> **작성일**: 2026-12-25  
> **목표**: 허브 성역(Phase 9.5 시안 C 원화급)과 동일한 2.5D 판타지 픽셀아트 화풍으로 **Act 1~4 전장 배경과 사이드스크롤 차원 회랑을 전면 리뉴얼**합니다. 단조로운 회색 마름모 돌 타일과 단색 틴트를 완전히 벗어나, **Act별 고유 심리스 타일 8종 + 0-GC 무한 환경 프롭 16종 + 바이옴 공기 입자 + URP 2D Zero-Blur 분위기 셰이더 + 무한 모드 바이옴 순환 + 마차 탈출 협곡 회랑**으로 첫인상과 탐험 몰입감을 극대화합니다.

---

## 1. 핵심 설계 원칙 & 성능 가드레일

- **화풍 통일**: Phase 9.5 허브([`hub_sanctuary_terrain.png`](../Assets/Resources/Hub/hub_sanctuary_terrain.png))와 동일한 고해상도 2.5D 판타지 픽셀아트 톤.
- **명도·채도 규율 (전투 가독성 최우선)**: 바닥 타일 평균 휘도를 `0.17 ~ 0.26` 저~중명도로 유지해 영웅·몬스터·보석·붉은 적 탄막·스킬 VFX가 배경에 묻히지 않고 선명하게 대비되도록 설계.
- **비차폐(Non-Occluding) 프롭 레이어**: 모든 바닥 패치와 환경 프롭은 `GroundDecal` 레이어(`order -10 ~ -4`, 드랍/액터/투사체 뒤)에 배치해 적이나 탄막을 절대 가리지 않음.
- **성능 가드레일**: **Zero-Blur**, `Update/LateUpdate` **0-GC**, 모든 28종 PNG `isReadable = false` / `enableMipMap = false` GPU 전용, 전 `.cs` 파일 **500줄 이하** 유지.

---

## 2. 에셋 구성 (`Assets/Resources/Biomes/`, 총 28종 GPU 전용 PNG)

### 2.1 Act 1~4 심리스 바닥 타일 8종 (`Resources/Biomes/Tiles/`, 512×512)
`scripts/process_biome_tiles.ps1`의 하프-오프셋 크로스 심 페더 블렌딩(`WrapMode.TileFlipXY`)으로 4면 100% 심리스 타일링 보장:
- **Act 1 (`황혼의 세계수 유적`)**: `biome_act1_forest_base.png`, `biome_act1_forest_accent.png`
- **Act 2 (`비전 성채 요새`)**: `biome_act2_bastion_base.png`, `biome_act2_bastion_accent.png`
- **Act 3 (`화산 심연 이그니스`)**: `biome_act3_volcano_base.png`, `biome_act3_volcano_accent.png`
- **Act 4 (`공허 성채 오블리비온`)**: `biome_act4_void_base.png`, `biome_act4_void_accent.png`

### 2.2 Act별 환경 프롭 16종 (`Resources/Biomes/Props/`) & 사이드스크롤 4종 (`SideScroll/`)
2×2 마젠타(`#FF00FF`) 시트 생성 후 `scripts/split_hub_sheet.ps1` + `scripts/process_hub_sprites.ps1`로 크로마키 제거·2-Pass 디스필·타이트 크롭:
- **Act 1**: `prop_act1_ruin_pillar`, `prop_act1_ancient_tree`, `prop_act1_moss_boulder`, `prop_act1_leaf_patch`
- **Act 2**: `prop_act2_arcane_brazier`, `prop_act2_bastion_banner`, `prop_act2_stone_parapet`, `prop_act2_rune_sigil`
- **Act 3**: `prop_act3_obsidian_spire`, `prop_act3_lava_vent`, `prop_act3_charred_rib`, `prop_act3_magma_crack`
- **Act 4**: `prop_act4_void_crystal`, `prop_act4_broken_obelisk`, `prop_act4_floating_arch`, `prop_act4_rift_scar`
- **사이드스크롤**: `sidescroll_arch`, `sidescroll_monolith`, `sidescroll_crystal_isle`, `sidescroll_citadel_silhouette`

---

## 3. 코드 아키텍처 변경 사항

### 3.1 Pure C# Domain (`Assets/src/HappyShoot.Domain/Background/`)
- `BiomeThemeCatalog.cs`: Act 1~4 불변 `BiomeThemeProfile` 정의(테마명, 카메라 배경색, 타일 틴트, 분위기 셰이더 모드/색상/강도, 입자 듀얼 팔레트·풍향·모드) + `ResolveEndlessBiome(int wave)` 2웨이브 주기 4-Act 순환.
- `InfiniteBiomePropLayout.cs`: `8m × 8m` 셀 좌표 해시 기반 0-GC 결정론적 프롭 배치기(Act 2 아케인 코어 반경 `4.6m` 안전 여백, 마차 탈출 시 중앙 주행로 `|y| < 3.2m` 비움 + 상하 협곡 가장자리 `3.6m ~ 10.5m` 랜드마크 부스트, `PerformancePreset` 0/1/2 밀도 스케일링).

### 3.2 URP 2D Zero-Blur 셰이더 (`Assets/Resources/Shaders/`)
- `BattleBiomeAtmosphere.shader`: `Core2D.hlsl` + `UnityPerMaterial` SRP Batcher 호환 1-DrawCall Zero-Blur 바닥 분위기 오버레이(`Background` 레이어 `order -2`). Act 1 황혼 사선 햇살 / Act 2 비전 광택 / Act 3 용암 열기 맥동 / Act 4 공허 오로라 지원.

### 3.3 Unity Presentation (`HappyShoot.View`)
- `BiomeArtLoader.cs`: `Resources/Biomes/` 28종 PNG 0-GC 정적 캐시 로더 + 안전 프로시저럴 폴백.
- `BiomePropSystemView.cs`: `BackgroundManager` 하위 48슬롯 0-GC 프리워밍 프롭 풀(+ 그림자/글로우 맥동/Act 4 부유 모션) + 마차 고속 스크롤 동기화.
- `BiomeAtmosphereOverlayView.cs`: 카메라 추적 1-Quad 분위기 오버레이(`PerformancePreset == 0` 시 자동 비활성).
- `BackgroundTileView.cs` / `BackgroundSpriteHelper.cs` / `BackgroundAmbientDustView.cs` / `BackgroundManager.cs`: Act별 심리스 타일 + 결정론적 회전/반전, 바이옴 4종 공기 입자(14/28/40 스케일링), 허브 성역 `SetTilesVisible(bool)` 전체 자식 일괄 토글, `GameSettings.OnSettingsChanged` 실시간 반영.
- `SideScrollBackgroundView.cs`: `HubCosmicVoid.shader` 1-DrawCall 심우주 배경 + 3중 패럴랙스(원경 성채 실루엣 / 중경 아치·모노리스 / 근경 부유 수정).
- `BastionDefenseController.cs` / `EndlessModeController.cs`: Act 2 명시적 바이옴 적용 + 무한 생존 모드 2웨이브 바이옴 자동 순환 및 배너 알림.

---

## 4. 검증 계획
- `Phase11ABiomeBackgroundTests.cs` (Domain 6종) + `Phase11ABiomeBackgroundViewTests.cs` (View 6종)
- `pwsh -File scripts/ci_run_domain_tests.ps1` (정적 가드레일 + Domain 382/382 PASS)
- Unity `6000.7.1f1` EditMode 전체 테스트 실행 및 `docs/TEST_RESULTS_PHASE11A_BIOME_BACKGROUNDS.txt` 기록
- `APP_MAP.md` 및 `docs/app_map/` 3종 동기화
