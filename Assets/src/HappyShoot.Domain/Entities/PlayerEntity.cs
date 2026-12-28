using System;
using System.Collections.Generic;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.Skills;
using HappyShoot.Domain.Spatial;

namespace HappyShoot.Domain.Entities
{
    /// <summary>
    /// Pure C# Player entity containing all player domain logic, stats, passives, and skill execution.
    /// </summary>
    public partial class PlayerEntity : ISpatialEntity
    {
        public int Id { get; }
        public CharacterClassType ClassType { get; set; } = CharacterClassType.Warrior;
        public Vector2D AimDirection { get; set; } = Vector2D.Right;
        public Vector2D AimTargetPosition { get; set; } = Vector2D.Zero;
        public Vector2D Position { get; private set; }
        public float Radius { get; set; } = 0.5f;
        public bool IsActive => !IsDead;

        public CharacterStats Stats { get; set; }
        public float CurrentHealth { get; private set; }
        public bool IsDead => CurrentHealth <= 0f;

        private readonly List<ISkill> _skills = new List<ISkill>(8);
        public IReadOnlyList<ISkill> Skills => _skills;

        private readonly Dictionary<string, int> _passiveLevels = new Dictionary<string, int>(8);
        public IReadOnlyDictionary<string, int> PassiveLevels => _passiveLevels;
        public IReadOnlyCollection<string> OwnedPassives => _passiveLevels.Keys;

        private readonly EventBus _eventBus;
        private readonly SkillContext _skillContext;
        private ISpatialGrid2D _lastEnemyGrid;

        public EventBus EventBus => _eventBus;
        public Progression.ElementalAwakeningProcessor AwakeningProcessor { get; } = new Progression.ElementalAwakeningProcessor();

        // Party / Tag-In / LifeSteal / Companion Role & Field Object Buffs
        public bool SuppressDeathEvent { get; set; }
        public bool IsActiveFieldLeader { get; set; } = true;
        public bool SuppressSkills { get; set; }
        public event Action OnTagResonanceTriggered;
        private float _tagBuffTimer;
        private float _tagCdrBonus;
        private float _tagArmorBonus;
        private float _tagMoveSpeedBonus;
        private float _tagCritBonus;
        private float _lifeStealWindowTimer;
        private float _lifeStealHealedInWindow;
        private float _companionAegisReduction;
        private float _arcaneSurgeTimer;
        private float _arcaneSurgeCdrBonus;
        private float _arcaneSurgeAttackBonus;
        private float _pylonBuffTimer;
        private float _pylonAttackBonus;
        private float _pylonCdrBonus;
        private float _pylonMoveSpeedBonus;

        public float EffectiveCooldownReduction => Math.Clamp(
            Stats.CooldownReduction + _tagCdrBonus + _arcaneSurgeCdrBonus + _pylonCdrBonus + _overdriveCdrBonus + _feverCdrBonus + _mutatorCdrBonus + _relicCdrBonus, 0f, 0.85f);
        public bool HasActiveTagSynergyBuff => _tagBuffTimer > 0f;
        public bool HasCompanionAegis => _companionAegisReduction > 0f;
        public bool HasArcaneSurgeBuff => _arcaneSurgeTimer > 0f;
        public bool HasFieldPylonBuff => _pylonBuffTimer > 0f;

        public PlayerEntity(int id, CharacterStats stats, Vector2D startPosition, EventBus eventBus = null)
        {
            Id = id;
            Stats = stats;
            Position = startPosition;
            CurrentHealth = stats.MaxHealth;
            _eventBus = eventBus;

            _skillContext = new SkillContext
            {
                CasterId = id,
                CasterEntity = this,
                CasterPosition = startPosition,
                BaseDamage = 10f * stats.AttackPowerMultiplier,
                AreaMultiplier = stats.AreaMultiplier,
                SpeedMultiplier = stats.ProjectileSpeedMultiplier,
                EventBus = eventBus,
                Random = _random
            };

            _eventBus?.Subscribe<MonsterThawedEvent>(OnMonsterThawed);
        }

        private void OnMonsterThawed(MonsterThawedEvent evt)
        {
            if (!IsActiveFieldLeader || IsDead || _lastEnemyGrid == null) return;
            if (ProgressionFlags.MIceShardOnThaw)
            {
                AwakeningProcessor.OnMonsterThawed(this, evt.Position, _lastEnemyGrid, _eventBus);
            }
        }

        public void SetTagSynergyBuff(float duration, float cdrBonus, float armorBonus, float moveSpeedBonus, float critBonus)
        {
            _tagBuffTimer = Math.Max(0f, duration);
            _tagCdrBonus = cdrBonus;
            _tagArmorBonus = armorBonus;
            _tagMoveSpeedBonus = moveSpeedBonus;
            _tagCritBonus = critBonus;
        }

        public void NotifyTagResonanceTriggered() => OnTagResonanceTriggered?.Invoke();

        public void SetCompanionAegis(bool active, float damageReduction = 0.12f)
        {
            _companionAegisReduction = active ? Math.Clamp(damageReduction, 0f, 0.50f) : 0f;
        }

        public void SetCompanionArcaneSurge(float duration, float cdrBonus = 0.10f, float attackBonus = 0.15f)
        {
            if (duration <= 0f) return;
            _arcaneSurgeTimer = Math.Max(_arcaneSurgeTimer, duration);
            _arcaneSurgeCdrBonus = Math.Max(_arcaneSurgeCdrBonus, cdrBonus);
            _arcaneSurgeAttackBonus = Math.Max(_arcaneSurgeAttackBonus, attackBonus);
        }

        public void SetFieldPylonBuff(float duration, float attackBonus = 0.30f, float cdrBonus = 0.20f, float moveSpeedBonus = 0.15f)
        {
            if (duration <= 0f) return;
            _pylonBuffTimer = Math.Max(_pylonBuffTimer, duration);
            _pylonAttackBonus = Math.Max(_pylonAttackBonus, attackBonus);
            _pylonCdrBonus = Math.Max(_pylonCdrBonus, cdrBonus);
            _pylonMoveSpeedBonus = Math.Max(_pylonMoveSpeedBonus, moveSpeedBonus);
        }

        public void HealWithLifeStealCap(float amount)
        {
            if (IsDead || amount <= 0f) return;
            float maxPerSec = Stats.MaxHealth * 0.15f;
            float remainingBudget = Math.Max(0f, maxPerSec - _lifeStealHealedInWindow);
            float actual = Math.Min(amount, remainingBudget);
            if (actual > 0f)
            {
                _lifeStealHealedInWindow += actual;
                Heal(actual);
            }
        }

        public void Revive(float healthRatio = 0.35f)
        {
            float clamped = Math.Clamp(healthRatio, 0.1f, 1.0f);
            CurrentHealth = Math.Max(1f, Stats.MaxHealth * clamped);
            _eventBus?.Publish(new PlayerHealedEvent(Id, CurrentHealth, CurrentHealth, Stats.MaxHealth));
        }

        public bool IsGodMode { get; set; }
        public float HitInvincibilityDuration { get; set; } = 0f;
        private float _invincibilityTimer = 0f;
        public bool IsInvincible => _invincibilityTimer > 0f || IsGodMode;

        private float _auraAttackBonus = 0f;
        private float _auraMoveSpeedBonus = 0f;
        public bool HasAuraBuff => _auraAttackBonus > 0f || _auraMoveSpeedBonus > 0f;

        public Progression.PlayerProgressionFlags ProgressionFlags { get; set; } = Progression.PlayerProgressionFlags.Empty;

        public void GrantInvincibility(float duration)
        {
            if (duration > _invincibilityTimer)
            {
                _invincibilityTimer = duration;
            }
        }

        public void SetAuraBuff(bool active, float attackBonus = 0.20f, float moveSpeedBonus = 0.15f)
        {
            _auraAttackBonus = active ? Math.Max(0f, attackBonus) : 0f;
            _auraMoveSpeedBonus = active ? Math.Max(0f, moveSpeedBonus) : 0f;
        }

        /// <summary>
        /// Moves the player by the given direction vector (normalized automatically).
        /// </summary>
        public void Move(Vector2D direction, float deltaTime)
        {
            if (IsDead || deltaTime <= 0f) return;

            Vector2D norm = direction.Normalized;
            if (norm.SqrMagnitude > 0f)
            {
                float effectiveSpeed = Stats.MoveSpeed * (1f + _auraMoveSpeedBonus + _tagMoveSpeedBonus + _pylonMoveSpeedBonus + _overdriveMoveBonus + _feverMoveBonus + _relicMoveSpeedBonus + GetExtraPhase18MoveSpeedBonus());
                Position += norm * (effectiveSpeed * deltaTime);
                _skillContext.CasterPosition = Position;
                _eventBus?.Publish(new PlayerMovedEvent(Id, Position));
            }
        }

        /// <summary>
        /// Sets the player to an explicit position (e.g. Dash, Teleport, Spawn).
        /// </summary>
        public void SetPosition(Vector2D newPosition)
        {
            Position = newPosition;
            _skillContext.CasterPosition = Position;
            _eventBus?.Publish(new PlayerMovedEvent(Id, Position));
        }

        /// <summary>
        /// Applies mitigated damage based on Armor and publishes PlayerDamagedEvent or PlayerDiedEvent.
        /// </summary>
        public void TakeDamage(float rawDamage)
        {
            if (IsDead || rawDamage <= 0f || IsGodMode || _invincibilityTimer > 0f) return;

            // Ranger Dodge Tree Talent (r_dodge)
            if (ProgressionFlags.HasDodgeChance && ProgressionFlags.DodgeChance > 0f)
            {
                if (_random.NextDouble() < ProgressionFlags.DodgeChance)
                {
                    return; // Dodged! Zero damage taken.
                }
            }

            float damageToApply = _tagArmorBonus > 0f
                ? rawDamage * (100f / (100f + Stats.Armor + _tagArmorBonus))
                : Stats.CalculateMitigatedDamage(rawDamage);
            if (_companionAegisReduction > 0f)
            {
                damageToApply *= (1f - _companionAegisReduction);
            }
            CurrentHealth = Math.Max(0f, CurrentHealth - damageToApply);

            if (CurrentHealth > 0f && HitInvincibilityDuration > 0f)
            {
                _invincibilityTimer = Math.Max(_invincibilityTimer, HitInvincibilityDuration);
            }

            _eventBus?.Publish(new PlayerDamagedEvent(Id, damageToApply, CurrentHealth, Stats.MaxHealth));

            if (CurrentHealth > 0f && _lastEnemyGrid != null)
            {
                AwakeningProcessor.OnPlayerDamaged(this, _lastEnemyGrid, _eventBus);
            }

            if (CurrentHealth <= 0f && TryTriggerRelicPhoenixRevive()) return;
            if (CurrentHealth <= 0f && !SuppressDeathEvent)
            {
                _eventBus?.Publish(new PlayerDiedEvent(Id));
            }
        }

        /// <summary>
        /// Restores player health capped at MaxHealth.
        /// </summary>
        public void Heal(float amount)
        {
            if (IsDead || amount <= 0f) return;

            float previousHealth = CurrentHealth;
            CurrentHealth = Math.Min(Stats.MaxHealth, CurrentHealth + amount * _healingEfficiencyMultiplier);
            float actualHealed = CurrentHealth - previousHealth;

            if (actualHealed > 0f)
            {
                _eventBus?.Publish(new PlayerHealedEvent(Id, actualHealed, CurrentHealth, Stats.MaxHealth));
            }
        }

        private Random _random = new Random();

        public void SetRandomSeed(int seed) => _random = new Random(seed);

        /// <summary>
        /// Evaluates critical strike chance and returns final calculated damage and critical status flag.
        /// </summary>
        public (float damage, bool isCritical) RollDamage(float rawDamage)
        {
            if (rawDamage <= 0f) return (0f, false);

            float effectiveCrit = Stats.CritChance + _tagCritBonus + GetEffectiveRelicCritBonus();
            bool isCrit = effectiveCrit > 0f && (_random.NextDouble() < effectiveCrit);
            float finalDmg = isCrit ? rawDamage * Stats.CritDamageMultiplier : rawDamage;
            return (finalDmg, isCrit);
        }

        public void NotifyLoadoutChanged()
        {
            _eventBus?.Publish(new PlayerLoadoutChangedEvent(Id));
        }

        /// <summary>
        /// Equips a skill to the player.
        /// </summary>
        public void AddSkill(ISkill skill)
        {
            if (skill == null) throw new ArgumentNullException(nameof(skill));
            if (!_skills.Contains(skill))
            {
                _skills.Add(skill);
                NotifyLoadoutChanged();
            }
        }

        /// <summary>
        /// Checks if the player currently possesses a skill with the specified ID.
        /// </summary>
        public bool HasSkill(string skillId)
        {
            if (string.IsNullOrEmpty(skillId)) return false;
            for (int i = 0; i < _skills.Count; i++)
            {
                if (_skills[i].Id == skillId) return true;
            }
            return false;
        }

        /// <summary>
        /// Retrieves a skill with the specified ID or null if not equipped.
        /// </summary>
        public ISkill GetSkill(string skillId)
        {
            if (string.IsNullOrEmpty(skillId)) return null;
            for (int i = 0; i < _skills.Count; i++)
            {
                if (_skills[i].Id == skillId) return _skills[i];
            }
            return null;
        }

        /// <summary>
        /// Unequips / removes a skill from the player.
        /// </summary>
        public bool RemoveSkill(string skillId)
        {
            if (string.IsNullOrEmpty(skillId)) return false;
            for (int i = 0; i < _skills.Count; i++)
            {
                if (_skills[i].Id == skillId)
                {
                    _skills.RemoveAt(i);
                    NotifyLoadoutChanged();
                    return true;
                }
            }
            return false;
        }

        /// <summary>
        /// Replaces an existing skill (used for skill evolution).
        /// </summary>
        public bool ReplaceSkill(string oldSkillId, ISkill newSkill)
        {
            if (newSkill == null) throw new ArgumentNullException(nameof(newSkill));

            for (int i = 0; i < _skills.Count; i++)
            {
                if (_skills[i].Id == oldSkillId)
                {
                    _skills[i] = newSkill;
                    NotifyLoadoutChanged();
                    return true;
                }
            }
            return false;
        }

        /// <summary>
        /// Registers or upgrades a passive item level.
        /// </summary>
        public int AddOrUpgradePassive(string passiveId, int maxLevel = 5)
        {
            if (string.IsNullOrEmpty(passiveId)) return 0;

            if (_passiveLevels.TryGetValue(passiveId, out int currentLevel))
            {
                if (currentLevel < maxLevel)
                {
                    currentLevel++;
                    _passiveLevels[passiveId] = currentLevel;
                    NotifyLoadoutChanged();
                }
                return currentLevel;
            }

            _passiveLevels[passiveId] = 1;
            NotifyLoadoutChanged();
            return 1;
        }

        public void AddPassive(string passiveId) => AddOrUpgradePassive(passiveId);

        public bool HasPassive(string passiveId) => _passiveLevels.ContainsKey(passiveId);

        public bool RemovePassive(string passiveId)
        {
            if (string.IsNullOrEmpty(passiveId)) return false;
            bool removed = _passiveLevels.Remove(passiveId);
            if (removed) NotifyLoadoutChanged();
            return removed;
        }

        public int GetPassiveLevel(string passiveId)
        {
            return _passiveLevels.TryGetValue(passiveId, out int level) ? level : 0;
        }

        /// <summary>
        /// Regular domain tick to handle health regeneration and active skill cycles.
        /// </summary>
        public void Update(float deltaTime, ISpatialGrid2D enemyGrid, Projectiles.ProjectileManager projectileManager = null)
        {
            if (IsDead || deltaTime <= 0f) return;

            _lastEnemyGrid = enemyGrid;

            if (_invincibilityTimer > 0f)
            {
                _invincibilityTimer = Math.Max(0f, _invincibilityTimer - deltaTime);
            }

            if (_tagBuffTimer > 0f)
            {
                _tagBuffTimer -= deltaTime;
                if (_tagBuffTimer <= 0f)
                {
                    _tagBuffTimer = 0f;
                    _tagCdrBonus = 0f;
                    _tagArmorBonus = 0f;
                    _tagMoveSpeedBonus = 0f;
                    _tagCritBonus = 0f;
                }
            }

            if (_arcaneSurgeTimer > 0f)
            {
                _arcaneSurgeTimer -= deltaTime;
                if (_arcaneSurgeTimer <= 0f)
                {
                    _arcaneSurgeTimer = 0f;
                    _arcaneSurgeCdrBonus = 0f;
                    _arcaneSurgeAttackBonus = 0f;
                }
            }

            if (_pylonBuffTimer > 0f)
            {
                _pylonBuffTimer -= deltaTime;
                if (_pylonBuffTimer <= 0f)
                {
                    _pylonBuffTimer = 0f;
                    _pylonAttackBonus = 0f;
                    _pylonCdrBonus = 0f;
                    _pylonMoveSpeedBonus = 0f;
                }
            }

            TickCombatModifiers(deltaTime);

            _lifeStealWindowTimer += deltaTime;
            if (_lifeStealWindowTimer >= 1.0f)
            {
                _lifeStealWindowTimer = 0f;
                _lifeStealHealedInWindow = 0f;
            }

            // Health regen
            if (Stats.HealthRegen > 0f && CurrentHealth < Stats.MaxHealth)
            {
                Heal(Stats.HealthRegen * deltaTime);
            }

            // Periodic elemental awakening processor tick
            if (SuppressSkills) return;
            AwakeningProcessor.Tick(this, deltaTime, enemyGrid, projectileManager, _eventBus);

            // Update skill context
            _skillContext.CasterPosition = Position;
            _skillContext.AimDirection = AimDirection;
            _skillContext.AimTargetPosition = AimTargetPosition;
            _skillContext.BaseDamage = 10f * Stats.AttackPowerMultiplier * (1f + _auraAttackBonus + _arcaneSurgeAttackBonus + _pylonAttackBonus + _feverAttackBonus + GetEffectiveRelicAttackBonus());
            _skillContext.AreaMultiplier = Stats.AreaMultiplier;
            _skillContext.SpeedMultiplier = Stats.ProjectileSpeedMultiplier;
            _skillContext.DeltaTime = deltaTime;
            _skillContext.TargetGrid = enemyGrid;
            _skillContext.ProjectileManager = projectileManager;
            _skillContext.Random = _random;

            // Execute skills
            for (int i = 0; i < _skills.Count; i++)
            {
                _skills[i].Update(deltaTime, _skillContext);
            }
        }
    }
}
