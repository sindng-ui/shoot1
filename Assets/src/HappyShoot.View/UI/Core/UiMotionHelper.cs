using UnityEngine;
using UnityEngine.UI;
using HappyShoot.View.Utils;

namespace HappyShoot.View.UI.Core
{
    /// <summary>
    /// Reusable unscaled-time spring scale animator for popups, cards, banners, and jackpot reveals.
    /// Automatically disables itself upon completion so idle Update cost is strictly zero.
    /// </summary>
    public sealed class UiSpringScaleAnim : MonoBehaviour
    {
        private enum Mode { None, PopIn, Punch }

        private RectTransform _rt;
        private Mode _mode;
        private float _delay;
        private float _elapsed;
        private float _duration;
        private float _startScale;
        private float _overshootScale;

        public bool IsPlaying => _mode != Mode.None && enabled;

        public void PlayPopIn(float delaySeconds = 0f, float durationSeconds = 0.20f, float startScale = 0.82f, float overshootScale = 1.05f)
        {
            EnsureRect();
            _mode = Mode.PopIn;
            _delay = Mathf.Max(0f, delaySeconds);
            _elapsed = 0f;
            _duration = Mathf.Max(0.05f, durationSeconds);
            _startScale = startScale;
            _overshootScale = overshootScale;
            if (_rt != null) _rt.localScale = Vector3.one * _startScale;
            enabled = true;
        }

        public void PlayPunch(float peakScale = 1.14f, float durationSeconds = 0.16f)
        {
            EnsureRect();
            _mode = Mode.Punch;
            _delay = 0f;
            _elapsed = 0f;
            _duration = Mathf.Max(0.05f, durationSeconds);
            _startScale = 1f;
            _overshootScale = peakScale;
            if (_rt != null) _rt.localScale = Vector3.one;
            enabled = true;
        }

        public void Tick(float unscaledDt)
        {
            if (_mode == Mode.None || _rt == null || unscaledDt <= 0f) return;

            if (_delay > 0f)
            {
                _delay -= unscaledDt;
                return;
            }

            _elapsed += unscaledDt;
            float t = Mathf.Clamp01(_elapsed / _duration);

            float s;
            if (_mode == Mode.PopIn)
            {
                if (t < 0.65f)
                {
                    float u = t / 0.65f;
                    float easeOut = 1f - (1f - u) * (1f - u);
                    s = Mathf.Lerp(_startScale, _overshootScale, easeOut);
                }
                else
                {
                    float u = (t - 0.65f) / 0.35f;
                    s = Mathf.Lerp(_overshootScale, 1f, u * u * (3f - 2f * u));
                }
            }
            else
            {
                if (t < 0.35f)
                {
                    float u = t / 0.35f;
                    s = Mathf.Lerp(1f, _overshootScale, 1f - (1f - u) * (1f - u));
                }
                else
                {
                    float u = (t - 0.35f) / 0.65f;
                    s = Mathf.Lerp(_overshootScale, 1f, u * u * (3f - 2f * u));
                }
            }

            _rt.localScale = new Vector3(s, s, 1f);

            if (t >= 1f)
            {
                _rt.localScale = Vector3.one;
                _mode = Mode.None;
                enabled = false;
            }
        }

        private void Update()
        {
            Tick(Time.unscaledDeltaTime);
        }

        private void EnsureRect()
        {
            if (_rt == null) _rt = GetComponent<RectTransform>();
        }
    }

    /// <summary>
    /// Zero-Blur diagonal sheen shimmer inside a RectMask2D overlay for Epic/Legendary/Evolution/Jackpot cards.
    /// Runs on unscaledDeltaTime with zero allocations and zero custom shaders.
    /// </summary>
    public sealed class UiCardShimmerEffect : MonoBehaviour
    {
        private RectTransform _sheenRt;
        private float _timer;
        private float _cycleSeconds = 2.4f;
        private float _sweepSeconds = 0.62f;
        private float _travelHalfWidth = 360f;

        public void Initialize(RectTransform sheenRt, float phaseOffset, float travelHalfWidth)
        {
            _sheenRt = sheenRt;
            _timer = Mathf.Repeat(phaseOffset, _cycleSeconds);
            _travelHalfWidth = Mathf.Max(180f, travelHalfWidth);
        }

        private void Update()
        {
            if (_sheenRt == null) return;
            _timer += Time.unscaledDeltaTime;
            if (_timer >= _cycleSeconds) _timer -= _cycleSeconds;

            if (_timer <= _sweepSeconds)
            {
                float t = _timer / _sweepSeconds;
                float x = Mathf.Lerp(-_travelHalfWidth, _travelHalfWidth, t);
                _sheenRt.anchoredPosition = new Vector2(x, 0f);
                if (!_sheenRt.gameObject.activeSelf) _sheenRt.gameObject.SetActive(true);
            }
            else if (_sheenRt.gameObject.activeSelf)
            {
                _sheenRt.gameObject.SetActive(false);
            }
        }
    }

    /// <summary>
    /// Static convenience helpers to attach zero-GC spring animations and zero-blur card shimmers.
    /// </summary>
    public static class UiMotionHelper
    {
        public static UiSpringScaleAnim TriggerSpringPopIn(RectTransform rt, float delay = 0f, float duration = 0.20f)
        {
            if (rt == null) return null;
            var anim = rt.GetComponent<UiSpringScaleAnim>();
            if (anim == null) anim = rt.gameObject.AddComponent<UiSpringScaleAnim>();
            anim.PlayPopIn(delay, duration);
            return anim;
        }

        public static UiSpringScaleAnim TriggerPunchScale(RectTransform rt, float peak = 1.14f, float duration = 0.16f)
        {
            if (rt == null) return null;
            var anim = rt.GetComponent<UiSpringScaleAnim>();
            if (anim == null) anim = rt.gameObject.AddComponent<UiSpringScaleAnim>();
            anim.PlayPunch(peak, duration);
            return anim;
        }

        public static UiCardShimmerEffect AttachShimmer(Transform cardTransform, Color shimmerTint, float phaseOffset = 0f)
        {
            if (cardTransform == null) return null;

            var maskGo = new GameObject("ShimmerMaskOverlay", typeof(RectTransform), typeof(RectMask2D));
            maskGo.transform.SetParent(cardTransform, false);
            var maskRt = maskGo.GetComponent<RectTransform>();
            maskRt.anchorMin = Vector2.zero;
            maskRt.anchorMax = Vector2.one;
            maskRt.offsetMin = new Vector2(4f, 4f);
            maskRt.offsetMax = new Vector2(-4f, -4f);

            var sheenGo = new GameObject("ShimmerBand", typeof(RectTransform), typeof(Image));
            sheenGo.transform.SetParent(maskGo.transform, false);
            var sheenRt = sheenGo.GetComponent<RectTransform>();
            sheenRt.anchorMin = new Vector2(0.5f, 0.5f);
            sheenRt.anchorMax = new Vector2(0.5f, 0.5f);
            sheenRt.pivot = new Vector2(0.5f, 0.5f);
            sheenRt.sizeDelta = new Vector2(64f, 760f);
            sheenRt.localRotation = Quaternion.Euler(0f, 0f, -24f);

            var img = sheenGo.GetComponent<Image>();
            img.sprite = SpriteHelper.GetOrCreateWhiteSprite();
            img.color = new Color(
                Mathf.Lerp(shimmerTint.r, 1f, 0.65f),
                Mathf.Lerp(shimmerTint.g, 1f, 0.65f),
                Mathf.Lerp(shimmerTint.b, 1f, 0.65f),
                0.22f);
            img.raycastTarget = false;

            float cardWidth = cardTransform is RectTransform cRt && cRt.sizeDelta.x > 10f ? cRt.sizeDelta.x : 340f;
            var effect = maskGo.AddComponent<UiCardShimmerEffect>();
            effect.Initialize(sheenRt, phaseOffset, cardWidth * 0.85f + 90f);
            return effect;
        }
    }
}
