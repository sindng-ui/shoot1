using System;
using System.Collections.Generic;
using HappyShoot.Domain.Combat;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.Forge;
using HappyShoot.Domain.Spatial;
using HappyShoot.Domain.Stats;

namespace HappyShoot.Domain.Skills
{
    /// <summary>
    /// Centralized zero-GC combat hit pipeline used by both Domain direct-damage skills
    /// and View delayed-impact skill managers.
    /// Executes crit rolling, frontal-shield pierce rune bonus, Leech/Chain/Detonate runes,
    /// and ElementalAwakeningProcessor on-hit/on-kill hooks with strict anti-recursion guards.
    /// </summary>
    public static class CombatHitResolver
    {
        private static readonly List<ISpatialEntity> _queryBuffer = new List<ISpatialEntity>(48);
        private static readonly List<Vector2D> _chainLineBuffer = new List<Vector2D>(2);
        private static Random _rng = new Random();

        public static void SetRandom(Random rng)
        {
            if (rng != null) _rng = rng;
        }

        /// <summary>
        /// Resolves a single skill hit against a monster, returning the final applied damage.
        /// </summary>
        public static float ResolveHit(
            PlayerEntity caster,
            MonsterEntity target,
            float rawDamage,
            DamageType damageType,
            Vector2D sourcePos,
            ISpatialGrid2D grid,
            EventBus eventBus,
            RuneModifiers rune,
            string skillId,
            bool isBonusProc = false)
        {
            if (target == null || !target.IsActive || target.IsDead || rawDamage <= 0f)
                return 0f;

            // Pierce rune bonus against Ironclad Phalanx frontal 85% shield (mitigates shield by ~50%)
            float adjustedRaw = rawDamage;
            if (rune.IsActive && rune.ExtraPierceCount > 0 && target.IsFrontalGuard(sourcePos))
            {
                adjustedRaw = rawDamage * 3.5f; // 3.5 * 0.15 = 0.525x instead of 0.15x
            }

            float hitDmg;
            bool isCrit;
            if (caster != null)
            {
                (hitDmg, isCrit) = caster.RollDamage(adjustedRaw);
                if (target.IsBoss || target.IsElite)
                {
                    hitDmg *= caster.RelicBossDamageMultiplier;
                }
                if (target.IsBoss && target.IsBossGroggy && caster.RelicGroggyDamageBonus > 0f)
                {
                    hitDmg *= (1f + caster.RelicGroggyDamageBonus);
                }
            }
            else
            {
                hitDmg = adjustedRaw;
                isCrit = false;
            }

            bool wasBurning = target.IsBurning;
            bool wasChilled = target.IsChilled || target.IsFrozen;
            bool wasShocked = target.IsShocked;

            HitImpactSpec impact = HitWeightClassifier.Classify(skillId, damageType, isCrit);
            float kbImpulse = isBonusProc ? impact.KnockbackImpulse * 0.45f : impact.KnockbackImpulse;
            float poiseDmg = isBonusProc ? impact.PoiseDamage * 0.45f : impact.PoiseDamage;
            float carryDamage = isBonusProc ? 0f : hitDmg;

            target.TakeDamageWithImpact(hitDmg, isCrit, damageType, sourcePos, impact.Tier, kbImpulse, poiseDmg, carryDamage);

            if (target.IsBoss && !target.IsDead && !isBonusProc && !string.IsNullOrEmpty(skillId))
            {
                float breakMult = caster != null ? caster.RelicBossBreakGainMultiplier : 1.0f;
                if (skillId == SkillIds.TagWarrior || skillId == SkillIds.TagRanger || skillId == SkillIds.TagWizard)
                {
                    float amt = target.BossPhasePolicy.GetDefaultBreakAmount(BossBreakSource.TagInEntrance) * breakMult;
                    target.ApplyBossBreakDamage(BossBreakSource.TagInEntrance, amt);
                }
                else if (skillId == SkillIds.GroundStomp || skillId == SkillIds.Earthshaker)
                {
                    float amt = target.BossPhasePolicy.GetDefaultBreakAmount(BossBreakSource.HeavyStomp) * breakMult;
                    target.ApplyBossBreakDamage(BossBreakSource.HeavyStomp, amt);
                }
                else if (skillId == SkillIds.TrinityBurst)
                {
                    float amt = target.BossPhasePolicy.GetDefaultBreakAmount(BossBreakSource.TrinityBurst) * breakMult;
                    target.ApplyBossBreakDamage(BossBreakSource.TrinityBurst, amt);
                }
            }

            if (!isBonusProc)
            {
                DamageMeterTracker.ActiveTracker?.RecordSkillDamage(
                    skillId,
                    caster != null ? caster.ClassType : CharacterClassType.Wizard,
                    hitDmg,
                    isCrit);
            }

            if (caster == null || isBonusProc)
                return hitDmg;

            // 0. Elemental Reaction Combo Pipeline (Melt / Overload / Superconduct + Tag Resonance)
            ElementalReactionResolver.TryResolveReaction(
                caster, target, hitDmg, damageType, wasBurning, wasChilled, wasShocked, grid, eventBus);

            // 1. Rune: Leech (Life Steal with per-second 15% MaxHP soft cap)
            if (rune.IsActive && rune.LifeStealPercent > 0f)
            {
                caster.HealWithLifeStealCap(hitDmg * rune.LifeStealPercent);
            }

            // 2. Rune: Chain (chance to arc 65% damage to closest adjacent enemy within 4.5m)
            if (rune.IsActive && rune.ChainChance > 0f && grid != null && _rng.NextDouble() < rune.ChainChance)
            {
                MonsterEntity chainTarget = FindClosestNeighbor(grid, target.Position, 4.5f, target.Id);
                if (chainTarget != null)
                {
                    float chainDmg = hitDmg * 0.65f;
                    ResolveHit(caster, chainTarget, chainDmg, DamageType.Lightning, target.Position, grid, eventBus, RuneModifiers.None, skillId, isBonusProc: true);
                    _chainLineBuffer.Clear();
                    _chainLineBuffer.Add(target.Position);
                    _chainLineBuffer.Add(chainTarget.Position);
                    eventBus?.Publish(new ChainLightningExecutedEvent(target.Position, _chainLineBuffer, chainDmg));
                }
            }

            // 3. Rune: Detonate (death explosion dealing DeathExplosionPercent of hitDmg in 2.5m)
            if (rune.IsActive && rune.DeathExplosionPercent > 0f && target.IsDead && grid != null)
            {
                float blastDmg = hitDmg * rune.DeathExplosionPercent;
                int count = grid.QueryRadiusNonAlloc(target.Position, 2.5f, _queryBuffer);
                for (int i = 0; i < count; i++)
                {
                    if (_queryBuffer[i] is MonsterEntity neighbor && neighbor.IsActive && !neighbor.IsDead && neighbor.Id != target.Id)
                    {
                        ResolveHit(caster, neighbor, blastDmg, DamageType.Fireball, target.Position, grid, eventBus, RuneModifiers.None, skillId, isBonusProc: true);
                    }
                }
                eventBus?.Publish(new FireballExplodedEvent(target.Position, 2.5f, blastDmg));
            }

            // 4. Elemental Awakening Hooks (36 nodes across Wizard/Warrior/Ranger)
            caster.AwakeningProcessor?.OnSkillHit(caster, target, hitDmg, isCrit, damageType, skillId, grid, eventBus);
            if (target.IsDead)
            {
                caster.AwakeningProcessor?.OnMonsterKilled(caster, target.Position, target.Id, wasBurning, wasChilled, wasShocked, grid, eventBus);
            }

            return hitDmg;
        }

        /// <summary>
        /// Convenience lookup for active rune modifiers on a caster's skill by ID.
        /// </summary>
        public static RuneModifiers FindSkillRune(PlayerEntity caster, string skillId)
        {
            if (caster == null || string.IsNullOrEmpty(skillId)) return RuneModifiers.None;
            var skill = caster.GetSkill(skillId);
            if (skill is CompositeSkill comp) return comp.Rune;
            return RuneModifiers.None;
        }

        private static MonsterEntity FindClosestNeighbor(ISpatialGrid2D grid, Vector2D origin, float radius, int excludeId)
        {
            int count = grid.QueryRadiusNonAlloc(origin, radius, _queryBuffer);
            MonsterEntity closest = null;
            float bestSq = float.MaxValue;
            for (int i = 0; i < count; i++)
            {
                if (_queryBuffer[i] is MonsterEntity m && m.IsActive && !m.IsDead && m.Id != excludeId)
                {
                    float dSq = (m.Position - origin).SqrMagnitude;
                    if (dSq < bestSq)
                    {
                        bestSq = dSq;
                        closest = m;
                    }
                }
            }
            return closest;
        }
    }
}
