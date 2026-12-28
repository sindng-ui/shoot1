using System;
using System.Collections.Generic;
using NUnit.Framework;
using HappyShoot.Domain.Combat;
using HappyShoot.Domain.Common;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.LevelDesign;
using HappyShoot.Domain.Waves;

namespace HappyShoot.Domain.Tests.Architecture
{
    [TestFixture]
    public class Stage4DataDrivenMonsterAndWaveTests
    {
        [Test]
        public void Act1WaveDirector_SameSeed_ProducesBitIdenticalFiveMinuteWaveSequence_AndDifferentSeedsDiverge()
        {
            var seqA = SimulateAct1FullRun(seed: 42, out var phasesA);
            var seqB = SimulateAct1FullRun(seed: 42, out var phasesB);
            var seqDiff = SimulateAct1FullRun(seed: 999, out _);

            Assert.That(seqA.Count, Is.GreaterThan(100));
            Assert.That(seqA, Is.EqualTo(seqB), "Identical SeededRandomSource must produce 100% reproducible Act 1 wave rolls.");
            Assert.That(phasesA, Is.EqualTo(phasesB), "Identical SeededRandomSource must produce identical Act 1 phase transitions.");
            Assert.That(seqA, Is.Not.EqualTo(seqDiff), "Distinct seeds must diverge in wave roll sequence.");

            // Verify SeededRandomSource.Reset() replays identical sequence and 0-GC during rolling
            var rng = new SeededRandomSource(777);
            var director = new Act1WaveDirector(rng);
            director.JumpToPhase(2);
            MonsterType firstRun0 = director.RollMonsterType(100f);
            MonsterType firstRun1 = director.RollMonsterType(100f);
            rng.Reset();
            Assert.That(director.RollMonsterType(100f), Is.EqualTo(firstRun0));
            Assert.That(director.RollMonsterType(100f), Is.EqualTo(firstRun1));

            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 200; i++)
            {
                _ = director.RollMonsterType(120f);
            }
            long alloc = GC.GetAllocatedBytesForCurrentThread() - before;
            Assert.That(alloc, Is.EqualTo(0L), "Act1WaveDirector.RollMonsterType must allocate 0 bytes.");
        }

        [Test]
        public void CampaignSimulations_WithSeededRandomSource_ProduceDeterministicAct3Act4EndlessAndBastionWaves()
        {
            // Act 3 Volcano determinism
            var a3a = new Act3VolcanoSimulation(new SeededRandomSource(1337));
            var a3b = new Act3VolcanoSimulation(new SeededRandomSource(1337));
            var mobs3a = new List<MonsterType>();
            var mobs3b = new List<MonsterType>();
            for (int i = 0; i < 120; i++)
            {
                var sa = a3a.Update(0.5f);
                var sb = a3b.Update(0.5f);
                if (sa.ShouldSpawnMob) mobs3a.Add(sa.MobType);
                if (sb.ShouldSpawnMob) mobs3b.Add(sb.MobType);
            }
            Assert.That(mobs3a.Count, Is.GreaterThan(40));
            Assert.That(mobs3a, Is.EqualTo(mobs3b));

            // Act 4 Void Citadel determinism
            var a4a = new Act4VoidSimulation(new SeededRandomSource(2026));
            var a4b = new Act4VoidSimulation(new SeededRandomSource(2026));
            var mobs4a = new List<MonsterType>();
            var mobs4b = new List<MonsterType>();
            for (int i = 0; i < 140; i++)
            {
                var sa = a4a.Update(0.5f);
                var sb = a4b.Update(0.5f);
                if (sa.ShouldSpawnMob) mobs4a.Add(sa.MobType);
                if (sb.ShouldSpawnMob) mobs4b.Add(sb.MobType);
            }
            Assert.That(mobs4a.Count, Is.GreaterThan(50));
            Assert.That(mobs4a, Is.EqualTo(mobs4b));

            // Endless determinism
            var endA = new EndlessModeSimulation(new SeededRandomSource(55));
            var endB = new EndlessModeSimulation(new SeededRandomSource(55));
            var endMobsA = new List<MonsterType>();
            var endMobsB = new List<MonsterType>();
            for (int i = 0; i < 200; i++)
            {
                var sa = endA.Update(0.5f);
                var sb = endB.Update(0.5f);
                if (sa.ShouldSpawnMob) endMobsA.Add(sa.MobType);
                if (sb.ShouldSpawnMob) endMobsB.Add(sb.MobType);
            }
            Assert.That(endMobsA.Count, Is.GreaterThan(80));
            Assert.That(endMobsA, Is.EqualTo(endMobsB));

            // Act 2 Bastion data-driven siege squads (Waves 1..4)
            Assert.That(BastionDefenseTimeline.GetSiegeSquad(1), Is.EqualTo(new[] { MonsterType.BomberGoblin, MonsterType.BomberGoblin, MonsterType.FireImp }));
            Assert.That(BastionDefenseTimeline.GetSiegeSquad(2), Is.EqualTo(new[] { MonsterType.BatteringRamGolem, MonsterType.IroncladPhalanx, MonsterType.BomberGoblin }));
            Assert.That(BastionDefenseTimeline.GetSiegeSquad(3), Is.EqualTo(new[] { MonsterType.BoneMortar, MonsterType.IroncladPhalanx, MonsterType.BatteringRamGolem, MonsterType.BomberGoblin }));
            Assert.That(BastionDefenseTimeline.GetSiegeSquad(4), Is.EqualTo(new[] { MonsterType.BomberGoblin, MonsterType.BomberGoblin, MonsterType.BomberGoblin, MonsterType.BatteringRamGolem }));
        }

        [Test]
        public void MonsterArchetypeCatalog_All29Species_HaveCompleteBehaviorMetadataAndZeroGcLookup()
        {
            Array allTypes = Enum.GetValues(typeof(MonsterType));
            Assert.That(allTypes.Length, Is.EqualTo(MonsterArchetypeCatalog.ArchetypeCount));

            int bossCount = 0;
            int eliteCount = 0;
            int frontalShieldCount = 0;
            int suicideBomberCount = 0;

            foreach (MonsterType t in allTypes)
            {
                ref readonly MonsterArchetypeSpec spec = ref MonsterArchetypeCatalog.Get(t);
                Assert.That(spec.Type, Is.EqualTo(t));
                Assert.That(spec.BaseDefinition, Is.Not.Null);
                Assert.That(spec.NullConfigDefinition, Is.Not.Null);
                Assert.That(spec.WeightResistance, Is.GreaterThan(0f));
                Assert.That(spec.CoreDamageMultiplier, Is.GreaterThanOrEqualTo(1.0f));
                Assert.That(MonsterStageFMotionMath.ClassifyArchetype(t), Is.EqualTo(spec.MotionArchetype));
                Assert.That(MonsterEntity.IsEliteMonsterType(t), Is.EqualTo(spec.IsEliteTier));
                Assert.That(WavePressureBalancer.IsRangedMonsterType(t), Is.EqualTo(spec.IsRanged && !spec.IsBoss));

                if (spec.IsBoss) bossCount++;
                if (spec.IsEliteTier) eliteCount++;
                if (spec.HasFrontalShield) frontalShieldCount++;
                if (spec.IsSuicideBomber) suicideBomberCount++;
            }

            Assert.That(bossCount, Is.EqualTo(7), "Exactly 7 boss archetypes must be registered.");
            Assert.That(eliteCount, Is.EqualTo(15), "Exactly 15 elite-tier archetypes must be registered.");
            Assert.That(frontalShieldCount, Is.EqualTo(1), "IroncladPhalanx must be the frontal shield bearer.");
            Assert.That(MonsterArchetypeCatalog.Get(MonsterType.IroncladPhalanx).HasFrontalShield, Is.True);
            Assert.That(suicideBomberCount, Is.EqualTo(1), "BomberGoblin must be the suicide bomber.");
            Assert.That(MonsterArchetypeCatalog.Get(MonsterType.BomberGoblin).IsSuicideBomber, Is.True);
            Assert.That(MonsterArchetypeCatalog.Get(MonsterType.BatteringRamGolem).CoreDamageMultiplier, Is.EqualTo(2.0f).Within(0.001f));

            // 0-GC lookup verification across all 29 species x 10 loops
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int loop = 0; loop < 10; loop++)
            {
                for (int i = 0; i < MonsterArchetypeCatalog.ArchetypeCount; i++)
                {
                    ref readonly var s = ref MonsterArchetypeCatalog.Get((MonsterType)i);
                    if (s.BaseDefinition == null) Assert.Fail("Null BaseDefinition.");
                }
            }
            long alloc = GC.GetAllocatedBytesForCurrentThread() - before;
            Assert.That(alloc, Is.EqualTo(0L), "MonsterArchetypeCatalog.Get must allocate 0 bytes.");
        }

        [Test]
        public void MonsterTuningConfig_OverridesSupportAll29SpeciesIncludingAct2To4_PreservingDefaultTargetTypeAndZeroGc()
        {
            var cfg = new MonsterTuningConfigData();

            // Override Act 2 siege monster (Core target), Act 3 golem, Act 3 ranged wyvern, Act 4 final boss, and 0-dmg BomberGoblin
            cfg.Overrides.Add(new MonsterTuningOverrideEntry(
                MonsterType.BatteringRamGolem, maxHealth: 4200f, moveSpeed: 1.45f, contactDamage: 65f, expValue: 75, goldValue: 95, visualScale: 1.25f));
            cfg.Overrides.Add(new MonsterTuningOverrideEntry(
                MonsterType.ObsidianGolem, maxHealth: 3100f, moveSpeed: 1.5f, contactDamage: 55f, expValue: 60, goldValue: 80, visualScale: 1.15f));
            cfg.Overrides.Add(new MonsterTuningOverrideEntry(
                MonsterType.CinderWyvern, maxHealth: 1200f, visualScale: 1.10f, projectileSpeed: 6.2f, projectileDamage: 48f));
            cfg.Overrides.Add(new MonsterTuningOverrideEntry(
                MonsterType.BossOblivionEmperor, maxHealth: 180000f, moveSpeed: 3.0f, contactDamage: 110f, expValue: 5000, goldValue: 15000, visualScale: 1.35f));
            cfg.Overrides.Add(new MonsterTuningOverrideEntry(
                MonsterType.BomberGoblin, maxHealth: 500f, contactDamage: 0f));

            var ram = MonsterDefinition.FromConfig(MonsterType.BatteringRamGolem, cfg);
            Assert.That(ram.BaseMaxHealth, Is.EqualTo(4200f).Within(0.001f));
            Assert.That(ram.BaseMoveSpeed, Is.EqualTo(1.45f).Within(0.001f));
            Assert.That(ram.BaseDamage, Is.EqualTo(65f).Within(0.001f));
            Assert.That(ram.ExpValue, Is.EqualTo(75));
            Assert.That(ram.GoldValue, Is.EqualTo(95));
            Assert.That(ram.DefaultTargetType, Is.EqualTo(MonsterTargetType.Core), "Override must preserve MonsterTargetType.Core.");
            Assert.That(cfg.GetVisualScale(MonsterType.BatteringRamGolem), Is.EqualTo(1.25f).Within(0.001f));

            var obsidian = MonsterDefinition.FromConfig(MonsterType.ObsidianGolem, cfg);
            Assert.That(obsidian.BaseMaxHealth, Is.EqualTo(3100f).Within(0.001f));
            Assert.That(cfg.GetVisualScale(MonsterType.ObsidianGolem), Is.EqualTo(1.15f).Within(0.001f));

            Assert.That(cfg.TryGetProjectileOverride(MonsterType.CinderWyvern, out float wSpd, out float wDmg), Is.True);
            Assert.That(wSpd, Is.EqualTo(6.2f).Within(0.001f));
            Assert.That(wDmg, Is.EqualTo(48f).Within(0.001f));

            var oblivion = MonsterDefinition.FromConfig(MonsterType.BossOblivionEmperor, cfg);
            Assert.That(oblivion.BaseMaxHealth, Is.EqualTo(180000f).Within(0.001f));
            Assert.That(oblivion.IsRanged, Is.True);

            var bomber = MonsterDefinition.FromConfig(MonsterType.BomberGoblin, cfg);
            Assert.That(bomber.BaseMaxHealth, Is.EqualTo(500f).Within(0.001f));
            Assert.That(bomber.BaseDamage, Is.EqualTo(0f).Within(0.001f));
            Assert.That(bomber.DefaultTargetType, Is.EqualTo(MonsterTargetType.Core));

            // Warmup done -> repeated FromConfig lookups with Overrides must be 0-GC
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 100; i++)
            {
                var r2 = MonsterDefinition.FromConfig(MonsterType.BatteringRamGolem, cfg);
                var o2 = MonsterDefinition.FromConfig(MonsterType.BossOblivionEmperor, cfg);
                _ = cfg.GetVisualScale(MonsterType.ObsidianGolem);
                if (!ReferenceEquals(ram, r2) || !ReferenceEquals(oblivion, o2))
                {
                    Assert.Fail("Unchanged Override config must return cached MonsterDefinition instance.");
                }
            }
            long alloc = GC.GetAllocatedBytesForCurrentThread() - before;
            Assert.That(alloc, Is.EqualTo(0L), "Cached Override lookups must allocate 0 bytes.");
        }

        private static List<MonsterType> SimulateAct1FullRun(int seed, out List<Act1WavePhase> phases)
        {
            var director = new Act1WaveDirector(new SeededRandomSource(seed));
            var rolls = new List<MonsterType>(160);
            phases = new List<Act1WavePhase>(16);
            Act1WavePhase lastPhase = director.CurrentPhase;
            phases.Add(lastPhase);

            float elapsed = 0f;
            for (int step = 0; step < 340; step++)
            {
                elapsed += 1.0f;
                director.Update(1.0f);

                if (step == 95) director.OnBossDefeated(1);
                if (director.CurrentPhase == Act1WavePhase.Boss2Spawned) director.OnBossDefeated(2);
                if (director.CurrentPhase == Act1WavePhase.Boss3Spawned) director.OnBossDefeated(3);

                if (director.CurrentPhase != lastPhase)
                {
                    lastPhase = director.CurrentPhase;
                    phases.Add(lastPhase);
                }

                if (director.CurrentPhase != Act1WavePhase.StageClear && step % 2 == 0)
                {
                    rolls.Add(director.RollMonsterType(elapsed));
                }
            }

            Assert.That(director.CurrentPhase, Is.EqualTo(Act1WavePhase.StageClear));
            return rolls;
        }
    }
}
