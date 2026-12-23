using HappyShoot.Domain.Entities;

namespace HappyShoot.Domain.Combat
{
    public enum HeroWeaponTier
    {
        Tier1Base = 0,
        Tier2Master = 1,
        Tier3Evolved = 2
    }

    public enum WizardStaffElement
    {
        Arcane = 0,
        Inferno = 1,
        Glacial = 2,
        Gigastorm = 3
    }

    /// <summary>
    /// Zero-GC visual state snapshot describing a hero's current weapon evolution tier
    /// and elemental staff variant for Stage B/D weapon sprite & aura rendering.
    /// </summary>
    public readonly struct HeroWeaponVisualState
    {
        public readonly HeroWeaponTier Tier;
        public readonly WizardStaffElement StaffElement;
        public readonly bool IsBloodEater;
        public readonly bool IsStormBow;

        public HeroWeaponVisualState(
            HeroWeaponTier tier,
            WizardStaffElement staffElement = WizardStaffElement.Arcane,
            bool isBloodEater = false,
            bool isStormBow = false)
        {
            Tier = tier;
            StaffElement = staffElement;
            IsBloodEater = isBloodEater;
            IsStormBow = isStormBow;
        }

        public static HeroWeaponVisualState Default => new HeroWeaponVisualState(HeroWeaponTier.Tier1Base);

        public bool Equals(HeroWeaponVisualState other)
        {
            return Tier == other.Tier
                && StaffElement == other.StaffElement
                && IsBloodEater == other.IsBloodEater
                && IsStormBow == other.IsStormBow;
        }
    }

    /// <summary>
    /// Pure C# zero-GC resolver mapping player or companion skill loadouts to weapon visual tiers.
    /// </summary>
    public static class HeroWeaponTierResolver
    {
        public static HeroWeaponVisualState ResolveForPlayer(PlayerEntity player)
        {
            if (player == null || player.Skills == null) return HeroWeaponVisualState.Default;

            var skills = player.Skills;
            if (player.ClassType == CharacterClassType.Warrior)
            {
                bool hasEvolved = false;
                bool isBloodEater = false;
                bool hasMaster = false;

                for (int i = 0; i < skills.Count; i++)
                {
                    var s = skills[i];
                    if (s == null) continue;
                    if (s.Id == "blood_eater") { hasEvolved = true; isBloodEater = true; }
                    else if (s.Id == "tempest_whirlwind" || s.Id == "earthshaker") { hasEvolved = true; }
                    else if ((s.Id == "slash" || s.Id == "ground_stomp" || s.Id == "whirlwind") && s.Level >= 5) { hasMaster = true; }
                }

                var tier = hasEvolved ? HeroWeaponTier.Tier3Evolved : (hasMaster ? HeroWeaponTier.Tier2Master : HeroWeaponTier.Tier1Base);
                return new HeroWeaponVisualState(tier, WizardStaffElement.Arcane, isBloodEater: isBloodEater);
            }

            if (player.ClassType == CharacterClassType.Wizard)
            {
                bool hasMaster = false;
                for (int i = 0; i < skills.Count; i++)
                {
                    var s = skills[i];
                    if (s == null) continue;
                    if (s.Id == "meteor_strike")
                        return new HeroWeaponVisualState(HeroWeaponTier.Tier3Evolved, WizardStaffElement.Inferno);
                    if (s.Id == "glacial_cataclysm" || s.Id == "blizzard_nova")
                        return new HeroWeaponVisualState(HeroWeaponTier.Tier3Evolved, WizardStaffElement.Glacial);
                    if (s.Id == "gigastorm_lightning")
                        return new HeroWeaponVisualState(HeroWeaponTier.Tier3Evolved, WizardStaffElement.Gigastorm);

                    if ((s.Id == "fireball" || s.Id == "blizzard" || s.Id == "chain_lightning" || s.Id == "frost_nova") && s.Level >= 5)
                    {
                        hasMaster = true;
                    }
                }

                return new HeroWeaponVisualState(
                    hasMaster ? HeroWeaponTier.Tier2Master : HeroWeaponTier.Tier1Base,
                    WizardStaffElement.Arcane);
            }

            if (player.ClassType == CharacterClassType.Ranger)
            {
                bool hasEvolved = false;
                bool isStormBow = false;
                bool hasMaster = false;

                for (int i = 0; i < skills.Count; i++)
                {
                    var s = skills[i];
                    if (s == null) continue;
                    if (s.Id == "storm_bow") { hasEvolved = true; isStormBow = true; }
                    else if (s.Id == "phantom_glaive" || s.Id == "stellar_rain") { hasEvolved = true; }
                    else if ((s.Id == "bow" || s.Id == "piercing_arrow" || s.Id == "glaive" || s.Id == "arrow_rain") && s.Level >= 5) { hasMaster = true; }
                }

                var tier = hasEvolved ? HeroWeaponTier.Tier3Evolved : (hasMaster ? HeroWeaponTier.Tier2Master : HeroWeaponTier.Tier1Base);
                return new HeroWeaponVisualState(tier, WizardStaffElement.Arcane, isStormBow: isStormBow);
            }

            return HeroWeaponVisualState.Default;
        }

        public static HeroWeaponVisualState ResolveForCompanion(CompanionEntity companion)
        {
            if (companion == null || companion.Skills == null) return HeroWeaponVisualState.Default;

            int maxLevel = 1;
            var skills = companion.Skills;
            for (int i = 0; i < skills.Count; i++)
            {
                if (skills[i] != null && skills[i].Level > maxLevel)
                {
                    maxLevel = skills[i].Level;
                }
            }

            return new HeroWeaponVisualState(maxLevel >= 5 ? HeroWeaponTier.Tier2Master : HeroWeaponTier.Tier1Base);
        }
    }
}
