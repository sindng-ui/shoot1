# ✨ HappyShoot View VFX, Audio, Assets & Biomes Map (`VIEW_VFX_AUDIO_ASSETS_MAP`)

> [← 전체 지도 (`APP_MAP.md`)](../../APP_MAP.md) · 관련 맵: [View Core & Modes](VIEW_CORE_AND_MODES_MAP.md) · [View UI & Sandbox](VIEW_UI_AND_SANDBOX_MAP.md) · [Domain Core](DOMAIN_CORE_MAP.md)

> **경로**: `Assets/src/HappyShoot.View/{Projectiles,Effects,Assets,Background,Cameras,Audio,LevelDesign,World,Gems,Utils}` + `Assets/Resources/Shaders/`  
> **범위**: 4종 통합 비-싱글톤 스킬 VFX · 타격감(Game Juice) · 통합 아트 레지스트리 · 바이옴/셰이더/카메라 · 오디오

---

## 1. Unified 4-Archetype Non-Singleton Skill VFX (`Projectiles/`, Stage 5C)

> 구 11개 개별 스킬 매니저 + 구 비주얼 모델 2종(총 13 `.cs` + 13 `.meta`)은 삭제되었으며, 모든 타이머·충돌·틱 로직은 Domain `SkillFieldSimulation`으로 이관되었습니다.

| 파일명 | 통합 대상 (구 매니저) | 핵심 역할 |
| :--- | :--- | :--- |
| `SkillVfxSpecCatalog.cs` | 공통 스펙 | 컬러·스케일·투명도·카메라 쉐이크 단일 데이터 테이블 |
| `CometExplosionVfxView.cs` | Fireball / MeteorStrike / StormBow | **비-싱글톤 #1**: `SkillFieldSimulation` 혜성 동기화 + 폭발/불티/폭풍 파열 0-GC 풀 |
| `PersistentZoneVfxView.cs` + `PersistentZoneVisualModels.cs` + `GlacialCataclysmShatterFxView.cs` | Blizzard / GlacialCataclysm / ArrowRain | **비-싱글톤 #2 (싱글톤 2종 제거)**: 폭풍/거대빙하창/화살비 동기화, `SkillZoneLiveTuningEvent` 라이브 튜닝, 사이드스크롤 데칼 숨김, `SkillVfxOpacityHelper` 연동 |
| `RadialSlashWaveVfxView.cs` + `.Spawners.cs` + `RadialWaveVisualModels.cs` | GroundStomp / Whirlwind / BloodEater / FrostNova / BlizzardNova | **비-싱글톤 #3**: 지진파/사이클론/흡혈 구체/서리 링/빙결 파편 0-GC 풀 |
| `ChainBoomerangVfxView.cs` | WindGlaive / ChainLightning / Gigastorm | **비-싱글톤 #4 (싱글톤 1종 제거)**: 글레이브 동기화 + `GlaiveCaughtEvent` 캐치 반동 + 프랙탈 번개 빔 0-GC 풀 |
| `ProjectileView.cs`, `EnemyProjectileManagerView.cs`, `OrbitingBladeView.cs` | 투사체·적탄막·공전검 | 아군 256풀, 적 탄막 96풀(박격포·반사 틴트), 수호의 검 회전 뷰 |

---

## 2. Game Juice, Field VFX & Core Utilities

| 영역 | 파일명 | 요약 |
| :--- | :--- | :--- |
| **Game Juice** | `Effects/ShockwaveDistortionRendererFeature.cs`, `ShockwaveDistortionManagerView.cs`, `ShockwaveDistortionState.cs` | URP 17 RenderGraph 1-Pass `cameraColor` 스왑 Zero-Blur 쇼크웨이브 |
| **Hit / Death VFX** | `Effects/HitImpactParticleManagerView.cs`, `SlashHitVfxManagerView.cs`, `CriticalHitVfxManagerView.cs`, `ImpactCutLineVfxView.cs`, `CorpseLaunchAndDecalView.cs`, `MuzzleAndTracerVfxView.cs` | 방향성 파편(96), 슬래시 스파크(DoT 필터), 크리 버스트, 포이즈 2중 X-일섬(16), 시체 날아감/데칼, 머즐/트레이서 |
| **Reactions & Telegraph** | `Effects/ElementalReactionVfxManagerView.cs`, `ElementalReactionSpriteFactory.cs`, `AttackTelegraphManagerView.cs`, `FootstepDustPoolView.cs` | 융해/과부하/초전도 3종 분화, 원/직선/부채꼴 예고 링, 32슬롯 바이옴 먼지/스파크 |
| **LevelDesign & World** | `LevelDesign/BattleEventManagerView.cs`, `BattleEventVisualHelper.cs`, `BattleMoodVignetteView.cs`, `World/FieldObjectManagerView.cs`, `FieldObjectSpriteHelper.cs` | 6대 룰 브레이커·거울방패·블랙홀·유성우, Zero-Blur 무드 비네트, 필드 오브젝트 4종(16슬롯) |
| **Gems** | `Gems/GemManagerView.cs`, `ExpGemView.cs`, `GemStoneView.cs`, `VacuumOrbView.cs`, `VacuumOrbSpriteFactory.cs`, `VacuumBannerTextView.cs` | 경험치/보석 3종(50+ 병합 골드 티어) + 진공 자석 오브 크리스탈·배너 |
| **Utils & Timing** | `Utils/HitStopManager.cs`, `TimeScaleManager.cs`, `ViewObjectPool.cs`(`PooledActiveList<T>`), `SortingLayerHelper.cs`, `HitFlashMaterialHelper.cs`, `SkillVfxOpacityHelper.cs` | 계층형 역경직, Pause 스택, O(1) 풀, 6티어 Sorting Layer, SRP-Batcher 플래시, 아군 VFX 투명도 |

---

## 3. Unified Asset Registry (`HappyShoot.View.Assets`, Stage 2)

| 파일명 | 요약 |
| :--- | :--- |
| `Assets/EditorDiskTextureLoader.cs`, `UnifiedSpriteLoader.cs` | 5중 중복 디스크 PNG 로더 단일화(누수 봉합) + `Atlas→Resources→EditorDisk→Procedural` 4단 해석 및 `ClearAllCaches()` |
| `Assets/MonsterVisualRegistry.cs`, `BattleVfxArtCatalog.cs`, `BiomeVisualRegistry.cs` | 29종 몬스터 O(1) 스펙/0-GC `Sprite[29]`, 전투 VFX 20종, 동적 `GameAct` 바이옴 레지스트리(호환 파사드: `CustomMonsterSpriteLoader`, `Phase11BArtLoader`, `BiomeArtLoader`) |
| `Assets/ProceduralFallback/` (6종) | 구 프로시저럴 몬스터 헬퍼 GUID 보존 격리(`Monster`, `Boss`, `Phase3`, `Siege`, `Balthazar`, `Act3Act4`) |
| `Utils/ArtPackCatalogAsset.cs`, `SpriteAtlasProvider.cs` | 4대 `SpriteAtlas` v2 + 71 스프라이트 카탈로그(표준 경로: `Drops/`, `Skills/`, `Vfx/Battle/`, `Monsters/DarkKnight/`) |
| 기타 스프라이트 헬퍼 | `CustomHeroSpriteLoader`, `CustomResourceSpriteLoader`, `CustomSkillSpriteLoader`, `BlizzardSpriteHelper`, `WizardSkillSpriteHelper`, `UpheavalSpriteHelper`, `EnemyAttackSpriteHelper`, `SkillSpriteHelper`, `HeroSpriteHelper`, `WarriorSkillSpriteHelper`, `WizardSpriteHelper` |

---

## 4. Background, Camera, Shaders & Audio

| 영역 | 파일명 | 요약 |
| :--- | :--- | :--- |
| **Background & Camera** | `Background/BackgroundManager.cs`, `BackgroundTileView.cs`, `BackgroundSpriteHelper.cs`, `BackgroundAmbientDustView.cs`, `BiomePropSystemView.cs`, `BiomeAtmosphereOverlayView.cs`, `Cameras/CameraFollowView.cs` | 3×3 심리스 타일, `BiomeThemeChangedEvent` 발행, 48슬롯 무한 프롭, 28개 부유 먼지 검압 반응, 드리프트 분리 `trauma²` Perlin 쉐이크 & 줌 펀치 |
| **URP 2D HLSL Shaders** | `Resources/Shaders/SpriteUnlitHitFlash.shader`, `HeroChibiUnlit.shader`, `ScreenShockwaveDistortion.shader`, `HubCosmicVoid.shader`, `BattleBiomeAtmosphere.shader` | 전량 Zero-Blur · 1-Pass (`HeroChibiUnlit`: `"DisableBatching"="True"` + `_ShearPivotWS` 월드-피벗 기준 전단 + `clamp(-1.5, 1.5)` 3중 안전망으로 원거리 파츠 분리/순간이동 원천 차단; 기타 셰이더 SRP-Batcher `Core2D.hlsl` 유지) |
| **Audio** | `Audio/SoundManagerView.cs`, `SoundClipCatalogResolver.cs`, `SoundTensionController.cs`, `AudioPackCatalogAsset.cs`, `BgmCrossfadePlayer.cs`, `BiomeAmbiencePlayer.cs`, `ProceduralAudioHelper.cs`, `ProceduralSkillAudioHelper.cs`, `ProceduralAmbienceSynthHelper.cs`, `BattleAudioEventCoordinator.cs`, `Phase11DAudioCoordinator.cs` | 4버스 `AudioMixer`(`Master`/`BGM`/`SFX`/`UI` 노출 파라미터 1:1 GUID 정합성 + `SoundClipCatalogResolver` 1회 프로브 캐시 & Dirty-Check `ApplyBusVolumes`), 32+4 SFX 풀, 임팩트 덕킹, 듀얼 BGM/앰비언스 크로스페이드, `BiomeThemeChangedEvent` 연동 (`Phase11DAudio*` 호환 파사드 유지) |
