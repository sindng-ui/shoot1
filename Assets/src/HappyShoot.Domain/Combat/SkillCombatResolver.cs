using System;
using System.Collections.Generic;
using HappyShoot.Domain.Common;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.Progression;
using HappyShoot.Domain.Skills;
using HappyShoot.Domain.Spatial;

namespace HappyShoot.Domain.Combat
{
    /// <summary>
    /// Pure C# zero-allocation combat resolver for skill impact, AoE zone ticks,
    /// piercing comets, boomerang sweeps, and gravity pull mechanics migrated from View managers.
    /// </summary>
    public static class SkillCombatResolver
    {
        private static readonly List<ISpatialEntity> SpatialBuffer = new List<ISpatialEntity>(64);
        private static readonly List<MonsterEntity> MonsterBuffer = new List<MonsterEntity>(64);
        private static readonly List<MonsterEntity> TargetBuffer = new List<MonsterEntity>(64);

        /// <summary>
        /// Resolves Wizard Fireball arrival explosion damage and 7-second burn DoT.
        /// </summary>
        public static int ResolveFireballExplosion(
            PlayerEntity caster,
            Vector2D explosionOrigin,
            float radius,
            float damage,
            ISpatialGrid2D grid,
            EventBus eventBus)
        {
            if (grid == null || radius <= 0f || damage <= 0f) return 0;

            var rune = CombatHitResolver.FindSkillRune(caster, SkillIds.Fireball);
            float burnDot = ElementalAwakeningProcessor.ComputeBurnDot(caster, damage * 0.12f);
            Vector2D sourcePos = caster != null ? caster.Position : explosionOrigin;

            int hitCount = grid.QueryRadiusNonAlloc(explosionOrigin, radius, SpatialBuffer);
            int affected = 0;
            for (int i = 0; i < hitCount; i++)
            {
                if (SpatialBuffer[i] is MonsterEntity monster && monster.IsActive && !monster.IsDead)
                {
                    monster.ApplyBurn(duration: 7.0f, damagePerTick: burnDot);
                    CombatHitResolver.ResolveHit(
                        caster, monster, damage, DamageType.Fireball,
                        sourcePos, grid, eventBus, rune, SkillIds.Fireball);
                    affected++;
                }
            }
            return affected;
        }

        /// <summary>
        /// Checks whether a piercing Inferno Meteor comet collides with an unhit active monster.
        /// </summary>
        public static bool CheckMeteorCometCollision(
            Vector2D position,
            float hitRadius,
            HashSet<int> hitMonsterIds,
            ISpatialGrid2D grid)
        {
            if (grid == null || hitMonsterIds == null) return false;

            int found = grid.QueryRadiusNonAlloc(position, hitRadius, SpatialBuffer);
            for (int i = 0; i < found; i++)
            {
                if (SpatialBuffer[i] is MonsterEntity monster && monster.IsActive && !monster.IsDead)
                {
                    if (hitMonsterIds.Add(monster.Id))
                    {
                        return true;
                    }
                }
            }
            return false;
        }

        /// <summary>
        /// Resolves Evolved Meteor Strike (Inferno Fireball) explosion AoE and 7-second burn DoT.
        /// </summary>
        public static int ResolveMeteorExplosion(
            PlayerEntity caster,
            Vector2D origin,
            float radius,
            float damage,
            ISpatialGrid2D grid,
            EventBus eventBus)
        {
            if (grid == null || radius <= 0f || damage <= 0f) return 0;

            var rune = CombatHitResolver.FindSkillRune(caster, SkillIds.MeteorStrike);
            float burnDot = ElementalAwakeningProcessor.ComputeBurnDot(caster, damage * 0.15f);

            int hitCount = grid.QueryRadiusNonAlloc(origin, radius, SpatialBuffer);
            int affected = 0;
            for (int i = 0; i < hitCount; i++)
            {
                if (SpatialBuffer[i] is MonsterEntity monster && monster.IsActive && !monster.IsDead)
                {
                    monster.ApplyBurn(duration: 7.0f, damagePerTick: burnDot);
                    CombatHitResolver.ResolveHit(
                        caster, monster, damage, DamageType.Fireball,
                        origin, grid, eventBus, rune, SkillIds.MeteorStrike);
                    affected++;
                }
            }
            return affected;
        }

        /// <summary>
        /// Resolves a single periodic Blizzard damage & chill tick with 2.5D elliptical (top-down)
        /// or full circular (side-scroll) area filtering.
        /// </summary>
        public static int ResolveBlizzardTick(
            PlayerEntity caster,
            Vector2D center,
            float radius,
            float damagePerTick,
            float slowFactor,
            float chillDuration,
            bool isSideScrollMode,
            ISpatialGrid2D grid,
            EventBus eventBus)
        {
            return ResolveIceStormTick(
                caster, center, radius, damagePerTick, slowFactor, chillDuration,
                isSideScrollMode, grid, eventBus, SkillIds.Blizzard);
        }

        /// <summary>
        /// Resolves a single periodic Glacial Cataclysm damage & chill tick.
        /// </summary>
        public static int ResolveCataclysmTick(
            PlayerEntity caster,
            Vector2D center,
            float radius,
            float damagePerTick,
            float slowFactor,
            float chillDuration,
            bool isSideScrollMode,
            ISpatialGrid2D grid,
            EventBus eventBus)
        {
            return ResolveIceStormTick(
                caster, center, radius, damagePerTick, slowFactor, chillDuration,
                isSideScrollMode, grid, eventBus, SkillIds.GlacialCataclysm);
        }

        private static int ResolveIceStormTick(
            PlayerEntity caster,
            Vector2D center,
            float radius,
            float damagePerTick,
            float slowFactor,
            float chillDuration,
            bool isSideScrollMode,
            ISpatialGrid2D grid,
            EventBus eventBus,
            string skillId)
        {
            if (grid == null || radius <= 0.001f) return 0;

            int hitCount = grid.QueryRadiusNonAlloc(center, radius, SpatialBuffer);
            float rx = radius;
            float ry = isSideScrollMode ? radius : radius * 0.64f;
            float invRx = 1f / rx;
            float invRy = 1f / ry;

            var rune = CombatHitResolver.FindSkillRune(caster, skillId);
            int affected = 0;

            for (int i = 0; i < hitCount; i++)
            {
                if (SpatialBuffer[i] is MonsterEntity monster && monster.IsActive && !monster.IsDead)
                {
                    float dx = monster.Position.X - center.X;
                    float dy = monster.Position.Y - center.Y;
                    float normX = dx * invRx;
                    float normY = dy * invRy;

                    if (normX * normX + normY * normY > 1.0f) continue;

                    monster.ApplyChill(chillDuration, slowFactor);
                    CombatHitResolver.ResolveHit(
                        caster, monster, damagePerTick, DamageType.Ice,
                        center, grid, eventBus, rune, skillId);
                    affected++;
                }
            }
            return affected;
        }

        /// <summary>
        /// Computes the average living monster cluster center for side-scrolling re-centering.
        /// </summary>
        public static Vector2D ComputeClusterCenter(
            Vector2D searchOrigin,
            float searchRadius,
            Vector2D fallbackCenter,
            SpatialGrid2D<MonsterEntity> grid)
        {
            if (grid == null) return fallbackCenter;

            int count = grid.QueryRadiusNonAlloc(searchOrigin, searchRadius, TargetBuffer);
            Vector2D sumPos = Vector2D.Zero;
            int livingCount = 0;

            for (int i = 0; i < count; i++)
            {
                var m = TargetBuffer[i];
                if (m != null && m.IsActive && !m.IsDead)
                {
                    sumPos += m.Position;
                    livingCount++;
                }
            }

            return livingCount > 0 ? sumPos * (1.0f / livingCount) : fallbackCenter;
        }

        /// <summary>
        /// Selects a smart living enemy target for Glacial Cataclysm spikes in side-scroll mode.
        /// </summary>
        public static bool TrySelectSmartSpikeTarget(
            Vector2D center,
            float zoneRadius,
            bool isGiant,
            Random rng,
            SpatialGrid2D<MonsterEntity> grid,
            out Vector2D targetPos)
        {
            return TrySelectSmartSpikeTargetInternal(center, zoneRadius, isGiant, rng, null, grid, out targetPos);
        }

        public static bool TrySelectSmartSpikeTarget(
            Vector2D center,
            float zoneRadius,
            bool isGiant,
            IRandomSource rng,
            SpatialGrid2D<MonsterEntity> grid,
            out Vector2D targetPos)
        {
            return TrySelectSmartSpikeTargetInternal(center, zoneRadius, isGiant, null, rng, grid, out targetPos);
        }

        private static bool TrySelectSmartSpikeTargetInternal(
            Vector2D center,
            float zoneRadius,
            bool isGiant,
            Random legacyRng,
            IRandomSource deterministicRng,
            SpatialGrid2D<MonsterEntity> grid,
            out Vector2D targetPos)
        {
            targetPos = center;
            if (grid == null) return false;

            float searchRadius = Math.Max(zoneRadius * 1.4f, 8.5f);
            int count = grid.QueryRadiusNonAlloc(center, searchRadius, TargetBuffer);
            MonsterEntity bestTarget = null;
            float bestScore = float.MinValue;
            int livingCount = 0;

            for (int i = 0; i < count; i++)
            {
                var m = TargetBuffer[i];
                if (m == null || !m.IsActive || m.IsDead) continue;

                TargetBuffer[livingCount++] = m;
                if (isGiant)
                {
                    float dist = (m.Position - center).Magnitude;
                    float score = m.MaxHealth * 0.5f - dist * 4f;
                    if (score > bestScore)
                    {
                        bestScore = score;
                        bestTarget = m;
                    }
                }
            }

            if (!isGiant && livingCount > 0)
            {
                int idx = deterministicRng != null
                    ? deterministicRng.NextInt(0, livingCount)
                    : (legacyRng != null ? legacyRng.Next(0, livingCount) : 0);
                bestTarget = TargetBuffer[idx];
            }

            if (bestTarget == null) return false;

            targetPos = bestTarget.Position;
            return true;
        }

        /// <summary>
        /// Pulls living monsters inward toward the Cataclysm vortex eye and updates spatial grid cells.
        /// </summary>
        public static int ApplyCataclysmGravityPull(
            Vector2D center,
            float radius,
            float pullForce,
            float deltaTime,
            SpatialGrid2D<MonsterEntity> grid)
        {
            if (grid == null || pullForce <= 0.05f || deltaTime <= 0f || radius <= 0.001f) return 0;

            int mCount = grid.QueryRadiusNonAlloc(center, radius, MonsterBuffer);
            int pulled = 0;
            for (int i = 0; i < mCount; i++)
            {
                var m = MonsterBuffer[i];
                if (m != null && m.IsActive && !m.IsDead)
                {
                    Vector2D diff = center - m.Position;
                    float dist = diff.Magnitude;
                    if (dist > 0.35f)
                    {
                        Vector2D pullDir = diff / dist;
                        float factor = Math.Clamp(dist / radius, 0f, 1f);
                        m.ApplyDisplacement(pullDir * (pullForce * deltaTime * factor));
                        grid.UpdatePosition(m);
                        pulled++;
                    }
                }
            }
            return pulled;
        }

        /// <summary>
        /// Resolves Giant Glacial Spike impact splash damage and 100% Deep Freeze.
        /// </summary>
        public static int ResolveCataclysmGiantSpikeImpact(
            PlayerEntity caster,
            Vector2D impactPos,
            float splashRadius,
            float damage,
            float freezeDuration,
            ISpatialGrid2D grid,
            EventBus eventBus)
        {
            if (grid == null || splashRadius <= 0f) return 0;

            int count = grid.QueryRadiusNonAlloc(impactPos, splashRadius, SpatialBuffer);
            var rune = CombatHitResolver.FindSkillRune(caster, SkillIds.GlacialCataclysm);
            int affected = 0;

            for (int i = 0; i < count; i++)
            {
                if (SpatialBuffer[i] is MonsterEntity monster && monster.IsActive && !monster.IsDead)
                {
                    monster.ApplyFreeze(freezeDuration);
                    CombatHitResolver.ResolveHit(
                        caster, monster, damage, DamageType.Ice,
                        impactPos, grid, eventBus, rune, SkillIds.GlacialCataclysm);
                    affected++;
                }
            }
            return affected;
        }

        /// <summary>
        /// Resolves Glacial Cataclysm expiration shatter explosion AoE and chill.
        /// </summary>
        public static int ResolveCataclysmShatter(
            PlayerEntity caster,
            Vector2D center,
            float radius,
            float shatterDamage,
            ISpatialGrid2D grid,
            EventBus eventBus)
        {
            if (grid == null || radius <= 0f) return 0;

            int count = grid.QueryRadiusNonAlloc(center, radius * 1.15f, SpatialBuffer);
            var rune = CombatHitResolver.FindSkillRune(caster, SkillIds.GlacialCataclysm);
            int affected = 0;

            for (int i = 0; i < count; i++)
            {
                if (SpatialBuffer[i] is MonsterEntity monster && monster.IsActive && !monster.IsDead)
                {
                    monster.ApplyChill(duration: 2.5f, slowFactor: 0.40f);
                    CombatHitResolver.ResolveHit(
                        caster, monster, shatterDamage, DamageType.Ice,
                        center, grid, eventBus, rune, SkillIds.GlacialCataclysm);
                    affected++;
                }
            }
            return affected;
        }

        /// <summary>
        /// Resolves Arrow Rain / Stellar Rain single arrow landing splash damage.
        /// Stellar Rain applies Fireball damage + 3s Burn for cross-class Melt/Overload reactions.
        /// </summary>
        public static int ResolveArrowRainImpact(
            PlayerEntity caster,
            Vector2D impactPos,
            float impactRadius,
            float damage,
            ISpatialGrid2D grid,
            EventBus eventBus,
            bool isStellar = false)
        {
            if (grid == null || impactRadius <= 0f) return 0;

            string skillId = isStellar ? SkillIds.StellarRain : SkillIds.ArrowRain;
            var rune = CombatHitResolver.FindSkillRune(caster, skillId);
            DamageType dmgType = isStellar ? DamageType.Fireball : DamageType.StellarRain;
            float burnDot = isStellar ? Math.Max(5f, damage * 0.12f) : 0f;
            int hitCount = grid.QueryRadiusNonAlloc(impactPos, impactRadius, SpatialBuffer);
            int affected = 0;

            for (int i = 0; i < hitCount; i++)
            {
                if (SpatialBuffer[i] is MonsterEntity monster && monster.IsActive && !monster.IsDead)
                {
                    if (isStellar) monster.ApplyBurn(duration: 3.0f, damagePerTick: burnDot);
                    CombatHitResolver.ResolveHit(
                        caster, monster, damage, dmgType,
                        impactPos, grid, eventBus, rune, skillId);
                    affected++;
                }
            }
            return affected;
        }

        /// <summary>
        /// Resolves Wind Glaive / Phantom Glaive boomerang collision sweep with per-phase deduplication.
        /// Phantom Glaive applies Ice damage + 3s Chill for cross-class Melt/Superconduct reactions.
        /// </summary>
        public static int ResolveWindGlaiveSweep(
            PlayerEntity caster,
            Vector2D position,
            float bladeScale,
            float damage,
            HashSet<int> hitSet,
            ISpatialGrid2D grid,
            EventBus eventBus,
            bool isPhantom = false)
        {
            if (grid == null || hitSet == null) return 0;

            float hitRadius = 0.65f * Math.Max(0.5f, bladeScale);
            string skillId = isPhantom ? SkillIds.PhantomGlaive : SkillIds.Glaive;
            var rune = CombatHitResolver.FindSkillRune(caster, skillId);
            DamageType dmgType = isPhantom ? DamageType.Ice : DamageType.WindGlaive;
            int count = grid.QueryRadiusNonAlloc(position, hitRadius, SpatialBuffer);
            int affected = 0;

            for (int i = 0; i < count; i++)
            {
                if (SpatialBuffer[i] is MonsterEntity monster && monster.IsActive && !monster.IsDead)
                {
                    if (hitSet.Add(monster.Id))
                    {
                        if (isPhantom) monster.ApplyChill(duration: 3.0f, slowFactor: 0.35f);
                        CombatHitResolver.ResolveHit(
                            caster, monster, damage, dmgType,
                            position, grid, eventBus, rune, skillId);
                        affected++;
                    }
                }
            }
            return affected;
        }
    }
}
