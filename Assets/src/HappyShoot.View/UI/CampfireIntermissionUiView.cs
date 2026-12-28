using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.Gems;
using HappyShoot.Domain.LevelDesign;
using HappyShoot.Domain.Session;
using HappyShoot.View.UI.Core;
using HappyShoot.View.Utils;

namespace HappyShoot.View.UI
{
    /// <summary>
    /// Non-singleton Zero-Blur 9-Slice Campfire Intermission Modal (Killer Feature #3).
    /// Appears during continuous Act 1 -> 2 -> 3 -> 4 transitions: free full party rest + Bonus A 20s Warmth buff,
    /// 3-slot in-run gold camp shop, next-Act boss scouting briefing, and 15s auto-depart countdown.
    /// </summary>
    public sealed class CampfireIntermissionUiView : MonoBehaviour
    {
        private const string PauseKey = "campfire";

        private readonly CampfireIntermissionDirector _director = new CampfireIntermissionDirector();
        private GameSessionEntity _session;
        private Func<ExpeditionParty> _partyResolver;
        private RelicManager _relics;
        private GemManager _gems;
        private FeverGaugeSystem _fever;
        private Action<PlayerEntity> _onSkillBoost;
        private Action _onDepartCallback;

        private GameObject _modalRoot;
        private RectTransform _frameRt;
        private TMP_Text _titleText;
        private TMP_Text _timerText;
        private TMP_Text _goldText;
        private TMP_Text _briefingText;
        private readonly Button[] _shopButtons = new Button[CampfireIntermissionDirector.ShopOfferCount];
        private readonly TMP_Text[] _shopLabels = new TMP_Text[CampfireIntermissionDirector.ShopOfferCount];
        private int _cachedSec = -1;

        public bool IsOpen => _modalRoot != null && _modalRoot.activeSelf;
        public CampfireIntermissionDirector Director => _director;

        public void Initialize(
            GameSessionEntity session,
            Func<ExpeditionParty> partyResolver,
            RelicManager relics,
            GemManager gems,
            FeverGaugeSystem fever,
            Action<PlayerEntity> onSkillBoost = null)
        {
            _session = session;
            _partyResolver = partyResolver;
            _relics = relics;
            _gems = gems;
            _fever = fever;
            _onSkillBoost = onSkillBoost;
            BuildUi();
            ResetAndHide();
        }

        private void OnDestroy()
        {
            TimeScaleManager.PopPause(PauseKey);
        }

        public void OpenForNextAct(GameAct nextAct, Action onDepart)
        {
            if (_modalRoot == null) BuildUi();
            _onDepartCallback = onDepart;
            _director.BeginIntermission(nextAct, _partyResolver?.Invoke());
            _cachedSec = -1;

            var b = _director.ActiveBriefing;
            if (_titleText != null)
            {
                _titleText.text = UiIconRichText.WithIcon(UiIconRichText.Fire, "중간 야영지 정비 — 모닥불의 온기");
            }
            if (_briefingText != null)
            {
                _briefingText.text =
                    $"<b>다음 전장: {b.ActNameKo}</b>\n" +
                    $"중간보스: {b.MidBossNameKo}  |  최종보스: {b.FinalBossNameKo}\n" +
                    $"<color=#FFE08A>정찰 팁: {b.TacticalTipKo}</color>\n" +
                    $"<color=#8BFFB8>전원 HP 100% 회복 + 20초 출발 버프(이속 +15% · 피버 +25%) 적용 완료!</color>";
            }

            RefreshShopButtons();
            RefreshTimerText();
            _modalRoot.SetActive(true);
            TimeScaleManager.PushPause(PauseKey);
            UiMotionHelper.TriggerSpringPopIn(_frameRt, 0f, 0.18f);
        }

        public void DepartNow()
        {
            if (!IsOpen) return;
            _director.ConfirmDepartNow();
            var cb = _onDepartCallback;
            ResetAndHide();
            cb?.Invoke();
        }

        public bool ClickShopOfferForTest(int slotIndex)
        {
            return TryBuyCampOffer(slotIndex);
        }

        public void ResetAndHide()
        {
            _director.Reset();
            _onDepartCallback = null;
            if (_modalRoot != null && _modalRoot.activeSelf)
            {
                _modalRoot.SetActive(false);
            }
            TimeScaleManager.PopPause(PauseKey);
        }

        private void Update()
        {
            if (!IsOpen) return;
            if (_director.Tick(Time.unscaledDeltaTime))
            {
                DepartNow();
                return;
            }
            RefreshTimerText();
        }

        private bool TryBuyCampOffer(int slotIndex)
        {
            bool ok = _director.TryPurchaseOffer(
                slotIndex, _session, _partyResolver?.Invoke(), _relics, _gems, _fever, _onSkillBoost);
            RefreshShopButtons();
            return ok;
        }

        private void RefreshTimerText()
        {
            int sec = Mathf.CeilToInt(_director.RemainingSeconds);
            if (sec == _cachedSec || _timerText == null) return;
            _cachedSec = sec;
            _timerText.text = UiIconRichText.WithIcon(UiIconRichText.Timer, $"자동 출격까지 {sec}초");
        }

        private void RefreshShopButtons()
        {
            int gold = _session != null ? _session.GoldEarned : 0;
            if (_goldText != null)
            {
                _goldText.text = UiIconRichText.WithIcon(UiIconRichText.Gold, $"보유 인런 골드: {gold} G");
            }
            for (int i = 0; i < CampfireIntermissionDirector.ShopOfferCount; i++)
            {
                if (_shopButtons[i] == null) continue;
                var offer = _director.GetOffer(i);
                _shopButtons[i].interactable = !offer.Purchased && gold >= offer.GoldCost;
                if (_shopLabels[i] != null)
                {
                    string price = offer.Purchased ? "[보급 완료]" : $"{offer.GoldCost} G";
                    _shopLabels[i].text = $"<b>{offer.TitleKo}</b>\n<size=12>{offer.DescriptionKo}</size>\n{price}";
                }
            }
        }

        private void BuildUi()
        {
            if (_modalRoot != null) return;
            var canvasMgr = UiCanvasManager.EnsureInitialized();
            _modalRoot = canvasMgr.CreateModalRoot(
                UiLayer.Popup, "CampfireIntermissionModal", subPriority: 55,
                backdropColor: new Color(0.05f, 0.03f, 0.02f, 0.80f),
                out var safeRoot, clickableBackdrop: false);

            var frameGo = new GameObject("CampfireFrame", typeof(RectTransform));
            frameGo.transform.SetParent(safeRoot, false);
            _frameRt = frameGo.GetComponent<RectTransform>();
            _frameRt.anchorMin = _frameRt.anchorMax = _frameRt.pivot = new Vector2(0.5f, 0.5f);
            _frameRt.sizeDelta = new Vector2(780f, 450f);

            var bg = frameGo.AddComponent<Image>();
            FantasyUiSkinHelper.ApplySlicedFrame(bg, FantasyUiSkinHelper.PanelOrnateGold, new Color(0.16f, 0.09f, 0.06f, 0.98f));

            _titleText = UiTextFactory.Create(frameGo.transform, "Title", "중간 야영지 정비", 24f, TextAlignmentOptions.Left,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(28f, -20f), new Vector2(520f, 34f), new Color(1.0f, 0.84f, 0.36f, 1f), FontStyles.Bold, withOutline: true);

            _timerText = UiTextFactory.Create(frameGo.transform, "Timer", "15초", 16f, TextAlignmentOptions.Right,
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-28f, -24f), new Vector2(210f, 28f), new Color(1.0f, 0.92f, 0.60f, 1f), FontStyles.Bold);

            _briefingText = UiTextFactory.Create(frameGo.transform, "Briefing", "", 14.5f, TextAlignmentOptions.Center,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -68f), new Vector2(720f, 96f), Color.white, FontStyles.Normal, withOutline: true);

            _goldText = UiTextFactory.Create(frameGo.transform, "Gold", "", 16f, TextAlignmentOptions.Center,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, 34f), new Vector2(400f, 26f), new Color(1.0f, 0.88f, 0.28f, 1f), FontStyles.Bold);

            for (int i = 0; i < CampfireIntermissionDirector.ShopOfferCount; i++)
            {
                int captured = i;
                var btnGo = new GameObject($"CampShop_{i}", typeof(RectTransform));
                btnGo.transform.SetParent(frameGo.transform, false);
                var rt = btnGo.GetComponent<RectTransform>();
                rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
                rt.anchoredPosition = new Vector2((i - 1) * 236f, -44f);
                rt.sizeDelta = new Vector2(220f, 118f);

                var img = btnGo.AddComponent<Image>();
                FantasyUiSkinHelper.ApplySlicedFrame(img, FantasyUiSkinHelper.ButtonBevel, new Color(0.28f, 0.18f, 0.12f, 0.98f));
                var btn = btnGo.AddComponent<Button>();
                btn.targetGraphic = img;
                btn.onClick.AddListener(() => TryBuyCampOffer(captured));
                _shopButtons[i] = btn;

                var lbl = UiTextFactory.CreateStretch(btnGo.transform, "Lbl", "", 14f, Color.white,
                    TextAlignmentOptions.Center, FontStyles.Bold, withOutline: true);
                lbl.raycastTarget = false;
                _shopLabels[i] = lbl;
            }

            // Depart Now button
            var departGo = new GameObject("BtnDepartNow", typeof(RectTransform));
            departGo.transform.SetParent(frameGo.transform, false);
            var drt = departGo.GetComponent<RectTransform>();
            drt.anchorMin = drt.anchorMax = drt.pivot = new Vector2(0.5f, 0f);
            drt.anchoredPosition = new Vector2(0f, 24f);
            drt.sizeDelta = new Vector2(300f, 52f);
            var dImg = departGo.AddComponent<Image>();
            FantasyUiSkinHelper.ApplySlicedFrame(dImg, FantasyUiSkinHelper.ButtonBevel, new Color(0.82f, 0.42f, 0.14f, 1f));
            var dBtn = departGo.AddComponent<Button>();
            dBtn.targetGraphic = dImg;
            dBtn.onClick.AddListener(DepartNow);

            var dLbl = UiTextFactory.CreateStretch(departGo.transform, "Lbl",
                UiIconRichText.WithIcon(UiIconRichText.Play, "정비 완료 — 다음 Act 즉시 출격!"), 17f, Color.white,
                TextAlignmentOptions.Center, FontStyles.Bold, withOutline: true);
            dLbl.raycastTarget = false;
        }
    }
}
