using UnityEngine;
using HappyShoot.Domain.Combat;
using HappyShoot.Domain.Entities;

namespace HappyShoot.View.CharacterMotion
{
    /// <summary>
    /// Zero-GC secondary physics pose produced by 4-node Verlet cloth & headgear solvers.
    /// </summary>
    public struct SecondaryPhysicsPose
    {
        public bool IsActive;
        public float CapeAngleZ;
        public float CapeStretchY;
        public Vector2 CapeOffset;
        public float HeadTiltZ;
        public Vector2 HeadOffset;

        public static SecondaryPhysicsPose Identity => new SecondaryPhysicsPose
        {
            IsActive = false,
            CapeAngleZ = 0f,
            CapeStretchY = 1f,
            CapeOffset = Vector2.zero,
            HeadTiltZ = 0f,
            HeadOffset = Vector2.zero
        };
    }

    /// <summary>
    /// Phase 7 Stage C zero-GC secondary physics driver using two fixed 4-node Verlet chains:
    /// 1) Cape / robe sash chain: trails on sprint, surges forward on sudden stop, sweeps with attacks/dash.
    /// 2) Headgear accessory chain: cute Wizard hat-tip bob, Ranger hood feather bounce, Warrior plume sway.
    /// </summary>
    public sealed class HeroSecondaryPhysics
    {
        private const float ClothSegmentLength = 0.14f;
        private const float HeadSegmentLength = 0.09f;

        private readonly VerletChain4Solver _clothChain = new VerletChain4Solver(ClothSegmentLength);
        private readonly VerletChain4Solver _headChain = new VerletChain4Solver(HeadSegmentLength);

        private Vector3 _prevDeltaMove;
        private float _ambientTime;
        private float _lastCapeAngleZ;

        public float LastCapeAngleZ => _lastCapeAngleZ;

        public void Reset()
        {
            _clothChain.Reset(0f, 0f, ClothSegmentLength);
            _headChain.Reset(0f, 0f, HeadSegmentLength);
            _prevDeltaMove = Vector3.zero;
            _ambientTime = 0f;
            _lastCapeAngleZ = 0f;
        }

        public SecondaryPhysicsPose Update(
            float dt,
            CharacterClassType classType,
            Vector3 deltaMove,
            bool facingLeft,
            in HeroBodyPoseOffset combatPose,
            bool isDashing,
            Vector2 dashDir,
            bool isAttacking)
        {
            var cfg = CharacterMotionRuntime.ActiveConfig;
            if (!cfg.EnableSecondaryPhysics || dt <= 0f)
            {
                _prevDeltaMove = deltaMove;
                return SecondaryPhysicsPose.Identity;
            }

            float safeDt = Mathf.Clamp(dt, 0.001f, 0.05f);
            _ambientTime += safeDt;

            float stiffness = cfg.GetClampedClothStiffness();
            float damping = cfg.GetClampedClothDamping();
            float facingSign = facingLeft ? -1f : 1f;

            // Compute velocity & deceleration impulse (sudden stop surges cape forward!)
            Vector2 vel = new Vector2(deltaMove.x / safeDt, deltaMove.y / safeDt);
            Vector2 prevVel = new Vector2(_prevDeltaMove.x / safeDt, _prevDeltaMove.y / safeDt);
            Vector2 decel = prevVel - vel;
            _prevDeltaMove = deltaMove;

            // Class-tuned aerodynamic flutter (Warrior heavier cape, Wizard airy robe, Ranger nimble cloak)
            float windFactor = classType switch
            {
                CharacterClassType.Wizard => 1.25f,
                CharacterClassType.Ranger => 1.15f,
                _ => 1.0f
            };

            float ambientBreeze = Mathf.Sin(_ambientTime * 3.4f) * 1.4f + Mathf.Cos(_ambientTime * 6.1f) * 0.55f;
            float forceX = (-vel.x * 3.8f * windFactor) + (decel.x * 0.55f) - (combatPose.TiltZ * 0.95f) + ambientBreeze;
            float forceY = (-vel.y * 1.4f) + (combatPose.JumpHeight * 14.0f);

            if (isDashing)
            {
                forceX += -dashDir.x * 34.0f;
                forceY += -dashDir.y * 12.0f + 4.5f;
            }
            else if (isAttacking)
            {
                forceX += -facingSign * (classType == CharacterClassType.Warrior ? 22.0f : 11.0f);
                forceY += 3.5f;
            }

            _clothChain.Step(
                safeDt,
                0f,
                0f,
                forceX,
                forceY,
                stiffness,
                damping,
                ClothSegmentLength,
                maxDeviation: 0.48f);

            float headForceX = (-vel.x * 2.1f) + (decel.x * 0.30f) - (combatPose.TiltZ * 0.55f) + (ambientBreeze * 0.45f);
            float headForceY = (-vel.y * 1.1f) - (combatPose.JumpHeight * 12.0f);
            if (classType == CharacterClassType.Wizard)
            {
                // Wizard curled hat tip has extra cute springy bob
                headForceX *= 1.30f;
                headForceY += Mathf.Sin(_ambientTime * 4.8f) * 1.8f;
            }
            else if (classType == CharacterClassType.Ranger)
            {
                // Ranger hood feather bounces briskly with stride
                headForceX *= 1.18f;
                headForceY += Mathf.Sin(_ambientTime * 6.4f) * 1.5f;
            }

            _headChain.Step(
                safeDt,
                0f,
                0f,
                headForceX,
                headForceY,
                stiffness * 1.25f,
                Mathf.Min(0.92f, damping),
                HeadSegmentLength,
                maxDeviation: 0.24f);

            float capeAngle = _clothChain.ComputeTailAngleDeg();
            _lastCapeAngleZ = capeAngle;
            _clothChain.ComputeTipDeltaFromRest(ClothSegmentLength, out float clothDx, out float clothDy);
            _headChain.ComputeTipDeltaFromRest(HeadSegmentLength, out float headDx, out float headDy);

            float speedMag = vel.magnitude;
            float stretchY = Mathf.Clamp(1.0f + (speedMag * 0.018f) + (isDashing ? 0.14f : 0f) + (Mathf.Abs(capeAngle) * 0.002f), 0.94f, 1.18f);
            float headTilt = Mathf.Clamp(_headChain.ComputeTailAngleDeg() * 0.22f, -10.5f, 10.5f);

            return new SecondaryPhysicsPose
            {
                IsActive = true,
                CapeAngleZ = capeAngle,
                CapeStretchY = stretchY,
                CapeOffset = new Vector2(Mathf.Clamp(clothDx * 0.18f, -0.08f, 0.08f), Mathf.Clamp(clothDy * 0.10f, -0.04f, 0.05f)),
                HeadTiltZ = headTilt,
                HeadOffset = new Vector2(Mathf.Clamp(headDx * 0.08f, -0.025f, 0.025f), Mathf.Clamp(headDy * 0.10f, -0.03f, 0.035f))
            };
        }
    }
}
