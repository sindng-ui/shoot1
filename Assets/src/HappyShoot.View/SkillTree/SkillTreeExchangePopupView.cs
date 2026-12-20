using System;
using UnityEngine;
using UnityEngine.UI;
using HappyShoot.Domain.Progression;
using HappyShoot.View.Utils;

namespace HappyShoot.View.SkillTree
{
    /// <summary>
    /// Modal dialog for:
    /// 1) Purchasing permanent Gems with Gold (200 G = 1 Gem, x1 / x5 toggle)
    /// 2) Exchanging Gems at 2:1 ratio between Ruby, Emerald, and Amethyst.
    /// Zero Blur, strictly modular and under 250 lines.
    /// </summary>
    public class SkillTreeExchangePopupView : MonoBehaviour
    {
        private SkillTreeManager _manager;
        private Action _onExchangeDone;
        private Text _walletText;
        private Text _bulkToggleText;
        private Text _buyRubyText;
        private Text _buyEmeraldText;
        private Text _buyAmethystText;
        private int _buyMultiplier = 1;

        public void Initialize(SkillTreeManager manager, Transform parent, Action onExchangeDone)
        {
            _manager = manager;
            _onExchangeDone = onExchangeDone;

            BuildUi(parent);
            gameObject.SetActive(false);
        }

        public void Show()
        {
            gameObject.SetActive(true);
            transform.SetAsLastSibling();
            RefreshWalletDisplay();
        }

        public void Hide()
        {
            gameObject.SetActive(false);
        }

        private void BuildUi(Transform parent)
        {
            transform.SetParent(parent, false);
            var rt = gameObject.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = new Vector2(560, 620);

            var bg = gameObject.AddComponent<Image>();
            bg.sprite = SpriteHelper.GetOrCreateWhiteSprite();
            bg.color = new Color(0.08f, 0.10f, 0.16f, 1.0f);

            var outline = gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0.95f, 0.78f, 0.25f, 0.85f);
            outline.effectDistance = new Vector2(2f, -2f);

            CreateText("💱 골드 & 보석 교환소", new Vector2(0, 275), 22, new Color(1f, 0.88f, 0.35f));
            _walletText = CreateText("보유 재화", new Vector2(0, 238), 15, Color.white);

            // Section 1: Gold -> Gem Purchase
            CreateText("💰 골드 ➔ 보석 구매 (200 G = 보석 1개)", new Vector2(-60, 196), 16, new Color(1f, 0.90f, 0.45f));
            var toggleBtn = CreateButton("배수: ×1", new Vector2(185, 196), new Vector2(110, 32), ToggleBulkMultiplier, new Color(0.32f, 0.26f, 0.50f, 1f));
            _bulkToggleText = toggleBtn.GetComponentInChildren<Text>();

            var buyR = CreateButton("루비 구매", new Vector2(-170, 146), new Vector2(160, 44), () => BuyGem(GemType.Ruby), new Color(0.55f, 0.18f, 0.22f, 1f));
            _buyRubyText = buyR.GetComponentInChildren<Text>();

            var buyE = CreateButton("에메랄드 구매", new Vector2(0, 146), new Vector2(160, 44), () => BuyGem(GemType.Emerald), new Color(0.16f, 0.48f, 0.28f, 1f));
            _buyEmeraldText = buyE.GetComponentInChildren<Text>();

            var buyA = CreateButton("아메시스트 구매", new Vector2(170, 146), new Vector2(160, 44), () => BuyGem(GemType.Amethyst), new Color(0.42f, 0.20f, 0.58f, 1f));
            _buyAmethystText = buyA.GetComponentInChildren<Text>();

            // Section 2: 2:1 Gem Exchange
            CreateText("💎 보석 2:1 상호 교환", new Vector2(0, 92), 16, new Color(0.75f, 0.88f, 1.0f));

            float y = 50f;
            CreateExchangeOption(GemType.Ruby, GemType.Emerald, ref y);
            CreateExchangeOption(GemType.Ruby, GemType.Amethyst, ref y);
            CreateExchangeOption(GemType.Emerald, GemType.Ruby, ref y);
            CreateExchangeOption(GemType.Emerald, GemType.Amethyst, ref y);
            CreateExchangeOption(GemType.Amethyst, GemType.Ruby, ref y);
            CreateExchangeOption(GemType.Amethyst, GemType.Emerald, ref y);

            CreateButton("닫기 (ESC)", new Vector2(0, -268), new Vector2(180, 42), Hide, new Color(0.45f, 0.20f, 0.24f, 1f));
            RefreshBuyLabels();
        }

        private void ToggleBulkMultiplier()
        {
            _buyMultiplier = _buyMultiplier == 1 ? 5 : 1;
            RefreshBuyLabels();
        }

        private void RefreshBuyLabels()
        {
            int cost = SkillTreeManager.GoldPerGemCost * _buyMultiplier;
            if (_bulkToggleText != null) _bulkToggleText.text = $"배수: ×{_buyMultiplier}";
            if (_buyRubyText != null) _buyRubyText.text = $"🔴 루비 +{_buyMultiplier}\n({cost:N0} G)";
            if (_buyEmeraldText != null) _buyEmeraldText.text = $"🟢 에메랄드 +{_buyMultiplier}\n({cost:N0} G)";
            if (_buyAmethystText != null) _buyAmethystText.text = $"🟣 자수정 +{_buyMultiplier}\n({cost:N0} G)";
        }

        private void BuyGem(GemType target)
        {
            if (_manager != null && _manager.TryBuyGemWithGold(target, _buyMultiplier))
            {
                RefreshWalletDisplay();
                _onExchangeDone?.Invoke();
            }
        }

        private void RefreshWalletDisplay()
        {
            if (_walletText == null || _manager == null) return;
            _walletText.text = $"💰 {_manager.GetGoldCount():N0} G   |   🔴 {_manager.GetGemCount(GemType.Ruby)}   🟢 {_manager.GetGemCount(GemType.Emerald)}   🟣 {_manager.GetGemCount(GemType.Amethyst)}";
        }

        private void CreateExchangeOption(GemType from, GemType to, ref float y)
        {
            string label = $"{from.GetDisplayName()} 2개  ➔  {to.GetDisplayName()} 1개";
            CreateButton(label, new Vector2(0, y), new Vector2(420, 36), () =>
            {
                if (_manager != null && _manager.TryExchangeGems(from, to))
                {
                    RefreshWalletDisplay();
                    _onExchangeDone?.Invoke();
                }
            }, new Color(0.20f, 0.26f, 0.38f, 1f));
            y -= 44f;
        }

        private Text CreateText(string text, Vector2 pos, int fontSize, Color color)
        {
            var go = new GameObject("Text");
            go.transform.SetParent(transform, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = new Vector2(520, 36);
            var txt = go.AddComponent<Text>();
            txt.font = FontHelper.GetKoreanFont();
            txt.text = text;
            txt.fontSize = fontSize;
            txt.fontStyle = FontStyle.Bold;
            txt.color = color;
            txt.alignment = TextAnchor.MiddleCenter;
            txt.raycastTarget = false;
            return txt;
        }

        private Button CreateButton(string text, Vector2 pos, Vector2 size, Action onClick, Color color)
        {
            var go = new GameObject("Btn");
            go.transform.SetParent(transform, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            var img = go.AddComponent<Image>();
            img.sprite = SpriteHelper.GetOrCreateWhiteSprite();
            img.color = color;
            var btn = go.AddComponent<Button>();
            btn.targetGraphic = img;
            btn.onClick.AddListener(() => onClick?.Invoke());

            var txt = CreateText(text, Vector2.zero, 13, Color.white);
            txt.transform.SetParent(go.transform, false);
            txt.rectTransform.sizeDelta = size;
            return btn;
        }
    }
}
