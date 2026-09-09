using System;
using HappyShoot.Domain.Skills;
using HappyShoot.View.Config;

namespace HappyShoot.View.UI
{
    /// <summary>
    /// Configurator that builds real-time hit effect tuning sliders (Opacity & Animation Duration)
    /// for Fireball explosion, Frost Nova ice ring, and Chain Lightning impact spark.
    /// Strictly modular and under 500 lines.
    /// </summary>
    public static class SkillTuningMagicHitEffectConfigurator
    {
        public static void ConfigureFireballHitRows(
            SkillConfigData config,
            Action<string, float, float, float, float, Action<float>, bool> addRow)
        {
            if (config?.Fireball == null || addRow == null) return;
            var fb = config.Fireball;

            // 1. Fireball Explosion Opacity (10% ~ 100%)
            addRow("💥 폭발 투명도 (Explosion Opacity %: 10~100%)", fb.HitEffectOpacity * 100f, 10f, 100f, 5f, v =>
            {
                fb.HitEffectOpacity = v / 100f;
                SkillConfigRepository.Instance.Save(config);
            }, true);

            // 2. Fireball Explosion Duration (0.10s ~ 1.00s)
            addRow("⏳ 폭발 애니 시간 (Duration: 0.10s~1.00s)", fb.HitEffectDuration, 0.10f, 1.00f, 0.02f, v =>
            {
                fb.HitEffectDuration = v;
                SkillConfigRepository.Instance.Save(config);
            }, false);
        }

        public static void ConfigureFrostNovaHitRows(
            SkillConfigData config,
            Action<string, float, float, float, float, Action<float>, bool> addRow)
        {
            if (config?.FrostNova == null || addRow == null) return;
            var fn = config.FrostNova;

            // 1. Frost Nova Ring Opacity (10% ~ 100%)
            addRow("❄️ 서리링 투명도 (Ring Opacity %: 10~100%)", fn.HitEffectOpacity * 100f, 10f, 100f, 5f, v =>
            {
                fn.HitEffectOpacity = v / 100f;
                SkillConfigRepository.Instance.Save(config);
            }, true);

            // 2. Frost Nova Ring Duration (0.10s ~ 1.00s)
            addRow("⏳ 서리링 애니 시간 (Duration: 0.10s~1.00s)", fn.HitEffectDuration, 0.10f, 1.00f, 0.05f, v =>
            {
                fn.HitEffectDuration = v;
                SkillConfigRepository.Instance.Save(config);
            }, false);
        }

        public static void ConfigureChainLightningHitRows(
            SkillConfigData config,
            Action<string, float, float, float, float, Action<float>, bool> addRow)
        {
            if (config?.ChainLightning == null || addRow == null) return;
            var cl = config.ChainLightning;

            // 1. Chain Lightning Impact Spark Opacity (10% ~ 100%)
            addRow("⚡ 피격 스파크 투명도 (Spark Opacity %: 10~100%)", cl.HitEffectOpacity * 100f, 10f, 100f, 5f, v =>
            {
                cl.HitEffectOpacity = v / 100f;
                SkillConfigRepository.Instance.Save(config);
            }, true);

            // 2. Chain Lightning Impact Spark Duration (0.05s ~ 0.80s)
            addRow("⏳ 피격 스파크 시간 (Duration: 0.05s~0.80s)", cl.HitEffectDuration, 0.05f, 0.80f, 0.02f, v =>
            {
                cl.HitEffectDuration = v;
                SkillConfigRepository.Instance.Save(config);
            }, false);
        }
    }
}
