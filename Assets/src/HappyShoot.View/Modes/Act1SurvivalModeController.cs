using System;
using UnityEngine;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.LevelDesign;
using HappyShoot.Domain.Leveling;
using HappyShoot.Domain.Party;
using HappyShoot.Domain.Progression;
using HappyShoot.Domain.Session;
using HappyShoot.Domain.Spatial;
using HappyShoot.Domain.Waves;
using HappyShoot.View.Flow;
using HappyShoot.View.Monsters;
using HappyShoot.View.Player;
using HappyShoot.View.Projectiles;
using HappyShoot.View.SideScroll;
using HappyShoot.View.UI;

namespace HappyShoot.View.Modes
{
    /// <summary>
    /// Dedicated IGameModeController for Act 1 Top-Down Survival.
    /// Delegates wave pacing to Pure C# Domain Act1WaveDirector, boss patterns to unified BossPatternDispatcher,
    /// and 3rd-clear Dimension Portal handoff to GameFlowDirector (zero global singletons).
    /// </summary>
    public sealed class Act1SurvivalModeController : MonoBehaviour, IGameModeController
    {
        private const float DefaultSpawnRadius = 21.0f;

        private readonly Act1WaveDirector _waveDirector = new Act1WaveDirector();
        private readonly BossSpawnCoordinator _bossCoordinator = new BossSpawnCoordinator();
        private readonly WavePressureBalancer _pressureBalancer = new WavePressureBalancer();
        private SquadFormationDirector _squadDirector;

        private PlayerView _playerView;
        private MonsterSpawnerView _spawnerView;
        private EnemyProjectileManagerView _enemyProjManager;
        private LevelSystem _levelSystem;
        private SkillTreeManager _skillTreeManager;
        private StageVictoryUiView _victoryUiView;
        private GameFlowDirector _flowDirector;
        private EventBus _eventBus;
        private PartySwitchController _partySwitchCtrl;
        private Domain.Gems.GemManager _gemManager;
        private GuestCompanionTrialDirector _guestTrialDirector;

        private BossLaserBeamManagerView _laserManager;
        private BossHazardZoneManagerView _hazardManager;
        private ArchLichPatternController _lichPatternCtrl;
        private Act1ClassicBossPatternController _classicBossCtrl;
        private GoblinKingPatternController _goblinKingCtrl;
        private DragonFiendPatternController _dragonFiendCtrl;
        private BossPatternDispatcher _bossDispatcher;

        private GameObject _activeDimensionPortal;
        private bool _stageClearResolved;
        private Action<MonsterEntity> _ensureViewAction;
        private Action _clearAllMonstersAction;
        private Action<Vector3> _spawnPortalAction;
        private Action _boss3FailsafeAction;

        private float _spawnTimer;
        private float _elapsedTime;

        public GamePlayMode ModeId => GamePlayMode.TopDownSurvival;
        public GameAct DefaultAct => GameAct.Act1;
        public bool IsModeActive { get; private set; }
        public Act1WavePhase CurrentPhase => _waveDirector.CurrentPhase;
        public Act1WaveDirector WaveDirector => _waveDirector;
        public float ElapsedWaveTime => _elapsedTime;
        public bool HasActiveDimensionPortal => _activeDimensionPortal != null;

        public bool TryGetActiveDimensionPortalPosition(out Vector3 position)
        {
            if (_activeDimensionPortal != null)
            {
                position = _activeDimensionPortal.transform.position;
                return true;
            }
            position = Vector3.zero;
            return false;
        }

        private void Awake()
        {
            var laserGo = new GameObject("BossLaserManager");
            laserGo.transform.SetParent(transform, false);
            _laserManager = laserGo.AddComponent<BossLaserBeamManagerView>();

            var hazardGo = new GameObject("BossHazardManager");
            hazardGo.transform.SetParent(transform, false);
            _hazardManager = hazardGo.AddComponent<BossHazardZoneManagerView>();

            _lichPatternCtrl = gameObject.AddComponent<ArchLichPatternController>();
            _classicBossCtrl = new Act1ClassicBossPatternController(_laserManager, _hazardManager, includeClassicBoss1And2: false);
            _goblinKingCtrl = new GoblinKingPatternController();
            _dragonFiendCtrl = new DragonFiendPatternController();
        }

        public void SetBossPatternDispatcher(BossPatternDispatcher dispatcher)
        {
            _bossDispatcher = dispatcher ?? new BossPatternDispatcher();
            RegisterOwnBossControllers(_bossDispatcher);
        }

        public void SetPartySwitchController(PartySwitchController partySwitchCtrl)
        {
            _partySwitchCtrl = partySwitchCtrl;
        }

        public void SetGemManager(Domain.Gems.GemManager gemManager)
        {
            _gemManager = gemManager;
        }

        public void Initialize(
            PlayerView playerView,
            MonsterSpawnerView spawnerView,
            EnemyProjectileManagerView enemyProjManager,
            LevelSystem levelSystem,
            SkillTreeManager skillTreeManager,
            StageVictoryUiView victoryUiView,
            GameFlowDirector flowDirector,
            EventBus eventBus,
            BossPatternDispatcher bossDispatcher = null)
        {
            _playerView = playerView;
            _spawnerView = spawnerView;
            _enemyProjManager = enemyProjManager;
            _levelSystem = levelSystem;
            _skillTreeManager = skillTreeManager;
            _victoryUiView = victoryUiView;
            _flowDirector = flowDirector;
            _eventBus = eventBus;
            _guestTrialDirector = new GuestCompanionTrialDirector(eventBus: _eventBus);
            _squadDirector = new SquadFormationDirector(eventBus: _eventBus);

            _ensureViewAction = EnsureView;
            _clearAllMonstersAction = ClearMonsters;
            _spawnPortalAction = SpawnDimensionPortal;
            _boss3FailsafeAction = HandleBoss3FailsafeDefeated;

            SetBossPatternDispatcher(bossDispatcher ?? _bossDispatcher);

            if (_eventBus != null && _playerView != null)
            {
                _laserManager?.Initialize(_eventBus, _playerView);
                _hazardManager?.Initialize(_eventBus, _playerView);
                _eventBus.Subscribe<BossDiedEvent>(OnBossDied);
            }

            if (_spawnerView != null)
            {
                _spawnerView.OnMonstersCleared += ClearBossVisuals;
            }
        }

        private void RegisterOwnBossControllers(BossPatternDispatcher dispatcher)
        {
            if (dispatcher == null) return;
            if (_classicBossCtrl != null) dispatcher.Register(_classicBossCtrl);
            if (_goblinKingCtrl != null) dispatcher.Register(_goblinKingCtrl);
            if (_dragonFiendCtrl != null) dispatcher.Register(_dragonFiendCtrl);
            if (_lichPatternCtrl != null) dispatcher.Register(_lichPatternCtrl);
        }

        private void OnDestroy()
        {
            if (_eventBus != null)
            {
                _eventBus.Unsubscribe<BossDiedEvent>(OnBossDied);
            }
            if (_spawnerView != null)
            {
                _spawnerView.OnMonstersCleared -= ClearBossVisuals;
            }
            DestroyActivePortal();
        }

        public void Enter(in ModeTransitionContext ctx)
        {
            IsModeActive = true;
            if (_spawnerView != null)
            {
                _spawnerView.IsSpawningSuppressed = false;
            }

            if (ctx.Act1StartPhase != Act1StartPhase.Phase1)
            {
                JumpToPhase(ctx.Act1StartPhase);
            }
            else
            {
                ResetForNewRun();
            }
        }

        public void Tick(float dt)
        {
            if (!IsModeActive || dt <= 0f) return;
            if (_playerView == null || _playerView.Entity == null || _playerView.Entity.IsDead) return;
            if (_spawnerView == null) return;

            // Halt all regular monster & squad spawns once Boss 3 is cleared or Dimension Portal is open
            if (_waveDirector.CurrentPhase == Act1WavePhase.StageClear || _activeDimensionPortal != null)
            {
                if (!_spawnerView.IsSpawningSuppressed)
                {
                    _spawnerView.IsSpawningSuppressed = true;
                }
                EnsureStageClearResolution();
                return;
            }

            if (_spawnerView.IsSpawningSuppressed) return;

            Vector2D playerPos = _playerView.Entity.Position;
            _elapsedTime += dt;
            _spawnerView.CurrentWaveElapsedTime = _elapsedTime;
            _waveDirector.Update(dt);
            _pressureBalancer.Update(dt);

            var domainSpawner = _spawnerView.DomainSpawner;
            _bossCoordinator.CheckBossSpawns(
                _elapsedTime, playerPos, _waveDirector, domainSpawner, _levelSystem, _playerView,
                _enemyProjManager, _bossDispatcher, _eventBus, _ensureViewAction, _boss3FailsafeAction);
            if (_waveDirector.CurrentPhase == Act1WavePhase.StageClear || _activeDimensionPortal != null) return;
            _bossDispatcher?.Tick(dt);

            bool bossActive = _spawnerView.HasActiveBoss;
            float currentSpawnInterval = MonsterScalingCalculator.GetSpawnInterval(_elapsedTime, _waveDirector, _levelSystem);
            int currentMaxMonsters = MonsterScalingCalculator.GetMaxMonsters(
                _elapsedTime, _waveDirector, _levelSystem, MonsterSpawnerView.MaxPoolCapacity, bossActive);

            _spawnTimer += dt;
            if (_spawnTimer >= currentSpawnInterval && domainSpawner.ActiveCount < currentMaxMonsters)
            {
                _spawnTimer = 0f;
                Vector2 moveDir = _playerView.CurrentMoveDirection;
                float spawnAngle = _waveDirector.Boss1Defeated
                    ? _pressureBalancer.ComputeDirectionalSpawnAngle(
                        new Vector2D(moveDir.x, moveDir.y),
                        _waveDirector.Random.NextFloat(),
                        _waveDirector.Random.NextFloat())
                    : MonsterScalingCalculator.GetBiasedSpawnAngle(moveDir, _waveDirector.Random);

                int phaseNum = _waveDirector.ActiveMajorPhaseNumber;
                MonsterType rolledType = _waveDirector.RollMonsterType(_elapsedTime);

                int activeRanged = WavePressureBalancer.CountActiveRangedNonBoss(domainSpawner.ActiveMonsters);
                MonsterType finalType = WavePressureBalancer.SubstituteMeleeIfRangedCapped(
                    rolledType, activeRanged, phaseNum, bossActive);

                var monsterCfg = Config.SkillConfigRepository.Instance.GetConfig()?.Monsters;
                MonsterDefinition archetype = MonsterDefinition.FromConfig(finalType, monsterCfg);
                float hpScale = MonsterScalingCalculator.GetExpGrowthHpScale(_levelSystem, _elapsedTime);

                _spawnerView.SpawnDefinitionAroundPlayer(playerPos, DefaultSpawnRadius, spawnAngle, archetype, hpScale);
            }

            if (_squadDirector != null)
            {
                float hpScale = MonsterScalingCalculator.GetExpGrowthHpScale(_levelSystem, _elapsedTime);
                MonsterSquadSpawnHelper.TryTickAndSpawnSquad(
                    _squadDirector, _spawnerView, GameAct.Act1, _waveDirector.ActiveMajorPhaseNumber,
                    dt, _elapsedTime, playerPos, _playerView.CurrentMoveDirection,
                    hpScale, MonsterScalingCalculator.AscensionDamageMultiplier, MonsterType.Slime);
            }
        }

        public void Exit()
        {
            IsModeActive = false;
            _stageClearResolved = false;
            ClearBossVisuals();
            DestroyActivePortal();
        }

        public void ResetForNewRun()
        {
            _spawnTimer = 0f;
            _elapsedTime = 0f;
            _stageClearResolved = false;
            _waveDirector.JumpToPhase(1);
            _bossCoordinator.ResetAll();
            _pressureBalancer.Reset();
            _guestTrialDirector?.ResetForNewRun();
            _squadDirector?.Reset();
            ClearBossVisuals();
            DestroyActivePortal();
            if (_spawnerView != null)
            {
                _spawnerView.IsSpawningSuppressed = false;
                _spawnerView.CurrentWaveElapsedTime = 0f;
            }
        }

        public void JumpToPhase(Act1StartPhase phase) => JumpToPhase((int)phase);

        public void JumpToPhase(int phaseNumber)
        {
            int clamped = Mathf.Clamp(phaseNumber, 1, 3);
            _stageClearResolved = false;
            DestroyActivePortal();
            _spawnerView?.ClearAllMonstersAndBosses();
            if (_spawnerView != null) _spawnerView.IsSpawningSuppressed = false;
            _spawnTimer = 0f;
            _waveDirector.JumpToPhase(clamped);
            _bossCoordinator.ResetForPhase(clamped);
            _pressureBalancer.Reset();
            _elapsedTime = clamped switch { 2 => 65f, 3 => 120f, _ => 0f };
            if (_spawnerView != null) _spawnerView.CurrentWaveElapsedTime = _elapsedTime;
        }

        public void SpawnDimensionPortal(Vector3 pos)
        {
            _stageClearResolved = true;
            if (_spawnerView != null)
            {
                _spawnerView.IsSpawningSuppressed = true;
            }
            _gemManager?.TriggerScreenVacuum(null);

            DestroyActivePortal();
            _activeDimensionPortal = new GameObject("DimensionPortal");
            _activeDimensionPortal.transform.position = pos;
            var portal = _activeDimensionPortal.AddComponent<DimensionPortalView>();
            portal.Initialize(_playerView, () => _flowDirector?.TransitionToSideScroll());

            _eventBus?.Publish(new BattleBannerEvent(
                "아크리치 격파! 차원문 개방!",
                "보라색 차원문으로 진입해 다음 관문(차원 회랑)으로 이동하세요! (전리품 자동 회수)",
                "portal",
                5.0f,
                colorTheme: 2));
            _eventBus?.Publish(new PlaySoundEvent(SoundEffectType.WeaponEvolve, 1.0f));
        }

        private void HandleBoss3FailsafeDefeated()
        {
            ClearBossVisuals();
            ClearMonsters();
            EnsureStageClearResolution();
        }

        private void EnsureStageClearResolution()
        {
            if (_stageClearResolved || _activeDimensionPortal != null) return;
            if (_waveDirector.CurrentPhase != Act1WavePhase.StageClear) return;

            _stageClearResolved = true;
            if (_spawnerView != null) _spawnerView.IsSpawningSuppressed = true;

            bool isSideScrollBridgeUnlocked = _skillTreeManager != null && _skillTreeManager.ClearCount >= 1;
            if (isSideScrollBridgeUnlocked)
            {
                Vector3 spawnPos = _playerView != null ? _playerView.transform.position + new Vector3(3.0f, 0f, 0f) : Vector3.zero;
                SpawnDimensionPortal(spawnPos);
            }
            else
            {
                _victoryUiView?.ShowVictoryPopup();
            }
        }

        private void OnBossDied(BossDiedEvent evt)
        {
            if (IsModeActive && _guestTrialDirector != null && _partySwitchCtrl != null)
            {
                int permanentClearCount = _skillTreeManager != null ? _skillTreeManager.ClearCount : 0;
                int defeatedBossIndex = !_waveDirector.Boss1Defeated ? 1 : (!_waveDirector.Boss2Defeated ? 2 : 3);
                if (_guestTrialDirector.TryTriggerOnBossDefeated(defeatedBossIndex, permanentClearCount, _partySwitchCtrl.Party))
                {
                    _partySwitchCtrl.SyncAfterPartyStateChanged();
                }
            }

            // Boss kill juice (HitStop / ZoomPunch / CameraShake / Kick) always fires across ALL modes,
            // while Act 1 boss progression & 3rd-clear Dimension Portal execute ONLY when Act 1 is active.
            _bossCoordinator.HandleBossDied(
                evt, IsModeActive, _waveDirector, _skillTreeManager, _victoryUiView, _playerView,
                _bossDispatcher, _clearAllMonstersAction, _spawnPortalAction);
        }

        private void ClearBossVisuals()
        {
            _bossCoordinator.ClearActiveBoss();
            _bossDispatcher?.ClearAll();
        }

        private void DestroyActivePortal()
        {
            if (_activeDimensionPortal != null)
            {
                if (Application.isPlaying) Destroy(_activeDimensionPortal);
                else DestroyImmediate(_activeDimensionPortal);
                _activeDimensionPortal = null;
            }
        }

        private void EnsureView(MonsterEntity entity) => _spawnerView?.EnsureViewForEntity(entity);
        private void ClearMonsters() => _spawnerView?.ClearAllMonstersAndBosses();
    }
}
