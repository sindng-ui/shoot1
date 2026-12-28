namespace HappyShoot.Domain.LevelDesign
{
    public enum RelicRarity
    {
        Standard = 0,
        Legendary = 1
    }

    public sealed class RelicDefinition
    {
        public string Id { get; }
        public string DisplayName { get; }
        public string Description { get; }
        public string UnlockHint { get; }
        public bool IsStarter { get; }
        public RelicRarity Rarity { get; }

        public RelicDefinition(
            string id,
            string displayName,
            string description,
            string unlockHint,
            bool isStarter,
            RelicRarity rarity = RelicRarity.Standard)
        {
            Id = id;
            DisplayName = displayName;
            Description = description;
            UnlockHint = unlockHint;
            IsStarter = isStarter;
            Rarity = rarity;
        }
    }

    public static class RelicIds
    {
        // 4 Starters
        public const string FlameDashBoots = "flame_dash_boots";
        public const string PrismCounterCharm = "prism_counter_charm";
        public const string BerserkerHeart = "berserker_heart";
        public const string VolatileCorpses = "volatile_corpses";

        // 8 Original Unlockables
        public const string ChronoPocketwatch = "chrono_pocketwatch";
        public const string VampiricChalice = "vampiric_chalice";
        public const string FeverCatalyst = "fever_catalyst";
        public const string GreedyCrown = "greedy_crown";
        public const string MirrorCrown = "mirror_crown";
        public const string TitanSlayerSigil = "titan_slayer_sigil";
        public const string ShrinePactSeal = "shrine_pact_seal";
        public const string VoidEchoPrism = "void_echo_prism";

        // 6 Phase 19 New Unlockables (Total 18 Relics)
        public const string ElementalConduit = "elemental_conduit";
        public const string TagResonanceBell = "tag_resonance_bell";
        public const string ShatterCoreRing = "shatter_core_ring";
        public const string PhoenixEmberFeather = "phoenix_ember_feather";
        public const string ArcaneOverclockCoil = "arcane_overclock_coil";
        public const string CalamitySovereignCrown = "calamity_sovereign_crown";

        public static readonly string[] StarterIds =
        {
            FlameDashBoots,
            PrismCounterCharm,
            BerserkerHeart,
            VolatileCorpses
        };
    }
}
