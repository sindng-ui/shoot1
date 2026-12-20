using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.Leveling;
using HappyShoot.Domain.Session;
using HappyShoot.View.Player;
using HappyShoot.View.UI.Core;
using HappyShoot.View.Utils;

namespace HappyShoot.View.UI
{
    /// <summary>
    /// Level-Up 3-choice reward popup mounted on UiLayer.Popup (1920x1080, FullBleed Backdrop + SafeArea Content).
    /// Integrates lossless FIFO LevelUpQueue for simultaneous multi-level-up bursts, header pending badge,
    /// chest_popup deferral, 0.15s key debounce, TextMeshProUGUI + sprite icons, and dynamic PC/Mobile hints.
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
        private readonly LevelUpQueue _levelUpQueue = new LevelUpQueue();
        private List<SkillRewardOption> _currentOptions;
        private readonly List<GameObject> _cardObjects = new List<GameObject>(3);
        private readonly HashSet<string> _rerollExcludeBuffer = new HashSet<string>();

        private RectTransform _safeContentRoot;
        private GameObject _headerGo;
        private TMP_Text _headerTitleText;
        private GameObject _queueBadgeGo;
        private TMP_Text _queueBadgeText;
        private Button _rerollButton;
        private TMP_Text _rerollButtonText;
        private int _rerollCountThisPopup;
        private float _openUnscaledTime;
        private const float InputDebounceSeconds = 0.15f;
        private const int MaxRerollsPerPopup = 3;
        private const int BaseRerollGoldCost = 50;

        public LevelSystem LevelSystem => _levelSystem;
        public SkillRewardManager RewardManager => _rewardManager;
        public LevelUpQueue Queue => _levelUpQueue;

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
            _levelUpQueue.Clear();

            if (_levelSystem != null)
            {
                _levelSystem.OnLevelUp += ShowLevelUpPopup;
            }

            EnsureUiElements();
            ApplyUiScale();
            Domain.Settings.GameSettings.OnSettingsChanged += ApplyUiScale;
            InputDevicePromptHelper.OnTouchModeChanged += OnInputModeChanged;

            if (_panelRoot != null)
            {
                _panelRoot.SetActive(false);
            }
        }

        private void OnInputModeChanged(bool _)
        {
            if (_panelRoot != null && _panelRoot.activeSelf)
            {
                RefreshRerollButton();
            }
        }

        private void ApplyUiScale()
        {
            var uiCfg = Config.SkillConfigRepository.Instance.GetConfig()?.UiScale;
            float baseScale = Domain.Settings.GameSettings.UiScale;
            float cardScaleMul = (uiCfg != null && uiCfg.LevelUpCardScale > 0.01f) ? uiCfg.LevelUpCardScale : 1.0f;
            float headerScaleMul = (uiCfg != null && uiCfg.LevelUpHeaderScale > 0.01f) ? uiCfg.LevelUpHeaderScale : 1.0f;

            float effectiveScale = Mathf.Clamp(0.92f + (baseScale - 1.0f) * 0.22f, 0.85f, 1.18f) * cardScaleMul;

            if (_cardsContainer != null) _cardsContainer.localScale = Vector3.one * effectiveScale;
            if (_headerGo != null) _headerGo.transform.localScale = Vector3.one * Mathf.Min(1.22f, effectiveScale) * headerScaleMul;
        }

        /// <summary>
        /// Enqueues a level-up reward selection into the lossless FIFO queue.
        /// If another level-up popup is already visible, increments the remaining badge without dropping rewards.
        /// </summary>
        public void ShowLevelUpPopup(int newLevel)
        {
            if (_rewardManager == null || _playerView == null || _playerView.Entity == null)
                return;

            // In Side-Scrolling Dimension Mode: suppress 3-choice popup entirely
            if (SideScroll.SideScrollModeController.Instance != null && SideScroll.SideScrollModeController.Instance.IsActive)
                return;

            _levelUpQueue.Enqueue(newLevel);

            // If already showing an active level-up card set, simply update the pending badge
            if (_panelRoot != null && _panelRoot.activeSelf && _levelUpQueue.IsActive)
            {
                RefreshHeaderAndQueueBadge(_levelUpQueue.ActiveLevel);
                return;
            }

            // Defer cleanly if Treasure Chest popup is currently blocking the screen
            if (TimeScaleManager.HasPauseReason("chest_popup"))
            {
                return;
            }

            TryPresentNextQueuedLevel();
        }

        private void TryPresentNextQueuedLevel()
        {
            if (!_levelUpQueue.TryBeginNext(out int nextLevel))
                return;

            PresentActiveLevel(nextLevel);
        }

        private void PresentActiveLevel(int targetLevel)
        {
            if (_rewardManager == null || _playerView == null || _playerView.Entity == null)
            {
                CloseAndResume();
                return;
            }

            _rerollCountThisPopup = 0;
            _currentOptions = _rewardManager.RollRewards(_playerView.Entity, count: 3);
            if (_currentOptions == null || _currentOptions.Count == 0)
            {
                _levelUpQueue.Clear();
                CloseAndResume();
                return;
            }

            EnsureUiElements();
            RefreshHeaderAndQueueBadge(targetLevel);
            PopulateCards();
            RefreshRerollButton();

            _openUnscaledTime = Time.unscaledTime;

            if (_panelRoot != null)
            {
                _panelRoot.SetActive(true);
            }

            _playerView.EventBus?.Publish(new PlaySoundEvent(SoundEffectType.LevelUp));

            HitStopManager.Instance?.CancelHitStop();
            TimeScaleManager.PushPause("level_up");

            Debug.Log($"[LevelUpUiView] Level Up to Lv.{targetLevel}! Showing {_currentOptions.Count} cards (Queued remaining: {_levelUpQueue.PendingCount}).");
        }

        private void RefreshHeaderAndQueueBadge(int activeLevel)
        {
            string star = UiIconRichText.Tag(UiIconRichText.Star);
            if (_headerTitleText != null)
            {
                _headerTitleText.text = $"{star} 레벨 업! (Lv.{activeLevel}) 보상을 선택하세요 {star}";
            }

            if (_queueBadgeGo != null && _queueBadgeText != null)
            {
                int pending = _levelUpQueue.PendingCount;
                _queueBadgeGo.SetActive(pending > 0);
                if (pending > 0)
                {
                    _queueBadgeText.text = $"{UiIconRichText.Tag(UiIconRichText.Chest)} 대기 중인 보상 +{pending}";
                }
            }
        }

        private void PopulateCards()
        {
            if (_cardsContainer == null || _currentOptions == null) return;

            for (int i = 0; i < _cardObjects.Count; i++)
            {
                if (_cardObjects[i] != null) Destroy(_cardObjects[i]);
            }
            _cardObjects.Clear();

            for (int i = 0; i < _currentOptions.Count; i++)
            {
                var cardGo = CreateCardObject(_cardsContainer, _currentOptions[i], i);
                _cardObjects.Add(cardGo);
            }
        }

        private GameObject CreateCardObject(Transform parent, SkillRewardOption option, int index)
        {
            var cardGo = new GameObject($"Card_{index}_{option.Id}");
            cardGo.transform.SetParent(parent, false);

            var rt = cardGo.AddComponent<RectTransform>();
            rt.sizeDelta = new Vector2(340f, 500f);

            var le = cardGo.AddComponent<LayoutElement>();
            le.preferredWidth = 340f;
            le.preferredHeight = 500f;
            le.minWidth = 340f;
            le.minHeight = 500f;

            var img = cardGo.AddComponent<Image>();
            img.sprite = SpriteHelper.GetOrCreateWhiteSprite();
            img.color = GetCardColor(option.Category);

            var btn = cardGo.AddComponent<Button>();
            btn.targetGraphic = img;
            var colors = btn.colors;
            colors.highlightedColor = new Color(1.18f, 1.18f, 1.18f, 1f);
            colors.pressedColor = new Color(0.72f, 0.72f, 0.72f, 1f);
            btn.colors = colors;
            btn.onClick.AddListener(() => SelectOption(index));

            var outline = cardGo.AddComponent<Outline>();
            outline.effectColor = GetCategoryBorderColor(option.Category);
            outline.effectDistance = new Vector2(3f, -3f);

            var uiCfg = Config.SkillConfigRepository.Instance.GetConfig()?.UiScale;
            float fontMul = (uiCfg != null && uiCfg.LevelUpFontScale > 0.01f) ? uiCfg.LevelUpFontScale : 1.0f;

            // 1. Top Category Badge
            UiTextFactory.Create(
                cardGo.transform, "BadgeText", GetCategoryBadgeText(option), 18f, TextAlignmentOptions.Center,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -14f), new Vector2(-18f, 30f),
                GetCategoryBorderColor(option.Category), FontStyles.Bold, withOutline: false);

            // 2. 96x96 Icon Frame & Image
            var iconBgGo = new GameObject("IconFrame");
            iconBgGo.transform.SetParent(cardGo.transform, false);
            var iconBgRt = iconBgGo.AddComponent<RectTransform>();
            iconBgRt.anchorMin = new Vector2(0.5f, 1f);
            iconBgRt.anchorMax = new Vector2(0.5f, 1f);
            iconBgRt.pivot = new Vector2(0.5f, 1f);
            iconBgRt.anchoredPosition = new Vector2(0f, -52f);
            iconBgRt.sizeDelta = new Vector2(96f, 96f);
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
            iconImgRt.sizeDelta = new Vector2(-8f, -8f);
            var iconImg = iconImgGo.AddComponent<Image>();
            iconImg.sprite = RewardIconHelper.GetOrCreateRewardIcon(option.Id, size: 80);
            iconImg.preserveAspect = true;
            iconImg.raycastTarget = false;

            // 3. Title Text
            string categoryIcon = GetCategoryInlineIcon(option.Category);
            UiTextFactory.Create(
                cardGo.transform, "TitleText", $"{categoryIcon} {option.Title}", 25f * fontMul, TextAlignmentOptions.Center,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -162f), new Vector2(-24f, 44f),
                Color.white, FontStyles.Bold, withOutline: true);

            // 4. Description Text
            UiTextFactory.Create(
                cardGo.transform, "DescText", option.Description, 19f * fontMul, TextAlignmentOptions.Center,
                new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, -24f), new Vector2(-28f, -274f),
                new Color(0.92f, 0.95f, 1.0f, 1f), FontStyles.Normal, withOutline: false);

            // 5. Select Button Footer
            var selectBtnBg = new GameObject("SelectBtnBg");
            selectBtnBg.transform.SetParent(cardGo.transform, false);
            var sBgRt = selectBtnBg.AddComponent<RectTransform>();
            sBgRt.anchorMin = new Vector2(0f, 0f);
            sBgRt.anchorMax = new Vector2(1f, 0f);
            sBgRt.pivot = new Vector2(0.5f, 0f);
            sBgRt.anchoredPosition = new Vector2(0f, 20f);
            sBgRt.sizeDelta = new Vector2(-40f, 54f);
            var sBgImg = selectBtnBg.AddComponent<Image>();
            sBgImg.sprite = SpriteHelper.GetOrCreateWhiteSprite();
            sBgImg.color = new Color(0.12f, 0.14f, 0.20f, 0.95f);
            sBgImg.raycastTarget = false;
            var btnOutline = selectBtnBg.AddComponent<Outline>();
            btnOutline.effectColor = new Color(1f, 0.85f, 0.2f, 0.8f);
            btnOutline.effectDistance = new Vector2(1.5f, -1.5f);

            string selectLabel = InputDevicePromptHelper.IsTouchMode ? "터치하여 선택" : $"[ {index + 1} ]  선 택";
            UiTextFactory.CreateStretch(selectBtnBg.transform, "Label", selectLabel, 21f, Color.yellow);

            cardGo.SetActive(true);
            return cardGo;
        }

        private static string GetCategoryInlineIcon(RewardCategory category)
        {
            switch (category)
            {
                case RewardCategory.EvolveSkill: return UiIconRichText.Tag(UiIconRichText.Star);
                case RewardCategory.NewActiveSkill:
                case RewardCategory.UpgradeActiveSkill: return UiIconRichText.Tag(UiIconRichText.Sword);
                case RewardCategory.NewPassive:
                case RewardCategory.UpgradePassive: return UiIconRichText.Tag(UiIconRichText.Shield);
                case RewardCategory.ConsumableBonus: return UiIconRichText.Tag(UiIconRichText.Chest);
                default: return UiIconRichText.Tag(UiIconRichText.Star);
            }
        }

        private Color GetCardColor(RewardCategory category)
        {
            switch (category)
            {
                case RewardCategory.EvolveSkill: return new Color(0.28f, 0.12f, 0.35f, 0.96f);
                case RewardCategory.NewActiveSkill: return new Color(0.12f, 0.22f, 0.35f, 0.96f);
                case RewardCategory.UpgradeActiveSkill: return new Color(0.14f, 0.26f, 0.24f, 0.96f);
                case RewardCategory.NewPassive:
                case RewardCategory.UpgradePassive: return new Color(0.25f, 0.22f, 0.12f, 0.96f);
                case RewardCategory.ConsumableBonus: return new Color(0.18f, 0.28f, 0.16f, 0.96f);
                default: return new Color(0.18f, 0.18f, 0.22f, 0.96f);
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
            string star = UiIconRichText.Tag(UiIconRichText.Star);
            switch (opt.Category)
            {
                case RewardCategory.EvolveSkill: return $"{star} 궁극 무기 진화 {star}";
                case RewardCategory.NewActiveSkill: return "[ 신규 무기 획득 ]";
                case RewardCategory.UpgradeActiveSkill: return $"[ 무기 강화 Lv.{opt.CurrentLevel + 1} ]";
                case RewardCategory.NewPassive: return "[ 신규 패시브 획득 ]";
                case RewardCategory.UpgradePassive: return $"[ 패시브 강화 Lv.{opt.CurrentLevel + 1} ]";
                case RewardCategory.ConsumableBonus: return $"[ {star} 원정대 특별 보급 ]";
                default: return "[ 능력 강화 ]";
            }
        }

        private void EnsureUiElements()
        {
            if (_panelRoot != null) return;

            var canvasMgr = UiCanvasManager.EnsureInitialized();
            _panelRoot = canvasMgr.CreateModalRoot(
                UiLayer.Popup, "LevelUpPanelRoot", subPriority: 10,
                backdropColor: new Color(0.04f, 0.05f, 0.08f, 0.88f),
                out _safeContentRoot);

            // Header Container
            _headerGo = new GameObject("LevelUpHeader", typeof(RectTransform));
            _headerGo.transform.SetParent(_safeContentRoot, false);
            var headerRt = _headerGo.GetComponent<RectTransform>();
            headerRt.anchorMin = new Vector2(0.5f, 1f);
            headerRt.anchorMax = new Vector2(0.5f, 1f);
            headerRt.pivot = new Vector2(0.5f, 1f);
            headerRt.anchoredPosition = new Vector2(0f, -44f);
            headerRt.sizeDelta = new Vector2(960f, 100f);

            string star = UiIconRichText.Tag(UiIconRichText.Star);
            _headerTitleText = UiTextFactory.Create(
                _headerGo.transform, "TitleText", $"{star} 레벨 업! 보상을 선택하세요 {star}", 36f, TextAlignmentOptions.Center,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                Vector2.zero, new Vector2(920f, 52f),
                new Color(1f, 0.9f, 0.2f, 1f), FontStyles.Bold, withOutline: true);

            // Multi-Level-Up Queue Pill Badge
            _queueBadgeGo = new GameObject("QueuePendingBadge", typeof(RectTransform));
            _queueBadgeGo.transform.SetParent(_headerGo.transform, false);
            var qRt = _queueBadgeGo.GetComponent<RectTransform>();
            qRt.anchorMin = new Vector2(0.5f, 0f);
            qRt.anchorMax = new Vector2(0.5f, 0f);
            qRt.pivot = new Vector2(0.5f, 0f);
            qRt.anchoredPosition = new Vector2(0f, 4f);
            qRt.sizeDelta = new Vector2(300f, 36f);

            var qBg = _queueBadgeGo.AddComponent<Image>();
            qBg.sprite = SpriteHelper.GetOrCreateWhiteSprite();
            qBg.color = new Color(0.52f, 0.28f, 0.08f, 0.95f);
            var qOut = _queueBadgeGo.AddComponent<Outline>();
            qOut.effectColor = new Color(1f, 0.85f, 0.25f, 0.95f);
            qOut.effectDistance = new Vector2(1.5f, -1.5f);

            _queueBadgeText = UiTextFactory.CreateStretch(
                _queueBadgeGo.transform, "QueueText", "", 19f, new Color(1f, 0.96f, 0.72f, 1f));
            _queueBadgeGo.SetActive(false);

            // Cards Horizontal Layout Container
            var containerGo = new GameObject("CardsContainer", typeof(RectTransform));
            containerGo.transform.SetParent(_safeContentRoot, false);
            var cRt = containerGo.GetComponent<RectTransform>();
            cRt.anchorMin = new Vector2(0.5f, 0.5f);
            cRt.anchorMax = new Vector2(0.5f, 0.5f);
            cRt.pivot = new Vector2(0.5f, 0.5f);
            cRt.anchoredPosition = new Vector2(0f, -10f);
            cRt.sizeDelta = new Vector2(1140f, 520f);

            var hlg = containerGo.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 32f;
            hlg.childAlignment = TextAnchor.MiddleCenter;
            hlg.childControlWidth = false;
            hlg.childControlHeight = false;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;
            _cardsContainer = containerGo.transform;

            // In-Run Gold Reroll Button
            var rerollGo = new GameObject("RerollButton", typeof(RectTransform));
            rerollGo.transform.SetParent(_safeContentRoot, false);
            var rRt = rerollGo.GetComponent<RectTransform>();
            rRt.anchorMin = new Vector2(0.5f, 0f);
            rRt.anchorMax = new Vector2(0.5f, 0f);
            rRt.pivot = new Vector2(0.5f, 0f);
            rRt.anchoredPosition = new Vector2(0f, 44f);
            rRt.sizeDelta = new Vector2(460f, 64f);
            var rImg = rerollGo.AddComponent<Image>();
            rImg.sprite = SpriteHelper.GetOrCreateWhiteSprite();
            rImg.color = new Color(0.62f, 0.42f, 0.12f, 0.98f);
            var rOutline = rerollGo.AddComponent<Outline>();
            rOutline.effectColor = new Color(1f, 0.85f, 0.25f, 0.9f);
            rOutline.effectDistance = new Vector2(2f, -2f);
            _rerollButton = rerollGo.AddComponent<Button>();
            _rerollButton.targetGraphic = rImg;
            _rerollButton.onClick.AddListener(TryRerollOptions);
            _rerollButtonText = UiTextFactory.CreateStretch(rerollGo.transform, "Label", "", 21f, Color.white);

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
            string dice = UiIconRichText.Tag(UiIconRichText.Reroll);
            string gold = UiIconRichText.Tag(UiIconRichText.Gold);
            if (remaining <= 0)
            {
                _rerollButtonText.text = $"{dice} 리롤 횟수 소진 (0/3)";
                _rerollButtonText.color = new Color(0.65f, 0.65f, 0.65f);
            }
            else
            {
                _rerollButtonText.text = canAfford
                    ? $"{dice} 카드 리롤 ({cost} G | 보유 {_gameSession.GoldEarned} G) {InputDevicePromptHelper.RerollHint}"
                    : $"{gold} 골드 부족 ({cost} G 필요 | 보유 {_gameSession.GoldEarned} G)";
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

        public void SelectOption(int optionIndex)
        {
            if (_currentOptions == null || optionIndex < 0 || optionIndex >= _currentOptions.Count)
                return;

            var selected = _currentOptions[optionIndex];
            _rewardManager.ApplyReward(_playerView.Entity, selected);
            _playerView?.EventBus?.Publish(new HappyShoot.Domain.Events.CompanionRewardSyncEvent(selected.Category, selected.Id));

            Debug.Log($"[LevelUpUiView] Selected reward: {selected.Title}");

            // Seamlessly present the next queued level-up (with freshly rolled cards reflecting the new upgrade!)
            if (_levelUpQueue.CompleteCurrentAndTryNext(out int nextLevel))
            {
                PresentActiveLevel(nextLevel);
                return;
            }

            CloseAndResume();
        }

        private void CloseAndResume()
        {
            if (_panelRoot != null) _panelRoot.SetActive(false);
            HitStopManager.Instance?.CancelHitStop();
            TimeScaleManager.PopPause("level_up");
            Player.PlayerInputHandler.SuppressActionInputs(0.12f);
        }

        private void Update()
        {
            // Deferred open once Treasure Chest popup closes
            if ((_panelRoot == null || !_panelRoot.activeSelf) && _levelUpQueue.HasPending && !TimeScaleManager.HasPauseReason("chest_popup"))
            {
                TryPresentNextQueuedLevel();
                return;
            }

            if (_panelRoot == null || !_panelRoot.activeSelf || _currentOptions == null || _currentOptions.Count == 0)
                return;

            // 0.15s debounce prevents accidental key bleed across chained queued level-ups
            if (Time.unscaledTime - _openUnscaledTime < InputDebounceSeconds)
                return;

            bool key1 = false, key2 = false, key3 = false;
            var kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.digit1Key.wasPressedThisFrame || kb.numpad1Key.wasPressedThisFrame) key1 = true;
                if (kb.digit2Key.wasPressedThisFrame || kb.numpad2Key.wasPressedThisFrame) key2 = true;
                if (kb.digit3Key.wasPressedThisFrame || kb.numpad3Key.wasPressedThisFrame) key3 = true;
                if (kb.rKey.wasPressedThisFrame) TryRerollOptions();
            }

            if (key1 && _currentOptions.Count >= 1) SelectOption(0);
            else if (key2 && _currentOptions.Count >= 2) SelectOption(1);
            else if (key3 && _currentOptions.Count >= 3) SelectOption(2);
        }

        private void OnDestroy()
        {
            Domain.Settings.GameSettings.OnSettingsChanged -= ApplyUiScale;
            InputDevicePromptHelper.OnTouchModeChanged -= OnInputModeChanged;
            if (_levelSystem != null) _levelSystem.OnLevelUp -= ShowLevelUpPopup;
        }
    }
}
