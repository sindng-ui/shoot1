using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using HappyShoot.Domain.Meta;
using HappyShoot.View.UI.Core;

namespace HappyShoot.View.Shop
{
    public class JsonPlayerPrefsStorage : ISaveStorage
    {
        private const string SaveKey = "HappyShoot_MetaSave";

        public MetaUpgradeSaveData Load()
        {
            if (PlayerPrefs.HasKey(SaveKey))
            {
                string json = PlayerPrefs.GetString(SaveKey);
                try
                {
                    return JsonUtility.FromJson<MetaUpgradeSaveData>(json);
                }
                catch { }
            }
            return new MetaUpgradeSaveData();
        }

        public void Save(MetaUpgradeSaveData data)
        {
            if (data == null) return;
            PlayerPrefs.SetString(SaveKey, JsonUtility.ToJson(data));
            PlayerPrefs.Save();
        }
    }

    /// <summary>
    /// Shared Expedition Meta Shop UI mounted on UiLayer.Popup (subPriority 70, FullBleed Backdrop + SafeArea Content).
    /// Uses TextMeshProUGUI and crisp Fantasy sprite icons.
    /// </summary>
    public class MetaShopUiView : MonoBehaviour
    {
        [Header("UI References")]
        [SerializeField] private GameObject _panelRoot;
        [SerializeField] private TMP_Text _totalGoldText;
        [SerializeField] private Button _refundAllButton;
        [SerializeField] private Button _closeButton;

        private MetaShopManager _shopManager;
        private readonly List<(string id, TMP_Text descText, TMP_Text costText, Button buyBtn)> _cardViews = new List<(string, TMP_Text, TMP_Text, Button)>();

        public MetaShopManager ShopManager => _shopManager;
        public bool IsOpen => _panelRoot != null && _panelRoot.activeSelf;
        public event System.Action OnShopClosed;

        public void Initialize(MetaShopManager shopManager = null)
        {
            _shopManager = shopManager ?? new MetaShopManager(new JsonPlayerPrefsStorage());
            _shopManager.OnShopStateChanged += RefreshUI;

            EnsureUiElements();
            RefreshUI();

            if (_panelRoot != null) _panelRoot.SetActive(false);
        }

        public void ShowShop()
        {
            if (_panelRoot != null) _panelRoot.SetActive(true);
            RefreshUI();
        }

        public void HideShop()
        {
            if (_panelRoot != null) _panelRoot.SetActive(false);
            OnShopClosed?.Invoke();
        }

        public void RefreshUI()
        {
            if (_shopManager == null) return;

            if (_totalGoldText != null)
            {
                _totalGoldText.text = $"{UiIconRichText.Tag(UiIconRichText.Gold)} 보유 골드: {_shopManager.TotalGold:N0} G";
            }

            string goldTag = UiIconRichText.Tag(UiIconRichText.Gold);
            for (int i = 0; i < _cardViews.Count; i++)
            {
                var (id, descText, costText, buyBtn) = _cardViews[i];
                if (_shopManager.Definitions.TryGetValue(id, out var def))
                {
                    int currentLevel = _shopManager.SaveData.GetLevel(id);
                    int effectiveMax = _shopManager.GetEffectiveMaxLevel(id);
                    bool isCapLocked = currentLevel >= effectiveMax && effectiveMax < def.MaxLevel;
                    bool isMax = currentLevel >= effectiveMax;
                    int cost = isMax ? 0 : def.GetCostForLevel(currentLevel);

                    if (descText != null)
                    {
                        descText.text = isCapLocked
                            ? $"{def.Name} (Lv.{currentLevel}/{effectiveMax} · 상한해방 필요)\n{def.Description}"
                            : (isMax
                                ? $"{def.Name} (MAX Lv.{def.MaxLevel})\n{def.Description}"
                                : $"{def.Name} (Lv.{currentLevel}/{effectiveMax})\n{def.Description}");
                    }

                    if (costText != null)
                    {
                        costText.text = isCapLocked ? "진행 해금" : (isMax ? "MAXED" : $"{goldTag} {cost}");
                    }

                    if (buyBtn != null)
                    {
                        buyBtn.interactable = !isMax && _shopManager.TotalGold >= cost;
                    }
                }
            }
        }

        private void TryBuyUpgrade(string upgradeId) => _shopManager?.TryPurchaseUpgrade(upgradeId);
        private void OnRefundAllClicked() => _shopManager?.RefundAll();

        private void EnsureUiElements()
        {
            if (_panelRoot != null) return;

            var canvasMgr = UiCanvasManager.EnsureInitialized();
            _panelRoot = canvasMgr.CreateModalRoot(
                UiLayer.Popup, "MetaShopPanel", subPriority: 70,
                backdropColor: new Color(0.08f, 0.09f, 0.14f, 0.94f),
                out var safeRoot,
                clickableBackdrop: true,
                onBackdropClick: HideShop);

            var dialogGo = new GameObject("ShopDialog", typeof(RectTransform));
            dialogGo.transform.SetParent(safeRoot, false);
            var dialogRt = dialogGo.GetComponent<RectTransform>();
            dialogRt.sizeDelta = new Vector2(780f, 680f);
            dialogGo.AddComponent<Image>().color = new Color(0.14f, 0.16f, 0.22f, 0.98f);
            var blocker = dialogGo.AddComponent<Button>();
            blocker.transition = Selectable.Transition.None;

            string shop = UiIconRichText.Tag(UiIconRichText.Shop);
            UiTextFactory.Create(
                dialogGo.transform, "Title", $"{shop} 원정대 영구 공용 강화 {shop}", 26f, TextAlignmentOptions.Center,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -26f), new Vector2(560f, 40f),
                new Color(1f, 0.85f, 0.3f, 1f), FontStyles.Bold, withOutline: true);

            _totalGoldText = UiTextFactory.Create(
                dialogGo.transform, "GoldText", $"{UiIconRichText.Tag(UiIconRichText.Gold)} 보유 골드: 0 G", 20f, TextAlignmentOptions.Center,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -70f), new Vector2(440f, 30f), Color.white);

            var gridGo = new GameObject("GridContainer", typeof(RectTransform));
            gridGo.transform.SetParent(dialogGo.transform, false);
            var gridRt = gridGo.GetComponent<RectTransform>();
            gridRt.anchoredPosition = new Vector2(0f, 6f);
            gridRt.sizeDelta = new Vector2(720f, 430f);

            var gridLayout = gridGo.AddComponent<GridLayoutGroup>();
            gridLayout.cellSize = new Vector2(340f, 96f);
            gridLayout.spacing = new Vector2(20f, 12f);
            gridLayout.childAlignment = TextAnchor.MiddleCenter;

            foreach (var kvp in _shopManager.Definitions)
            {
                CreateUpgradeCard(gridGo.transform, kvp.Key, kvp.Value);
            }

            _refundAllButton = CreateButton(dialogGo.transform, "RefundBtn", UiIconRichText.WithIcon(UiIconRichText.Restart, "전체 환불 (100%)"), new Vector2(-160f, -286f), new Vector2(260f, 54f), new Color(0.8f, 0.25f, 0.25f, 1f), OnRefundAllClicked);
            _closeButton = CreateButton(dialogGo.transform, "CloseBtn", UiIconRichText.WithIcon(UiIconRichText.Cross, "닫기"), new Vector2(160f, -286f), new Vector2(220f, 54f), new Color(0.35f, 0.4f, 0.5f, 1f), HideShop);
        }

        private void CreateUpgradeCard(Transform parent, string id, MetaUpgradeDefinition def)
        {
            var cardGo = new GameObject($"Card_{id}", typeof(RectTransform));
            cardGo.transform.SetParent(parent, false);
            cardGo.AddComponent<Image>().color = new Color(0.20f, 0.22f, 0.30f, 0.95f);

            var desc = UiTextFactory.Create(
                cardGo.transform, "Desc", $"{def.Name}\n{def.Description}", 14f, TextAlignmentOptions.MidlineLeft,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(14f, 0f), new Vector2(200f, 78f), Color.white);

            var buyBtn = CreateButton(cardGo.transform, "BuyBtn", "강화", new Vector2(106f, 0f), new Vector2(104f, 56f), new Color(0.2f, 0.65f, 0.35f, 1f), () => TryBuyUpgrade(id));
            var costTxt = UiTextFactory.Create(
                buyBtn.transform, "Cost", $"{UiIconRichText.Tag(UiIconRichText.Gold)} 100", 13f, TextAlignmentOptions.Center,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 6f), new Vector2(98f, 18f), new Color(1f, 0.85f, 0.3f, 1f));

            _cardViews.Add((id, desc, costTxt, buyBtn));
        }

        private Button CreateButton(Transform parent, string name, string label, Vector2 anchoredPos, Vector2 sizeDelta, Color btnColor, UnityEngine.Events.UnityAction onClick)
        {
            var btnGo = new GameObject(name, typeof(RectTransform));
            btnGo.transform.SetParent(parent, false);
            var rt = btnGo.GetComponent<RectTransform>();
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = sizeDelta;

            var img = btnGo.AddComponent<Image>();
            img.sprite = Utils.SpriteHelper.GetOrCreateWhiteSprite();
            img.color = btnColor;

            var btn = btnGo.AddComponent<Button>();
            btn.targetGraphic = img;
            btn.onClick.AddListener(onClick);

            UiTextFactory.CreateStretch(btnGo.transform, "Label", label, 17f, Color.white);
            return btn;
        }

        private void OnDestroy()
        {
            if (_shopManager != null) _shopManager.OnShopStateChanged -= RefreshUI;
        }
    }
}
