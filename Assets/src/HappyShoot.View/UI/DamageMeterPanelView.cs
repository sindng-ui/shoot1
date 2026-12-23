using TMPro;
using UnityEngine;
using UnityEngine.UI;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Stats;
using HappyShoot.View.UI.Core;
using HappyShoot.View.Utils;

namespace HappyShoot.View.UI
{
    /// <summary>
    /// Reusable Zero-Blur Post-Run Combat Analytics & Damage Meter panel embedded inside both
    /// StageVictoryUiView and GameOverResultUiView. Displays MVP Hero portrait, Play Style Title badge,
    /// Top 6 Skill DPS bars, 3-Hero Contribution breakdown, and Elemental Reaction combo counts.
    /// </summary>
    public sealed class DamageMeterPanelView
    {
        private readonly GameObject _root;
        private readonly Image _mvpPortrait;
        private readonly TMP_Text _mvpTitleText;
        private readonly TMP_Text _totalsText;
        private readonly TMP_Text _reactionsText;
        private readonly TMP_Text _heroSplitText;

        private readonly GameObject[] _rowRoots = new GameObject[6];
        private readonly Image[] _rowFills = new Image[6];
        private readonly TMP_Text[] _rowLeftTexts = new TMP_Text[6];
        private readonly TMP_Text[] _rowRightTexts = new TMP_Text[6];

        public GameObject Root => _root;

        public DamageMeterPanelView(Transform parent, Vector2 anchoredPos, Vector2 size)
        {
            _root = new GameObject("DamageMeterPanel", typeof(RectTransform));
            _root.transform.SetParent(parent, false);
            var rt = _root.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;

            var bg = _root.AddComponent<Image>();
            bg.sprite = SpriteHelper.GetOrCreateWhiteSprite();
            bg.color = new Color(0.06f, 0.08f, 0.14f, 0.94f);
            bg.raycastTarget = false;

            // Header: MVP Portrait + Auto Play Style Title + Overall DPS
            var portraitGo = new GameObject("MvpPortrait", typeof(RectTransform));
            portraitGo.transform.SetParent(_root.transform, false);
            var prt = portraitGo.GetComponent<RectTransform>();
            prt.anchorMin = new Vector2(0f, 1f);
            prt.anchorMax = new Vector2(0f, 1f);
            prt.pivot = new Vector2(0f, 1f);
            prt.anchoredPosition = new Vector2(14f, -10f);
            prt.sizeDelta = new Vector2(54f, 54f);
            _mvpPortrait = portraitGo.AddComponent<Image>();
            _mvpPortrait.preserveAspect = true;
            _mvpPortrait.raycastTarget = false;

            _mvpTitleText = UiTextFactory.Create(
                _root.transform, "MvpTitle", "", 17f, TextAlignmentOptions.Left,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f),
                new Vector2(78f, -10f), new Vector2(-92f, 26f),
                new Color(1.0f, 0.88f, 0.32f), FontStyles.Bold, withOutline: true);

            _totalsText = UiTextFactory.Create(
                _root.transform, "Totals", "", 13f, TextAlignmentOptions.Left,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f),
                new Vector2(78f, -38f), new Vector2(-92f, 22f),
                new Color(0.84f, 0.90f, 0.98f), FontStyles.Bold);

            // Top 6 Skill Bars
            for (int i = 0; i < 6; i++)
            {
                float y = -74f - i * 33f;
                var rowGo = new GameObject($"SkillBar_{i}", typeof(RectTransform));
                rowGo.transform.SetParent(_root.transform, false);
                var rrt = rowGo.GetComponent<RectTransform>();
                rrt.anchorMin = new Vector2(0f, 1f);
                rrt.anchorMax = new Vector2(1f, 1f);
                rrt.pivot = new Vector2(0.5f, 1f);
                rrt.anchoredPosition = new Vector2(0f, y);
                rrt.sizeDelta = new Vector2(-24f, 28f);
                var rowBg = rowGo.AddComponent<Image>();
                rowBg.color = new Color(0.12f, 0.14f, 0.22f, 0.95f);
                rowBg.raycastTarget = false;

                var fillGo = new GameObject("Fill", typeof(RectTransform));
                fillGo.transform.SetParent(rowGo.transform, false);
                var frt = fillGo.GetComponent<RectTransform>();
                frt.anchorMin = Vector2.zero;
                frt.anchorMax = Vector2.one;
                frt.sizeDelta = Vector2.zero;
                var fill = fillGo.AddComponent<Image>();
                fill.sprite = SpriteHelper.GetOrCreateWhiteSprite();
                fill.type = Image.Type.Filled;
                fill.fillMethod = Image.FillMethod.Horizontal;
                fill.fillOrigin = 0;
                fill.fillAmount = 0f;
                fill.raycastTarget = false;

                var leftTxt = UiTextFactory.Create(
                    rowGo.transform, "Left", "", 13f, TextAlignmentOptions.Left,
                    new Vector2(0f, 0f), new Vector2(0.55f, 1f), new Vector2(0f, 0.5f),
                    new Vector2(8f, 0f), Vector2.zero, Color.white, FontStyles.Bold, withOutline: true);

                var rightTxt = UiTextFactory.Create(
                    rowGo.transform, "Right", "", 13f, TextAlignmentOptions.Right,
                    new Vector2(0.45f, 0f), new Vector2(1f, 1f), new Vector2(1f, 0.5f),
                    new Vector2(-8f, 0f), Vector2.zero, new Color(1.0f, 0.96f, 0.80f), FontStyles.Bold, withOutline: true);

                _rowRoots[i] = rowGo;
                _rowFills[i] = fill;
                _rowLeftTexts[i] = leftTxt;
                _rowRightTexts[i] = rightTxt;
            }

            // Footer: 3-Hero Contribution & Elemental Reactions Summary
            _heroSplitText = UiTextFactory.Create(
                _root.transform, "HeroSplit", "", 13f, TextAlignmentOptions.Center,
                new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 34f), new Vector2(-20f, 22f),
                new Color(0.86f, 0.92f, 1.0f), FontStyles.Bold);

            _reactionsText = UiTextFactory.Create(
                _root.transform, "Reactions", "", 13f, TextAlignmentOptions.Center,
                new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 10f), new Vector2(-20f, 22f),
                new Color(1.0f, 0.72f, 0.92f), FontStyles.Bold);

            _root.SetActive(false);
        }

        public void SetVisible(bool visible) => _root?.SetActive(visible);

        public void BindReport(DamageMeterReport report)
        {
            if (report == null) return;

            _mvpPortrait.sprite = HeroSpriteHelper.GetHeroSprite(report.MvpHeroClass, HeroSpriteHelper.ViewDirection.Front, 32);
            string heroName = report.MvpHeroClass switch
            {
                CharacterClassType.Warrior => "전사",
                CharacterClassType.Ranger => "궁수",
                _ => "대마법사"
            };
            _mvpTitleText.text = $"{UiIconRichText.Tag(UiIconRichText.Crown)} MVP: {heroName}   [{UiIconRichText.WithIcon(UiIconRichText.Star, report.PlayStyleTitle)}]";
            _totalsText.text = $"총 피해: {report.TotalDamage:N0}  |  평균 DPS: {report.OverallDps:N0}/s  |  최고 단타: {report.MaxSingleHit:N0}";

            float topDmg = report.TopSkills.Length > 0 ? Mathf.Max(1f, report.TopSkills[0].TotalDamage) : 1f;
            for (int i = 0; i < 6; i++)
            {
                if (i < report.TopSkills.Length)
                {
                    var s = report.TopSkills[i];
                    _rowRoots[i].SetActive(true);
                    _rowFills[i].fillAmount = Mathf.Clamp01(s.TotalDamage / topDmg);
                    _rowFills[i].color = ResolveBarColor(s.SkillId, s.SourceClass);
                    _rowLeftTexts[i].text = $"{i + 1}. {s.DisplayName}";
                    _rowRightTexts[i].text = $"{s.TotalDamage:N0} ({s.SharePercent:F1}% | {s.Dps:N0}/s)";
                }
                else
                {
                    _rowRoots[i].SetActive(false);
                }
            }

            if (report.HeroContributions.Length >= 3)
            {
                _heroSplitText.text =
                    $"{UiIconRichText.Tag(UiIconRichText.Wizard)} 마법사 {report.HeroContributions[0].SharePercent:F0}%   |   " +
                    $"{UiIconRichText.Tag(UiIconRichText.Warrior)} 전사 {report.HeroContributions[1].SharePercent:F0}%   |   " +
                    $"{UiIconRichText.Tag(UiIconRichText.Ranger)} 궁수 {report.HeroContributions[2].SharePercent:F0}%";
            }

            _reactionsText.text =
                $"{UiIconRichText.Tag(UiIconRichText.Fire)} 융해 {report.MeltCount}회  ·  " +
                $"{UiIconRichText.Tag(UiIconRichText.Explosion)} 과부하 {report.OverloadCount}회  ·  " +
                $"{UiIconRichText.Tag(UiIconRichText.Ice)} 초전도 {report.SuperconductCount}회  ·  " +
                $"{UiIconRichText.Tag(UiIconRichText.Lightning)} 공명 {report.ResonanceCount}회";
        }

        private static Color ResolveBarColor(string skillId, CharacterClassType cls)
        {
            if (skillId.StartsWith("reaction_")) return new Color(0.84f, 0.28f, 0.72f, 0.85f);
            if (skillId == "field_barrel") return new Color(0.95f, 0.42f, 0.14f, 0.85f);
            return cls switch
            {
                CharacterClassType.Warrior => new Color(0.84f, 0.26f, 0.24f, 0.82f),
                CharacterClassType.Ranger => new Color(0.20f, 0.72f, 0.44f, 0.82f),
                _ => new Color(0.32f, 0.50f, 0.92f, 0.82f)
            };
        }
    }
}
