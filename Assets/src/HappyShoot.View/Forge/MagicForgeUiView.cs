using TMPro;
using UnityEngine;
using UnityEngine.UI;
using HappyShoot.Domain.Forge;
using HappyShoot.Domain.Progression;
using HappyShoot.View.UI.Core;

namespace HappyShoot.View.Forge
{
    /// <summary>
    /// Magic Forge main UI popup mounted on UiLayer.Popup (subPriority 50, FullBleed Backdrop + SafeArea Content).
    /// Uses TextMeshProUGUI and crisp Fantasy UI sprite icons.
    /// </summary>
    public class MagicForgeUiView : MonoBehaviour
    {
        private RuneManager _runeManager;
        private SkillTreeManager _walletManager;
        private JsonForgeStorage _forgeStorage;

        private GameObject _modalRoot;
        private GameObject _panelRoot;
        private RuneInscriptionTabView _runeTabView;
        private SkillTree.SkillTreeExchangePopupView _exchangePopup;
        private TMP_Text _walletGemsText;
        private TMP_Text _walletGoldText;

        public bool IsOpen => _modalRoot != null && _modalRoot.activeSelf;
        public event System.Action OnClosed;

        public void Initialize(RuneManager runeManager, SkillTreeManager walletManager, JsonForgeStorage forgeStorage)
        {
            _runeManager = runeManager;
            _walletManager = walletManager;
            _forgeStorage = forgeStorage;

            BuildUI();
            Hide();
        }

        private void BuildUI()
        {
            if (_modalRoot != null) return;

            var canvasMgr = UiCanvasManager.EnsureInitialized();
            _modalRoot = canvasMgr.CreateModalRoot(
                UiLayer.Popup, "MagicForgeModalRoot", subPriority: 50,
                backdropColor: new Color(0f, 0f, 0f, 0.72f),
                out var safeRoot,
                clickableBackdrop: true,
                onBackdropClick: Hide);

            // Centered Modal Dialog Panel (1600x920)
            _panelRoot = CreatePanel(safeRoot, "MagicForgePanel", Vector2.zero, new Vector2(1600f, 920f));
            _panelRoot.GetComponent<Image>().color = new Color(0.06f, 0.07f, 0.10f, 0.98f);
            var blocker = _panelRoot.AddComponent<Button>();
            blocker.transition = Selectable.Transition.None;

            // Header
            var headerGo = CreatePanel(_panelRoot.transform, "Header", new Vector2(0f, 420f), new Vector2(1560f, 58f));
            headerGo.GetComponent<Image>().color = new Color(0.12f, 0.14f, 0.20f, 0.95f);

            UiTextFactory.CreateCentered(headerGo.transform, "Title", UiIconRichText.WithIcon(UiIconRichText.Forge, "마법 대장간 (Magic Forge)"),
                24f, new Vector2(-300f, 0f), new Vector2(620f, 44f), new Color(1f, 0.85f, 0.35f));

            var closeBtn = CreateButton(headerGo.transform, "CloseBtn", new Vector2(736f, 0f), new Vector2(56f, 50f),
                new Color(0.7f, 0.2f, 0.2f, 1f));
            closeBtn.GetComponent<Button>().onClick.AddListener(Hide);
            UiTextFactory.CreateStretch(closeBtn.transform, "Label", UiIconRichText.Tag(UiIconRichText.Cross), 22f, Color.white);

            // Tab Row
            var tabRow = CreatePanel(_panelRoot.transform, "TabRow", new Vector2(0f, 358f), new Vector2(1560f, 48f));
            tabRow.GetComponent<Image>().color = Color.clear;

            var tab1Btn = CreateButton(tabRow.transform, "Tab1", new Vector2(-380f, 0f), new Vector2(360f, 46f), new Color(0.25f, 0.45f, 0.85f, 1f));
            UiTextFactory.CreateStretch(tab1Btn.transform, "Label", UiIconRichText.WithIcon(UiIconRichText.Gem, "룬 각인소 (1단계)"), 18f, Color.white);

            var tab2Btn = CreateButton(tabRow.transform, "Tab2", new Vector2(0f, 0f), new Vector2(360f, 46f), new Color(0.20f, 0.22f, 0.30f, 0.8f));
            UiTextFactory.CreateStretch(tab2Btn.transform, "Label", UiIconRichText.WithIcon(UiIconRichText.Amethyst, "마법 결정체 (2단계)"), 16f, new Color(0.7f, 0.7f, 0.8f), TextAlignmentOptions.Center, FontStyles.Normal);

            var tab3Btn = CreateButton(tabRow.transform, "Tab3", new Vector2(380f, 0f), new Vector2(360f, 46f), new Color(0.20f, 0.22f, 0.30f, 0.8f));
            UiTextFactory.CreateStretch(tab3Btn.transform, "Label", UiIconRichText.WithIcon(UiIconRichText.Fire, "스킬 재련 (3단계)"), 16f, new Color(0.7f, 0.7f, 0.8f), TextAlignmentOptions.Center, FontStyles.Normal);

            // Content Area
            var contentArea = CreatePanel(_panelRoot.transform, "ContentArea", new Vector2(0f, -15f), new Vector2(1560f, 680f));
            contentArea.GetComponent<Image>().color = Color.clear;

            var runeTabGo = new GameObject("RuneInscriptionTab", typeof(RectTransform));
            runeTabGo.transform.SetParent(contentArea.transform, false);
            _runeTabView = runeTabGo.AddComponent<RuneInscriptionTabView>();
            _runeTabView.Initialize(_runeManager, _walletManager, OnDataChanged);

            // Bottom Wallet Footer
            var footerGo = CreatePanel(_panelRoot.transform, "Footer", new Vector2(0f, -420f), new Vector2(1560f, 56f));
            footerGo.GetComponent<Image>().color = new Color(0.10f, 0.11f, 0.16f, 0.95f);

            _walletGemsText = UiTextFactory.CreateCentered(footerGo.transform, "Gems", "", 18f, new Vector2(-340f, 0f), new Vector2(820f, 40f), Color.white);
            _walletGoldText = UiTextFactory.CreateCentered(footerGo.transform, "Gold", "", 18f, new Vector2(260f, 0f), new Vector2(300f, 40f), new Color(1.0f, 0.85f, 0.3f));

            var exBtn = CreateButton(footerGo.transform, "ExchangeBtn", new Vector2(610f, 0f), new Vector2(256f, 46f), new Color(0.68f, 0.48f, 0.12f, 1f));
            exBtn.GetComponent<Button>().onClick.AddListener(() => _exchangePopup?.Show());
            UiTextFactory.CreateStretch(exBtn.transform, "Label", UiIconRichText.WithIcon(UiIconRichText.Exchange, "골드 -> 보석 교환소"), 16f, Color.white);

            var exGo = new GameObject("ForgeExchangePopup");
            _exchangePopup = exGo.AddComponent<SkillTree.SkillTreeExchangePopupView>();
            _exchangePopup.Initialize(_walletManager, _panelRoot.transform, () =>
            {
                RefreshWallet();
                _runeTabView?.Refresh();
            });
        }

        public void Show()
        {
            if (_modalRoot != null)
            {
                _modalRoot.SetActive(true);
                RefreshWallet();
                _runeTabView?.Refresh();
            }
        }

        public void Hide()
        {
            if (_modalRoot != null && _modalRoot.activeSelf)
            {
                _modalRoot.SetActive(false);
                OnClosed?.Invoke();
            }
        }

        private void OnDataChanged()
        {
            if (_forgeStorage != null && _runeManager?.SaveData != null)
            {
                _forgeStorage.Save(_runeManager.SaveData);
            }
            RefreshWallet();
        }

        private void RefreshWallet()
        {
            if (_walletManager == null) return;

            var wallet = _walletManager.SaveData;
            int r = wallet.GetGems(GemType.Ruby);
            int e = wallet.GetGems(GemType.Emerald);
            int a = wallet.GetGems(GemType.Amethyst);
            int g = _walletManager.GetGoldCount();

            if (_walletGemsText != null)
            {
                _walletGemsText.text = $"{UiIconRichText.Tag(UiIconRichText.Gem)} <color=#AAAAAA>보유 보석:</color>  " +
                    $"<color=#FF5555>{UiIconRichText.Tag(UiIconRichText.Ruby)} 루비 {r}개</color>   " +
                    $"<color=#44FF77>{UiIconRichText.Tag(UiIconRichText.Emerald)} 에메랄드 {e}개</color>   " +
                    $"<color=#D477FF>{UiIconRichText.Tag(UiIconRichText.Amethyst)} 아메시스트 {a}개</color>";
            }
            if (_walletGoldText != null)
            {
                _walletGoldText.text = $"{UiIconRichText.Tag(UiIconRichText.Gold)} <color=#AAAAAA>보유 골드:</color> <color=#FFDD44>{g:N0} G</color>";
            }
        }

        private GameObject CreatePanel(Transform parent, string name, Vector2 pos, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return go;
        }

        private GameObject CreateButton(Transform parent, string name, Vector2 pos, Vector2 size, Color color)
        {
            var go = CreatePanel(parent, name, pos, size);
            go.GetComponent<Image>().color = color;
            var btn = go.AddComponent<Button>();
            btn.targetGraphic = go.GetComponent<Image>();
            return go;
        }
    }
}
