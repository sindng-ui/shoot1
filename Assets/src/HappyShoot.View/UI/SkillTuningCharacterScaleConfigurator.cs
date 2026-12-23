using System;
using UnityEngine;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Skills;
using HappyShoot.View.Companion;
using HappyShoot.View.Player;

namespace HappyShoot.View.UI
{
    /// <summary>
    /// Configurator that builds real-time character body & weapon scale tuning sliders
    /// for Warrior, Ranger, and Wizard in Combat Sandbox.
    /// Strictly modular and under 500 lines.
    /// </summary>
    public static class SkillTuningCharacterScaleConfigurator
    {
        public static void ConfigureRows(
            SkillConfigData config,
            Transform container,
            PlayerView playerView,
            Action<GameObject> onRowCreated)
        {
            if (container == null) return;
            if (config == null) return;
            if (config.CharacterScale == null) config.CharacterScale = new CharacterScaleConfig();

            var scaleCfg = config.CharacterScale;
            float yOffset = 0f;

            void AddRow(string title, float curVal, float min, float max, float step, Action<float> onChanged)
            {
                var row = SkillTuningSliderFactory.CreateSliderRow(container, title, curVal, min, max, step, onChanged, ref yOffset, isInt: false);
                onRowCreated?.Invoke(row);
            }

            void UpdateAllEntities(CharacterClassType charClass, float newScale)
            {
                // 1. Update Player if matching class
                var p = (playerView != null) ? playerView : UnityEngine.Object.FindFirstObjectByType<PlayerView>();
                if (p != null && p.ClassType == charClass)
                {
                    p.ApplyCharacterScale(newScale);
                }

                // 2. Update Active Companions if matching type
                var companions = UnityEngine.Object.FindObjectsByType<CompanionView>(FindObjectsSortMode.None);
                if (companions != null)
                {
                    for (int i = 0; i < companions.Length; i++)
                    {
                        var comp = companions[i];
                        if (comp == null || comp.Entity == null) continue;
                        if ((charClass == CharacterClassType.Warrior && comp.Entity.Type == CompanionType.Warrior) ||
                            (charClass == CharacterClassType.Ranger && comp.Entity.Type == CompanionType.Ranger) ||
                            (charClass == CharacterClassType.Wizard && comp.Entity.Type == CompanionType.Wizard))
                        {
                            comp.ApplyCharacterScale(newScale);
                        }
                    }
                }
                Config.SkillConfigRepository.Instance.Save(config);
            }

            // 1. Warrior Scale (0.80x ~ 2.20x)
            AddRow("⚔️ 전사 외형 크기 (Warrior Scale: 0.8x~2.2x)", scaleCfg.WarriorScale, 0.80f, 2.20f, 0.05f, v =>
            {
                scaleCfg.WarriorScale = v;
                scaleCfg.IsCustom = true;
                UpdateAllEntities(CharacterClassType.Warrior, v);
            });

            // 2. Ranger Scale (0.80x ~ 2.20x)
            AddRow("🏹 궁수 외형 크기 (Ranger Scale: 0.8x~2.2x)", scaleCfg.RangerScale, 0.80f, 2.20f, 0.05f, v =>
            {
                scaleCfg.RangerScale = v;
                scaleCfg.IsCustom = true;
                UpdateAllEntities(CharacterClassType.Ranger, v);
            });

            // 3. Wizard Scale (0.80x ~ 2.20x)
            AddRow("🧙 마법사 외형 크기 (Wizard Scale: 0.8x~2.2x)", scaleCfg.WizardScale, 0.80f, 2.20f, 0.05f, v =>
            {
                scaleCfg.WizardScale = v;
                scaleCfg.IsCustom = true;
                UpdateAllEntities(CharacterClassType.Wizard, v);
            });

            // 4. Default Reset Row
            AddRow("🔄 크기 기본값 복원 (1.0 = 표준 1.5m)", 1.0f, 0.0f, 1.0f, 1.0f, v =>
            {
                if (v >= 0.5f)
                {
                    scaleCfg.WarriorScale = 1.0f;
                    scaleCfg.RangerScale = 1.0f;
                    scaleCfg.WizardScale = 1.0f;
                    scaleCfg.IsCustom = true;
                    UpdateAllEntities(CharacterClassType.Warrior, 1.0f);
                    UpdateAllEntities(CharacterClassType.Ranger, 1.0f);
                    UpdateAllEntities(CharacterClassType.Wizard, 1.0f);
                }
            });
        }
    }
}
