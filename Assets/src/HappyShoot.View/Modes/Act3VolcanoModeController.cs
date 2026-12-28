using System;
using UnityEngine;
using HappyShoot.Domain.Combat;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.LevelDesign;
using HappyShoot.Domain.Session;
using HappyShoot.Domain.Spatial;
using HappyShoot.Domain.Waves;
using HappyShoot.View.Assets;
using HappyShoot.View.Effects;
using HappyShoot.View.Flow;
using HappyShoot.View.Monsters;
using HappyShoot.View.Player;
using HappyShoot.View.Projectiles;
using HappyShoot.View.UI;
using HappyShoot.View.UI.Core;
using HappyShoot.View.Utils;

namespace HappyShoot.View.Modes
{
    /// <summary>
    /// Dedicated IGameModeController for Act 3 (Volcanic Caldera).
    /// Delegates wave pacing & magma eruptions to Domain Act3VolcanoSimulation and
    /// Volcanic Lord Ignis patterns to unified BossPatternDispatcher (IgnisBossPatternController).
    /// </summary>
    public sealed class Act3VolcanoModeController : MonoBehaviour, IGameModeController
    {
        private sealed class MagmaPoolVisual
        {
            public GameObject Root;
            public SpriteRenderer Sr;
            public Vector2D Position;
            public float Radius;
            public float TelegraphRemaining;
            public float PoolRemaining;
        }

        private readonly Act3VolcanoSimulation _sim = new Act3VolcanoSimulation();
        private readonly WavePressureBalancer _pressureBalancer = new WavePressureBalancer();
        private readonly PooledActiveList<MagmaPoolVisual> _magmaPools = new PooledActiveList<MagmaPoolVisual>(16);
        private SquadFormationDirector _squadDirector;

        private IgnisBossPatternController _ignisPatternCtrl;
        private MidBossPatternController _colossusPatternCtrl;
        private BossPatternDispatcher _bossDispatcher;
        private Action<Vector2D, float> _spawnMagmaPoolAction;

        private PlayerView _playerView;
        private MonsterSpawnerView _spawnerView;
        private EnemyProjectileManagerView _enemyProjManager;
        private StageVictoryUiView _victoryUiView;
        private GameSessionEntity _gameSession;
        private EventBus _eventBus;
        private Sprite _circleSprite;

        private MonsterEntity _activeMidBoss;
        private MonsterEntity _activeBoss;

        public GamePlayMode ModeId => GamePlayMode.Act3Volcano;
        public GameAct DefaultAct => GameAct.Act3;
        public bool IsModeActive { get; private set; }

        public void SetBossPatternDispatcher(BossPatternDispatcher dispatcher)
        {
            _bossDispatcher = dispatcher ?? new BossPatternDispatcher();
            _ignisPatternCtrl ??= new IgnisBossPatternController(_sim);
            _colossusPatternCtrl ??= new MidBossPatternController(BossVariantId.MagmaColossus);
            _bossDispatcher.Register(_ignisPatternCtrl);
            _bossDispatcher.Register(_colossusPatternCtrl);
        }

        public void Initialize(
            PlayerView playerView,
            MonsterSpawnerView spawnerView,
            EnemyProjectileManagerView enemyProjManager,
            StageVictoryUiView victoryUiView,
            GameSessionEntity gameSession,
            EventBus eventBus,
            BossPatternDispatcher bossDispatcher = null)
        {
            _playerView = playerView;
            _spawnerView = spawnerView;
            _enemyProjManager = enemyProjManager;
            _victoryUiView = victoryUiView;
            _gameSession = gameSession;
            _eventBus = eventBus;
            _squadDirector = new SquadFormationDirector(eventBus: _eventBus);
            _circleSprite = SpriteHelper.GetOrCreateWarningCircleSprite(64);
            _spawnMagmaPoolAction = SpawnMagmaPool;

            SetBossPatternDispatcher(bossDispatcher ?? _bossDispatcher);

            _magmaPools.Prewarm(12, CreateMagmaPoolVisual);
            _eventBus?.Subscribe<BossDiedEvent>(OnBossDied);
        }

        private void OnDestroy()
        {
            _eventBus?.Unsubscribe<BossDiedEvent>(OnBossDied);
        }

        public void Enter(in ModeTransitionContext ctx)
        {
            ResetForNewRun();
            IsModeActive = true;
            if (_spawnerView != null) _spawnerView.IsSpawningSuppressed = false;
            ScreenTransitionView.Instance?.PlayRevealFadeIn(0.38f, new Color(0.18f, 0.05f, 0.02f, 0.92f));

            _eventBus?.Publish(new PlayBgmEvent(BgmTrackType.Act3Volcano, 1.0f, 0.9f));
            _eventBus?.Publish(new BattleBannerEvent(
                "Act 3: 화산 심연 진입!", "용암 분출로 적에게 화상을 유도해 원소 반응을 터뜨리세요!", "fire", 3.2f, colorTheme: 1));
        }

        public void Tick(float dt)
        {
            if (!IsModeActive || dt <= 0f) return;
            if (_playerView == null || _playerView.Entity == null || _playerView.Entity.IsDead) return;
            if (_gameSession != null && !_gameSession.IsPlaying) return;

            Vector2D playerPos = _playerView.Entity.Position;
            _pressureBalancer.Update(dt);
            var step = _sim.Update(dt);

            if (step.PhaseAdvanced)
            {
                _eventBus?.Publish(new BattleBannerEvent(
                    $"Act 3 — Phase {step.CurrentWave} 돌입!",
                    step.CurrentWave == 2 ? "화산 심층 진입 — 곧 중간보스가 출현합니다!" : "최종 분화구 돌입 — 화산 군주 이그니스가 깨어납니다!",
                    "fire", 2.6f, colorTheme: 1));
            }

            if (step.ShouldSpawnMob && _spawnerView != null && _spawnerView.ActiveViewCount < 320)
            {
                int activeRanged = WavePressureBalancer.CountActiveRangedNonBoss(_spawnerView.DomainSpawner.ActiveMonsters);
                MonsterType finalType = WavePressureBalancer.SubstituteMeleeIfRangedCapped(
                    step.MobType, activeRanged, step.CurrentWave, _spawnerView.HasActiveBoss, MonsterType.MagmaSlime);
                Vector2 moveDir = _playerView.CurrentMoveDirection;
                float a = _pressureBalancer.ComputeDirectionalSpawnAngle(
                    new Vector2D(moveDir.x, moveDir.y), UnityEngine.Random.value, UnityEngine.Random.value);
                var scaling = MonsterScalingCalculator.GetCampaignScaling(
                    GameAct.Act3, _spawnerView.LevelSystem, _sim.ElapsedTime, isBoss: false);
                _spawnerView.SpawnScaledMonster(
                    finalType, playerPos + new Vector2D(Mathf.Cos(a) * 16f, Mathf.Sin(a) * 16f),
                    scaling.HpMultiplier, scaling.DamageMultiplier);
            }

            if (step.ShouldTriggerEruption)
            {
                _eventBus?.Publish(new BattleBannerEvent("화산 지진 분출!", "용암 지대를 회피하고 몬스터를 유인하세요!", "fire", 2.0f, colorTheme: 1));
                for (int i = 0; i < step.EruptionZoneCount; i++)
                {
                    Vector2D zonePos = playerPos + new Vector2D(UnityEngine.Random.Range(-7.5f, 7.5f), UnityEngine.Random.Range(-5.5f, 5.5f));
                    SpawnMagmaPool(zonePos, 2.5f);
                }
            }

            if (step.ShouldSpawnMidBoss && _spawnerView != null)
            {
                Vector2D midPos = playerPos + new Vector2D(0f, 10.0f);
                var midScaling = MonsterScalingCalculator.GetCampaignScaling(
                    GameAct.Act3, _spawnerView.LevelSystem, _sim.ElapsedTime, isBoss: true);
                _activeMidBoss = _spawnerView.SpawnBossVariant(
                    BossVariantId.MagmaColossus, midPos, midScaling.HpMultiplier, midScaling.DamageMultiplier);
                var midCtx = new BossPatternBindContext(
                    _activeMidBoss, _playerView, _enemyProjManager, _spawnerView.DomainSpawner,
                    null, _eventBus, onSpawnMagmaPool: _spawnMagmaPoolAction);
                _bossDispatcher?.TryBind(in midCtx);

                _eventBus?.Publish(new PlaySoundEvent(SoundEffectType.BossRoar, 1.15f));
                _eventBus?.Publish(new BattleBannerEvent(
                    "중간보스 출현: 마그마 콜로서스!", "격파 시 화산 보물 상자와 보너스 보석을 획득합니다!", "fire", 2.8f, colorTheme: 1));
            }

            if (step.ShouldSpawnBoss && _spawnerView != null)
            {
                Vector2D bossPos = playerPos + new Vector2D(0f, 10.5f);
                var bossScaling = MonsterScalingCalculator.GetCampaignScaling(
                    GameAct.Act3, _spawnerView.LevelSystem, _sim.ElapsedTime, isBoss: true);
                _activeBoss = _spawnerView.SpawnScaledMonster(
                    MonsterType.BossIgnisLord, bossPos, bossScaling.HpMultiplier, bossScaling.DamageMultiplier);
                var bindCtx = new BossPatternBindContext(
                    _activeBoss, _playerView, _enemyProjManager, _spawnerView.DomainSpawner,
                    null, _eventBus, onSpawnMagmaPool: _spawnMagmaPoolAction);
                _bossDispatcher?.TryBind(in bindCtx);

                _eventBus?.Publish(new PlaySoundEvent(SoundEffectType.BossRoar, 1.25f));
                _eventBus?.Publish(new PlayBgmEvent(BgmTrackType.BossBattle, 1.0f, 0.8f));
                _eventBus?.Publish(new BattleBannerEvent("보스 출현: 화산 군주 이그니스!", "작열하는 용암 군주를 격파하세요!", "fire", 2.8f, colorTheme: 1));
            }

            _bossDispatcher?.Tick(dt);
            if (_squadDirector != null && _spawnerView != null)
            {
                var sqScaling = MonsterScalingCalculator.GetCampaignScaling(
                    GameAct.Act3, _spawnerView.LevelSystem, _sim.ElapsedTime, isBoss: false);
                MonsterSquadSpawnHelper.TryTickAndSpawnSquad(
                    _squadDirector, _spawnerView, GameAct.Act3, step.CurrentWave,
                    dt, _sim.ElapsedTime, playerPos, _playerView.CurrentMoveDirection,
                    sqScaling.HpMultiplier, sqScaling.DamageMultiplier, MonsterType.MagmaSlime);
            }
            UpdateMagmaPools(dt);
        }

        public void Exit()
        {
            IsModeActive = false;
            ClearVisuals();
        }

        public void ResetForNewRun()
        {
            IsModeActive = false;
            _sim.Reset();
            _pressureBalancer.Reset();
            _squadDirector?.Reset();
            ClearVisuals();
        }

        private void ClearVisuals()
        {
            _activeMidBoss = null;
            _activeBoss = null;
            _bossDispatcher?.ClearAll();
            _magmaPools.ReleaseAll(p => { if (p.Root != null) p.Root.SetActive(false); });
        }

        private void OnBossDied(BossDiedEvent evt)
        {
            if (!IsModeActive) return;
            if (_activeMidBoss != null && evt.BossId == _activeMidBoss.Id)
            {
                _activeMidBoss = null;
                _eventBus?.Publish(new BattleBannerEvent(
                    "마그마 콜로서스 격파!", "화산 보물 상자 드랍 — 최종 보스 이그니스에 대비하세요!", "star", 2.6f, colorTheme: 4));
                return;
            }
            if (_activeBoss == null || evt.BossId != _activeBoss.Id) return;
            Exit();
            _spawnerView?.ClearAllMonstersAndBosses();
            _victoryUiView?.ShowVictoryPopup();
        }

        private MagmaPoolVisual CreateMagmaPoolVisual(int idx)
        {
            var go = new GameObject($"Act3MagmaPool_{idx}");
            go.transform.SetParent(transform, false);
            var sr = go.AddComponent<SpriteRenderer>();
            Sprite customMagma = BattleVfxArtCatalog.MagmaPoolSurface;
            sr.sprite = customMagma != null ? customMagma : _circleSprite;
            SortingLayerHelper.ApplyLayer(sr, SortingLayerHelper.GroundDecalId, 18);
            go.SetActive(false);
            return new MagmaPoolVisual { Root = go, Sr = sr };
        }

        private void SpawnMagmaPool(Vector2D pos, float radius)
        {
            var pool = _magmaPools.Acquire(CreateMagmaPoolVisual, recycleOldestWhenFull: true);
            if (pool == null) return;
            pool.Position = pos;
            pool.Radius = radius;
            pool.TelegraphRemaining = 1.4f;
            pool.PoolRemaining = 3.0f;
            pool.Root.transform.position = new Vector3(pos.X, pos.Y, 0f);
            pool.Root.transform.localScale = new Vector3(radius * 2f, radius * 2f, 1f);
            bool hasCustomMagma = BattleVfxArtCatalog.MagmaPoolSurface != null;
            pool.Sr.color = hasCustomMagma ? new Color(1.0f, 0.94f, 0.88f, 0.88f) : new Color(1.0f, 0.36f, 0.08f, 0.42f);
            pool.Root.SetActive(false);

            AttackTelegraphManagerView.Instance?.SpawnCircleTelegraph(
                new Vector2(pos.X, pos.Y), radius, 1.4f, new Color(1.0f, 0.35f, 0.10f, 0.85f));
        }

        private void UpdateMagmaPools(float dt)
        {
            for (int i = _magmaPools.ActiveCount - 1; i >= 0; i--)
            {
                var p = _magmaPools[i];
                if (p.TelegraphRemaining > 0f)
                {
                    p.TelegraphRemaining -= dt;
                    if (p.TelegraphRemaining <= 0f) p.Root.SetActive(true);
                    continue;
                }

                p.PoolRemaining -= dt;
                Act3VolcanoSimulation.ResolveMagmaPoolTick(p.Position, p.Radius, dt, _playerView?.Entity, _spawnerView?.MonsterGrid);
                if (p.PoolRemaining <= 0f)
                {
                    p.Root.SetActive(false);
                    _magmaPools.ReleaseAt(i);
                }
            }
        }
    }
}
