using UnityEngine;
using HappyShoot.Domain.Combat;
using HappyShoot.Domain.Entities;
using HappyShoot.View.Effects;

namespace HappyShoot.View.CharacterMotion
{
    /// <summary>
    /// Phase 7 Stage C 3-color class-specific dash choreography (0-GC, Zero-Blur):
    /// - Warrior: Steel Shoulder Charge (aggressive forward crouch lean + fiery crimson-gold sparks)
    /// - Wizard: Arcane Blink (violet rune departure/arrival rings + blink fade + 0.055s delayed hat drop-in!)
    /// - Ranger: 360-degree Acrobatic Wind Roll (tucked forward spin + emerald wind ring & puffs)
    /// </summary>
    public sealed class HeroClassDashChoreographer
    {
        private const float WizardHatDropDelay = 0.055f;
        private const float WizardHatDropDuration = 0.16f;

        private CharacterClassType _dashClass;
        private Vector2 _dashDir = Vector2.right;
        private float _dashTimer;
        private float _dashDuration;
        private float _sparkAccum;
        private bool _isDashing;
        private bool _arrivalFxEmitted;

        // Wizard post-blink delayed hat/head drop-in timer
        private float _wizardHatTimer = -1f;

        public bool IsActive => _isDashing;
        public Vector2 CurrentDashDir => _dashDir;
        public float CurrentHeadDropOffsetY { get; private set; }
        public float CurrentBodyAlpha { get; private set; } = 1f;

        public void Reset()
        {
            _isDashing = false;
            _dashTimer = 0f;
            _dashDuration = 0f;
            _sparkAccum = 0f;
            _arrivalFxEmitted = false;
            _wizardHatTimer = -1f;
            CurrentHeadDropOffsetY = 0f;
            CurrentBodyAlpha = 1f;
        }

        public void TriggerDash(CharacterClassType classType, Vector2 dashDir, float duration, Vector3 startWorldPos)
        {
            if (!CharacterMotionRuntime.ActiveConfig.EnableClassDashChoreography) return;

            _dashClass = classType;
            _dashDir = dashDir.sqrMagnitude > 0.001f ? dashDir.normalized : Vector2.right;
            _dashDuration = Mathf.Max(0.08f, duration);
            _dashTimer = 0f;
            _sparkAccum = 0f;
            _isDashing = true;
            _arrivalFxEmitted = false;
            _wizardHatTimer = -1f;
            CurrentHeadDropOffsetY = 0f;
            CurrentBodyAlpha = 1f;

            EmitDepartureFx(startWorldPos);
        }

        public HeroBodyPoseOffset Update(float dt, Vector3 currentWorldPos)
        {
            HeroBodyPoseOffset pose = HeroBodyPoseOffset.Identity;
            CurrentBodyAlpha = 1f;
            CurrentHeadDropOffsetY = 0f;

            // Evaluate Wizard's cute 0.055s delayed hat drop-in after blink arrival
            if (_wizardHatTimer >= 0f)
            {
                _wizardHatTimer += dt;
                if (_wizardHatTimer < WizardHatDropDelay)
                {
                    CurrentHeadDropOffsetY = 0.16f;
                }
                else
                {
                    float u = (_wizardHatTimer - WizardHatDropDelay) / WizardHatDropDuration;
                    if (u >= 1f)
                    {
                        _wizardHatTimer = -1f;
                        CurrentHeadDropOffsetY = 0f;
                    }
                    else
                    {
                        // Smooth ease-in drop with a tiny playful overshoot bounce at landing
                        float ease = 1f - ((1f - u) * (1f - u));
                        float bounce = u > 0.72f ? -Mathf.Sin(((u - 0.72f) / 0.28f) * Mathf.PI) * 0.025f : 0f;
                        CurrentHeadDropOffsetY = Mathf.Lerp(0.16f, 0f, ease) + bounce;
                    }
                }
            }

            if (!_isDashing) return pose;

            _dashTimer += dt;
            float uDash = Mathf.Clamp01(_dashTimer / _dashDuration);
            float dashSign = _dashDir.x < -0.05f ? -1f : 1f;

            if (_dashClass == CharacterClassType.Warrior)
            {
                // Steel Shoulder Charge: aggressive crouched lean + fiery sparks
                float envelope = Mathf.Sin(uDash * Mathf.PI);
                pose.TiltZ = -dashSign * 19.0f * envelope;
                pose.ScaleMulX = 1f + (0.20f * envelope);
                pose.ScaleMulY = 1f - (0.15f * envelope);
                pose.Offset = new Vector2(_dashDir.x * 0.10f * envelope, -0.04f * envelope);

                _sparkAccum += dt;
                if (_sparkAccum >= 0.045f)
                {
                    _sparkAccum = 0f;
                    FootstepDustPoolView.Instance?.SpawnBurstDust(
                        currentWorldPos,
                        -_dashDir,
                        new Color(1.0f, 0.56f, 0.20f, 0.92f),
                        count: 2,
                        speed: 2.3f,
                        scale: 0.95f,
                        useSpark: true);
                }
            }
            else if (_dashClass == CharacterClassType.Wizard)
            {
                // Arcane Blink: squeeze + brief translucent phase + delayed hat drop-in on arrival
                float phaseDip = Mathf.Sin(uDash * Mathf.PI);
                pose.ScaleMulX = Mathf.Lerp(1f, 0.34f, phaseDip);
                pose.ScaleMulY = Mathf.Lerp(1f, 1.24f, phaseDip);
                pose.JumpHeight = 0.08f * phaseDip;
                CurrentBodyAlpha = Mathf.Lerp(1f, 0.18f, phaseDip);
            }
            else
            {
                // Ranger 360-degree Acrobatic Wind Roll
                float tuck = Mathf.Sin(uDash * Mathf.PI);
                pose.ScaleMulX = 1f + (0.12f * tuck);
                pose.ScaleMulY = 1f - (0.16f * tuck);
                pose.JumpHeight = 0.13f * tuck;
                pose.BodySpinAngleZ = -dashSign * uDash * 360f;

                _sparkAccum += dt;
                if (_sparkAccum >= 0.055f)
                {
                    _sparkAccum = 0f;
                    FootstepDustPoolView.Instance?.SpawnBurstDust(
                        currentWorldPos,
                        -_dashDir,
                        new Color(0.36f, 0.96f, 0.62f, 0.85f),
                        count: 2,
                        speed: 1.7f,
                        scale: 0.95f,
                        useSpark: false);
                }
            }

            if (uDash >= 1f)
            {
                _isDashing = false;
                CurrentBodyAlpha = 1f;
                if (!_arrivalFxEmitted)
                {
                    _arrivalFxEmitted = true;
                    EmitArrivalFx(currentWorldPos);
                }
            }

            return pose;
        }

        private void EmitDepartureFx(Vector3 worldPos)
        {
            var pool = FootstepDustPoolView.Instance;
            if (pool == null) return;

            if (_dashClass == CharacterClassType.Warrior)
            {
                pool.SpawnBurstDust(worldPos, -_dashDir, new Color(1.0f, 0.72f, 0.25f, 0.95f), count: 4, speed: 2.5f, scale: 1.1f, useSpark: true);
            }
            else if (_dashClass == CharacterClassType.Wizard)
            {
                Color arcaneViolet = new Color(0.76f, 0.48f, 1.0f, 0.92f);
                pool.SpawnRingPulse(worldPos, arcaneViolet, 0.40f, 1.65f, 0.24f);
                pool.SpawnBurstDust(worldPos, Vector2.up, arcaneViolet, count: 4, speed: 1.8f, scale: 0.9f, useSpark: true);
            }
            else
            {
                Color emeraldWind = new Color(0.36f, 0.96f, 0.62f, 0.88f);
                pool.SpawnRingPulse(worldPos, emeraldWind, 0.45f, 1.35f, 0.20f);
                pool.SpawnBurstDust(worldPos, -_dashDir, emeraldWind, count: 3, speed: 1.9f, scale: 1.0f, useSpark: false);
            }
        }

        private void EmitArrivalFx(Vector3 worldPos)
        {
            var pool = FootstepDustPoolView.Instance;
            if (_dashClass == CharacterClassType.Wizard)
            {
                _wizardHatTimer = 0f;
                CurrentHeadDropOffsetY = 0.16f;
                if (pool != null)
                {
                    Color arcaneCyan = new Color(0.62f, 0.88f, 1.0f, 0.95f);
                    pool.SpawnRingPulse(worldPos, arcaneCyan, 1.45f, 0.35f, 0.22f);
                    pool.SpawnBurstDust(worldPos, Vector2.up, new Color(0.82f, 0.56f, 1.0f, 0.9f), count: 4, speed: 1.5f, scale: 0.85f, useSpark: true);
                }
            }
            else if (_dashClass == CharacterClassType.Warrior)
            {
                pool?.SpawnBurstDust(worldPos, _dashDir, new Color(1.0f, 0.52f, 0.22f, 0.9f), count: 3, speed: 1.8f, scale: 1.05f, useSpark: true);
            }
            else
            {
                pool?.SpawnBurstDust(worldPos, _dashDir, new Color(0.45f, 0.98f, 0.68f, 0.85f), count: 3, speed: 1.4f, scale: 0.95f, useSpark: false);
            }
        }

        public static Color GetDashGhostTint(CharacterClassType classType) => classType switch
        {
            CharacterClassType.Warrior => new Color(1.00f, 0.56f, 0.24f, 0.82f),
            CharacterClassType.Wizard => new Color(0.74f, 0.45f, 1.00f, 0.82f),
            _ => new Color(0.36f, 0.96f, 0.62f, 0.82f)
        };
    }
}
