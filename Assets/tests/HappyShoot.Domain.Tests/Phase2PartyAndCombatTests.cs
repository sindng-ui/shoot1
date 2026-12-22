using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.Forge;
using HappyShoot.Domain.Leveling;
using HappyShoot.Domain.Progression;
using HappyShoot.Domain.Projectiles;
using HappyShoot.Domain.Session;
using HappyShoot.Domain.Skills;
using HappyShoot.Domain.Skills.Effects;
using HappyShoot.Domain.Skills.Evolution;
using HappyShoot.Domain.Skills.Targeters;
using HappyShoot.Domain.Skills.Triggers;
using HappyShoot.Domain.Spatial;

namespace HappyShoot.Domain.Tests
{
    [TestFixture]
    public class Phase2PartyAndCombatTests
    {
        private static MonsterEntity SpawnTestMonster(SpatialGrid2D<MonsterEntity> grid, int id, Vector2D pos, float hp = 200f, EventBus bus = null)
        {
            var m = new MonsterEntity();
            m.Initialize(id, "TestSlime", hp, 2f, 10f, 5, 5, pos, bus);
            grid.Register(m);
            return m;
        }

        [Test]
        public void RuneSystem_MaxLevel10_BlocksUpgradeBeyondCap()
        {
            var wallet = new SkillTreeSaveData { RubyCount = 9999, EmeraldCount = 9999, AmethystCount = 9999 };
            var runeMgr = new RuneManager(new ForgeSaveData());
            RuneRegistry.RegisterAll(runeMgr);

            Assert.That(runeMgr.TryUnlockRune("rune_rapid", wallet), Is.True);
            for (int lv = 1; lv < RuneDefinition.DefaultMaxLevel; lv++)
            {
                Assert.That(runeMgr.TryUpgradeRune("rune_rapid", wallet), Is.True);
            }

            Assert.That(runeMgr.GetLevel("rune_rapid"), Is.EqualTo(RuneDefinition.DefaultMaxLevel));
            Assert.That(runeMgr.IsMaxLevel("rune_rapid"), Is.True);
            Assert.That(runeMgr.TryUpgradeRune("rune_rapid", wallet), Is.False);
        }

        [Test]
        public void RuneSystem_EvolutionInheritance_CopiesRuneFromBaseToEvolvedSkill()
        {
            var bus = new EventBus();
            var wallet = new SkillTreeSaveData { RubyCount = 50, EmeraldCount = 50, AmethystCount = 50 };
            var runeMgr = new RuneManager(new ForgeSaveData());
            RuneRegistry.RegisterAll(runeMgr);
            runeMgr.TryUnlockRune("rune_power", wallet);
            runeMgr.EquipRune("fireball", "rune_power");

            var player = PlayerClassFactory.CreatePlayer(1, CharacterClassType.Wizard, Vector2D.Zero, bus, "fireball");
            var fbSkill = (CompositeSkill)player.GetSkill("fireball");
            fbSkill.Rune = runeMgr.GetModifiersForSkill("fireball");
            while (!fbSkill.IsMaxLevel) fbSkill.LevelUp();
            player.AddPassive("passive_rune");

            var evoMgr = new SkillEvolutionManager(bus);
            evoMgr.RegisterRecipe(new SkillEvolutionRecipe(
                "fireball", "passive_rune", "meteor_strike", "Inferno Fireball",
                () => new CompositeSkill("meteor_strike", "Inferno Fireball", new CooldownTrigger(1.2f), new ClosestEnemyTargeter(), new MeteorStrikeEffect())));

            var ready = evoMgr.GetAvailableEvolutions(player);
            Assert.That(evoMgr.EvolveSkill(player, ready[0]), Is.True);

            var evolved = (CompositeSkill)player.GetSkill("meteor_strike");
            Assert.That(evolved, Is.Not.Null);
            Assert.That(evolved.Rune.IsActive, Is.True);
            Assert.That(evolved.Rune.RuneId, Is.EqualTo("rune_power"));
            Assert.That(runeMgr.GetModifiersForSkill("meteor_strike").RuneId, Is.EqualTo("rune_power"));
        }

        [Test]
        public void RuneSystem_LeechChainDetonateAndChaosRunes_ExecuteViaCombatHitResolver()
        {
            var bus = new EventBus();
            var grid = new SpatialGrid2D<MonsterEntity>(4f);
            var player = PlayerClassFactory.CreatePlayer(1, CharacterClassType.Warrior, Vector2D.Zero, bus);
            player.TakeDamage(50f);
            float hpBefore = player.CurrentHealth;

            var specialRune = new RuneModifiers
            {
                RuneId = "test_combo",
                RuneLevel = 1,
                DamageMultiplier = 1f,
                CooldownMultiplier = 1f,
                AreaMultiplier = 1f,
                LifeStealPercent = 0.10f,
                ChainChance = 1.0f,
                DeathExplosionPercent = 0.50f
            };

            var m1 = SpawnTestMonster(grid, 400, new Vector2D(1f, 0f), 30f, bus);
            var m2 = SpawnTestMonster(grid, 401, new Vector2D(2f, 0f), 300f, bus);
            CombatHitResolver.ResolveHit(player, m1, 50f, DamageType.Default, Vector2D.Zero, grid, bus, specialRune, "slash");

            Assert.That(player.CurrentHealth, Is.GreaterThan(hpBefore));
            Assert.That(m1.IsDead, Is.True);
            Assert.That(m2.CurrentHealth, Is.LessThan(250f));

            var chaosRune = new RuneModifiers { RuneId = "rune_chaos", RuneLevel = 1, DamageMultiplier = 1f, AreaMultiplier = 1f, ChaosMinMult = 0.90f, ChaosMaxMult = 1.40f };
            var rng = new Random(12345);
            float sample1 = chaosRune.ApplyDamage(100f, rng);
            float sample2 = chaosRune.ApplyDamage(100f, rng);
            Assert.That(sample1, Is.InRange(90f, 140f));
            Assert.That(sample1, Is.Not.EqualTo(sample2));
        }

        [Test]
        public void RuneSystem_SplitAndPierceRunes_ApplyAcrossSkills()
        {
            var bus = new EventBus();
            var grid = new SpatialGrid2D<MonsterEntity>(4f);
            var projMgr = new ProjectileManager(32, bus);
            var ranger = PlayerClassFactory.CreatePlayer(3, CharacterClassType.Ranger, Vector2D.Zero, bus);

            var splitPierce = new RuneModifiers
            {
                RuneId = "rune_split",
                RuneLevel = 1,
                DamageMultiplier = 1f,
                CooldownMultiplier = 1f,
                AreaMultiplier = 1f,
                ExtraProjectiles = 2,
                ExtraPierceCount = 2
            };

            var ctx = new SkillContext
            {
                CasterEntity = ranger,
                CasterPosition = Vector2D.Zero,
                BaseDamage = 10f,
                AreaMultiplier = 1f,
                SpeedMultiplier = 1f,
                TargetGrid = grid,
                ProjectileManager = projMgr,
                EventBus = bus,
                ActiveRune = splitPierce
            };

            var bow = new PiercingArrowEffect(20f, 16f, arrowCount: 1, pierceCount: 2);
            bow.ApplyEffect(ctx, new List<Vector2D> { new Vector2D(5f, 0f) });
            Assert.That(projMgr.ActiveCount, Is.EqualTo(3));
            Assert.That(projMgr.ActiveProjectiles[0].RemainingPierce, Is.EqualTo(5));
        }

        [Test]
        public void ExpeditionParty_SwitchLeader_RespectsCooldownExecutesTagInAndSyncsPosition()
        {
            var bus = new EventBus();
            var grid = new SpatialGrid2D<MonsterEntity>(4f);
            var wiz = PlayerClassFactory.CreatePlayer(1, CharacterClassType.Wizard, new Vector2D(5f, 3f), bus);
            var war = PlayerClassFactory.CreatePlayer(2, CharacterClassType.Warrior, Vector2D.Zero, bus);
            var ran = PlayerClassFactory.CreatePlayer(3, CharacterClassType.Ranger, Vector2D.Zero, bus);
            var party = new ExpeditionParty(wiz, war, ran, warriorUnlocked: true, rangerUnlocked: true, CharacterClassType.Wizard, bus);

            var enemy = SpawnTestMonster(grid, 500, new Vector2D(6f, 3f), 300f, bus);
            bool switchedEvent = false;
            bool tagInEvent = false;
            bus.Subscribe<LeaderSwitchedEvent>(e => switchedEvent = e.NewLeader == CharacterClassType.Warrior && e.TagInTriggered);
            bus.Subscribe<TagInSkillExecutedEvent>(_ => tagInEvent = true);

            Assert.That(party.TrySwitchLeader(CharacterClassType.Warrior, grid), Is.True);
            Assert.That(party.ActiveLeaderClass, Is.EqualTo(CharacterClassType.Warrior));
            Assert.That(war.Position.X, Is.EqualTo(5f).Within(0.01f));
            Assert.That(war.HasActiveTagSynergyBuff, Is.True);
            Assert.That(switchedEvent, Is.True);
            Assert.That(tagInEvent, Is.True);
            Assert.That(enemy.CurrentHealth, Is.LessThan(300f));

            Assert.That(party.TrySwitchLeader(CharacterClassType.Ranger, grid), Is.False);

            party.Update(2.6f, grid);
            Assert.That(party.CycleNextLeader(grid), Is.True);
            Assert.That(party.ActiveLeaderClass, Is.EqualTo(CharacterClassType.Ranger));
        }

        [Test]
        public void ExpeditionParty_SharedPassiveSync_AndOffFieldHpRegen()
        {
            var bus = new EventBus();
            var grid = new SpatialGrid2D<MonsterEntity>(4f);
            var wiz = PlayerClassFactory.CreatePlayer(1, CharacterClassType.Wizard, Vector2D.Zero, bus);
            var war = PlayerClassFactory.CreatePlayer(2, CharacterClassType.Warrior, Vector2D.Zero, bus);
            var ran = PlayerClassFactory.CreatePlayer(3, CharacterClassType.Ranger, Vector2D.Zero, bus);
            var party = new ExpeditionParty(wiz, war, ran, warriorUnlocked: true, rangerUnlocked: true, CharacterClassType.Wizard, bus);

            var passiveDef = new PassiveDefinition("passive_armor", "Iron Armor", "+5 ARM", 5, (p, lv) =>
            {
                var s = p.Stats;
                p.Stats = new CharacterStats(s.MaxHealth, s.HealthRegen, s.MoveSpeed, s.AttackPowerMultiplier, s.Armor + 5f, s.CritChance, s.CritDamageMultiplier, s.CooldownReduction, s.AreaMultiplier, s.ProjectileSpeedMultiplier, s.ExtraProjectiles, s.PickupRadius);
            });
            wiz.AddOrUpgradePassive("passive_armor", 5);
            passiveDef.ApplyLevel(wiz, 1);
            party.SyncSharedPassiveToAll("passive_armor", passiveDef);

            Assert.That(war.GetPassiveLevel("passive_armor"), Is.EqualTo(1));
            Assert.That(ran.GetPassiveLevel("passive_armor"), Is.EqualTo(1));

            war.TakeDamage(40f);
            float warHpBefore = war.CurrentHealth;
            party.Update(2.0f, grid);
            Assert.That(war.CurrentHealth, Is.GreaterThan(warHpBefore));
        }

        [Test]
        public void ExpeditionParty_AutoSwapOnLeaderKO_AndGameOverOnlyOnPartyWipe()
        {
            var bus = new EventBus();
            var grid = new SpatialGrid2D<MonsterEntity>(4f);
            var wiz = PlayerClassFactory.CreatePlayer(1, CharacterClassType.Wizard, Vector2D.Zero, bus);
            var war = PlayerClassFactory.CreatePlayer(2, CharacterClassType.Warrior, Vector2D.Zero, bus);
            var ran = PlayerClassFactory.CreatePlayer(3, CharacterClassType.Ranger, Vector2D.Zero, bus);
            var party = new ExpeditionParty(wiz, war, ran, warriorUnlocked: true, rangerUnlocked: false, CharacterClassType.Wizard, bus);

            int playerDiedEvents = 0;
            bus.Subscribe<PlayerDiedEvent>(_ => playerDiedEvents++);

            wiz.TakeDamage(9999f);
            party.Update(0.05f, grid);
            Assert.That(party.ActiveLeaderClass, Is.EqualTo(CharacterClassType.Warrior));
            Assert.That(playerDiedEvents, Is.EqualTo(0));

            war.Update(2.0f, grid);
            war.TakeDamage(9999f);
            party.Update(0.05f, grid);
            Assert.That(playerDiedEvents, Is.EqualTo(1));
        }

        [Test]
        public void CompanionEntity_WizardType_InitializesAndLearnsWizardSkills()
        {
            var owner = PlayerClassFactory.CreatePlayer(2, CharacterClassType.Warrior, Vector2D.Zero);
            var wizardComp = new CompanionEntity(CompanionType.Wizard, owner, Vector2D.Zero);

            Assert.That(wizardComp.Skills.Count, Is.EqualTo(1));
            Assert.That(wizardComp.Skills[0].SkillId, Is.EqualTo("fireball"));

            Assert.That(wizardComp.LearnNewSkillRandomly(new Random(7)), Is.True);
            Assert.That(wizardComp.Skills.Count, Is.EqualTo(2));
        }

        [Test]
        public void SkillRewardManager_Passive6SlotCap_EvolutionSynergyAndMaxFallback()
        {
            var rewardMgr = new SkillRewardManager(seed: 42);
            var wiz = PlayerClassFactory.CreatePlayer(1, CharacterClassType.Wizard, Vector2D.Zero, null, "fireball");

            for (int i = 1; i <= 8; i++)
            {
                string id = $"passive_p{i}";
                rewardMgr.RegisterPassive(id, $"P{i}", "desc", 1, (p, lv) => { }, i == 1 ? new[] { "fireball" } : null);
            }

            for (int i = 1; i <= 6; i++) wiz.AddOrUpgradePassive($"passive_p{i}", 1);

            var fb = wiz.GetSkill("fireball");
            while (!fb.IsMaxLevel) fb.LevelUp();

            var rewards = rewardMgr.RollRewards(wiz, count: 3);
            Assert.That(rewards.Count, Is.EqualTo(3));
            Assert.That(rewards.Any(r => r.Id == "passive_p7" || r.Id == "passive_p8"), Is.False);
            Assert.That(rewards.All(r => r.Category == RewardCategory.ConsumableBonus), Is.True);
        }

        [Test]
        public void GameSession_TrySpendGold_DeductsAndPublishesEvent()
        {
            var bus = new EventBus();
            var session = new GameSessionEntity(bus);
            session.StartGame();
            session.AddGold(200);

            int lastDelta = 0;
            bus.Subscribe<GoldGainedEvent>(e => lastDelta = e.AddedGold);

            Assert.That(session.TrySpendGold(50), Is.True);
            Assert.That(session.GoldEarned, Is.EqualTo(150));
            Assert.That(lastDelta, Is.EqualTo(-50));

            Assert.That(session.TrySpendGold(500), Is.False);
            Assert.That(session.GoldEarned, Is.EqualTo(150));
        }
    }
}
