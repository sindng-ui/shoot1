using System;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.Meta;
using HappyShoot.Domain.Progression;
using HappyShoot.Domain.Session;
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
        private bool _hasSettled = false;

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

                if (_goldEarnedText != null)
                    _goldEarnedText.text = $"{UiIconRichText.Tag(UiIconRichText.Gold)} 획득 골드: +{_gameSession.GoldEarned} G (저장 완료)";

                if (_skillTreeManager != null && _gameSession.GoldEarned > 0)
                {
                    _skillTreeManager.AddGold(_gameSession.GoldEarned);
                }

                string gemTag = UiIconRichText.Tag(UiIconRichText.Gem);
                string rubyTag = UiIconRichText.Tag(UiIconRichText.Ruby);
                string emeraldTag = UiIconRichText.Tag(UiIconRichText.Emerald);
                string amethystTag = UiIconRichText.Tag(UiIconRichText.Amethyst);

                if (_gemCounter != null && _skillTreeManager != null)
                {
                    int r = _gemCounter.RunRubyCount;
                    int e = _gemCounter.RunEmeraldCount;
                    int a = _gemCounter.RunAmethystCount;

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
            }

            Utils.HitStopManager.Instance?.CancelHitStop();
            Utils.TimeScaleManager.PushPause("game_over");
        }

        public void OnRetryClicked()
        {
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
            dialogRt.sizeDelta = new Vector2(560f, 660f);
            var dialogImg = dialogGo.AddComponent<Image>();
            dialogImg.sprite = Utils.SpriteHelper.GetOrCreateWhiteSprite();
            dialogImg.color = new Color(0.18f, 0.12f, 0.15f, 0.98f);
            var outline = dialogGo.AddComponent<Outline>();
            outline.effectColor = new Color(0.95f, 0.30f, 0.30f, 0.80f);
            outline.effectDistance = new Vector2(2f, -2f);

            string skull = UiIconRichText.Tag(UiIconRichText.Skull);
            UiTextFactory.Create(
                dialogGo.transform, "Title", $"{skull} 게임 오버 {skull}", 38f, TextAlignmentOptions.Center,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -50f), new Vector2(460f, 56f),
                new Color(1f, 0.3f, 0.3f, 1f), FontStyles.Bold, withOutline: true);

            _survivalTimeText = UiTextFactory.CreateCentered(dialogGo.transform, "TimeText", "", 24f, new Vector2(0f, 110f), new Vector2(460f, 40f), Color.white, TextAlignmentOptions.MidlineLeft);
            _killCountText = UiTextFactory.CreateCentered(dialogGo.transform, "KillsText", "", 24f, new Vector2(0f, 62f), new Vector2(460f, 40f), Color.white, TextAlignmentOptions.MidlineLeft);
            _levelReachedText = UiTextFactory.CreateCentered(dialogGo.transform, "LevelText", "", 24f, new Vector2(0f, 14f), new Vector2(460f, 40f), Color.white, TextAlignmentOptions.MidlineLeft);
            _goldEarnedText = UiTextFactory.CreateCentered(dialogGo.transform, "GoldText", "", 24f, new Vector2(0f, -34f), new Vector2(460f, 40f), new Color(1f, 0.85f, 0.3f, 1f), TextAlignmentOptions.MidlineLeft);
            _gemsEarnedText = UiTextFactory.CreateCentered(dialogGo.transform, "GemsText", "", 22f, new Vector2(0f, -82f), new Vector2(460f, 40f), new Color(0.9f, 0.6f, 1f, 1f), TextAlignmentOptions.MidlineLeft);

            _retryButton = CreateButton(dialogGo.transform, "RetryBtn", UiIconRichText.WithIcon(UiIconRichText.Restart, "다시 도전하기"), new Vector2(0f, -195f), new Color(0.2f, 0.7f, 0.4f, 1f), OnRetryClicked);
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
