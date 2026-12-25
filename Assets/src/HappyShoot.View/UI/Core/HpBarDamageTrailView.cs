using UnityEngine;
using UnityEngine.UI;
using HappyShoot.View.Utils;

namespace HappyShoot.View.UI.Core
{
    /// <summary>
    /// Standalone delayed-damage catch-up trail for HP Sliders (Player &amp; Boss).
    /// Watches Slider.value automatically with zero lines added to InGameHudView.
    /// Holds briefly on damage, then drains smoothly; snaps up immediately on heal/reset.
    /// </summary>
    public sealed class HpBarDamageTrailView : MonoBehaviour
    {
        private Slider _slider;
        private Image _trailFillImage;
        private float _holdDelay = 0.28f;
        private float _drainSpeed = 1.9f;

        private float _lastObservedFill = 1f;
        private float _trailFill = 1f;
        private float _appliedFill = -1f;
        private float _holdTimer;

        public float TrailFill => _trailFill;
        public Image TrailFillImage => _trailFillImage;

        public void Initialize(Slider slider, Image trailFillImage, float holdDelay = 0.28f, float drainSpeed = 1.9f)
        {
            _slider = slider;
            _trailFillImage = trailFillImage;
            _holdDelay = Mathf.Max(0f, holdDelay);
            _drainSpeed = Mathf.Max(0.1f, drainSpeed);

            float initial = _slider != null ? Mathf.Clamp01(_slider.value) : 1f;
            ResetFill(initial);
        }

        public void ResetFill(float normalizedFill)
        {
            float clamped = Mathf.Clamp01(normalizedFill);
            _lastObservedFill = clamped;
            _trailFill = clamped;
            _holdTimer = 0f;
            ApplyFill(clamped);
        }

        public void Tick(float unscaledDt)
        {
            if (_slider == null || _trailFillImage == null) return;

            float current = Mathf.Clamp01(_slider.value);

            if (current < _lastObservedFill - 0.001f)
            {
                if (_trailFill < _lastObservedFill) _trailFill = _lastObservedFill;
                _holdTimer = _holdDelay;
            }
            else if (current > _trailFill)
            {
                _trailFill = current;
                _holdTimer = 0f;
            }

            _lastObservedFill = current;

            if (_trailFill > current)
            {
                if (_holdTimer > 0f)
                {
                    _holdTimer -= unscaledDt;
                }
                else
                {
                    _trailFill = Mathf.MoveTowards(_trailFill, current, _drainSpeed * unscaledDt);
                }
            }

            if (Mathf.Abs(_appliedFill - _trailFill) > 0.001f)
            {
                ApplyFill(_trailFill);
            }
        }

        private void Update()
        {
            Tick(Time.unscaledDeltaTime);
        }

        private void ApplyFill(float fill)
        {
            _appliedFill = fill;
            if (_trailFillImage != null)
            {
                _trailFillImage.fillAmount = fill;
            }
        }

        public static HpBarDamageTrailView AttachToSlider(Slider slider, Transform fillAreaParent, Color trailColor, float holdDelay = 0.28f, float drainSpeed = 1.9f)
        {
            if (slider == null || fillAreaParent == null) return null;

            var trailGo = new GameObject("DamageTrailFill", typeof(RectTransform), typeof(Image));
            trailGo.transform.SetParent(fillAreaParent, false);
            trailGo.transform.SetSiblingIndex(0);

            var rt = trailGo.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            var img = trailGo.GetComponent<Image>();
            img.sprite = SpriteHelper.GetOrCreateWhiteSprite();
            img.type = Image.Type.Filled;
            img.fillMethod = Image.FillMethod.Horizontal;
            img.fillOrigin = (int)Image.OriginHorizontal.Left;
            img.fillAmount = Mathf.Clamp01(slider.value);
            img.color = trailColor;
            img.raycastTarget = false;

            var view = slider.gameObject.GetComponent<HpBarDamageTrailView>();
            if (view == null) view = slider.gameObject.AddComponent<HpBarDamageTrailView>();
            view.Initialize(slider, img, holdDelay, drainSpeed);
            return view;
        }
    }
}
