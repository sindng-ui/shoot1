using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using HappyShoot.View.UI.Core;

namespace HappyShoot.View.UI
{
    /// <summary>
    /// Modular 9-Slice UI builder extracted from SettingsDialogUiView so both stay cleanly <= 500 lines.
    /// Zero Blur, GPU-only FantasyUiSkinHelper frames.
    /// </summary>
    internal static class SettingsDialogUiBuilder
    {
        public static Button CreateTabButton(Transform parent, string label, float posX, Action onClick, out Image outImg, float width = 215f)
        {
            var btnGo = new GameObject("TabBtn", typeof(RectTransform));
            btnGo.transform.SetParent(parent, false);
            var rect = btnGo.GetComponent<RectTransform>();
            rect.anchoredPosition = new Vector2(posX, 0f);
            rect.sizeDelta = new Vector2(width, 50f);

            outImg = btnGo.AddComponent<Image>();
            FantasyUiSkinHelper.ApplySlicedFrame(outImg, FantasyUiSkinHelper.ButtonBevel, new Color(0.20f, 0.25f, 0.34f, 1f));

            var btn = btnGo.AddComponent<Button>();
            btn.targetGraphic = outImg;
            btn.onClick.AddListener(() => onClick?.Invoke());

            UiTextFactory.CreateStretch(btnGo.transform, "Label", label, width < 180f ? 17.5f : 20f, Color.white);
            return btn;
        }

        public static void CreateOptionRow(Transform parent, string title, float posY, string desc, out TMP_Text statusTxt, Action onToggle, float rowHeight = 64f)
        {
            var rowGo = new GameObject("OptionRow", typeof(RectTransform));
            rowGo.transform.SetParent(parent, false);
            var rowRect = rowGo.GetComponent<RectTransform>();
            rowRect.anchoredPosition = new Vector2(0f, posY);
            rowRect.sizeDelta = new Vector2(660f, rowHeight);

            var rowImg = rowGo.AddComponent<Image>();
            FantasyUiSkinHelper.ApplySlicedFrame(rowImg, FantasyUiSkinHelper.PanelSlate, new Color(0.16f, 0.20f, 0.28f, 0.94f));
            rowImg.raycastTarget = false;

            UiTextFactory.CreateCentered(
                rowGo.transform, "Title",
                $"{title}\n<size=12.5><color=#A0A8B4>{desc}</color></size>",
                rowHeight < 54f ? 15.5f : (rowHeight < 62f ? 17f : 18.5f),
                new Vector2(-115f, 0f), new Vector2(400f, rowHeight - 4f),
                Color.white, TextAlignmentOptions.MidlineLeft, FontStyles.Bold);

            var btnGo = new GameObject("BtnToggle", typeof(RectTransform));
            btnGo.transform.SetParent(rowGo.transform, false);
            var btnRect = btnGo.GetComponent<RectTransform>();
            btnRect.anchoredPosition = new Vector2(215f, 0f);
            btnRect.sizeDelta = new Vector2(185f, Mathf.Min(48f, rowHeight - 8f));
            var btnImg = btnGo.AddComponent<Image>();
            FantasyUiSkinHelper.ApplySlicedFrame(btnImg, FantasyUiSkinHelper.ButtonBevel, new Color(0.28f, 0.36f, 0.50f, 1f));
            var btn = btnGo.AddComponent<Button>();
            btn.targetGraphic = btnImg;
            btn.onClick.AddListener(() => onToggle?.Invoke());

            statusTxt = UiTextFactory.CreateStretch(btnGo.transform, "StatusText", "", rowHeight < 54f ? 16f : 17.5f, Color.white);
        }

        public static void CreateSliderRow(Transform parent, string title, float posY, out TMP_Text valueTxt, Action onMinus, Action onPlus, float rowHeight = 68f)
        {
            var rowGo = new GameObject("SliderRow", typeof(RectTransform));
            rowGo.transform.SetParent(parent, false);
            var rowRect = rowGo.GetComponent<RectTransform>();
            rowRect.anchoredPosition = new Vector2(0f, posY);
            rowRect.sizeDelta = new Vector2(660f, rowHeight);

            var rowImg = rowGo.AddComponent<Image>();
            FantasyUiSkinHelper.ApplySlicedFrame(rowImg, FantasyUiSkinHelper.PanelSlate, new Color(0.16f, 0.20f, 0.28f, 0.94f));
            rowImg.raycastTarget = false;

            UiTextFactory.CreateCentered(
                rowGo.transform, "Title", title, 19.5f, new Vector2(-155f, 0f), new Vector2(300f, rowHeight - 8f),
                Color.white, TextAlignmentOptions.MidlineLeft);

            CreateMiniButton(rowGo.transform, "◀", 60f, onMinus);
            valueTxt = UiTextFactory.CreateCentered(rowGo.transform, "ValueText", "100%", 20f, new Vector2(170f, 0f), new Vector2(140f, 42f), new Color(0.4f, 0.9f, 0.6f, 1f));
            CreateMiniButton(rowGo.transform, "▶", 275f, onPlus);
        }

        public static Button CreateMiniButton(Transform parent, string label, float posX, Action onClick)
        {
            var btnGo = new GameObject("MiniBtn", typeof(RectTransform));
            btnGo.transform.SetParent(parent, false);
            var rect = btnGo.GetComponent<RectTransform>();
            rect.anchoredPosition = new Vector2(posX, 0f);
            rect.sizeDelta = new Vector2(54f, 46f);
            var img = btnGo.AddComponent<Image>();
            FantasyUiSkinHelper.ApplySlicedFrame(img, FantasyUiSkinHelper.ButtonBevel, new Color(0.28f, 0.36f, 0.50f, 1f));
            var btn = btnGo.AddComponent<Button>();
            btn.targetGraphic = img;
            btn.onClick.AddListener(() => onClick?.Invoke());
            UiTextFactory.CreateStretch(btnGo.transform, "Label", label, 20f, Color.white);
            return btn;
        }
    }
}
