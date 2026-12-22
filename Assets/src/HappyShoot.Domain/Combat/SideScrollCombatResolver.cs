using System.Collections.Generic;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.Spatial;

namespace HappyShoot.Domain.Combat
{
    /// <summary>
    /// Pure C# zero-allocation combat resolver for Side-Scrolling Dimension Corridor mechanics:
    /// Void Core proximity damage, Unstable Void Crystal 6m blast, and Hyper-Speed roadkill shockwave.
    /// </summary>
    public static class SideScrollCombatResolver
    {
        private static readonly List<MonsterEntity> QueryBuffer = new List<MonsterEntity>(64);

        /// <summary>
        /// Applies close-combat proximity DPS when the player fights near the Dimensional Void Core.
        /// </summary>
        public static bool ResolveVoidCoreProximityDamage(
            Vector2D corePos,
            Vector2D playerPos,
            MonsterEntity bossEntity,
            float deltaTime,
            float proximityRadius = 3.8f,
            float dps = 350f)
        {
            if (bossEntity == null || bossEntity.IsDead || deltaTime <= 0f) return false;

            if (Vector2D.SqrDistance(corePos, playerPos) <= proximityRadius * proximityRadius)
            {
                bossEntity.TakeDamage(dps * deltaTime);
                return true;
            }
            return false;
        }

        /// <summary>
        /// Resolves Unstable Void Crystal detonation using SpatialGrid2D (O(k)) to blast enemies in radius.
        /// </summary>
        public static int ResolveUnstableCrystalDetonation(
            Vector2D crystalPos,
            float blastRadius,
            float damage,
            SpatialGrid2D<MonsterEntity> grid,
            MonsterSpawner fallbackSpawner = null)
        {
            if (blastRadius <= 0f || damage <= 0f) return 0;

            float radiusSqr = blastRadius * blastRadius;
            int affected = 0;

            if (grid != null)
            {
                int count = grid.QueryRadiusNonAlloc(crystalPos, blastRadius, QueryBuffer);
                for (int i = 0; i < count; i++)
                {
                    var m = QueryBuffer[i];
                    if (m != null && m.IsActive && !m.IsDead &&
                        Vector2D.SqrDistance(crystalPos, m.Position) <= radiusSqr)
                    {
                        m.TakeDamage(damage, isCritical: true, DamageType.Fireball, crystalPos);
                        affected++;
                    }
                }
                return affected;
            }

            if (fallbackSpawner != null)
            {
                var active = fallbackSpawner.ActiveMonsters;
                for (int i = active.Count - 1; i >= 0; i--)
                {
                    var m = active[i];
                    if (m != null && m.IsActive && !m.IsDead &&
                        Vector2D.SqrDistance(crystalPos, m.Position) <= radiusSqr)
                    {
                        m.TakeDamage(damage, isCritical: true, DamageType.Fireball, crystalPos);
                        affected++;
                    }
                }
            }

            return affected;
        }

        /// <summary>
        /// Resolves Hyper-Speed Overdrive roadkill shockwave around the player via SpatialGrid2D.
        /// </summary>
        public static int ResolveHyperSpeedRoadkill(
            Vector2D playerPos,
            float radius,
            float damage,
            SpatialGrid2D<MonsterEntity> grid,
            MonsterSpawner fallbackSpawner = null)
        {
            if (radius <= 0f || damage <= 0f) return 0;

            float radiusSqr = radius * radius;
            int affected = 0;

            if (grid != null)
            {
                int count = grid.QueryRadiusNonAlloc(playerPos, radius, QueryBuffer);
                for (int i = 0; i < count; i++)
                {
                    var m = QueryBuffer[i];
                    if (m != null && m.IsActive && !m.IsDead &&
                        Vector2D.SqrDistance(playerPos, m.Position) <= radiusSqr)
                    {
                        m.TakeDamage(damage, isCritical: false, DamageType.Default, playerPos);
                        affected++;
                    }
                }
                return affected;
            }

            if (fallbackSpawner != null)
            {
                var active = fallbackSpawner.ActiveMonsters;
                for (int i = active.Count - 1; i >= 0; i--)
                {
                    var m = active[i];
                    if (m != null && m.IsActive && !m.IsDead &&
                        Vector2D.SqrDistance(playerPos, m.Position) <= radiusSqr)
                    {
                        m.TakeDamage(damage, isCritical: false, DamageType.Default, playerPos);
                        affected++;
                    }
                }
            }

            return affected;
        }

        public static CharacterStats CreateHyperSpeedStats(CharacterStats s, float originalSpeed, float speedMultiplier = 1.7f)
        {
            return new CharacterStats(
                s.MaxHealth, s.HealthRegen, originalSpeed * speedMultiplier, s.AttackPowerMultiplier,
                s.Armor, s.CritChance, s.CritDamageMultiplier, s.CooldownReduction,
                s.AreaMultiplier, s.ProjectileSpeedMultiplier, s.ExtraProjectiles, s.PickupRadius);
        }

        public static CharacterStats RestoreBaseSpeedStats(CharacterStats s, float originalSpeed)
        {
            return new CharacterStats(
                s.MaxHealth, s.HealthRegen, originalSpeed, s.AttackPowerMultiplier,
                s.Armor, s.CritChance, s.CritDamageMultiplier, s.CooldownReduction,
                s.AreaMultiplier, s.ProjectileSpeedMultiplier, s.ExtraProjectiles, s.PickupRadius);
        }
    }
}
