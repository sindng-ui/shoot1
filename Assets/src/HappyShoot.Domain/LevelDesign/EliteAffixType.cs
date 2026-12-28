namespace HappyShoot.Domain.LevelDesign
{
    /// <summary>
    /// Tactical affix modifiers applied to periodic Elite monsters to break combat monotony
    /// and synergize with Rule-Breaker events (e.g. Barrage elites fuel Mirror Reflector!).
    /// </summary>
    public enum EliteAffixType
    {
        None = 0,
        Molten = 1,
        Splitter = 2,
        Barrage = 3,
        Gilded = 4,
        Aegis = 5,
        PhaseBlink = 6
    }

    public readonly struct EliteAffixProfile
    {
        public const int TotalAffixCount = 6;

        public readonly EliteAffixType Type;
        public readonly string KoreanPrefix;
        public readonly float HpMultiplier;
        public readonly float SpeedMultiplier;
        public readonly float ScaleMultiplier;
        public readonly float ExpMultiplier;
        public readonly float GoldMultiplier;

        public EliteAffixProfile(
            EliteAffixType type,
            string koreanPrefix,
            float hpMultiplier,
            float speedMultiplier,
            float scaleMultiplier,
            float expMultiplier,
            float goldMultiplier)
        {
            Type = type;
            KoreanPrefix = koreanPrefix;
            HpMultiplier = hpMultiplier;
            SpeedMultiplier = speedMultiplier;
            ScaleMultiplier = scaleMultiplier;
            ExpMultiplier = expMultiplier;
            GoldMultiplier = goldMultiplier;
        }

        public static EliteAffixProfile Get(EliteAffixType type)
        {
            switch (type)
            {
                case EliteAffixType.Molten:
                    return new EliteAffixProfile(type, "[화염고리]", 4.2f, 1.05f, 1.38f, 4.0f, 5.0f);
                case EliteAffixType.Splitter:
                    return new EliteAffixProfile(type, "[분열체]", 3.6f, 1.10f, 1.35f, 3.5f, 4.5f);
                case EliteAffixType.Barrage:
                    return new EliteAffixProfile(type, "[탄막사수]", 3.8f, 0.95f, 1.34f, 4.0f, 5.0f);
                case EliteAffixType.Gilded:
                    return new EliteAffixProfile(type, "[황금수송자]", 3.2f, 1.22f, 1.30f, 3.0f, 12.0f);
                case EliteAffixType.Aegis:
                    return new EliteAffixProfile(type, "[수호막]", 3.4f, 1.02f, 1.36f, 4.0f, 5.5f);
                case EliteAffixType.PhaseBlink:
                    return new EliteAffixProfile(type, "[점멸]", 3.5f, 1.15f, 1.32f, 4.0f, 5.5f);
                default:
                    return new EliteAffixProfile(EliteAffixType.None, string.Empty, 1.0f, 1.0f, 1.0f, 1.0f, 1.0f);
            }
        }

        public static EliteAffixType RollFromIndex(int zeroBasedIndex)
        {
            int wrapped = ((zeroBasedIndex % TotalAffixCount) + TotalAffixCount) % TotalAffixCount;
            return (EliteAffixType)(wrapped + 1);
        }
    }
}
