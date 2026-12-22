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
}
