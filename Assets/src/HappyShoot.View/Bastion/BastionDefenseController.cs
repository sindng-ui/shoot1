using System.Collections;
using UnityEngine;
using HappyShoot.Domain.Combat;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.Session;
using HappyShoot.Domain.Spatial;
using HappyShoot.View.Monsters;
using HappyShoot.View.Player;
using HappyShoot.View.Projectiles;
using HappyShoot.View.UI;

namespace HappyShoot.View.Bastion
{
    /// <summary>
    /// Presentation orchestrator for Act 2: Bastion Defense (120s Arcane Core Defense).
    /// Delegates wave timeline progression and soul energy harvesting to Domain BastionDefenseTimeline & BastionCombatResolver,
    /// and synchronizes mode state through GameSessionEntity.
    /// </summary>
    public class BastionDefenseController : MonoBehaviour
    {
        public static BastionDefenseController Instance { get; private set; }

        public const float TotalDefenseDuration = BastionDefenseTimeline.TotalDefenseDuration;
        public const float Wave1Duration = BastionDefenseTimeline.Wave1Duration;
        public const float Wave2Duration = BastionDefenseTimeline.Wave2Duration;
        public const float Wave3Duration = BastionDefenseTimeline.Wave3Duration;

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
        private bool _isAct2Cleared;

        private void Awake()
        {
            Instance = this;
        }

        public void Initialize(
            PlayerView playerView,
            MonsterSpawnerView spawnerView,
            EnemyProjectileManagerView enemyProjManager,
            StageVictoryUiView victoryUiView,
            GameOverResultUiView gameOverUiView,
            GameSessionEntity gameSession,
            EventBus eventBus)
        {
            _playerView = playerView;
            _spawnerView = spawnerView;
            _enemyProjManager = enemyProjManager;
            _victoryUiView = victoryUiView;
            _gameOverUiView = gameOverUiView;
            _gameSession = gameSession;
            _eventBus = eventBus;

            _eventBus?.Subscribe<ArcaneCoreDestroyedEvent>(OnCoreDestroyed);
            _eventBus?.Subscribe<MonsterDiedEvent>(OnMonsterDied);
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            _eventBus?.Unsubscribe<ArcaneCoreDestroyedEvent>(OnCoreDestroyed);
            _eventBus?.Unsubscribe<MonsterDiedEvent>(OnMonsterDied);
        }

        public void StartBastionDefense()
        {
            if (IsAct2Active) return;

            IsAct2Active = true;
            _isAct2Cleared = false;
            _timeline.Reset();
            _gameSession?.StartBastionDefense();
            Background.BackgroundManager.Instance?.SetBiomeTheme(GameAct.Act2);

            _spawnerView?.ClearAllMonstersAndBosses();
            SpawnArcaneCore();

            _eventBus?.Publish(new PlaySoundEvent(SoundEffectType.BossSpawn, 1.2f));
            _eventBus?.Publish(new PlayBgmEvent(BgmTrackType.Act2Bastion, 1.0f, 0.9f));
            _eventBus?.Publish(new SetBgmTensionEvent(false, 0f));
        }

        public void SpawnArcaneCore()
        {
            if (ActiveCoreView != null) return;

            var coreGo = new GameObject("ArcaneCore");
            coreGo.transform.position = Vector3.zero;
            ActiveCoreView = coreGo.AddComponent<ArcaneCoreView>();
            var coreEntity = new ArcaneCoreEntity(Vector2D.Zero, maxHealth: 3000f, defenseArmor: 12f, auraRadius: 5.5f, eventBus: _eventBus);
            ActiveCoreView.Initialize(coreEntity, _eventBus, _spawnerView, _playerView);

            _spawnerView?.SetActiveCore(ActiveCoreView.Entity);
            _enemyProjManager?.SetActiveCore(ActiveCoreView.Entity);
        }

        private void Update()
        {
            if (!IsAct2Active || _isAct2Cleared) return;

            var step = _timeline.Update(Time.deltaTime);

            if (step.FinalRushJustTriggered)
            {
                _eventBus?.Publish(new PlaySoundEvent(SoundEffectType.BossSpawn, 1.4f));
                _eventBus?.Publish(new SetBgmTensionEvent(true, 1.0f));
            }

            switch (step.SpawnWaveNumber)
            {
                case 1: SpawnSiegeWave1(); break;
                case 2: SpawnSiegeWave2(); break;
                case 3: SpawnSiegeWave3(); break;
                case 4: SpawnSiegeFinalRush(); break;
            }

            if (step.DefenseCompleted)
            {
                CompleteBastionDefense();
            }
        }

        private void CompleteBastionDefense()
        {
            if (_isAct2Cleared) return;
            _isAct2Cleared = true;

            ActiveCoreEntity?.ForceSupernova(radius: 16.0f, damage: 99999f);
            _eventBus?.Publish(new SetBgmTensionEvent(false, 0f));
            _eventBus?.Publish(new PlaySoundEvent(SoundEffectType.WeaponEvolve, 1.5f));
            StartCoroutine(TransitionToEscapeSequence());
        }

        private IEnumerator TransitionToEscapeSequence()
        {
            yield return new WaitForSeconds(0.8f);

            IsAct2Active = false;
            _eventBus?.Publish(new SetBgmTensionEvent(false, 0f));
            _spawnerView?.SetActiveCore(null);
            _enemyProjManager?.SetActiveCore(null);
            _playerView?.Entity?.SetAuraBuff(false);
            if (ActiveCoreView != null) ActiveCoreView.gameObject.SetActive(false);

            if (RailShooterEscapeController.Instance != null)
            {
                RailShooterEscapeController.Instance.StartEscape();
            }
            else
            {
                _victoryUiView?.ShowVictoryPopup();
            }
        }

        private static Vector2D GetRandomSiegeSpawnPos()
        {
            float angle = Random.Range(0f, Mathf.PI * 2f);
            float dist = Random.Range(10f, 13f);
            return new Vector2D(Mathf.Cos(angle) * dist, Mathf.Sin(angle) * dist);
        }

        private void SpawnSiegeWave1()
        {
            if (_spawnerView == null) return;
            _spawnerView.SpawnSiegeMonster(MonsterType.BomberGoblin, GetRandomSiegeSpawnPos());
            _spawnerView.SpawnSiegeMonster(MonsterType.BomberGoblin, GetRandomSiegeSpawnPos());
            _spawnerView.SpawnSiegeMonster(MonsterType.FireImp, GetRandomSiegeSpawnPos());
        }

        private void SpawnSiegeWave2()
        {
            if (_spawnerView == null) return;
            _spawnerView.SpawnSiegeMonster(MonsterType.BatteringRamGolem, GetRandomSiegeSpawnPos());
            _spawnerView.SpawnSiegeMonster(MonsterType.IroncladPhalanx, GetRandomSiegeSpawnPos());
            _spawnerView.SpawnSiegeMonster(MonsterType.BomberGoblin, GetRandomSiegeSpawnPos());
        }

        private void SpawnSiegeWave3()
        {
            if (_spawnerView == null) return;
            _spawnerView.SpawnSiegeMonster(MonsterType.BoneMortar, GetRandomSiegeSpawnPos());
            _spawnerView.SpawnSiegeMonster(MonsterType.IroncladPhalanx, GetRandomSiegeSpawnPos());
            _spawnerView.SpawnSiegeMonster(MonsterType.BatteringRamGolem, GetRandomSiegeSpawnPos());
            _spawnerView.SpawnSiegeMonster(MonsterType.BomberGoblin, GetRandomSiegeSpawnPos());
        }

        private void SpawnSiegeFinalRush()
        {
            if (_spawnerView == null) return;
            _spawnerView.SpawnSiegeMonster(MonsterType.BomberGoblin, GetRandomSiegeSpawnPos());
            _spawnerView.SpawnSiegeMonster(MonsterType.BomberGoblin, GetRandomSiegeSpawnPos());
            _spawnerView.SpawnSiegeMonster(MonsterType.BomberGoblin, GetRandomSiegeSpawnPos());
            _spawnerView.SpawnSiegeMonster(MonsterType.BatteringRamGolem, GetRandomSiegeSpawnPos());
        }

        private void OnMonsterDied(MonsterDiedEvent evt)
        {
            if (!IsAct2Active || _isAct2Cleared) return;
            BastionCombatResolver.HarvestSoulEnergy(ActiveCoreEntity, evt.Position);
        }

        private void OnCoreDestroyed(ArcaneCoreDestroyedEvent evt)
        {
            if (!IsAct2Active || _isAct2Cleared) return;

            IsAct2Active = false;
            _eventBus?.Publish(new SetBgmTensionEvent(false, 0f));
            _spawnerView?.SetActiveCore(null);
            _enemyProjManager?.SetActiveCore(null);
            _playerView?.Entity?.SetAuraBuff(false);
            _gameOverUiView?.ShowGameOverPopup();
        }
    }
}
