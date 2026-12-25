using TMPro;
using UnityEngine;
using UnityEngine.UI;
using HappyShoot.Domain.Events;
using HappyShoot.View.UI.Core;

namespace HappyShoot.View.Bastion
{
    /// <summary>
    /// HUD Progress Bar for Act 2 Step 5 (Moving Rail-Shooter Escape), mounted on UiLayer.Hud SafeAreaRoot.
    /// Uses crisp sprite icons for Carriage/Portal and TextMeshProUGUI (zero LegacyRuntime.ttf, zero emojis, zero blur).
    /// </summary>
    public class CarriageEscapeProgressBarView : MonoBehaviour
    {
        private EventBus _eventBus;
        private CanvasGroup _canvasGroup;

        private RectTransform _progressFillRect;
        private RectTransform _carriageIconRect;
        private TMP_Text _progressText;
        private TMP_Text _healthText;

        private float _currentProgress = 0f;
        private float _appliedProgress = -1f;
        private float _currentHp = 3000f;
        private float _maxHp = 3000f;
        private int _cachedProgressPct = -1;
        private int _cachedRemTenths = -1;
        private int _cachedHpInt = -1;
        private int _cachedMaxHpInt = -1;
        private static readonly string ProgressFormat = UiIconRichText.Tag(UiIconRichText.Lightning) + " 차원 탈출 작전: {0}% (남은 시간: {1:1}s)";
        private static readonly string HealthFormat = UiIconRichText.Tag(UiIconRichText.Shield) + " 마차 내구도: {0} / {1} ({2}%)";

        public RectTransform RootRect => GetComponent<RectTransform>();

        public void Initialize(EventBus eventBus, Transform canvasTransform)
        {
            _eventBus = eventBus;
            SetupUI();

            _eventBus?.Subscribe<CarriageProgressUpdatedEvent>(OnProgressUpdated);
            _eventBus?.Subscribe<CarriageDamagedEvent>(OnCarriageDamaged);
            _eventBus?.Subscribe<CarriageEscapedEvent>(OnCarriageEscaped);

            Hide();
        }

        private void OnDestroy()
        {
            _eventBus?.Unsubscribe<CarriageProgressUpdatedEvent>(OnProgressUpdated);
            _eventBus?.Unsubscribe<CarriageDamagedEvent>(OnCarriageDamaged);
            _eventBus?.Unsubscribe<CarriageEscapedEvent>(OnCarriageEscaped);
        }

        private void SetupUI()
        {
            var canvasMgr = UiCanvasManager.EnsureInitialized();
            _canvasGroup = gameObject.GetComponent<CanvasGroup>();
            if (_canvasGroup == null) _canvasGroup = gameObject.AddComponent<CanvasGroup>();

            var rootRect = gameObject.GetComponent<RectTransform>();
            if (rootRect == null) rootRect = gameObject.AddComponent<RectTransform>();
            rootRect.anchorMin = new Vector2(0.5f, 1f);
            rootRect.anchorMax = new Vector2(0.5f, 1f);
            rootRect.pivot = new Vector2(0.5f, 1f);
            rootRect.anchoredPosition = new Vector2(0f, -106f);
            rootRect.sizeDelta = new Vector2(520f, 68f);
            canvasMgr.Mount(UiLayer.Hud, rootRect, subPriority: 45, insideSafeArea: true);

            var bgGo = new GameObject("CarriageProgress_BG", typeof(RectTransform));
            bgGo.transform.SetParent(transform, false);
            var bgRect = bgGo.GetComponent<RectTransform>();
            bgRect.anchorMin = Vector2.zero;
            bgRect.anchorMax = Vector2.one;
            bgRect.sizeDelta = Vector2.zero;
            var bgImg = bgGo.AddComponent<Image>();
            FantasyUiSkinHelper.ApplySlicedFrame(bgImg, FantasyUiSkinHelper.PanelSlate, new Color(0.14f, 0.18f, 0.25f, 0.94f));
            bgImg.raycastTarget = false;

            var trackGo = new GameObject("Track_BG", typeof(RectTransform));
            trackGo.transform.SetParent(transform, false);
            var trackRect = trackGo.GetComponent<RectTransform>();
            trackRect.anchorMin = new Vector2(0.05f, 0.44f);
            trackRect.anchorMax = new Vector2(0.95f, 0.72f);
            trackRect.sizeDelta = Vector2.zero;
            var trackImg = trackGo.AddComponent<Image>();
            FantasyUiSkinHelper.ApplySlicedFrame(trackImg, FantasyUiSkinHelper.BarTrackFrame, new Color(0.28f, 0.30f, 0.38f, 1f));
            trackImg.raycastTarget = false;

            var fillGo = new GameObject("Track_Fill", typeof(RectTransform));
            fillGo.transform.SetParent(trackGo.transform, false);
            _progressFillRect = fillGo.GetComponent<RectTransform>();
            _progressFillRect.anchorMin = Vector2.zero;
            _progressFillRect.anchorMax = new Vector2(0f, 1f);
            _progressFillRect.sizeDelta = Vector2.zero;
            var fillImg = fillGo.AddComponent<Image>();
            fillImg.color = new Color(0.25f, 0.85f, 0.95f, 1f);
            fillImg.raycastTarget = false;

            // Moving Mini Carriage Sprite Icon
            var iconGo = new GameObject("MiniCarriageIcon", typeof(RectTransform));
            iconGo.transform.SetParent(trackGo.transform, false);
            _carriageIconRect = iconGo.GetComponent<RectTransform>();
            _carriageIconRect.anchorMin = new Vector2(0f, 0.5f);
            _carriageIconRect.anchorMax = new Vector2(0f, 0.5f);
            _carriageIconRect.pivot = new Vector2(0.5f, 0.5f);
            _carriageIconRect.sizeDelta = new Vector2(26f, 26f);
            var iconImg = iconGo.AddComponent<Image>();
            iconImg.sprite = UiIconProvider.GetIcon(UiIconRichText.Carriage);
            iconImg.preserveAspect = true;
            iconImg.raycastTarget = false;

            // Destination Portal Sprite Icon
            var portalGo = new GameObject("PortalIcon", typeof(RectTransform));
            portalGo.transform.SetParent(trackGo.transform, false);
            var portalRect = portalGo.GetComponent<RectTransform>();
            portalRect.anchorMin = new Vector2(1f, 0.5f);
            portalRect.anchorMax = new Vector2(1f, 0.5f);
            portalRect.pivot = new Vector2(0.5f, 0.5f);
            portalRect.sizeDelta = new Vector2(26f, 26f);
            var portalImg = portalGo.AddComponent<Image>();
            portalImg.sprite = UiIconProvider.GetIcon(UiIconRichText.Portal);
            portalImg.preserveAspect = true;
            portalImg.raycastTarget = false;

            _progressText = UiTextFactory.Create(
                transform, "ProgressLabel",
                $"{UiIconRichText.Tag(UiIconRichText.Lightning)} 차원 탈출 작전 진행 중: 0% (45.0s)",
                14f, TextAlignmentOptions.Center,
                new Vector2(0.05f, 0.74f), new Vector2(0.95f, 1.0f), new Vector2(0.5f, 0.5f),
                Vector2.zero, Vector2.zero, new Color(0.95f, 0.95f, 0.75f, 1f), FontStyles.Bold, withOutline: true);

            _healthText = UiTextFactory.Create(
                transform, "CarriageHealthLabel",
                $"{UiIconRichText.Tag(UiIconRichText.Shield)} 마차 내구도: 3,000 / 3,000 (100%)",
                13f, TextAlignmentOptions.Center,
                new Vector2(0.05f, 0.04f), new Vector2(0.95f, 0.36f), new Vector2(0.5f, 0.5f),
                Vector2.zero, Vector2.zero, new Color(0.4f, 0.9f, 0.5f, 1f), FontStyles.Bold, withOutline: true);
        }

        public void Show()
        {
            if (!gameObject.activeSelf) gameObject.SetActive(true);
            if (_canvasGroup != null)
            {
                _canvasGroup.alpha = 1f;
                _canvasGroup.blocksRaycasts = false;
                _canvasGroup.interactable = false;
            }
        }

        public void Hide()
        {
            if (_canvasGroup != null)
            {
                _canvasGroup.alpha = 0f;
                _canvasGroup.blocksRaycasts = false;
                _canvasGroup.interactable = false;
            }
            if (gameObject.activeSelf) gameObject.SetActive(false);
        }

        private void OnProgressUpdated(CarriageProgressUpdatedEvent evt)
        {
            _currentProgress = evt.Progress;
            if (Mathf.Abs(_currentProgress - _appliedProgress) >= 0.002f || _appliedProgress < 0f)
            {
                _appliedProgress = _currentProgress;
                if (_progressFillRect != null) _progressFillRect.anchorMax = new Vector2(_currentProgress, 1f);
                if (_carriageIconRect != null)
                {
                    _carriageIconRect.anchorMin = new Vector2(_currentProgress, 0.5f);
                    _carriageIconRect.anchorMax = new Vector2(_currentProgress, 0.5f);
                }
            }
            if (_progressText != null)
            {
                int pct = Mathf.RoundToInt(_currentProgress * 100f);
                int remTenths = Mathf.RoundToInt(evt.RemainingTime * 10f);
                if (_cachedProgressPct != pct || _cachedRemTenths != remTenths)
                {
                    _cachedProgressPct = pct;
                    _cachedRemTenths = remTenths;
                    _progressText.SetText(ProgressFormat, pct, evt.RemainingTime);
                }
            }
        }

        private void OnCarriageDamaged(CarriageDamagedEvent evt)
        {
            _currentHp = evt.CurrentHealth;
            _maxHp = evt.MaxHealth;
            int hpInt = Mathf.CeilToInt(_currentHp);
            int maxInt = Mathf.CeilToInt(_maxHp);
            if (_healthText != null && (_cachedHpInt != hpInt || _cachedMaxHpInt != maxInt))
            {
                _cachedHpInt = hpInt;
                _cachedMaxHpInt = maxInt;
                float ratio = _maxHp > 0f ? _currentHp / _maxHp : 0f;
                int pct = Mathf.RoundToInt(ratio * 100f);
                _healthText.SetText(HealthFormat, hpInt, maxInt, pct);
                _healthText.color = ratio > 0.5f ? new Color(0.4f, 0.9f, 0.5f, 1f) :
                                   ratio > 0.25f ? new Color(0.95f, 0.75f, 0.2f, 1f) :
                                   new Color(0.95f, 0.25f, 0.25f, 1f);
            }
        }

        private void OnCarriageEscaped(CarriageEscapedEvent evt)
        {
            if (_progressText != null)
            {
                _progressText.text = $"{UiIconRichText.Tag(UiIconRichText.Portal)} 차원 포탈 돌입 완료! 탈출 성공!";
                _progressText.color = new Color(0.2f, 1f, 0.6f, 1f);
            }
        }
    }
}
