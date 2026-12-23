using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using HappyShoot.Domain.LevelDesign;
using HappyShoot.Domain.Save;
using HappyShoot.View.UI.Core;
using HappyShoot.View.Utils;

namespace HappyShoot.View.Hub
{
    /// <summary>
    /// Compact Zero-Blur Ascension (Calamity Contract 0..10) selector row embedded inside HubPortalGateUiView.
    /// Extracted to keep HubPortalGateUiView strictly under 500 lines.
    /// </summary>
    internal sealed class HubAscensionSectionBuilder
    {
        private UnifiedSaveManager _saveManager;
        private TMP_Text _tierTitleText;
        private TMP_Text _tierSummaryText;
        private Button _minusBtn;
        private Button _plusBtn;
        private int _selectedTier;

        public int SelectedTier => _selectedTier;

        public void Build(Transform parent, UnifiedSaveManager saveManager, Func<bool> isDevModeFunc)
        {
            _saveManager = saveManager;
            _selectedTier = saveManager != null ? saveManager.Data.SelectedAscensionTier : 0;

            var rowGo = new GameObject("AscensionContractRow", typeof(RectTransform));
            rowGo.transform.SetParent(parent, false);
            var rt = rowGo.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0f);
            rt.anchoredPosition = new Vector2(0f, 162f);
            rt.sizeDelta = new Vector2(890f, 58f);

            var bg = rowGo.AddComponent<Image>();
            bg.sprite = SpriteHelper.GetOrCreateWhiteSprite();
            bg.color = new Color(0.14f, 0.08f, 0.20f, 0.94f);
            var ol = rowGo.AddComponent<Outline>();
            ol.effectColor = new Color(0.95f, 0.42f, 0.32f, 0.75f);
            ol.effectDistance = new Vector2(1.5f, -1.5f);

            _minusBtn = CreateStepButton(rowGo.transform, "BtnAscMinus", new Vector2(20f, 0f), "-", () => StepTier(-1, isDevModeFunc));
            _plusBtn = CreateStepButton(rowGo.transform, "BtnAscPlus", new Vector2(830f, 0f), "+", () => StepTier(1, isDevModeFunc));

            _tierTitleText = UiTextFactory.Create(
                rowGo.transform, "AscTitle", string.Empty, 15.5f, TextAlignmentOptions.Center,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -6f), new Vector2(-130f, 24f),
                new Color(1.0f, 0.85f, 0.35f, 1f), FontStyles.Bold, withOutline: false);
            _tierTitleText.raycastTarget = false;

            _tierSummaryText = UiTextFactory.Create(
                rowGo.transform, "AscSummary", string.Empty, 12.5f, TextAlignmentOptions.Center,
                new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 6f), new Vector2(-130f, 22f),
                new Color(0.90f, 0.86f, 0.96f, 1f), FontStyles.Normal, withOutline: false);
            _tierSummaryText.raycastTarget = false;

            Refresh(isDevModeFunc != null && isDevModeFunc());
        }

        public void Refresh(bool isDevMode)
        {
            int maxAllowed = isDevMode
                ? AscensionContract.MaxTier
                : (_saveManager != null ? _saveManager.Data.HighestAscensionUnlocked : 0);

            _selectedTier = Math.Clamp(_selectedTier, 0, maxAllowed);

            if (_tierTitleText != null)
            {
                string skull = UiIconRichText.Tag(UiIconRichText.Skull);
                _tierTitleText.text = $"{skull} {AscensionContract.GetTierTitle(_selectedTier)} (해금: {maxAllowed}/{AscensionContract.MaxTier})";
            }
            if (_tierSummaryText != null)
            {
                string lockHint = maxAllowed == 0 ? " · Act 1 클리어 시 재앙 1단계 해금" : string.Empty;
                _tierSummaryText.text = AscensionContract.GetTierSummary(_selectedTier) + lockHint;
            }
            if (_minusBtn != null) _minusBtn.interactable = _selectedTier > 0;
            if (_plusBtn != null) _plusBtn.interactable = _selectedTier < maxAllowed;
        }

        private void StepTier(int delta, Func<bool> isDevModeFunc)
        {
            bool dev = isDevModeFunc != null && isDevModeFunc();
            int maxAllowed = dev
                ? AscensionContract.MaxTier
                : (_saveManager != null ? _saveManager.Data.HighestAscensionUnlocked : 0);

            _selectedTier = Math.Clamp(_selectedTier + delta, 0, maxAllowed);
            if (_saveManager != null && !dev)
            {
                _saveManager.SetSelectedAscensionTier(_selectedTier);
            }
            else if (_saveManager != null)
            {
                _saveManager.Data.SelectedAscensionTier = _selectedTier;
            }
            Refresh(dev);
        }

        private static Button CreateStepButton(Transform parent, string name, Vector2 pos, string label, Action onClick)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = new Vector2(40f, 38f);
            var img = go.AddComponent<Image>();
            img.sprite = SpriteHelper.GetOrCreateWhiteSprite();
            img.color = new Color(0.35f, 0.20f, 0.48f, 0.96f);
            var btn = go.AddComponent<Button>();
            btn.targetGraphic = img;
            btn.onClick.AddListener(() => onClick?.Invoke());
            UiTextFactory.CreateStretch(go.transform, "Lbl", label, 20f, Color.white).raycastTarget = false;
            return btn;
        }
    }
}
