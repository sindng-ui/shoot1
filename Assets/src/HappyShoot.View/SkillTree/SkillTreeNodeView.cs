using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using HappyShoot.Domain.Progression;
using HappyShoot.View.UI.Core;

namespace HappyShoot.View.SkillTree
{
    /// <summary>
    /// Interactive skill tree node using TextMeshProUGUI and crisp sprite icons.
    /// </summary>
    public class SkillTreeNodeView : MonoBehaviour
    {
        public SkillTreeNodeDef Def { get; private set; }

        private Image _frameImg;
        private Image _iconImg;
        private TMP_Text _levelText;
        private Button _btn;
        private Action<SkillTreeNodeDef> _onClick;

        public RectTransform RectTransform => (RectTransform)transform;

        public void Initialize(SkillTreeNodeDef def, Action<SkillTreeNodeDef> onClick)
        {
            Def = def;
            _onClick = onClick;
            BuildUi();
        }

        private void BuildUi()
        {
            var rt = gameObject.AddComponent<RectTransform>();
            rt.sizeDelta = new Vector2(68, 68);

            _frameImg = gameObject.AddComponent<Image>();
            _frameImg.type = Image.Type.Simple;

            var iconGo = new GameObject("Icon", typeof(RectTransform));
            iconGo.transform.SetParent(transform, false);
            var iconRt = iconGo.GetComponent<RectTransform>();
            iconRt.sizeDelta = new Vector2(36, 36);
            iconRt.anchoredPosition = new Vector2(0, 7);
            _iconImg = iconGo.AddComponent<Image>();
            _iconImg.sprite = SkillTreeSpriteHelper.GetBranchIcon(Def.Branch);
            _iconImg.raycastTarget = false;

            _levelText = UiTextFactory.CreateCentered(
                transform, "LevelText", "", 12f, new Vector2(0f, -22f), new Vector2(68f, 18f), Color.white);

            _btn = gameObject.AddComponent<Button>();
            _btn.transition = Selectable.Transition.ColorTint;
            _btn.onClick.AddListener(() => _onClick?.Invoke(Def));
        }

        public void RefreshState(int currentLevel, bool canUnlock, bool isBlocked)
        {
            bool isUnlocked = currentLevel >= Def.MaxLevel;
            _frameImg.sprite = SkillTreeSpriteHelper.GetNodeFrame(isUnlocked, canUnlock, isBlocked);

            if (isUnlocked)
            {
                _levelText.text = UiIconRichText.WithIcon(UiIconRichText.Check, "해금");
                _levelText.color = new Color(0.4f, 1.0f, 0.5f);
                _btn.interactable = true;
            }
            else if (isBlocked)
            {
                _levelText.text = UiIconRichText.WithIcon(UiIconRichText.Cross, "잠김");
                _levelText.color = new Color(1.0f, 0.4f, 0.4f);
                _btn.interactable = true;
            }
            else if (canUnlock)
            {
                _levelText.text = $"{Def.GoldCost}G";
                _levelText.color = new Color(1.0f, 0.9f, 0.3f);
                _btn.interactable = true;
            }
            else
            {
                _levelText.text = $"{Def.GoldCost}G";
                _levelText.color = new Color(0.6f, 0.6f, 0.65f);
                _btn.interactable = true;
            }
        }
    }
}
