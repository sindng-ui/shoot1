using System;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.Spatial;

namespace HappyShoot.Domain.Entities
{
    /// <summary>
    /// Pure C# domain entity representing the Dimensional Carriage in Act 2 Step 5 (Moving Rail-Shooter Escape).
    /// Tracks carriage hull integrity, defense armor, escape progress timeline, and hero mount offsets.
    /// Strictly modular and zero-allocation.
    /// </summary>
    public class DimensionalCarriageEntity
    {
        public Vector2D Position { get; set; }
        public float MaxHealth { get; private set; }
        public float CurrentHealth { get; private set; }
        public float DefenseArmor { get; private set; }
        public float TargetDuration { get; private set; }
        public float ElapsedEscapeTime { get; private set; }
        public float Progress => TargetDuration > 0f ? Math.Min(1.0f, ElapsedEscapeTime / TargetDuration) : 1.0f;
        public float RemainingTime => Math.Max(0f, TargetDuration - ElapsedEscapeTime);

        public bool IsDestroyed => CurrentHealth <= 0f;
        public bool IsEscaped => Progress >= 1.0f && !IsDestroyed;

        // Relative hero mount anchor offsets on the carriage platform
        public Vector2D WizardMountOffset => new Vector2D(0f, 0.15f);
        public Vector2D WarriorMountOffset => new Vector2D(-1.25f, -0.2f);
        public Vector2D RangerMountOffset => new Vector2D(1.25f, 0.35f);

        // Absolute world positions for mounted heroes
        public Vector2D WizardWorldPosition => Position + WizardMountOffset;
        public Vector2D WarriorWorldPosition => Position + WarriorMountOffset;
        public Vector2D RangerWorldPosition => Position + RangerMountOffset;

        private readonly EventBus _eventBus;
        private float _invincibilityTimer = 0f;
        private const float InvincibilityDuration = 0.12f;

        public DimensionalCarriageEntity(
            Vector2D startPosition,
            float maxHealth = 3000f,
            float defenseArmor = 10f,
            float targetDuration = 45f,
            EventBus eventBus = null)
        {
            Position = startPosition;
            MaxHealth = maxHealth > 0f ? maxHealth : 3000f;
            CurrentHealth = MaxHealth;
            DefenseArmor = defenseArmor;
            TargetDuration = targetDuration > 0f ? targetDuration : 45f;
            ElapsedEscapeTime = 0f;
            _eventBus = eventBus;
        }

        public void TakeDamage(float rawDamage)
        {
            if (IsDestroyed || IsEscaped || rawDamage <= 0f || _invincibilityTimer > 0f) return;

            float effectiveDamage = Math.Max(1.0f, rawDamage - DefenseArmor);
            CurrentHealth = Math.Max(0f, CurrentHealth - effectiveDamage);
            _invincibilityTimer = InvincibilityDuration;

            _eventBus?.Publish(new CarriageDamagedEvent(CurrentHealth, MaxHealth, effectiveDamage, Position));

            if (IsDestroyed)
            {
                _eventBus?.Publish(new CarriageDestroyedEvent(Position));
            }
        }

        public void Repair(float amount)
        {
            if (IsDestroyed || amount <= 0f) return;

            CurrentHealth = Math.Min(MaxHealth, CurrentHealth + amount);
        }

        public void Update(float deltaTime)
        {
            if (IsDestroyed || IsEscaped) return;

            if (_invincibilityTimer > 0f)
            {
                _invincibilityTimer = Math.Max(0f, _invincibilityTimer - deltaTime);
            }

            float prevProgress = Progress;
            ElapsedEscapeTime += deltaTime;

            _eventBus?.Publish(new CarriageProgressUpdatedEvent(Progress, RemainingTime));

            if (Progress >= 1.0f && prevProgress < 1.0f)
            {
                _eventBus?.Publish(new CarriageEscapedEvent(Position));
            }
        }
    }
}
