using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using HappyShoot.View.UI.Core;
using HappyShoot.View.Utils;

namespace HappyShoot.View.UI
{
    /// <summary>
    /// Builds bottom action controls (status notice, Save/Restore buttons) for SkillTuningUiView.
    /// </summary>
    public static class SkillTuningToolbarHelper
    {
        public static TMP_Text CreateBottomActionBar(
            Transform contentParent,
            UnityAction onSave,
            UnityAction onReset)
        {
            var statusGo = new GameObject("StatusNoticeText");
            statusGo.transform.SetParent(contentParent, false);
            var sRt = statusGo.AddComponent<RectTransform>();
            sRt.anchorMin = sRt.anchorMax = sRt.pivot = new Vector2(0.5f, 0f);
            sRt.anchoredPosition = new Vector2(0f, 80f);
            sRt.sizeDelta = new Vector2(460f, 24f);

            var statusNoticeText = UiTextFactory.Configure(
                statusGo.AddComponent<TextMeshProUGUI>(),
                "스킬/경험치/치명타/몬스터 스탯을 실시간 조절하고 파일에 저장할 수 있습니다.",
                11f, TextAlignmentOptions.Center, new Color(0.6f, 0.85f, 1f, 0.9f), FontStyles.Bold);

            CreateActionButton(contentParent, "Btn_SaveToFile", -115f, 44f, new Color(0.18f, 0.65f, 0.35f, 1f), "파일에 반영 (Save Config)", onSave);
            CreateActionButton(contentParent, "Btn_ResetDefaults", 115f, 44f, new Color(0.65f, 0.25f, 0.20f, 1f), "밸런스 복원 (Restore Config)", onReset);

            return statusNoticeText;
        }

        public static void CreateActionButton(
            Transform parent,
            string name,
            float x,
            float y,
            Color col,
            string label,
            UnityAction onClick)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0f);
            rt.anchoredPosition = new Vector2(x, y);
            rt.sizeDelta = new Vector2(220f, 30f);

            var img = go.AddComponent<Image>();
            img.sprite = SpriteHelper.GetOrCreateWhiteSprite();
            img.color = col;

            var btn = go.AddComponent<Button>();
            btn.targetGraphic = img;
            btn.onClick.AddListener(onClick);
            SkillTuningSliderFactory.CreateText(go.transform, "Txt", label, 12, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, Color.white);
        }
    }
}
