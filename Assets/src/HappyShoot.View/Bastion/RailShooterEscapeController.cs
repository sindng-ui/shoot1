using UnityEngine;
using HappyShoot.Domain.Combat;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.Session;
using HappyShoot.Domain.Spatial;
using HappyShoot.View.Background;
using HappyShoot.View.Cameras;
using HappyShoot.View.Companion;
using HappyShoot.View.Flow;
using HappyShoot.View.Monsters;
using HappyShoot.View.Player;
using HappyShoot.View.Projectiles;
using HappyShoot.View.UI;
using HappyShoot.View.Utils;

namespace HappyShoot.View.Bastion
{
    /// <summary>
    /// IGameModeController for Act 2 Step 5 (Moving Rail-Shooter Escape Finale).
    /// Delegates pursuit wave scheduling and carriage-monster collision/knockback to Domain CarriagePursuitTimeline
    /// and BastionCombatResolver with zero global singletons.
    /// </summary>
    public class RailShooterEscapeController : MonoBehaviour, IGameModeController
    {
        public GamePlayMode ModeId => GamePlayMode.CarriageEscape;
        public GameAct DefaultAct => GameAct.Act2;
        public bool IsModeActive => IsEscapeActive;
        public bool IsEscapeActive { get; private set; }
        public DimensionalCarriageView ActiveCarriageView { get; private set; }
        public DimensionalCarriageEntity ActiveCarriageEntity => ActiveCarriageView != null ? ActiveCarriageView.Entity : null;

        private readonly CarriagePursuitTimeline _pursuitTimeline = new CarriagePursuitTimeline();

        private PlayerView _playerView;
        private CompanionManagerView _companionManager;
        private MonsterSpawnerView _spawnerView;
        private EnemyProjectileManagerView _enemyProjManager;
        private StageVictoryUiView _victoryUiView;
        private GameOverResultUiView _gameOverUiView;
        private CarriageEscapeProgressBarView _progressBarView;
        private BackgroundManager _backgroundManager;
        private GameSessionEntity _gameSession;
        private EventBus _eventBus;
        private bool _isVictoryTriggered;

        private const int SpeedLineCount = 12;
        private Transform[] _speedLineTransforms;
        private float[] _speedLineVelocities;

        public void SetGameSession(GameSessionEntity session) => _gameSession = session;
        public void SetBackgroundManager(BackgroundManager backgroundManager) => _backgroundManager = backgroundManager;

        public void Initialize(
            PlayerView playerView,
            CompanionManagerView companionManager,
            MonsterSpawnerView spawnerView,
            EnemyProjectileManagerView enemyProjManager,
            StageVictoryUiView victoryUiView,
            GameOverResultUiView gameOverUiView,
            CarriageEscapeProgressBarView progressBarView,
            EventBus eventBus,
            GameSessionEntity gameSession = null,
            BackgroundManager backgroundManager = null)
        {
            _playerView = playerView;
            _companionManager = companionManager;
            _spawnerView = spawnerView;
            _enemyProjManager = enemyProjManager;
            _victoryUiView = victoryUiView;
            _gameOverUiView = gameOverUiView;
            _progressBarView = progressBarView;
            _eventBus = eventBus;
            if (gameSession != null) _gameSession = gameSession;
            if (backgroundManager != null) _backgroundManager = backgroundManager;

            SetupSpeedLines();
            _eventBus?.Subscribe<CarriageDamagedEvent>(OnCarriageDamaged);
            _eventBus?.Subscribe<CarriageDestroyedEvent>(OnCarriageDestroyed);
            _eventBus?.Subscribe<CarriageEscapedEvent>(OnCarriageEscaped);
        }

        private void OnDestroy()
        {
            ReleaseEscapeLocks();
            _eventBus?.Unsubscribe<CarriageDamagedEvent>(OnCarriageDamaged);
            _eventBus?.Unsubscribe<CarriageDestroyedEvent>(OnCarriageDestroyed);
            _eventBus?.Unsubscribe<CarriageEscapedEvent>(OnCarriageEscaped);
        }

        public void Enter(in ModeTransitionContext ctx)
        {
            StartEscape();
        }

        public void Exit()
        {
            IsEscapeActive = false;
            _isVictoryTriggered = false;
            ReleaseEscapeLocks();
            CleanupCarriageAndSpeedLines();
            _progressBarView?.Hide();
        }

        public void ResetForNewRun()
        {
            Exit();
            _pursuitTimeline.Reset();
        }

        private void SetEscapeLocks(bool locked)
        {
            if (_playerView != null)
            {
                var inputHandler = _playerView.GetComponent<PlayerInputHandler>();
                if (inputHandler != null) inputHandler.IsInputLocked = locked;
            }
            if (_companionManager != null)
            {
                if (_companionManager.WarriorView != null) _companionManager.WarriorView.IsMountedOnCarriage = locked;
                if (_companionManager.RangerView != null) _companionManager.RangerView.IsMountedOnCarriage = locked;
                if (_companionManager.WizardView != null) _companionManager.WizardView.IsMountedOnCarriage = locked;
            }
        }

        private void ReleaseEscapeLocks()
        {
            SetEscapeLocks(false);
            _backgroundManager?.SetAutoScrollVelocity(Vector2.zero);
            _enemyProjManager?.SetActiveCarriage(null);
            ActiveCarriageView?.DismountHeroes();
        }

        private void SetupSpeedLines()
        {
            var root = new GameObject("RailSpeedLines").transform;
            root.SetParent(transform, false);

            _speedLineTransforms = new Transform[SpeedLineCount];
            _speedLineVelocities = new float[SpeedLineCount];
            var sprite = DimensionalCarriageSpriteHelper.GetOrCreateSpeedLineSprite();

            for (int i = 0; i < SpeedLineCount; i++)
            {
                var lineGo = new GameObject($"SpeedLine_{i}");
                lineGo.transform.SetParent(root, false);
                var sr = lineGo.AddComponent<SpriteRenderer>();
                sr.sprite = sprite;
                SortingLayerHelper.ApplyLayer(sr, SortingLayerHelper.VfxProjectilesId, 15);
                sr.color = new Color(1f, 1f, 1f, Random.Range(0.2f, 0.5f));
                lineGo.transform.position = new Vector3(Random.Range(-12f, 12f), Random.Range(-5f, 5f), 0f);
                lineGo.transform.localScale = new Vector3(Random.Range(1.5f, 3.5f), 1f, 1f);

                _speedLineTransforms[i] = lineGo.transform;
                _speedLineVelocities[i] = Random.Range(24f, 38f);
                lineGo.SetActive(false);
            }
        }

        public void StartEscape()
        {
            if (IsEscapeActive) return;

            IsEscapeActive = true;
            _isVictoryTriggered = false;
            _pursuitTimeline.Reset();
            _gameSession?.StartCarriageEscape();
            if (_spawnerView != null) _spawnerView.IsSpawningSuppressed = false;

            _enemyProjManager?.ClearAll();
            SpawnCarriage();
            SetEscapeLocks(true);
            _enemyProjManager?.SetActiveCarriage(ActiveCarriageEntity);
            ActiveCarriageView?.MountHeroes();
            _progressBarView?.Show();

            if (_speedLineTransforms != null)
            {
                for (int i = 0; i < SpeedLineCount; i++)
                    if (_speedLineTransforms[i] != null) _speedLineTransforms[i].gameObject.SetActive(true);
            }

            _backgroundManager?.SetAutoScrollVelocity(new Vector2(-14f, 0f));
            _eventBus?.Publish(new PlayBgmEvent(BgmTrackType.Act2Escape, 1.0f, 0.7f));
            _eventBus?.Publish(new PlaySoundEvent(SoundEffectType.WeaponEvolve, 1.4f));
        }

        private void SpawnCarriage()
        {
            if (ActiveCarriageView != null) return;

            var carriagePos = new Vector2D(-2.5f, -0.5f);
            var carriageEntity = new DimensionalCarriageEntity(carriagePos, maxHealth: 3000f, defenseArmor: 10f, targetDuration: 45f, eventBus: _eventBus);

            var carriageGo = new GameObject("DimensionalCarriage");
            carriageGo.transform.position = new Vector3(carriagePos.X, carriagePos.Y, 0f);
            ActiveCarriageView = carriageGo.AddComponent<DimensionalCarriageView>();
            ActiveCarriageView.Initialize(carriageEntity, _playerView, _companionManager, _eventBus);
        }

        public void Tick(float dt)
        {
            if (!IsEscapeActive || _isVictoryTriggered || dt <= 0f) return;

            UpdateSpeedLines(dt);

            if (ActiveCarriageEntity == null) return;

            float scrollSpeed = Mathf.Lerp(-14f, -22f, ActiveCarriageEntity.Progress);
            _backgroundManager?.SetAutoScrollVelocity(new Vector2(scrollSpeed, 0f));

            if (!ActiveCarriageEntity.IsDestroyed && !ActiveCarriageEntity.IsEscaped)
            {
                BastionCombatResolver.ResolveCarriageMonsterCollisions(ActiveCarriageEntity, _spawnerView?.MonsterGrid);

                var squad = _pursuitTimeline.Update(dt, ActiveCarriageEntity.ElapsedEscapeTime);
                if (squad.ShouldSpawn)
                {
                    SpawnPursuitSquad(squad.PrimaryType, squad.SecondaryType);
                }
            }
        }

        private void UpdateSpeedLines(float dt)
        {
            if (_speedLineTransforms == null) return;
            for (int i = 0; i < SpeedLineCount; i++)
            {
                var tf = _speedLineTransforms[i];
                if (tf == null || !tf.gameObject.activeSelf) continue;

                tf.position += Vector3.left * (_speedLineVelocities[i] * dt);
                if (tf.position.x < -14f)
                {
                    tf.position = new Vector3(Random.Range(13f, 18f), Random.Range(-5.5f, 5.5f), 0f);
                }
            }
        }

        private void SpawnPursuitSquad(MonsterType typeA, MonsterType typeB)
        {
            if (_spawnerView == null) return;

            float rightX = Random.Range(11.5f, 13.5f);
            float topY = Random.Range(2.5f, 5.5f);
            float botY = Random.Range(-5.5f, -2.5f);

            _spawnerView.SpawnSiegeMonster(typeA, new Vector2D(rightX, topY));
            _spawnerView.SpawnSiegeMonster(typeB, new Vector2D(rightX, botY));
            _spawnerView.SpawnSiegeMonster(typeA, new Vector2D(rightX + 1.5f, 0f));
        }

        private void OnCarriageDamaged(CarriageDamagedEvent evt)
        {
            CameraFollowView.Instance?.TriggerShake("carriage_hit", 0.16f, 0.24f);
            CameraFollowView.Instance?.TriggerDirectionalKick(Vector2.left, 0.18f);
        }

        private void CleanupCarriageAndSpeedLines()
        {
            if (_speedLineTransforms != null)
            {
                for (int i = 0; i < _speedLineTransforms.Length; i++)
                {
                    if (_speedLineTransforms[i] != null && _speedLineTransforms[i].gameObject.activeSelf)
                    {
                        _speedLineTransforms[i].gameObject.SetActive(false);
                    }
                }
            }

            if (ActiveCarriageView != null)
            {
                if (Application.isPlaying) Destroy(ActiveCarriageView.gameObject);
                else DestroyImmediate(ActiveCarriageView.gameObject);
                ActiveCarriageView = null;
            }
        }

        private void OnCarriageDestroyed(CarriageDestroyedEvent evt)
        {
            Exit();
            _gameOverUiView?.ShowGameOverPopup();
        }

        private void OnCarriageEscaped(CarriageEscapedEvent evt)
        {
            if (_isVictoryTriggered) return;
            _isVictoryTriggered = true;
            IsEscapeActive = false;
            ReleaseEscapeLocks();
            CleanupCarriageAndSpeedLines();
            _progressBarView?.Hide();

            _eventBus?.Publish(new PlaySoundEvent(SoundEffectType.WeaponEvolve, 1.6f));
            _victoryUiView?.ShowVictoryPopup();
        }
    }
}
