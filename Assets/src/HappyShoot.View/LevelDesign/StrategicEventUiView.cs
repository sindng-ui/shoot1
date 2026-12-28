using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.LevelDesign;
using HappyShoot.Domain.Session;
using HappyShoot.View.UI.Core;
using HappyShoot.View.Utils;

namespace HappyShoot.View.LevelDesign
{
    /// <summary>
    /// Non-singleton Zero-Blur 9-Slice modal UI for Phase 18 Strategic Events
    /// (Wandering Arcane Merchant 3-offer gold shop & Blood Pact risk-reward altar).
    /// Mounted on UiLayer.Popup and cleanly paused via TimeScaleManager.PushPause("strategic_event").
    /// </summary>
    public sealed class StrategicEventUiView : MonoBehaviour
    {
        private const string PauseKey = "strategic_event";

        private StrategicEventDirector _director;
        private GameSessionEntity _session;
        private Func<ExpeditionParty> _partyResolver;
        private RelicManager _relics;
        private FeverGaugeSystem _fever;
        private Action<PlayerEntity> _onSkillBoost;
        private EventBus _eventBus;

        private GameObject _modalRoot;
        private RectTransform _frameRt;
        private TMP_Text _titleText;
        private TMP_Text _goldText;
        private TMP_Text _bodyText;

        private readonly GameObject[] _offerButtons = new GameObject[StrategicEventDirector.MerchantOfferCount];
        private readonly TMP_Text[] _offerLabels = new TMP_Text[StrategicEventDirector.MerchantOfferCount];
        private GameObject _bloodPactRow;

        public bool IsOpen => _modalRoot != null && _modalRoot.activeSelf;

        public void Initialize(
            StrategicEventDirector director,
            GameSessionEntity session,
            Func<ExpeditionParty> partyResolver,
            RelicManager relics,
            FeverGaugeSystem fever,
            EventBus eventBus,
            Action<PlayerEntity> onSkillBoost = null)
        {
            _director = director;
            _session = session;
            _partyResolver = partyResolver;
            _relics = relics;
            _fever = fever;
            _eventBus = eventBus;
            _onSkillBoost = onSkillBoost;

            BuildUi();
            ResetAndHide();

            if (_eventBus != null)
            {
                _eventBus.Subscribe<MerchantModalRequestedEvent>(OnMerchantRequested);
                _eventBus.Subscribe<BloodPactModalRequestedEvent>(OnBloodPactRequested);
            }
        }

        private void OnDestroy()
        {
            if (_eventBus != null)
            {
                _eventBus.Unsubscribe<MerchantModalRequestedEvent>(OnMerchantRequested);
                _eventBus.Unsubscribe<BloodPactModalRequestedEvent>(OnBloodPactRequested);
            }
            TimeScaleManager.PopPause(PauseKey);
        }

        public void OpenMerchantModal()
        {
            if (_modalRoot == null || _director == null || !_director.IsMerchantActive) return;
            _modalRoot.SetActive(true);
            TimeScaleManager.PushPause(PauseKey);

            if (_titleText != null) _titleText.text = UiIconRichText.WithIcon(UiIconRichText.Shop, "방랑 마법 상인 (인런 골드 상점)");
            if (_bodyText != null) _bodyText.text = "보유 중인 인런 골드로 즉시 전력을 보강하세요!";
            if (_bloodPactRow != null) _bloodPactRow.SetActive(false);

            RefreshMerchantButtons();
            UiMotionHelper.TriggerSpringPopIn(_frameRt, 0f, 0.16f);
        }

        public void OpenBloodPactModal()
        {
            if (_modalRoot == null || _director == null || !_director.IsBloodPactActive) return;
            _modalRoot.SetActive(true);
            TimeScaleManager.PushPause(PauseKey);

            if (_titleText != null) _titleText.text = UiIconRichText.WithIcon(UiIconRichText.Skull, "피의 계약 제단");
            if (_goldText != null) _goldText.text = "런당 1회 리스크-리워드 거래";
            if (_bodyText != null) _bodyText.text = "최대 체력 -20%를 영구 희생하고\n공격력 +28% · 치명타 확률 +12%를 영구 획득하시겠습니까?";
            for (int i = 0; i < _offerButtons.Length; i++)
            {
                if (_offerButtons[i] != null) _offerButtons[i].SetActive(false);
            }
            if (_bloodPactRow != null) _bloodPactRow.SetActive(true);
            UiMotionHelper.TriggerSpringPopIn(_frameRt, 0f, 0.16f);
        }

        public void ResetAndHide()
        {
            if (_modalRoot != null && _modalRoot.activeSelf)
            {
                _modalRoot.SetActive(false);
            }
            TimeScaleManager.PopPause(PauseKey);
        }

        public bool ClickMerchantOfferForTest(int slotIndex)
        {
            return TryBuyMerchantSlot(slotIndex);
        }

        public bool ClickAcceptBloodPactForTest()
        {
            return AcceptBloodPact();
        }

        private void OnMerchantRequested(MerchantModalRequestedEvent _) => OpenMerchantModal();
        private void OnBloodPactRequested(BloodPactModalRequestedEvent _) => OpenBloodPactModal();

        private bool TryBuyMerchantSlot(int slotIndex)
        {
            if (_director == null) return false;
            bool ok = _director.TryPurchaseMerchantOffer(slotIndex, _session, _partyResolver?.Invoke(), _relics, _fever, _onSkillBoost);
            RefreshMerchantButtons();
            return ok;
        }

        private bool AcceptBloodPact()
        {
            if (_director == null) return false;
            var party = _partyResolver?.Invoke();
            bool ok = _director.TryAcceptBloodPact(party?.ActiveLeader);
            ResetAndHide();
            return ok;
        }

        private void DeclineBloodPact()
        {
            _director?.DeclineBloodPact();
            ResetAndHide();
        }

        private void RefreshMerchantButtons()
        {
            int gold = _session != null ? _session.GoldEarned : 0;
            if (_goldText != null)
            {
                _goldText.text = UiIconRichText.WithIcon(UiIconRichText.Gold, $"보유 골드: {gold} G");
            }
            for (int i = 0; i < StrategicEventDirector.MerchantOfferCount; i++)
            {
                if (_offerButtons[i] == null) continue;
                _offerButtons[i].SetActive(true);
                MerchantOfferItem offer = _director.GetMerchantOffer(i);
                var btn = _offerButtons[i].GetComponent<Button>();
                bool canBuy = !offer.Purchased && gold >= offer.GoldCost;
                if (btn != null) btn.interactable = canBuy;
                if (_offerLabels[i] != null)
                {
                    string status = offer.Purchased ? "[구매 완료]" : $"{offer.GoldCost} G";
                    _offerLabels[i].text = $"{offer.TitleKo}\n<size=13>{offer.DescriptionKo}</size>\n{status}";
                }
            }
        }

        private void BuildUi()
        {
            if (_modalRoot != null) return;
            var canvasMgr = UiCanvasManager.EnsureInitialized();
            _modalRoot = canvasMgr.CreateModalRoot(
                UiLayer.Popup, "StrategicEventModal", subPriority: 52,
                backdropColor: new Color(0.02f, 0.02f, 0.06f, 0.72f),
                out var safeRoot, clickableBackdrop: true, onBackdropClick: ResetAndHide);

            var frameGo = new GameObject("StrategicFrame", typeof(RectTransform));
            frameGo.transform.SetParent(safeRoot, false);
            _frameRt = frameGo.GetComponent<RectTransform>();
            _frameRt.anchorMin = _frameRt.anchorMax = _frameRt.pivot = new Vector2(0.5f, 0.5f);
            _frameRt.sizeDelta = new Vector2(680f, 360f);

            var bg = frameGo.AddComponent<Image>();
            FantasyUiSkinHelper.ApplySlicedFrame(bg, FantasyUiSkinHelper.PanelOrnateGold, new Color(0.12f, 0.10f, 0.18f, 0.97f));

            _titleText = UiTextFactory.Create(frameGo.transform, "Title", "전략 이벤트", 24f, TextAlignmentOptions.Center,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -20f), new Vector2(620f, 36f), new Color(1f, 0.90f, 0.45f, 1f), FontStyles.Bold, withOutline: true);

            _goldText = UiTextFactory.Create(frameGo.transform, "GoldInfo", "", 16f, TextAlignmentOptions.Center,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -58f), new Vector2(560f, 24f), new Color(1f, 0.85f, 0.25f, 1f), FontStyles.Bold);

            _bodyText = UiTextFactory.Create(frameGo.transform, "Body", "", 15f, TextAlignmentOptions.Center,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -88f), new Vector2(600f, 44f), Color.white, FontStyles.Normal);

            // 3 Merchant offer cards
            for (int i = 0; i < StrategicEventDirector.MerchantOfferCount; i++)
            {
                int captured = i;
                float x = (i - 1) * 204f;
                var card = CreateActionButton(frameGo.transform, $"MerchantOffer_{i}",
                    new Vector2(x, -26f), new Vector2(190f, 122f),
                    new Color(0.20f, 0.24f, 0.36f, 0.96f), () => TryBuyMerchantSlot(captured), out var lbl);
                _offerButtons[i] = card;
                _offerLabels[i] = lbl;
            }

            // Blood Pact confirm/decline row
            _bloodPactRow = new GameObject("BloodPactRow", typeof(RectTransform));
            _bloodPactRow.transform.SetParent(frameGo.transform, false);
            var bpRt = _bloodPactRow.GetComponent<RectTransform>();
            bpRt.anchorMin = bpRt.anchorMax = bpRt.pivot = new Vector2(0.5f, 0.5f);
            bpRt.anchoredPosition = new Vector2(0f, -34f);
            bpRt.sizeDelta = new Vector2(520f, 70f);

            CreateActionButton(_bloodPactRow.transform, "BtnAcceptPact", new Vector2(-120f, 0f), new Vector2(210f, 56f),
                new Color(0.62f, 0.14f, 0.22f, 0.98f), () => AcceptBloodPact(), out var acceptLbl);
            acceptLbl.text = UiIconRichText.WithIcon(UiIconRichText.Skull, "계약 체결 (-20% HP)");

            CreateActionButton(_bloodPactRow.transform, "BtnDeclinePact", new Vector2(120f, 0f), new Vector2(210f, 56f),
                new Color(0.26f, 0.30f, 0.40f, 0.98f), DeclineBloodPact, out var declineLbl);
            declineLbl.text = UiIconRichText.WithIcon(UiIconRichText.Cross, "거절하고 떠나기");

            // Close button at bottom
            CreateActionButton(frameGo.transform, "BtnCloseModal", new Vector2(0f, -140f), new Vector2(180f, 40f),
                new Color(0.22f, 0.26f, 0.36f, 0.95f), ResetAndHide, out var closeLbl);
            closeLbl.text = "전투로 복귀";
        }

        private static GameObject CreateActionButton(
            Transform parent, string name, Vector2 pos, Vector2 size, Color color, Action onClick, out TMP_Text label)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;

            var img = go.AddComponent<Image>();
            FantasyUiSkinHelper.ApplySlicedFrame(img, FantasyUiSkinHelper.ButtonBevel, color);
            var btn = go.AddComponent<Button>();
            btn.targetGraphic = img;
            btn.onClick.AddListener(() => onClick?.Invoke());

            label = UiTextFactory.CreateStretch(go.transform, "Label", "", 15f, Color.white,
                TextAlignmentOptions.Center, FontStyles.Bold, withOutline: true);
            label.raycastTarget = false;
            return go;
        }
    }
}
