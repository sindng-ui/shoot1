using UnityEngine;
using UnityEngine.UI;
using HappyShoot.View.Utils;

namespace HappyShoot.View.UI.Core
{
    /// <summary>
    /// Zero-Blur full-bleed screen transition veil mounted on UiLayer.System (subPriority=90).
    /// Uses reveal fade-in on synchronous mode transitions (Hub->Battle, Act3/4, SideScroll) so
    /// zero gameplay/test timing regresses, and completely deactivates when idle (0 overdraw, 0 Update cost).
    /// </summary>
    public sealed class ScreenTransitionView : MonoBehaviour
    {
        private static ScreenTransitionView _instance;

        public static ScreenTransitionView Instance => _instance;

        private GameObject _veilGo;
        private Image _veilImg;
        private Color _baseTint = new Color(0.04f, 0.04f, 0.08f, 1f);
        private float _startAlpha;
        private float _currentAlpha;
        private float _elapsed;
        private float _duration;
        private bool _playing;

        public bool IsActive => _veilGo != null && _veilGo.activeSelf;
        public float CurrentAlpha => _currentAlpha;

        public static ScreenTransitionView EnsureCreated()
        {
            if (_instance != null)
            {
                _instance.EnsureUi();
                return _instance;
            }

            _instance = FindFirstObjectByType<ScreenTransitionView>();
            if (_instance == null)
            {
                var go = new GameObject("ScreenTransitionUI");
                _instance = go.AddComponent<ScreenTransitionView>();
            }

            _instance.EnsureUi();
            return _instance;
        }

        private void Awake()
        {
            if (_instance == null) _instance = this;
            EnsureUi();
        }

        private void OnDestroy()
        {
            if (_instance == this) _instance = null;
            if (_veilGo != null) Destroy(_veilGo);
        }

        private void EnsureUi()
        {
            if (_veilGo != null) return;

            var canvasMgr = UiCanvasManager.EnsureInitialized();
            _veilGo = new GameObject("ScreenTransitionVeil", typeof(RectTransform), typeof(Image));
            var rt = _veilGo.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            _veilImg = _veilGo.GetComponent<Image>();
            _veilImg.sprite = SpriteHelper.GetOrCreateWhiteSprite();
            _veilImg.color = new Color(0f, 0f, 0f, 0f);
            _veilImg.raycastTarget = false;

            canvasMgr.Mount(UiLayer.System, rt, subPriority: 90, insideSafeArea: false);
            _veilGo.SetActive(false);
            enabled = false;
        }

        public void PlayRevealFadeIn(float durationSeconds, Color tint)
        {
            EnsureUi();
            _baseTint = new Color(tint.r, tint.g, tint.b, 1f);
            _startAlpha = Mathf.Clamp(tint.a, 0.85f, 1.0f);
            _currentAlpha = _startAlpha;
            _elapsed = 0f;
            _duration = Mathf.Max(0.08f, durationSeconds);
            _playing = true;

            _veilImg.color = new Color(_baseTint.r, _baseTint.g, _baseTint.b, _currentAlpha);
            _veilGo.SetActive(true);
            enabled = true;
        }

        public void Tick(float unscaledDt)
        {
            if (!_playing || _veilGo == null || _veilImg == null) return;
            if (unscaledDt <= 0f) return;

            _elapsed += unscaledDt;
            float t = Mathf.Clamp01(_elapsed / _duration);
            // Smooth ease-out alpha decay
            float eased = 1f - t * t * (3f - 2f * t);
            _currentAlpha = _startAlpha * eased;

            if (t >= 1f || _currentAlpha <= 0.001f)
            {
                _currentAlpha = 0f;
                _playing = false;
                _veilImg.color = new Color(_baseTint.r, _baseTint.g, _baseTint.b, 0f);
                _veilGo.SetActive(false);
                enabled = false;
                return;
            }

            _veilImg.color = new Color(_baseTint.r, _baseTint.g, _baseTint.b, _currentAlpha);
        }

        private void Update()
        {
            Tick(Time.unscaledDeltaTime);
        }
    }
}
