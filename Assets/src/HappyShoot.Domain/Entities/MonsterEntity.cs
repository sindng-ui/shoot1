using System;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.Pool;
using HappyShoot.Domain.Spatial;

namespace HappyShoot.Domain.Entities
{
    /// <summary>
    /// Pure C# Monster entity supporting archetypes, boss patterns, and zero-allocation pooling.
    /// Split across MonsterEntity.cs (state & damage) and MonsterEntity.AiAndStatus.cs (AI & status effects).
    /// </summary>
    public partial class MonsterEntity : ISpatialEntity, IPoolable
    {
        public int Id { get; private set; }
        public MonsterType Type { get; private set; }
        public string TypeName { get; private set; }
        public Vector2D Position { get; private set; }
        public Vector2D Velocity { get; set; }
        public float Radius { get; set; } = 0.4f;

        public bool IsActive { get; private set; }
        public bool IsBoss => IsBossOverride || MonsterArchetypeCatalog.Get(Type).IsBoss;
        public float MaxHealth { get; private set; }
        public float CurrentHealth { get; private set; }
        public float MoveSpeed { get; private set; }
        public float ContactDamage { get; private set; }
        public int ExpValue { get; private set; }
        public int GoldValue { get; private set; }
        public bool IsDead => CurrentHealth <= 0f;

        // Status Effects
        public bool IsChilled => ChillTimer > 0f;
        public float ChillTimer { get; private set; }
        public float ChillSlowFactor { get; private set; }

        public bool IsFrozen => FreezeTimer > 0f;
        public float FreezeTimer { get; private set; }

        public bool IsBurning => BurnTimer > 0f;
        public float BurnTimer { get; private set; }
        private float _burnTickTimer;
        public float BurnDamagePerTick { get; private set; }

        public bool IsShocked => ShockTimer > 0f;
        public float ShockTimer { get; private set; }
        private float _shockTickTimer;
        public float ShockDamagePerTick { get; private set; }
        public float ShockDamageAmplify { get; private set; }

        // Phase 5: Elemental Reaction ICD, Vulnerability, Companion Taunt, Hunter's Mark & Guard Break
        public float ReactionCooldownTimer { get; private set; }
        public bool CanTriggerReaction => ReactionCooldownTimer <= 0f;
        public float VulnerabilityTimer { get; private set; }
        public float VulnerabilityAmplify { get; private set; }
        public bool IsTaunted => TauntTimer > 0f;
        public float TauntTimer { get; private set; }
        public Vector2D TauntTargetPosition { get; private set; }
        public bool IsMarked => MarkedTimer > 0f;
        public float MarkedTimer { get; private set; }
        public float MarkedDamageAmplify { get; private set; }
        public bool IsGuardBroken => GuardBrokenTimer > 0f;
        public float GuardBrokenTimer { get; private set; }

        // Ranged / Special attack state
        public const float RangedWindupTelegraphDuration = 0.35f;
        public const float DefaultMaxRangedFireDistance = 11.5f;
        public const float BossOrMortarMaxRangedFireDistance = 15.5f;

        public bool IsRanged { get; private set; }
        public float PreferredDistance { get; private set; }
        public float AttackInterval { get; private set; }
        public float AttackTimer { get; private set; }
        public bool HasPendingRangedAttack { get; set; }
        public bool IsInRangedFireDistance { get; private set; }
        public bool IsRangedWindupActive =>
            IsRanged && IsActive && !IsDead && !IsFrozen && IsInRangedFireDistance && !HasPendingRangedAttack
            && AttackInterval > 0.40f && AttackTimer > 0f && (AttackInterval - AttackTimer) <= RangedWindupTelegraphDuration;

        // Side-Scrolling Dimension Mode attributes
        public bool IsSideScrollMode { get; set; }
        public float SideScrollBaseY { get; set; } = -1.8f;
        public float SideScrollWaveAmplitude { get; set; } = 0f;
        public float SideScrollWaveSpeed { get; set; } = 3.0f;
        private float _sideScrollTimer;

        // Act 2 Bastion Dual-Targeting & Gimmick state
        public MonsterTargetType TargetMode { get; set; } = MonsterTargetType.Player;
        public Vector2D FacingDirection { get; private set; } = Vector2D.Right;
        public bool IsPrimingExplosion { get; private set; }
        public float ExplosionCountdown { get; private set; } = 1.5f;
        public bool HasExploded { get; private set; }
        public const float ExplosionRadius = 4.0f;
        public const float ExplosionDamage = 150f;
        private float _coreContactAttackTimer = 0.5f;
        private float _contactAttackTimer = 0.5f;
        public float ContactAttackInterval { get; set; } = 0.5f;

        // Phase 16: Tactical Squad & Summoner ownership markers
        public int SquadId { get; private set; }
        public bool IsSquadCaptain { get; private set; }
        public int SummonerOwnerId { get; private set; }

        public void AssignSquadRole(int squadId, bool isCaptain)
        {
            SquadId = squadId;
            IsSquadCaptain = isCaptain;
        }

        public void AssignSummonerOwner(int ownerId)
        {
            SummonerOwnerId = ownerId;
        }

        private EventBus _eventBus;

        public MonsterEntity()
        {
            IsActive = false;
        }

        public void Initialize(
            int id,
            string typeName,
            float maxHealth,
            float moveSpeed,
            float contactDamage,
            int expValue,
            int goldValue,
            Vector2D startPosition,
            EventBus eventBus = null)
        {
            Initialize(id, typeName, maxHealth, moveSpeed, contactDamage, expValue, goldValue, startPosition, eventBus, MonsterType.Slime);
        }

        public void Initialize(
            int id,
            string typeName,
            float maxHealth,
            float moveSpeed,
            float contactDamage,
            int expValue,
            int goldValue,
            Vector2D startPosition,
            EventBus eventBus,
            MonsterType type,
            float radius = 0.4f,
            bool isRanged = false,
            float preferredDistance = 0f,
            float attackInterval = 1.5f)
        {
            Id = id;
            TypeName = typeName;
            Type = type;
            MaxHealth = maxHealth;
            CurrentHealth = maxHealth;
            MoveSpeed = moveSpeed;
            ContactDamage = contactDamage;
            ExpValue = expValue;
            GoldValue = goldValue;
            Position = startPosition;
            Radius = radius;
            _eventBus = eventBus;
            IsRanged = isRanged;
            PreferredDistance = preferredDistance;
            AttackInterval = attackInterval;
            AttackTimer = 0f;
            HasPendingRangedAttack = false;
            IsInRangedFireDistance = false;
            Velocity = Vector2D.Zero;
            ChillTimer = 0f;
            ChillSlowFactor = 0f;
            FreezeTimer = 0f;
            BurnTimer = 0f;
            _burnTickTimer = 0f;
            BurnDamagePerTick = 0f;
            ShockTimer = 0f;
            _shockTickTimer = 0f;
            ShockDamagePerTick = 0f;
            ShockDamageAmplify = 0f;
            ReactionCooldownTimer = 0f;
            VulnerabilityTimer = 0f;
            VulnerabilityAmplify = 0f;
            TauntTimer = 0f;
            TauntTargetPosition = Vector2D.Zero;
            MarkedTimer = 0f;
            MarkedDamageAmplify = 0f;
            GuardBrokenTimer = 0f;
            InitializePhysicsAndPoise(type);
            ResetEliteAffixState();
            ResetTacticalBehaviorState();
            ResetBossLifecycleState();
            SquadId = 0;
            IsSquadCaptain = false;
            SummonerOwnerId = 0;
            IsActive = true;

            if (IsBoss)
            {
                InitializeBossLifecycle();
                _eventBus?.Publish(new BossSpawnedEvent(Id, TypeName, MaxHealth, Position));
            }
        }

        public void InitializeFromDefinition(
            int id,
            MonsterDefinition def,
            Vector2D startPosition,
            EventBus eventBus = null,
            float hpMultiplier = 1.0f,
            float damageMultiplier = 1.0f)
        {
            Initialize(
                id,
                def.Name,
                def.BaseMaxHealth * hpMultiplier,
                def.BaseMoveSpeed,
                def.BaseDamage * damageMultiplier,
                def.ExpValue,
                def.GoldValue,
                startPosition,
                eventBus,
                def.Type,
                def.Radius,
                def.IsRanged,
                def.PreferredDistance,
                def.AttackInterval
            );
            TargetMode = def.DefaultTargetType;
            IsPrimingExplosion = false;
            IsInRangedFireDistance = false;
            ExplosionCountdown = 1.5f;
            HasExploded = false;
            _coreContactAttackTimer = 0.5f;
        }

        public void OnSpawn()
        {
            IsActive = true;
        }

        public void OnDespawn()
        {
            IsActive = false;
            IsSideScrollMode = false;
            SideScrollWaveAmplitude = 0f;
            _sideScrollTimer = 0f;
            TargetMode = MonsterTargetType.Player;
            FreezeTimer = 0f;
            ShockDamageAmplify = 0f;
            ReactionCooldownTimer = 0f;
            VulnerabilityTimer = 0f;
            VulnerabilityAmplify = 0f;
            TauntTimer = 0f;
            TauntTargetPosition = Vector2D.Zero;
            MarkedTimer = 0f;
            MarkedDamageAmplify = 0f;
            GuardBrokenTimer = 0f;
            ResetPhysicsAndPoise();
            ResetEliteAffixState();
            ResetTacticalBehaviorState();
            ResetBossLifecycleState();
            SquadId = 0;
            IsSquadCaptain = false;
            SummonerOwnerId = 0;
            IsPrimingExplosion = false;
            IsInRangedFireDistance = false;
            ExplosionCountdown = 1.5f;
            HasExploded = false;
            _coreContactAttackTimer = 0.5f;
            _eventBus = null;
        }

        public void ApplyDisplacement(Vector2D displacement)
        {
            if (!IsActive || IsDead) return;
            float resistance = IsBoss ? 0.50f : 1.0f;
            Position += displacement * resistance;
        }

        public void SetPosition(Vector2D newPosition)
        {
            Position = newPosition;
        }

        public bool IsFrontalGuard(Vector2D sourcePosition)
        {
            ref readonly var spec = ref MonsterArchetypeCatalog.Get(Type);
            bool hasGuard = spec.HasFrontalShield || spec.SpecialBehavior == MonsterSpecialBehaviorKind.AbyssalGuard;
            if (!hasGuard || IsGuardBroken) return false;
            Vector2D toSource = sourcePosition - Position;
            if (toSource.SqrMagnitude < 1e-4f) return false;
            Vector2D normSource = toSource.Normalized;
            float dot = FacingDirection.X * normSource.X + FacingDirection.Y * normSource.Y;
            return dot >= 0.17f;
        }

        public void TakeDamage(float damage, bool isCritical = false, DamageType damageType = DamageType.Default)
        {
            TakeDamage(damage, isCritical, damageType, Position - FacingDirection);
        }

        public void TakeDamage(float damage, Vector2D sourcePosition)
        {
            TakeDamage(damage, false, DamageType.Default, sourcePosition);
        }

        public void TakeDamage(float damage, bool isCritical, DamageType damageType, Vector2D sourcePosition)
        {
            var spec = Combat.HitWeightClassifier.Classify(null, damageType, isCritical);
            TakeDamageWithImpact(damage, isCritical, damageType, sourcePosition, spec.Tier, spec.KnockbackImpulse, spec.PoiseDamage, damage);
        }

        public void TakeDamageWithImpact(
            float damage,
            bool isCritical,
            DamageType damageType,
            Vector2D sourcePosition,
            Combat.HitWeightTier weightTier,
            float knockbackImpulse,
            float poiseDamage,
            float carryDamage)
        {
            if (!IsActive || IsDead || damage <= 0f) return;

            bool wasBlocked = IsFrontalGuard(sourcePosition);
            if (wasBlocked)
            {
                damage *= 0.15f;
            }

            if (IsShocked && ShockDamageAmplify > 0f && damageType != DamageType.ShockDot)
            {
                damage *= (1f + ShockDamageAmplify);
            }

            if (VulnerabilityTimer > 0f && VulnerabilityAmplify > 0f)
            {
                damage *= (1f + VulnerabilityAmplify);
            }

            if (MarkedTimer > 0f && MarkedDamageAmplify > 0f)
            {
                damage *= (1f + MarkedDamageAmplify);
            }

            if (IsBoss && IsBossGroggy)
            {
                damage *= (1f + GetGroggyDamageAmplify());
            }

            Vector2D rawHitDir = Position - sourcePosition;
            Vector2D hitDir = rawHitDir.SqrMagnitude > 1e-4f
                ? rawHitDir.Normalized
                : new Vector2D(-FacingDirection.X, -FacingDirection.Y);
            if (hitDir.SqrMagnitude <= 1e-4f) hitDir = Vector2D.Right;

            bool wasBurning = IsBurning;
            bool wasChilled = IsChilled || IsFrozen;
            bool wasShocked = IsShocked;

            bool poiseBroken = ApplyHitImpact(hitDir, knockbackImpulse, poiseDamage, carryDamage, isCritical, wasBlocked);
            if (poiseBroken)
            {
                TryInterruptTacticalWindup(fromPoiseBreak: true);
            }

            if (GlobalChronoStasisActive && damageType != DamageType.BurnDot && damageType != DamageType.ShockDot)
            {
                AddChronoStoredDamage(damage * 0.50f);
            }

            float hpDamage = AbsorbDamageWithAegisShield(damage, damageType);
            CurrentHealth = Math.Max(0f, CurrentHealth - hpDamage);
            bool isKillingBlow = CurrentHealth <= 0f;

            _eventBus?.Publish(new MonsterDamagedEvent(
                Id, damage, CurrentHealth, MaxHealth, Position, isCritical, damageType,
                hitDir, wasBlocked, poiseBroken, isKillingBlow, weightTier));

            if (IsBoss)
            {
                _eventBus?.Publish(new BossHealthUpdatedEvent(Id, CurrentHealth, MaxHealth));
                if (!isKillingBlow)
                {
                    EvaluateBossPhaseTransition();
                }
            }

            if (isKillingBlow)
            {
                bool wasCritOrHeavy = isCritical || weightTier >= Combat.HitWeightTier.Heavy;
                _eventBus?.Publish(new MonsterDiedEvent(
                    Id, Position, ExpValue, GoldValue, Type, IsBoss,
                    wasBurning, wasChilled, wasShocked,
                    hitDir, wasCritOrHeavy, IsElite));

                if (wasChilled)
                {
                    _eventBus?.Publish(new MonsterShatteredEvent(Id, Position, Radius * 2.5f));
                }

                if (IsBoss)
                {
                    _eventBus?.Publish(new BossDiedEvent(Id, TypeName, Position, GoldValue * 5, IsBossGroggy, BossVariant));
                }
            }
        }
    }
}
