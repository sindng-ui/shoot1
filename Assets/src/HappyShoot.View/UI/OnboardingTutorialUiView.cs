using TMPro;
using UnityEngine;
using UnityEngine.UI;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.Progression;
using HappyShoot.Domain.Save;
using HappyShoot.View.Player;
using HappyShoot.View.UI.Core;
using HappyShoot.View.Utils;

namespace HappyShoot.View.UI
{
    /// <summary>
    /// Non-blocking 30-second interactive 4-step onboarding tutorial mounted on UiLayer.Overlay SafeAreaRoot.
    /// Automatically adapts instructions between PC (Keyboard/Mouse) and Mobile (Touch),
    /// advances on real player actions, freezes timers while paused, and persists completion via UnifiedSaveManager.
    /// Zero Blur, 0-GC Update.
    /// </summary>
    public class OnboardingTutorialUiView : MonoBehaviour
    {
        private readonly OnboardingTutorialTracker _tracker = new OnboardingTutorialTracker();
        private UnifiedSaveManager _saveManager;
        private PlayerView _playerView;
        private PlayerDashController _dashController;
        private EventBus _eventBus;

        private GameObject _bannerRoot;
        private Image _stepIconImage;
        private TMP_Text _stepTitleText;
        private TMP_Text _stepBodyText;
        private TMP_Text _stepCountText;
        private Image _progressFillImg;
        private readonly Image[] _pipImages = new Image[OnboardingTutorialTracker.StepCount];
        private GameObject _skipBtnGo;

        private Vector3 _lastPlayerPos;
        private bool _hasLastPlayerPos;
        private float _completeToastTimer;
        private float _lastFillAmount = -1f;

        private static readonly Color PipActiveColor = new Color(1.0f, 0.86f, 0.28f, 1f);
        private static readonly Color PipDoneColor = new Color(0.32f, 0.92f, 0.55f, 1f);
        private static readonly Color PipIdleColor = new Color(0.26f, 0.30f, 0.40f, 0.85f);

        public OnboardingTutorialTracker Tracker => _tracker;

        public void Initialize(
            UnifiedSaveManager saveManager,
            PlayerView playerView,
            PlayerDashController dashController,
            EventBus eventBus)
        {
            _saveManager = saveManager;
            _playerView = playerView;
            _dashController = dashController;
            _eventBus = eventBus;

            BuildUi();
            _bannerRoot.SetActive(false);

            _tracker.OnStepChanged += HandleStepChanged;
            _tracker.OnCompleted += HandleCompleted;
            InputDevicePromptHelper.OnTouchModeChanged += HandleInputModeChanged;

            if (_dashController != null) _dashController.OnDashed += HandlePlayerDashed;
            if (_eventBus != null)
            {
                _eventBus.Subscribe<ExpGainedEvent>(HandleExpGained);
                _eventBus.Subscribe<PlayerLevelUpEvent>(HandleLevelUp);
                _eventBus.Subscribe<LeaderSwitchedEvent>(HandleLeaderSwitched);
                _eventBus.Subscribe<CompanionTacticsChangedEvent>(HandleTacticsChanged);
            }
        }

        private void OnDestroy()
        {
            _tracker.OnStepChanged -= HandleStepChanged;
            _tracker.OnCompleted -= HandleCompleted;
            InputDevicePromptHelper.OnTouchModeChanged -= HandleInputModeChanged;

            if (_dashController != null) _dashController.OnDashed -= HandlePlayerDashed;
            if (_eventBus != null)
            {
                _eventBus.Unsubscribe<ExpGainedEvent>(HandleExpGained);
                _eventBus.Unsubscribe<PlayerLevelUpEvent>(HandleLevelUp);
                _eventBus.Unsubscribe<LeaderSwitchedEvent>(HandleLeaderSwitched);
                _eventBus.Unsubscribe<CompanionTacticsChangedEvent>(HandleTacticsChanged);
            }
        }

        public void BeginIfNeeded()
        {
            if (_saveManager != null && _saveManager.IsTutorialCompleted)
            {
                return;
            }

            _tracker.Reset();
            _completeToastTimer = 0f;
            _hasLastPlayerPos = false;
            if (_skipBtnGo != null) _skipBtnGo.SetActive(true);
            if (_bannerRoot != null) _bannerRoot.SetActive(true);
            _tracker.Start();
        }

        private void Update()
        {
            if (_completeToastTimer > 0f)
            {
                _completeToastTimer -= Time.unscaledDeltaTime;
                if (_completeToastTimer <= 0f && _bannerRoot != null)
                {
                    _bannerRoot.SetActive(false);
                }
                return;
            }

            if (!_tracker.IsActive) return;

            bool paused = TimeScaleManager.IsPaused;
            if (!paused && _tracker.CurrentStep == TutorialStep.Move && _playerView != null)
            {
                Vector3 curPos = _playerView.transform.position;
                if (_hasLastPlayerPos)
                {
                    float delta = Vector3.Distance(curPos, _lastPlayerPos);
                    if (delta > 0.001f && delta < 5f)
                    {
                        _tracker.NotifyMovedDistance(delta);
                    }
                }
                _lastPlayerPos = curPos;
                _hasLastPlayerPos = true;
            }

            _tracker.Update(Time.unscaledDeltaTime, paused);

            if (_progressFillImg != null && _tracker.IsActive)
            {
                float targetFill = 1f - _tracker.StepProgressNormalized;
                if (Mathf.Abs(targetFill - _lastFillAmount) >= 0.012f || targetFill <= 0.001f || targetFill >= 0.999f)
                {
                    _lastFillAmount = targetFill;
                    _progressFillImg.fillAmount = targetFill;
                }
            }
        }

        private void HandlePlayerDashed() => _tracker.NotifyDashed();
        private void HandleExpGained(ExpGainedEvent _) => _tracker.NotifyExpOrLevelGained();
        private void HandleLevelUp(PlayerLevelUpEvent _) => _tracker.NotifyExpOrLevelGained();
        private void HandleLeaderSwitched(LeaderSwitchedEvent _) => _tracker.NotifyLeaderSwitchedOrTacticsChanged();
        private void HandleTacticsChanged(CompanionTacticsChangedEvent _) => _tracker.NotifyLeaderSwitchedOrTacticsChanged();
        private void HandleInputModeChanged(bool _)
        {
            if (_tracker.IsActive) RefreshStepVisuals(_tracker.CurrentStep);
        }

        private void HandleStepChanged(TutorialStep step)
        {
            if (step == TutorialStep.Completed) return;
            RefreshStepVisuals(step);
        }

        private void HandleCompleted(bool skipped)
        {
            _saveManager?.MarkTutorialCompleted();

            if (skipped)
            {
                if (_bannerRoot != null) _bannerRoot.SetActive(false);
                return;
            }

            if (_skipBtnGo != null) _skipBtnGo.SetActive(false);
            if (_stepIconImage != null) _stepIconImage.sprite = UiIconProvider.GetIcon(UiIconRichText.Trophy);
            if (_stepTitleText != null) _stepTitleText.text = "원정대 출격 준비 완료!";
            if (_stepBodyText != null) _stepBodyText.text = "보스를 격파하고 동료와 성좌 트리를 해금해 보세요!";
            if (_stepCountText != null) _stepCountText.text = "완료";
            if (_progressFillImg != null) _progressFillImg.fillAmount = 1f;
            for (int i = 0; i < _pipImages.Length; i++)
            {
                if (_pipImages[i] != null) _pipImages[i].color = PipDoneColor;
            }
            _completeToastTimer = 1.6f;
        }

        private void RefreshStepVisuals(TutorialStep step)
        {
            int idx = (int)step;
            if (_stepCountText != null) _stepCountText.text = $"{idx + 1} / {OnboardingTutorialTracker.StepCount}";

            for (int i = 0; i < _pipImages.Length; i++)
            {
                if (_pipImages[i] == null) continue;
                _pipImages[i].color = i < idx ? PipDoneColor : (i == idx ? PipActiveColor : PipIdleColor);
            }

            switch (step)
            {
                case TutorialStep.Move:
                    if (_stepIconImage != null) _stepIconImage.sprite = UiIconProvider.GetIcon(UiIconRichText.Gamepad);
                    if (_stepTitleText != null) _stepTitleText.text = "1단계 · 이동 & 자동 공격";
                    if (_stepBodyText != null) _stepBodyText.text = $"{InputDevicePromptHelper.MoveHint}으로 이동하세요 — 마법은 자동으로 발사됩니다!";
                    break;
                case TutorialStep.Dash:
                    if (_stepIconImage != null) _stepIconImage.sprite = UiIconProvider.GetIcon(UiIconRichText.Dash);
                    if (_stepTitleText != null) _stepTitleText.text = "2단계 · 무적 대시 회피";
                    if (_stepBodyText != null) _stepBodyText.text = $"{InputDevicePromptHelper.DashHint} 입력으로 적 공격을 무적 대시로 회피하세요!";
                    break;
                case TutorialStep.CollectExp:
                    if (_stepIconImage != null) _stepIconImage.sprite = UiIconProvider.GetIcon(UiIconRichText.Gem);
                    if (_stepTitleText != null) _stepTitleText.text = "3단계 · 경험치 흡수 & 진화";
                    if (_stepBodyText != null) _stepBodyText.text = "경험치 보석을 모아 레벨업하고 무기·패시브 조합으로 진화시키세요!";
                    break;
                case TutorialStep.SwitchAndTactics:
                    if (_stepIconImage != null) _stepIconImage.sprite = UiIconProvider.GetIcon(UiIconRichText.Party);
                    if (_stepTitleText != null) _stepTitleText.text = "4단계 · 3영웅 교대 & 전술";
                    if (_stepBodyText != null) _stepBodyText.text = $"{InputDevicePromptHelper.SwitchHint}으로 리더를 교대하고, {InputDevicePromptHelper.TacticsHint}로 동료 전술을 바꾸세요!";
                    break;
            }
        }

        private void BuildUi()
        {
            var canvasMgr = UiCanvasManager.EnsureInitialized();

            _bannerRoot = new GameObject("OnboardingTutorialBanner", typeof(RectTransform));
            var rt = _bannerRoot.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 1f);
            rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(0f, -92f);
            rt.sizeDelta = new Vector2(640f, 108f);
            canvasMgr.Mount(UiLayer.Overlay, rt, subPriority: 10, insideSafeArea: true);

            var bg = _bannerRoot.AddComponent<Image>();
            bg.sprite = SpriteHelper.GetOrCreateWhiteSprite();
            bg.color = new Color(0.06f, 0.09f, 0.16f, 0.92f);
            bg.raycastTarget = false;

            var outline = _bannerRoot.AddComponent<Outline>();
            outline.effectColor = new Color(1.0f, 0.84f, 0.28f, 0.90f);
            outline.effectDistance = new Vector2(2f, -2f);

            // Left Step Icon
            var iconGo = new GameObject("StepIcon", typeof(RectTransform));
            iconGo.transform.SetParent(_bannerRoot.transform, false);
            var iconRt = iconGo.GetComponent<RectTransform>();
            iconRt.anchorMin = new Vector2(0f, 0.5f);
            iconRt.anchorMax = new Vector2(0f, 0.5f);
            iconRt.pivot = new Vector2(0f, 0.5f);
            iconRt.anchoredPosition = new Vector2(16f, 2f);
            iconRt.sizeDelta = new Vector2(56f, 56f);
            _stepIconImage = iconGo.AddComponent<Image>();
            _stepIconImage.preserveAspect = true;
            _stepIconImage.raycastTarget = false;

            // Title & Step Counter
            _stepTitleText = UiTextFactory.Create(
                _bannerRoot.transform, "StepTitle", "", 20f, TextAlignmentOptions.MidlineLeft,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f),
                new Vector2(84f, -10f), new Vector2(-240f, 28f),
                new Color(1.0f, 0.90f, 0.35f, 1f), FontStyles.Bold, withOutline: true);

            _stepCountText = UiTextFactory.Create(
                _bannerRoot.transform, "StepCount", "1 / 4", 15f, TextAlignmentOptions.MidlineRight,
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-132f, -12f), new Vector2(70f, 24f),
                new Color(0.68f, 0.86f, 1f, 0.95f));

            // Body Text
            _stepBodyText = UiTextFactory.Create(
                _bannerRoot.transform, "StepBody", "", 16f, TextAlignmentOptions.MidlineLeft,
                new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(84f, -4f), new Vector2(-200f, 40f),
                new Color(0.94f, 0.96f, 1.0f, 1f), FontStyles.Normal);

            // Skip Button (Touch-friendly)
            _skipBtnGo = new GameObject("BtnSkipTutorial", typeof(RectTransform));
            _skipBtnGo.transform.SetParent(_bannerRoot.transform, false);
            var skipRt = _skipBtnGo.GetComponent<RectTransform>();
            skipRt.anchorMin = new Vector2(1f, 0.5f);
            skipRt.anchorMax = new Vector2(1f, 0.5f);
            skipRt.pivot = new Vector2(1f, 0.5f);
            skipRt.anchoredPosition = new Vector2(-14f, 4f);
            skipRt.sizeDelta = new Vector2(106f, 44f);
            var skipImg = _skipBtnGo.AddComponent<Image>();
            skipImg.sprite = SpriteHelper.GetOrCreateWhiteSprite();
            skipImg.color = new Color(0.24f, 0.28f, 0.38f, 0.95f);
            var skipBtn = _skipBtnGo.AddComponent<Button>();
            skipBtn.targetGraphic = skipImg;
            skipBtn.onClick.AddListener(() => _tracker.Skip());
            UiTextFactory.CreateStretch(_skipBtnGo.transform, "Label", "건너뛰기", 15f, new Color(0.9f, 0.92f, 0.98f));

            // 4 Step Progress Pips
            for (int i = 0; i < OnboardingTutorialTracker.StepCount; i++)
            {
                var pipGo = new GameObject($"Pip_{i}", typeof(RectTransform));
                pipGo.transform.SetParent(_bannerRoot.transform, false);
                var pipRt = pipGo.GetComponent<RectTransform>();
                pipRt.anchorMin = new Vector2(0f, 0f);
                pipRt.anchorMax = new Vector2(0f, 0f);
                pipRt.pivot = new Vector2(0f, 0f);
                pipRt.anchoredPosition = new Vector2(84f + i * 28f, 12f);
                pipRt.sizeDelta = new Vector2(20f, 6f);
                var pipImg = pipGo.AddComponent<Image>();
                pipImg.sprite = SpriteHelper.GetOrCreateWhiteSprite();
                pipImg.color = PipIdleColor;
                pipImg.raycastTarget = false;
                _pipImages[i] = pipImg;
            }

            // Bottom Timer Fill Bar
            var barBgGo = new GameObject("TimerBarBg", typeof(RectTransform));
            barBgGo.transform.SetParent(_bannerRoot.transform, false);
            var barBgRt = barBgGo.GetComponent<RectTransform>();
            barBgRt.anchorMin = new Vector2(0f, 0f);
            barBgRt.anchorMax = new Vector2(1f, 0f);
            barBgRt.pivot = new Vector2(0.5f, 0f);
            barBgRt.anchoredPosition = Vector2.zero;
            barBgRt.sizeDelta = new Vector2(0f, 4f);
            var barBgImg = barBgGo.AddComponent<Image>();
            barBgImg.sprite = SpriteHelper.GetOrCreateWhiteSprite();
            barBgImg.color = new Color(0.14f, 0.16f, 0.22f, 0.9f);
            barBgImg.raycastTarget = false;

            var barFillGo = new GameObject("TimerBarFill", typeof(RectTransform));
            barFillGo.transform.SetParent(barBgGo.transform, false);
            var barFillRt = barFillGo.GetComponent<RectTransform>();
            barFillRt.anchorMin = Vector2.zero;
            barFillRt.anchorMax = Vector2.one;
            barFillRt.sizeDelta = Vector2.zero;
            _progressFillImg = barFillGo.AddComponent<Image>();
            _progressFillImg.sprite = SpriteHelper.GetOrCreateWhiteSprite();
            _progressFillImg.type = Image.Type.Filled;
            _progressFillImg.fillMethod = Image.FillMethod.Horizontal;
            _progressFillImg.fillOrigin = 0;
            _progressFillImg.fillAmount = 1f;
            _progressFillImg.color = new Color(1.0f, 0.85f, 0.25f, 0.95f);
            _progressFillImg.raycastTarget = false;
        }
    }
}
