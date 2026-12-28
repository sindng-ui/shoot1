using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using HappyShoot.Domain.Entities;
using HappyShoot.View.Utils;

namespace HappyShoot.View.UI
{
    public readonly struct MonsterTuningTabSpec
    {
        public readonly string Label;
        public readonly MonsterType Type;
        public readonly int LegacyIndex;
        public readonly bool IsBoss;
        public readonly bool IsVoidCore;

        public bool IsLegacyAct1Tab => LegacyIndex >= 0;

        public MonsterTuningTabSpec(string label, MonsterType type, int legacyIndex = -1, bool isBoss = false, bool isVoidCore = false)
        {
            Label = label;
            Type = type;
            LegacyIndex = legacyIndex;
            IsBoss = isBoss;
            IsVoidCore = isVoidCore;
        }
    }

    /// <summary>
    /// Zero-Blur 3-page Act selector & monster sub-tab controller for Combat Sandbox UI.
    /// Covers all 29 MonsterType species + VoidCore across Page 0 (Act 1 Core), Page 1 (Act 1 P3 & Act 2),
    /// and Page 2 (Act 3 Volcano & Act 4 Void Citadel) within the existing header band (zero overlap).
    /// </summary>
    public sealed class SkillTuningMonsterTabController
    {
        public static readonly string[] PageLabels =
        {
            "Act 1 기본 (11)",
            "Act1후반·Act2 (11)",
            "Act 3~4 (8)"
        };

        public static readonly MonsterTuningTabSpec[][] Pages =
        {
            // Page 0: Legacy Act 1 (indices 0..10 identical to historical SkillTuningUiBuilder)
            new[]
            {
                new MonsterTuningTabSpec("슬라임", MonsterType.Slime, legacyIndex: 0),
                new MonsterTuningTabSpec("박쥐", MonsterType.Bat, legacyIndex: 1),
                new MonsterTuningTabSpec("해골", MonsterType.Skeleton, legacyIndex: 2),
                new MonsterTuningTabSpec("골렘", MonsterType.Golem, legacyIndex: 3),
                new MonsterTuningTabSpec("화염임프", MonsterType.FireImp, legacyIndex: 4),
                new MonsterTuningTabSpec("독거미", MonsterType.ToxicSpider, legacyIndex: 5),
                new MonsterTuningTabSpec("흑기사", MonsterType.DarkKnight, legacyIndex: 6),
                new MonsterTuningTabSpec("👹 고블린 킹 (1)", MonsterType.Boss, legacyIndex: 7, isBoss: true),
                new MonsterTuningTabSpec("🐉 드래곤 핀드 (2)", MonsterType.Boss2, legacyIndex: 8, isBoss: true),
                new MonsterTuningTabSpec("💀 아크리치 (3)", MonsterType.Boss3, legacyIndex: 9, isBoss: true),
                new MonsterTuningTabSpec("🔮 차원의 핵", MonsterType.Boss, legacyIndex: 10, isBoss: true, isVoidCore: true)
            },
            // Page 1: Act 1 Phase 3 (4) + Act 2 Siege/Pursuit (5) + Act 2 Bosses (2)
            new[]
            {
                new MonsterTuningTabSpec("망령", MonsterType.Wraith),
                new MonsterTuningTabSpec("네크로", MonsterType.Necromancer),
                new MonsterTuningTabSpec("어보미", MonsterType.Abomination),
                new MonsterTuningTabSpec("리퍼", MonsterType.Reaper),
                new MonsterTuningTabSpec("공성골렘", MonsterType.BatteringRamGolem),
                new MonsterTuningTabSpec("폭탄고블린", MonsterType.BomberGoblin),
                new MonsterTuningTabSpec("방패병", MonsterType.IroncladPhalanx),
                new MonsterTuningTabSpec("해골박격포", MonsterType.BoneMortar),
                new MonsterTuningTabSpec("추격가고일", MonsterType.PursuitGargoyle),
                new MonsterTuningTabSpec("🛡️ 드레드 저거넛", MonsterType.BossDreadJuggernaut, isBoss: true),
                new MonsterTuningTabSpec("🪓 발타자르", MonsterType.BossBerserkBalthazar, isBoss: true)
            },
            // Page 2: Act 3 Volcano (4) + Act 4 Void Citadel (4)
            new[]
            {
                new MonsterTuningTabSpec("마그마슬라임", MonsterType.MagmaSlime),
                new MonsterTuningTabSpec("흑요석골렘", MonsterType.ObsidianGolem),
                new MonsterTuningTabSpec("잿빛와이번", MonsterType.CinderWyvern),
                new MonsterTuningTabSpec("공허추적자", MonsterType.VoidStalker),
                new MonsterTuningTabSpec("균열술사", MonsterType.RiftWeaver),
                new MonsterTuningTabSpec("심연기사", MonsterType.AbyssalKnight),
                new MonsterTuningTabSpec("🌋 화산군주 이그니스", MonsterType.BossIgnisLord, isBoss: true),
                new MonsterTuningTabSpec("🌌 공허황제 오블리비온", MonsterType.BossOblivionEmperor, isBoss: true)
            }
        };

        private readonly List<Image> _pageBtnImgs = new List<Image>(3);
        private readonly List<Image>[] _itemImgsByPage;
        private readonly Action _onSelectionChanged;

        private bool _isVisible;
        private int _currentPage;
        private int _currentItemIndex;

        public int PageCount => Pages.Length;
        public int CurrentPage => _currentPage;
        public MonsterTuningTabSpec CurrentSpec => Pages[_currentPage][_currentItemIndex];
        public bool IsLegacyAct1Tab => CurrentSpec.IsLegacyAct1Tab;
        public int SelectedLegacyIndex => CurrentSpec.LegacyIndex;
        public MonsterType SelectedOverrideType => CurrentSpec.Type;

        private SkillTuningMonsterTabController(Transform contentBox, Action onSelectionChanged)
        {
            _onSelectionChanged = onSelectionChanged;
            _itemImgsByPage = new List<Image>[Pages.Length];
            BuildPageSelectorBar(contentBox);
            for (int p = 0; p < Pages.Length; p++)
            {
                _itemImgsByPage[p] = BuildPageItemButtons(contentBox, p, Pages[p]);
            }
            UpdateVisualHighlights();
            SetVisible(false);
        }

        public static SkillTuningMonsterTabController Create(Transform contentBox, Action onSelectionChanged)
        {
            return new SkillTuningMonsterTabController(contentBox, onSelectionChanged);
        }

        public void SetVisible(bool visible)
        {
            _isVisible = visible;
            for (int i = 0; i < _pageBtnImgs.Count; i++)
            {
                if (_pageBtnImgs[i] != null) _pageBtnImgs[i].gameObject.SetActive(visible);
            }
            for (int p = 0; p < _itemImgsByPage.Length; p++)
            {
                bool showPage = visible && p == _currentPage;
                var list = _itemImgsByPage[p];
                for (int i = 0; i < list.Count; i++)
                {
                    if (list[i] != null) list[i].gameObject.SetActive(showPage);
                }
            }
        }

        public void SelectPage(int pageIndex)
        {
            if (pageIndex < 0 || pageIndex >= Pages.Length) return;
            _currentPage = pageIndex;
            _currentItemIndex = 0;
            UpdateVisualHighlights();
            SetVisible(_isVisible);
            _onSelectionChanged?.Invoke();
        }

        public void SelectItem(int pageIndex, int itemIndex)
        {
            if (pageIndex < 0 || pageIndex >= Pages.Length) return;
            if (itemIndex < 0 || itemIndex >= Pages[pageIndex].Length) return;
            _currentPage = pageIndex;
            _currentItemIndex = itemIndex;
            UpdateVisualHighlights();
            SetVisible(_isVisible);
            _onSelectionChanged?.Invoke();
        }

        private void BuildPageSelectorBar(Transform contentBox)
        {
            const float y = -151f;
            const float btnWidth = 148f;
            const float stepX = 154f;
            const float startX = -154f;

            for (int i = 0; i < PageLabels.Length; i++)
            {
                int capturedPage = i;
                var go = new GameObject($"BtnMonPage_{i}");
                go.transform.SetParent(contentBox, false);
                var rt = go.AddComponent<RectTransform>();
                rt.anchorMin = new Vector2(0.5f, 1f);
                rt.anchorMax = new Vector2(0.5f, 1f);
                rt.pivot = new Vector2(0.5f, 1f);
                rt.anchoredPosition = new Vector2(startX + i * stepX, y);
                rt.sizeDelta = new Vector2(btnWidth, 20f);

                var img = go.AddComponent<Image>();
                img.sprite = SpriteHelper.GetOrCreateWhiteSprite();
                _pageBtnImgs.Add(img);

                var btn = go.AddComponent<Button>();
                btn.targetGraphic = img;
                btn.onClick.AddListener(() => SelectPage(capturedPage));

                SkillTuningSliderFactory.CreateText(go.transform, "Txt", PageLabels[i], 10, TextAnchor.MiddleCenter,
                    Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, Color.white);
            }
        }

        private List<Image> BuildPageItemButtons(Transform contentBox, int pageIdx, MonsterTuningTabSpec[] specs)
        {
            var images = new List<Image>(specs.Length);
            int row1Count = pageIdx == 2 ? 6 : 7;
            int row2Count = specs.Length - row1Count;

            float row1Width = row1Count == 6 ? 74f : 63f;
            float row1Step = row1Count == 6 ? 77f : 66f;
            float row1Start = -((row1Count - 1) * row1Step * 0.5f);

            for (int i = 0; i < row1Count && i < specs.Length; i++)
            {
                images.Add(CreateItemButton(contentBox, pageIdx, i, specs[i],
                    new Vector2(row1Start + i * row1Step, -174f), new Vector2(row1Width, 22f)));
            }

            float row2Width = row2Count == 2 ? 222f : 112f;
            float row2Step = row2Count == 2 ? 230f : 116f;
            float row2Start = -((row2Count - 1) * row2Step * 0.5f);

            for (int j = 0; j < row2Count; j++)
            {
                int idx = row1Count + j;
                images.Add(CreateItemButton(contentBox, pageIdx, idx, specs[idx],
                    new Vector2(row2Start + j * row2Step, -199f), new Vector2(row2Width, 22f)));
            }

            return images;
        }

        private Image CreateItemButton(Transform parent, int pageIdx, int itemIdx, MonsterTuningTabSpec spec, Vector2 pos, Vector2 size)
        {
            var btnGo = new GameObject($"BtnMon_P{pageIdx}_{itemIdx}");
            btnGo.transform.SetParent(parent, false);
            var rt = btnGo.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 1f);
            rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;

            var img = btnGo.AddComponent<Image>();
            img.sprite = SpriteHelper.GetOrCreateWhiteSprite();

            if (spec.IsBoss)
            {
                var outline = btnGo.AddComponent<Outline>();
                outline.effectColor = new Color(1f, 0.65f, 0.2f, 0.6f);
                outline.effectDistance = new Vector2(1f, -1f);
            }

            var btn = btnGo.AddComponent<Button>();
            btn.targetGraphic = img;
            btn.onClick.AddListener(() => SelectItem(pageIdx, itemIdx));

            Color txtColor = spec.IsBoss ? new Color(1.0f, 0.92f, 0.75f) : Color.white;
            SkillTuningSliderFactory.CreateText(btnGo.transform, "Txt", spec.Label, 10, TextAnchor.MiddleCenter,
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, txtColor);

            return img;
        }

        private void UpdateVisualHighlights()
        {
            for (int p = 0; p < _pageBtnImgs.Count; p++)
            {
                if (_pageBtnImgs[p] != null)
                {
                    _pageBtnImgs[p].color = (p == _currentPage)
                        ? new Color(0.22f, 0.58f, 0.88f, 1f)
                        : new Color(0.14f, 0.19f, 0.28f, 0.95f);
                }
            }

            for (int p = 0; p < Pages.Length; p++)
            {
                var specs = Pages[p];
                var imgs = _itemImgsByPage[p];
                for (int i = 0; i < imgs.Count; i++)
                {
                    if (imgs[i] == null) continue;
                    bool isSelected = (p == _currentPage && i == _currentItemIndex);
                    bool isBoss = specs[i].IsBoss;
                    if (isSelected)
                        imgs[i].color = isBoss ? new Color(0.95f, 0.40f, 0.15f, 1f) : new Color(0.80f, 0.30f, 0.20f, 1f);
                    else
                        imgs[i].color = isBoss ? new Color(0.30f, 0.15f, 0.22f, 0.95f) : new Color(0.18f, 0.24f, 0.35f, 1f);
                }
            }
        }
    }
}
