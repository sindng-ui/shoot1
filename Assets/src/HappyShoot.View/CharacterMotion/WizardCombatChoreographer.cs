using UnityEngine;
using HappyShoot.Domain.Skills;
using HappyShoot.View.Utils;

namespace HappyShoot.View.CharacterMotion
{
    /// <summary>
    /// Cute-yet-dramatic 4-color Wizard spell choreographer (0-GC).
    /// Composes purely ADDITIVE offsets on top of WizardWeaponPlacementHelper.CalculatePlacement
    /// so all 15 WizardStaffPlacementTests remain 100% preserved.
    /// Also drives the living elemental staff tip orb aura.
    /// </summary>
    public sealed class WizardCombatChoreographer
    {
        private static readonly Color ArcaneColor = new Color(0.72f, 0.48f, 1.0f, 0.85f);
        private static readonly Color FireColor = new Color(1.0f, 0.58f, 0.16f, 0.98f);
        private static readonly Color FrostColor = new Color(0.42f, 0.92f, 1.0f, 0.98f);
        private static readonly Color LightningColor = new Color(1.0f, 0.95f, 0.35f, 0.98f);

        private static Sprite _cachedOrbSprite;

        private WizardCastStyle _activeStyle = WizardCastStyle.None;
        private float _timer;
        private float _duration;
        private float _anticipationTimer;
        private float _anticipationDuration = 0.09f;
        private Vector2 _castDir = Vector2.right;

        private Color _currentOrbColor = ArcaneColor;
        private float _orbPulseTimer;
        private float _orbIdleClock;

        public struct StaffOverlay
        {
            public Vector2 LocalPosOffset;
            public float AngleDelta;
            public float ScaleMultiplier;
            public bool ForceFrontSorting;

            public static StaffOverlay Identity => new StaffOverlay
            {
                LocalPosOffset = Vector2.zero,
                AngleDelta = 0f,
                ScaleMultiplier = 1f,
                ForceFrontSorting = false
            };
        }

        public static Sprite GetOrCreateStaffOrbSprite()
        {
            if (_cachedOrbSprite != null) return _cachedOrbSprite;

            const int size = 24;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
            Color[] pixels = new Color[size * size];
            float c = size * 0.5f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = Mathf.Abs(x + 0.5f - c);
                    float dy = Mathf.Abs(y + 0.5f - c);
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    float core = Mathf.Clamp01(1f - dist / 6.2f);
                    float star = Mathf.Max(
                        Mathf.Clamp01(1f - (dx * 0.7f + dy * 0.14f)),
                        Mathf.Clamp01(1f - (dy * 0.7f + dx * 0.14f)));
                    float a = Mathf.Clamp01(core * core * 1.15f + star * 0.75f);
                    pixels[y * size + x] = a > 0.02f ? new Color(1f, 1f, 1f, a) : Color.clear;
                }
            }

            tex.SetPixels(pixels);
            tex.Apply(false, true);
            _cachedOrbSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 28f);
            return _cachedOrbSprite;
        }

        public void Reset()
        {
            _activeStyle = WizardCastStyle.None;
            _timer = 0f;
            _anticipationTimer = 0f;
            _orbPulseTimer = 0f;
            _currentOrbColor = ArcaneColor;
        }

        public void TriggerAnticipation(string skillId, Vector2 aimDir, float leadSeconds)
        {
            if (_timer > 0f) return;
            _castDir = aimDir.sqrMagnitude > 0.001f ? aimDir.normalized : Vector2.right;
            _anticipationDuration = Mathf.Clamp(leadSeconds, 0.04f, 0.18f);
            _anticipationTimer = _anticipationDuration;
            _currentOrbColor = ResolveElementColor(skillId);
        }

        public void TriggerCast(string skillId, Vector2 aimDir)
        {
            _anticipationTimer = 0f;
            _castDir = aimDir.sqrMagnitude > 0.001f ? aimDir.normalized : Vector2.right;
            _currentOrbColor = ResolveElementColor(skillId);
            _orbPulseTimer = 0.24f;

            switch (skillId)
            {
                case SkillIds.MeteorStrike:
                    _activeStyle = WizardCastStyle.ArcaneLevitation;
                    _duration = 0.38f;
                    break;

                case SkillIds.Blizzard:
                case SkillIds.FrostNova:
                case SkillIds.BlizzardNova:
                case SkillIds.GlacialCataclysm:
                    _activeStyle = WizardCastStyle.SkywardLiftSlam;
                    _duration = 0.34f;
                    break;

                case SkillIds.ChainLightning:
                case SkillIds.GigastormLightning:
                    _activeStyle = WizardCastStyle.ConductorLift;
                    _duration = 0.26f;
                    break;

                case SkillIds.Fireball:
                case SkillIds.InfernoFireballAlias:
                default:
                    _activeStyle = WizardCastStyle.FireballThrust;
                    _duration = 0.22f;
                    break;
            }

            _timer = _duration;
        }

        public HeroBodyPoseOffset Evaluate(
            float dt,
            bool visualFacingLeft,
            out StaffOverlay staffOverlay,
            out Color orbColor,
            out float orbScale)
        {
            _orbIdleClock += dt;
            var pose = HeroBodyPoseOffset.Identity;
            staffOverlay = StaffOverlay.Identity;

            float facingSign = visualFacingLeft ? -1f : 1f;

            if (_timer > 0f)
            {
                _timer = Mathf.Max(0f, _timer - dt);
                float t = _duration > 0.0001f ? Mathf.Clamp01(1f - (_timer / _duration)) : 1f;

                switch (_activeStyle)
                {
                    case WizardCastStyle.FireballThrust:
                        {
                            // Energetic forward thrust + cute hat-recoil backward tilt
                            float thrust = Mathf.Sin(t * Mathf.PI);
                            float snapOut = t < 0.35f ? Mathf.Sin((t / 0.35f) * Mathf.PI * 0.5f) : (1f - (t - 0.35f) / 0.65f);
                            staffOverlay.LocalPosOffset = _castDir * (0.26f * snapOut) + new Vector2(0f, 0.06f * thrust);
                            staffOverlay.AngleDelta = -facingSign * 36f * snapOut;
                            staffOverlay.ScaleMultiplier = 1f + 0.14f * snapOut;
                            staffOverlay.ForceFrontSorting = true;

                            pose.Offset = -_castDir * (0.05f * thrust);
                            pose.TiltZ = facingSign * 10.5f * thrust;
                            pose.ScaleMulX = 1f + 0.09f * thrust;
                            pose.ScaleMulY = 1f - 0.07f * thrust;
                            break;
                        }

                    case WizardCastStyle.SkywardLiftSlam:
                        {
                            // Lift staff high skyward -> peak glow -> cute emphatic staff slam down
                            staffOverlay.ForceFrontSorting = true;
                            if (t < 0.52f)
                            {
                                float p = Mathf.Sin((t / 0.52f) * Mathf.PI * 0.5f);
                                staffOverlay.LocalPosOffset = new Vector2(-facingSign * 0.06f * p, 0.44f * p);
                                staffOverlay.AngleDelta = facingSign * 18f * p;
                                staffOverlay.ScaleMultiplier = 1f + 0.16f * p;

                                pose.JumpHeight = 0.11f * p;
                                pose.ScaleMulX = 1f - 0.08f * p;
                                pose.ScaleMulY = 1f + 0.14f * p;
                            }
                            else
                            {
                                float p = (t - 0.52f) / 0.48f;
                                float slam = p < 0.32f ? (p / 0.32f) : (1f - (p - 0.32f) / 0.68f);
                                staffOverlay.LocalPosOffset = new Vector2(0f, Mathf.Lerp(0.44f, -0.14f, Mathf.Min(1f, p / 0.30f)) * (1f - Mathf.Max(0f, (p - 0.35f) / 0.65f)));
                                staffOverlay.AngleDelta = -facingSign * 14f * slam;
                                staffOverlay.ScaleMultiplier = 1f + 0.10f * slam;

                                pose.ScaleMulX = 1f + 0.16f * slam;
                                pose.ScaleMulY = 1f - 0.14f * slam;
                            }
                            break;
                        }

                    case WizardCastStyle.ConductorLift:
                        {
                            // Diagonal lightning rod lift + high-frequency electric zzz jitter
                            float env = Mathf.Sin(t * Mathf.PI);
                            float jitterX = Mathf.Sin(_orbIdleClock * 95f) * 0.024f * env;
                            float jitterY = Mathf.Cos(_orbIdleClock * 82f) * 0.018f * env;
                            staffOverlay.LocalPosOffset = new Vector2(facingSign * 0.10f * env + jitterX, 0.36f * env + jitterY);
                            staffOverlay.AngleDelta = -facingSign * 34f * env;
                            staffOverlay.ScaleMultiplier = 1f + 0.15f * env;
                            staffOverlay.ForceFrontSorting = true;

                            pose.JumpHeight = 0.07f * env;
                            pose.ScaleMulX = 1f - 0.06f * env;
                            pose.ScaleMulY = 1f + 0.11f * env;
                            pose.TiltZ = -facingSign * 8f * env;
                            break;
                        }

                    case WizardCastStyle.ArcaneLevitation:
                        {
                            // Grand chibi levitation + spinning staff overhead for Meteor!
                            float env = Mathf.Sin(t * Mathf.PI);
                            pose.JumpHeight = 0.24f * env;
                            pose.TiltZ = Mathf.Sin(t * Mathf.PI * 3f) * 7f * env;
                            pose.ScaleMulX = 1f - 0.07f * env;
                            pose.ScaleMulY = 1f + 0.12f * env;

                            staffOverlay.LocalPosOffset = new Vector2(-facingSign * 0.04f * env, 0.42f * env);
                            staffOverlay.AngleDelta = t * 360f;
                            staffOverlay.ScaleMultiplier = 1f + 0.20f * env;
                            staffOverlay.ForceFrontSorting = true;
                            break;
                        }
                }

                if (_timer <= 0f) _activeStyle = WizardCastStyle.None;
            }
            else if (_anticipationTimer > 0f)
            {
                _anticipationTimer = Mathf.Max(0f, _anticipationTimer - dt);
                float p = 1f - (_anticipationTimer / Mathf.Max(0.01f, _anticipationDuration));
                float pull = Mathf.Sin(p * Mathf.PI * 0.5f);
                staffOverlay.LocalPosOffset = -_castDir * (0.09f * pull) + new Vector2(0f, 0.10f * pull);
                staffOverlay.AngleDelta = facingSign * 14f * pull;
                staffOverlay.ScaleMultiplier = 1f + 0.08f * pull;
                pose.ScaleMulX = 1f + 0.06f * pull;
                pose.ScaleMulY = 1f - 0.06f * pull;
            }

            // Living staff tip orb aura
            if (_orbPulseTimer > 0f) _orbPulseTimer = Mathf.Max(0f, _orbPulseTimer - dt);
            float pulseBoost = _orbPulseTimer > 0f ? Mathf.Sin((_orbPulseTimer / 0.24f) * Mathf.PI) : 0f;
            float idlePulse = 0.85f + Mathf.Sin(_orbIdleClock * 5.2f) * 0.15f;
            orbScale = (0.36f * idlePulse) + (0.42f * pulseBoost) + (_anticipationTimer > 0f ? 0.18f : 0f);
            orbColor = _currentOrbColor;
            orbColor.a = Mathf.Clamp01(0.45f + 0.55f * pulseBoost + (_anticipationTimer > 0f ? 0.30f : 0f));

            return pose;
        }

        private static Color ResolveElementColor(string skillId)
        {
            if (string.IsNullOrEmpty(skillId)) return ArcaneColor;
            if (skillId.Contains("fire") || skillId.Contains("meteor") || skillId.Contains("inferno")) return FireColor;
            if (skillId.Contains("frost") || skillId.Contains("blizzard") || skillId.Contains("glacial")) return FrostColor;
            if (skillId.Contains("lightning") || skillId.Contains("gigastorm")) return LightningColor;
            return ArcaneColor;
        }
    }
}
