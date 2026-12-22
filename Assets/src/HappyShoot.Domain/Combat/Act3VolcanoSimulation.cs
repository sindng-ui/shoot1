using System;
using System.Collections.Generic;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Spatial;

namespace HappyShoot.Domain.Combat
{
    public readonly struct Act3VolcanoStepResult
    {
        public readonly bool ShouldSpawnMob;
        public readonly MonsterType MobType;
        public readonly bool ShouldSpawnBoss;
        public readonly bool ShouldTriggerEruption;
        public readonly int EruptionZoneCount;
        public readonly int CurrentWave;

        public Act3VolcanoStepResult(
            bool shouldSpawnMob, MonsterType mobType,
            bool shouldSpawnBoss, bool shouldTriggerEruption, int eruptionZoneCount, int currentWave)
        {
            ShouldSpawnMob = shouldSpawnMob;
            MobType = mobType;
            ShouldSpawnBoss = shouldSpawnBoss;
            ShouldTriggerEruption = shouldTriggerEruption;
            EruptionZoneCount = eruptionZoneCount;
            CurrentWave = currentWave;
        }
    }

    public readonly struct IgnisBossCommand
    {
        public readonly bool JustEnraged;
        public readonly bool FireEightWayMagma;
        public readonly bool DropTripleLava;
        public readonly bool PulseFlameRing;
        public readonly bool IsEnraged;

        public IgnisBossCommand(bool justEnraged, bool fireEightWayMagma, bool dropTripleLava, bool pulseFlameRing, bool isEnraged)
        {
            JustEnraged = justEnraged;
            FireEightWayMagma = fireEightWayMagma;
            DropTripleLava = dropTripleLava;
            PulseFlameRing = pulseFlameRing;
            IsEnraged = isEnraged;
        }
    }

    /// <summary>
    /// Pure C# Act 3 (Volcanic Caldera) 90-second 3-wave progression, Magma Eruption dual hazard
    /// (damages player AND burns monsters for Melt/Overload combos), and Volcanic Lord Ignis AI.
    /// </summary>
    public sealed class Act3VolcanoSimulation
    {
        public const float BossSpawnTime = 90.0f;
        public const float EruptionInterval = 14.0f;
        public const float MagmaPoolPlayerDps = 28.0f;

        private static readonly List<ISpatialEntity> _queryBuffer = new List<ISpatialEntity>(48);
        private readonly Random _random;

        public float ElapsedTime { get; private set; }
        public int CurrentWave { get; private set; } = 1;
        public bool BossSpawned { get; private set; }
        public bool BossEnraged { get; private set; }

        private float _mobTimer;
        private float _eruptionTimer = 8.0f;
        private float _bossPatternTimer = 2.5f;
        private int _bossPatternIndex;

        public Act3VolcanoSimulation(int? seed = null)
        {
            _random = seed.HasValue ? new Random(seed.Value) : new Random();
        }

        public void Reset()
        {
            ElapsedTime = 0f;
            CurrentWave = 1;
            BossSpawned = false;
            BossEnraged = false;
            _mobTimer = 0f;
            _eruptionTimer = 8.0f;
            _bossPatternTimer = 2.5f;
            _bossPatternIndex = 0;
        }

        public Act3VolcanoStepResult Update(float deltaTime)
        {
            if (deltaTime <= 0f) return default;
            ElapsedTime += deltaTime;

            CurrentWave = ElapsedTime < 30f ? 1 : (ElapsedTime < 60f ? 2 : 3);

            bool spawnBoss = false;
            if (!BossSpawned && ElapsedTime >= BossSpawnTime)
            {
                BossSpawned = true;
                spawnBoss = true;
            }

            bool eruption = false;
            _eruptionTimer -= deltaTime;
            if (_eruptionTimer <= 0f)
            {
                _eruptionTimer = EruptionInterval;
                eruption = true;
            }

            bool spawnMob = false;
            MonsterType mobType = MonsterType.MagmaSlime;
            _mobTimer -= deltaTime;
            if (_mobTimer <= 0f)
            {
                _mobTimer = BossSpawned ? 1.45f : (CurrentWave == 1 ? 0.90f : (CurrentWave == 2 ? 0.72f : 0.58f));
                spawnMob = true;
                mobType = RollVolcanoMob();
            }

            return new Act3VolcanoStepResult(spawnMob, mobType, spawnBoss, eruption, CurrentWave >= 3 ? 4 : 3, CurrentWave);
        }

        /// <summary>
        /// Resolves a Magma Eruption pool tick: damages player while burning enemies inside so players can exploit Melt/Overload!
        /// </summary>
        public static int ResolveMagmaPoolTick(
            Vector2D poolCenter,
            float radius,
            float deltaTime,
            PlayerEntity player,
            ISpatialGrid2D monsterGrid)
        {
            if (deltaTime <= 0f || radius <= 0f) return 0;
            float rSqr = radius * radius;

            if (player != null && !player.IsDead && Vector2D.SqrDistance(player.Position, poolCenter) <= rSqr)
            {
                player.TakeDamage(MagmaPoolPlayerDps * deltaTime);
            }

            int burnedMonsters = 0;
            if (monsterGrid != null)
            {
                int count = monsterGrid.QueryRadiusNonAlloc(poolCenter, radius, _queryBuffer);
                for (int i = 0; i < count; i++)
                {
                    if (_queryBuffer[i] is MonsterEntity m && m.IsActive && !m.IsDead)
                    {
                        m.ApplyBurn(4.0f, 12.0f);
                        burnedMonsters++;
                    }
                }
            }
            return burnedMonsters;
        }

        /// <summary>
        /// Evaluates Volcanic Lord Ignis's attack cycle and 50% HP Enrage transition.
        /// </summary>
        public IgnisBossCommand UpdateBossPattern(MonsterEntity boss, float deltaTime)
        {
            if (boss == null || !boss.IsActive || boss.IsDead || deltaTime <= 0f) return default;

            bool justEnraged = false;
            if (!BossEnraged && boss.MaxHealth > 0f && boss.CurrentHealth <= boss.MaxHealth * 0.50f)
            {
                BossEnraged = true;
                justEnraged = true;
            }

            _bossPatternTimer -= deltaTime * (BossEnraged ? 1.35f : 1.0f);
            if (_bossPatternTimer > 0f)
            {
                return new IgnisBossCommand(justEnraged, false, false, false, BossEnraged);
            }

            _bossPatternTimer = BossEnraged ? 3.2f : 4.2f;
            int step = _bossPatternIndex++ % (BossEnraged ? 3 : 2);
            return new IgnisBossCommand(
                justEnraged,
                fireEightWayMagma: step == 0,
                dropTripleLava: step == 1,
                pulseFlameRing: step == 2,
                isEnraged: BossEnraged);
        }

        private MonsterType RollVolcanoMob()
        {
            int r = _random.Next(100);
            if (CurrentWave == 1)
                return r < 60 ? MonsterType.MagmaSlime : MonsterType.FireImp;
            if (CurrentWave == 2)
                return r < 40 ? MonsterType.MagmaSlime : (r < 75 ? MonsterType.ObsidianGolem : MonsterType.CinderWyvern);
            return r < 35 ? MonsterType.CinderWyvern : (r < 70 ? MonsterType.ObsidianGolem : MonsterType.MagmaSlime);
        }
    }
}
