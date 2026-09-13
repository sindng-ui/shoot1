using HappyShoot.Domain.Entities;

namespace HappyShoot.Domain.Events
{
    /// <summary>
    /// Event fired when the Arcane Core (Bastion Crystal) takes damage.
    /// </summary>
    public readonly struct ArcaneCoreDamagedEvent : IDomainEvent
    {
        public ArcaneCoreEntity Core { get; }
        public float DamageTaken { get; }
        public float CurrentHealth { get; }
        public float MaxHealth { get; }

        public ArcaneCoreDamagedEvent(ArcaneCoreEntity core, float damageTaken, float currentHealth, float maxHealth)
        {
            Core = core;
            DamageTaken = damageTaken;
            CurrentHealth = currentHealth;
            MaxHealth = maxHealth;
        }
    }

    /// <summary>
    /// Event fired when the Arcane Core is completely shattered and destroyed.
    /// Triggers Bastion Defeat condition.
    /// </summary>
    public readonly struct ArcaneCoreDestroyedEvent : IDomainEvent
    {
        public ArcaneCoreEntity Core { get; }

        public ArcaneCoreDestroyedEvent(ArcaneCoreEntity core)
        {
            Core = core;
        }
    }

    /// <summary>
    /// Event fired when the Arcane Core recovers health through repairs or mana fragments.
    /// </summary>
    public readonly struct ArcaneCoreHealedEvent : IDomainEvent
    {
        public ArcaneCoreEntity Core { get; }
        public float HealAmount { get; }
        public float CurrentHealth { get; }
        public float MaxHealth { get; }

        public ArcaneCoreHealedEvent(ArcaneCoreEntity core, float healAmount, float currentHealth, float maxHealth)
        {
            Core = core;
            HealAmount = healAmount;
            CurrentHealth = currentHealth;
            MaxHealth = maxHealth;
        }
    }
}
