using System;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.Skills;

namespace HappyShoot.Domain.Combat
{
    public enum GameJuicePreset
    {
        Off = 0,
        Subtle = 1,
        Standard = 2,
        Overdrive = 3
    }

    public enum HitWeightTier
    {
        Dot = 0,
        Light = 1,
        Medium = 2,
        Heavy = 3,
        Ultimate = 4
    }

    public readonly struct HitImpactSpec
    {
        public readonly HitWeightTier Tier;
        public readonly float KnockbackImpulse;
        public readonly float PoiseDamage;

        public HitImpactSpec(HitWeightTier tier, float knockbackImpulse, float poiseDamage)
        {
            Tier = tier;
            KnockbackImpulse = knockbackImpulse;
            PoiseDamage = poiseDamage;
        }
    }

    /// <summary>
    /// Serializable Game Juice (hit feel) configuration data shared between Domain physics
    /// and View presentation systems. Supports presets (Off / Subtle / Standard / Overdrive)
    /// and live Sandbox hot-reload tuning.
    /// </summary>
    [Serializable]
    public class GameJuiceConfigData
    {
        public bool EnableHitReaction = true;
        public bool EnableLocalHitStop = true;
        public bool EnableHitStop = true;
        public float HitStopScale = 1.0f;

        public bool EnableHitFlash = true;
        public float HitFlashDuration = 0.075f;

        public bool EnableKnockback = true;
        public float KnockbackMultiplier = 1.0f;
        public bool EnablePoise = true;
        public bool EnableBowling = true;

        public bool EnablePitchVariation = true;
        public bool EnableComboPitch = true;

        public bool EnableScreenShake = true;
        public bool HeavyShakeOnly = true;
        public float ShakeIntensityMultiplier = 1.0f;

        public bool EnableHitParticles = true;
        public bool EnableDamageBounce = true;

        public bool EnableShockwave = true;
        public float ShockwaveStrength = 1.0f;

        public bool EnableFinisherSlowMo = true;
        public float FinisherSlowMoScale = 0.25f;

        public bool EnableRangedMuzzleAndTracer = true;
        public bool EnableCorpseLaunchAndDecal = true;

        public void ApplyPreset(GameJuicePreset preset)
        {
            switch (preset)
            {
                case GameJuicePreset.Off:
                    EnableHitReaction = false;
                    EnableLocalHitStop = false;
                    EnableHitStop = false;
                    HitStopScale = 0f;
                    EnableHitFlash = false;
                    HitFlashDuration = 0.03f;
                    EnableKnockback = false;
                    KnockbackMultiplier = 0f;
                    EnablePoise = false;
                    EnableBowling = false;
                    EnablePitchVariation = false;
                    EnableComboPitch = false;
                    EnableScreenShake = false;
                    HeavyShakeOnly = true;
                    ShakeIntensityMultiplier = 0f;
                    EnableHitParticles = false;
                    EnableDamageBounce = false;
                    EnableShockwave = false;
                    ShockwaveStrength = 0.3f;
                    EnableFinisherSlowMo = false;
                    FinisherSlowMoScale = 0.60f;
                    EnableRangedMuzzleAndTracer = false;
                    EnableCorpseLaunchAndDecal = false;
                    break;

                case GameJuicePreset.Subtle:
                    EnableHitReaction = true;
                    EnableLocalHitStop = true;
                    EnableHitStop = true;
                    HitStopScale = 0.65f;
                    EnableHitFlash = true;
                    HitFlashDuration = 0.06f;
                    EnableKnockback = true;
                    KnockbackMultiplier = 0.65f;
                    EnablePoise = true;
                    EnableBowling = true;
                    EnablePitchVariation = true;
                    EnableComboPitch = true;
                    EnableScreenShake = true;
                    HeavyShakeOnly = true;
                    ShakeIntensityMultiplier = 0.55f;
                    EnableHitParticles = true;
                    EnableDamageBounce = true;
                    EnableShockwave = true;
                    ShockwaveStrength = 0.60f;
                    EnableFinisherSlowMo = true;
                    FinisherSlowMoScale = 0.45f;
                    EnableRangedMuzzleAndTracer = true;
                    EnableCorpseLaunchAndDecal = true;
                    break;

                case GameJuicePreset.Overdrive:
                    EnableHitReaction = true;
                    EnableLocalHitStop = true;
                    EnableHitStop = true;
                    HitStopScale = 1.65f;
                    EnableHitFlash = true;
                    HitFlashDuration = 0.14f;
                    EnableKnockback = true;
                    KnockbackMultiplier = 1.85f;
                    EnablePoise = true;
                    EnableBowling = true;
                    EnablePitchVariation = true;
                    EnableComboPitch = true;
                    EnableScreenShake = true;
                    HeavyShakeOnly = false;
                    ShakeIntensityMultiplier = 2.0f;
                    EnableHitParticles = true;
                    EnableDamageBounce = true;
                    EnableShockwave = true;
                    ShockwaveStrength = 2.1f;
                    EnableFinisherSlowMo = true;
                    FinisherSlowMoScale = 0.14f;
                    EnableRangedMuzzleAndTracer = true;
                    EnableCorpseLaunchAndDecal = true;
                    break;

                case GameJuicePreset.Standard:
                default:
                    EnableHitReaction = true;
                    EnableLocalHitStop = true;
                    EnableHitStop = true;
                    HitStopScale = 1.0f;
                    EnableHitFlash = true;
                    HitFlashDuration = 0.075f;
                    EnableKnockback = true;
                    KnockbackMultiplier = 1.0f;
                    EnablePoise = true;
                    EnableBowling = true;
                    EnablePitchVariation = true;
                    EnableComboPitch = true;
                    EnableScreenShake = true;
                    HeavyShakeOnly = true;
                    ShakeIntensityMultiplier = 1.0f;
                    EnableHitParticles = true;
                    EnableDamageBounce = true;
                    EnableShockwave = true;
                    ShockwaveStrength = 1.0f;
                    EnableFinisherSlowMo = true;
                    FinisherSlowMoScale = 0.25f;
                    EnableRangedMuzzleAndTracer = true;
                    EnableCorpseLaunchAndDecal = true;
                    break;
            }
        }

        public float GetIntensityScaleFromSetting(int intensitySetting)
        {
            if (intensitySetting <= 0) return 0.55f;
            if (intensitySetting >= 2) return 1.45f;
            return 1.0f;
        }
    }

    /// <summary>
    /// Global zero-GC accessor for active Game Juice configuration across Domain and View layers.
    /// </summary>
    public static class GameJuiceRuntime
    {
        private static GameJuiceConfigData _activeConfig = new GameJuiceConfigData();

        public static GameJuiceConfigData ActiveConfig
        {
            get => _activeConfig ?? (_activeConfig = new GameJuiceConfigData());
            set => _activeConfig = value ?? new GameJuiceConfigData();
        }

        public static void ResetToDefault()
        {
            _activeConfig = new GameJuiceConfigData();
        }
    }

    /// <summary>
    /// Pure C# classifier mapping skill ID, damage type, and critical status to
    /// HitWeightTier, knockback impulse (m/s), and poise damage.
    /// </summary>
    public static class HitWeightClassifier
    {
        public static HitImpactSpec Classify(string skillId, DamageType damageType, bool isCritical)
        {
            if (damageType == DamageType.BurnDot || damageType == DamageType.ShockDot)
            {
                return new HitImpactSpec(HitWeightTier.Dot, 0f, 0f);
            }

            HitWeightTier tier;
            float impulse;
            float poise;

            if (damageType == DamageType.ReactionOverload)
            {
                tier = HitWeightTier.Ultimate;
                impulse = 8.8f;
                poise = 58f;
            }
            else if (damageType == DamageType.ReactionMelt || damageType == DamageType.ReactionSuperconduct)
            {
                tier = HitWeightTier.Heavy;
                impulse = 5.4f;
                poise = 38f;
            }
            else if (IsHeavySkill(skillId))
            {
                tier = HitWeightTier.Heavy;
                impulse = (skillId == SkillIds.Earthshaker || skillId == SkillIds.MeteorStrike || skillId == SkillIds.GlacialCataclysm) ? 8.8f : 7.4f;
                poise = (skillId == SkillIds.Earthshaker || skillId == SkillIds.MeteorStrike) ? 60f : 44f;
            }
            else if (IsMediumSkill(skillId) || damageType == DamageType.Fireball || damageType == DamageType.Ice || damageType == DamageType.Lightning || damageType == DamageType.WindGlaive)
            {
                tier = HitWeightTier.Medium;
                impulse = (skillId == SkillIds.Slash || skillId == SkillIds.BloodEater || damageType == DamageType.Fireball) ? 5.6f : 4.4f;
                poise = (skillId == SkillIds.Slash || skillId == SkillIds.BloodEater) ? 30f : 22f;
            }
            else
            {
                tier = HitWeightTier.Light;
                impulse = (damageType == DamageType.Arrow) ? 2.6f : 2.3f;
                poise = 10f;
            }

            if (isCritical)
            {
                tier = tier < HitWeightTier.Ultimate ? tier + 1 : HitWeightTier.Ultimate;
                impulse *= 1.40f;
                poise *= 1.65f;
            }

            return new HitImpactSpec(tier, impulse, poise);
        }

        private static bool IsHeavySkill(string skillId)
        {
            if (string.IsNullOrEmpty(skillId)) return false;
            return skillId == SkillIds.Earthshaker
                || skillId == SkillIds.MeteorStrike
                || skillId == SkillIds.GlacialCataclysm
                || skillId == SkillIds.GroundStomp
                || skillId == SkillIds.BloodEater;
        }

        private static bool IsMediumSkill(string skillId)
        {
            if (string.IsNullOrEmpty(skillId)) return false;
            return skillId == SkillIds.Slash
                || skillId == SkillIds.Whirlwind
                || skillId == SkillIds.TempestWhirlwind
                || skillId == SkillIds.Fireball
                || skillId == SkillIds.FrostNova
                || skillId == SkillIds.BlizzardNova
                || skillId == SkillIds.StormBow
                || skillId == SkillIds.Glaive
                || skillId == SkillIds.PhantomGlaive
                || skillId == SkillIds.ChainLightning
                || skillId == SkillIds.GigastormLightning;
        }
    }
}
