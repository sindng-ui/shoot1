using System;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.Session;
using HappyShoot.View.UI.Core;

namespace HappyShoot.View.UI
{
    /// <summary>
    /// Pause Menu popup mounted on UiLayer.Popup (1920x1080, FullBleed Backdrop + SafeArea Content)
    /// using TextMeshProUGUI and sprite icons.
    /// </summary>
    public class PauseMenuUiView : MonoBehaviour
    {
        [Header("UI References")]
        [SerializeField] private GameObject _panelRoot;
        [SerializeField] private Button _resumeButton;
        [SerializeField] private Button _restartButton;
        [SerializeField] private Button _quitButton;

        private GameSessionEntity _gameSession;
        private EventBus _eventBus;
        private SettingsDialogUiView _settingsDialog;
        private CodexUiView _codexView;
        private Player.PlayerView _playerView;
        private TMP_Text _combatStatsSummaryText;
        private GameObject _combatStatsBadgeGo;
        private Action _onReturnToHub;

        public string CombatStatsSummaryText => _combatStatsSummaryText != null ? _combatStatsSummaryText.text : string.Empty;

        public void SetSettingsDialog(SettingsDialogUiView dialog) => _settingsDialog = dialog;
        public void SetCodexView(CodexUiView codexView) => _codexView = codexView;
        public void SetPlayerView(Player.PlayerView playerView) => _playerView = playerView;
        public void SetReturnToHubCallback(Action onReturnToHub) => _onReturnToHub = onReturnToHub;

        public void ResetAndHide()
        {
            _codexView?.Hide();
            if (_panelRoot != null) _panelRoot.SetActive(false);
            Utils.TimeScaleManager.PopPause("pause_menu");
        }

        public void Initialize(GameSessionEntity gameSession, EventBus eventBus)
        {
            _gameSession = gameSession;
            _eventBus = eventBus;

            EnsureUiElements();

            if (_eventBus != null)
            {
                _eventBus.Subscribe<GameStateChangedEvent>(OnGameStateChanged);
            }

            if (_panelRoot != null) _panelRoot.SetActive(false);
        }

        private void OnDestroy()
        {
            if (_eventBus != null)
            {
                _eventBus.Unsubscribe<GameStateChangedEvent>(OnGameStateChanged);
            }
            Utils.TimeScaleManager.PopPause("pause_menu");
        }

        private void Update()
        {
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                if (_codexView != null && _codexView.IsOpen)
                {
                    _codexView.Hide();
                    return;
                }
                if (_settingsDialog != null && _settingsDialog.IsVisible)
                {
                    _settingsDialog.Hide();
                    return;
                }

                if (_gameSession != null)
                {
                    if (_gameSession.IsPlaying && !Utils.TimeScaleManager.IsPaused)
                    {
                        _gameSession.Pause();
                    }
                    else if (_gameSession.IsPaused && Utils.TimeScaleManager.HasPauseReason("pause_menu"))
                    {
                        _gameSession.Resume();
                    }
                }
            }
        }

        private void OnGameStateChanged(GameStateChangedEvent evt)
        {
            if (evt.NewState == GameState.Paused) ShowPauseMenu();
            else if (evt.PreviousState == GameState.Paused && evt.NewState == GameState.Playing) HidePauseMenu();
        }

        public void ShowPauseMenu()
        {
            RefreshCombatStatsSummary();
            if (_panelRoot != null) _panelRoot.SetActive(true);
            Utils.HitStopManager.Instance?.CancelHitStop();
            Utils.TimeScaleManager.PushPause("pause_menu");
        }

        public void RefreshCombatStatsSummary()
        {
            if (_combatStatsSummaryText == null) return;
            var entity = _playerView != null ? _playerView.Entity : null;
            if (entity == null)
            {
                if (_combatStatsBadgeGo != null) _combatStatsBadgeGo.SetActive(false);
                _combatStatsSummaryText.text = string.Empty;
                return;
            }

            if (_combatStatsBadgeGo != null) _combatStatsBadgeGo.SetActive(true);
            float haste = entity.TotalSkillHastePoints;
            float effCdrPct = entity.EffectiveCooldownReduction * 100f;
            float castRate = Domain.Combat.CooldownHastePolicy.ToCastRateMultiplier(entity.EffectiveCooldownReduction);
            float capPct = Domain.Combat.CooldownHastePolicy.MaxEffectiveCdr * 100f;
            _combatStatsSummaryText.text = $"스킬 가속 {haste:0} · 실효 쿨감 {effCdrPct:0.0}% (상한 {capPct:0}%) · {castRate:0.00}x";
        }

        public void HidePauseMenu()
        {
            if (_panelRoot != null) _panelRoot.SetActive(false);
            Utils.TimeScaleManager.PopPause("pause_menu");
        }

        public void OnResumeClicked()
        {
            if (_gameSession != null) _gameSession.Resume();
            else HidePauseMenu();
        }

        public void OnReturnToHubClicked()
        {
            if (_onReturnToHub != null)
            {
                _onReturnToHub.Invoke();
                return;
            }
            OnRestartClicked();
        }

        public void OnRestartClicked()
        {
            Utils.TimeScaleManager.ResetAll();
            var currentScene = SceneManager.GetActiveScene();
            if (!string.IsNullOrEmpty(currentScene.name)) SceneManager.LoadScene(currentScene.name);
            else if (currentScene.buildIndex >= 0) SceneManager.LoadScene(currentScene.buildIndex);
            else SceneManager.LoadScene(0);
        }

        public void OnQuitClicked()
        {
            Utils.TimeScaleManager.ResetAll();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private void EnsureUiElements()
        {
            if (_panelRoot != null) return;

            var canvasMgr = UiCanvasManager.EnsureInitialized();
            _panelRoot = canvasMgr.CreateModalRoot(
                UiLayer.Popup, "PausePanel", subPriority: 20,
                backdropColor: new Color(0.05f, 0.06f, 0.09f, 0.85f),
                out var safeRoot);

            var dialogGo = new GameObject("DialogBox", typeof(RectTransform));
            dialogGo.transform.SetParent(safeRoot, false);
            var dialogRt = dialogGo.GetComponent<RectTransform>();
            dialogRt.anchorMin = new Vector2(0.5f, 0.5f);
            dialogRt.anchorMax = new Vector2(0.5f, 0.5f);
            dialogRt.sizeDelta = new Vector2(480f, 628f);
            var dialogImg = dialogGo.AddComponent<Image>();
            dialogImg.sprite = Utils.SpriteHelper.GetOrCreateWhiteSprite();
            dialogImg.color = new Color(0.12f, 0.15f, 0.22f, 0.96f);
            var outline = dialogGo.AddComponent<Outline>();
            outline.effectColor = new Color(0.45f, 0.65f, 0.95f, 0.65f);
            outline.effectDistance = new Vector2(2f, -2f);

            UiTextFactory.Create(
                dialogGo.transform, "Title", UiIconRichText.WithIcon(UiIconRichText.Pause, "게임 일시정지"),
                32f, TextAlignmentOptions.Center,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -38f), new Vector2(420f, 44f), Color.white, FontStyles.Bold, withOutline: true);

            _combatStatsBadgeGo = new GameObject("CombatStatsBadge", typeof(RectTransform));
            _combatStatsBadgeGo.transform.SetParent(dialogGo.transform, false);
            var statsRt = _combatStatsBadgeGo.GetComponent<RectTransform>();
            statsRt.anchorMin = statsRt.anchorMax = statsRt.pivot = new Vector2(0.5f, 1f);
            statsRt.anchoredPosition = new Vector2(0f, -90f);
            statsRt.sizeDelta = new Vector2(428f, 34f);
            var statsImg = _combatStatsBadgeGo.AddComponent<Image>();
            statsImg.sprite = Utils.SpriteHelper.GetOrCreateWhiteSprite();
            statsImg.color = new Color(0.08f, 0.11f, 0.18f, 0.92f);
            statsImg.raycastTarget = false;
            _combatStatsSummaryText = UiTextFactory.CreateStretch(
                _combatStatsBadgeGo.transform, "CombatStatsText", string.Empty, 14.5f, new Color(0.66f, 0.90f, 1.0f, 1f));
            _combatStatsSummaryText.raycastTarget = false;

            _resumeButton = CreateButton(dialogGo.transform, "ResumeBtn", UiIconRichText.WithIcon(UiIconRichText.Play, "계속하기"), new Vector2(0f, 140f), new Color(0.2f, 0.6f, 0.9f, 1f), OnResumeClicked);
            CreateButton(dialogGo.transform, "CodexBtn", UiIconRichText.WithIcon(UiIconRichText.Star, "도감 / 진화표"), new Vector2(0f, 72f), new Color(0.24f, 0.52f, 0.68f, 1f), () => _codexView?.Show(CodexTabKind.Evolutions));
            CreateButton(dialogGo.transform, "SettingsBtn", UiIconRichText.WithIcon(UiIconRichText.Settings, "환경 설정"), new Vector2(0f, 4f), new Color(0.32f, 0.42f, 0.60f, 1f), () => _settingsDialog?.Show());
            CreateButton(dialogGo.transform, "ReturnHubBtn", UiIconRichText.WithIcon(UiIconRichText.Portal, "성역으로 귀환 (허브)"), new Vector2(0f, -64f), new Color(0.46f, 0.28f, 0.78f, 1f), OnReturnToHubClicked);
            _restartButton = CreateButton(dialogGo.transform, "RestartBtn", UiIconRichText.WithIcon(UiIconRichText.Restart, "처음부터 재시작"), new Vector2(0f, -132f), new Color(0.3f, 0.7f, 0.4f, 1f), OnRestartClicked);
            _quitButton = CreateButton(dialogGo.transform, "QuitBtn", UiIconRichText.WithIcon(UiIconRichText.Exit, "게임 종료"), new Vector2(0f, -200f), new Color(0.85f, 0.25f, 0.25f, 1f), OnQuitClicked);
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
            rt.sizeDelta = new Vector2(320f, 58f);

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
