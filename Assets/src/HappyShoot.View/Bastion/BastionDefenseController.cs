using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.Session;
using HappyShoot.View.Monsters;
using HappyShoot.View.Player;
using HappyShoot.View.Projectiles;
using HappyShoot.View.UI;

namespace HappyShoot.View.Bastion
{
    /// <summary>
    /// Master controller for Act 2: Bastion Defense (Arcane Core 120s Siege Defense).
    /// Manages the 120-second dynamic wave timeline, energy harvesting, core supernova weapon,
    /// and seamless transition to Act 2 Step 5 (Dimensional Carriage Escape).
    /// Strictly modular and well under 700 lines.
    /// </summary>
    public class BastionDefenseController : MonoBehaviour
    {
        public static BastionDefenseController Instance { get; private set; }

        public const float TotalDefenseDuration = 120f;
        public const float Wave1Duration = 40f;
        public const float Wave2Duration = 80f;
        public const float Wave3Duration = 110f;

        public bool IsAct2Active { get; private set; }
        public ArcaneCoreView ActiveCoreView { get; private set; }
        public ArcaneCoreEntity ActiveCoreEntity => ActiveCoreView != null ? ActiveCoreView.Entity : null;

        public float WaveTimer => _waveTimer;
        public float RemainingTime => Mathf.Max(0f, TotalDefenseDuration - _waveTimer);
        public int CurrentSiegeWave => _currentSiegeWave;

        private PlayerView _playerView;
        private MonsterSpawnerView _spawnerView;
        private EnemyProjectileManagerView _enemyProjManager;
        private StageVictoryUiView _victoryUiView;
        private GameOverResultUiView _gameOverUiView;
        private GameSessionEntity _gameSession;
        private EventBus _eventBus;

        private float _waveTimer = 0f;
        private int _currentSiegeWave = 1;
        private float _spawnSubTimer = 0f;
        private bool _isFinalRushTriggered = false;
        private bool _isAct2Cleared = false;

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
            _waveTimer = 0f;
            _currentSiegeWave = 1;
            _spawnSubTimer = 0f;
            _isFinalRushTriggered = false;
            _isAct2Cleared = false;

            // 0. Clear lingering Act 1 monsters and bosses
            _spawnerView?.ClearAllMonstersAndBosses();

            // 1. Spawn Arcane Core at (0, 0)
            SpawnArcaneCore();

            // 2. Play alert sound & switch to Act 2 Bastion Defense BGM
            _eventBus?.Publish(new PlaySoundEvent(SoundEffectType.BossSpawn, 1.2f));
            _eventBus?.Publish(new PlayBgmEvent(BgmTrackType.Act2Bastion, 1.0f, 0.9f));
            _eventBus?.Publish(new SetBgmTensionEvent(false, 0f));
            Debug.Log("[BastionDefenseController] Act 2: Bastion Defense (120s Arcane Core Defense) has started!");
        }

        public void SpawnArcaneCore()
        {
            if (ActiveCoreView != null) return;

            var coreGo = new GameObject("ArcaneCore");
            coreGo.transform.position = Vector3.zero;
            ActiveCoreView = coreGo.AddComponent<ArcaneCoreView>();
            var coreEntity = new ArcaneCoreEntity(HappyShoot.Domain.Spatial.Vector2D.Zero, maxHealth: 3000f, defenseArmor: 12f, auraRadius: 5.5f, eventBus: _eventBus);
            ActiveCoreView.Initialize(coreEntity, _eventBus, _spawnerView, _playerView);

            // Bind to Spawner and Projectile manager
            _spawnerView?.SetActiveCore(ActiveCoreView.Entity);
            _enemyProjManager?.SetActiveCore(ActiveCoreView.Entity);
        }

        private void Update()
        {
            if (!IsAct2Active || _isAct2Cleared) return;

            float dt = Time.deltaTime;
            _waveTimer += dt;
            _spawnSubTimer -= dt;

            // 120s dynamic wave timeline:
            // [Wave 1] 0s ~ 40s: Fast Bomber Goblin 2 + Fire Imp 1 (3.5s interval)
            if (_waveTimer < Wave1Duration)
            {
                _currentSiegeWave = 1;
                if (_spawnSubTimer <= 0f)
                {
                    _spawnSubTimer = 3.5f;
                    SpawnSiegeWave1();
                }
            }
            // [Wave 2] 40s ~ 80s: Battering Ram Golem 1 + Ironclad Phalanx 1 + Bomber Goblin 1 (4.0s interval)
            else if (_waveTimer < Wave2Duration)
            {
                _currentSiegeWave = 2;
                if (_spawnSubTimer <= 0f)
                {
                    _spawnSubTimer = 4.0f;
                    SpawnSiegeWave2();
                }
            }
            // [Wave 3] 80s ~ 110s: Bone Mortar 1 + Ironclad Phalanx 1 + Golem 1 + Bomber Goblin 1 (4.5s interval)
            else if (_waveTimer < Wave3Duration)
            {
                _currentSiegeWave = 3;
                if (_spawnSubTimer <= 0f)
                {
                    _spawnSubTimer = 4.5f;
                    SpawnSiegeWave3();
                }
            }
            // [Wave 4: Critical 10s Rush] 110s ~ 120s: Bomber Goblin 3 + Golem 1 (1.8s interval)
            else if (_waveTimer < TotalDefenseDuration)
            {
                _currentSiegeWave = 4;
                if (!_isFinalRushTriggered)
                {
                    _isFinalRushTriggered = true;
                    _eventBus?.Publish(new PlaySoundEvent(SoundEffectType.BossSpawn, 1.4f));
                    _eventBus?.Publish(new SetBgmTensionEvent(true, 1.0f));
                    Debug.Log("[BastionDefenseController] Final Critical 10 Seconds Rush! Overcharge imminent!");
                }

                if (_spawnSubTimer <= 0f)
                {
                    _spawnSubTimer = 1.8f;
                    SpawnSiegeFinalRush();
                }
            }
            // 120s Reached -> Core Overcharge Final Supernova & Act 2 Escape transition!
            else
            {
                CompleteBastionDefense();
            }
        }

        private void CompleteBastionDefense()
        {
            if (_isAct2Cleared) return;
            _isAct2Cleared = true;

            Debug.Log("[BastionDefenseController] 120s Defense Complete! Arcane Core Unleashes Final Supernova!");

            // 1. Trigger Full Screen Cataclysmic Supernova
            if (ActiveCoreEntity != null)
            {
                ActiveCoreEntity.ForceSupernova(radius: 16.0f, damage: 99999f);
            }

            // 2. Play Victory / Evolution sound & reset tension
            _eventBus?.Publish(new SetBgmTensionEvent(false, 0f));
            _eventBus?.Publish(new PlaySoundEvent(SoundEffectType.WeaponEvolve, 1.5f));

            // 3. Smooth transition to Step 5: Carriage Escape
            StartCoroutine(TransitionToEscapeSequence());
        }

        private IEnumerator TransitionToEscapeSequence()
        {
            // Allow 0.8s for the glorious Supernova shockwave VFX to expand and clear all foes
            yield return new WaitForSeconds(0.8f);

            // Clean up Arcane Core view and detach core references so invisible core is never attacked during escape
            IsAct2Active = false;
            _eventBus?.Publish(new SetBgmTensionEvent(false, 0f));
            _spawnerView?.SetActiveCore(null);
            _enemyProjManager?.SetActiveCore(null);
            _playerView?.Entity?.SetAuraBuff(false);
            if (ActiveCoreView != null)
            {
                ActiveCoreView.gameObject.SetActive(false);
            }

            // Handoff to Act 2 Step 5: Rail Shooter Escape
            if (RailShooterEscapeController.Instance != null)
            {
                Debug.Log("[BastionDefenseController] Starting Act 2 Step 5: Dimensional Carriage Escape!");
                RailShooterEscapeController.Instance.StartEscape();
            }
            else if (_victoryUiView != null)
            {
                _victoryUiView.ShowVictoryPopup();
            }
        }

        private HappyShoot.Domain.Spatial.Vector2D GetRandomSiegeSpawnPos()
        {
            float angle = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
            float dist = UnityEngine.Random.Range(10f, 13f);
            return new HappyShoot.Domain.Spatial.Vector2D(Mathf.Cos(angle) * dist, Mathf.Sin(angle) * dist);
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
            if (ActiveCoreEntity == null || ActiveCoreEntity.IsDestroyed) return;

            // Mana soul absorption based on distance to core:
            // Within 6m aura: +8% energy bonus (fast Supernova charge when protecting close)
            // Outside 6m aura: +3% energy (remote soul absorption)
            float dx = (float)(evt.Position.X - ActiveCoreEntity.Position.X);
            float dy = (float)(evt.Position.Y - ActiveCoreEntity.Position.Y);
            float distSqr = dx * dx + dy * dy;

            if (distSqr <= 36f) // 6.0m^2
            {
                ActiveCoreEntity.AddEnergy(0.08f);
            }
            else
            {
                ActiveCoreEntity.AddEnergy(0.03f);
            }
        }

        private void OnCoreDestroyed(ArcaneCoreDestroyedEvent evt)
        {
            if (!IsAct2Active || _isAct2Cleared) return;

            IsAct2Active = false;
            _eventBus?.Publish(new SetBgmTensionEvent(false, 0f));
            _spawnerView?.SetActiveCore(null);
            _enemyProjManager?.SetActiveCore(null);
            _playerView?.Entity?.SetAuraBuff(false);

            Debug.LogWarning("[BastionDefenseController] The Arcane Core has been destroyed! Bastion fallen!");
            // Game Over
            if (_gameOverUiView != null)
            {
                _gameOverUiView.ShowGameOverPopup();
            }
        }
    }
}
