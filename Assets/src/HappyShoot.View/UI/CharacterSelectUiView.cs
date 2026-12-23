using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using HappyShoot.Domain.Achievements;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Progression;
using HappyShoot.Domain.Save;
using HappyShoot.View.SkillTree;
using HappyShoot.View.UI.Core;
using HappyShoot.View.Utils;

namespace HappyShoot.View.UI
{
    /// <summary>
    /// 3-Hero Expedition Main Menu mounted on UiLayer.Popup (subPriority 40, FullBleed Backdrop + SafeArea Content).
    /// Uses TextMeshProUGUI and crisp Fantasy UI sprite icons with zero raw emojis.
    /// </summary>
    public class CharacterSelectUiView : MonoBehaviour
    {
        private GameObject _panelRoot;
        private RectTransform _safeContentRoot;
        private Action<CharacterClassType, bool, bool, int, string> _onSelectedCallback;
        private StartSkillSelectorView _startSkillSelector;
        private SettingsDialogUiView _settingsDialog;
        private SkillTreeUiView _skillTreeUiView;
        private bool _isDevMode = false;
        private bool _isSkillTestMode = false;
        private int _startPhase = 1;
        private TMP_Text _devModeBtnText;
        private Image _devModeBtnImg;
        private TMP_Text _skillTestBtnText;
        private Image _skillTestBtnImg;
        private GameObject _phaseBtnGo;
        private TMP_Text _phaseBtnText;

        private Action _onMagicForgeCallback;
        private Action _onMetaShopCallback;
        private SkillTreeManager _skillTreeManager;
        private CharacterClassType _selectedStartingLeader = CharacterClassType.Wizard;
        private TMP_Text _leaderBannerText;
        private Button _skillTreeBtn;
        private Image _skillTreeBtnImg;
        private TMP_Text _skillTreeBtnText;
        private readonly MainMenuActSelectorHelper _actSelector = new MainMenuActSelectorHelper();
        private UnifiedSaveManager _saveManager;
        private AchievementManager _achievementManager;
        private Action _onAchievementsCallback;
        private MainMenuHeroPreviewAnimator _wizardPreviewAnim;

        public void SetSettingsDialog(SettingsDialogUiView dialog) { _settingsDialog = dialog; }
        public void SetSkillTreeUiView(SkillTreeUiView treeView) { _skillTreeUiView = treeView; }
        public void SetSkillTreeManager(SkillTreeManager manager) { _skillTreeManager = manager; }
        public void SetMagicForgeCallback(Action callback) { _onMagicForgeCallback = callback; }
        public void SetMetaShopCallback(Action callback) { _onMetaShopCallback = callback; }

        public void ConfigurePhase5(UnifiedSaveManager saveMgr, AchievementManager achMgr, Action onAchievements)
        {
            _saveManager = saveMgr;
            _achievementManager = achMgr;
            _onAchievementsCallback = onAchievements;
            RefreshPhase5Selector();
        }

        public void RefreshPhase5Selector() => _actSelector.RefreshStates(_saveManager, _achievementManager, _isDevMode);

        public void SetSelectedStartingLeader(CharacterClassType classType)
        {
            _selectedStartingLeader = classType;
            if (classType == CharacterClassType.Wizard) _wizardPreviewAnim?.TriggerHappyBounce();
            RefreshLeaderBanner();
        }

        public void Initialize(Action<CharacterClassType, bool, bool, int, string> onSelectedCallback)
        {
            _onSelectedCallback = onSelectedCallback;
            EnsureUiElements();
            ApplyUiScale();
            SkillTuningUiScaleConfigurator.OnUiScaleConfigChanged += ApplyUiScale;
            ShowSelectScreen();
        }

        public void Initialize(Action<CharacterClassType, bool, bool, int> onSelectedCallback) =>
            Initialize((c, d, t, p, s) => onSelectedCallback?.Invoke(c, d, t, p));
        public void Initialize(Action<CharacterClassType, bool, bool> onSelectedCallback) =>
            Initialize((c, d, t, p, s) => onSelectedCallback?.Invoke(c, d, t));
        public void Initialize(Action<CharacterClassType, bool> onSelectedCallback) =>
            Initialize((c, d, t, p, s) => onSelectedCallback?.Invoke(c, d));
        public void Initialize(Action<CharacterClassType> onSelectedCallback) =>
            Initialize((c, d, t, p, s) => onSelectedCallback?.Invoke(c));

        public void ShowSelectScreen()
        {
            if (_panelRoot != null)
            {
                _panelRoot.SetActive(true);
                RefreshSkillTreeButtonState();
                RefreshPhase5Selector();
                TimeScaleManager.PushPause("title_menu");
            }
        }

        public void HideSelectScreen()
        {
            if (_panelRoot != null)
            {
                _panelRoot.SetActive(false);
                TimeScaleManager.PopPause("title_menu");
            }
        }

        private void StartGame()
        {
            PlayerPrefs.SetInt("SelectedHeroClass", (int)_selectedStartingLeader);
            PlayerPrefs.Save();
            HideSelectScreen();

            string startSkillId = _startSkillSelector != null ? _startSkillSelector.SelectedSkillId : "fireball";
            int targetPhase = _actSelector.SelectedTarget switch
            {
                MainMenuLaunchTarget.Act2 => 4,
                MainMenuLaunchTarget.Act3 => 5,
                MainMenuLaunchTarget.Act4 => 6,
                MainMenuLaunchTarget.Endless => 7,
                _ => _startPhase
            };
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            _onSelectedCallback?.Invoke(_selectedStartingLeader, _isDevMode, _isSkillTestMode, targetPhase, startSkillId);
#else
            int releasePhase = targetPhase >= 4 ? targetPhase : 1;
            _onSelectedCallback?.Invoke(_selectedStartingLeader, false, false, releasePhase, startSkillId);
#endif
        }

        private void StartAct2Game()
        {
            _startPhase = 4;
            _actSelector.SelectTarget(MainMenuLaunchTarget.Act2);
            StartGame();
        }

        private void OpenMagicForge()
        {
            _onMagicForgeCallback?.Invoke();
        }

        private void ToggleDevMode()
        {
            _isDevMode = !_isDevMode;
            if (_devModeBtnText != null)
                _devModeBtnText.text = UiIconRichText.WithIcon(UiIconRichText.Settings, _isDevMode ? "개발자 모드: ON" : "개발자 모드: OFF");
            if (_devModeBtnImg != null)
                _devModeBtnImg.color = _isDevMode ? new Color(0.85f, 0.45f, 0.15f, 1f) : new Color(0.25f, 0.28f, 0.35f, 0.95f);
            if (_phaseBtnGo != null)
                _phaseBtnGo.SetActive(_isDevMode);
            RefreshPhase5Selector();
        }

        private void ToggleStartPhase()
        {
            _startPhase = _startPhase switch { 1 => 2, 2 => 3, 3 => 4, _ => 1 };
            if (_phaseBtnText != null)
            {
                _phaseBtnText.text = _startPhase switch
                {
                    2 => UiIconRichText.WithIcon(UiIconRichText.Play, "시작: Phase 2 (독거미/흑기사)"),
                    3 => UiIconRichText.WithIcon(UiIconRichText.Play, "시작: Phase 3 (망령/3보스)"),
                    4 => UiIconRichText.WithIcon(UiIconRichText.Bastion, "시작: Act 2 (120s 요새 수호)"),
                    _ => UiIconRichText.WithIcon(UiIconRichText.Play, "시작: Phase 1 (기본 슬라임)")
                };
            }
        }

        private void ToggleSkillTestMode()
        {
            _isSkillTestMode = !_isSkillTestMode;
            if (_skillTestBtnText != null)
                _skillTestBtnText.text = UiIconRichText.WithIcon(UiIconRichText.Settings, _isSkillTestMode ? "밸런스 샌드박스: ON" : "밸런스 샌드박스: OFF");
            if (_skillTestBtnImg != null)
                _skillTestBtnImg.color = _isSkillTestMode ? new Color(0.20f, 0.75f, 0.45f, 1f) : new Color(0.18f, 0.26f, 0.32f, 0.95f);
        }

        private void QuitGame()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private void EnsureUiElements()
        {
            if (_panelRoot != null) return;

            var canvasMgr = UiCanvasManager.EnsureInitialized();
            _panelRoot = canvasMgr.CreateModalRoot(
                UiLayer.Popup, "WizardMainMenuPanel", subPriority: 40,
                backdropColor: new Color(0.04f, 0.05f, 0.10f, 0.97f),
                out _safeContentRoot);

            BuildTitleSection();
            BuildWizardPreview();
            CompanionSelectPreviewHelper.CreateCompanionPreviewCards(_safeContentRoot, _skillTreeManager, SetSelectedStartingLeader);
            BuildMainButtons();
            _actSelector.BuildControls(_safeContentRoot, _ => RefreshPhase5Selector(), () => _onAchievementsCallback?.Invoke());
            BuildDevToolsRow();
            BuildSkillTreeButton();
            BuildVersionLabel();
            RefreshLeaderBanner();
            RefreshPhase5Selector();
        }

        private void RefreshLeaderBanner()
        {
            if (_leaderBannerText == null) return;
            string name = _selectedStartingLeader switch
            {
                CharacterClassType.Warrior => UiIconRichText.WithIcon(UiIconRichText.Warrior, "전사 (Warrior)"),
                CharacterClassType.Ranger => UiIconRichText.WithIcon(UiIconRichText.Ranger, "궁수 (Ranger)"),
                _ => UiIconRichText.WithIcon(UiIconRichText.Wizard, "대마법사 (Wizard)")
            };
            _leaderBannerText.text = $"{UiIconRichText.Tag(UiIconRichText.Crown)} 선발 리더: {name}  |  전투 중 {InputDevicePromptHelper.SwitchHint} 실시간 스위칭!";
        }

        private void BuildTitleSection()
        {
            UiTextFactory.Create(
                _safeContentRoot, "GameTitle",
                UiIconRichText.WithIcon(UiIconRichText.Wizard, "HappyShoot"), 48f,
                TextAlignmentOptions.Center,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -44f), new Vector2(800f, 70f),
                new Color(0.85f, 0.72f, 1f, 1f), FontStyles.Bold, withOutline: true);

            _leaderBannerText = UiTextFactory.Create(
                _safeContentRoot, "Subtitle", "", 20f,
                TextAlignmentOptions.Center,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -110f), new Vector2(820f, 34f),
                new Color(1.0f, 0.90f, 0.45f, 0.95f), FontStyles.Bold, withOutline: true);
        }

        private void BuildWizardPreview()
        {
            var cardGo = new GameObject("WizardPreviewCard", typeof(RectTransform));
            cardGo.transform.SetParent(_safeContentRoot, false);
            var cardRt = cardGo.GetComponent<RectTransform>();
            cardRt.anchorMin = new Vector2(0.5f, 0.5f);
            cardRt.anchorMax = new Vector2(0.5f, 0.5f);
            cardRt.pivot = new Vector2(0.5f, 0.5f);
            cardRt.anchoredPosition = new Vector2(0f, 65f);
            cardRt.sizeDelta = new Vector2(440f, 570f);
            var cardBg = cardGo.AddComponent<Image>();
            cardBg.color = new Color(0.10f, 0.08f, 0.18f, 0.88f);
            var wizSelectBtn = cardGo.AddComponent<Button>();
            wizSelectBtn.targetGraphic = cardBg;
            wizSelectBtn.onClick.AddListener(() => SetSelectedStartingLeader(CharacterClassType.Wizard));

            var borderGo = new GameObject("AccentBorder", typeof(RectTransform));
            borderGo.transform.SetParent(cardGo.transform, false);
            var borderRt = borderGo.GetComponent<RectTransform>();
            borderRt.anchorMin = Vector2.zero;
            borderRt.anchorMax = Vector2.one;
            borderRt.sizeDelta = Vector2.zero;
            var borderImg = borderGo.AddComponent<Image>();
            borderImg.color = new Color(0.70f, 0.40f, 1.0f, 0.18f);
            borderImg.raycastTarget = false;

            var avatarGo = new GameObject("WizardAvatar", typeof(RectTransform));
            avatarGo.transform.SetParent(cardGo.transform, false);
            var avatarRt = avatarGo.GetComponent<RectTransform>();
            avatarRt.anchorMin = new Vector2(0.5f, 1f);
            avatarRt.anchorMax = new Vector2(0.5f, 1f);
            avatarRt.pivot = new Vector2(0.5f, 1f);
            avatarRt.anchoredPosition = new Vector2(0f, -15f);
            avatarRt.sizeDelta = new Vector2(170f, 170f);

            var avatarBgGo = new GameObject("AvatarBg", typeof(RectTransform));
            avatarBgGo.transform.SetParent(avatarGo.transform, false);
            var avatarBgRt = avatarBgGo.GetComponent<RectTransform>();
            avatarBgRt.anchorMin = Vector2.zero;
            avatarBgRt.anchorMax = Vector2.one;
            avatarBgRt.sizeDelta = Vector2.zero;
            avatarBgGo.AddComponent<Image>().color = new Color(0.06f, 0.04f, 0.12f, 0.9f);

            var iconGo = new GameObject("WizardIcon", typeof(RectTransform));
            iconGo.transform.SetParent(avatarGo.transform, false);
            var iconRt = iconGo.GetComponent<RectTransform>();
            iconRt.anchorMin = new Vector2(0.5f, 0.5f);
            iconRt.anchorMax = new Vector2(0.5f, 0.5f);
            iconRt.pivot = new Vector2(0.5f, 0.5f);
            iconRt.sizeDelta = new Vector2(150f, 150f);
            var iconImg = iconGo.AddComponent<Image>();
            iconImg.sprite = HeroSpriteHelper.GetHeroSprite(CharacterClassType.Wizard, HeroSpriteHelper.ViewDirection.Front, 32);
            iconImg.preserveAspect = true;
            iconImg.raycastTarget = false;
            _wizardPreviewAnim = iconGo.AddComponent<MainMenuHeroPreviewAnimator>();
            _wizardPreviewAnim.Initialize(CharacterClassType.Wizard, isUnlocked: true, phaseOffset: 0f);

            UiTextFactory.Create(
                cardGo.transform, "ClassTitle", UiIconRichText.WithIcon(UiIconRichText.Wizard, "대마법사"), 26f,
                TextAlignmentOptions.Center,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -195f), new Vector2(360f, 34f),
                new Color(0.85f, 0.72f, 1f, 1f));

            UiTextFactory.Create(
                cardGo.transform, "StatsDesc",
                $"{UiIconRichText.Tag(UiIconRichText.Lightning)} 쿨타임 -15%  |  {UiIconRichText.Tag(UiIconRichText.Gem)} 스킬 범위 +20%\n" +
                $"{UiIconRichText.Tag(UiIconRichText.Star)} 공격력 +25%  |  {UiIconRichText.Tag(UiIconRichText.Magnet)} 자석 반경 3.0",
                14f, TextAlignmentOptions.Center,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -232f), new Vector2(400f, 44f),
                new Color(0.88f, 0.92f, 0.98f, 0.95f), FontStyles.Bold);

            _startSkillSelector = cardGo.AddComponent<StartSkillSelectorView>();
            _startSkillSelector.Initialize(cardGo.transform, new Vector2(0f, -282f));
        }

        private void BuildMainButtons()
        {
            var metaBtnGo = CreateButton(_safeContentRoot, "BtnMetaShop",
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(-385f, 148f), new Vector2(220f, 66f),
                new Color(0.22f, 0.46f, 0.72f, 1f));
            metaBtnGo.GetComponent<Button>().onClick.AddListener(() => _onMetaShopCallback?.Invoke());
            UiTextFactory.CreateStretch(metaBtnGo.transform, "BtnText", UiIconRichText.WithIcon(UiIconRichText.Shop, "원정대 공용강화"), 19f, Color.white);

            var forgeBtnGo = CreateButton(_safeContentRoot, "BtnMagicForge",
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(-150f, 148f), new Vector2(215f, 66f),
                new Color(0.75f, 0.45f, 0.15f, 1f));
            forgeBtnGo.GetComponent<Button>().onClick.AddListener(OpenMagicForge);
            UiTextFactory.CreateStretch(forgeBtnGo.transform, "BtnText", UiIconRichText.WithIcon(UiIconRichText.Forge, "마법 대장간"), 20f, Color.white);

            var startBtnGo = CreateButton(_safeContentRoot, "BtnGameStart",
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(90f, 148f), new Vector2(228f, 66f),
                new Color(0.55f, 0.25f, 0.85f, 1f));
            startBtnGo.GetComponent<Button>().onClick.AddListener(StartGame);
            UiTextFactory.CreateStretch(startBtnGo.transform, "BtnText", UiIconRichText.WithIcon(UiIconRichText.Fire, "Act 1 모험"), 22f, Color.white);

            var act2BtnGo = CreateButton(_safeContentRoot, "BtnAct2Start",
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(345f, 148f), new Vector2(252f, 66f),
                new Color(0.12f, 0.68f, 0.52f, 1f));
            act2BtnGo.GetComponent<Button>().onClick.AddListener(StartAct2Game);
            UiTextFactory.CreateStretch(act2BtnGo.transform, "BtnText", UiIconRichText.WithIcon(UiIconRichText.Bastion, "Act 2 (3영웅 출격)"), 20f, Color.white);
        }

        private void BuildDevToolsRow()
        {
            float y = 30f;
            float btnW = 220f;
            float btnH = 50f;
            float gap = 235f;

#if UNITY_EDITOR || DEVELOPMENT_BUILD
            var devBtnGo = CreateButton(_safeContentRoot, "BtnToggleDevMode",
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(-gap * 1.5f, y), new Vector2(btnW, btnH),
                new Color(0.25f, 0.28f, 0.35f, 0.95f));
            _devModeBtnImg = devBtnGo.GetComponent<Image>();
            devBtnGo.GetComponent<Button>().onClick.AddListener(ToggleDevMode);
            _devModeBtnText = UiTextFactory.CreateStretch(devBtnGo.transform, "BtnText", UiIconRichText.WithIcon(UiIconRichText.Settings, "개발자 모드: OFF"), 15f, Color.white);

            _phaseBtnGo = CreateButton(_safeContentRoot, "BtnToggleStartPhase",
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(-gap * 1.5f, y + 58f), new Vector2(btnW, 40f),
                new Color(0.35f, 0.18f, 0.52f, 0.95f));
            _phaseBtnGo.GetComponent<Button>().onClick.AddListener(ToggleStartPhase);
            _phaseBtnText = UiTextFactory.CreateStretch(_phaseBtnGo.transform, "BtnText", UiIconRichText.WithIcon(UiIconRichText.Play, "시작: Phase 1 (기본 슬라임)"), 13f, Color.white);
            _phaseBtnGo.SetActive(_isDevMode);

            var testBtnGo = CreateButton(_safeContentRoot, "BtnToggleSkillTest",
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(-gap * 0.5f, y), new Vector2(btnW, btnH),
                new Color(0.18f, 0.26f, 0.32f, 0.95f));
            _skillTestBtnImg = testBtnGo.GetComponent<Image>();
            testBtnGo.GetComponent<Button>().onClick.AddListener(ToggleSkillTestMode);
            _skillTestBtnText = UiTextFactory.CreateStretch(testBtnGo.transform, "BtnText", UiIconRichText.WithIcon(UiIconRichText.Settings, "밸런스 샌드박스: OFF"), 15f, Color.white);

            float settingsX = gap * 0.5f;
            float quitX = gap * 1.5f;
#else
            _isDevMode = false;
            _isSkillTestMode = false;
            float settingsX = -gap * 0.5f;
            float quitX = gap * 0.5f;
#endif

            var settingsBtnGo = CreateButton(_safeContentRoot, "BtnOpenSettings",
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(settingsX, y), new Vector2(btnW, btnH),
                new Color(0.20f, 0.26f, 0.38f, 0.95f));
            settingsBtnGo.GetComponent<Button>().onClick.AddListener(() => _settingsDialog?.Show());
            UiTextFactory.CreateStretch(settingsBtnGo.transform, "BtnText", UiIconRichText.WithIcon(UiIconRichText.Settings, "게임 환경 설정"), 15f, Color.white);

            var quitBtnGo = CreateButton(_safeContentRoot, "BtnQuitGame",
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(quitX, y), new Vector2(btnW, btnH),
                new Color(0.45f, 0.16f, 0.20f, 0.95f));
            quitBtnGo.GetComponent<Button>().onClick.AddListener(QuitGame);
            UiTextFactory.CreateStretch(quitBtnGo.transform, "BtnText", UiIconRichText.WithIcon(UiIconRichText.Exit, "게임 종료"), 15f, Color.white);
        }

        private void BuildSkillTreeButton()
        {
            var treeBtnGo = CreateButton(_safeContentRoot, "BtnOpenSkillTree",
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-36f, -36f), new Vector2(276f, 58f),
                new Color(0.25f, 0.25f, 0.30f, 0.85f));
            _skillTreeBtn = treeBtnGo.GetComponent<Button>();
            _skillTreeBtnImg = treeBtnGo.GetComponent<Image>();
            _skillTreeBtn.onClick.AddListener(() => _skillTreeUiView?.Show());
            _skillTreeBtnText = UiTextFactory.CreateStretch(treeBtnGo.transform, "BtnText", "", 16f, new Color(0.75f, 0.75f, 0.75f, 0.9f));
            RefreshSkillTreeButtonState();
        }

        private void RefreshSkillTreeButtonState()
        {
            if (_skillTreeBtn == null) return;
            bool isUnlocked = _skillTreeManager != null && _skillTreeManager.ClearCount >= 1;
            _skillTreeBtn.interactable = isUnlocked;
            if (_skillTreeBtnImg != null)
            {
                _skillTreeBtnImg.color = isUnlocked
                    ? new Color(0.36f, 0.22f, 0.62f, 0.96f)
                    : new Color(0.25f, 0.25f, 0.30f, 0.85f);
            }
            if (_skillTreeBtnText != null)
            {
                _skillTreeBtnText.text = isUnlocked
                    ? UiIconRichText.WithIcon(UiIconRichText.Star, "영구 성장 (성좌 트리)")
                    : UiIconRichText.WithIcon(UiIconRichText.Lock, "3보스 클리어 시 영구성장 개방");
                _skillTreeBtnText.color = isUnlocked ? new Color(1.0f, 0.92f, 0.55f, 1f) : new Color(0.75f, 0.75f, 0.75f, 0.9f);
            }
        }

        private void BuildVersionLabel()
        {
            UiTextFactory.Create(
                _safeContentRoot, "VersionLabel",
                HappyShoot.Domain.Common.AppVersion.FullVersionText, 14f,
                TextAlignmentOptions.BottomRight,
                new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f),
                new Vector2(-24f, 14f), new Vector2(320f, 24f),
                new Color(0.6f, 0.7f, 0.8f, 0.65f), FontStyles.Bold);
        }

        private GameObject CreateButton(Transform parent, string name,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot,
            Vector2 anchoredPos, Vector2 sizeDelta, Color bgColor)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = pivot;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = sizeDelta;
            var img = go.AddComponent<Image>();
            img.sprite = SpriteHelper.GetOrCreateWhiteSprite();
            img.color = bgColor;
            var btn = go.AddComponent<Button>();
            btn.targetGraphic = img;
            return go;
        }

        private void ApplyUiScale()
        {
            var uiCfg = Config.SkillConfigRepository.Instance.GetConfig()?.UiScale;
            float titleScale = (uiCfg != null && uiCfg.TitleScale > 0.01f) ? Mathf.Clamp(uiCfg.TitleScale, 0.80f, 1.35f) : 1.0f;
            if (_safeContentRoot != null)
            {
                _safeContentRoot.localScale = Vector3.one * titleScale;
            }
        }

        private void OnDestroy()
        {
            SkillTuningUiScaleConfigurator.OnUiScaleConfigChanged -= ApplyUiScale;
        }
    }
}
