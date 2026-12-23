using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using HappyShoot.Domain.Achievements;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.Save;
using HappyShoot.View.UI;
using HappyShoot.View.UI.Core;
using HappyShoot.View.Utils;

namespace HappyShoot.View.Hub
{
    /// <summary>
    /// Compact Zero-Blur Expedition Launch Modal opened at the North Battle Portal (or Quick Launch).
    /// Supports Act 1~4 & Endless Mode selection, starting leader sync, Wizard starting skill selection,
    /// and Editor/Dev mode + Phase Jump + Balance Sandbox toggles (100% parity with CharacterSelectUiView).
    /// </summary>
    public sealed class HubPortalGateUiView : MonoBehaviour
    {
        private GameObject _modalRoot;
        private StartSkillSelectorView _startSkillSelector;
        private UnifiedSaveManager _saveManager;
        private AchievementManager _achievementManager;

        private readonly Button[] _actButtons = new Button[5];
        private readonly Image[] _actBgs = new Image[5];
        private readonly TMP_Text[] _actLabels = new TMP_Text[5];
        private readonly Image[] _leaderBgs = new Image[3];
        private readonly TMP_Text[] _leaderLabels = new TMP_Text[3];

        private MainMenuLaunchTarget _selectedTarget = MainMenuLaunchTarget.Act1;
        private CharacterClassType _selectedLeader = CharacterClassType.Wizard;
        private bool _isDevMode;
        private bool _isSkillTestMode;
        private int _startPhase = 1;

        private Image _devBtnImg;
        private TMP_Text _devBtnText;
        private GameObject _phaseBtnGo;
        private TMP_Text _phaseBtnText;
        private Image _sandboxBtnImg;
        private TMP_Text _sandboxBtnText;
        private TMP_Text _launchBtnText;
        private readonly HubAscensionSectionBuilder _ascensionSection = new HubAscensionSectionBuilder();

        private Action<CharacterClassType, bool, bool, int, string> _onLaunchConfirmed;
        private Action<CharacterClassType> _onLeaderChanged;
        private Action<string> _onStartSkillChanged;

        public bool IsOpen => _modalRoot != null && _modalRoot.activeSelf;
        public string SelectedStartSkillId => _startSkillSelector != null ? _startSkillSelector.SelectedSkillId : "fireball";
        public event Action OnClosed;

        public void Initialize(
            UnifiedSaveManager saveManager,
            AchievementManager achievementManager,
            CharacterClassType initialLeader,
            Action<CharacterClassType, bool, bool, int, string> onLaunchConfirmed,
            Action<CharacterClassType> onLeaderChanged,
            Action<string> onStartSkillChanged)
        {
            _saveManager = saveManager;
            _achievementManager = achievementManager;
            _selectedLeader = initialLeader;
            _onLaunchConfirmed = onLaunchConfirmed;
            _onLeaderChanged = onLeaderChanged;
            _onStartSkillChanged = onStartSkillChanged;

            BuildUi();
            Hide();
        }

        public void SyncLeader(CharacterClassType leader)
        {
            _selectedLeader = leader;
            RefreshLeaderButtons();
        }

        public void Show()
        {
            if (_modalRoot == null) return;
            _modalRoot.SetActive(true);
            RefreshAllStates();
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
            RefreshLeaderButtons();
            _ascensionSection.Refresh(_isDevMode);
            RefreshLaunchButtonLabel();
        }

        private void BuildUi()
        {
            var canvasMgr = UiCanvasManager.EnsureInitialized();
            _modalRoot = canvasMgr.CreateModalRoot(
                UiLayer.Popup, "HubPortalGateModal", subPriority: 45,
                backdropColor: new Color(0.02f, 0.02f, 0.08f, 0.78f),
                out var safeRoot,
                clickableBackdrop: true,
                onBackdropClick: Hide);

            var frameGo = new GameObject("GateFrame", typeof(RectTransform));
            frameGo.transform.SetParent(safeRoot, false);
            var frameRt = frameGo.GetComponent<RectTransform>();
            frameRt.anchorMin = frameRt.anchorMax = frameRt.pivot = new Vector2(0.5f, 0.5f);
            frameRt.sizeDelta = new Vector2(960f, 720f);
            var frameBg = frameGo.AddComponent<Image>();
            frameBg.sprite = SpriteHelper.GetOrCreateWhiteSprite();
            frameBg.color = new Color(0.08f, 0.07f, 0.16f, 0.98f);
            var outline = frameGo.AddComponent<Outline>();
            outline.effectColor = new Color(0.62f, 0.38f, 1.0f, 0.85f);
            outline.effectDistance = new Vector2(2f, -2f);
            var blocker = frameGo.AddComponent<Button>();
            blocker.transition = Selectable.Transition.None;

            // Header
            UiTextFactory.Create(frameGo.transform, "Title",
                UiIconRichText.WithIcon(UiIconRichText.Portal, "차원 전장 포탈 — 원정 출격 준비"), 28f,
                TextAlignmentOptions.Left,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(28f, -20f), new Vector2(680f, 40f),
                new Color(0.86f, 0.76f, 1.0f, 1f), FontStyles.Bold, withOutline: true).raycastTarget = false;

            var closeBtn = CreateBtn(frameGo.transform, "BtnClose",
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-24f, -20f), new Vector2(54f, 44f),
                new Color(0.58f, 0.18f, 0.22f, 1f), Hide);
            UiTextFactory.CreateStretch(closeBtn.transform, "Lbl", UiIconRichText.Tag(UiIconRichText.Cross), 20f, Color.white).raycastTarget = false;

            BuildActSelectorRow(frameGo.transform);
            BuildLeaderSelectorRow(frameGo.transform);

            // Reuse existing StartSkillSelectorView cleanly
            _startSkillSelector = frameGo.AddComponent<StartSkillSelectorView>();
            _startSkillSelector.Initialize(frameGo.transform, new Vector2(0f, -296f));
            _startSkillSelector.OnStartSkillChanged += id => _onStartSkillChanged?.Invoke(id);

            _ascensionSection.Build(frameGo.transform, _saveManager, () => _isDevMode);
            BuildDevControlsRow(frameGo.transform);

            // Launch CTA
            var launchGo = CreateBtn(frameGo.transform, "BtnConfirmLaunch",
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 26f), new Vector2(440f, 66f),
                new Color(0.52f, 0.22f, 0.88f, 1f), ConfirmLaunch);
            _launchBtnText = UiTextFactory.CreateStretch(launchGo.transform, "LaunchLbl", "", 22f, Color.white);
            _launchBtnText.raycastTarget = false;
        }

        private void BuildActSelectorRow(Transform parent)
        {
            UiTextFactory.Create(parent, "ActHeader", "1. 출격 전장 선택", 16f, TextAlignmentOptions.Left,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(30f, -78f), new Vector2(300f, 24f), new Color(1.0f, 0.88f, 0.45f, 1f), FontStyles.Bold).raycastTarget = false;

            MainMenuLaunchTarget[] targets =
            {
                MainMenuLaunchTarget.Act1, MainMenuLaunchTarget.Act2,
                MainMenuLaunchTarget.Act3, MainMenuLaunchTarget.Act4, MainMenuLaunchTarget.Endless
            };
            const float bw = 172f;
            const float gap = 10f;
            float startX = -((bw * 5f + gap * 4f) * 0.5f) + bw * 0.5f;

            for (int i = 0; i < 5; i++)
            {
                var target = targets[i];
                var btnGo = CreateBtn(parent, $"ActBtn_{target}",
                    new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                    new Vector2(startX + i * (bw + gap), -110f), new Vector2(bw, 52f),
                    new Color(0.18f, 0.22f, 0.34f, 0.95f), () =>
                    {
                        _selectedTarget = target;
                        RefreshAllStates();
                    });
                _actButtons[i] = btnGo.GetComponent<Button>();
                _actBgs[i] = btnGo.GetComponent<Image>();
                _actLabels[i] = UiTextFactory.CreateStretch(btnGo.transform, "Lbl", "", 15f, Color.white);
                _actLabels[i].raycastTarget = false;
            }
        }

        private void BuildLeaderSelectorRow(Transform parent)
        {
            UiTextFactory.Create(parent, "LeaderHeader", "2. 선발 리더 선택", 16f, TextAlignmentOptions.Left,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(30f, -182f), new Vector2(300f, 24f), new Color(1.0f, 0.88f, 0.45f, 1f), FontStyles.Bold).raycastTarget = false;

            CharacterClassType[] classes = { CharacterClassType.Wizard, CharacterClassType.Warrior, CharacterClassType.Ranger };
            string[] names =
            {
                UiIconRichText.WithIcon(UiIconRichText.Wizard, "대마법사 (Wizard)"),
                UiIconRichText.WithIcon(UiIconRichText.Warrior, "전사 (Warrior)"),
                UiIconRichText.WithIcon(UiIconRichText.Ranger, "궁수 (Ranger)")
            };
            const float bw = 286f;
            const float gap = 16f;
            float startX = -(bw + gap);

            for (int i = 0; i < 3; i++)
            {
                var cls = classes[i];
                var btnGo = CreateBtn(parent, $"LeaderBtn_{cls}",
                    new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                    new Vector2(startX + i * (bw + gap), -214f), new Vector2(bw, 54f),
                    new Color(0.16f, 0.18f, 0.28f, 0.95f), () =>
                    {
                        _selectedLeader = cls;
                        RefreshLeaderButtons();
                        _onLeaderChanged?.Invoke(cls);
                    });
                _leaderBgs[i] = btnGo.GetComponent<Image>();
                _leaderLabels[i] = UiTextFactory.CreateStretch(btnGo.transform, "Lbl", names[i], 16f, Color.white);
                _leaderLabels[i].raycastTarget = false;
            }
        }

        private void BuildDevControlsRow(Transform parent)
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            var devGo = CreateBtn(parent, "BtnDevMode",
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(-280f, 108f), new Vector2(250f, 44f),
                new Color(0.24f, 0.27f, 0.34f, 0.95f), ToggleDevMode);
            _devBtnImg = devGo.GetComponent<Image>();
            _devBtnText = UiTextFactory.CreateStretch(devGo.transform, "Lbl",
                UiIconRichText.WithIcon(UiIconRichText.Settings, "개발자 모드: OFF"), 14f, Color.white);
            _devBtnText.raycastTarget = false;

            _phaseBtnGo = CreateBtn(parent, "BtnStartPhase",
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 108f), new Vector2(260f, 44f),
                new Color(0.35f, 0.18f, 0.52f, 0.95f), ToggleStartPhase);
            _phaseBtnText = UiTextFactory.CreateStretch(_phaseBtnGo.transform, "Lbl",
                UiIconRichText.WithIcon(UiIconRichText.Play, "시작: Phase 1 (슬라임)"), 13.5f, Color.white);
            _phaseBtnText.raycastTarget = false;
            _phaseBtnGo.SetActive(false);

            var sbGo = CreateBtn(parent, "BtnSandbox",
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(280f, 108f), new Vector2(250f, 44f),
                new Color(0.18f, 0.26f, 0.32f, 0.95f), ToggleSandboxMode);
            _sandboxBtnImg = sbGo.GetComponent<Image>();
            _sandboxBtnText = UiTextFactory.CreateStretch(sbGo.transform, "Lbl",
                UiIconRichText.WithIcon(UiIconRichText.Settings, "밸런스 샌드박스: OFF"), 14f, Color.white);
            _sandboxBtnText.raycastTarget = false;
#endif
        }

        private void ToggleDevMode()
        {
            _isDevMode = !_isDevMode;
            if (_devBtnText != null)
                _devBtnText.text = UiIconRichText.WithIcon(UiIconRichText.Settings, _isDevMode ? "개발자 모드: ON" : "개발자 모드: OFF");
            if (_devBtnImg != null)
                _devBtnImg.color = _isDevMode ? new Color(0.85f, 0.45f, 0.15f, 1f) : new Color(0.24f, 0.27f, 0.34f, 0.95f);
            if (_phaseBtnGo != null) _phaseBtnGo.SetActive(_isDevMode);
            RefreshAllStates();
        }

        private void ToggleStartPhase()
        {
            _startPhase = _startPhase switch { 1 => 2, 2 => 3, 3 => 4, _ => 1 };
            if (_phaseBtnText != null)
            {
                _phaseBtnText.text = _startPhase switch
                {
                    2 => UiIconRichText.WithIcon(UiIconRichText.Play, "시작: Phase 2 (독거미)"),
                    3 => UiIconRichText.WithIcon(UiIconRichText.Play, "시작: Phase 3 (3보스)"),
                    4 => UiIconRichText.WithIcon(UiIconRichText.Bastion, "시작: Act 2 요새"),
                    _ => UiIconRichText.WithIcon(UiIconRichText.Play, "시작: Phase 1 (슬라임)")
                };
            }
        }

        private void ToggleSandboxMode()
        {
            _isSkillTestMode = !_isSkillTestMode;
            if (_sandboxBtnText != null)
                _sandboxBtnText.text = UiIconRichText.WithIcon(UiIconRichText.Settings, _isSkillTestMode ? "밸런스 샌드박스: ON" : "밸런스 샌드박스: OFF");
            if (_sandboxBtnImg != null)
                _sandboxBtnImg.color = _isSkillTestMode ? new Color(0.20f, 0.75f, 0.45f, 1f) : new Color(0.18f, 0.26f, 0.32f, 0.95f);
        }

        private void RefreshActButtons()
        {
            bool act2 = _isDevMode || (_saveManager != null && _saveManager.IsActUnlocked(GameAct.Act2));
            bool act3 = _isDevMode || (_saveManager != null && _saveManager.IsActUnlocked(GameAct.Act3));
            bool act4 = _isDevMode || (_saveManager != null && _saveManager.IsActUnlocked(GameAct.Act4));
            bool endless = _isDevMode || (_saveManager != null && _saveManager.IsEndlessUnlocked);

            bool[] unlocked = { true, act2, act3, act4, endless };
            string[] names =
            {
                UiIconRichText.WithIcon(UiIconRichText.Fire, "Act 1 던전"),
                UiIconRichText.WithIcon(UiIconRichText.Bastion, "Act 2 요새"),
                UiIconRichText.WithIcon(UiIconRichText.Explosion, "Act 3 화산"),
                UiIconRichText.WithIcon(UiIconRichText.Portal, "Act 4 공허"),
                UiIconRichText.WithIcon(UiIconRichText.Skull, "무한 모드")
            };

            int selIdx = (int)_selectedTarget - 1;
            if ((uint)selIdx >= (uint)unlocked.Length || !unlocked[selIdx])
            {
                _selectedTarget = MainMenuLaunchTarget.Act1;
            }

            for (int i = 0; i < 5; i++)
            {
                if (_actButtons[i] == null) continue;
                bool isSel = ((int)_selectedTarget - 1) == i;
                _actButtons[i].interactable = unlocked[i];
                if (!unlocked[i])
                {
                    _actBgs[i].color = new Color(0.14f, 0.14f, 0.18f, 0.80f);
                    _actLabels[i].text = UiIconRichText.WithIcon(UiIconRichText.Lock, i == 4 ? "무한 잠김" : $"Act {i + 1} 잠김");
                    _actLabels[i].color = new Color(0.60f, 0.60f, 0.68f, 1f);
                }
                else
                {
                    _actBgs[i].color = isSel ? new Color(0.56f, 0.26f, 0.88f, 1f) : new Color(0.18f, 0.24f, 0.36f, 0.95f);
                    _actLabels[i].text = names[i];
                    _actLabels[i].color = isSel ? new Color(1.0f, 0.94f, 0.55f, 1f) : Color.white;
                }
            }
        }

        private void RefreshLeaderButtons()
        {
            CharacterClassType[] classes = { CharacterClassType.Wizard, CharacterClassType.Warrior, CharacterClassType.Ranger };
            for (int i = 0; i < 3; i++)
            {
                if (_leaderBgs[i] == null) continue;
                bool sel = _selectedLeader == classes[i];
                _leaderBgs[i].color = sel ? new Color(0.32f, 0.48f, 0.82f, 1f) : new Color(0.16f, 0.18f, 0.28f, 0.95f);
                _leaderLabels[i].color = sel ? new Color(1.0f, 0.94f, 0.55f, 1f) : Color.white;
            }
        }

        private void RefreshLaunchButtonLabel()
        {
            if (_launchBtnText == null) return;
            string dest = _selectedTarget switch
            {
                MainMenuLaunchTarget.Act2 => "Act 2 요새 수호 출격!",
                MainMenuLaunchTarget.Act3 => "Act 3 화산 원정 출격!",
                MainMenuLaunchTarget.Act4 => "Act 4 공허 성채 출격!",
                MainMenuLaunchTarget.Endless => "무한 생존 모드 출격!",
                _ => "Act 1 던전 모험 출격!"
            };
            _launchBtnText.text = UiIconRichText.WithIcon(UiIconRichText.Portal, dest);
        }

        private void ConfirmLaunch()
        {
            PlayerPrefs.SetInt("SelectedHeroClass", (int)_selectedLeader);
            PlayerPrefs.Save();

            string startSkillId = SelectedStartSkillId;
            int targetPhase = _selectedTarget switch
            {
                MainMenuLaunchTarget.Act2 => 4,
                MainMenuLaunchTarget.Act3 => 5,
                MainMenuLaunchTarget.Act4 => 6,
                MainMenuLaunchTarget.Endless => 7,
                _ => _startPhase
            };

            Hide();
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            _onLaunchConfirmed?.Invoke(_selectedLeader, _isDevMode, _isSkillTestMode, targetPhase, startSkillId);
#else
            int releasePhase = targetPhase >= 4 ? targetPhase : 1;
            _onLaunchConfirmed?.Invoke(_selectedLeader, false, false, releasePhase, startSkillId);
#endif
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
            img.sprite = SpriteHelper.GetOrCreateWhiteSprite();
            img.color = bg;
            var btn = go.AddComponent<Button>();
            btn.targetGraphic = img;
            btn.onClick.AddListener(() => onClick?.Invoke());
            return go;
        }
    }
}
