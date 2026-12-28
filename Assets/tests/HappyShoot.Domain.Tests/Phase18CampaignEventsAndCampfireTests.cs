using System;
using System.Collections.Generic;
using NUnit.Framework;
using HappyShoot.Domain.Combat;
using HappyShoot.Domain.Common;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.Gems;
using HappyShoot.Domain.LevelDesign;
using HappyShoot.Domain.Session;
using HappyShoot.Domain.Spatial;
using HappyShoot.Domain.Stats;
using HappyShoot.Domain.World;

namespace HappyShoot.Domain.Tests
{
    [TestFixture]
    public class Phase18CampaignEventsAndCampfireTests
    {
        private static PlayerEntity CreateHero(EventBus bus, CharacterClassType cls = CharacterClassType.Warrior)
        {
            var stats = new CharacterStats(120f, 0f, 5f, 1.0f, 0f, 0.10f, 1.5f, 0f, 1.0f, 1.0f, 0, 2.5f);
            var hero = new PlayerEntity(1, stats, Vector2D.Zero, bus);
            hero.ClassType = cls;
            return hero;
        }

        [Test]
        public void Act3AndAct4_ThreePhaseExtendedTimelines_TriggerPhasesMidBossAndFinalBoss()
        {
            var a3 = new Act3VolcanoSimulation(new SeededRandomSource(18));
            int a3Phases = 0;
            bool a3Mid = false, a3Boss = false;
            for (int i = 0; i < 250; i++)
            {
                var s = a3.Update(1.0f);
                if (s.PhaseAdvanced) a3Phases++;
                if (s.ShouldSpawnMidBoss) a3Mid = true;
                if (s.ShouldSpawnBoss) a3Boss = true;
            }
            Assert.That(a3Phases, Is.EqualTo(2), "Act 3 must transition Phase 1 -> 2 -> 3 across 270s.");
            Assert.That(a3Mid, Is.True);
            Assert.That(a3Boss, Is.True);
            Assert.That(Act3VolcanoSimulation.MidBossSpawnTime, Is.EqualTo(115.0f));
            Assert.That(Act3VolcanoSimulation.BossSpawnTime, Is.EqualTo(240.0f));

            var a4 = new Act4VoidSimulation(new SeededRandomSource(18));
            int a4Phases = 0;
            bool a4Mid = false, a4Boss = false;
            for (int i = 0; i < 275; i++)
            {
                var s = a4.Update(1.0f);
                if (s.PhaseAdvanced) a4Phases++;
                if (s.ShouldSpawnMidBoss) a4Mid = true;
                if (s.ShouldSpawnBoss) a4Boss = true;
            }
            Assert.That(a4Phases, Is.EqualTo(2), "Act 4 must transition Phase 1 -> 2 -> 3 across 300s.");
            Assert.That(a4Mid, Is.True);
            Assert.That(a4Boss, Is.True);
            Assert.That(Act4VoidSimulation.MidBossSpawnTime, Is.EqualTo(130.0f));
            Assert.That(Act4VoidSimulation.BossSpawnTime, Is.EqualTo(265.0f));
        }

        [Test]
        public void BiomeFieldObjects_FourSignatureTypes_BiomeWeathers_AndBossOrbFilter_WorkCorrectly()
        {
            var bus = new EventBus();
            var grid = new SpatialGrid2D<MonsterEntity>(4f);
            var spawner = new MonsterSpawner(grid, bus);
            var leader = CreateHero(bus);
            var session = new GameSessionEntity(bus);
            session.StartGame(GameAct.Act3, GamePlayMode.Act3Volcano);

            // 1. Biome signature mapping
            Assert.That(FieldObjectManager.ResolveBiomeSignatureObject(GameAct.Act1), Is.EqualTo(FieldObjectType.AncientLightningRod));
            Assert.That(FieldObjectManager.ResolveBiomeSignatureObject(GameAct.Act2), Is.EqualTo(FieldObjectType.CoreRepairKit));
            Assert.That(FieldObjectManager.ResolveBiomeSignatureObject(GameAct.Act3), Is.EqualTo(FieldObjectType.CoolingCrystal));
            Assert.That(FieldObjectManager.ResolveBiomeSignatureObject(GameAct.Act4), Is.EqualTo(FieldObjectType.DimensionalStabilizer));

            var fom = new FieldObjectManager(bus, seed: 4);
            var mob = spawner.SpawnMonster("Slime", 500f, 1f, 5f, 1, 1, new Vector2D(2f, 0f));

            // 2. Act 1 AncientLightningRod shocks nearby enemies
            fom.SpawnObject(FieldObjectType.AncientLightningRod, Vector2D.Zero);
            fom.Update(1.0f, leader, null, grid, null, session, allowAutoSpawn: false);
            Assert.That(mob.IsShocked, Is.True);
            Assert.That(mob.CurrentHealth, Is.LessThan(500f));

            // 3. Act 2 CoreRepairKit heals damaged ArcaneCore
            var core = new ArcaneCoreEntity(Vector2D.Zero, eventBus: bus);
            core.TakeDamage(500f);
            float coreHpBefore = core.CurrentHealth;
            fom.SpawnObject(FieldObjectType.CoreRepairKit, Vector2D.Zero);
            fom.Update(1.2f, leader, null, grid, null, session, allowAutoSpawn: false, activeCore: core);
            Assert.That(core.CurrentHealth, Is.GreaterThan(coreHpBefore));

            // 4. Act 3 CoolingCrystal grants player Magma Immunity + chills nearby enemies
            fom.SpawnObject(FieldObjectType.CoolingCrystal, Vector2D.Zero);
            fom.Update(1.0f, leader, null, grid, null, session, allowAutoSpawn: false);
            Assert.That(leader.HasMagmaImmunity, Is.True);
            float playerHpBefore = leader.CurrentHealth;
            Act3VolcanoSimulation.ResolveMagmaPoolTick(Vector2D.Zero, 4.0f, 1.0f, leader, grid);
            Assert.That(leader.CurrentHealth, Is.EqualTo(playerHpBefore).Within(0.001f), "CoolingCrystal Magma Immunity must block magma pool damage.");

            // 5. Act 4 WeakenActiveRifts halves rift HP
            var act4Sim = new Act4VoidSimulation(seed: 2);
            var rift = act4Sim.SpawnVoidRift(Vector2D.Zero, maxHealth: 300f);
            Assert.That(act4Sim.WeakenActiveRifts(0.50f), Is.EqualTo(1));
            Assert.That(rift.CurrentHealth, Is.EqualTo(150f).Within(0.01f));

            // 6. Biome Weathers (AshStorm & VoidEclipse) + Boss-Fight Orb Filter
            var evtDir = new BattleEventDirector(bus, seed: 5);
            evtDir.ForceWeather(BattleWeatherType.AshStorm, 10f);
            Assert.That(evtDir.WeatherRewardMultiplier, Is.EqualTo(1.35f).Within(0.001f));
            evtDir.ForceWeather(BattleWeatherType.VoidEclipse, 10f);
            Assert.That(evtDir.WeatherEnemyProjectileSpeedMultiplier, Is.EqualTo(0.75f).Within(0.001f));
            Assert.That(evtDir.WeatherFeverChargeMultiplier, Is.EqualTo(1.30f).Within(0.001f));

            for (int i = 0; i < 15; i++)
            {
                evtDir.Reset();
                var rolled = evtDir.TriggerRandomWildEvent(Vector2D.Zero, isBossActive: true);
                Assert.That(rolled, Is.Not.EqualTo(BattleRuleBreakerType.CursedShrine));
                Assert.That(rolled, Is.Not.EqualTo(BattleRuleBreakerType.TreasureGoblinRush));
            }
        }

        [Test]
        public void StrategicEventDirector_MerchantGoldSpend_TrialMonolithBonusB_AndBloodPact()
        {
            var bus = new EventBus();
            var session = new GameSessionEntity(bus);
            session.StartGame();
            session.AddGold(500);
            Assert.That(session.ConsumeUnsettledGold(), Is.EqualTo(500));

            var grid = new SpatialGrid2D<MonsterEntity>(4f);
            var spawner = new MonsterSpawner(grid, bus);
            var mob = spawner.SpawnMonster("Mob", 1000f, 1f, 10f, 1, 1, new Vector2D(3f, 0f));

            var leader = CreateHero(bus);
            var party = new ExpeditionParty(leader, CreateHero(bus, CharacterClassType.Wizard), CreateHero(bus, CharacterClassType.Ranger), true, true, CharacterClassType.Warrior, bus);
            var relics = new RelicManager(bus);
            var gems = new GemManager(bus);

            var dir = new StrategicEventDirector(eventBus: bus);

            // 1. Wandering Merchant purchase deducts gold cleanly & keeps settlement watermark valid
            dir.SpawnWanderingMerchant(Vector2D.Zero);
            bool bought = dir.TryPurchaseMerchantOffer(0, session, party, relics);
            Assert.That(bought, Is.True);
            Assert.That(session.GoldEarned, Is.EqualTo(200));
            session.AddGold(100);
            Assert.That(session.ConsumeUnsettledGold(), Is.EqualTo(100), "Spending gold after settlement must not hide future earned gold.");

            // 2. Trial Monolith 15s hold -> Bonus B 8m Purification Shockwave + 3 Gems + card callback
            bool cardRequested = false;
            dir.OnTrialLegendaryCardRequested = _ => cardRequested = true;
            dir.SpawnTrialMonolith(Vector2D.Zero);
            for (int i = 0; i < 16; i++)
            {
                dir.Update(1.0f, leader, grid, gems, session, allowAutoSchedule: false);
            }
            Assert.That(dir.TrialCompletedThisRun, Is.True);
            Assert.That(cardRequested, Is.True);
            Assert.That(gems.ActiveGemStoneCount, Is.EqualTo(3));
            Assert.That(mob.CurrentHealth, Is.LessThan(1000f), "Bonus B Purification Shockwave must damage nearby monsters.");

            // 3. Blood Pact Altar -> -20% MaxHP permanently <-> +28% AP & +12% Crit (1x per run)
            float maxHpBefore = leader.Stats.MaxHealth;
            dir.SpawnBloodPactAltar(Vector2D.Zero);
            Assert.That(dir.TryAcceptBloodPact(leader), Is.True);
            Assert.That(leader.HasBloodPact, Is.True);
            Assert.That(leader.Stats.MaxHealth, Is.EqualTo(maxHpBefore * 0.80f).Within(0.1f));
            Assert.That(dir.TryAcceptBloodPact(leader), Is.False, "Blood Pact can only be accepted once per run.");
        }

        [Test]
        public void EndlessMutatorSystem_FiveWaveDraft_RollsThreeDistinctAndAggregatesModifiers()
        {
            var sim = new EndlessModeSimulation(new SeededRandomSource(99));
            bool offeredAtWave5 = false;
            for (int i = 0; i < 155; i++)
            {
                var step = sim.Update(1.0f);
                if (step.ShouldOfferMutatorDraft && step.NewWave == 5) offeredAtWave5 = true;
            }
            Assert.That(offeredAtWave5, Is.True, "EndlessModeSimulation must offer mutator draft at Wave 5.");

            var sys = new EndlessMutatorSystem();
            var buf = new EndlessMutatorId[3];
            int count = sys.RollDraftChoices(new SeededRandomSource(42), buf);
            Assert.That(count, Is.EqualTo(3));
            Assert.That(buf[0], Is.Not.EqualTo(buf[1]));
            Assert.That(buf[1], Is.Not.EqualTo(buf[2]));
            Assert.That(buf[0], Is.Not.EqualTo(buf[2]));

            Assert.That(sys.TrySelectMutator(EndlessMutatorId.GlassCannon), Is.True);
            Assert.That(sys.TrySelectMutator(EndlessMutatorId.TitanBounty), Is.True);
            Assert.That(sys.TotalSelectedCount, Is.EqualTo(2));
            Assert.That(sys.Modifiers.PlayerApBonus, Is.EqualTo(0.30f).Within(0.001f));
            Assert.That(sys.Modifiers.BossBonusGems, Is.EqualTo(2));

            var hero = CreateHero(new EventBus());
            sys.ApplyToPlayer(hero);
            Assert.That(hero.BonusExtraProjectiles, Is.EqualTo(0));
            sys.TrySelectMutator(EndlessMutatorId.ArcaneSurge);
            sys.ApplyToPlayer(hero);
            Assert.That(hero.BonusExtraProjectiles, Is.EqualTo(1));
        }

        [Test]
        public void CampfireIntermissionDirector_HealsAppliesWarmthBuff_ProcessesShop_AndAutoDepartsAfter15s()
        {
            var bus = new EventBus();
            var session = new GameSessionEntity(bus);
            session.StartGame();
            session.AddGold(500);

            var leader = CreateHero(bus);
            leader.TakeDamage(60f);
            var party = new ExpeditionParty(leader, CreateHero(bus, CharacterClassType.Wizard), CreateHero(bus, CharacterClassType.Ranger), true, true, CharacterClassType.Warrior, bus);
            var relics = new RelicManager(bus);
            var gems = new GemManager(bus);

            var camp = new CampfireIntermissionDirector();
            camp.BeginIntermission(GameAct.Act3, party);

            Assert.That(camp.IsActive, Is.True);
            Assert.That(leader.CurrentHealth, Is.EqualTo(leader.Stats.MaxHealth).Within(0.01f), "Campfire must full-heal party.");
            Assert.That(leader.HasCampfireWarmth, Is.True, "Bonus A Campfire Warmth 20s buff must be applied.");
            Assert.That(camp.ActiveBriefing.TargetAct, Is.EqualTo(GameAct.Act3));
            Assert.That(camp.ActiveBriefing.MidBossNameKo, Does.Contain("마그마 콜로서스"));

            // Purchase Gem Pack (slot 2, 150G)
            Assert.That(camp.TryPurchaseOffer(2, session, party, relics, gems), Is.True);
            Assert.That(session.GoldEarned, Is.EqualTo(350));
            Assert.That(gems.ActiveGemStoneCount, Is.EqualTo(2));
            Assert.That(camp.TryPurchaseOffer(2, session, party, relics, gems), Is.False, "Cannot repurchase sold-out camp offer.");

            // Tick 15s -> auto depart!
            Assert.That(camp.Tick(10.0f), Is.False);
            Assert.That(camp.Tick(5.1f), Is.True);
            Assert.That(camp.IsActive, Is.False);
        }

        [Test]
        public void SideScrollLaunchRequest_CreatesValidDimensionCorridorExpedition()
        {
            var req = ExpeditionLaunchRequest.CreateForSideScroll(CharacterClassType.Ranger, leaderStartSkillId: "glaive");
            Assert.That(req.TargetMode, Is.EqualTo(GamePlayMode.SideScrollDimension));
            Assert.That(req.StartingLeader, Is.EqualTo(CharacterClassType.Ranger));
            Assert.That(req.ResolveStartSkillFor(CharacterClassType.Ranger), Is.EqualTo("glaive"));
        }

        [Test]
        public void Phase18Directors_SteadyStateUpdateAndTick_AllocateZeroBytes()
        {
            var bus = new EventBus();
            var session = new GameSessionEntity(bus);
            session.StartGame();
            var leader = CreateHero(bus);
            var strategic = new StrategicEventDirector(eventBus: bus);
            var camp = new CampfireIntermissionDirector();
            var mutators = new EndlessMutatorSystem();
            var rng = new SeededRandomSource(123);
            var buf = new EndlessMutatorId[3];

            // Warmup
            strategic.Update(0.016f, leader, null, null, session, allowAutoSchedule: false);
            camp.BeginIntermission(GameAct.Act2, null, 20f);
            camp.Tick(0.016f);
            mutators.RollDraftChoices(rng, buf);

            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 40; i++)
            {
                strategic.Update(0.016f, leader, null, null, session, allowAutoSchedule: false);
                camp.Tick(0.016f);
                mutators.RollDraftChoices(rng, buf);
            }
            long alloc = GC.GetAllocatedBytesForCurrentThread() - before;
            Assert.That(alloc, Is.EqualTo(0L), "Phase 18 Directors must allocate 0 bytes in steady state.");
        }
    }
}
