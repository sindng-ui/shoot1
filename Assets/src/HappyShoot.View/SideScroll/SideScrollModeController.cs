using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.Gems;
using HappyShoot.Domain.Session;
using HappyShoot.Domain.Spatial;
using HappyShoot.View.Background;
using HappyShoot.View.Cameras;
using HappyShoot.View.Companion;
using HappyShoot.View.Flow;
using HappyShoot.View.Monsters;
using HappyShoot.View.Player;
using HappyShoot.View.UI;
using HappyShoot.View.UI.Core;
using HappyShoot.View.Utils;

namespace HappyShoot.View.SideScroll
{
    /// <summary>
    /// IGameModeController for the Side-Scrolling Dimension Corridor mode.
    /// Zero scene-wide object scans (0-GC), explicit SideScrollPlatformManager injection,
    /// deterministic Tick(dt) outcome timer (zero Invoke), and zero global singletons.
    /// </summary>
    public class SideScrollModeController : MonoBehaviour, IGameModeController
    {
        private PlayerView _playerView;
        private CompanionManagerView _companionManager;
        private PartySwitchController _partySwitchController;
        private MonsterSpawnerView _mainSpawner;
        private StageVictoryUiView _victoryUiView;
        private GameOverResultUiView _gameOverUiView;
        private CameraFollowView _cameraFollow;
        private BackgroundManager _backgroundManager;

        private SideScrollBackgroundView _bgView;
        private SideScrollMonsterSpawner _sideSpawner;
        private SideScrollPlatformManager _platformManager;
        private GameSessionEntity _gameSession;
        private GemManager _gemManager;

        private bool _isActive;
        private int _currentLives = 2;
        private float _startX;
        private float _currentDistance;
        private float _bannerOverrideTimer;
        private bool _hasPendingOutcome;
        private float _pendingOutcomeTimer;
        private bool _pendingOutcomeIsVictory;
        private int _cachedDisplayMeters = -1;
        private int _cachedDisplayLives = -1;
        private bool _cachedReachedTarget;
        private float _cachedProgress = -1f;
        private readonly List<CompanionView> _hiddenCompanions = new List<CompanionView>(3);
        private bool _hasSavedPreOverdriveStats;
        private CharacterStats _preOverdriveStats;
        private float _savedOrthoSize = 9.0f;
        private const float TargetDistance = 300f;

        private GameObject _hudGo;
        private TMP_Text _distanceText;
        private Image _progressBarFill;

        public GamePlayMode ModeId => GamePlayMode.SideScrollDimension;
        public GameAct DefaultAct => GameAct.Act1;
        public bool IsModeActive => _isActive;
        public GameSessionEntity GameSession => _gameSession;
        public bool IsActive => _isActive;

        public void SetPartySwitchController(PartySwitchController ctrl) => _partySwitchController = ctrl;
        public void SetBackgroundManager(BackgroundManager bgManager) => _backgroundManager = bgManager;

        public void Initialize(
            PlayerView playerView,
            CompanionManagerView companionManager,
            MonsterSpawnerView mainSpawner,
            StageVictoryUiView victoryUiView,
            CameraFollowView cameraFollow,
            GameSessionEntity gameSession = null,
            GemManager gemManager = null,
            GameOverResultUiView gameOverUiView = null,
            BackgroundManager backgroundManager = null)
        {
            _playerView = playerView;
            _companionManager = companionManager;
            _mainSpawner = mainSpawner;
            _victoryUiView = victoryUiView;
            _gameOverUiView = gameOverUiView;
            _cameraFollow = cameraFollow;
            _gameSession = gameSession;
            _gemManager = gemManager;
            if (backgroundManager != null) _backgroundManager = backgroundManager;
        }

        public void Enter(in ModeTransitionContext ctx)
        {
            EnterSideScrollMode();
        }

        public void Exit()
        {
            CleanupSideScrollState(notifySessionExit: false);
        }

        public void ResetForNewRun()
        {
            if (_isActive) CleanupSideScrollState(notifySessionExit: false);
            _hasPendingOutcome = false;
            _pendingOutcomeTimer = 0f;
            _hiddenCompanions.Clear();
        }

        public void EnterSideScrollMode()
        {
            if (_isActive || _playerView == null) return;
            _isActive = true;
            _hasPendingOutcome = false;
            _pendingOutcomeTimer = 0f;
            _cachedDisplayMeters = -1;
            _cachedDisplayLives = -1;
            _cachedReachedTarget = false;
            _cachedProgress = -1f;
            _hiddenCompanions.Clear();
            _gameSession?.EnterSideScrollMode();

            Debug.Log("[SideScrollModeController] Entering Side-Scrolling Dimension Mode!");

            // 1. Hide top-down dungeon background
            if (_backgroundManager != null)
            {
                _backgroundManager.gameObject.SetActive(false);
            }

            // 2. Suppress main top-down spawner and release all pooled MonsterViews (0-GC, zero scene scan)
            if (_mainSpawner != null)
            {
                _mainSpawner.IsSpawningSuppressed = true;
                _mainSpawner.ClearAllMonstersAndBosses();
            }

            // 3. Warp player to origin line (X = 0, Y = -1.8f)
            _startX = 0f;
            _currentDistance = 0f;
            _playerView.Entity?.SetPosition(new Vector2D(0f, -1.8f));
            _playerView.transform.position = new Vector3(0f, -1.8f, 0f);

            // 4. Initialize Platform Manager and inject directly (zero SideScrollPlatformManager.Instance)
            _currentLives = 2;
            _platformManager = gameObject.GetComponent<SideScrollPlatformManager>();
            if (_platformManager == null) _platformManager = gameObject.AddComponent<SideScrollPlatformManager>();
            _platformManager.Initialize(_playerView, OnLifeChanged, OnChasmEliminated);

            var inputHandler = _playerView.GetComponent<PlayerInputHandler>();
            if (inputHandler != null)
            {
                inputHandler.IsSideScrollMode = true;
                inputHandler.SideScrollFixedY = -1.8f;
                inputHandler.SetSideScrollPlatformManager(_platformManager);
            }

            // 5. Hide ONLY currently active companions via CompanionManagerView (0-GC, never resurrects locked heroes)
            if (_companionManager != null)
            {
                _companionManager.SetSideScrollPlatformManager(_platformManager);
                _companionManager.CaptureAndHideActiveCompanions(_hiddenCompanions);
            }

            // 6. Lock Camera Y, adjust wide view, and bias camera to the right
            if (_cameraFollow != null)
            {
                _savedOrthoSize = _cameraFollow.TargetOrthoSize > 0.1f ? _cameraFollow.TargetOrthoSize : 9.0f;
                _cameraFollow.LockYAxis = true;
                _cameraFollow.LockedY = -0.5f;
                _cameraFollow.TargetOrthoSize = 7.5f;
                _cameraFollow.OffsetX = 4.5f;
            }

            // 7. Spawn Parallax Dimension Background
            var mainCam = Camera.main;
            if (mainCam != null)
            {
                var bgGo = new GameObject("SideScrollBackground");
                _bgView = bgGo.AddComponent<SideScrollBackgroundView>();
                _bgView.Initialize(mainCam.transform);
            }

            // 8. Spawn SideScroll Monster & Boss Spawner with injected platform manager & session
            var spawnerGo = new GameObject("SideScrollMonsterSpawner");
            _sideSpawner = spawnerGo.AddComponent<SideScrollMonsterSpawner>();
            _sideSpawner.Initialize(_playerView, _mainSpawner, OnVoidCoreDefeated, _platformManager, _gameSession);

            // 9. Arcane Overdrive: Save baseline stats and boost attack tempo & CDR
            if (_playerView.Entity != null)
            {
                var s = _playerView.Entity.Stats;
                _preOverdriveStats = s;
                _hasSavedPreOverdriveStats = true;
                _playerView.Entity.Stats = new CharacterStats(
                    s.MaxHealth, s.HealthRegen, s.MoveSpeed * 1.15f, s.AttackPowerMultiplier * 1.35f,
                    s.Armor, s.CritChance + 0.15f, s.CritDamageMultiplier, 0.50f,
                    s.AreaMultiplier * 1.2f, s.ProjectileSpeedMultiplier * 1.3f, s.ExtraProjectiles + 1, s.PickupRadius * 1.5f);
            }

            BuildHud();

            if (_gemManager != null)
            {
                _gemManager.IsSideScrollMode = true;
            }
            _playerView.EventBus?.Subscribe<MonsterDiedEvent>(OnSideScrollMonsterDied);

            _playerView.EventBus?.Publish(new PlaySoundEvent(SoundEffectType.LevelUp));
            _playerView.EventBus?.Publish(new PlayBgmEvent(BgmTrackType.SideScrollRush, 1.0f, 0.8f));
            _cameraFollow?.SnapToTarget();
            _cameraFollow?.TriggerShake("meteor_strike", 0.5f, 0.35f);
            ScreenTransitionView.Instance?.PlayRevealFadeIn(0.35f, new Color(0.03f, 0.10f, 0.16f, 0.90f));
        }

        private void BuildHud()
        {
            var canvasMgr = UiCanvasManager.EnsureInitialized();

            _hudGo = new GameObject("SideScrollHUD", typeof(RectTransform));
            var hudRt = _hudGo.GetComponent<RectTransform>();
            hudRt.anchorMin = Vector2.zero;
            hudRt.anchorMax = Vector2.one;
            hudRt.offsetMin = Vector2.zero;
            hudRt.offsetMax = Vector2.zero;
            canvasMgr.Mount(UiLayer.Hud, hudRt, subPriority: 50, insideSafeArea: true);

            var bannerGo = new GameObject("Banner");
            bannerGo.transform.SetParent(_hudGo.transform, false);
            var bannerRt = bannerGo.AddComponent<RectTransform>();
            bannerRt.anchorMin = new Vector2(0.5f, 1f);
            bannerRt.anchorMax = new Vector2(0.5f, 1f);
            bannerRt.pivot = new Vector2(0.5f, 1f);
            bannerRt.anchoredPosition = new Vector2(0f, -64f);
            bannerRt.sizeDelta = new Vector2(640f, 66f);

            var bannerBg = bannerGo.AddComponent<Image>();
            bannerBg.sprite = SpriteHelper.GetOrCreateWhiteSprite();
            bannerBg.color = new Color(0.10f, 0.05f, 0.22f, 0.92f);

            var outline = bannerGo.AddComponent<Outline>();
            outline.effectColor = new Color(0.6f, 0.2f, 1f, 0.8f);
            outline.effectDistance = new Vector2(2f, -2f);

            _distanceText = UiTextFactory.CreateStretch(
                bannerGo.transform, "DistanceText",
                $"{UiIconRichText.Tag(UiIconRichText.Portal)} [차원 돌파]: 0m / 300m ({UiIconRichText.Tag(UiIconRichText.Lightning)} 마법 오버드라이브 가동!)",
                18f, Color.white, TextAlignmentOptions.Center, FontStyles.Bold, withOutline: true);

            var barBgGo = new GameObject("ProgressBarBg");
            barBgGo.transform.SetParent(bannerGo.transform, false);
            var barBgRt = barBgGo.AddComponent<RectTransform>();
            barBgRt.anchorMin = new Vector2(0.05f, 0f);
            barBgRt.anchorMax = new Vector2(0.95f, 0f);
            barBgRt.pivot = new Vector2(0.5f, 0f);
            barBgRt.anchoredPosition = new Vector2(0f, 6f);
            barBgRt.sizeDelta = new Vector2(0f, 8f);

            var barBgImg = barBgGo.AddComponent<Image>();
            barBgImg.sprite = SpriteHelper.GetOrCreateWhiteSprite();
            barBgImg.color = new Color(0.2f, 0.2f, 0.35f, 0.7f);

            var fillGo = new GameObject("ProgressBarFill");
            fillGo.transform.SetParent(barBgGo.transform, false);
            var fillRt = fillGo.AddComponent<RectTransform>();
            fillRt.anchorMin = Vector2.zero;
            fillRt.anchorMax = new Vector2(0f, 1f);
            fillRt.pivot = new Vector2(0f, 0.5f);
            fillRt.sizeDelta = Vector2.zero;

            _progressBarFill = fillGo.AddComponent<Image>();
            _progressBarFill.sprite = SpriteHelper.GetOrCreateWhiteSprite();
            _progressBarFill.color = new Color(0.2f, 0.9f, 1.0f, 0.95f);
        }

        public void Tick(float dt)
        {
            if (!_isActive || _playerView == null || dt <= 0f) return;

            if (_hasPendingOutcome)
            {
                _pendingOutcomeTimer -= dt;
                if (_pendingOutcomeTimer <= 0f)
                {
                    bool win = _pendingOutcomeIsVictory;
                    _hasPendingOutcome = false;
                    FinishSideScrollRun(win);
                    return;
                }
            }

            _currentDistance = Mathf.Max(0f, _playerView.transform.position.x - _startX);
            float progress = Mathf.Clamp01(_currentDistance / TargetDistance);

            if (_bannerOverrideTimer > 0f)
            {
                _bannerOverrideTimer -= dt;
                if (_bannerOverrideTimer <= 0f)
                {
                    _cachedDisplayMeters = -1;
                }
            }
            else if (_distanceText != null)
            {
                int meters = Mathf.FloorToInt(_currentDistance);
                bool reachedTarget = _currentDistance >= TargetDistance;
                if (meters != _cachedDisplayMeters || _currentLives != _cachedDisplayLives || reachedTarget != _cachedReachedTarget)
                {
                    _cachedDisplayMeters = meters;
                    _cachedDisplayLives = _currentLives;
                    _cachedReachedTarget = reachedTarget;

                    string heart = UiIconRichText.Tag(UiIconRichText.Heart);
                    string broken = UiIconRichText.Tag(UiIconRichText.HeartBroken);
                    string lifeIcons = _currentLives >= 2 ? $"{heart}{heart}" : $"{heart}{broken}";
                    if (reachedTarget)
                        _distanceText.text = $"{UiIconRichText.Tag(UiIconRichText.Sword)} [{lifeIcons} 차원의 핵 출현!] 차원 핵을 파괴하여 탈출하세요!";
                    else
                        _distanceText.text = $"{UiIconRichText.Tag(UiIconRichText.Portal)} [{lifeIcons} 차원 돌파]: {meters}m / {TargetDistance:F0}m ({UiIconRichText.Tag(UiIconRichText.Lightning)} 쿨다운 -50% 폭주!)";
                }
            }

            if (_progressBarFill != null && Mathf.Abs(_cachedProgress - progress) > 0.002f)
            {
                _cachedProgress = progress;
                _progressBarFill.rectTransform.anchorMax = new Vector2(progress, 1f);
            }
        }

        private void OnLifeChanged(int lives)
        {
            _currentLives = lives;
            if (_distanceText != null && _currentLives == 1)
            {
                _bannerOverrideTimer = 2.0f;
                string lifeIcons = $"{UiIconRichText.Tag(UiIconRichText.Heart)}{UiIconRichText.Tag(UiIconRichText.HeartBroken)}";
                _distanceText.text = $"{UiIconRichText.Tag(UiIconRichText.Warning)} [차원 틈새 추락!] 시공간 마법으로 부활! (남은 생명: {lifeIcons} - 1번 더 떨어지면 탈락!)";
            }
        }

        private void OnChasmEliminated()
        {
            if (!_isActive || _hasPendingOutcome) return;
            Debug.Log("[SideScrollModeController] 2nd Chasm Fall! Player Eliminated from Dimension Run!");
            if (_distanceText != null)
            {
                _bannerOverrideTimer = 2.5f;
                _distanceText.text = $"{UiIconRichText.Tag(UiIconRichText.Skull)} [차원 추락 탈락!] 차원 돌파에 실패했습니다...";
            }

            _playerView?.EventBus?.Publish(new PlaySoundEvent(SoundEffectType.PlayerHurt, 1.4f));
            _hasPendingOutcome = true;
            _pendingOutcomeIsVictory = false;
            _pendingOutcomeTimer = 2.2f;
        }

        private void OnVoidCoreDefeated()
        {
            if (!_isActive || _hasPendingOutcome) return;
            Debug.Log("[SideScrollModeController] Void Core Defeated! Triggering Final True Victory!");
            if (_distanceText != null)
            {
                _bannerOverrideTimer = 2.5f;
                _distanceText.text = $"{UiIconRichText.Tag(UiIconRichText.Trophy)} [차원 정복 성공!] 황금빛 탈출 포탈이 열렸습니다!";
            }

            _hasPendingOutcome = true;
            _pendingOutcomeIsVictory = true;
            _pendingOutcomeTimer = 1.8f;
        }

        private void OnSideScrollMonsterDied(MonsterDiedEvent evt)
        {
            if (!_isActive || _playerView == null) return;

            var coinGo = new GameObject("SideScrollGoldCoin");
            var coinView = coinGo.AddComponent<SideScrollGoldCoinView>();
            int gold = (evt.MonsterType == MonsterType.Golem) ? 35 : 10;
            coinView.Initialize(_playerView, _gameSession, gold, new Vector3((float)evt.Position.X, (float)evt.Position.Y, 0f));
        }

        private void FinishSideScrollRun(bool isVictory)
        {
            CleanupSideScrollState(notifySessionExit: true);
            ScreenTransitionView.Instance?.PlayRevealFadeIn(0.35f, new Color(0.03f, 0.10f, 0.16f, 0.90f));

            if (isVictory) _victoryUiView?.ShowVictoryPopup();
            else _gameOverUiView?.ShowGameOverPopup();
        }

        private void CleanupSideScrollState(bool notifySessionExit)
        {
            if (!_isActive) return;
            _isActive = false;
            _hasPendingOutcome = false;
            _pendingOutcomeTimer = 0f;

            if (_platformManager != null)
            {
                DestroySafe(_platformManager);
                _platformManager = null;
            }
            if (_hudGo != null) { DestroySafe(_hudGo); _hudGo = null; }
            if (_bgView != null) { DestroySafe(_bgView.gameObject); _bgView = null; }
            if (_sideSpawner != null)
            {
                _sideSpawner.Cleanup();
                DestroySafe(_sideSpawner.gameObject);
                _sideSpawner = null;
            }

            if (_gemManager != null) _gemManager.IsSideScrollMode = false;
            _playerView?.EventBus?.Unsubscribe<MonsterDiedEvent>(OnSideScrollMonsterDied);

            if (_playerView != null)
            {
                var inputHandler = _playerView.GetComponent<PlayerInputHandler>();
                if (inputHandler != null)
                {
                    inputHandler.IsSideScrollMode = false;
                    inputHandler.SetSideScrollPlatformManager(null);
                }
                if (_hasSavedPreOverdriveStats && _playerView.Entity != null)
                {
                    _playerView.Entity.Stats = _preOverdriveStats;
                    _hasSavedPreOverdriveStats = false;
                }
            }

            _companionManager?.SetSideScrollPlatformManager(null);

            if (notifySessionExit) _gameSession?.ExitSideScrollMode();

            if (_cameraFollow != null)
            {
                _cameraFollow.LockYAxis = false;
                _cameraFollow.TargetOrthoSize = _savedOrthoSize;
                _cameraFollow.OffsetX = 0f;
            }
            if (_backgroundManager != null)
            {
                _backgroundManager.gameObject.SetActive(true);
            }
            if (_mainSpawner != null)
            {
                _mainSpawner.IsSpawningSuppressed = false;
            }

            for (int i = 0; i < _hiddenCompanions.Count; i++)
            {
                if (_hiddenCompanions[i] != null) _hiddenCompanions[i].IsSideScrollMode = false;
            }
            if (_partySwitchController != null)
            {
                _partySwitchController.SyncAfterPartyStateChanged();
            }
            else
            {
                for (int i = 0; i < _hiddenCompanions.Count; i++)
                {
                    if (_hiddenCompanions[i] != null) _hiddenCompanions[i].gameObject.SetActive(true);
                }
            }
            _hiddenCompanions.Clear();
        }

        private static void DestroySafe(Object obj)
        {
            if (obj == null) return;
            if (Application.isPlaying) Destroy(obj);
            else DestroyImmediate(obj);
        }

        private void OnDestroy()
        {
            if (_isActive) CleanupSideScrollState(notifySessionExit: false);
            if (_cameraFollow != null) _cameraFollow.OffsetX = 0f;
            if (_gemManager != null) _gemManager.IsSideScrollMode = false;
            _playerView?.EventBus?.Unsubscribe<MonsterDiedEvent>(OnSideScrollMonsterDied);
        }
    }
}
