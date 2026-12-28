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
            if (_gameSession != null && _gameSession.IsSideScrollMode)
                return;

            _levelUpQueue.Enqueue(newLevel);

            // If already showing an active level-up card set, simply update the pending badge
            if (_panelRoot != null && _panelRoot.activeSelf && _levelUpQueue.IsActive)
            {
                RefreshHeaderAndQueueBadge(_levelUpQueue.ActiveLevel);
                return;
            }

            // Defer cleanly if another modal (chest, pause, victory, game over, title) is currently blocking the screen
            if (IsDeferredByBlockingModal())
            {
                return;
            }

            TryPresentNextQueuedLevel();
        }

        private bool IsDeferredByBlockingModal()
        {
            if (_gameSession != null)
            {
                var st = _gameSession.CurrentState;
                if (st == GameState.Victory || st == GameState.GameOver || st == GameState.Paused)
                    return true;
            }
            return TimeScaleManager.HasPauseReason("chest_popup") ||
                   TimeScaleManager.HasPauseReason("companion_unlock") ||
                   TimeScaleManager.HasPauseReason("pause_menu") ||
                   TimeScaleManager.HasPauseReason("stage_victory") ||
                   TimeScaleManager.HasPauseReason("game_over") ||
                   TimeScaleManager.HasPauseReason("title_menu");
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
            float luckBonus = _rewardManager.ActiveRelicManager != null ? _rewardManager.ActiveRelicManager.GetRarityLuckBonus() : 0f;
            _currentOptions = _rewardManager.RollRewards(_playerView.Entity, count: 3, excludeIds: null, playerLevel: targetLevel, isChestRoll: false, rarityLuckBonus: luckBonus);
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
                var cardGo = LevelUpCardViewBuilder.CreateCardObject(_cardsContainer, _currentOptions[i], i, SelectOption);
                _cardObjects.Add(cardGo);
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
            FantasyUiSkinHelper.ApplySlicedFrame(qBg, FantasyUiSkinHelper.PanelSlate, new Color(0.56f, 0.32f, 0.12f, 0.96f));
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
            FantasyUiSkinHelper.ApplySlicedFrame(rImg, FantasyUiSkinHelper.ButtonBevel, new Color(0.68f, 0.46f, 0.16f, 0.98f));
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

        public void ResetAndHide()
        {
            _levelUpQueue.Clear();
            _currentOptions = null;
            if (_panelRoot != null) _panelRoot.SetActive(false);
            TimeScaleManager.PopPause("level_up");
        }

        private void Update()
        {
            // Deferred open once blocking modals close
            if ((_panelRoot == null || !_panelRoot.activeSelf) && _levelUpQueue.HasPending && !IsDeferredByBlockingModal())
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
