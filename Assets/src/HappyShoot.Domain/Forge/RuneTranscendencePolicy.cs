using System;
using HappyShoot.Domain.Progression;

namespace HappyShoot.Domain.Forge
{
    /// <summary>
    /// Immutable Gold + 3-Color Gem cost descriptor for a single Rune Transcendence step.
    /// </summary>
    public readonly struct RuneTranscendenceCost
    {
        public readonly int GoldCost;
        public readonly int RubyCost;
        public readonly int EmeraldCost;
        public readonly int AmethystCost;

        public RuneTranscendenceCost(int goldCost, int rubyCost, int emeraldCost, int amethystCost)
        {
            GoldCost = goldCost;
            RubyCost = rubyCost;
            EmeraldCost = emeraldCost;
            AmethystCost = amethystCost;
        }
    }

    /// <summary>
    /// OCP/DIP policy defining endgame Rune Transcendence (Lv.10 -> +1..+5) Gold+Gem sink
    /// and capped multiplier scaling while preserving RuneModifiers hard safety clamps.
    /// </summary>
    public interface IRuneTranscendencePolicy
    {
        int MaxTranscendenceTier { get; }
        int RequiredBaseLevel { get; }
        RuneTranscendenceCost GetCost(RuneDefinition def, int currentTier);
        RuneModifiers ApplyTranscendence(RuneModifiers baseMods, int transcendenceTier);
    }

    public sealed class DefaultRuneTranscendencePolicy : IRuneTranscendencePolicy
    {
        public static readonly DefaultRuneTranscendencePolicy Instance = new DefaultRuneTranscendencePolicy();

        public const int DefaultMaxTier = 5;
        public const int DefaultRequiredBaseLevel = 10;

        public int MaxTranscendenceTier => DefaultMaxTier;
        public int RequiredBaseLevel => DefaultRequiredBaseLevel;

        public RuneTranscendenceCost GetCost(RuneDefinition def, int currentTier)
        {
            int tier = Math.Clamp(currentTier, 0, MaxTranscendenceTier);
            int gold = 1500 * (tier + 1);
            int primary = 8 + tier * 4;
            int secondary = 3 + tier * 2;

            GemType primaryGem = def != null ? def.PrimaryGem : GemType.Ruby;
            int ruby = primaryGem == GemType.Ruby ? primary : secondary;
            int emerald = primaryGem == GemType.Emerald ? primary : secondary;
            int amethyst = primaryGem == GemType.Amethyst ? primary : secondary;
            return new RuneTranscendenceCost(gold, ruby, emerald, amethyst);
        }

        public RuneModifiers ApplyTranscendence(RuneModifiers baseMods, int transcendenceTier)
        {
            if (!baseMods.IsActive || transcendenceTier <= 0) return baseMods;
            int t = Math.Clamp(transcendenceTier, 0, MaxTranscendenceTier);

            baseMods.DamageMultiplier = Math.Clamp(baseMods.DamageMultiplier + (0.04f * t), 0.25f, 3.0f);
            baseMods.AreaMultiplier = Math.Clamp(baseMods.AreaMultiplier + (0.025f * t), 0.40f, 2.5f);
            baseMods.CooldownMultiplier = Math.Max(0.25f, baseMods.CooldownMultiplier - (0.015f * t));
            return baseMods;
        }
    }

    public static class RuneTranscendencePolicy
    {
        public const int MaxTranscendenceTier = DefaultRuneTranscendencePolicy.DefaultMaxTier;
        public const int RequiredBaseLevel = DefaultRuneTranscendencePolicy.DefaultRequiredBaseLevel;

        public static IRuneTranscendencePolicy ActivePolicy { get; set; } = DefaultRuneTranscendencePolicy.Instance;

        public static RuneTranscendenceCost GetCost(RuneDefinition def, int currentTier)
        {
            return (ActivePolicy ?? DefaultRuneTranscendencePolicy.Instance).GetCost(def, currentTier);
        }

        public static RuneModifiers ApplyTranscendenceModifiers(RuneModifiers baseMods, int transcendenceTier)
        {
            return (ActivePolicy ?? DefaultRuneTranscendencePolicy.Instance).ApplyTranscendence(baseMods, transcendenceTier);
        }
    }
}
