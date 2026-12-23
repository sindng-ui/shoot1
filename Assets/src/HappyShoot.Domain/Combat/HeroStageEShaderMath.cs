using System;

namespace HappyShoot.Domain.Combat
{
    /// <summary>
    /// Pure C# zero-GC math helpers for Phase 7 Stage E:
    /// - 2.5D jump-linked ground shadow scaling & softening
    /// - Clamped velocity directional shear for HeroChibiUnlit.shader
    /// - Battlefield ambient dust wind shockwave impulse
    /// - High-impact Critical / Poise-Break cut-line trigger predicate
    /// </summary>
    public static class HeroStageEShaderMath
    {
        public static void ComputeShadow25D(
            float totalJumpHeight,
            float charScale,
            float bodyAlpha,
            out float scaleX,
            out float scaleY,
            out float alpha,
            out float offsetY)
        {
            float safeScale = Math.Clamp(charScale, 0.4f, 3.0f);
            float safeHeight = Math.Max(0f, totalJumpHeight);
            float safeAlpha = Math.Clamp(bodyAlpha, 0f, 1f);

            float shrink = Math.Clamp(1.0f - (safeHeight * 0.48f), 0.42f, 1.0f);
            scaleX = 1.60f * safeScale * shrink;
            scaleY = 0.80f * safeScale * shrink;

            float heightFade = Math.Clamp(1.0f - (safeHeight * 0.55f), 0.30f, 1.0f);
            alpha = 0.46f * heightFade * safeAlpha;
            offsetY = -0.36f * safeScale;
        }

        public static void ComputeVelocityShear(
            float velocityX,
            float velocityY,
            float shearStrength,
            out float shearX,
            out float shearY)
        {
            if (shearStrength <= 0.0001f || !float.IsFinite(velocityX) || !float.IsFinite(velocityY))
            {
                shearX = 0f;
                shearY = 0f;
                return;
            }

            float clampedStrength = Math.Clamp(shearStrength, 0f, 2.0f);
            shearX = Math.Clamp(velocityX * 0.016f * clampedStrength, -0.15f, 0.15f);
            shearY = Math.Clamp(velocityY * 0.008f * clampedStrength, -0.08f, 0.08f);
        }

        public static bool ComputeDustWindDelta(
            float moteX,
            float moteY,
            float originX,
            float originY,
            float dirX,
            float dirY,
            float radius,
            float force,
            out float dvx,
            out float dvy)
        {
            dvx = 0f;
            dvy = 0f;
            if (radius <= 0.05f || force <= 0.001f) return false;

            float dx = moteX - originX;
            float dy = moteY - originY;
            float distSq = (dx * dx) + (dy * dy);
            float radSq = radius * radius;
            if (distSq >= radSq) return false;

            float dist = MathF.Sqrt(distSq);
            float falloff = 1.0f - (dist / radius);

            float radialX = dist > 0.001f ? (dx / dist) : 0f;
            float radialY = dist > 0.001f ? (dy / dist) : 1f;

            float dirLenSq = (dirX * dirX) + (dirY * dirY);
            float mixX;
            float mixY;
            if (dirLenSq > 0.0001f)
            {
                float invDir = 1.0f / MathF.Sqrt(dirLenSq);
                mixX = (radialX * 0.45f) + (dirX * invDir * 0.55f);
                mixY = (radialY * 0.45f) + (dirY * invDir * 0.55f);
            }
            else
            {
                mixX = radialX;
                mixY = radialY;
            }

            float clampedForce = Math.Clamp(force, 0f, 25f);
            dvx = Math.Clamp(mixX * clampedForce * falloff, -12f, 12f);
            dvy = Math.Clamp(mixY * clampedForce * falloff, -12f, 12f);
            return true;
        }

        public static bool ShouldTriggerCutLine(
            bool isCritical,
            bool isPoiseBreak,
            bool isKillingBlow,
            HitWeightTier weightTier)
        {
            if (isPoiseBreak) return true;
            if (isCritical && (weightTier >= HitWeightTier.Heavy || isKillingBlow)) return true;
            return false;
        }
    }
}
