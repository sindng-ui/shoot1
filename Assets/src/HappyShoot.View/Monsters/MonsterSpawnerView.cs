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
        private Camera _mainCam;
        private System.Func<int, MonsterView> _createMonsterViewFactory;
        private System.Action<MonsterEntity> _ensureViewAction;
        private readonly float[] _cachedVisualScales = new float[32];
        private Domain.Entities.MonsterTuningConfigData _lastScaleConfig;
        private float _scaleCacheRefreshTimer;
        private int _lastVisibleCount;

        public MonsterSpawner DomainSpawner => EnsureDomainSpawner();
        public SpatialGrid2D<MonsterEntity> MonsterGrid => _monsterGrid;
        public int ActiveViewCount => _viewPool.ActiveCount;
        public bool IsSpawningSuppressed { get; set; }
        public bool HasActiveBoss => _domainSpawner != null && HasLiveBossInSpawner();
        public ArcaneCoreEntity ActiveCore => _domainSpawner?.ActiveCore;

        private bool HasLiveBossInSpawner()
        {
            var list = _domainSpawner.ActiveMonsters;
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i].IsActive && !list[i].IsDead && list[i].IsBoss) return true;
            }
            return false;
        }

        public MonsterEntity SpawnAffixElite(Vector2D spawnPos, Domain.LevelDesign.EliteAffixType affix, bool isCursedPact = false)
        {
            var cfg = Config.SkillConfigRepository.Instance.GetConfig()?.Monsters;
            var def = MonsterDefinition.FromConfig(_elapsedTime < 90f ? MonsterType.Skeleton : MonsterType.DarkKnight, cfg);
            float hpScale = MonsterScalingCalculator.GetExpGrowthHpScale(_levelSystem, _elapsedTime);
            var m = EnsureDomainSpawner().SpawnByDefinition(def, spawnPos, hpScale, MonsterScalingCalculator.AscensionDamageMultiplier);
            m.ApplyEliteAffix(affix, isCursedPact);
            GetOrCreateView(m);
            return m;
        }

        public MonsterEntity SpawnTreasureGoblin(Vector2D spawnPos)
        {
            float hpScale = MonsterScalingCalculator.GetExpGrowthHpScale(_levelSystem, _elapsedTime);
            var m = EnsureDomainSpawner().SpawnMonster("황금 고블린", 240f * hpScale, 4.1f, 0f, 35, 320, spawnPos, MonsterType.Slime);
            m.ConfigureAsTreasureGoblin(240f * hpScale, 4.1f, 320);
            GetOrCreateView(m);
            return m;
        }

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
            ClearAllMonstersAndBosses();
            _phaseCtrl.JumpToPhase(phaseNumber);
            _bossCoordinator.ResetForPhase(phaseNumber);
            _elapsedTime = phaseNumber switch { 2 => 65f, 3 => 120f, _ => 0f };
        }

        public void ClearAllMonstersAndBosses()
        {
            _domainSpawner?.DespawnAll();
            _activeViewMap.Clear();
            _viewPool.ReleaseAll(v => { if (v != null) v.gameObject.SetActive(false); });
            _bossCoordinator.ResetAll();
            _lichPatternCtrl?.Clear();
            _laserManager?.ClearBoss();
            _hazardManager?.ClearBoss();
        }

        private MonsterSpawner EnsureDomainSpawner()
        {
            if (_monsterGrid == null)
            {
                _monsterGrid = new SpatialGrid2D<MonsterEntity>(cellSize: 3.5f);
            }
            if (_domainSpawner == null)
            {
                _domainSpawner = new MonsterSpawner(_monsterGrid, _eventBus, initialPoolSize: MaxPoolCapacity);
            }
            return _domainSpawner;
        }

        private void Awake()
        {
            _createMonsterViewFactory = CreateMonsterView;
            _ensureViewAction = EnsureViewForEntity;
            _monsterGrid = new SpatialGrid2D<MonsterEntity>(cellSize: 3.5f);
            _viewPool.Prewarm(MaxPoolCapacity, _createMonsterViewFactory);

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
            MonsterTrainingDummyHelper.SpawnTrainingDummies(center, count, EnsureDomainSpawner(), ClearAllMonstersAndBosses, GetOrCreateView);
        }

        public void SpawnBatDummies(Vector2D center, int batCount = 10)
        {
            MonsterTrainingDummyHelper.SpawnBatDummies(center, batCount, EnsureDomainSpawner(), GetOrCreateView);
        }

        public void SpawnStaticHubDummy(Vector2D position, Sprite customSprite = null)
        {
            var monster = EnsureDomainSpawner().SpawnMonster("훈련 허수아비", 999999f, 0f, 0f, 1, 0, position, MonsterType.Golem);
            var view = GetOrCreateView(monster);
            if (customSprite != null && view != null)
            {
                view.SetCustomSpriteOverride(customSprite, customBaseScale: 1.0f);
            }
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
            else
            {
                EnsureDomainSpawner();
            }
        }

        private void OnMonsterDamaged(MonsterDamagedEvent evt)
        {
            if (_activeViewMap.TryGetValue(evt.MonsterId, out var view) && view != null && view.gameObject.activeSelf)
                view.OnHitFeedback(evt);
        }

        private void OnBossDied(BossDiedEvent evt)
        {
            bool allowAct1Progression = !IsSideScrollActive() && !IsCustomSpawningModeActive();
            _bossCoordinator.HandleBossDied(
                evt, allowAct1Progression, _phaseCtrl, _skillTreeManager, _victoryUiView, _playerView,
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
                    _elapsedTime, playerPos, _phaseCtrl, EnsureDomainSpawner(), _levelSystem, _playerView,
                    _enemyProjManager, _laserManager, _hazardManager, _lichPatternCtrl, _ensureViewAction);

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

                    float hpScale = MonsterScalingCalculator.GetExpGrowthHpScale(_levelSystem, _elapsedTime);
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
                else if (m.Affix == Domain.LevelDesign.EliteAffixType.Barrage)
                {
                    float baseAng = Mathf.Atan2(dir.y, dir.x);
                    for (int s = -1; s <= 1; s++)
                    {
                        float a = baseAng + s * 0.28f;
                        _enemyProjManager.SpawnSoulOrbProjectile(origin, new Vector2(Mathf.Cos(a), Mathf.Sin(a)), speed: 3.8f, damage: Mathf.Max(14f, m.ContactDamage * 0.75f));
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
            float dt = Time.deltaTime;
            float udt = Time.unscaledDeltaTime;
            var monsterCfg = Config.SkillConfigRepository.Instance?.GetConfig()?.Monsters;
            RefreshVisualScaleCacheIfNeeded(monsterCfg, udt);

            bool hasBounds = false;
            float minX = 0f, maxX = 0f, minY = 0f, maxY = 0f;
            if (_mainCam == null) _mainCam = Camera.main;
            if (_mainCam != null && _mainCam.orthographic)
            {
                float halfH = _mainCam.orthographicSize + 3.0f;
                float halfW = (_mainCam.orthographicSize * _mainCam.aspect) + 3.0f;
                Vector3 camPos = _mainCam.transform.position;
                minX = camPos.x - halfW;
                maxX = camPos.x + halfW;
                minY = camPos.y - halfH;
                maxY = camPos.y + halfH;
                hasBounds = true;
            }

            int lodThreshold = Domain.Settings.GameSettings.PerformancePreset == 0 ? 60 : 120;
            bool crowdLod = _lastVisibleCount >= lodThreshold;
            MonsterMotionChoreographer.IsCrowdLodActive = crowdLod;
            int frameParity = Time.frameCount;
            int visibleCount = 0;

            for (int i = _viewPool.ActiveCount - 1; i >= 0; i--)
            {
                var view = _viewPool[i];
                var entity = view.Entity;
                bool visible = !hasBounds || entity == null || entity.IsBoss ||
                    (entity.Position.X >= minX && entity.Position.X <= maxX &&
                     entity.Position.Y >= minY && entity.Position.Y <= maxY);
                if (visible) visibleCount++;

                float visualScale = 1.0f;
                if (entity != null)
                {
                    int typeIdx = (int)entity.Type;
                    if (typeIdx >= 0 && typeIdx < _cachedVisualScales.Length)
                        visualScale = _cachedVisualScales[typeIdx];
                    else if (monsterCfg != null)
                        visualScale = monsterCfg.GetVisualScale(entity.Type);
                }

                bool simplifyAnim = crowdLod && entity != null && !entity.IsBoss && (((entity.Id + frameParity) & 1) != 0);
                view.UpdateView(visible, dt, udt, visualScale, simplifyAnim);
                if (!view.gameObject.activeSelf)
                {
                    if (entity != null) _activeViewMap.Remove(entity.Id);
                    _viewPool.ReleaseAt(i);
                }
            }

            _lastVisibleCount = visibleCount;
        }

        private void RefreshVisualScaleCacheIfNeeded(Domain.Entities.MonsterTuningConfigData monsterCfg, float udt)
        {
            _scaleCacheRefreshTimer -= udt;
            if (ReferenceEquals(_lastScaleConfig, monsterCfg) && _scaleCacheRefreshTimer > 0f) return;

            _lastScaleConfig = monsterCfg;
            _scaleCacheRefreshTimer = 0.5f;
            for (int i = 0; i < _cachedVisualScales.Length; i++)
            {
                _cachedVisualScales[i] = monsterCfg != null ? monsterCfg.GetVisualScale((MonsterType)i) : 1.0f;
            }
        }

        private MonsterView GetOrCreateView(MonsterEntity entity)
        {
            if (entity == null) return null;

            var view = _viewPool.Acquire(_createMonsterViewFactory);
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
