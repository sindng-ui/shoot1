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

    /// <summary>
    /// Event fired when the Arcane Core energy gauge changes (e.g. from killing enemies nearby).
    /// </summary>
    public readonly struct ArcaneCoreEnergyChangedEvent : IDomainEvent
    {
        public ArcaneCoreEntity Core { get; }
        public float CurrentEnergy { get; }
        public float MaxEnergy { get; }

        public ArcaneCoreEnergyChangedEvent(ArcaneCoreEntity core, float currentEnergy, float maxEnergy)
        {
            Core = core;
            CurrentEnergy = currentEnergy;
            MaxEnergy = maxEnergy;
        }
    }

    /// <summary>
    /// Event fired when the Arcane Core releases a cataclysmic full-screen Supernova blast.
    /// Deals massive damage and knocks back all nearby enemies.
    /// </summary>
    public readonly struct ArcaneCoreSupernovaEvent : IDomainEvent
    {
        public ArcaneCoreEntity Core { get; }
        public HappyShoot.Domain.Spatial.Vector2D Center { get; }
        public float Radius { get; }
        public float Damage { get; }

        public ArcaneCoreSupernovaEvent(ArcaneCoreEntity core, HappyShoot.Domain.Spatial.Vector2D center, float radius, float damage)
        {
            Core = core;
            Center = center;
            Radius = radius;
            Damage = damage;
        }
    }
}
