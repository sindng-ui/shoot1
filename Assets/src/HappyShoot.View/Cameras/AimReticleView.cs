using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using HappyShoot.View.UI.Core;
using HappyShoot.View.Utils;

namespace HappyShoot.View.Cameras
{
    /// <summary>
    /// Presentation manager for the Soulstone-style Neon Lime-Green Aim Reticle.
    /// Renders on a dedicated highest-layer ScreenSpaceOverlay Canvas (sortingOrder: 32760)
    /// ensuring it always renders cleanly above Sandbox menus, HUDs, and world entities.
    /// Strictly modular and under 180 lines (500-line architecture rule).
    /// </summary>
    public class AimReticleView : MonoBehaviour
    {
        public const float MouseIdleTimeout = 2.0f;
        public static bool IsMouseAimActive { get; private set; } = false;
        public static bool IsMouseActivelyMoving { get; private set; } = false;
        public static bool SuppressInHub { get; set; } = false;

        private Image _reticleImage;
        private RectTransform _reticleRt;
        private Camera _mainCamera;
        private Vector2 _currentScreenPos;
        private float _clickPulseScale = 1.0f;

        private Vector2 _lastMouseScreenPos;
        private float _mouseIdleTimer;
        private float _activeMoveCooldown;
        private float _currentAlpha = 0.0f;
        private bool _wasPaused = true;
        private float _appliedAlpha = -1f;
        private float _appliedScale = -1f;
        private Vector2 _appliedPos = new Vector2(float.NaN, float.NaN);

        public void Initialize(Camera mainCam = null)
        {
            _mainCamera = mainCam != null ? mainCam : Camera.main;

            // Mount reticle inside unified Raycast-free Layer 3 System Canvas (sortingOrder 300)
            var canvasMgr = UiCanvasManager.EnsureInitialized();
            var systemRoot = canvasMgr.GetLayerFullBleedRoot(UiLayer.System);

            var iconGo = new GameObject("ReticleImage", typeof(RectTransform));
            iconGo.transform.SetParent(systemRoot, false);
            _reticleRt = iconGo.GetComponent<RectTransform>();
            _reticleRt.anchorMin = _reticleRt.anchorMax = _reticleRt.pivot = new Vector2(0.5f, 0.5f);
            _reticleRt.sizeDelta = new Vector2(48f, 48f);

            _reticleImage = iconGo.AddComponent<Image>();
            _reticleImage.sprite = ReticleSpriteHelper.GetOrCreateAimReticleSprite(48);
            _reticleImage.color = new Color(1f, 1f, 1f, 0f);
            _reticleImage.raycastTarget = false;

            IsMouseAimActive = false;
            IsMouseActivelyMoving = false;
            _mouseIdleTimer = MouseIdleTimeout;
            _activeMoveCooldown = 0f;
            _currentAlpha = 0.0f;
            _currentScreenPos = Mouse.current != null ? Mouse.current.position.ReadValue() : (Vector2)Input.mousePosition;
            _lastMouseScreenPos = _currentScreenPos;
            _wasPaused = true;
        }

        private void OnEnable()
        {
            if (Time.timeScale > 0f)
            {
                Cursor.visible = false;
            }
            IsMouseAimActive = false;
            IsMouseActivelyMoving = false;
            _mouseIdleTimer = MouseIdleTimeout;
            _activeMoveCooldown = 0f;
            _currentAlpha = 0.0f;
            _currentScreenPos = Mouse.current != null ? Mouse.current.position.ReadValue() : (Vector2)Input.mousePosition;
            _lastMouseScreenPos = _currentScreenPos;
            _wasPaused = true;
            if (_reticleImage != null) _reticleImage.color = new Color(1f, 1f, 1f, 0f);
        }

        private void OnDisable()
        {
            Cursor.visible = true;
            IsMouseAimActive = false;
            IsMouseActivelyMoving = false;
        }

        private void OnDestroy()
        {
            Cursor.visible = true;
            IsMouseAimActive = false;
            IsMouseActivelyMoving = false;
            SuppressInHub = false;
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus || SuppressInHub)
            {
                Cursor.visible = true;
            }
            else if (Time.timeScale > 0f && gameObject.activeInHierarchy)
            {
                Cursor.visible = false;
            }
        }

        private void Update()
        {
            if (_mainCamera == null)
            {
                _mainCamera = Camera.main;
            }

            // If game is paused (Time.timeScale == 0) or in peaceful Hub Sanctuary, show OS cursor and hide aim reticle
            if (Time.timeScale == 0f || SuppressInHub)
            {
                if (!Cursor.visible) Cursor.visible = true;
                if (_reticleImage != null && _reticleImage.enabled) _reticleImage.enabled = false;
                _wasPaused = true;
                IsMouseAimActive = false;
                IsMouseActivelyMoving = false;
                return;
            }
            else
            {
                if (Cursor.visible) Cursor.visible = false;
            }

            Vector2 mouseScreenPos = Vector2.zero;
            bool isMouseActive = false;

            if (Mouse.current != null)
            {
                mouseScreenPos = Mouse.current.position.ReadValue();
                isMouseActive = true;

                // When resuming from pause / character select, sync last position to prevent false mouse delta trigger
                if (_wasPaused)
                {
                    _wasPaused = false;
                    _lastMouseScreenPos = mouseScreenPos;
                    _mouseIdleTimer = MouseIdleTimeout;
                    _activeMoveCooldown = 0f;
                    IsMouseAimActive = false;
                    IsMouseActivelyMoving = false;
                    return;
                }

                // Mouse movement & click idle timer detection
                float deltaDistSqr = (mouseScreenPos - _lastMouseScreenPos).sqrMagnitude;
                bool isClicked = Mouse.current.leftButton.wasPressedThisFrame;

                if (deltaDistSqr > 4.0f || isClicked)
                {
                    _mouseIdleTimer = 0f;
                    _activeMoveCooldown = 0.25f;
                    IsMouseAimActive = true;
                    IsMouseActivelyMoving = true;
                    _lastMouseScreenPos = mouseScreenPos;
                }
                else
                {
                    if (_activeMoveCooldown > 0f)
                    {
                        _activeMoveCooldown -= Time.unscaledDeltaTime;
                        if (_activeMoveCooldown <= 0f)
                        {
                            IsMouseActivelyMoving = false;
                        }
                    }

                    _mouseIdleTimer += Time.unscaledDeltaTime;
                    if (_mouseIdleTimer >= MouseIdleTimeout)
                    {
                        IsMouseAimActive = false;
                    }
                }

                // Click impulse pulse feedback
                if (isClicked)
                {
                    _clickPulseScale = 1.35f;
                }
            }

            if (!isMouseActive)
            {
                if (_reticleImage != null) _reticleImage.enabled = false;
                Cursor.visible = true;
                IsMouseAimActive = false;
                IsMouseActivelyMoving = false;
                return;
            }

            // Reticle Alpha smooth fade in/out based on idle state (dirty-checked to avoid idle Canvas rebuilds)
            float targetAlpha = IsMouseAimActive ? 1.0f : 0.0f;
            if (Mathf.Abs(_currentAlpha - targetAlpha) > 0.001f)
            {
                _currentAlpha = Mathf.MoveTowards(_currentAlpha, targetAlpha, Time.unscaledDeltaTime * 4.0f);
            }

            if (_reticleImage != null)
            {
                bool shouldEnable = _currentAlpha > 0.01f;
                if (_reticleImage.enabled != shouldEnable)
                {
                    _reticleImage.enabled = shouldEnable;
                }
                if (shouldEnable && Mathf.Abs(_appliedAlpha - _currentAlpha) > 0.005f)
                {
                    _appliedAlpha = _currentAlpha;
                    Color c = _reticleImage.color;
                    c.a = _currentAlpha;
                    _reticleImage.color = c;
                }
            }

            if (_currentAlpha <= 0.01f || _reticleRt == null)
                return;

            // Direct smooth screen position interpolation (dirty-checked)
            _currentScreenPos = Vector2.Lerp(_currentScreenPos, mouseScreenPos, Time.unscaledDeltaTime * 45f);
            if (float.IsNaN(_appliedPos.x)
                || Mathf.Abs(_appliedPos.x - _currentScreenPos.x) > 0.25f
                || Mathf.Abs(_appliedPos.y - _currentScreenPos.y) > 0.25f)
            {
                _appliedPos = _currentScreenPos;
                _reticleRt.position = new Vector3(_currentScreenPos.x, _currentScreenPos.y, 0f);
            }

            // Click impulse decay
            if (_clickPulseScale > 1.001f)
            {
                _clickPulseScale = Mathf.MoveTowards(_clickPulseScale, 1.0f, Time.unscaledDeltaTime * 4.5f);
            }

            // Subtle breathing idle pulse (1.0 ~ 1.08x, dirty-checked)
            float breath = 1.0f + 0.05f * Mathf.Sin(Time.unscaledTime * 4.2f);
            float finalScale = 1.15f * breath * _clickPulseScale;
            if (Mathf.Abs(_appliedScale - finalScale) > 0.005f)
            {
                _appliedScale = finalScale;
                _reticleRt.localScale = new Vector3(finalScale, finalScale, 1f);
            }
        }
    }
}
