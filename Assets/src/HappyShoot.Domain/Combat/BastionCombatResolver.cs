using System;
using System.Collections.Generic;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.Spatial;

namespace HappyShoot.Domain.Combat
{
    /// <summary>
    /// Pure C# zero-allocation combat resolver for Act 2 Bastion Defense (Arcane Core)
    /// and Act 2 Step 5 Dimensional Carriage Escape contact collisions.
    /// </summary>
    public static class BastionCombatResolver
    {
        private static readonly List<MonsterEntity> QueryBuffer = new List<MonsterEntity>(64);

        /// <summary>
        /// Evaluates Arcane Core's protective aura buff (+20% ATK, +15% SPD, +5 HP/s) for the active player.
        /// </summary>
        public static bool TickGuardianAura(
            ArcaneCoreEntity core,
            PlayerEntity player,
            float deltaTime,
            ref bool auraBuffApplied)
        {
            if (core == null || core.IsDestroyed || player == null || player.IsDead)
            {
                if (auraBuffApplied)
                {
                    auraBuffApplied = false;
                    player?.SetAuraBuff(false);
                }
                return false;
            }

            bool inAura = core.IsInsideAura(player.Position);
            if (inAura != auraBuffApplied)
            {
                auraBuffApplied = inAura;
                player.SetAuraBuff(
                    inAura,
                    Math.Max(0f, core.AuraDamageBuffMultiplier - 1f),
                    Math.Max(0f, core.AuraSpeedBuffMultiplier - 1f));
            }

            if (inAura && core.AuraHealthRegenPerSecond > 0f && deltaTime > 0f)
            {
                player.Heal(core.AuraHealthRegenPerSecond * deltaTime);
            }

            return inAura;
        }

        /// <summary>
        /// Fires the Arcane Core's automatic crystal turret pulse at the closest active enemy within range.
        /// </summary>
        public static MonsterEntity FireCrystalTurret(
            ArcaneCoreEntity core,
            SpatialGrid2D<MonsterEntity> grid,
            EventBus eventBus,
            float range = 7.5f,
            float damage = 250f)
        {
            if (core == null || core.IsDestroyed || grid == null) return null;

            int count = grid.QueryRadiusNonAlloc(core.Position, range, QueryBuffer);
            MonsterEntity target = null;
            float closestDistSqr = float.MaxValue;

            for (int i = 0; i < count; i++)
            {
                var m = QueryBuffer[i];
                if (m == null || !m.IsActive || m.IsDead) continue;

                float distSqr = (m.Position - core.Position).SqrMagnitude;
                if (distSqr < closestDistSqr)
                {
                    closestDistSqr = distSqr;
                    target = m;
                }
            }

            if (target != null)
            {
                target.TakeDamage(damage, isCritical: false, DamageType.Lightning, core.Position);
                eventBus?.Publish(new PlaySoundEvent(SoundEffectType.ShockTick, 0.8f));
            }

            return target;
        }

        /// <summary>
        /// Resolves Arcane Core Supernova discharge: full-screen wipeout (damage >= 99999)
        /// or radial AoE lightning blast with 3.5m outward knockback and grid update.
        /// </summary>
        public static int ResolveSupernova(
            ArcaneCoreSupernovaEvent evt,
            MonsterSpawner spawner,
            SpatialGrid2D<MonsterEntity> grid)
        {
            if (spawner == null) return 0;

            int affected = 0;
            bool isFullWipeout = evt.Damage >= 99999f;
            if (isFullWipeout)
            {
                var active = spawner.ActiveMonsters;
                for (int i = active.Count - 1; i >= 0; i--)
                {
                    var m = active[i];
                    if (m == null || !m.IsActive || m.IsDead) continue;
                    m.TakeDamage(evt.Damage, isCritical: false, DamageType.Lightning, evt.Center);
                    affected++;
                }
                return affected;
            }

            if (grid == null) return 0;

            int count = grid.QueryRadiusNonAlloc(evt.Center, evt.Radius, QueryBuffer);
            for (int i = 0; i < count; i++)
            {
                var m = QueryBuffer[i];
                if (m == null || !m.IsActive || m.IsDead) continue;

                m.TakeDamage(evt.Damage, isCritical: false, DamageType.Lightning, evt.Center);
                if (!m.IsDead)
                {
                    Vector2D push = m.Position - evt.Center;
                    Vector2D pushDir = push.SqrMagnitude > 0.001f ? push.Normalized : Vector2D.Right;
                    m.ApplyDisplacement(pushDir * 3.5f);
                    grid.UpdatePosition(m);
                }
                affected++;
            }

            return affected;
        }

        /// <summary>
        /// Harvests mana soul energy into the Arcane Core when a monster dies (+8% within 6m, +3% outside).
        /// </summary>
        public static float HarvestSoulEnergy(ArcaneCoreEntity core, Vector2D monsterDeathPosition)
        {
            if (core == null || core.IsDestroyed) return 0f;

            float dx = monsterDeathPosition.X - core.Position.X;
            float dy = monsterDeathPosition.Y - core.Position.Y;
            float distSqr = dx * dx + dy * dy;
            float amount = distSqr <= 36f ? 0.08f : 0.03f;
            core.AddEnergy(amount);
            return amount;
        }

        /// <summary>
        /// Resolves pursuing monster contact collisions against the Dimensional Carriage,
        /// dealing contact damage and pushing pursuers outward.
        /// </summary>
        public static int ResolveCarriageMonsterCollisions(
            DimensionalCarriageEntity carriage,
            SpatialGrid2D<MonsterEntity> grid,
            float contactRadius = 1.8f,
            float pushDistance = 1.4f)
        {
            if (carriage == null || carriage.IsDestroyed || carriage.IsEscaped || grid == null) return 0;

            int hitCount = grid.QueryRadiusNonAlloc(carriage.Position, contactRadius, QueryBuffer);
            int affected = 0;

            for (int i = 0; i < hitCount; i++)
            {
                var m = QueryBuffer[i];
                if (m == null || !m.IsActive || m.IsDead) continue;

                float contactDmg = m.ContactDamage > 0f ? m.ContactDamage : 15f;
                carriage.TakeDamage(contactDmg);

                Vector2D away = m.Position - carriage.Position;
                Vector2D pushDir = away.SqrMagnitude > 0.001f ? away.Normalized : Vector2D.Right;
                m.ApplyDisplacement(pushDir * pushDistance);
                grid.UpdatePosition(m);
                affected++;
            }

            return affected;
        }
    }
}
