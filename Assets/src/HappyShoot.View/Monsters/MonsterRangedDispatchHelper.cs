using UnityEngine;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.LevelDesign;
using HappyShoot.Domain.Spatial;
using HappyShoot.View.Projectiles;

namespace HappyShoot.View.Monsters
{
    /// <summary>
    /// Extracted zero-GC data-driven ranged attack dispatcher for MonsterSpawnerView.
    /// Reads RangedAttackProfile from MonsterArchetypeCatalog and applies JSON Overrides
    /// with zero MonsterType switches while preserving non-boss soft-cap and Boss/Elite priority.
    /// </summary>
    internal static class MonsterRangedDispatchHelper
    {
        public static void DispatchPendingAttacks(
            MonsterSpawner spawner,
            Vector2D playerPos,
            ArcaneCoreEntity activeCore,
            EnemyProjectileManagerView enemyProjManager,
            MonsterTuningConfigData monsterCfg)
        {
            if (spawner == null || enemyProjManager == null) return;

            var activeMonsters = spawner.ActiveMonsters;
            int count = activeMonsters.Count;
            for (int i = 0; i < count; i++)
            {
                var m = activeMonsters[i];
                if (!m.IsRanged || !m.IsActive || m.IsDead || !m.HasPendingRangedAttack) continue;

                m.ConsumePendingAttack();
                bool isBossOrElite = m.IsBoss || m.HasEliteAffix;
                bool enforceBudget = !isBossOrElite;

                float dx = playerPos.X - m.Position.X;
                float dy = playerPos.Y - m.Position.Y;
                float dist = Mathf.Sqrt(dx * dx + dy * dy);
                Vector2 dir = dist > 0.001f ? new Vector2(dx / dist, dy / dist) : Vector2.left;
                Vector2 origin = new Vector2(m.Position.X, m.Position.Y);

                ref readonly MonsterArchetypeSpec spec = ref MonsterArchetypeCatalog.Get(m.Type);
                RangedAttackProfile profile = spec.RangedProfile;

                // Barrage affix upgrades melee or basic Bone ranged mobs into a 3-way SoulOrb spread
                if (m.Affix == EliteAffixType.Barrage &&
                    (profile.ProjectileKind == MonsterRangedProjectileKind.None ||
                     profile.ProjectileKind == MonsterRangedProjectileKind.Bone))
                {
                    FireSpread(enemyProjManager, MonsterRangedProjectileKind.SoulOrb, origin, dir,
                        speed: 3.8f, damage: Mathf.Max(14f, m.ContactDamage * 0.75f),
                        burstCount: 3, spreadStepRad: 0.28f, isBossOrElite: true, enforceNonBossBudget: false);
                    continue;
                }

                MonsterRangedProjectileKind kind = profile.ProjectileKind != MonsterRangedProjectileKind.None
                    ? profile.ProjectileKind
                    : MonsterRangedProjectileKind.Bone;

                Vector2 fireDir = dir;
                if (profile.TargetCoreFirst && activeCore != null && activeCore.IsActive && !activeCore.IsDead)
                {
                    Vector2 coreDiff = new Vector2(activeCore.Position.X, activeCore.Position.Y) - origin;
                    fireDir = coreDiff.sqrMagnitude > 0.0001f ? coreDiff.normalized : Vector2.left;
                }

                float speed = profile.ProjectileSpeed > 0f ? profile.ProjectileSpeed : 2.75f;
                float damage = profile.FixedProjectileDamage > 0f
                    ? profile.FixedProjectileDamage
                    : m.ContactDamage * (profile.ContactDamageMultiplier > 0f ? profile.ContactDamageMultiplier : 0.8f);

                if (monsterCfg != null && monsterCfg.TryGetProjectileOverride(m.Type, out float ovSpeed, out float ovDamage))
                {
                    if (ovSpeed > 0f) speed = ovSpeed;
                    if (ovDamage > 0f) damage = ovDamage;
                }

                bool finalBossOrElite = isBossOrElite || profile.BypassNonBossBudget;
                bool finalEnforceBudget = enforceBudget && !profile.BypassNonBossBudget;

                FireSpread(
                    enemyProjManager, kind, origin, fireDir, speed, damage,
                    profile.BurstCount > 0 ? profile.BurstCount : 1,
                    profile.SpreadStepRadians,
                    finalBossOrElite,
                    finalEnforceBudget);
            }
        }

        private static void FireSpread(
            EnemyProjectileManagerView enemyProjManager,
            MonsterRangedProjectileKind kind,
            Vector2 origin,
            Vector2 dir,
            float speed,
            float damage,
            int burstCount,
            float spreadStepRad,
            bool isBossOrElite,
            bool enforceNonBossBudget)
        {
            if (burstCount <= 1)
            {
                SpawnSingle(enemyProjManager, kind, origin, dir, speed, damage, isBossOrElite, enforceNonBossBudget);
                return;
            }

            float baseAng = Mathf.Atan2(dir.y, dir.x);
            int half = burstCount / 2;
            for (int s = -half; s <= half; s++)
            {
                float a = baseAng + s * spreadStepRad;
                Vector2 shotDir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                bool budgetThisShot = (s == 0) && enforceNonBossBudget;
                SpawnSingle(enemyProjManager, kind, origin, shotDir, speed, damage, isBossOrElite, budgetThisShot);
            }
        }

        private static void SpawnSingle(
            EnemyProjectileManagerView enemyProjManager,
            MonsterRangedProjectileKind kind,
            Vector2 origin,
            Vector2 dir,
            float speed,
            float damage,
            bool isBossOrElite,
            bool enforceNonBossBudget)
        {
            switch (kind)
            {
                case MonsterRangedProjectileKind.MortarShell:
                    enemyProjManager.SpawnMortarShellProjectile(origin, dir, speed, damage, isBossOrElite, enforceNonBossBudget);
                    break;
                case MonsterRangedProjectileKind.DarkSlash:
                    enemyProjManager.SpawnDarkSlashProjectile(origin, dir, speed, damage, isBossOrElite, enforceNonBossBudget);
                    break;
                case MonsterRangedProjectileKind.SoulOrb:
                    enemyProjManager.SpawnSoulOrbProjectile(origin, dir, speed, damage, isBossOrElite, enforceNonBossBudget);
                    break;
                case MonsterRangedProjectileKind.BossFlame:
                    enemyProjManager.SpawnBossFlameProjectile(origin, dir, speed, damage, isBossOrElite, enforceNonBossBudget);
                    break;
                default:
                    enemyProjManager.SpawnBoneProjectile(origin, dir, speed, damage, isBossOrElite, enforceNonBossBudget);
                    break;
            }
        }

        /// <summary>
        /// Phase 16: Fires evenly spaced radial shard projectiles on death (e.g. ObsidianGolem 4-way shards).
        /// </summary>
        public static void FireDeathShardBurst(EnemyProjectileManagerView enemyProjManager, in MonsterDeathShardBurstEvent evt)
        {
            if (enemyProjManager == null || evt.ShardCount <= 0) return;

            Vector2 origin = new Vector2(evt.Position.X, evt.Position.Y);
            float step = (Mathf.PI * 2f) / evt.ShardCount;
            MonsterRangedProjectileKind kind = evt.MonsterType == MonsterType.ObsidianGolem
                ? MonsterRangedProjectileKind.BossFlame
                : MonsterRangedProjectileKind.Bone;

            for (int i = 0; i < evt.ShardCount; i++)
            {
                float a = i * step + 0.785398f; // 45-deg diagonal cross for clean readability
                Vector2 dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                SpawnSingle(enemyProjManager, kind, origin, dir, evt.Speed, evt.Damage, isBossOrElite: true, enforceNonBossBudget: false);
            }
        }
    }
}
