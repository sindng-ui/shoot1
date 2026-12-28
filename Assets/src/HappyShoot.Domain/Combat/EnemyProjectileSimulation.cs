using System;
using System.Collections.Generic;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.Forge;
using HappyShoot.Domain.Skills;
using HappyShoot.Domain.Spatial;

namespace HappyShoot.Domain.Combat
{
    public enum EnemyProjectileKind
    {
        Bone = 0,
        DarkSlash = 1,
        SoulOrb = 2,
        MortarShell = 3,
        BossFlame = 4
    }

    public struct EnemyProjectileSlot
    {
        public Vector2D Position;
        public Vector2D Velocity;
        public float Damage;
        public float Lifetime;
        public float HitRadiusSqr;
        public EnemyProjectileKind Kind;
        public bool IsActive;
        public bool IsReflected;
        public bool IsBossOrElite;
    }

    /// <summary>
    /// Pure C# zero-allocation enemy projectile simulation using O(1) Stack&lt;int&gt; free-list
    /// and swap-back active index list. Handles flight, ChronoStasis time dilation,
    /// MirrorReflector homing deflection back into monsters, and Carriage -> Core -> Player collisions.
    /// </summary>
    public class EnemyProjectileSimulation
    {
        public const int DefaultCapacity = 96;
        public const int DefaultMaxNonBossActiveProjectiles = 18;
        public const float DefaultNonBossGlobalFireCooldown = 0.22f;

        private readonly EnemyProjectileSlot[] _slots;
        private readonly Stack<int> _freeIndices;
        private readonly List<int> _activeIndices;
        private readonly List<ISpatialEntity> _reflectQueryBuffer = new List<ISpatialEntity>(24);
        private float _nonBossFireCooldownTimer;

        public int Capacity => _slots.Length;
        public int ActiveCount => _activeIndices.Count;
        public int MaxNonBossActiveProjectiles { get; set; } = DefaultMaxNonBossActiveProjectiles;
        public float NonBossGlobalFireCooldown { get; set; } = DefaultNonBossGlobalFireCooldown;
        public IReadOnlyList<int> ActiveIndices => _activeIndices;

        public int ActiveNonBossCount
        {
            get
            {
                int count = 0;
                for (int i = 0; i < _activeIndices.Count; i++)
                {
                    ref readonly var slot = ref _slots[_activeIndices[i]];
                    if (slot.IsActive && !slot.IsReflected && !slot.IsBossOrElite) count++;
                }
                return count;
            }
        }

        public bool CanSpawnNonBossProjectile()
        {
            return _nonBossFireCooldownTimer <= 0f && ActiveNonBossCount < MaxNonBossActiveProjectiles;
        }

        public event Action<int> OnSlotDespawned;

        public EnemyProjectileSimulation(int capacity = DefaultCapacity)
        {
            if (capacity <= 0) throw new ArgumentOutOfRangeException(nameof(capacity));
            _slots = new EnemyProjectileSlot[capacity];
            _freeIndices = new Stack<int>(capacity);
            _activeIndices = new List<int>(capacity);

            for (int i = capacity - 1; i >= 0; i--)
            {
                _freeIndices.Push(i);
            }
        }

        public ref readonly EnemyProjectileSlot GetSlot(int index) => ref _slots[index];

        public int Spawn(
            Vector2D spawnPos,
            Vector2D direction,
            float speed,
            float damage,
            float lifetime,
            float hitRadiusSqr,
            EnemyProjectileKind kind)
        {
            return Spawn(spawnPos, direction, speed, damage, lifetime, hitRadiusSqr, kind, isBossOrElite: false, enforceNonBossBudget: false);
        }

        public int Spawn(
            Vector2D spawnPos,
            Vector2D direction,
            float speed,
            float damage,
            float lifetime,
            float hitRadiusSqr,
            EnemyProjectileKind kind,
            bool isBossOrElite,
            bool enforceNonBossBudget = false)
        {
            if (_freeIndices.Count == 0) return -1;
            if (enforceNonBossBudget && !isBossOrElite && !CanSpawnNonBossProjectile()) return -1;

            Vector2D dir = direction.SqrMagnitude < 0.001f ? Vector2D.Left : direction.Normalized;
            int idx = _freeIndices.Pop();
            _slots[idx] = new EnemyProjectileSlot
            {
                Position = spawnPos,
                Velocity = dir * speed,
                Damage = damage,
                Lifetime = lifetime,
                HitRadiusSqr = hitRadiusSqr,
                Kind = kind,
                IsActive = true,
                IsReflected = false,
                IsBossOrElite = isBossOrElite
            };
            _activeIndices.Add(idx);
            if (enforceNonBossBudget && !isBossOrElite)
            {
                _nonBossFireCooldownTimer = NonBossGlobalFireCooldown;
            }
            return idx;
        }

        public int ClearEnemyProjectilesInRadius(Vector2D center, float radius, EventBus eventBus = null)
        {
            if (radius <= 0f || _activeIndices.Count == 0) return 0;
            float rSqr = radius * radius;
            int cleared = 0;

            for (int i = _activeIndices.Count - 1; i >= 0; i--)
            {
                int slotIdx = _activeIndices[i];
                ref readonly var slot = ref _slots[slotIdx];
                if (!slot.IsActive || slot.IsReflected) continue;

                if (Vector2D.SqrDistance(center, slot.Position) <= rSqr)
                {
                    DespawnAtActiveIndex(i);
                    cleared++;
                }
            }

            if (cleared > 0)
            {
                eventBus?.Publish(new PlaySoundEvent(SoundEffectType.ShieldBlock, 0.85f));
            }
            return cleared;
        }

        public void ClearAll()
        {
            for (int i = _activeIndices.Count - 1; i >= 0; i--)
            {
                int slotIdx = _activeIndices[i];
                _slots[slotIdx].IsActive = false;
                _slots[slotIdx].IsReflected = false;
                _slots[slotIdx].IsBossOrElite = false;
                _freeIndices.Push(slotIdx);
                OnSlotDespawned?.Invoke(slotIdx);
            }
            _activeIndices.Clear();
            _nonBossFireCooldownTimer = 0f;
        }

        public void Update(
            float deltaTime,
            PlayerEntity player,
            ArcaneCoreEntity core,
            DimensionalCarriageEntity carriage)
        {
            Update(deltaTime, player, core, carriage, monsterGrid: null, eventBus: null, enemyTimeScale: 1.0f);
        }

        public void Update(
            float deltaTime,
            PlayerEntity player,
            ArcaneCoreEntity core,
            DimensionalCarriageEntity carriage,
            ISpatialGrid2D monsterGrid,
            EventBus eventBus = null,
            float enemyTimeScale = 1.0f)
        {
            if (deltaTime <= 0f) return;
            if (_nonBossFireCooldownTimer > 0f)
            {
                _nonBossFireCooldownTimer = Math.Max(0f, _nonBossFireCooldownTimer - deltaTime);
            }
            if (_activeIndices.Count == 0) return;

            bool hasPlayer = player != null && !player.IsDead;
            bool hasCore = core != null && core.IsActive && !core.IsDead;
            bool hasCarriage = carriage != null && !carriage.IsDestroyed && !carriage.IsEscaped;
            if (!hasPlayer && !hasCore && !hasCarriage && monsterGrid == null) return;

            Vector2D playerPos = hasPlayer ? player.Position : Vector2D.Zero;
            Vector2D corePos = hasCore ? core.Position : Vector2D.Zero;
            Vector2D carriagePos = hasCarriage ? carriage.Position : Vector2D.Zero;
            float clampedTimeScale = Math.Clamp(enemyTimeScale, 0.05f, 3.0f);

            for (int i = _activeIndices.Count - 1; i >= 0; i--)
            {
                int slotIdx = _activeIndices[i];
                ref EnemyProjectileSlot p = ref _slots[slotIdx];

                float stepDt = p.IsReflected ? deltaTime : (deltaTime * clampedTimeScale);
                p.Lifetime -= stepDt;
                if (p.Lifetime <= 0f)
                {
                    DespawnAtActiveIndex(i);
                    continue;
                }

                Vector2D nextPos = p.Position + p.Velocity * stepDt;
                p.Position = nextPos;

                // Reflected friendly projectile: homes into monsters and detonates on impact!
                if (p.IsReflected)
                {
                    if (monsterGrid != null && TryHitMonsterWithReflected(ref p, player, monsterGrid, eventBus))
                    {
                        DespawnAtActiveIndex(i);
                    }
                    continue;
                }

                // 0. Mirror Reflector / Prism Counter deflection check (before hitting player!)
                if (hasPlayer && player.TryReflectEnemyProjectile(nextPos, out Vector2D reflectNormal, out float dmgMult))
                {
                    ReflectSlot(ref p, nextPos, reflectNormal, dmgMult, monsterGrid, eventBus);
                    continue;
                }

                // 1. Dimensional Carriage collision during Rail-Shooter escape
                if (hasCarriage)
                {
                    float wdx = nextPos.X - carriagePos.X;
                    float wdy = nextPos.Y - carriagePos.Y;
                    if (wdx * wdx + wdy * wdy <= (p.HitRadiusSqr + 1.82f))
                    {
                        carriage.TakeDamage(p.Damage);
                        DespawnAtActiveIndex(i);
                        continue;
                    }
                }

                // 2. Arcane Core collision if active
                if (hasCore)
                {
                    float cdx = nextPos.X - corePos.X;
                    float cdy = nextPos.Y - corePos.Y;
                    if (cdx * cdx + cdy * cdy <= (p.HitRadiusSqr + 0.64f))
                    {
                        core.TakeDamage(p.Damage);
                        DespawnAtActiveIndex(i);
                        continue;
                    }
                }

                // 3. Player collision
                if (hasPlayer)
                {
                    float dx = nextPos.X - playerPos.X;
                    float dy = nextPos.Y - playerPos.Y;
                    if (dx * dx + dy * dy <= p.HitRadiusSqr)
                    {
                        player.TakeDamage(p.Damage);
                        DespawnAtActiveIndex(i);
                    }
                }
            }
        }

        private void ReflectSlot(
            ref EnemyProjectileSlot p,
            Vector2D origin,
            Vector2D fallbackNormal,
            float dmgMult,
            ISpatialGrid2D monsterGrid,
            EventBus eventBus)
        {
            p.IsReflected = true;
            p.Lifetime = 3.0f;
            float prevSpeed = p.Velocity.Magnitude;
            float boostedSpeed = Math.Max(9.0f, prevSpeed * 1.9f);
            p.Damage = Math.Max(15f, p.Damage * dmgMult);

            Vector2D aimDir = fallbackNormal.SqrMagnitude > 0.001f ? fallbackNormal.Normalized : Vector2D.Right;
            if (monsterGrid != null)
            {
                int count = monsterGrid.QueryRadiusNonAlloc(origin, 14.0f, _reflectQueryBuffer);
                float bestDistSqr = float.MaxValue;
                for (int j = 0; j < count; j++)
                {
                    if (_reflectQueryBuffer[j] is MonsterEntity m && m.IsActive && !m.IsDead)
                    {
                        float d2 = Vector2D.SqrDistance(origin, m.Position);
                        if (d2 < bestDistSqr && d2 > 0.01f)
                        {
                            bestDistSqr = d2;
                            aimDir = (m.Position - origin).Normalized;
                        }
                    }
                }
            }

            p.Velocity = aimDir * boostedSpeed;
            eventBus?.Publish(new ProjectileReflectedEvent(origin, p.Damage, p.Kind));
            eventBus?.Publish(new PlaySoundEvent(SoundEffectType.ShieldBlock, 0.90f));
        }

        /// <summary>
        /// Zero-GC single-shot projectile interception used by Solar Wheel's 0.85s defensive pulse.
        /// Despawns the closest non-reflected enemy projectile within radius around center.
        /// </summary>
        public bool TryInterceptSingleEnemyProjectile(Vector2D center, float radius, EventBus eventBus = null)
        {
            if (radius <= 0f || _activeIndices.Count == 0) return false;

            float radiusSqr = radius * radius;
            int bestActiveIdx = -1;
            float bestDistSqr = float.MaxValue;

            for (int i = 0; i < _activeIndices.Count; i++)
            {
                int slotIdx = _activeIndices[i];
                ref var slot = ref _slots[slotIdx];
                if (!slot.IsActive || slot.IsReflected) continue;

                float dx = slot.Position.X - center.X;
                float dy = slot.Position.Y - center.Y;
                float d2 = dx * dx + dy * dy;
                if (d2 <= radiusSqr && d2 < bestDistSqr)
                {
                    bestDistSqr = d2;
                    bestActiveIdx = i;
                }
            }

            if (bestActiveIdx < 0) return false;

            DespawnAtActiveIndex(bestActiveIdx);
            eventBus?.Publish(new PlaySoundEvent(SoundEffectType.ShieldBlock, 0.55f));
            return true;
        }

        private bool TryHitMonsterWithReflected(
            ref EnemyProjectileSlot p,
            PlayerEntity player,
            ISpatialGrid2D monsterGrid,
            EventBus eventBus)
        {
            int count = monsterGrid.QueryRadiusNonAlloc(p.Position, 1.05f, _reflectQueryBuffer);
            for (int j = 0; j < count; j++)
            {
                if (_reflectQueryBuffer[j] is MonsterEntity m && m.IsActive && !m.IsDead)
                {
                    float hitR = m.Radius + 0.55f;
                    if (Vector2D.SqrDistance(p.Position, m.Position) <= hitR * hitR)
                    {
                        CombatHitResolver.ResolveHit(
                            player, m, p.Damage, DamageType.Lightning, p.Position,
                            monsterGrid, eventBus, RuneModifiers.None, "mirror_reflect", isBonusProc: true);
                        if (m.IsBoss && m.IsActive && !m.IsDead)
                        {
                            m.ApplyBossBreakDamage(BossBreakSource.ReflectedProjectile);
                        }
                        return true;
                    }
                }
            }
            return false;
        }

        private void DespawnAtActiveIndex(int activeListIndex)
        {
            int slotIdx = _activeIndices[activeListIndex];
            _slots[slotIdx].IsActive = false;
            _slots[slotIdx].IsReflected = false;
            _slots[slotIdx].IsBossOrElite = false;

            int last = _activeIndices.Count - 1;
            if (activeListIndex != last)
            {
                _activeIndices[activeListIndex] = _activeIndices[last];
            }
            _activeIndices.RemoveAt(last);

            _freeIndices.Push(slotIdx);
            OnSlotDespawned?.Invoke(slotIdx);
        }
    }
}
