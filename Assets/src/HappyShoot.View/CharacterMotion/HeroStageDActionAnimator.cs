using UnityEngine;
using HappyShoot.Domain.Combat;
using HappyShoot.Domain.Entities;

namespace HappyShoot.View.CharacterMotion
{
    /// <summary>
    /// Phase 7 Stage D per-rig additive action animator (0-GC).
    /// Drives signature Tag-In drop-in entrances, Tag-Out backstep slides,
    /// [T] Tactics stance pumps (Assault / DefendCore), and 3-Hero Cute Victory Ceremonies.
    /// </summary>
    public sealed class HeroStageDActionAnimator
    {
        private HeroCeremonyPoseType _poseType = HeroCeremonyPoseType.None;
        private float _timer;
        private float _duration;

        public bool IsActive => _poseType != HeroCeremonyPoseType.None && _timer > 0f;
        public HeroCeremonyPoseType ActivePose => IsActive ? _poseType : HeroCeremonyPoseType.None;

        public void Reset()
        {
            _poseType = HeroCeremonyPoseType.None;
            _timer = 0f;
            _duration = 0f;
        }

        public void TriggerPose(HeroCeremonyPoseType poseType, float durationOverride = -1f)
        {
            if (poseType == HeroCeremonyPoseType.None)
            {
                Reset();
                return;
            }

            _poseType = poseType;
            _duration = durationOverride > 0f ? durationOverride : GetDefaultDuration(poseType);
            _timer = _duration;
        }

        public void Evaluate(
            float dt,
            CharacterClassType classType,
            bool facingLeft,
            out HeroBodyPoseOffset bodyPose,
            out Vector2 weaponPosOffset,
            out float weaponAngleDelta,
            out bool requestHappyEyes,
            out bool requestFocusEyes)
        {
            bodyPose = HeroBodyPoseOffset.Identity;
            weaponPosOffset = Vector2.zero;
            weaponAngleDelta = 0f;
            requestHappyEyes = false;
            requestFocusEyes = false;

            if (!IsActive) return;

            _timer = Mathf.Max(0f, _timer - dt);
            float elapsed = _duration - _timer;
            float u = _duration > 0.0001f ? Mathf.Clamp01(elapsed / _duration) : 1f;
            float facingSign = facingLeft ? -1f : 1f;

            switch (_poseType)
            {
                case HeroCeremonyPoseType.TagInWarriorMeteor:
                    EvaluateWarriorMeteor(u, facingSign, ref bodyPose, out weaponPosOffset, out weaponAngleDelta);
                    requestFocusEyes = true;
                    break;

                case HeroCeremonyPoseType.TagInWizardPortal:
                    EvaluateWizardPortal(u, ref bodyPose, out weaponPosOffset, out weaponAngleDelta);
                    requestFocusEyes = true;
                    break;

                case HeroCeremonyPoseType.TagInRangerVolley:
                    EvaluateRangerVolley(u, facingSign, ref bodyPose, out weaponPosOffset, out weaponAngleDelta);
                    requestFocusEyes = true;
                    break;

                case HeroCeremonyPoseType.TagOutBackstep:
                    float hop = Mathf.Sin(u * Mathf.PI);
                    bodyPose.Offset = new Vector2(-facingSign * 0.28f * hop, 0f);
                    bodyPose.JumpHeight = 0.22f * hop;
                    bodyPose.TiltZ = facingSign * 11f * hop;
                    bodyPose.ScaleMulX = 1f - 0.06f * hop;
                    bodyPose.ScaleMulY = 1f + 0.08f * hop;
                    break;

                case HeroCeremonyPoseType.TacticsAssault:
                    float pump = Mathf.Sin(u * Mathf.PI);
                    bodyPose.JumpHeight = 0.16f * pump;
                    bodyPose.ScaleMulX = 1f - 0.06f * pump;
                    bodyPose.ScaleMulY = 1f + 0.09f * pump;
                    bodyPose.TiltZ = -facingSign * 8f * pump;
                    weaponPosOffset = new Vector2(facingSign * 0.06f * pump, 0.20f * pump);
                    weaponAngleDelta = facingSign * 38f * pump;
                    requestFocusEyes = true;
                    break;

                case HeroCeremonyPoseType.TacticsDefend:
                    float brace = Mathf.Sin(u * Mathf.PI);
                    bodyPose.ScaleMulX = 1f + 0.13f * brace;
                    bodyPose.ScaleMulY = 1f - 0.11f * brace;
                    bodyPose.Offset = new Vector2(0f, -0.04f * brace);
                    weaponPosOffset = new Vector2(facingSign * 0.12f * brace, -0.02f * brace);
                    weaponAngleDelta = -facingSign * 28f * brace;
                    requestFocusEyes = true;
                    break;

                case HeroCeremonyPoseType.BossVictoryCeremony:
                    EvaluateVictoryCeremony(elapsed, classType, facingSign, ref bodyPose, out weaponPosOffset, out weaponAngleDelta);
                    requestHappyEyes = true;
                    break;
            }

            if (_timer <= 0f)
            {
                _poseType = HeroCeremonyPoseType.None;
            }
        }

        private static void EvaluateWarriorMeteor(
            float u, float facingSign, ref HeroBodyPoseOffset pose, out Vector2 wOffset, out float wAngle)
        {
            if (u < 0.55f)
            {
                float p = u / 0.55f;
                pose.JumpHeight = Mathf.Lerp(1.25f, 0f, p * p);
                pose.ScaleMulX = 0.88f;
                pose.ScaleMulY = 1.16f;
                wOffset = new Vector2(0f, 0.28f * (1f - p));
                wAngle = facingSign * Mathf.Lerp(105f, -30f, p);
            }
            else
            {
                float p = (u - 0.55f) / 0.45f;
                float impact = Mathf.Sin(p * Mathf.PI);
                pose.ScaleMulX = 1f + 0.24f * impact;
                pose.ScaleMulY = 1f - 0.20f * impact;
                pose.TiltZ = -facingSign * 10f * impact;
                wOffset = new Vector2(facingSign * 0.12f * impact, -0.10f * impact);
                wAngle = -facingSign * 35f * (1f - p);
            }
        }

        private static void EvaluateWizardPortal(
            float u, ref HeroBodyPoseOffset pose, out Vector2 wOffset, out float wAngle)
        {
            float emerge = 1f - ((1f - u) * (1f - u));
            float overshoot = Mathf.Sin(u * Mathf.PI) * 0.10f;
            pose.ScaleMulX = Mathf.Lerp(0.28f, 1.0f, emerge) + overshoot;
            pose.ScaleMulY = Mathf.Lerp(1.32f, 1.0f, emerge) - overshoot * 0.5f;
            pose.JumpHeight = Mathf.Lerp(0.36f, 0f, emerge);
            wOffset = new Vector2(0f, 0.18f * Mathf.Sin(u * Mathf.PI));
            wAngle = Mathf.Sin(u * Mathf.PI * 2f) * 16f;
        }

        private static void EvaluateRangerVolley(
            float u, float facingSign, ref HeroBodyPoseOffset pose, out Vector2 wOffset, out float wAngle)
        {
            float arc = Mathf.Sin(u * Mathf.PI);
            pose.JumpHeight = 0.52f * arc;
            pose.BodySpinAngleZ = -facingSign * u * 360f;
            pose.ScaleMulX = 1f + 0.08f * arc;
            pose.ScaleMulY = 1f - 0.10f * arc;
            wOffset = new Vector2(facingSign * 0.08f * arc, 0.08f * arc);
            wAngle = facingSign * 22f * arc;
        }

        private static void EvaluateVictoryCeremony(
            float elapsed, CharacterClassType classType, float facingSign,
            ref HeroBodyPoseOffset pose, out Vector2 wOffset, out float wAngle)
        {
            float beat = Mathf.Abs(Mathf.Sin(elapsed * 6.2f));
            float sway = Mathf.Sin(elapsed * 6.2f);

            if (classType == CharacterClassType.Warrior)
            {
                // Proud rhythmic leaps thrusting greatsword skyward!
                pose.JumpHeight = 0.24f * beat;
                pose.ScaleMulX = 1f - 0.06f * beat;
                pose.ScaleMulY = 1f + 0.09f * beat;
                pose.TiltZ = sway * 6.5f;
                wOffset = new Vector2(0f, 0.26f + 0.08f * beat);
                wAngle = facingSign * (78f + sway * 10f);
            }
            else if (classType == CharacterClassType.Wizard)
            {
                // Joyful floating hover + cute staff twirl!
                pose.JumpHeight = 0.14f + 0.10f * beat;
                pose.ScaleMulX = 1f - 0.04f * beat;
                pose.ScaleMulY = 1f + 0.07f * beat;
                pose.TiltZ = sway * 9.0f;
                wOffset = new Vector2(0f, 0.14f + 0.06f * beat);
                wAngle = sway * 26f;
            }
            else
            {
                // Cheerful nimble hops + crisp bow celebration flourish!
                pose.JumpHeight = 0.22f * beat;
                pose.ScaleMulX = 1f - 0.05f * beat;
                pose.ScaleMulY = 1f + 0.08f * beat;
                pose.TiltZ = -sway * 8.0f;
                wOffset = new Vector2(facingSign * 0.06f * beat, 0.14f * beat);
                wAngle = facingSign * ((elapsed * 320f) % 360f);
            }
        }

        private static float GetDefaultDuration(HeroCeremonyPoseType poseType) => poseType switch
        {
            HeroCeremonyPoseType.TagInWarriorMeteor => 0.38f,
            HeroCeremonyPoseType.TagInWizardPortal => 0.36f,
            HeroCeremonyPoseType.TagInRangerVolley => 0.38f,
            HeroCeremonyPoseType.TagOutBackstep => 0.26f,
            HeroCeremonyPoseType.TacticsAssault => 0.55f,
            HeroCeremonyPoseType.TacticsDefend => 0.55f,
            HeroCeremonyPoseType.BossVictoryCeremony => 2.40f,
            _ => 0.35f
        };
    }
}
