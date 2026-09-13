using UnityEngine;
using UnityEngine.UI;
using HappyShoot.Domain.Events;

namespace HappyShoot.View.Bastion
{
    /// <summary>
    /// HUD Progress Bar for Act 2 Step 5 (Moving Rail-Shooter Escape).
    /// Displays the escape timeline progress (0% -> 100%), remaining time, and Carriage hull HP.
    /// Strictly modular and under 200 lines. Zero blur.
    /// </summary>
    public class CarriageEscapeProgressBarView : MonoBehaviour
    {
        private EventBus _eventBus;
        private CanvasGroup _canvasGroup;

        private RectTransform _progressFillRect;
        private RectTransform _carriageIconRect;
        private Text _progressText;
        private Text _healthText;
        private Image _healthFillImage;

        private float _currentProgress = 0f;
        private float _totalDuration = 45f;
        private float _currentHp = 3000f;
        private float _maxHp = 3000f;

        public void Initialize(EventBus eventBus, Transform canvasTransform)
        {
            _eventBus = eventBus;
            if (canvasTransform != null)
            {
                transform.SetParent(canvasTransform, false);
            }

            SetupUI();

            _eventBus?.Subscribe<CarriageProgressUpdatedEvent>(OnProgressUpdated);
            _eventBus?.Subscribe<CarriageDamagedEvent>(OnCarriageDamaged);
            _eventBus?.Subscribe<CarriageEscapedEvent>(OnCarriageEscaped);

            Hide(); // Initially hidden until escape starts
        }

        private void OnDestroy()
        {
            _eventBus?.Unsubscribe<CarriageProgressUpdatedEvent>(OnProgressUpdated);
            _eventBus?.Unsubscribe<CarriageDamagedEvent>(OnCarriageDamaged);
            _eventBus?.Unsubscribe<CarriageEscapedEvent>(OnCarriageEscaped);
        }

        private void SetupUI()
        {
            _canvasGroup = gameObject.GetComponent<CanvasGroup>() ?? gameObject.AddComponent<CanvasGroup>();

            var rootRect = gameObject.GetComponent<RectTransform>() ?? gameObject.AddComponent<RectTransform>();
            rootRect.anchorMin = new Vector2(0.5f, 1f);
            rootRect.anchorMax = new Vector2(0.5f, 1f);
            rootRect.pivot = new Vector2(0.5f, 1f);
            rootRect.anchoredPosition = new Vector2(0f, -25f);
            rootRect.sizeDelta = new Vector2(520f, 65f);

            // 1. Background Panel
            var bgGo = new GameObject("CarriageProgress_BG");
            bgGo.transform.SetParent(transform, false);
            var bgRect = bgGo.AddComponent<RectTransform>();
            bgRect.anchorMin = Vector2.zero;
            bgRect.anchorMax = Vector2.one;
            bgRect.sizeDelta = Vector2.zero;
            var bgImg = bgGo.AddComponent<Image>();
            bgImg.color = new Color(0.08f, 0.10f, 0.14f, 0.90f);

            // 2. Escape Progress Track Bar
            var trackGo = new GameObject("Track_BG");
            trackGo.transform.SetParent(transform, false);
            var trackRect = trackGo.AddComponent<RectTransform>();
            trackRect.anchorMin = new Vector2(0.05f, 0.45f);
            trackRect.anchorMax = new Vector2(0.95f, 0.75f);
            trackRect.sizeDelta = Vector2.zero;
            var trackImg = trackGo.AddComponent<Image>();
            trackImg.color = new Color(0.20f, 0.22f, 0.28f, 1f);

            // 3. Progress Fill
            var fillGo = new GameObject("Track_Fill");
            fillGo.transform.SetParent(trackGo.transform, false);
            _progressFillRect = fillGo.AddComponent<RectTransform>();
            _progressFillRect.anchorMin = Vector2.zero;
            _progressFillRect.anchorMax = new Vector2(0f, 1f);
            _progressFillRect.sizeDelta = Vector2.zero;
            var fillImg = fillGo.AddComponent<Image>();
            fillImg.color = new Color(0.25f, 0.85f, 0.95f, 1f);

            // 4. Moving Mini Carriage Icon
            var iconGo = new GameObject("MiniCarriageIcon");
            iconGo.transform.SetParent(trackGo.transform, false);
            _carriageIconRect = iconGo.AddComponent<RectTransform>();
            _carriageIconRect.anchorMin = new Vector2(0f, 0.5f);
            _carriageIconRect.anchorMax = new Vector2(0f, 0.5f);
            _carriageIconRect.pivot = new Vector2(0.5f, 0.5f);
            _carriageIconRect.sizeDelta = new Vector2(24f, 24f);
            var iconText = iconGo.AddComponent<Text>();
            iconText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            iconText.text = "🚂";
            iconText.fontSize = 18;
            iconText.alignment = TextAnchor.MiddleCenter;

            // 5. Destination Portal Icon
            var portalGo = new GameObject("PortalIcon");
            portalGo.transform.SetParent(trackGo.transform, false);
            var portalRect = portalGo.AddComponent<RectTransform>();
            portalRect.anchorMin = new Vector2(1f, 0.5f);
            portalRect.anchorMax = new Vector2(1f, 0.5f);
            portalRect.pivot = new Vector2(0.5f, 0.5f);
            portalRect.sizeDelta = new Vector2(24f, 24f);
            var portalText = portalGo.AddComponent<Text>();
            portalText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            portalText.text = "🌀";
            portalText.fontSize = 18;
            portalText.alignment = TextAnchor.MiddleCenter;

            // 6. Header Progress Label (Time & %)
            var lblGo = new GameObject("ProgressLabel");
            lblGo.transform.SetParent(transform, false);
            var lblRect = lblGo.AddComponent<RectTransform>();
            lblRect.anchorMin = new Vector2(0.05f, 0.78f);
            lblRect.anchorMax = new Vector2(0.95f, 1.0f);
            lblRect.sizeDelta = Vector2.zero;
            _progressText = lblGo.AddComponent<Text>();
            _progressText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            _progressText.fontSize = 13;
            _progressText.color = new Color(0.95f, 0.95f, 0.75f, 1f);
            _progressText.alignment = TextAnchor.MiddleCenter;
            _progressText.text = "⚡ 차원 탈출 작전 진행 중: 0% (45.0s)";

            // 7. Health Text & Mini Bar
            var hpGo = new GameObject("CarriageHealthLabel");
            hpGo.transform.SetParent(transform, false);
            var hpRect = hpGo.AddComponent<RectTransform>();
            hpRect.anchorMin = new Vector2(0.05f, 0.05f);
            hpRect.anchorMax = new Vector2(0.95f, 0.35f);
            hpRect.sizeDelta = Vector2.zero;
            _healthText = hpGo.AddComponent<Text>();
            _healthText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            _healthText.fontSize = 12;
            _healthText.color = new Color(0.4f, 0.9f, 0.5f, 1f);
            _healthText.alignment = TextAnchor.MiddleCenter;
            _healthText.text = "🛡️ 마차 내구도: 3,000 / 3,000 (100%)";
        }

        public void Show()
        {
            if (_canvasGroup != null)
            {
                _canvasGroup.alpha = 1f;
                _canvasGroup.blocksRaycasts = true;
            }
        }

        public void Hide()
        {
            if (_canvasGroup != null)
            {
                _canvasGroup.alpha = 0f;
                _canvasGroup.blocksRaycasts = false;
            }
        }

        private void OnProgressUpdated(CarriageProgressUpdatedEvent evt)
        {
            _currentProgress = evt.Progress;
            if (_progressFillRect != null)
            {
                _progressFillRect.anchorMax = new Vector2(_currentProgress, 1f);
            }
            if (_carriageIconRect != null)
            {
                _carriageIconRect.anchorMin = new Vector2(_currentProgress, 0.5f);
                _carriageIconRect.anchorMax = new Vector2(_currentProgress, 0.5f);
            }
            if (_progressText != null)
            {
                int pct = Mathf.RoundToInt(_currentProgress * 100f);
                _progressText.text = $"⚡ 차원 탈출 작전: {pct}% (남은 시간: {evt.RemainingTime:F1}s)";
            }
        }

        private void OnCarriageDamaged(CarriageDamagedEvent evt)
        {
            _currentHp = evt.CurrentHealth;
            _maxHp = evt.MaxHealth;
            if (_healthText != null)
            {
                float ratio = _maxHp > 0f ? _currentHp / _maxHp : 0f;
                int pct = Mathf.RoundToInt(ratio * 100f);
                _healthText.text = $"🛡️ 마차 내구도: {Mathf.CeilToInt(_currentHp):N0} / {Mathf.CeilToInt(_maxHp):N0} ({pct}%)";
                _healthText.color = ratio > 0.5f ? new Color(0.4f, 0.9f, 0.5f, 1f) :
                                   ratio > 0.25f ? new Color(0.95f, 0.75f, 0.2f, 1f) :
                                   new Color(0.95f, 0.25f, 0.25f, 1f);
            }
        }

        private void OnCarriageEscaped(CarriageEscapedEvent evt)
        {
            if (_progressText != null)
            {
                _progressText.text = "🌀 차원 포탈 돌입 완료! 탈출 성공!";
                _progressText.color = new Color(0.2f, 1f, 0.6f, 1f);
            }
        }
    }
}
