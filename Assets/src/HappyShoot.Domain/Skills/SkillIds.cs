using System;

namespace HappyShoot.Domain.Skills
{
    /// <summary>
    /// Single source of truth for all active skill, evolved skill, passive item, and Tag-In skill IDs.
    /// Eliminates raw magic strings across Domain and View layers and centralizes evolved-to-base mapping (0-GC).
    /// </summary>
    public static class SkillIds
    {
        // Base Active Skills (11)
        public const string Slash = "slash";
        public const string GroundStomp = "ground_stomp";
        public const string Whirlwind = "whirlwind";
        public const string Bow = "bow";
        public const string Glaive = "glaive";
        public const string ArrowRain = "arrow_rain";
        public const string Fireball = "fireball";
        public const string FrostNova = "frost_nova";
        public const string Blizzard = "blizzard";
        public const string ChainLightning = "chain_lightning";
        public const string Orbital = "orbital";

        // Evolved Ultimate Skills (11)
        public const string BloodEater = "blood_eater";
        public const string Earthshaker = "earthshaker";
        public const string TempestWhirlwind = "tempest_whirlwind";
        public const string StormBow = "storm_bow";
        public const string PhantomGlaive = "phantom_glaive";
        public const string StellarRain = "stellar_rain";
        public const string MeteorStrike = "meteor_strike";
        public const string BlizzardNova = "blizzard_nova";
        public const string GlacialCataclysm = "glacial_cataclysm";
        public const string GigastormLightning = "gigastorm_lightning";
        public const string SolarWheel = "solar_wheel";

        // Passive Items (9)
        public const string PassiveFang = "passive_fang";
        public const string PassiveFeather = "passive_feather";
        public const string PassiveRune = "passive_rune";
        public const string PassiveArmor = "passive_armor";
        public const string PassiveRing = "passive_ring";
        public const string PassiveHeart = "passive_heart";
        public const string PassiveIgnition = "passive_ignition";
        public const string PassiveOvercharge = "passive_overcharge";
        public const string PassiveCrit = "passive_crit";

        // Party Tag-In & Combo Ultimate Analytics IDs (4)
        public const string TagWizard = "tag_wizard";
        public const string TagWarrior = "tag_warrior";
        public const string TagRanger = "tag_ranger";
        public const string TrinityBurst = "trinity_burst";

        // Legacy / Auxiliary Analytics & Alias IDs
        public const string OrbitBladesLegacy = "orbit_blades";
        public const string PiercingArrowAlias = "piercing_arrow";
        public const string WindGlaiveAlias = "wind_glaive";
        public const string InfernoFireballAlias = "inferno_fireball";
        public const string GlaiveCatchAction = "glaive_catch";

        public static readonly string[] AllBaseSkillIds =
        {
            Slash, GroundStomp, Whirlwind,
            Bow, Glaive, ArrowRain,
            Fireball, FrostNova, Blizzard, ChainLightning,
            Orbital
        };

        public static readonly string[] AllEvolvedSkillIds =
        {
            BloodEater, Earthshaker, TempestWhirlwind,
            StormBow, PhantomGlaive, StellarRain,
            MeteorStrike, BlizzardNova, GlacialCataclysm, GigastormLightning,
            SolarWheel
        };

        public static readonly string[] AllPassiveIds =
        {
            PassiveFang, PassiveFeather, PassiveRune,
            PassiveArmor, PassiveRing, PassiveHeart,
            PassiveIgnition, PassiveOvercharge, PassiveCrit
        };

        /// <summary>
        /// Resolves the base skill ID for an evolved skill ID (zero-allocation, ordinal match).
        /// Returns false if the provided ID is not an evolved skill.
        /// </summary>
        public static bool TryGetBaseSkillId(string evolvedSkillId, out string baseSkillId)
        {
            if (string.IsNullOrEmpty(evolvedSkillId))
            {
                baseSkillId = null;
                return false;
            }

            switch (evolvedSkillId)
            {
                case BloodEater:
                    baseSkillId = Slash;
                    return true;
                case Earthshaker:
                    baseSkillId = GroundStomp;
                    return true;
                case TempestWhirlwind:
                    baseSkillId = Whirlwind;
                    return true;
                case StormBow:
                    baseSkillId = Bow;
                    return true;
                case PhantomGlaive:
                    baseSkillId = Glaive;
                    return true;
                case StellarRain:
                    baseSkillId = ArrowRain;
                    return true;
                case MeteorStrike:
                    baseSkillId = Fireball;
                    return true;
                case BlizzardNova:
                    baseSkillId = FrostNova;
                    return true;
                case GlacialCataclysm:
                    baseSkillId = Blizzard;
                    return true;
                case GigastormLightning:
                    baseSkillId = ChainLightning;
                    return true;
                case SolarWheel:
                    baseSkillId = Orbital;
                    return true;
                default:
                    baseSkillId = null;
                    return false;
            }
        }

        /// <summary>
        /// Returns the base skill ID if skillId is an evolved skill; otherwise returns skillId unchanged.
        /// </summary>
        public static string ResolveBaseSkillId(string skillId)
        {
            return TryGetBaseSkillId(skillId, out string baseId) ? baseId : skillId;
        }

        /// <summary>
        /// Returns true if the given skill ID represents an evolved ultimate skill.
        /// </summary>
        public static bool IsEvolvedSkill(string skillId)
        {
            return TryGetBaseSkillId(skillId, out _);
        }
    }
}
