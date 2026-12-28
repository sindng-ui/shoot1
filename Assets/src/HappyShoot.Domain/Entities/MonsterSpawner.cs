using System;
using System.Collections.Generic;
using HappyShoot.Domain.Combat;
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
        private readonly MonsterHazardZoneSimulation _hazardZones = new MonsterHazardZoneSimulation();
        private readonly EventBus _eventBus;
        private int _idCounter = 1000;

        public SpatialGrid2D<MonsterEntity> MonsterGrid => _monsterGrid;
        public IReadOnlyList<MonsterEntity> ActiveMonsters => _activeMonsters;
        public MonsterHazardZoneSimulation HazardZones => _hazardZones;
        public int ActiveCount => _activeMonsters.Count;
        public ArcaneCoreEntity ActiveCore { get; set; }
        public float EnemyTimeScale { get; set; } = 1.0f;
        public float EnemySpeedMultiplier { get; set; } = 1.0f;
        public IBossPhasePolicy ActiveBossPhasePolicy { get; set; }

        /// <summary>
        /// Fired whenever MonsterSpawner creates a subordinate unit internally (Splitter children / Necromancer summons)
        /// so Presentation layers can bind a MonsterView without polling.
        /// </summary>
        public event Action<MonsterEntity> OnSubordinateSpawned;

        public MonsterSpawner(SpatialGrid2D<MonsterEntity> grid, EventBus eventBus = null, int initialPoolSize = 64)
        {
            _monsterGrid = grid ?? throw new ArgumentNullException(nameof(grid));
            _eventBus = eventBus;
            _monsterPool = new ObjectPool<MonsterEntity>(() => new MonsterEntity(), initialCapacity: initialPoolSize);

            _eventBus?.Subscribe<MonsterDiedEvent>(OnMonsterDied);
            _eventBus?.Subscribe<MonsterHazardZoneSpawnedEvent>(OnHazardZoneSpawned);
            _eventBus?.Subscribe<MonsterSummonRequestedEvent>(OnSummonRequested);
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
            if (monster.IsBoss && ActiveBossPhasePolicy != null)
            {
                monster.InitializeBossLifecycle(ActiveBossPhasePolicy);
            }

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
            if (monster.IsBoss && ActiveBossPhasePolicy != null)
            {
                monster.InitializeBossLifecycle(ActiveBossPhasePolicy);
            }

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
            ref readonly MonsterArchetypeSpec spec = ref MonsterArchetypeCatalog.Get(type);
            var def = new MonsterDefinition(
                type, bossName, hp, speed, damage,
                spec.Radius, exp, gold,
                spec.IsRanged, spec.PreferredDistance, spec.AttackInterval, spec.DefaultTargetType);
            float posX = playerPosition.X + 8.0f;
            float posY = playerPosition.Y + 8.0f;
            return SpawnByDefinition(def, new Vector2D(posX, posY));
        }

        /// <summary>
        /// Spawns a named Mid-Boss / Variant Boss from BossEncounterCatalog on top of an existing chassis archetype
        /// while preserving the 29-species MonsterType table (OCP).
        /// </summary>
        public MonsterEntity SpawnBossVariant(
            BossVariantId variantId,
            Vector2D position,
            float hpMultiplier = 1.0f,
            float damageMultiplier = 1.0f,
            IBossPhasePolicy policy = null)
        {
            ref readonly BossVariantSpec spec = ref BossEncounterCatalog.GetVariant(variantId);
            MonsterDefinition chassisDef = MonsterDefinition.GetDefinition(spec.ChassisType);
            MonsterEntity monster = _monsterPool.Spawn();
            monster.InitializeFromDefinition(++_idCounter, chassisDef, position, _eventBus, 1.0f, 1.0f);
            monster.ConfigureAsBossVariant(variantId, hpMultiplier, damageMultiplier, policy ?? ActiveBossPhasePolicy);

            _activeMonsters.Add(monster);
            _monsterGrid.Register(monster);
            return monster;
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
            _hazardZones.Tick(deltaTime, player);
            for (int i = _activeMonsters.Count - 1; i >= 0; i--)
            {
                var monster = _activeMonsters[i];
                if (!monster.IsActive || monster.IsDead)
                {
                    HandleDeathGimmicksBeforeDespawn(monster);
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

        private void OnHazardZoneSpawned(MonsterHazardZoneSpawnedEvent evt)
        {
            _hazardZones.SpawnZone(evt.Kind, evt.Position, evt.Radius, evt.Duration, evt.DamagePerTick);
        }

        private void OnSummonRequested(MonsterSummonRequestedEvent evt)
        {
            if (_activeMonsters.Count >= 1150 || evt.Count <= 0) return;

            MonsterEntity summoner = FindActiveById(evt.SummonerId);
            if (summoner == null || !summoner.IsActive || summoner.IsDead) return;

            int allowed = Math.Min(evt.Count, Math.Max(0, MonsterEntity.MaxMinionsPerNecromancer - summoner.ActiveSummonedCount));
            if (allowed <= 0) return;

            MonsterDefinition def = MonsterArchetypeCatalog.GetBaseDefinition(evt.SummonType);
            for (int i = 0; i < allowed && _activeMonsters.Count < 1150; i++)
            {
                float offsetX = (i == 0 ? -1.1f : 1.1f);
                Vector2D spawnPos = evt.Position + new Vector2D(offsetX, 0.45f);
                var minion = SpawnByDefinition(def, spawnPos, hpMultiplier: 0.75f, damageMultiplier: 0.85f);
                minion.AssignSummonerOwner(summoner.Id);
                summoner.ActiveSummonedCount++;
                OnSubordinateSpawned?.Invoke(minion);
            }
        }

        private MonsterEntity FindActiveById(int id)
        {
            for (int i = 0; i < _activeMonsters.Count; i++)
            {
                if (_activeMonsters[i].Id == id) return _activeMonsters[i];
            }
            return null;
        }

        private void HandleDeathGimmicksBeforeDespawn(MonsterEntity monster)
        {
            if (monster == null) return;

            // Release summoner minion slot if applicable
            if (monster.SummonerOwnerId > 0)
            {
                var owner = FindActiveById(monster.SummonerOwnerId);
                if (owner != null && owner.ActiveSummonedCount > 0) owner.ActiveSummonedCount--;
            }

            // Phase 16 role-specific death gimmicks (0-GC)
            ref readonly MonsterArchetypeSpec spec = ref MonsterArchetypeCatalog.Get(monster.Type);
            switch (spec.SpecialBehavior)
            {
                case MonsterSpecialBehaviorKind.MagmaEmberDeath:
                    _hazardZones.SpawnZone(MonsterHazardKind.MagmaEmber, monster.Position, radius: 1.35f, duration: 1.5f, damagePerTick: Math.Max(5f, monster.ContactDamage * 0.35f));
                    break;

                case MonsterSpecialBehaviorKind.PoisonTrailDenier:
                    _hazardZones.SpawnZone(MonsterHazardKind.PoisonPuddle, monster.Position, radius: 1.65f, duration: 3.0f, damagePerTick: Math.Max(5f, monster.ContactDamage * 0.35f));
                    break;

                case MonsterSpecialBehaviorKind.ObsidianShardBurst:
                    _eventBus?.Publish(new MonsterDeathShardBurstEvent(
                        monster.Position, monster.Type, shardCount: 4,
                        damage: Math.Max(14f, monster.ContactDamage * 0.55f), speed: 4.6f));
                    break;
            }

            // Bonus B: Squad Captain Break — weakening surviving squadmates for 1.5s (+15% damage taken)
            if (monster.IsSquadCaptain && monster.SquadId > 0)
            {
                int weakened = 0;
                int squadId = monster.SquadId;
                for (int i = 0; i < _activeMonsters.Count; i++)
                {
                    var mate = _activeMonsters[i];
                    if (mate != null && mate.Id != monster.Id && mate.IsActive && !mate.IsDead && mate.SquadId == squadId)
                    {
                        mate.ApplyVulnerability(duration: 1.5f, amplify: 0.15f);
                        weakened++;
                    }
                }
                if (weakened > 0)
                {
                    _eventBus?.Publish(new SquadCaptainBrokenEvent(squadId, monster.Position, weakened));
                }
            }

            // Splitter Elite Affix death spawn
            if (monster.HasAffix(LevelDesign.EliteAffixType.Splitter) && _activeMonsters.Count < 1150)
            {
                float childHp = Math.Max(20f, monster.MaxHealth * 0.20f);
                float childSpeed = Math.Max(2.8f, monster.MoveSpeed * 1.25f);
                Vector2D p = monster.Position;
                var c1 = SpawnMonster("분열 슬라임", childHp, childSpeed, Math.Max(6f, monster.ContactDamage * 0.6f), 2, 2, p + new Vector2D(-0.8f, 0.4f), MonsterType.Slime);
                var c2 = SpawnMonster("분열 슬라임", childHp, childSpeed, Math.Max(6f, monster.ContactDamage * 0.6f), 2, 2, p + new Vector2D(0.8f, -0.4f), MonsterType.Slime);
                OnSubordinateSpawned?.Invoke(c1);
                OnSubordinateSpawned?.Invoke(c2);
            }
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
            _hazardZones.ClearAll();
        }
    }
}
