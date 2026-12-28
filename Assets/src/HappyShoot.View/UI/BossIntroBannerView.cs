using TMPro;
using UnityEngine;
using UnityEngine.UI;
using HappyShoot.Domain.Combat;
using HappyShoot.Domain.Events;
using HappyShoot.View.UI.Core;
using HappyShoot.View.Utils;

namespace HappyShoot.View.UI
{
    /// <summary>
    /// Non-blocking 1.35s cinematic Boss Entrance Slash Cut-In mounted on UiLayer.Overlay (FullBleed, subPriority=60).
    /// Zero gameplay freeze, Zero Blur, raycastTarget=false, and automatically deactivates when idle (0 overdraw &amp; 0 Update cost).
    /// </summary>
    public sealed class BossIntroBannerView : MonoBehaviour
    {
        private const float TotalDuration = 1.35f;
        private const float InDuration = 0.15f;
        private const float HoldEnd = 1.00f;
        private const float FlashDuration = 0.25f;

        private EventBus _eventBus;
        private GameObject _rootGo;
        private RectTransform _stripRt;
        private Image _stripBg;
        private Image _topTrim;
        private Image _botTrim;
        private Image _edgeFlash;
        private RectTransform _nameRt;
        private RectTransform _subRt;
        private TMP_Text _bossNameText;
        private TMP_Text _subtitleText;
        private CanvasGroup _stripGroup;

        private float _elapsed;
        private float _activeDuration = TotalDuration;
        private bool _playing;
        private string _lastBossName = string.Empty;
        private BossFinisherKind _lastFinisherKind = BossFinisherKind.None;
        private Color _activeFlashColor = new Color(0.85f, 0.08f, 0.14f, 0f);

        public bool IsPlaying => _rootGo != null && _rootGo.activeSelf && _playing;
        public string LastBossName => _lastBossName;
        public BossFinisherKind LastFinisherKind => _lastFinisherKind;

        public void Initialize(EventBus eventBus)
        {
            _eventBus = eventBus;
            BuildUi();
            if (_eventBus != null)
            {
                _eventBus.Subscribe<BossSpawnedEvent>(OnBossSpawned);
                _eventBus.Subscribe<BossFinisherExecutedEvent>(OnBossFinisherExecuted);
            }
        }

        private void OnDestroy()
        {
            if (_eventBus != null)
            {
                _eventBus.Unsubscribe<BossSpawnedEvent>(OnBossSpawned);
                _eventBus.Unsubscribe<BossFinisherExecutedEvent>(OnBossFinisherExecuted);
            }
            if (_rootGo != null) Destroy(_rootGo);
        }

        private void BuildUi()
        {
            if (_rootGo != null) return;

            var canvasMgr = UiCanvasManager.EnsureInitialized();
            _rootGo = new GameObject("BossIntroSlashBanner", typeof(RectTransform));
            var rootRt = _rootGo.GetComponent<RectTransform>();
            rootRt.anchorMin = Vector2.zero;
            rootRt.anchorMax = Vector2.one;
            rootRt.offsetMin = Vector2.zero;
            rootRt.offsetMax = Vector2.zero;
            canvasMgr.Mount(UiLayer.Overlay, rootRt, subPriority: 60, insideSafeArea: false);

            // Subtle full-screen crimson flash veil (fades out in 0.25s, Zero Blur)
            var flashGo = new GameObject("EdgeFlash", typeof(RectTransform), typeof(Image));
            flashGo.transform.SetParent(_rootGo.transform, false);
            var flashRt = flashGo.GetComponent<RectTransform>();
            flashRt.anchorMin = Vector2.zero;
            flashRt.anchorMax = Vector2.one;
            flashRt.offsetMin = Vector2.zero;
            flashRt.offsetMax = Vector2.zero;
            _edgeFlash = flashGo.GetComponent<Image>();
            _edgeFlash.sprite = SpriteHelper.GetOrCreateWhiteSprite();
            _edgeFlash.color = new Color(0.85f, 0.08f, 0.14f, 0f);
            _edgeFlash.raycastTarget = false;

            // Horizontal slash ribbon across upper-middle screen
            var stripGo = new GameObject("SlashRibbon", typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
            stripGo.transform.SetParent(_rootGo.transform, false);
            _stripRt = stripGo.GetComponent<RectTransform>();
            _stripRt.anchorMin = new Vector2(0f, 0.5f);
            _stripRt.anchorMax = new Vector2(1f, 0.5f);
            _stripRt.pivot = new Vector2(0.5f, 0.5f);
            _stripRt.anchoredPosition = new Vector2(0f, 110f);
            _stripRt.sizeDelta = new Vector2(0f, 128f);

            _stripBg = stripGo.GetComponent<Image>();
            _stripBg.sprite = SpriteHelper.GetOrCreateWhiteSprite();
            _stripBg.color = new Color(0.14f, 0.03f, 0.06f, 0.90f);
            _stripBg.raycastTarget = false;

            _stripGroup = stripGo.GetComponent<CanvasGroup>();
            _stripGroup.blocksRaycasts = false;
            _stripGroup.interactable = false;

            _topTrim = CreateTrimLine(stripGo.transform, "TopGoldTrim", isTop: true);
            _botTrim = CreateTrimLine(stripGo.transform, "BotGoldTrim", isTop: false);

            string skull = UiIconRichText.Tag(UiIconRichText.Skull);
            string warn = UiIconRichText.Tag(UiIconRichText.Warning);

            _bossNameText = UiTextFactory.Create(
                stripGo.transform, "BossIntroName", $"{skull} BOSS {skull}", 38f, TextAlignmentOptions.Center,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, 16f), new Vector2(1100f, 52f),
                new Color(1.0f, 0.86f, 0.36f, 1f), FontStyles.Bold, withOutline: true);
            _bossNameText.raycastTarget = false;
            _nameRt = _bossNameText.GetComponent<RectTransform>();

            _subtitleText = UiTextFactory.Create(
                stripGo.transform, "BossIntroSubtitle", $"{warn} 강력한 우두머리 출현! {warn}", 20f, TextAlignmentOptions.Center,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, -28f), new Vector2(900f, 32f),
                new Color(1.0f, 0.52f, 0.48f, 1f), FontStyles.Bold, withOutline: true);
            _subtitleText.raycastTarget = false;
            _subRt = _subtitleText.GetComponent<RectTransform>();

            _rootGo.SetActive(false);
            enabled = false;
        }

        private static Image CreateTrimLine(Transform parent, string name, bool isTop)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = isTop ? new Vector2(0f, 1f) : new Vector2(0f, 0f);
            rt.anchorMax = isTop ? new Vector2(1f, 1f) : new Vector2(1f, 0f);
            rt.pivot = new Vector2(0.5f, isTop ? 1f : 0f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = new Vector2(0f, 3f);

            var img = go.GetComponent<Image>();
            img.sprite = SpriteHelper.GetOrCreateWhiteSprite();
            img.color = new Color(1.0f, 0.80f, 0.28f, 0.96f);
            img.raycastTarget = false;
            return img;
        }

        private void OnBossSpawned(BossSpawnedEvent evt)
        {
            BuildUi();
            _lastBossName = string.IsNullOrEmpty(evt.BossName) ? "BOSS" : evt.BossName;
            _lastFinisherKind = BossFinisherKind.None;
            string skull = UiIconRichText.Tag(UiIconRichText.Skull);
            string warn = UiIconRichText.Tag(UiIconRichText.Warning);

            ApplyRibbonTheme(
                new Color(0.14f, 0.03f, 0.06f, 0.90f),
                new Color(1.0f, 0.80f, 0.28f, 0.96f),
                new Color(1.0f, 0.86f, 0.36f, 1f),
                new Color(1.0f, 0.52f, 0.48f, 1f),
                new Color(0.85f, 0.08f, 0.14f, 0f));

            if (_bossNameText != null) _bossNameText.text = $"{skull}  {_lastBossName.ToUpper()}  {skull}";
            if (_subtitleText != null) _subtitleText.text = $"{warn} 강력한 우두머리 출현! {warn}";

            StartPlayback(TotalDuration);
        }

        private void OnBossFinisherExecuted(BossFinisherExecutedEvent evt)
        {
            BuildUi();
            _lastBossName = string.IsNullOrEmpty(evt.BossName) ? "BOSS" : evt.BossName;
            _lastFinisherKind = evt.Kind;
            string star = UiIconRichText.Tag(UiIconRichText.Star);
            string bolt = UiIconRichText.Tag(UiIconRichText.Lightning);

            string title;
            if (evt.Kind == BossFinisherKind.TranscendentFinisher)
            {
                title = $"{star}  TRANSCENDENT EXECUTION!  {star}";
                ApplyRibbonTheme(
                    new Color(0.22f, 0.14f, 0.02f, 0.94f),
                    new Color(1.0f, 0.95f, 0.48f, 1f),
                    new Color(1.0f, 0.96f, 0.54f, 1f),
                    new Color(1.0f, 0.84f, 0.38f, 1f),
                    new Color(1.0f, 0.88f, 0.28f, 0f));
            }
            else if (evt.Kind == BossFinisherKind.FeverFinisher)
            {
                title = $"{bolt}  FEVER FINISHER!  {bolt}";
                ApplyRibbonTheme(
                    new Color(0.22f, 0.05f, 0.03f, 0.92f),
                    new Color(1.0f, 0.62f, 0.18f, 1f),
                    new Color(1.0f, 0.86f, 0.32f, 1f),
                    new Color(1.0f, 0.72f, 0.42f, 1f),
                    new Color(1.0f, 0.45f, 0.12f, 0f));
            }
            else
            {
                title = $"{bolt}  BREAK FINISHER!  {bolt}";
                ApplyRibbonTheme(
                    new Color(0.16f, 0.12f, 0.02f, 0.92f),
                    new Color(1.0f, 0.86f, 0.24f, 1f),
                    new Color(1.0f, 0.92f, 0.42f, 1f),
                    new Color(0.95f, 0.95f, 0.78f, 1f),
                    new Color(1.0f, 0.82f, 0.22f, 0f));
            }

            if (_bossNameText != null) _bossNameText.text = title;
            if (_subtitleText != null)
            {
                string bonusSuffix = evt.FeverRefundPercent > 0f
                    ? $"보너스 보석 +{evt.BonusGemCount} & 피버 +{(int)evt.FeverRefundPercent}% 환급!"
                    : $"보너스 보석 +{evt.BonusGemCount} 획득!";
                _subtitleText.text = $"{star} {_lastBossName} 처형 완료 — {bonusSuffix} {star}";
            }

            StartPlayback(1.25f);
        }

        private void ApplyRibbonTheme(Color bg, Color trim, Color titleCol, Color subCol, Color flashCol)
        {
            if (_stripBg != null) _stripBg.color = bg;
            if (_topTrim != null) _topTrim.color = trim;
            if (_botTrim != null) _botTrim.color = trim;
            if (_bossNameText != null) _bossNameText.color = titleCol;
            if (_subtitleText != null) _subtitleText.color = subCol;
            _activeFlashColor = flashCol;
        }

        private void StartPlayback(float duration)
        {
            _activeDuration = duration;
            _elapsed = 0f;
            _playing = true;
            _rootGo.SetActive(true);
            enabled = true;
            ApplyFrameState(0f);
        }

        public void Tick(float unscaledDt)
        {
            if (!_playing || _rootGo == null) return;
            if (unscaledDt <= 0f) return;

            _elapsed += unscaledDt;
            if (_elapsed >= _activeDuration)
            {
                _playing = false;
                _rootGo.SetActive(false);
                enabled = false;
                return;
            }

            ApplyFrameState(_elapsed);
        }

        private void ApplyFrameState(float t)
        {
            float holdEnd = _activeDuration * (HoldEnd / TotalDuration);
            if (_stripRt != null)
            {
                float scaleY;
                float alpha;
                if (t < InDuration)
                {
                    float u = t / InDuration;
                    scaleY = 1f - (1f - u) * (1f - u);
                    alpha = scaleY;
                }
                else if (t < holdEnd)
                {
                    scaleY = 1f;
                    alpha = 1f;
                }
                else
                {
                    float u = (t - holdEnd) / Mathf.Max(0.05f, _activeDuration - holdEnd);
                    float inv = 1f - Mathf.Clamp01(u);
                    scaleY = 0.25f + 0.75f * inv;
                    alpha = inv * inv;
                }

                _stripRt.localScale = new Vector3(1f, scaleY, 1f);
                if (_stripGroup != null) _stripGroup.alpha = alpha;
            }

            // Horizontal sweep-in for title & subtitle
            float sweepU = Mathf.Clamp01(t / (InDuration + 0.12f));
            float sweepEase = 1f - (1f - sweepU) * (1f - sweepU) * (1f - sweepU);
            if (_nameRt != null) _nameRt.anchoredPosition = new Vector2(Mathf.Lerp(-180f, 0f, sweepEase), 16f);
            if (_subRt != null) _subRt.anchoredPosition = new Vector2(Mathf.Lerp(180f, 0f, sweepEase), -28f);

            // Brief edge flash
            if (_edgeFlash != null)
            {
                float flashAlpha = t < FlashDuration ? (1f - t / FlashDuration) * 0.34f : 0f;
                _edgeFlash.color = new Color(_activeFlashColor.r, _activeFlashColor.g, _activeFlashColor.b, flashAlpha);
            }
        }

        private void Update()
        {
            Tick(Time.unscaledDeltaTime);
        }
    }
}
