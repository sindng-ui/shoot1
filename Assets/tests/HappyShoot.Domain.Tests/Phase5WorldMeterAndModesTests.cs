using System;
using System.Collections.Generic;
using NUnit.Framework;
using HappyShoot.Domain.Achievements;
using HappyShoot.Domain.Combat;
using HappyShoot.Domain.Common;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.Gems;
using HappyShoot.Domain.Progression;
using HappyShoot.Domain.Save;
using HappyShoot.Domain.Session;
using HappyShoot.Domain.Spatial;
using HappyShoot.Domain.Stats;
using HappyShoot.Domain.World;

namespace HappyShoot.Domain.Tests
{
    [TestFixture]
    public class Phase5WorldMeterAndModesTests
    {
        [SetUp]
        public void SetUp() => DamageMeterTracker.ActiveTracker = null;

        [TearDown]
        public void TearDown() => DamageMeterTracker.ActiveTracker = null;

        private static PlayerEntity CreateHero(int id, CharacterClassType cls, Vector2D pos, EventBus bus = null)
        {
            var p = PlayerClassFactory.CreatePlayer(id, cls, pos, bus, "fireball");
            p.Stats = new CharacterStats(200f, 0f, 5f, 1.0f, 0f, 0f, 1.5f, 0f, 1f, 1f, 0, 2f);
            p.Heal(200f);
            return p;
        }

        [Test]
        public void AppVersion_UpdatedToV090()
        {
            var ver = Version.Parse(AppVersion.Current.TrimStart('v'));
            Assert.That(ver, Is.GreaterThanOrEqualTo(new Version(0, 9, 0)));
            Assert.That(AppVersion.VersionText, Does.Contain(AppVersion.Current));
        }

        [Test]
        public void UnifiedSaveManager_SchemaV2ToV3Migration_UnlocksAct2AndEndlessForVeterans()
        {
            var storage = new MemoryUnifiedSaveStorage();
            var legacyV2 = new UnifiedSaveData { SchemaVersion = 2 };
            legacyV2.SkillTree.ClearCount = 1;
            legacyV2.HighestClearedAct = 0;
            storage.Save(legacyV2);

            var mgr = new UnifiedSaveManager(storage);
            Assert.That(mgr.Data.SchemaVersion, Is.EqualTo(UnifiedSaveData.CurrentSchemaVersion));
            Assert.That(mgr.IsActUnlocked(GameAct.Act1), Is.True);
            Assert.That(mgr.IsActUnlocked(GameAct.Act2), Is.True);
            Assert.That(mgr.IsEndlessUnlocked, Is.True);
            Assert.That(mgr.IsActUnlocked(GameAct.Act3), Is.False);
        }

        [Test]
        public void UnifiedSaveManager_RecordActClear_SequentiallyUnlocksAct2ThroughAct4()
        {
            var mgr = new UnifiedSaveManager(new MemoryUnifiedSaveStorage());
            Assert.That(mgr.IsActUnlocked(GameAct.Act2), Is.False);

            mgr.RecordActClear(GameAct.Act1);
            Assert.That(mgr.IsActUnlocked(GameAct.Act2), Is.True);
            Assert.That(mgr.IsActUnlocked(GameAct.Act3), Is.False);

            mgr.RecordActClear(GameAct.Act2);
            Assert.That(mgr.IsActUnlocked(GameAct.Act3), Is.True);
            Assert.That(mgr.IsActUnlocked(GameAct.Act4), Is.False);

            mgr.RecordActClear(GameAct.Act3);
            Assert.That(mgr.IsActUnlocked(GameAct.Act4), Is.True);
            Assert.That(mgr.GetActClearCount(GameAct.Act3), Is.EqualTo(1));
        }

        [Test]
        public void UnifiedSaveManager_RecordEndlessRun_DetectsPersonalBest()
        {
            var mgr = new UnifiedSaveManager(new MemoryUnifiedSaveStorage());
            Assert.That(mgr.RecordEndlessRun(120f, 5, 300), Is.True);
            Assert.That(mgr.Data.EndlessBestWave, Is.EqualTo(5));
            Assert.That(mgr.RecordEndlessRun(90f, 3, 200), Is.False);
            Assert.That(mgr.RecordEndlessRun(180f, 7, 500), Is.True);
            Assert.That(mgr.Data.EndlessBestTimeSeconds, Is.EqualTo(180f));
        }

        [Test]
        public void GameSessionEntity_ResumeForNextAct_PreservesRunProgressAndSwitchesMode()
        {
            var bus = new EventBus();
            var session = new GameSessionEntity(bus);
            session.StartGame(GameAct.Act1, GamePlayMode.TopDownSurvival);
            session.Update(95f);
            session.AddKill(150);
            session.AddGold(420);
            session.SetVictory();

            session.ResumeForNextAct(GameAct.Act2, GamePlayMode.BastionDefense);
            Assert.That(session.IsPlaying, Is.True);
            Assert.That(session.CurrentAct, Is.EqualTo(GameAct.Act2));
            Assert.That(session.IsBastionDefense, Is.True);
            Assert.That(session.KillCount, Is.EqualTo(150));
            Assert.That(session.GoldEarned, Is.EqualTo(420));

            session.StartAct3Volcano();
            Assert.That(session.IsAct3Mode, Is.True);
            Assert.That(session.AllowFieldObjects, Is.True);

            session.StartAct4VoidCitadel();
            Assert.That(session.IsAct4Mode, Is.True);

            session.StartEndlessSurvival();
            Assert.That(session.IsEndlessMode, Is.True);
            Assert.That(session.AllowFieldObjects, Is.True);
        }

        [Test]
        public void ExpeditionParty_UnlockAllAndFullHealForNextAct_RevivesAndUnlocksAllSlots()
        {
            var bus = new EventBus();
            var wiz = CreateHero(1, CharacterClassType.Wizard, Vector2D.Zero, bus);
            var war = CreateHero(2, CharacterClassType.Warrior, Vector2D.Zero, bus);
            var ran = CreateHero(3, CharacterClassType.Ranger, Vector2D.Zero, bus);
            var party = new ExpeditionParty(wiz, war, ran, warriorUnlocked: false, rangerUnlocked: false, CharacterClassType.Wizard, bus);

            wiz.TakeDamage(100f);
            war.TakeDamage(500f); // Downed

            party.UnlockAllAndFullHealForNextAct();

            Assert.That(party.IsUnlocked(CharacterClassType.Warrior), Is.True);
            Assert.That(party.IsUnlocked(CharacterClassType.Ranger), Is.True);
            Assert.That(wiz.CurrentHealth, Is.EqualTo(wiz.Stats.MaxHealth));
            Assert.That(war.IsDead, Is.False);
            Assert.That(war.CurrentHealth, Is.EqualTo(war.Stats.MaxHealth));
        }

        [Test]
        public void FieldObjects_ExplosiveBarrel_DetonatesBurnsAndChainIgnitesNeighbor()
        {
            var bus = new EventBus();
            var grid = new SpatialGrid2D<MonsterEntity>(2.0f);
            var leader = CreateHero(1, CharacterClassType.Wizard, new Vector2D(10f, 0f), bus);
            var mob = new MonsterEntity();
            mob.Initialize(1, "Slime", 1000f, 2f, 10f, 5, 5, new Vector2D(1.5f, 0f), bus);
            mob.ApplyChill(4.0f, 0.4f); // Should trigger Melt reaction from barrel Fireball!
            grid.Register(mob);

            var fieldMgr = new FieldObjectManager(bus, seed: 42);
            var b1 = fieldMgr.SpawnObject(FieldObjectType.ExplosiveBarrel, Vector2D.Zero);
            var b2 = fieldMgr.SpawnObject(FieldObjectType.ExplosiveBarrel, new Vector2D(3.0f, 0f));

            int reactions = 0;
            bus.Subscribe<ElementalReactionTriggeredEvent>(_ => reactions++);

            b1.IgniteFuse(0.20f);
            fieldMgr.Update(0.25f, leader, null, grid, null, null, allowAutoSpawn: false);

            Assert.That(b1.IsActive, Is.False);
            Assert.That(mob.IsBurning, Is.True);
            Assert.That(reactions, Is.EqualTo(1));
            Assert.That(b2.IsFusing, Is.True); // Chain-ignited!
        }

        [Test]
        public void FieldObjects_HealingShrine_HealsPartyAndSpeedsUpDownedRevive()
        {
            var bus = new EventBus();
            var wiz = CreateHero(1, CharacterClassType.Wizard, Vector2D.Zero, bus);
            var war = CreateHero(2, CharacterClassType.Warrior, Vector2D.Zero, bus);
            var ran = CreateHero(3, CharacterClassType.Ranger, Vector2D.Zero, bus);
            var party = new ExpeditionParty(wiz, war, ran, warriorUnlocked: true, rangerUnlocked: true, CharacterClassType.Wizard, bus);

            wiz.TakeDamage(100f);
            war.TakeDamage(500f); // Downed

            var fieldMgr = new FieldObjectManager(bus);
            var shrine = fieldMgr.SpawnObject(FieldObjectType.HealingShrine, Vector2D.Zero);

            fieldMgr.Update(1.6f, wiz, party, null, null, null, allowAutoSpawn: false);

            Assert.That(shrine.IsActive, Is.False);
            Assert.That(wiz.CurrentHealth, Is.GreaterThan(150f));
            Assert.That(party.GetReviveTimerRemaining(CharacterClassType.Warrior), Is.GreaterThanOrEqualTo(8.0f));
        }

        [Test]
        public void FieldObjects_PowerPylonAndGoldMagnetObelisk_GrantBuffGoldAndVacuum()
        {
            var bus = new EventBus();
            var leader = CreateHero(1, CharacterClassType.Wizard, Vector2D.Zero, bus);
            var session = new GameSessionEntity(bus);
            session.StartGame();
            var gemMgr = new GemManager(bus);
            var gem = gemMgr.SpawnGem(new Vector2D(8f, 0f), 10);

            var fieldMgr = new FieldObjectManager(bus);
            var pylon = fieldMgr.SpawnObject(FieldObjectType.PowerPylon, Vector2D.Zero);
            var obelisk = fieldMgr.SpawnObject(FieldObjectType.GoldMagnetObelisk, Vector2D.Zero);

            fieldMgr.Update(1.1f, leader, null, null, gemMgr, session, allowAutoSpawn: false);

            Assert.That(pylon.IsAuraActive, Is.True);
            Assert.That(leader.HasFieldPylonBuff, Is.True);
            Assert.That(obelisk.IsActive, Is.False);
            Assert.That(session.GoldEarned, Is.EqualTo(FieldObjectManager.ObeliskBonusGold));
            Assert.That(gem.IsMagnetized, Is.True);
        }

        [Test]
        public void DamageMeterTracker_AggregatesSkillsHeroesReactionsAndComputesMvpTitle()
        {
            var tracker = new DamageMeterTracker();
            tracker.RecordSkillDamage("fireball", CharacterClassType.Wizard, 5000f, true);
            tracker.RecordSkillDamage("slash", CharacterClassType.Warrior, 2000f, false);
            for (int i = 0; i < 12; i++)
            {
                tracker.RecordReactionDamage(ElementalReactionType.Melt, CharacterClassType.Wizard, 300f, isResonance: i % 2 == 0);
            }

            var report = tracker.BuildReport(elapsedSeconds: 10f);

            Assert.That(report.TotalDamage, Is.EqualTo(5000f + 2000f + 3600f).Within(0.1f));
            Assert.That(report.OverallDps, Is.EqualTo(1060f).Within(1f));
            Assert.That(report.TopSkills[0].SkillId, Is.EqualTo("fireball"));
            Assert.That(report.MvpHeroClass, Is.EqualTo(CharacterClassType.Wizard));
            Assert.That(report.MeltCount, Is.EqualTo(12));
            Assert.That(report.ResonanceCount, Is.EqualTo(6));
            Assert.That(report.PlayStyleTitle, Is.EqualTo("원소 연금술사"));
        }

        [Test]
        public void AchievementManager_Registers15MilestonesUnlocksAndClaimsIntoWallet()
        {
            var bus = new EventBus();
            var saveMgr = new UnifiedSaveManager(new MemoryUnifiedSaveStorage());
            var wallet = new SkillTreeManager(saveMgr.CreateSkillTreeStorageAdapter());
            var achMgr = new AchievementManager(saveMgr, bus);

            Assert.That(AchievementRegistry.All.Count, Is.EqualTo(15));

            var unlocked = new List<AchievementUnlockedEvent>();
            bus.Subscribe<AchievementUnlockedEvent>(e => unlocked.Add(e));

            for (int i = 0; i < 10; i++)
            {
                bus.Publish(new ElementalReactionTriggeredEvent(
                    ElementalReactionType.Melt, Vector2D.Zero, 100f, 1, i, false, CharacterClassType.Wizard));
            }

            Assert.That(achMgr.IsUnlocked("reaction_novice"), Is.True);
            Assert.That(unlocked.Count, Is.EqualTo(1));
            Assert.That(achMgr.UnclaimedCount, Is.EqualTo(1));

            var claimRes = achMgr.ClaimAllRewards(wallet);
            Assert.That(claimRes.claimedCount, Is.EqualTo(1));
            Assert.That(claimRes.totalGold, Is.EqualTo(300));
            Assert.That(wallet.GetGoldCount(), Is.EqualTo(300));
            Assert.That(wallet.GetGemCount(GemType.Emerald), Is.EqualTo(2));
            Assert.That(achMgr.UnclaimedCount, Is.EqualTo(0));
            achMgr.Dispose();
        }

        [Test]
        public void EndlessModeSimulation_EscalatesWavesAndRotatesFiveBossesEvery60Seconds()
        {
            var sim = new EndlessModeSimulation(seed: 7);
            var spawnedBosses = new List<MonsterType>();

            for (int sec = 0; sec < 305; sec++)
            {
                var step = sim.Update(1.0f);
                if (step.ShouldSpawnBoss) spawnedBosses.Add(step.BossType);
            }

            Assert.That(sim.CurrentWave, Is.GreaterThanOrEqualTo(11));
            Assert.That(sim.DifficultyHpMultiplier, Is.GreaterThan(4.0f));
            Assert.That(spawnedBosses.Count, Is.EqualTo(5));
            Assert.That(spawnedBosses[3], Is.EqualTo(MonsterType.BossIgnisLord));
            Assert.That(spawnedBosses[4], Is.EqualTo(MonsterType.BossOblivionEmperor));
        }

        [Test]
        public void Act3VolcanoSimulation_MagmaPoolDamagesPlayerAndBurnsMonsters_AndIgnisEnragesAt50Percent()
        {
            var grid = new SpatialGrid2D<MonsterEntity>(2.0f);
            var player = CreateHero(1, CharacterClassType.Wizard, Vector2D.Zero);
            var mob = new MonsterEntity();
            mob.Initialize(1, "MagmaSlime", 500f, 2f, 20f, 10, 10, new Vector2D(1f, 0f), null, MonsterType.MagmaSlime);
            grid.Register(mob);

            float hpBefore = player.CurrentHealth;
            int burned = Act3VolcanoSimulation.ResolveMagmaPoolTick(Vector2D.Zero, 3.0f, 0.5f, player, grid);
            Assert.That(player.CurrentHealth, Is.LessThan(hpBefore));
            Assert.That(burned, Is.EqualTo(1));
            Assert.That(mob.IsBurning, Is.True);

            var sim = new Act3VolcanoSimulation(seed: 1);
            var ignis = new MonsterEntity();
            ignis.InitializeFromDefinition(99, MonsterDefinition.BossIgnisLord, Vector2D.Zero);
            ignis.TakeDamage(ignis.MaxHealth * 0.55f); // Drop below 50%
            var cmd = sim.UpdateBossPattern(ignis, 0.1f);
            Assert.That(cmd.JustEnraged, Is.True);
            Assert.That(cmd.IsEnraged, Is.True);
        }

        [Test]
        public void Act4VoidSimulation_VoidRiftDestructionResetsTagInCooldownsAndOblivionEntersPhase2()
        {
            var bus = new EventBus();
            var grid = new SpatialGrid2D<MonsterEntity>(2.0f);
            var wiz = CreateHero(1, CharacterClassType.Wizard, Vector2D.Zero, bus);
            var war = CreateHero(2, CharacterClassType.Warrior, Vector2D.Zero, bus);
            var ran = CreateHero(3, CharacterClassType.Ranger, Vector2D.Zero, bus);
            var party = new ExpeditionParty(wiz, war, ran, true, true, CharacterClassType.Wizard, bus);

            // Put Warrior Tag-In and Switch on cooldown
            party.TrySwitchLeader(CharacterClassType.Warrior, grid);
            Assert.That(party.GetTagInCooldownRemaining(CharacterClassType.Warrior), Is.GreaterThan(0f));
            Assert.That(party.SwitchCooldownRemaining, Is.GreaterThan(0f));

            var mob = new MonsterEntity();
            mob.Initialize(5, "VoidStalker", 1000f, 3f, 20f, 10, 10, new Vector2D(2f, 0f), bus, MonsterType.VoidStalker);
            grid.Register(mob);

            var sim = new Act4VoidSimulation(seed: 3);
            sim.SpawnVoidRift(Vector2D.Zero, maxHealth: 100f);
            int destroyed = sim.DamageVoidRiftsNear(Vector2D.Zero, 2.0f, 150f, war, party, grid, bus);

            Assert.That(destroyed, Is.EqualTo(1));
            Assert.That(party.GetTagInCooldownRemaining(CharacterClassType.Warrior), Is.EqualTo(0f));
            Assert.That(party.SwitchCooldownRemaining, Is.EqualTo(0f));
            Assert.That(mob.CurrentHealth, Is.LessThan(1000f));

            // Oblivion Phase 2 & Safe Ring Collapse
            var oblivion = new MonsterEntity();
            oblivion.InitializeFromDefinition(100, MonsterDefinition.BossOblivionEmperor, Vector2D.Zero);
            oblivion.TakeDamage(oblivion.MaxHealth * 0.55f);
            var cmd = sim.UpdateBossPattern(oblivion, 0.1f);
            Assert.That(cmd.EnteredPhase2, Is.True);

            war.SetPosition(new Vector2D(10f, 0f)); // Outside 6m safe ring
            bool hit = Act4VoidSimulation.ResolveSafeRingCollapse(Vector2D.Zero, 6.0f, safeInside: true, war, 50f);
            Assert.That(hit, Is.True);
        }

        [Test]
        public void AchievementManager_EvaluateProgress_UnlocksCampaignEndlessAndDpsMilestones()
        {
            var bus = new EventBus();
            var saveMgr = new UnifiedSaveManager(new MemoryUnifiedSaveStorage());
            var achMgr = new AchievementManager(saveMgr, bus);
            var session = new GameSessionEntity(bus);
            session.StartGame(GameAct.Act1, GamePlayMode.EndlessSurvival);
            session.Update(610f);

            saveMgr.RecordActClear(GameAct.Act1);
            saveMgr.RecordActClear(GameAct.Act2);
            saveMgr.RecordActClear(GameAct.Act3);
            saveMgr.RecordActClear(GameAct.Act4);

            var meter = new DamageMeterTracker();
            meter.RecordSkillDamage("meteor_strike", CharacterClassType.Wizard, 520000f, true);

            achMgr.EvaluateProgress(session, meter);

            Assert.That(achMgr.IsUnlocked("act1_conqueror"), Is.True);
            Assert.That(achMgr.IsUnlocked("act2_defender"), Is.True);
            Assert.That(achMgr.IsUnlocked("act3_volcano"), Is.True);
            Assert.That(achMgr.IsUnlocked("act4_void"), Is.True);
            Assert.That(achMgr.IsUnlocked("endless_5min"), Is.True);
            Assert.That(achMgr.IsUnlocked("endless_10min"), Is.True);
            Assert.That(achMgr.IsUnlocked("dps_legend"), Is.True);
            achMgr.Dispose();
        }

        [Test]
        public void UnifiedSaveManager_ResetAllProgression_ClearsPhase5CampaignEndlessAndAchievements()
        {
            var saveMgr = new UnifiedSaveManager(new MemoryUnifiedSaveStorage());
            saveMgr.RecordActClear(GameAct.Act4);
            saveMgr.RecordEndlessRun(350f, 12, 999);
            saveMgr.Data.UnlockedAchievementIds.Add("first_blood");
            saveMgr.Data.ClaimedAchievementIds.Add("first_blood");
            saveMgr.Save();

            saveMgr.ResetAllProgression();

            Assert.That(saveMgr.Data.HighestClearedAct, Is.EqualTo(0));
            Assert.That(saveMgr.Data.Act4ClearCount, Is.EqualTo(0));
            Assert.That(saveMgr.Data.EndlessBestWave, Is.EqualTo(0));
            Assert.That(saveMgr.Data.UnlockedAchievementIds.Count, Is.EqualTo(0));
            Assert.That(saveMgr.Data.ClaimedAchievementIds.Count, Is.EqualTo(0));
        }
    }
}
