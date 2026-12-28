using HappyShoot.Domain.Combat;

namespace HappyShoot.Domain.Entities
{
    public enum MonsterMovementArchetype
    {
        DirectChase = 0,
        SmoothSteer = 1,
        RangedKite = 2
    }

    /// <summary>
    /// 8 tactical ecosystem roles classifying all 29 monster species for squad composition &amp; counterplay.
    /// </summary>
    public enum MonsterTacticalRole
    {
        Swarmer = 0,
        Charger = 1,
        Bruiser = 2,
        Ranged = 3,
        AreaDenier = 4,
        Summoner = 5,
        Siege = 6,
        Boss = 7
    }

    /// <summary>
    /// Data-driven special tactical behavior executed by MonsterEntity.TacticalBehavior (0-GC, zero MonsterType switches).
    /// </summary>
    public enum MonsterSpecialBehaviorKind
    {
        None = 0,
        ChargerDash = 1,
        PhaseBlink = 2,
        EvasiveBlink = 3,
        PoisonTrailDenier = 4,
        MagmaEmberDeath = 5,
        ObsidianShardBurst = 6,
        NecroSummoner = 7,
        AbyssalGuard = 8
    }

    public enum MonsterRangedProjectileKind
    {
        None = 0,
        Bone = 1,
        DarkSlash = 2,
        SoulOrb = 3,
        BossFlame = 4,
        MortarShell = 5
    }

    public enum RangedTuningBinding
    {
        None = 0,
        Skeleton = 1,
        DarkKnight = 2
    }

    /// <summary>
    /// Immutable ranged attack specification for data-driven projectile dispatch (0-GC).
    /// </summary>
    public readonly struct RangedAttackProfile
    {
        public static readonly RangedAttackProfile None = default;

        public readonly MonsterRangedProjectileKind ProjectileKind;
        public readonly float ProjectileSpeed;
        public readonly float FixedProjectileDamage;
        public readonly float ContactDamageMultiplier;
        public readonly int BurstCount;
        public readonly float SpreadStepRadians;
        public readonly bool TargetCoreFirst;
        public readonly bool BypassNonBossBudget;
        public readonly float MaxFireDistance;
        public readonly RangedTuningBinding TuningBinding;

        public RangedAttackProfile(
            MonsterRangedProjectileKind projectileKind,
            float projectileSpeed,
            float fixedProjectileDamage,
            float contactDamageMultiplier,
            int burstCount = 1,
            float spreadStepRadians = 0f,
            bool targetCoreFirst = false,
            bool bypassNonBossBudget = false,
            float maxFireDistance = 11.5f,
            RangedTuningBinding tuningBinding = RangedTuningBinding.None)
        {
            ProjectileKind = projectileKind;
            ProjectileSpeed = projectileSpeed;
            FixedProjectileDamage = fixedProjectileDamage;
            ContactDamageMultiplier = contactDamageMultiplier;
            BurstCount = burstCount < 1 ? 1 : burstCount;
            SpreadStepRadians = spreadStepRadians;
            TargetCoreFirst = targetCoreFirst;
            BypassNonBossBudget = bypassNonBossBudget;
            MaxFireDistance = maxFireDistance;
            TuningBinding = tuningBinding;
        }
    }

    /// <summary>
    /// Immutable Single Source of Truth behavioral & stat specification for each MonsterType archetype.
    /// Eliminates repetitive MonsterType switches across AI, Physics/Poise, Motion, Ranged Dispatch, and Spawning.
    /// </summary>
    public readonly struct MonsterArchetypeSpec
    {
        public readonly MonsterType Type;
        public readonly string DefaultName;
        public readonly MonsterDefinition BaseDefinition;
        public readonly MonsterDefinition NullConfigDefinition;
        public readonly MonsterMovementArchetype MovementArchetype;
        public readonly MonsterMotionArchetype MotionArchetype;
        public readonly RangedAttackProfile RangedProfile;
        public readonly MonsterTargetType DefaultTargetType;
        public readonly bool IsBoss;
        public readonly bool IsEliteTier;
        public readonly bool HasFrontalShield;
        public readonly bool IsSuicideBomber;
        public readonly float CoreDamageMultiplier;
        public readonly float WeightResistance;
        public readonly float MaxPoise;
        public readonly MonsterTacticalRole TacticalRole;
        public readonly MonsterSpecialBehaviorKind SpecialBehavior;

        public bool IsRanged => BaseDefinition.IsRanged;
        public float Radius => BaseDefinition.Radius;
        public float PreferredDistance => BaseDefinition.PreferredDistance;
        public float AttackInterval => BaseDefinition.AttackInterval;

        public MonsterArchetypeSpec(
            MonsterDefinition baseDefinition,
            MonsterDefinition nullConfigDefinition,
            MonsterMovementArchetype movementArchetype,
            MonsterMotionArchetype motionArchetype,
            RangedAttackProfile rangedProfile,
            bool isBoss,
            bool isEliteTier,
            float weightResistance,
            float maxPoise,
            bool hasFrontalShield = false,
            bool isSuicideBomber = false,
            float coreDamageMultiplier = 1.0f,
            MonsterTacticalRole tacticalRole = MonsterTacticalRole.Swarmer,
            MonsterSpecialBehaviorKind specialBehavior = MonsterSpecialBehaviorKind.None)
        {
            Type = baseDefinition.Type;
            DefaultName = baseDefinition.Name;
            BaseDefinition = baseDefinition;
            NullConfigDefinition = nullConfigDefinition ?? baseDefinition;
            MovementArchetype = movementArchetype;
            MotionArchetype = motionArchetype;
            RangedProfile = rangedProfile;
            DefaultTargetType = baseDefinition.DefaultTargetType;
            IsBoss = isBoss;
            IsEliteTier = isEliteTier;
            HasFrontalShield = hasFrontalShield;
            IsSuicideBomber = isSuicideBomber;
            CoreDamageMultiplier = coreDamageMultiplier;
            WeightResistance = weightResistance;
            MaxPoise = maxPoise;
            TacticalRole = isBoss ? MonsterTacticalRole.Boss : tacticalRole;
            SpecialBehavior = specialBehavior;
        }
    }
}
