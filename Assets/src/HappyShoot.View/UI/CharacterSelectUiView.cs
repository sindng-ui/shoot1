using System;
using UnityEngine;
using UnityEngine.UI;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Progression;
using HappyShoot.View.SkillTree;
using HappyShoot.View.Utils;

namespace HappyShoot.View.UI
{
    /// <summary>
    /// Wizard-Only Main Menu Screen.
    /// Displays a large wizard avatar preview (with equipped gear),
    /// a single "Game Start" button, and a "Magic Forge" entry button.
    /// Dev tools (Dev Mode, Sandbox, Settings, Quit) remain at the bottom.
    /// </summary>
    public class CharacterSelectUiView : MonoBehaviour
    {
        private GameObject _panelRoot;
        private Action<CharacterClassType, bool, bool, int, string> _onSelectedCallback;
        private StartSkillSelectorView _startSkillSelector;
        private SettingsDialogUiView _settingsDialog;
        private SkillTreeUiView _skillTreeUiView;
        private bool _isDevMode = false;
        private bool _isSkillTestMode = false;
        private int _startPhase = 1;
        private Text _devModeBtnText;
        private Image _devModeBtnImg;
        private Text _skillTestBtnText;
        private Image _skillTestBtnImg;
        private GameObject _phaseBtnGo;
        private Text _phaseBtnText;

        // Magic Forge & Meta Shop callbacks
        private Action _onMagicForgeCallback;
        private Action _onMetaShopCallback;
        private SkillTreeManager _skillTreeManager;
        private CharacterClassType _selectedStartingLeader = CharacterClassType.Wizard;
        private Text _leaderBannerText;
        private CanvasScaler _scaler;
        private Button _skillTreeBtn;
        private Image _skillTreeBtnImg;
        private Text _skillTreeBtnText;

        public void SetSettingsDialog(SettingsDialogUiView dialog) { _settingsDialog = dialog; }
        public void SetSkillTreeUiView(SkillTreeUiView treeView) { _skillTreeUiView = treeView; }
        public void SetSkillTreeManager(SkillTreeManager manager) { _skillTreeManager = manager; }
        public void SetMagicForgeCallback(Action callback) { _onMagicForgeCallback = callback; }
        public void SetMetaShopCallback(Action callback) { _onMetaShopCallback = callback; }

        public void SetSelectedStartingLeader(CharacterClassType classType)
        {
            _selectedStartingLeader = classType;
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

        public void Initialize(Action<CharacterClassType, bool, bool, int> onSelectedCallback)
        {
            Initialize((classType, isDev, isTest, startPhase, startSkillId) =>
                onSelectedCallback?.Invoke(classType, isDev, isTest, startPhase));
        }

        public void Initialize(Action<CharacterClassType, bool, bool> onSelectedCallback)
        {
            Initialize((classType, isDev, isTest, startPhase, startSkillId) =>
                onSelectedCallback?.Invoke(classType, isDev, isTest));
        }

        public void Initialize(Action<CharacterClassType, bool> onSelectedCallback)
        {
            Initialize((classType, isDev, isTest, startPhase, startSkillId) =>
                onSelectedCallback?.Invoke(classType, isDev));
        }

        public void Initialize(Action<CharacterClassType> onSelectedCallback)
        {
            Initialize((classType, isDev, isTest, startPhase, startSkillId) =>
                onSelectedCallback?.Invoke(classType));
        }

        public void ShowSelectScreen()
        {
            if (_panelRoot != null)
            {
                _panelRoot.SetActive(true);
                RefreshSkillTreeButtonState();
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
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            _onSelectedCallback?.Invoke(_selectedStartingLeader, _isDevMode, _isSkillTestMode, _startPhase, startSkillId);
#else
            int releasePhase = (_startPhase == 4) ? 4 : 1;
            _onSelectedCallback?.Invoke(_selectedStartingLeader, false, false, releasePhase, startSkillId);
#endif
        }

        private void StartAct2Game()
        {
            _startPhase = 4;
            StartGame();
        }

        private void OpenMagicForge()
        {
            if (_onMagicForgeCallback != null)
            {
                _onMagicForgeCallback.Invoke();
            }
            else
            {
                Debug.Log("[CharacterSelectUiView] Magic Forge coming soon! (Phase 2)");
            }
        }

        private void ToggleDevMode()
        {
            _isDevMode = !_isDevMode;
            if (_devModeBtnText != null)
                _devModeBtnText.text = _isDevMode ? "🛠️ 개발자 모드: ON" : "🛠️ 개발자 모드: OFF";
            if (_devModeBtnImg != null)
                _devModeBtnImg.color = _isDevMode ? new Color(0.85f, 0.45f, 0.15f, 1f) : new Color(0.25f, 0.28f, 0.35f, 0.95f);
            if (_phaseBtnGo != null)
                _phaseBtnGo.SetActive(_isDevMode);
        }

        private void ToggleStartPhase()
        {
            _startPhase = _startPhase switch { 1 => 2, 2 => 3, 3 => 4, _ => 1 };
            if (_phaseBtnText != null)
            {
                _phaseBtnText.text = _startPhase switch
                {
                    2 => "🚀 시작: Phase 2 (독거미/흑기사)",
                    3 => "🚀 시작: Phase 3 (망령/3보스)",
                    4 => "🏰 시작: Act 2 (120s 요새 수호)",
                    _ => "🚀 시작: Phase 1 (기본 슬라임)"
                };
            }
        }

        private void ToggleSkillTestMode()
        {
            _isSkillTestMode = !_isSkillTestMode;
            if (_skillTestBtnText != null)
                _skillTestBtnText.text = _isSkillTestMode ? "🧪 밸런스 샌드박스: ON" : "🧪 밸런스 샌드박스: OFF";
            if (_skillTestBtnImg != null)
                _skillTestBtnImg.color = _isSkillTestMode ? new Color(0.20f, 0.75f, 0.45f, 1f) : new Color(0.18f, 0.26f, 0.32f, 0.95f);
        }

        private void QuitGame()
        {
            Debug.Log("[CharacterSelectUiView] Quitting Application...");
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        // ════════════════════════════════════════════════════════
        //  UI Construction
        // ════════════════════════════════════════════════════════

        private void EnsureUiElements()
        {
            if (_panelRoot != null) return;

            // EventSystem
            if (FindFirstObjectByType<UnityEngine.EventSystems.EventSystem>() == null)
            {
                var eventSystemGo = new GameObject("EventSystem");
                eventSystemGo.AddComponent<UnityEngine.EventSystems.EventSystem>();
                eventSystemGo.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
            }

            var canvasGo = new GameObject("CharacterSelectCanvas");
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 85;
            _scaler = canvasGo.AddComponent<CanvasScaler>();
            _scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            _scaler.referenceResolution = new Vector2(1920, 1080);
            _scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();

            // Full-screen dark backdrop
            _panelRoot = new GameObject("WizardMainMenuPanel");
            _panelRoot.transform.SetParent(canvasGo.transform, false);
            var panelRt = _panelRoot.AddComponent<RectTransform>();
            panelRt.anchorMin = Vector2.zero;
            panelRt.anchorMax = Vector2.one;
            panelRt.sizeDelta = Vector2.zero;
            _panelRoot.AddComponent<Image>().color = new Color(0.04f, 0.05f, 0.10f, 0.97f);

            BuildTitleSection();
            BuildWizardPreview();
            CompanionSelectPreviewHelper.CreateCompanionPreviewCards(_panelRoot.transform, _skillTreeManager, SetSelectedStartingLeader);
            BuildMainButtons();
            BuildDevToolsRow();
            BuildSkillTreeButton();
            BuildVersionLabel();
            RefreshLeaderBanner();
        }

        private void RefreshLeaderBanner()
        {
            if (_leaderBannerText == null) return;
            string name = _selectedStartingLeader switch
            {
                CharacterClassType.Warrior => "🛡️ 전사 (Warrior)",
                CharacterClassType.Ranger => "🏹 궁수 (Ranger)",
                _ => "🧙 대마법사 (Wizard)"
            };
            _leaderBannerText.text = $"★ 선발 리더: {name}  |  전투 중 [1/2/3/Tab] 실시간 스위칭!";
        }

        // ── Title Section ──
        private void BuildTitleSection()
        {
            CreateText(_panelRoot.transform, "GameTitle", "🧙‍♂️ HappyShoot", 48,
                TextAnchor.MiddleCenter,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -50f), new Vector2(800f, 70f),
                new Color(0.85f, 0.72f, 1f, 1f));

            _leaderBannerText = CreateText(_panelRoot.transform, "Subtitle", "★ 선발 리더: 🧙 대마법사  |  전투 중 [1/2/3/Tab] 실시간 스위칭!", 19,
                TextAnchor.MiddleCenter,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -115f), new Vector2(760f, 30f),
                new Color(1.0f, 0.90f, 0.45f, 0.95f));
        }

        // ── Large Wizard Preview ──
        private void BuildWizardPreview()
        {
            // Wizard card container (centered, large)
            var cardGo = new GameObject("WizardPreviewCard");
            cardGo.transform.SetParent(_panelRoot.transform, false);
            var cardRt = cardGo.AddComponent<RectTransform>();
            cardRt.anchorMin = new Vector2(0.5f, 0.5f);
            cardRt.anchorMax = new Vector2(0.5f, 0.5f);
            cardRt.pivot = new Vector2(0.5f, 0.5f);
            cardRt.anchoredPosition = new Vector2(0f, 65f);
            cardRt.sizeDelta = new Vector2(440f, 570f);
            var cardBg = cardGo.AddComponent<Image>();
            cardBg.color = new Color(0.10f, 0.08f, 0.18f, 0.85f);
            var wizSelectBtn = cardGo.AddComponent<Button>();
            wizSelectBtn.targetGraphic = cardBg;
            wizSelectBtn.onClick.AddListener(() => SetSelectedStartingLeader(CharacterClassType.Wizard));

            // Purple accent border
            var borderGo = new GameObject("AccentBorder");
            borderGo.transform.SetParent(cardGo.transform, false);
            var borderRt = borderGo.AddComponent<RectTransform>();
            borderRt.anchorMin = Vector2.zero;
            borderRt.anchorMax = Vector2.one;
            borderRt.sizeDelta = Vector2.zero;
            borderGo.AddComponent<Image>().color = new Color(0.70f, 0.40f, 1.0f, 0.20f);

            // Wizard avatar
            var avatarGo = new GameObject("WizardAvatar");
            avatarGo.transform.SetParent(cardGo.transform, false);
            var avatarRt = avatarGo.AddComponent<RectTransform>();
            avatarRt.anchorMin = new Vector2(0.5f, 1f);
            avatarRt.anchorMax = new Vector2(0.5f, 1f);
            avatarRt.pivot = new Vector2(0.5f, 1f);
            avatarRt.anchoredPosition = new Vector2(0f, -15f);
            avatarRt.sizeDelta = new Vector2(170f, 170f);

            var avatarBgGo = new GameObject("AvatarBg");
            avatarBgGo.transform.SetParent(avatarGo.transform, false);
            var avatarBgRt = avatarBgGo.AddComponent<RectTransform>();
            avatarBgRt.anchorMin = Vector2.zero;
            avatarBgRt.anchorMax = Vector2.one;
            avatarBgRt.sizeDelta = Vector2.zero;
            avatarBgGo.AddComponent<Image>().color = new Color(0.06f, 0.04f, 0.12f, 0.9f);

            var iconGo = new GameObject("WizardIcon");
            iconGo.transform.SetParent(avatarGo.transform, false);
            var iconRt = iconGo.AddComponent<RectTransform>();
            iconRt.anchorMin = new Vector2(0.5f, 0.5f);
            iconRt.anchorMax = new Vector2(0.5f, 0.5f);
            iconRt.pivot = new Vector2(0.5f, 0.5f);
            iconRt.sizeDelta = new Vector2(150f, 150f);
            var iconImg = iconGo.AddComponent<Image>();
            iconImg.sprite = HeroSpriteHelper.GetHeroSprite(CharacterClassType.Wizard, HeroSpriteHelper.ViewDirection.Front, 32);
            iconImg.preserveAspect = true;

            // Class title
            CreateText(cardGo.transform, "ClassTitle", "🧙 대마법사", 26,
                TextAnchor.MiddleCenter,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -195f), new Vector2(360f, 32f),
                new Color(0.85f, 0.72f, 1f, 1f));

            // Stats description (Compact 2-lines)
            CreateText(cardGo.transform, "StatsDesc",
                "⚡ 쿨타임 -15%  |  🔮 스킬 범위 +20%\n✨ 공격력 +25%  |  🧲 자석 반경 3.0",
                14, TextAnchor.MiddleCenter,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -232f), new Vector2(380f, 42f),
                new Color(0.88f, 0.92f, 0.98f, 0.95f));

            // Starting skill selector UI
            _startSkillSelector = cardGo.AddComponent<StartSkillSelectorView>();
            _startSkillSelector.Initialize(cardGo.transform, new Vector2(0f, -282f));
        }

        // ── Main Action Buttons ──
        private void BuildMainButtons()
        {
            // ── 🏛️ Expedition Shared Meta Shop Button (far-left) ──
            var metaBtnGo = CreateButton(_panelRoot.transform, "BtnMetaShop",
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(-385f, 155f), new Vector2(215f, 64f),
                new Color(0.22f, 0.46f, 0.72f, 1f));
            metaBtnGo.GetComponent<Button>().onClick.AddListener(() => _onMetaShopCallback?.Invoke());
            CreateText(metaBtnGo.transform, "BtnText", "🏛️ 원정대 공용강화", 19,
                TextAnchor.MiddleCenter,
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
                Vector2.zero, Vector2.zero, Color.white);

            // ── ⚒️ Magic Forge Button (mid-left) ──
            var forgeBtnGo = CreateButton(_panelRoot.transform, "BtnMagicForge",
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(-150f, 155f), new Vector2(210f, 64f),
                new Color(0.75f, 0.45f, 0.15f, 1f));
            forgeBtnGo.GetComponent<Button>().onClick.AddListener(OpenMagicForge);
            CreateText(forgeBtnGo.transform, "BtnText", "⚒️ 마법 대장간", 20,
                TextAnchor.MiddleCenter,
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
                Vector2.zero, Vector2.zero, Color.white);

            // ── 🔥 Act 1 Game Start Button (mid-right) ──
            var startBtnGo = CreateButton(_panelRoot.transform, "BtnGameStart",
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(90f, 155f), new Vector2(225f, 64f),
                new Color(0.55f, 0.25f, 0.85f, 1f));
            startBtnGo.GetComponent<Button>().onClick.AddListener(StartGame);
            CreateText(startBtnGo.transform, "BtnText", "🔥 Act 1 모험", 22,
                TextAnchor.MiddleCenter,
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
                Vector2.zero, Vector2.zero, Color.white);

            // ── 🏰 Act 2 Bastion Defense Button (far-right, 3-Hero Expedition Ready!) ──
            var act2BtnGo = CreateButton(_panelRoot.transform, "BtnAct2Start",
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(345f, 155f), new Vector2(245f, 64f),
                new Color(0.12f, 0.68f, 0.52f, 1f));
            act2BtnGo.GetComponent<Button>().onClick.AddListener(StartAct2Game);
            CreateText(act2BtnGo.transform, "BtnText", "🏰 Act 2 (3영웅 출격)", 20,
                TextAnchor.MiddleCenter,
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
                Vector2.zero, Vector2.zero, Color.white);
        }

        // ── Bottom Utility Row (Dev tools strictly gated to Editor / Development builds) ──
        private void BuildDevToolsRow()
        {
            float y = 35f;
            float btnW = 220f;
            float btnH = 46f;
            float gap = 235f;

#if UNITY_EDITOR || DEVELOPMENT_BUILD
            // Dev Mode Toggle
            var devBtnGo = CreateButton(_panelRoot.transform, "BtnToggleDevMode",
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(-gap * 1.5f, y), new Vector2(btnW, btnH),
                new Color(0.25f, 0.28f, 0.35f, 0.95f));
            _devModeBtnImg = devBtnGo.GetComponent<Image>();
            devBtnGo.GetComponent<Button>().onClick.AddListener(ToggleDevMode);
            _devModeBtnText = CreateText(devBtnGo.transform, "BtnText", "🛠️ 개발자 모드: OFF", 14,
                TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
                Vector2.zero, Vector2.zero, Color.white);

            // Phase Toggle (visible only in dev mode)
            _phaseBtnGo = CreateButton(_panelRoot.transform, "BtnToggleStartPhase",
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(-gap * 1.5f, y + 54f), new Vector2(btnW, 38f),
                new Color(0.35f, 0.18f, 0.52f, 0.95f));
            _phaseBtnGo.GetComponent<Button>().onClick.AddListener(ToggleStartPhase);
            _phaseBtnText = CreateText(_phaseBtnGo.transform, "BtnText", "🚀 시작: Phase 1 (기본 슬라임)", 12,
                TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
                Vector2.zero, Vector2.zero, Color.white);
            _phaseBtnGo.SetActive(_isDevMode);

            // Sandbox Toggle
            var testBtnGo = CreateButton(_panelRoot.transform, "BtnToggleSkillTest",
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(-gap * 0.5f, y), new Vector2(btnW, btnH),
                new Color(0.18f, 0.26f, 0.32f, 0.95f));
            _skillTestBtnImg = testBtnGo.GetComponent<Image>();
            testBtnGo.GetComponent<Button>().onClick.AddListener(ToggleSkillTestMode);
            _skillTestBtnText = CreateText(testBtnGo.transform, "BtnText", "🧪 밸런스 샌드박스: OFF", 14,
                TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
                Vector2.zero, Vector2.zero, Color.white);

            float settingsX = gap * 0.5f;
            float quitX = gap * 1.5f;
#else
            _isDevMode = false;
            _isSkillTestMode = false;
            float settingsX = -gap * 0.5f;
            float quitX = gap * 0.5f;
#endif

            // Settings
            var settingsBtnGo = CreateButton(_panelRoot.transform, "BtnOpenSettings",
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(settingsX, y), new Vector2(btnW, btnH),
                new Color(0.20f, 0.26f, 0.38f, 0.95f));
            settingsBtnGo.GetComponent<Button>().onClick.AddListener(() => _settingsDialog?.Show());
            CreateText(settingsBtnGo.transform, "BtnText", "⚙️ 게임 환경 설정", 14,
                TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
                Vector2.zero, Vector2.zero, Color.white);

            // Quit
            var quitBtnGo = CreateButton(_panelRoot.transform, "BtnQuitGame",
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(quitX, y), new Vector2(btnW, btnH),
                new Color(0.45f, 0.16f, 0.20f, 0.95f));
            quitBtnGo.GetComponent<Button>().onClick.AddListener(QuitGame);
            CreateText(quitBtnGo.transform, "BtnText", "🚪 게임 종료", 14,
                TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
                Vector2.zero, Vector2.zero, Color.white);
        }

        // ── Skill Tree Button (Top Right, Unlocks after 1st Clear) ──
        private void BuildSkillTreeButton()
        {
            var treeBtnGo = CreateButton(_panelRoot.transform, "BtnOpenSkillTree",
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-40f, -40f), new Vector2(260f, 54f),
                new Color(0.25f, 0.25f, 0.30f, 0.85f));
            _skillTreeBtn = treeBtnGo.GetComponent<Button>();
            _skillTreeBtnImg = treeBtnGo.GetComponent<Image>();
            _skillTreeBtn.onClick.AddListener(() => _skillTreeUiView?.Show());
            _skillTreeBtnText = CreateText(treeBtnGo.transform, "BtnText", "🔒 3보스 클리어 시 영구성장 개방", 15,
                TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
                Vector2.zero, Vector2.zero, new Color(0.75f, 0.75f, 0.75f, 0.9f));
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
                _skillTreeBtnText.text = isUnlocked ? "✨ 영구 성장 (성좌 트리)" : "🔒 3보스 클리어 시 영구성장 개방";
                _skillTreeBtnText.color = isUnlocked ? new Color(1.0f, 0.92f, 0.55f, 1f) : new Color(0.75f, 0.75f, 0.75f, 0.9f);
            }
        }

        // ── Version Label ──
        private void BuildVersionLabel()
        {
            CreateText(_panelRoot.transform, "VersionLabel",
                HappyShoot.Domain.Common.AppVersion.FullVersionText, 14,
                TextAnchor.LowerRight,
                new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f),
                new Vector2(-24f, 15f), new Vector2(300f, 24f),
                new Color(0.6f, 0.7f, 0.8f, 0.6f));
        }

        // ════════════════════════════════════════════════════════
        //  UI Helpers
        // ════════════════════════════════════════════════════════

        private GameObject CreateButton(Transform parent, string name,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot,
            Vector2 anchoredPos, Vector2 sizeDelta, Color bgColor)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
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

        private Text CreateText(Transform parent, string name, string defaultText,
            int fontSize, TextAnchor alignment,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot,
            Vector2 anchoredPos, Vector2 sizeDelta, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = pivot;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = sizeDelta;
            var txt = go.AddComponent<Text>();
            txt.text = defaultText;
            txt.fontSize = fontSize;
            txt.fontStyle = FontStyle.Bold;
            txt.alignment = alignment;
            txt.color = color;
            txt.raycastTarget = false;
            txt.font = FontHelper.GetKoreanFont();
            return txt;
        }

        private void ApplyUiScale()
        {
            var uiCfg = Config.SkillConfigRepository.Instance.GetConfig()?.UiScale;
            float titleScale = (uiCfg != null && uiCfg.TitleScale > 0.01f) ? uiCfg.TitleScale : 1.0f;
            if (_scaler != null)
            {
                _scaler.referenceResolution = new Vector2(1920f / titleScale, 1080f / titleScale);
            }
        }

        private void OnDestroy()
        {
            SkillTuningUiScaleConfigurator.OnUiScaleConfigChanged -= ApplyUiScale;
        }
    }
}
