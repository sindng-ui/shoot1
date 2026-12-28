using System;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.LevelDesign;

namespace HappyShoot.Domain.Entities
{
    /// <summary>
    /// Phase 10/16 Elite Affixes (Molten/Splitter/Barrage/Gilded/Aegis/PhaseBlink),
    /// Dual-Affix foundation (SecondaryAffix), regenerating Aegis energy barrier,
    /// Fleeing Treasure Goblin, Cursed Pact Elite marker, and ChronoStasis delayed-burst damage storage.
    /// </summary>
    public partial class MonsterEntity
    {
        public const float AegisShieldMaxHpRatio = 0.35f;
        public const float AegisShieldRegenDelay = 5.0f;
        public const float AegisShieldRegenRatePerSec = 0.12f;

        public static bool GlobalChronoStasisActive { get; set; }

        public EliteAffixType Affix { get; private set; } = EliteAffixType.None;
        public EliteAffixType SecondaryAffix { get; private set; } = EliteAffixType.None;
        public bool HasEliteAffix => Affix != EliteAffixType.None || SecondaryAffix != EliteAffixType.None;
        public bool IsFleeingGoblin { get; private set; }
        public bool IsCursedPactElite { get; set; }
        public float ChronoStoredDamage { get; private set; }
        public float EliteVisualScaleMultiplier { get; private set; } = 1.0f;

        public float MaxAegisShield { get; private set; }
        public float CurrentAegisShield { get; private set; }
        public float AegisRegenDelayTimer { get; private set; }
        public bool HasActiveAegisShield => CurrentAegisShield > 0f;

        public bool HasAffix(EliteAffixType type)
        {
            return type != EliteAffixType.None && (Affix == type || SecondaryAffix == type);
        }

        public void ApplyEliteAffix(EliteAffixType affix, bool isCursedPact = false)
        {
            Affix = affix;
            IsCursedPactElite = isCursedPact;
            if (affix == EliteAffixType.None)
            {
                EliteVisualScaleMultiplier = 1.0f;
                MaxAegisShield = 0f;
                CurrentAegisShield = 0f;
                AegisRegenDelayTimer = 0f;
                return;
            }

            var profile = EliteAffixProfile.Get(affix);
            MaxHealth *= profile.HpMultiplier;
            CurrentHealth = MaxHealth;
            MoveSpeed *= profile.SpeedMultiplier;
            ExpValue = Math.Max(1, (int)Math.Round(ExpValue * profile.ExpMultiplier));
            GoldValue = Math.Max(1, (int)Math.Round(GoldValue * profile.GoldMultiplier));
            EliteVisualScaleMultiplier = profile.ScaleMultiplier;
            Radius *= 1.15f;
            TypeName = $"{profile.KoreanPrefix} {TypeName}";

            ApplyAffixSpecialCapability(affix);
        }

        /// <summary>
        /// Applies a secondary affix for high-Ascension Dual-Affix elites without compounding HP excessively.
        /// </summary>
        public void ApplySecondaryEliteAffix(EliteAffixType secondary)
        {
            if (secondary == EliteAffixType.None || secondary == Affix) return;
            SecondaryAffix = secondary;

            var profile = EliteAffixProfile.Get(secondary);
            MaxHealth *= 1.20f;
            CurrentHealth = MaxHealth;
            ExpValue = Math.Max(1, (int)Math.Round(ExpValue * 1.25f));
            GoldValue = Math.Max(1, (int)Math.Round(GoldValue * 1.35f));
            TypeName = $"{profile.KoreanPrefix}{TypeName}";

            ApplyAffixSpecialCapability(secondary);
        }

        private void ApplyAffixSpecialCapability(EliteAffixType affix)
        {
            if (affix == EliteAffixType.Barrage)
            {
                IsRanged = true;
                PreferredDistance = Math.Max(PreferredDistance, 5.5f);
                AttackInterval = 3.4f;
            }
            else if (affix == EliteAffixType.Aegis)
            {
                MaxAegisShield = Math.Max(20f, MaxHealth * AegisShieldMaxHpRatio);
                CurrentAegisShield = MaxAegisShield;
                AegisRegenDelayTimer = 0f;
            }
        }

        internal void TickAegisShield(float deltaTime)
        {
            if (MaxAegisShield <= 0f || deltaTime <= 0f) return;
            if (AegisRegenDelayTimer > 0f)
            {
                AegisRegenDelayTimer = Math.Max(0f, AegisRegenDelayTimer - deltaTime);
                return;
            }
            if (CurrentAegisShield < MaxAegisShield)
            {
                CurrentAegisShield = Math.Min(MaxAegisShield, CurrentAegisShield + MaxAegisShield * AegisShieldRegenRatePerSec * deltaTime);
            }
        }

        internal float AbsorbDamageWithAegisShield(float incomingDamage, DamageType damageType)
        {
            if (CurrentAegisShield <= 0f || incomingDamage <= 0f) return incomingDamage;

            AegisRegenDelayTimer = AegisShieldRegenDelay;
            float shieldMult = (damageType == DamageType.ReactionOverload || IsGuardBroken) ? 2.0f : 1.0f;
            float effectiveShieldHit = incomingDamage * shieldMult;

            if (effectiveShieldHit <= CurrentAegisShield)
            {
                CurrentAegisShield -= effectiveShieldHit;
                return 0f;
            }

            float remainingScaled = effectiveShieldHit - CurrentAegisShield;
            CurrentAegisShield = 0f;
            return remainingScaled / shieldMult;
        }

        public void ConfigureAsTreasureGoblin(float maxHealth, float moveSpeed, int goldReward)
        {
            IsFleeingGoblin = true;
            Affix = EliteAffixType.Gilded;
            TypeName = "[황금 보물 고블린]";
            MaxHealth = Math.Max(100f, maxHealth);
            CurrentHealth = MaxHealth;
            MoveSpeed = Math.Max(3.6f, moveSpeed);
            ContactDamage = 0f;
            GoldValue = Math.Max(100, goldReward);
            ExpValue = 35;
            EliteVisualScaleMultiplier = 1.25f;
            IsRanged = false;
        }

        public void AddChronoStoredDamage(float amount)
        {
            if (amount > 0f)
            {
                ChronoStoredDamage += amount;
            }
        }

        public float ConsumeChronoStoredDamage()
        {
            float stored = ChronoStoredDamage;
            ChronoStoredDamage = 0f;
            return stored;
        }

        private void ResetEliteAffixState()
        {
            Affix = EliteAffixType.None;
            SecondaryAffix = EliteAffixType.None;
            IsFleeingGoblin = false;
            IsCursedPactElite = false;
            ChronoStoredDamage = 0f;
            EliteVisualScaleMultiplier = 1.0f;
            MaxAegisShield = 0f;
            CurrentAegisShield = 0f;
            AegisRegenDelayTimer = 0f;
        }
    }
}
