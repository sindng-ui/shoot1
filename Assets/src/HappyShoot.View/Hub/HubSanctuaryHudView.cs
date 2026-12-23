using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Hub;
using HappyShoot.View.UI.Core;
using HappyShoot.View.Utils;

namespace HappyShoot.View.Hub
{
    /// <summary>
    /// Zero-Blur Playable Hub HUD mounted on UiLayer.Hud SafeAreaRoot.
    /// Provides top-left wallet capsule, top-center sanctuary banner & active leader hint,
    /// bottom-center context interact button, bottom-right slim 1-click quick bar,
    /// and top-right live 10-second Training Yard DPS pill.
    /// </summary>
    public sealed class HubSanctuaryHudView : MonoBehaviour
    {
        private GameObject _rootGo;
        private TMP_Text _walletText;
        private TMP_Text _leaderBannerText;

        private GameObject _promptGo;
        private TMP_Text _promptText;
        private Button _promptButton;
        private Image _promptBg;

        private GameObject _dpsPanelGo;
        private TMP_Text _dpsValueText;
        private TMP_Text _dpsTotalText;
        private int _cachedDpsInt = -1;
        private int _cachedTotalDmgInt = -1;

        private GameObject _toastGo;
        private TMP_Text _toastText;
        private float _toastTimer;

        private Image _forgeDot;
        private Image _shopDot;
        private Image _achDot;
        private Image _constellationBtnBg;
        private TMP_Text _constellationBtnLabel;

        private Action _onInteractClicked;
        private Action _onOpenForge;
        private Action _onOpenShop;
        private Action _onOpenConstellation;
        private Action _onOpenAchievements;
        private Action _onOpenPortalGate;
        private Action _onOpenSettings;
        private Action _onQuitGame;
        private Action _onCycleLeader;

        public void Initialize(
            Action onInteractClicked,
            Action onOpenForge,
            Action onOpenShop,
            Action onOpenConstellation,
            Action onOpenAchievements,
            Action onOpenPortalGate,
            Action onOpenSettings,
            Action onQuitGame,
            Action onCycleLeader)
        {
            _onInteractClicked = onInteractClicked;
            _onOpenForge = onOpenForge;
            _onOpenShop = onOpenShop;
            _onOpenConstellation = onOpenConstellation;
            _onOpenAchievements = onOpenAchievements;
            _onOpenPortalGate = onOpenPortalGate;
            _onOpenSettings = onOpenSettings;
            _onQuitGame = onQuitGame;
            _onCycleLeader = onCycleLeader;

            BuildUi();
        }

        public void SetVisible(bool visible)
        {
            if (_rootGo != null) _rootGo.SetActive(visible);
        }

        public void RefreshWallet(int gold, int ruby, int emerald, int amethyst)
        {
            if (_walletText == null) return;
            _walletText.text =
                $"{UiIconRichText.Tag(UiIconRichText.Gold)} <color=#FFE066>{gold:N0} G</color>   " +
                $"{UiIconRichText.Tag(UiIconRichText.Ruby)} {ruby}  " +
                $"{UiIconRichText.Tag(UiIconRichText.Emerald)} {emerald}  " +
                $"{UiIconRichText.Tag(UiIconRichText.Amethyst)} {amethyst}";
        }

        public void RefreshLeaderBanner(CharacterClassType leaderClass, string startSkillId)
        {
            if (_leaderBannerText == null) return;
            string leaderName = leaderClass switch
            {
                CharacterClassType.Warrior => UiIconRichText.WithIcon(UiIconRichText.Warrior, "전사"),
                CharacterClassType.Ranger => UiIconRichText.WithIcon(UiIconRichText.Ranger, "궁수"),
                _ => UiIconRichText.WithIcon(UiIconRichText.Wizard, "대마법사")
            };
            string skillLabel = startSkillId switch
            {
                "blizzard" => "블리자드",
                "chain_lightning" => "연쇄 번개",
                _ => "화염구"
            };
            _leaderBannerText.text = $"선발: {leaderName} ({skillLabel})  |  WASD 이동 · Space 대시 · 1/2/3 교대 · E 상호작용";
        }

        public void RefreshAlerts(in HubBadgeSnapshot badges)
        {
            if (_forgeDot != null) _forgeDot.gameObject.SetActive(badges.HasForgeAlert);
            if (_shopDot != null) _shopDot.gameObject.SetActive(badges.HasShopAlert);
            if (_achDot != null) _achDot.gameObject.SetActive(badges.UnclaimedAchievements > 0);

            if (_constellationBtnBg != null)
            {
                _constellationBtnBg.color = badges.HasConstellationUnlocked
                    ? new Color(0.32f, 0.22f, 0.56f, 0.94f)
                    : new Color(0.18f, 0.19f, 0.24f, 0.88f);
            }
            if (_constellationBtnLabel != null)
            {
                _constellationBtnLabel.text = badges.HasConstellationUnlocked
                    ? UiIconRichText.WithIcon(UiIconRichText.Star, "성좌")
                    : UiIconRichText.WithIcon(UiIconRichText.Lock, "성좌");
            }
        }

        public void SetPrompt(HubFacilityDefinition facility, bool isLocked)
        {
            if (_promptGo == null) return;
            if (facility == null)
            {
                if (_promptGo.activeSelf) _promptGo.SetActive(false);
                return;
            }

            if (!_promptGo.activeSelf) _promptGo.SetActive(true);
            string keyBadge = InputDevicePromptHelper.IsTouchMode ? "[터치]" : "[E]";
            if (isLocked)
            {
                _promptText.text = $"{UiIconRichText.Tag(UiIconRichText.Lock)} {facility.DisplayName} — 3보스 클리어 시 개방";
                _promptBg.color = new Color(0.22f, 0.20f, 0.28f, 0.94f);
            }
            else
            {
                _promptText.text = $"{keyBadge}  <color=#FFE677>{facility.DisplayName}</color>  —  {facility.PromptVerb}";
                _promptBg.color = facility.Type == HubFacilityType.BattlePortal
                    ? new Color(0.36f, 0.16f, 0.64f, 0.96f)
                    : new Color(0.11f, 0.16f, 0.28f, 0.95f);
            }
        }

        public void SetTrainingDpsVisible(bool visible)
        {
            if (_dpsPanelGo != null && _dpsPanelGo.activeSelf != visible)
            {
                _dpsPanelGo.SetActive(visible);
            }
        }

        public void UpdateTrainingDps(float rollingDps, float totalDamage)
        {
            if (_dpsPanelGo == null || !_dpsPanelGo.activeSelf) return;
            int dpsInt = Mathf.RoundToInt(rollingDps);
            int totalInt = Mathf.RoundToInt(totalDamage);

            if (_cachedDpsInt != dpsInt && _dpsValueText != null)
            {
                _cachedDpsInt = dpsInt;
                _dpsValueText.SetText("10초 DPS: {0}", dpsInt);
            }
            if (_cachedTotalDmgInt != totalInt && _dpsTotalText != null)
            {
                _cachedTotalDmgInt = totalInt;
                _dpsTotalText.SetText("누적 피해: {0}", totalInt);
            }
        }

        public void ShowToast(string message, float duration = 2.4f)
        {
            if (_toastGo == null || _toastText == null) return;
            _toastText.text = message;
            _toastGo.SetActive(true);
            _toastTimer = duration;
        }

        private void Update()
        {
            if (_toastTimer > 0f)
            {
                _toastTimer -= Time.unscaledDeltaTime;
                if (_toastTimer <= 0f && _toastGo != null)
                {
                    _toastGo.SetActive(false);
                }
            }
        }

        private void BuildUi()
        {
            var canvasMgr = UiCanvasManager.EnsureInitialized();
            _rootGo = new GameObject("HubSanctuaryHudRoot", typeof(RectTransform));
            var rt = _rootGo.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            // Mount on UiLayer.Popup (1920x1080 fixed SafeArea, subPriority 5 below all modals 45~92)
            // so combat HudMasterScale zooming never clips the Hub HUD edges!
            canvasMgr.Mount(UiLayer.Popup, rt, subPriority: 5, insideSafeArea: true);

            BuildTopLeftWallet(rt);
            BuildTopCenterBanner(rt);
            BuildTrainingDpsPill(rt);
            BuildBottomPrompt(rt);
            BuildQuickBar(rt);
            BuildToastBanner(rt);
        }

        private void BuildTopLeftWallet(Transform parent)
        {
            var panel = CreatePanel(parent, "HubWalletCapsule",
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(24f, -18f), new Vector2(430f, 48f),
                new Color(0.06f, 0.08f, 0.16f, 0.90f));
            var ol = panel.AddComponent<Outline>();
            ol.effectColor = new Color(0.45f, 0.52f, 0.78f, 0.45f);
            ol.effectDistance = new Vector2(1.5f, -1.5f);
            _walletText = UiTextFactory.CreateStretch(panel.transform, "WalletText", "", 17f, Color.white);
            _walletText.raycastTarget = false;
        }

        private void BuildTopCenterBanner(Transform parent)
        {
            var panel = CreatePanel(parent, "HubTitleBanner",
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -16f), new Vector2(640f, 64f),
                new Color(0.06f, 0.05f, 0.15f, 0.86f));
            var ol = panel.AddComponent<Outline>();
            ol.effectColor = new Color(0.58f, 0.44f, 0.90f, 0.50f);
            ol.effectDistance = new Vector2(1.5f, -1.5f);

            var title = UiTextFactory.Create(panel.transform, "Title",
                UiIconRichText.WithIcon(UiIconRichText.Star, "경계의 세계수 섬"), 22f,
                TextAlignmentOptions.Center,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -6f), new Vector2(600f, 28f),
                new Color(0.90f, 0.84f, 1.0f, 1f), FontStyles.Bold, withOutline: true);
            title.raycastTarget = false;

            _leaderBannerText = UiTextFactory.Create(panel.transform, "LeaderHint", "", 14f,
                TextAlignmentOptions.Center,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 6f), new Vector2(620f, 22f),
                new Color(0.96f, 0.91f, 0.62f, 0.96f), FontStyles.Bold);
            _leaderBannerText.raycastTarget = false;
        }

        private void BuildTrainingDpsPill(Transform parent)
        {
            _dpsPanelGo = CreatePanel(parent, "HubTrainingDpsPill",
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-18f, -16f), new Vector2(236f, 92f),
                new Color(0.14f, 0.08f, 0.22f, 0.92f));

            var head = UiTextFactory.Create(_dpsPanelGo.transform, "Head",
                UiIconRichText.WithIcon(UiIconRichText.Fire, "훈련장 실전 테스트"), 13.5f,
                TextAlignmentOptions.Center,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -6f), new Vector2(220f, 20f),
                new Color(1.0f, 0.85f, 0.35f, 1f), FontStyles.Bold);
            head.raycastTarget = false;

            _dpsValueText = UiTextFactory.Create(_dpsPanelGo.transform, "DpsValue", "10초 DPS: 0", 17f,
                TextAlignmentOptions.Center,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -30f), new Vector2(220f, 24f),
                Color.white, FontStyles.Bold);
            _dpsValueText.raycastTarget = false;

            _dpsTotalText = UiTextFactory.Create(_dpsPanelGo.transform, "DpsTotal", "누적 피해: 0", 12.5f,
                TextAlignmentOptions.Center,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 26f), new Vector2(220f, 18f),
                new Color(0.78f, 0.86f, 0.96f, 0.92f));
            _dpsTotalText.raycastTarget = false;

            var swapBtn = CreateButton(_dpsPanelGo.transform, "BtnSwapLeaderQuick",
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 4f), new Vector2(180f, 20f),
                new Color(0.28f, 0.24f, 0.44f, 0.95f), () => _onCycleLeader?.Invoke());
            UiTextFactory.CreateStretch(swapBtn.transform, "Lbl", "리더 교체 (1/2/3)", 11.5f, Color.white).raycastTarget = false;

            _dpsPanelGo.SetActive(false);
        }

        private void BuildBottomPrompt(Transform parent)
        {
            _promptGo = new GameObject("HubInteractPrompt", typeof(RectTransform));
            _promptGo.transform.SetParent(parent, false);
            var rt = _promptGo.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0f);
            rt.anchoredPosition = new Vector2(0f, 78f);
            rt.sizeDelta = new Vector2(400f, 52f);

            _promptBg = _promptGo.AddComponent<Image>();
            _promptBg.sprite = SpriteHelper.GetOrCreateWhiteSprite();
            _promptBg.color = new Color(0.11f, 0.16f, 0.28f, 0.95f);

            var outline = _promptGo.AddComponent<Outline>();
            outline.effectColor = new Color(0.60f, 0.90f, 1.0f, 0.72f);
            outline.effectDistance = new Vector2(2f, -2f);

            _promptButton = _promptGo.AddComponent<Button>();
            _promptButton.targetGraphic = _promptBg;
            _promptButton.onClick.AddListener(() => _onInteractClicked?.Invoke());

            _promptText = UiTextFactory.CreateStretch(_promptGo.transform, "PromptText", "", 16f, Color.white);
            _promptText.raycastTarget = false;
            _promptGo.SetActive(false);
        }

        private void BuildQuickBar(Transform parent)
        {
            var barGo = new GameObject("HubQuickBar", typeof(RectTransform));
            barGo.transform.SetParent(parent, false);
            var rt = barGo.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(1f, 0f);
            rt.anchoredPosition = new Vector2(-22f, 18f);
            rt.sizeDelta = new Vector2(740f, 50f);

            const float w = 96f;
            const float gap = 8f;
            float x = 0f;

            var forgeBtn = CreateQuickButton(barGo.transform, "QForge", x, w, UiIconRichText.WithIcon(UiIconRichText.Forge, "대장간"),
                new Color(0.62f, 0.36f, 0.12f, 0.94f), () => _onOpenForge?.Invoke(), out _forgeDot);
            x += w + gap;

            CreateQuickButton(barGo.transform, "QShop", x, w, UiIconRichText.WithIcon(UiIconRichText.Shop, "강화"),
                new Color(0.18f, 0.40f, 0.66f, 0.94f), () => _onOpenShop?.Invoke(), out _shopDot);
            x += w + gap;

            var constBtn = CreateQuickButton(barGo.transform, "QStar", x, w, UiIconRichText.WithIcon(UiIconRichText.Star, "성좌"),
                new Color(0.32f, 0.22f, 0.56f, 0.94f), () => _onOpenConstellation?.Invoke(), out _);
            _constellationBtnBg = constBtn.GetComponent<Image>();
            _constellationBtnLabel = constBtn.GetComponentInChildren<TMP_Text>();
            x += w + gap;

            CreateQuickButton(barGo.transform, "QAch", x, w, UiIconRichText.WithIcon(UiIconRichText.Trophy, "과제"),
                new Color(0.50f, 0.36f, 0.12f, 0.94f), () => _onOpenAchievements?.Invoke(), out _achDot);
            x += w + gap;

            CreateQuickButton(barGo.transform, "QPortal", x, 120f, UiIconRichText.WithIcon(UiIconRichText.Portal, "빠른출격"),
                new Color(0.50f, 0.22f, 0.80f, 0.96f), () => _onOpenPortalGate?.Invoke(), out _);
            x += 120f + gap;

            CreateQuickButton(barGo.transform, "QSet", x, 88f, UiIconRichText.WithIcon(UiIconRichText.Settings, "설정"),
                new Color(0.20f, 0.25f, 0.36f, 0.94f), () => _onOpenSettings?.Invoke(), out _);
            x += 88f + gap;

            CreateQuickButton(barGo.transform, "QQuit", x, 80f, UiIconRichText.WithIcon(UiIconRichText.Exit, "종료"),
                new Color(0.45f, 0.16f, 0.20f, 0.94f), () => _onQuitGame?.Invoke(), out _);

            if (forgeBtn != null) { /* silence unused warning */ }
        }

        private GameObject CreateQuickButton(Transform parent, string name, float x, float w, string label,
            Color bgColor, Action onClick, out Image alertDot)
        {
            var go = CreateButton(parent, name,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(x, 0f), new Vector2(w, 46f), bgColor, onClick);
            var txt = UiTextFactory.CreateStretch(go.transform, "Label", label, 13.5f, Color.white);
            txt.raycastTarget = false;

            var dotGo = new GameObject("AlertDot", typeof(RectTransform));
            dotGo.transform.SetParent(go.transform, false);
            var dotRt = dotGo.GetComponent<RectTransform>();
            dotRt.anchorMin = dotRt.anchorMax = dotRt.pivot = new Vector2(1f, 1f);
            dotRt.anchoredPosition = new Vector2(-4f, -4f);
            dotRt.sizeDelta = new Vector2(12f, 12f);
            alertDot = dotGo.AddComponent<Image>();
            alertDot.sprite = SpriteHelper.GetOrCreateWhiteSprite();
            alertDot.color = new Color(1.0f, 0.84f, 0.14f, 1f);
            alertDot.raycastTarget = false;
            dotGo.SetActive(false);

            return go;
        }

        private void BuildToastBanner(Transform parent)
        {
            _toastGo = CreatePanel(parent, "HubToastBanner",
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -82f), new Vector2(460f, 40f),
                new Color(0.14f, 0.11f, 0.24f, 0.94f));
            _toastText = UiTextFactory.CreateStretch(_toastGo.transform, "ToastText", "", 14.5f, new Color(1.0f, 0.92f, 0.55f));
            _toastText.raycastTarget = false;
            _toastGo.SetActive(false);
        }

        private static GameObject CreatePanel(Transform parent, string name,
            Vector2 aMin, Vector2 aMax, Vector2 pivot, Vector2 pos, Vector2 size, Color bg)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = aMin;
            rt.anchorMax = aMax;
            rt.pivot = pivot;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            var img = go.AddComponent<Image>();
            img.sprite = SpriteHelper.GetOrCreateWhiteSprite();
            img.color = bg;
            img.raycastTarget = false;
            return go;
        }

        private static GameObject CreateButton(Transform parent, string name,
            Vector2 aMin, Vector2 aMax, Vector2 pivot, Vector2 pos, Vector2 size, Color bg, Action onClick)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = aMin;
            rt.anchorMax = aMax;
            rt.pivot = pivot;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            var img = go.AddComponent<Image>();
            img.sprite = SpriteHelper.GetOrCreateWhiteSprite();
            img.color = bg;
            var btn = go.AddComponent<Button>();
            btn.targetGraphic = img;
            btn.onClick.AddListener(() => onClick?.Invoke());
            return go;
        }
    }
}
