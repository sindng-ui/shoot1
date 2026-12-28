using System;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using HappyShoot.Domain.Achievements;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.Meta;
using HappyShoot.Domain.Progression;
using HappyShoot.Domain.Save;
using HappyShoot.Domain.Session;
using HappyShoot.Domain.Stats;
using HappyShoot.View.Shop;
using HappyShoot.View.SkillTree;
using HappyShoot.View.UI.Core;
using HappyShoot.View.Utils;

namespace HappyShoot.View.UI
{
    /// <summary>
    /// Stage Victory popup mounted on UiLayer.Popup (1920x1080, FullBleed Backdrop + SafeArea Content).
    /// Uses TextMeshProUGUI and crisp sprite icons.
    /// </summary>
    public class StageVictoryUiView : MonoBehaviour
    {
        private GameObject _panelRoot;
        private TMP_Text _titleText;
        private TMP_Text _survivalTimeText;
        private TMP_Text _killCountText;
        private TMP_Text _goldEarnedText;
        private TMP_Text _gemsEarnedText;
        private TMP_Text _companionRewardText;
        private Button _openSkillTreeButton;
        private Button _retryButton;
        private Button _continueNextActButton;
        private TMP_Text _continueNextActLabel;
        private GameObject _summaryGroup;
        private DamageMeterPanelView _damageMeterPanel;
        private Image _tabSummaryBg;
        private Image _tabMeterBg;

        private GameSessionEntity _gameSession;
        private MetaShopManager _shopManager;
        private SkillTreeManager _skillTreeManager;
        private SkillTreeUiView _skillTreeUiView;
        private InGameGemCounterHudView _gemCounter;
        private CompanionUnlockPopupView _unlockPopupView;
        private UnifiedSaveManager _saveManager;
        private AchievementManager _achievementManager;
        private DamageMeterTracker _damageMeter;
        private Action<GameAct> _onContinueNextAct;
        private Action _onReturnToHub;
        private bool _hasSettled = false;

        public event Action<bool> OnRunSettled;
        public void SetReturnToHubCallback(Action onReturnToHub) => _onReturnToHub = onReturnToHub;
        public void ResetSettlementFlag() => _hasSettled = false;

        public void ResetAndHide()
        {
            _hasSettled = false;
            if (_panelRoot != null) _panelRoot.SetActive(false);
            TimeScaleManager.PopPause("stage_victory");
        }

        public void Initialize(
            GameSessionEntity gameSession,
            MetaShopManager shopManager,
            SkillTreeManager skillTreeManager,
            SkillTreeUiView skillTreeUiView,
            InGameGemCounterHudView gemCounter,
            Transform parentCanvasTf,
            CompanionUnlockPopupView unlockPopupView = null)
        {
            _gameSession = gameSession;
            _shopManager = shopManager;
            _skillTreeManager = skillTreeManager;
            _skillTreeUiView = skillTreeUiView;
            _gemCounter = gemCounter;
            _unlockPopupView = unlockPopupView;

            BuildUi();
            if (_panelRoot != null) _panelRoot.SetActive(false);
        }

        public void SetUnlockPopupView(CompanionUnlockPopupView unlockPopupView) => _unlockPopupView = unlockPopupView;

        public void ConfigurePhase5(
            UnifiedSaveManager saveManager,
            AchievementManager achievementManager,
            DamageMeterTracker damageMeter,
            Action<GameAct> onContinueNextAct)
        {
            _saveManager = saveManager;
            _achievementManager = achievementManager;
            _damageMeter = damageMeter;
            _onContinueNextAct = onContinueNextAct;
        }

        public void ShowVictoryPopup()
        {
            if (_hasSettled) return;
            _hasSettled = true;

            Debug.Log("[StageVictoryUiView] ShowVictoryPopup called! Calculating rewards and checking companion unlocks!");
            _gameSession?.SetVictory();

            if (_gameSession != null)
            {
                if (_survivalTimeText != null)
                    _survivalTimeText.text = $"{UiIconRichText.Tag(UiIconRichText.Timer)} 클리어 시간: {_gameSession.GetFormattedTime()}";

                if (_killCountText != null)
                    _killCountText.text = $"{UiIconRichText.Tag(UiIconRichText.Skull)} 격파한 몬스터: {_gameSession.KillCount} 마리";

                int unsettledGold = _gameSession.ConsumeUnsettledGold();
                if (_goldEarnedText != null)
                    _goldEarnedText.text = $"{UiIconRichText.Tag(UiIconRichText.Gold)} 획득한 전리품 골드: +{unsettledGold} G (누적 {_gameSession.GoldEarned} G)";

                if (unsettledGold > 0)
                {
                    if (_skillTreeManager != null) _skillTreeManager.AddGold(unsettledGold);
                    else if (_shopManager != null) _shopManager.AddGold(unsettledGold);
                }

                if (_gemCounter != null && _skillTreeManager != null)
                {
                    _gameSession.ConsumeUnsettledGems(
                        _gemCounter.RunRubyCount,
                        _gemCounter.RunEmeraldCount,
                        _gemCounter.RunAmethystCount,
                        out int r, out int e, out int a);

                    if (r > 0) _skillTreeManager.AddGems(GemType.Ruby, r);
                    if (e > 0) _skillTreeManager.AddGems(GemType.Emerald, e);
                    if (a > 0) _skillTreeManager.AddGems(GemType.Amethyst, a);

                    if (_gemsEarnedText != null)
                    {
                        _gemsEarnedText.text = $"{UiIconRichText.Tag(UiIconRichText.Gem)} 획득한 영구 보석: " +
                            $"{UiIconRichText.Tag(UiIconRichText.Ruby)}+{r}  {UiIconRichText.Tag(UiIconRichText.Emerald)}+{e}  {UiIconRichText.Tag(UiIconRichText.Amethyst)}+{a}";
                    }
                }

                if (_skillTreeManager != null && _gameSession.TryConsumeRunClearCountIncrement())
                {
                    _skillTreeManager.IncrementClearCount();
                }
                int currentClears = _skillTreeManager != null ? _skillTreeManager.ClearCount : 0;

                GameAct clearedAct = _gameSession.CurrentAct;
                _saveManager?.RecordActClear(clearedAct);
                _saveManager?.RecordRunSummary(_gameSession.ElapsedTime, _gameSession.KillCount);
                _achievementManager?.EvaluateProgress(_gameSession, _damageMeter ?? DamageMeterTracker.ActiveTracker);
                OnRunSettled?.Invoke(true);

                if (_damageMeterPanel != null)
                {
                    var tracker = _damageMeter ?? DamageMeterTracker.ActiveTracker;
                    if (tracker != null) _damageMeterPanel.BindReport(tracker.BuildReport(_gameSession.ElapsedTime));
                }
                SwitchTab(showMeter: false);
                RefreshContinueNextActButton(clearedAct);

                if (_companionRewardText != null)
                {
                    if (clearedAct == GameAct.Act4)
                        _companionRewardText.text = $"{UiIconRichText.Tag(UiIconRichText.Crown)} 전 캠페인 완전 정복! 공허 황제 오블리비온 격파!";
                    else if (clearedAct == GameAct.Act3)
                        _companionRewardText.text = $"{UiIconRichText.Tag(UiIconRichText.Portal)} Act 3 화산 심연 클리어! Act 4 공허 성채 개방!";
                    else if (clearedAct == GameAct.Act2)
                        _companionRewardText.text = $"{UiIconRichText.Tag(UiIconRichText.Fire)} Act 2 요새 탈출 성공! Act 3 화산 심연 개방!";
                    else if (currentClears == 1)
                        _companionRewardText.text = $"{UiIconRichText.Tag(UiIconRichText.Star)} [1회차 클리어 특전]: 전사 영구 합류 + Act 2 & 무한 모드 개방!";
                    else if (currentClears == 2)
                        _companionRewardText.text = $"{UiIconRichText.Tag(UiIconRichText.Star)} [2회차 클리어 특전]: 지원 궁수(Ranger) 영구 합류 완료!";
                    else
                        _companionRewardText.text = $"{UiIconRichText.Tag(UiIconRichText.Trophy)} {currentClears}회차 정복 완료! (3인 마법 원정대 출격 준비 완료)";
                }

                HitStopManager.Instance?.CancelHitStop();
                TimeScaleManager.PushPause("stage_victory");

                if (currentClears == 1 && _unlockPopupView != null)
                {
                    _unlockPopupView.Show(CompanionType.Warrior, OpenVictoryPanel);
                    return;
                }
                else if (currentClears == 2 && _unlockPopupView != null)
                {
                    _unlockPopupView.Show(CompanionType.Ranger, OpenVictoryPanel);
                    return;
                }
            }

            OpenVictoryPanel();
        }

        private void OpenVictoryPanel()
        {
            if (_panelRoot != null) _panelRoot.SetActive(true);
            TimeScaleManager.PushPause("stage_victory");
        }

        private void BuildUi()
        {
            var canvasMgr = UiCanvasManager.EnsureInitialized();
            _panelRoot = canvasMgr.CreateModalRoot(
                UiLayer.Popup, "VictoryPanelRoot", subPriority: 80,
                backdropColor: new Color(0.02f, 0.05f, 0.12f, 0.94f),
                out var safeRoot);

            var dialogGo = new GameObject("DialogFrame", typeof(RectTransform));
            dialogGo.transform.SetParent(safeRoot, false);
            var dialogRt = dialogGo.GetComponent<RectTransform>();
            dialogRt.sizeDelta = new Vector2(780f, 690f);
            var dialogImg = dialogGo.AddComponent<Image>();
            dialogImg.sprite = SpriteHelper.GetOrCreateWhiteSprite();
            dialogImg.color = new Color(0.10f, 0.14f, 0.22f, 0.98f);
            var outline = dialogGo.AddComponent<Outline>();
            outline.effectColor = new Color(1.0f, 0.85f, 0.25f, 0.85f);
            outline.effectDistance = new Vector2(2f, -2f);

            _titleText = UiTextFactory.CreateCentered(
                dialogGo.transform, "TitleText",
                $"{UiIconRichText.Tag(UiIconRichText.Trophy)} STAGE CLEAR - VICTORY!",
                34f, new Vector2(0f, 294f), new Vector2(700f, 52f),
                new Color(1.0f, 0.85f, 0.25f, 1.0f), TextAlignmentOptions.Center, FontStyles.Bold, withOutline: true);

            BuildTabStrip(dialogGo.transform, new Vector2(0f, 234f));

            _summaryGroup = new GameObject("SummaryGroup", typeof(RectTransform));
            _summaryGroup.transform.SetParent(dialogGo.transform, false);
            var sumRt = _summaryGroup.GetComponent<RectTransform>();
            sumRt.anchorMin = Vector2.zero; sumRt.anchorMax = Vector2.one; sumRt.sizeDelta = Vector2.zero;

            _survivalTimeText = CreateStatText(_summaryGroup.transform, new Vector2(0f, 154f));
            _killCountText = CreateStatText(_summaryGroup.transform, new Vector2(0f, 110f));
            _goldEarnedText = CreateStatText(_summaryGroup.transform, new Vector2(0f, 66f), new Color(1.0f, 0.85f, 0.2f));
            _gemsEarnedText = CreateStatText(_summaryGroup.transform, new Vector2(0f, 22f), new Color(0.3f, 0.95f, 1.0f));
            _companionRewardText = CreateStatText(_summaryGroup.transform, new Vector2(0f, -26f), new Color(0.4f, 1.0f, 0.6f));

            _damageMeterPanel = new DamageMeterPanelView(dialogGo.transform, new Vector2(0f, 46f), new Vector2(720f, 332f));

            // Seamless Next Act Carry-Over Button (Act 1 -> 2 -> 3 -> 4)
            var nextGo = new GameObject("BtnContinueNextAct", typeof(RectTransform));
            nextGo.transform.SetParent(dialogGo.transform, false);
            var nextRt = nextGo.GetComponent<RectTransform>();
            nextRt.anchoredPosition = new Vector2(0f, -158f);
            nextRt.sizeDelta = new Vector2(620f, 56f);
            nextGo.AddComponent<Image>().color = new Color(0.14f, 0.72f, 0.48f, 1.0f);
            _continueNextActButton = nextGo.AddComponent<Button>();
            _continueNextActButton.onClick.AddListener(OnContinueNextActClicked);
            _continueNextActLabel = UiTextFactory.CreateStretch(nextGo.transform, "Label", "", 20f, Color.white);
            nextGo.SetActive(false);

            var skillTreeBtnGo = new GameObject("BtnOpenSkillTree", typeof(RectTransform));
            skillTreeBtnGo.transform.SetParent(dialogGo.transform, false);
            var stRt = skillTreeBtnGo.GetComponent<RectTransform>();
            stRt.anchoredPosition = new Vector2(0f, -226f);
            stRt.sizeDelta = new Vector2(620f, 54f);
            var stImg = skillTreeBtnGo.AddComponent<Image>();
            stImg.color = new Color(0.85f, 0.65f, 0.10f, 1.0f);
            _openSkillTreeButton = skillTreeBtnGo.AddComponent<Button>();
            _openSkillTreeButton.onClick.AddListener(OnOpenSkillTreeClicked);

            UiTextFactory.CreateStretch(
                skillTreeBtnGo.transform, "Label",
                $"{UiIconRichText.Tag(UiIconRichText.Gem)} 영구 성장 & 성좌 스킬 트리 개방",
                20f, Color.black);

            var retryBtnGo = new GameObject("BtnRetry", typeof(RectTransform));
            retryBtnGo.transform.SetParent(dialogGo.transform, false);
            var reRt = retryBtnGo.GetComponent<RectTransform>();
            reRt.anchoredPosition = new Vector2(0f, -292f);
            reRt.sizeDelta = new Vector2(400f, 50f);
            var reImg = retryBtnGo.AddComponent<Image>();
            reImg.color = new Color(0.25f, 0.35f, 0.45f, 1.0f);
            _retryButton = retryBtnGo.AddComponent<Button>();
            _retryButton.onClick.AddListener(OnRetryClicked);

            UiTextFactory.CreateStretch(
                retryBtnGo.transform, "Label",
                $"{UiIconRichText.Tag(UiIconRichText.Restart)} 메인 메뉴 / 새로운 모험",
                19f, Color.white);
        }

        private void BuildTabStrip(Transform parent, Vector2 pos)
        {
            var sumGo = CreateTabBtn(parent, "TabSummary", new Vector2(pos.x - 115f, pos.y), "전투 요약", () => SwitchTab(false));
            _tabSummaryBg = sumGo.GetComponent<Image>();
            var metGo = CreateTabBtn(parent, "TabMeter", new Vector2(pos.x + 115f, pos.y), UiIconRichText.WithIcon(UiIconRichText.Crit, "딜 미터기"), () => SwitchTab(true));
            _tabMeterBg = metGo.GetComponent<Image>();
        }

        private static GameObject CreateTabBtn(Transform parent, string name, Vector2 pos, string label, UnityEngine.Events.UnityAction onClick)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = new Vector2(210f, 44f);
            var img = go.AddComponent<Image>();
            img.sprite = SpriteHelper.GetOrCreateWhiteSprite();
            img.color = new Color(0.22f, 0.28f, 0.40f, 1f);
            var btn = go.AddComponent<Button>();
            btn.targetGraphic = img;
            btn.onClick.AddListener(onClick);
            UiTextFactory.CreateStretch(go.transform, "Label", label, 17f, Color.white);
            return go;
        }

        private void SwitchTab(bool showMeter)
        {
            if (_summaryGroup != null) _summaryGroup.SetActive(!showMeter);
            _damageMeterPanel?.SetVisible(showMeter);
            if (_tabSummaryBg != null) _tabSummaryBg.color = !showMeter ? new Color(0.45f, 0.28f, 0.80f, 1f) : new Color(0.18f, 0.22f, 0.30f, 0.9f);
            if (_tabMeterBg != null) _tabMeterBg.color = showMeter ? new Color(0.45f, 0.28f, 0.80f, 1f) : new Color(0.18f, 0.22f, 0.30f, 0.9f);
        }

        private void RefreshContinueNextActButton(GameAct clearedAct)
        {
            if (_continueNextActButton == null) return;
            bool canContinue = _onContinueNextAct != null && (clearedAct == GameAct.Act1 || clearedAct == GameAct.Act2 || clearedAct == GameAct.Act3);
            _continueNextActButton.gameObject.SetActive(canContinue);
            if (!canContinue || _continueNextActLabel == null) return;

            _continueNextActLabel.text = clearedAct switch
            {
                GameAct.Act1 => UiIconRichText.WithIcon(UiIconRichText.Bastion, "다음 막 연속 출격: Act 2 요새 수호 (빌드 유지!)"),
                GameAct.Act2 => UiIconRichText.WithIcon(UiIconRichText.Fire, "다음 막 연속 출격: Act 3 화산 심연 (빌드 유지!)"),
                GameAct.Act3 => UiIconRichText.WithIcon(UiIconRichText.Portal, "최종 막 연속 출격: Act 4 공허 성채 (빌드 유지!)"),
                _ => ""
            };
        }

        private void OnContinueNextActClicked()
        {
            if (_gameSession == null || _onContinueNextAct == null) return;
            GameAct nextAct = _gameSession.CurrentAct switch
            {
                GameAct.Act1 => GameAct.Act2,
                GameAct.Act2 => GameAct.Act3,
                GameAct.Act3 => GameAct.Act4,
                _ => GameAct.Act2
            };

            _hasSettled = false;
            if (_panelRoot != null) _panelRoot.SetActive(false);
            TimeScaleManager.PopPause("stage_victory");
            _onContinueNextAct.Invoke(nextAct);
        }

        private TMP_Text CreateStatText(Transform parent, Vector2 pos, Color? color = null)
        {
            return UiTextFactory.CreateCentered(
                parent, "StatLine", "", 22f, pos, new Vector2(660f, 38f),
                color ?? Color.white, TextAlignmentOptions.Center, FontStyles.Bold);
        }

        private void OnOpenSkillTreeClicked() => _skillTreeUiView?.Show();

        private void OnRetryClicked()
        {
            if (_onReturnToHub != null)
            {
                _onReturnToHub.Invoke();
                return;
            }
            TimeScaleManager.ResetAll();
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }
    }
}
