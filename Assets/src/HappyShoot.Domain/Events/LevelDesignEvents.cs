using HappyShoot.Domain.Combat;
using HappyShoot.Domain.LevelDesign;
using HappyShoot.Domain.Spatial;

namespace HappyShoot.Domain.Events
{
    public readonly struct WaveTensionPhaseChangedEvent : IDomainEvent
    {
        public readonly WaveTensionPhase PreviousPhase;
        public readonly WaveTensionPhase NewPhase;
        public readonly float SpawnRateMultiplier;

        public WaveTensionPhaseChangedEvent(WaveTensionPhase previousPhase, WaveTensionPhase newPhase, float spawnRateMultiplier)
        {
            PreviousPhase = previousPhase;
            NewPhase = newPhase;
            SpawnRateMultiplier = spawnRateMultiplier;
        }
    }

    public readonly struct RuleBreakerOrbSpawnedEvent : IDomainEvent
    {
        public readonly int OrbId;
        public readonly BattleRuleBreakerType EventType;
        public readonly Vector2D Position;

        public RuleBreakerOrbSpawnedEvent(int orbId, BattleRuleBreakerType eventType, Vector2D position)
        {
            OrbId = orbId;
            EventType = eventType;
            Position = position;
        }
    }

    public readonly struct RuleBreakerActivatedEvent : IDomainEvent
    {
        public readonly BattleRuleBreakerType EventType;
        public readonly Vector2D Position;
        public readonly float DurationSeconds;

        public RuleBreakerActivatedEvent(BattleRuleBreakerType eventType, Vector2D position, float durationSeconds)
        {
            EventType = eventType;
            Position = position;
            DurationSeconds = durationSeconds;
        }
    }

    public readonly struct ProjectileReflectedEvent : IDomainEvent
    {
        public readonly Vector2D Position;
        public readonly float ReflectedDamage;
        public readonly EnemyProjectileKind Kind;

        public ProjectileReflectedEvent(Vector2D position, float reflectedDamage, EnemyProjectileKind kind)
        {
            Position = position;
            ReflectedDamage = reflectedDamage;
            Kind = kind;
        }
    }

    public readonly struct ChronoBurstDetonatedEvent : IDomainEvent
    {
        public readonly int AffectedMonsters;
        public readonly float TotalBurstDamage;

        public ChronoBurstDetonatedEvent(int affectedMonsters, float totalBurstDamage)
        {
            AffectedMonsters = affectedMonsters;
            TotalBurstDamage = totalBurstDamage;
        }
    }

    public readonly struct TreasureGoblinEvent : IDomainEvent
    {
        public readonly bool IsDefeated;
        public readonly bool IsEscaped;
        public readonly Vector2D Position;
        public readonly int BonusGold;

        public TreasureGoblinEvent(bool isDefeated, bool isEscaped, Vector2D position, int bonusGold)
        {
            IsDefeated = isDefeated;
            IsEscaped = isEscaped;
            Position = position;
            BonusGold = bonusGold;
        }
    }

    public readonly struct CursedShrineEvent : IDomainEvent
    {
        public readonly bool IsAccepted;
        public readonly bool IsCompleted;
        public readonly Vector2D Position;
        public readonly int ElitesRemaining;

        public CursedShrineEvent(bool isAccepted, bool isCompleted, Vector2D position, int elitesRemaining)
        {
            IsAccepted = isAccepted;
            IsCompleted = isCompleted;
            Position = position;
            ElitesRemaining = elitesRemaining;
        }
    }

    public readonly struct FeverStateChangedEvent : IDomainEvent
    {
        public readonly bool IsActive;
        public readonly float NormalizedCharge;
        public readonly float RemainingDuration;

        public FeverStateChangedEvent(bool isActive, float normalizedCharge, float remainingDuration)
        {
            IsActive = isActive;
            NormalizedCharge = normalizedCharge;
            RemainingDuration = remainingDuration;
        }
    }

    public readonly struct WeatherEventChangedEvent : IDomainEvent
    {
        public readonly BattleWeatherType WeatherType;
        public readonly float DurationSeconds;

        public WeatherEventChangedEvent(BattleWeatherType weatherType, float durationSeconds)
        {
            WeatherType = weatherType;
            DurationSeconds = durationSeconds;
        }
    }

    public readonly struct RelicAcquiredEvent : IDomainEvent
    {
        public readonly string RelicId;
        public readonly string DisplayName;
        public readonly int EquippedCount;

        public RelicAcquiredEvent(string relicId, string displayName, int equippedCount)
        {
            RelicId = relicId;
            DisplayName = displayName;
            EquippedCount = equippedCount;
        }
    }

    public readonly struct BountyCompletedEvent : IDomainEvent
    {
        public readonly string BountyId;
        public readonly string Title;
        public readonly int GoldReward;
        public readonly int GemReward;

        public BountyCompletedEvent(string bountyId, string title, int goldReward, int gemReward)
        {
            BountyId = bountyId;
            Title = title;
            GoldReward = goldReward;
            GemReward = gemReward;
        }
    }
}
