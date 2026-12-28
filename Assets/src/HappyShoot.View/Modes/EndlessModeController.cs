using System;
using System.Collections.Generic;
using UnityEngine;
using HappyShoot.Domain.Achievements;
using HappyShoot.Domain.Background;
using HappyShoot.Domain.Combat;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.Gems;
using HappyShoot.Domain.LevelDesign;
using HappyShoot.Domain.Progression;
using HappyShoot.Domain.Save;
using HappyShoot.Domain.Session;
using HappyShoot.Domain.Spatial;
using HappyShoot.Domain.Stats;
using HappyShoot.Domain.Waves;
using HappyShoot.View.Background;
using HappyShoot.View.Flow;
using HappyShoot.View.Monsters;
using HappyShoot.View.Player;
using HappyShoot.View.Projectiles;
using HappyShoot.View.UI;

namespace HappyShoot.View.Modes
{
    /// <summary>
    /// IGameModeController orchestrator for Endless Survival Mode.
    /// Delegates wave/boss scaling and mixed Act 1~4 roster rolls to Domain EndlessModeSimulation,
    /// updates 0-GC EndlessHudView, and rotates biome themes via injected BackgroundManager (zero singletons).
    /// </summary>
    public sealed class EndlessModeController : MonoBehaviour, IGameModeController
    {
        private const int MaxConcurrentEndlessBosses = 2;

        private readonly EndlessModeSimulation _sim = new EndlessModeSimulation();
        private readonly EndlessMutatorSystem _mutatorSystem = new EndlessMutatorSystem();
        private readonly EndlessMutatorId[] _draftChoiceBuffer = new EndlessMutatorId[EndlessMutatorSystem.DraftChoiceCount];
        private readonly WavePressureBalancer _pressureBalancer = new WavePressureBalancer();
        private readonly Queue<MonsterType> _pendingBossQueue = new Queue<MonsterType>(4);
        private SquadFormationDirector _squadDirector;
        private EndlessMutatorDraftUiView _mutatorDraftView;
        private PlayerView _playerView;
        private MonsterSpawnerView _spawnerView;
        private GemManager _gemManager;
        private GameSessionEntity _gameSession;
        private UnifiedSaveManager _saveManager;
        private AchievementManager _achievementManager;
        private EndlessHudView _hudView;
        private BackgroundManager _backgroundManager;
        private EventBus _eventBus;
        private BossPatternDispatcher _bossDispatcher;
        private EnemyProjectileManagerView _enemyProjManager;
        private Action<MonsterEntity> _ensureViewAction;
        private GameAct _currentEndlessBiome = GameAct.Act1;

        public GamePlayMode ModeId => GamePlayMode.EndlessSurvival;
        public GameAct DefaultAct => GameAct.Act1;
        public bool IsModeActive => IsEndlessActive;
        public bool IsEndlessActive { get; private set; }
        public int CurrentWave => _sim.CurrentWave;
        public EndlessMutatorSystem MutatorSystem => _mutatorSystem;

        public void SetBackgroundManager(BackgroundManager backgroundManager) => _backgroundManager = backgroundManager;
        public void SetMutatorDraftView(EndlessMutatorDraftUiView draftView) => _mutatorDraftView = draftView;

        public void SetBossPatternDispatcher(BossPatternDispatcher dispatcher, EnemyProjectileManagerView enemyProjManager = null)
        {
            _bossDispatcher = dispatcher;
            if (enemyProjManager != null) _enemyProjManager = enemyProjManager;
        }

        public void Initialize(
            PlayerView playerView,
            MonsterSpawnerView spawnerView,
            GemManager gemManager,
            GameSessionEntity gameSession,
            UnifiedSaveManager saveManager,
            AchievementManager achievementManager,
            EndlessHudView hudView,
            EventBus eventBus,
            BackgroundManager backgroundManager = null)
        {
            _playerView = playerView;
            _spawnerView = spawnerView;
            _gemManager = gemManager;
            _gameSession = gameSession;
            _saveManager = saveManager;
            _achievementManager = achievementManager;
            _hudView = hudView;
            _eventBus = eventBus;
            _squadDirector = new SquadFormationDirector(eventBus: _eventBus);
            if (backgroundManager != null) _backgroundManager = backgroundManager;
            _ensureViewAction = EnsureView;

            _eventBus?.Subscribe<BossDiedEvent>(OnBossDied);
        }

        private void OnDestroy()
        {
            _eventBus?.Unsubscribe<BossDiedEvent>(OnBossDied);
        }

        public void Enter(in ModeTransitionContext ctx)
        {
            StartEndlessMode();
        }

        public void Exit()
        {
            StopEndlessMode();
        }

        public void ResetForNewRun()
        {
            StopEndlessMode();
            _sim.Reset();
            _mutatorSystem.Reset();
            _pressureBalancer.Reset();
            _squadDirector?.Reset();
            _pendingBossQueue.Clear();
            _currentEndlessBiome = GameAct.Act1;
        }

        public void StartEndlessMode()
        {
            if (IsEndlessActive) return;

            IsEndlessActive = true;
            _sim.Reset();
            _mutatorSystem.Reset();
            _pressureBalancer.Reset();
            _squadDirector?.Reset();
            _pendingBossQueue.Clear();
            _gameSession?.StartEndlessSurvival();
            if (_spawnerView != null)
            {
                _spawnerView.IsSpawningSuppressed = false;
                _spawnerView.ClearAllMonstersAndBosses();
            }
            _currentEndlessBiome = GameAct.Act1;
            _backgroundManager?.SetBiomeTheme(GameAct.Act1);

            _hudView?.Show();
            float best = _saveManager != null ? _saveManager.Data.EndlessBestTimeSeconds : 0f;
            _hudView?.UpdateDisplay(1, 1.0f, best);

            _eventBus?.Publish(new PlayBgmEvent(BgmTrackType.Act1Battle, 1.0f, 0.8f));
            _eventBus?.Publish(new BattleBannerEvent(
                "무한 생존 모드 개시!", "30초마다 웨이브 강화 · 60초마다 5대 보스 러시!", "skull", 3.0f, colorTheme: 2));
        }

        public void StopEndlessMode()
        {
            IsEndlessActive = false;
            _bossDispatcher?.ClearAll();
            _hudView?.Hide();
            _mutatorDraftView?.ResetAndHide();
        }

        private void OnBossDied(BossDiedEvent evt)
        {
            if (!IsEndlessActive || _gemManager == null) return;
            _gemManager.SpawnGemStone(evt.Position, GemType.Ruby);
            _gemManager.SpawnGemStone(evt.Position + new Vector2D(0.4f, 0.2f), GemType.Emerald);
            _gemManager.SpawnGemStone(evt.Position + new Vector2D(-0.4f, 0.2f), GemType.Amethyst);
            int extraGems = _mutatorSystem.Modifiers.BossBonusGems;
            for (int i = 0; i < extraGems; i++)
            {
                _gemManager.SpawnGemStone(evt.Position + new Vector2D(0f, 0.45f + i * 0.2f), (GemType)(i % 3));
            }
            _eventBus?.Publish(new BattleBannerEvent(
                "무한 보스 격파!", extraGems > 0 ? $"3색 보석 + 변이 보너스 보석 +{extraGems} 드랍!" : "보너스 3색 보석 드랍!", "trophy", 2.2f, colorTheme: 0));
        }

        public void Tick(float dt)
        {
            if (!IsEndlessActive || dt <= 0f) return;
            if (_playerView == null || _playerView.Entity == null || _playerView.Entity.IsDead) return;
            if (_gameSession != null && !_gameSession.IsPlaying) return;

            _pressureBalancer.Update(dt);
            var step = _sim.Update(dt);
            ref readonly var mut = ref _mutatorSystem.Modifiers;
            var mobScaling = MonsterScalingCalculator.GetEndlessScaling(_sim.CurrentWave, isBoss: false);
            float effectiveMobHp = mobScaling.HpMultiplier * mut.EnemyHpMult;
            float effectiveMobDmg = mobScaling.DamageMultiplier * mut.EnemyDamageMult;
            float best = _saveManager != null ? _saveManager.Data.EndlessBestTimeSeconds : 0f;
            _hudView?.UpdateDisplay(_sim.CurrentWave, effectiveMobHp, Mathf.Max(best, _sim.ElapsedTime));

            if (step.ShouldOfferMutatorDraft && _mutatorDraftView != null)
            {
                _mutatorSystem.RollDraftChoices(new Domain.Common.SeededRandomSource(_sim.CurrentWave * 97 + 13), _draftChoiceBuffer);
                _mutatorDraftView.ShowDraft(_sim.CurrentWave, _draftChoiceBuffer, picked =>
                {
                    _mutatorSystem.TrySelectMutator(picked);
                    _mutatorSystem.ApplyToPlayer(_playerView?.Entity);
                    ref readonly var def = ref EndlessMutatorSystem.GetDefinition(picked);
                    _eventBus?.Publish(new BattleBannerEvent(
                        $"무한 변이 활성: {def.TitleKo}!", $"{def.ChallengeKo} ↔ {def.RewardKo}", "portal", 2.6f, colorTheme: 2));
                });
            }

            if (step.WaveAdvanced)
            {
                _achievementManager?.EvaluateProgress(_gameSession, DamageMeterTracker.ActiveTracker);
                GameAct nextBiome = BiomeThemeCatalog.ResolveEndlessBiome(step.NewWave);
                if (nextBiome != _currentEndlessBiome)
                {
                    _currentEndlessBiome = nextBiome;
                    _backgroundManager?.SetBiomeTheme(nextBiome);
                    string themeName = BiomeThemeCatalog.GetProfile(nextBiome).ThemeNameKo;
                    _eventBus?.Publish(new BattleBannerEvent(
                        $"차원 전장 전환: {themeName}", $"무한 Wave {step.NewWave} — 적 강도 x{mobScaling.HpMultiplier:F1}", "portal", 2.4f, colorTheme: 2));
                }
                else if (step.NewWave % 2 == 0)
                {
                    _eventBus?.Publish(new BattleBannerEvent(
                        $"무한 Wave {step.NewWave} 돌입!", $"적 강도 x{mobScaling.HpMultiplier:F1} — 모든 막의 군단이 몰려옵니다!", "warning", 2.2f, colorTheme: 2));
                }
            }

            Vector2D playerPos = _playerView.Entity.Position;
            int activeBossCount = CountActiveBosses();
            if (step.ShouldSpawnMob && _spawnerView != null && _spawnerView.ActiveViewCount < 420)
            {
                int activeRanged = WavePressureBalancer.CountActiveRangedNonBoss(_spawnerView.DomainSpawner.ActiveMonsters);
                MonsterType finalType = WavePressureBalancer.SubstituteMeleeIfRangedCapped(
                    step.MobType, activeRanged, Math.Min(3, _sim.CurrentWave), activeBossCount > 0, MonsterType.Slime);
                Vector2 moveDir = _playerView.CurrentMoveDirection;
                float angle = _pressureBalancer.ComputeDirectionalSpawnAngle(
                    new Vector2D(moveDir.x, moveDir.y), UnityEngine.Random.value, UnityEngine.Random.value);
                Vector2D pos = playerPos + new Vector2D(Mathf.Cos(angle) * 16.5f, Mathf.Sin(angle) * 16.5f);
                _spawnerView.SpawnScaledMonster(finalType, pos, effectiveMobHp, effectiveMobDmg);
            }

            if (step.ShouldSpawnBoss)
            {
                _pendingBossQueue.Enqueue(step.BossType);
            }

            if (_pendingBossQueue.Count > 0 && _spawnerView != null && activeBossCount < MaxConcurrentEndlessBosses)
            {
                MonsterType nextBossType = _pendingBossQueue.Dequeue();
                var bossScaling = MonsterScalingCalculator.GetEndlessScaling(_sim.CurrentWave, isBoss: true);
                float angle = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
                Vector2D pos = playerPos + new Vector2D(Mathf.Cos(angle) * 12.0f, Mathf.Sin(angle) * 12.0f);
                var boss = _spawnerView.SpawnScaledMonster(nextBossType, pos, bossScaling.HpMultiplier, bossScaling.DamageMultiplier);
                if (boss != null && _bossDispatcher != null)
                {
                    var bindCtx = new BossPatternBindContext(
                        boss, _playerView, _enemyProjManager, _spawnerView.DomainSpawner, null, _eventBus, _ensureViewAction);
                    _bossDispatcher.TryBind(in bindCtx);
                }
                _eventBus?.Publish(new PlaySoundEvent(SoundEffectType.BossSpawn, 1.15f));
                _eventBus?.Publish(new PlayBgmEvent(BgmTrackType.BossBattle, 1.0f, 0.8f));
                _eventBus?.Publish(new BattleBannerEvent(
                    $"무한 보스 러시 #{_sim.BossesSpawned}!", "강력한 보스가 전장에 강림했습니다!", "skull", 2.6f, colorTheme: 1));
            }

            _bossDispatcher?.Tick(dt);
            if (_squadDirector != null && _spawnerView != null)
            {
                MonsterSquadSpawnHelper.TryTickAndSpawnSquad(
                    _squadDirector, _spawnerView, _currentEndlessBiome, Math.Min(3, _sim.CurrentWave),
                    dt, _sim.ElapsedTime, playerPos, _playerView.CurrentMoveDirection,
                    mobScaling.HpMultiplier, mobScaling.DamageMultiplier, MonsterType.Slime, intervalScale: 0.90f);
            }
        }

        private int CountActiveBosses()
        {
            if (_spawnerView?.DomainSpawner == null) return 0;
            var list = _spawnerView.DomainSpawner.ActiveMonsters;
            int count = 0;
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i].IsActive && !list[i].IsDead && list[i].IsBoss) count++;
            }
            return count;
        }

        private void EnsureView(MonsterEntity entity) => _spawnerView?.EnsureViewForEntity(entity);
    }
}
