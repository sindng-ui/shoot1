using System;
using UnityEngine;
using HappyShoot.Domain.Combat;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.Skills;
using HappyShoot.Domain.Spatial;
using HappyShoot.View.Config;
using HappyShoot.View.Monsters;
using HappyShoot.View.Projectiles;

namespace HappyShoot.View.Companion
{
    /// <summary>
    /// Presentation dispatcher for executing companion active skills.
    /// Delegates all hit detection, SpatialGrid2D queries, status effects, and damage to Domain CompanionCombatResolver.
    /// </summary>
    public static class CompanionSkillExecutor
    {
        public static void ExecuteSkill(
            string skillId,
            int skillLevel,
            CompanionEntity entity,
            Vector2 attackDir,
            MonsterSpawnerView spawnerView,
            ProjectileManagerView projManager,
            EventBus eventBus,
            Action<float> onSlashTriggered,
            Transform companionTransform = null,
            Action<string, Vector2, int> onSkillVisualTriggered = null)
        {
            if (entity == null) return;
            var cfg = SkillConfigRepository.Instance.GetConfig();
            float areaMult = entity.GetEffectiveAreaMultiplier();
            var dir2D = new Vector2D(attackDir.x, attackDir.y);
            var grid = spawnerView?.MonsterGrid;

            switch (skillId)
            {
                case SkillIds.Slash:
                    onSlashTriggered?.Invoke(Mathf.Atan2(attackDir.y, attackDir.x) * Mathf.Rad2Deg);
                    CompanionCombatResolver.ResolveSlash(entity, dir2D, cfg.Slash.Damage, cfg.Slash.Radius * areaMult, cfg.Slash.ArcAngle, grid, eventBus);
                    break;

                case SkillIds.GroundStomp:
                    onSkillVisualTriggered?.Invoke(SkillIds.GroundStomp, attackDir, 1);
                    CompanionCombatResolver.ResolveGroundStomp(entity, dir2D, cfg.GroundStomp.Damage, cfg.GroundStomp.Length * areaMult, cfg.GroundStomp.Radius, skillLevel, grid, eventBus);
                    break;

                case SkillIds.Whirlwind:
                    onSkillVisualTriggered?.Invoke(SkillIds.Whirlwind, attackDir, 1);
                    CompanionCombatResolver.ResolveWhirlwind(entity, cfg.Whirlwind.Damage, cfg.Whirlwind.Radius * areaMult, grid, eventBus);
                    break;

                case SkillIds.Bow:
                    onSkillVisualTriggered?.Invoke(SkillIds.Bow, attackDir, cfg.Bow.ArrowCount + (skillLevel - 1));
                    ExecuteBow(cfg.Bow.Damage, cfg.Bow.Speed, cfg.Bow.ArrowCount, cfg.Bow.SpreadAngle, skillLevel, entity, attackDir, projManager, eventBus);
                    break;

                case SkillIds.Glaive:
                    onSkillVisualTriggered?.Invoke(SkillIds.Glaive, attackDir, 1);
                    ExecuteGlaive(cfg.Glaive.Damage, cfg.Glaive.Speed, cfg.Glaive.Distance, entity, attackDir, companionTransform, eventBus);
                    break;

                case SkillIds.ArrowRain:
                    onSkillVisualTriggered?.Invoke(SkillIds.ArrowRain, attackDir, 1);
                    ExecuteArrowRain(cfg.ArrowRain.Damage, cfg.ArrowRain.Radius * areaMult, entity, attackDir, eventBus);
                    break;

                case SkillIds.Fireball:
                    onSkillVisualTriggered?.Invoke(SkillIds.Fireball, attackDir, 1);
                    ExecuteWizardFireball(cfg.Fireball.Damage, cfg.Fireball.Radius * areaMult, cfg.Fireball.Speed, entity, attackDir, eventBus);
                    break;

                case SkillIds.Blizzard:
                    onSkillVisualTriggered?.Invoke(SkillIds.Blizzard, attackDir, 1);
                    ExecuteWizardBlizzard(cfg.Blizzard.Damage, cfg.Blizzard.Radius * areaMult, cfg.Blizzard.Duration, cfg.Blizzard.TickInterval, cfg.Blizzard.SlowFactor, cfg.Blizzard.ChillDuration, cfg.Blizzard.EnableVortex, entity, attackDir, eventBus);
                    break;

                case SkillIds.ChainLightning:
                    onSkillVisualTriggered?.Invoke(SkillIds.ChainLightning, attackDir, 1);
                    CompanionCombatResolver.ResolveWizardChainLightning(entity, cfg.ChainLightning.Damage, cfg.ChainLightning.ChainCount, cfg.ChainLightning.JumpRadius * areaMult, grid, eventBus);
                    break;

                default:
                    if (entity.Type == CompanionType.Warrior)
                    {
                        onSlashTriggered?.Invoke(Mathf.Atan2(attackDir.y, attackDir.x) * Mathf.Rad2Deg);
                        CompanionCombatResolver.ResolveSlash(entity, dir2D, 35f, 2.5f * areaMult, 150f, grid, eventBus);
                    }
                    else if (entity.Type == CompanionType.Wizard)
                    {
                        onSkillVisualTriggered?.Invoke(SkillIds.Fireball, attackDir, 1);
                        ExecuteWizardFireball(35f, 1.6f * areaMult, 14f, entity, attackDir, eventBus);
                    }
                    else
                    {
                        onSkillVisualTriggered?.Invoke(SkillIds.Bow, attackDir, 1);
                        ExecuteBow(25f, 16f, 1, 0f, 1, entity, attackDir, projManager, eventBus);
                    }
                    break;
            }
        }

        private static void ExecuteBow(
            float baseDmg, float speed, int count, float spreadAngle, int level,
            CompanionEntity entity, Vector2 attackDir,
            ProjectileManagerView projManager, EventBus eventBus)
        {
            float actualDamage = entity.CalculateFinalDamage(baseDmg);
            int totalArrows = count + (level - 1);

            if (projManager?.DomainManager != null)
            {
                if (totalArrows <= 1)
                {
                    projManager.DomainManager.LaunchProjectile(entity.Position, new Vector2D(attackDir.x, attackDir.y), speed, actualDamage, 999);
                }
                else
                {
                    float baseAngle = Mathf.Atan2(attackDir.y, attackDir.x) * Mathf.Rad2Deg;
                    float halfSpread = spreadAngle * 0.5f;
                    for (int i = 0; i < totalArrows; i++)
                    {
                        float t = (totalArrows == 1) ? 0.5f : (float)i / (totalArrows - 1);
                        float rad = ((baseAngle - halfSpread) + (spreadAngle * t)) * Mathf.Deg2Rad;
                        projManager.DomainManager.LaunchProjectile(entity.Position, new Vector2D(Mathf.Cos(rad), Mathf.Sin(rad)), speed, actualDamage, 999);
                    }
                }
            }
            eventBus?.Publish(new PlaySoundEvent(SoundEffectType.BowShoot));
        }

        private static void ExecuteGlaive(
            float baseDmg, float speed, float distance,
            CompanionEntity entity, Vector2 attackDir,
            Transform companionTransform, EventBus eventBus)
        {
            float actualDamage = entity.CalculateFinalDamage(baseDmg);
            Vector2 origin = companionTransform != null
                ? (Vector2)companionTransform.position
                : new Vector2(entity.Position.X, entity.Position.Y);

            eventBus?.Publish(new WindGlaiveExecutedEvent(
                new Vector2D(origin.x, origin.y),
                new Vector2D(attackDir.x, attackDir.y),
                actualDamage,
                distance,
                speed,
                glaiveCount: 1,
                returnCasterId: (int)entity.Type + 1,
                isCompanionReturn: true,
                companionType: entity.Type));

            eventBus?.Publish(new PlaySoundEvent(SoundEffectType.BowShoot));
        }

        private static void ExecuteArrowRain(float baseDmg, float radius, CompanionEntity entity, Vector2 attackDir, EventBus eventBus)
        {
            float actualDamage = entity.CalculateFinalDamage(baseDmg);
            Vector2 rainCenter = new Vector2(entity.Position.X, entity.Position.Y) + attackDir * 3.5f;
            eventBus?.Publish(new ArrowRainExecutedEvent(new Vector2D(rainCenter.x, rainCenter.y), radius, duration: 1.5f, arrowCount: 20, damagePerArrow: actualDamage));
            eventBus?.Publish(new PlaySoundEvent(SoundEffectType.BowShoot));
        }

        private static void ExecuteWizardFireball(float baseDmg, float radius, float speed, CompanionEntity entity, Vector2 attackDir, EventBus eventBus)
        {
            float actualDamage = entity.CalculateFinalDamage(baseDmg);
            Vector2D start = entity.Position + new Vector2D(attackDir.x * 0.35f, attackDir.y * 0.35f);
            Vector2D target = entity.Position + new Vector2D(attackDir.x * 5.0f, attackDir.y * 5.0f);
            eventBus?.Publish(new FireballLaunchedEvent(start, target, radius, actualDamage, speed));
            eventBus?.Publish(new PlaySoundEvent(SoundEffectType.Fireball, 0.55f));
        }

        private static void ExecuteWizardBlizzard(
            float baseDmg, float radius, float duration, float tickInterval, float slowFactor, float chillDuration, bool enableVortex,
            CompanionEntity entity, Vector2 attackDir, EventBus eventBus)
        {
            float actualDamage = entity.CalculateFinalDamage(baseDmg);
            Vector2D center = entity.Position + new Vector2D(attackDir.x * 4.2f, attackDir.y * 4.2f);
            eventBus?.Publish(new BlizzardExecutedEvent(center, radius, duration * 0.8f, tickInterval, actualDamage, slowFactor, chillDuration, enableVortex));
            eventBus?.Publish(new PlaySoundEvent(SoundEffectType.MagicExplosion, 0.50f));
        }
    }
}
