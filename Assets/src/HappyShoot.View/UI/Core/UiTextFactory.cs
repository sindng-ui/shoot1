using TMPro;
using UnityEngine;

namespace HappyShoot.View.UI.Core
{
    /// <summary>
    /// Unified factory for TextMeshProUGUI creation using bundled Pretendard Korean SDF,
    /// shared 1-pass SDF Outline material, and TMP SpriteAsset inline icons.
    /// </summary>
    public static class UiTextFactory
    {
        public static TextMeshProUGUI Create(
            Transform parent,
            string name,
            string text,
            float fontSize,
            TextAlignmentOptions alignment,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Vector2 pivot,
            Vector2 anchoredPos,
            Vector2 sizeDelta,
            Color color,
            FontStyles style = FontStyles.Bold,
            bool withOutline = false,
            bool raycastTarget = false)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);

            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = pivot;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = sizeDelta;

            return Configure(go.AddComponent<TextMeshProUGUI>(), text, fontSize, alignment, color, style, withOutline, raycastTarget);
        }

        public static TextMeshProUGUI CreateStretch(
            Transform parent,
            string name,
            string text,
            float fontSize,
            Color color,
            TextAlignmentOptions alignment = TextAlignmentOptions.Center,
            FontStyles style = FontStyles.Bold,
            bool withOutline = false,
            bool raycastTarget = false)
        {
            return Create(
                parent, name, text, fontSize, alignment,
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
                Vector2.zero, Vector2.zero, color, style, withOutline, raycastTarget);
        }

        public static TextMeshProUGUI CreateCentered(
            Transform parent,
            string name,
            string text,
            float fontSize,
            Vector2 anchoredPos,
            Vector2 sizeDelta,
            Color color,
            TextAlignmentOptions alignment = TextAlignmentOptions.Center,
            FontStyles style = FontStyles.Bold,
            bool withOutline = false)
        {
            return Create(
                parent, name, text, fontSize, alignment,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                anchoredPos, sizeDelta, color, style, withOutline, false);
        }

        public static TextMeshProUGUI Configure(
            TextMeshProUGUI tmp,
            string text,
            float fontSize,
            TextAlignmentOptions alignment,
            Color color,
            FontStyles style = FontStyles.Bold,
            bool withOutline = false,
            bool raycastTarget = false)
        {
            if (tmp == null) return null;

            var font = Utils.FontHelper.GetKoreanTmpFont();
            if (font != null) tmp.font = font;

            var spriteAsset = Utils.FontHelper.GetUiIconSpriteAsset();
            if (spriteAsset != null) tmp.spriteAsset = spriteAsset;

            if (withOutline)
            {
                ApplyOutline(tmp);
            }

            tmp.fontSize = fontSize;
            tmp.fontStyle = style;
            tmp.alignment = alignment;
            tmp.color = color;
            tmp.raycastTarget = raycastTarget;
            tmp.richText = true;
            tmp.textWrappingMode = TextWrappingModes.Normal;
            tmp.text = UiIconRichText.Format(text);
            return tmp;
        }

        public static void ApplyOutline(TMP_Text tmp)
        {
            if (tmp == null) return;
            var mat = Utils.FontHelper.GetKoreanTmpOutlineMaterial();
            if (mat != null)
            {
                tmp.fontSharedMaterial = mat;
            }
        }

        public static void SetText(TMP_Text tmp, string text)
        {
            if (tmp == null) return;
            tmp.text = UiIconRichText.Format(text);
        }

        public static TextAlignmentOptions ToTmpAlignment(TextAnchor anchor)
        {
            switch (anchor)
            {
                case TextAnchor.UpperLeft: return TextAlignmentOptions.TopLeft;
                case TextAnchor.UpperCenter: return TextAlignmentOptions.Top;
                case TextAnchor.UpperRight: return TextAlignmentOptions.TopRight;
                case TextAnchor.MiddleLeft: return TextAlignmentOptions.MidlineLeft;
                case TextAnchor.MiddleCenter: return TextAlignmentOptions.Center;
                case TextAnchor.MiddleRight: return TextAlignmentOptions.MidlineRight;
                case TextAnchor.LowerLeft: return TextAlignmentOptions.BottomLeft;
                case TextAnchor.LowerCenter: return TextAlignmentOptions.Bottom;
                case TextAnchor.LowerRight: return TextAlignmentOptions.BottomRight;
                default: return TextAlignmentOptions.Center;
            }
        }

        public static FontStyles ToTmpFontStyle(FontStyle style)
        {
            switch (style)
            {
                case FontStyle.Bold: return FontStyles.Bold;
                case FontStyle.Italic: return FontStyles.Italic;
                case FontStyle.BoldAndItalic: return FontStyles.Bold | FontStyles.Italic;
                default: return FontStyles.Normal;
            }
        }
    }
}
