using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using HappyShoot.Domain.Entities;
using HappyShoot.View.UI;
using HappyShoot.View.UI.Core;

namespace HappyShoot.View.Hub
{
    /// <summary>
    /// Compact Zero-Blur 9-Slice Squad Loadout Modal opened at the Central Campfire ([E])
    /// or via the top-center Squad status chip. Manages Starting Leader (Wizard/Warrior/Ranger)
    /// and Wizard starting magic skill separately from the Battle Portal so portal entry is instant.
    /// </summary>
    public sealed class HubSquadLoadoutUiView : MonoBehaviour
    {
        private GameObject _modalRoot;
        private RectTransform _frameRt;
        private Image _frameBg;
        private StartSkillSelectorView _startSkillSelector;

        private readonly Image[] _leaderBgs = new Image[3];
        private readonly TMP_Text[] _leaderLabels = new TMP_Text[3];

        private CharacterClassType _selectedLeader = CharacterClassType.Wizard;
        private Action<CharacterClassType> _onLeaderChanged;
        private Action<string> _onStartSkillChanged;
        private Func<CharacterClassType, string> _resolveStartSkillForClass;

        public bool IsOpen => _modalRoot != null && _modalRoot.activeSelf;
        public Image FrameImage => _frameBg;
        public StartSkillSelectorView StartSkillSelector => _startSkillSelector;
        public event Action OnClosed;

        public void Initialize(
            CharacterClassType initialLeader,
            Action<CharacterClassType> onLeaderChanged,
            Action<string> onStartSkillChanged,
            Func<CharacterClassType, string> resolveStartSkillForClass = null)
        {
            _selectedLeader = initialLeader;
            _onLeaderChanged = onLeaderChanged;
            _onStartSkillChanged = onStartSkillChanged;
            _resolveStartSkillForClass = resolveStartSkillForClass;
            BuildUi();
            Hide();
        }

        public void Show(CharacterClassType currentLeader, string currentStartSkillId)
        {
            if (_modalRoot == null) return;
            _selectedLeader = currentLeader;
            _modalRoot.SetActive(true);
            RefreshLeaderButtons();
            _startSkillSelector?.SetActiveHeroClass(currentLeader, currentStartSkillId);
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

        private void BuildUi()
        {
            var canvasMgr = UiCanvasManager.EnsureInitialized();
            _modalRoot = canvasMgr.CreateModalRoot(
                UiLayer.Popup, "HubSquadLoadoutModal", subPriority: 48,
                backdropColor: new Color(0.02f, 0.02f, 0.07f, 0.72f),
                out var safeRoot,
                clickableBackdrop: true,
                onBackdropClick: Hide);

            var frameGo = new GameObject("SquadFrame", typeof(RectTransform));
            frameGo.transform.SetParent(safeRoot, false);
            _frameRt = frameGo.GetComponent<RectTransform>();
            _frameRt.anchorMin = _frameRt.anchorMax = _frameRt.pivot = new Vector2(0.5f, 0.5f);
            _frameRt.sizeDelta = new Vector2(620f, 448f);

            _frameBg = frameGo.AddComponent<Image>();
            HubUiSkinHelper.ApplySliced(_frameBg, HubUiSkinHelper.OrnateModalFrame, new Color(0.11f, 0.10f, 0.20f, 0.98f));
            var blocker = frameGo.AddComponent<Button>();
            blocker.transition = Selectable.Transition.None;

            UiTextFactory.Create(frameGo.transform, "Title",
                UiIconRichText.WithIcon(UiIconRichText.Party, "원정대 선발 편성"), 25f,
                TextAlignmentOptions.Left,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(28f, -22f), new Vector2(440f, 36f),
                new Color(1.0f, 0.92f, 0.65f, 1f), FontStyles.Bold, withOutline: true).raycastTarget = false;

            var closeBtn = CreateBtn(frameGo.transform, "BtnClose",
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-24f, -20f), new Vector2(48f, 40f),
                new Color(0.58f, 0.18f, 0.22f, 0.96f), Hide);
            UiTextFactory.CreateStretch(closeBtn.transform, "Lbl", UiIconRichText.Tag(UiIconRichText.Cross), 18f, Color.white).raycastTarget = false;

            UiTextFactory.Create(frameGo.transform, "LeaderHeader", "선발 리더 (마을·전투 중 1/2/3 즉시 교대 가능)", 14.5f,
                TextAlignmentOptions.Left,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(30f, -72f), new Vector2(540f, 22f),
                new Color(0.84f, 0.90f, 1.0f, 0.95f), FontStyles.Bold).raycastTarget = false;

            BuildLeaderRow(frameGo.transform);

            _startSkillSelector = frameGo.AddComponent<StartSkillSelectorView>();
            _startSkillSelector.Initialize(frameGo.transform, new Vector2(0f, -172f));
            _startSkillSelector.OnStartSkillChanged += id => _onStartSkillChanged?.Invoke(id);

            var doneBtn = CreateBtn(frameGo.transform, "BtnDone",
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 24f), new Vector2(260f, 48f),
                new Color(0.20f, 0.60f, 0.42f, 0.98f), Hide);
            UiTextFactory.CreateStretch(doneBtn.transform, "Lbl",
                UiIconRichText.WithIcon(UiIconRichText.Check, "편성 완료"), 18f, Color.white,
                TextAlignmentOptions.Center, FontStyles.Bold, withOutline: true).raycastTarget = false;
        }

        private void BuildLeaderRow(Transform parent)
        {
            CharacterClassType[] classes = { CharacterClassType.Wizard, CharacterClassType.Warrior, CharacterClassType.Ranger };
            string[] names =
            {
                UiIconRichText.WithIcon(UiIconRichText.Wizard, "대마법사"),
                UiIconRichText.WithIcon(UiIconRichText.Warrior, "전사"),
                UiIconRichText.WithIcon(UiIconRichText.Ranger, "궁수")
            };
            const float bw = 178f;
            const float gap = 12f;
            float startX = -(bw + gap);

            for (int i = 0; i < 3; i++)
            {
                var cls = classes[i];
                var btnGo = CreateBtn(parent, $"LeaderBtn_{cls}",
                    new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                    new Vector2(startX + i * (bw + gap), -102f), new Vector2(bw, 50f),
                    new Color(0.18f, 0.22f, 0.34f, 0.96f), () =>
                    {
                        _selectedLeader = cls;
                        RefreshLeaderButtons();
                        string resolvedSkill = _resolveStartSkillForClass != null ? _resolveStartSkillForClass(cls) : null;
                        _startSkillSelector?.SetActiveHeroClass(cls, resolvedSkill);
                        _onLeaderChanged?.Invoke(cls);
                    });
                _leaderBgs[i] = btnGo.GetComponent<Image>();
                _leaderLabels[i] = UiTextFactory.CreateStretch(btnGo.transform, "Lbl", names[i], 16f, Color.white,
                    TextAlignmentOptions.Center, FontStyles.Bold, withOutline: true);
                _leaderLabels[i].raycastTarget = false;
            }
        }

        private void RefreshLeaderButtons()
        {
            CharacterClassType[] classes = { CharacterClassType.Wizard, CharacterClassType.Warrior, CharacterClassType.Ranger };
            for (int i = 0; i < 3; i++)
            {
                if (_leaderBgs[i] == null) continue;
                bool sel = _selectedLeader == classes[i];
                _leaderBgs[i].color = sel
                    ? new Color(0.32f, 0.50f, 0.86f, 1f)
                    : new Color(0.16f, 0.19f, 0.30f, 0.94f);
                _leaderLabels[i].color = sel ? new Color(1.0f, 0.94f, 0.58f, 1f) : Color.white;
            }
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
