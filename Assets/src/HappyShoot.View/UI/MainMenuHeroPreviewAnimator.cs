using UnityEngine;
using UnityEngine.UI;
using HappyShoot.Domain.Combat;
using HappyShoot.Domain.Entities;
using HappyShoot.View.CharacterMotion;

namespace HappyShoot.View.UI
{
    /// <summary>
    /// Phase 7 Stage C living Main Menu chibi preview animator (0-GC, Zero-Blur).
    /// Runs strictly on Time.unscaledDeltaTime because Main Menu pauses gameplay (Time.timeScale == 0).
    /// Drives class-distinct cute idle breathing/hover, random auto-blink, periodic idle charm hops,
    /// and joyful (^ ^) double-hop reactions when selected as starting leader!
    /// </summary>
    public sealed class MainMenuHeroPreviewAnimator : MonoBehaviour
    {
        private const float BlinkDuration = 0.085f;

        private RectTransform _rt;
        private Vector2 _baseAnchoredPos;
        private CharacterClassType _classType = CharacterClassType.Wizard;
        private bool _isUnlocked = true;
        private float _phaseOffset;

        private Image _eyeOverlayImg;
        private RectTransform _eyeOverlayRt;
        private bool _lastEyeEnabled;
        private Sprite _lastEyeSprite;

        private float _elapsed;
        private float _blinkCooldown = 2.6f;
        private float _blinkTimer;
        private bool _isBlinking;
        private float _happyTimer;
        private float _charmCooldown = 4.2f;
        private float _charmTimer;
        private uint _rngState = 0x7A319E4Bu;
        private bool _initialized;

        public void Initialize(CharacterClassType classType, bool isUnlocked, float phaseOffset = 0f)
        {
            _classType = classType;
            _isUnlocked = isUnlocked;
            _phaseOffset = phaseOffset;
            _rt = GetComponent<RectTransform>();
            if (_rt != null) _baseAnchoredPos = _rt.anchoredPosition;

            // Isolate 60fps portrait bobbing/blinking into a nested sub-Canvas so the parent Main Menu popup Canvas never rebuilds.
            var subCanvas = GetComponent<Canvas>();
            if (subCanvas == null) subCanvas = gameObject.AddComponent<Canvas>();
            subCanvas.overrideSorting = false;

            _rngState ^= (uint)((int)classType * 2654435761u) + (uint)(phaseOffset * 997f);
            _blinkCooldown = NextRange(2.2f, 4.6f);
            _charmCooldown = NextRange(3.6f, 5.8f);

            BuildEyeOverlay();
            _initialized = true;
        }

        public void TriggerHappyBounce(float duration = 1.15f)
        {
            if (!_isUnlocked) return;
            _happyTimer = Mathf.Max(_happyTimer, duration);
            _isBlinking = false;
        }

        private void BuildEyeOverlay()
        {
            if (_rt == null || !_isUnlocked || _eyeOverlayImg != null) return;

            var eyeGo = new GameObject("PreviewEyeOverlay", typeof(RectTransform));
            eyeGo.transform.SetParent(_rt, false);
            _eyeOverlayRt = eyeGo.GetComponent<RectTransform>();

            // Exact normalized eye height & width matching 350x450 sprites (preserveAspect fits inside square)
            float yNorm = _classType switch
            {
                CharacterClassType.Warrior => 0.648f,
                CharacterClassType.Wizard => 0.485f,
                _ => 0.475f
            };
            float widthFactor = _classType == CharacterClassType.Warrior ? 0.255f : 0.275f;
            float heightFactor = widthFactor * (12f / 28f);

            _eyeOverlayRt.anchorMin = new Vector2(0.5f, yNorm);
            _eyeOverlayRt.anchorMax = new Vector2(0.5f, yNorm);
            _eyeOverlayRt.pivot = new Vector2(0.5f, 0.5f);
            _eyeOverlayRt.anchoredPosition = Vector2.zero;
            float baseSize = Mathf.Min(_rt.sizeDelta.x, _rt.sizeDelta.y);
            if (baseSize < 10f) baseSize = 120f;
            _eyeOverlayRt.sizeDelta = new Vector2(baseSize * widthFactor, baseSize * heightFactor);

            _eyeOverlayImg = eyeGo.AddComponent<Image>();
            _lastEyeSprite = HeroEyeExpressionView.GetExpressionSprite(_classType, HeroExpressionState.Normal, false);
            _eyeOverlayImg.sprite = _lastEyeSprite;
            _eyeOverlayImg.preserveAspect = true;
            _eyeOverlayImg.raycastTarget = false;
            _eyeOverlayImg.enabled = false;
            _lastEyeEnabled = false;
        }

        private void Update()
        {
            if (!_initialized || _rt == null || !_isUnlocked) return;

            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            if (dt <= 0f) return;

            _elapsed += dt;
            float t = _elapsed + _phaseOffset;

            // 1. Class-distinct cute idle breathing / floating
            float bobY;
            float sqX = 1f;
            float sqY = 1f;
            float tiltZ = 0f;

            if (_classType == CharacterClassType.Wizard)
            {
                bobY = Mathf.Sin(t * 2.8f) * 5.5f + 2.5f;
                float breathe = Mathf.Sin(t * 2.8f) * 0.03f;
                sqX = 1f - breathe * 0.5f;
                sqY = 1f + breathe;
                tiltZ = Mathf.Sin(t * 1.4f) * 2.2f;
            }
            else if (_classType == CharacterClassType.Ranger)
            {
                bobY = Mathf.Abs(Mathf.Sin(t * 3.4f)) * 3.8f;
                float breathe = Mathf.Sin(t * 3.4f) * 0.032f;
                sqX = 1f - breathe * 0.5f;
                sqY = 1f + breathe;
                tiltZ = Mathf.Sin(t * 1.9f) * 2.6f;
            }
            else
            {
                bobY = Mathf.Abs(Mathf.Sin(t * 2.4f)) * 3.2f;
                float breathe = Mathf.Sin(t * 2.4f) * 0.035f;
                sqX = 1f - breathe * 0.5f;
                sqY = 1f + breathe;
                tiltZ = Mathf.Sin(t * 1.3f) * 1.8f;
            }

            // 2. Periodic playful idle charm hop
            if (_charmTimer > 0f)
            {
                _charmTimer = Mathf.Max(0f, _charmTimer - dt);
                float p = 1f - (_charmTimer / 0.85f);
                float hop = Mathf.Abs(Mathf.Sin(p * Mathf.PI * 2f));
                bobY += hop * 8.0f;
                tiltZ += Mathf.Sin(p * Mathf.PI * 2f) * 7.5f;
                sqX *= 1f - (0.05f * hop);
                sqY *= 1f + (0.06f * hop);
            }
            else
            {
                _charmCooldown -= dt;
                if (_charmCooldown <= 0f)
                {
                    _charmTimer = 0.85f;
                    _charmCooldown = NextRange(4.2f, 6.6f);
                }
            }

            // 3. Excited happy double-hop when selected as starting leader
            bool isHappy = _happyTimer > 0f;
            if (isHappy)
            {
                _happyTimer = Mathf.Max(0f, _happyTimer - dt);
                float hop = Mathf.Abs(Mathf.Sin(_happyTimer * 12f));
                bobY += hop * 11.5f;
                sqX *= 1f - (0.07f * hop);
                sqY *= 1f + (0.09f * hop);
                tiltZ += Mathf.Sin(_happyTimer * 12f) * 6.0f;
            }

            _rt.anchoredPosition = new Vector2(_baseAnchoredPos.x, _baseAnchoredPos.y + bobY);
            _rt.localScale = new Vector3(sqX, sqY, 1f);
            _rt.localRotation = Quaternion.Euler(0f, 0f, tiltZ);

            // 4. Blink & Happy (^ ^) expression overlay
            UpdateEyeOverlay(dt, isHappy || _charmTimer > 0.25f);
        }

        private void UpdateEyeOverlay(float dt, bool showHappy)
        {
            if (_eyeOverlayImg == null) return;

            if (showHappy)
            {
                _isBlinking = false;
                ApplyEyeVisual(true, HeroEyeExpressionView.GetExpressionSprite(_classType, HeroExpressionState.Happy, false));
                return;
            }

            if (_isBlinking)
            {
                _blinkTimer -= dt;
                if (_blinkTimer <= 0f)
                {
                    _isBlinking = false;
                    _blinkCooldown = NextRange(2.5f, 5.0f);
                }
            }
            else
            {
                _blinkCooldown -= dt;
                if (_blinkCooldown <= 0f)
                {
                    _isBlinking = true;
                    _blinkTimer = BlinkDuration;
                }
            }

            if (_isBlinking)
            {
                ApplyEyeVisual(true, HeroEyeExpressionView.GetExpressionSprite(_classType, HeroExpressionState.Normal, true));
            }
            else
            {
                ApplyEyeVisual(false, _lastEyeSprite);
            }
        }

        private void ApplyEyeVisual(bool enabledState, Sprite sprite)
        {
            if (_lastEyeEnabled != enabledState)
            {
                _lastEyeEnabled = enabledState;
                _eyeOverlayImg.enabled = enabledState;
            }
            if (enabledState && _lastEyeSprite != sprite)
            {
                _lastEyeSprite = sprite;
                _eyeOverlayImg.sprite = sprite;
            }
        }

        private float NextRange(float min, float max)
        {
            _rngState = (_rngState * 1664525u) + 1013904223u;
            float u = ((_rngState >> 8) & 0xFFFFu) / 65535f;
            return Mathf.Lerp(min, max, u);
        }
    }
}
