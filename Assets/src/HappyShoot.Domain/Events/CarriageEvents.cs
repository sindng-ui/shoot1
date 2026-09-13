using HappyShoot.Domain.Spatial;

namespace HappyShoot.Domain.Events
{
    /// <summary>
    /// Event fired when the Dimensional Carriage takes damage during Act 2 Step 5 Escape sequence.
    /// </summary>
    public readonly struct CarriageDamagedEvent : IDomainEvent
    {
        public readonly float CurrentHealth;
        public readonly float MaxHealth;
        public readonly float Damage;
        public readonly Vector2D Position;

        public CarriageDamagedEvent(float currentHealth, float maxHealth, float damage, Vector2D position)
        {
            CurrentHealth = currentHealth;
            MaxHealth = maxHealth;
            Damage = damage;
            Position = position;
        }
    }

    /// <summary>
    /// Event fired when the Dimensional Carriage is destroyed (Game Over).
    /// </summary>
    public readonly struct CarriageDestroyedEvent : IDomainEvent
    {
        public readonly Vector2D Position;

        public CarriageDestroyedEvent(Vector2D position)
        {
            Position = position;
        }
    }

    /// <summary>
    /// Event fired when the Carriage progress updates (0.0 to 1.0).
    /// </summary>
    public readonly struct CarriageProgressUpdatedEvent : IDomainEvent
    {
        public readonly float Progress;
        public readonly float RemainingTime;

        public CarriageProgressUpdatedEvent(float progress, float remainingTime)
        {
            Progress = progress;
            RemainingTime = remainingTime;
        }
    }

    /// <summary>
    /// Event fired when the Carriage successfully enters the dimension portal (Act 2 Victory).
    /// </summary>
    public readonly struct CarriageEscapedEvent : IDomainEvent
    {
        public readonly Vector2D Position;

        public CarriageEscapedEvent(Vector2D position)
        {
            Position = position;
        }
    }
}
