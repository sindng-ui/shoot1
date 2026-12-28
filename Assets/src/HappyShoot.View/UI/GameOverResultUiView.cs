using System;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using HappyShoot.Domain.Achievements;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.Meta;
using HappyShoot.Domain.Progression;
using HappyShoot.Domain.Save;
using HappyShoot.Domain.Session;
using HappyShoot.Domain.Stats;
using HappyShoot.View.Modes;
using HappyShoot.View.Shop;
using HappyShoot.View.SkillTree;
using HappyShoot.View.UI.Core;

namespace HappyShoot.View.UI
{
    /// <summary>
    /// Game Over summary popup mounted on UiLayer.Popup (1920x1080, FullBleed Backdrop + SafeArea Content).
    /// Settles earned gold & gems into permanent storage using TextMeshProUGUI and crisp sprite icons.
    /// </summary>
    public class GameOverResultUiView : MonoBehaviour
    {
        [Header("UI References")]
        [SerializeField] private GameObject _panelRoot;
        [SerializeField] private TMP_Text _survivalTimeText;
        [SerializeField] private TMP_Text _killCountText;
        [SerializeField] private TMP_Text _levelReachedText;
        [SerializeField] private TMP_Text _goldEarnedText;
        [SerializeField] private Button _retryButton;
        [SerializeField] private Button _openShopButton;

        private GameSessionEntity _gameSession;
        private EventBus _eventBus;
        private MetaShopManager _shopManager;
        private MetaShopUiView _shopView;
        private SkillTreeManager _skillTreeManager;
        private SkillTreeUiView _skillTreeUiView;
        private InGameGemCounterHudView _gemCounter;
        private TMP_Text _gemsEarnedText;
        private TMP_Text _endlessRecordText;
        private GameObject _summaryGroup;
        private DamageMeterPanelView _damageMeterPanel;
        private Image _tabSummaryBg;
        private Image _tabMeterBg;
        private UnifiedSaveManager _saveManager;
        private AchievementManager _achievementManager;
        private DamageMeterTracker _damageMeter;
        private EndlessModeController _endlessCtrl;
        private Action _onReturnToHub;
        private bool _hasSettled = false;

        public event Action<bool> OnRunSettled;
        public void SetReturnToHubCallback(Action onReturnToHub) => _onReturnToHub = onReturnToHub;
        public void ResetSettlementFlag() => _hasSettled = false;

        public void ResetAndHide()
        {
            _hasSettled = false;
            if (_panelRoot != null) _panelRoot.SetActive(false);
            Utils.TimeScaleManager.PopPause("game_over");
        }

        public void ConfigurePhase5(
            UnifiedSaveManager saveManager,
            AchievementManager achievementManager,
            DamageMeterTracker damageMeter,
            EndlessModeController endlessCtrl = null)
        {
            _saveManager = saveManager;
            _achievementManager = achievementManager;
            _damageMeter = damageMeter;
            _endlessCtrl = endlessCtrl;
        }

        public void Initialize(
            GameSessionEntity gameSession,
            EventBus eventBus,
            MetaShopManager shopManager = null,
            MetaShopUiView shopView = null,
            SkillTreeManager skillTreeManager = null,
            SkillTreeUiView skillTreeUiView = null,
            InGameGemCounterHudView gemCounter = null)
        {
            _gameSession = gameSession;
            _eventBus = eventBus;
            _shopManager = shopManager;
            _shopView = shopView;
            _skillTreeManager = skillTreeManager;
            _skillTreeUiView = skillTreeUiView;
            _gemCounter = gemCounter;

            if (_shopView != null) _shopView.OnShopClosed += OnShopClosed;

            EnsureUiElements();

            if (_eventBus != null) _eventBus.Subscribe<PlayerDiedEvent>(OnPlayerDied);
            if (_panelRoot != null) _panelRoot.SetActive(false);
        }

        private void OnDestroy()
        {
            if (_shopView != null) _shopView.OnShopClosed -= OnShopClosed;
            if (_eventBus != null) _eventBus.Unsubscribe<PlayerDiedEvent>(OnPlayerDied);
        }

        private void OnShopClosed()
        {
            if (_gameSession != null && _gameSession.IsGameOver && _panelRoot != null)
            {
                _panelRoot.SetActive(true);
            }
        }

        private void OnPlayerDied(PlayerDiedEvent evt) => ShowGameOverPopup();

        public void ShowGameOverPopup()
        {
            if (_hasSettled) return;
            _hasSettled = true;

            _gameSession?.SetGameOver();
            if (_panelRoot != null) _panelRoot.SetActive(true);

            if (_gameSession != null)
            {
                if (_survivalTimeText != null)
                    _survivalTimeText.text = $"{UiIconRichText.Tag(UiIconRichText.Timer)} 생존 시간: {_gameSession.GetFormattedTime()}";

                if (_killCountText != null)
                    _killCountText.text = $"{UiIconRichText.Tag(UiIconRichText.Skull)} 처치한 적: {_gameSession.KillCount} 마리";

                if (_levelReachedText != null)
                    _levelReachedText.text = $"{UiIconRichText.Tag(UiIconRichText.Star)} 달성 레벨: Lv.{_gameSession.PlayerLevel}";

                int unsettledGold = _gameSession.ConsumeUnsettledGold();
                if (_goldEarnedText != null)
                    _goldEarnedText.text = $"{UiIconRichText.Tag(UiIconRichText.Gold)} 획득 골드: +{unsettledGold} G (저장 완료)";

                if (_skillTreeManager != null && unsettledGold > 0)
                {
                    _skillTreeManager.AddGold(unsettledGold);
                }

                string gemTag = UiIconRichText.Tag(UiIconRichText.Gem);
                string rubyTag = UiIconRichText.Tag(UiIconRichText.Ruby);
                string emeraldTag = UiIconRichText.Tag(UiIconRichText.Emerald);
                string amethystTag = UiIconRichText.Tag(UiIconRichText.Amethyst);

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
                        _gemsEarnedText.text = $"{gemTag} 획득 보석(저장): {rubyTag}+{r}  {emeraldTag}+{e}  {amethystTag}+{a}";
                }
                else if (_gemsEarnedText != null)
                {
                    _gemsEarnedText.text = $"{gemTag} 획득 보석: {rubyTag}+0  {emeraldTag}+0  {amethystTag}+0";
                }

                _saveManager?.RecordRunSummary(_gameSession.ElapsedTime, _gameSession.KillCount);
                if (_endlessRecordText != null)
                {
                    if (_gameSession.IsEndlessMode)
                    {
                        int wave = _endlessCtrl != null ? _endlessCtrl.CurrentWave : 1;
                        bool isNewBest = _saveManager != null && _saveManager.RecordEndlessRun(_gameSession.ElapsedTime, wave, _gameSession.KillCount);
                        _endlessRecordText.gameObject.SetActive(true);
                        _endlessRecordText.text = isNewBest
                            ? $"{UiIconRichText.Tag(UiIconRichText.Trophy)} 무한 Wave {wave} 도달! — 신기록 달성!"
                            : $"{UiIconRichText.Tag(UiIconRichText.Skull)} 무한 Wave {wave} 도달";
                        _endlessCtrl?.StopEndlessMode();
                    }
                    else
                    {
                        _endlessRecordText.gameObject.SetActive(false);
                    }
                }

                _achievementManager?.EvaluateProgress(_gameSession, _damageMeter ?? DamageMeterTracker.ActiveTracker);
                OnRunSettled?.Invoke(false);
                if (_damageMeterPanel != null)
                {
                    var tracker = _damageMeter ?? DamageMeterTracker.ActiveTracker;
                    if (tracker != null) _damageMeterPanel.BindReport(tracker.BuildReport(_gameSession.ElapsedTime));
                }
                SwitchTab(showMeter: false);
            }

            Utils.HitStopManager.Instance?.CancelHitStop();
            Utils.TimeScaleManager.PushPause("game_over");
        }

        public void OnRetryClicked()
        {
            if (_onReturnToHub != null)
            {
                Debug.Log("[GameOverResultUiView] Returning instantaneously to Hub Sanctuary (zero scene reload)!");
                _onReturnToHub.Invoke();
                return;
            }

            Debug.Log("[GameOverResultUiView] OnRetryClicked! Reloading active scene...");
            Utils.TimeScaleManager.ResetAll();
            try
            {
                var currentScene = SceneManager.GetActiveScene();
                if (currentScene.buildIndex >= 0) SceneManager.LoadScene(currentScene.buildIndex);
                else if (!string.IsNullOrEmpty(currentScene.name)) SceneManager.LoadScene(currentScene.name);
                else SceneManager.LoadScene(0);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[GameOverResultUiView] Scene load failed, fallback to reload: {ex.Message}");
                SceneManager.LoadScene(SceneManager.GetActiveScene().name);
            }
        }

        public void OnOpenShopClicked()
        {
            if (_skillTreeUiView != null)
            {
                _skillTreeUiView.Show();
                return;
            }
            if (_shopView != null)
            {
                if (_panelRoot != null) _panelRoot.SetActive(false);
                _shopView.ShowShop();
            }
        }

        private void EnsureUiElements()
        {
            if (_panelRoot != null) return;

            var canvasMgr = UiCanvasManager.EnsureInitialized();
            _panelRoot = canvasMgr.CreateModalRoot(
                UiLayer.Popup, "GameOverPanel", subPriority: 60,
                backdropColor: new Color(0.12f, 0.02f, 0.02f, 0.90f),
                out var safeRoot);

            var dialogGo = new GameObject("StatsBox", typeof(RectTransform));
            dialogGo.transform.SetParent(safeRoot, false);
            var dialogRt = dialogGo.GetComponent<RectTransform>();
            dialogRt.anchorMin = new Vector2(0.5f, 0.5f);
            dialogRt.anchorMax = new Vector2(0.5f, 0.5f);
            dialogRt.sizeDelta = new Vector2(760f, 670f);
            var dialogImg = dialogGo.AddComponent<Image>();
            dialogImg.sprite = Utils.SpriteHelper.GetOrCreateWhiteSprite();
            dialogImg.color = new Color(0.18f, 0.12f, 0.15f, 0.98f);
            var outline = dialogGo.AddComponent<Outline>();
            outline.effectColor = new Color(0.95f, 0.30f, 0.30f, 0.80f);
            outline.effectDistance = new Vector2(2f, -2f);

            string skull = UiIconRichText.Tag(UiIconRichText.Skull);
            UiTextFactory.Create(
                dialogGo.transform, "Title", $"{skull} 게임 오버 {skull}", 36f, TextAlignmentOptions.Center,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -24f), new Vector2(480f, 50f),
                new Color(1f, 0.3f, 0.3f, 1f), FontStyles.Bold, withOutline: true);

            var sumTabGo = CreateButton(dialogGo.transform, "TabSummary", "전투 요약", new Vector2(-115f, 224f), new Color(0.45f, 0.25f, 0.72f, 1f), () => SwitchTab(false));
            sumTabGo.GetComponent<RectTransform>().sizeDelta = new Vector2(210f, 44f);
            _tabSummaryBg = sumTabGo.GetComponent<Image>();
            var metTabGo = CreateButton(dialogGo.transform, "TabMeter", UiIconRichText.WithIcon(UiIconRichText.Crit, "딜 미터기"), new Vector2(115f, 224f), new Color(0.22f, 0.22f, 0.30f, 0.9f), () => SwitchTab(true));
            metTabGo.GetComponent<RectTransform>().sizeDelta = new Vector2(210f, 44f);
            _tabMeterBg = metTabGo.GetComponent<Image>();

            _summaryGroup = new GameObject("SummaryGroup", typeof(RectTransform));
            _summaryGroup.transform.SetParent(dialogGo.transform, false);
            var sumRt = _summaryGroup.GetComponent<RectTransform>();
            sumRt.anchorMin = Vector2.zero; sumRt.anchorMax = Vector2.one; sumRt.sizeDelta = Vector2.zero;

            _survivalTimeText = UiTextFactory.CreateCentered(_summaryGroup.transform, "TimeText", "", 22f, new Vector2(0f, 140f), new Vector2(520f, 36f), Color.white, TextAlignmentOptions.MidlineLeft);
            _killCountText = UiTextFactory.CreateCentered(_summaryGroup.transform, "KillsText", "", 22f, new Vector2(0f, 96f), new Vector2(520f, 36f), Color.white, TextAlignmentOptions.MidlineLeft);
            _levelReachedText = UiTextFactory.CreateCentered(_summaryGroup.transform, "LevelText", "", 22f, new Vector2(0f, 52f), new Vector2(520f, 36f), Color.white, TextAlignmentOptions.MidlineLeft);
            _goldEarnedText = UiTextFactory.CreateCentered(_summaryGroup.transform, "GoldText", "", 22f, new Vector2(0f, 8f), new Vector2(520f, 36f), new Color(1f, 0.85f, 0.3f, 1f), TextAlignmentOptions.MidlineLeft);
            _gemsEarnedText = UiTextFactory.CreateCentered(_summaryGroup.transform, "GemsText", "", 20f, new Vector2(0f, -36f), new Vector2(520f, 36f), new Color(0.9f, 0.6f, 1f, 1f), TextAlignmentOptions.MidlineLeft);
            _endlessRecordText = UiTextFactory.CreateCentered(_summaryGroup.transform, "EndlessRecordText", "", 21f, new Vector2(0f, -84f), new Vector2(560f, 36f), new Color(1.0f, 0.88f, 0.32f, 1f), TextAlignmentOptions.Center);
            _endlessRecordText.gameObject.SetActive(false);

            _damageMeterPanel = new DamageMeterPanelView(dialogGo.transform, new Vector2(0f, 20f), new Vector2(710f, 336f));

            _retryButton = CreateButton(dialogGo.transform, "RetryBtn", UiIconRichText.WithIcon(UiIconRichText.Restart, "다시 도전하기"), new Vector2(0f, -242f), new Color(0.2f, 0.7f, 0.4f, 1f), OnRetryClicked);
        }

        private void SwitchTab(bool showMeter)
        {
            if (_summaryGroup != null) _summaryGroup.SetActive(!showMeter);
            _damageMeterPanel?.SetVisible(showMeter);
            if (_tabSummaryBg != null) _tabSummaryBg.color = !showMeter ? new Color(0.55f, 0.22f, 0.30f, 1f) : new Color(0.22f, 0.18f, 0.24f, 0.9f);
            if (_tabMeterBg != null) _tabMeterBg.color = showMeter ? new Color(0.55f, 0.22f, 0.30f, 1f) : new Color(0.22f, 0.18f, 0.24f, 0.9f);
        }

        private Button CreateButton(Transform parent, string name, string label, Vector2 anchoredPos, Color btnColor, UnityEngine.Events.UnityAction onClick)
        {
            var btnGo = new GameObject(name, typeof(RectTransform));
            btnGo.transform.SetParent(parent, false);
            var rt = btnGo.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = new Vector2(350f, 64f);

            var img = btnGo.AddComponent<Image>();
            img.sprite = Utils.SpriteHelper.GetOrCreateWhiteSprite();
            img.color = btnColor;

            var btn = btnGo.AddComponent<Button>();
            btn.targetGraphic = img;
            btn.onClick.AddListener(onClick);

            UiTextFactory.CreateStretch(btnGo.transform, "Label", label, 22f, Color.white);
            return btn;
        }
    }
}
