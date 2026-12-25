using TMPro;
using UnityEngine;
using UnityEngine.UI;
using HappyShoot.View.SkillTree;
using HappyShoot.View.UI.Core;
using HappyShoot.View.Utils;

namespace HappyShoot.View.UI
{
    /// <summary>
    /// Procedural UI Builder that constructs the bottom 3-layer HUD inside the unified
    /// UiLayer.Hud SafeAreaRoot using TextMeshProUGUI and cached RectTransform references.
    /// </summary>
    public static class InGameHudBuilder
    {
        public const int MaxSkillSlots = 6;
        public const int MaxPassiveSlots = 6;

        public struct HudComponents
        {
            public Canvas Canvas;
            public CanvasScaler Scaler;
            public RectTransform SafeRoot;
            public RectTransform ResourceCapsuleRt;
            public RectTransform TimerCapsuleRt;
            public RectTransform ExpBarRt;
            public RectTransform HealthBarRt;
            public Slider ExpSlider;
            public TMP_Text LevelText;
            public TMP_Text ExpText;
            public Slider HealthSlider;
            public TMP_Text HealthText;
            public TMP_Text TimerText;
            public TMP_Text KillCountText;
            public TMP_Text GoldText;
            public TMP_Text RubyText;
            public TMP_Text EmeraldText;
            public TMP_Text AmethystText;
            public RectTransform RubyIconRt;
            public RectTransform EmeraldIconRt;
            public RectTransform AmethystIconRt;
            public Image[] SkillSlotIcons;
            public Image[] SkillSlotCooldownMasks;
            public TMP_Text[] SkillSlotLevelTexts;
            public TMP_Text[] SkillSlotCountTexts;
            public GameObject[] SkillSlotRoots;
            public Image[] PassiveSlotIcons;
            public TMP_Text[] PassiveSlotLevelTexts;
            public TMP_Text[] PassiveSlotValueTexts;
            public GameObject[] PassiveSlotRoots;
            public Image DashIcon;
            public Image DashCooldownMask;
            public TMP_Text DashCooldownText;
            public TMP_Text DashKeyBadgeText;
        }

        public static HudComponents BuildHud(Transform rootParent)
        {
            var canvasMgr = UiCanvasManager.EnsureInitialized();
            var hudCanvas = canvasMgr.GetCanvas(UiLayer.Hud);
            var hudScaler = canvasMgr.GetScaler(UiLayer.Hud);
            var hudSafeRoot = canvasMgr.GetLayerSafeAreaRoot(UiLayer.Hud);

            var res = new HudComponents
            {
                Canvas = hudCanvas,
                Scaler = hudScaler,
                SafeRoot = hudSafeRoot,
                SkillSlotIcons = new Image[MaxSkillSlots],
                SkillSlotCooldownMasks = new Image[MaxSkillSlots],
                SkillSlotLevelTexts = new TMP_Text[MaxSkillSlots],
                SkillSlotCountTexts = new TMP_Text[MaxSkillSlots],
                SkillSlotRoots = new GameObject[MaxSkillSlots],
                PassiveSlotIcons = new Image[MaxPassiveSlots],
                PassiveSlotLevelTexts = new TMP_Text[MaxPassiveSlots],
                PassiveSlotValueTexts = new TMP_Text[MaxPassiveSlots],
                PassiveSlotRoots = new GameObject[MaxPassiveSlots]
            };

            // Root container mounted on UiLayer.Hud SafeAreaRoot
            var hudGroupGo = new GameObject("InGameHudRoot", typeof(RectTransform));
            var hudGroupRt = hudGroupGo.GetComponent<RectTransform>();
            hudGroupRt.anchorMin = Vector2.zero;
            hudGroupRt.anchorMax = Vector2.one;
            hudGroupRt.offsetMin = Vector2.zero;
            hudGroupRt.offsetMax = Vector2.zero;
            canvasMgr.Mount(UiLayer.Hud, hudGroupRt, subPriority: 10, insideSafeArea: true);

            // =========================================================================
            // LAYER 1 (Bottom): 10-Segmented EXP Progress Bar + Diamond Level Badge
            // =========================================================================
            float expBarWidth = 1040f;
            float expBarHeight = 24f;

            var expRootGo = new GameObject("ExpBarRoot", typeof(RectTransform));
            expRootGo.transform.SetParent(hudGroupRt, false);
            var expSubCanvas = expRootGo.AddComponent<Canvas>();
            expSubCanvas.overrideSorting = false;
            var expRootRt = expRootGo.GetComponent<RectTransform>();
            expRootRt.anchorMin = new Vector2(0.5f, 0f);
            expRootRt.anchorMax = new Vector2(0.5f, 0f);
            expRootRt.pivot = new Vector2(0.5f, 0f);
            expRootRt.anchoredPosition = new Vector2(0f, 8f);
            expRootRt.sizeDelta = new Vector2(expBarWidth, expBarHeight);
            res.ExpBarRt = expRootRt;

            var expBgImg = expRootGo.AddComponent<Image>();
            expBgImg.sprite = HudSpriteHelper.GetOrCreateExpBar10SegmentSprite();
            expBgImg.type = Image.Type.Sliced;
            expBgImg.raycastTarget = false;

            var expFillAreaGo = new GameObject("ExpFillArea");
            expFillAreaGo.transform.SetParent(expRootGo.transform, false);
            var expFillAreaRt = expFillAreaGo.AddComponent<RectTransform>();
            expFillAreaRt.anchorMin = Vector2.zero;
            expFillAreaRt.anchorMax = Vector2.one;
            expFillAreaRt.offsetMin = new Vector2(3f, 2f);
            expFillAreaRt.offsetMax = new Vector2(-3f, -2f);

            var expFillGo = new GameObject("ExpFill");
            expFillGo.transform.SetParent(expFillAreaGo.transform, false);
            var expFillRt = expFillGo.AddComponent<RectTransform>();
            expFillRt.anchorMin = new Vector2(0f, 0f);
            expFillRt.anchorMax = new Vector2(0f, 1f);
            expFillRt.offsetMin = Vector2.zero;
            expFillRt.offsetMax = Vector2.zero;

            var expFillImg = expFillGo.AddComponent<Image>();
            expFillImg.sprite = SpriteHelper.GetOrCreateWhiteSprite();
            expFillImg.color = new Color(0.95f, 0.82f, 0.25f, 0.95f);
            expFillImg.raycastTarget = false;

            var expSlider = expRootGo.AddComponent<Slider>();
            expSlider.interactable = false;
            expSlider.transition = Selectable.Transition.None;
            expSlider.fillRect = expFillRt;
            expSlider.minValue = 0f;
            expSlider.maxValue = 1f;
            expSlider.value = 0f;
            res.ExpSlider = expSlider;

            // Diamond Level Badge
            var badgeGo = new GameObject("LevelBadge");
            badgeGo.transform.SetParent(expRootGo.transform, false);
            var badgeRt = badgeGo.AddComponent<RectTransform>();
            badgeRt.anchorMin = new Vector2(0f, 0.5f);
            badgeRt.anchorMax = new Vector2(0f, 0.5f);
            badgeRt.pivot = new Vector2(1f, 0.5f);
            badgeRt.anchoredPosition = new Vector2(-8f, 0f);
            badgeRt.sizeDelta = new Vector2(46f, 46f);

            var badgeImg = badgeGo.AddComponent<Image>();
            badgeImg.sprite = HudSpriteHelper.GetOrCreateLevelBadgeSprite();
            badgeImg.raycastTarget = false;

            res.LevelText = UiTextFactory.CreateStretch(
                badgeGo.transform, "LvText", "1", 20f, new Color(1f, 0.95f, 0.70f, 1f),
                TextAlignmentOptions.Center, FontStyles.Bold, withOutline: true);

            res.ExpText = UiTextFactory.CreateStretch(
                expRootGo.transform, "ExpText", "EXP 0 / 12 (0%)", 16f, Color.white,
                TextAlignmentOptions.Center, FontStyles.Bold, withOutline: true);

            // =========================================================================
            // LAYER 2 (Middle): 6 Active Skill Slots + Dash Slot + Radial 360 Cooldown
            // =========================================================================
            var skillRowGo = new GameObject("SkillSlotsRow", typeof(RectTransform));
            skillRowGo.transform.SetParent(hudGroupRt, false);
            var skillSubCanvas = skillRowGo.AddComponent<Canvas>();
            skillSubCanvas.overrideSorting = false;
            var skillRowRt = skillRowGo.GetComponent<RectTransform>();
            skillRowRt.anchorMin = new Vector2(0.5f, 0f);
            skillRowRt.anchorMax = new Vector2(0.5f, 0f);
            skillRowRt.pivot = new Vector2(0.5f, 0f);
            skillRowRt.anchoredPosition = new Vector2(0f, 44f);
            skillRowRt.sizeDelta = new Vector2(560f, 66f);

            float slotSize = 58f;
            float spacing = 66f;
            float startX = -((MaxSkillSlots * spacing) * 0.5f) + 27f;

            InGameSlotBuilder.CreateSlotElement(
                skillRowGo.transform, "Slot_Dash", new Vector2(startX - 76f, 0f), slotSize,
                isDash: true, out var dashIcon, out var dashMask, out var dashCdTxt, out _, out var dashKeyTxt);
            dashIcon.sprite = RewardIconHelper.GetOrCreateRewardIcon("passive_feather");
            res.DashIcon = dashIcon;
            res.DashCooldownMask = dashMask;
            res.DashCooldownText = dashCdTxt;
            res.DashKeyBadgeText = dashKeyTxt;

            for (int i = 0; i < MaxSkillSlots; i++)
            {
                var slotGo = InGameSlotBuilder.CreateSlotElement(
                    skillRowGo.transform, $"Slot_{i}", new Vector2(startX + i * spacing, 0f), slotSize,
                    isDash: false, out var icon, out var mask, out var lvTxt, out var countTxt, out _);
                res.SkillSlotRoots[i] = slotGo;
                res.SkillSlotIcons[i] = icon;
                res.SkillSlotCooldownMasks[i] = mask;
                res.SkillSlotLevelTexts[i] = lvTxt;
                res.SkillSlotCountTexts[i] = countTxt;
                slotGo.SetActive(false);
            }

            // =========================================================================
            // LAYER 3 (Top): Helmet Emblem Frame + Wide Health Bar
            // =========================================================================
            float hpWidth = 460f;
            float hpHeight = 28f;

            var hpRootGo = new GameObject("HealthBarRoot", typeof(RectTransform));
            hpRootGo.transform.SetParent(hudGroupRt, false);
            var hpSubCanvas = hpRootGo.AddComponent<Canvas>();
            hpSubCanvas.overrideSorting = false;
            var hpRootRt = hpRootGo.GetComponent<RectTransform>();
            hpRootRt.anchorMin = new Vector2(0.5f, 0f);
            hpRootRt.anchorMax = new Vector2(0.5f, 0f);
            hpRootRt.pivot = new Vector2(0.5f, 0f);
            hpRootRt.anchoredPosition = new Vector2(0f, 120f);
            hpRootRt.sizeDelta = new Vector2(hpWidth, hpHeight);
            res.HealthBarRt = hpRootRt;

            var hpBgGo = new GameObject("HpBackground");
            hpBgGo.transform.SetParent(hpRootGo.transform, false);
            var hpBgRt = hpBgGo.AddComponent<RectTransform>();
            hpBgRt.anchorMin = Vector2.zero;
            hpBgRt.anchorMax = Vector2.one;
            hpBgRt.offsetMin = Vector2.zero;
            hpBgRt.offsetMax = Vector2.zero;

            var hpBgImg = hpBgGo.AddComponent<Image>();
            FantasyUiSkinHelper.ApplySlicedFrame(hpBgImg, FantasyUiSkinHelper.BarTrackFrame, new Color(0.24f, 0.22f, 0.28f, 0.96f));
            hpBgImg.raycastTarget = false;

            var hpFillAreaGo = new GameObject("HpFillArea");
            hpFillAreaGo.transform.SetParent(hpRootGo.transform, false);
            var hpFillAreaRt = hpFillAreaGo.AddComponent<RectTransform>();
            hpFillAreaRt.anchorMin = Vector2.zero;
            hpFillAreaRt.anchorMax = Vector2.one;
            hpFillAreaRt.offsetMin = new Vector2(2f, 2f);
            hpFillAreaRt.offsetMax = new Vector2(-2f, -2f);

            var hpFillGo = new GameObject("HpFill");
            hpFillGo.transform.SetParent(hpFillAreaGo.transform, false);
            var hpFillRt = hpFillGo.AddComponent<RectTransform>();
            hpFillRt.anchorMin = new Vector2(0f, 0f);
            hpFillRt.anchorMax = new Vector2(0f, 1f);
            hpFillRt.offsetMin = Vector2.zero;
            hpFillRt.offsetMax = Vector2.zero;

            var hpFillImg = hpFillGo.AddComponent<Image>();
            hpFillImg.sprite = SpriteHelper.GetOrCreateWhiteSprite();
            hpFillImg.color = new Color(0.92f, 0.18f, 0.22f, 0.95f);
            hpFillImg.raycastTarget = false;

            var healthSlider = hpRootGo.AddComponent<Slider>();
            healthSlider.interactable = false;
            healthSlider.transition = Selectable.Transition.None;
            healthSlider.fillRect = hpFillRt;
            healthSlider.minValue = 0f;
            healthSlider.maxValue = 1f;
            healthSlider.value = 1f;
            HpBarDamageTrailView.AttachToSlider(healthSlider, hpFillAreaGo.transform, new Color(1.0f, 0.86f, 0.45f, 0.92f));
            res.HealthSlider = healthSlider;

            var emblemGo = new GameObject("HelmetEmblem");
            emblemGo.transform.SetParent(hpRootGo.transform, false);
            var emblemRt = emblemGo.AddComponent<RectTransform>();
            emblemRt.anchorMin = new Vector2(0.5f, 1f);
            emblemRt.anchorMax = new Vector2(0.5f, 1f);
            emblemRt.pivot = new Vector2(0.5f, 0.5f);
            emblemRt.anchoredPosition = new Vector2(0f, 6f);
            emblemRt.sizeDelta = new Vector2(60f, 46f);

            var emblemImg = emblemGo.AddComponent<Image>();
            emblemImg.sprite = HudSpriteHelper.GetOrCreateHelmetEmblemSprite();
            emblemImg.raycastTarget = false;

            res.HealthText = UiTextFactory.CreateStretch(
                hpRootGo.transform, "HpText", "100 / 100", 17f, Color.white,
                TextAlignmentOptions.Center, FontStyles.Bold, withOutline: true);

            // =========================================================================
            // TOP STATUS: Center Timer Capsule (y=-10..-48) & Top-Left 5-Resource Capsule
            // =========================================================================
            var timerCapsuleGo = new GameObject("TimerCapsule", typeof(RectTransform));
            timerCapsuleGo.transform.SetParent(hudGroupRt, false);
            var timerCapsuleRt = timerCapsuleGo.GetComponent<RectTransform>();
            timerCapsuleRt.anchorMin = new Vector2(0.5f, 1f);
            timerCapsuleRt.anchorMax = new Vector2(0.5f, 1f);
            timerCapsuleRt.pivot = new Vector2(0.5f, 1f);
            timerCapsuleRt.anchoredPosition = new Vector2(0f, -10f);
            timerCapsuleRt.sizeDelta = new Vector2(164f, 38f);
            res.TimerCapsuleRt = timerCapsuleRt;

            var timerBg = timerCapsuleGo.AddComponent<Image>();
            FantasyUiSkinHelper.ApplySlicedFrame(timerBg, FantasyUiSkinHelper.PanelSlate, new Color(0.10f, 0.13f, 0.20f, 0.94f));
            timerBg.raycastTarget = false;

            res.TimerText = UiTextFactory.CreateStretch(
                timerCapsuleGo.transform, "TimerText", "00:00", 28f,
                new Color(1f, 0.95f, 0.7f, 1f), TextAlignmentOptions.Center, FontStyles.Bold, withOutline: true);

            var statsCapsuleGo = new GameObject("TopLeftUnifiedResourceCapsule");
            statsCapsuleGo.transform.SetParent(hudGroupRt, false);
            var statsRt = statsCapsuleGo.AddComponent<RectTransform>();
            statsRt.anchorMin = new Vector2(0f, 1f);
            statsRt.anchorMax = new Vector2(0f, 1f);
            statsRt.pivot = new Vector2(0f, 1f);
            statsRt.anchoredPosition = new Vector2(18f, -12f);
            statsRt.sizeDelta = new Vector2(430f, 42f);
            res.ResourceCapsuleRt = statsRt;

            var statsBg = statsCapsuleGo.AddComponent<Image>();
            FantasyUiSkinHelper.ApplySlicedFrame(statsBg, FantasyUiSkinHelper.PanelSlate, new Color(0.14f, 0.16f, 0.22f, 0.94f));
            statsBg.raycastTarget = false;

            CreateResourceBadge(statsCapsuleGo.transform, "RubyBadge", 32f, GemSpriteHelper.GetOrCreateRubySprite(32), new Color(1.0f, 0.85f, 0.88f), 56f, out res.RubyIconRt, out res.RubyText);
            CreateResourceBadge(statsCapsuleGo.transform, "EmeraldBadge", 96f, GemSpriteHelper.GetOrCreateEmeraldSprite(32), new Color(0.85f, 1.0f, 0.90f), 56f, out res.EmeraldIconRt, out res.EmeraldText);
            CreateResourceBadge(statsCapsuleGo.transform, "AmethystBadge", 160f, GemSpriteHelper.GetOrCreateAmethystSprite(32), new Color(0.94f, 0.85f, 1.0f), 56f, out res.AmethystIconRt, out res.AmethystText);

            var divGo = new GameObject("ResourceDivider");
            divGo.transform.SetParent(statsCapsuleGo.transform, false);
            var divRt = divGo.AddComponent<RectTransform>();
            divRt.anchorMin = new Vector2(0f, 0.5f);
            divRt.anchorMax = new Vector2(0f, 0.5f);
            divRt.pivot = new Vector2(0.5f, 0.5f);
            divRt.anchoredPosition = new Vector2(196f, 0f);
            divRt.sizeDelta = new Vector2(2.0f, 24f);
            var divImg = divGo.AddComponent<Image>();
            divImg.sprite = SpriteHelper.GetOrCreateWhiteSprite();
            divImg.color = new Color(0.85f, 0.70f, 0.30f, 0.35f);
            divImg.raycastTarget = false;

            CreateResourceBadge(statsCapsuleGo.transform, "GoldBadge", 262f, HudSpriteHelper.GetOrCreateCoinIcon(24), new Color(1.0f, 0.88f, 0.30f), 92f, out _, out res.GoldText);
            CreateResourceBadge(statsCapsuleGo.transform, "KillsBadge", 362f, HudSpriteHelper.GetOrCreateSkullIcon(24), new Color(1.0f, 0.65f, 0.65f), 76f, out _, out res.KillCountText);

            // =========================================================================
            // LAYER 4 (Left Column): 6 Passive Buff Slots (below PartyPortraitBar)
            // =========================================================================
            var passiveColGo = new GameObject("PassiveSlotsColumn");
            passiveColGo.transform.SetParent(hudGroupRt, false);
            var passiveColRt = passiveColGo.AddComponent<RectTransform>();
            passiveColRt.anchorMin = new Vector2(0f, 0.5f);
            passiveColRt.anchorMax = new Vector2(0f, 0.5f);
            passiveColRt.pivot = new Vector2(0f, 0.5f);
            passiveColRt.anchoredPosition = new Vector2(20f, -44f);
            passiveColRt.sizeDelta = new Vector2(166f, 320f);

            float pSlotSize = 42f;
            float pSpacing = 50f;
            float pStartY = ((MaxPassiveSlots * pSpacing) * 0.5f) - 21f;

            for (int i = 0; i < MaxPassiveSlots; i++)
            {
                var slotGo = InGameSlotBuilder.CreatePassiveSlotElement(
                    passiveColGo.transform, $"PassiveSlot_{i}", new Vector2(0f, pStartY - i * pSpacing),
                    pSlotSize, out var icon, out var lvTxt, out var valTxt);
                res.PassiveSlotRoots[i] = slotGo;
                res.PassiveSlotIcons[i] = icon;
                res.PassiveSlotLevelTexts[i] = lvTxt;
                res.PassiveSlotValueTexts[i] = valTxt;
                slotGo.SetActive(false);
            }

            return res;
        }

        public static TextMeshProUGUI CreateText(
            Transform parent,
            string name,
            string defaultText,
            int fontSize,
            TextAnchor alignment,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Vector2 pivot,
            Vector2 anchoredPos,
            Vector2 sizeDelta,
            Color color)
        {
            return UiTextFactory.Create(
                parent, name, defaultText, fontSize, UiTextFactory.ToTmpAlignment(alignment),
                anchorMin, anchorMax, pivot, anchoredPos, sizeDelta, color, FontStyles.Bold, withOutline: false);
        }

        private static void CreateResourceBadge(
            Transform parent,
            string name,
            float centerX,
            Sprite iconSprite,
            Color textColor,
            float width,
            out RectTransform iconRt,
            out TMP_Text textComponent)
        {
            var badgeGo = new GameObject(name);
            badgeGo.transform.SetParent(parent, false);
            var badgeRt = badgeGo.AddComponent<RectTransform>();
            badgeRt.anchorMin = new Vector2(0f, 0.5f);
            badgeRt.anchorMax = new Vector2(0f, 0.5f);
            badgeRt.pivot = new Vector2(0.5f, 0.5f);
            badgeRt.anchoredPosition = new Vector2(centerX, 0f);
            badgeRt.sizeDelta = new Vector2(width, 30f);

            var iconGo = new GameObject("Icon");
            iconGo.transform.SetParent(badgeGo.transform, false);
            iconRt = iconGo.AddComponent<RectTransform>();
            iconRt.anchorMin = new Vector2(0f, 0.5f);
            iconRt.anchorMax = new Vector2(0f, 0.5f);
            iconRt.pivot = new Vector2(0.5f, 0.5f);
            iconRt.anchoredPosition = new Vector2(12f, 0f);
            iconRt.sizeDelta = new Vector2(22f, 22f);

            var iconImg = iconGo.AddComponent<Image>();
            iconImg.sprite = iconSprite;
            iconImg.color = Color.white;
            iconImg.preserveAspect = true;
            iconImg.raycastTarget = false;

            textComponent = UiTextFactory.Create(
                badgeGo.transform, "ValueText", "0", 16f, TextAlignmentOptions.MidlineLeft,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(26f, 0f), new Vector2(width - 26f, 24f),
                textColor, FontStyles.Bold, withOutline: true);
        }
    }
}
