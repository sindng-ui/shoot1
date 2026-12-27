using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using HappyShoot.View.UI.Core;
using HappyShoot.View.Utils;

namespace HappyShoot.View.UI
{
    /// <summary>
    /// Wizard starting magic skill selector using TextMeshProUGUI and crisp sprite icons.
    /// </summary>
    public class StartSkillSelectorView : MonoBehaviour
    {
        private const string PrefsKey = "WizardSelectedStartSkill";

        public struct SkillOption
        {
            public string Id;
            public string Name;
            public string IconKey;
            public string ShortDesc;
            public string StatSummary;

            public SkillOption(string id, string name, string iconKey, string shortDesc, string statSummary)
            {
                Id = id;
                Name = name;
                IconKey = iconKey;
                ShortDesc = shortDesc;
                StatSummary = statSummary;
            }
        }

        private static readonly SkillOption[] AvailableSkills = new[]
        {
            new SkillOption("fireball", "화염구", UiIconRichText.Fire,
                "목표 지점에 고속 화염 혜성을 발사하여 강력한 폭발 피해",
                "사거리 9.0 | 쿨다운 1.2s | 위력 35 (광역 폭발)"),
            new SkillOption("blizzard", "블리자드", UiIconRichText.Ice,
                "목표 위치에 혹한의 눈보라를 소환하여 지속 범위 피해와 동결 감속",
                "사거리 8.0 | 쿨다운 3.0s | 위력 18/틱 (광역 동결 눈보라)"),
            new SkillOption("chain_lightning", "연쇄 번개", UiIconRichText.Lightning,
                "적에게 번갯불을 쏘아 주변 최대 4마리까지 순차 전이 감전",
                "사거리 8.0 | 쿨다운 1.5s | 위력 28 (4체 연쇄)")
        };

        private string _selectedSkillId = "fireball";
        public string SelectedSkillId => _selectedSkillId;
        public event Action<string> OnStartSkillChanged;

        private readonly List<Image> _buttonBgImages = new List<Image>(3);
        private readonly List<Outline> _buttonOutlines = new List<Outline>(3);
        private TMP_Text _descTitleText;
        private TMP_Text _descBodyText;
        private TMP_Text _descStatText;

        public void Initialize(Transform parent, Vector2 anchoredPosition)
        {
            _selectedSkillId = PlayerPrefs.GetString(PrefsKey, "fireball");
            EnsureValidSelection();

            var containerGo = new GameObject("StartSkillSelector", typeof(RectTransform));
            containerGo.transform.SetParent(parent, false);
            var rt = containerGo.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 1f);
            rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = anchoredPosition;
            rt.sizeDelta = new Vector2(380f, 175f);

            UiTextFactory.Create(
                containerGo.transform, "Title", UiIconRichText.WithIcon(UiIconRichText.Gem, "시작 기본 마법 선택"), 15f,
                TextAlignmentOptions.Center, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, 0f), new Vector2(360f, 24f), new Color(1f, 0.85f, 0.4f, 1f));

            var buttonRowGo = new GameObject("ButtonRow", typeof(RectTransform));
            buttonRowGo.transform.SetParent(containerGo.transform, false);
            var rowRt = buttonRowGo.GetComponent<RectTransform>();
            rowRt.anchorMin = new Vector2(0.5f, 1f);
            rowRt.anchorMax = new Vector2(0.5f, 1f);
            rowRt.pivot = new Vector2(0.5f, 1f);
            rowRt.anchoredPosition = new Vector2(0f, -26f);
            rowRt.sizeDelta = new Vector2(360f, 54f);

            float btnWidth = 114f;
            float btnGap = 8f;
            float startX = -(btnWidth + btnGap);

            for (int i = 0; i < AvailableSkills.Length; i++)
            {
                var opt = AvailableSkills[i];
                float posX = startX + (i * (btnWidth + btnGap));

                var btnGo = new GameObject($"BtnSkill_{opt.Id}", typeof(RectTransform));
                btnGo.transform.SetParent(buttonRowGo.transform, false);
                var btnRt = btnGo.GetComponent<RectTransform>();
                btnRt.anchorMin = new Vector2(0.5f, 0.5f);
                btnRt.anchorMax = new Vector2(0.5f, 0.5f);
                btnRt.pivot = new Vector2(0.5f, 0.5f);
                btnRt.anchoredPosition = new Vector2(posX, 0f);
                btnRt.sizeDelta = new Vector2(btnWidth, 50f);

                var bgImg = btnGo.AddComponent<Image>();
                HubUiSkinHelper.ApplySliced(bgImg, HubUiSkinHelper.CrystalPillButton, new Color(0.16f, 0.18f, 0.28f, 0.94f));
                var outline = btnGo.AddComponent<Outline>();
                outline.effectDistance = new Vector2(1.5f, -1.5f);
                outline.enabled = false;

                _buttonBgImages.Add(bgImg);
                _buttonOutlines.Add(outline);

                var btn = btnGo.AddComponent<Button>();
                btn.targetGraphic = bgImg;
                btn.onClick.AddListener(() => SelectSkill(opt.Id));

                var iconGo = new GameObject("Icon", typeof(RectTransform));
                iconGo.transform.SetParent(btnGo.transform, false);
                var iconRt = iconGo.GetComponent<RectTransform>();
                iconRt.anchorMin = new Vector2(0f, 0.5f);
                iconRt.anchorMax = new Vector2(0f, 0.5f);
                iconRt.pivot = new Vector2(0f, 0.5f);
                iconRt.anchoredPosition = new Vector2(6f, 0f);
                iconRt.sizeDelta = new Vector2(36f, 36f);
                var iconImg = iconGo.AddComponent<Image>();
                iconImg.sprite = RewardIconHelper.GetOrCreateRewardIcon(opt.Id, 80);
                iconImg.preserveAspect = true;
                iconImg.raycastTarget = false;

                UiTextFactory.Create(
                    btnGo.transform, "Label", opt.Name, 14f, TextAlignmentOptions.MidlineLeft,
                    new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0.5f, 0.5f),
                    new Vector2(24f, 0f), new Vector2(-46f, 0f), Color.white);
            }

            var descBoxGo = new GameObject("DescBox", typeof(RectTransform));
            descBoxGo.transform.SetParent(containerGo.transform, false);
            var descRt = descBoxGo.GetComponent<RectTransform>();
            descRt.anchorMin = new Vector2(0.5f, 1f);
            descRt.anchorMax = new Vector2(0.5f, 1f);
            descRt.pivot = new Vector2(0.5f, 1f);
            descRt.anchoredPosition = new Vector2(0f, -86f);
            descRt.sizeDelta = new Vector2(360f, 84f);

            var descBg = descBoxGo.AddComponent<Image>();
            FantasyUiSkinHelper.ApplySlicedFrame(descBg, FantasyUiSkinHelper.PanelSlate, new Color(0.12f, 0.14f, 0.22f, 0.94f));

            _descTitleText = UiTextFactory.Create(
                descBoxGo.transform, "DescTitle", "", 14f, TextAlignmentOptions.MidlineLeft,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f),
                new Vector2(10f, -6f), new Vector2(-20f, 22f), new Color(1f, 0.9f, 0.4f, 1f));

            _descBodyText = UiTextFactory.Create(
                descBoxGo.transform, "DescBody", "", 12f, TextAlignmentOptions.TopLeft,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f),
                new Vector2(10f, -30f), new Vector2(-20f, 32f), new Color(0.9f, 0.93f, 0.98f, 0.95f), FontStyles.Normal);

            _descStatText = UiTextFactory.Create(
                descBoxGo.transform, "DescStat", "", 11f, TextAlignmentOptions.BottomLeft,
                new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 0f),
                new Vector2(10f, 6f), new Vector2(-20f, 18f), new Color(0.6f, 0.85f, 1f, 0.9f), FontStyles.Normal);

            RefreshVisuals();
        }

        public void SyncSelectedSkill(string skillId)
        {
            if (string.IsNullOrEmpty(skillId)) return;
            _selectedSkillId = skillId;
            EnsureValidSelection();
            RefreshVisuals();
        }

        public void SelectSkill(string skillId)
        {
            if (_selectedSkillId == skillId) return;

            _selectedSkillId = skillId;
            PlayerPrefs.SetString(PrefsKey, _selectedSkillId);
            PlayerPrefs.Save();

            RefreshVisuals();
            OnStartSkillChanged?.Invoke(_selectedSkillId);
        }

        private void EnsureValidSelection()
        {
            for (int i = 0; i < AvailableSkills.Length; i++)
            {
                if (AvailableSkills[i].Id == _selectedSkillId) return;
            }
            _selectedSkillId = "fireball";
        }

        private void RefreshVisuals()
        {
            for (int i = 0; i < AvailableSkills.Length; i++)
            {
                var opt = AvailableSkills[i];
                bool isSelected = opt.Id == _selectedSkillId;

                if (i < _buttonBgImages.Count)
                {
                    _buttonBgImages[i].color = isSelected
                        ? new Color(0.46f, 0.28f, 0.78f, 1.0f)
                        : new Color(0.16f, 0.18f, 0.28f, 0.90f);
                }

                if (i < _buttonOutlines.Count)
                {
                    _buttonOutlines[i].enabled = isSelected;
                    _buttonOutlines[i].effectColor = isSelected ? new Color(1.0f, 0.85f, 0.35f, 1.0f) : Color.clear;
                }

                if (isSelected)
                {
                    if (_descTitleText != null) _descTitleText.text = UiIconRichText.WithIcon(opt.IconKey, opt.Name);
                    if (_descBodyText != null) _descBodyText.text = opt.ShortDesc;
                    if (_descStatText != null) _descStatText.text = opt.StatSummary;
                }
            }
        }
    }
}
