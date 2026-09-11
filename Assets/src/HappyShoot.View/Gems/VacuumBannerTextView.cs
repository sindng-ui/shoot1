using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using HappyShoot.View.Utils;

namespace HappyShoot.View.Gems
{
    /// <summary>
    /// Displays a dazzling, high-impact banner text popup when the Vacuum Magnet Orb is collected.
    /// Turns the dramatic pause into an exciting 'Charge-up / Jackpot' sensation.
    /// Features punch-in scale bounce, radiant halo flare, neon outline, and smooth float-away fade.
    /// Strictly modular, zero-allocation pooling, and under 500 lines.
    /// </summary>
    public class VacuumBannerTextView : MonoBehaviour
    {
        private static VacuumBannerTextView _instance;
        public static VacuumBannerTextView Instance => _instance;

        private Canvas _canvas;
        private CanvasGroup _canvasGroup;
        private RectTransform _rootRect;
        private Text _mainText;
        private Text _subText;
        private Image _haloFlareImg;
        private Outline _outline;

        private Coroutine _animCoroutine;
        private static Sprite _haloFlareSprite;

        private void Awake()
        {
            if (_instance == null) _instance = this;

            // 1. World Space Canvas Setup
            _canvas = gameObject.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.WorldSpace;
            _canvas.sortingOrder = 999;

            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.dynamicPixelsPerUnit = 10f;

            _canvasGroup = gameObject.AddComponent<CanvasGroup>();
            _rootRect = GetComponent<RectTransform>();
            _rootRect.sizeDelta = new Vector2(500f, 150f);
            _rootRect.localScale = Vector3.one * 0.015f; // Scale down for world space (sharp font)

            // 2. Radiant Halo Flare Behind Text
            var flareGo = new GameObject("HaloFlare", typeof(RectTransform), typeof(Image));
            flareGo.transform.SetParent(transform, false);
            var flareRt = flareGo.GetComponent<RectTransform>();
            flareRt.sizeDelta = new Vector2(380f, 140f);
            _haloFlareImg = flareGo.GetComponent<Image>();
            _haloFlareImg.sprite = GetOrCreateHaloFlareSprite();
            _haloFlareImg.color = new Color(0.2f, 0.9f, 1.0f, 0.65f);

            // 3. Main Impact Text (e.g. "VACUUM!")
            var mainTextGo = new GameObject("MainText", typeof(RectTransform), typeof(Text), typeof(Outline), typeof(Shadow));
            mainTextGo.transform.SetParent(transform, false);
            var mainRt = mainTextGo.GetComponent<RectTransform>();
            mainRt.sizeDelta = new Vector2(600f, 80f);
            mainRt.anchoredPosition = new Vector2(0f, 10f);

            _mainText = mainTextGo.GetComponent<Text>();
            _mainText.font = FontHelper.GetKoreanFont();
            _mainText.fontSize = 58;
            _mainText.fontStyle = FontStyle.Bold;
            _mainText.alignment = TextAnchor.MiddleCenter;
            _mainText.color = new Color(1f, 0.95f, 0.25f, 1f); // Vibrant Arcane Gold

            _outline = mainTextGo.GetComponent<Outline>();
            _outline.effectColor = new Color(0.05f, 0.15f, 0.45f, 0.95f); // Deep Cosmic Indigo outline
            _outline.effectDistance = new Vector2(3f, -3f);

            var shadow = mainTextGo.GetComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.85f);
            shadow.effectDistance = new Vector2(4f, -4f);

            // 4. Sub Text (e.g. "ALL GEMS ATTRACTED!")
            var subTextGo = new GameObject("SubText", typeof(RectTransform), typeof(Text), typeof(Outline));
            subTextGo.transform.SetParent(transform, false);
            var subRt = subTextGo.GetComponent<RectTransform>();
            subRt.sizeDelta = new Vector2(500f, 40f);
            subRt.anchoredPosition = new Vector2(0f, -35f);

            _subText = subTextGo.GetComponent<Text>();
            _subText.font = FontHelper.GetKoreanFont();
            _subText.fontSize = 22;
            _subText.fontStyle = FontStyle.Bold;
            _subText.alignment = TextAnchor.MiddleCenter;
            _subText.color = new Color(0.4f, 0.95f, 1.0f, 0.95f); // Electric Cyan

            var subOutline = subTextGo.GetComponent<Outline>();
            subOutline.effectColor = new Color(0.02f, 0.05f, 0.2f, 0.9f);
            subOutline.effectDistance = new Vector2(1.5f, -1.5f);

            gameObject.SetActive(false);
        }

        /// <summary>
        /// Displays the banner popup at the given world position during the freeze duration.
        /// </summary>
        public void Show(Vector3 worldPos, string bannerText = "VACUUM!", float freezeDuration = 0.10f)
        {
            if (string.IsNullOrEmpty(bannerText)) bannerText = "VACUUM!";

            _mainText.text = bannerText;
            _subText.text = "★ ALL GEMS & ORBS INCOMING! ★";

            transform.position = worldPos + new Vector3(0f, 1.4f, 0f);
            gameObject.SetActive(true);

            if (_animCoroutine != null) StopCoroutine(_animCoroutine);
            _animCoroutine = StartCoroutine(BannerSequenceRoutine(freezeDuration));
        }

        private IEnumerator BannerSequenceRoutine(float freezeDuration)
        {
            _canvasGroup.alpha = 1f;
            Vector3 baseWorldPos = transform.position;

            // Phase 1: High-Impact Punch In (Pop-in scale bounce)
            float punchTimer = 0f;
            const float punchDuration = 0.08f;

            while (punchTimer < punchDuration)
            {
                punchTimer += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(punchTimer / punchDuration);
                // Elastic Overshoot Curve: 0.2 -> 1.35 -> 1.0
                float scale = Mathf.Lerp(0.2f, 1.35f, Mathf.Sin(t * Mathf.PI * 0.5f));
                _rootRect.localScale = Vector3.one * (0.015f * scale);
                yield return null;
            }

            // Settle to base scale
            _rootRect.localScale = Vector3.one * 0.015f;

            // Phase 2: Vibrant Glow & Pulse during the Freeze Duration
            float holdTimer = 0f;
            float remainingHold = Mathf.Max(0.02f, freezeDuration - punchDuration);

            while (holdTimer < remainingHold)
            {
                holdTimer += Time.unscaledDeltaTime;
                float pulse = 1f + Mathf.Sin(holdTimer * 30f) * 0.08f;
                _rootRect.localScale = Vector3.one * (0.015f * pulse);

                // Halo flare dynamic scale
                if (_haloFlareImg != null)
                {
                    float flarePulse = 1.0f + Mathf.Sin(holdTimer * 20f) * 0.2f;
                    _haloFlareImg.rectTransform.localScale = Vector3.one * flarePulse;
                }
                yield return null;
            }

            // Phase 3: Float-Up & Radiant Fade-out as suction unleashes
            float fadeTimer = 0f;
            const float fadeDuration = 0.35f;

            while (fadeTimer < fadeDuration)
            {
                fadeTimer += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(fadeTimer / fadeDuration);

                // Upward float
                transform.position = baseWorldPos + new Vector3(0f, Mathf.SmoothStep(0f, 0.7f, t), 0f);

                // Expand slightly & fade out
                float expand = 1.0f + (t * 0.25f);
                _rootRect.localScale = Vector3.one * (0.015f * expand);
                _canvasGroup.alpha = 1f - Mathf.Pow(t, 1.5f);

                yield return null;
            }

            gameObject.SetActive(false);
            _animCoroutine = null;
        }

        private static Sprite GetOrCreateHaloFlareSprite(int width = 128, int height = 64)
        {
            if (_haloFlareSprite != null) return _haloFlareSprite;

            var tex = new Texture2D(width, height, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
            var pixels = new Color[width * height];
            float cx = width * 0.5f;
            float cy = height * 0.5f;

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    float dx = Mathf.Abs(x - cx) / cx;
                    float dy = Mathf.Abs(y - cy) / cy;
                    float dist = Mathf.Sqrt(dx * dx * 0.8f + dy * dy * 2.2f);

                    float alpha = Mathf.Clamp01(Mathf.Pow(1f - Mathf.Clamp01(dist), 1.8f));
                    pixels[y * width + x] = new Color(1f, 1f, 1f, alpha);
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            _haloFlareSprite = Sprite.Create(tex, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f), 100f);
            return _haloFlareSprite;
        }
    }
}
