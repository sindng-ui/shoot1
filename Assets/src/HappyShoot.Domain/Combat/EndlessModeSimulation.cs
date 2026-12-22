using System;
using HappyShoot.Domain.Entities;

namespace HappyShoot.Domain.Combat
{
    public readonly struct EndlessStepResult
    {
        public readonly bool WaveAdvanced;
        public readonly int NewWave;
        public readonly bool ShouldSpawnMob;
        public readonly MonsterType MobType;
        public readonly bool ShouldSpawnBoss;
        public readonly MonsterType BossType;
        public readonly float HpMultiplier;
        public readonly float DamageMultiplier;

        public EndlessStepResult(
            bool waveAdvanced, int newWave,
            bool shouldSpawnMob, MonsterType mobType,
            bool shouldSpawnBoss, MonsterType bossType,
            float hpMultiplier, float damageMultiplier)
        {
            WaveAdvanced = waveAdvanced;
            NewWave = newWave;
            ShouldSpawnMob = shouldSpawnMob;
            MobType = mobType;
            ShouldSpawnBoss = shouldSpawnBoss;
            BossType = bossType;
            HpMultiplier = hpMultiplier;
            DamageMultiplier = damageMultiplier;
        }
    }

    /// <summary>
    /// Pure C# Endless Survival Mode state machine.
    /// Escalates wave every 30s with smooth polynomial HP scaling, mixes monsters from all 4 Acts,
    /// and triggers a rotating 5-boss rush every 60s.
    /// </summary>
    public sealed class EndlessModeSimulation
    {
        public const float WaveDurationSeconds = 30.0f;
        public const float BossRushIntervalSeconds = 60.0f;

        private static readonly MonsterType[] BossRotation =
        {
            MonsterType.Boss,
            MonsterType.Boss2,
            MonsterType.Boss3,
            MonsterType.BossIgnisLord,
            MonsterType.BossOblivionEmperor
        };

        private static readonly MonsterType[] EarlyRoster =
        {
            MonsterType.Slime, MonsterType.Bat, MonsterType.Skeleton, MonsterType.FireImp, MonsterType.ToxicSpider
        };

        private static readonly MonsterType[] MidRoster =
        {
            MonsterType.DarkKnight, MonsterType.Wraith, MonsterType.Necromancer,
            MonsterType.IroncladPhalanx, MonsterType.MagmaSlime, MonsterType.CinderWyvern
        };

        private static readonly MonsterType[] LateRoster =
        {
            MonsterType.Abomination, MonsterType.Reaper, MonsterType.ObsidianGolem,
            MonsterType.CinderWyvern, MonsterType.VoidStalker, MonsterType.RiftWeaver, MonsterType.AbyssalKnight
        };

        private readonly Random _random;
        private float _spawnTimer;
        private int _bossRushCount;

        public float ElapsedTime { get; private set; }
        public int CurrentWave { get; private set; } = 1;
        public int BossesSpawned => _bossRushCount;

        public float DifficultyHpMultiplier
        {
            get
            {
                int w = Math.Max(0, CurrentWave - 1);
                return 1.0f + (0.22f * w) + (0.03f * w * w);
            }
        }

        public float DifficultyDamageMultiplier => 1.0f + 0.10f * Math.Max(0, CurrentWave - 1);

        public float CurrentSpawnInterval => Math.Max(0.18f, 0.95f - 0.05f * Math.Max(0, CurrentWave - 1));

        public EndlessModeSimulation(int? seed = null)
        {
            _random = seed.HasValue ? new Random(seed.Value) : new Random();
        }

        public void Reset()
        {
            ElapsedTime = 0f;
            CurrentWave = 1;
            _spawnTimer = 0f;
            _bossRushCount = 0;
        }

        public EndlessStepResult Update(float deltaTime)
        {
            if (deltaTime <= 0f) return default;

            ElapsedTime += deltaTime;
            int computedWave = 1 + (int)(ElapsedTime / WaveDurationSeconds);
            bool waveAdvanced = computedWave > CurrentWave;
            if (waveAdvanced) CurrentWave = computedWave;

            bool spawnBoss = false;
            MonsterType bossType = MonsterType.Boss;
            int expectedBosses = (int)(ElapsedTime / BossRushIntervalSeconds);
            if (expectedBosses > _bossRushCount)
            {
                bossType = BossRotation[_bossRushCount % BossRotation.Length];
                _bossRushCount = expectedBosses;
                spawnBoss = true;
            }

            bool spawnMob = false;
            MonsterType mobType = MonsterType.Slime;
            _spawnTimer -= deltaTime;
            if (_spawnTimer <= 0f)
            {
                _spawnTimer = CurrentSpawnInterval;
                spawnMob = true;
                mobType = RollMixedRosterType();
            }

            return new EndlessStepResult(
                waveAdvanced, CurrentWave,
                spawnMob, mobType,
                spawnBoss, bossType,
                DifficultyHpMultiplier, DifficultyDamageMultiplier);
        }

        public MonsterType RollMixedRosterType()
        {
            if (CurrentWave <= 2)
                return EarlyRoster[_random.Next(EarlyRoster.Length)];

            if (CurrentWave <= 5)
            {
                return _random.Next(100) < 65
                    ? MidRoster[_random.Next(MidRoster.Length)]
                    : EarlyRoster[_random.Next(EarlyRoster.Length)];
            }

            int r = _random.Next(100);
            if (r < 65) return LateRoster[_random.Next(LateRoster.Length)];
            if (r < 90) return MidRoster[_random.Next(MidRoster.Length)];
            return EarlyRoster[_random.Next(EarlyRoster.Length)];
        }
    }
}
