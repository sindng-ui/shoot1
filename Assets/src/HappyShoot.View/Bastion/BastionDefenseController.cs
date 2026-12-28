using System;
using System.Collections;
using UnityEngine;
using HappyShoot.Domain.Combat;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.Session;
using HappyShoot.Domain.Spatial;
using HappyShoot.View.Background;
using HappyShoot.View.Flow;
using HappyShoot.View.Monsters;
using HappyShoot.View.Player;
using HappyShoot.View.Projectiles;
using HappyShoot.View.UI;

namespace HappyShoot.View.Bastion
{
    /// <summary>
    /// IGameModeController orchestrator for Act 2: Bastion Defense (120s Arcane Core Defense).
    /// Delegates wave timeline progression and soul energy harvesting to Domain BastionDefenseTimeline &amp; BastionCombatResolver,
    /// and transitions to Carriage Escape cleanly through GameFlowDirector (zero global singletons).
    /// </summary>
    public class BastionDefenseController : MonoBehaviour, IGameModeController
    {
        public const float TotalDefenseDuration = BastionDefenseTimeline.TotalDefenseDuration;
        public const float Wave1Duration = BastionDefenseTimeline.Wave1Duration;
        public const float Wave2Duration = BastionDefenseTimeline.Wave2Duration;
        public const float Wave3Duration = BastionDefenseTimeline.Wave3Duration;

        public GamePlayMode ModeId => GamePlayMode.BastionDefense;
        public GameAct DefaultAct => GameAct.Act2;
        public bool IsModeActive => IsAct2Active;
        public bool IsAct2Active { get; private set; }
        public ArcaneCoreView ActiveCoreView { get; private set; }
        public ArcaneCoreEntity ActiveCoreEntity => ActiveCoreView != null ? ActiveCoreView.Entity : null;

        public float WaveTimer => _timeline.WaveTimer;
        public float RemainingTime => _timeline.RemainingTime;
        public int CurrentSiegeWave => _timeline.CurrentSiegeWave;

        private readonly BastionDefenseTimeline _timeline = new BastionDefenseTimeline();

        private PlayerView _playerView;
        private MonsterSpawnerView _spawnerView;
        private EnemyProjectileManagerView _enemyProjManager;
        private StageVictoryUiView _victoryUiView;
        private GameOverResultUiView _gameOverUiView;
        private GameSessionEntity _gameSession;
        private EventBus _eventBus;
        private BackgroundManager _backgroundManager;
        private GameFlowDirector _flowDirector;
        private Coroutine _escapeTransitionCoroutine;
        private bool _isAct2Cleared;

        public void SetFlowDirector(GameFlowDirector flowDirector) => _flowDirector = flowDirector;
        public void SetBackgroundManager(BackgroundManager backgroundManager) => _backgroundManager = backgroundManager;

        public void Initialize(
            PlayerView playerView,
            MonsterSpawnerView spawnerView,
            EnemyProjectileManagerView enemyProjManager,
            StageVictoryUiView victoryUiView,
            GameOverResultUiView gameOverUiView,
            GameSessionEntity gameSession,
            EventBus eventBus,
            BackgroundManager backgroundManager = null,
            GameFlowDirector flowDirector = null)
        {
            _playerView = playerView;
            _spawnerView = spawnerView;
            _enemyProjManager = enemyProjManager;
            _victoryUiView = victoryUiView;
            _gameOverUiView = gameOverUiView;
            _gameSession = gameSession;
            _eventBus = eventBus;
            if (backgroundManager != null) _backgroundManager = backgroundManager;
            if (flowDirector != null) _flowDirector = flowDirector;

            _eventBus?.Subscribe<ArcaneCoreDestroyedEvent>(OnCoreDestroyed);
            _eventBus?.Subscribe<MonsterDiedEvent>(OnMonsterDied);
        }

        private void OnDestroy()
        {
            StopEscapeCoroutineIfRunning();
            _eventBus?.Unsubscribe<ArcaneCoreDestroyedEvent>(OnCoreDestroyed);
            _eventBus?.Unsubscribe<MonsterDiedEvent>(OnMonsterDied);
        }

        public void Enter(in ModeTransitionContext ctx)
        {
            StartBastionDefenseInternal();
        }

        public void StartBastionDefense()
        {
            if (_flowDirector != null && _flowDirector.CurrentModeId != GamePlayMode.BastionDefense)
            {
                _flowDirector.TransitionTo(GameAct.Act2, GamePlayMode.BastionDefense);
                return;
            }
            StartBastionDefenseInternal();
        }

        private void StartBastionDefenseInternal()
        {
            if (IsAct2Active) return;

            StopEscapeCoroutineIfRunning();
            IsAct2Active = true;
            _isAct2Cleared = false;
            _timeline.Reset();
            _gameSession?.StartBastionDefense();
            _backgroundManager?.SetBiomeTheme(GameAct.Act2);

            if (_spawnerView != null)
            {
                _spawnerView.IsSpawningSuppressed = false;
                _spawnerView.ClearAllMonstersAndBosses();
            }

            SpawnOrResetArcaneCore();

            _eventBus?.Publish(new PlaySoundEvent(SoundEffectType.BossSpawn, 1.2f));
            _eventBus?.Publish(new PlayBgmEvent(BgmTrackType.Act2Bastion, 1.0f, 0.9f));
            _eventBus?.Publish(new SetBgmTensionEvent(false, 0f));
        }

        public void SpawnArcaneCore() => SpawnOrResetArcaneCore();

        private void SpawnOrResetArcaneCore()
        {
            if (ActiveCoreView != null)
            {
                if (Application.isPlaying) Destroy(ActiveCoreView.gameObject);
                else DestroyImmediate(ActiveCoreView.gameObject);
                ActiveCoreView = null;
            }

            var coreGo = new GameObject("ArcaneCore");
            coreGo.transform.position = Vector3.zero;
            ActiveCoreView = coreGo.AddComponent<ArcaneCoreView>();
            var coreEntity = new ArcaneCoreEntity(Vector2D.Zero, maxHealth: 3000f, defenseArmor: 12f, auraRadius: 5.5f, eventBus: _eventBus);
            ActiveCoreView.Initialize(coreEntity, _eventBus, _spawnerView, _playerView);

            _spawnerView?.SetActiveCore(ActiveCoreView.Entity);
            _enemyProjManager?.SetActiveCore(ActiveCoreView.Entity);
        }

        public void Tick(float dt)
        {
            if (!IsAct2Active || _isAct2Cleared || dt <= 0f) return;

            var step = _timeline.Update(dt);

            if (step.FinalRushJustTriggered)
            {
                _eventBus?.Publish(new PlaySoundEvent(SoundEffectType.BossSpawn, 1.4f));
                _eventBus?.Publish(new SetBgmTensionEvent(true, 1.0f));
            }

            if (step.SpawnWaveNumber > 0)
            {
                SpawnSiegeWave(step.SpawnWaveNumber);
            }

            if (step.DefenseCompleted)
            {
                CompleteBastionDefense();
            }
        }

        public void Exit()
        {
            StopEscapeCoroutineIfRunning();
            IsAct2Active = false;
            _isAct2Cleared = false;
            _eventBus?.Publish(new SetBgmTensionEvent(false, 0f));
            _spawnerView?.SetActiveCore(null);
            _enemyProjManager?.SetActiveCore(null);
            _playerView?.Entity?.SetAuraBuff(false);
            if (ActiveCoreView != null) ActiveCoreView.gameObject.SetActive(false);
        }

        public void ResetForNewRun()
        {
            Exit();
            _timeline.Reset();
            if (ActiveCoreView != null)
            {
                if (Application.isPlaying) Destroy(ActiveCoreView.gameObject);
                else DestroyImmediate(ActiveCoreView.gameObject);
                ActiveCoreView = null;
            }
        }

        private void CompleteBastionDefense()
        {
            if (_isAct2Cleared) return;
            _isAct2Cleared = true;

            ActiveCoreEntity?.ForceSupernova(radius: 16.0f, damage: 99999f);
            _eventBus?.Publish(new SetBgmTensionEvent(false, 0f));
            _eventBus?.Publish(new PlaySoundEvent(SoundEffectType.WeaponEvolve, 1.5f));
            _escapeTransitionCoroutine = StartCoroutine(TransitionToEscapeSequence());
        }

        private IEnumerator TransitionToEscapeSequence()
        {
            yield return new WaitForSeconds(0.8f);
            _escapeTransitionCoroutine = null;

            IsAct2Active = false;
            _eventBus?.Publish(new SetBgmTensionEvent(false, 0f));
            _spawnerView?.SetActiveCore(null);
            _enemyProjManager?.SetActiveCore(null);
            _playerView?.Entity?.SetAuraBuff(false);
            if (ActiveCoreView != null) ActiveCoreView.gameObject.SetActive(false);

            if (_flowDirector != null)
            {
                _flowDirector.TransitionBastionToEscape();
            }
            else
            {
                _victoryUiView?.ShowVictoryPopup();
            }
        }

        private void StopEscapeCoroutineIfRunning()
        {
            if (_escapeTransitionCoroutine != null)
            {
                StopCoroutine(_escapeTransitionCoroutine);
                _escapeTransitionCoroutine = null;
            }
        }

        private static Vector2D GetRandomSiegeSpawnPos()
        {
            float angle = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
            float dist = UnityEngine.Random.Range(10f, 13f);
            return new Vector2D(Mathf.Cos(angle) * dist, Mathf.Sin(angle) * dist);
        }

        private void SpawnSiegeWave(int waveNumber)
        {
            if (_spawnerView == null) return;
            var squad = BastionDefenseTimeline.GetSiegeSquad(waveNumber);
            for (int i = 0; i < squad.Length; i++)
            {
                _spawnerView.SpawnSiegeMonster(squad[i], GetRandomSiegeSpawnPos(), _timeline.WaveTimer);
            }
        }

        private void OnMonsterDied(MonsterDiedEvent evt)
        {
            if (!IsAct2Active || _isAct2Cleared) return;
            BastionCombatResolver.HarvestSoulEnergy(ActiveCoreEntity, evt.Position);
        }

        private void OnCoreDestroyed(ArcaneCoreDestroyedEvent evt)
        {
            if (!IsAct2Active || _isAct2Cleared) return;

            Exit();
            _gameOverUiView?.ShowGameOverPopup();
        }
    }
}
