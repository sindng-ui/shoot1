using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Hub;
using HappyShoot.View.UI;
using HappyShoot.View.UI.Core;
using HappyShoot.View.Utils;

namespace HappyShoot.View.Hub
{
    /// <summary>
    /// High-craft Zero-Blur Playable Hub HUD mounted on UiLayer.Popup (subPriority 5, immune to combat HudMasterScale).
    /// Features GPU-only 9-Slice fantasy frames, sprite wallet badges, Royal Header Banner with interactive
    /// Destination & Squad chips, modal-aware interact prompt suppression (zero overlap), and beveled quick bar.
    /// </summary>
    public sealed class HubSanctuaryHudView : MonoBehaviour
    {
        private GameObject _rootGo;
        private HubHudTopBarBuilder.TopBarRefs _topBar;

        private GameObject _promptGo;
        private TMP_Text _promptText;
        private Button _promptButton;
        private Image _promptBg;
        private bool _hasActivePrompt;
        private bool _isPromptSuppressed;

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
        private Image _quickLaunchBtnBg;

        private Action _onInteractClicked;
        private Action _onOpenForge;
        private Action _onOpenShop;
        private Action _onOpenConstellation;
        private Action _onOpenAchievements;
        private Action _onQuickLaunch;
        private Action _onOpenSettings;
        private Action _onQuitGame;
        private Action _onCycleLeader;
        private Action _onOpenDestinationPicker;
        private Action _onOpenSquadLoadout;

        public Image TopBannerImage => _topBar.TopBannerImage;
        public Image WalletCapsuleImage => _topBar.WalletCapsuleImage;
        public bool IsPromptVisible => _promptGo != null && _promptGo.activeSelf;

        public void Initialize(
            Action onInteractClicked,
            Action onOpenForge,
            Action onOpenShop,
            Action onOpenConstellation,
            Action onOpenAchievements,
            Action onQuickLaunch,
            Action onOpenSettings,
            Action onQuitGame,
            Action onCycleLeader)
        {
            Initialize(
                onInteractClicked, onOpenForge, onOpenShop, onOpenConstellation,
                onOpenAchievements, onQuickLaunch, onOpenSettings, onQuitGame,
                onCycleLeader, onOpenDestinationPicker: null, onOpenSquadLoadout: null);
        }

        public void Initialize(
            Action onInteractClicked,
            Action onOpenForge,
            Action onOpenShop,
            Action onOpenConstellation,
            Action onOpenAchievements,
            Action onQuickLaunch,
            Action onOpenSettings,
            Action onQuitGame,
            Action onCycleLeader,
            Action onOpenDestinationPicker,
            Action onOpenSquadLoadout)
        {
            _onInteractClicked = onInteractClicked;
            _onOpenForge = onOpenForge;
            _onOpenShop = onOpenShop;
            _onOpenConstellation = onOpenConstellation;
            _onOpenAchievements = onOpenAchievements;
            _onQuickLaunch = onQuickLaunch;
            _onOpenSettings = onOpenSettings;
            _onQuitGame = onQuitGame;
            _onCycleLeader = onCycleLeader;
            _onOpenDestinationPicker = onOpenDestinationPicker ?? onQuickLaunch;
            _onOpenSquadLoadout = onOpenSquadLoadout ?? onCycleLeader;

            BuildUi();
        }

        public void SetVisible(bool visible)
        {
            if (_rootGo != null) _rootGo.SetActive(visible);
        }

        public void RefreshWallet(int gold, int ruby, int emerald, int amethyst)
        {
            if (_topBar.GoldText != null) _topBar.GoldText.text = $"{gold:N0} G";
            if (_topBar.RubyText != null) _topBar.RubyText.text = ruby.ToString();
            if (_topBar.EmeraldText != null) _topBar.EmeraldText.text = emerald.ToString();
            if (_topBar.AmethystText != null) _topBar.AmethystText.text = amethyst.ToString();
        }

        public void RefreshDestinationBanner(MainMenuLaunchTarget target, int ascensionTier)
        {
            string destName = HubExpeditionPreferences.GetDestinationDisplayName(target);
            Color accent = HubExpeditionPreferences.GetDestinationAccentColor(target);

            if (_topBar.DestChipText != null)
            {
                string ascSuffix = ascensionTier > 0 ? $" · 재앙{ascensionTier}" : string.Empty;
                _topBar.DestChipText.text = $"{UiIconRichText.Tag(UiIconRichText.Portal)} {destName}{ascSuffix} ▾";
            }
            if (_topBar.DestChipBg != null)
            {
                _topBar.DestChipBg.color = Color.Lerp(new Color(0.16f, 0.14f, 0.28f, 0.96f), accent, 0.34f);
            }
            if (_quickLaunchBtnBg != null)
            {
                _quickLaunchBtnBg.color = Color.Lerp(new Color(0.42f, 0.20f, 0.72f, 0.98f), accent, 0.35f);
            }
        }

        public void RefreshLeaderBanner(CharacterClassType leaderClass, string startSkillId)
        {
            if (_topBar.SquadChipText == null) return;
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
            _topBar.SquadChipText.text = $"{leaderName} · {skillLabel} ▾";
        }

        public void RefreshAlerts(in HubBadgeSnapshot badges)
        {
            if (_forgeDot != null) _forgeDot.gameObject.SetActive(badges.HasForgeAlert);
            if (_shopDot != null) _shopDot.gameObject.SetActive(badges.HasShopAlert);
            if (_achDot != null) _achDot.gameObject.SetActive(badges.UnclaimedAchievements > 0);

            if (_constellationBtnBg != null)
            {
                _constellationBtnBg.color = badges.HasConstellationUnlocked
                    ? new Color(0.32f, 0.22f, 0.56f, 0.96f)
                    : new Color(0.18f, 0.20f, 0.26f, 0.90f);
            }
            if (_constellationBtnLabel != null)
            {
                _constellationBtnLabel.text = badges.HasConstellationUnlocked
                    ? UiIconRichText.WithIcon(UiIconRichText.Star, "성좌")
                    : UiIconRichText.WithIcon(UiIconRichText.Lock, "성좌");
            }
        }

        public void SetPromptSuppressed(bool suppressed)
        {
            _isPromptSuppressed = suppressed;
            ApplyPromptVisibility();
        }

        public void SetPrompt(
            HubFacilityDefinition facility,
            bool isLocked,
            MainMenuLaunchTarget selectedTarget = MainMenuLaunchTarget.Act1,
            bool showDestinationChangeHint = false)
        {
            if (_promptGo == null) return;
            if (facility == null)
            {
                _hasActivePrompt = false;
                ApplyPromptVisibility();
                return;
            }

            _hasActivePrompt = true;
            string keyBadge = InputDevicePromptHelper.IsTouchMode ? "[터치]" : "[E]";
            if (isLocked)
            {
                _promptText.text = $"{UiIconRichText.Tag(UiIconRichText.Lock)} {facility.DisplayName} — 3보스 클리어 시 개방";
                _promptBg.color = new Color(0.22f, 0.20f, 0.28f, 0.95f);
            }
            else if (facility.Type == HubFacilityType.BattlePortal)
            {
                string destName = HubExpeditionPreferences.GetDestinationDisplayName(selectedTarget);
                string changeSuffix = (!InputDevicePromptHelper.IsTouchMode && showDestinationChangeHint)
                    ? "   <color=#B8C8E8>|   [R] 전장 변경</color>"
                    : string.Empty;
                _promptText.text = $"{keyBadge}  <color=#FFE677>{destName} 즉시 출격</color>{changeSuffix}";
                Color accent = HubExpeditionPreferences.GetDestinationAccentColor(selectedTarget);
                _promptBg.color = Color.Lerp(new Color(0.26f, 0.14f, 0.48f, 0.96f), accent, 0.28f);
            }
            else
            {
                _promptText.text = $"{keyBadge}  <color=#FFE677>{facility.DisplayName}</color>  —  {facility.PromptVerb}";
                _promptBg.color = new Color(0.14f, 0.18f, 0.30f, 0.96f);
            }

            ApplyPromptVisibility();
        }

        private void ApplyPromptVisibility()
        {
            if (_promptGo == null) return;
            bool shouldShow = _hasActivePrompt && !_isPromptSuppressed;
            if (_promptGo.activeSelf != shouldShow)
            {
                _promptGo.SetActive(shouldShow);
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
            canvasMgr.Mount(UiLayer.Popup, rt, subPriority: 5, insideSafeArea: true);

            _topBar = HubHudTopBarBuilder.Build(rt, () => _onOpenDestinationPicker?.Invoke(), () => _onOpenSquadLoadout?.Invoke());
            BuildTrainingDpsPill(rt);
            BuildBottomPrompt(rt);
            BuildQuickBar(rt);
            BuildToastBanner(rt);
        }

        private void BuildTrainingDpsPill(Transform parent)
        {
            _dpsPanelGo = CreateSlicedPanel(parent, "HubTrainingDpsPill",
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-20f, -16f), new Vector2(240f, 98f),
                HubUiSkinHelper.GemCapsuleFrame, new Color(0.16f, 0.12f, 0.26f, 0.95f));

            var head = UiTextFactory.Create(_dpsPanelGo.transform, "Head",
                UiIconRichText.WithIcon(UiIconRichText.Fire, "훈련장 실전 테스트"), 13.5f,
                TextAlignmentOptions.Center,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -8f), new Vector2(220f, 20f),
                new Color(1.0f, 0.86f, 0.38f, 1f), FontStyles.Bold);
            head.raycastTarget = false;

            _dpsValueText = UiTextFactory.Create(_dpsPanelGo.transform, "DpsValue", "10초 DPS: 0", 17f,
                TextAlignmentOptions.Center,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -32f), new Vector2(220f, 24f),
                Color.white, FontStyles.Bold);
            _dpsValueText.raycastTarget = false;

            _dpsTotalText = UiTextFactory.Create(_dpsPanelGo.transform, "DpsTotal", "누적 피해: 0", 12.5f,
                TextAlignmentOptions.Center,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 28f), new Vector2(220f, 18f),
                new Color(0.78f, 0.86f, 0.96f, 0.92f));
            _dpsTotalText.raycastTarget = false;

            var swapBtn = CreateSlicedButton(_dpsPanelGo.transform, "BtnSwapLeaderQuick",
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 6f), new Vector2(180f, 22f),
                new Color(0.28f, 0.24f, 0.46f, 0.96f), () => _onCycleLeader?.Invoke());
            UiTextFactory.CreateStretch(swapBtn.transform, "Lbl", "리더 교체 (1/2/3)", 11.5f, Color.white).raycastTarget = false;

            _dpsPanelGo.SetActive(false);
        }

        private void BuildBottomPrompt(Transform parent)
        {
            _promptGo = new GameObject("HubInteractPrompt", typeof(RectTransform));
            _promptGo.transform.SetParent(parent, false);
            var rt = _promptGo.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0f);
            rt.anchoredPosition = new Vector2(0f, 82f);
            rt.sizeDelta = new Vector2(450f, 52f);

            _promptBg = _promptGo.AddComponent<Image>();
            HubUiSkinHelper.ApplySliced(_promptBg, HubUiSkinHelper.CrystalPillButton, new Color(0.14f, 0.18f, 0.30f, 0.96f));

            _promptButton = _promptGo.AddComponent<Button>();
            _promptButton.targetGraphic = _promptBg;
            _promptButton.onClick.AddListener(() => _onInteractClicked?.Invoke());

            _promptText = UiTextFactory.CreateStretch(_promptGo.transform, "PromptText", "", 16f, Color.white, TextAlignmentOptions.Center, FontStyles.Bold, withOutline: true);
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
            rt.sizeDelta = new Vector2(746f, 50f);

            const float w = 96f;
            const float gap = 8f;
            float x = 0f;

            CreateQuickButton(barGo.transform, "QForge", x, w, UiIconRichText.WithIcon(UiIconRichText.Forge, "대장간"),
                new Color(0.60f, 0.36f, 0.14f, 0.96f), () => _onOpenForge?.Invoke(), out _forgeDot);
            x += w + gap;

            CreateQuickButton(barGo.transform, "QShop", x, w, UiIconRichText.WithIcon(UiIconRichText.Shop, "강화"),
                new Color(0.18f, 0.42f, 0.68f, 0.96f), () => _onOpenShop?.Invoke(), out _shopDot);
            x += w + gap;

            var constBtn = CreateQuickButton(barGo.transform, "QStar", x, w, UiIconRichText.WithIcon(UiIconRichText.Star, "성좌"),
                new Color(0.32f, 0.22f, 0.56f, 0.96f), () => _onOpenConstellation?.Invoke(), out _);
            _constellationBtnBg = constBtn.GetComponent<Image>();
            _constellationBtnLabel = constBtn.GetComponentInChildren<TMP_Text>();
            x += w + gap;

            CreateQuickButton(barGo.transform, "QAch", x, w, UiIconRichText.WithIcon(UiIconRichText.Trophy, "과제"),
                new Color(0.52f, 0.38f, 0.14f, 0.96f), () => _onOpenAchievements?.Invoke(), out _achDot);
            x += w + gap;

            var launchBtn = CreateQuickButton(barGo.transform, "QPortal", x, 126f, UiIconRichText.WithIcon(UiIconRichText.Portal, "빠른출격"),
                new Color(0.50f, 0.22f, 0.80f, 0.98f), () => _onQuickLaunch?.Invoke(), out _);
            _quickLaunchBtnBg = launchBtn.GetComponent<Image>();
            x += 126f + gap;

            CreateQuickButton(barGo.transform, "QSet", x, 88f, UiIconRichText.WithIcon(UiIconRichText.Settings, "설정"),
                new Color(0.22f, 0.28f, 0.40f, 0.96f), () => _onOpenSettings?.Invoke(), out _);
            x += 88f + gap;

            CreateQuickButton(barGo.transform, "QQuit", x, 80f, UiIconRichText.WithIcon(UiIconRichText.Exit, "종료"),
                new Color(0.48f, 0.18f, 0.22f, 0.96f), () => _onQuitGame?.Invoke(), out _);
        }

        private GameObject CreateQuickButton(Transform parent, string name, float x, float w, string label,
            Color bgColor, Action onClick, out Image alertDot)
        {
            var go = CreateSlicedButton(parent, name,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(x, 0f), new Vector2(w, 46f), bgColor, onClick);
            var txt = UiTextFactory.CreateStretch(go.transform, "Label", label, 13.5f, Color.white, TextAlignmentOptions.Center, FontStyles.Bold, withOutline: true);
            txt.raycastTarget = false;

            var dotGo = new GameObject("AlertDot", typeof(RectTransform));
            dotGo.transform.SetParent(go.transform, false);
            var dotRt = dotGo.GetComponent<RectTransform>();
            dotRt.anchorMin = dotRt.anchorMax = dotRt.pivot = new Vector2(1f, 1f);
            dotRt.anchoredPosition = new Vector2(-4f, -4f);
            dotRt.sizeDelta = new Vector2(12f, 12f);
            alertDot = dotGo.AddComponent<Image>();
            alertDot.sprite = FantasyUiSkinHelper.IndicatorBadge;
            alertDot.color = new Color(1.0f, 0.84f, 0.14f, 1f);
            alertDot.raycastTarget = false;
            dotGo.SetActive(false);

            return go;
        }

        private void BuildToastBanner(Transform parent)
        {
            _toastGo = CreateSlicedPanel(parent, "HubToastBanner",
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -104f), new Vector2(480f, 40f),
                HubUiSkinHelper.GemCapsuleFrame, new Color(0.16f, 0.13f, 0.28f, 0.96f));
            _toastText = UiTextFactory.CreateStretch(_toastGo.transform, "ToastText", "", 14.5f, new Color(1.0f, 0.92f, 0.55f));
            _toastText.raycastTarget = false;
            _toastGo.SetActive(false);
        }

        private static GameObject CreateSlicedPanel(Transform parent, string name,
            Vector2 aMin, Vector2 aMax, Vector2 pivot, Vector2 pos, Vector2 size, Sprite skin, Color bg)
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
            HubUiSkinHelper.ApplySliced(img, skin, bg);
            img.raycastTarget = false;
            return go;
        }

        private static GameObject CreateSlicedButton(Transform parent, string name,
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
            HubUiSkinHelper.ApplySliced(img, HubUiSkinHelper.CrystalPillButton, bg);
            var btn = go.AddComponent<Button>();
            btn.targetGraphic = img;
            btn.onClick.AddListener(() => onClick?.Invoke());
            return go;
        }
    }
}
