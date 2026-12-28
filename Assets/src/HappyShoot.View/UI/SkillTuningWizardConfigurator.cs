using System;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.Skills;
using HappyShoot.Domain.Skills.Effects;
using HappyShoot.Domain.Skills.Triggers;

namespace HappyShoot.View.UI
{
    /// <summary>
    /// Configurator dedicated to Wizard magic skills (Fireball, Frost Nova, Blizzard, Chain Lightning).
    /// Modularized to keep SkillTuningRowConfigurator strictly under 500 lines.
    /// </summary>
    public static class SkillTuningWizardConfigurator
    {
        public static void ConfigureRows(
            string skillId,
            CompositeSkill skill,
            SkillConfigData config,
            SkillTuningMemoryCache.LevelMemory mem,
            CooldownTrigger cdTrigger,
            bool isInfiniteSpam,
            Action<string, float, float, float, float, Action<float>, bool> addRow,
            EventBus eventBus = null)
        {
            switch (skillId)
            {
                case SkillIds.Fireball:
                    if (skill.Effect is FireballEffect fb)
                    {
                        addRow("🔥 공격력 (Damage)", fb.BaseDamage, 10f, 300f, 5f, v => { fb.BaseDamage = v; mem.Damage = v; }, false);
                        addRow("📏 폭발 반경 (Radius)", fb.Radius, 1.0f, 6.0f, 0.2f, v => { fb.Radius = v; mem.Radius = v; }, false);
                        addRow("🚀 투사체 속도 (Speed)", fb.Speed, 5.0f, 30.0f, 1f, v => { fb.Speed = v; mem.Speed = v; }, false);
                        addRow("🔢 화염구 수 (Count)", fb.FireballCount, 1f, 5f, 1f, v => { fb.FireballCount = (int)v; mem.Count = (int)v; }, true);
                    }
                    if (cdTrigger != null) addRow("⏱️ 쿨다운 (Cooldown)", cdTrigger.Cooldown, 0.2f, 4.0f, 0.1f, v => { cdTrigger.Cooldown = isInfiniteSpam ? 0.06f : v; mem.Cooldown = v; }, false);
                    if (config?.Fireball != null)
                    {
                        addRow("📐 투사체 크기 (Scale %: 10~200%)", config.Fireball.ProjectileScale * 100f, 10f, 200f, 5f, v => config.Fireball.ProjectileScale = v / 100f, true);
                        SkillTuningMagicHitEffectConfigurator.ConfigureFireballHitRows(config, (t, c, min, max, s, cb, isInt) => addRow(t, c, min, max, s, cb, isInt));
                        addRow("📳 카메라 셰이크 (%: 0~100%)", config.Fireball.CameraShakeScale, 0f, 100f, 5f, v => config.Fireball.CameraShakeScale = v, true);
                    }
                    break;

                case SkillIds.FrostNova:
                    if (skill.Effect is FrostNovaEffect fn)
                    {
                        addRow("❄️ 공격력 (Damage)", fn.BaseDamage, 10f, 300f, 5f, v => { fn.BaseDamage = v; mem.Damage = v; }, false);
                        addRow("📏 냉기 반경 (Radius)", fn.Radius, 1.5f, 9.0f, 0.3f, v => { fn.Radius = v; mem.Radius = v; }, false);
                        addRow("⏳ 오한 시간 (ChillDuration)", fn.ChillDuration, 1.0f, 10.0f, 0.5f, v => { fn.ChillDuration = v; mem.Duration = v; }, false);
                    }
                    if (cdTrigger != null) addRow("⏱️ 쿨다운 (Cooldown)", cdTrigger.Cooldown, 0.2f, 4.0f, 0.1f, v => { cdTrigger.Cooldown = isInfiniteSpam ? 0.06f : v; mem.Cooldown = v; }, false);
                    if (config?.FrostNova != null)
                    {
                        SkillTuningMagicHitEffectConfigurator.ConfigureFrostNovaHitRows(config, (t, c, min, max, s, cb, isInt) => addRow(t, c, min, max, s, cb, isInt));
                        addRow("📳 카메라 셰이크 (%: 0~100%)", config.FrostNova.CameraShakeScale, 0f, 100f, 5f, v => config.FrostNova.CameraShakeScale = v, true);
                    }
                    break;

                case SkillIds.Blizzard:
                    if (skill.Effect is BlizzardEffect bz)
                    {
                        addRow("🌨️ 틱 공격력 (Damage/Tick)", bz.BaseDamage, 5f, 150f, 2f, v => { bz.BaseDamage = v; mem.Damage = v; }, false);
                        addRow("📏 눈보라 반경 (Radius)", bz.Radius, 1.5f, 8.0f, 0.2f, v => { bz.Radius = v; mem.Radius = v; }, false);
                        addRow("⏳ 지속 시간 (Duration: s)", bz.Duration, 1.0f, 10.0f, 0.5f, v => { bz.Duration = v; mem.Duration = v; }, false);
                        addRow("⏱️ 타격 주기 (TickInterval: s)", bz.TickInterval, 0.10f, 1.0f, 0.05f, v => { bz.TickInterval = v; mem.ExtraParam1 = v; }, false);
                        addRow("🧊 감속 강도 (SlowFactor: 0~0.8)", bz.SlowFactor, 0.10f, 0.80f, 0.05f, v => { bz.SlowFactor = v; mem.ExtraParam2 = v; }, false);
                        addRow("❄️ 오한 유지 (ChillDuration: s)", bz.ChillDuration, 1.0f, 8.0f, 0.5f, v => { bz.ChillDuration = v; }, false);
                    }
                    if (cdTrigger != null) addRow("⏱️ 쿨다운 (Cooldown)", cdTrigger.Cooldown, 0.5f, 6.0f, 0.2f, v => { cdTrigger.Cooldown = isInfiniteSpam ? 0.06f : v; mem.Cooldown = v; }, false);
                    if (config?.Blizzard != null)
                    {
                        addRow("🌪️ 볼텍스 효과 (Vortex: 0=Off, 1=On)", config.Blizzard.EnableVortex ? 1f : 0f, 0f, 1f, 1f, v =>
                        {
                            bool enabled = v >= 0.5f;
                            config.Blizzard.EnableVortex = enabled;
                            if (skill.Effect is BlizzardEffect bzEffect)
                            {
                                bzEffect.EnableVortex = enabled;
                            }
                            eventBus?.Publish(new SkillZoneLiveTuningEvent(
                                isCataclysm: false, hasVortex: true, enableVortex: enabled));
                        }, true);
                        addRow("🎨 장판 투명도 (Decal Opacity %: 10~100%)", config.Blizzard.DecalOpacity * 100f, 10f, 100f, 5f, v =>
                        {
                            config.Blizzard.DecalOpacity = v / 100f;
                            eventBus?.Publish(new SkillZoneLiveTuningEvent(
                                isCataclysm: false, hasDecalOpacity: true, decalOpacity: config.Blizzard.DecalOpacity));
                        }, true);
                        addRow("📳 카메라 셰이크 (%: 0~100%)", config.Blizzard.CameraShakeScale, 0f, 100f, 5f, v => config.Blizzard.CameraShakeScale = v, true);
                    }
                    break;

                case SkillIds.ChainLightning:
                    if (skill.Effect is ChainLightningEffect cl)
                    {
                        addRow("⚡ 공격력 (Damage)", cl.BaseDamage, 10f, 300f, 5f, v => { cl.BaseDamage = v; mem.Damage = v; }, false);
                        addRow("🔢 연쇄 횟수 (ChainCount)", cl.ChainCount, 1f, 16f, 1f, v => { cl.ChainCount = (int)v; mem.Count = (int)v; }, true);
                        addRow("📏 점프 거리 (JumpRadius)", cl.JumpRadius, 2.0f, 10.0f, 0.5f, v => { cl.JumpRadius = v; mem.Radius = v; }, false);
                    }
                    if (cdTrigger != null) addRow("⏱️ 쿨다운 (Cooldown)", cdTrigger.Cooldown, 0.2f, 4.0f, 0.1f, v => { cdTrigger.Cooldown = isInfiniteSpam ? 0.06f : v; mem.Cooldown = v; }, false);
                    if (config?.ChainLightning != null)
                    {
                        SkillTuningMagicHitEffectConfigurator.ConfigureChainLightningHitRows(config, (t, c, min, max, s, cb, isInt) => addRow(t, c, min, max, s, cb, isInt));
                        addRow("📳 카메라 셰이크 (%: 0~100%)", config.ChainLightning.CameraShakeScale, 0f, 100f, 5f, v => config.ChainLightning.CameraShakeScale = v, true);
                    }
                    break;
            }
        }
    }
}
