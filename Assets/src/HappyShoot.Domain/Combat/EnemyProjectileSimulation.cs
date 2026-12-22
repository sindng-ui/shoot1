using System;
using System.Collections.Generic;
using HappyShoot.Domain.Entities;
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
    }

    /// <summary>
    /// Pure C# zero-allocation enemy projectile simulation using O(1) Stack&lt;int&gt; free-list
    /// and swap-back active index list. Handles flight, lifetime, and Carriage -> Core -> Player collisions.
    /// </summary>
    public class EnemyProjectileSimulation
    {
        public const int DefaultCapacity = 96;

        private readonly EnemyProjectileSlot[] _slots;
        private readonly Stack<int> _freeIndices;
        private readonly List<int> _activeIndices;

        public int Capacity => _slots.Length;
        public int ActiveCount => _activeIndices.Count;
        public IReadOnlyList<int> ActiveIndices => _activeIndices;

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
            if (_freeIndices.Count == 0) return -1;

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
                IsActive = true
            };
            _activeIndices.Add(idx);
            return idx;
        }

        public void ClearAll()
        {
            for (int i = _activeIndices.Count - 1; i >= 0; i--)
            {
                int slotIdx = _activeIndices[i];
                _slots[slotIdx].IsActive = false;
                _freeIndices.Push(slotIdx);
                OnSlotDespawned?.Invoke(slotIdx);
            }
            _activeIndices.Clear();
        }

        public void Update(
            float deltaTime,
            PlayerEntity player,
            ArcaneCoreEntity core,
            DimensionalCarriageEntity carriage)
        {
            if (deltaTime <= 0f || _activeIndices.Count == 0) return;

            bool hasPlayer = player != null && !player.IsDead;
            bool hasCore = core != null && core.IsActive && !core.IsDead;
            bool hasCarriage = carriage != null && !carriage.IsDestroyed && !carriage.IsEscaped;
            if (!hasPlayer && !hasCore && !hasCarriage) return;

            Vector2D playerPos = hasPlayer ? player.Position : Vector2D.Zero;
            Vector2D corePos = hasCore ? core.Position : Vector2D.Zero;
            Vector2D carriagePos = hasCarriage ? carriage.Position : Vector2D.Zero;

            for (int i = _activeIndices.Count - 1; i >= 0; i--)
            {
                int slotIdx = _activeIndices[i];
                ref EnemyProjectileSlot p = ref _slots[slotIdx];

                p.Lifetime -= deltaTime;
                if (p.Lifetime <= 0f)
                {
                    DespawnAtActiveIndex(i);
                    continue;
                }

                Vector2D nextPos = p.Position + p.Velocity * deltaTime;
                p.Position = nextPos;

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

        private void DespawnAtActiveIndex(int activeListIndex)
        {
            int slotIdx = _activeIndices[activeListIndex];
            _slots[slotIdx].IsActive = false;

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
