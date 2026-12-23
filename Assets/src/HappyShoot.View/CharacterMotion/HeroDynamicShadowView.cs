using UnityEngine;
using HappyShoot.Domain.Combat;

namespace HappyShoot.View.CharacterMotion
{
    /// <summary>
    /// Phase 7 Stage E 2.5D dynamic ground shadow controller (0-GC, Zero-Blur).
    /// Links BlobShadow scale, alpha softness, and landing squash pulse directly to character jump height
    /// and blink alpha for crisp 2.5D altitude depth during Ground Stomp, Meteor levitation, Wind Roll & Tag-In drops.
    /// </summary>
    public sealed class HeroDynamicShadowView
    {
        private GameObject _shadowGo;
        private SpriteRenderer _shadowSr;
        private Vector3 _currentScale = new Vector3(1.6f, 0.8f, 1f);
        private float _currentAlpha = 0.46f;

        public Vector3 CurrentShadowScale => _currentScale;
        public float CurrentShadowAlpha => _currentAlpha;

        public void Initialize(GameObject shadowGo, SpriteRenderer shadowSr)
        {
            _shadowGo = shadowGo;
            _shadowSr = shadowSr;
            Reset(1.0f);
        }

        public void Reset(float charScale = 1.0f)
        {
            UpdateShadow(0f, charScale, 1.0f, landingSquashBoost: 0f);
        }

        public void UpdateShadow(float totalJumpHeight, float charScale, float bodyAlpha, float landingSquashBoost = 0f)
        {
            if (_shadowGo == null) return;

            if (!CharacterMotionRuntime.ActiveConfig.EnableDynamicShadow25D)
            {
                float heightShrink = Mathf.Clamp(1f - (totalJumpHeight * 0.65f), 0.48f, 1.05f);
                _currentScale = new Vector3(1.6f * charScale * heightShrink, 0.8f * charScale * heightShrink, 1f);
                _currentAlpha = 0.46f;
                _shadowGo.transform.localScale = _currentScale;
                if (_shadowSr != null)
                {
                    Color c = _shadowSr.color;
                    c.a = _currentAlpha;
                    _shadowSr.color = c;
                }
                return;
            }

            HeroStageEShaderMath.ComputeShadow25D(
                totalJumpHeight,
                charScale,
                bodyAlpha,
                out float sx,
                out float sy,
                out float alpha,
                out float offsetY);

            float squashMul = 1f + Mathf.Clamp(landingSquashBoost, 0f, 0.20f);
            _currentScale = new Vector3(sx * squashMul, sy * (1f + (squashMul - 1f) * 0.5f), 1f);
            _currentAlpha = alpha;

            _shadowGo.transform.localPosition = new Vector3(0f, offsetY, 0f);
            _shadowGo.transform.localScale = _currentScale;
            if (_shadowSr != null)
            {
                Color c = _shadowSr.color;
                c.a = _currentAlpha;
                _shadowSr.color = c;
            }
        }
    }
}
