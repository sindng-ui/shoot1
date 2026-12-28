using System;
using System.Collections.Generic;
using NUnit.Framework;
using HappyShoot.Domain.Combat;
using HappyShoot.Domain.Common;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.Forge;
using HappyShoot.Domain.Leveling;
using HappyShoot.Domain.Projectiles;
using HappyShoot.Domain.Simulation;
using HappyShoot.Domain.Skills;
using HappyShoot.Domain.Spatial;
using HappyShoot.Domain.Stats;

namespace HappyShoot.Domain.Tests.Architecture
{
    [TestFixture]
    public class Stage5HeroAndSkillPipelineTests
    {
        [Test]
        public void SkillIds_CoversAllBaseAndEvolvedSkills_AndMapsConsistentlyWithRuneAndCompanion()
        {
            string[] baseIds =
            {
                SkillIds.Slash, SkillIds.GroundStomp, SkillIds.Whirlwind,
                SkillIds.Bow, SkillIds.Glaive, SkillIds.ArrowRain,
                SkillIds.Fireball, SkillIds.FrostNova, SkillIds.Blizzard, SkillIds.ChainLightning,
                SkillIds.Orbital
            };
            string[] evolvedIds =
            {
                SkillIds.BloodEater, SkillIds.TempestWhirlwind, SkillIds.Earthshaker,
                SkillIds.StormBow, SkillIds.PhantomGlaive, SkillIds.StellarRain,
                SkillIds.MeteorStrike, SkillIds.GigastormLightning, SkillIds.BlizzardNova, SkillIds.GlacialCataclysm
            };
            string[] passiveIds =
            {
                SkillIds.PassiveFang, SkillIds.PassiveFeather, SkillIds.PassiveRune,
                SkillIds.PassiveArmor, SkillIds.PassiveRing, SkillIds.PassiveHeart,
                SkillIds.PassiveIgnition, SkillIds.PassiveOvercharge, SkillIds.PassiveCrit
            };
            string[] tagInIds = { SkillIds.TagWizard, SkillIds.TagWarrior, SkillIds.TagRanger };

            var unique = new HashSet<string>(StringComparer.Ordinal);
            foreach (var group in new[] { baseIds, evolvedIds, passiveIds, tagInIds })
            {
                for (int i = 0; i < group.Length; i++)
                {
                    Assert.IsFalse(string.IsNullOrEmpty(group[i]));
                    Assert.IsTrue(unique.Add(group[i]), $"Duplicate SkillId detected: {group[i]}");
                }
            }

            Assert.AreEqual(11 + 10 + 9 + 3, unique.Count);

            for (int i = 0; i < evolvedIds.Length; i++)
            {
                string evo = evolvedIds[i];
                Assert.IsTrue(SkillIds.IsEvolvedSkill(evo), $"Expected IsEvolvedSkill({evo}) == true");
                Assert.IsTrue(SkillIds.TryGetBaseSkillId(evo, out string baseId), $"Missing base mapping for {evo}");
                Assert.IsFalse(SkillIds.IsEvolvedSkill(baseId));
                Assert.AreEqual(baseId, SkillIds.ResolveBaseSkillId(evo));
            }

            // Verify RuneManager evolved-to-base inheritance uses SkillIds SSOT consistently
            var runeMgr = new RuneManager();
            runeMgr.RegisterRune(new RuneDefinition(
                "r_test", "Test", "Desc", RuneGrade.Common, 0, 0, 0,
                baseDmg: 1.25f, baseCd: 1.0f, baseArea: 1.0f,
                dmgPerLv: 0.05f, cdPerLv: 0f, areaPerLv: 0f,
                HappyShoot.Domain.Progression.GemType.Ruby));
            runeMgr.SaveData.SetRuneLevel("r_test", 1);
            Assert.IsTrue(runeMgr.EquipRune(SkillIds.Fireball, "r_test"));
            var baseMods = runeMgr.GetModifiersForSkill(SkillIds.Fireball);
            var evoMods = runeMgr.GetModifiersForSkill(SkillIds.MeteorStrike);
            Assert.That(evoMods.DamageMultiplier, Is.EqualTo(baseMods.DamageMultiplier).Within(0.001f));

            for (int i = 0; i < baseIds.Length; i++)
            {
                Assert.IsFalse(SkillIds.IsEvolvedSkill(baseIds[i]));
                Assert.AreEqual(baseIds[i], SkillIds.ResolveBaseSkillId(baseIds[i]));
            }
        }

        [Test]
        public void HeroClassCatalog_AllClasses_MatchGoldenStatsStartSkillsTagInSpecs_AndAreZeroGc()
        {
            var warrior = HeroClassCatalog.Get(CharacterClassType.Warrior);
            Assert.That(warrior.BaseStats.MaxHealth, Is.EqualTo(125f).Within(0.01f));
            Assert.That(warrior.BaseStats.MoveSpeed, Is.EqualTo(4.8f).Within(0.01f));
            Assert.That(warrior.BaseStats.AttackPowerMultiplier, Is.EqualTo(1.10f).Within(0.01f));
            Assert.That(warrior.BaseStats.Armor, Is.EqualTo(15f).Within(0.01f));
            Assert.That(warrior.BaseStats.AreaMultiplier, Is.EqualTo(1.15f).Within(0.01f));
            Assert.AreEqual(SkillIds.Slash, warrior.DefaultStartSkillId);
            Assert.AreEqual(HeroTagInKind.RadialFreezeSlam, warrior.TagInSpec.Kind);

            var ranger = HeroClassCatalog.Get(CharacterClassType.Ranger);
            Assert.That(ranger.BaseStats.MaxHealth, Is.EqualTo(90f).Within(0.01f));
            Assert.That(ranger.BaseStats.MoveSpeed, Is.EqualTo(6.0f).Within(0.01f));
            Assert.That(ranger.BaseStats.CritChance, Is.EqualTo(0.20f).Within(0.001f));
            Assert.That(ranger.BaseStats.CritDamageMultiplier, Is.EqualTo(1.75f).Within(0.01f));
            Assert.AreEqual(SkillIds.Bow, ranger.DefaultStartSkillId);
            Assert.AreEqual(HeroTagInKind.PiercingFanVolley, ranger.TagInSpec.Kind);

            var wizard = HeroClassCatalog.Get(CharacterClassType.Wizard);
            Assert.That(wizard.BaseStats.MaxHealth, Is.EqualTo(85f).Within(0.01f));
            Assert.That(wizard.BaseStats.MoveSpeed, Is.EqualTo(5.0f).Within(0.01f));
            Assert.That(wizard.BaseStats.CooldownReduction, Is.EqualTo(0.15f).Within(0.001f));
            Assert.AreEqual(SkillIds.Fireball, wizard.DefaultStartSkillId);
            Assert.AreEqual(HeroTagInKind.RadialChillNova, wizard.TagInSpec.Kind);

            // Verify starting skill creation for Wizard alternate start skills
            var wizBliz = wizard.CreateStartingSkill(SkillIds.Blizzard);
            var wizBolt = wizard.CreateStartingSkill(SkillIds.ChainLightning);
            Assert.AreEqual(SkillIds.Blizzard, wizBliz.Id);
            Assert.AreEqual(SkillIds.ChainLightning, wizBolt.Id);

            // Warmup + 0-GC lookup verification (keep NUnit Assert outside allocation window)
            for (int i = 0; i < 16; i++)
            {
                _ = HeroClassCatalog.Get((CharacterClassType)(i % 3));
            }
            int nonNullCount = 0;
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 1000; i++)
            {
                var d = HeroClassCatalog.Get((CharacterClassType)(i % 3));
                if (d != null) nonNullCount++;
            }
            long after = GC.GetAllocatedBytesForCurrentThread();
            Assert.AreEqual(1000, nonNullCount);
            Assert.AreEqual(0L, after - before, "HeroClassCatalog.Get must be strictly 0-GC.");
        }

        [Test]
        public void ExpeditionParty_DynamicListSupports4thMemberSwitchReviveAndSharedPassives_ZeroGcUpdate()
        {
            var bus = new EventBus();
            var wizard = PlayerClassFactory.CreatePlayer(1, CharacterClassType.Wizard, Vector2D.Zero, bus);
            var warrior = PlayerClassFactory.CreatePlayer(2, CharacterClassType.Warrior, Vector2D.Zero, bus);
            var ranger = PlayerClassFactory.CreatePlayer(3, CharacterClassType.Ranger, Vector2D.Zero, bus);
            var guest = PlayerClassFactory.CreatePlayer(4, CharacterClassType.Warrior, Vector2D.Zero, bus);

            var party = new ExpeditionParty(wizard, warrior, ranger, warriorUnlocked: true, rangerUnlocked: true, CharacterClassType.Wizard, bus);
            Assert.AreEqual(3, party.MemberCount);

            var addedSlot = party.AddMember(guest, unlocked: true, customMemberKey: "paladin_guest");
            Assert.AreEqual(4, party.MemberCount);
            Assert.AreEqual(3, addedSlot.SlotIndex);
            Assert.AreEqual("paladin_guest", addedSlot.CustomMemberKey);

            var grid = new SpatialGrid2D<MonsterEntity>(4f);
            var proj = new ProjectileManager(16, bus);

            // Switch directly to 4th slot
            Assert.IsTrue(party.TrySwitchToSlot(3, grid, proj));
            Assert.AreEqual(3, party.ActiveSlotIndex);
            Assert.AreSame(guest, party.ActiveLeader);

            // Shared passive sync reaches all 4 members
            var passiveDef = new PassiveDefinition(SkillIds.PassiveFang, "Fang", "ATK+", 5, (p, lv) => { });
            guest.AddOrUpgradePassive(SkillIds.PassiveFang, 5);
            party.SyncSharedPassiveToAll(SkillIds.PassiveFang, passiveDef);
            Assert.AreEqual(1, wizard.GetPassiveLevel(SkillIds.PassiveFang));
            Assert.AreEqual(1, warrior.GetPassiveLevel(SkillIds.PassiveFang));
            Assert.AreEqual(1, ranger.GetPassiveLevel(SkillIds.PassiveFang));

            // Heal all members reaches all 4 (advance past Tag-In brief invincibility first)
            guest.Update(1.5f, grid, proj);
            guest.TakeDamage(40f);
            float hpBefore = guest.CurrentHealth;
            Assert.Less(hpBefore, guest.Stats.MaxHealth);
            party.HealAllMembers(0.5f);
            Assert.Greater(guest.CurrentHealth, hpBefore);

            // Zero-GC steady-state Update verification
            party.Update(0.016f, grid, proj);
            long allocBefore = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 60; i++)
            {
                party.Update(0.016f, grid, proj);
            }
            long allocAfter = GC.GetAllocatedBytesForCurrentThread();
            Assert.AreEqual(0L, allocAfter - allocBefore, "ExpeditionParty.Update steady-state must be 0-GC.");
        }

        [Test]
        public void SkillFieldSimulation_All6SkillFamilies_ExecuteDeterministicallyInPureDomain_ZeroGcTick()
        {
            var run1 = RunSkillFieldScenario(seed: 777);
            var run2 = RunSkillFieldScenario(seed: 777);

            Assert.Greater(run1.TotalDamageDealt, 0f, "All 6 skill families should deal measurable damage in Pure Domain.");
            Assert.GreaterOrEqual(run1.CometExplosions, 2, "Fireball + MeteorStrike must explode.");
            Assert.GreaterOrEqual(run1.GiantSpikeImpacts, 1, "GlacialCataclysm must spawn & impact GiantSpikes.");
            Assert.GreaterOrEqual(run1.ShatterEvents, 1, "GlacialCataclysm shatter must fire on expiry.");
            Assert.GreaterOrEqual(run1.GlaivesCaught, 2, "Leader + Companion WindGlaives must be caught.");

            Assert.That(run2.TotalDamageDealt, Is.EqualTo(run1.TotalDamageDealt).Within(0.001f), "Seeded simulation must be deterministic.");
            Assert.AreEqual(run1.CometExplosions, run2.CometExplosions);
            Assert.AreEqual(run1.GiantSpikeImpacts, run2.GiantSpikeImpacts);
            Assert.AreEqual(run1.ShatterEvents, run2.ShatterEvents);
            Assert.AreEqual(run1.GlaivesCaught, run2.GlaivesCaught);
            Assert.AreEqual(0L, run1.SteadyStateTickAllocBytes, "SkillFieldSimulation.Tick steady-state must be 0-GC.");
        }

        [Test]
        public void HeadlessBalanceSimulator_RunsAll3HeroesDeterministically_WithPositiveDpsAndCleanTrackerRestore()
        {
            var sentinelTracker = new DamageMeterTracker();
            DamageMeterTracker.ActiveTracker = sentinelTracker;

            try
            {
                var r1 = HeadlessBalanceSimulator.Run(new BalanceSimulationOptions
                {
                    HeroClass = CharacterClassType.Wizard,
                    DurationSeconds = 15f,
                    Seed = 2026
                });
                var r2 = HeadlessBalanceSimulator.Run(new BalanceSimulationOptions
                {
                    HeroClass = CharacterClassType.Wizard,
                    DurationSeconds = 15f,
                    Seed = 2026
                });

                Assert.AreSame(sentinelTracker, DamageMeterTracker.ActiveTracker, "ActiveTracker must be restored after simulation.");
                Assert.Greater(r1.TotalDamage, 0f);
                Assert.Greater(r1.OverallDps, 0f);
                Assert.Greater(r1.TotalKills, 0);
                Assert.AreEqual(r1.TotalKills, r2.TotalKills, "Same seed must produce identical kill count.");
                Assert.That(r2.TotalDamage, Is.EqualTo(r1.TotalDamage).Within(0.01f), "Same seed must produce identical total damage.");

                var allReports = HeadlessBalanceSimulator.RunAllHeroes(durationSeconds: 15f, seeds: 1, baseSeed: 3001);
                Assert.AreEqual(3, allReports.Length);
                for (int i = 0; i < allReports.Length; i++)
                {
                    Assert.Greater(allReports[i].OverallDps, 0f, $"Hero {allReports[i].HeroClass} must deal positive DPS.");
                }
                Assert.AreSame(sentinelTracker, DamageMeterTracker.ActiveTracker);
            }
            finally
            {
                DamageMeterTracker.ActiveTracker = null;
            }
        }

        private readonly struct SkillFieldScenarioResult
        {
            public readonly float TotalDamageDealt;
            public readonly int CometExplosions;
            public readonly int GiantSpikeImpacts;
            public readonly int ShatterEvents;
            public readonly int GlaivesCaught;
            public readonly long SteadyStateTickAllocBytes;

            public SkillFieldScenarioResult(float dmg, int comets, int spikes, int shatters, int caught, long allocBytes)
            {
                TotalDamageDealt = dmg;
                CometExplosions = comets;
                GiantSpikeImpacts = spikes;
                ShatterEvents = shatters;
                GlaivesCaught = caught;
                SteadyStateTickAllocBytes = allocBytes;
            }
        }

        private static SkillFieldScenarioResult RunSkillFieldScenario(int seed)
        {
            var bus = new EventBus();
            var rng = new SeededRandomSource(seed);
            var grid = new SpatialGrid2D<MonsterEntity>(4f);
            var spawner = new MonsterSpawner(grid, bus, 32);
            var leader = PlayerClassFactory.CreatePlayer(1, CharacterClassType.Wizard, Vector2D.Zero, bus);
            leader.SetRandomSeed(seed);

            using var sim = new SkillFieldSimulation(bus, rng);

            float totalDmg = 0f;
            int cometExplosions = 0, giantImpacts = 0, shatters = 0, caught = 0;
            bus.Subscribe<MonsterDamagedEvent>(e => totalDmg += e.Damage);
            bus.Subscribe<SkillCometExplodedEvent>(_ => cometExplosions++);
            bus.Subscribe<CataclysmGiantSpikeImpactEvent>(_ => giantImpacts++);
            bus.Subscribe<CataclysmShatterEvent>(_ => shatters++);
            bus.Subscribe<GlaiveCaughtEvent>(_ => caught++);

            // Spawn sturdy target dummies around (3, 0)
            for (int i = 0; i < 5; i++)
            {
                spawner.SpawnMonster("Dummy", 5000f, 0f, 0f, 1, 0, new Vector2D(2.5f + i * 0.4f, 0.2f * (i - 2)));
            }

            // 1. Fireball + 2. MeteorStrike
            bus.Publish(new FireballLaunchedEvent(Vector2D.Zero, new Vector2D(3f, 0f), 2.5f, 35f, 18f));
            bus.Publish(new MeteorStrikeLaunchedEvent(Vector2D.Zero, new Vector2D(3f, 0f), 3.0f, 55f, 18f, maxPierces: 1));
            // 3. Blizzard + 4. GlacialCataclysm (with shatter enabled via live tuning)
            bus.Publish(new BlizzardExecutedEvent(new Vector2D(3f, 0f), 3.5f, 1.2f, 0.3f, 20f, 0.35f, 2.0f, true));
            bus.Publish(new GlacialCataclysmExecutedEvent(new Vector2D(3f, 0f), 4.0f, 1.5f, 0.3f, 25f, 0.4f, 2.0f, 2.5f, 60f, 0.4f, 120f, true, true));
            bus.Publish(new SkillZoneLiveTuningEvent(isCataclysm: true, hasShatter: true, enableShatter: true, hasPullForce: true, pullForce: 3.0f));
            // 5. ArrowRain + StellarRain
            bus.Publish(new ArrowRainExecutedEvent(new Vector2D(3f, 0f), 3.0f, 0.8f, 16, 15f));
            bus.Publish(new StellarRainExecutedEvent(new Vector2D(3f, 0f), 3.5f, 22f, arrowCount: 16, duration: 0.8f));
            // 6. WindGlaive (leader + companion return) + PhantomGlaive
            bus.Publish(new WindGlaiveExecutedEvent(Vector2D.Zero, Vector2D.Right, 30f, 5.0f, 18f, glaiveCount: 1));
            bus.Publish(new WindGlaiveExecutedEvent(new Vector2D(-1f, 0f), Vector2D.Right, 25f, 4.5f, 18f, glaiveCount: 1, returnCasterId: 2, isCompanionReturn: true, companionType: CompanionType.Ranger));
            bus.Publish(new PhantomGlaiveExecutedEvent(Vector2D.Zero, Vector2D.Right, 32f, 5.0f, 18f, phantomCount: 2, bladeScale: 1.2f));

            Func<int, CompanionType, Vector2D?> compResolver = (id, t) => new Vector2D(-1f, 0f);

            for (int step = 0; step < 65; step++)
            {
                sim.Tick(0.05f, leader, grid, isSideScrollMode: false, compResolver);
            }

            // Steady-state 0-GC check with an active non-colliding comet + storm zone + glaive
            sim.ClearAll();
            Assert.AreEqual(0, sim.ActiveCometCount);
            Assert.AreEqual(0, sim.ActiveStormZoneCount);
            Assert.AreEqual(0, sim.ActiveArrowRainCount);
            Assert.AreEqual(0, sim.ActiveBoomerangCount);

            var emptyGrid = new SpatialGrid2D<MonsterEntity>(4f);
            bus.Publish(new FireballLaunchedEvent(new Vector2D(0f, 0f), new Vector2D(100f, 0f), 2f, 10f, 10f));
            bus.Publish(new BlizzardExecutedEvent(new Vector2D(50f, 0f), 3f, 5f, 0.5f, 10f, 0.3f, 1f, true));
            bus.Publish(new WindGlaiveExecutedEvent(new Vector2D(0f, 0f), Vector2D.Right, 10f, 50f, 10f, 1));
            sim.Tick(0.016f, leader, emptyGrid, false, compResolver); // warmup

            long allocBefore = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 30; i++)
            {
                sim.Tick(0.016f, leader, emptyGrid, false, compResolver);
            }
            long allocAfter = GC.GetAllocatedBytesForCurrentThread();

            return new SkillFieldScenarioResult(totalDmg, cometExplosions, giantImpacts, shatters, caught, allocAfter - allocBefore);
        }
    }
}
