using UnityEngine;
using HappyShoot.Domain.Entities;
using HappyShoot.View.Utils;

namespace HappyShoot.View.Companion
{
    /// <summary>
    /// Zero-GC locomotion, melee chase hysteresis, O(1) formation separation, and facing deadzone helper
    /// for AI companions. Eliminates boundary chattering, stacking overlaps, and vertical-walk flip jitter.
    /// </summary>
    public static class CompanionLocomotionHelper
    {
        public const float MeleeChaseStartDist = 1.65f;
        public const float MeleeChaseStopDist = 1.25f;
        public const float LeaderSeparationRadius = 0.85f;
        public const float CompanionSeparationRadius = 1.05f;
        public const float SeparationStrength = 2.6f;
        public const float MaxSeparationRatio = 0.65f;
        public const float AccelRate = 22.0f;
        public const float DecelRate = 26.0f;
        public const float ArrivalSlowRadius = 0.25f;
        public const float FacingDeadzoneX = 0.02f;

        /// <summary>
        /// Evaluates Warrior melee chase state with a 0.40m hysteresis band to prevent 30-60Hz stop/start chattering.
        /// </summary>
        public static bool EvaluateMeleeChase(bool wasChasing, float distToTarget)
        {
            return wasChasing ? distToTarget > MeleeChaseStopDist : distToTarget > MeleeChaseStartDist;
        }

        /// <summary>
        /// Computes O(1) zero-allocation separation steering away from the party leader and up to 2 sibling companions.
        /// </summary>
        public static Vector2 ComputeSeparationVelocity(
            Vector3 selfPos,
            Vector3 leaderPos,
            CompanionView selfView,
            CompanionManagerView manager,
            float maxSpeed)
        {
            float maxSepSpeed = Mathf.Max(0f, maxSpeed) * MaxSeparationRatio;
            if (maxSepSpeed <= 0.0001f) return Vector2.zero;

            Vector2 fallbackDir = ResolveDeterministicFallbackDir(selfView != null && selfView.Entity != null ? selfView.Entity.Type : CompanionType.Warrior);
            Vector2 totalPush = Vector2.zero;

            AccumulateRepulsion(ref totalPush, selfPos, leaderPos, LeaderSeparationRadius, fallbackDir);

            if (manager != null)
            {
                AccumulateSiblingRepulsion(ref totalPush, selfPos, selfView, manager.WarriorView, fallbackDir);
                AccumulateSiblingRepulsion(ref totalPush, selfPos, selfView, manager.RangerView, fallbackDir);
                AccumulateSiblingRepulsion(ref totalPush, selfPos, selfView, manager.WizardView, fallbackDir);
            }

            float magSq = totalPush.sqrMagnitude;
            if (magSq > maxSepSpeed * maxSepSpeed)
            {
                totalPush *= maxSepSpeed / Mathf.Sqrt(magSq);
            }

            return totalPush;
        }

        /// <summary>
        /// Advances companion position using smooth velocity ramping, proportional arrival slowdown,
        /// and non-overshoot clamping.
        /// </summary>
        public static Vector3 StepSmoothedPosition(
            Vector3 currentPos,
            Vector3 targetPos,
            bool shouldMoveToTarget,
            float moveSpeed,
            float dt,
            Vector2 separationVel,
            ref Vector2 currentVelocity)
        {
            if (dt <= 0f) return currentPos;

            float safeSpeed = Mathf.Max(0f, moveSpeed);
            Vector2 toTarget = new Vector2(targetPos.x - currentPos.x, targetPos.y - currentPos.y);
            float distToTarget = toTarget.magnitude;
            Vector2 desiredVel = Vector2.zero;

            if (shouldMoveToTarget && distToTarget > 0.001f)
            {
                float speedScale = distToTarget < ArrivalSlowRadius ? (distToTarget / ArrivalSlowRadius) : 1f;
                desiredVel = (toTarget / distToTarget) * (safeSpeed * speedScale);
            }

            desiredVel += separationVel;
            float maxCombinedSpeed = safeSpeed * 1.15f;
            float desiredSq = desiredVel.sqrMagnitude;
            if (maxCombinedSpeed > 0f && desiredSq > maxCombinedSpeed * maxCombinedSpeed)
            {
                desiredVel *= maxCombinedSpeed / Mathf.Sqrt(desiredSq);
            }

            bool hasDesired = desiredVel.sqrMagnitude > 0.0001f;
            float rate = hasDesired ? AccelRate : DecelRate;
            currentVelocity = Vector2.MoveTowards(currentVelocity, desiredVel, rate * dt);

            if (!hasDesired && currentVelocity.sqrMagnitude < 0.0009f)
            {
                currentVelocity = Vector2.zero;
            }

            Vector2 step = currentVelocity * dt;
            if (shouldMoveToTarget && separationVel.sqrMagnitude < 0.0001f)
            {
                float stepSq = step.sqrMagnitude;
                if (stepSq > distToTarget * distToTarget && stepSq > 1e-8f)
                {
                    step *= distToTarget / Mathf.Sqrt(stepSq);
                }
            }

            return new Vector3(currentPos.x + step.x, currentPos.y + step.y, currentPos.z);
        }

        /// <summary>
        /// Resolves 5-direction view orientation and left/right flip using an X-axis deadzone
        /// so straight vertical movement never causes left/right flip chattering.
        /// </summary>
        public static void ResolveFacing(
            Vector3 deltaMove,
            Vector3 selfPos,
            MonsterEntity currentTarget,
            bool currentFacingLeft,
            out HeroSpriteHelper.ViewDirection viewDir,
            out bool faceLeft)
        {
            Vector2 dir;
            if (deltaMove.sqrMagnitude > 0.0001f)
            {
                dir = new Vector2(deltaMove.x, deltaMove.y);
                faceLeft = Mathf.Abs(deltaMove.x) > FacingDeadzoneX ? (deltaMove.x < 0f) : currentFacingLeft;
            }
            else if (currentTarget != null && !currentTarget.IsDead)
            {
                float dx = currentTarget.Position.X - selfPos.x;
                float dy = currentTarget.Position.Y - selfPos.y;
                dir = new Vector2(dx, dy);
                faceLeft = Mathf.Abs(dx) > FacingDeadzoneX ? (dx < 0f) : currentFacingLeft;
            }
            else
            {
                dir = Vector2.down;
                faceLeft = currentFacingLeft;
            }

            float angleDeg = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
            if (angleDeg >= -112.5f && angleDeg <= -67.5f) viewDir = HeroSpriteHelper.ViewDirection.Front;
            else if ((angleDeg > -157.5f && angleDeg < -112.5f) || (angleDeg > -67.5f && angleDeg < -22.5f)) viewDir = HeroSpriteHelper.ViewDirection.FrontDiagonal;
            else if (angleDeg >= 67.5f && angleDeg <= 112.5f) viewDir = HeroSpriteHelper.ViewDirection.Back;
            else if ((angleDeg > 22.5f && angleDeg < 67.5f) || (angleDeg > 112.5f && angleDeg < 157.5f)) viewDir = HeroSpriteHelper.ViewDirection.BackDiagonal;
            else viewDir = HeroSpriteHelper.ViewDirection.Side;
        }

        private static void AccumulateSiblingRepulsion(
            ref Vector2 totalPush,
            Vector3 selfPos,
            CompanionView selfView,
            CompanionView other,
            Vector2 fallbackDir)
        {
            if (other == null || ReferenceEquals(other, selfView)) return;
            if (!other.gameObject.activeSelf || other.IsMountedOnCarriage || other.IsSideScrollMode) return;

            AccumulateRepulsion(ref totalPush, selfPos, other.transform.position, CompanionSeparationRadius, fallbackDir);
        }

        private static void AccumulateRepulsion(
            ref Vector2 totalPush,
            Vector3 selfPos,
            Vector3 otherPos,
            float radius,
            Vector2 fallbackDir)
        {
            float dx = selfPos.x - otherPos.x;
            float dy = selfPos.y - otherPos.y;
            float distSq = (dx * dx) + (dy * dy);
            float radSq = radius * radius;
            if (distSq >= radSq) return;

            if (distSq < 1e-6f)
            {
                totalPush += fallbackDir * SeparationStrength;
                return;
            }

            float dist = Mathf.Sqrt(distSq);
            float weight = (1f - (dist / radius)) * SeparationStrength;
            totalPush.x += (dx / dist) * weight;
            totalPush.y += (dy / dist) * weight;
        }

        private static Vector2 ResolveDeterministicFallbackDir(CompanionType type) => type switch
        {
            CompanionType.Warrior => new Vector2(-0.8944272f, 0.4472136f),
            CompanionType.Ranger => new Vector2(0.8944272f, -0.4472136f),
            _ => new Vector2(0f, -1f)
        };
    }
}
