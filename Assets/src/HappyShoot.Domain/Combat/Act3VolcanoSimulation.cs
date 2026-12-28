using System;
using System.Collections.Generic;
using HappyShoot.Domain.Common;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Spatial;
using HappyShoot.Domain.Waves;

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
        public readonly bool ShouldSpawnMidBoss;
        public readonly bool PhaseAdvanced;

        public Act3VolcanoStepResult(
            bool shouldSpawnMob, MonsterType mobType,
            bool shouldSpawnBoss, bool shouldTriggerEruption, int eruptionZoneCount, int currentWave,
            bool shouldSpawnMidBoss = false, bool phaseAdvanced = false)
        {
            ShouldSpawnMob = shouldSpawnMob;
            MobType = mobType;
            ShouldSpawnBoss = shouldSpawnBoss;
            ShouldTriggerEruption = shouldTriggerEruption;
            EruptionZoneCount = eruptionZoneCount;
            CurrentWave = currentWave;
            ShouldSpawnMidBoss = shouldSpawnMidBoss;
            PhaseAdvanced = phaseAdvanced;
        }
    }

    public readonly struct IgnisBossCommand
    {
        public readonly bool JustEnraged;
        public readonly bool FireEightWayMagma;
        public readonly bool DropTripleLava;
        public readonly bool PulseFlameRing;
        public readonly bool IsEnraged;
        public readonly BossCombatPhase Phase;
        public readonly bool JustEnteredPhaseC;
        public readonly bool IsPhaseC;

        public IgnisBossCommand(
            bool justEnraged, bool fireEightWayMagma, bool dropTripleLava, bool pulseFlameRing, bool isEnraged,
            BossCombatPhase phase = BossCombatPhase.PhaseA, bool justEnteredPhaseC = false)
        {
            JustEnraged = justEnraged;
            FireEightWayMagma = fireEightWayMagma;
            DropTripleLava = dropTripleLava;
            PulseFlameRing = pulseFlameRing;
            IsEnraged = isEnraged;
            Phase = phase;
            JustEnteredPhaseC = justEnteredPhaseC;
            IsPhaseC = phase >= BossCombatPhase.PhaseC;
        }
    }

    /// <summary>
    /// Pure C# Act 3 (Volcanic Caldera) 90-second 3-wave progression, Magma Eruption dual hazard
    /// (damages player AND burns monsters for Melt/Overload combos), and Volcanic Lord Ignis AI.
    /// </summary>
    public sealed class Act3VolcanoSimulation
    {
        public const float Phase2StartTime = 90.0f;
        public const float Phase3StartTime = 180.0f;
        public const float MidBossSpawnTime = 115.0f;
        public const float BossSpawnTime = 240.0f;
        public const float EruptionInterval = 14.0f;
        public const float MagmaPoolPlayerDps = 28.0f;

        private static readonly List<ISpatialEntity> _queryBuffer = new List<ISpatialEntity>(48);
        private readonly IRandomSource _random;

        public float ElapsedTime { get; private set; }
        public int CurrentWave { get; private set; } = 1;
        public bool MidBossSpawned { get; private set; }
        public bool BossSpawned { get; private set; }
        public bool BossEnraged { get; private set; }
        public bool BossPhaseCReached { get; private set; }

        private float _mobTimer;
        private float _eruptionTimer = 8.0f;
        private float _bossPatternTimer = 2.5f;
        private int _bossPatternIndex;

        public Act3VolcanoSimulation(int? seed = null)
            : this(seed.HasValue ? (IRandomSource)new SeededRandomSource(seed.Value) : new SystemRandomSource())
        {
        }

        public Act3VolcanoSimulation(IRandomSource randomSource)
        {
            _random = randomSource ?? new SystemRandomSource();
        }

        public void Reset()
        {
            ElapsedTime = 0f;
            CurrentWave = 1;
            MidBossSpawned = false;
            BossSpawned = false;
            _mobTimer = 0f;
            _eruptionTimer = 8.0f;
            ResetBossPatternState();
        }

        public void ResetBossPatternState()
        {
            BossEnraged = false;
            BossPhaseCReached = false;
            _bossPatternTimer = 2.5f;
            _bossPatternIndex = 0;
        }

        public Act3VolcanoStepResult Update(float deltaTime)
        {
            if (deltaTime <= 0f) return default;
            ElapsedTime += deltaTime;

            int prevWave = CurrentWave;
            CurrentWave = ElapsedTime < Phase2StartTime ? 1 : (ElapsedTime < Phase3StartTime ? 2 : 3);
            bool phaseAdvanced = CurrentWave > prevWave;

            bool spawnMidBoss = false;
            if (!MidBossSpawned && ElapsedTime >= MidBossSpawnTime)
            {
                MidBossSpawned = true;
                spawnMidBoss = true;
            }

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
                var phaseDef = CampaignWaveSchedules.Act3Volcano.GetPhaseByIndex(CurrentWave - 1);
                _mobTimer = BossSpawned ? 1.45f : phaseDef.BaseSpawnInterval;
                spawnMob = true;
                mobType = phaseDef.MonsterPool.Roll(_random);
            }

            return new Act3VolcanoStepResult(spawnMob, mobType, spawnBoss, eruption, CurrentWave >= 3 ? 4 : 3, CurrentWave, spawnMidBoss, phaseAdvanced);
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

            if (player != null && !player.IsDead && !player.HasMagmaImmunity && Vector2D.SqrDistance(player.Position, poolCenter) <= rSqr)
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
        /// Evaluates Volcanic Lord Ignis's standardized 3-Phase attack cycle (65% Phase B, 30% Phase C)
        /// and pauses cleanly while Groggy or in Phase Transition Breather.
        /// </summary>
        public IgnisBossCommand UpdateBossPattern(MonsterEntity boss, float deltaTime)
        {
            if (boss == null || !boss.IsActive || boss.IsDead || deltaTime <= 0f) return default;

            BossCombatPhase phase = boss.BossPhase;
            bool justEnraged = false;
            if (!BossEnraged && (phase >= BossCombatPhase.PhaseB || (boss.MaxHealth > 0f && boss.CurrentHealth <= boss.MaxHealth * 0.65f)))
            {
                BossEnraged = true;
                justEnraged = true;
            }

            bool justEnteredPhaseC = false;
            if (!BossPhaseCReached && (phase >= BossCombatPhase.PhaseC || (boss.MaxHealth > 0f && boss.CurrentHealth <= boss.MaxHealth * 0.30f)))
            {
                BossPhaseCReached = true;
                justEnteredPhaseC = true;
            }

            if (boss.IsBossGroggy || boss.IsInPhaseBreather)
            {
                return new IgnisBossCommand(justEnraged, false, false, false, BossEnraged, phase, justEnteredPhaseC);
            }

            _bossPatternTimer -= deltaTime * boss.BossPhaseTempoMultiplier;
            if (_bossPatternTimer > 0f)
            {
                return new IgnisBossCommand(justEnraged, false, false, false, BossEnraged, phase, justEnteredPhaseC);
            }

            _bossPatternTimer = BossPhaseCReached ? 2.75f : (BossEnraged ? 3.25f : 4.2f);
            int step = _bossPatternIndex++ % (BossEnraged ? 3 : 2);
            return new IgnisBossCommand(
                justEnraged,
                fireEightWayMagma: step == 0,
                dropTripleLava: step == 1,
                pulseFlameRing: step == 2,
                isEnraged: BossEnraged,
                phase: phase,
                justEnteredPhaseC: justEnteredPhaseC);
        }

        private MonsterType RollVolcanoMob()
        {
            return CampaignWaveSchedules.Act3Volcano.GetPhaseByIndex(CurrentWave - 1).MonsterPool.Roll(_random);
        }
    }
}
