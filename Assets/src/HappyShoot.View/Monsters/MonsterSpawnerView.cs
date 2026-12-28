using System;
using System.Collections.Generic;
using UnityEngine;
using HappyShoot.Domain.Combat;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.Leveling;
using HappyShoot.Domain.Session;
using HappyShoot.Domain.Spatial;
using HappyShoot.View.Player;
using HappyShoot.View.Projectiles;
using HappyShoot.View.Utils;

namespace HappyShoot.View.Monsters
{
    /// <summary>
    /// Pure presentation &amp; pool coordinator synchronizing Domain MonsterSpawner with an O(1)
    /// 1,200-slot PooledActiveList&lt;MonsterView&gt; and SpatialGrid2D.
    /// All Act 1 wave/boss/portal progression lives in Act1SurvivalModeController (IGameModeController).
    /// Strictly 0-GC in Update/SyncActiveViews and zero mode singleton dependencies.
    /// </summary>
    public class MonsterSpawnerView : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private PlayerView _playerView;

        public const int MaxPoolCapacity = 1200;

        private MonsterSpawner _domainSpawner;
        private SpatialGrid2D<MonsterEntity> _monsterGrid;
        private readonly PooledActiveList<MonsterView> _viewPool = new PooledActiveList<MonsterView>(MaxPoolCapacity);
        private readonly Dictionary<int, MonsterView> _activeViewMap = new Dictionary<int, MonsterView>(MaxPoolCapacity);

        private LevelSystem _levelSystem;
        private GameSessionEntity _gameSession;
        private EventBus _eventBus;
        private EnemyProjectileManagerView _enemyProjManager;
        private MonsterTacticalHazardView _tacticalHazardView;

        private Camera _mainCam;
        private Func<int, MonsterView> _createMonsterViewFactory;
        private readonly float[] _cachedVisualScales = new float[32];
        private MonsterTuningConfigData _lastScaleConfig;
        private float _scaleCacheRefreshTimer;
        private int _lastVisibleCount;

        public MonsterSpawner DomainSpawner => EnsureDomainSpawner();
        public SpatialGrid2D<MonsterEntity> MonsterGrid => _monsterGrid;
        public LevelSystem LevelSystem => _levelSystem;
        public int ActiveViewCount => _viewPool.ActiveCount;
        public bool IsSpawningSuppressed { get; set; }
        public float CurrentWaveElapsedTime { get; set; }
        public bool HasActiveBoss => _domainSpawner != null && HasLiveBossInSpawner();
        public ArcaneCoreEntity ActiveCore => _domainSpawner?.ActiveCore;
        public MonsterTacticalHazardView TacticalHazardView => _tacticalHazardView;

        public event Action OnMonstersCleared;

        private bool HasLiveBossInSpawner()
        {
            var list = _domainSpawner.ActiveMonsters;
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i].IsActive && !list[i].IsDead && list[i].IsBoss) return true;
            }
            return false;
        }

        public void SetGameSession(GameSessionEntity session) => _gameSession = session;

        public void SetActiveCore(ArcaneCoreEntity core)
        {
            if (_domainSpawner != null) _domainSpawner.ActiveCore = core;
            _enemyProjManager?.SetActiveCore(core);
        }

        public void SetEnemyProjectileManager(EnemyProjectileManagerView mgr) => _enemyProjManager = mgr;
        public void SetLevelSystem(LevelSystem levelSystem) => _levelSystem = levelSystem;

        public void ClearAllMonstersAndBosses()
        {
            _domainSpawner?.DespawnAll();
            _tacticalHazardView?.HideAll();
            _activeViewMap.Clear();
            _viewPool.ReleaseAll(v => { if (v != null) v.gameObject.SetActive(false); });
            OnMonstersCleared?.Invoke();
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
                _domainSpawner.OnSubordinateSpawned += EnsureViewForEntity;
            }
            return _domainSpawner;
        }

        private void EnsureTacticalHazardView()
        {
            if (_tacticalHazardView != null)
            {
                _tacticalHazardView.BindEventBus(_eventBus);
                return;
            }
            var go = new GameObject("MonsterTacticalHazardView");
            go.transform.SetParent(transform, false);
            _tacticalHazardView = go.AddComponent<MonsterTacticalHazardView>();
            _tacticalHazardView.Initialize(_eventBus);
        }

        private void Awake()
        {
            _createMonsterViewFactory = CreateMonsterView;
            _monsterGrid = new SpatialGrid2D<MonsterEntity>(cellSize: 3.5f);
            _viewPool.Prewarm(MaxPoolCapacity, _createMonsterViewFactory);
        }

        private void OnDestroy()
        {
            if (_domainSpawner != null)
            {
                _domainSpawner.OnSubordinateSpawned -= EnsureViewForEntity;
            }
            if (_eventBus != null)
            {
                _eventBus.Unsubscribe<MonsterDamagedEvent>(OnMonsterDamaged);
                _eventBus.Unsubscribe<MonsterDeathShardBurstEvent>(OnDeathShardBurst);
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

        public void Initialize(PlayerView playerView, LevelSystem levelSystem = null)
        {
            _playerView = playerView;
            _levelSystem = levelSystem;
            if (playerView != null && playerView.EventBus != null)
            {
                _eventBus = playerView.EventBus;
                if (_domainSpawner != null) _domainSpawner.OnSubordinateSpawned -= EnsureViewForEntity;
                _domainSpawner = new MonsterSpawner(_monsterGrid, _eventBus, initialPoolSize: MaxPoolCapacity);
                _domainSpawner.OnSubordinateSpawned += EnsureViewForEntity;
                _eventBus.Subscribe<MonsterDamagedEvent>(OnMonsterDamaged);
                _eventBus.Subscribe<MonsterDeathShardBurstEvent>(OnDeathShardBurst);
            }
            else
            {
                EnsureDomainSpawner();
            }
            EnsureTacticalHazardView();
        }

        private void OnDeathShardBurst(MonsterDeathShardBurstEvent evt)
        {
            MonsterRangedDispatchHelper.FireDeathShardBurst(_enemyProjManager, in evt);
        }

        private void OnMonsterDamaged(MonsterDamagedEvent evt)
        {
            if (_activeViewMap.TryGetValue(evt.MonsterId, out var view) && view != null && view.gameObject.activeSelf)
            {
                view.OnHitFeedback(evt);
            }
        }

        private void Update()
        {
            if (_playerView == null || _playerView.Entity == null || _playerView.Entity.IsDead) return;

            float dt = Time.deltaTime;
            var spawner = EnsureDomainSpawner();
            spawner.Update(_playerView.Entity, dt);

            if (!IsSpawningSuppressed)
            {
                var monsterCfg = Config.SkillConfigRepository.Instance.GetConfig()?.Monsters;
                MonsterRangedDispatchHelper.DispatchPendingAttacks(
                    spawner, _playerView.Entity.Position, ActiveCore, _enemyProjManager, monsterCfg);
            }

            _tacticalHazardView?.SyncFromSimulation(spawner.HazardZones, dt);
            SyncActiveViews();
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

        private void RefreshVisualScaleCacheIfNeeded(MonsterTuningConfigData monsterCfg, float udt)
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
            if (_createMonsterViewFactory == null) _createMonsterViewFactory = CreateMonsterView;

            var view = _viewPool.Acquire(_createMonsterViewFactory);
            view.Bind(entity);
            _activeViewMap[entity.Id] = view;
            return view;
        }

        public void EnsureViewForEntity(MonsterEntity entity)
        {
            if (entity != null) GetOrCreateView(entity);
        }

        public MonsterEntity SpawnDefinitionAroundPlayer(
            Vector2D playerPos,
            float spawnRadius,
            float spawnAngle,
            MonsterDefinition archetype,
            float hpMultiplier = 1.0f)
        {
            var monster = EnsureDomainSpawner().SpawnDefinitionAroundPlayer(
                playerPos, spawnRadius, spawnAngle, archetype, hpMultiplier: hpMultiplier);
            GetOrCreateView(monster);
            return monster;
        }

        public MonsterEntity SpawnAffixElite(
            Vector2D spawnPos,
            Domain.LevelDesign.EliteAffixType affix,
            bool isCursedPact = false,
            Domain.LevelDesign.EliteAffixType secondaryAffix = Domain.LevelDesign.EliteAffixType.None)
        {
            float elapsed = CurrentWaveElapsedTime > 0f ? CurrentWaveElapsedTime : (_gameSession != null ? _gameSession.ElapsedTime : 0f);
            var cfg = Config.SkillConfigRepository.Instance.GetConfig()?.Monsters;
            var def = MonsterDefinition.FromConfig(elapsed < 90f ? MonsterType.Skeleton : MonsterType.DarkKnight, cfg);
            float hpScale = MonsterScalingCalculator.GetExpGrowthHpScale(_levelSystem, elapsed);
            var m = EnsureDomainSpawner().SpawnByDefinition(def, spawnPos, hpScale, MonsterScalingCalculator.AscensionDamageMultiplier);
            m.ApplyEliteAffix(affix, isCursedPact);
            if (secondaryAffix != Domain.LevelDesign.EliteAffixType.None)
            {
                m.ApplySecondaryEliteAffix(secondaryAffix);
            }
            GetOrCreateView(m);
            return m;
        }

        public MonsterEntity SpawnTreasureGoblin(Vector2D spawnPos)
        {
            float elapsed = CurrentWaveElapsedTime > 0f ? CurrentWaveElapsedTime : (_gameSession != null ? _gameSession.ElapsedTime : 0f);
            float hpScale = MonsterScalingCalculator.GetExpGrowthHpScale(_levelSystem, elapsed);
            var m = EnsureDomainSpawner().SpawnMonster("황금 고블린", 240f * hpScale, 4.1f, 0f, 35, 320, spawnPos, MonsterType.Slime);
            m.ConfigureAsTreasureGoblin(240f * hpScale, 4.1f, 320);
            GetOrCreateView(m);
            return m;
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

        public MonsterEntity SpawnSiegeMonster(MonsterType type, Vector2D pos, float elapsedSeconds = 0f)
        {
            bool isBoss = MonsterArchetypeCatalog.Get(type).IsBoss;
            var scaling = MonsterScalingCalculator.GetCampaignScaling(GameAct.Act2, _levelSystem, elapsedSeconds, isBoss);
            return SpawnScaledMonster(type, pos, scaling.HpMultiplier, scaling.DamageMultiplier);
        }

        public MonsterEntity SpawnScaledMonster(MonsterType type, Vector2D pos, float hpMultiplier, float damageMultiplier)
        {
            var monsterCfg = Config.SkillConfigRepository.Instance?.GetConfig()?.Monsters;
            var def = MonsterDefinition.FromConfig(type, monsterCfg);
            var monster = EnsureDomainSpawner().SpawnByDefinition(def, pos, hpMultiplier, damageMultiplier);
            EnsureViewForEntity(monster);
            return monster;
        }

        public MonsterEntity SpawnBossVariant(BossVariantId variantId, Vector2D pos, float hpMultiplier, float damageMultiplier)
        {
            var monster = EnsureDomainSpawner().SpawnBossVariant(variantId, pos, hpMultiplier, damageMultiplier);
            EnsureViewForEntity(monster);
            return monster;
        }
    }
}
