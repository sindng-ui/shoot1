using TMPro;
using UnityEngine;
using UnityEngine.UI;
using HappyShoot.Domain.Events;
using HappyShoot.View.UI.Core;
using HappyShoot.View.Utils;

namespace HappyShoot.View.UI
{
    /// <summary>
    /// Non-blocking 0-GC top-center cinematic battlefield announcement banner (UiLayer.Overlay, SafeArea, Zero Blur).
    /// Displays Act 3 magma eruptions, Act 4 void rift shatters, Endless boss rushes, and Act handoffs.
    /// </summary>
    public sealed class BattleBannerNotificationView : MonoBehaviour
    {
        private EventBus _eventBus;
        private GameObject _bannerRoot;
        private Image _bgImage;
        private Outline _outline;
        private TMP_Text _titleText;
        private TMP_Text _subtitleText;
        private float _remaining;

        public RectTransform BannerRect => _bannerRoot != null ? _bannerRoot.GetComponent<RectTransform>() : null;

        public void Initialize(EventBus eventBus)
        {
            _eventBus = eventBus;
            BuildUi();
            _eventBus?.Subscribe<BattleBannerEvent>(OnBannerEvent);
        }

        private void OnDestroy()
        {
            _eventBus?.Unsubscribe<BattleBannerEvent>(OnBannerEvent);
        }

        private void BuildUi()
        {
            var canvasMgr = UiCanvasManager.EnsureInitialized();

            _bannerRoot = new GameObject("BattleBannerNotification", typeof(RectTransform));
            var rt = _bannerRoot.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 1f);
            rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(0f, -226f);
            rt.sizeDelta = new Vector2(620f, 68f);
            canvasMgr.Mount(UiLayer.Overlay, rt, subPriority: 30, insideSafeArea: true);

            _bgImage = _bannerRoot.AddComponent<Image>();
            FantasyUiSkinHelper.ApplySlicedFrame(_bgImage, FantasyUiSkinHelper.PanelOrnateGold, new Color(0.16f, 0.14f, 0.22f, 0.95f));
            _bgImage.raycastTarget = false;

            _outline = _bannerRoot.AddComponent<Outline>();
            _outline.effectColor = new Color(1.0f, 0.82f, 0.28f, 0.65f);
            _outline.effectDistance = new Vector2(1.5f, -1.5f);

            _titleText = UiTextFactory.Create(
                _bannerRoot.transform, "Title", "", 21f, TextAlignmentOptions.Center,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -6f), new Vector2(590f, 30f),
                new Color(1.0f, 0.92f, 0.45f, 1f), FontStyles.Bold, withOutline: true);

            _subtitleText = UiTextFactory.Create(
                _bannerRoot.transform, "Subtitle", "", 14f, TextAlignmentOptions.Center,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 6f), new Vector2(590f, 24f),
                new Color(0.90f, 0.94f, 1.0f, 0.95f), FontStyles.Bold, withOutline: false);

            _bannerRoot.SetActive(false);
        }

        private void OnBannerEvent(BattleBannerEvent evt)
        {
            if (_bannerRoot == null) return;

            (Color bg, Color border, Color titleCol) = evt.ColorTheme switch
            {
                1 => (new Color(0.22f, 0.06f, 0.04f, 0.94f), new Color(1.0f, 0.42f, 0.12f, 0.95f), new Color(1.0f, 0.78f, 0.32f)),
                2 => (new Color(0.12f, 0.05f, 0.24f, 0.94f), new Color(0.68f, 0.34f, 1.0f, 0.95f), new Color(0.84f, 0.70f, 1.0f)),
                3 => (new Color(0.04f, 0.14f, 0.22f, 0.94f), new Color(0.25f, 0.88f, 1.0f, 0.95f), new Color(0.55f, 0.95f, 1.0f)),
                4 => (new Color(0.05f, 0.20f, 0.12f, 0.94f), new Color(0.28f, 0.95f, 0.54f, 0.95f), new Color(0.58f, 1.0f, 0.72f)),
                _ => (new Color(0.14f, 0.11f, 0.05f, 0.94f), new Color(1.0f, 0.82f, 0.25f, 0.95f), new Color(1.0f, 0.92f, 0.45f))
            };

            _bgImage.color = bg;
            _outline.effectColor = border;
            _titleText.color = titleCol;
            _titleText.text = string.IsNullOrEmpty(evt.IconKey)
                ? evt.Title
                : UiIconRichText.WithIcon(evt.IconKey, evt.Title);
            _subtitleText.text = evt.Subtitle;
            _remaining = evt.Duration;
            _bannerRoot.SetActive(true);
            UiMotionHelper.TriggerSpringPopIn(_bannerRoot.GetComponent<RectTransform>(), 0f, 0.18f);
        }

        private void Update()
        {
            if (_remaining <= 0f || _bannerRoot == null) return;
            _remaining -= Time.unscaledDeltaTime;
            if (_remaining <= 0f)
            {
                _remaining = 0f;
                _bannerRoot.SetActive(false);
            }
        }
    }
}
