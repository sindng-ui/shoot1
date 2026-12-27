using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using HappyShoot.View.SkillTree;
using HappyShoot.View.UI.Core;
using HappyShoot.View.Utils;

namespace HappyShoot.View.Hub
{
    /// <summary>
    /// Modular 9-Slice builder for the Playable Hub Sanctuary top bar:
    /// High-craft Wallet Capsule (sprite coin/gems), Royal Header Banner, clickable Destination & Squad status chips,
    /// and a subtle bottom-left controls hint pill. Strictly Zero-Blur and GPU-only.
    /// </summary>
    internal static class HubHudTopBarBuilder
    {
        public struct TopBarRefs
        {
            public Image WalletCapsuleImage;
            public TMP_Text GoldText;
            public TMP_Text RubyText;
            public TMP_Text EmeraldText;
            public TMP_Text AmethystText;

            public Image TopBannerImage;
            public Image DestChipBg;
            public TMP_Text DestChipText;
            public Image SquadChipBg;
            public TMP_Text SquadChipText;

            public TMP_Text ControlsHintText;
        }

        public static TopBarRefs Build(Transform parent, Action onOpenDestinationPicker, Action onOpenSquadLoadout)
        {
            var refs = new TopBarRefs();
            BuildTopLeftWallet(parent, ref refs);
            BuildTopCenterHeaderAndChips(parent, ref refs, onOpenDestinationPicker, onOpenSquadLoadout);
            BuildBottomLeftControlsHint(parent, ref refs);
            return refs;
        }

        private static void BuildTopLeftWallet(Transform parent, ref TopBarRefs refs)
        {
            var capsuleGo = new GameObject("HubWalletCapsule", typeof(RectTransform));
            capsuleGo.transform.SetParent(parent, false);
            var rt = capsuleGo.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(22f, -16f);
            rt.sizeDelta = new Vector2(448f, 48f);

            var bg = capsuleGo.AddComponent<Image>();
            HubUiSkinHelper.ApplySliced(bg, HubUiSkinHelper.GemCapsuleFrame, new Color(0.14f, 0.16f, 0.25f, 0.95f));
            bg.raycastTarget = false;
            refs.WalletCapsuleImage = bg;

            CreateResourceSlot(capsuleGo.transform, "GoldSlot", 18f, 134f,
                HudSpriteHelper.GetOrCreateCoinIcon(24), new Color(1.0f, 0.88f, 0.34f, 1f), out refs.GoldText);

            var divGo = new GameObject("WalletDivider", typeof(RectTransform));
            divGo.transform.SetParent(capsuleGo.transform, false);
            var divRt = divGo.GetComponent<RectTransform>();
            divRt.anchorMin = divRt.anchorMax = new Vector2(0f, 0.5f);
            divRt.pivot = new Vector2(0.5f, 0.5f);
            divRt.anchoredPosition = new Vector2(160f, 0f);
            divRt.sizeDelta = new Vector2(2f, 24f);
            var divImg = divGo.AddComponent<Image>();
            divImg.sprite = SpriteHelper.GetOrCreateWhiteSprite();
            divImg.color = new Color(0.92f, 0.78f, 0.42f, 0.38f);
            divImg.raycastTarget = false;

            CreateResourceSlot(capsuleGo.transform, "RubySlot", 174f, 84f,
                GemSpriteHelper.GetOrCreateRubySprite(32), new Color(1.0f, 0.84f, 0.88f, 1f), out refs.RubyText);
            CreateResourceSlot(capsuleGo.transform, "EmeraldSlot", 264f, 84f,
                GemSpriteHelper.GetOrCreateEmeraldSprite(32), new Color(0.84f, 1.0f, 0.90f, 1f), out refs.EmeraldText);
            CreateResourceSlot(capsuleGo.transform, "AmethystSlot", 354f, 84f,
                GemSpriteHelper.GetOrCreateAmethystSprite(32), new Color(0.94f, 0.84f, 1.0f, 1f), out refs.AmethystText);
        }

        private static void BuildTopCenterHeaderAndChips(
            Transform parent,
            ref TopBarRefs refs,
            Action onOpenDestinationPicker,
            Action onOpenSquadLoadout)
        {
            // 1. Sleek Royal Ribbon Title Banner
            var bannerGo = new GameObject("HubTitleBanner", typeof(RectTransform));
            bannerGo.transform.SetParent(parent, false);
            var bannerRt = bannerGo.GetComponent<RectTransform>();
            bannerRt.anchorMin = bannerRt.anchorMax = bannerRt.pivot = new Vector2(0.5f, 1f);
            bannerRt.anchoredPosition = new Vector2(0f, -12f);
            bannerRt.sizeDelta = new Vector2(380f, 44f);

            var bannerImg = bannerGo.AddComponent<Image>();
            HubUiSkinHelper.ApplySliced(bannerImg, HubUiSkinHelper.RoyalHeaderBanner, new Color(0.18f, 0.16f, 0.30f, 0.96f));
            bannerImg.raycastTarget = false;
            refs.TopBannerImage = bannerImg;

            var titleTxt = UiTextFactory.CreateStretch(
                bannerGo.transform, "Title",
                $"{UiIconRichText.Tag(UiIconRichText.Star)}  경계의 세계수 섬  {UiIconRichText.Tag(UiIconRichText.Star)}",
                20f, new Color(1.0f, 0.94f, 0.74f, 1f), TextAlignmentOptions.Center, FontStyles.Bold, withOutline: true);
            titleTxt.raycastTarget = false;

            // 2. Interactive Destination & Squad Chips neatly beneath banner
            refs.DestChipBg = CreateStatusChip(
                parent, "BtnDestChip", new Vector2(-120f, -62f), new Vector2(228f, 34f),
                new Color(0.28f, 0.20f, 0.42f, 0.95f), onOpenDestinationPicker, out refs.DestChipText);

            refs.SquadChipBg = CreateStatusChip(
                parent, "BtnSquadChip", new Vector2(120f, -62f), new Vector2(236f, 34f),
                new Color(0.18f, 0.24f, 0.38f, 0.95f), onOpenSquadLoadout, out refs.SquadChipText);
        }

        private static void BuildBottomLeftControlsHint(Transform parent, ref TopBarRefs refs)
        {
            var hintGo = new GameObject("HubControlsHint", typeof(RectTransform));
            hintGo.transform.SetParent(parent, false);
            var rt = hintGo.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0f, 0f);
            rt.anchoredPosition = new Vector2(22f, 20f);
            rt.sizeDelta = new Vector2(400f, 32f);

            var bg = hintGo.AddComponent<Image>();
            HubUiSkinHelper.ApplySliced(bg, HubUiSkinHelper.GemCapsuleFrame, new Color(0.10f, 0.12f, 0.20f, 0.72f));
            bg.raycastTarget = false;

            string hint = InputDevicePromptHelper.IsTouchMode
                ? "조이스틱 이동 · 포탈 진입 즉시 출격 · 상단 칩으로 변경"
                : "WASD 이동 · Space 대시 · 1/2/3 리더교체 · E 상호작용 · R 전장변경";
            refs.ControlsHintText = UiTextFactory.CreateStretch(
                hintGo.transform, "HintText", hint, 12.5f,
                new Color(0.84f, 0.88f, 0.96f, 0.88f), TextAlignmentOptions.Center, FontStyles.Normal, withOutline: false);
            refs.ControlsHintText.raycastTarget = false;
        }

        private static Image CreateStatusChip(
            Transform parent, string name, Vector2 pos, Vector2 size, Color bgColor, Action onClick, out TMP_Text label)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;

            var img = go.AddComponent<Image>();
            HubUiSkinHelper.ApplySliced(img, HubUiSkinHelper.CrystalPillButton, bgColor);

            var btn = go.AddComponent<Button>();
            btn.targetGraphic = img;
            btn.onClick.AddListener(() => onClick?.Invoke());

            label = UiTextFactory.CreateStretch(
                go.transform, "ChipLabel", string.Empty, 13.5f,
                new Color(0.98f, 0.96f, 0.90f, 1f), TextAlignmentOptions.Center, FontStyles.Bold, withOutline: true);
            label.raycastTarget = false;
            return img;
        }

        private static void CreateResourceSlot(
            Transform parent, string name, float leftX, float width, Sprite iconSprite, Color textColor, out TMP_Text valueText)
        {
            var slotGo = new GameObject(name, typeof(RectTransform));
            slotGo.transform.SetParent(parent, false);
            var slotRt = slotGo.GetComponent<RectTransform>();
            slotRt.anchorMin = slotRt.anchorMax = new Vector2(0f, 0.5f);
            slotRt.pivot = new Vector2(0f, 0.5f);
            slotRt.anchoredPosition = new Vector2(leftX, 0f);
            slotRt.sizeDelta = new Vector2(width, 32f);

            var iconGo = new GameObject("Icon", typeof(RectTransform));
            iconGo.transform.SetParent(slotGo.transform, false);
            var iconRt = iconGo.GetComponent<RectTransform>();
            iconRt.anchorMin = iconRt.anchorMax = new Vector2(0f, 0.5f);
            iconRt.pivot = new Vector2(0f, 0.5f);
            iconRt.anchoredPosition = new Vector2(0f, 0f);
            iconRt.sizeDelta = new Vector2(24f, 24f);

            var iconImg = iconGo.AddComponent<Image>();
            iconImg.sprite = iconSprite;
            iconImg.color = Color.white;
            iconImg.preserveAspect = true;
            iconImg.raycastTarget = false;

            valueText = UiTextFactory.Create(
                slotGo.transform, "Value", "0", 16f, TextAlignmentOptions.MidlineLeft,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(28f, 0f), new Vector2(width - 28f, 28f),
                textColor, FontStyles.Bold, withOutline: true);
            valueText.raycastTarget = false;
        }
    }
}
