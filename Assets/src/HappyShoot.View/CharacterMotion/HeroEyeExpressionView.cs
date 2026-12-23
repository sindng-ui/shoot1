using UnityEngine;
using HappyShoot.Domain.Combat;
using HappyShoot.Domain.Entities;
using HappyShoot.View.Utils;

namespace HappyShoot.View.CharacterMotion
{
    /// <summary>
    /// Phase 7 Stage C living expressive eyes layer (0-GC, FilterMode.Point, Zero-Blur).
    /// Draws class-matched dark visor/hood/mask socket + glowing pixel eyes cleanly over HeadVisual
    /// so blinks (- -), AttackFocus (> <), Hurt (X X), LowHp (trembling + sweat drop), and Happy (^ ^)
    /// never double-ghost over static painted eyes. Auto-hides on Back/BackDiagonal views.
    /// </summary>
    public sealed class HeroEyeExpressionView
    {
        private const int EyeTexW = 28;
        private const int EyeTexH = 12;
        private const float BlinkDuration = 0.085f;

        // Cached [classIndex 0..2, visualMode 0..5] where mode: 0=Normal,1=Blink,2=AttackFocus,3=Hurt,4=LowHp,5=Happy
        private static Sprite[,] _eyeSprites;
        private static Sprite _sweatDropSprite;
        private static Sprite _sparkleSprite;

        private GameObject _eyeGo;
        private SpriteRenderer _eyeSr;
        private GameObject _accentGo;
        private SpriteRenderer _accentSr;
        private Transform _currentParent;

        private HeroExpressionState _currentExpression = HeroExpressionState.Normal;
        private bool _isBlinking;
        private float _blinkCooldown = 2.8f;
        private float _blinkTimer;
        private float _hurtTimer;
        private float _happyTimer;
        private float _hpRatio = 1.0f;
        private Vector2 _aimDir = Vector2.down;
        private float _accentPhase;
        private uint _rngState = 0x3C9A17E5u;

        public HeroExpressionState CurrentExpression => _currentExpression;
        public bool IsBlinking => _isBlinking;
        public bool IsEyeOverlayVisible => _eyeGo != null && _eyeGo.activeSelf;
        public SpriteRenderer EyeRenderer => _eyeSr;

        public void Initialize(Transform defaultParent)
        {
            EnsureSprites();
            _currentParent = defaultParent;

            _eyeGo = new GameObject("EyeExpressionOverlay");
            _eyeGo.transform.SetParent(defaultParent, false);
            _eyeSr = _eyeGo.AddComponent<SpriteRenderer>();
            _eyeGo.SetActive(false);

            _accentGo = new GameObject("EyeAccentOverlay");
            _accentGo.transform.SetParent(_eyeGo.transform, false);
            _accentSr = _accentGo.AddComponent<SpriteRenderer>();
            _accentGo.SetActive(false);
        }

        public void Reset()
        {
            _currentExpression = HeroExpressionState.Normal;
            _isBlinking = false;
            _blinkTimer = 0f;
            _blinkCooldown = NextRange(2.5f, 4.8f);
            _hurtTimer = 0f;
            _happyTimer = 0f;
            _hpRatio = 1.0f;
            _aimDir = Vector2.down;
            _accentPhase = 0f;
            if (_accentGo != null) _accentGo.SetActive(false);
        }

        public void TriggerHurt(float duration = 0.40f) => _hurtTimer = Mathf.Max(_hurtTimer, duration);
        public void TriggerHappy(float duration = 1.65f) => _happyTimer = Mathf.Max(_happyTimer, duration);
        public void SetHealthRatio(float hpRatio) => _hpRatio = Mathf.Clamp01(hpRatio);
        public void SetAimDirection(Vector2 aimDir)
        {
            if (aimDir.sqrMagnitude > 0.001f) _aimDir = aimDir.normalized;
        }

        public void Update(
            float dt,
            CharacterClassType classType,
            HeroSpriteHelper.ViewDirection viewDir,
            bool facingLeft,
            bool isAttacking,
            bool forceHappySparkle,
            Transform targetParent,
            float worldY,
            float alphaMultiplier)
        {
            if (_eyeGo == null) return;

            bool enabled = CharacterMotionRuntime.ActiveConfig.EnableEyeExpressions;
            bool isBackView = viewDir == HeroSpriteHelper.ViewDirection.Back
                           || viewDir == HeroSpriteHelper.ViewDirection.BackDiagonal;

            if (!enabled || isBackView || targetParent == null)
            {
                if (_eyeGo.activeSelf) _eyeGo.SetActive(false);
                if (_accentGo != null && _accentGo.activeSelf) _accentGo.SetActive(false);
                return;
            }

            if (_currentParent != targetParent)
            {
                _currentParent = targetParent;
                _eyeGo.transform.SetParent(targetParent, false);
            }

            if (_hurtTimer > 0f) _hurtTimer = Mathf.Max(0f, _hurtTimer - dt);
            if (_happyTimer > 0f) _happyTimer = Mathf.Max(0f, _happyTimer - dt);
            _accentPhase += dt;

            _currentExpression = HeroExpressionResolver.Resolve(
                isHurt: _hurtTimer > 0f,
                isHappy: _happyTimer > 0f || forceHappySparkle,
                isAttacking: isAttacking,
                hpRatio: _hpRatio);

            // Auto-blink only in Normal / LowHp states
            if (_currentExpression == HeroExpressionState.Normal || _currentExpression == HeroExpressionState.LowHp)
            {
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
            }
            else
            {
                _isBlinking = false;
            }

            if (!_eyeGo.activeSelf) _eyeGo.SetActive(true);
            _eyeSr.sprite = GetExpressionSprite(classType, _currentExpression, _isBlinking);
            _eyeSr.flipX = facingLeft;
            _eyeSr.color = new Color(1f, 1f, 1f, Mathf.Clamp01(alphaMultiplier));
            SortingLayerHelper.ApplyActorYSort(_eyeSr, worldY, 2);

            // Class-calibrated local eye anchor matching 350x450 sprites (Warrior PPU 420, Wizard 360, Ranger 320)
            float baseY = classType switch
            {
                CharacterClassType.Warrior => 0.374f,
                CharacterClassType.Wizard => 0.230f,
                _ => 0.247f
            };
            float baseScale = classType switch
            {
                CharacterClassType.Warrior => 0.92f,
                CharacterClassType.Wizard => 0.98f,
                _ => 1.05f
            };

            float facingSign = facingLeft ? -1f : 1f;
            float perspX = viewDir == HeroSpriteHelper.ViewDirection.Side
                ? facingSign * 0.070f
                : (viewDir == HeroSpriteHelper.ViewDirection.FrontDiagonal ? facingSign * 0.030f : 0f);
            float perspScaleX = viewDir == HeroSpriteHelper.ViewDirection.Side
                ? 0.68f
                : (viewDir == HeroSpriteHelper.ViewDirection.FrontDiagonal ? 0.86f : 1.0f);

            // Subtle ±1.5px look-at tracking toward aim/target + cute LowHp tremble
            float lookX = Mathf.Clamp(_aimDir.x * 0.015f, -0.016f, 0.016f);
            float lookY = Mathf.Clamp(_aimDir.y * 0.010f, -0.011f, 0.011f);
            float trembleX = _currentExpression == HeroExpressionState.LowHp ? Mathf.Sin(_accentPhase * 42f) * 0.008f : 0f;

            _eyeGo.transform.localPosition = new Vector3(perspX + lookX + trembleX, baseY + lookY, 0f);
            _eyeGo.transform.localScale = new Vector3(baseScale * perspScaleX, baseScale, 1f);

            UpdateAccentOverlay(facingSign, worldY, alphaMultiplier);
        }

        private void UpdateAccentOverlay(float facingSign, float worldY, float alphaMultiplier)
        {
            if (_accentGo == null || _accentSr == null) return;

            if (_currentExpression == HeroExpressionState.LowHp)
            {
                if (!_accentGo.activeSelf) _accentGo.SetActive(true);
                _accentSr.sprite = _sweatDropSprite;
                float bob = Mathf.Sin(_accentPhase * 7.5f) * 0.018f;
                _accentGo.transform.localPosition = new Vector3(facingSign * 0.16f, 0.055f + bob, 0f);
                _accentGo.transform.localScale = Vector3.one * 0.95f;
                _accentSr.color = new Color(1f, 1f, 1f, Mathf.Clamp01(alphaMultiplier));
                SortingLayerHelper.ApplyActorYSort(_accentSr, worldY, 3);
            }
            else if (_currentExpression == HeroExpressionState.Happy)
            {
                if (!_accentGo.activeSelf) _accentGo.SetActive(true);
                _accentSr.sprite = _sparkleSprite;
                float pulse = 0.78f + Mathf.Abs(Mathf.Sin(_accentPhase * 9.0f)) * 0.42f;
                _accentGo.transform.localPosition = new Vector3(facingSign * 0.165f, 0.085f + Mathf.Sin(_accentPhase * 5f) * 0.015f, 0f);
                _accentGo.transform.localScale = Vector3.one * pulse;
                _accentSr.color = new Color(1f, 0.96f, 0.55f, Mathf.Clamp01(alphaMultiplier));
                SortingLayerHelper.ApplyActorYSort(_accentSr, worldY, 3);
            }
            else if (_accentGo.activeSelf)
            {
                _accentGo.SetActive(false);
            }
        }

        public static Sprite GetExpressionSprite(CharacterClassType classType, HeroExpressionState state, bool isBlinking)
        {
            EnsureSprites();
            int classIdx = ClassToIndex(classType);
            int modeIdx = isBlinking ? 1 : state switch
            {
                HeroExpressionState.AttackFocus => 2,
                HeroExpressionState.Hurt => 3,
                HeroExpressionState.LowHp => 4,
                HeroExpressionState.Happy => 5,
                _ => 0
            };
            return _eyeSprites[classIdx, modeIdx];
        }

        public static Color GetClassEyeColor(CharacterClassType classType) => classType switch
        {
            CharacterClassType.Warrior => new Color(0.27f, 0.95f, 1.00f, 1f),
            CharacterClassType.Wizard => new Color(0.36f, 0.96f, 1.00f, 1f),
            _ => new Color(1.00f, 0.70f, 0.19f, 1f)
        };

        private static Color GetClassSocketColor(CharacterClassType classType) => classType switch
        {
            CharacterClassType.Warrior => new Color(0.11f, 0.13f, 0.19f, 1f),
            CharacterClassType.Wizard => new Color(0.06f, 0.03f, 0.13f, 1f),
            _ => new Color(0.18f, 0.11f, 0.09f, 1f)
        };

        private static int ClassToIndex(CharacterClassType classType) => classType switch
        {
            CharacterClassType.Warrior => 0,
            CharacterClassType.Wizard => 1,
            _ => 2
        };

        private float NextRange(float min, float max)
        {
            _rngState = (_rngState * 1664525u) + 1013904223u;
            float t = ((_rngState >> 8) & 0xFFFFu) / 65535f;
            return Mathf.Lerp(min, max, t);
        }

        private static void EnsureSprites()
        {
            if (_eyeSprites != null) return;
            _eyeSprites = new Sprite[3, 6];
            var classes = new[] { CharacterClassType.Warrior, CharacterClassType.Wizard, CharacterClassType.Ranger };

            for (int c = 0; c < classes.Length; c++)
            {
                Color socket = GetClassSocketColor(classes[c]);
                Color glow = GetClassEyeColor(classes[c]);
                for (int m = 0; m < 6; m++)
                {
                    _eyeSprites[c, m] = BuildEyeSprite(classes[c], m, socket, glow);
                }
            }

            _sweatDropSprite = BuildSweatDropSprite();
            _sparkleSprite = BuildSparkleSprite();
        }

        private static Sprite BuildEyeSprite(CharacterClassType classType, int mode, Color socket, Color glow)
        {
            var tex = new Texture2D(EyeTexW, EyeTexH, TextureFormat.RGBA32, false)
            {
                name = $"HeroEye_{classType}_{mode}",
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };
            var px = new Color[EyeTexW * EyeTexH];
            Color core = Color.Lerp(glow, Color.white, 0.55f);
            Color softGlow = Color.Lerp(socket, glow, 0.45f);

            // 1. Paint matched dark visor/hood/mask socket patch so static painted eyes underneath are cleanly occluded
            for (int y = 1; y < EyeTexH - 1; y++)
            {
                for (int x = 1; x < EyeTexW - 1; x++)
                {
                    bool corner = (x <= 2 || x >= EyeTexW - 3) && (y <= 1 || y >= EyeTexH - 2);
                    if (!corner) px[y * EyeTexW + x] = socket;
                }
            }

            // Left eye center x=8, Right eye center x=19 (within 28x12)
            DrawSingleEye(px, 8, 6, isRight: false, mode, glow, core, softGlow);
            DrawSingleEye(px, 19, 6, isRight: true, mode, glow, core, softGlow);

            tex.SetPixels(px);
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, EyeTexW, EyeTexH), new Vector2(0.5f, 0.5f), 100f);
        }

        private static void DrawSingleEye(Color[] px, int cx, int cy, bool isRight, int mode, Color glow, Color core, Color softGlow)
        {
            if (mode == 0) // Normal cute glowing oval with highlight
            {
                FillRect(px, cx - 2, cy - 2, cx + 2, cy + 1, softGlow);
                FillRect(px, cx - 2, cy - 1, cx + 2, cy + 1, glow);
                Plot(px, cx - 1, cy + 1, core);
                Plot(px, cx, cy, core);
            }
            else if (mode == 1) // Blink (- -)
            {
                FillRect(px, cx - 3, cy - 1, cx + 3, cy - 1, glow);
                FillRect(px, cx - 2, cy - 1, cx + 2, cy - 1, core);
            }
            else if (mode == 2) // AttackFocus (> < cute fierce)
            {
                int dir = isRight ? -1 : 1;
                for (int i = -2; i <= 2; i++)
                {
                    int yTop = cy + 2 - Mathf.Abs(i + dir);
                    Plot(px, cx + i, yTop, glow);
                    Plot(px, cx + i, yTop - 1, core);
                }
                Plot(px, cx, cy, core);
            }
            else if (mode == 3) // Hurt (X X)
            {
                for (int i = -2; i <= 2; i++)
                {
                    Plot(px, cx + i, cy + i, glow);
                    Plot(px, cx + i, cy - i, glow);
                }
                Plot(px, cx, cy, core);
            }
            else if (mode == 4) // LowHp wide panicked eyes
            {
                FillRect(px, cx - 2, cy - 2, cx + 2, cy + 2, glow);
                FillRect(px, cx - 1, cy - 1, cx + 1, cy + 1, core);
                Plot(px, cx, cy, new Color(0.10f, 0.12f, 0.18f, 1f));
            }
            else // Happy (^ ^)
            {
                Plot(px, cx - 3, cy - 1, glow);
                Plot(px, cx - 2, cy, glow);
                Plot(px, cx - 1, cy + 1, core);
                Plot(px, cx, cy + 2, core);
                Plot(px, cx + 1, cy + 1, core);
                Plot(px, cx + 2, cy, glow);
                Plot(px, cx + 3, cy - 1, glow);
            }
        }

        private static Sprite BuildSweatDropSprite()
        {
            const int w = 8, h = 12;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            var px = new Color[w * h];
            Color outline = new Color(0.10f, 0.25f, 0.55f, 1f);
            Color fill = new Color(0.38f, 0.85f, 1.00f, 1f);
            Color hi = Color.white;
            for (int y = 1; y < h - 1; y++)
            {
                float halfW = y > 6 ? (h - 1 - y) * 0.65f : Mathf.Sqrt(Mathf.Max(0f, 9f - (y - 3.5f) * (y - 3.5f)));
                for (int x = 0; x < w; x++)
                {
                    float dx = Mathf.Abs(x - 3.5f);
                    if (dx <= halfW) px[y * w + x] = (dx > halfW - 1.1f || y == 1) ? outline : fill;
                }
            }
            px[4 * w + 3] = hi;
            px[5 * w + 3] = hi;
            tex.SetPixels(px);
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f);
        }

        private static Sprite BuildSparkleSprite()
        {
            const int s = 10;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            var px = new Color[s * s];
            Color gold = new Color(1.0f, 0.90f, 0.35f, 1f);
            int c = 4;
            for (int i = -4; i <= 4; i++)
            {
                px[(c + i) * s + c] = Mathf.Abs(i) <= 1 ? Color.white : gold;
                px[c * s + (c + i)] = Mathf.Abs(i) <= 1 ? Color.white : gold;
            }
            px[(c + 1) * s + (c + 1)] = gold;
            px[(c + 1) * s + (c - 1)] = gold;
            px[(c - 1) * s + (c + 1)] = gold;
            px[(c - 1) * s + (c - 1)] = gold;
            tex.SetPixels(px);
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 100f);
        }

        private static void FillRect(Color[] px, int x0, int y0, int x1, int y1, Color col)
        {
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                    Plot(px, x, y, col);
        }

        private static void Plot(Color[] px, int x, int y, Color col)
        {
            if (x >= 0 && x < EyeTexW && y >= 0 && y < EyeTexH) px[y * EyeTexW + x] = col;
        }
    }
}
