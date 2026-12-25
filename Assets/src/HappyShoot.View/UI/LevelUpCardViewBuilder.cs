using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using HappyShoot.Domain.Leveling;
using HappyShoot.View.UI.Core;
using HappyShoot.View.Utils;

namespace HappyShoot.View.UI
{
    /// <summary>
    /// Builds individual Level-Up reward card UI objects and resolves category colors, icons, and badges.
    /// </summary>
    public static class LevelUpCardViewBuilder
    {
        public static GameObject CreateCardObject(Transform parent, SkillRewardOption option, int index, Action<int> onSelect)
        {
            var cardGo = new GameObject($"Card_{index}_{option.Id}");
            cardGo.transform.SetParent(parent, false);

            var rt = cardGo.AddComponent<RectTransform>();
            rt.sizeDelta = new Vector2(340f, 500f);

            var le = cardGo.AddComponent<LayoutElement>();
            le.preferredWidth = 340f;
            le.preferredHeight = 500f;
            le.minWidth = 340f;
            le.minHeight = 500f;

            bool isOrnate = option.Rarity >= RewardRarity.Legendary
                || option.Category == RewardCategory.EvolveSkill
                || option.Category == RewardCategory.Relic;
            var img = cardGo.AddComponent<Image>();
            FantasyUiSkinHelper.ApplySlicedFrame(
                img,
                isOrnate ? FantasyUiSkinHelper.PanelOrnateGold : FantasyUiSkinHelper.RarityCardFrame,
                GetCardColor(option.Category));

            var btn = cardGo.AddComponent<Button>();
            btn.targetGraphic = img;
            var colors = btn.colors;
            colors.highlightedColor = new Color(1.18f, 1.18f, 1.18f, 1f);
            colors.pressedColor = new Color(0.72f, 0.72f, 0.72f, 1f);
            btn.colors = colors;
            btn.onClick.AddListener(() => onSelect?.Invoke(index));

            var outline = cardGo.AddComponent<Outline>();
            outline.effectColor = GetRarityBorderColor(option.Rarity, option.Category);
            outline.effectDistance = option.Rarity >= RewardRarity.Epic ? new Vector2(4f, -4f) : new Vector2(3f, -3f);

            var uiCfg = Config.SkillConfigRepository.Instance.GetConfig()?.UiScale;
            float fontMul = (uiCfg != null && uiCfg.LevelUpFontScale > 0.01f) ? uiCfg.LevelUpFontScale : 1.0f;

            // 1. Top Category & Rarity Badge
            UiTextFactory.Create(
                cardGo.transform, "BadgeText", GetCategoryBadgeText(option), 18f, TextAlignmentOptions.Center,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -14f), new Vector2(-18f, 30f),
                GetRarityBorderColor(option.Rarity, option.Category), FontStyles.Bold, withOutline: false);

            // 2. 96x96 Icon Frame & Image
            var iconBgGo = new GameObject("IconFrame");
            iconBgGo.transform.SetParent(cardGo.transform, false);
            var iconBgRt = iconBgGo.AddComponent<RectTransform>();
            iconBgRt.anchorMin = new Vector2(0.5f, 1f);
            iconBgRt.anchorMax = new Vector2(0.5f, 1f);
            iconBgRt.pivot = new Vector2(0.5f, 1f);
            iconBgRt.anchoredPosition = new Vector2(0f, -52f);
            iconBgRt.sizeDelta = new Vector2(96f, 96f);
            var iconBgImg = iconBgGo.AddComponent<Image>();
            FantasyUiSkinHelper.ApplySlicedFrame(iconBgImg, FantasyUiSkinHelper.PanelSlate, new Color(0.10f, 0.13f, 0.20f, 0.96f));
            var iconOutline = iconBgGo.AddComponent<Outline>();
            iconOutline.effectColor = GetCategoryBorderColor(option.Category) * 0.8f;
            iconOutline.effectDistance = new Vector2(2f, -2f);

            var iconImgGo = new GameObject("IconImage");
            iconImgGo.transform.SetParent(iconBgGo.transform, false);
            var iconImgRt = iconImgGo.AddComponent<RectTransform>();
            iconImgRt.anchorMin = Vector2.zero;
            iconImgRt.anchorMax = Vector2.one;
            iconImgRt.sizeDelta = new Vector2(-8f, -8f);
            var iconImg = iconImgGo.AddComponent<Image>();
            iconImg.sprite = RewardIconHelper.GetOrCreateRewardIcon(option.Id, size: 80);
            iconImg.preserveAspect = true;
            iconImg.raycastTarget = false;

            // 3. Title Text
            string categoryIcon = GetCategoryInlineIcon(option.Category);
            UiTextFactory.Create(
                cardGo.transform, "TitleText", $"{categoryIcon} {option.Title}", 25f * fontMul, TextAlignmentOptions.Center,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -162f), new Vector2(-24f, 44f),
                Color.white, FontStyles.Bold, withOutline: true);

            // 4. Description Text
            UiTextFactory.Create(
                cardGo.transform, "DescText", option.Description, 19f * fontMul, TextAlignmentOptions.Center,
                new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, -24f), new Vector2(-28f, -274f),
                new Color(0.92f, 0.95f, 1.0f, 1f), FontStyles.Normal, withOutline: false);

            // 5. Select Button Footer
            var selectBtnBg = new GameObject("SelectBtnBg");
            selectBtnBg.transform.SetParent(cardGo.transform, false);
            var sBgRt = selectBtnBg.AddComponent<RectTransform>();
            sBgRt.anchorMin = new Vector2(0f, 0f);
            sBgRt.anchorMax = new Vector2(1f, 0f);
            sBgRt.pivot = new Vector2(0.5f, 0f);
            sBgRt.anchoredPosition = new Vector2(0f, 20f);
            sBgRt.sizeDelta = new Vector2(-40f, 54f);
            var sBgImg = selectBtnBg.AddComponent<Image>();
            FantasyUiSkinHelper.ApplySlicedFrame(sBgImg, FantasyUiSkinHelper.ButtonBevel, new Color(0.18f, 0.22f, 0.30f, 0.96f));
            sBgImg.raycastTarget = false;
            var btnOutline = selectBtnBg.AddComponent<Outline>();
            btnOutline.effectColor = new Color(1f, 0.85f, 0.2f, 0.8f);
            btnOutline.effectDistance = new Vector2(1.5f, -1.5f);

            string selectLabel = InputDevicePromptHelper.IsTouchMode ? "터치하여 선택" : $"[ {index + 1} ]  선 택";
            UiTextFactory.CreateStretch(selectBtnBg.transform, "Label", selectLabel, 21f, Color.yellow);

            if (option.Rarity >= RewardRarity.Epic || option.Category == RewardCategory.EvolveSkill || option.Category == RewardCategory.Relic)
            {
                UiMotionHelper.AttachShimmer(cardGo.transform, GetRarityBorderColor(option.Rarity, option.Category), index * 0.45f);
            }
            UiMotionHelper.TriggerSpringPopIn(rt, delay: index * 0.055f, duration: 0.20f);

            cardGo.SetActive(true);
            return cardGo;
        }

        public static string GetCategoryInlineIcon(RewardCategory category)
        {
            switch (category)
            {
                case RewardCategory.EvolveSkill: return UiIconRichText.Tag(UiIconRichText.Star);
                case RewardCategory.Relic: return UiIconRichText.Tag(UiIconRichText.Star);
                case RewardCategory.NewActiveSkill:
                case RewardCategory.UpgradeActiveSkill: return UiIconRichText.Tag(UiIconRichText.Sword);
                case RewardCategory.NewPassive:
                case RewardCategory.UpgradePassive: return UiIconRichText.Tag(UiIconRichText.Shield);
                case RewardCategory.ConsumableBonus: return UiIconRichText.Tag(UiIconRichText.Chest);
                default: return UiIconRichText.Tag(UiIconRichText.Star);
            }
        }

        public static Color GetCardColor(RewardCategory category)
        {
            switch (category)
            {
                case RewardCategory.EvolveSkill: return new Color(0.28f, 0.12f, 0.35f, 0.96f);
                case RewardCategory.Relic: return new Color(0.32f, 0.22f, 0.08f, 0.96f);
                case RewardCategory.NewActiveSkill: return new Color(0.12f, 0.22f, 0.35f, 0.96f);
                case RewardCategory.UpgradeActiveSkill: return new Color(0.14f, 0.26f, 0.24f, 0.96f);
                case RewardCategory.NewPassive:
                case RewardCategory.UpgradePassive: return new Color(0.25f, 0.22f, 0.12f, 0.96f);
                case RewardCategory.ConsumableBonus: return new Color(0.18f, 0.28f, 0.16f, 0.96f);
                default: return new Color(0.18f, 0.18f, 0.22f, 0.96f);
            }
        }

        public static Color GetCategoryBorderColor(RewardCategory category)
        {
            switch (category)
            {
                case RewardCategory.EvolveSkill: return new Color(1f, 0.4f, 0.9f, 1f);
                case RewardCategory.NewActiveSkill: return new Color(0.4f, 0.8f, 1f, 1f);
                case RewardCategory.UpgradeActiveSkill: return new Color(0.4f, 1f, 0.6f, 1f);
                case RewardCategory.NewPassive:
                case RewardCategory.UpgradePassive: return new Color(1f, 0.85f, 0.3f, 1f);
                case RewardCategory.ConsumableBonus: return new Color(0.55f, 1f, 0.55f, 1f);
                default: return Color.white;
            }
        }

        public static Color GetRarityBorderColor(RewardRarity rarity, RewardCategory category)
        {
            switch (rarity)
            {
                case RewardRarity.Legendary: return new Color(1.0f, 0.84f, 0.18f, 1f);
                case RewardRarity.Epic: return new Color(0.84f, 0.42f, 1.0f, 1f);
                case RewardRarity.Rare: return new Color(0.32f, 0.78f, 1.0f, 1f);
                default: return GetCategoryBorderColor(category);
            }
        }

        public static string GetCategoryBadgeText(SkillRewardOption opt)
        {
            string star = UiIconRichText.Tag(UiIconRichText.Star);
            if (opt.Category == RewardCategory.Relic) return $"{star} 전설 고대 성물 {star}";
            if (opt.Category == RewardCategory.EvolveSkill) return $"{star} 궁극 무기 진화 {star}";

            string rarityPrefix = opt.Rarity switch
            {
                RewardRarity.Legendary => $"{star} 전설 ",
                RewardRarity.Epic => $"{star} 영웅 ",
                RewardRarity.Rare => "희귀 ",
                _ => string.Empty
            };
            switch (opt.Category)
            {
                case RewardCategory.NewActiveSkill: return $"[ {rarityPrefix}신규 무기 획득 ]";
                case RewardCategory.UpgradeActiveSkill: return $"[ {rarityPrefix}무기 강화 Lv.{opt.NextLevel} ]";
                case RewardCategory.NewPassive: return $"[ {rarityPrefix}신규 패시브 획득 ]";
                case RewardCategory.UpgradePassive: return $"[ {rarityPrefix}패시브 강화 Lv.{opt.NextLevel} ]";
                case RewardCategory.ConsumableBonus: return $"[ {star} 원정대 특별 보급 ]";
                default: return $"[ {rarityPrefix}능력 강화 ]";
            }
        }
    }
}
