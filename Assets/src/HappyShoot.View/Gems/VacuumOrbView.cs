using UnityEngine;
using HappyShoot.Domain.Gems;
using HappyShoot.View.Utils;

namespace HappyShoot.View.Gems
{
    /// <summary>
    /// Visual MonoBehaviour for the dropped magnetic vacuum orb.
    /// Features:
    /// - Massive eye-catching scale (2.5x larger than exp gems)
    /// - Custom PNG texture support with gorgeous procedural crystal fallback
    /// - Multi-layered pulsating neon arcane aura
    /// - Dual counter-rotating tilted orbit rings
    /// - Twinkling cross star flare glints
    /// - Orbiting floating sparkle light motes
    /// - 2.5D ground magic glyph & depth shadow
    /// Strictly modular, zero-allocation pooling, and under 500 lines.
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public class VacuumOrbView : MonoBehaviour
    {
        private VacuumOrbEntity _entity;

        // Core Renderers
        private SpriteRenderer _coreSr;
        private SpriteRenderer _glowAuraSr;
        private SpriteRenderer _outerRingSr;
        private SpriteRenderer _innerRingSr;
        private SpriteRenderer _starFlareSr;
        private SpriteRenderer _groundGlyphSr;
        private SpriteRenderer _shadowSr;

        // Orbiting Sparkle Motes (3 sparkling firefly glints)
        private Transform[] _sparkleTransforms;
        private SpriteRenderer[] _sparkleSrs;

        private Transform _visualRoot;
        private Transform _shadowTransform;

        private float _animTimer;
        private float _ringAngle1;
        private float _ringAngle2;

        private void Awake()
        {
            // Root container for all floating/bobbing visuals
            var visRootGo = new GameObject("VisualRoot");
            visRootGo.transform.SetParent(transform, false);
            _visualRoot = visRootGo.transform;

            // 1. 2.5D Ground Shadow
            var shadowGo = new GameObject("Shadow");
            shadowGo.transform.SetParent(transform, false);
            shadowGo.transform.localPosition = new Vector3(0f, -0.45f, 0f);
            shadowGo.transform.localScale = new Vector3(1.8f, 0.75f, 1f);
            _shadowSr = shadowGo.AddComponent<SpriteRenderer>();
            _shadowSr.sprite = SpriteHelper.GetOrCreateBlobShadowSprite();
            SortingLayerHelper.ApplyLayer(_shadowSr, SortingLayerHelper.GroundDecalId, 2);
            _shadowSr.color = new Color(0.02f, 0.01f, 0.06f, 0.75f);
            _shadowTransform = shadowGo.transform;

            // 2. Ground Arcane Magic Glyph
            var glyphGo = new GameObject("GroundGlyph");
            glyphGo.transform.SetParent(transform, false);
            glyphGo.transform.localPosition = new Vector3(0f, -0.42f, 0f);
            glyphGo.transform.localScale = new Vector3(1.9f, 0.85f, 1f);
            _groundGlyphSr = glyphGo.AddComponent<SpriteRenderer>();
            _groundGlyphSr.sprite = VacuumOrbSpriteFactory.GetOrCreateGlyphSprite();
            SortingLayerHelper.ApplyLayer(_groundGlyphSr, SortingLayerHelper.GroundDecalId, 4);
            _groundGlyphSr.color = new Color(0.2f, 0.85f, 1.0f, 0.45f);

            // 3. Pulsing Neon Arcane Glow Aura
            var auraGo = new GameObject("GlowAura");
            auraGo.transform.SetParent(_visualRoot, false);
            auraGo.transform.localPosition = Vector3.zero;
            auraGo.transform.localScale = Vector3.one * 2.8f;
            _glowAuraSr = auraGo.AddComponent<SpriteRenderer>();
            _glowAuraSr.sprite = VacuumOrbSpriteFactory.GetOrCreateAuraSprite();
            SortingLayerHelper.ApplyLayer(_glowAuraSr, SortingLayerHelper.DropsId, 10);
            _glowAuraSr.color = new Color(0.15f, 0.85f, 1.0f, 0.65f);

            // 4. Dual Orbiting Arcane Rings (Cosmic Gyroscope Effect)
            var ring1Go = new GameObject("OrbitRingOuter");
            ring1Go.transform.SetParent(_visualRoot, false);
            ring1Go.transform.localScale = new Vector3(2.4f, 1.1f, 1f);
            ring1Go.transform.localRotation = Quaternion.Euler(0f, 0f, 25f);
            _outerRingSr = ring1Go.AddComponent<SpriteRenderer>();
            _outerRingSr.sprite = VacuumOrbSpriteFactory.GetOrCreateRingSprite();
            SortingLayerHelper.ApplyLayer(_outerRingSr, SortingLayerHelper.DropsId, 11);
            _outerRingSr.color = new Color(0.3f, 0.95f, 1.0f, 0.8f);

            var ring2Go = new GameObject("OrbitRingInner");
            ring2Go.transform.SetParent(_visualRoot, false);
            ring2Go.transform.localScale = new Vector3(2.1f, 0.95f, 1f);
            ring2Go.transform.localRotation = Quaternion.Euler(0f, 0f, -25f);
            _innerRingSr = ring2Go.AddComponent<SpriteRenderer>();
            _innerRingSr.sprite = VacuumOrbSpriteFactory.GetOrCreateRingSprite();
            SortingLayerHelper.ApplyLayer(_innerRingSr, SortingLayerHelper.DropsId, 12);
            _innerRingSr.color = new Color(0.85f, 0.35f, 1.0f, 0.75f);

            // 5. Brilliant Crystal Core (Large & Shiny inside VisualRoot)
            var coreGo = new GameObject("CoreVisual");
            coreGo.transform.SetParent(_visualRoot, false);
            coreGo.transform.localPosition = Vector3.zero;
            _coreSr = coreGo.AddComponent<SpriteRenderer>();
            _coreSr.sprite = VacuumOrbSpriteFactory.GetCoreSprite();
            SortingLayerHelper.ApplyLayer(_coreSr, SortingLayerHelper.DropsId, 14);

            // Disable root sprite renderer
            var rootSr = GetComponent<SpriteRenderer>();
            if (rootSr != null) rootSr.enabled = false;

            // 6. Twinkling Cross Star Flare
            var flareGo = new GameObject("StarFlare");
            flareGo.transform.SetParent(_visualRoot, false);
            flareGo.transform.localScale = Vector3.one * 1.8f;
            _starFlareSr = flareGo.AddComponent<SpriteRenderer>();
            _starFlareSr.sprite = VacuumOrbSpriteFactory.GetOrCreateStarFlareSprite();
            SortingLayerHelper.ApplyLayer(_starFlareSr, SortingLayerHelper.DropsId, 16);
            _starFlareSr.color = new Color(1f, 1f, 1f, 0.9f);

            // 7. Orbiting Sparkle Motes (3 sparkling firefly glints)
            _sparkleTransforms = new Transform[3];
            _sparkleSrs = new SpriteRenderer[3];
            var sparkleSprite = VacuumOrbSpriteFactory.GetOrCreateSparkleSprite();

            for (int i = 0; i < 3; i++)
            {
                var spGo = new GameObject($"Sparkle_{i}");
                spGo.transform.SetParent(_visualRoot, false);
                _sparkleTransforms[i] = spGo.transform;
                _sparkleSrs[i] = spGo.AddComponent<SpriteRenderer>();
                _sparkleSrs[i].sprite = sparkleSprite;
                SortingLayerHelper.ApplyLayer(_sparkleSrs[i], SortingLayerHelper.DropsId, 18);
                _sparkleSrs[i].color = new Color(1f, 0.95f, 0.4f, 0.9f);
            }
        }

        public void Bind(VacuumOrbEntity entity)
        {
            _entity = entity;
            transform.position = new Vector3(entity.Position.X, entity.Position.Y, 0f);
            _animTimer = (entity.Id % 13) * 0.7f;
            _ringAngle1 = 0f;
            _ringAngle2 = 0f;

            // Refresh core sprite in case custom PNG was recently added
            var customSprite = CustomResourceSpriteLoader.TryGetVacuumOrbSprite();
            if (customSprite != null)
            {
                _coreSr.sprite = customSprite;
            }

            gameObject.SetActive(true);
        }

        public void UpdateView(float deltaTime)
        {
            if (_entity == null || !_entity.IsActive)
            {
                gameObject.SetActive(false);
                return;
            }

            _animTimer += deltaTime * 3.5f;
            _ringAngle1 += deltaTime * 85f;
            _ringAngle2 -= deltaTime * 65f;

            // 1. Dynamic Bobbing Float (Airy bouncing oscillation)
            float bobY = Mathf.Sin(_animTimer) * 0.18f;
            _visualRoot.localPosition = new Vector3(0f, bobY + 0.25f, 0f);

            // 2. Slow Core Spin & Breath
            float corePulse = 1.0f + Mathf.Sin(_animTimer * 2f) * 0.08f;
            _coreSr.transform.localScale = Vector3.one * corePulse;

            // 3. Aura Breathing Glow (Cyan <-> Arcane Violet pulse)
            if (_glowAuraSr != null)
            {
                float auraPulse = 2.6f + Mathf.Sin(_animTimer * 2.5f) * 0.45f;
                _glowAuraSr.transform.localScale = new Vector3(auraPulse, auraPulse, 1f);

                float colorT = (Mathf.Sin(_animTimer * 1.8f) + 1f) * 0.5f;
                Color auraColor = Color.Lerp(
                    new Color(0.15f, 0.9f, 1.0f, 0.7f),
                    new Color(0.85f, 0.25f, 1.0f, 0.75f),
                    colorT
                );
                _glowAuraSr.color = auraColor;
            }

            // 4. Counter-Rotating Gyroscopic Arcane Rings
            if (_outerRingSr != null)
            {
                _outerRingSr.transform.localRotation = Quaternion.Euler(0f, 0f, 25f + _ringAngle1);
                float ringPulse1 = 2.4f + Mathf.Sin(_animTimer * 3f) * 0.15f;
                _outerRingSr.transform.localScale = new Vector3(ringPulse1, ringPulse1 * 0.46f, 1f);
            }

            if (_innerRingSr != null)
            {
                _innerRingSr.transform.localRotation = Quaternion.Euler(0f, 0f, -30f + _ringAngle2);
                float ringPulse2 = 2.1f + Mathf.Cos(_animTimer * 2.5f) * 0.15f;
                _innerRingSr.transform.localScale = new Vector3(ringPulse2, ringPulse2 * 0.48f, 1f);
            }

            // 5. Twinkling Star Flare (Periodic dazzling glint)
            if (_starFlareSr != null)
            {
                float flareGlint = Mathf.Pow((Mathf.Sin(_animTimer * 2.2f) + 1f) * 0.5f, 3f);
                float flareScale = 1.2f + flareGlint * 1.1f;
                _starFlareSr.transform.localScale = Vector3.one * flareScale;
                _starFlareSr.transform.localRotation = Quaternion.Euler(0f, 0f, _animTimer * 45f);
                _starFlareSr.color = new Color(1f, 1f, 1f, 0.45f + flareGlint * 0.55f);
            }

            // 6. Orbiting Sparkle Motes (3 firefly stars dancing around the orb)
            if (_sparkleTransforms != null)
            {
                for (int i = 0; i < _sparkleTransforms.Length; i++)
                {
                    float angle = _animTimer * 2.0f + (i * Mathf.PI * 2f / 3f);
                    float radX = 0.55f + Mathf.Sin(_animTimer * 1.5f + i) * 0.12f;
                    float radY = 0.35f + Mathf.Cos(_animTimer * 1.5f + i) * 0.08f;
                    float spX = Mathf.Cos(angle) * radX;
                    float spY = Mathf.Sin(angle) * radY + (Mathf.Sin(_animTimer * 4f + i) * 0.1f);

                    _sparkleTransforms[i].localPosition = new Vector3(spX, spY, 0f);
                    float spPulse = 0.8f + Mathf.Sin(_animTimer * 5f + i) * 0.35f;
                    _sparkleTransforms[i].localScale = Vector3.one * spPulse;

                    float spAlpha = 0.6f + Mathf.Sin(_animTimer * 4f + i) * 0.4f;
                    _sparkleSrs[i].color = (i == 0)
                        ? new Color(1f, 0.95f, 0.4f, spAlpha)
                        : (i == 1)
                            ? new Color(0.3f, 1f, 0.95f, spAlpha)
                            : new Color(1f, 0.4f, 0.95f, spAlpha);
                }
            }

            // 7. Ground Glyph Rotation & Shadow Depth
            if (_groundGlyphSr != null)
            {
                _groundGlyphSr.transform.localRotation = Quaternion.Euler(0f, 0f, _ringAngle1 * 0.4f);
                float glyphAlpha = 0.35f + Mathf.Sin(_animTimer * 2f) * 0.15f;
                _groundGlyphSr.color = new Color(0.2f, 0.85f, 1.0f, glyphAlpha);
            }

            if (_shadowTransform != null)
            {
                float shadowScaleFactor = 1f - (bobY * 0.7f);
                _shadowTransform.localScale = new Vector3(1.8f * shadowScaleFactor, 0.75f * shadowScaleFactor, 1f);
            }

            transform.position = new Vector3(_entity.Position.X, _entity.Position.Y, 0f);
        }
    }
}
