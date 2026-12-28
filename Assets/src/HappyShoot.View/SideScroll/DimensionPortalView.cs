using System;
using TMPro;
using UnityEngine;
using HappyShoot.View.Cameras;
using HappyShoot.View.Player;
using HappyShoot.View.UI;
using HappyShoot.View.Utils;

namespace HappyShoot.View.SideScroll
{
    /// <summary>
    /// Mystic dimension rift portal that spawns upon defeating Boss 3 on 3rd clear.
    /// Features glowing cosmic swirl visual, proximity detection, and player vortex suction animation.
    /// Strictly modular and under 500 lines.
    /// </summary>
    public class DimensionPortalView : MonoBehaviour
    {
        private PlayerView _playerView;
        private Action _onEnteredCallback;
        private SpriteRenderer _frameSr;
        private SpriteRenderer _portalSr;
        private SpriteRenderer _glowSr;
        private SpriteRenderer _shadowSr;
        private SpriteRenderer _innerShadowSr;
        private Transform _labelTf;
        private TextMeshPro _labelTmp;

        public SpriteRenderer FrameRenderer => _frameSr;
        public SpriteRenderer CoreRenderer => _portalSr;
        public SpriteRenderer GlowRenderer => _glowSr;
        public SpriteRenderer ShadowRenderer => _shadowSr;

        private float _swirlAngle;
        private float _pulseTimer;
        private bool _isEntering;
        private float _enterTimer;
        private Vector3 _enterStartPos;
        private PlayerInputHandler _playerInputHandler;
        private const float EnterDuration = 1.1f;
        private const float PortalCenterY = 0.85f;

        private static Sprite _portalSprite;
        private static Sprite _portalGlowSprite;

        public void Initialize(PlayerView playerView, Action onEnteredCallback)
        {
            _playerView = playerView;
            _onEnteredCallback = onEnteredCallback;

            BuildVisuals();
        }

        private void BuildVisuals()
        {
            // 1. Double 2.5D Ground Shadow (Deep, solid contact with the floor)
            var outerShadowGo = new GameObject("PortalOuterShadow");
            outerShadowGo.transform.SetParent(transform, false);
            outerShadowGo.transform.localPosition = new Vector3(0f, -0.05f, 0f);
            outerShadowGo.transform.localScale = new Vector3(3.2f, 1.25f, 1f);
            _shadowSr = outerShadowGo.AddComponent<SpriteRenderer>();
            _shadowSr.sprite = SpriteHelper.GetOrCreateBlobShadowSprite();
            SortingLayerHelper.ApplyLayer(_shadowSr, SortingLayerHelper.GroundDecalId, 10);
            _shadowSr.color = new Color(0.01f, 0.01f, 0.03f, 0.88f); // Deep solid shadow

            var innerShadowGo = new GameObject("PortalInnerShadow");
            innerShadowGo.transform.SetParent(transform, false);
            innerShadowGo.transform.localPosition = new Vector3(0f, 0.02f, 0f);
            innerShadowGo.transform.localScale = new Vector3(2.3f, 0.8f, 1f);
            _innerShadowSr = innerShadowGo.AddComponent<SpriteRenderer>();
            _innerShadowSr.sprite = SpriteHelper.GetOrCreateBlobShadowSprite();
            SortingLayerHelper.ApplyLayer(_innerShadowSr, SortingLayerHelper.GroundDecalId, 11);
            _innerShadowSr.color = new Color(0f, 0f, 0f, 0.98f); // Absolute occlusion contact

            // Center position elevated so portal bottom firmly plants onto the floor shadow
            Vector3 centerPos = new Vector3(0f, PortalCenterY, 0f);

            // 2. Outer Glow Aura (Above ground decals & blizzard VFX so never buried)
            var glowGo = new GameObject("PortalGlow");
            glowGo.transform.SetParent(transform, false);
            glowGo.transform.localPosition = centerPos;
            glowGo.transform.localScale = new Vector3(1.7f, 1.9f, 1f);
            _glowSr = glowGo.AddComponent<SpriteRenderer>();
            _glowSr.sprite = GetOrCreatePortalGlowSprite();
            SortingLayerHelper.ApplyLayer(_glowSr, SortingLayerHelper.VfxProjectilesId, 20);
            _glowSr.color = new Color(0.55f, 0.15f, 0.95f, 0.45f);

            // 3. Cosmic Portal Core (Rotating vortex inside stone gate)
            var coreGo = new GameObject("PortalCore");
            coreGo.transform.SetParent(transform, false);
            coreGo.transform.localPosition = centerPos;
            coreGo.transform.localScale = new Vector3(1.15f, 1.28f, 1f);
            _portalSr = coreGo.AddComponent<SpriteRenderer>();
            _portalSr.sprite = GetPortalCoreSprite();
            SortingLayerHelper.ApplyLayer(_portalSr, SortingLayerHelper.VfxProjectilesId, 22);

            // 4. Static Stone Frame (Firmly planted upright on the ground)
            var frameGo = new GameObject("PortalStoneFrame");
            frameGo.transform.SetParent(transform, false);
            frameGo.transform.localPosition = centerPos;
            frameGo.transform.localScale = new Vector3(1.15f, 1.28f, 1f);
            _frameSr = frameGo.AddComponent<SpriteRenderer>();
            _frameSr.sprite = GetPortalFrameSprite();
            SortingLayerHelper.ApplyLayer(_frameSr, SortingLayerHelper.VfxProjectilesId, 24); // In front of core vortex

            // 5. Crisp Zero-Blur world-space floating label above the portal gate
            var labelGo = new GameObject("PortalBeaconLabel");
            labelGo.transform.SetParent(transform, false);
            labelGo.transform.localPosition = new Vector3(0f, 2.35f, 0f);
            _labelTf = labelGo.transform;
            _labelTmp = labelGo.AddComponent<TextMeshPro>();
            var tmpFont = DamageFontHelper.GetDamageTmpFont();
            if (tmpFont != null) _labelTmp.font = tmpFont;
            _labelTmp.text = "▼ 차원문 진입 (Act 2)";
            _labelTmp.fontSize = 3.6f;
            _labelTmp.alignment = TextAlignmentOptions.Center;
            _labelTmp.color = new Color(0.92f, 0.80f, 1.0f, 1f);
            var mr = labelGo.GetComponent<MeshRenderer>();
            if (mr != null) SortingLayerHelper.ApplyLayer(mr, SortingLayerHelper.WorldUiId, 50);
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            _pulseTimer += dt * 2.2f;
            _swirlAngle += dt * 36f; // Smooth cosmic vortex drift

            // 1. Inner vortex core spins and pulses with life
            if (_portalSr != null)
            {
                _portalSr.transform.localRotation = Quaternion.Euler(0f, 0f, _swirlAngle);
                
                // Living organic breathing pulse
                float pulseX = 1.15f + Mathf.Sin(_pulseTimer) * 0.05f;
                float pulseY = 1.28f + Mathf.Sin(_pulseTimer + 0.4f) * 0.05f;
                _portalSr.transform.localScale = new Vector3(pulseX, pulseY, 1f);

                // Subtle chromatic breathing tint
                float tintB = 0.92f + Mathf.Sin(_pulseTimer * 1.5f) * 0.08f;
                _portalSr.color = new Color(1f, 0.95f + Mathf.Sin(_pulseTimer) * 0.05f, tintB, 1f);
            }

            // 2. Stone frame stays firmly planted on ground (NO ROTATION), with subtle energy hum
            if (_frameSr != null)
            {
                float frameHum = 1.28f + Mathf.Sin(_pulseTimer * 1.2f) * 0.015f;
                _frameSr.transform.localScale = new Vector3(1.15f, frameHum, 1f);
                // Subtle glowing runes pulse
                float runeGlow = 0.94f + Mathf.Sin(_pulseTimer * 2f) * 0.06f;
                _frameSr.color = new Color(runeGlow, runeGlow, 1f, 1f);
            }

            // 3. Glow aura rotates counter-clockwise
            if (_glowSr != null)
            {
                _glowSr.transform.localRotation = Quaternion.Euler(0f, 0f, -_swirlAngle * 0.4f);
                float glowAlpha = 0.35f + Mathf.Sin(_pulseTimer * 1.2f) * 0.15f;
                float glowScaleY = 1.9f + Mathf.Sin(_pulseTimer * 1.8f) * 0.1f;
                _glowSr.transform.localScale = new Vector3(1.7f, glowScaleY, 1f);
                _glowSr.color = new Color(0.7f, 0.25f, 1f, glowAlpha);
            }

            // 4. Ground shadows react with subtle breathing
            if (_shadowSr != null)
            {
                float shadowW = 3.2f + Mathf.Sin(_pulseTimer) * 0.12f;
                _shadowSr.transform.localScale = new Vector3(shadowW, 1.25f, 1f);
            }
            if (_innerShadowSr != null)
            {
                float innerW = 2.3f + Mathf.Sin(_pulseTimer) * 0.08f;
                _innerShadowSr.transform.localScale = new Vector3(innerW, 0.8f, 1f);
            }
            if (_labelTf != null)
            {
                _labelTf.localPosition = new Vector3(0f, 2.35f + Mathf.Sin(_pulseTimer * 1.4f) * 0.12f, 0f);
            }

            if (_isEntering)
            {
                UpdateEnteringSequence(dt);
                return;
            }

            // Proximity check with wizard player (check against portal center)
            if (_playerView != null)
            {
                Vector3 portalCenter = transform.position + Vector3.up * PortalCenterY;
                float dist = Vector2.Distance(portalCenter, _playerView.transform.position);
                if (dist <= 1.65f)
                {
                    StartEnteringSequence();
                }
            }
        }

        private void StartEnteringSequence()
        {
            _isEntering = true;
            _enterTimer = EnterDuration;

            if (_playerView != null)
            {
                _enterStartPos = _playerView.transform.position;
                _playerInputHandler = _playerView.GetComponent<PlayerInputHandler>();
                if (_playerInputHandler != null)
                {
                    _playerInputHandler.IsInputLocked = true;
                }
            }

            // Trigger portal entrance sound & camera rumble
            _playerView?.EventBus?.Publish(new Domain.Events.PlaySoundEvent(Domain.Events.SoundEffectType.WeaponEvolve));
            CameraFollowView.Instance?.TriggerShake("meteor_strike", 0.6f, 0.35f);
        }

        private void UpdateEnteringSequence(float dt)
        {
            _enterTimer -= dt;
            float progress = Mathf.Clamp01(1f - (_enterTimer / EnterDuration));

            if (_playerView != null)
            {
                // Consistent spiral suction: player cannot walk away even if holding keys
                Vector3 portalCenter = transform.position + Vector3.up * PortalCenterY;
                float t = Mathf.SmoothStep(0f, 1f, progress);
                Vector3 newPos = Vector3.Lerp(_enterStartPos, portalCenter, t);

                _playerView.transform.position = newPos;
                if (_playerView.Entity != null)
                {
                    _playerView.Entity.SetPosition(new Domain.Spatial.Vector2D(newPos.x, newPos.y));
                }

                float scale = Mathf.Lerp(1.0f, 0.05f, progress);
                _playerView.transform.localScale = Vector3.one * scale;
                _playerView.transform.Rotate(0f, 0f, dt * 720f);
            }

            if (_enterTimer <= 0f)
            {
                _isEntering = false;
                if (_playerInputHandler != null)
                {
                    _playerInputHandler.IsInputLocked = false;
                }

                if (_playerView != null)
                {
                    _playerView.transform.localScale = Vector3.one * 0.9f;
                    _playerView.transform.rotation = Quaternion.identity;
                }

                _onEnteredCallback?.Invoke();
                Destroy(gameObject);
            }
        }

        private void OnDestroy()
        {
            // Safety unlock if portal is destroyed unexpectedly
            if (_playerInputHandler != null)
            {
                _playerInputHandler.IsInputLocked = false;
            }
        }

        public static Sprite GetPortalFrameSprite()
        {
            var custom = CustomResourceSpriteLoader.TryGetPortalFrameSprite();
            if (custom != null) return custom;
            return GetPortalSprite();
        }

        public static Sprite GetPortalCoreSprite()
        {
            var custom = CustomResourceSpriteLoader.TryGetPortalCoreSprite();
            if (custom != null) return custom;
            return GetPortalSprite();
        }

        public static Sprite GetPortalSprite()
        {
            var custom = CustomResourceSpriteLoader.TryGetPortalSprite();
            if (custom != null) return custom;
            return GetOrCreatePortalSprite();
        }

        public static Sprite GetOrCreatePortalSprite(int size = 64)
        {
            if (_portalSprite != null) return _portalSprite;

            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            var pixels = new Color[size * size];
            float center = size * 0.5f;
            float maxR = center - 1f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x - center;
                    float dy = y - center;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    if (dist > maxR)
                    {
                        pixels[y * size + x] = Color.clear;
                        continue;
                    }

                    float angle = Mathf.Atan2(dy, dx);
                    float normR = dist / maxR;
                    float spiral = Mathf.Sin(angle * 3f + (1f - normR) * 6.28f);

                    // Dual cosmic gradient: Deep violet core to vibrant cyan edge
                    Color c = Color.Lerp(
                        new Color(0.9f, 0.4f, 1.0f, 0.95f),
                        new Color(0.1f, 0.85f, 1.0f, 0.9f),
                        normR);

                    if (spiral > 0.1f) c = Color.Lerp(c, Color.white, 0.5f);
                    c.a *= Mathf.Clamp01((1f - normR) * 2.5f);
                    pixels[y * size + x] = c;
                }
            }

            tex.SetPixels(pixels);
            tex.Apply(false, true);
            _portalSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
            return _portalSprite;
        }

        public static Sprite GetOrCreatePortalGlowSprite(int size = 64)
        {
            if (_portalGlowSprite != null) return _portalGlowSprite;

            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
            var pixels = new Color[size * size];
            float center = size * 0.5f;
            float maxR = center - 1f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dist = Vector2.Distance(new Vector2(x, y), new Vector2(center, center));
                    float t = Mathf.Clamp01(dist / maxR);
                    float alpha = Mathf.Pow(1f - t, 2.2f);
                    pixels[y * size + x] = new Color(0.65f, 0.2f, 1.0f, alpha * 0.6f);
                }
            }

            tex.SetPixels(pixels);
            tex.Apply(false, true);
            _portalGlowSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
            return _portalGlowSprite;
        }
    }
}
