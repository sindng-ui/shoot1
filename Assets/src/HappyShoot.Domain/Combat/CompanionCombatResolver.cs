using System;
using System.Collections.Generic;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.Spatial;
using HappyShoot.Domain.Stats;

namespace HappyShoot.Domain.Combat
{
    /// <summary>
    /// Pure C# zero-allocation spatial-grid combat and target-selection resolver for AI Companions.
    /// Upgrades O(N) full-monster scans to O(k) SpatialGrid2D queries while preserving DefendCore siege priorities.
    /// </summary>
    public static class CompanionCombatResolver
    {
        private static readonly List<MonsterEntity> QueryBuffer = new List<MonsterEntity>(64);
        private static readonly List<Vector2D> ChainHitPositions = new List<Vector2D>(16);
        private static readonly HashSet<int> ChainHitIds = new HashSet<int>();

        /// <summary>
        /// Finds the highest-priority living enemy within maxRange using SpatialGrid2D.
        /// Prioritizes siege enemies threatening the Arcane Core in DefendCore stance.
        /// </summary>
        public static MonsterEntity FindBestTarget(
            CompanionEntity companion,
            Vector2D ownerPos,
            ArcaneCoreEntity activeCore,
            float maxRange,
            bool prioritizeProtectOwner,
            SpatialGrid2D<MonsterEntity> grid)
        {
            if (companion == null || grid == null || maxRange <= 0f) return null;

            bool isDefendingCore = companion.TacticsMode == CompanionTacticsMode.DefendCore &&
                                   activeCore != null && activeCore.IsActive && !activeCore.IsDead;

            Vector2D myPos = companion.Position;
            Vector2D centerPos = isDefendingCore ? activeCore.Position : (prioritizeProtectOwner ? ownerPos : myPos);
            float maxRangeSqr = maxRange * maxRange;

            int count = grid.QueryRadiusNonAlloc(myPos, maxRange, QueryBuffer);
            MonsterEntity closest = null;
            float minScore = float.MaxValue;

            for (int i = 0; i < count; i++)
            {
                var m = QueryBuffer[i];
                if (m == null || !m.IsActive || m.IsDead) continue;

                float distToMeSqr = (m.Position - myPos).SqrMagnitude;
                if (distToMeSqr > maxRangeSqr) continue;

                float score = (m.Position - centerPos).Magnitude;
                if (isDefendingCore)
                {
                    if (m.Type == MonsterType.BomberGoblin) score -= 4.0f;
                    else if (m.Type == MonsterType.BatteringRamGolem) score -= 3.5f;
                    else if (m.Type == MonsterType.BoneMortar) score -= 2.5f;
                    else if (m.Type == MonsterType.IroncladPhalanx) score -= 2.0f;
                }
                else if (companion.Role == CompanionRole.Dps)
                {
                    if (m.IsBoss) score -= 4.5f;
                    if (m.IsMarked) score -= 3.0f;
                }

                if (score < minScore)
                {
                    minScore = score;
                    closest = m;
                }
            }

            return closest;
        }

        /// <summary>
        /// Resolves Warrior companion melee sector slash via SpatialGrid2D.
        /// </summary>
        public static int ResolveSlash(
            CompanionEntity companion,
            Vector2D attackDir,
            float baseDamage,
            float radius,
            float arcAngleDegrees,
            SpatialGrid2D<MonsterEntity> grid,
            EventBus eventBus)
        {
            if (companion == null) return 0;

            float actualDamage = companion.CalculateFinalDamage(baseDamage);
            Vector2D normDir = attackDir.SqrMagnitude > 1e-6f ? attackDir.Normalized : Vector2D.Right;
            int affected = 0;

            if (grid != null && radius > 0f)
            {
                Vector2D myPos = companion.Position;
                float radiusSqr = radius * radius;
                float dotThreshold = (float)Math.Cos(arcAngleDegrees * 0.5f * (Math.PI / 180.0)) - 1e-4f;
                int count = grid.QueryRadiusNonAlloc(myPos, radius, QueryBuffer);

                for (int i = 0; i < count; i++)
                {
                    var m = QueryBuffer[i];
                    if (m == null || !m.IsActive || m.IsDead) continue;

                    Vector2D offset = m.Position - myPos;
                    if (offset.SqrMagnitude <= radiusSqr)
                    {
                        Vector2D toM = offset.SqrMagnitude > 1e-6f ? offset.Normalized : normDir;
                        if (Vector2D.Dot(normDir, toM) >= dotThreshold)
                        {
                            float dmg = ApplyRoleDamageBonus(companion, m, actualDamage);
                            m.TakeDamage(dmg, isCritical: false, DamageType.Default, myPos);
                            RecordCompanionDamage(companion, dmg);
                            affected++;
                        }
                    }
                }
            }

            eventBus?.Publish(new PlaySoundEvent(SoundEffectType.SlashAttack));
            return affected;
        }

        /// <summary>
        /// Resolves Warrior companion directional Ground Stomp corridor hit via SpatialGrid2D.
        /// </summary>
        public static int ResolveGroundStomp(
            CompanionEntity companion,
            Vector2D attackDir,
            float baseDamage,
            float length,
            float width,
            int level,
            SpatialGrid2D<MonsterEntity> grid,
            EventBus eventBus)
        {
            if (companion == null) return 0;

            float actualDamage = companion.CalculateFinalDamage(baseDamage);
            Vector2D normDir = attackDir.SqrMagnitude > 1e-6f ? attackDir.Normalized : Vector2D.Right;
            Vector2D myPos = companion.Position;
            int affected = 0;

            if (grid != null && length > 0f)
            {
                Vector2D midPoint = myPos + normDir * (length * 0.5f);
                float boundingRadius = (length * 0.5f) + width + 0.5f;
                float widthSqr = width * width;
                int count = grid.QueryRadiusNonAlloc(midPoint, boundingRadius, QueryBuffer);

                for (int i = 0; i < count; i++)
                {
                    var m = QueryBuffer[i];
                    if (m == null || !m.IsActive || m.IsDead) continue;

                    Vector2D toM = m.Position - myPos;
                    float projDist = Vector2D.Dot(toM, normDir);
                    if (projDist >= 0f && projDist <= length)
                    {
                        Vector2D perp = toM - (normDir * projDist);
                        if (perp.SqrMagnitude <= widthSqr)
                        {
                            float dmg = ApplyRoleDamageBonus(companion, m, actualDamage);
                            m.TakeDamage(dmg, isCritical: false, DamageType.Default, myPos);
                            RecordCompanionDamage(companion, dmg);
                            affected++;
                        }
                    }
                }
            }

            const int steps = 5;
            var stepPositions = new Vector2D[steps];
            for (int s = 0; s < steps; s++)
            {
                float dist = (length / steps) * (s + 1);
                stepPositions[s] = myPos + normDir * dist;
            }

            eventBus?.Publish(new GroundStompExecutedEvent(myPos, normDir, length, width, level, stepPositions));
            eventBus?.Publish(new PlaySoundEvent(SoundEffectType.SlashAttack));
            return affected;
        }

        /// <summary>
        /// Resolves Warrior companion 360-degree Whirlwind via SpatialGrid2D.
        /// </summary>
        public static int ResolveWhirlwind(
            CompanionEntity companion,
            float baseDamage,
            float radius,
            SpatialGrid2D<MonsterEntity> grid,
            EventBus eventBus)
        {
            if (companion == null) return 0;

            float actualDamage = companion.CalculateFinalDamage(baseDamage);
            Vector2D myPos = companion.Position;
            int affected = 0;

            if (grid != null && radius > 0f)
            {
                float radiusSqr = radius * radius;
                int count = grid.QueryRadiusNonAlloc(myPos, radius, QueryBuffer);
                for (int i = 0; i < count; i++)
                {
                    var m = QueryBuffer[i];
                    if (m == null || !m.IsActive || m.IsDead) continue;

                    if ((m.Position - myPos).SqrMagnitude <= radiusSqr)
                    {
                        float dmg = ApplyRoleDamageBonus(companion, m, actualDamage);
                        m.TakeDamage(dmg, isCritical: false, DamageType.Default, myPos);
                        RecordCompanionDamage(companion, dmg);
                        affected++;
                    }
                }
            }

            eventBus?.Publish(new WhirlwindExecutedEvent(myPos, radius));
            eventBus?.Publish(new PlaySoundEvent(SoundEffectType.SlashAttack));
            return affected;
        }

        /// <summary>
        /// Resolves Wizard companion Chain Lightning bounces and 4s Shock DoT via SpatialGrid2D.
        /// </summary>
        public static int ResolveWizardChainLightning(
            CompanionEntity companion,
            float baseDamage,
            int chainCount,
            float jumpRadius,
            SpatialGrid2D<MonsterEntity> grid,
            EventBus eventBus)
        {
            if (companion == null || grid == null || chainCount <= 0) return 0;

            float actualDamage = companion.CalculateFinalDamage(baseDamage);
            ChainHitPositions.Clear();
            ChainHitIds.Clear();

            Vector2D cur = companion.Position;
            float jumpSq = jumpRadius * jumpRadius;

            for (int c = 0; c < chainCount; c++)
            {
                float searchRadius = c == 0 ? 10.0f : jumpRadius;
                float bestSq = c == 0 ? 100.0f : jumpSq;
                int count = grid.QueryRadiusNonAlloc(cur, searchRadius, QueryBuffer);

                MonsterEntity best = null;
                for (int i = 0; i < count; i++)
                {
                    var m = QueryBuffer[i];
                    if (m == null || !m.IsActive || m.IsDead || ChainHitIds.Contains(m.Id)) continue;

                    float dSq = (m.Position - cur).SqrMagnitude;
                    if (dSq < bestSq)
                    {
                        bestSq = dSq;
                        best = m;
                    }
                }

                if (best == null) break;

                ChainHitIds.Add(best.Id);
                best.ApplyShock(4.0f, actualDamage * 0.10f);
                float dmg = ApplyRoleDamageBonus(companion, best, actualDamage);
                best.TakeDamage(dmg, false, DamageType.Lightning, cur);
                RecordCompanionDamage(companion, dmg);
                ChainHitPositions.Add(best.Position);
                cur = best.Position;
            }

            int hitCount = ChainHitPositions.Count;
            if (hitCount > 0)
            {
                var positionsSnapshot = new List<Vector2D>(hitCount);
                for (int i = 0; i < hitCount; i++) positionsSnapshot.Add(ChainHitPositions[i]);
                eventBus?.Publish(new ChainLightningExecutedEvent(companion.Position, positionsSnapshot, actualDamage));
                eventBus?.Publish(new PlaySoundEvent(SoundEffectType.MagicExplosion, 0.50f));
            }

            return hitCount;
        }

        public static float ApplyRoleDamageBonus(CompanionEntity companion, MonsterEntity target, float baseDamage)
        {
            if (companion == null || target == null || baseDamage <= 0f) return baseDamage;
            // Ranger DPS Execution Shot: +40% damage against enemies at or below 30% HP
            if (companion.Role == CompanionRole.Dps && target.MaxHealth > 0f && target.CurrentHealth <= target.MaxHealth * 0.30f)
            {
                return baseDamage * 1.40f;
            }
            return baseDamage;
        }

        private static void RecordCompanionDamage(CompanionEntity companion, float damage)
        {
            if (companion == null || damage <= 0f || DamageMeterTracker.ActiveTracker == null) return;
            (string key, CharacterClassType cls) = companion.Type switch
            {
                CompanionType.Warrior => ("companion_warrior", CharacterClassType.Warrior),
                CompanionType.Ranger => ("companion_ranger", CharacterClassType.Ranger),
                CompanionType.Wizard => ("companion_wizard", CharacterClassType.Wizard),
                _ => ("companion_warrior", CharacterClassType.Warrior)
            };
            DamageMeterTracker.ActiveTracker.RecordSkillDamage(key, cls, damage, isCritical: false);
        }
    }
}
