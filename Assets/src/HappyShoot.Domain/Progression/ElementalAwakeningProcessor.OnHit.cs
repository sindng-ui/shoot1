using System;
using System.Collections.Generic;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.Skills;
using HappyShoot.Domain.Spatial;

namespace HappyShoot.Domain.Progression
{
    public partial class ElementalAwakeningProcessor
    {
        /// <summary>
        /// Processes all on-hit / on-crit awakening procs for Wizard, Warrior, and Ranger.
        /// Called once per primary skill hit (never on secondary bonus procs).
        /// </summary>
        public void OnSkillHit(
            PlayerEntity caster,
            MonsterEntity target,
            float dealtDamage,
            bool isCrit,
            DamageType damageType,
            string skillId,
            ISpatialGrid2D grid,
            EventBus eventBus)
        {
            if (caster == null || target == null) return;

            var f = caster.ProgressionFlags;
            float ap = caster.Stats.AttackPowerMultiplier;

            ProcessWizardOnHit(caster, target, ap, damageType, skillId, f, grid, eventBus);
            ProcessWarriorOnHit(caster, target, dealtDamage, ap, skillId, f, grid, eventBus);
            ProcessRangerOnHit(caster, target, dealtDamage, isCrit, ap, damageType, skillId, f, grid, eventBus);
        }

        private void ProcessWizardOnHit(
            PlayerEntity caster, MonsterEntity target, float ap, DamageType damageType, string skillId,
            PlayerProgressionFlags f, ISpatialGrid2D grid, EventBus eventBus)
        {
            bool isMagic = damageType == DamageType.Fireball || damageType == DamageType.Ice || damageType == DamageType.Lightning
                || skillId == SkillIds.Fireball || skillId == SkillIds.MeteorStrike || skillId == SkillIds.Blizzard
                || skillId == SkillIds.GlacialCataclysm || skillId == SkillIds.ChainLightning || skillId == SkillIds.GigastormLightning
                || skillId == SkillIds.FrostNova;

            if (f.MIceChanceFreeze && isMagic && !target.IsDead && RollChance(f.MIceFreezeChance))
            {
                target.ApplyFreeze(1.5f);
            }

            if (f.MElecChainOnHit && isMagic && _elecHitCooldown <= 0f && grid != null && RollChance(f.MElecChainOnHitChance))
            {
                _elecHitCooldown = 0.25f;
                FireBonusChain(caster, target.Position, 2, 22f * ap, 4.5f, grid, eventBus, target.Id);
            }
        }

        private void ProcessWarriorOnHit(
            PlayerEntity caster, MonsterEntity target, float dealtDamage, float ap, string skillId,
            PlayerProgressionFlags f, ISpatialGrid2D grid, EventBus eventBus)
        {
            bool isSlash = skillId == SkillIds.Slash || skillId == SkillIds.BloodEater;
            bool isWhirlwind = skillId == SkillIds.Whirlwind || skillId == SkillIds.TempestWhirlwind;
            bool isStomp = skillId == SkillIds.GroundStomp || skillId == SkillIds.Earthshaker;

            if (isSlash)
            {
                if (f.WFireBurnOnHit && !target.IsDead)
                {
                    target.ApplyBurn(f.WFireBurnDuration > 0f ? f.WFireBurnDuration : 3.0f, ComputeBurnDot(caster, dealtDamage * 0.15f));
                }
                if (f.WIceChillOnHit && !target.IsDead)
                {
                    target.ApplyChill(3.0f, f.WIceChillSlowFactor > 0f ? f.WIceChillSlowFactor : 0.40f);
                }
                if (f.WElecShockOnHit && !target.IsDead)
                {
                    target.ApplyShock(4.0f, ComputeShockDot(caster, dealtDamage * 0.12f), f.WElecShockAmplify > 0f ? f.WElecShockAmplify : 0.15f);
                }
            }

            if (isWhirlwind)
            {
                if (f.WFireWhirlwindAura && !target.IsDead)
                {
                    target.ApplyBurn(3.0f, ComputeBurnDot(caster, dealtDamage * 0.14f));
                }
                if (f.WElecWhirlwindDischarge && _elecHitCooldown <= 0f && grid != null)
                {
                    _elecHitCooldown = 0.35f;
                    FireBonusChain(caster, target.Position, 3, 20f * ap, 4.5f, grid, eventBus, target.Id);
                }
            }

            if (isStomp)
            {
                if (f.WFireGroundLava)
                {
                    SpawnLavaZone(target.Position, 2.2f, 5.0f, 18f * ap);
                }
                if (f.WIceStompFreeze && !target.IsDead)
                {
                    target.ApplyFreeze(f.WIceFreezeDuration > 0f ? f.WIceFreezeDuration : 1.5f);
                }
            }

            if (f.WIceShatterExecute && !target.IsDead && (target.IsChilled || target.IsFrozen) && RollChance(f.WIceShatterChance))
            {
                float execDmg = target.IsBoss ? dealtDamage : target.CurrentHealth + 10f;
                target.TakeDamage(execDmg, true, DamageType.Ice, caster.Position);
            }

            if (f.WElecThunderStrike && (isSlash || isWhirlwind || isStomp))
            {
                _warriorHitCounter++;
                if (_warriorHitCounter >= 4)
                {
                    _warriorHitCounter = 0;
                    if (!target.IsDead)
                    {
                        float boltDmg = 40f * ap;
                        target.ApplyShock(4.0f, ComputeShockDot(caster, boltDmg * 0.12f), f.WElecShockAmplify);
                        target.TakeDamage(boltDmg, false, DamageType.Lightning, caster.Position);
                        _chainPosBuffer.Clear();
                        _chainPosBuffer.Add(target.Position);
                        eventBus?.Publish(new ChainLightningExecutedEvent(caster.Position, _chainPosBuffer, boltDmg));
                    }
                }
            }
        }

        private void ProcessRangerOnHit(
            PlayerEntity caster, MonsterEntity target, float dealtDamage, bool isCrit, float ap,
            DamageType damageType, string skillId, PlayerProgressionFlags f, ISpatialGrid2D grid, EventBus eventBus)
        {
            bool isArrow = damageType == DamageType.Arrow || skillId == SkillIds.Bow || skillId == SkillIds.StormBow || skillId == "r_ice4_turret";
            bool isGlaive = damageType == DamageType.WindGlaive || skillId == SkillIds.Glaive || skillId == SkillIds.PhantomGlaive;
            bool isRain = damageType == DamageType.StellarRain || skillId == SkillIds.ArrowRain || skillId == SkillIds.StellarRain;

            if (isArrow)
            {
                if (f.RFireBurnOnHit && !target.IsDead)
                {
                    target.ApplyBurn(f.RFireBurnDuration > 0f ? f.RFireBurnDuration : 3.0f, ComputeBurnDot(caster, dealtDamage * 0.15f));
                }
                if (f.RIceChillOnHit && !target.IsDead)
                {
                    target.ApplyChill(3.0f, f.RIceChillSlowFactor > 0f ? f.RIceChillSlowFactor : 0.40f);
                }
                if ((f.RElecShockOnHit || f.RElecFullPierce) && !target.IsDead)
                {
                    target.ApplyShock(4.0f, ComputeShockDot(caster, dealtDamage * 0.12f), f.RElecShockAmplify > 0f ? f.RElecShockAmplify : 0.15f);
                }
            }

            if (isGlaive && f.RIceGlaiveFrost && !target.IsDead)
            {
                target.ApplyFreeze(f.RIceGlaiveFreezeDuration > 0f ? f.RIceGlaiveFreezeDuration : 0.8f);
            }

            if (isRain && f.RFireMeteorRain && !target.IsDead)
            {
                target.ApplyBurn(2.5f, ComputeBurnDot(caster, dealtDamage * 0.16f));
            }

            if (f.RFireCritExplosion && isCrit && target.IsBurning && grid != null)
            {
                DealAoEFire(caster, target.Position, 1.8f, dealtDamage * 0.60f, 3.0f, grid, eventBus, target.Id);
            }

            if (f.RFirePhoenixSummon && (isArrow || isGlaive || isRain))
            {
                _rangerHitCounter++;
                int threshold = f.RFirePhoenixHitThreshold > 0 ? f.RFirePhoenixHitThreshold : 5;
                if (_rangerHitCounter >= threshold)
                {
                    _rangerHitCounter = 0;
                    _phoenixRemaining = Math.Max(_phoenixRemaining, 8.0f);
                }
            }

            if (f.RElecChainJump && target.IsShocked && _elecHitCooldown <= 0f && grid != null)
            {
                _elecHitCooldown = 0.25f;
                int jumpCount = f.RElecChainCount > 0 ? f.RElecChainCount : 2;
                FireBonusChain(caster, target.Position, jumpCount, dealtDamage * 0.55f, 4.5f, grid, eventBus, target.Id);
            }

            if (f.RElecCritThunder && isCrit && !target.IsDead)
            {
                float mult = target.IsShocked ? 3.0f : 1.0f;
                float boltDmg = 25f * ap * mult;
                target.TakeDamage(boltDmg, false, DamageType.Lightning, caster.Position);
                _chainPosBuffer.Clear();
                _chainPosBuffer.Add(target.Position);
                eventBus?.Publish(new ChainLightningExecutedEvent(caster.Position, _chainPosBuffer, boltDmg));
            }
        }

        private void SpawnLavaZone(Vector2D pos, float radius, float duration, float dmgPerTick)
        {
            int slot = _activeLavaCount < _lavaZones.Length ? _activeLavaCount++ : 0;
            _lavaZones[slot] = new LavaZone
            {
                Position = pos,
                Radius = radius,
                RemainingDuration = duration,
                TickTimer = 0f,
                DamagePerTick = dmgPerTick
            };
        }

        private void DealAoEFire(
            PlayerEntity caster, Vector2D center, float radius, float damage, float burnDuration,
            ISpatialGrid2D grid, EventBus eventBus, int excludeId = -1)
        {
            int count = grid.QueryRadiusNonAlloc(center, radius, _queryBuffer);
            float burnDot = ComputeBurnDot(caster, damage * 0.12f);
            for (int i = 0; i < count; i++)
            {
                if (_queryBuffer[i] is MonsterEntity m && m.IsActive && !m.IsDead && m.Id != excludeId)
                {
                    m.ApplyBurn(burnDuration, burnDot);
                    m.TakeDamage(damage, false, DamageType.Fireball, center);
                }
            }
            eventBus?.Publish(new FireballExplodedEvent(center, radius, damage));
        }

        private void DealAoEIceShards(
            PlayerEntity caster, Vector2D center, float radius, float damage,
            ISpatialGrid2D grid, EventBus eventBus, int excludeId)
        {
            int count = grid.QueryRadiusNonAlloc(center, radius, _queryBuffer);
            for (int i = 0; i < count; i++)
            {
                if (_queryBuffer[i] is MonsterEntity m && m.IsActive && !m.IsDead && m.Id != excludeId)
                {
                    m.ApplyChill(2.0f, 0.40f);
                    m.TakeDamage(damage, false, DamageType.Ice, center);
                }
            }
            eventBus?.Publish(new MonsterShatteredEvent(excludeId, center, radius));
        }

        private void FireBonusChain(
            PlayerEntity caster, Vector2D origin, int maxJumps, float damage, float jumpRadius,
            ISpatialGrid2D grid, EventBus eventBus, int excludeId)
        {
            _chainVisited.Clear();
            _chainPosBuffer.Clear();
            if (excludeId >= 0) _chainVisited.Add(excludeId);

            Vector2D cur = origin;
            for (int j = 0; j < maxJumps; j++)
            {
                var next = FindClosestAlive(grid, cur, jumpRadius, -1, _chainVisited);
                if (next == null) break;

                _chainVisited.Add(next.Id);
                next.ApplyShock(5.0f, ComputeShockDot(caster, damage * 0.12f));
                next.TakeDamage(damage, false, DamageType.Lightning, cur);
                _chainPosBuffer.Add(next.Position);
                cur = next.Position;
            }

            if (_chainPosBuffer.Count > 0)
            {
                eventBus?.Publish(new ChainLightningExecutedEvent(origin, _chainPosBuffer, damage));
            }
        }

        private MonsterEntity FindClosestAlive(
            ISpatialGrid2D grid, Vector2D origin, float radius, int excludeId, HashSet<int> visited = null)
        {
            int count = grid.QueryRadiusNonAlloc(origin, radius, _queryBuffer);
            MonsterEntity closest = null;
            float bestSq = float.MaxValue;
            for (int i = 0; i < count; i++)
            {
                if (_queryBuffer[i] is MonsterEntity m && m.IsActive && !m.IsDead && m.Id != excludeId)
                {
                    if (visited != null && visited.Contains(m.Id)) continue;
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
