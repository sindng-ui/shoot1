using UnityEngine;
using UnityEngine.UI;
using HappyShoot.Domain.Events;

namespace HappyShoot.View.Bastion
{
    /// <summary>
    /// Screen-edge alert vignette view for the Arcane Core (Bastion Defense).
    /// Pulses an ominous warning siren glow when the Core's HP drops below 30%.
    /// Uses 0-GC procedural radial gradient texture with zero blur overhead.
    /// Strictly modular and under 200 lines.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public class ArcaneCoreWarningVignetteView : MonoBehaviour
    {
        private Image _vignetteImage;
        private EventBus _eventBus;

        private float _flashAlpha = 0f;
        private float _lastAppliedAlpha = -1f;
        private float _coreHpRatio = 1.0f;
        private bool _isCoreDestroyed = false;

        private static Sprite _cachedCoreVignetteSprite;

        public void Initialize(EventBus eventBus, Transform canvasTransform)
        {
            _eventBus = eventBus;
            if (canvasTransform != null)
            {
                transform.SetParent(canvasTransform, false);
            }

            SetupVignetteImage();

            _eventBus?.Subscribe<ArcaneCoreDamagedEvent>(OnCoreDamaged);
            _eventBus?.Subscribe<ArcaneCoreDestroyedEvent>(OnCoreDestroyed);
            _eventBus?.Subscribe<ArcaneCoreHealedEvent>(OnCoreHealed);
        }

        private void OnDestroy()
        {
            _eventBus?.Unsubscribe<ArcaneCoreDamagedEvent>(OnCoreDamaged);
            _eventBus?.Unsubscribe<ArcaneCoreDestroyedEvent>(OnCoreDestroyed);
            _eventBus?.Unsubscribe<ArcaneCoreHealedEvent>(OnCoreHealed);
        }

        private void SetupVignetteImage()
        {
            var rect = GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            _vignetteImage = gameObject.GetComponent<Image>();
            if (_vignetteImage == null) _vignetteImage = gameObject.AddComponent<Image>();
            _vignetteImage.sprite = GetOrCreateVignetteSprite();
            _vignetteImage.type = Image.Type.Simple;
            _vignetteImage.raycastTarget = false;
            _vignetteImage.color = new Color(0.9f, 0.1f, 0.2f, 0f);
            _vignetteImage.enabled = false;
            _lastAppliedAlpha = 0f;

            var subCanvas = gameObject.GetComponent<Canvas>();
            if (subCanvas == null) subCanvas = gameObject.AddComponent<Canvas>();
            subCanvas.overrideSorting = false;

            transform.SetAsFirstSibling();
        }

        private void Update()
        {
            if (_vignetteImage == null) return;

            float dt = Time.unscaledDeltaTime;

            // Decay flash
            if (_flashAlpha > 0f)
            {
                _flashAlpha = Mathf.Max(0f, _flashAlpha - dt * 2.5f);
            }

            // Siren pulse when core HP <= 30%
            float pulseAlpha = 0f;
            if (_coreHpRatio <= 0.30f && !_isCoreDestroyed)
            {
                // Pulsates between 0.20 and 0.55 alpha
                pulseAlpha = Mathf.Lerp(0.18f, 0.52f, Mathf.PingPong(Time.unscaledTime * 3.5f, 1f));
            }

            float finalAlpha = Mathf.Clamp01(_flashAlpha + pulseAlpha);
            if (_isCoreDestroyed) finalAlpha = 0.70f;

            if (finalAlpha <= 0.001f)
            {
                if (_vignetteImage.enabled) _vignetteImage.enabled = false;
                _lastAppliedAlpha = 0f;
                return;
            }

            if (!_vignetteImage.enabled) _vignetteImage.enabled = true;
            if (Mathf.Abs(_lastAppliedAlpha - finalAlpha) > 0.004f)
            {
                _lastAppliedAlpha = finalAlpha;
                Color col = _vignetteImage.color;
                col.a = finalAlpha;
                _vignetteImage.color = col;
            }
        }

        private void OnCoreDamaged(ArcaneCoreDamagedEvent evt)
        {
            _coreHpRatio = evt.CurrentHealth / Mathf.Max(1f, evt.MaxHealth);
            _flashAlpha = Mathf.Max(_flashAlpha, 0.40f);
        }

        private void OnCoreHealed(ArcaneCoreHealedEvent evt)
        {
            _coreHpRatio = evt.CurrentHealth / Mathf.Max(1f, evt.MaxHealth);
        }

        private void OnCoreDestroyed(ArcaneCoreDestroyedEvent evt)
        {
            _coreHpRatio = 0f;
            _isCoreDestroyed = true;
            _flashAlpha = 0.85f;
        }

        private static Sprite GetOrCreateVignetteSprite()
        {
            if (_cachedCoreVignetteSprite != null) return _cachedCoreVignetteSprite;

            const int size = 64;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            var colors = new Color32[size * size];

            float center = size * 0.5f;
            float maxDist = Mathf.Sqrt(center * center * 2f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - center) / center;
                    float dy = (y - center) / center;
                    float distFromCenter = Mathf.Sqrt(dx * dx + dy * dy);

                    // Transparent center, solid edges
                    float alpha = Mathf.Clamp01((distFromCenter - 0.55f) / 0.75f);
                    alpha = alpha * alpha; // quadratic falloff

                    colors[y * size + x] = new Color(1f, 0.15f, 0.25f, alpha);
                }
            }

            tex.SetPixels32(colors);
            tex.Apply(false, true);

            _cachedCoreVignetteSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
            return _cachedCoreVignetteSprite;
        }
    }
}
