using System;
using HappyShoot.Domain.Common;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Events;

namespace HappyShoot.Domain.Waves
{
    public readonly struct WeightedMonsterEntry
    {
        public readonly MonsterType Type;
        public readonly float Weight;

        public WeightedMonsterEntry(MonsterType type, float weight)
        {
            Type = type;
            Weight = weight;
        }
    }

    /// <summary>
    /// Immutable zero-GC weighted monster pool for data-driven wave rolling.
    /// </summary>
    public readonly struct WeightedMonsterPool
    {
        public readonly WeightedMonsterEntry[] Entries;
        public readonly float TotalWeight;
        public readonly MonsterType FallbackType;

        public WeightedMonsterPool(WeightedMonsterEntry[] entries, MonsterType fallbackType)
        {
            Entries = entries ?? Array.Empty<WeightedMonsterEntry>();
            FallbackType = fallbackType;

            float sum = 0f;
            for (int i = 0; i < Entries.Length; i++)
            {
                if (Entries[i].Weight > 0f)
                {
                    sum += Entries[i].Weight;
                }
            }
            TotalWeight = sum;
        }

        public MonsterType Roll(IRandomSource random)
        {
            return Roll(random != null ? random.NextFloat() : 0f);
        }

        public MonsterType Roll(float roll01)
        {
            if (Entries == null || Entries.Length == 0 || TotalWeight <= 0f)
            {
                return FallbackType;
            }

            float clamped = Math.Clamp(roll01, 0f, 0.999999f);
            float target = clamped * TotalWeight;
            float acc = 0f;
            MonsterType lastValid = FallbackType;

            for (int i = 0; i < Entries.Length; i++)
            {
                float w = Entries[i].Weight;
                if (w <= 0f) continue;
                lastValid = Entries[i].Type;
                acc += w;
                if (target < acc)
                {
                    return lastValid;
                }
            }

            return lastValid;
        }
    }

    /// <summary>
    /// Unified wave phase definition shared across Act 1~4 and Endless wave schedules.
    /// </summary>
    public sealed class WavePhaseDefinition
    {
        public string Id { get; }
        public int PhaseNumber { get; }
        public float StartTimeSeconds { get; }
        public float BaseSpawnInterval { get; }
        public WeightedMonsterPool MonsterPool { get; }
        public MonsterType? TriggerBossType { get; }
        public MonsterType RangedCapFallbackMelee { get; }

        public WavePhaseDefinition(
            string id,
            int phaseNumber,
            float startTimeSeconds,
            float baseSpawnInterval,
            WeightedMonsterPool monsterPool,
            MonsterType? triggerBossType = null,
            MonsterType rangedCapFallbackMelee = MonsterType.Slime)
        {
            Id = id;
            PhaseNumber = phaseNumber;
            StartTimeSeconds = startTimeSeconds;
            BaseSpawnInterval = baseSpawnInterval;
            MonsterPool = monsterPool;
            TriggerBossType = triggerBossType;
            RangedCapFallbackMelee = rangedCapFallbackMelee;
        }
    }

    /// <summary>
    /// Immutable ordered collection of WavePhaseDefinition rows for a campaign Act or mode.
    /// </summary>
    public sealed class ActWaveSchedule
    {
        public GameAct Act { get; }
        public string ScheduleId { get; }
        public WavePhaseDefinition[] Phases { get; }

        public ActWaveSchedule(GameAct act, string scheduleId, WavePhaseDefinition[] phases)
        {
            Act = act;
            ScheduleId = scheduleId;
            Phases = phases ?? Array.Empty<WavePhaseDefinition>();
        }

        public WavePhaseDefinition GetPhaseByIndex(int index)
        {
            if (Phases.Length == 0) return null;
            int clamped = Math.Clamp(index, 0, Phases.Length - 1);
            return Phases[clamped];
        }

        public WavePhaseDefinition ResolveByElapsedTime(float elapsedSeconds)
        {
            if (Phases.Length == 0) return null;
            WavePhaseDefinition resolved = Phases[0];
            for (int i = 1; i < Phases.Length; i++)
            {
                if (elapsedSeconds >= Phases[i].StartTimeSeconds)
                {
                    resolved = Phases[i];
                }
            }
            return resolved;
        }
    }

    /// <summary>
    /// Single Source of Truth data tables for Act 1~4 and Endless wave rosters, spawn weights, and Act 2 siege squads.
    /// </summary>
    public static class CampaignWaveSchedules
    {
        // Act 1 Phase 1 (aligned to 90s Boss 1 spawn: 0s early -> 30s mid -> 60s late with Golem!)
        public static readonly ActWaveSchedule Act1Phase1 = new ActWaveSchedule(
            GameAct.Act1,
            "act1_phase1",
            new[]
            {
                new WavePhaseDefinition("a1_p1_early", 1, 0f, 0.80f, new WeightedMonsterPool(new[]
                {
                    new WeightedMonsterEntry(MonsterType.Slime, 0.70f),
                    new WeightedMonsterEntry(MonsterType.Bat, 0.30f)
                }, MonsterType.Slime), rangedCapFallbackMelee: MonsterType.Slime),

                new WavePhaseDefinition("a1_p1_mid", 1, 30f, 0.55f, new WeightedMonsterPool(new[]
                {
                    new WeightedMonsterEntry(MonsterType.Slime, 0.40f),
                    new WeightedMonsterEntry(MonsterType.Bat, 0.35f),
                    new WeightedMonsterEntry(MonsterType.Skeleton, 0.25f)
                }, MonsterType.Slime), rangedCapFallbackMelee: MonsterType.Slime),

                new WavePhaseDefinition("a1_p1_late", 1, 60f, 0.36f, new WeightedMonsterPool(new[]
                {
                    new WeightedMonsterEntry(MonsterType.Slime, 0.28f),
                    new WeightedMonsterEntry(MonsterType.Bat, 0.24f),
                    new WeightedMonsterEntry(MonsterType.Skeleton, 0.26f),
                    new WeightedMonsterEntry(MonsterType.Golem, 0.22f)
                }, MonsterType.Slime), triggerBossType: MonsterType.Boss, rangedCapFallbackMelee: MonsterType.Slime)
            });

        // Act 1 Phase 2 (Wave 1, Wave 2, Wave 3 / Boss 2)
        public static readonly ActWaveSchedule Act1Phase2 = new ActWaveSchedule(
            GameAct.Act1,
            "act1_phase2",
            new[]
            {
                new WavePhaseDefinition("a1_p2_w1", 2, 0f, 0.42f, new WeightedMonsterPool(new[]
                {
                    new WeightedMonsterEntry(MonsterType.FireImp, 0.45f),
                    new WeightedMonsterEntry(MonsterType.Skeleton, 0.25f),
                    new WeightedMonsterEntry(MonsterType.Bat, 0.15f),
                    new WeightedMonsterEntry(MonsterType.Slime, 0.15f)
                }, MonsterType.Slime), rangedCapFallbackMelee: MonsterType.FireImp),

                new WavePhaseDefinition("a1_p2_w2", 2, 35f, 0.34f, new WeightedMonsterPool(new[]
                {
                    new WeightedMonsterEntry(MonsterType.ToxicSpider, 0.35f),
                    new WeightedMonsterEntry(MonsterType.FireImp, 0.30f),
                    new WeightedMonsterEntry(MonsterType.Golem, 0.20f),
                    new WeightedMonsterEntry(MonsterType.Skeleton, 0.15f)
                }, MonsterType.Slime), rangedCapFallbackMelee: MonsterType.FireImp),

                new WavePhaseDefinition("a1_p2_w3", 2, 70f, 0.28f, new WeightedMonsterPool(new[]
                {
                    new WeightedMonsterEntry(MonsterType.DarkKnight, 0.18f),
                    new WeightedMonsterEntry(MonsterType.ToxicSpider, 0.30f),
                    new WeightedMonsterEntry(MonsterType.FireImp, 0.30f),
                    new WeightedMonsterEntry(MonsterType.Golem, 0.22f)
                }, MonsterType.Slime), triggerBossType: MonsterType.Boss2, rangedCapFallbackMelee: MonsterType.FireImp)
            });

        // Act 1 Phase 3 (Wave 1~4 / Boss 3)
        public static readonly ActWaveSchedule Act1Phase3 = new ActWaveSchedule(
            GameAct.Act1,
            "act1_phase3",
            new[]
            {
                new WavePhaseDefinition("a1_p3_w1", 3, 0f, 0.26f, new WeightedMonsterPool(new[]
                {
                    new WeightedMonsterEntry(MonsterType.Wraith, 0.50f),
                    new WeightedMonsterEntry(MonsterType.DarkKnight, 0.25f),
                    new WeightedMonsterEntry(MonsterType.FireImp, 0.15f),
                    new WeightedMonsterEntry(MonsterType.ToxicSpider, 0.10f)
                }, MonsterType.Wraith), rangedCapFallbackMelee: MonsterType.Wraith),

                new WavePhaseDefinition("a1_p3_w2", 3, 30f, 0.26f, new WeightedMonsterPool(new[]
                {
                    new WeightedMonsterEntry(MonsterType.Necromancer, 0.22f),
                    new WeightedMonsterEntry(MonsterType.Wraith, 0.36f),
                    new WeightedMonsterEntry(MonsterType.DarkKnight, 0.18f),
                    new WeightedMonsterEntry(MonsterType.FireImp, 0.24f)
                }, MonsterType.Wraith), rangedCapFallbackMelee: MonsterType.Wraith),

                new WavePhaseDefinition("a1_p3_w3", 3, 60f, 0.26f, new WeightedMonsterPool(new[]
                {
                    new WeightedMonsterEntry(MonsterType.Abomination, 0.38f),
                    new WeightedMonsterEntry(MonsterType.Necromancer, 0.16f),
                    new WeightedMonsterEntry(MonsterType.Wraith, 0.30f),
                    new WeightedMonsterEntry(MonsterType.DarkKnight, 0.16f)
                }, MonsterType.Wraith), rangedCapFallbackMelee: MonsterType.Wraith),

                new WavePhaseDefinition("a1_p3_w4", 3, 90f, 0.26f, new WeightedMonsterPool(new[]
                {
                    new WeightedMonsterEntry(MonsterType.Reaper, 0.38f),
                    new WeightedMonsterEntry(MonsterType.Abomination, 0.28f),
                    new WeightedMonsterEntry(MonsterType.Necromancer, 0.14f),
                    new WeightedMonsterEntry(MonsterType.Wraith, 0.20f)
                }, MonsterType.Wraith), triggerBossType: MonsterType.Boss3, rangedCapFallbackMelee: MonsterType.Wraith)
            });

        // Act 2 Bastion Defense fixed siege squads (Wave 1~4)
        private static readonly MonsterType[][] Act2BastionSiegeSquads =
        {
            new[] { MonsterType.BomberGoblin, MonsterType.BomberGoblin, MonsterType.FireImp },
            new[] { MonsterType.BatteringRamGolem, MonsterType.IroncladPhalanx, MonsterType.BomberGoblin },
            new[] { MonsterType.BoneMortar, MonsterType.IroncladPhalanx, MonsterType.BatteringRamGolem, MonsterType.BomberGoblin },
            new[] { MonsterType.BomberGoblin, MonsterType.BomberGoblin, MonsterType.BomberGoblin, MonsterType.BatteringRamGolem }
        };

        public static MonsterType[] GetAct2BastionSquad(int waveNumber)
        {
            if (waveNumber < 1 || waveNumber > Act2BastionSiegeSquads.Length)
            {
                return Array.Empty<MonsterType>();
            }
            return Act2BastionSiegeSquads[waveNumber - 1];
        }

        // Act 3 Volcano (4.5m / 270s 3-Phase progression: MidBoss 115s -> BossIgnisLord 240s)
        public static readonly ActWaveSchedule Act3Volcano = new ActWaveSchedule(
            GameAct.Act3,
            "act3_volcano",
            new[]
            {
                new WavePhaseDefinition("a3_w1", 1, 0f, 0.88f, new WeightedMonsterPool(new[]
                {
                    new WeightedMonsterEntry(MonsterType.MagmaSlime, 60f),
                    new WeightedMonsterEntry(MonsterType.FireImp, 40f)
                }, MonsterType.MagmaSlime), rangedCapFallbackMelee: MonsterType.MagmaSlime),

                new WavePhaseDefinition("a3_w2", 2, 90f, 0.68f, new WeightedMonsterPool(new[]
                {
                    new WeightedMonsterEntry(MonsterType.MagmaSlime, 40f),
                    new WeightedMonsterEntry(MonsterType.ObsidianGolem, 35f),
                    new WeightedMonsterEntry(MonsterType.CinderWyvern, 25f)
                }, MonsterType.MagmaSlime), rangedCapFallbackMelee: MonsterType.MagmaSlime),

                new WavePhaseDefinition("a3_w3", 3, 180f, 0.54f, new WeightedMonsterPool(new[]
                {
                    new WeightedMonsterEntry(MonsterType.CinderWyvern, 35f),
                    new WeightedMonsterEntry(MonsterType.ObsidianGolem, 35f),
                    new WeightedMonsterEntry(MonsterType.MagmaSlime, 30f)
                }, MonsterType.MagmaSlime), triggerBossType: MonsterType.BossIgnisLord, rangedCapFallbackMelee: MonsterType.MagmaSlime)
            });

        // Act 4 Void Citadel (5.0m / 300s 3-Phase progression: MidBoss 130s -> BossOblivionEmperor 265s)
        public static readonly ActWaveSchedule Act4Void = new ActWaveSchedule(
            GameAct.Act4,
            "act4_void",
            new[]
            {
                new WavePhaseDefinition("a4_w1", 1, 0f, 0.86f, new WeightedMonsterPool(new[]
                {
                    new WeightedMonsterEntry(MonsterType.VoidStalker, 55f),
                    new WeightedMonsterEntry(MonsterType.Wraith, 45f)
                }, MonsterType.VoidStalker), rangedCapFallbackMelee: MonsterType.VoidStalker),

                new WavePhaseDefinition("a4_w2", 2, 100f, 0.66f, new WeightedMonsterPool(new[]
                {
                    new WeightedMonsterEntry(MonsterType.VoidStalker, 35f),
                    new WeightedMonsterEntry(MonsterType.RiftWeaver, 35f),
                    new WeightedMonsterEntry(MonsterType.AbyssalKnight, 30f)
                }, MonsterType.VoidStalker), rangedCapFallbackMelee: MonsterType.VoidStalker),

                new WavePhaseDefinition("a4_w3", 3, 200f, 0.52f, new WeightedMonsterPool(new[]
                {
                    new WeightedMonsterEntry(MonsterType.AbyssalKnight, 35f),
                    new WeightedMonsterEntry(MonsterType.RiftWeaver, 35f),
                    new WeightedMonsterEntry(MonsterType.VoidStalker, 30f)
                }, MonsterType.VoidStalker), triggerBossType: MonsterType.BossOblivionEmperor, rangedCapFallbackMelee: MonsterType.VoidStalker)
            });

        // Endless Mode mixed Act 1~4 rosters & 5-Boss rotation
        public static readonly MonsterType[] EndlessBossRotation =
        {
            MonsterType.Boss,
            MonsterType.Boss2,
            MonsterType.Boss3,
            MonsterType.BossIgnisLord,
            MonsterType.BossOblivionEmperor
        };

        public static readonly WeightedMonsterPool EndlessEarlyPool = new WeightedMonsterPool(new[]
        {
            new WeightedMonsterEntry(MonsterType.Slime, 1f),
            new WeightedMonsterEntry(MonsterType.Bat, 1f),
            new WeightedMonsterEntry(MonsterType.Skeleton, 1f),
            new WeightedMonsterEntry(MonsterType.FireImp, 1f),
            new WeightedMonsterEntry(MonsterType.ToxicSpider, 1f)
        }, MonsterType.Slime);

        public static readonly WeightedMonsterPool EndlessMidPool = new WeightedMonsterPool(new[]
        {
            new WeightedMonsterEntry(MonsterType.DarkKnight, 1f),
            new WeightedMonsterEntry(MonsterType.Wraith, 1f),
            new WeightedMonsterEntry(MonsterType.Necromancer, 1f),
            new WeightedMonsterEntry(MonsterType.IroncladPhalanx, 1f),
            new WeightedMonsterEntry(MonsterType.MagmaSlime, 1f),
            new WeightedMonsterEntry(MonsterType.CinderWyvern, 1f)
        }, MonsterType.DarkKnight);

        public static readonly WeightedMonsterPool EndlessLatePool = new WeightedMonsterPool(new[]
        {
            new WeightedMonsterEntry(MonsterType.Abomination, 1f),
            new WeightedMonsterEntry(MonsterType.Reaper, 1f),
            new WeightedMonsterEntry(MonsterType.ObsidianGolem, 1f),
            new WeightedMonsterEntry(MonsterType.CinderWyvern, 1f),
            new WeightedMonsterEntry(MonsterType.VoidStalker, 1f),
            new WeightedMonsterEntry(MonsterType.RiftWeaver, 1f),
            new WeightedMonsterEntry(MonsterType.AbyssalKnight, 1f)
        }, MonsterType.VoidStalker);
    }
}
