using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.Skills;
using HappyShoot.Domain.Skills.Effects;
using HappyShoot.Domain.Skills.Triggers;

namespace HappyShoot.View.UI
{
    /// <summary>
    /// Live hot-reloading applier that syncs between PlayerEntity active skills and SkillConfigData.
    /// Strictly modular and under 500 lines.
    /// </summary>
    public static class SkillLiveApplier
    {
        public static void ApplyLive(PlayerEntity player, string skillId, SkillConfigData config, bool isInfiniteSpam)
        {
            if (player == null || config == null || string.IsNullOrEmpty(skillId)) return;
            var skill = player.GetSkill(skillId) as CompositeSkill;
            if (skill == null) return;

            float cooldown(float baseCd) => isInfiniteSpam ? 0.06f : baseCd;

            switch (skillId)
            {
                case SkillIds.Slash:
                    if (skill.Effect is GreatswordSlashEffect slash)
                    {
                        slash.BaseDamage = config.Slash.Damage;
                        slash.Radius = config.Slash.Radius;
                        slash.ArcAngleDegrees = config.Slash.ArcAngle;
                    }
                    if (skill.Trigger is CooldownTrigger cdSlash) cdSlash.Cooldown = cooldown(config.Slash.Cooldown);
                    break;
                case SkillIds.GroundStomp:
                    if (skill.Effect is GroundStompEffect stomp)
                    {
                        stomp.BaseDamage = config.GroundStomp.Damage;
                        stomp.Length = config.GroundStomp.Length;
                        stomp.StepRadius = config.GroundStomp.Radius;
                        stomp.LineCount = config.GroundStomp.LineCount;
                    }
                    if (skill.Trigger is CooldownTrigger cdStomp) cdStomp.Cooldown = cooldown(config.GroundStomp.Cooldown);
                    break;
                case SkillIds.Whirlwind:
                    if (skill.Effect is WhirlwindEffect ww)
                    {
                        ww.BaseDamage = config.Whirlwind.Damage;
                        ww.Radius = config.Whirlwind.Radius;
                    }
                    if (skill.Trigger is CooldownTrigger cdWw) cdWw.Cooldown = cooldown(config.Whirlwind.Cooldown);
                    break;
                case SkillIds.Bow:
                    if (skill.Effect is PiercingArrowEffect bow)
                    {
                        bow.BaseDamage = config.Bow.Damage;
                        bow.Speed = config.Bow.Speed;
                        bow.ArrowCount = config.Bow.ArrowCount;
                        bow.SpreadAngleDeg = config.Bow.SpreadAngle;
                    }
                    if (skill.Trigger is CooldownTrigger cdBow) cdBow.Cooldown = cooldown(config.Bow.Cooldown);
                    break;
                case SkillIds.Glaive:
                    if (skill.Effect is WindGlaiveEffect glaive)
                    {
                        glaive.BaseDamage = config.Glaive.Damage;
                        glaive.Speed = config.Glaive.Speed;
                        glaive.MaxDistance = config.Glaive.Distance;
                        glaive.GlaiveCount = config.Glaive.GlaiveCount;
                    }
                    if (skill.Trigger is CooldownTrigger cdGlaive) cdGlaive.Cooldown = cooldown(config.Glaive.Cooldown);
                    break;
                case SkillIds.ArrowRain:
                    if (skill.Effect is ArrowRainEffect ar)
                    {
                        ar.BaseDamage = config.ArrowRain.Damage;
                        ar.Radius = config.ArrowRain.Radius;
                        ar.Duration = config.ArrowRain.Duration;
                        ar.ArrowCount = config.ArrowRain.ArrowCount;
                    }
                    if (skill.Trigger is CooldownTrigger cdAr) cdAr.Cooldown = cooldown(config.ArrowRain.Cooldown);
                    break;
                case SkillIds.Fireball:
                    if (skill.Effect is FireballEffect fb)
                    {
                        fb.BaseDamage = config.Fireball.Damage;
                        fb.Radius = config.Fireball.Radius;
                        fb.Speed = config.Fireball.Speed;
                        fb.FireballCount = config.Fireball.FireballCount;
                    }
                    if (skill.Trigger is CooldownTrigger cdFb) cdFb.Cooldown = cooldown(config.Fireball.Cooldown);
                    break;
                case SkillIds.FrostNova:
                    if (skill.Effect is FrostNovaEffect fn)
                    {
                        fn.BaseDamage = config.FrostNova.Damage;
                        fn.Radius = config.FrostNova.Radius;
                        fn.ChillDuration = config.FrostNova.ChillDuration;
                    }
                    if (skill.Trigger is CooldownTrigger cdFn) cdFn.Cooldown = cooldown(config.FrostNova.Cooldown);
                    break;
                case SkillIds.Blizzard:
                    if (skill.Effect is BlizzardEffect bz)
                    {
                        bz.BaseDamage = config.Blizzard.Damage;
                        bz.Radius = config.Blizzard.Radius;
                        bz.Duration = config.Blizzard.Duration;
                        bz.TickInterval = config.Blizzard.TickInterval;
                        bz.SlowFactor = config.Blizzard.SlowFactor;
                        bz.ChillDuration = config.Blizzard.ChillDuration;
                        bz.EnableVortex = config.Blizzard.EnableVortex;
                    }
                    player.EventBus?.Publish(new SkillZoneLiveTuningEvent(
                        isCataclysm: false,
                        hasVortex: true, enableVortex: config.Blizzard.EnableVortex,
                        hasDecalOpacity: true, decalOpacity: config.Blizzard.DecalOpacity));
                    if (skill.Trigger is CooldownTrigger cdBz) cdBz.Cooldown = cooldown(config.Blizzard.Cooldown);
                    break;
                case SkillIds.ChainLightning:
                    if (skill.Effect is ChainLightningEffect cl)
                    {
                        cl.BaseDamage = config.ChainLightning.Damage;
                        cl.ChainCount = config.ChainLightning.ChainCount;
                        cl.JumpRadius = config.ChainLightning.JumpRadius;
                    }
                    if (skill.Trigger is CooldownTrigger cdCl) cdCl.Cooldown = cooldown(config.ChainLightning.Cooldown);
                    break;
                case SkillIds.Orbital:
                    if (skill.Effect is OrbitingBladesEffect orb)
                    {
                        orb.BaseDamage = config.Orbital.Damage;
                        orb.OrbitRadius = config.Orbital.Radius;
                        orb.RotationSpeed = config.Orbital.RotationSpeed;
                        orb.BladeCount = config.Orbital.BladeCount;
                    }
                    if (skill.Trigger is CooldownTrigger cdOrb) cdOrb.Cooldown = cooldown(config.Orbital.Cooldown);
                    break;
                default:
                    SkillLiveEvolutionApplier.ApplyEvolvedLive(skill, skillId, config, isInfiniteSpam, player.EventBus);
                    break;
            }
        }

        public static void PullSkillStatsToConfig(PlayerEntity player, string skillId, SkillConfigData config)
        {
            if (player == null || config == null || string.IsNullOrEmpty(skillId)) return;
            var skill = player.GetSkill(skillId) as CompositeSkill;
            if (skill == null) return;

            switch (skillId)
            {
                case SkillIds.Slash:
                    if (skill.Effect is GreatswordSlashEffect slash)
                    {
                        config.Slash.Damage = slash.BaseDamage;
                        config.Slash.Radius = slash.Radius;
                        config.Slash.ArcAngle = slash.ArcAngleDegrees;
                    }
                    if (skill.Trigger is CooldownTrigger cdSlash) config.Slash.Cooldown = cdSlash.Cooldown;
                    break;
                case SkillIds.GroundStomp:
                    if (skill.Effect is GroundStompEffect stomp)
                    {
                        config.GroundStomp.Damage = stomp.BaseDamage;
                        config.GroundStomp.Length = stomp.Length;
                        config.GroundStomp.Radius = stomp.StepRadius;
                        config.GroundStomp.LineCount = stomp.LineCount;
                    }
                    if (skill.Trigger is CooldownTrigger cdStomp) config.GroundStomp.Cooldown = cdStomp.Cooldown;
                    break;
                case SkillIds.Whirlwind:
                    if (skill.Effect is WhirlwindEffect ww)
                    {
                        config.Whirlwind.Damage = ww.BaseDamage;
                        config.Whirlwind.Radius = ww.Radius;
                    }
                    if (skill.Trigger is CooldownTrigger cdWw) config.Whirlwind.Cooldown = cdWw.Cooldown;
                    break;
                case SkillIds.Bow:
                    if (skill.Effect is PiercingArrowEffect bow)
                    {
                        config.Bow.Damage = bow.BaseDamage;
                        config.Bow.Speed = bow.Speed;
                        config.Bow.ArrowCount = bow.ArrowCount;
                        config.Bow.SpreadAngle = bow.SpreadAngleDeg;
                    }
                    if (skill.Trigger is CooldownTrigger cdBow) config.Bow.Cooldown = cdBow.Cooldown;
                    break;
                case SkillIds.Glaive:
                    if (skill.Effect is WindGlaiveEffect glaive)
                    {
                        config.Glaive.Damage = glaive.BaseDamage;
                        config.Glaive.Speed = glaive.Speed;
                        config.Glaive.Distance = glaive.MaxDistance;
                        config.Glaive.GlaiveCount = glaive.GlaiveCount;
                    }
                    if (skill.Trigger is CooldownTrigger cdGlaive) config.Glaive.Cooldown = cdGlaive.Cooldown;
                    break;
                case SkillIds.ArrowRain:
                    if (skill.Effect is ArrowRainEffect ar)
                    {
                        config.ArrowRain.Damage = ar.BaseDamage;
                        config.ArrowRain.Radius = ar.Radius;
                        config.ArrowRain.Duration = ar.Duration;
                        config.ArrowRain.ArrowCount = ar.ArrowCount;
                    }
                    if (skill.Trigger is CooldownTrigger cdAr) config.ArrowRain.Cooldown = cdAr.Cooldown;
                    break;
                case SkillIds.Fireball:
                    if (skill.Effect is FireballEffect fb)
                    {
                        config.Fireball.Damage = fb.BaseDamage;
                        config.Fireball.Radius = fb.Radius;
                        config.Fireball.Speed = fb.Speed;
                        config.Fireball.FireballCount = fb.FireballCount;
                    }
                    if (skill.Trigger is CooldownTrigger cdFb) config.Fireball.Cooldown = cdFb.Cooldown;
                    break;
                case SkillIds.FrostNova:
                    if (skill.Effect is FrostNovaEffect fn)
                    {
                        config.FrostNova.Damage = fn.BaseDamage;
                        config.FrostNova.Radius = fn.Radius;
                        config.FrostNova.ChillDuration = fn.ChillDuration;
                    }
                    if (skill.Trigger is CooldownTrigger cdFn) config.FrostNova.Cooldown = cdFn.Cooldown;
                    break;
                case SkillIds.Blizzard:
                    if (skill.Effect is BlizzardEffect bzPull)
                    {
                        config.Blizzard.Damage = bzPull.BaseDamage;
                        config.Blizzard.Radius = bzPull.Radius;
                        config.Blizzard.Duration = bzPull.Duration;
                        config.Blizzard.TickInterval = bzPull.TickInterval;
                        config.Blizzard.SlowFactor = bzPull.SlowFactor;
                        config.Blizzard.ChillDuration = bzPull.ChillDuration;
                        config.Blizzard.EnableVortex = bzPull.EnableVortex;
                    }
                    if (skill.Trigger is CooldownTrigger cdBzPull) config.Blizzard.Cooldown = cdBzPull.Cooldown;
                    break;
                case SkillIds.ChainLightning:
                    if (skill.Effect is ChainLightningEffect cl)
                    {
                        config.ChainLightning.Damage = cl.BaseDamage;
                        config.ChainLightning.ChainCount = cl.ChainCount;
                        config.ChainLightning.JumpRadius = cl.JumpRadius;
                    }
                    if (skill.Trigger is CooldownTrigger cdCl) config.ChainLightning.Cooldown = cdCl.Cooldown;
                    break;
                case SkillIds.Orbital:
                    if (skill.Effect is OrbitingBladesEffect orb)
                    {
                        config.Orbital.Damage = orb.BaseDamage;
                        config.Orbital.Radius = orb.OrbitRadius;
                        config.Orbital.RotationSpeed = orb.RotationSpeed;
                        config.Orbital.BladeCount = orb.BladeCount;
                    }
                    if (skill.Trigger is CooldownTrigger cdOrb) config.Orbital.Cooldown = cdOrb.Cooldown;
                    break;
                default:
                    SkillLiveEvolutionApplier.PullEvolvedStatsToConfig(skill, skillId, config);
                    break;
            }
        }

        /// <summary>
        /// Recalculates and dynamically hot-reloads all passive stat modifiers directly on PlayerEntity.Stats.
        /// </summary>
        public static void ApplyPassivesLive(PlayerEntity player, SkillConfigData config)
        {
            if (player == null || config == null || config.Passives == null) return;
            var cfg = config.Passives;

            // Base class stats baseline sourced from HeroClassCatalog SSOT
            var baseStats = HeroClassCatalog.Get(player.ClassType).BaseStats;
            float baseHp = baseStats.MaxHealth;
            float baseRegen = baseStats.HealthRegen;
            float baseSpeed = baseStats.MoveSpeed;
            float baseAtk = baseStats.AttackPowerMultiplier;
            float baseArmor = baseStats.Armor;
            float baseCritChance = baseStats.CritChance;
            float baseCritDmg = baseStats.CritDamageMultiplier;
            float baseCdr = baseStats.CooldownReduction;
            float baseArea = baseStats.AreaMultiplier;
            float baseProjSpeed = baseStats.ProjectileSpeedMultiplier;

            // Add tuned passive modifiers
            int fangLv = player.GetPassiveLevel(SkillIds.PassiveFang);
            int featherLv = player.GetPassiveLevel(SkillIds.PassiveFeather);
            int runeLv = player.GetPassiveLevel(SkillIds.PassiveRune);
            int armorLv = player.GetPassiveLevel(SkillIds.PassiveArmor);
            int ringLv = player.GetPassiveLevel(SkillIds.PassiveRing);
            int heartLv = player.GetPassiveLevel(SkillIds.PassiveHeart);
            int ignitionLv = player.GetPassiveLevel(SkillIds.PassiveIgnition);
            int overchargeLv = player.GetPassiveLevel(SkillIds.PassiveOvercharge);
            int critLv = player.GetPassiveLevel(SkillIds.PassiveCrit);

            float curHp = baseHp + (heartLv * cfg.HeartMaxHp);
            float curRegen = baseRegen + (heartLv * cfg.HeartHpRegen);
            float curSpeed = baseSpeed + (featherLv * cfg.FeatherMoveSpeed);
            float curAtk = baseAtk + (fangLv * (cfg.FangAttackPowerPercent / 100f)) + (ignitionLv * (cfg.IgnitionAttackPowerPercent / 100f));
            float curArmor = baseArmor + (armorLv * cfg.ArmorAmount);
            float curCritChance = baseCritChance + (critLv * (cfg.CritEyeChancePercent / 100f));
            float curCritDmg = baseCritDmg + (critLv * (cfg.CritEyeDamageMultiplierPercent / 100f));
            float curCdr = baseCdr + (runeLv * (cfg.RuneCooldownReductionPercent / 100f)) + (overchargeLv * (cfg.OverchargeCooldownReductionPercent / 100f));
            float curArea = baseArea + (runeLv * (cfg.RuneAreaMultiplierPercent / 100f));
            float curProjSpeed = baseProjSpeed + (featherLv * (cfg.FeatherProjSpeedPercent / 100f));
            float curPickup = baseStats.PickupRadius + (ringLv * cfg.RingPickupRadius);

            // Apply to PlayerEntity.Stats
            player.Stats = new CharacterStats(curHp, curRegen, curSpeed, curAtk, curArmor, curCritChance, curCritDmg, curCdr, curArea, curProjSpeed, player.Stats.ExtraProjectiles, curPickup);
        }
    }
}
