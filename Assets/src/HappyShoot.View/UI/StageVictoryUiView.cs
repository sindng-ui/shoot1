using System;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Meta;
using HappyShoot.Domain.Progression;
using HappyShoot.Domain.Session;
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

        private GameSessionEntity _gameSession;
        private MetaShopManager _shopManager;
        private SkillTreeManager _skillTreeManager;
        private SkillTreeUiView _skillTreeUiView;
        private InGameGemCounterHudView _gemCounter;
        private CompanionUnlockPopupView _unlockPopupView;
        private bool _hasSettled = false;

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

                if (_goldEarnedText != null)
                    _goldEarnedText.text = $"{UiIconRichText.Tag(UiIconRichText.Gold)} 획득한 전리품 골드: +{_gameSession.GoldEarned} G";

                if (_gameSession.GoldEarned > 0)
                {
                    if (_skillTreeManager != null) _skillTreeManager.AddGold(_gameSession.GoldEarned);
                    else if (_shopManager != null) _shopManager.AddGold(_gameSession.GoldEarned);
                }

                if (_gemCounter != null && _skillTreeManager != null)
                {
                    int r = _gemCounter.RunRubyCount;
                    int e = _gemCounter.RunEmeraldCount;
                    int a = _gemCounter.RunAmethystCount;

                    if (r > 0) _skillTreeManager.AddGems(GemType.Ruby, r);
                    if (e > 0) _skillTreeManager.AddGems(GemType.Emerald, e);
                    if (a > 0) _skillTreeManager.AddGems(GemType.Amethyst, a);

                    if (_gemsEarnedText != null)
                    {
                        _gemsEarnedText.text = $"{UiIconRichText.Tag(UiIconRichText.Gem)} 획득한 영구 보석: " +
                            $"{UiIconRichText.Tag(UiIconRichText.Ruby)}+{r}  {UiIconRichText.Tag(UiIconRichText.Emerald)}+{e}  {UiIconRichText.Tag(UiIconRichText.Amethyst)}+{a}";
                    }
                }

                if (_skillTreeManager != null) _skillTreeManager.IncrementClearCount();
                int currentClears = _skillTreeManager != null ? _skillTreeManager.ClearCount : 0;

                if (_companionRewardText != null)
                {
                    if (currentClears == 1)
                        _companionRewardText.text = $"{UiIconRichText.Tag(UiIconRichText.Star)} [1회차 클리어 특전]: 호위 전사(Warrior) 영구 합류 완료!";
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
            dialogRt.sizeDelta = new Vector2(740f, 620f);
            var dialogImg = dialogGo.AddComponent<Image>();
            dialogImg.sprite = SpriteHelper.GetOrCreateWhiteSprite();
            dialogImg.color = new Color(0.10f, 0.14f, 0.22f, 0.98f);
            var outline = dialogGo.AddComponent<Outline>();
            outline.effectColor = new Color(1.0f, 0.85f, 0.25f, 0.85f);
            outline.effectDistance = new Vector2(2f, -2f);

            _titleText = UiTextFactory.CreateCentered(
                dialogGo.transform, "TitleText",
                $"{UiIconRichText.Tag(UiIconRichText.Trophy)} STAGE CLEAR - VICTORY!",
                38f, new Vector2(0f, 224f), new Vector2(680f, 64f),
                new Color(1.0f, 0.85f, 0.25f, 1.0f), TextAlignmentOptions.Center, FontStyles.Bold, withOutline: true);

            _survivalTimeText = CreateStatText(dialogGo.transform, new Vector2(0f, 140f));
            _killCountText = CreateStatText(dialogGo.transform, new Vector2(0f, 96f));
            _goldEarnedText = CreateStatText(dialogGo.transform, new Vector2(0f, 52f), new Color(1.0f, 0.85f, 0.2f));
            _gemsEarnedText = CreateStatText(dialogGo.transform, new Vector2(0f, 8f), new Color(0.3f, 0.95f, 1.0f));
            _companionRewardText = CreateStatText(dialogGo.transform, new Vector2(0f, -38f), new Color(0.4f, 1.0f, 0.6f));

            var skillTreeBtnGo = new GameObject("BtnOpenSkillTree", typeof(RectTransform));
            skillTreeBtnGo.transform.SetParent(dialogGo.transform, false);
            var stRt = skillTreeBtnGo.GetComponent<RectTransform>();
            stRt.anchoredPosition = new Vector2(0f, -124f);
            stRt.sizeDelta = new Vector2(580f, 68f);
            var stImg = skillTreeBtnGo.AddComponent<Image>();
            stImg.color = new Color(0.85f, 0.65f, 0.10f, 1.0f);
            _openSkillTreeButton = skillTreeBtnGo.AddComponent<Button>();
            _openSkillTreeButton.onClick.AddListener(OnOpenSkillTreeClicked);

            UiTextFactory.CreateStretch(
                skillTreeBtnGo.transform, "Label",
                $"{UiIconRichText.Tag(UiIconRichText.Gem)} 승리자의 특전: 영구 성장 & 스킬 트리 개방",
                23f, Color.black);

            var retryBtnGo = new GameObject("BtnRetry", typeof(RectTransform));
            retryBtnGo.transform.SetParent(dialogGo.transform, false);
            var reRt = retryBtnGo.GetComponent<RectTransform>();
            reRt.anchoredPosition = new Vector2(0f, -214f);
            reRt.sizeDelta = new Vector2(400f, 58f);
            var reImg = retryBtnGo.AddComponent<Image>();
            reImg.color = new Color(0.25f, 0.35f, 0.45f, 1.0f);
            _retryButton = retryBtnGo.AddComponent<Button>();
            _retryButton.onClick.AddListener(OnRetryClicked);

            UiTextFactory.CreateStretch(
                retryBtnGo.transform, "Label",
                $"{UiIconRichText.Tag(UiIconRichText.Restart)} 새로운 모험 시작 (재도전)",
                21f, Color.white);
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
            TimeScaleManager.ResetAll();
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }
    }
}
