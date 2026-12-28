using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using HappyShoot.Domain.Achievements;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.Gems;
using HappyShoot.Domain.Progression;
using HappyShoot.Domain.Save;
using HappyShoot.View.UI;
using HappyShoot.View.UI.Core;

namespace HappyShoot.View.Hub
{
    /// <summary>
    /// Slim, high-craft Zero-Blur 9-Slice Expedition Destination & Ascension Picker Modal.
    /// Opened ONLY on demand (via top-center Destination chip or pressing [R] near the Battle Portal),
    /// keeping direct portal entry 100% instant with zero blocking popups.
    /// </summary>
    public sealed class HubPortalGateUiView : MonoBehaviour
    {
        private GameObject _modalRoot;
        private RectTransform _frameRt;
        private Image _frameBg;
        private UnifiedSaveManager _saveManager;

        private readonly Button[] _actButtons = new Button[6];
        private readonly Image[] _actBgs = new Image[6];
        private readonly TMP_Text[] _actLabels = new TMP_Text[6];
        private readonly HubAscensionSectionBuilder _ascensionSection = new HubAscensionSectionBuilder();
        private GameObject _blessingRowGo;
        private readonly Image[] _blessingBgs = new Image[4];

        private Image _launchBtnBg;
        private TMP_Text _launchBtnText;

        private Action _onInstantLaunchRequested;
        private Action<MainMenuLaunchTarget> _onDestinationChanged;
        private Action _onOpenChallengeRequested;

        public bool IsOpen => _modalRoot != null && _modalRoot.activeSelf;
        public Image FrameImage => _frameBg;
        public GameObject EndlessBlessingRow => _blessingRowGo;
        public event Action OnClosed;

        public void SetOpenChallengeCallback(Action onOpenChallenge) => _onOpenChallengeRequested = onOpenChallenge;

        public void Initialize(
            UnifiedSaveManager saveManager,
            AchievementManager achievementManager,
            Action onInstantLaunchRequested,
            Action<MainMenuLaunchTarget> onDestinationChanged = null)
        {
            _saveManager = saveManager;
            _onInstantLaunchRequested = onInstantLaunchRequested;
            _onDestinationChanged = onDestinationChanged;
            BuildUi();
            Hide();
        }

        public void Show()
        {
            if (_modalRoot == null) return;
            _modalRoot.SetActive(true);
            RefreshAllStates();
            UiMotionHelper.TriggerSpringPopIn(_frameRt, 0f, 0.18f);
        }

        public void Hide()
        {
            if (_modalRoot != null && _modalRoot.activeSelf)
            {
                _modalRoot.SetActive(false);
                OnClosed?.Invoke();
            }
        }

        public void RefreshAllStates()
        {
            RefreshActButtons();
            RefreshEndlessBlessingRow();
            _ascensionSection.Refresh(HubExpeditionPreferences.IsDevMode);
            RefreshLaunchButtonLabel();
        }

        private void BuildUi()
        {
            var canvasMgr = UiCanvasManager.EnsureInitialized();
            _modalRoot = canvasMgr.CreateModalRoot(
                UiLayer.Popup, "HubPortalGateModal", subPriority: 45,
                backdropColor: new Color(0.02f, 0.02f, 0.08f, 0.74f),
                out var safeRoot,
                clickableBackdrop: true,
                onBackdropClick: Hide);

            var frameGo = new GameObject("GateFrame", typeof(RectTransform));
            frameGo.transform.SetParent(safeRoot, false);
            _frameRt = frameGo.GetComponent<RectTransform>();
            _frameRt.anchorMin = _frameRt.anchorMax = _frameRt.pivot = new Vector2(0.5f, 0.5f);
            _frameRt.sizeDelta = new Vector2(790f, 462f);

            _frameBg = frameGo.AddComponent<Image>();
            HubUiSkinHelper.ApplySliced(_frameBg, HubUiSkinHelper.OrnateModalFrame, new Color(0.11f, 0.10f, 0.20f, 0.98f));
            var blocker = frameGo.AddComponent<Button>();
            blocker.transition = Selectable.Transition.None;

            UiTextFactory.Create(frameGo.transform, "Title",
                UiIconRichText.WithIcon(UiIconRichText.Portal, "출격 전장 & 재앙 계약 선택"), 25f,
                TextAlignmentOptions.Left,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(30f, -22f), new Vector2(600f, 36f),
                new Color(1.0f, 0.92f, 0.65f, 1f), FontStyles.Bold, withOutline: true).raycastTarget = false;

            var closeBtn = CreateBtn(frameGo.transform, "BtnClose",
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-24f, -20f), new Vector2(48f, 40f),
                new Color(0.58f, 0.18f, 0.22f, 0.96f), Hide);
            UiTextFactory.CreateStretch(closeBtn.transform, "Lbl", UiIconRichText.Tag(UiIconRichText.Cross), 18f, Color.white).raycastTarget = false;

            var challengeBtn = CreateBtn(frameGo.transform, "BtnSeededChallenge",
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-84f, -20f), new Vector2(186f, 40f),
                new Color(0.16f, 0.52f, 0.42f, 0.98f), () => { Hide(); _onOpenChallengeRequested?.Invoke(); });
            UiTextFactory.CreateStretch(challengeBtn.transform, "Lbl",
                UiIconRichText.WithIcon(UiIconRichText.Portal, "오늘의 차원 균열"), 13.5f, Color.white,
                TextAlignmentOptions.Center, FontStyles.Bold, withOutline: false).raycastTarget = false;

            BuildActSelectorRow(frameGo.transform);
            BuildEndlessBlessingRow(frameGo.transform);
            _ascensionSection.Build(frameGo.transform, _saveManager, () => HubExpeditionPreferences.IsDevMode);

            // Bottom action bar: Save Destination vs Launch Immediately
            var saveBtn = CreateBtn(frameGo.transform, "BtnSaveDest",
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(-180f, 26f), new Vector2(280f, 54f),
                new Color(0.22f, 0.30f, 0.46f, 0.98f), Hide);
            UiTextFactory.CreateStretch(saveBtn.transform, "Lbl",
                UiIconRichText.WithIcon(UiIconRichText.Save, "목적지 저장 (포탈 즉시입장)"), 15.5f, Color.white,
                TextAlignmentOptions.Center, FontStyles.Bold, withOutline: true).raycastTarget = false;

            var launchGo = CreateBtn(frameGo.transform, "BtnConfirmLaunch",
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(160f, 26f), new Vector2(340f, 54f),
                new Color(0.52f, 0.24f, 0.86f, 1f), ConfirmLaunchNow);
            _launchBtnBg = launchGo.GetComponent<Image>();
            _launchBtnText = UiTextFactory.CreateStretch(launchGo.transform, "LaunchLbl", "", 18f, Color.white,
                TextAlignmentOptions.Center, FontStyles.Bold, withOutline: true);
            _launchBtnText.raycastTarget = false;
        }

        private void BuildActSelectorRow(Transform parent)
        {
            UiTextFactory.Create(parent, "ActHeader", "전장을 한 번 선택해 두면 북쪽 차원문에 걸어 들어갈 때마다 즉시 출격합니다.", 14f,
                TextAlignmentOptions.Left,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(32f, -72f), new Vector2(720f, 22f),
                new Color(0.84f, 0.90f, 1.0f, 0.92f), FontStyles.Normal).raycastTarget = false;

            MainMenuLaunchTarget[] targets =
            {
                MainMenuLaunchTarget.Act1, MainMenuLaunchTarget.Act2,
                MainMenuLaunchTarget.Act3, MainMenuLaunchTarget.Act4,
                MainMenuLaunchTarget.SideScroll, MainMenuLaunchTarget.Endless
            };
            const float bw = 114f;
            const float gap = 8f;
            float startX = -((bw * 6f + gap * 5f) * 0.5f) + bw * 0.5f;

            for (int i = 0; i < 6; i++)
            {
                var target = targets[i];
                var btnGo = CreateBtn(parent, $"ActBtn_{target}",
                    new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                    new Vector2(startX + i * (bw + gap), -110f), new Vector2(bw, 84f),
                    new Color(0.18f, 0.22f, 0.34f, 0.95f), () => SelectTarget(target));
                _actButtons[i] = btnGo.GetComponent<Button>();
                _actBgs[i] = btnGo.GetComponent<Image>();
                _actLabels[i] = UiTextFactory.CreateStretch(btnGo.transform, "Lbl", "", 14f, Color.white,
                    TextAlignmentOptions.Center, FontStyles.Bold, withOutline: true);
                _actLabels[i].raycastTarget = false;
            }
        }

        private void BuildEndlessBlessingRow(Transform parent)
        {
            _blessingRowGo = new GameObject("EndlessGemBlessingRow", typeof(RectTransform));
            _blessingRowGo.transform.SetParent(parent, false);
            var rt = _blessingRowGo.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(0f, -204f);
            rt.sizeDelta = new Vector2(720f, 38f);

            UiTextFactory.Create(_blessingRowGo.transform, "Lbl", "무한 보석 축복 (65%):", 13.5f, TextAlignmentOptions.Left,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(6f, 0f), new Vector2(168f, 28f),
                new Color(0.96f, 0.88f, 0.52f, 1f), FontStyles.Bold, withOutline: false).raycastTarget = false;

            string[] labels = { "3색 균등", "루비↑", "에메랄드↑", "자수정↑" };
            int[] values = { -1, (int)GemType.Ruby, (int)GemType.Emerald, (int)GemType.Amethyst };
            for (int i = 0; i < 4; i++)
            {
                int val = values[i];
                var btnGo = CreateBtn(_blessingRowGo.transform, $"Blessing_{i}",
                    new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                    new Vector2(182f + i * 134f, 0f), new Vector2(124f, 34f),
                    new Color(0.18f, 0.20f, 0.30f, 0.95f), () => SelectEndlessGemBlessing(val));
                _blessingBgs[i] = btnGo.GetComponent<Image>();
                UiTextFactory.CreateStretch(btnGo.transform, "Lbl", labels[i], 13f, Color.white,
                    TextAlignmentOptions.Center, FontStyles.Bold, withOutline: false).raycastTarget = false;
            }
            _blessingRowGo.SetActive(false);
        }

        public void SelectEndlessGemBlessing(int blessingValue)
        {
            if (_saveManager == null) return;
            _saveManager.Data.SelectedEndlessGemBlessing = (blessingValue >= 0 && blessingValue <= 2) ? blessingValue : -1;
            _saveManager.Save();
            RefreshAllStates();
        }

        private void RefreshEndlessBlessingRow()
        {
            if (_blessingRowGo == null) return;
            bool show = HubExpeditionPreferences.SelectedTarget == MainMenuLaunchTarget.Endless;
            _blessingRowGo.SetActive(show);
            if (!show) return;

            int cur = _saveManager != null ? _saveManager.Data.SelectedEndlessGemBlessing : -1;
            int[] values = { -1, (int)GemType.Ruby, (int)GemType.Emerald, (int)GemType.Amethyst };
            Color[] accents =
            {
                new Color(0.32f, 0.42f, 0.62f, 1f),
                new Color(0.74f, 0.22f, 0.28f, 1f),
                new Color(0.18f, 0.62f, 0.36f, 1f),
                new Color(0.56f, 0.24f, 0.78f, 1f)
            };
            for (int i = 0; i < 4; i++)
            {
                if (_blessingBgs[i] != null)
                {
                    _blessingBgs[i].color = cur == values[i] ? accents[i] : new Color(0.16f, 0.18f, 0.26f, 0.92f);
                }
            }
        }

        public void SelectTarget(MainMenuLaunchTarget target)
        {
            if (!HubExpeditionPreferences.IsTargetUnlocked(target, _saveManager)) return;
            HubExpeditionPreferences.SelectedTarget = target;
            _onDestinationChanged?.Invoke(target);
            RefreshAllStates();
        }

        private void RefreshActButtons()
        {
            var selected = HubExpeditionPreferences.ValidateUnlockedTarget(_saveManager);
            MainMenuLaunchTarget[] targets =
            {
                MainMenuLaunchTarget.Act1, MainMenuLaunchTarget.Act2,
                MainMenuLaunchTarget.Act3, MainMenuLaunchTarget.Act4,
                MainMenuLaunchTarget.SideScroll, MainMenuLaunchTarget.Endless
            };
            int rawBlessing = _saveManager != null ? _saveManager.Data.SelectedEndlessGemBlessing : -1;
            GemType? blessing = (rawBlessing >= 0 && rawBlessing <= 2) ? (GemType?)rawBlessing : null;
            string[] names =
            {
                $"{UiIconRichText.Tag(UiIconRichText.Fire)}\nAct 1 던전\n<size=10.5><color=#B8D4FF>{ActTargetedGemDropPolicy.GetFarmingBadgeKo(GameAct.Act1, GamePlayMode.TopDownSurvival)}</color></size>",
                $"{UiIconRichText.Tag(UiIconRichText.Bastion)}\nAct 2 요새\n<size=10.5><color=#FF8888>{ActTargetedGemDropPolicy.GetFarmingBadgeKo(GameAct.Act2, GamePlayMode.BastionDefense)}</color></size>",
                $"{UiIconRichText.Tag(UiIconRichText.Explosion)}\nAct 3 화산\n<size=10.5><color=#E8A0FF>{ActTargetedGemDropPolicy.GetFarmingBadgeKo(GameAct.Act3, GamePlayMode.Act3Volcano)}</color></size>",
                $"{UiIconRichText.Tag(UiIconRichText.Portal)}\nAct 4 공허\n<size=10.5><color=#88FFBB>{ActTargetedGemDropPolicy.GetFarmingBadgeKo(GameAct.Act4, GamePlayMode.Act4VoidCitadel)}</color></size>",
                $"{UiIconRichText.Tag(UiIconRichText.Dash)}\n차원 회랑\n<size=10.5><color=#88EEFF>{ActTargetedGemDropPolicy.GetFarmingBadgeKo(GameAct.Act1, GamePlayMode.SideScrollDimension)}</color></size>",
                $"{UiIconRichText.Tag(UiIconRichText.Skull)}\n무한 모드\n<size=10.5><color=#FFE480>{ActTargetedGemDropPolicy.GetFarmingBadgeKo(GameAct.Act1, GamePlayMode.EndlessSurvival, blessing)}</color></size>"
            };

            for (int i = 0; i < 6; i++)
            {
                if (_actButtons[i] == null) continue;
                bool unlocked = HubExpeditionPreferences.IsTargetUnlocked(targets[i], _saveManager);
                bool isSel = selected == targets[i];
                _actButtons[i].interactable = unlocked;

                if (!unlocked)
                {
                    _actBgs[i].color = new Color(0.14f, 0.14f, 0.20f, 0.78f);
                    string lockLabel = i == 5 ? "무한 잠김" : (i == 4 ? "회랑 잠김" : $"Act {i + 1} 잠김");
                    _actLabels[i].text = $"{UiIconRichText.Tag(UiIconRichText.Lock)}\n{lockLabel}";
                    _actLabels[i].color = new Color(0.58f, 0.60f, 0.68f, 1f);
                }
                else
                {
                    Color accent = HubExpeditionPreferences.GetDestinationAccentColor(targets[i]);
                    _actBgs[i].color = isSel
                        ? Color.Lerp(new Color(0.24f, 0.20f, 0.42f, 1f), accent, 0.62f)
                        : new Color(0.18f, 0.22f, 0.34f, 0.94f);
                    _actLabels[i].text = names[i];
                    _actLabels[i].color = isSel ? new Color(1.0f, 0.96f, 0.64f, 1f) : Color.white;
                }
            }
        }

        private void RefreshLaunchButtonLabel()
        {
            var selected = HubExpeditionPreferences.SelectedTarget;
            string destName = HubExpeditionPreferences.GetDestinationDisplayName(selected);
            if (_launchBtnText != null)
            {
                _launchBtnText.text = UiIconRichText.WithIcon(UiIconRichText.Portal, $"{destName} 즉시 출격!");
            }
            if (_launchBtnBg != null)
            {
                Color accent = HubExpeditionPreferences.GetDestinationAccentColor(selected);
                _launchBtnBg.color = Color.Lerp(new Color(0.42f, 0.20f, 0.74f, 1f), accent, 0.38f);
            }
        }

        private void ConfirmLaunchNow()
        {
            Hide();
            _onInstantLaunchRequested?.Invoke();
        }

        private static GameObject CreateBtn(Transform parent, string name,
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
