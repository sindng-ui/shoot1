using System;
using HappyShoot.Domain.Combat;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.Projectiles;
using HappyShoot.Domain.Skills;
using HappyShoot.Domain.Spatial;

namespace HappyShoot.Domain.Entities
{
    /// <summary>
    /// Data-driven Tag-In entrance skill &amp; synergy buff execution for ExpeditionParty,
    /// powered by HeroClassCatalog.Get(classType).TagInSpec (split to keep ExpeditionParty &lt;= 500 lines).
    /// </summary>
    public partial class ExpeditionParty
    {
        private string ExecuteTagInSkillAndBuff(
            PlayerEntity hero,
            CharacterClassType classType,
            ISpatialGrid2D enemyGrid,
            ProjectileManager projMgr)
        {
            HeroTagInSpec spec = HeroClassCatalog.Get(classType).TagInSpec;
            float ap = hero.Stats.AttackPowerMultiplier;
            float dmg = spec.BaseDamage * ap;
            Vector2D pos = hero.Position;

            hero.SetTagSynergyBuff(
                TagSynergyDuration,
                cdrBonus: spec.CdrBonus,
                armorBonus: spec.ArmorBonus,
                moveSpeedBonus: spec.MoveSpeedBonus,
                critBonus: spec.CritBonus);

            if (spec.Kind == HeroTagInKind.PiercingFanVolley)
            {
                Vector2D baseDir = hero.AimDirection.SqrMagnitude > 0.01f ? hero.AimDirection.Normalized : Vector2D.Right;
                if (projMgr != null)
                {
                    float baseAngle = (float)Math.Atan2(baseDir.Y, baseDir.X);
                    float spreadRad = spec.SpreadAngleDeg * (float)Math.PI / 180f;
                    float step = spec.ArrowCount > 1 ? (spreadRad / (spec.ArrowCount - 1)) : 0f;
                    float start = baseAngle - spreadRad * 0.5f;

                    for (int i = 0; i < spec.ArrowCount; i++)
                    {
                        float a = start + step * i;
                        Vector2D dir = new Vector2D((float)Math.Cos(a), (float)Math.Sin(a));
                        projMgr.LaunchProjectile(
                            pos, dir, spec.ProjectileSpeed * hero.Stats.ProjectileSpeedMultiplier, dmg, 999, 2.0f,
                            0f, 0f, hero.Stats.CritChance + spec.CritBonus, hero.Stats.CritDamageMultiplier,
                            hero, Forge.RuneModifiers.None, spec.TagSkillId);
                    }
                }
                else if (enemyGrid != null)
                {
                    float shockDot = Math.Max(4f, dmg * 0.10f);
                    int hit = enemyGrid.QueryRadiusNonAlloc(pos, spec.BaseRadius, _tagQueryBuffer);
                    for (int i = 0; i < hit && i < spec.ArrowCount; i++)
                    {
                        if (_tagQueryBuffer[i] is MonsterEntity m && m.IsActive && !m.IsDead)
                        {
                            m.ApplyShock(duration: 3.0f, damagePerTick: shockDot, damageAmplify: 0.15f);
                            CombatHitResolver.ResolveHit(hero, m, dmg, DamageType.Lightning, pos, enemyGrid, _eventBus, Forge.RuneModifiers.None, spec.TagSkillId);
                        }
                    }
                }

                _eventBus?.Publish(new PiercingArrowExecutedEvent(pos, baseDir, spec.ArrowCount));
                _eventBus?.Publish(new SkillVisualTriggerEvent(hero.Id, SkillIds.Bow, pos, baseDir, spec.BaseRadius, 0f, spec.ArrowCount, isEvolved: false));
                _eventBus?.Publish(new TagInSkillExecutedEvent(classType, spec.SkillName, pos, spec.BaseRadius));
                _eventBus?.Publish(new PlaySoundEvent(spec.SoundType, spec.SoundVolume));
                return spec.SkillName;
            }

            float radius = spec.BaseRadius * hero.Stats.AreaMultiplier;
            bool isIceNova = spec.Kind == HeroTagInKind.RadialChillNova;
            if (enemyGrid != null)
            {
                int hit = enemyGrid.QueryRadiusNonAlloc(pos, radius, _tagQueryBuffer);
                for (int i = 0; i < hit; i++)
                {
                    if (_tagQueryBuffer[i] is MonsterEntity m && m.IsActive && !m.IsDead)
                    {
                        if (isIceNova) m.ApplyChill(spec.StatusDuration, spec.StatusSlowFactor);
                        else m.ApplyFreeze(spec.StatusDuration);

                        CombatHitResolver.ResolveHit(
                            hero, m, dmg, isIceNova ? DamageType.Ice : DamageType.Default,
                            pos, enemyGrid, _eventBus, Forge.RuneModifiers.None, spec.TagSkillId);
                    }
                }
            }

            if (isIceNova)
            {
                _eventBus?.Publish(new FrostNovaExecutedEvent(pos, radius, dmg));
                _eventBus?.Publish(new SkillVisualTriggerEvent(hero.Id, SkillIds.FrostNova, pos, hero.AimDirection, radius, 0f, 1, isEvolved: false));
            }
            else
            {
                _eventBus?.Publish(new WhirlwindExecutedEvent(pos, radius));
                _eventBus?.Publish(new SkillVisualTriggerEvent(hero.Id, SkillIds.Whirlwind, pos, hero.AimDirection, radius, 360f, 1, isEvolved: false));
            }

            _eventBus?.Publish(new TagInSkillExecutedEvent(classType, spec.SkillName, pos, radius));
            _eventBus?.Publish(new PlaySoundEvent(spec.SoundType, spec.SoundVolume));
            return spec.SkillName;
        }
    }
}
