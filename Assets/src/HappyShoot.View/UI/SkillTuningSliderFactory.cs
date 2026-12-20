using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using HappyShoot.View.UI.Core;
using HappyShoot.View.Utils;

namespace HappyShoot.View.UI
{
    /// <summary>
    /// Developer UI Factory for Tuning Sliders and TMP_InputField Controls using TextMeshProUGUI.
    /// </summary>
    public static class SkillTuningSliderFactory
    {
        public static GameObject CreateSliderRow(
            Transform parent,
            string title,
            float curVal,
            float min,
            float max,
            float step,
            Action<float> onChanged,
            ref float yOffset,
            bool isInt = false)
        {
            var rowGo = new GameObject($"Row_{title}", typeof(RectTransform));
            rowGo.transform.SetParent(parent, false);
            var rowRt = rowGo.GetComponent<RectTransform>();
            rowRt.anchorMin = new Vector2(0f, 1f);
            rowRt.anchorMax = new Vector2(1f, 1f);
            rowRt.pivot = new Vector2(0.5f, 1f);
            rowRt.anchoredPosition = new Vector2(0f, yOffset);
            rowRt.sizeDelta = new Vector2(0f, 34f);

            var bgCard = rowGo.AddComponent<Image>();
            bgCard.sprite = SpriteHelper.GetOrCreateWhiteSprite();
            bgCard.color = new Color(0.08f, 0.12f, 0.18f, 0.92f);

            var outline = rowGo.AddComponent<Outline>();
            outline.effectColor = new Color(0.18f, 0.28f, 0.42f, 0.6f);
            outline.effectDistance = new Vector2(1f, -1f);

            CreateText(rowGo.transform, "Title", title, 11, TextAnchor.MiddleLeft,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(8f, 0f), new Vector2(210f, 30f), new Color(0.92f, 0.96f, 1f));

            float btnW = 24f;
            float btnH = 22f;
            var minusBtnGo = CreateButton(rowGo.transform, "BtnMinus", "-",
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(224f, 0f), new Vector2(btnW, btnH), new Color(0.20f, 0.28f, 0.42f, 1f));

            var sliderGo = new GameObject("Slider", typeof(RectTransform));
            sliderGo.transform.SetParent(rowGo.transform, false);
            var sliderRt = sliderGo.GetComponent<RectTransform>();
            sliderRt.anchorMin = new Vector2(0f, 0.5f);
            sliderRt.anchorMax = new Vector2(0f, 0.5f);
            sliderRt.pivot = new Vector2(0f, 0.5f);
            sliderRt.anchoredPosition = new Vector2(254f, 0f);
            sliderRt.sizeDelta = new Vector2(120f, 14f);

            var bgGo = new GameObject("Background", typeof(RectTransform));
            bgGo.transform.SetParent(sliderGo.transform, false);
            var bgRt = bgGo.GetComponent<RectTransform>();
            bgRt.anchorMin = new Vector2(0f, 0.25f);
            bgRt.anchorMax = new Vector2(1f, 0.75f);
            bgRt.offsetMin = Vector2.zero;
            bgRt.offsetMax = Vector2.zero;
            var bgImg = bgGo.AddComponent<Image>();
            bgImg.sprite = SpriteHelper.GetOrCreateWhiteSprite();
            bgImg.color = new Color(0.04f, 0.06f, 0.10f, 0.98f);

            var fillAreaGo = new GameObject("Fill Area", typeof(RectTransform));
            fillAreaGo.transform.SetParent(sliderGo.transform, false);
            var fillAreaRt = fillAreaGo.GetComponent<RectTransform>();
            fillAreaRt.anchorMin = Vector2.zero;
            fillAreaRt.anchorMax = Vector2.one;
            fillAreaRt.offsetMin = new Vector2(3f, 0f);
            fillAreaRt.offsetMax = new Vector2(-3f, 0f);

            var fillGo = new GameObject("Fill", typeof(RectTransform));
            fillGo.transform.SetParent(fillAreaGo.transform, false);
            var fillRt = fillGo.GetComponent<RectTransform>();
            fillRt.anchorMin = new Vector2(0f, 0.25f);
            fillRt.anchorMax = new Vector2(0f, 0.75f);
            fillRt.offsetMin = Vector2.zero;
            fillRt.offsetMax = Vector2.zero;
            var fillImg = fillGo.AddComponent<Image>();
            fillImg.sprite = SpriteHelper.GetOrCreateWhiteSprite();
            fillImg.color = new Color(0.15f, 0.75f, 0.95f, 1f);

            var handleAreaGo = new GameObject("Handle Slide Area", typeof(RectTransform));
            handleAreaGo.transform.SetParent(sliderGo.transform, false);
            var handleAreaRt = handleAreaGo.GetComponent<RectTransform>();
            handleAreaRt.anchorMin = Vector2.zero;
            handleAreaRt.anchorMax = Vector2.one;
            handleAreaRt.offsetMin = new Vector2(6f, 0f);
            handleAreaRt.offsetMax = new Vector2(-6f, 0f);

            var handleGo = new GameObject("Handle", typeof(RectTransform));
            handleGo.transform.SetParent(handleAreaGo.transform, false);
            var handleRt = handleGo.GetComponent<RectTransform>();
            handleRt.anchorMin = new Vector2(0f, 0.5f);
            handleRt.anchorMax = new Vector2(0f, 0.5f);
            handleRt.sizeDelta = new Vector2(10f, 16f);
            var handleImg = handleGo.AddComponent<Image>();
            handleImg.sprite = SpriteHelper.GetOrCreateWhiteSprite();
            handleImg.color = Color.white;

            var slider = sliderGo.AddComponent<Slider>();
            slider.fillRect = fillRt;
            slider.handleRect = handleRt;
            slider.targetGraphic = handleImg;
            slider.direction = Slider.Direction.LeftToRight;
            slider.minValue = min;
            slider.maxValue = max;
            slider.wholeNumbers = isInt;
            slider.value = curVal;

            var plusBtnGo = CreateButton(rowGo.transform, "BtnPlus", "+",
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(380f, 0f), new Vector2(btnW, btnH), new Color(0.20f, 0.28f, 0.42f, 1f));

            // 5. Interactive Direct Number TMP_InputField
            var inputGo = new GameObject("InputField", typeof(RectTransform));
            inputGo.transform.SetParent(rowGo.transform, false);
            var inputRt = inputGo.GetComponent<RectTransform>();
            inputRt.anchorMin = new Vector2(1f, 0.5f);
            inputRt.anchorMax = new Vector2(1f, 0.5f);
            inputRt.pivot = new Vector2(1f, 0.5f);
            inputRt.anchoredPosition = new Vector2(-6f, 0f);
            inputRt.sizeDelta = new Vector2(56f, 22f);

            var inputBg = inputGo.AddComponent<Image>();
            inputBg.sprite = SpriteHelper.GetOrCreateWhiteSprite();
            inputBg.color = new Color(0.04f, 0.08f, 0.14f, 0.95f);

            var inputOutline = inputGo.AddComponent<Outline>();
            inputOutline.effectColor = new Color(0.25f, 0.60f, 0.90f, 0.85f);
            inputOutline.effectDistance = new Vector2(1f, -1f);

            var viewportGo = new GameObject("TextViewport", typeof(RectTransform));
            viewportGo.transform.SetParent(inputGo.transform, false);
            var vpRt = viewportGo.GetComponent<RectTransform>();
            vpRt.anchorMin = Vector2.zero;
            vpRt.anchorMax = Vector2.one;
            vpRt.offsetMin = new Vector2(2f, 1f);
            vpRt.offsetMax = new Vector2(-2f, -1f);
            viewportGo.AddComponent<RectMask2D>();

            var textComponent = CreateText(viewportGo.transform, "Text", isInt ? $"{Mathf.RoundToInt(curVal)}" : $"{curVal:F2}", 11, TextAnchor.MiddleCenter,
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, new Color(0.35f, 1f, 0.65f));

            var inputField = inputGo.AddComponent<TMP_InputField>();
            inputField.textViewport = vpRt;
            inputField.textComponent = textComponent;
            var tmpFont = FontHelper.GetKoreanTmpFont();
            if (tmpFont != null) inputField.fontAsset = tmpFont;
            inputField.contentType = isInt ? TMP_InputField.ContentType.IntegerNumber : TMP_InputField.ContentType.DecimalNumber;
            inputField.lineType = TMP_InputField.LineType.SingleLine;
            inputField.caretColor = Color.cyan;
            inputField.selectionColor = new Color(0.18f, 0.55f, 0.85f, 0.5f);
            inputField.text = isInt ? $"{Mathf.RoundToInt(curVal)}" : $"{curVal:F2}";

            slider.onValueChanged.AddListener(v =>
            {
                if (!inputField.isFocused)
                {
                    inputField.text = isInt ? $"{Mathf.RoundToInt(v)}" : $"{v:F2}";
                }
                onChanged?.Invoke(v);
            });

            inputField.onEndEdit.AddListener(str =>
            {
                if (float.TryParse(str, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float parsed))
                {
                    float clamped = Mathf.Clamp(parsed, min, max);
                    slider.value = clamped;
                    inputField.text = isInt ? $"{Mathf.RoundToInt(clamped)}" : $"{clamped:F2}";
                    onChanged?.Invoke(clamped);
                }
                else
                {
                    inputField.text = isInt ? $"{Mathf.RoundToInt(slider.value)}" : $"{slider.value:F2}";
                }
            });

            minusBtnGo.GetComponent<Button>().onClick.AddListener(() =>
            {
                slider.value = Mathf.Max(min, slider.value - step);
                inputField.text = isInt ? $"{Mathf.RoundToInt(slider.value)}" : $"{slider.value:F2}";
            });

            plusBtnGo.GetComponent<Button>().onClick.AddListener(() =>
            {
                slider.value = Mathf.Min(max, slider.value + step);
                inputField.text = isInt ? $"{Mathf.RoundToInt(slider.value)}" : $"{slider.value:F2}";
            });

            yOffset -= 38f;
            if (parent is RectTransform pRt)
            {
                pRt.sizeDelta = new Vector2(pRt.sizeDelta.x, Mathf.Max(pRt.sizeDelta.y, Mathf.Abs(yOffset) + 10f));
            }
            return rowGo;
        }

        public static GameObject CreateButton(Transform parent, string name, string label, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 anchoredPos, Vector2 size, Color color)
        {
            var btnGo = new GameObject(name, typeof(RectTransform));
            btnGo.transform.SetParent(parent, false);
            var rt = btnGo.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = pivot;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;

            var img = btnGo.AddComponent<Image>();
            img.sprite = SpriteHelper.GetOrCreateWhiteSprite();
            img.color = color;

            var btn = btnGo.AddComponent<Button>();
            btn.targetGraphic = img;

            CreateText(btnGo.transform, "Txt", label, 16, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, Color.white);
            return btnGo;
        }

        public static GameObject CreateWideButton(Transform parent, string name, string label, Vector2 pos, Color color, Action onClick)
        {
            var btnGo = new GameObject(name, typeof(RectTransform));
            btnGo.transform.SetParent(parent, false);
            var rt = btnGo.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0f);
            rt.anchorMax = new Vector2(0.5f, 0f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = new Vector2(460f, 34f);

            var img = btnGo.AddComponent<Image>();
            img.sprite = SpriteHelper.GetOrCreateWhiteSprite();
            img.color = color;

            var btn = btnGo.AddComponent<Button>();
            btn.targetGraphic = img;
            btn.onClick.AddListener(() => onClick?.Invoke());

            CreateText(btnGo.transform, "Label", label, 13, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, Color.white);
            return btnGo;
        }

        public static TextMeshProUGUI CreateText(Transform parent, string name, string text, int fontSize, TextAnchor alignment, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 pos, Vector2 size, Color color)
        {
            return UiTextFactory.Create(
                parent, name, text, fontSize, UiTextFactory.ToTmpAlignment(alignment),
                anchorMin, anchorMax, pivot, pos, size, color, FontStyles.Bold, withOutline: false);
        }
    }
}
