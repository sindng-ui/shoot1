using System;
using UnityEngine;
using UnityEngine.UI;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Gems;
using HappyShoot.Domain.Skills;
using HappyShoot.View.Gems;
using HappyShoot.View.Utils;

namespace HappyShoot.View.UI
{
    /// <summary>
    /// Sandbox UI configurator for Vacuum Magnet Orb drop rate tuning and live test spawning.
    /// Strictly modular and under 500 lines.
    /// </summary>
    public static class SkillTuningMagnetConfigurator
    {
        public static void ConfigureRows(
            GemManager gemManager,
            ExpConfig expConfig,
            PlayerEntity player,
            Transform container,
            Action<string, float, float, float, float, Action<float>, bool> addRow,
            Action<GameObject> onRowCreated,
            ref float yOffset)
        {
            if (gemManager == null || container == null) return;

            int currentVal = expConfig != null && expConfig.VacuumDropChanceDenominator > 0
                ? expConfig.VacuumDropChanceDenominator
                : gemManager.VacuumDropChanceDenominator;

            // 1. Drop Rate Denominator Slider (1/N chance, default: 200)
            addRow(
                $"🧲 자석 오브 드롭 확률 (1/{currentVal} 몹)",
                currentVal,
                1f,
                500f,
                5f,
                v =>
                {
                    int intVal = (int)v;
                    gemManager.VacuumDropChanceDenominator = intVal;
                    if (expConfig != null)
                    {
                        expConfig.VacuumDropChanceDenominator = intVal;
                    }
                },
                true
            );

            // 2. Freeze Duration Slider (0.00s ~ 0.50s, default: 0.10s)
            float currentFreeze = expConfig != null
                ? expConfig.VacuumFreezeDuration
                : gemManager.VacuumFreezeDuration;

            addRow(
                "⏱️ 자석 오브 순간 정지 시간 (Freeze Duration: s)",
                currentFreeze,
                0.00f,
                0.50f,
                0.01f,
                v =>
                {
                    gemManager.VacuumFreezeDuration = v;
                    if (expConfig != null)
                    {
                        expConfig.VacuumFreezeDuration = v;
                    }
                },
                false
            );

            // 3. Banner Text Preset Row
            string currentText = expConfig != null && !string.IsNullOrEmpty(expConfig.VacuumBannerText)
                ? expConfig.VacuumBannerText
                : (gemManager.VacuumBannerText ?? "VACUUM!");

            CreateTextPresetRow(container, currentText, ref yOffset, chosenText =>
            {
                gemManager.VacuumBannerText = chosenText;
                if (expConfig != null) expConfig.VacuumBannerText = chosenText;
            }, onRowCreated);

            // 4. Instant Test Spawn Button: Spawns Vacuum Orb 1.5m in front of player
            CreateActionButton(container, "✨ [자석 오브 즉시 스폰 (테스트)]", new Color(0.2f, 0.75f, 0.95f, 1f), ref yOffset, () =>
            {
                if (player != null)
                {
                    var spawnPos = player.Position + new Domain.Spatial.Vector2D(1.5f, 0.2f);
                    gemManager.SpawnVacuumOrb(spawnPos);
                }
            }, onRowCreated);

            // 3. Instant Vacuum Trigger Button: Triggers screen vacuum suction immediately with dramatic pause & shake
            CreateActionButton(container, "🌀 [화면 내 보석/구슬 진공 흡수 즉시 발동]", new Color(0.85f, 0.35f, 0.95f, 1f), ref yOffset, () =>
            {
                var gemView = UnityEngine.Object.FindFirstObjectByType<GemManagerView>();
                if (gemView != null)
                {
                    gemView.TriggerVacuumWithDramaticPause();
                }
                else
                {
                    bool IsPositionOnScreen(Domain.Spatial.Vector2D pos)
                    {
                        if (Camera.main == null) return true;
                        Vector3 vp = Camera.main.WorldToViewportPoint(new Vector3(pos.X, pos.Y, 0f));
                        return vp.x >= -0.05f && vp.x <= 1.05f && vp.y >= -0.05f && vp.y <= 1.05f && vp.z > 0;
                    }

                    gemManager.TriggerScreenVacuum(IsPositionOnScreen);
                    Cameras.CameraFollowView.Instance?.TriggerShake("meteor_strike", 0.28f, 0.24f);
                }
            }, onRowCreated);
        }

        private static void CreateActionButton(
            Transform parent,
            string label,
            Color col,
            ref float yOffset,
            Action onClick,
            Action<GameObject> onRowCreated)
        {
            yOffset -= 38f;
            var go = new GameObject("Btn_" + label, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);

            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(0f, yOffset);
            rt.sizeDelta = new Vector2(-20f, 32f);

            var img = go.GetComponent<Image>();
            img.sprite = SpriteHelper.GetOrCreateWhiteSprite();
            img.color = col;

            var btn = go.GetComponent<Button>();
            btn.targetGraphic = img;
            btn.onClick.AddListener(() => onClick?.Invoke());

            SkillTuningSliderFactory.CreateText(
                go.transform,
                "Txt",
                label,
                13,
                TextAnchor.MiddleCenter,
                Vector2.zero,
                Vector2.one,
                new Vector2(0.5f, 0.5f),
                Vector2.zero,
                Vector2.zero,
                Color.white
            );

            onRowCreated?.Invoke(go);
        }

        private static void CreateTextPresetRow(
            Transform parent,
            string currentText,
            ref float yOffset,
            Action<string> onTextChanged,
            Action<GameObject> onRowCreated)
        {
            yOffset -= 38f;
            var rowGo = new GameObject("Row_VacuumBannerText", typeof(RectTransform));
            rowGo.transform.SetParent(parent, false);

            var rt = rowGo.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(0f, yOffset);
            rt.sizeDelta = new Vector2(-20f, 32f);

            var titleText = SkillTuningSliderFactory.CreateText(
                rowGo.transform,
                "Title",
                $"💬 텍스트: [{currentText}]",
                12,
                TextAnchor.MiddleLeft,
                new Vector2(0f, 0f),
                new Vector2(0.38f, 1f),
                new Vector2(0f, 0.5f),
                new Vector2(5f, 0f),
                Vector2.zero,
                new Color(1f, 0.95f, 0.3f, 1f)
            );

            string[] presets = { "VACUUM!", "MAGNET STORM!", "ALL IN ONE!", "GRAVITY SURGE!" };
            float btnW = 0.60f / presets.Length;

            for (int i = 0; i < presets.Length; i++)
            {
                string preset = presets[i];
                float xMin = 0.39f + (i * btnW);
                float xMax = xMin + btnW - 0.01f;

                var btnGo = new GameObject("Preset_" + preset, typeof(RectTransform), typeof(Image), typeof(Button));
                btnGo.transform.SetParent(rowGo.transform, false);

                var bRt = btnGo.GetComponent<RectTransform>();
                bRt.anchorMin = new Vector2(xMin, 0.05f);
                bRt.anchorMax = new Vector2(xMax, 0.95f);
                bRt.offsetMin = Vector2.zero;
                bRt.offsetMax = Vector2.zero;

                var img = btnGo.GetComponent<Image>();
                img.sprite = SpriteHelper.GetOrCreateWhiteSprite();
                bool isSelected = string.Equals(currentText, preset, StringComparison.OrdinalIgnoreCase);
                img.color = isSelected ? new Color(0.95f, 0.75f, 0.15f, 1f) : new Color(0.2f, 0.25f, 0.35f, 0.9f);

                var btn = btnGo.GetComponent<Button>();
                btn.targetGraphic = img;

                string shortLabel = (preset == "VACUUM!") ? "VACUUM!"
                    : (preset == "MAGNET STORM!") ? "STORM!"
                    : (preset == "ALL IN ONE!") ? "ALL!"
                    : "SURGE!";

                SkillTuningSliderFactory.CreateText(
                    btnGo.transform,
                    "Txt",
                    shortLabel,
                    11,
                    TextAnchor.MiddleCenter,
                    Vector2.zero,
                    Vector2.one,
                    new Vector2(0.5f, 0.5f),
                    Vector2.zero,
                    Vector2.zero,
                    isSelected ? Color.black : Color.white
                );

                btn.onClick.AddListener(() =>
                {
                    titleText.text = $"💬 텍스트: [{preset}]";
                    onTextChanged?.Invoke(preset);
                });
            }

            onRowCreated?.Invoke(rowGo);
        }
    }
}
