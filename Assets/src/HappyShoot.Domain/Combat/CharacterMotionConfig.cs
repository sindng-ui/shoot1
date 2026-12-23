using System;

namespace HappyShoot.Domain.Combat
{
    /// <summary>
    /// Serializable character motion and cute-exhilarating animation configuration shared
    /// between Domain pre-anticipation triggers and View character rig choreographers.
    /// </summary>
    [Serializable]
    public class CharacterMotionConfigData
    {
        public bool EnablePreAnticipation = true;
        public float AnticipationLeadSeconds = 0.09f;

        public bool EnablePaperFlipTurn = true;
        public float PaperFlipDuration = 0.065f;

        public float CuteBounceScale = 1.0f;
        public float SwordFollowThroughHoldSeconds = 0.45f;

        public bool EnableSlashRibbonMesh = true;
        public bool EnableCompanionFullMotion = true;
        public bool EnableArticulatedParts = true;
        public bool EnableWeaponSmearFrames = true;

        // Stage C: Secondary physics, eye expressions, class dash, footstep dust & idle charm
        public bool EnableSecondaryPhysics = true;
        public float ClothStiffness = 14.0f;
        public float ClothDamping = 0.86f;
        public bool EnableEyeExpressions = true;
        public bool EnableClassDashChoreography = true;
        public bool EnableFootstepDust = true;
        public bool EnableIdleCharm = true;
        public float IdleCharmDelaySeconds = 4.0f;

        // Stage D: 3-hero party tag-in choreography, visual evolution aura, elemental weapon infusion & ceremonies
        public bool EnablePartyTagInChoreography = true;
        public bool EnableVisualEvolutionAura = true;
        public bool EnableElementalWeaponInfusion = true;
        public bool EnableTacticsAndVictoryCeremony = true;

        // Stage E: Zero-Blur custom hero shader (rim/glint/shear), 2.5D shadow, dust wind impulse & cut-line VFX
        public bool EnableHeroChibiShader = true;
        public float HeroRimIntensity = 0.65f;
        public float HeroGlintStrength = 0.55f;
        public float HeroShearStrength = 1.0f;
        public bool EnableDynamicShadow25D = true;
        public bool EnableDustWindImpulse = true;
        public bool EnableImpactCutLineVfx = true;

        // Stage F: Responsive monster/boss parts motion & danger telegraph glints
        public bool EnableMonsterPartMotion = true;
        public bool EnableMonsterDangerGlint = true;

        /// <summary>
        /// Playback speed multiplier for character motion preview/tuning (Stage F Motion Lab).
        /// </summary>
        public float MotionPlaybackScale = 1.0f;

        public float GetClampedLeadSeconds()
        {
            return Math.Clamp(AnticipationLeadSeconds, 0.03f, 0.20f);
        }

        public float GetClampedPaperFlipDuration()
        {
            return Math.Clamp(PaperFlipDuration, 0.025f, 0.16f);
        }

        public float GetClampedCuteBounceScale()
        {
            return Math.Clamp(CuteBounceScale, 0.25f, 2.0f);
        }

        public float GetClampedFollowThroughHoldSeconds()
        {
            return Math.Clamp(SwordFollowThroughHoldSeconds, 0.12f, 1.0f);
        }

        public float GetClampedPlaybackScale()
        {
            return Math.Clamp(MotionPlaybackScale, 0.10f, 2.0f);
        }

        public float GetClampedClothStiffness()
        {
            return Math.Clamp(ClothStiffness, 4.0f, 32.0f);
        }

        public float GetClampedClothDamping()
        {
            return Math.Clamp(ClothDamping, 0.55f, 0.97f);
        }

        public float GetClampedIdleCharmDelay()
        {
            return Math.Clamp(IdleCharmDelaySeconds, 1.5f, 12.0f);
        }

        public float GetClampedRimIntensity()
        {
            return Math.Clamp(HeroRimIntensity, 0.0f, 1.25f);
        }

        public float GetClampedGlintStrength()
        {
            return Math.Clamp(HeroGlintStrength, 0.0f, 1.25f);
        }

        public float GetClampedShearStrength()
        {
            return Math.Clamp(HeroShearStrength, 0.0f, 2.0f);
        }
    }

    /// <summary>
    /// Global zero-GC runtime accessor for active Character Motion settings across Domain and View.
    /// </summary>
    public static class CharacterMotionRuntime
    {
        private static CharacterMotionConfigData _activeConfig = new CharacterMotionConfigData();

        public static CharacterMotionConfigData ActiveConfig
        {
            get => _activeConfig ?? (_activeConfig = new CharacterMotionConfigData());
            set => _activeConfig = value ?? new CharacterMotionConfigData();
        }

        public static void ResetToDefault()
        {
            _activeConfig = new CharacterMotionConfigData();
        }
    }
}
