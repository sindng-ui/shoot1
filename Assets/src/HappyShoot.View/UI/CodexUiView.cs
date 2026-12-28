using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using HappyShoot.Domain.Codex;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.LevelDesign;
using HappyShoot.Domain.Save;
using HappyShoot.View.UI.Core;
using HappyShoot.View.Utils;

namespace HappyShoot.View.UI
{
    public enum CodexTabKind
    {
        Evolutions = 0,
        Bestiary = 1,
        Relics = 2
    }

    /// <summary>
    /// Non-singleton Zero-Blur Expedition Codex & Bestiary modal (UiLayer.Popup, subPriority 58).
    /// Accessible both from the Hub Sanctuary and in-run Pause Menu with Bonus A live party recipe highlighting
    /// and Ascension 10 Golden Conqueror title display.
    /// </summary>
    public sealed class CodexUiView : MonoBehaviour
    {
        private readonly CodexTabContentBuilder _contentBuilder = new CodexTabContentBuilder();

        private CodexProgressTracker _tracker;
        private RelicManager _relicManager;
        private UnifiedSaveManager _saveManager;
        private Func<PlayerEntity> _activeHeroResolver;

        private GameObject _modalRoot;
        private RectTransform _frameRt;
        private Transform _listContentRoot;
        private TMP_Text _headerBonusText;
        private TMP_Text _conquerorBadgeText;
        private readonly Image[] _tabBgs = new Image[3];
        private CodexTabKind _activeTab = CodexTabKind.Evolutions;

        public bool IsOpen => _modalRoot != null && _modalRoot.activeSelf;
        public CodexTabKind ActiveTab => _activeTab;
        public Transform ListContentRoot => _listContentRoot;
        public string ConquerorBadgeText => _conquerorBadgeText != null ? _conquerorBadgeText.text : string.Empty;
        public event Action OnClosed;

        public void Initialize(
            CodexProgressTracker tracker,
            RelicManager relicManager,
            UnifiedSaveManager saveManager,
            Func<PlayerEntity> activeHeroResolver = null)
        {
            _tracker = tracker;
            _relicManager = relicManager;
            _saveManager = saveManager;
            _activeHeroResolver = activeHeroResolver;
            BuildUi();
            Hide();
        }

        public void SetActiveHeroResolver(Func<PlayerEntity> resolver) => _activeHeroResolver = resolver;

        public void Show(CodexTabKind initialTab = CodexTabKind.Evolutions)
        {
            if (_modalRoot == null) return;
            _activeTab = initialTab;
            _modalRoot.SetActive(true);
            Refresh();
            UiMotionHelper.TriggerSpringPopIn(_frameRt, 0f, 0.16f);
        }

        public void Hide()
        {
            if (_modalRoot != null && _modalRoot.activeSelf)
            {
                _modalRoot.SetActive(false);
                OnClosed?.Invoke();
            }
        }

        public void SelectTab(CodexTabKind tab)
        {
            _activeTab = tab;
            Refresh();
        }

        public void Refresh()
        {
            if (_modalRoot == null) return;

            for (int i = 0; i < 3; i++)
            {
                if (_tabBgs[i] != null)
                {
                    _tabBgs[i].color = (int)_activeTab == i
                        ? new Color(0.32f, 0.44f, 0.78f, 1f)
                        : new Color(0.16f, 0.18f, 0.26f, 0.95f);
                }
            }

            if (_headerBonusText != null)
            {
                var bonuses = _tracker != null ? _tracker.ComputeMilestoneBonuses() : CodexMilestoneBonuses.Empty;
                int hpPct = Mathf.RoundToInt(bonuses.MaxHealthBonusRatio * 100f);
                int apPct = Mathf.RoundToInt(bonuses.AttackPowerBonusRatio * 100f);
                int goldPct = Mathf.RoundToInt(bonuses.GoldGainBonusRatio * 100f);
                _headerBonusText.text = $"도감 마일스톤 {bonuses.CompletedMilestones}/{bonuses.TotalMilestones}  |  영구 보너스: HP +{hpPct}% · 공격력 +{apPct}% · 골드 +{goldPct}%";
            }

            if (_conquerorBadgeText != null)
            {
                bool hasGoldenTitle = _saveManager != null && _saveManager.Data.HighestAscensionCleared >= AscensionContract.MaxTier;
                _conquerorBadgeText.gameObject.SetActive(hasGoldenTitle);
                if (hasGoldenTitle)
                {
                    _conquerorBadgeText.text = $"{UiIconRichText.Tag(UiIconRichText.Crown)} [종말의 정복자] 재앙 10단 클리어";
                }
            }

            var hero = _activeHeroResolver != null ? _activeHeroResolver.Invoke() : null;
            switch (_activeTab)
            {
                case CodexTabKind.Evolutions:
                    _contentBuilder.BuildEvolutionRows(_listContentRoot, _tracker, hero);
                    break;
                case CodexTabKind.Bestiary:
                    _contentBuilder.BuildBestiaryRows(_listContentRoot, _tracker);
                    break;
                case CodexTabKind.Relics:
                    _contentBuilder.BuildRelicRows(_listContentRoot, _relicManager);
                    break;
            }
        }

        private void BuildUi()
        {
            if (_modalRoot != null) return;
            var canvasMgr = UiCanvasManager.EnsureInitialized();
            _modalRoot = canvasMgr.CreateModalRoot(
                UiLayer.Popup, "ExpeditionCodexModal", subPriority: 58,
                backdropColor: new Color(0.02f, 0.03f, 0.08f, 0.78f),
                out var safeRoot,
                clickableBackdrop: true,
                onBackdropClick: Hide);

            var frameGo = new GameObject("CodexFrame", typeof(RectTransform), typeof(Image), typeof(Button));
            frameGo.transform.SetParent(safeRoot, false);
            _frameRt = frameGo.GetComponent<RectTransform>();
            _frameRt.anchorMin = _frameRt.anchorMax = _frameRt.pivot = new Vector2(0.5f, 0.5f);
            _frameRt.sizeDelta = new Vector2(1180f, 760f);
            var bg = frameGo.GetComponent<Image>();
            FantasyUiSkinHelper.ApplySlicedFrame(bg, FantasyUiSkinHelper.PanelSlate, new Color(0.09f, 0.10f, 0.17f, 0.98f));
            frameGo.GetComponent<Button>().transition = Selectable.Transition.None;

            UiTextFactory.Create(
                frameGo.transform, "Title", UiIconRichText.WithIcon(UiIconRichText.Star, "원정 기록관 — 진화 레시피 & 몬스터 도감"),
                26f, TextAlignmentOptions.Left,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(28f, -20f), new Vector2(680f, 38f),
                new Color(1.0f, 0.92f, 0.60f, 1f), FontStyles.Bold, withOutline: true).raycastTarget = false;

            _conquerorBadgeText = UiTextFactory.Create(
                frameGo.transform, "ConquerorBadge", string.Empty,
                15f, TextAlignmentOptions.Right,
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-92f, -24f), new Vector2(340f, 30f),
                new Color(1.0f, 0.84f, 0.24f, 1f), FontStyles.Bold, withOutline: false);
            _conquerorBadgeText.raycastTarget = false;
            _conquerorBadgeText.gameObject.SetActive(false);

            var closeBtn = CreateBtn(frameGo.transform, "BtnClose",
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-22f, -18f), new Vector2(48f, 40f),
                new Color(0.62f, 0.18f, 0.22f, 0.98f), Hide);
            UiTextFactory.CreateStretch(closeBtn.transform, "Lbl", UiIconRichText.Tag(UiIconRichText.Cross), 18f, Color.white).raycastTarget = false;

            _headerBonusText = UiTextFactory.Create(
                frameGo.transform, "MilestoneSummary", string.Empty,
                14.5f, TextAlignmentOptions.Left,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -64f), new Vector2(-56f, 24f),
                new Color(0.68f, 0.94f, 0.78f, 1f), FontStyles.Bold, withOutline: false);
            _headerBonusText.raycastTarget = false;

            string[] tabTitles = { "진화 레시피 (11)", "몬스터 도감 (29)", "고대 성물 (18)" };
            for (int i = 0; i < 3; i++)
            {
                CodexTabKind kind = (CodexTabKind)i;
                float x = -280f + i * 280f;
                var tabGo = CreateBtn(frameGo.transform, $"Tab_{kind}",
                    new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                    new Vector2(x, -98f), new Vector2(260f, 42f),
                    new Color(0.18f, 0.22f, 0.34f, 0.95f), () => SelectTab(kind));
                _tabBgs[i] = tabGo.GetComponent<Image>();
                UiTextFactory.CreateStretch(tabGo.transform, "Lbl", tabTitles[i], 16f, Color.white,
                    TextAlignmentOptions.Center, FontStyles.Bold, withOutline: false).raycastTarget = false;
            }

            // ScrollView for rows (Zero-Blur RectMask2D)
            var scrollGo = new GameObject("ScrollArea", typeof(RectTransform), typeof(Image), typeof(ScrollRect), typeof(RectMask2D));
            scrollGo.transform.SetParent(frameGo.transform, false);
            var scrollRt = scrollGo.GetComponent<RectTransform>();
            scrollRt.anchorMin = new Vector2(0f, 0f);
            scrollRt.anchorMax = new Vector2(1f, 1f);
            scrollRt.offsetMin = new Vector2(26f, 24f);
            scrollRt.offsetMax = new Vector2(-26f, -152f);
            scrollGo.GetComponent<Image>().color = new Color(0.06f, 0.07f, 0.12f, 0.90f);

            var contentGo = new GameObject("Content", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
            contentGo.transform.SetParent(scrollGo.transform, false);
            var contentRt = contentGo.GetComponent<RectTransform>();
            contentRt.anchorMin = new Vector2(0f, 1f);
            contentRt.anchorMax = new Vector2(1f, 1f);
            contentRt.pivot = new Vector2(0.5f, 1f);
            contentRt.anchoredPosition = Vector2.zero;
            contentRt.sizeDelta = Vector2.zero;

            var vlg = contentGo.GetComponent<VerticalLayoutGroup>();
            vlg.spacing = 8f;
            vlg.padding = new RectOffset(10, 10, 10, 10);
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            var fitter = contentGo.GetComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var scroll = scrollGo.GetComponent<ScrollRect>();
            scroll.content = contentRt;
            scroll.viewport = scrollRt;
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.scrollSensitivity = 36f;

            _listContentRoot = contentGo.transform;
        }

        private static GameObject CreateBtn(Transform parent, string name,
            Vector2 aMin, Vector2 aMax, Vector2 pivot, Vector2 pos, Vector2 size, Color bg, Action onClick)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = aMin;
            rt.anchorMax = aMax;
            rt.pivot = pivot;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            var img = go.GetComponent<Image>();
            FantasyUiSkinHelper.ApplySlicedFrame(img, FantasyUiSkinHelper.ButtonBevel, bg);
            var btn = go.GetComponent<Button>();
            btn.targetGraphic = img;
            btn.onClick.AddListener(() => onClick?.Invoke());
            return go;
        }
    }
}
