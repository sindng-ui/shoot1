using HappyShoot.Domain.Combat;

namespace HappyShoot.Domain.Entities
{
    public readonly struct BossVariantSpec
    {
        public readonly BossVariantId VariantId;
        public readonly MonsterType ChassisType;
        public readonly string DisplayName;
        public readonly string DisplayNameKo;
        public readonly float BaseMaxHealth;
        public readonly float BaseMoveSpeed;
        public readonly float BaseDamage;
        public readonly float Radius;
        public readonly int ExpValue;
        public readonly int GoldValue;
        public readonly float VisualScaleMultiplier;
        public readonly float TintR;
        public readonly float TintG;
        public readonly float TintB;

        public BossVariantSpec(
            BossVariantId variantId,
            MonsterType chassisType,
            string displayName,
            string displayNameKo,
            float baseMaxHealth,
            float baseMoveSpeed,
            float baseDamage,
            float radius,
            int expValue,
            int goldValue,
            float visualScaleMultiplier,
            float tintR,
            float tintG,
            float tintB)
        {
            VariantId = variantId;
            ChassisType = chassisType;
            DisplayName = displayName;
            DisplayNameKo = displayNameKo;
            BaseMaxHealth = baseMaxHealth;
            BaseMoveSpeed = baseMoveSpeed;
            BaseDamage = baseDamage;
            Radius = radius;
            ExpValue = expValue;
            GoldValue = goldValue;
            VisualScaleMultiplier = visualScaleMultiplier;
            TintR = tintR;
            TintG = tintG;
            TintB = tintB;
        }
    }

    /// <summary>
    /// OCP data-driven catalog for named Mid-Boss / Variant Boss encounters layered on top
    /// of existing 29-species MonsterType chassis rigs (zero breaking changes to 29-species snapshots).
    /// </summary>
    public static class BossEncounterCatalog
    {
        public const int VariantCount = 3;

        private static readonly BossVariantSpec[] _variants =
        {
            new BossVariantSpec(
                BossVariantId.None, MonsterType.Boss, "Boss", "보스",
                1200f, 2.0f, 25f, 1.0f, 40, 100, 1.0f, 1f, 1f, 1f),
            new BossVariantSpec(
                BossVariantId.MagmaColossus, MonsterType.ObsidianGolem, "Magma Colossus", "마그마 콜로서스",
                baseMaxHealth: 24000f, baseMoveSpeed: 1.65f, baseDamage: 54f, radius: 1.25f,
                expValue: 600, goldValue: 1600, visualScaleMultiplier: 1.45f,
                tintR: 1.00f, tintG: 0.72f, tintB: 0.36f),
            new BossVariantSpec(
                BossVariantId.VoidExecutor, MonsterType.AbyssalKnight, "Void Executor", "공허 집행관",
                baseMaxHealth: 36000f, baseMoveSpeed: 2.10f, baseDamage: 68f, radius: 1.22f,
                expValue: 950, goldValue: 2600, visualScaleMultiplier: 1.42f,
                tintR: 0.86f, tintG: 0.62f, tintB: 1.00f)
        };

        public static ref readonly BossVariantSpec GetVariant(BossVariantId variantId)
        {
            int idx = (int)variantId;
            if ((uint)idx >= (uint)_variants.Length)
            {
                return ref _variants[0];
            }
            return ref _variants[idx];
        }
    }
}
