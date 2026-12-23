using System;
using System.Collections.Generic;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.Forge;
using HappyShoot.Domain.Gems;
using HappyShoot.Domain.Session;
using HappyShoot.Domain.Skills;
using HappyShoot.Domain.Spatial;
using HappyShoot.Domain.Stats;

namespace HappyShoot.Domain.World
{
    /// <summary>
    /// Zero-GC Pure C# tactical field object manager (16-slot fixed pool, max 5 concurrent active objects).
    /// Handles spawning, barrel ignition/chain detonation with Burn + Elemental Reaction combos,
    /// Healing Shrines, Power Pylons, and Gold Magnet Obelisks.
    /// </summary>
    public sealed class FieldObjectManager
    {
        public const int MaxPoolCapacity = 16;
        public const int MaxConcurrentActive = 5;
        public const float DefaultSpawnInterval = 15.0f;
        public const float BarrelBlastRadius = 4.8f;
        public const float BarrelChainRadius = 5.0f;
        public const float BarrelBaseDamage = 180f;
        public const int ObeliskBonusGold = 80;
        public const float ObeliskVacuumRadius = 14.0f;

        private readonly FieldObjectEntity[] _pool = new FieldObjectEntity[MaxPoolCapacity];
        private readonly List<FieldObjectEntity> _activeObjects = new List<FieldObjectEntity>(MaxPoolCapacity);
        private readonly List<ISpatialEntity> _queryBuffer = new List<ISpatialEntity>(64);
        private readonly EventBus _eventBus;
        private readonly Random _random;

        private int _idCounter = 30000;
        private float _spawnTimer = 6.0f; // First tactical object appears quickly after run start

        public IReadOnlyList<FieldObjectEntity> ActiveObjects => _activeObjects;
        public int ActiveCount => _activeObjects.Count;

        public FieldObjectManager(EventBus eventBus = null, int? seed = null)
        {
            _eventBus = eventBus;
            _random = seed.HasValue ? new Random(seed.Value) : new Random();
            for (int i = 0; i < MaxPoolCapacity; i++)
            {
                _pool[i] = new FieldObjectEntity();
            }
        }

        public FieldObjectEntity SpawnObject(FieldObjectType type, Vector2D position)
        {
            FieldObjectEntity slot = AcquireFreeSlot();
            if (slot == null) return null;

            slot.Spawn(++_idCounter, type, position);
            _activeObjects.Add(slot);
            _eventBus?.Publish(new FieldObjectSpawnedEvent(slot.Id, type, position));
            return slot;
        }

        /// <summary>
        /// Ignites any active Explosive Barrels within radius of a skill hit or player dash.
        /// </summary>
        public int TryIgniteBarrelsNear(Vector2D origin, float radius, float fuseDuration = 0.25f)
        {
            float rSqr = radius * radius;
            int ignited = 0;
            for (int i = 0; i < _activeObjects.Count; i++)
            {
                var obj = _activeObjects[i];
                if (!obj.IsActive || obj.Type != FieldObjectType.ExplosiveBarrel || obj.IsFusing) continue;
                if (Vector2D.SqrDistance(obj.Position, origin) <= rSqr)
                {
                    obj.IgniteFuse(fuseDuration);
                    ignited++;
                }
            }
            return ignited;
        }

        public void Update(
            float deltaTime,
            PlayerEntity leader,
            ExpeditionParty party,
            ISpatialGrid2D monsterGrid,
            GemManager gemManager,
            GameSessionEntity session,
            bool allowAutoSpawn = true)
        {
            if (deltaTime <= 0f || leader == null || leader.IsDead) return;

            if (allowAutoSpawn && (session == null || session.AllowFieldObjects))
            {
                _spawnTimer -= deltaTime;
                if (_spawnTimer <= 0f)
                {
                    _spawnTimer = DefaultSpawnInterval;
                    if (_activeObjects.Count < MaxConcurrentActive)
                    {
                        SpawnRandomNearPlayer(leader.Position);
                    }
                }
            }

            Vector2D playerPos = leader.Position;

            for (int i = _activeObjects.Count - 1; i >= 0; i--)
            {
                var obj = _activeObjects[i];
                if (!obj.IsActive)
                {
                    RemoveActiveSwapBack(i);
                    continue;
                }

                // Despawn far-behind objects (> 30m) so arena stays fresh around the player
                if (!obj.IsFusing && !obj.IsAuraActive && Vector2D.SqrDistance(obj.Position, playerPos) > 900f)
                {
                    obj.Consume();
                    RemoveActiveSwapBack(i);
                    continue;
                }

                if (obj.Type == FieldObjectType.ExplosiveBarrel)
                {
                    // Player dashing or touching barrel ignites it
                    if (!obj.IsFusing && Vector2D.SqrDistance(obj.Position, playerPos) <= obj.InteractionRadius * obj.InteractionRadius)
                    {
                        obj.IgniteFuse(0.25f);
                    }

                    if (obj.AdvanceFuse(deltaTime))
                    {
                        DetonateBarrel(obj, leader, monsterGrid);
                        RemoveActiveSwapBack(i);
                        continue;
                    }
                }
                else if (obj.IsAuraActive)
                {
                    if (Vector2D.SqrDistance(obj.Position, playerPos) <= obj.AuraRadius * obj.AuraRadius)
                    {
                        leader.SetFieldPylonBuff(1.5f, attackBonus: 0.30f, cdrBonus: 0.20f, moveSpeedBonus: 0.15f);
                    }
                    if (obj.TickAura(deltaTime))
                    {
                        RemoveActiveSwapBack(i);
                        continue;
                    }
                }
                else
                {
                    bool inside = Vector2D.SqrDistance(obj.Position, playerPos) <= obj.InteractionRadius * obj.InteractionRadius;
                    if (obj.AdvanceChannel(deltaTime, inside))
                    {
                        ActivateInteractiveObject(obj, leader, party, gemManager, session);
                        if (!obj.IsActive)
                        {
                            RemoveActiveSwapBack(i);
                            continue;
                        }
                    }
                }

                if (obj.TickLifetime(deltaTime))
                {
                    RemoveActiveSwapBack(i);
                }
            }
        }

        private void DetonateBarrel(FieldObjectEntity barrel, PlayerEntity leader, ISpatialGrid2D monsterGrid)
        {
            Vector2D pos = barrel.Position;
            barrel.Consume();

            float ap = leader != null ? leader.Stats.AttackPowerMultiplier : 1.0f;
            float blastDmg = BarrelBaseDamage * ap;
            int hitCount = 0;

            if (monsterGrid != null)
            {
                int count = monsterGrid.QueryRadiusNonAlloc(pos, BarrelBlastRadius, _queryBuffer);
                for (int i = 0; i < count; i++)
                {
                    if (_queryBuffer[i] is MonsterEntity m && m.IsActive && !m.IsDead)
                    {
                        // Resolve Fireball hit first (triggers Melt/Overload if chilled/shocked!), then apply 5s Burn
                        CombatHitResolver.ResolveHit(
                            leader, m, blastDmg, DamageType.Fireball, pos, monsterGrid, _eventBus,
                            RuneModifiers.None, "field_barrel", isBonusProc: false);
                        if (m.IsActive && !m.IsDead)
                        {
                            m.ApplyBurn(5.0f, blastDmg * 0.08f);
                        }
                        hitCount++;
                    }
                }
            }

            // Chain-ignite neighboring explosive barrels within 5.0m (0.15s fuse)
            TryIgniteBarrelsNear(pos, BarrelChainRadius, fuseDuration: 0.15f);

            DamageMeterTracker.ActiveTracker?.RecordFieldObjectActivated();
            _eventBus?.Publish(new FieldObjectExplodedEvent(barrel.Id, pos, BarrelBlastRadius, blastDmg, hitCount));
            _eventBus?.Publish(new FieldObjectActivatedEvent(barrel.Id, FieldObjectType.ExplosiveBarrel, pos, hitCount));
            _eventBus?.Publish(new FireballExplodedEvent(pos, BarrelBlastRadius, blastDmg));
            _eventBus?.Publish(new PlaySoundEvent(SoundEffectType.SupernovaBlast, 0.95f));
        }

        private void ActivateInteractiveObject(
            FieldObjectEntity obj,
            PlayerEntity leader,
            ExpeditionParty party,
            GemManager gemManager,
            GameSessionEntity session)
        {
            int affected = 0;
            switch (obj.Type)
            {
                case FieldObjectType.HealingShrine:
                    if (party != null)
                    {
                        party.HealAllMembers(0.35f);
                        party.ReduceDownedReviveTimers(8.0f);
                        affected = party.GetAliveUnlockedCount();
                    }
                    else if (leader != null)
                    {
                        leader.Heal(leader.Stats.MaxHealth * 0.35f);
                        affected = 1;
                    }
                    obj.Consume();
                    _eventBus?.Publish(new PlaySoundEvent(SoundEffectType.LevelUp, 0.85f));
                    break;

                case FieldObjectType.PowerPylon:
                    obj.ActivateAura(10.0f);
                    leader?.SetFieldPylonBuff(1.5f, attackBonus: 0.30f, cdrBonus: 0.20f, moveSpeedBonus: 0.15f);
                    affected = 1;
                    _eventBus?.Publish(new PlaySoundEvent(SoundEffectType.WeaponEvolve, 0.80f));
                    break;

                case FieldObjectType.GoldMagnetObelisk:
                    session?.AddGold(ObeliskBonusGold);
                    affected = gemManager != null ? gemManager.TriggerRadiusVacuum(obj.Position, ObeliskVacuumRadius) : 0;
                    obj.Consume();
                    _eventBus?.Publish(new PlaySoundEvent(SoundEffectType.ChestOpen, 0.90f));
                    break;
            }

            DamageMeterTracker.ActiveTracker?.RecordFieldObjectActivated();
            _eventBus?.Publish(new FieldObjectActivatedEvent(obj.Id, obj.Type, obj.Position, affected));
        }

        private void SpawnRandomNearPlayer(Vector2D playerPos)
        {
            double angle = _random.NextDouble() * Math.PI * 2.0;
            float dist = 6.5f + (float)_random.NextDouble() * 6.0f;
            var pos = new Vector2D(playerPos.X + (float)Math.Cos(angle) * dist, playerPos.Y + (float)Math.Sin(angle) * dist);

            int roll = _random.Next(100);
            FieldObjectType type = roll < 42
                ? FieldObjectType.ExplosiveBarrel
                : (roll < 69 ? FieldObjectType.HealingShrine
                    : (roll < 94 ? FieldObjectType.PowerPylon : FieldObjectType.GoldMagnetObelisk));

            SpawnObject(type, pos);
        }

        private FieldObjectEntity AcquireFreeSlot()
        {
            for (int i = 0; i < MaxPoolCapacity; i++)
            {
                if (!_pool[i].IsActive) return _pool[i];
            }
            return null;
        }

        private void RemoveActiveSwapBack(int index)
        {
            int last = _activeObjects.Count - 1;
            if (index != last) _activeObjects[index] = _activeObjects[last];
            _activeObjects.RemoveAt(last);
        }

        public void ClearAll()
        {
            for (int i = 0; i < _activeObjects.Count; i++) _activeObjects[i].Consume();
            _activeObjects.Clear();
            _spawnTimer = 6.0f;
        }
    }
}
