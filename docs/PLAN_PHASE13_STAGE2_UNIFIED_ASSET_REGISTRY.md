# 🎨 Phase 13 · Stage 2 구현 계획서: 통합 리소스 & 아트 레지스트리 구축

> **상위 마스터 계획**: [`docs/PLAN_PHASE13_ARCHITECTURE_REFACTORING_MASTER.md`](PLAN_PHASE13_ARCHITECTURE_REFACTORING_MASTER.md)  
> **작성 일자**: 2026-12-27  
> **상태**: ✅ **완료 (CI 6대 정적 가드레일 PASS · Fast-Track Domain CI 394/394 PASS · Unity 6 Batchmode EditMode 495/495 100% ALL PASS)**

---

## 🎯 목표

5곳에 중복 복붙되어 있던 에디터 디스크 PNG 로더(및 3곳의 네이티브 `Texture2D` 누수), 29종 몬스터·바이옴·전투 VFX의 분산 로딩과 거대 `switch`문, 레거시 `Phase11*` 연대기 네이밍, 그리고 비표준 `Assets/Resources/` 폴더 경로를 **회귀 ZERO · 0-GC · GUID 100% 보존** 원칙으로 단일 아트 레지스트리(`HappyShoot.View.Assets`)에 통합합니다.

---

## 📋 구현 항목 (사전 코드 감사 보강 제안 5건 반영)

1. **Stage 2A — 공통 자산 해석 엔진 (`Assets/src/HappyShoot.View/Assets/`)**:
   - `EditorDiskTextureLoader.cs` (119줄): `#if UNITY_EDITOR` 전용 `File.ReadAllBytes` + `Texture2D.LoadImage(markNonReadable: true)` 단일화, 경로 캐시 및 `_ownedTextures` 일괄 파괴(`ClearCache()`, `OwnedTextureCount`)로 기존 `CustomResourceSpriteLoader`·`CustomSkillSpriteLoader`·`BlizzardSpriteHelper` 3곳의 에디터 네이티브 텍스처 누수 완전 봉합.
   - `UnifiedSpriteLoader.cs` (240줄): `SpriteAtlasProvider(ArtPackCatalog)` → `Resources.Load<Texture2D/Sprite>` → (Editor) `EditorDiskTextureLoader` → `ProceduralFallback` 4단 해석 표준화 + 고정/정규화/월드타일/다중후보 리졸버 + 전 레지스트리/로더 통합 해제 `ClearAllCaches()`.
   - 기존 5종 로더 통합: `CustomHeroSpriteLoader.cs` (`Sprite[3, 5]` 0-GC 캐시, `171줄 → 89줄`), `CustomResourceSpriteLoader.cs` (`136줄 → 73줄`), `CustomSkillSpriteLoader.cs` (`334줄 → 159줄`), `BlizzardSpriteHelper.cs` (`293줄 → 191줄`), `HubCustomArtLoader.cs` (`72줄 → 68줄`).
   - `ArtPackCatalogAsset.cs`(+ `.meta`, GUID `886411d55e7dfa64faf11ee1a5d2c35c`)는 `ArtPackCatalog.asset` 직렬화 무결성을 위해 기존 경로/네임스페이스 유지.
2. **Stage 2B — 몬스터·전투 VFX·바이옴 비주얼 레지스트리 통합**:
   - `MonsterVisualRegistry.cs` (188줄): 29종 `MonsterType`의 `MonsterVisualSpec`(AtlasKey, ResourcePath, Pivot, PPU, BaseScale, ShadowOffset/Scale, NativeFacingRight, ProceduralFallback)을 O(1) 정적 배열 테이블 + 0-GC `Sprite[29]` 캐시로 통합. Act 3~4 몬스터(21~28)는 `BattleVfxArtCatalog`와 동일 캐시 인스턴스 공유(`Assert.AreSame` 100% 보장).
   - `MonsterVisualPresetHelper.cs` (`256줄 → 128줄`): 120줄 거대 `switch` 및 `IsOriginalArtFacingRight`를 `MonsterVisualRegistry.GetSpec(type)` O(1) 조회로 단순화.
   - `CustomMonsterSpriteLoader.cs` (`241줄 → 24줄`): `MonsterVisualRegistry` 위임 호환 파사드로 축소.
   - `BattleVfxArtCatalog.cs` (143줄) & `Phase11BArtLoader.cs` (`152줄 → 34줄` 호환 파사드): 20종 Concept C PNG 이관 + 호출처 4곳(`BattleEventManagerView`, `BattleEventVisualHelper`, `Act3Act4CampaignController`, `FieldObjectSpriteHelper`) 전환.
   - `BiomeVisualRegistry.cs` (258줄) & `BiomeArtLoader.cs` (`163줄 → 25줄` 호환 파사드): `ActCount = 4` 고정 배열 제거 → 0-GC `GameActComparer` 기반 `Dictionary<GameAct, BiomeVisualSpec>` 및 동적 `Register()` 지원(Act 5+ 확장 대비) + 호출처 4곳(`BackgroundManager`, `BackgroundSpriteHelper`, `BiomePropSystemView`, `SideScrollBackgroundView`) 전환.
3. **Stage 2C — 프로시저럴 폴백 격리 & 오디오 역할 기반 네이밍**:
   - 프로시저럴 몬스터 폴백 6개 파일(`MonsterSpriteHelper`, `BossSpriteHelper`, `Phase3MonsterSpriteHelper`, `SiegeMonsterSpriteHelper`, `BalthazarSpriteHelper`, `Act3Act4MonsterSpriteHelper`)을 `.meta` GUID 1:1 동반 보존하며 `Assets/src/HappyShoot.View/Assets/ProceduralFallback/`으로 격리 + 순수 `internal` 폴백 메서드 분리로 무한 재귀 원천 차단 + 기존 네임스페이스/`SpriteHelper` API 100% 유지.
   - `ProceduralAmbienceSynthHelper.cs` (396줄) & `BattleAudioEventCoordinator.cs` (112줄) 신설 → 호출처 4곳(`BiomeAmbiencePlayer`, `ProceduralAudioHelper`, `SoundClipCatalogResolver`, `SoundManagerView`) 전환, 기존 `Phase11DAudioSynthHelper.cs` (20줄)·`Phase11DAudioCoordinator.cs` (20줄)는 호환 파사드 유지.
4. **Stage 2D — `Assets/Resources/` 경로 표준화 & 아틀라스·CI 가드레일 동기화**:
   - `.meta` 1:1 동반 이동으로 GUID 100% 보존:
     - `Assets/Resources/Resources` → `Assets/Resources/Drops` (`e30363abb1c6cfa4d8e9432b0b4af8d1`)
     - `Assets/Resources/Vfx/Phase11B` → `Assets/Resources/Vfx/Battle` (`1fd585f0701d6c54eb5d7ada3a1a27f9`)
     - `Assets/Resources/Monsters/DarkNight` → `Assets/Resources/Monsters/DarkKnight` (`248488e692424d94d9cafb213f6e78b4`, `darknight.png` 키 보존)
     - `Assets/Resources/skills` → `Assets/Resources/Skills` (`903dfd98391a15e419e54e7ced6ce931`, Windows NTFS 2단계 `git mv`로 파일시스템+Git 인덱스 대문자 반영)
   - `Assets/Editor/Phase1AssetPipelineTool.cs`: 표준 경로 일괄 갱신 + Phase 9.6 아틀라스 최적화(`Atlas_Monsters`/`Atlas_SkillsVfx` `4096 + Mipmap + TightPacking + Padding 8`) 동기화.
   - `scripts/ci_run_domain_tests.ps1` & `.sh`: **6번째 정적 가드레일**(레거시 비표준 `Resources/` 폴더 및 코드 리터럴 재유입 시 즉시 `FAIL`) 추가.
5. **신규 Stage 2 아키텍처 가드 테스트 (`Stage2AssetRegistryGuardTests.cs`, 5종)**:
   - 29종 몬스터 스펙/0-GC 워밍업 조회/파사드 `Assert.AreSame`, 표준화 4대 경로 전수 GPU-Only 로드 & 대소문자/GUID 보존, `BiomeVisualRegistry` 파사드 정합성, `UnifiedSpriteLoader.ClearAllCaches()` 소유 텍스처 0건 & 재로드, 오디오 역할 기반 헬퍼 검증 (`View` 테스트 `96 → 101`, 총 `495/495 ALL PASS`).
