using UnityEngine;
using HappyShoot.Domain.Combat;
using HappyShoot.Domain.Entities;

namespace HappyShoot.View.CharacterMotion
{
    /// <summary>
    /// Cute chibi locomotion, class-distinct bounce/hovering, stop-landing squash,
    /// and Cult-of-the-Lamb-style 2.5D paper-flip turnaround (0-GC).
    /// </summary>
    public sealed class HeroLocomotionAndFlipAnimator
    {
        private const float StopSquashDuration = 0.095f;

        private float _walkTimer;
        private float _idleTimer;
        private bool _wasMoving;
        private float _stopSquashTimer;
        private float _smoothedTiltZ;

        private bool _desiredFacingLeft;
        private bool _visualFacingLeft;
        private float _flipTimer;
        private float _flipDuration = 0.065f;
        private bool _flipMidSwapped;

        public bool VisualFacingLeft => _visualFacingLeft;
        public float CurrentHop { get; private set; }
        public float CurrentSquashX { get; private set; } = 1f;
        public float CurrentSquashY { get; private set; } = 1f;
        public float CurrentTiltZ => _smoothedTiltZ;
        public float PaperFlipScaleX { get; private set; } = 1f;

        public void Reset(bool initialFacingLeft = false)
        {
            _walkTimer = 0f;
            _idleTimer = 0f;
            _wasMoving = false;
            _stopSquashTimer = 0f;
            _smoothedTiltZ = 0f;
            _desiredFacingLeft = initialFacingLeft;
            _visualFacingLeft = initialFacingLeft;
            _flipTimer = 0f;
            _flipMidSwapped = false;
            CurrentHop = 0f;
            CurrentSquashX = 1f;
            CurrentSquashY = 1f;
            PaperFlipScaleX = 1f;
        }

        public float AdvanceSideScrollBob(bool isWalking, float dt)
        {
            if (!isWalking) return 0f;
            _walkTimer += dt * 15f;
            float bounce = CharacterMotionRuntime.ActiveConfig.GetClampedCuteBounceScale();
            return Mathf.Abs(Mathf.Sin(_walkTimer)) * 0.12f * bounce;
        }

        public void UpdateLocomotion(
            float dt,
            CharacterClassType classType,
            Vector3 deltaMove,
            bool targetFacingLeft,
            bool instantSnapFlip)
        {
            var cfg = CharacterMotionRuntime.ActiveConfig;
            float bounce = cfg.GetClampedCuteBounceScale();
            bool isMoving = deltaMove.sqrMagnitude > 0.00008f;

            if (_wasMoving && !isMoving)
            {
                _stopSquashTimer = StopSquashDuration;
            }
            _wasMoving = isMoving;

            float targetTilt = 0f;
            float hop = 0f;
            float sqX = 1f;
            float sqY = 1f;

            if (isMoving)
            {
                if (classType == CharacterClassType.Wizard)
                {
                    // Cute floating mage hover glide
                    _walkTimer += dt * 11.5f;
                    hop = (0.065f + Mathf.Sin(_walkTimer) * 0.045f) * bounce;
                    float stretch = Mathf.Sin(_walkTimer) * 0.055f * bounce;
                    sqX = 1f - stretch * 0.45f;
                    sqY = 1f + stretch;
                    targetTilt = Mathf.Clamp(-deltaMove.x * 26f, -6.5f, 6.5f);
                }
                else if (classType == CharacterClassType.Ranger)
                {
                    // Nimble fast hunter stride
                    _walkTimer += dt * 18.0f;
                    hop = Mathf.Abs(Mathf.Sin(_walkTimer)) * 0.105f * bounce;
                    float stretch = Mathf.Sin(_walkTimer * 2f) * 0.075f * bounce;
                    sqX = 1f - stretch * 0.5f;
                    sqY = 1f + stretch;
                    targetTilt = Mathf.Clamp(-deltaMove.x * 34f, -9.0f, 9.0f);
                }
                else
                {
                    // Hearty bouncy chibi knight step
                    _walkTimer += dt * 15.5f;
                    hop = Mathf.Abs(Mathf.Sin(_walkTimer)) * 0.125f * bounce;
                    float stretch = Mathf.Sin(_walkTimer * 2f) * 0.09f * bounce;
                    sqX = 1f - stretch * 0.5f;
                    sqY = 1f + stretch;
                    targetTilt = Mathf.Clamp(-deltaMove.x * 30f, -7.5f, 7.5f);
                }
            }
            else
            {
                _idleTimer += dt * 3.8f;
                float breathe = Mathf.Sin(_idleTimer) * 0.032f * bounce;
                hop = classType == CharacterClassType.Wizard
                    ? (0.04f + Mathf.Sin(_idleTimer * 0.9f) * 0.025f) * bounce
                    : 0f;
                sqX = 1f - breathe * 0.5f;
                sqY = 1f + breathe;
            }

            // Cute soft landing squash when coming to a halt
            if (_stopSquashTimer > 0f)
            {
                _stopSquashTimer = Mathf.Max(0f, _stopSquashTimer - dt);
                float p = 1f - (_stopSquashTimer / StopSquashDuration);
                float s = Mathf.Sin(p * Mathf.PI) * bounce;
                sqX *= 1f + (0.10f * s);
                sqY *= 1f - (0.09f * s);
            }

            _smoothedTiltZ = Mathf.Lerp(_smoothedTiltZ, targetTilt, Mathf.Clamp01(dt * 18f));
            CurrentHop = hop;
            CurrentSquashX = sqX;
            CurrentSquashY = sqY;

            UpdatePaperFlip(dt, targetFacingLeft, instantSnapFlip, cfg.EnablePaperFlipTurn, cfg.GetClampedPaperFlipDuration());
        }

        private void UpdatePaperFlip(
            float dt,
            bool targetFacingLeft,
            bool instantSnap,
            bool enablePaperFlip,
            float flipDuration)
        {
            if (instantSnap || !enablePaperFlip)
            {
                _desiredFacingLeft = targetFacingLeft;
                _visualFacingLeft = targetFacingLeft;
                _flipTimer = 0f;
                PaperFlipScaleX = 1f;
                return;
            }

            if (targetFacingLeft != _desiredFacingLeft)
            {
                _desiredFacingLeft = targetFacingLeft;
                _flipDuration = flipDuration;
                _flipTimer = _flipDuration;
                _flipMidSwapped = false;
            }

            if (_flipTimer > 0f)
            {
                _flipTimer = Mathf.Max(0f, _flipTimer - dt);
                float progress = 1f - (_flipTimer / Mathf.Max(0.01f, _flipDuration));
                if (!_flipMidSwapped && progress >= 0.5f)
                {
                    _flipMidSwapped = true;
                    _visualFacingLeft = _desiredFacingLeft;
                }

                // 1.0 -> 0.16 at midpoint -> 1.0 cute paper turnaround
                float halfDist = Mathf.Abs(progress - 0.5f) * 2f;
                PaperFlipScaleX = Mathf.Lerp(0.16f, 1.0f, halfDist * halfDist * (3f - 2f * halfDist));

                if (_flipTimer <= 0f)
                {
                    _visualFacingLeft = _desiredFacingLeft;
                    PaperFlipScaleX = 1f;
                }
            }
            else
            {
                PaperFlipScaleX = 1f;
            }
        }
    }
}
