using System;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.Spatial;

namespace HappyShoot.Domain.Entities
{
    /// <summary>
    /// Pure C# domain entity representing the Arcane Core (Bastion Magic Crystal) in Act 2.
    /// Acts as the central objective that the player and companions must defend.
    /// Emits guardian aura buffs to allies within its radius and triggers defeat when shattered.
    /// </summary>
    public class ArcaneCoreEntity : ISpatialEntity
    {
        public const int CoreEntityId = -999;
        public const float DefaultMaxHealth = 2500f;
        public const float DefaultDefenseArmor = 15f;
        public const float DefaultAuraRadius = 5.0f;
        public const float InvincibilityDuration = 0.15f;

        // ISpatialEntity implementation
        public int Id => CoreEntityId;
        public Vector2D Position { get; private set; }
        public float Radius { get; set; } = 1.5f;
        public bool IsActive => !IsDestroyed;

        // Core stats
        public float MaxHealth { get; private set; }
        public float CurrentHealth { get; private set; }
        public float DefenseArmor { get; private set; }
        public float AuraRadius { get; private set; }
        public bool IsDestroyed => CurrentHealth <= 0f;
        public bool IsDead => IsDestroyed;

        // Aura Buff Multipliers for Allies
        public float AuraDamageBuffMultiplier => 1.20f;  // +20% Attack Power
        public float AuraSpeedBuffMultiplier => 1.15f;   // +15% Movement Speed
        public float AuraHealthRegenPerSecond => 5.0f;   // +5 HP/s Regen

        // Supernova Energy Gauge (0.0f ~ 1.0f)
        public const float MaxEnergy = 1.0f;
        public float CoreEnergy { get; private set; }
        public bool IsSupernovaReady => CoreEnergy >= MaxEnergy;

        private readonly EventBus _eventBus;
        private float _invincibilityTimer;

        public ArcaneCoreEntity(
            Vector2D startPosition,
            float maxHealth = DefaultMaxHealth,
            float defenseArmor = DefaultDefenseArmor,
            float auraRadius = DefaultAuraRadius,
            EventBus eventBus = null)
        {
            Position = startPosition;
            MaxHealth = maxHealth > 0f ? maxHealth : DefaultMaxHealth;
            CurrentHealth = MaxHealth;
            DefenseArmor = Math.Max(0f, defenseArmor);
            AuraRadius = auraRadius > 0f ? auraRadius : DefaultAuraRadius;
            _eventBus = eventBus;
            _invincibilityTimer = 0f;
            CoreEnergy = 0f;
        }

        public void SetPosition(Vector2D newPosition)
        {
            Position = newPosition;
        }

        public void Update(float deltaTime)
        {
            if (_invincibilityTimer > 0f)
            {
                _invincibilityTimer = Math.Max(0f, _invincibilityTimer - deltaTime);
            }
        }

        /// <summary>
        /// Applies incoming damage after armor mitigation.
        /// Ignores damage during the brief invincibility frame (i-frame) to prevent multi-hit instakill.
        /// Deals at least 1 damage on non-blocked valid hit.
        /// </summary>
        public void TakeDamage(float rawDamage)
        {
            if (IsDestroyed || rawDamage <= 0f) return;
            if (_invincibilityTimer > 0f) return;

            _invincibilityTimer = InvincibilityDuration;

            // Flat armor mitigation: effective = max(1, raw - armor)
            float effectiveDamage = Math.Max(1f, rawDamage - DefenseArmor);
            CurrentHealth = Math.Max(0f, CurrentHealth - effectiveDamage);

            _eventBus?.Publish(new ArcaneCoreDamagedEvent(this, effectiveDamage, CurrentHealth, MaxHealth));

            if (CurrentHealth <= 0f)
            {
                _eventBus?.Publish(new ArcaneCoreDestroyedEvent(this));
            }
        }

        /// <summary>
        /// Repairs the crystal up to its maximum health.
        /// </summary>
        public void Heal(float amount)
        {
            if (IsDestroyed || amount <= 0f) return;

            float actualHeal = Math.Min(amount, MaxHealth - CurrentHealth);
            if (actualHeal <= 0f) return;

            CurrentHealth += actualHeal;
            _eventBus?.Publish(new ArcaneCoreHealedEvent(this, actualHeal, CurrentHealth, MaxHealth));
        }

        /// <summary>
        /// Checks whether the target position is within the protective aura radius.
        /// </summary>
        public bool IsInsideAura(Vector2D targetPosition)
        {
            float dx = (float)(targetPosition.X - Position.X);
            float dy = (float)(targetPosition.Y - Position.Y);
            float distSqr = dx * dx + dy * dy;
            return distSqr <= (AuraRadius * AuraRadius);
        }

        /// <summary>
        /// Adds mana energy to the core gauge (e.g. when enemies fall within aura).
        /// </summary>
        public void AddEnergy(float amount)
        {
            if (IsDestroyed || amount <= 0f) return;
            float prev = CoreEnergy;
            CoreEnergy = Math.Min(MaxEnergy, CoreEnergy + amount);
            if (Math.Abs(CoreEnergy - prev) > 0.001f)
            {
                _eventBus?.Publish(new ArcaneCoreEnergyChangedEvent(this, CoreEnergy, MaxEnergy));
            }
        }

        /// <summary>
        /// Discharges the 100% full arcane energy, triggering a cataclysmic Supernova pulse.
        /// </summary>
        public bool TryReleaseSupernova(float radius = 10.0f, float damage = 1500f)
        {
            if (IsDestroyed || CoreEnergy < MaxEnergy) return false;
            CoreEnergy = 0f;
            _eventBus?.Publish(new ArcaneCoreEnergyChangedEvent(this, CoreEnergy, MaxEnergy));
            _eventBus?.Publish(new ArcaneCoreSupernovaEvent(this, Position, radius, damage));
            return true;
        }

        /// <summary>
        /// Forces an immediate cataclysmic Supernova wipeout (e.g. upon completing the 120s defense).
        /// </summary>
        public void ForceSupernova(float radius = 15.0f, float damage = 99999f)
        {
            CoreEnergy = 0f;
            _eventBus?.Publish(new ArcaneCoreEnergyChangedEvent(this, CoreEnergy, MaxEnergy));
            _eventBus?.Publish(new ArcaneCoreSupernovaEvent(this, Position, radius, damage));
        }
    }
}
