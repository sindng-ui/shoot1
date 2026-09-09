using System;
using UnityEngine;
using HappyShoot.Domain.Skills;

namespace HappyShoot.View.UI
{
    /// <summary>
    /// Configurator that builds real-time detailed UI and font scaling sliders
    /// for Title/Lobby, In-Game HUD, Level-Up 3-Cards, and individual fonts in Combat Sandbox.
    /// Strictly modular and under 500 lines.
    /// </summary>
    public static class SkillTuningUiScaleConfigurator
    {
        public static event Action OnUiScaleConfigChanged;

        public static void ConfigureRows(
            SkillConfigData config,
            Transform container,
            Action<GameObject> onRowCreated)
        {
            if (container == null || config == null) return;
            if (config.UiScale == null) config.UiScale = new UiScaleConfig();

            var uiCfg = config.UiScale;
            float yOffset = 0f;

            void AddRow(string title, float curVal, float min, float max, float step, Action<float> onChanged)
            {
                var row = SkillTuningSliderFactory.CreateSliderRow(container, title, curVal, min, max, step, onChanged, ref yOffset, isInt: false);
                onRowCreated?.Invoke(row);
            }

            void NotifyAndSave()
            {
                uiCfg.IsCustom = true;
                Config.SkillConfigRepository.Instance.Save(config);
                OnUiScaleConfigChanged?.Invoke();
                Domain.Settings.GameSettings.TriggerSettingsChanged();
            }

            // ── Section 1: 첫화면 (Title & Lobby UI) ──
            AddRow("🖥️ 첫화면 전체 크기 (Title Scale: 0.8x~1.6x)", uiCfg.TitleScale, 0.80f, 1.60f, 0.05f, v =>
            {
                uiCfg.TitleScale = v;
                NotifyAndSave();
            });

            AddRow("🔤 첫화면 폰트 크기 (Title Font Scale: 0.8x~1.6x)", uiCfg.TitleFontScale, 0.80f, 1.60f, 0.05f, v =>
            {
                uiCfg.TitleFontScale = v;
                NotifyAndSave();
            });

            // ── Section 2: 게임중 화면 (In-Game HUD) ──
            AddRow("🎮 HUD 전체 크기 (Master HUD Scale: 0.8x~2.0x)", uiCfg.HudMasterScale, 0.80f, 2.00f, 0.05f, v =>
            {
                uiCfg.HudMasterScale = v;
                NotifyAndSave();
            });

            AddRow("💰 재화 UI 크기 (Gold/Gem Scale: 0.8x~2.5x)", uiCfg.CurrencyScale, 0.80f, 2.50f, 0.05f, v =>
            {
                uiCfg.CurrencyScale = v;
                NotifyAndSave();
            });

            AddRow("💚 플레이어 머리 위 체력바 (HP Bar: 0.8x~2.5x)", uiCfg.PlayerHealthBarScale, 0.80f, 2.50f, 0.05f, v =>
            {
                uiCfg.PlayerHealthBarScale = v;
                NotifyAndSave();
            });

            AddRow("🧪 경험치 바 크기 (EXP Bar Scale: 0.8x~2.0x)", uiCfg.ExpBarScale, 0.80f, 2.00f, 0.05f, v =>
            {
                uiCfg.ExpBarScale = v;
                NotifyAndSave();
            });

            AddRow("🛡️ HUD 하단 체력바 크기 (HUD HP Scale: 0.8x~2.0x)", uiCfg.HudHpBarScale, 0.80f, 2.00f, 0.05f, v =>
            {
                uiCfg.HudHpBarScale = v;
                NotifyAndSave();
            });

            // ── Section 3: 3지선다 선택창 (Level-Up 3-Cards) ──
            AddRow("🎴 3지선다 카드 크기 (Card Scale: 0.8x~1.6x)", uiCfg.LevelUpCardScale, 0.80f, 1.60f, 0.05f, v =>
            {
                uiCfg.LevelUpCardScale = v;
                NotifyAndSave();
            });

            AddRow("👑 3지선다 상단 헤더 크기 (Header Scale: 0.8x~1.6x)", uiCfg.LevelUpHeaderScale, 0.80f, 1.60f, 0.05f, v =>
            {
                uiCfg.LevelUpHeaderScale = v;
                NotifyAndSave();
            });

            // ── Section 4: 각 폰트 등 (Individual Fonts) ──
            AddRow("🔡 HUD 텍스트/숫자 폰트 (HUD Font: 0.8x~2.0x)", uiCfg.HudFontScale, 0.80f, 2.00f, 0.05f, v =>
            {
                uiCfg.HudFontScale = v;
                NotifyAndSave();
            });

            AddRow("📖 3지선다 카드 폰트 (Card Font: 0.8x~2.0x)", uiCfg.LevelUpFontScale, 0.80f, 2.00f, 0.05f, v =>
            {
                uiCfg.LevelUpFontScale = v;
                NotifyAndSave();
            });

            AddRow("💥 대미지 텍스트 폰트 (Damage Font: 0.8x~2.5x)", uiCfg.DamageTextScale, 0.80f, 2.50f, 0.05f, v =>
            {
                uiCfg.DamageTextScale = v;
                NotifyAndSave();
            });

            // ── Section 5: 기본값 일괄 복원 ──
            AddRow("🔄 UI/폰트 기본값 복원 (1.0 = 표준)", 1.0f, 0.0f, 1.0f, 1.0f, v =>
            {
                if (v >= 0.5f)
                {
                    uiCfg.TitleScale = 1.0f;
                    uiCfg.TitleFontScale = 1.0f;
                    uiCfg.HudMasterScale = 1.0f;
                    uiCfg.CurrencyScale = 1.0f;
                    uiCfg.PlayerHealthBarScale = 1.0f;
                    uiCfg.ExpBarScale = 1.0f;
                    uiCfg.HudHpBarScale = 1.0f;
                    uiCfg.LevelUpCardScale = 1.0f;
                    uiCfg.LevelUpHeaderScale = 1.0f;
                    uiCfg.HudFontScale = 1.0f;
                    uiCfg.LevelUpFontScale = 1.0f;
                    uiCfg.DamageTextScale = 1.0f;
                    NotifyAndSave();
                }
            });
        }
    }
}
