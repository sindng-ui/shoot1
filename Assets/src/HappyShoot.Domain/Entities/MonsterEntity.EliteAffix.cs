using System;
using HappyShoot.Domain.LevelDesign;

namespace HappyShoot.Domain.Entities
{
    /// <summary>
    /// Phase 10 Elite Affix (Molten/Splitter/Barrage/Gilded), Fleeing Treasure Goblin,
    /// Cursed Pact Elite marker, and ChronoStasis delayed-burst damage storage.
    /// </summary>
    public partial class MonsterEntity
    {
        public static bool GlobalChronoStasisActive { get; set; }

        public EliteAffixType Affix { get; private set; } = EliteAffixType.None;
        public bool HasEliteAffix => Affix != EliteAffixType.None;
        public bool IsFleeingGoblin { get; private set; }
        public bool IsCursedPactElite { get; set; }
        public float ChronoStoredDamage { get; private set; }
        public float EliteVisualScaleMultiplier { get; private set; } = 1.0f;

        public void ApplyEliteAffix(EliteAffixType affix, bool isCursedPact = false)
        {
            Affix = affix;
            IsCursedPactElite = isCursedPact;
            if (affix == EliteAffixType.None)
            {
                EliteVisualScaleMultiplier = 1.0f;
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

            if (affix == EliteAffixType.Barrage)
            {
                IsRanged = true;
                PreferredDistance = Math.Max(PreferredDistance, 5.5f);
                AttackInterval = 2.4f;
            }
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
            IsFleeingGoblin = false;
            IsCursedPactElite = false;
            ChronoStoredDamage = 0f;
            EliteVisualScaleMultiplier = 1.0f;
        }
    }
}
