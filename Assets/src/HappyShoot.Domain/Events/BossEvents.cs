using HappyShoot.Domain.Combat;
using HappyShoot.Domain.Progression;
using HappyShoot.Domain.Spatial;

namespace HappyShoot.Domain.Events
{
    public readonly struct BossSpawnedEvent : IDomainEvent
    {
        public readonly int BossId;
        public readonly string BossName;
        public readonly float MaxHealth;
        public readonly Vector2D Position;

        public BossSpawnedEvent(int bossId, string bossName, float maxHealth, Vector2D position)
        {
            BossId = bossId;
            BossName = bossName;
            MaxHealth = maxHealth;
            Position = position;
        }
    }

    public readonly struct BossHealthUpdatedEvent : IDomainEvent
    {
        public readonly int BossId;
        public readonly float CurrentHealth;
        public readonly float MaxHealth;

        public BossHealthUpdatedEvent(int bossId, float currentHealth, float maxHealth)
        {
            BossId = bossId;
            CurrentHealth = currentHealth;
            MaxHealth = maxHealth;
        }
    }

    public readonly struct BossDiedEvent : IDomainEvent
    {
        public readonly int BossId;
        public readonly string BossName;
        public readonly Vector2D Position;
        public readonly int GoldReward;
        public readonly bool WasGroggy;
        public readonly BossVariantId Variant;

        public BossDiedEvent(
            int bossId,
            string bossName,
            Vector2D position,
            int goldReward,
            bool wasGroggy = false,
            BossVariantId variant = BossVariantId.None)
        {
            BossId = bossId;
            BossName = bossName;
            Position = position;
            GoldReward = goldReward;
            WasGroggy = wasGroggy;
            Variant = variant;
        }
    }

    public readonly struct BossPhaseTransitionedEvent : IDomainEvent
    {
        public readonly int BossId;
        public readonly string BossName;
        public readonly BossCombatPhase PreviousPhase;
        public readonly BossCombatPhase NewPhase;
        public readonly float HealthRatio;
        public readonly Vector2D Position;

        public BossPhaseTransitionedEvent(
            int bossId,
            string bossName,
            BossCombatPhase previousPhase,
            BossCombatPhase newPhase,
            float healthRatio,
            Vector2D position)
        {
            BossId = bossId;
            BossName = bossName;
            PreviousPhase = previousPhase;
            NewPhase = newPhase;
            HealthRatio = healthRatio;
            Position = position;
        }
    }

    public readonly struct BossPhaseBreatherPulseEvent : IDomainEvent
    {
        public readonly int BossId;
        public readonly Vector2D BossPosition;
        public readonly float ClearRadius;
        public readonly BossCombatPhase NewPhase;

        public BossPhaseBreatherPulseEvent(int bossId, Vector2D bossPosition, float clearRadius, BossCombatPhase newPhase)
        {
            BossId = bossId;
            BossPosition = bossPosition;
            ClearRadius = clearRadius;
            NewPhase = newPhase;
        }
    }

    public readonly struct BossBreakUpdatedEvent : IDomainEvent
    {
        public readonly int BossId;
        public readonly float CurrentBreak;
        public readonly float MaxBreak;
        public readonly bool IsGroggy;
        public readonly float GroggyRemaining;

        public BossBreakUpdatedEvent(int bossId, float currentBreak, float maxBreak, bool isGroggy, float groggyRemaining)
        {
            BossId = bossId;
            CurrentBreak = currentBreak;
            MaxBreak = maxBreak;
            IsGroggy = isGroggy;
            GroggyRemaining = groggyRemaining;
        }
    }

    public readonly struct BossGroggyStateChangedEvent : IDomainEvent
    {
        public readonly int BossId;
        public readonly string BossName;
        public readonly bool IsGroggy;
        public readonly float DurationSeconds;
        public readonly float FeverBonusCharge;
        public readonly Vector2D Position;

        public BossGroggyStateChangedEvent(
            int bossId,
            string bossName,
            bool isGroggy,
            float durationSeconds,
            float feverBonusCharge,
            Vector2D position)
        {
            BossId = bossId;
            BossName = bossName;
            IsGroggy = isGroggy;
            DurationSeconds = durationSeconds;
            FeverBonusCharge = feverBonusCharge;
            Position = position;
        }
    }

    public readonly struct BossFinisherExecutedEvent : IDomainEvent
    {
        public readonly int BossId;
        public readonly string BossName;
        public readonly BossFinisherKind Kind;
        public readonly int BonusGemCount;
        public readonly GemType BonusGemType;
        public readonly float FeverRefundPercent;
        public readonly Vector2D Position;

        public BossFinisherExecutedEvent(
            int bossId,
            string bossName,
            BossFinisherKind kind,
            int bonusGemCount,
            GemType bonusGemType,
            float feverRefundPercent,
            Vector2D position)
        {
            BossId = bossId;
            BossName = bossName;
            Kind = kind;
            BonusGemCount = bonusGemCount;
            BonusGemType = bonusGemType;
            FeverRefundPercent = feverRefundPercent;
            Position = position;
        }
    }
}
