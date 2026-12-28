using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Skills;
using HappyShoot.View.UI.Core;
using HappyShoot.View.Utils;

namespace HappyShoot.View.UI
{
    /// <summary>
    /// Data-driven per-class starting skill selector (Warrior 3 / Ranger 3 / Wizard 4)
    /// using TextMeshProUGUI, crisp sprite icons, and pooled buttons (Zero-Blur 9-Slice).
    /// </summary>
    public class StartSkillSelectorView : MonoBehaviour
    {
        private const string WizardPrefsKey = "WizardSelectedStartSkill";
        private const string WarriorPrefsKey = "WarriorSelectedStartSkill";
        private const string RangerPrefsKey = "RangerSelectedStartSkill";
        private const int MaxButtonSlots = 4;

        public readonly struct SkillOption
        {
            public readonly string Id;
            public readonly string Name;
            public readonly string IconKey;
            public readonly string ShortDesc;
            public readonly string StatSummary;

            public SkillOption(string id, string name, string iconKey, string shortDesc, string statSummary)
            {
                Id = id;
                Name = name;
                IconKey = iconKey;
                ShortDesc = shortDesc;
                StatSummary = statSummary;
            }
        }

        private static readonly SkillOption[] WarriorSkills =
        {
            new SkillOption(SkillIds.Slash, "대검 베기", UiIconRichText.Sword,
                "전방 넓은 부채꼴 궤적으로 적을 가르는 기본 대검 물리 베기",
                "사거리 2.8 | 쿨다운 1.2s | 위력 35 (전방 광역)"),
            new SkillOption(SkillIds.GroundStomp, "지면 강타", UiIconRichText.Shield,
                "전방 지면을 내려쳐 연쇄 지진 충격파로 다수의 적을 타격",
                "사거리 5.2 | 쿨다운 2.0s | 위력 34 (직선 충격파)"),
            new SkillOption(SkillIds.Whirlwind, "휠윈드", UiIconRichText.Sword,
                "플레이어 주변 360도 전방위 회전 검기로 근접 적을 일소",
                "사거리 3.8 | 쿨다운 1.8s | 위력 30 (360도 회전)")
        };

        private static readonly SkillOption[] RangerSkills =
        {
            new SkillOption(SkillIds.Bow, "관통 화살", UiIconRichText.Bow,
                "고속 화살을 발사해 화면 끝까지 적을 무한 관통하는 정밀 사격",
                "사거리 12.0 | 쿨다운 0.72s | 위력 29 (무한 관통)"),
            new SkillOption(SkillIds.Glaive, "글레이브", UiIconRichText.Crit,
                "회전 풍인을 던져 관통 후 되돌아오며 왕복 2중 타격",
                "사거리 8.5 | 쿨다운 1.85s | 위력 32 (왕복 2타)"),
            new SkillOption(SkillIds.ArrowRain, "화살비", UiIconRichText.Star,
                "지정 구역 상공에 22발의 화살 세례를 쏟아붓는 광역 폭격",
                "사거리 8.0 | 쿨다운 2.9s | 위력 22x22 (광역 폭격)")
        };

        private static readonly SkillOption[] WizardSkills =
        {
            new SkillOption(SkillIds.Fireball, "화염구", UiIconRichText.Fire,
                "목표 지점에 고속 화염 혜성을 발사하여 강력한 폭발 + 화상 피해",
                "사거리 9.0 | 쿨다운 1.2s | 위력 35 (화염 폭발)"),
            new SkillOption(SkillIds.Blizzard, "블리자드", UiIconRichText.Ice,
                "목표 위치에 혹한의 눈보라를 소환하여 지속 범위 피해와 오한 감속",
                "사거리 8.0 | 쿨다운 3.0s | 위력 18/틱 (광역 눈보라)"),
            new SkillOption(SkillIds.FrostNova, "서리 폭발", UiIconRichText.Ice,
                "주변 적을 즉시 얼어붙게 만드는 근거리 빙결 파동 폭발",
                "사거리 4.0 | 쿨다운 2.5s | 위력 25 (즉발 빙결)"),
            new SkillOption(SkillIds.ChainLightning, "연쇄 번개", UiIconRichText.Lightning,
                "적에게 번갯불을 쏘아 주변 최대 4마리까지 순차 전이 감전",
                "사거리 8.0 | 쿨다운 1.5s | 위력 28 (4체 연쇄)")
        };

        private CharacterClassType _activeClass = CharacterClassType.Wizard;
        private string _selectedSkillId = SkillIds.Fireball;
        public CharacterClassType ActiveClass => _activeClass;
        public string SelectedSkillId => _selectedSkillId;
        public int VisibleOptionCount => GetOptionsForClass(_activeClass).Length;
        public event Action<string> OnStartSkillChanged;
        public event Action<string> OnSkillSelected;

        private readonly List<GameObject> _buttonRoots = new List<GameObject>(MaxButtonSlots);
        private readonly List<RectTransform> _buttonRects = new List<RectTransform>(MaxButtonSlots);
        private readonly List<Image> _buttonBgImages = new List<Image>(MaxButtonSlots);
        private readonly List<Outline> _buttonOutlines = new List<Outline>(MaxButtonSlots);
        private readonly List<Image> _buttonIcons = new List<Image>(MaxButtonSlots);
        private readonly List<TMP_Text> _buttonLabels = new List<TMP_Text>(MaxButtonSlots);
        private readonly string[] _slotSkillIds = new string[MaxButtonSlots];

        private TMP_Text _headerTitleText;
        private TMP_Text _descTitleText;
        private TMP_Text _descBodyText;
        private TMP_Text _descStatText;

        public static SkillOption[] GetOptionsForClass(CharacterClassType heroClass) => heroClass switch
        {
            CharacterClassType.Warrior => WarriorSkills,
            CharacterClassType.Ranger => RangerSkills,
            _ => WizardSkills
        };

        public static string GetPrefsKeyForClass(CharacterClassType heroClass) => heroClass switch
        {
            CharacterClassType.Warrior => WarriorPrefsKey,
            CharacterClassType.Ranger => RangerPrefsKey,
            _ => WizardPrefsKey
        };

        public void Initialize(Transform parent, Vector2 anchoredPosition)
        {
            _activeClass = CharacterClassType.Wizard;
            _selectedSkillId = PlayerPrefs.GetString(WizardPrefsKey, SkillIds.Fireball);
            EnsureValidSelection();

            var containerGo = new GameObject("StartSkillSelector", typeof(RectTransform));
            containerGo.transform.SetParent(parent, false);
            var rt = containerGo.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 1f);
            rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = anchoredPosition;
            rt.sizeDelta = new Vector2(540f, 175f);

            _headerTitleText = UiTextFactory.Create(
                containerGo.transform, "Title", UiIconRichText.WithIcon(UiIconRichText.Gem, "시작 기본 스킬 선택"), 15f,
                TextAlignmentOptions.Center, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, 0f), new Vector2(520f, 24f), new Color(1f, 0.85f, 0.4f, 1f));

            var buttonRowGo = new GameObject("ButtonRow", typeof(RectTransform));
            buttonRowGo.transform.SetParent(containerGo.transform, false);
            var rowRt = buttonRowGo.GetComponent<RectTransform>();
            rowRt.anchorMin = new Vector2(0.5f, 1f);
            rowRt.anchorMax = new Vector2(0.5f, 1f);
            rowRt.pivot = new Vector2(0.5f, 1f);
            rowRt.anchoredPosition = new Vector2(0f, -26f);
            rowRt.sizeDelta = new Vector2(540f, 54f);

            for (int i = 0; i < MaxButtonSlots; i++)
            {
                int slotIndex = i;
                var btnGo = new GameObject($"BtnSkillSlot_{i}", typeof(RectTransform));
                btnGo.transform.SetParent(buttonRowGo.transform, false);
                var btnRt = btnGo.GetComponent<RectTransform>();
                btnRt.anchorMin = new Vector2(0.5f, 0.5f);
                btnRt.anchorMax = new Vector2(0.5f, 0.5f);
                btnRt.pivot = new Vector2(0.5f, 0.5f);

                var bgImg = btnGo.AddComponent<Image>();
                HubUiSkinHelper.ApplySliced(bgImg, HubUiSkinHelper.CrystalPillButton, new Color(0.16f, 0.18f, 0.28f, 0.94f));
                var outline = btnGo.AddComponent<Outline>();
                outline.effectDistance = new Vector2(1.5f, -1.5f);
                outline.enabled = false;

                var btn = btnGo.AddComponent<Button>();
                btn.targetGraphic = bgImg;
                btn.onClick.AddListener(() =>
                {
                    if (!string.IsNullOrEmpty(_slotSkillIds[slotIndex]))
                    {
                        SelectSkill(_slotSkillIds[slotIndex]);
                    }
                });

                var iconGo = new GameObject("Icon", typeof(RectTransform));
                iconGo.transform.SetParent(btnGo.transform, false);
                var iconRt = iconGo.GetComponent<RectTransform>();
                iconRt.anchorMin = new Vector2(0f, 0.5f);
                iconRt.anchorMax = new Vector2(0f, 0.5f);
                iconRt.pivot = new Vector2(0f, 0.5f);
                iconRt.anchoredPosition = new Vector2(6f, 0f);
                iconRt.sizeDelta = new Vector2(32f, 32f);
                var iconImg = iconGo.AddComponent<Image>();
                iconImg.preserveAspect = true;
                iconImg.raycastTarget = false;

                var lbl = UiTextFactory.Create(
                    btnGo.transform, "Label", "", 13f, TextAlignmentOptions.MidlineLeft,
                    new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0.5f, 0.5f),
                    new Vector2(21f, 0f), new Vector2(-40f, 0f), Color.white);

                _buttonRoots.Add(btnGo);
                _buttonRects.Add(btnRt);
                _buttonBgImages.Add(bgImg);
                _buttonOutlines.Add(outline);
                _buttonIcons.Add(iconImg);
                _buttonLabels.Add(lbl);
            }

            var descBoxGo = new GameObject("DescBox", typeof(RectTransform));
            descBoxGo.transform.SetParent(containerGo.transform, false);
            var descRt = descBoxGo.GetComponent<RectTransform>();
            descRt.anchorMin = new Vector2(0.5f, 1f);
            descRt.anchorMax = new Vector2(0.5f, 1f);
            descRt.pivot = new Vector2(0.5f, 1f);
            descRt.anchoredPosition = new Vector2(0f, -86f);
            descRt.sizeDelta = new Vector2(520f, 84f);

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

            ApplyClassButtons();
            RefreshVisuals();
        }

        public void SetActiveHeroClass(CharacterClassType heroClass, string selectedSkillId = null)
        {
            _activeClass = heroClass;
            if (!string.IsNullOrEmpty(selectedSkillId) && HeroClassCatalog.IsValidStartSkillForClass(heroClass, selectedSkillId))
            {
                _selectedSkillId = selectedSkillId;
            }
            else
            {
                string defaultId = HeroClassCatalog.Get(heroClass).DefaultStartSkillId;
                _selectedSkillId = PlayerPrefs.GetString(GetPrefsKeyForClass(heroClass), defaultId);
            }

            EnsureValidSelection();
            ApplyClassButtons();
            RefreshVisuals();
        }

        public void SetSelectedSkill(string skillId) => SyncSelectedSkill(skillId);

        public void SyncSelectedSkill(string skillId)
        {
            if (string.IsNullOrEmpty(skillId)) return;
            _selectedSkillId = skillId;
            EnsureValidSelection();
            RefreshVisuals();
        }

        public void SelectSkill(string skillId)
        {
            if (string.IsNullOrEmpty(skillId) || !HeroClassCatalog.IsValidStartSkillForClass(_activeClass, skillId)) return;
            if (_selectedSkillId == skillId) return;

            _selectedSkillId = skillId;
            PlayerPrefs.SetString(GetPrefsKeyForClass(_activeClass), _selectedSkillId);
            PlayerPrefs.Save();

            RefreshVisuals();
            OnStartSkillChanged?.Invoke(_selectedSkillId);
            OnSkillSelected?.Invoke(_selectedSkillId);
        }

        private void EnsureValidSelection()
        {
            var options = GetOptionsForClass(_activeClass);
            for (int i = 0; i < options.Length; i++)
            {
                if (options[i].Id == _selectedSkillId) return;
            }
            _selectedSkillId = options[0].Id;
        }

        private void ApplyClassButtons()
        {
            if (_buttonRoots.Count == 0) return;
            var options = GetOptionsForClass(_activeClass);
            int count = options.Length;

            if (_headerTitleText != null)
            {
                string classLabel = _activeClass switch
                {
                    CharacterClassType.Warrior => "전사 시작 무기 선택",
                    CharacterClassType.Ranger => "궁수 시작 무기 선택",
                    _ => "마법사 시작 마법 선택"
                };
                _headerTitleText.text = UiIconRichText.WithIcon(UiIconRichText.Gem, classLabel);
            }

            float btnWidth = count >= 4 ? 124f : 162f;
            float btnGap = 8f;
            float totalW = count * btnWidth + (count - 1) * btnGap;
            float startX = -totalW * 0.5f + btnWidth * 0.5f;

            for (int i = 0; i < MaxButtonSlots; i++)
            {
                bool active = i < count;
                _buttonRoots[i].SetActive(active);
                if (!active)
                {
                    _slotSkillIds[i] = null;
                    continue;
                }

                var opt = options[i];
                _slotSkillIds[i] = opt.Id;
                _buttonRoots[i].name = $"BtnSkill_{opt.Id}";
                _buttonRects[i].anchoredPosition = new Vector2(startX + i * (btnWidth + btnGap), 0f);
                _buttonRects[i].sizeDelta = new Vector2(btnWidth, 48f);
                _buttonIcons[i].sprite = RewardIconHelper.GetOrCreateRewardIcon(opt.Id, 80);
                _buttonLabels[i].text = opt.Name;
            }
        }

        private void RefreshVisuals()
        {
            var options = GetOptionsForClass(_activeClass);
            for (int i = 0; i < options.Length; i++)
            {
                var opt = options[i];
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
