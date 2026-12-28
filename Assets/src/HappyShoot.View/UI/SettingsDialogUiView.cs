using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using HappyShoot.Domain.Combat;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.Settings;
using HappyShoot.Domain.UI;
using HappyShoot.View.Audio;
using HappyShoot.View.UI.Core;

namespace HappyShoot.View.UI
{
    /// <summary>
    /// Master Settings Dialog mounted on UiLayer.Overlay (subPriority 50, FullBleed Backdrop + SafeArea Content).
    /// Upgraded with Phase 11C/11D 9-Slice Fantasy UI frames, Ambience Volume slider, Ally Skill VFX Opacity control,
    /// and 3-Hero Combat Banter toggle. Zero Blur.
    /// </summary>
    public class SettingsDialogUiView : MonoBehaviour
    {
        private enum SettingsTab
        {
            Gameplay,
            Sound,
            Display
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            , Dev
#endif
        }

        private GameObject _dialogRoot;
        private RectTransform _panelRect;
        private Image _panelImg;
        private SettingsTab _currentTab = SettingsTab.Gameplay;

        private Button _btnTabGameplay;
        private Button _btnTabSound;
        private Button _btnTabDisplay;
        private Image _imgTabGameplay;
        private Image _imgTabSound;
        private Image _imgTabDisplay;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        private Button _btnTabDev;
        private Image _imgTabDev;
        private readonly SettingsDevTabBuilder _devTab = new SettingsDevTabBuilder();
#endif

        private GameObject _panelGameplay;
        private GameObject _panelSound;
        private GameObject _panelDisplay;

        private TMP_Text _txtAutoTargetStatus;
        private TMP_Text _txtShowDamageStatus;
        private TMP_Text _txtTutorialResetStatus;
        private TMP_Text _txtPerfPresetStatus;
        private TMP_Text _txtCombatBanterStatus;

        private TMP_Text _txtMuteStatus;
        private TMP_Text _txtBgmValue;
        private TMP_Text _txtSfxValue;
        private TMP_Text _txtAmbienceValue;

        private TMP_Text _txtUiScaleStatus;
        private TMP_Text _txtSkillVfxOpacityStatus;
        private TMP_Text _txtScreenShakeStatus;
        private TMP_Text _txtHitStopStatus;
        private TMP_Text _txtJuiceIntensityStatus;
        private TMP_Text _txtShockwaveStatus;
        private TMP_Text _txtFullscreenStatus;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        private TMP_Text _txtNotchSimStatus;
#endif

        public bool IsVisible => _dialogRoot != null && _dialogRoot.activeSelf;
        public Image PanelImage => _panelImg;
        public string AmbienceValueDisplay => _txtAmbienceValue != null ? _txtAmbienceValue.text : string.Empty;
        public string SkillVfxOpacityDisplay => _txtSkillVfxOpacityStatus != null ? _txtSkillVfxOpacityStatus.text : string.Empty;
        public string CombatBanterDisplay => _txtCombatBanterStatus != null ? _txtCombatBanterStatus.text : string.Empty;

        private Action _onCloseCallback;
        private Action _onResetTutorialCallback;
        private EventBus _eventBus;
        private bool _tutorialJustReset;

        public void SetResetTutorialCallback(Action callback) => _onResetTutorialCallback = callback;

        public void Initialize(EventBus eventBus = null)
        {
            _eventBus = eventBus;
            BuildUi();
            Hide();
        }

        public void Show(Action onClose = null)
        {
            _onCloseCallback = onClose;
            _tutorialJustReset = false;
            _dialogRoot.SetActive(true);
            RefreshAllValues();
            SwitchTab(SettingsTab.Gameplay);
            UiMotionHelper.TriggerSpringPopIn(_panelRect, 0f, 0.20f);
            _eventBus?.Publish(new PlaySoundEvent(SoundEffectType.UiPopupOpen, 0.55f));
        }

        public void Hide()
        {
            if (_dialogRoot != null) _dialogRoot.SetActive(false);
            _onCloseCallback?.Invoke();
            _onCloseCallback = null;
        }

        private void BuildUi()
        {
            var canvasMgr = UiCanvasManager.EnsureInitialized();
            _dialogRoot = canvasMgr.CreateModalRoot(
                UiLayer.Overlay, "SettingsModalRoot", subPriority: 50,
                backdropColor: new Color(0f, 0f, 0f, 0.78f),
                out var safeRoot,
                clickableBackdrop: true,
                onBackdropClick: Hide);

            // Center Panel (760 x 720) with 9-Slice Fantasy Slate Frame
            var panelGo = new GameObject("SettingsCard", typeof(RectTransform));
            panelGo.transform.SetParent(safeRoot, false);
            _panelRect = panelGo.GetComponent<RectTransform>();
            _panelRect.sizeDelta = new Vector2(760f, 720f);
            _panelRect.anchoredPosition = Vector2.zero;

            _panelImg = panelGo.AddComponent<Image>();
            FantasyUiSkinHelper.ApplySlicedFrame(_panelImg, FantasyUiSkinHelper.PanelSlate, new Color(0.14f, 0.17f, 0.24f, 0.98f));
            var blocker = panelGo.AddComponent<Button>();
            blocker.transition = Selectable.Transition.None;

            UiTextFactory.CreateCentered(
                panelGo.transform, "TitleText",
                UiIconRichText.WithIcon(UiIconRichText.Settings, "게임 환경 설정 (SETTINGS)"),
                30f, new Vector2(0f, 306f), new Vector2(640f, 52f),
                new Color(1.0f, 0.86f, 0.34f, 1f), TextAlignmentOptions.Center, FontStyles.Bold, withOutline: true);

            CreateTabBar(panelGo.transform);
            CreateGameplayTab(panelGo.transform);
            CreateSoundTab(panelGo.transform);
            CreateDisplayTab(panelGo.transform);
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            _devTab.Build(panelGo.transform);
#endif

            // Bottom Close Button
            var closeBtnGo = new GameObject("BtnClose", typeof(RectTransform));
            closeBtnGo.transform.SetParent(panelGo.transform, false);
            var closeBtnRect = closeBtnGo.GetComponent<RectTransform>();
            closeBtnRect.anchoredPosition = new Vector2(0f, -296f);
            closeBtnRect.sizeDelta = new Vector2(300f, 58f);
            var closeImg = closeBtnGo.AddComponent<Image>();
            FantasyUiSkinHelper.ApplySlicedFrame(closeImg, FantasyUiSkinHelper.ButtonBevel, new Color(0.22f, 0.68f, 0.38f, 1f));
            var closeBtn = closeBtnGo.AddComponent<Button>();
            closeBtn.targetGraphic = closeImg;
            closeBtn.onClick.AddListener(Hide);

            UiTextFactory.CreateStretch(
                closeBtnGo.transform, "Label",
                UiIconRichText.WithIcon(UiIconRichText.Save, "설정 저장 & 닫기"),
                23f, Color.white);

            UiTextFactory.CreateCentered(
                panelGo.transform, "VerText",
                HappyShoot.Domain.Common.AppVersion.FullVersionText,
                13f, new Vector2(0f, -338f), new Vector2(600f, 22f),
                new Color(0.55f, 0.65f, 0.78f, 0.75f), TextAlignmentOptions.Center, FontStyles.Normal);
        }

        private void CreateTabBar(Transform parent)
        {
            var tabRoot = new GameObject("TabBar", typeof(RectTransform));
            tabRoot.transform.SetParent(parent, false);
            var tabRect = tabRoot.GetComponent<RectTransform>();
            tabRect.anchoredPosition = new Vector2(0f, 240f);
            tabRect.sizeDelta = new Vector2(680f, 52f);

#if UNITY_EDITOR || DEVELOPMENT_BUILD
            _btnTabGameplay = SettingsDialogUiBuilder.CreateTabButton(tabRoot.transform, UiIconRichText.WithIcon(UiIconRichText.Gamepad, "게임플레이"), -252f, () => SwitchTab(SettingsTab.Gameplay), out _imgTabGameplay, 160f);
            _btnTabSound = SettingsDialogUiBuilder.CreateTabButton(tabRoot.transform, UiIconRichText.WithIcon(UiIconRichText.Music, "사운드"), -84f, () => SwitchTab(SettingsTab.Sound), out _imgTabSound, 160f);
            _btnTabDisplay = SettingsDialogUiBuilder.CreateTabButton(tabRoot.transform, UiIconRichText.WithIcon(UiIconRichText.Display, "디스플레이"), 84f, () => SwitchTab(SettingsTab.Display), out _imgTabDisplay, 160f);
            _btnTabDev = SettingsDialogUiBuilder.CreateTabButton(tabRoot.transform, UiIconRichText.WithIcon(UiIconRichText.Settings, "개발자"), 252f, () => SwitchTab(SettingsTab.Dev), out _imgTabDev, 160f);
#else
            _btnTabGameplay = SettingsDialogUiBuilder.CreateTabButton(tabRoot.transform, UiIconRichText.WithIcon(UiIconRichText.Gamepad, "게임플레이"), -225f, () => SwitchTab(SettingsTab.Gameplay), out _imgTabGameplay);
            _btnTabSound = SettingsDialogUiBuilder.CreateTabButton(tabRoot.transform, UiIconRichText.WithIcon(UiIconRichText.Music, "사운드"), 0f, () => SwitchTab(SettingsTab.Sound), out _imgTabSound);
            _btnTabDisplay = SettingsDialogUiBuilder.CreateTabButton(tabRoot.transform, UiIconRichText.WithIcon(UiIconRichText.Display, "디스플레이"), 225f, () => SwitchTab(SettingsTab.Display), out _imgTabDisplay);
#endif
        }

        private void SwitchTab(SettingsTab tab)
        {
            _currentTab = tab;
            _panelGameplay.SetActive(tab == SettingsTab.Gameplay);
            _panelSound.SetActive(tab == SettingsTab.Sound);
            _panelDisplay.SetActive(tab == SettingsTab.Display);
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (_devTab.PanelObject != null) _devTab.PanelObject.SetActive(tab == SettingsTab.Dev);
#endif

            Color activeColor = new Color(0.32f, 0.50f, 0.78f, 1f);
            Color inactiveColor = new Color(0.18f, 0.22f, 0.30f, 1f);

            _imgTabGameplay.color = (tab == SettingsTab.Gameplay) ? activeColor : inactiveColor;
            _imgTabSound.color = (tab == SettingsTab.Sound) ? activeColor : inactiveColor;
            _imgTabDisplay.color = (tab == SettingsTab.Display) ? activeColor : inactiveColor;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (_imgTabDev != null) _imgTabDev.color = (tab == SettingsTab.Dev) ? new Color(0.68f, 0.42f, 0.16f, 1f) : inactiveColor;
#endif
        }

        private void CreateGameplayTab(Transform parent)
        {
            _panelGameplay = new GameObject("PanelGameplay", typeof(RectTransform));
            _panelGameplay.transform.SetParent(parent, false);
            var rect = _panelGameplay.GetComponent<RectTransform>();
            rect.anchoredPosition = new Vector2(0f, -14f);
            rect.sizeDelta = new Vector2(680f, 430f);

            SettingsDialogUiBuilder.CreateOptionRow(_panelGameplay.transform, UiIconRichText.WithIcon(UiIconRichText.Crit, "기본스킬 자동 타겟팅"), 160f,
                "ON: 가까운 적 자동 조준 / OFF: 마우스 방향 직접 사격",
                out _txtAutoTargetStatus, () =>
                {
                    GameSettings.SetAutoTargeting(!GameSettings.AutoTargeting);
                    RefreshAllValues();
                }, rowHeight: 64f);

            SettingsDialogUiBuilder.CreateOptionRow(_panelGameplay.transform, UiIconRichText.WithIcon(UiIconRichText.Explosion, "데미지 텍스트 표시"), 84f,
                "타격 시 수치 플로팅 텍스트 렌더링 여부",
                out _txtShowDamageStatus, () =>
                {
                    GameSettings.SetShowDamageText(!GameSettings.ShowDamageText);
                    RefreshAllValues();
                }, rowHeight: 64f);

            SettingsDialogUiBuilder.CreateOptionRow(_panelGameplay.transform, UiIconRichText.WithIcon(UiIconRichText.Party, "3영웅 전투 대사 (Banter)"), 8f,
                "교대·보스·피버·원소 반응 시 영웅 말풍선 대사 출력",
                out _txtCombatBanterStatus, () =>
                {
                    GameSettings.SetCombatBanterEnabled(!GameSettings.CombatBanterEnabled);
                    RefreshAllValues();
                }, rowHeight: 64f);

            SettingsDialogUiBuilder.CreateOptionRow(_panelGameplay.transform, UiIconRichText.WithIcon(UiIconRichText.Info, "30초 온보딩 튜토리얼"), -68f,
                "초기화 후 다음 게임 시작 시 4단계 가이드를 다시 표시합니다",
                out _txtTutorialResetStatus, () =>
                {
                    _onResetTutorialCallback?.Invoke();
                    _tutorialJustReset = true;
                    RefreshAllValues();
                }, rowHeight: 64f);

            SettingsDialogUiBuilder.CreateOptionRow(_panelGameplay.transform, UiIconRichText.WithIcon(UiIconRichText.Lightning, "성능 / 연출 프리셋"), -144f,
                "쾌적(최고 프레임) / 밸런스(권장) / 풀연출(최대 타격감)",
                out _txtPerfPresetStatus, () =>
                {
                    int next = (GameSettings.PerformancePreset + 1) % 3;
                    GameSettings.SetPerformancePreset(next);
                    GameSettings.ApplyPerformancePresetToRuntime(next, GameJuiceRuntime.ActiveConfig, CharacterMotionRuntime.ActiveConfig);
                    GameSettings.SetHitStopEnabled(next > 0);
                    GameSettings.SetShockwaveEnabled(next > 0);
                    GameSettings.SetGameJuiceIntensity(next);
                    RefreshAllValues();
                }, rowHeight: 64f);
        }

        private void CreateSoundTab(Transform parent)
        {
            _panelSound = new GameObject("PanelSound", typeof(RectTransform));
            _panelSound.transform.SetParent(parent, false);
            var rect = _panelSound.GetComponent<RectTransform>();
            rect.anchoredPosition = new Vector2(0f, -14f);
            rect.sizeDelta = new Vector2(680f, 430f);

            SettingsDialogUiBuilder.CreateOptionRow(_panelSound.transform, UiIconRichText.WithIcon(UiIconRichText.SoundOff, "전체 음소거 (Mute)"), 144f,
                "모든 사운드, 앰비언스 및 BGM 즉시 음소거",
                out _txtMuteStatus, () =>
                {
                    GameSettings.SetMuted(!GameSettings.IsMuted);
                    RefreshAllValues();
                }, rowHeight: 68f);

            SettingsDialogUiBuilder.CreateSliderRow(_panelSound.transform, UiIconRichText.WithIcon(UiIconRichText.Music, "배경음악 (BGM)"), 58f, out _txtBgmValue,
                onMinus: () => { GameSettings.SetBgmVolume(GameSettings.BgmVolume - 0.1f); RefreshAllValues(); },
                onPlus: () => { GameSettings.SetBgmVolume(GameSettings.BgmVolume + 0.1f); RefreshAllValues(); }, rowHeight: 68f);

            SettingsDialogUiBuilder.CreateSliderRow(_panelSound.transform, UiIconRichText.WithIcon(UiIconRichText.Sword, "효과음 (SFX)"), -28f, out _txtSfxValue,
                onMinus: () => { GameSettings.SetSfxVolume(GameSettings.SfxVolume - 0.1f); RefreshAllValues(); },
                onPlus: () => { GameSettings.SetSfxVolume(GameSettings.SfxVolume + 0.1f); RefreshAllValues(); }, rowHeight: 68f);

            SettingsDialogUiBuilder.CreateSliderRow(_panelSound.transform, UiIconRichText.WithIcon(UiIconRichText.Portal, "환경음 (Ambience)"), -114f, out _txtAmbienceValue,
                onMinus: () => { GameSettings.SetAmbienceVolume(GameSettings.AmbienceVolume - 0.1f); RefreshAllValues(); },
                onPlus: () => { GameSettings.SetAmbienceVolume(GameSettings.AmbienceVolume + 0.1f); RefreshAllValues(); }, rowHeight: 68f);
        }

        private void CreateDisplayTab(Transform parent)
        {
            _panelDisplay = new GameObject("PanelDisplay", typeof(RectTransform));
            _panelDisplay.transform.SetParent(parent, false);
            var rect = _panelDisplay.GetComponent<RectTransform>();
            rect.anchoredPosition = new Vector2(0f, -14f);
            rect.sizeDelta = new Vector2(680f, 440f);

            SettingsDialogUiBuilder.CreateOptionRow(_panelDisplay.transform, UiIconRichText.WithIcon(UiIconRichText.Display, "UI 크기 조절"), 186f,
                "80% ~ 200% (모바일 권장 120~160%)",
                out _txtUiScaleStatus, () =>
                {
                    float cur = GameSettings.UiScale;
                    float next = (cur < 0.95f) ? 1.0f : (cur < 1.15f) ? 1.20f : (cur < 1.35f) ? 1.40f : (cur < 1.55f) ? 1.60f : (cur < 1.75f) ? 1.80f : (cur < 1.95f) ? 2.00f : 0.80f;
                    GameSettings.SetUiScale(next);
                    RefreshAllValues();
                }, rowHeight: 48f);

            SettingsDialogUiBuilder.CreateOptionRow(_panelDisplay.transform, UiIconRichText.WithIcon(UiIconRichText.Star, "아군 스킬 투명도 (Skill VFX)"), 132f,
                "아군 대형 스킬만 투명화 · 적 공격/장판은 100% 유지",
                out _txtSkillVfxOpacityStatus, () =>
                {
                    float cur = GameSettings.SkillVfxOpacity;
                    float next = cur > 0.90f ? 0.80f : (cur > 0.70f ? 0.60f : (cur > 0.50f ? 0.40f : (cur > 0.30f ? 0.20f : 1.00f)));
                    GameSettings.SetSkillVfxOpacity(next);
                    RefreshAllValues();
                }, rowHeight: 48f);

            SettingsDialogUiBuilder.CreateOptionRow(_panelDisplay.transform, UiIconRichText.WithIcon(UiIconRichText.Explosion, "타격감 강도 (Game Juice)"), 78f,
                "넉백·진동·히트스톱·쇼크웨이브 전체 강도 (낮음 / 표준 / 강함)",
                out _txtJuiceIntensityStatus, () =>
                {
                    GameSettings.SetGameJuiceIntensity((GameSettings.GameJuiceIntensity + 1) % 3);
                    RefreshAllValues();
                }, rowHeight: 48f);

            SettingsDialogUiBuilder.CreateOptionRow(_panelDisplay.transform, UiIconRichText.WithIcon(UiIconRichText.Shake, "화면 진동 (Screen Shake)"), 24f,
                "폭발 및 강타 시 타격감 화면 흔들림 효과",
                out _txtScreenShakeStatus, () =>
                {
                    GameSettings.SetScreenShake(!GameSettings.ScreenShake);
                    RefreshAllValues();
                }, rowHeight: 48f);

            SettingsDialogUiBuilder.CreateOptionRow(_panelDisplay.transform, UiIconRichText.WithIcon(UiIconRichText.Lightning, "타격 히트스톱 (Hit-Stop)"), -30f,
                "치명타·궁극기·보스 처치 시 찰나의 역경직 & 슬로모션",
                out _txtHitStopStatus, () =>
                {
                    GameSettings.SetHitStopEnabled(!GameSettings.HitStopEnabled);
                    RefreshAllValues();
                }, rowHeight: 48f);

            SettingsDialogUiBuilder.CreateOptionRow(_panelDisplay.transform, UiIconRichText.WithIcon(UiIconRichText.Crit, "쇼크웨이브 왜곡 (Shockwave)"), -84f,
                "강타·폭발·보스 처치 시 원형 충격파 화면 일렁임 (Zero-Blur)",
                out _txtShockwaveStatus, () =>
                {
                    GameSettings.SetShockwaveEnabled(!GameSettings.ShockwaveEnabled);
                    RefreshAllValues();
                }, rowHeight: 48f);

            SettingsDialogUiBuilder.CreateOptionRow(_panelDisplay.transform, UiIconRichText.WithIcon(UiIconRichText.Display, "화면 모드 (Display)"), -138f,
                "전체화면 모드 및 창모드 전환",
                out _txtFullscreenStatus, () =>
                {
                    GameSettings.SetFullscreen(!GameSettings.IsFullscreen);
                    RefreshAllValues();
                }, rowHeight: 48f);

#if UNITY_EDITOR || DEVELOPMENT_BUILD
            SettingsDialogUiBuilder.CreateOptionRow(_panelDisplay.transform, UiIconRichText.WithIcon(UiIconRichText.Warning, "노치 SafeArea 시뮬레이터"), -192f,
                "PC에서 모바일 노치·펀치홀 여백을 즉시 프리뷰합니다",
                out _txtNotchSimStatus, () =>
                {
                    int next = ((int)SafeAreaFitter.SimulatedPreset + 1) % 3;
                    SafeAreaFitter.SimulatedPreset = (SafeAreaSimPreset)next;
                    RefreshAllValues();
                }, rowHeight: 46f);
#endif
        }

        public void RefreshAllValues()
        {
            string onTag = UiIconRichText.Tag(UiIconRichText.Check);
            string offTag = UiIconRichText.Tag(UiIconRichText.Cross);

            if (_txtAutoTargetStatus != null)
            {
                _txtAutoTargetStatus.text = GameSettings.AutoTargeting ? $"{onTag} 자동 (ON)" : $"{UiIconRichText.Tag(UiIconRichText.Crit)} 마우스 (OFF)";
                _txtAutoTargetStatus.color = GameSettings.AutoTargeting ? new Color(0.4f, 1f, 0.5f) : new Color(0.5f, 0.8f, 1f);
            }

            if (_txtShowDamageStatus != null)
            {
                _txtShowDamageStatus.text = GameSettings.ShowDamageText ? $"{onTag} 켜짐 (ON)" : $"{offTag} 꺼짐 (OFF)";
                _txtShowDamageStatus.color = GameSettings.ShowDamageText ? new Color(0.4f, 1f, 0.5f) : new Color(1f, 0.5f, 0.5f);
            }

            if (_txtCombatBanterStatus != null)
            {
                _txtCombatBanterStatus.text = GameSettings.CombatBanterEnabled ? $"{onTag} 켜짐 (ON)" : $"{offTag} 꺼짐 (OFF)";
                _txtCombatBanterStatus.color = GameSettings.CombatBanterEnabled ? new Color(0.4f, 1f, 0.5f) : new Color(1f, 0.5f, 0.5f);
            }

            if (_txtTutorialResetStatus != null)
            {
                _txtTutorialResetStatus.text = _tutorialJustReset ? $"{onTag} 초기화 완료" : $"{UiIconRichText.Tag(UiIconRichText.Restart)} 다시 보기";
                _txtTutorialResetStatus.color = _tutorialJustReset ? new Color(0.4f, 1f, 0.5f) : new Color(1f, 0.90f, 0.45f);
            }

            if (_txtPerfPresetStatus != null)
            {
                int p = GameSettings.PerformancePreset;
                _txtPerfPresetStatus.text = p == 0
                    ? $"{UiIconRichText.Tag(UiIconRichText.Lightning)} 쾌적 (최고 성능)"
                    : (p >= 2 ? $"{UiIconRichText.Tag(UiIconRichText.Explosion)} 풀연출 (최대)" : $"{UiIconRichText.Tag(UiIconRichText.Check)} 밸런스 (권장)");
                _txtPerfPresetStatus.color = p == 0 ? new Color(0.45f, 0.92f, 1f) : (p >= 2 ? new Color(1f, 0.72f, 0.30f) : new Color(0.4f, 1f, 0.5f));
            }

            if (_txtMuteStatus != null)
            {
                _txtMuteStatus.text = GameSettings.IsMuted ? $"{UiIconRichText.Tag(UiIconRichText.SoundOff)} 음소거 ON" : $"{UiIconRichText.Tag(UiIconRichText.SoundOn)} 소리 켬";
                _txtMuteStatus.color = GameSettings.IsMuted ? new Color(1f, 0.5f, 0.5f) : new Color(0.4f, 1f, 0.5f);
            }

            if (_txtBgmValue != null) _txtBgmValue.text = $"{Mathf.RoundToInt(GameSettings.BgmVolume * 100)}%";
            if (_txtSfxValue != null) _txtSfxValue.text = $"{Mathf.RoundToInt(GameSettings.SfxVolume * 100)}%";
            if (_txtAmbienceValue != null) _txtAmbienceValue.text = $"{Mathf.RoundToInt(GameSettings.AmbienceVolume * 100)}%";
            if (_txtUiScaleStatus != null) _txtUiScaleStatus.text = $"{Mathf.RoundToInt(GameSettings.UiScale * 100)}%";
            if (_txtSkillVfxOpacityStatus != null)
            {
                int pct = Mathf.RoundToInt(GameSettings.SkillVfxOpacity * 100f);
                _txtSkillVfxOpacityStatus.text = $"{pct}%";
                _txtSkillVfxOpacityStatus.color = pct <= 40 ? new Color(0.45f, 0.92f, 1f) : (pct >= 100 ? new Color(0.4f, 1f, 0.5f) : new Color(1f, 0.88f, 0.40f));
            }

            if (_txtScreenShakeStatus != null)
            {
                _txtScreenShakeStatus.text = GameSettings.ScreenShake ? $"{onTag} 켜짐 (ON)" : $"{offTag} 꺼짐 (OFF)";
                _txtScreenShakeStatus.color = GameSettings.ScreenShake ? new Color(0.4f, 1f, 0.5f) : new Color(1f, 0.5f, 0.5f);
            }

            if (_txtHitStopStatus != null)
            {
                _txtHitStopStatus.text = GameSettings.HitStopEnabled ? $"{onTag} 켜짐 (ON)" : $"{offTag} 꺼짐 (OFF)";
                _txtHitStopStatus.color = GameSettings.HitStopEnabled ? new Color(0.4f, 1f, 0.5f) : new Color(1f, 0.5f, 0.5f);
            }

            if (_txtJuiceIntensityStatus != null)
            {
                int lvl = GameSettings.GameJuiceIntensity;
                _txtJuiceIntensityStatus.text = lvl == 0 ? "낮음 (55%)" : (lvl >= 2 ? "강함 (145%)" : "표준 (100%)");
                _txtJuiceIntensityStatus.color = lvl == 0 ? new Color(0.65f, 0.85f, 1f) : (lvl >= 2 ? new Color(1f, 0.72f, 0.30f) : new Color(0.4f, 1f, 0.5f));
            }

            if (_txtShockwaveStatus != null)
            {
                _txtShockwaveStatus.text = GameSettings.ShockwaveEnabled ? $"{onTag} 켜짐 (ON)" : $"{offTag} 꺼짐 (OFF)";
                _txtShockwaveStatus.color = GameSettings.ShockwaveEnabled ? new Color(0.4f, 1f, 0.5f) : new Color(1f, 0.5f, 0.5f);
            }

            if (_txtFullscreenStatus != null)
            {
                _txtFullscreenStatus.text = GameSettings.IsFullscreen
                    ? $"{UiIconRichText.Tag(UiIconRichText.Display)} 전체화면"
                    : $"{UiIconRichText.Tag(UiIconRichText.Display)} 창모드";
            }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (_txtNotchSimStatus != null)
            {
                _txtNotchSimStatus.text = SafeAreaFitter.GetPresetDisplayName(SafeAreaFitter.SimulatedPreset);
                _txtNotchSimStatus.color = SafeAreaFitter.SimulatedPreset == SafeAreaSimPreset.None
                    ? new Color(0.8f, 0.85f, 0.92f)
                    : new Color(0.35f, 0.95f, 1.0f);
            }
            _devTab.RefreshValues();
#endif
        }
    }
}
