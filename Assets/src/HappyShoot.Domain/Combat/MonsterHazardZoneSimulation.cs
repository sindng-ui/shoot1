using System;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.Spatial;

namespace HappyShoot.Domain.Combat
{
    public struct ActiveMonsterHazardZone
    {
        public int Id;
        public MonsterHazardKind Kind;
        public Vector2D Position;
        public float Radius;
        public float Duration;
        public float Remaining;
        public float DamagePerTick;
        public float NextDamageTick;
        public bool IsActive;
    }

    /// <summary>
    /// Pure C# zero-GC fixed-pool ground hazard simulation for non-boss monster roles:
    /// ToxicSpider PoisonPuddle (3.0s), MagmaSlime MagmaEmber (1.5s), and Necromancer SummonCircle (0.5s).
    /// Strictly capped at MaxZones = 24 (recycles oldest slot O(1) to preserve visibility and 60fps).
    /// </summary>
    public sealed class MonsterHazardZoneSimulation
    {
        public const int MaxZones = 24;
        public const float DamageTickInterval = 0.50f;

        private readonly ActiveMonsterHazardZone[] _zones = new ActiveMonsterHazardZone[MaxZones];
        private int _activeCount;
        private int _nextId = 1;

        public int ActiveCount => _activeCount;

        public ref readonly ActiveMonsterHazardZone GetActiveZone(int index) => ref _zones[index];

        public int SpawnZone(MonsterHazardKind kind, Vector2D position, float radius, float duration, float damagePerTick)
        {
            if (radius <= 0f || duration <= 0f) return -1;

            int slotIndex;
            if (_activeCount < MaxZones)
            {
                slotIndex = _activeCount++;
            }
            else
            {
                // Recycle the slot with the least remaining lifetime (O(24), strictly 0-GC)
                slotIndex = 0;
                float minRem = _zones[0].Remaining;
                for (int i = 1; i < MaxZones; i++)
                {
                    if (_zones[i].Remaining < minRem)
                    {
                        minRem = _zones[i].Remaining;
                        slotIndex = i;
                    }
                }
            }

            int id = _nextId++;
            _zones[slotIndex] = new ActiveMonsterHazardZone
            {
                Id = id,
                Kind = kind,
                Position = position,
                Radius = radius,
                Duration = duration,
                Remaining = duration,
                DamagePerTick = Math.Max(0f, damagePerTick),
                NextDamageTick = 0.15f,
                IsActive = true
            };
            return id;
        }

        public void Tick(float deltaTime, PlayerEntity player)
        {
            if (deltaTime <= 0f || _activeCount == 0) return;

            bool canDamagePlayer = player != null && !player.IsDead && !player.IsGodMode;
            Vector2D playerPos = canDamagePlayer ? player.Position : Vector2D.Zero;
            float playerRadius = canDamagePlayer ? player.Radius : 0f;

            for (int i = _activeCount - 1; i >= 0; i--)
            {
                ref var z = ref _zones[i];
                z.Remaining -= deltaTime;
                if (z.Remaining <= 0f)
                {
                    ReleaseAt(i);
                    continue;
                }

                if (z.Kind == MonsterHazardKind.SummonCircle || z.DamagePerTick <= 0f || !canDamagePlayer)
                {
                    continue;
                }

                z.NextDamageTick -= deltaTime;
                if (z.NextDamageTick <= 0f)
                {
                    z.NextDamageTick = DamageTickInterval;
                    float hitR = z.Radius + playerRadius;
                    float dx = playerPos.X - z.Position.X;
                    float dy = playerPos.Y - z.Position.Y;
                    if (dx * dx + dy * dy <= hitR * hitR && !player.IsInvincible)
                    {
                        player.TakeDamage(z.DamagePerTick);
                    }
                }
            }
        }

        public void ClearAll()
        {
            for (int i = 0; i < _activeCount; i++)
            {
                _zones[i].IsActive = false;
            }
            _activeCount = 0;
        }

        private void ReleaseAt(int index)
        {
            int last = --_activeCount;
            if (index != last)
            {
                _zones[index] = _zones[last];
            }
            _zones[last].IsActive = false;
        }
    }
}
