using System;
using System.Collections.Generic;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.Forge;
using HappyShoot.Domain.Skills;
using HappyShoot.Domain.Spatial;
using HappyShoot.Domain.Stats;

namespace HappyShoot.Domain.Combat
{
    /// <summary>
    /// Zero-GC Pure C# Elemental Reaction combo resolver (Melt, Overload, Superconduct)
    /// with per-monster 1.0s ICD and Bonus Tag-In Resonance synergy (+35% damage, -1.0s switch CD).
    /// </summary>
    public static class ElementalReactionResolver
    {
        public const float ReactionInternalCooldown = 1.0f;
        public const float TagResonanceDamageMultiplier = 1.35f;
        public const float TagResonanceCooldownRefund = 1.0f;

        private static readonly List<ISpatialEntity> _queryBuffer = new List<ISpatialEntity>(48);
        private static readonly List<Vector2D> _chainBuffer = new List<Vector2D>(6);

        private enum IncomingElement
        {
            None = 0,
            Fire = 1,
            Ice = 2,
            Lightning = 3
        }

        public static bool TryResolveReaction(
            PlayerEntity caster,
            MonsterEntity target,
            float hitDamage,
            DamageType incomingType,
            bool wasBurning,
            bool wasChilled,
            bool wasShocked,
            ISpatialGrid2D grid,
            EventBus eventBus)
        {
            if (target == null || hitDamage <= 0f || !target.CanTriggerReaction)
                return false;

            IncomingElement incoming = ClassifyElement(incomingType);
            if (incoming == IncomingElement.None)
                return false;

            ElementalReactionType? reaction = MatchReaction(incoming, wasBurning, wasChilled, wasShocked);
            if (!reaction.HasValue)
                return false;

            target.SetReactionCooldown(ReactionInternalCooldown);

            bool isTagResonance = caster != null && caster.HasActiveTagSynergyBuff;
            float resonanceMult = (isTagResonance ? TagResonanceDamageMultiplier : 1.0f)
                * (caster != null ? caster.RelicReactionDamageMultiplier : 1.0f);
            CharacterClassType sourceClass = caster != null ? caster.ClassType : CharacterClassType.Wizard;

            float bonusDamage = 0f;
            int affectedCount = 0;

            switch (reaction.Value)
            {
                case ElementalReactionType.Melt:
                    bonusDamage = hitDamage * 0.65f * resonanceMult;
                    affectedCount = ExecuteMelt(caster, target, bonusDamage, grid, eventBus);
                    break;

                case ElementalReactionType.Overload:
                    bonusDamage = hitDamage * 0.85f * resonanceMult;
                    affectedCount = ExecuteOverload(caster, target, bonusDamage, grid, eventBus);
                    break;

                case ElementalReactionType.Superconduct:
                    bonusDamage = hitDamage * 0.55f * resonanceMult;
                    affectedCount = ExecuteSuperconduct(caster, target, bonusDamage, grid, eventBus);
                    break;
            }

            if (isTagResonance)
            {
                caster.NotifyTagResonanceTriggered();
            }

            if (target.IsBoss && target.IsActive && !target.IsDead)
            {
                var breakSource = reaction.Value == ElementalReactionType.Overload
                    ? BossBreakSource.OverloadReaction
                    : BossBreakSource.ElementalReaction;
                float breakMult = caster != null ? caster.RelicBossBreakGainMultiplier : 1.0f;
                float baseBreak = target.BossPhasePolicy.GetDefaultBreakAmount(breakSource) * breakMult;
                target.ApplyBossBreakDamage(breakSource, baseBreak);
            }

            DamageMeterTracker.ActiveTracker?.RecordReactionDamage(reaction.Value, sourceClass, bonusDamage, isTagResonance);

            eventBus?.Publish(new ElementalReactionTriggeredEvent(
                reaction.Value,
                target.Position,
                bonusDamage,
                Math.Max(1, affectedCount),
                target.Id,
                isTagResonance,
                sourceClass));

            eventBus?.Publish(new PlaySoundEvent(
                reaction.Value == ElementalReactionType.Overload ? SoundEffectType.SupernovaBlast : SoundEffectType.MagicExplosion,
                isTagResonance ? 0.95f : 0.72f));

            return true;
        }

        private static IncomingElement ClassifyElement(DamageType type) => type switch
        {
            DamageType.Fireball => IncomingElement.Fire,
            DamageType.BurnDot => IncomingElement.Fire,
            DamageType.Ice => IncomingElement.Ice,
            DamageType.Lightning => IncomingElement.Lightning,
            DamageType.ShockDot => IncomingElement.Lightning,
            _ => IncomingElement.None
        };

        private static ElementalReactionType? MatchReaction(
            IncomingElement incoming, bool wasBurning, bool wasChilled, bool wasShocked)
        {
            switch (incoming)
            {
                case IncomingElement.Fire:
                    if (wasChilled) return ElementalReactionType.Melt;
                    if (wasShocked) return ElementalReactionType.Overload;
                    return null;

                case IncomingElement.Ice:
                    if (wasBurning) return ElementalReactionType.Melt;
                    if (wasShocked) return ElementalReactionType.Superconduct;
                    return null;

                case IncomingElement.Lightning:
                    if (wasBurning) return ElementalReactionType.Overload;
                    if (wasChilled) return ElementalReactionType.Superconduct;
                    return null;

                default:
                    return null;
            }
        }

        private static int ExecuteMelt(
            PlayerEntity caster, MonsterEntity target, float bonusDmg, ISpatialGrid2D grid, EventBus eventBus)
        {
            int affected = 0;
            Vector2D origin = target.Position;
            target.ApplyVulnerability(3.0f, 0.15f);

            if (target.IsActive && !target.IsDead)
            {
                CombatHitResolver.ResolveHit(caster, target, bonusDmg, DamageType.ReactionMelt, origin, grid, eventBus, RuneModifiers.None, "reaction_melt", isBonusProc: true);
                affected++;
            }

            if (grid != null)
            {
                float steamDmg = bonusDmg * 0.50f;
                int count = grid.QueryRadiusNonAlloc(origin, 2.6f, _queryBuffer);
                for (int i = 0; i < count; i++)
                {
                    if (_queryBuffer[i] is MonsterEntity m && m.IsActive && !m.IsDead && m.Id != target.Id)
                    {
                        m.ApplyVulnerability(3.0f, 0.15f);
                        CombatHitResolver.ResolveHit(caster, m, steamDmg, DamageType.ReactionMelt, origin, grid, eventBus, RuneModifiers.None, "reaction_melt", isBonusProc: true);
                        affected++;
                    }
                }
            }

            return affected;
        }

        private static int ExecuteOverload(
            PlayerEntity caster, MonsterEntity target, float bonusDmg, ISpatialGrid2D grid, EventBus eventBus)
        {
            int affected = 0;
            Vector2D origin = target.Position;

            target.ApplyGuardBreak(4.0f);
            if (target.IsActive && !target.IsDead)
            {
                CombatHitResolver.ResolveHit(caster, target, bonusDmg, DamageType.ReactionOverload, origin, grid, eventBus, RuneModifiers.None, "reaction_overload", isBonusProc: true);
                affected++;
            }

            if (grid != null)
            {
                int count = grid.QueryRadiusNonAlloc(origin, 3.5f, _queryBuffer);
                for (int i = 0; i < count; i++)
                {
                    if (_queryBuffer[i] is MonsterEntity m && m.IsActive && !m.IsDead && m.Id != target.Id)
                    {
                        m.ApplyGuardBreak(4.0f);
                        Vector2D push = m.Position - origin;
                        Vector2D dir = push.SqrMagnitude > 1e-4f ? push.Normalized : Vector2D.Right;
                        m.ApplyDisplacement(dir * 1.4f);
                        CombatHitResolver.ResolveHit(caster, m, bonusDmg, DamageType.ReactionOverload, origin, grid, eventBus, RuneModifiers.None, "reaction_overload", isBonusProc: true);
                        affected++;
                    }
                }
            }

            eventBus?.Publish(new FireballExplodedEvent(origin, 3.5f, bonusDmg));
            return affected;
        }

        private static int ExecuteSuperconduct(
            PlayerEntity caster, MonsterEntity target, float bonusDmg, ISpatialGrid2D grid, EventBus eventBus)
        {
            int affected = 0;
            Vector2D origin = target.Position;
            _chainBuffer.Clear();
            _chainBuffer.Add(origin);

            target.ApplyShock(4.0f, bonusDmg * 0.12f, 0.25f);
            target.ApplyFreeze(1.2f);
            if (target.IsActive && !target.IsDead)
            {
                CombatHitResolver.ResolveHit(caster, target, bonusDmg, DamageType.ReactionSuperconduct, origin, grid, eventBus, RuneModifiers.None, "reaction_superconduct", isBonusProc: true);
                affected++;
            }

            if (grid != null)
            {
                int count = grid.QueryRadiusNonAlloc(origin, 4.5f, _queryBuffer);
                int spread = 0;
                for (int i = 0; i < count && spread < 4; i++)
                {
                    if (_queryBuffer[i] is MonsterEntity m && m.IsActive && !m.IsDead && m.Id != target.Id)
                    {
                        m.ApplyFreeze(1.2f);
                        m.ApplyShock(4.0f, bonusDmg * 0.12f, 0.25f);
                        CombatHitResolver.ResolveHit(caster, m, bonusDmg, DamageType.ReactionSuperconduct, origin, grid, eventBus, RuneModifiers.None, "reaction_superconduct", isBonusProc: true);
                        _chainBuffer.Add(m.Position);
                        spread++;
                        affected++;
                    }
                }
            }

            if (_chainBuffer.Count > 1)
            {
                eventBus?.Publish(new ChainLightningExecutedEvent(origin, _chainBuffer, bonusDmg));
            }
            return affected;
        }
    }
}
