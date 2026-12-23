using UnityEngine;
using HappyShoot.Domain.Combat;
using HappyShoot.Domain.Entities;

namespace HappyShoot.View.CharacterMotion
{
    /// <summary>
    /// Zero-GC additive output for class-specific cute idle charm easter eggs.
    /// </summary>
    public struct IdleCharmOutput
    {
        public bool IsCharming;
        public HeroBodyPoseOffset BodyPose;
        public Vector2 WeaponPosOffset;
        public float WeaponAngleDelta;
        public float StaffOrbBounceY;
        public bool RequestHappySparkle;

        public static IdleCharmOutput None => new IdleCharmOutput
        {
            IsCharming = false,
            BodyPose = HeroBodyPoseOffset.Identity,
            WeaponPosOffset = Vector2.zero,
            WeaponAngleDelta = 0f,
            StaffOrbBounceY = 0f,
            RequestHappySparkle = false
        };
    }

    /// <summary>
    /// Phase 7 Stage C idle charm easter egg controller (0-GC).
    /// After 4.0s of idle, plays periodic cute class personality animations:
    /// - Warrior: rests greatsword proudly over shoulder with chest-puff bounce
    /// - Wizard: playfully tosses and juggles the glowing staff crystal orb
    /// - Ranger: performs a crisp playful bow/arrow flourish with a nimble double-hop
    /// </summary>
    public sealed class HeroIdleCharmController
    {
        private const float CharmActiveDuration = 1.85f;
        private const float CharmRestInterval = 2.20f;
        private const float CharmCycleTotal = CharmActiveDuration + CharmRestInterval;

        private float _idleSeconds;
        private bool _isCharming;

        public float IdleSeconds => _idleSeconds;
        public bool IsCharming => _isCharming;

        public void Reset()
        {
            _idleSeconds = 0f;
            _isCharming = false;
        }

        public IdleCharmOutput Update(
            float dt,
            CharacterClassType classType,
            bool isMoving,
            bool isAttacking,
            bool isDashing,
            bool isHurt,
            bool facingLeft)
        {
            var cfg = CharacterMotionRuntime.ActiveConfig;
            if (!cfg.EnableIdleCharm || isMoving || isAttacking || isDashing || isHurt)
            {
                _idleSeconds = 0f;
                _isCharming = false;
                return IdleCharmOutput.None;
            }

            _idleSeconds += dt;
            float delay = cfg.GetClampedIdleCharmDelay();
            if (_idleSeconds < delay)
            {
                _isCharming = false;
                return IdleCharmOutput.None;
            }

            float cycleTime = (_idleSeconds - delay) % CharmCycleTotal;
            if (cycleTime >= CharmActiveDuration)
            {
                _isCharming = false;
                return IdleCharmOutput.None;
            }

            _isCharming = true;
            float u = cycleTime / CharmActiveDuration;
            float facingSign = facingLeft ? -1f : 1f;
            var output = IdleCharmOutput.None;
            output.IsCharming = true;

            if (classType == CharacterClassType.Warrior)
            {
                // Proud greatsword shoulder rest & chest puff
                float liftEnv = Mathf.Sin(u * Mathf.PI);
                float settle = Mathf.Sin(u * Mathf.PI * 2f);
                output.WeaponAngleDelta = facingSign * 42f * liftEnv;
                output.WeaponPosOffset = new Vector2(-facingSign * 0.08f * liftEnv, 0.14f * liftEnv);
                output.BodyPose.ScaleMulX = 1f - (0.04f * liftEnv);
                output.BodyPose.ScaleMulY = 1f + (0.07f * liftEnv);
                output.BodyPose.TiltZ = -facingSign * 5.5f * liftEnv;
                output.BodyPose.JumpHeight = Mathf.Max(0f, settle) * 0.035f;
                output.RequestHappySparkle = u > 0.30f && u < 0.72f;
            }
            else if (classType == CharacterClassType.Wizard)
            {
                // Playful glowing staff orb double-juggle
                float doubleBounce = Mathf.Abs(Mathf.Sin(u * Mathf.PI * 2f));
                float tossCurve = Mathf.Sin(u * Mathf.PI);
                output.StaffOrbBounceY = doubleBounce * 0.34f;
                output.WeaponPosOffset = new Vector2(0f, 0.05f * tossCurve);
                output.WeaponAngleDelta = Mathf.Sin(u * Mathf.PI * 4f) * 8.0f;
                output.BodyPose.JumpHeight = 0.04f * doubleBounce;
                output.BodyPose.ScaleMulX = 1f - (0.035f * doubleBounce);
                output.BodyPose.ScaleMulY = 1f + (0.055f * doubleBounce);
                output.BodyPose.TiltZ = Mathf.Sin(u * Mathf.PI * 2f) * 6.0f;
                output.RequestHappySparkle = true;
            }
            else
            {
                // Ranger playful 360 flourish + cute double-hop
                float hop = Mathf.Abs(Mathf.Sin(u * Mathf.PI * 2f));
                float spinProgress = Mathf.Clamp01((u - 0.15f) / 0.65f);
                float smoothSpin = spinProgress * spinProgress * (3f - 2f * spinProgress);
                output.WeaponAngleDelta = facingSign * smoothSpin * 360f;
                output.WeaponPosOffset = new Vector2(facingSign * 0.05f * hop, 0.09f * hop);
                output.BodyPose.JumpHeight = 0.085f * hop;
                output.BodyPose.ScaleMulX = 1f - (0.05f * hop);
                output.BodyPose.ScaleMulY = 1f + (0.06f * hop);
                output.BodyPose.TiltZ = -facingSign * Mathf.Sin(u * Mathf.PI * 2f) * 7.5f;
                output.RequestHappySparkle = u > 0.25f && u < 0.80f;
            }

            return output;
        }
    }
}
