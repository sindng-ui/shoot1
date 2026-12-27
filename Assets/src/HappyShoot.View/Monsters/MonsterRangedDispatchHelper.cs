using UnityEngine;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.LevelDesign;
using HappyShoot.Domain.Spatial;
using HappyShoot.View.Projectiles;

namespace HappyShoot.View.Monsters
{
    /// <summary>
    /// Extracted zero-GC ranged attack dispatcher for MonsterSpawnerView.
    /// Routes non-boss ranged mobs through EnemyProjectileSimulation's soft-cap and staggered fire cadence,
    /// while preserving full priority for Boss and Affix-Elite patterns.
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

                if (m.Type == MonsterType.BoneMortar)
                {
                    Vector2 targetPos = (activeCore != null && activeCore.IsActive && !activeCore.IsDead)
                        ? new Vector2(activeCore.Position.X, activeCore.Position.Y)
                        : new Vector2(playerPos.X, playerPos.Y);
                    Vector2 mortDiff = targetPos - origin;
                    Vector2 mortDir = mortDiff.sqrMagnitude > 0.0001f ? mortDiff.normalized : Vector2.left;
                    enemyProjManager.SpawnMortarShellProjectile(origin, mortDir, speed: 3.2f, damage: m.ContactDamage * 1.5f, isBossOrElite: true, enforceNonBossBudget: false);
                }
                else if (m.Type == MonsterType.DarkKnight)
                {
                    float spd = monsterCfg != null ? monsterCfg.DarkKnight.ProjectileSpeed : 4.4f;
                    float dmg = monsterCfg != null ? monsterCfg.DarkKnight.ProjectileDamage : 20.0f;
                    enemyProjManager.SpawnDarkSlashProjectile(origin, dir, speed: spd, damage: dmg, isBossOrElite: isBossOrElite, enforceNonBossBudget: enforceBudget);
                }
                else if (m.Type == MonsterType.Necromancer)
                {
                    enemyProjManager.SpawnSoulOrbProjectile(origin, dir, speed: 3.2f, damage: 28f, isBossOrElite: isBossOrElite, enforceNonBossBudget: enforceBudget);
                }
                else if (m.Type == MonsterType.CinderWyvern)
                {
                    enemyProjManager.SpawnBossFlameProjectile(origin, dir, speed: 4.5f, damage: m.ContactDamage, isBossOrElite: isBossOrElite, enforceNonBossBudget: enforceBudget);
                }
                else if (m.Type == MonsterType.RiftWeaver)
                {
                    float baseAng = Mathf.Atan2(dir.y, dir.x);
                    for (int s = -1; s <= 1; s++)
                    {
                        float a = baseAng + s * 0.24f;
                        enemyProjManager.SpawnSoulOrbProjectile(origin, new Vector2(Mathf.Cos(a), Mathf.Sin(a)), speed: 4.2f, damage: m.ContactDamage * 0.85f, isBossOrElite: isBossOrElite, enforceNonBossBudget: s == 0 && enforceBudget);
                    }
                }
                else if (m.Affix == EliteAffixType.Barrage)
                {
                    float baseAng = Mathf.Atan2(dir.y, dir.x);
                    for (int s = -1; s <= 1; s++)
                    {
                        float a = baseAng + s * 0.28f;
                        enemyProjManager.SpawnSoulOrbProjectile(origin, new Vector2(Mathf.Cos(a), Mathf.Sin(a)), speed: 3.8f, damage: Mathf.Max(14f, m.ContactDamage * 0.75f), isBossOrElite: true, enforceNonBossBudget: false);
                    }
                }
                else
                {
                    float spd = monsterCfg != null ? monsterCfg.Skeleton.ProjectileSpeed : 2.75f;
                    float dmg = monsterCfg != null ? monsterCfg.Skeleton.ProjectileDamage : m.ContactDamage * 0.8f;
                    enemyProjManager.SpawnBoneProjectile(origin, dir, speed: spd, damage: dmg, isBossOrElite: isBossOrElite, enforceNonBossBudget: enforceBudget);
                }
            }
        }
    }
}
