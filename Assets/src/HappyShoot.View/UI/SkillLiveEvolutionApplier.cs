using HappyShoot.Domain.Events;
using HappyShoot.Domain.Skills;
using HappyShoot.Domain.Skills.Effects;
using HappyShoot.Domain.Skills.Triggers;

namespace HappyShoot.View.UI
{
    /// <summary>
    /// Handles live config apply/pull for the 10 evolved ultimate skills on behalf of SkillLiveApplier.
    /// </summary>
    public static class SkillLiveEvolutionApplier
    {
        public static bool ApplyEvolvedLive(CompositeSkill skill, string skillId, SkillConfigData config, bool isInfiniteSpam, EventBus eventBus = null)
        {
            float Cooldown(float baseCd) => isInfiniteSpam ? 0.06f : baseCd;

            switch (skillId)
            {
                case SkillIds.BloodEater:
                    if (skill.Effect is BloodEaterEffect be)
                    {
                        be.BaseDamage = config.BloodEater.Damage;
                        be.Radius = config.BloodEater.Radius;
                        be.ArcAngleDegrees = config.BloodEater.ArcAngle;
                        be.HealAmount = config.BloodEater.HealAmount;
                    }
                    if (skill.Trigger is CooldownTrigger cdBe) cdBe.Cooldown = Cooldown(config.BloodEater.Cooldown);
                    return true;

                case SkillIds.StormBow:
                    if (skill.Effect is StormArrowEffect sb)
                    {
                        sb.ArrowDamage = config.StormBow.ArrowDamage;
                        sb.ExplosionDamage = config.StormBow.ExplosionDamage;
                        sb.ExplosionRadius = config.StormBow.ExplosionRadius;
                        sb.Speed = config.StormBow.Speed;
                        sb.BaseArrowCount = config.StormBow.ArrowCount;
                        sb.SpreadAngleDeg = config.StormBow.SpreadAngle;
                    }
                    if (skill.Trigger is CooldownTrigger cdSb) cdSb.Cooldown = Cooldown(config.StormBow.Cooldown);
                    return true;

                case SkillIds.MeteorStrike:
                    if (skill.Effect is MeteorStrikeEffect ms)
                    {
                        ms.BaseDamage = config.MeteorStrike.Damage;
                        ms.ExplosionRadius = config.MeteorStrike.Radius;
                        ms.FireballCount = config.MeteorStrike.FireballCount;
                        ms.PierceCount = config.MeteorStrike.PierceCount;
                        ms.Speed = config.MeteorStrike.Speed;
                    }
                    if (skill.Trigger is CooldownTrigger cdMs) cdMs.Cooldown = Cooldown(config.MeteorStrike.Cooldown);
                    return true;

                case SkillIds.TempestWhirlwind:
                    if (skill.Effect is TempestWhirlwindEffect tw)
                    {
                        tw.BaseDamage = config.TempestWhirlwind.Damage;
                        tw.Radius = config.TempestWhirlwind.Radius;
                        tw.SlashWaveCount = config.TempestWhirlwind.SlashWaveCount;
                    }
                    if (skill.Trigger is CooldownTrigger cdTw) cdTw.Cooldown = Cooldown(config.TempestWhirlwind.Cooldown);
                    return true;

                case SkillIds.Earthshaker:
                    if (skill.Effect is EarthshakerEffect es)
                    {
                        es.BaseDamage = config.Earthshaker.Damage;
                        es.Radius = config.Earthshaker.Radius;
                        es.FissureCount = config.Earthshaker.FissureCount;
                    }
                    if (skill.Trigger is CooldownTrigger cdEs) cdEs.Cooldown = Cooldown(config.Earthshaker.Cooldown);
                    return true;

                case SkillIds.PhantomGlaive:
                    if (skill.Effect is PhantomGlaiveEffect pg)
                    {
                        pg.BaseDamage = config.PhantomGlaive.Damage;
                        pg.MaxDistance = config.PhantomGlaive.Distance;
                        pg.Speed = config.PhantomGlaive.Speed;
                        pg.PhantomCount = config.PhantomGlaive.PhantomCount;
                        pg.BladeScale = config.PhantomGlaive.BladeScale;
                    }
                    if (skill.Trigger is CooldownTrigger cdPg) cdPg.Cooldown = Cooldown(config.PhantomGlaive.Cooldown);
                    return true;

                case SkillIds.StellarRain:
                    if (skill.Effect is StellarRainEffect sr)
                    {
                        sr.BaseDamage = config.StellarRain.Damage;
                        sr.Radius = config.StellarRain.Radius;
                        sr.Duration = config.StellarRain.Duration;
                        sr.ArrowCount = config.StellarRain.ArrowCount;
                    }
                    if (skill.Trigger is CooldownTrigger cdSr) cdSr.Cooldown = Cooldown(config.StellarRain.Cooldown);
                    return true;

                case SkillIds.GigastormLightning:
                    if (skill.Effect is GigastormLightningEffect gl)
                    {
                        gl.BaseDamage = config.GigastormLightning.Damage;
                        gl.ChainCount = config.GigastormLightning.ChainCount;
                        gl.ChainRange = config.GigastormLightning.JumpRadius;
                        gl.SparkRadius = config.GigastormLightning.SparkRadius;
                        gl.StreamCount = config.GigastormLightning.StreamCount;
                    }
                    if (skill.Trigger is CooldownTrigger cdGl) cdGl.Cooldown = Cooldown(config.GigastormLightning.Cooldown);
                    return true;

                case SkillIds.BlizzardNova:
                    if (skill.Effect is BlizzardNovaEffect bn)
                    {
                        bn.BaseDamage = config.BlizzardNova.Damage;
                        bn.Radius = config.BlizzardNova.Radius;
                        bn.ShardCount = config.BlizzardNova.ShardCount;
                    }
                    if (skill.Trigger is CooldownTrigger cdBn) cdBn.Cooldown = Cooldown(config.BlizzardNova.Cooldown);
                    return true;

                case SkillIds.GlacialCataclysm:
                    if (skill.Effect is GlacialCataclysmEffect gc)
                    {
                        gc.BaseDamage = config.GlacialCataclysm.Damage;
                        gc.Radius = config.GlacialCataclysm.Radius;
                        gc.Duration = config.GlacialCataclysm.Duration;
                        gc.TickInterval = config.GlacialCataclysm.TickInterval;
                        gc.SlowFactor = config.GlacialCataclysm.SlowFactor;
                        gc.ChillDuration = config.GlacialCataclysm.ChillDuration;
                        gc.PullForce = config.GlacialCataclysm.PullForce;
                        gc.GiantSpikeDamage = config.GlacialCataclysm.GiantSpikeDamage;
                        gc.GiantSpikeInterval = config.GlacialCataclysm.GiantSpikeInterval;
                        gc.ShatterDamage = config.GlacialCataclysm.ShatterDamage;
                        gc.EnableVortex = config.GlacialCataclysm.EnableVortex;
                        gc.EnableShatter = config.GlacialCataclysm.EnableShatter;
                    }
                    eventBus?.Publish(new SkillZoneLiveTuningEvent(
                        isCataclysm: true,
                        hasVortex: true, enableVortex: config.GlacialCataclysm.EnableVortex,
                        hasShatter: true, enableShatter: config.GlacialCataclysm.EnableShatter,
                        hasDecalOpacity: true, decalOpacity: config.GlacialCataclysm.DecalOpacity,
                        hasPullForce: true, pullForce: config.GlacialCataclysm.PullForce));
                    if (skill.Trigger is CooldownTrigger cdGc) cdGc.Cooldown = Cooldown(config.GlacialCataclysm.Cooldown);
                    return true;

                default:
                    return false;
            }
        }

        public static bool PullEvolvedStatsToConfig(CompositeSkill skill, string skillId, SkillConfigData config)
        {
            switch (skillId)
            {
                case SkillIds.BloodEater:
                    if (skill.Effect is BloodEaterEffect be)
                    {
                        config.BloodEater.Damage = be.BaseDamage;
                        config.BloodEater.Radius = be.Radius;
                        config.BloodEater.ArcAngle = be.ArcAngleDegrees;
                        config.BloodEater.HealAmount = be.HealAmount;
                    }
                    if (skill.Trigger is CooldownTrigger cdBePull) config.BloodEater.Cooldown = cdBePull.Cooldown;
                    return true;

                case SkillIds.StormBow:
                    if (skill.Effect is StormArrowEffect sb)
                    {
                        config.StormBow.ArrowDamage = sb.ArrowDamage;
                        config.StormBow.ExplosionDamage = sb.ExplosionDamage;
                        config.StormBow.ExplosionRadius = sb.ExplosionRadius;
                        config.StormBow.Speed = sb.Speed;
                        config.StormBow.ArrowCount = sb.BaseArrowCount;
                        config.StormBow.SpreadAngle = sb.SpreadAngleDeg;
                    }
                    if (skill.Trigger is CooldownTrigger cdSbPull) config.StormBow.Cooldown = cdSbPull.Cooldown;
                    return true;

                case SkillIds.MeteorStrike:
                    if (skill.Effect is MeteorStrikeEffect ms)
                    {
                        config.MeteorStrike.Damage = ms.BaseDamage;
                        config.MeteorStrike.Radius = ms.ExplosionRadius;
                        config.MeteorStrike.FireballCount = ms.FireballCount;
                        config.MeteorStrike.PierceCount = ms.PierceCount;
                        config.MeteorStrike.Speed = ms.Speed;
                    }
                    if (skill.Trigger is CooldownTrigger cdMsPull) config.MeteorStrike.Cooldown = cdMsPull.Cooldown;
                    return true;

                case SkillIds.TempestWhirlwind:
                    if (skill.Effect is TempestWhirlwindEffect tw)
                    {
                        config.TempestWhirlwind.Damage = tw.BaseDamage;
                        config.TempestWhirlwind.Radius = tw.Radius;
                        config.TempestWhirlwind.SlashWaveCount = tw.SlashWaveCount;
                    }
                    if (skill.Trigger is CooldownTrigger cdTwPull) config.TempestWhirlwind.Cooldown = cdTwPull.Cooldown;
                    return true;

                case SkillIds.Earthshaker:
                    if (skill.Effect is EarthshakerEffect es)
                    {
                        config.Earthshaker.Damage = es.BaseDamage;
                        config.Earthshaker.Radius = es.Radius;
                        config.Earthshaker.FissureCount = es.FissureCount;
                    }
                    if (skill.Trigger is CooldownTrigger cdEsPull) config.Earthshaker.Cooldown = cdEsPull.Cooldown;
                    return true;

                case SkillIds.PhantomGlaive:
                    if (skill.Effect is PhantomGlaiveEffect pg)
                    {
                        config.PhantomGlaive.Damage = pg.BaseDamage;
                        config.PhantomGlaive.Distance = pg.MaxDistance;
                        config.PhantomGlaive.Speed = pg.Speed;
                        config.PhantomGlaive.PhantomCount = pg.PhantomCount;
                        config.PhantomGlaive.BladeScale = pg.BladeScale;
                    }
                    if (skill.Trigger is CooldownTrigger cdPgPull) config.PhantomGlaive.Cooldown = cdPgPull.Cooldown;
                    return true;

                case SkillIds.StellarRain:
                    if (skill.Effect is StellarRainEffect sr)
                    {
                        config.StellarRain.Damage = sr.BaseDamage;
                        config.StellarRain.Radius = sr.Radius;
                        config.StellarRain.Duration = sr.Duration;
                        config.StellarRain.ArrowCount = sr.ArrowCount;
                    }
                    if (skill.Trigger is CooldownTrigger cdSrPull) config.StellarRain.Cooldown = cdSrPull.Cooldown;
                    return true;

                case SkillIds.GigastormLightning:
                    if (skill.Effect is GigastormLightningEffect gl)
                    {
                        config.GigastormLightning.Damage = gl.BaseDamage;
                        config.GigastormLightning.ChainCount = gl.ChainCount;
                        config.GigastormLightning.JumpRadius = gl.ChainRange;
                        config.GigastormLightning.SparkRadius = gl.SparkRadius;
                        config.GigastormLightning.StreamCount = gl.StreamCount;
                    }
                    if (skill.Trigger is CooldownTrigger cdGlPull) config.GigastormLightning.Cooldown = cdGlPull.Cooldown;
                    return true;

                case SkillIds.BlizzardNova:
                    if (skill.Effect is BlizzardNovaEffect bn)
                    {
                        config.BlizzardNova.Damage = bn.BaseDamage;
                        config.BlizzardNova.Radius = bn.Radius;
                        config.BlizzardNova.ShardCount = bn.ShardCount;
                    }
                    if (skill.Trigger is CooldownTrigger cdBnPull) config.BlizzardNova.Cooldown = cdBnPull.Cooldown;
                    return true;

                case SkillIds.GlacialCataclysm:
                    if (skill.Effect is GlacialCataclysmEffect gcPull)
                    {
                        config.GlacialCataclysm.Damage = gcPull.BaseDamage;
                        config.GlacialCataclysm.Radius = gcPull.Radius;
                        config.GlacialCataclysm.Duration = gcPull.Duration;
                        config.GlacialCataclysm.TickInterval = gcPull.TickInterval;
                        config.GlacialCataclysm.SlowFactor = gcPull.SlowFactor;
                        config.GlacialCataclysm.ChillDuration = gcPull.ChillDuration;
                        config.GlacialCataclysm.PullForce = gcPull.PullForce;
                        config.GlacialCataclysm.GiantSpikeDamage = gcPull.GiantSpikeDamage;
                        config.GlacialCataclysm.GiantSpikeInterval = gcPull.GiantSpikeInterval;
                        config.GlacialCataclysm.ShatterDamage = gcPull.ShatterDamage;
                        config.GlacialCataclysm.EnableVortex = gcPull.EnableVortex;
                        config.GlacialCataclysm.EnableShatter = gcPull.EnableShatter;
                    }
                    if (skill.Trigger is CooldownTrigger cdGcPull) config.GlacialCataclysm.Cooldown = cdGcPull.Cooldown;
                    return true;

                default:
                    return false;
            }
        }
    }
}
