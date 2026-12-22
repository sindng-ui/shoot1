using System.Collections.Generic;
using UnityEngine;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.Leveling;
using HappyShoot.Domain.Progression;
using HappyShoot.Domain.Session;
using HappyShoot.Domain.Spatial;
using HappyShoot.View.Player;
using HappyShoot.View.Projectiles;
using HappyShoot.View.Utils;

namespace HappyShoot.View.Monsters
{
    /// <summary>
    /// Synchronizes domain MonsterSpawner with an O(1) Stack-backed 1,200-slot PooledActiveList&lt;MonsterView&gt;.
    /// Delegates EXP scaling to MonsterScalingCalculator, Boss progression to BossSpawnCoordinator,
    /// and respects GameSessionEntity Act/Mode state machine.
    /// </summary>
    public class MonsterSpawnerView : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private PlayerView _playerView;

        [Header("Spawn Settings")]
        [SerializeField] private float _spawnRadius = 21.0f;

        private const int MaxPoolCapacity = 1200;
        private MonsterSpawner _domainSpawner;
        private SpatialGrid2D<MonsterEntity> _monsterGrid;
        private readonly PooledActiveList<MonsterView> _viewPool = new PooledActiveList<MonsterView>(MaxPoolCapacity);
        private readonly Dictionary<int, MonsterView> _activeViewMap = new Dictionary<int, MonsterView>(MaxPoolCapacity);
        private readonly WavePhaseController _phaseCtrl = new WavePhaseController();
        private readonly BossSpawnCoordinator _bossCoordinator = new BossSpawnCoordinator();

        private LevelSystem _levelSystem;
        private GameSessionEntity _gameSession;
        private EventBus _eventBus;
        private EnemyProjectileManagerView _enemyProjManager;
        private BossLaserBeamManagerView _laserManager;
        private BossHazardZoneManagerView _hazardManager;
        private ArchLichPatternController _lichPatternCtrl;
        private UI.StageVictoryUiView _victoryUiView;
        private SkillTreeManager _skillTreeManager;

        private float _timer;
        private float _elapsedTime;

        public MonsterSpawner DomainSpawner => _domainSpawner;
        public SpatialGrid2D<MonsterEntity> MonsterGrid => _monsterGrid;
        public int ActiveViewCount => _viewPool.ActiveCount;
        public bool IsSpawningSuppressed { get; set; }
        public ArcaneCoreEntity ActiveCore => _domainSpawner?.ActiveCore;

        public void SetGameSession(GameSessionEntity session) => _gameSession = session;

        public void SetActiveCore(ArcaneCoreEntity core)
        {
            if (_domainSpawner != null) _domainSpawner.ActiveCore = core;
            _enemyProjManager?.SetActiveCore(core);
        }

        public void SetEnemyProjectileManager(EnemyProjectileManagerView mgr) => _enemyProjManager = mgr;
        public void SetLevelSystem(LevelSystem levelSystem) => _levelSystem = levelSystem;
        public void SetVictoryUiView(UI.StageVictoryUiView victoryUiView) => _victoryUiView = victoryUiView;
        public void SetSkillTreeManager(SkillTreeManager mgr) => _skillTreeManager = mgr;

        private bool IsCustomSpawningModeActive()
        {
            if (_gameSession != null)
            {
                return !_gameSession.AllowStandardSpawning || ActiveCore != null;
            }
            return ActiveCore != null ||
                   (Bastion.BastionDefenseController.Instance != null && Bastion.BastionDefenseController.Instance.IsAct2Active) ||
                   (Bastion.RailShooterEscapeController.Instance != null && Bastion.RailShooterEscapeController.Instance.IsEscapeActive) ||
                   (Modes.EndlessModeController.Instance != null && Modes.EndlessModeController.Instance.IsEndlessActive) ||
                   (Modes.Act3Act4CampaignController.Instance != null && Modes.Act3Act4CampaignController.Instance.IsCampaignModeActive);
        }

        private bool IsSideScrollActive()
        {
            if (_gameSession != null) return _gameSession.IsSideScrollMode;
            return SideScroll.SideScrollModeController.Instance != null && SideScroll.SideScrollModeController.Instance.IsActive;
        }

        public void JumpToPhase(int phaseNumber)
        {
            _phaseCtrl.JumpToPhase(phaseNumber);
            _bossCoordinator.ResetForPhase(phaseNumber);
            _elapsedTime = phaseNumber switch { 2 => 65f, 3 => 120f, _ => 0f };
            ClearAllMonstersAndBosses();
        }

        public void ClearAllMonstersAndBosses()
        {
            _domainSpawner?.DespawnAll();
            _activeViewMap.Clear();
            _viewPool.ReleaseAll(v => { if (v != null) v.gameObject.SetActive(false); });
            _bossCoordinator.ClearActiveBoss();
            _lichPatternCtrl?.Clear();
            _laserManager?.ClearBoss();
            _hazardManager?.ClearBoss();
        }

        private void Awake()
        {
            _monsterGrid = new SpatialGrid2D<MonsterEntity>(cellSize: 2.0f);
            _domainSpawner = new MonsterSpawner(_monsterGrid, initialPoolSize: MaxPoolCapacity);
            _viewPool.Prewarm(MaxPoolCapacity, CreateMonsterView);

            var laserGo = new GameObject("BossLaserManager");
            laserGo.transform.SetParent(transform, false);
            _laserManager = laserGo.AddComponent<BossLaserBeamManagerView>();

            var hazardGo = new GameObject("BossHazardManager");
            hazardGo.transform.SetParent(transform, false);
            _hazardManager = hazardGo.AddComponent<BossHazardZoneManagerView>();
            _lichPatternCtrl = gameObject.AddComponent<ArchLichPatternController>();
        }

        private void OnDestroy()
        {
            if (_eventBus != null)
            {
                _eventBus.Unsubscribe<MonsterDamagedEvent>(OnMonsterDamaged);
                _eventBus.Unsubscribe<BossDiedEvent>(OnBossDied);
            }
        }

        private MonsterView CreateMonsterView(int index)
        {
            var go = new GameObject($"MonsterView_{index + 1}");
            go.transform.SetParent(transform, false);
            var view = go.AddComponent<MonsterView>();
            go.SetActive(false);
            return view;
        }

        public void SpawnTrainingDummies(Vector2D center, int count = 5)
        {
            MonsterTrainingDummyHelper.SpawnTrainingDummies(center, count, _domainSpawner, ClearAllMonstersAndBosses, GetOrCreateView);
        }

        public void SpawnBatDummies(Vector2D center, int batCount = 10)
        {
            MonsterTrainingDummyHelper.SpawnBatDummies(center, batCount, _domainSpawner, GetOrCreateView);
        }

        public void Initialize(PlayerView playerView, LevelSystem levelSystem = null)
        {
            _playerView = playerView;
            _levelSystem = levelSystem;
            if (playerView != null && playerView.EventBus != null)
            {
                _eventBus = playerView.EventBus;
                _domainSpawner = new MonsterSpawner(_monsterGrid, _eventBus, initialPoolSize: MaxPoolCapacity);
                _eventBus.Subscribe<MonsterDamagedEvent>(OnMonsterDamaged);
                _eventBus.Subscribe<BossDiedEvent>(OnBossDied);
                _laserManager.Initialize(_eventBus, playerView);
                _hazardManager.Initialize(_eventBus, playerView);
            }
        }

        private void OnMonsterDamaged(MonsterDamagedEvent evt)
        {
            if (_activeViewMap.TryGetValue(evt.MonsterId, out var view) && view != null && view.gameObject.activeSelf)
                view.OnHitFeedback(evt);
        }

        private void OnBossDied(BossDiedEvent evt)
        {
            _bossCoordinator.HandleBossDied(
                evt, IsSideScrollActive(), _phaseCtrl, _skillTreeManager, _victoryUiView, _playerView,
                _lichPatternCtrl, _laserManager, _hazardManager, ClearAllMonstersAndBosses, SpawnDimensionPortal);
        }

        private void Update()
        {
            if (_playerView == null || _playerView.Entity == null || _playerView.Entity.IsDead) return;

            float dt = Time.deltaTime;
            Vector2D playerPos = _playerView.Entity.Position;

            if (IsSpawningSuppressed)
            {
                _domainSpawner.Update(_playerView.Entity, dt);
                SyncActiveViews();
                return;
            }

            _elapsedTime += dt;
            _phaseCtrl.Update(dt);

            var monsterCfg = Config.SkillConfigRepository.Instance.GetConfig()?.Monsters;
            if (!IsCustomSpawningModeActive())
            {
                _bossCoordinator.CheckBossSpawns(
                    _elapsedTime, playerPos, _phaseCtrl, _domainSpawner, _levelSystem, _playerView,
                    _enemyProjManager, _laserManager, _hazardManager, _lichPatternCtrl, EnsureViewForEntity);

                float currentSpawnInterval = MonsterScalingCalculator.GetSpawnInterval(_elapsedTime, _phaseCtrl, _levelSystem);
                int currentMaxMonsters = MonsterScalingCalculator.GetMaxMonsters(_elapsedTime, _phaseCtrl, _levelSystem, MaxPoolCapacity);

                _timer += dt;
                if (_timer >= currentSpawnInterval && _domainSpawner.ActiveCount < currentMaxMonsters)
                {
                    _timer = 0f;
                    float spawnAngle = MonsterScalingCalculator.GetBiasedSpawnAngle(_playerView.CurrentMoveDirection);
                    MonsterDefinition archetype = _phaseCtrl.Boss2Defeated
                        ? _phaseCtrl.RollPhase3Archetype(monsterCfg)
                        : (_phaseCtrl.Boss1Defeated
                            ? _phaseCtrl.RollPhase2Archetype(monsterCfg)
                            : _phaseCtrl.RollPhase1Archetype(_elapsedTime, monsterCfg));

                    float hpScale = MonsterScalingCalculator.GetExpGrowthHpScale(_levelSystem);
                    var monster = _domainSpawner.SpawnDefinitionAroundPlayer(playerPos, _spawnRadius, spawnAngle, archetype, hpMultiplier: hpScale);
                    GetOrCreateView(monster);
                }
            }

            _domainSpawner.Update(_playerView.Entity, dt);
            DispatchPendingRangedAttacks(playerPos, monsterCfg);
            SyncActiveViews();
        }

        private void DispatchPendingRangedAttacks(Vector2D playerPos, Domain.Entities.MonsterTuningConfigData monsterCfg)
        {
            if (_enemyProjManager == null) return;

            var activeMonsters = _domainSpawner.ActiveMonsters;
            int count = activeMonsters.Count;
            for (int i = 0; i < count; i++)
            {
                var m = activeMonsters[i];
                if (!m.IsRanged || !m.IsActive || m.IsDead || !m.HasPendingRangedAttack) continue;

                m.ConsumePendingAttack();
                float dx = playerPos.X - m.Position.X;
                float dy = playerPos.Y - m.Position.Y;
                float dist = Mathf.Sqrt(dx * dx + dy * dy);
                Vector2 dir = dist > 0.001f ? new Vector2(dx / dist, dy / dist) : Vector2.left;
                Vector2 origin = new Vector2(m.Position.X, m.Position.Y);

                if (m.Type == MonsterType.BoneMortar)
                {
                    Vector2 targetPos = (ActiveCore != null && ActiveCore.IsActive && !ActiveCore.IsDead)
                        ? new Vector2(ActiveCore.Position.X, ActiveCore.Position.Y)
                        : new Vector2(playerPos.X, playerPos.Y);
                    Vector2 mortDiff = targetPos - origin;
                    Vector2 mortDir = mortDiff.sqrMagnitude > 0.0001f ? mortDiff.normalized : Vector2.left;
                    _enemyProjManager.SpawnMortarShellProjectile(origin, mortDir, speed: 3.2f, damage: m.ContactDamage * 1.5f);
                }
                else if (m.Type == MonsterType.DarkKnight)
                {
                    float spd = monsterCfg != null ? monsterCfg.DarkKnight.ProjectileSpeed : 4.4f;
                    float dmg = monsterCfg != null ? monsterCfg.DarkKnight.ProjectileDamage : 20.0f;
                    _enemyProjManager.SpawnDarkSlashProjectile(origin, dir, speed: spd, damage: dmg);
                }
                else if (m.Type == MonsterType.Necromancer)
                {
                    _enemyProjManager.SpawnSoulOrbProjectile(origin, dir, speed: 3.2f, damage: 28f);
                }
                else if (m.Type == MonsterType.CinderWyvern)
                {
                    _enemyProjManager.SpawnBossFlameProjectile(origin, dir, speed: 4.5f, damage: m.ContactDamage);
                }
                else if (m.Type == MonsterType.RiftWeaver)
                {
                    float baseAng = Mathf.Atan2(dir.y, dir.x);
                    for (int s = -1; s <= 1; s++)
                    {
                        float a = baseAng + s * 0.24f;
                        _enemyProjManager.SpawnSoulOrbProjectile(origin, new Vector2(Mathf.Cos(a), Mathf.Sin(a)), speed: 4.2f, damage: m.ContactDamage * 0.85f);
                    }
                }
                else
                {
                    float spd = monsterCfg != null ? monsterCfg.Skeleton.ProjectileSpeed : 2.75f;
                    float dmg = monsterCfg != null ? monsterCfg.Skeleton.ProjectileDamage : m.ContactDamage * 0.8f;
                    _enemyProjManager.SpawnBoneProjectile(origin, dir, speed: spd, damage: dmg);
                }
            }
        }

        private void SyncActiveViews()
        {
            for (int i = _viewPool.ActiveCount - 1; i >= 0; i--)
            {
                var view = _viewPool[i];
                var entity = view.Entity;
                view.UpdateView();
                if (!view.gameObject.activeSelf)
                {
                    if (entity != null) _activeViewMap.Remove(entity.Id);
                    _viewPool.ReleaseAt(i);
                }
            }
        }

        private MonsterView GetOrCreateView(MonsterEntity entity)
        {
            if (entity == null) return null;

            var view = _viewPool.Acquire(CreateMonsterView);
            view.Bind(entity);
            _activeViewMap[entity.Id] = view;
            return view;
        }

        public void SpawnDimensionPortal(Vector3 pos)
        {
            var go = new GameObject("DimensionPortal");
            go.transform.position = pos;
            var portal = go.AddComponent<SideScroll.DimensionPortalView>();
            portal.Initialize(_playerView, () => SideScroll.SideScrollModeController.Instance?.EnterSideScrollMode());
        }

        public void TriggerSideScrollMode() => SideScroll.SideScrollModeController.Instance?.EnterSideScrollMode();

        public void EnsureViewForEntity(MonsterEntity entity)
        {
            if (entity != null) GetOrCreateView(entity);
        }

        public MonsterEntity SpawnSiegeMonster(MonsterType type, Vector2D pos)
        {
            return SpawnScaledMonster(type, pos, 1.0f, 1.0f);
        }

        public MonsterEntity SpawnScaledMonster(MonsterType type, Vector2D pos, float hpMultiplier, float damageMultiplier)
        {
            if (_domainSpawner == null) return null;
            var def = MonsterDefinition.GetDefinition(type);
            var monster = _domainSpawner.SpawnByDefinition(def, pos, hpMultiplier, damageMultiplier);
            EnsureViewForEntity(monster);
            return monster;
        }
    }
}
