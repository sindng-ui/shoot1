# 🖥️ HappyShoot View UI, HUD & Sandbox Map (`VIEW_UI_AND_SANDBOX_MAP`)

> [← 전체 지도 (`APP_MAP.md`)](../../APP_MAP.md) · 관련 맵: [View Core & Modes](VIEW_CORE_AND_MODES_MAP.md) · [Domain Meta](DOMAIN_META_MAP.md) · [View VFX & Assets](VIEW_VFX_AUDIO_ASSETS_MAP.md)

> **경로**: `Assets/src/HappyShoot.View/{UI,Config,SkillTree,Forge,Shop,Chests}`  
> **범위**: UI 코어(4계층 Canvas/9-Slice/TMP/F3 텔레메트리) · 인게임 HUD · 모달/성좌/대장간/상점 · 전투 샌드박스 실시간 튜닝  
> **원칙**: **Zero-Blur UI**, 0-GC `TMP_Text.SetText` / `UiZeroGcFormatHelper`, GPU 전용 9-Slice 스킨, `UiLayer` 4계층 정렬

---

## 1. UI Core (`UI/Core/` & `UI/PerformanceDiagnosticsHudView.cs`)

| 파일명 | 요약 |
| :--- | :--- |
| `UI/Core/UiCanvasManager.cs` | 4계층 `ScreenSpaceOverlay` Canvas(`Hud`/`Popup`/`Overlay`/`System`), `FullBleed` vs `SafeArea`, 노치 가이드 |
| `UI/Core/SafeAreaFitter.cs`, `InputDevicePromptHelper.cs` | 0-GC `Screen.safeArea` 피터 & PC↔모바일 입력 프롬프트 자동 전환 |
| `UI/Core/UiTextFactory.cs`, `Utils/FontHelper.cs`, `UiIconCatalogAsset.cs`, `UiIconProvider.cs`, `UiIconRichText.cs` | `HappyShootKR_SDF` + 52종 스프라이트 아이콘 인라인 `<sprite>` 리치텍스트 |
| `UI/Core/FantasyUiSkinHelper.cs`, `HubUiSkinHelper.cs` | GPU 전용(`isReadable=false`) 9-Slice 판타지 스킨 7종 + 허브 전용 스킨 4종 |
| `UI/Core/UiMotionHelper.cs`, `HpBarDamageTrailView.cs`, `ScreenTransitionView.cs` | `unscaledDeltaTime` 스프링/카드 쉬머, HP 지연 데미지 트레일, Zero-Blur 리빌 페이드 |
| `UI/Core/UiZeroGcFormatHelper.cs`, `NonDrawingGraphic.cs` | 사전 캐시 정수/실수 포맷 & 0-Overdraw 투명 터치존 |
| `UI/PerformanceDiagnosticsHudView.cs` | **Dev/Editor `F3` 진단 HUD**: FPS/Peak ms, Draw/Batch/SetPass(`ProfilerRecorder`), GC Heap, 엔티티, `Flow` 모드/전환수, **Stage 5 보너스 B `Fields: C/Z/R/G` 0-GC 스킬 필드 텔레메트리** |

---

## 2. In-Game HUD, Overlays & Mobile Touch

| 파일명 | 요약 |
| :--- | :--- |
| `UI/InGameHudView.cs`, `InGameHudBuilder.cs`, `InGameSlotBuilder.cs`, `Utils/HudSpriteHelper.cs` | 하단 3단 EXP/스킬/HP 바 + 좌측 6슬롯 패시브(Nested Sub-Canvas, 0-GC 이벤트 구동) |
| `UI/InGameGemCounterHudView.cs`, `PartyHudView.cs`, `PlayerDamageVignetteView.cs` | 재화/킬 카운터, 3영웅 초상화 교대/역할 뱃지 HUD, 피격/저체력 비네트(유휴 Overdraw 0%) |
| `LevelDesign/Phase10HudOverlayView.cs`, `UI/OffscreenIndicatorOverlayView.cs`, `BossHealthBarView.cs`, `BossIntroBannerView.cs`, `BattleBannerNotificationView.cs` | 피버(**18s 냉각 스틸블루 바 포함**)/버프/3성물/현상금, 0-GC 6슬롯 방향 화살표(**Priority #0 차원문 보라색 맥동 포인터 `WorldPositionProvider` 추가**), 보스 HP/브레이크 바·처형 컷인, 시네마틱 1줄 배너 |
| `UI/AimReticleView.cs`, `Utils/ReticleSpriteHelper.cs`, `OnboardingTutorialUiView.cs`, `CompanionTacticsButtonView.cs` | 조준선, 30초 비차단 튜토리얼 카드, 원터치(`[T]`) 전술 전환 버튼 |
| `UI/TouchJoystickView.cs`, `Utils/TouchJoystickSpriteHelper.cs`, `MobileDashTouchZoneView.cs`, `MobilePauseButtonView.cs` | 플로팅 가상 조이스틱, 우측 45% 대시/점프 터치존, 모바일 일시정지 버튼 |

---

## 3. Modals, Meta, Skill Tree & Magic Forge

| 영역 | 파일명 | 요약 |
| :--- | :--- | :--- |
| **전투 팝업** | `UI/LevelUpUiView.cs`, `LevelUpCardViewBuilder.cs`, `EvolutionPopupView.cs`, `Chests/TreasureChestView.cs`, `TreasureChestManagerView.cs`, `TreasureChestPopupView.cs`, `LevelDesign/StrategicEventUiView.cs`, `UI/EndlessMutatorDraftUiView.cs`, `UI/CampfireIntermissionUiView.cs` | 3지선다 4단계 카드, 진화 배너, 잭팟 상자 + **Phase 18 방랑 상인/피의 계약 모달 · 무한 5웨이브 변이 3택 1 모달 · 🏕️ 연속 출격 15초 중간 야영지 정비소(전원 비-싱글톤 Zero-Blur)** |
| **데미지 텍스트** | `UI/DamageTextView.cs`, `DamageColorPalette.cs`, `Utils/DamageFontHelper.cs`, `DamageNumberCache.cs` | World-Space TMP(`HappyShootDamage_SDF`) + 0~3000 캐시 0-GC |
| **메뉴/결과/도감/챌린지** | `UI/PauseMenuUiView.cs`, `UI/CodexUiView.cs`, `UI/CodexTabContentBuilder.cs`, `UI/SeededChallengeUiView.cs`, `SettingsDialogUiView.cs`, `SettingsDialogUiBuilder.cs`, `SettingsDevTabBuilder.cs`, `StageVictoryUiView.cs`, `GameOverResultUiView.cs`, `DamageMeterPanelView.cs`, `CompanionUnlockPopupView.cs`, `AchievementToastView.cs`, `AchievementDialogUiView.cs` | 0-리로드 성역 귀환·**일시정지 창 오픈 시 스킬 가속/실효 쿨감(상한 62%)/시전 배속 요약 배지(Zero-Blur)**·도감 버튼, Phase 19 진화/몬스터/성물 3탭 도감·일일/주간/커스텀 시드 챌린지 UI, 9-Slice 4탭 설정, 결과창 딜 미터기, 도전과제 15종 |
| **성좌/대장간/상점** | `SkillTree/*` (`UiView`, `NodeView`, `LayoutHelper`, `BackgroundHelper`, `SpriteHelper`, `ExchangePopupView`, `GemSpriteHelper`, `JsonSkillTreeStorage`), `Forge/*` (`MagicForgeUiView`, `RuneInscriptionTabView`, `ForgeSpriteHelper`, `JsonForgeStorage`), `Shop/MetaShopUiView.cs` | 3클래스 54노드 비전 성좌·보석 교환소, 12종 룬 인스크립션(Lv.10 + **Phase 19 ★+1~+5 초월 강화 UI**), 원정대 공용 강화 8종 |
| **출격/프리뷰** | `UI/MainMenuLaunchTarget.cs`, `StartSkillSelectorView.cs`, `MainMenuHeroPreviewAnimator.cs`, `Utils/RewardIconHelper.cs` | 출격 목적지 enum, **Phase 15 전 클래스(전사 3/궁수 3/마법사 4) 풀링 시작 스킬 선택기(`SetActiveHeroClass`, Zero-Blur 9-Slice)**, 영웅 초상화 프리뷰, `solar_wheel` 아이콘 포함 보상 아이콘 캐시 |

---

## 4. Combat Sandbox, Live Tuning & Config

| 파일명 | 요약 |
| :--- | :--- |
| `Config/SkillConfigRepository.cs`, `UnityPlayerPrefsSettingsStorage.cs` | **SSOT 단일 경로** `Assets/Resources/Config/skill_configs.json` + `persistentDataPath`/`PlayerPrefs` 백업 |
| `UI/SkillTuningUiView.cs`, `SkillTuningToolbarHelper.cs`, `SkillTuningUiBuilder.cs`, `SkillTuningMonsterTabBuilder.cs` | 6대 카테고리 + **Stage 4 보너스 A 전 29종+차원의 핵 3페이지 몬스터 탭** |
| `UI/SkillTuning*Configurator.cs` (10종) | `Row`, `MonsterRow`(`Overrides`), `Wizard`, `MagicHitEffect`, `Companion`, `CharacterScale`, `UiScale`, `Magnet`, `Passive`, `GameJuice`(4프리셋+23옵션), `MotionLab`(8방향+29옵션), `WizardStaff`(8방향 정밀) |
| `UI/SkillTuningSliderFactory.cs`, `SkillTuningResetController.cs`, `SkillTuningPersistenceHelper.cs`, `SkillTuningMemoryCache.cs` | 양방향 슬라이더+입력창, 4항목 선택 초기화, 파일 저장/로드, L1~L5 메모리 캐시 |
| `UI/SkillLiveApplier.cs`, `SkillLiveEvolutionApplier.cs` | **Stage 5**: `SkillIds` + `HeroClassCatalog` 기반 스탯 정합성 + `SkillZoneLiveTuningEvent` 이벤트 디커플링 |
| `UI/DevSkillSelectorUiView.cs`, `DevCheatButtonHelper.cs` | Editor/Dev 전용 콘솔(진화/패시브/보석/페이즈 점프/아케인 코어·공성몹 소환) |
