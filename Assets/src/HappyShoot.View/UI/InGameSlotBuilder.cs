using TMPro;
using UnityEngine;
using UnityEngine.UI;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Skills;
using HappyShoot.View.UI.Core;
using HappyShoot.View.Utils;

namespace HappyShoot.View.UI
{
    /// <summary>
    /// Factory for creating Skill Slots, Dash Slots, and Passive Slots for InGame HUD
    /// using TextMeshProUGUI with 1-pass SDF outlines (zero UI.Outline vertex bloat).
    /// </summary>
    public static class InGameSlotBuilder
    {
        public static GameObject CreatePassiveSlotElement(
            Transform parent,
            string name,
            Vector2 pos,
            float size,
            out Image icon,
            out TMP_Text lvlTxt,
            out TMP_Text valTxt)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            var rt = root.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 0.5f);
            rt.anchorMax = new Vector2(0f, 0.5f);
            rt.pivot = new Vector2(0f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = new Vector2(size + 116f, size);

            // Frame Image (Left-aligned)
            var frameGo = new GameObject("Frame");
            frameGo.transform.SetParent(root.transform, false);
            var frameRt = frameGo.AddComponent<RectTransform>();
            frameRt.anchorMin = new Vector2(0f, 0.5f);
            frameRt.anchorMax = new Vector2(0f, 0.5f);
            frameRt.pivot = new Vector2(0f, 0.5f);
            frameRt.anchoredPosition = Vector2.zero;
            frameRt.sizeDelta = new Vector2(size, size);

            var frameImg = frameGo.AddComponent<Image>();
            frameImg.sprite = HudSpriteHelper.GetOrCreateSkillSlotFrameSprite();
            frameImg.type = Image.Type.Sliced;
            frameImg.raycastTarget = false;

            // Icon Image
            var iconGo = new GameObject("Icon");
            iconGo.transform.SetParent(frameGo.transform, false);
            var iconRt = iconGo.AddComponent<RectTransform>();
            iconRt.anchorMin = Vector2.zero;
            iconRt.anchorMax = Vector2.one;
            iconRt.offsetMin = new Vector2(3f, 3f);
            iconRt.offsetMax = new Vector2(-3f, -3f);

            icon = iconGo.AddComponent<Image>();
            icon.raycastTarget = false;

            // Level Badge (Inside Icon bottom-right)
            lvlTxt = UiTextFactory.Create(
                frameGo.transform, "LvBadge", "1", 15f, TextAlignmentOptions.BottomRight,
                Vector2.zero, Vector2.one, new Vector2(1f, 0f), new Vector2(-2f, 2f), Vector2.zero,
                new Color(1f, 0.90f, 0.30f, 1f), FontStyles.Bold, withOutline: true);

            // Value / Stat Label (Right of icon)
            valTxt = UiTextFactory.Create(
                root.transform, "ValueText", "+15% ATK", 15f, TextAlignmentOptions.MidlineLeft,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(size + 6f, 0f), new Vector2(116f, 24f),
                new Color(0.9f, 0.95f, 1f, 1f), FontStyles.Bold, withOutline: true);

            return root;
        }

        public static GameObject CreateSlotElement(
            Transform parent,
            string name,
            Vector2 pos,
            float size,
            bool isDash,
            out Image icon,
            out Image cooldownMask,
            out TMP_Text lvlTxt,
            out TMP_Text countTxt,
            out TMP_Text keyBadgeTxt)
        {
            keyBadgeTxt = null;
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            var rt = root.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = new Vector2(size, size);

            // Frame Image
            var frameImg = root.AddComponent<Image>();
            frameImg.sprite = HudSpriteHelper.GetOrCreateSkillSlotFrameSprite();
            frameImg.type = Image.Type.Sliced;
            frameImg.raycastTarget = false;

            // Icon Image
            var iconGo = new GameObject("Icon");
            iconGo.transform.SetParent(root.transform, false);
            var iconRt = iconGo.AddComponent<RectTransform>();
            iconRt.anchorMin = Vector2.zero;
            iconRt.anchorMax = Vector2.one;
            iconRt.offsetMin = new Vector2(4f, 4f);
            iconRt.offsetMax = new Vector2(-4f, -4f);

            icon = iconGo.AddComponent<Image>();
            icon.raycastTarget = false;

            // Radial 360 Cooldown Dark Mask
            var cdGo = new GameObject("CooldownMask");
            cdGo.transform.SetParent(root.transform, false);
            var cdRt = cdGo.AddComponent<RectTransform>();
            cdRt.anchorMin = Vector2.zero;
            cdRt.anchorMax = Vector2.one;
            cdRt.offsetMin = new Vector2(4f, 4f);
            cdRt.offsetMax = new Vector2(-4f, -4f);

            cooldownMask = cdGo.AddComponent<Image>();
            cooldownMask.sprite = SpriteHelper.GetOrCreateWhiteSprite();
            cooldownMask.color = new Color(0f, 0f, 0f, 0.68f);
            cooldownMask.type = Image.Type.Filled;
            cooldownMask.fillMethod = Image.FillMethod.Radial360;
            cooldownMask.fillOrigin = (int)Image.Origin360.Top;
            cooldownMask.fillClockwise = true;
            cooldownMask.fillAmount = 0f;
            cooldownMask.raycastTarget = false;

            if (isDash)
            {
                lvlTxt = UiTextFactory.CreateStretch(
                    root.transform, "DashCdText", "", 18f, new Color(1f, 1f, 0.6f, 1f),
                    TextAlignmentOptions.Center, FontStyles.Bold, withOutline: true);

                countTxt = null;
                keyBadgeTxt = UiTextFactory.Create(
                    root.transform, "KeyBadge", InputDevicePromptHelper.DashSlotShortLabel, 13f, TextAlignmentOptions.Bottom,
                    new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                    new Vector2(0f, -6f), new Vector2(54f, 18f),
                    new Color(0.4f, 0.9f, 1f, 1f), FontStyles.Bold, withOutline: true);
            }
            else
            {
                lvlTxt = UiTextFactory.Create(
                    root.transform, "LvBadge", "Lv.1", 15f, TextAlignmentOptions.Center,
                    new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                    new Vector2(0f, -6f), new Vector2(46f, 18f),
                    new Color(1f, 0.90f, 0.30f, 1f), FontStyles.Bold, withOutline: true);

                countTxt = UiTextFactory.Create(
                    root.transform, "CountBadge", "", 16f, TextAlignmentOptions.TopRight,
                    new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
                    new Vector2(-4f, -3f), new Vector2(30f, 18f),
                    new Color(0.35f, 0.95f, 1f, 1f), FontStyles.Bold, withOutline: true);
            }

            return root;
        }

        public static string GetPassiveValueText(string passiveId, int level)
        {
            var cfg = Config.SkillConfigRepository.Instance?.GetConfig()?.Passives;
            switch (passiveId)
            {
                case "passive_fang": return $"+{level * (cfg != null ? cfg.FangAttackPowerPercent : 15f):0}% ATK";
                case "passive_feather": return $"+{level * (cfg != null ? cfg.FeatherProjSpeedPercent : 12f):0}% SPD";
                case "passive_rune": return $"+{level * (cfg != null ? cfg.RuneAreaMultiplierPercent : 15f):0}% RNG";
                case "passive_armor": return $"+{level * (cfg != null ? cfg.ArmorAmount : 5f):0} ARM";
                case "passive_ring": return $"+{level * (cfg != null ? cfg.RingPickupRadius : 0.5f):0.0}m 자석";
                case "passive_heart": return $"+{level * (cfg != null ? cfg.HeartMaxHp : 20f):0} HP";
                case "passive_crit": return $"+{level * (cfg != null ? cfg.CritEyeChancePercent : 8f):0}% CRT";
                case "passive_ignition": return $"+{level * 15}% {UiIconRichText.Tag(UiIconRichText.Fire)}";
                case "passive_overcharge": return $"+{level * 15}% {UiIconRichText.Tag(UiIconRichText.Lightning)}";
                default: return UiZeroGcFormatHelper.GetLevelLabel(level);
            }
        }

        public static int GetSkillProjectileCount(ISkill skill, PlayerEntity player)
        {
            if (skill == null) return 0;
            int extraProj = player != null ? player.Stats.ExtraProjectiles : 0;

            if (skill is CompositeSkill comp)
            {
                if (comp.Effect is Domain.Skills.Effects.FireballEffect fb) return fb.FireballCount + extraProj;
                if (comp.Effect is Domain.Skills.Effects.MeteorStrikeEffect ms) return ms.FireballCount + extraProj;
                if (comp.Effect is Domain.Skills.Effects.PiercingArrowEffect pa) return pa.ArrowCount + extraProj;
                if (comp.Effect is Domain.Skills.Effects.StormArrowEffect sb) return sb.BaseArrowCount + extraProj;
                if (comp.Effect is Domain.Skills.Effects.WindGlaiveEffect wg) return wg.GlaiveCount + extraProj;
                if (comp.Effect is Domain.Skills.Effects.PhantomGlaiveEffect pg) return pg.PhantomCount + extraProj;
                if (comp.Effect is Domain.Skills.Effects.ChainLightningEffect cl) return cl.ChainCount;
                if (comp.Effect is Domain.Skills.Effects.GigastormLightningEffect gsl) return gsl.ChainCount;
                if (comp.Effect is Domain.Skills.Effects.BlizzardNovaEffect bn) return bn.ShardCount;
                if (comp.Effect is Domain.Skills.Effects.GlacialCataclysmEffect gc) return 8;
                if (comp.Effect is Domain.Skills.Effects.TempestWhirlwindEffect tw) return tw.SlashWaveCount;
            }
            return 0;
        }
    }
}
