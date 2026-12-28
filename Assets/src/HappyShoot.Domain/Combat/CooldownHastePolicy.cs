using System;

namespace HappyShoot.Domain.Combat
{
    /// <summary>
    /// Commercial-game Ability Haste diminishing-returns policy (SSOT, 0-GC).
    /// Converts summed raw haste/CDR ratios into bounded effective cooldown reduction
    /// so cast rate scales linearly with haste (+100 haste = +1.0x cast speed) instead of
    /// exploding hyperbolically toward infinite casts.
    /// </summary>
    public static class CooldownHastePolicy
    {
        /// <summary>Maximum permanent raw haste ratio stored on CharacterStats (1.00 = 100 Haste -> 50% CDR).</summary>
        public const float MaxPermanentRawHaste = 1.00f;

        /// <summary>Hard ceiling on effective player cooldown reduction (62% CDR -> 2.63x cast speed).</summary>
        public const float MaxEffectiveCdr = 0.62f;

        /// <summary>Minimum combined cooldown scale including Forge Runes (0.35x -> max 2.86x cast speed).</summary>
        public const float MinEffectiveCooldownScale = 0.35f;

        /// <summary>Absolute minimum effective cooldown for standard active skills (preserves 0.20s orbitals).</summary>
        public const float MinAbsoluteCooldownSeconds = 0.22f;

        /// <summary>Diminishing-returns divisor matching Armor mitigation math: 100 / (100 + Haste).</summary>
        public const float HasteScaleDivisor = 100f;

        /// <summary>
        /// Converts a raw haste ratio (e.g., 0.50f = 50 Haste) to effective CDR using H / (100 + H),
        /// clamped safely to [0, MaxEffectiveCdr].
        /// </summary>
        public static float ToEffectiveCdr(float rawHasteRatio)
        {
            if (rawHasteRatio <= 0f) return 0f;
            float haste = rawHasteRatio * 100f;
            float cdr = haste / (HasteScaleDivisor + haste);
            return Math.Clamp(cdr, 0f, MaxEffectiveCdr);
        }

        /// <summary>
        /// Sums base permanent haste and temporary buff haste, then converts to bounded effective CDR.
        /// </summary>
        public static float ComputeEffectiveCdr(float baseStatsHaste, float bonusHaste)
        {
            return ToEffectiveCdr(Math.Max(0f, baseStatsHaste) + Math.Max(0f, bonusHaste));
        }

        /// <summary>
        /// Computes the combined cooldown multiplier from effective player CDR and Forge Rune CooldownMultiplier,
        /// floored at MinEffectiveCooldownScale (0.35f).
        /// </summary>
        public static float ComputeCooldownScale(float effectivePlayerCdr, float runeCooldownMultiplier)
        {
            float clampedCdr = Math.Clamp(effectivePlayerCdr, 0f, MaxEffectiveCdr);
            float runeScale = runeCooldownMultiplier > 0f ? runeCooldownMultiplier : 1f;
            return Math.Max(MinEffectiveCooldownScale, (1f - clampedCdr) * runeScale);
        }

        /// <summary>
        /// Computes the final cooldown scale for a skill with a known base cooldown, enforcing both
        /// MinEffectiveCooldownScale and MinAbsoluteCooldownSeconds (for skills with base cooldown > 0.22s).
        /// </summary>
        public static float ComputeEffectiveScaleForBaseCooldown(
            float baseCooldown,
            float effectivePlayerCdr,
            float runeCooldownMultiplier)
        {
            float scale = ComputeCooldownScale(effectivePlayerCdr, runeCooldownMultiplier);
            if (baseCooldown > MinAbsoluteCooldownSeconds)
            {
                float minScaleForFloor = MinAbsoluteCooldownSeconds / baseCooldown;
                if (scale < minScaleForFloor) scale = minScaleForFloor;
            }
            return scale;
        }

        /// <summary>
        /// Returns the resulting cast rate multiplier (e.g., 50% effective CDR -> 2.00x cast speed).
        /// </summary>
        public static float ToCastRateMultiplier(float effectiveCdr)
        {
            float clamped = Math.Clamp(effectiveCdr, 0f, MaxEffectiveCdr);
            return 1f / Math.Max(1f - clamped, 0.1f);
        }
    }
}
