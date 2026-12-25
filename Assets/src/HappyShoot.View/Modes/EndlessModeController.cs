using UnityEngine;
using HappyShoot.Domain.Achievements;
using HappyShoot.Domain.Background;
using HappyShoot.Domain.Combat;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.Gems;
using HappyShoot.Domain.Progression;
using HappyShoot.Domain.Save;
using HappyShoot.Domain.Session;
using HappyShoot.Domain.Spatial;
using HappyShoot.Domain.Stats;
using HappyShoot.View.Background;
using HappyShoot.View.Monsters;
using HappyShoot.View.Player;
using HappyShoot.View.UI;

namespace HappyShoot.View.Modes
{
    /// <summary>
    /// Presentation orchestrator for Endless Survival Mode.
    /// Delegates wave/boss scaling and mixed Act 1~4 roster rolls to Domain EndlessModeSimulation,
    /// updates 0-GC EndlessHudView, and awards bonus gems on 60s boss rushes.
    /// </summary>
    public sealed class EndlessModeController : MonoBehaviour
    {
        public static EndlessModeController Instance { get; private set; }

        private readonly EndlessModeSimulation _sim = new EndlessModeSimulation();
        private PlayerView _playerView;
        private MonsterSpawnerView _spawnerView;
        private GemManager _gemManager;
        private GameSessionEntity _gameSession;
        private UnifiedSaveManager _saveManager;
        private AchievementManager _achievementManager;
        private EndlessHudView _hudView;
        private EventBus _eventBus;
        private GameAct _currentEndlessBiome = GameAct.Act1;

        public bool IsEndlessActive { get; private set; }
        public int CurrentWave => _sim.CurrentWave;

        private void Awake() => Instance = this;

        public void Initialize(
            PlayerView playerView,
            MonsterSpawnerView spawnerView,
            GemManager gemManager,
            GameSessionEntity gameSession,
            UnifiedSaveManager saveManager,
            AchievementManager achievementManager,
            EndlessHudView hudView,
            EventBus eventBus)
        {
            _playerView = playerView;
            _spawnerView = spawnerView;
            _gemManager = gemManager;
            _gameSession = gameSession;
            _saveManager = saveManager;
            _achievementManager = achievementManager;
            _hudView = hudView;
            _eventBus = eventBus;

            _eventBus?.Subscribe<BossDiedEvent>(OnBossDied);
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            _eventBus?.Unsubscribe<BossDiedEvent>(OnBossDied);
        }

        public void StartEndlessMode()
        {
            if (IsEndlessActive) return;

            IsEndlessActive = true;
            _sim.Reset();
            _gameSession?.StartEndlessSurvival();
            _spawnerView?.ClearAllMonstersAndBosses();
            _currentEndlessBiome = GameAct.Act1;
            BackgroundManager.Instance?.SetBiomeTheme(GameAct.Act1);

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
            _hudView?.Hide();
        }

        private void OnBossDied(BossDiedEvent evt)
        {
            if (!IsEndlessActive || _gemManager == null) return;
            _gemManager.SpawnGemStone(evt.Position, GemType.Ruby);
            _gemManager.SpawnGemStone(evt.Position + new Vector2D(0.4f, 0.2f), GemType.Emerald);
            _gemManager.SpawnGemStone(evt.Position + new Vector2D(-0.4f, 0.2f), GemType.Amethyst);
            _eventBus?.Publish(new BattleBannerEvent(
                "무한 보스 격파!", "보너스 3색 보석 드랍!", "trophy", 2.2f, colorTheme: 0));
        }

        private void Update()
        {
            if (!IsEndlessActive || _playerView == null || _playerView.Entity == null || _playerView.Entity.IsDead)
                return;
            if (_gameSession == null || !_gameSession.IsPlaying) return;

            var step = _sim.Update(Time.deltaTime);
            float best = _saveManager != null ? _saveManager.Data.EndlessBestTimeSeconds : 0f;
            _hudView?.UpdateDisplay(_sim.CurrentWave, _sim.DifficultyHpMultiplier, Mathf.Max(best, _sim.ElapsedTime));

            if (step.WaveAdvanced)
            {
                _achievementManager?.EvaluateProgress(_gameSession, DamageMeterTracker.ActiveTracker);
                GameAct nextBiome = BiomeThemeCatalog.ResolveEndlessBiome(step.NewWave);
                if (nextBiome != _currentEndlessBiome)
                {
                    _currentEndlessBiome = nextBiome;
                    BackgroundManager.Instance?.SetBiomeTheme(nextBiome);
                    string themeName = BiomeThemeCatalog.GetProfile(nextBiome).ThemeNameKo;
                    _eventBus?.Publish(new BattleBannerEvent(
                        $"차원 전장 전환: {themeName}", $"무한 Wave {step.NewWave} — 적 강도 x{step.HpMultiplier:F1}", "portal", 2.4f, colorTheme: 2));
                }
                else if (step.NewWave % 2 == 0)
                {
                    _eventBus?.Publish(new BattleBannerEvent(
                        $"무한 Wave {step.NewWave} 돌입!", $"적 강도 x{step.HpMultiplier:F1} — 모든 막의 군단이 몰려옵니다!", "warning", 2.2f, colorTheme: 2));
                }
            }

            Vector2D playerPos = _playerView.Entity.Position;
            if (step.ShouldSpawnMob && _spawnerView != null && _spawnerView.ActiveViewCount < 420)
            {
                float angle = Random.Range(0f, Mathf.PI * 2f);
                Vector2D pos = playerPos + new Vector2D(Mathf.Cos(angle) * 16.5f, Mathf.Sin(angle) * 16.5f);
                _spawnerView.SpawnScaledMonster(step.MobType, pos, step.HpMultiplier, step.DamageMultiplier);
            }

            if (step.ShouldSpawnBoss && _spawnerView != null)
            {
                float angle = Random.Range(0f, Mathf.PI * 2f);
                Vector2D pos = playerPos + new Vector2D(Mathf.Cos(angle) * 12.0f, Mathf.Sin(angle) * 12.0f);
                _spawnerView.SpawnScaledMonster(step.BossType, pos, step.HpMultiplier * 0.85f, step.DamageMultiplier);
                _eventBus?.Publish(new PlaySoundEvent(SoundEffectType.BossSpawn, 1.15f));
                _eventBus?.Publish(new PlayBgmEvent(BgmTrackType.BossBattle, 1.0f, 0.8f));
                _eventBus?.Publish(new BattleBannerEvent(
                    $"무한 보스 러시 #{_sim.BossesSpawned}!", "강력한 보스가 전장에 강림했습니다!", "skull", 2.6f, colorTheme: 1));
            }
        }
    }
}
