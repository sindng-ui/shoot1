using System;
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
    /// Master controller for Act 2: Bastion Defense (Arcane Core Defense & Warlord Balthazar).
    /// Manages the 3-stage siege wave timeline, core lifecycle, and boss transitions.
    /// Strictly modular and under 400 lines.
    /// </summary>
    public class BastionDefenseController : MonoBehaviour
    {
        public static BastionDefenseController Instance { get; private set; }

        public bool IsAct2Active { get; private set; }
        public ArcaneCoreView ActiveCoreView { get; private set; }
        public ArcaneCoreEntity ActiveCoreEntity => ActiveCoreView != null ? ActiveCoreView.Entity : null;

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
        private bool _isBoss1Spawned = false;
        private bool _isBoss2Spawned = false;
        private bool _isAct2Cleared = false;

        private MonsterEntity _activeBossTank;
        private MonsterEntity _activeBossBerserk;
        private BalthazarBossPatternController _activeBossPattern;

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
            _isBoss1Spawned = false;
            _isBoss2Spawned = false;
            _isAct2Cleared = false;

            // 1. Spawn Arcane Core at (0, 0)
            SpawnArcaneCore();

            // 2. Play alert sound
            _eventBus?.Publish(new PlaySoundEvent(SoundEffectType.BossSpawn, 1.2f));
            Debug.Log("[BastionDefenseController] Act 2: Bastion Defense has started! Defend the Core!");
        }

        public void SpawnArcaneCore()
        {
            if (ActiveCoreView != null) return;

            var coreGo = new GameObject("ArcaneCore");
            coreGo.transform.position = Vector3.zero;
            ActiveCoreView = coreGo.AddComponent<ArcaneCoreView>();
            var coreEntity = new ArcaneCoreEntity(HappyShoot.Domain.Spatial.Vector2D.Zero, maxHealth: 3000f, defenseArmor: 12f, auraRadius: 5.5f, eventBus: _eventBus);
            ActiveCoreView.Initialize(coreEntity, _eventBus);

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

            // 1. Wave Phase Progression (0s -> 45s -> 90s -> 150s: Boss)
            if (_waveTimer < 45f)
            {
                _currentSiegeWave = 1;
                if (_spawnSubTimer <= 0f)
                {
                    _spawnSubTimer = 3.5f;
                    SpawnSiegeWave1();
                }
            }
            else if (_waveTimer < 90f)
            {
                _currentSiegeWave = 2;
                if (_spawnSubTimer <= 0f)
                {
                    _spawnSubTimer = 4.0f;
                    SpawnSiegeWave2();
                }
            }
            else if (_waveTimer < 150f)
            {
                _currentSiegeWave = 3;
                if (_spawnSubTimer <= 0f)
                {
                    _spawnSubTimer = 4.5f;
                    SpawnSiegeWave3();
                }
            }
            else if (!_isBoss1Spawned && !_isBoss2Spawned)
            {
                // Wave 4: Boss 1 Dread Juggernaut emerges!
                SpawnBossPhase1();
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
            // Wave 1: Fast Bomber Goblins + Fire Imps
            _spawnerView.SpawnSiegeMonster(MonsterType.BomberGoblin, GetRandomSiegeSpawnPos());
            _spawnerView.SpawnSiegeMonster(MonsterType.BomberGoblin, GetRandomSiegeSpawnPos());
            _spawnerView.SpawnSiegeMonster(MonsterType.FireImp, GetRandomSiegeSpawnPos());
        }

        private void SpawnSiegeWave2()
        {
            if (_spawnerView == null) return;
            // Wave 2: Battering Ram Golem + Ironclad Phalanx
            _spawnerView.SpawnSiegeMonster(MonsterType.BatteringRamGolem, GetRandomSiegeSpawnPos());
            _spawnerView.SpawnSiegeMonster(MonsterType.IroncladPhalanx, GetRandomSiegeSpawnPos());
            _spawnerView.SpawnSiegeMonster(MonsterType.BomberGoblin, GetRandomSiegeSpawnPos());
        }

        private void SpawnSiegeWave3()
        {
            if (_spawnerView == null) return;
            // Wave 3: Bone Mortar + Phalanx + Golem combined rush
            _spawnerView.SpawnSiegeMonster(MonsterType.BoneMortar, GetRandomSiegeSpawnPos());
            _spawnerView.SpawnSiegeMonster(MonsterType.IroncladPhalanx, GetRandomSiegeSpawnPos());
            _spawnerView.SpawnSiegeMonster(MonsterType.BatteringRamGolem, GetRandomSiegeSpawnPos());
            _spawnerView.SpawnSiegeMonster(MonsterType.BomberGoblin, GetRandomSiegeSpawnPos());
        }

        public void SpawnBossPhase1()
        {
            if (_spawnerView == null || _isBoss1Spawned) return;
            _isBoss1Spawned = true;

            EnsureCoreExists();

            // Spawn Dread Juggernaut at right outer edge (10.5m from core)
            Vector2 spawnPos = new Vector2(10.5f, 0.5f);
            var spawnVec = new HappyShoot.Domain.Spatial.Vector2D(spawnPos.x, spawnPos.y);
            _activeBossTank = _spawnerView.SpawnSiegeMonster(MonsterType.BossDreadJuggernaut, spawnVec);

            // Attach Pattern Controller
            var tankGo = new GameObject("BossTankPatternController");
            tankGo.transform.position = new Vector3(spawnPos.x, spawnPos.y, 0f);
            _activeBossPattern = tankGo.AddComponent<BalthazarBossPatternController>();
            _activeBossPattern.Initialize(_activeBossTank, false, _playerView, _enemyProjManager, ActiveCoreEntity, _eventBus);

            _eventBus?.Publish(new BossSpawnedEvent(_activeBossTank.Id, "Dread Juggernaut", _activeBossTank.MaxHealth, spawnVec));
            _eventBus?.Publish(new PlaySoundEvent(SoundEffectType.BossSpawn, 1.4f));
            Debug.Log("[BastionDefenseController] Act 2 Boss Phase 1: Dread Juggernaut spawned!");
        }

        public void SpawnBossPhase2(Vector2 spawnPos)
        {
            if (_spawnerView == null || _isBoss2Spawned) return;
            _isBoss2Spawned = true;

            EnsureCoreExists();

            var spawnVec = new HappyShoot.Domain.Spatial.Vector2D(spawnPos.x, spawnPos.y);
            _activeBossBerserk = _spawnerView.SpawnSiegeMonster(MonsterType.BossBerserkBalthazar, spawnVec);

            // Attach Pattern Controller
            var berserkGo = new GameObject("BossBerserkPatternController");
            berserkGo.transform.position = new Vector3(spawnPos.x, spawnPos.y, 0f);
            _activeBossPattern = berserkGo.AddComponent<BalthazarBossPatternController>();
            _activeBossPattern.Initialize(_activeBossBerserk, true, _playerView, _enemyProjManager, ActiveCoreEntity, _eventBus);

            _eventBus?.Publish(new BossSpawnedEvent(_activeBossBerserk.Id, "Iron Warlord Balthazar", _activeBossBerserk.MaxHealth, spawnVec));
            _eventBus?.Publish(new PlaySoundEvent(SoundEffectType.BossSpawn, 1.5f));
            Debug.Log("[BastionDefenseController] Act 2 Boss Phase 2: Berserk Warlord Balthazar spawned!");
        }

        private void EnsureCoreExists()
        {
            if (ActiveCoreView == null)
            {
                SpawnArcaneCore();
            }
        }

        private void OnMonsterDied(MonsterDiedEvent evt)
        {
            // Check Tank death -> trigger Phase 2
            if (_activeBossTank != null && evt.MonsterId == _activeBossTank.Id)
            {
                Vector2 tankDeathPos = new Vector2(_activeBossTank.Position.X, _activeBossTank.Position.Y);
                _activeBossTank = null;
                _eventBus?.Publish(new PlaySoundEvent(SoundEffectType.MagicExplosion, 1.5f));

                // Spawn Phase 2 Berserk Balthazar right from the wreckage!
                SpawnBossPhase2(tankDeathPos);
            }
            // Check Berserk death -> Act 2 Finale Rail-Shooter Escape!
            else if (_activeBossBerserk != null && evt.MonsterId == _activeBossBerserk.Id)
            {
                _activeBossBerserk = null;
                _isAct2Cleared = true;
                _eventBus?.Publish(new BossDiedEvent(evt.MonsterId, "Iron Warlord Balthazar", evt.Position, 10000));
                _eventBus?.Publish(new PlaySoundEvent(SoundEffectType.WeaponEvolve, 1.5f));

                Debug.Log("[BastionDefenseController] Balthazar Defeated! Starting Act 2 Step 5: Dimensional Carriage Escape!");

                // Clean up Arcane Core view
                if (ActiveCoreView != null)
                {
                    ActiveCoreView.gameObject.SetActive(false);
                }

                // Handoff to Act 2 Step 5: Rail Shooter Escape
                if (RailShooterEscapeController.Instance != null)
                {
                    RailShooterEscapeController.Instance.StartEscape();
                }
                else if (_victoryUiView != null)
                {
                    _victoryUiView.ShowVictoryPopup();
                }
            }
        }

        private void OnCoreDestroyed(ArcaneCoreDestroyedEvent evt)
        {
            if (!IsAct2Active || _isAct2Cleared) return;

            Debug.LogWarning("[BastionDefenseController] The Arcane Core has been destroyed! Bastion fallen!");
            // Game Over
            if (_gameOverUiView != null)
            {
                _gameOverUiView.ShowGameOverPopup();
            }
        }
    }
}
