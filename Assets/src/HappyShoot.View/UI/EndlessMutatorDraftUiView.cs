using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using HappyShoot.Domain.Combat;
using HappyShoot.View.UI.Core;
using HappyShoot.View.Utils;

namespace HappyShoot.View.UI
{
    /// <summary>
    /// Non-singleton Zero-Blur 9-Slice 3-Card Risk-Reward Mutator Draft Modal for Endless Mode (every 5 waves).
    /// Mounted on UiLayer.Popup and pauses gameplay via TimeScaleManager.PushPause("endless_mutator").
    /// </summary>
    public sealed class EndlessMutatorDraftUiView : MonoBehaviour
    {
        private const string PauseKey = "endless_mutator";

        private GameObject _modalRoot;
        private RectTransform _frameRt;
        private TMP_Text _headerText;
        private readonly TMP_Text[] _cardTexts = new TMP_Text[EndlessMutatorSystem.DraftChoiceCount];
        private readonly EndlessMutatorId[] _currentChoices = new EndlessMutatorId[EndlessMutatorSystem.DraftChoiceCount];
        private Action<EndlessMutatorId> _onSelected;

        public bool IsOpen => _modalRoot != null && _modalRoot.activeSelf;

        public void Initialize()
        {
            BuildUi();
            ResetAndHide();
        }

        private void OnDestroy()
        {
            TimeScaleManager.PopPause(PauseKey);
        }

        public void ShowDraft(int waveNumber, EndlessMutatorId[] choices, Action<EndlessMutatorId> onSelected)
        {
            if (_modalRoot == null) BuildUi();
            if (choices == null || choices.Length < EndlessMutatorSystem.DraftChoiceCount) return;

            _onSelected = onSelected;
            if (_headerText != null)
            {
                _headerText.text = UiIconRichText.WithIcon(UiIconRichText.Portal, $"무한 Wave {waveNumber} — 전장 변이 3택 1");
            }

            for (int i = 0; i < EndlessMutatorSystem.DraftChoiceCount; i++)
            {
                _currentChoices[i] = choices[i];
                ref readonly var def = ref EndlessMutatorSystem.GetDefinition(choices[i]);
                if (_cardTexts[i] != null)
                {
                    _cardTexts[i].text =
                        $"<size=18><b>{def.TitleKo}</b></size>\n\n" +
                        $"<color=#FF7878>위협: {def.ChallengeKo}</color>\n\n" +
                        $"<color=#78FFB0>보상: {def.RewardKo}</color>";
                }
            }

            _modalRoot.SetActive(true);
            TimeScaleManager.PushPause(PauseKey);
            UiMotionHelper.TriggerSpringPopIn(_frameRt, 0f, 0.16f);
        }

        public bool SelectChoiceForTest(int slotIndex)
        {
            if (!IsOpen || (uint)slotIndex >= EndlessMutatorSystem.DraftChoiceCount) return false;
            HandleChoice(slotIndex);
            return true;
        }

        public void ResetAndHide()
        {
            _onSelected = null;
            if (_modalRoot != null && _modalRoot.activeSelf)
            {
                _modalRoot.SetActive(false);
            }
            TimeScaleManager.PopPause(PauseKey);
        }

        private void HandleChoice(int slotIndex)
        {
            EndlessMutatorId picked = _currentChoices[slotIndex];
            var cb = _onSelected;
            ResetAndHide();
            cb?.Invoke(picked);
        }

        private void BuildUi()
        {
            if (_modalRoot != null) return;
            var canvasMgr = UiCanvasManager.EnsureInitialized();
            _modalRoot = canvasMgr.CreateModalRoot(
                UiLayer.Popup, "EndlessMutatorDraftModal", subPriority: 54,
                backdropColor: new Color(0.03f, 0.01f, 0.08f, 0.78f),
                out var safeRoot, clickableBackdrop: false);

            var frameGo = new GameObject("MutatorFrame", typeof(RectTransform));
            frameGo.transform.SetParent(safeRoot, false);
            _frameRt = frameGo.GetComponent<RectTransform>();
            _frameRt.anchorMin = _frameRt.anchorMax = _frameRt.pivot = new Vector2(0.5f, 0.5f);
            _frameRt.sizeDelta = new Vector2(760f, 390f);

            var bg = frameGo.AddComponent<Image>();
            FantasyUiSkinHelper.ApplySlicedFrame(bg, FantasyUiSkinHelper.PanelOrnateGold, new Color(0.11f, 0.07f, 0.18f, 0.98f));

            _headerText = UiTextFactory.Create(frameGo.transform, "Header", "무한 전장 변이 드래프트", 24f, TextAlignmentOptions.Center,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -22f), new Vector2(700f, 36f), new Color(0.88f, 0.76f, 1f, 1f), FontStyles.Bold, withOutline: true);

            UiTextFactory.Create(frameGo.transform, "Sub", "위협과 파격 보상이 공존하는 변이를 1개 선택해 무한 런을 증폭하세요.", 14f, TextAlignmentOptions.Center,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -60f), new Vector2(680f, 24f), new Color(0.84f, 0.88f, 1f, 0.92f), FontStyles.Normal);

            for (int i = 0; i < EndlessMutatorSystem.DraftChoiceCount; i++)
            {
                int captured = i;
                var cardGo = new GameObject($"MutatorCard_{i}", typeof(RectTransform));
                cardGo.transform.SetParent(frameGo.transform, false);
                var rt = cardGo.GetComponent<RectTransform>();
                rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
                rt.anchoredPosition = new Vector2((i - 1) * 234f, -32f);
                rt.sizeDelta = new Vector2(218f, 236f);

                var cardImg = cardGo.AddComponent<Image>();
                FantasyUiSkinHelper.ApplySlicedFrame(cardImg, FantasyUiSkinHelper.RarityCardFrame, new Color(0.18f, 0.14f, 0.28f, 0.98f));
                var btn = cardGo.AddComponent<Button>();
                btn.targetGraphic = cardImg;
                btn.onClick.AddListener(() => HandleChoice(captured));

                var txt = UiTextFactory.CreateStretch(cardGo.transform, "CardTxt", "", 14f, Color.white,
                    TextAlignmentOptions.Center, FontStyles.Normal, withOutline: true);
                txt.raycastTarget = false;
                _cardTexts[i] = txt;
            }
        }
    }
}
