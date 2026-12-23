using System;
using System.Collections.Generic;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.Pool;
using HappyShoot.Domain.Spatial;

namespace HappyShoot.Domain.Entities
{
    /// <summary>
    /// Manages zero-allocation monster spawning, pooling, archetypes, and spatial grid updates.
    /// </summary>
    public class MonsterSpawner
    {
        private readonly ObjectPool<MonsterEntity> _monsterPool;
        private readonly SpatialGrid2D<MonsterEntity> _monsterGrid;
        private readonly List<MonsterEntity> _activeMonsters = new List<MonsterEntity>(1280);
        private readonly EventBus _eventBus;
        private int _idCounter = 1000;

        public SpatialGrid2D<MonsterEntity> MonsterGrid => _monsterGrid;
        public IReadOnlyList<MonsterEntity> ActiveMonsters => _activeMonsters;
        public int ActiveCount => _activeMonsters.Count;
        public ArcaneCoreEntity ActiveCore { get; set; }
        public float EnemyTimeScale { get; set; } = 1.0f;
        public float EnemySpeedMultiplier { get; set; } = 1.0f;

        public MonsterSpawner(SpatialGrid2D<MonsterEntity> grid, EventBus eventBus = null, int initialPoolSize = 64)
        {
            _monsterGrid = grid ?? throw new ArgumentNullException(nameof(grid));
            _eventBus = eventBus;
            _monsterPool = new ObjectPool<MonsterEntity>(() => new MonsterEntity(), initialCapacity: initialPoolSize);

            _eventBus?.Subscribe<MonsterDiedEvent>(OnMonsterDied);
        }

        /// <summary>
        /// Spawns a monster at the specified position using raw stats (legacy support).
        /// </summary>
        public MonsterEntity SpawnMonster(
            string typeName,
            float maxHealth,
            float moveSpeed,
            float contactDamage,
            int expValue,
            int goldValue,
            Vector2D position)
        {
            return SpawnMonster(typeName, maxHealth, moveSpeed, contactDamage, expValue, goldValue, position, MonsterType.Slime);
        }

        public MonsterEntity SpawnMonster(
            string typeName,
            float maxHealth,
            float moveSpeed,
            float contactDamage,
            int expValue,
            int goldValue,
            Vector2D position,
            MonsterType type)
        {
            MonsterEntity monster = _monsterPool.Spawn();
            monster.Initialize(
                id: ++_idCounter,
                typeName: typeName,
                maxHealth: maxHealth,
                moveSpeed: moveSpeed,
                contactDamage: contactDamage,
                expValue: expValue,
                goldValue: goldValue,
                startPosition: position,
                eventBus: _eventBus,
                type: type
            );

            _activeMonsters.Add(monster);
            _monsterGrid.Register(monster);
            return monster;
        }

        /// <summary>
        /// Spawns a monster defined by MonsterDefinition.
        /// </summary>
        public MonsterEntity SpawnByDefinition(MonsterDefinition def, Vector2D position, float hpMultiplier = 1.0f, float damageMultiplier = 1.0f)
        {
            MonsterEntity monster = _monsterPool.Spawn();
            monster.InitializeFromDefinition(++_idCounter, def, position, _eventBus, hpMultiplier, damageMultiplier);

            _activeMonsters.Add(monster);
            _monsterGrid.Register(monster);
            return monster;
        }

        /// <summary>
        /// Spawns a monster along the circumference of a circle around the player.
        /// </summary>
        public MonsterEntity SpawnAroundPlayer(
            Vector2D playerPosition,
            float spawnRadius,
            float angleRadians,
            string typeName = "Slime",
            float maxHealth = 20f,
            float moveSpeed = 2.5f,
            float contactDamage = 5f,
            int expValue = 1,
            int goldValue = 1)
        {
            float posX = playerPosition.X + (float)Math.Cos(angleRadians) * spawnRadius;
            float posY = playerPosition.Y + (float)Math.Sin(angleRadians) * spawnRadius;
            return SpawnMonster(typeName, maxHealth, moveSpeed, contactDamage, expValue, goldValue, new Vector2D(posX, posY));
        }

        /// <summary>
        /// Spawns a specific archetype around the player.
        /// </summary>
        public MonsterEntity SpawnDefinitionAroundPlayer(
            Vector2D playerPosition,
            float spawnRadius,
            float angleRadians,
            MonsterDefinition def,
            float hpMultiplier = 1.0f)
        {
            float posX = playerPosition.X + (float)Math.Cos(angleRadians) * spawnRadius;
            float posY = playerPosition.Y + (float)Math.Sin(angleRadians) * spawnRadius;
            return SpawnByDefinition(def, new Vector2D(posX, posY), hpMultiplier);
        }

        /// <summary>
        /// Spawns a Boss monster at a specific offset from the player.
        /// </summary>
        public MonsterEntity SpawnBoss(Vector2D playerPosition, string bossName, float hp, float speed, float damage, int exp = 50, int gold = 100, MonsterType type = MonsterType.Boss)
        {
            MonsterDefinition def;
            switch (type)
            {
                case MonsterType.Boss3:
                    def = MonsterDefinition.CreateBoss3(bossName, hp, speed, damage, exp, gold);
                    break;
                case MonsterType.Boss2:
                    def = MonsterDefinition.CreateBoss2(bossName, hp, speed, damage, exp, gold);
                    break;
                default:
                    def = MonsterDefinition.CreateBoss(bossName, hp, speed, damage, exp, gold);
                    break;
            }
            float posX = playerPosition.X + 8.0f;
            float posY = playerPosition.Y + 8.0f;
            return SpawnByDefinition(def, new Vector2D(posX, posY));
        }

        /// <summary>
        /// Updates all active monsters AI, attacks the player if in contact, and updates spatial grid.
        /// </summary>
        public void Update(PlayerEntity player, float deltaTime)
        {
            Update(player, ActiveCore, deltaTime);
        }

        public void Update(PlayerEntity player, ArcaneCoreEntity core, float deltaTime)
        {
            if (player == null) return;

            int bowlingBudget = 8;
            float aiScale = Math.Clamp(EnemyTimeScale * EnemySpeedMultiplier, 0.05f, 3.0f);
            for (int i = _activeMonsters.Count - 1; i >= 0; i--)
            {
                var monster = _activeMonsters[i];
                if (!monster.IsActive || monster.IsDead)
                {
                    HandleAffixOnDeathBeforeDespawn(monster);
                    DespawnMonster(monster, i);
                    continue;
                }

                monster.UpdateAI(player, core, deltaTime, aiScale);
                if (bowlingBudget > 0 && monster.IsActive && !monster.IsDead)
                {
                    monster.TryResolveKnockbackBowling(_monsterGrid, ref bowlingBudget);
                }

                _monsterGrid.UpdatePosition(monster);
            }
        }

        /// <summary>
        /// Updates all active monsters AI and spatial grid coordinates (Vector2D target overload).
        /// </summary>
        public void Update(Vector2D playerPosition, float deltaTime)
        {
            int bowlingBudget = 8;
            for (int i = _activeMonsters.Count - 1; i >= 0; i--)
            {
                var monster = _activeMonsters[i];
                if (!monster.IsActive || monster.IsDead)
                {
                    DespawnMonster(monster, i);
                    continue;
                }

                monster.UpdateAI(playerPosition, deltaTime);
                if (bowlingBudget > 0 && monster.IsActive && !monster.IsDead)
                {
                    monster.TryResolveKnockbackBowling(_monsterGrid, ref bowlingBudget);
                }
                _monsterGrid.UpdatePosition(monster);
            }
        }

        private void OnMonsterDied(MonsterDiedEvent evt)
        {
            // Cleaned up on next update loop or explicit call
        }

        private void HandleAffixOnDeathBeforeDespawn(MonsterEntity monster)
        {
            if (monster == null || monster.Affix != LevelDesign.EliteAffixType.Splitter) return;
            if (_activeMonsters.Count >= 1150) return;

            float childHp = Math.Max(20f, monster.MaxHealth * 0.20f);
            float childSpeed = Math.Max(2.8f, monster.MoveSpeed * 1.25f);
            Vector2D p = monster.Position;
            SpawnMonster("분열 슬라임", childHp, childSpeed, Math.Max(6f, monster.ContactDamage * 0.6f), 2, 2, p + new Vector2D(-0.8f, 0.4f), MonsterType.Slime);
            SpawnMonster("분열 슬라임", childHp, childSpeed, Math.Max(6f, monster.ContactDamage * 0.6f), 2, 2, p + new Vector2D(0.8f, -0.4f), MonsterType.Slime);
        }

        private void DespawnMonster(MonsterEntity monster, int index)
        {
            _monsterGrid.Unregister(monster);
            int lastIdx = _activeMonsters.Count - 1;
            if (index != lastIdx)
            {
                _activeMonsters[index] = _activeMonsters[lastIdx];
            }
            _activeMonsters.RemoveAt(lastIdx);
            _monsterPool.Despawn(monster);
        }

        public void Despawn(MonsterEntity monster)
        {
            if (monster == null) return;
            int idx = _activeMonsters.IndexOf(monster);
            if (idx >= 0)
            {
                DespawnMonster(monster, idx);
            }
        }

        public void DespawnAll()
        {
            for (int i = _activeMonsters.Count - 1; i >= 0; i--)
            {
                var monster = _activeMonsters[i];
                _monsterGrid.Unregister(monster);
                _monsterPool.Despawn(monster);
            }
            _activeMonsters.Clear();
        }
    }
}
