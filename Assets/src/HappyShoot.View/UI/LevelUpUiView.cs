using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.Leveling;
using HappyShoot.Domain.Session;
using HappyShoot.View.Player;
using HappyShoot.View.Utils;

namespace HappyShoot.View.UI
{
    /// <summary>
    /// Unity UI View that manages the large 3-choice skill selection popup with 80x80 icons and Korean typography.
    /// Supports full procedural UI building with crisp layout scaling.
    /// </summary>
    public class LevelUpUiView : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private PlayerView _playerView;
        [SerializeField] private GameObject _panelRoot;
        [SerializeField] private Transform _cardsContainer;
        [SerializeField] private GameObject _rewardCardPrefab;

        private LevelSystem _levelSystem;
        private SkillRewardManager _rewardManager;
        private GameSessionEntity _gameSession;
        private List<SkillRewardOption> _currentOptions;
        private readonly List<GameObject> _cardObjects = new List<GameObject>(3);
        private readonly HashSet<string> _rerollExcludeBuffer = new HashSet<string>();
        private CanvasScaler _scaler;
        private GameObject _headerGo;
        private Button _rerollButton;
        private Text _rerollButtonText;
        private int _rerollCountThisPopup;
        private const int MaxRerollsPerPopup = 3;
        private const int BaseRerollGoldCost = 50;

        public LevelSystem LevelSystem => _levelSystem;
        public SkillRewardManager RewardManager => _rewardManager;

        public void Initialize(
            PlayerView playerView,
            LevelSystem levelSystem,
            SkillRewardManager rewardManager,
            GameSessionEntity gameSession = null)
        {
            _playerView = playerView;
            _levelSystem = levelSystem;
            _rewardManager = rewardManager;
            _gameSession = gameSession;

            if (_levelSystem != null)
            {
                _levelSystem.OnLevelUp += ShowLevelUpPopup;
            }

            EnsureUiElements();
            ApplyUiScale();
            Domain.Settings.GameSettings.OnSettingsChanged += ApplyUiScale;

            if (_panelRoot != null)
            {
                _panelRoot.SetActive(false);
            }
        }

        private void ApplyUiScale()
        {
            if (_scaler != null) _scaler.referenceResolution = new Vector2(1440f, 810f);

            var uiCfg = Config.SkillConfigRepository.Instance.GetConfig()?.UiScale;
            float baseScale = Domain.Settings.GameSettings.UiScale;
            float cardScaleMul = (uiCfg != null && uiCfg.LevelUpCardScale > 0.01f) ? uiCfg.LevelUpCardScale : 1.0f;
            float headerScaleMul = (uiCfg != null && uiCfg.LevelUpHeaderScale > 0.01f) ? uiCfg.LevelUpHeaderScale : 1.0f;

            float effectiveScale = Mathf.Clamp(0.85f + (baseScale - 1.0f) * 0.28f, 0.85f, 1.20f) * cardScaleMul;

            if (_cardsContainer != null) _cardsContainer.localScale = Vector3.one * effectiveScale;
            if (_headerGo != null) _headerGo.transform.localScale = Vector3.one * Mathf.Min(1.25f, effectiveScale) * headerScaleMul;
        }

        public void ShowLevelUpPopup(int newLevel)
        {
            if (_rewardManager == null || _playerView == null || _playerView.Entity == null)
                return;

            // In Side-Scrolling Dimension Mode: suppress 3-choice popup entirely!
            if (SideScroll.SideScrollModeController.Instance != null && SideScroll.SideScrollModeController.Instance.IsActive)
                return;

            _rerollCountThisPopup = 0;
            _currentOptions = _rewardManager.RollRewards(_playerView.Entity, count: 3);
            if (_currentOptions == null || _currentOptions.Count == 0)
                return;

            EnsureUiElements();
            PopulateCards();
            RefreshRerollButton();

            if (_panelRoot != null)
            {
                _panelRoot.SetActive(true);
            }

            // Publish sound event
            _playerView.EventBus?.Publish(new PlaySoundEvent(SoundEffectType.LevelUp));

            // Cancel any ongoing Hit-Stop micro-freeze and pause game
            HitStopManager.Instance?.CancelHitStop();
            TimeScaleManager.PushPause("level_up");

            Debug.Log($"[LevelUpUiView] Level Up to Lv.{newLevel}! Showing {_currentOptions.Count} reward cards.");
        }

        private void PopulateCards()
        {
            if (_cardsContainer == null || _currentOptions == null) return;

            // Clear previous cards
            for (int i = 0; i < _cardObjects.Count; i++)
            {
                if (_cardObjects[i] != null) Destroy(_cardObjects[i]);
            }
            _cardObjects.Clear();

            // Create cards for each option
            for (int i = 0; i < _currentOptions.Count; i++)
            {
                int index = i;
                var opt = _currentOptions[i];

                var cardGo = CreateCardObject(_cardsContainer, opt, index);
                _cardObjects.Add(cardGo);
            }
        }

        private GameObject CreateCardObject(Transform parent, SkillRewardOption option, int index)
        {
            var cardGo = new GameObject($"Card_{index}_{option.Id}");
            cardGo.transform.SetParent(parent, false);

            var rt = cardGo.AddComponent<RectTransform>();
            rt.sizeDelta = new Vector2(280f, 420f);

            var le = cardGo.AddComponent<LayoutElement>();
            le.preferredWidth = 280f;
            le.preferredHeight = 420f;
            le.minWidth = 280f;
            le.minHeight = 420f;

            var img = cardGo.AddComponent<Image>();
            img.sprite = SpriteHelper.GetOrCreateWhiteSprite();
            img.color = GetCardColor(option.Category);

            var btn = cardGo.AddComponent<Button>();
            btn.targetGraphic = img;
            var colors = btn.colors;
            colors.highlightedColor = new Color(1.2f, 1.2f, 1.2f, 1f);
            colors.pressedColor = new Color(0.7f, 0.7f, 0.7f, 1f);
            btn.colors = colors;
            btn.onClick.AddListener(() => SelectOption(index));

            // Outline border
            var outline = cardGo.AddComponent<Outline>();
            outline.effectColor = GetCategoryBorderColor(option.Category);
            outline.effectDistance = new Vector2(3f, -3f);

            Font koreanFont = FontHelper.GetKoreanFont();

            // 1. Top Category Badge
            var badgeGo = new GameObject("BadgeText");
            badgeGo.transform.SetParent(cardGo.transform, false);
            var badgeRt = badgeGo.AddComponent<RectTransform>();
            badgeRt.anchorMin = new Vector2(0f, 1f);
            badgeRt.anchorMax = new Vector2(1f, 1f);
            badgeRt.pivot = new Vector2(0.5f, 1f);
            badgeRt.anchoredPosition = new Vector2(0f, -12f);
            badgeRt.sizeDelta = new Vector2(-16f, 24f);
            var badgeTxt = badgeGo.AddComponent<Text>();
            badgeTxt.text = GetCategoryBadgeText(option);
            badgeTxt.fontSize = 15;
            badgeTxt.fontStyle = FontStyle.Bold;
            badgeTxt.alignment = TextAnchor.MiddleCenter;
            badgeTxt.color = GetCategoryBorderColor(option.Category);
            badgeTxt.font = koreanFont;

            // 2. 80x80 Icon Frame & Image
            var iconBgGo = new GameObject("IconFrame");
            iconBgGo.transform.SetParent(cardGo.transform, false);
            var iconBgRt = iconBgGo.AddComponent<RectTransform>();
            iconBgRt.anchorMin = new Vector2(0.5f, 1f);
            iconBgRt.anchorMax = new Vector2(0.5f, 1f);
            iconBgRt.pivot = new Vector2(0.5f, 1f);
            iconBgRt.anchoredPosition = new Vector2(0f, -42f);
            iconBgRt.sizeDelta = new Vector2(80f, 80f);
            var iconBgImg = iconBgGo.AddComponent<Image>();
            iconBgImg.sprite = SpriteHelper.GetOrCreateWhiteSprite();
            iconBgImg.color = new Color(0.06f, 0.08f, 0.12f, 0.95f);
            var iconOutline = iconBgGo.AddComponent<Outline>();
            iconOutline.effectColor = GetCategoryBorderColor(option.Category) * 0.8f;
            iconOutline.effectDistance = new Vector2(2f, -2f);

            var iconImgGo = new GameObject("IconImage");
            iconImgGo.transform.SetParent(iconBgGo.transform, false);
            var iconImgRt = iconImgGo.AddComponent<RectTransform>();
            iconImgRt.anchorMin = Vector2.zero;
            iconImgRt.anchorMax = Vector2.one;
            iconImgRt.sizeDelta = new Vector2(-6f, -6f);
            var iconImg = iconImgGo.AddComponent<Image>();
            iconImg.sprite = RewardIconHelper.GetOrCreateRewardIcon(option.Id, size: 80);
            iconImg.preserveAspect = true;

            // 3. Title Text (Bold)
            var titleGo = new GameObject("TitleText");
            titleGo.transform.SetParent(cardGo.transform, false);
            var titleRt = titleGo.AddComponent<RectTransform>();
            titleRt.anchorMin = new Vector2(0f, 1f);
            var uiCfg = Config.SkillConfigRepository.Instance.GetConfig()?.UiScale;
            float fontMul = (uiCfg != null && uiCfg.LevelUpFontScale > 0.01f) ? uiCfg.LevelUpFontScale : 1.0f;

            titleRt.anchorMax = new Vector2(1f, 1f);
            titleRt.pivot = new Vector2(0.5f, 1f);
            titleRt.anchoredPosition = new Vector2(0f, -132f);
            titleRt.sizeDelta = new Vector2(-20f, 34f);
            var titleTxt = titleGo.AddComponent<Text>();
            titleTxt.text = option.Title;
            titleTxt.fontSize = Mathf.RoundToInt(22 * fontMul);
            titleTxt.fontStyle = FontStyle.Bold;
            titleTxt.alignment = TextAnchor.MiddleCenter;
            titleTxt.color = Color.white;
            titleTxt.font = koreanFont;

            // 4. Description Text
            var descGo = new GameObject("DescText");
            descGo.transform.SetParent(cardGo.transform, false);
            var descRt = descGo.AddComponent<RectTransform>();
            descRt.anchorMin = new Vector2(0f, 0f);
            descRt.anchorMax = new Vector2(1f, 1f);
            descRt.pivot = new Vector2(0.5f, 0.5f);
            descRt.anchoredPosition = new Vector2(0f, -22f);
            descRt.sizeDelta = new Vector2(-24f, -230f);
            var descTxt = descGo.AddComponent<Text>();
            descTxt.text = option.Description;
            descTxt.fontSize = Mathf.RoundToInt(16 * fontMul);
            descTxt.alignment = TextAnchor.MiddleCenter;
            descTxt.color = new Color(0.92f, 0.95f, 1.0f, 1f);
            descTxt.font = koreanFont;

            // 5. Select Button Background & text at bottom
            var selectBtnBg = new GameObject("SelectBtnBg");
            selectBtnBg.transform.SetParent(cardGo.transform, false);
            var sBgRt = selectBtnBg.AddComponent<RectTransform>();
            sBgRt.anchorMin = new Vector2(0f, 0f);
            sBgRt.anchorMax = new Vector2(1f, 0f);
            sBgRt.pivot = new Vector2(0.5f, 0f);
            sBgRt.anchoredPosition = new Vector2(0f, 16f);
            sBgRt.sizeDelta = new Vector2(-36f, 44f);
            var sBgImg = selectBtnBg.AddComponent<Image>();
            sBgImg.sprite = SpriteHelper.GetOrCreateWhiteSprite();
            sBgImg.color = new Color(0.12f, 0.14f, 0.20f, 0.95f);
            var btnOutline = selectBtnBg.AddComponent<Outline>();
            btnOutline.effectColor = new Color(1f, 0.85f, 0.2f, 0.8f);
            btnOutline.effectDistance = new Vector2(1.5f, -1.5f);

            var sTxt = CreateTextChild(selectBtnBg.transform, $"[ {index + 1} ]  선 택", 18, Color.yellow, koreanFont);

            cardGo.SetActive(true);
            return cardGo;
        }

        private Text CreateTextChild(Transform parent, string text, int fontSize, Color color, Font font)
        {
            var go = new GameObject("Text");
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.sizeDelta = Vector2.zero;
            var txt = go.AddComponent<Text>();
            txt.text = text;
            txt.fontSize = fontSize;
            txt.fontStyle = FontStyle.Bold;
            txt.alignment = TextAnchor.MiddleCenter;
            txt.color = color;
            txt.font = font;
            return txt;
        }

        private Color GetCardColor(RewardCategory category)
        {
            switch (category)
            {
                case RewardCategory.EvolveSkill: return new Color(0.28f, 0.12f, 0.35f, 0.95f);
                case RewardCategory.NewActiveSkill: return new Color(0.12f, 0.22f, 0.35f, 0.95f);
                case RewardCategory.UpgradeActiveSkill: return new Color(0.14f, 0.26f, 0.24f, 0.95f);
                case RewardCategory.NewPassive:
                case RewardCategory.UpgradePassive: return new Color(0.25f, 0.22f, 0.12f, 0.95f);
                case RewardCategory.ConsumableBonus: return new Color(0.18f, 0.28f, 0.16f, 0.95f);
                default: return new Color(0.18f, 0.18f, 0.22f, 0.95f);
            }
        }

        private Color GetCategoryBorderColor(RewardCategory category)
        {
            switch (category)
            {
                case RewardCategory.EvolveSkill: return new Color(1f, 0.4f, 0.9f, 1f);
                case RewardCategory.NewActiveSkill: return new Color(0.4f, 0.8f, 1f, 1f);
                case RewardCategory.UpgradeActiveSkill: return new Color(0.4f, 1f, 0.6f, 1f);
                case RewardCategory.NewPassive:
                case RewardCategory.UpgradePassive: return new Color(1f, 0.85f, 0.3f, 1f);
                case RewardCategory.ConsumableBonus: return new Color(0.55f, 1f, 0.55f, 1f);
                default: return Color.white;
            }
        }

        private string GetCategoryBadgeText(SkillRewardOption opt)
        {
            switch (opt.Category)
            {
                case RewardCategory.EvolveSkill: return "★ 궁극 무기 진화 ★";
                case RewardCategory.NewActiveSkill: return "[ 신규 무기 획득 ]";
                case RewardCategory.UpgradeActiveSkill: return $"[ 무기 강화 Lv.{opt.CurrentLevel + 1} ]";
                case RewardCategory.NewPassive: return "[ 신규 패시브 획득 ]";
                case RewardCategory.UpgradePassive: return $"[ 패시브 강화 Lv.{opt.CurrentLevel + 1} ]";
                case RewardCategory.ConsumableBonus: return "[ ★ 원정대 특별 보급 ]";
                default: return "[ 능력 강화 ]";
            }
        }

        private void EnsureUiElements()
        {
            if (_panelRoot != null) return;

            // Ensure EventSystem exists for UI button interaction
            if (FindFirstObjectByType<UnityEngine.EventSystems.EventSystem>() == null)
            {
                var eventSystemGo = new GameObject("EventSystem");
                eventSystemGo.AddComponent<UnityEngine.EventSystems.EventSystem>();
                eventSystemGo.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
            }

            // Create Canvas
            var canvasGo = new GameObject("LevelUpCanvas");
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 20; // Above HUD
            _scaler = canvasGo.AddComponent<CanvasScaler>();
            _scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            _scaler.referenceResolution = new Vector2(1440f, 810f);
            _scaler.matchWidthOrHeight = 0.5f;
            ApplyUiScale();
            canvasGo.AddComponent<GraphicRaycaster>();

            _panelRoot = new GameObject("LevelUpPanelRoot");
            _panelRoot.transform.SetParent(canvasGo.transform, false);

            var panelRt = _panelRoot.AddComponent<RectTransform>();
            panelRt.anchorMin = Vector2.zero;
            panelRt.anchorMax = Vector2.one;
            panelRt.sizeDelta = Vector2.zero;

            // Dim Background with white sprite
            var bgImg = _panelRoot.AddComponent<Image>();
            bgImg.sprite = SpriteHelper.GetOrCreateWhiteSprite();
            bgImg.color = new Color(0.04f, 0.05f, 0.08f, 0.88f);

            // Header Title
            var titleGo = new GameObject("LevelUpHeader");
            titleGo.transform.SetParent(_panelRoot.transform, false);
            var titleRt = titleGo.AddComponent<RectTransform>();
            titleRt.anchorMin = new Vector2(0.5f, 1f);
            titleRt.anchorMax = new Vector2(0.5f, 1f);
            titleRt.pivot = new Vector2(0.5f, 1f);
            titleRt.anchoredPosition = new Vector2(0f, -48f);
            titleRt.sizeDelta = new Vector2(750f, 54f);
            var titleTxt = titleGo.AddComponent<Text>();
            titleTxt.text = "★ 레벨 업! 보상을 선택하세요 ★";
            titleTxt.fontSize = 30;
            titleTxt.fontStyle = FontStyle.Bold;
            titleTxt.alignment = TextAnchor.MiddleCenter;
            titleTxt.color = new Color(1f, 0.9f, 0.2f, 1f);
            titleTxt.font = FontHelper.GetKoreanFont();
            _headerGo = titleGo;

            // Cards Horizontal Layout Container
            var containerGo = new GameObject("CardsContainer");
            containerGo.transform.SetParent(_panelRoot.transform, false);
            var cRt = containerGo.AddComponent<RectTransform>();
            cRt.anchorMin = new Vector2(0.5f, 0.5f);
            cRt.anchorMax = new Vector2(0.5f, 0.5f);
            cRt.pivot = new Vector2(0.5f, 0.5f);
            cRt.anchoredPosition = new Vector2(0f, -20f);
            cRt.sizeDelta = new Vector2(960f, 450f);

            var hlg = containerGo.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 26f;
            hlg.childAlignment = TextAnchor.MiddleCenter;
            hlg.childControlWidth = false;
            hlg.childControlHeight = false;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;

            _cardsContainer = containerGo.transform;

            // In-Run Gold Reroll Button (Bottom Center)
            var rerollGo = new GameObject("RerollButton");
            rerollGo.transform.SetParent(_panelRoot.transform, false);
            var rRt = rerollGo.AddComponent<RectTransform>();
            rRt.anchorMin = new Vector2(0.5f, 0f);
            rRt.anchorMax = new Vector2(0.5f, 0f);
            rRt.pivot = new Vector2(0.5f, 0f);
            rRt.anchoredPosition = new Vector2(0f, 36f);
            rRt.sizeDelta = new Vector2(340f, 52f);
            var rImg = rerollGo.AddComponent<Image>();
            rImg.sprite = SpriteHelper.GetOrCreateWhiteSprite();
            rImg.color = new Color(0.62f, 0.42f, 0.12f, 0.98f);
            var rOutline = rerollGo.AddComponent<Outline>();
            rOutline.effectColor = new Color(1f, 0.85f, 0.25f, 0.9f);
            rOutline.effectDistance = new Vector2(2f, -2f);
            _rerollButton = rerollGo.AddComponent<Button>();
            _rerollButton.targetGraphic = rImg;
            _rerollButton.onClick.AddListener(TryRerollOptions);
            _rerollButtonText = CreateTextChild(rerollGo.transform, "🎲 카드 리롤 (50 G) [R]", 18, Color.white, FontHelper.GetKoreanFont());

            ApplyUiScale();
        }

        private int GetCurrentRerollCost() => BaseRerollGoldCost * (_rerollCountThisPopup + 1);

        private void RefreshRerollButton()
        {
            if (_rerollButton == null || _rerollButtonText == null) return;
            if (_gameSession == null)
            {
                _rerollButton.gameObject.SetActive(false);
                return;
            }

            _rerollButton.gameObject.SetActive(true);
            int cost = GetCurrentRerollCost();
            int remaining = MaxRerollsPerPopup - _rerollCountThisPopup;
            bool canAfford = remaining > 0 && _gameSession.GoldEarned >= cost;

            _rerollButton.interactable = canAfford;
            if (remaining <= 0)
            {
                _rerollButtonText.text = "🎲 리롤 횟수 소진 (0/3)";
                _rerollButtonText.color = new Color(0.65f, 0.65f, 0.65f);
            }
            else
            {
                _rerollButtonText.text = canAfford
                    ? $"🎲 카드 리롤 ({cost} G | 보유 {_gameSession.GoldEarned} G) [R]"
                    : $"💰 골드 부족 ({cost} G 필요 | 보유 {_gameSession.GoldEarned} G)";
                _rerollButtonText.color = canAfford ? Color.white : new Color(0.85f, 0.55f, 0.55f);
            }
        }

        public void TryRerollOptions()
        {
            if (_gameSession == null || _rewardManager == null || _playerView?.Entity == null) return;
            if (_rerollCountThisPopup >= MaxRerollsPerPopup) return;

            int cost = GetCurrentRerollCost();
            if (!_gameSession.TrySpendGold(cost)) return;

            _rerollExcludeBuffer.Clear();
            if (_currentOptions != null)
            {
                for (int i = 0; i < _currentOptions.Count; i++)
                {
                    if (_currentOptions[i].Category != RewardCategory.EvolveSkill)
                    {
                        _rerollExcludeBuffer.Add(_currentOptions[i].Id);
                    }
                }
            }

            _rerollCountThisPopup++;
            _currentOptions = _rewardManager.RollRewards(_playerView.Entity, count: 3, excludeIds: _rerollExcludeBuffer);
            PopulateCards();
            RefreshRerollButton();
            _playerView.EventBus?.Publish(new PlaySoundEvent(SoundEffectType.UiClick, 0.85f));
        }

        /// <summary>
        /// Called when the player selects a card option (0, 1, or 2).
        /// </summary>
        public void SelectOption(int optionIndex)
        {
            if (_currentOptions == null || optionIndex < 0 || optionIndex >= _currentOptions.Count)
                return;

            var selected = _currentOptions[optionIndex];
            _rewardManager.ApplyReward(_playerView.Entity, selected);

            // Synchronize growth with companions
            _playerView?.EventBus?.Publish(new HappyShoot.Domain.Events.CompanionRewardSyncEvent(selected.Category, selected.Id));

            Debug.Log($"[LevelUpUiView] Selected reward: {selected.Title}");

            // Close UI and resume game
            if (_panelRoot != null)
            {
                _panelRoot.SetActive(false);
            }

            HitStopManager.Instance?.CancelHitStop();
            TimeScaleManager.PopPause("level_up");
        }

        private void Update()
        {
            if (_panelRoot == null || !_panelRoot.activeSelf || _currentOptions == null || _currentOptions.Count == 0)
                return;

            bool key1 = false;
            bool key2 = false;
            bool key3 = false;

            // 1. Unity New Input System (Q, W, E above 1, 2, 3 digits & Numpad)
            var kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.digit1Key.wasPressedThisFrame || kb.numpad1Key.wasPressedThisFrame) key1 = true;
                if (kb.digit2Key.wasPressedThisFrame || kb.numpad2Key.wasPressedThisFrame) key2 = true;
                if (kb.digit3Key.wasPressedThisFrame || kb.numpad3Key.wasPressedThisFrame) key3 = true;
                if (kb.rKey.wasPressedThisFrame) TryRerollOptions();
            }

            // 2. Legacy Input Fallback
            try
            {
                if (Input.GetKeyDown(KeyCode.Alpha1) || Input.GetKeyDown(KeyCode.Keypad1)) key1 = true;
                if (Input.GetKeyDown(KeyCode.Alpha2) || Input.GetKeyDown(KeyCode.Keypad2)) key2 = true;
                if (Input.GetKeyDown(KeyCode.Alpha3) || Input.GetKeyDown(KeyCode.Keypad3)) key3 = true;
            }
            catch { /* Ignore if legacy input is disabled */ }

            if (key1 && _currentOptions.Count >= 1)
            {
                SelectOption(0);
            }
            else if (key2 && _currentOptions.Count >= 2)
            {
                SelectOption(1);
            }
            else if (key3 && _currentOptions.Count >= 3)
            {
                SelectOption(2);
            }
        }

        private void OnDestroy()
        {
            Domain.Settings.GameSettings.OnSettingsChanged -= ApplyUiScale;
            if (_levelSystem != null)
            {
                _levelSystem.OnLevelUp -= ShowLevelUpPopup;
            }
        }
    }
}
