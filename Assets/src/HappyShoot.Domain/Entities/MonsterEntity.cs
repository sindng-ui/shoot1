using System;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.Pool;
using HappyShoot.Domain.Spatial;

namespace HappyShoot.Domain.Entities
{
    /// <summary>
    /// Pure C# Monster entity supporting archetypes, boss patterns, and zero-allocation pooling.
    /// </summary>
    public class MonsterEntity : ISpatialEntity, IPoolable
    {
        public int Id { get; private set; }
        public MonsterType Type { get; private set; }
        public string TypeName { get; private set; }
        public Vector2D Position { get; private set; }
        public float Radius { get; set; } = 0.4f;

        public bool IsActive { get; private set; }
        public bool IsBoss =>
            Type == MonsterType.Boss ||
            Type == MonsterType.Boss2 ||
            Type == MonsterType.Boss3 ||
            Type == MonsterType.BossDreadJuggernaut ||
            Type == MonsterType.BossBerserkBalthazar;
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

        // Ranged / Special attack state
        public bool IsRanged { get; private set; }
        public float PreferredDistance { get; private set; }
        public float AttackInterval { get; private set; }
        public float AttackTimer { get; private set; }
        public bool HasPendingRangedAttack { get; set; }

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
            IsActive = true;

            if (IsBoss)
            {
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
            IsPrimingExplosion = false;
            ExplosionCountdown = 1.5f;
            HasExploded = false;
            _coreContactAttackTimer = 0.5f;
            _eventBus = null;
        }

        private float _contactAttackTimer = 0.5f;
        public float ContactAttackInterval { get; set; } = 0.5f;

        /// <summary>
        /// Applies an external displacement or gravity pull vector to the monster's position.
        /// Boss monsters have 50% resistance against external pull/displacement.
        /// </summary>
        public void ApplyDisplacement(Vector2D displacement)
        {
            if (!IsActive || IsDead) return;
            float resistance = IsBoss ? 0.50f : 1.0f;
            Position += displacement * resistance;
        }

        /// <summary>
        /// Instantly sets the monster's position (used for leap landings, teleports, and respawns).
        /// </summary>
        public void SetPosition(Vector2D newPosition)
        {
            Position = newPosition;
        }

        /// <summary>
        /// Applies Chill (Slow) debuff to the monster.
        /// </summary>
        public void ApplyChill(float duration, float slowFactor = 0.40f)
        {
            ChillTimer = Math.Max(ChillTimer, duration);
            ChillSlowFactor = Math.Max(ChillSlowFactor, slowFactor);
        }

        /// <summary>
        /// Applies complete Freeze immobilization to the monster (bosses get 40% duration).
        /// Publishes MonsterThawedEvent when freeze expires.
        /// </summary>
        public void ApplyFreeze(float duration)
        {
            if (duration <= 0f) return;
            float effectiveDuration = IsBoss ? duration * 0.40f : duration;
            FreezeTimer = Math.Max(FreezeTimer, effectiveDuration);
        }

        /// <summary>
        /// Applies Burn (Fire DoT) to the monster for duration (default 7s, ticks every 0.5s).
        /// </summary>
        public void ApplyBurn(float duration = 7.0f, float damagePerTick = 4.0f)
        {
            BurnTimer = Math.Max(BurnTimer, duration);
            BurnDamagePerTick = Math.Max(BurnDamagePerTick, damagePerTick);
        }

        /// <summary>
        /// Applies Shock (Electric DoT) to the monster for duration (default 7s, ticks every 0.7s).
        /// Optional damageAmplify increases incoming damage while shocked (e.g. 0.15 = +15%).
        /// </summary>
        public void ApplyShock(float duration = 7.0f, float damagePerTick = 5.0f, float damageAmplify = 0f)
        {
            ShockTimer = Math.Max(ShockTimer, duration);
            ShockDamagePerTick = Math.Max(ShockDamagePerTick, damagePerTick);
            if (damageAmplify > ShockDamageAmplify)
            {
                ShockDamageAmplify = damageAmplify;
            }
        }

        /// <summary>
        /// Updates active status effects (Chill, Freeze, Burn, Shock DoT ticks).
        /// </summary>
        public void UpdateStatusEffects(float deltaTime)
        {
            if (!IsActive || IsDead || deltaTime <= 0f) return;

            if (ChillTimer > 0f)
            {
                ChillTimer -= deltaTime;
                if (ChillTimer <= 0f) ChillSlowFactor = 0f;
            }

            if (FreezeTimer > 0f)
            {
                FreezeTimer -= deltaTime;
                if (FreezeTimer <= 0f)
                {
                    FreezeTimer = 0f;
                    _eventBus?.Publish(new MonsterThawedEvent(Id, Position));
                }
            }

            if (BurnTimer > 0f)
            {
                BurnTimer -= deltaTime;
                _burnTickTimer += deltaTime;
                if (_burnTickTimer >= 0.5f)
                {
                    _burnTickTimer = 0f;
                    TakeDamage(BurnDamagePerTick, false, DamageType.BurnDot);
                }
            }

            if (ShockTimer > 0f)
            {
                ShockTimer -= deltaTime;
                if (ShockTimer <= 0f)
                {
                    ShockDamageAmplify = 0f;
                }
                _shockTickTimer += deltaTime;
                if (_shockTickTimer >= 0.7f)
                {
                    _shockTickTimer = 0f;
                    TakeDamage(ShockDamagePerTick, false, DamageType.ShockDot);
                }
            }
        }

        /// <summary>
        /// Updates AI movement and applies contact damage to the player if within range (Legacy overload).
        /// </summary>
        public void UpdateAI(PlayerEntity player, float deltaTime)
        {
            UpdateAI(player, null, deltaTime);
        }

        /// <summary>
        /// Updates AI targeting (Player vs Arcane Core) and executes contact/suicide attack patterns.
        /// </summary>
        public void UpdateAI(PlayerEntity player, ArcaneCoreEntity core, float deltaTime)
        {
            if (!IsActive || IsDead || deltaTime <= 0f) return;

            bool hasValidPlayer = player != null && !player.IsDead;
            bool hasValidCore = core != null && !core.IsDestroyed;

            if (!hasValidPlayer && !hasValidCore) return;

            // 1. Determine Target Position based on TargetMode
            Vector2D targetPos;
            if (hasValidCore && hasValidPlayer)
            {
                if (TargetMode == MonsterTargetType.Core)
                {
                    targetPos = core.Position;
                }
                else if (TargetMode == MonsterTargetType.HybridClosest)
                {
                    float distToCore = (core.Position - Position).SqrMagnitude;
                    float distToPlayer = (player.Position - Position).SqrMagnitude;
                    targetPos = distToCore < distToPlayer ? core.Position : player.Position;
                }
                else
                {
                    targetPos = player.Position;
                }
            }
            else if (hasValidCore)
            {
                targetPos = core.Position;
            }
            else
            {
                targetPos = player.Position;
            }

            // 2. Suicide Bomber Goblin Logic
            if (Type == MonsterType.BomberGoblin)
            {
                if (!IsPrimingExplosion)
                {
                    float distCoreSqr = hasValidCore ? (core.Position - Position).SqrMagnitude : 9999f;
                    float distPlayerSqr = hasValidPlayer ? (player.Position - Position).SqrMagnitude : 9999f;
                    if (distCoreSqr <= 2.5f * 2.5f || distPlayerSqr <= 1.8f * 1.8f)
                    {
                        IsPrimingExplosion = true;
                    }
                }

                if (IsPrimingExplosion)
                {
                    ExplosionCountdown -= deltaTime;
                    if (ExplosionCountdown <= 0f && !HasExploded)
                    {
                        HasExploded = true;
                        float expR2 = ExplosionRadius * ExplosionRadius;
                        if (hasValidCore && (core.Position - Position).SqrMagnitude <= expR2)
                        {
                            core.TakeDamage(ExplosionDamage);
                        }
                        if (hasValidPlayer && (player.Position - Position).SqrMagnitude <= expR2)
                        {
                            player.TakeDamage(ExplosionDamage);
                        }
                        TakeDamage(99999f); // Self-destruct
                        return;
                    }
                    // Freezes in place while countdown ticking
                    return;
                }
            }

            // 3. Move Towards Target
            Vector2D moveDiff = targetPos - Position;
            if (moveDiff.SqrMagnitude > 1e-4f)
            {
                FacingDirection = moveDiff.Normalized;
            }

            UpdateAI(targetPos, deltaTime);

            // 4. Contact Damage Checks (Core vs Player)
            if (hasValidCore)
            {
                float coreContactDist = Radius + core.Radius;
                if ((core.Position - Position).SqrMagnitude <= coreContactDist * coreContactDist)
                {
                    _coreContactAttackTimer += deltaTime;
                    if (_coreContactAttackTimer >= ContactAttackInterval)
                    {
                        _coreContactAttackTimer = 0f;
                        float dmg = (Type == MonsterType.BatteringRamGolem) ? ContactDamage * 2.0f : ContactDamage;
                        core.TakeDamage(dmg);
                    }
                }
                else
                {
                    _coreContactAttackTimer = ContactAttackInterval;
                }
            }

            if (hasValidPlayer)
            {
                float playerContactDist = Radius + player.Radius;
                if ((player.Position - Position).SqrMagnitude <= playerContactDist * playerContactDist)
                {
                    _contactAttackTimer += deltaTime;
                    if (_contactAttackTimer >= ContactAttackInterval)
                    {
                        _contactAttackTimer = 0f;
                        player.TakeDamage(ContactDamage);
                    }
                }
                else
                {
                    _contactAttackTimer = ContactAttackInterval;
                }
            }
        }

        public Vector2D Velocity { get; set; }

        /// <summary>
        /// Updates AI movement (melee chase vs ranged kite) and attack timers.
        /// </summary>
        public void UpdateAI(Vector2D targetPosition, float deltaTime)
        {
            if (!IsActive || IsDead || deltaTime <= 0f) return;

            UpdateStatusEffects(deltaTime);
            if (IsDead || IsFrozen) return;

            float effectiveMoveSpeed = MoveSpeed * (IsChilled ? Math.Max(0.1f, 1f - ChillSlowFactor) : 1f);

            // In Side-Scrolling Dimension mode: march horizontally from right to left with optional wave flight
            if (IsSideScrollMode)
            {
                _sideScrollTimer += deltaTime;
                float newX = Position.X - effectiveMoveSpeed * deltaTime;
                float newY = SideScrollBaseY;
                if (SideScrollWaveAmplitude > 0.001f)
                {
                    newY = SideScrollBaseY + (float)Math.Sin(_sideScrollTimer * SideScrollWaveSpeed) * SideScrollWaveAmplitude;
                }
                Position = new Vector2D(newX, newY);
                return;
            }

            Vector2D diff = targetPosition - Position;
            float distSqr = diff.SqrMagnitude;

            if (IsRanged)
            {
                float prefDistSqr = PreferredDistance * PreferredDistance;
                if (distSqr > prefDistSqr + 0.5f)
                {
                    float invDist = 1.0f / (float)Math.Sqrt(distSqr);
                    Position += new Vector2D(diff.X * invDist * (effectiveMoveSpeed * deltaTime), diff.Y * invDist * (effectiveMoveSpeed * deltaTime));
                }
                else if (distSqr < prefDistSqr - 1.0f && distSqr > 0.01f)
                {
                    float invDist = 1.0f / (float)Math.Sqrt(distSqr);
                    Position -= new Vector2D(diff.X * invDist * (effectiveMoveSpeed * 0.7f * deltaTime), diff.Y * invDist * (effectiveMoveSpeed * 0.7f * deltaTime));
                }

                // Tick ranged shoot timer
                AttackTimer += deltaTime;
                if (AttackTimer >= AttackInterval)
                {
                    AttackTimer = 0f;
                    HasPendingRangedAttack = true;
                }
            }
            else
            {
                // Smooth steering curve for agile monsters (Imp, Spider, Knight)
                if (Type == MonsterType.FireImp || Type == MonsterType.ToxicSpider || Type == MonsterType.DarkKnight)
                {
                    Vector2D desiredDir = diff.Normalized;
                    Vector2D currentDir = Velocity.SqrMagnitude > 0.01f ? Velocity.Normalized : desiredDir;

                    float steerSpeed = 6.0f;
                    float t = Math.Min(1.0f, steerSpeed * deltaTime);
                    Vector2D newDir = (currentDir + (desiredDir - currentDir) * t).Normalized;

                    Velocity = newDir * effectiveMoveSpeed;
                    Position += Velocity * deltaTime;
                }
                // Standard melee chase (Slime, Golem, Boss, Siege Golem, Bomber)
                else if (distSqr > 0.0001f)
                {
                    float dist = (float)Math.Sqrt(distSqr);
                    float step = effectiveMoveSpeed * deltaTime;
                    if (step >= dist)
                    {
                        Position = targetPosition;
                    }
                    else
                    {
                        float invDist = 1.0f / dist;
                        Position += new Vector2D(diff.X * invDist * step, diff.Y * invDist * step);
                    }
                }
            }
        }

        public void ConsumePendingAttack()
        {
            HasPendingRangedAttack = false;
        }

        /// <summary>
        /// Checks whether incoming attack from sourcePosition strikes the frontal 160° shield of Ironclad Phalanx.
        /// </summary>
        public bool IsFrontalGuard(Vector2D sourcePosition)
        {
            if (Type != MonsterType.IroncladPhalanx) return false;
            Vector2D toSource = sourcePosition - Position;
            if (toSource.SqrMagnitude < 1e-4f) return false;
            Vector2D normSource = toSource.Normalized;
            float dot = FacingDirection.X * normSource.X + FacingDirection.Y * normSource.Y;
            // 160° cone -> cos(80°) ≈ 0.173f
            return dot >= 0.17f;
        }

        /// <summary>
        /// Applies damage to the monster and triggers events (regular, boss, ice shatter).
        /// </summary>
        public void TakeDamage(float damage, bool isCritical = false, DamageType damageType = DamageType.Default)
        {
            TakeDamage(damage, isCritical, damageType, Position - FacingDirection);
        }

        /// <summary>
        /// Applies damage from an attack source position (used for directional shields like Ironclad Phalanx).
        /// </summary>
        public void TakeDamage(float damage, Vector2D sourcePosition)
        {
            TakeDamage(damage, false, DamageType.Default, sourcePosition);
        }

        /// <summary>
        /// Applies damage to the monster with attack source direction awareness (frontal shield check).
        /// </summary>
        public void TakeDamage(float damage, bool isCritical, DamageType damageType, Vector2D sourcePosition)
        {
            if (!IsActive || IsDead || damage <= 0f) return;

            // Ironclad Phalanx: Blocks 85% frontal damage
            if (IsFrontalGuard(sourcePosition))
            {
                damage *= 0.15f;
            }

            // Shock vulnerability amplification (Warrior w_elec1 / Ranger r_elec1)
            if (IsShocked && ShockDamageAmplify > 0f && damageType != DamageType.ShockDot)
            {
                damage *= (1f + ShockDamageAmplify);
            }

            bool wasBurning = IsBurning;
            bool wasChilled = IsChilled || IsFrozen;
            bool wasShocked = IsShocked;
            CurrentHealth = Math.Max(0f, CurrentHealth - damage);
            _eventBus?.Publish(new MonsterDamagedEvent(Id, damage, CurrentHealth, MaxHealth, Position, isCritical, damageType));

            if (IsBoss)
            {
                _eventBus?.Publish(new BossHealthUpdatedEvent(Id, CurrentHealth, MaxHealth));
            }

            if (CurrentHealth <= 0f)
            {
                _eventBus?.Publish(new MonsterDiedEvent(Id, Position, ExpValue, GoldValue, Type, IsBoss, wasBurning, wasChilled, wasShocked));

                if (wasChilled)
                {
                    _eventBus?.Publish(new MonsterShatteredEvent(Id, Position, Radius * 2.5f));
                }

                if (IsBoss)
                {
                    _eventBus?.Publish(new BossDiedEvent(Id, TypeName, Position, GoldValue * 5));
                }
            }
        }
    }
}
