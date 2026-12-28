using System;
using System.Collections.Generic;
using NUnit.Framework;
using HappyShoot.Domain.Chests;
using HappyShoot.Domain.Combat;
using HappyShoot.Domain.Common;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.Gems;
using HappyShoot.Domain.LevelDesign;
using HappyShoot.Domain.Leveling;
using HappyShoot.Domain.Meta;
using HappyShoot.Domain.Save;
using HappyShoot.Domain.Session;
using HappyShoot.Domain.Skills;
using HappyShoot.Domain.Skills.Effects;
using HappyShoot.Domain.Skills.Evolution;
using HappyShoot.Domain.Skills.Targeters;
using HappyShoot.Domain.Skills.Triggers;
using HappyShoot.Domain.Spatial;
using HappyShoot.Domain.World;

namespace HappyShoot.Domain.Tests
{
    [TestFixture]
    public class Phase10LevelDesignAndPacingTests
    {
        private sealed class MemoryUnifiedStorage : IUnifiedSaveStorage
        {
            private UnifiedSaveData _saved;
            public bool HasSave() => _saved != null;
            public UnifiedSaveData Load() => _saved;
            public void Save(UnifiedSaveData data) => _saved = data;
            public void Delete() => _saved = null;
        }

        [TearDown]
        public void TearDown()
        {
            MonsterEntity.GlobalChronoStasisActive = false;
        }

        [Test]
        public void PacingSimulator_SixMinuteRun_ReachesHealthyLevelRangeAndLimitedVacuumDrops()
        {
            // Bonus #3: Automated 6-minute (360s) virtual combat simulation validating EXP S-curve + Vacuum scarcity
            var bus = new EventBus();
            var expCfg = new ExpConfig
            {
                BaseRequiredExp = 5,
                ExpGrowthFactor = 0.95f,
                GemExpMultiplier = 1.0f,
                VacuumDropChanceDenominator = 900
            };
            var levelSys = new LevelSystem(bus, startingLevel: 1, config: expCfg);
            var gemMgr = new GemManager(bus, initialCapacity: 600, config: expCfg, seed: 1234);

            int vacuumSpawnCount = 0;
            gemMgr.OnVacuumOrbSpawned += _ => vacuumSpawnCount++;

            int levelAt1Min = 0;
            int levelAt3Min = 0;
            int levelAt6Min = 0;

            // Simulate 360 seconds at 1s steps with realistic Act 1 kill rate (2 kills/s early -> 6 kills/s late)
            for (int sec = 1; sec <= 360; sec++)
            {
                int killsThisSec = sec <= 90 ? 2 : (sec <= 210 ? 4 : 6);
                int expPerKill = sec <= 90 ? 1 : (sec <= 210 ? 3 : 6);

                for (int k = 0; k < killsThisSec; k++)
                {
                    bus.Publish(new MonsterDiedEvent(sec * 10 + k, Vector2D.Zero, expPerKill, 1, MonsterType.Slime, false));
                    levelSys.AddExp(expPerKill);
                }
                gemMgr.Update(Vector2D.Zero, 1.5f, 1.0f);

                if (sec == 60) levelAt1Min = levelSys.Level;
                if (sec == 180) levelAt3Min = levelSys.Level;
                if (sec == 360) levelAt6Min = levelSys.Level;
            }

            // Healthy pacing targets: snappy early hook (Lv4~8), steady mid-game (Lv9~16), climax (Lv15~25)
            Assert.That(levelAt1Min, Is.InRange(4, 9), $"1m level was {levelAt1Min}");
            Assert.That(levelAt3Min, Is.InRange(9, 17), $"3m level was {levelAt3Min}");
            Assert.That(levelAt6Min, Is.InRange(15, 25), $"6m level was {levelAt6Min}");
            Assert.That(vacuumSpawnCount, Is.LessThanOrEqualTo(4), $"Too many vacuums in 6m: {vacuumSpawnCount}");
        }

        [Test]
        public void LevelSystem_ThreeTierSCurve_PreservesEarlyHookAndAcceleratesMidLate()
        {
            var cfg = new ExpConfig { BaseRequiredExp = 5, ExpGrowthFactor = 0.95f };
            var sys = new LevelSystem(null, 1, cfg);

            int reqLv1 = sys.CalculateRequiredExp(1);
            int reqLv6 = sys.CalculateRequiredExp(6);
            int reqLv12 = sys.CalculateRequiredExp(12);
            int reqLv20 = sys.CalculateRequiredExp(20);

            Assert.That(LevelSystem.GetPacingTier(3), Is.EqualTo(1));
            Assert.That(LevelSystem.GetPacingTier(12), Is.EqualTo(2));
            Assert.That(LevelSystem.GetPacingTier(20), Is.EqualTo(3));
            Assert.That(reqLv1, Is.GreaterThanOrEqualTo(8));
            Assert.That(reqLv12, Is.GreaterThan(reqLv6 * 3));
            Assert.That(reqLv20, Is.GreaterThan(reqLv12 * 3));
        }

        [Test]
        public void GemManager_VacuumDrop_RespectsCooldownAndMaxConcurrentCap()
        {
            var bus = new EventBus();
            var gemMgr = new GemManager(bus, initialCapacity: 64, seed: 42)
            {
                VacuumDropChanceDenominator = 1, // 100% roll to test guards deterministically
                VacuumDropCooldownSeconds = 75.0f,
                MaxConcurrentVacuumOrbs = 1
            };

            // 1st kill drops 1 vacuum orb and starts 75s cooldown
            bus.Publish(new MonsterDiedEvent(1, new Vector2D(5f, 0f), 1, 1, MonsterType.Slime, false));
            Assert.That(gemMgr.ActiveVacuumOrbCount, Is.EqualTo(1));
            Assert.That(gemMgr.VacuumDropCooldownRemaining, Is.GreaterThan(70f));

            // Next 20 kills during cooldown must NOT spawn any additional vacuum orbs
            for (int i = 2; i <= 21; i++)
            {
                bus.Publish(new MonsterDiedEvent(i, new Vector2D(6f, 0f), 1, 1, MonsterType.Slime, false));
            }
            Assert.That(gemMgr.ActiveVacuumOrbCount, Is.EqualTo(1));

            // Pick up the orb and advance 76s -> next kill drops again
            gemMgr.Update(new Vector2D(5f, 0f), 2.0f, 76.0f);
            Assert.That(gemMgr.ActiveVacuumOrbCount, Is.EqualTo(0));
            bus.Publish(new MonsterDiedEvent(22, new Vector2D(5f, 0f), 1, 1, MonsterType.Slime, false));
            Assert.That(gemMgr.ActiveVacuumOrbCount, Is.EqualTo(1));
        }

        [Test]
        public void FieldObjectManager_Obelisk_UsesLocalizedRadiusInsteadOfInfiniteMap()
        {
            var bus = new EventBus();
            var leader = new PlayerEntity(1, CharacterStats.Default, Vector2D.Zero, bus);
            var session = new GameSessionEntity(bus);
            session.StartGame();
            var gemMgr = new GemManager(bus);
            var nearGem = gemMgr.SpawnGem(new Vector2D(10f, 0f), 5);
            var farGem = gemMgr.SpawnGem(new Vector2D(30f, 0f), 5);

            var fieldMgr = new FieldObjectManager(bus, seed: 7);
            fieldMgr.SpawnObject(FieldObjectType.GoldMagnetObelisk, Vector2D.Zero);
            fieldMgr.Update(1.0f, leader, null, null, gemMgr, session, allowAutoSpawn: false);

            Assert.That(nearGem.IsMagnetized, Is.True);
            Assert.That(farGem.IsMagnetized, Is.False);
        }

        [Test]
        public void EnemyProjectileSimulation_MirrorReflector_BouncesMissilesIntoMonstersWithBonusDamage()
        {
            var bus = new EventBus();
            var grid = new SpatialGrid2D<MonsterEntity>(4f);
            var spawner = new MonsterSpawner(grid, bus);
            var player = new PlayerEntity(1, CharacterStats.Default, Vector2D.Zero, bus);
            player.SetMirrorReflector(duration: 10f, radius: 2.3f, damageMultiplier: 2.5f);

            var monster = spawner.SpawnMonster("Skeleton", 120f, 2f, 10f, 2, 2, new Vector2D(5f, 0f), MonsterType.Skeleton);
            var sim = new EnemyProjectileSimulation(16);

            int reflectedEvents = 0;
            bus.Subscribe<ProjectileReflectedEvent>(_ => reflectedEvents++);

            // Spawn enemy projectile approaching player at x = 1.8m heading left (-X)
            int slotIdx = sim.Spawn(new Vector2D(1.8f, 0f), Vector2D.Left, speed: 5f, damage: 20f, lifetime: 4f, hitRadiusSqr: 0.25f, EnemyProjectileKind.Bone);

            // Step 1: enters MirrorReflector radius -> flips to reflected homing missile!
            sim.Update(0.05f, player, null, null, grid, bus, enemyTimeScale: 1.0f);
            Assert.That(reflectedEvents, Is.EqualTo(1));
            Assert.That(player.CurrentHealth, Is.EqualTo(player.Stats.MaxHealth));
            Assert.That(sim.GetSlot(slotIdx).IsReflected, Is.True);
            Assert.That(sim.GetSlot(slotIdx).Velocity.X, Is.GreaterThan(0f));

            // Step 2: flies into monster at (5,0) and deals boosted 2.5x damage (50+)
            for (int step = 0; step < 30 && sim.ActiveCount > 0; step++)
            {
                sim.Update(0.05f, player, null, null, grid, bus, enemyTimeScale: 1.0f);
            }

            Assert.That(monster.CurrentHealth, Is.LessThan(80f));
        }

        [Test]
        public void BattleEventDirector_ChronoStasis_SlowsEnemiesAndDetonatesStoredDamageOnRelease()
        {
            var bus = new EventBus();
            var grid = new SpatialGrid2D<MonsterEntity>(4f);
            var spawner = new MonsterSpawner(grid, bus);
            var player = new PlayerEntity(1, CharacterStats.Default, Vector2D.Zero, bus);
            var session = new GameSessionEntity(bus);
            session.StartGame();
            var monster = spawner.SpawnMonster("Golem", 500f, 2f, 10f, 4, 4, new Vector2D(4f, 0f), MonsterType.Golem);

            var director = new BattleEventDirector(bus, seed: 1);
            int burstCount = 0;
            float burstDmg = 0f;
            bus.Subscribe<ChronoBurstDetonatedEvent>(e => { burstCount = e.AffectedMonsters; burstDmg = e.TotalBurstDamage; });

            director.ActivateRuleBreaker(BattleRuleBreakerType.ChronoStasis, Vector2D.Zero, player, spawner, session);
            Assert.That(director.IsChronoStasisActive, Is.True);
            Assert.That(director.EnemyTimeScale, Is.EqualTo(0.10f).Within(0.01f));

            // Deal 100 damage during ChronoStasis -> stores 50 delayed burst damage
            monster.TakeDamage(100f);
            Assert.That(monster.ChronoStoredDamage, Is.EqualTo(50f).Within(0.1f));
            float hpBeforeRelease = monster.CurrentHealth;

            // Advance past 6s duration -> triggers ChronoBurst detonation!
            director.Update(6.5f, player, spawner, session, allowWeatherCycle: false);
            Assert.That(director.IsChronoStasisActive, Is.False);
            Assert.That(burstCount, Is.EqualTo(1));
            Assert.That(burstDmg, Is.EqualTo(50f).Within(0.1f));
            Assert.That(monster.CurrentHealth, Is.LessThan(hpBeforeRelease));
        }

        [Test]
        public void BattleEventDirector_OverdriveSingularityAndCursedShrine_ExecuteCleanly()
        {
            var bus = new EventBus();
            var grid = new SpatialGrid2D<MonsterEntity>(4f);
            var spawner = new MonsterSpawner(grid, bus);
            var player = new PlayerEntity(1, CharacterStats.Default, Vector2D.Zero, bus);
            var session = new GameSessionEntity(bus);
            session.StartGame();
            var director = new BattleEventDirector(bus, seed: 5);

            // 1) OverdriveFrenzy
            director.ActivateRuleBreaker(BattleRuleBreakerType.OverdriveFrenzy, Vector2D.Zero, player, spawner, session);
            Assert.That(player.HasOverdriveFrenzy, Is.True);
            Assert.That(player.BonusExtraProjectiles, Is.EqualTo(1));
            Assert.That(player.EffectiveCooldownReduction, Is.GreaterThanOrEqualTo(0.50f));

            // 2) SingularityCore pulls and detonates nearby monster
            var mob = spawner.SpawnMonster("Slime", 1000f, 1f, 5f, 1, 1, new Vector2D(8f, 0f), MonsterType.Slime);
            director.ActivateRuleBreaker(BattleRuleBreakerType.SingularityCore, Vector2D.Zero, player, spawner, session);
            director.Update(1.0f, player, spawner, session, allowWeatherCycle: false);
            Assert.That(mob.Position.X, Is.LessThan(8f));
            director.Update(4.5f, player, spawner, session, allowWeatherCycle: false);
            Assert.That(mob.CurrentHealth, Is.LessThan(1000f));

            // 3) CursedShrine spawns 3 pact elites and awards 250G on clearing all 3
            int elitesSpawned = 0;
            bool rewardCallback = false;
            director.OnSpawnCursedEliteRequested = (pos, affix) =>
            {
                elitesSpawned++;
                var e = spawner.SpawnMonster("Elite", 100f, 2f, 10f, 5, 5, pos, MonsterType.Skeleton);
                e.ApplyEliteAffix(affix, isCursedPact: true);
                return e;
            };
            director.OnMajorEventRewardRequested = (_, isShrine) => { if (isShrine) rewardCallback = true; };

            director.ActivateRuleBreaker(BattleRuleBreakerType.CursedShrine, Vector2D.Zero, player, spawner, session);
            Assert.That(elitesSpawned, Is.EqualTo(3));
            Assert.That(director.CursedElitesRemaining, Is.EqualTo(3));
            director.NotifyCursedEliteKilled(Vector2D.Zero, session);
            director.NotifyCursedEliteKilled(Vector2D.Zero, session);
            director.NotifyCursedEliteKilled(Vector2D.Zero, session);
            Assert.That(rewardCallback, Is.True);
            Assert.That(session.GoldEarned, Is.GreaterThanOrEqualTo(250));
        }

        [Test]
        public void FeverGaugeSystem_ChargesOnKillsAndTriggersAwakeningFever()
        {
            var bus = new EventBus();
            var player = new PlayerEntity(1, CharacterStats.Default, Vector2D.Zero, bus);
            var fever = new FeverGaugeSystem(bus);

            // 16 elite kills * 6.5 = 104 >= 100 triggers 1st Awakening Fever
            for (int i = 0; i < 16; i++) fever.RegisterKill(isBoss: false, isElite: true, player);

            Assert.That(fever.IsFeverActive, Is.True);
            Assert.That(player.HasFeverBuff, Is.True);
            Assert.That(fever.FeverTriggerCount, Is.EqualTo(1));

            // After 10.5s Fever ends and enters 18s post-Fever cooldown
            fever.Update(10.5f, player);
            Assert.That(fever.IsFeverActive, Is.False);
            Assert.That(fever.IsOnCooldown, Is.True);
            Assert.That(fever.RequiredCharge, Is.EqualTo(125f).Within(0.01f));

            // Kills during cooldown must NOT refill the gauge
            fever.RegisterKill(isBoss: true, isElite: false, player);
            Assert.That(fever.Charge, Is.EqualTo(0f));

            // After cooldown completes, gauge accepts kills again
            fever.Update(FeverGaugeSystem.PostFeverCooldownSeconds + 0.5f, player);
            Assert.That(fever.IsOnCooldown, Is.False);
            fever.RegisterKill(isBoss: true, isElite: false, player);
            Assert.That(fever.Charge, Is.GreaterThan(0f));
        }

        [Test]
        public void SkillRewardManager_EvolutionLevelGate_AndRaritySpikes_WorkAsDesigned()
        {
            var bus = new EventBus();
            var evoMgr = new SkillEvolutionManager(bus);
            evoMgr.RegisterRecipe(new SkillEvolutionRecipe("slash", "passive_fang", "blood_eater", "Blood Eater",
                () => new CompositeSkill("blood_eater", "Blood Eater", new CooldownTrigger(0.8f), new ClosestEnemyTargeter(), new BloodEaterEffect())));

            var relicMgr = new RelicManager(bus, seed: 3);
            var rewardMgr = new SkillRewardManager(evoMgr, seed: 9)
            {
                MinEvolutionPlayerLevel = 12,
                EnableRaritySpikes = true,
                ActiveRelicManager = relicMgr
            };
            rewardMgr.RegisterSkill("slash", "Slash", "Base", () => new CompositeSkill("slash", "Slash", new CooldownTrigger(1f), new ClosestEnemyTargeter(), new GreatswordSlashEffect()));
            rewardMgr.RegisterPassive("passive_fang", "Fang", "+AP", 5, (p, lv) => { });

            var player = new PlayerEntity(1, CharacterStats.Default, Vector2D.Zero, bus);
            var slash = new CompositeSkill("slash", "Slash", new CooldownTrigger(1f), new ClosestEnemyTargeter(), new GreatswordSlashEffect());
            while (!slash.IsMaxLevel) slash.LevelUp();
            player.AddSkill(slash);
            player.AddPassive("passive_fang");

            // At Lv 5 (non-chest), evolution is gated!
            var early = rewardMgr.RollRewards(player, 3, null, playerLevel: 5, isChestRoll: false);
            Assert.That(early.Exists(o => o.Category == RewardCategory.EvolveSkill), Is.False);

            // At Lv 12 OR chest roll, evolution unlocks!
            var lv12 = rewardMgr.RollRewards(player, 3, null, playerLevel: 12, isChestRoll: false);
            Assert.That(lv12.Exists(o => o.Category == RewardCategory.EvolveSkill), Is.True);

            var chestRoll = rewardMgr.RollRewards(player, 3, null, playerLevel: 5, isChestRoll: true);
            Assert.That(chestRoll.Exists(o => o.Category == RewardCategory.EvolveSkill), Is.True);
        }

        [Test]
        public void TreasureChest_JackpotRoulette_SupportsFiveStarMegaJackpot()
        {
            var bus = new EventBus();
            var player = new PlayerEntity(1, CharacterStats.Default, Vector2D.Zero, bus);
            var rewardMgr = new SkillRewardManager(null, seed: 42);
            rewardMgr.RegisterPassive("p1", "P1", "D1", 5, (p, lv) => { });
            rewardMgr.RegisterPassive("p2", "P2", "D2", 5, (p, lv) => { });
            rewardMgr.RegisterPassive("p3", "P3", "D3", 5, (p, lv) => { });
            rewardMgr.RegisterPassive("p4", "P4", "D4", 5, (p, lv) => { });
            rewardMgr.RegisterPassive("p5", "P5", "D5", 5, (p, lv) => { });

            TreasureChestOpenedEvent captured = default;
            bus.Subscribe<TreasureChestOpenedEvent>(e => captured = e);

            var chest = new TreasureChestEntity();
            chest.Initialize(1, Vector2D.Zero, bonusGold: 100, eventBus: bus);
            var rewards = chest.OpenJackpot(player, rewardMgr, forcedTier: 5);

            Assert.That(captured.JackpotTier, Is.EqualTo(5));
            Assert.That(captured.BonusGold, Is.EqualTo(200)); // 2x gold on 5-star jackpot
            Assert.That(rewards.Count, Is.EqualTo(5));
        }

        [Test]
        public void RelicManager_StarterUnlocks_EquipCapThree_AndRuleHooks_Work()
        {
            var bus = new EventBus();
            var player = new PlayerEntity(1, CharacterStats.Default, Vector2D.Zero, bus);
            var fever = new FeverGaugeSystem(bus);
            var relics = new RelicManager(bus, seed: 7);

            Assert.That(relics.AllRelics.Count, Is.EqualTo(18));
            Assert.That(relics.UnlockedCount, Is.EqualTo(4));

            Assert.That(relics.TryEquipRelic(RelicIds.PrismCounterCharm, player, fever), Is.True);
            Assert.That(relics.TryEquipRelic(RelicIds.BerserkerHeart, player, fever), Is.True);
            Assert.That(relics.TryEquipRelic(RelicIds.FlameDashBoots, player, fever), Is.True);
            // 4th equip blocked by 3-slot cap
            Assert.That(relics.TryEquipRelic(RelicIds.VolatileCorpses, player, fever), Is.False);

            // Prism Counter Charm auto-reflects 1 incoming projectile within 2.5m
            bool autoReflected = player.TryReflectEnemyProjectile(new Vector2D(1.5f, 0f), out _, out float dmgMult);
            Assert.That(autoReflected, Is.True);
            Assert.That(dmgMult, Is.GreaterThanOrEqualTo(2.0f));
            // Immediate second shot within 10s cooldown is NOT reflected
            Assert.That(player.TryReflectEnemyProjectile(new Vector2D(1.5f, 0f), out _, out _), Is.False);
        }

        [Test]
        public void AscensionContract_MetaShopTierCap_RunBounties_AndSaveSchemaV4_Work()
        {
            // 1) Ascension scaling & progressive MetaShop cap
            var t0 = AscensionContract.ForTier(0);
            var t5 = AscensionContract.ForTier(5);
            Assert.That(t5.MonsterHpMult, Is.GreaterThan(t0.MonsterHpMult * 2.0f));
            Assert.That(t5.GoldRewardMult, Is.EqualTo(2.5f).Within(0.01f));

            var metaShop = new MetaShopManager(new MemorySaveStorage(new MetaUpgradeSaveData { TotalGold = 50000 }))
            {
                EffectiveMaxLevelResolver = (id, baseMax) => AscensionContract.GetMetaUpgradeCap(id, baseMax, highestClearedAct: 0, highestAscensionCleared: 0)
            };
            // Max Health base max 10 -> Act 0 cap is 4
            Assert.That(metaShop.GetEffectiveMaxLevel(MetaUpgradeApplier.UpgradeHealth), Is.EqualTo(4));
            for (int i = 0; i < 4; i++) Assert.That(metaShop.TryPurchaseUpgrade(MetaUpgradeApplier.UpgradeHealth), Is.True);
            Assert.That(metaShop.TryPurchaseUpgrade(MetaUpgradeApplier.UpgradeHealth), Is.False);

            // 2) Schema v3 -> v4 migration & RunBounties completion
            var storage = new MemoryUnifiedStorage();
            storage.Save(new UnifiedSaveData { SchemaVersion = 3, HighestClearedAct = 1 });
            var saveMgr = new UnifiedSaveManager(storage);
            Assert.That(saveMgr.Data.SchemaVersion, Is.EqualTo(4));
            Assert.That(saveMgr.Data.HighestAscensionUnlocked, Is.EqualTo(1));
            Assert.That(saveMgr.Data.UnlockedRelicIds.Count, Is.GreaterThanOrEqualTo(4));

            var bus = new EventBus();
            var session = new GameSessionEntity(bus);
            session.StartGame();
            var bounties = new RunBountyManager(bus, seed: 11);
            bounties.BindRuntime(session, saveMgr);
            Assert.That(bounties.ActiveBounties.Count, Is.EqualTo(3));

            var first = bounties.ActiveBounties[0];
            bounties.RecordProgress(first.Metric, first.TargetCount);
            Assert.That(first.IsCompleted, Is.True);
            Assert.That(bounties.CompletedCountThisRun, Is.EqualTo(1));
            Assert.That(saveMgr.Data.TotalBountiesCompleted, Is.EqualTo(1));
            Assert.That(session.GoldEarned, Is.EqualTo(first.GoldReward));
        }

        [Test]
        public void AppVersion_UpdatedToV111()
        {
            var ver = Version.Parse(AppVersion.Current.TrimStart('v'));
            Assert.That(ver, Is.GreaterThanOrEqualTo(new Version(1, 1, 1)));
            Assert.That(AppVersion.VersionText, Does.Contain(AppVersion.Current));
        }
    }
}
