using HappyShoot.Domain.Combat;
using HappyShoot.Domain.Spatial;

namespace HappyShoot.Domain.Events
{
    /// <summary>
    /// Categorizes the damage source to allow distinct audio and visual responses per skill and dot effect.
    /// </summary>
    public enum DamageType
    {
        Default,      // Melee punch/slash/stomp
        Arrow,        // Pierce Arrow, Storm Bow (crisp sharp pierce thwip)
        WindGlaive,   // Wind Glaive, Phantom Glaive (razor whirlwind slice)
        StellarRain,  // Stellar Rain, Arrow Rain (ethereal crystal drops)
        Fireball,     // Fireball, Inferno Fireball (fiery boom)
        BurnDot,      // Fire burn tick (sizzling crackle)
        ShockDot,     // Lightning shock tick (zapping electric spark)
        Ice,          // Frost Nova, Blizzard Nova (crisp ice shatter)
        Lightning,    // Chain Lightning, Gigastorm direct strike (electric zap)
        ReactionMelt,         // Fire + Ice Melt combo reaction
        ReactionOverload,     // Fire + Lightning Overload explosion combo
        ReactionSuperconduct  // Ice + Lightning Superconduct cryo-arc combo
    }

    public readonly struct MonsterDamagedEvent : IDomainEvent
    {
        public readonly int MonsterId;
        public readonly float Damage;
        public readonly float RemainingHealth;
        public readonly float MaxHealth;
        public readonly Vector2D Position;
        public readonly bool IsCritical;
        public readonly DamageType DamageType;
        public readonly Vector2D HitDirection;
        public readonly bool WasBlockedByShield;
        public readonly bool IsPoiseBreak;
        public readonly bool IsKillingBlow;
        public readonly HitWeightTier WeightTier;

        public MonsterDamagedEvent(
            int monsterId,
            float damage,
            float remainingHealth,
            float maxHealth,
            Vector2D position,
            bool isCritical = false,
            DamageType damageType = DamageType.Default,
            Vector2D hitDirection = default,
            bool wasBlockedByShield = false,
            bool isPoiseBreak = false,
            bool isKillingBlow = false,
            HitWeightTier weightTier = HitWeightTier.Light)
        {
            MonsterId = monsterId;
            Damage = damage;
            RemainingHealth = remainingHealth;
            MaxHealth = maxHealth;
            Position = position;
            IsCritical = isCritical;
            DamageType = damageType;
            HitDirection = hitDirection;
            WasBlockedByShield = wasBlockedByShield;
            IsPoiseBreak = isPoiseBreak;
            IsKillingBlow = isKillingBlow;
            WeightTier = weightTier;
        }
    }

    public readonly struct MonsterDiedEvent : IDomainEvent
    {
        public readonly int MonsterId;
        public readonly Vector2D Position;
        public readonly int ExpValue;
        public readonly int GoldValue;
        public readonly Entities.MonsterType MonsterType;
        public readonly bool IsBoss;
        public readonly bool WasBurning;
        public readonly bool WasChilled;
        public readonly bool WasShocked;
        public readonly Vector2D DeathImpulseDir;
        public readonly bool WasCriticalKill;
        public readonly bool IsElite;

        public MonsterDiedEvent(
            int monsterId,
            Vector2D position,
            int expValue,
            int goldValue,
            Entities.MonsterType monsterType = Entities.MonsterType.Slime,
            bool isBoss = false,
            bool wasBurning = false,
            bool wasChilled = false,
            bool wasShocked = false,
            Vector2D deathImpulseDir = default,
            bool wasCriticalKill = false,
            bool isElite = false)
        {
            MonsterId = monsterId;
            Position = position;
            ExpValue = expValue;
            GoldValue = goldValue;
            MonsterType = monsterType;
            IsBoss = isBoss;
            WasBurning = wasBurning;
            WasChilled = wasChilled;
            WasShocked = wasShocked;
            DeathImpulseDir = deathImpulseDir;
            WasCriticalKill = wasCriticalKill;
            IsElite = isElite;
        }
    }

    public readonly struct MonsterThawedEvent : IDomainEvent
    {
        public readonly int MonsterId;
        public readonly Vector2D Position;

        public MonsterThawedEvent(int monsterId, Vector2D position)
        {
            MonsterId = monsterId;
            Position = position;
        }
    }

    public enum MonsterHazardKind
    {
        PoisonPuddle = 0,
        MagmaEmber = 1,
        SummonCircle = 2
    }

    public readonly struct MonsterHazardZoneSpawnedEvent : IDomainEvent
    {
        public readonly MonsterHazardKind Kind;
        public readonly Vector2D Position;
        public readonly float Radius;
        public readonly float Duration;
        public readonly float DamagePerTick;
        public readonly int SourceMonsterId;

        public MonsterHazardZoneSpawnedEvent(
            MonsterHazardKind kind,
            Vector2D position,
            float radius,
            float duration,
            float damagePerTick,
            int sourceMonsterId)
        {
            Kind = kind;
            Position = position;
            Radius = radius;
            Duration = duration;
            DamagePerTick = damagePerTick;
            SourceMonsterId = sourceMonsterId;
        }
    }

    public readonly struct MonsterBlinkEvent : IDomainEvent
    {
        public readonly int MonsterId;
        public readonly Vector2D FromPosition;
        public readonly Vector2D ToPosition;
        public readonly Entities.MonsterType MonsterType;

        public MonsterBlinkEvent(int monsterId, Vector2D fromPosition, Vector2D toPosition, Entities.MonsterType monsterType)
        {
            MonsterId = monsterId;
            FromPosition = fromPosition;
            ToPosition = toPosition;
            MonsterType = monsterType;
        }
    }

    public readonly struct MonsterDeathShardBurstEvent : IDomainEvent
    {
        public readonly Vector2D Position;
        public readonly Entities.MonsterType MonsterType;
        public readonly int ShardCount;
        public readonly float Damage;
        public readonly float Speed;

        public MonsterDeathShardBurstEvent(Vector2D position, Entities.MonsterType monsterType, int shardCount, float damage, float speed)
        {
            Position = position;
            MonsterType = monsterType;
            ShardCount = shardCount;
            Damage = damage;
            Speed = speed;
        }
    }

    public readonly struct MonsterSummonRequestedEvent : IDomainEvent
    {
        public readonly int SummonerId;
        public readonly Vector2D Position;
        public readonly Entities.MonsterType SummonType;
        public readonly int Count;

        public MonsterSummonRequestedEvent(int summonerId, Vector2D position, Entities.MonsterType summonType, int count)
        {
            SummonerId = summonerId;
            Position = position;
            SummonType = summonType;
            Count = count;
        }
    }

    /// <summary>
    /// Bonus A: Published when player Freeze / Poise Break cancels a Charger dash or Summoner circle windup.
    /// </summary>
    public readonly struct MonsterActionInterruptedEvent : IDomainEvent
    {
        public readonly int MonsterId;
        public readonly Vector2D Position;
        public readonly Entities.MonsterType MonsterType;
        public readonly float FeverBonusCharge;

        public MonsterActionInterruptedEvent(int monsterId, Vector2D position, Entities.MonsterType monsterType, float feverBonusCharge)
        {
            MonsterId = monsterId;
            Position = position;
            MonsterType = monsterType;
            FeverBonusCharge = feverBonusCharge;
        }
    }

    public readonly struct SquadFormationSpawnedEvent : IDomainEvent
    {
        public readonly int SquadId;
        public readonly int FormationKind;
        public readonly Vector2D CenterPosition;
        public readonly int MemberCount;
        public readonly string BannerTitle;

        public SquadFormationSpawnedEvent(int squadId, int formationKind, Vector2D centerPosition, int memberCount, string bannerTitle)
        {
            SquadId = squadId;
            FormationKind = formationKind;
            CenterPosition = centerPosition;
            MemberCount = memberCount;
            BannerTitle = bannerTitle ?? "";
        }
    }

    /// <summary>
    /// Bonus B: Published when killing a tactical squad captain applies Vulnerability to surviving squadmates.
    /// </summary>
    public readonly struct SquadCaptainBrokenEvent : IDomainEvent
    {
        public readonly int SquadId;
        public readonly Vector2D CaptainPosition;
        public readonly int WeakenedMembersCount;

        public SquadCaptainBrokenEvent(int squadId, Vector2D captainPosition, int weakenedMembersCount)
        {
            SquadId = squadId;
            CaptainPosition = captainPosition;
            WeakenedMembersCount = weakenedMembersCount;
        }
    }
}
