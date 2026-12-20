using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using HappyShoot.Domain.Common;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.Forge;
using HappyShoot.Domain.Leveling;
using HappyShoot.Domain.Meta;
using HappyShoot.Domain.Progression;
using HappyShoot.Domain.Projectiles;
using HappyShoot.Domain.Save;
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
    public class Phase2ProgressionAndPartyTests
    {
        private static MonsterEntity SpawnTestMonster(SpatialGrid2D<MonsterEntity> grid, int id, Vector2D pos, float hp = 200f, EventBus bus = null)
        {
            var m = new MonsterEntity();
            m.Initialize(id, "TestSlime", hp, 2f, 10f, 5, 5, pos, bus);
            grid.Register(m);
            return m;
        }

        [Test]
        public void AppVersion_UpdatedToV060()
        {
            var currentVersion = Version.Parse(AppVersion.Current.TrimStart('v'));
            Assert.That(currentVersion, Is.GreaterThanOrEqualTo(new Version(0, 6, 0)));
            Assert.That(AppVersion.VersionText, Does.Contain(AppVersion.Current));
        }

        [Test]
        public void SkillTreeRegistry_Registers54NodesAcross3Classes()
        {
            var mgr = new SkillTreeManager(new MemorySkillTreeStorage());
            SkillTreeRegistry.RegisterAll(mgr);

            Assert.That(mgr.NodeDefs.Count, Is.EqualTo(54));
            Assert.That(mgr.NodeDefs.Values.Count(n => n.ClassType == CharacterClassType.Wizard), Is.EqualTo(18));
            Assert.That(mgr.NodeDefs.Values.Count(n => n.ClassType == CharacterClassType.Warrior), Is.EqualTo(18));
            Assert.That(mgr.NodeDefs.Values.Count(n => n.ClassType == CharacterClassType.Ranger), Is.EqualTo(18));
        }

        [Test]
        public void SkillTree_WarriorAndRanger_UnlockAwakenAndRefund50Percent()
        {
            var save = new SkillTreeSaveData { GoldCount = 5000 };
            var mgr = new SkillTreeManager(new MemorySkillTreeStorage(save));
            SkillTreeRegistry.RegisterAll(mgr);

            Assert.That(mgr.TryUnlockNode("w_atkspd"), Is.True);
            Assert.That(mgr.TryUnlockNode("w_fire1"), Is.True);
            Assert.That(mgr.GetAwakenedBranch(CharacterClassType.Warrior), Is.EqualTo(BranchType.Fire));
            Assert.That(mgr.TryUnlockNode("w_ice1"), Is.False); // Exclusive branch locked

            Assert.That(mgr.TryUnlockNode("r_crit1"), Is.True);
            Assert.That(mgr.TryUnlockNode("r_elec1"), Is.True);
            Assert.That(mgr.GetAwakenedBranch(CharacterClassType.Ranger), Is.EqualTo(BranchType.Lightning));

            var warriorStats = SkillTreeApplier.ApplyStats(CharacterStats.Default, mgr, CharacterClassType.Warrior);
            Assert.That(warriorStats.CooldownReduction, Is.GreaterThan(CharacterStats.Default.CooldownReduction));

            int refunded = mgr.ResetAwakening(CharacterClassType.Warrior);
            Assert.That(refunded, Is.EqualTo(150)); // 300G / 2
            Assert.That(mgr.GetAwakenedBranch(CharacterClassType.Warrior), Is.EqualTo(BranchType.None));
        }

        [Test]
        public void SkillTree_TryBuyGemWithGold_Deducts200GoldPerGem()
        {
            var save = new SkillTreeSaveData { GoldCount = 1000 };
            var mgr = new SkillTreeManager(new MemorySkillTreeStorage(save));

            Assert.That(mgr.TryBuyGemWithGold(GemType.Ruby, 3), Is.True);
            Assert.That(mgr.GetGoldCount(), Is.EqualTo(400));
            Assert.That(mgr.GetGemCount(GemType.Ruby), Is.EqualTo(3));

            Assert.That(mgr.TryBuyGemWithGold(GemType.Amethyst, 3), Is.False); // Needs 600G
            Assert.That(mgr.GetGoldCount(), Is.EqualTo(400));
        }

        [Test]
        public void ElementalAwakening_WizardFire_DotBoostAreaBoostAutoMeteorAndChainExplosion()
        {
            var bus = new EventBus();
            var grid = new SpatialGrid2D<MonsterEntity>(4f);
            var player = PlayerClassFactory.CreatePlayer(1, CharacterClassType.Wizard, Vector2D.Zero, bus, "fireball");
            player.ProgressionFlags = new PlayerProgressionFlags
            {
                MFireDotBoost = true,
                MFireDotMultiplier = 0.50f,
                MFireAreaBoost = true,
                MFireAreaMultiplier = 0.30f,
                MFireAutoMeteor = true,
                MFireAutoMeteorInterval = 1.0f,
                MFireChainExplosion = true
            };

            // 1. Burn DoT boost (+50%)
            Assert.That(ElementalAwakeningProcessor.ComputeBurnDot(player, 10f), Is.EqualTo(15f).Within(0.01f));

            // 2. Fireball area boost (+30%)
            float launchedRadius = 0f;
            bus.Subscribe<FireballLaunchedEvent>(e => launchedRadius = e.Radius);
            var fb = new FireballEffect(35f, 2.0f, 14f, 1);
            var ctx = new SkillContext { CasterEntity = player, CasterPosition = Vector2D.Zero, BaseDamage = 10f, AreaMultiplier = 1f, TargetGrid = grid, EventBus = bus };
            fb.ApplyEffect(ctx, new List<Vector2D> { new Vector2D(3f, 0f) });
            Assert.That(launchedRadius, Is.EqualTo(2.6f).Within(0.01f));

            // 3. Auto Meteor & 3+ Burning Chain Explosion
            int blastCount = 0;
            bus.Subscribe<FireballExplodedEvent>(_ => blastCount++);
            var m1 = SpawnTestMonster(grid, 10, new Vector2D(2f, 0f), 300f, bus);
            var m2 = SpawnTestMonster(grid, 11, new Vector2D(2.5f, 0f), 300f, bus);
            var m3 = SpawnTestMonster(grid, 12, new Vector2D(3f, 0f), 300f, bus);
            m1.ApplyBurn(5f, 2f);
            m2.ApplyBurn(5f, 2f);
            m3.ApplyBurn(5f, 2f);

            player.AwakeningProcessor.Tick(player, 1.1f, grid, null, bus);
            Assert.That(blastCount, Is.GreaterThanOrEqualTo(4)); // 1 auto meteor + 3 chain explosions
            Assert.That(m1.CurrentHealth, Is.LessThan(300f));
        }

        [Test]
        public void ElementalAwakening_WizardIce_SlowBoostThawShardsChanceFreezeAndFrostAura()
        {
            var bus = new EventBus();
            var grid = new SpatialGrid2D<MonsterEntity>(4f);
            var player = PlayerClassFactory.CreatePlayer(1, CharacterClassType.Wizard, Vector2D.Zero, bus, "blizzard");
            player.ProgressionFlags = new PlayerProgressionFlags
            {
                MIceSlowBoost = true,
                MIceSlowFactor = 0.60f,
                MIceShardOnThaw = true,
                MIceChanceFreeze = true,
                MIceFreezeChance = 1.0f,
                MIceFrostAura = true
            };

            // 1. Slow boost on Blizzard
            float emittedSlow = 0f;
            bus.Subscribe<BlizzardExecutedEvent>(e => emittedSlow = e.SlowFactor);
            var bliz = new BlizzardEffect(18f, 3f, 3f, 0.3f, 0.40f, 2.5f);
            var ctx = new SkillContext { CasterEntity = player, CasterPosition = Vector2D.Zero, BaseDamage = 10f, AreaMultiplier = 1f, TargetGrid = grid, EventBus = bus };
            bliz.ApplyEffect(ctx, new List<Vector2D> { new Vector2D(2f, 0f) });
            Assert.That(emittedSlow, Is.EqualTo(0.60f).Within(0.01f));

            // 2. Frost Aura + Chance Freeze + Thaw Shards
            var m1 = SpawnTestMonster(grid, 20, new Vector2D(2f, 0f), 200f, bus);
            var m2 = SpawnTestMonster(grid, 21, new Vector2D(3f, 0f), 200f, bus);

            player.Update(0.6f, grid); // Frost aura ticks at 0.5s
            Assert.That(m1.IsChilled, Is.True);

            CombatHitResolver.ResolveHit(player, m1, 10f, DamageType.Ice, Vector2D.Zero, grid, bus, RuneModifiers.None, "blizzard");
            Assert.That(m1.IsFrozen, Is.True);

            float m2HpBeforeThaw = m2.CurrentHealth;
            m1.UpdateStatusEffects(2.0f); // Thaws -> publishes MonsterThawedEvent -> damages m2 with ice shards
            Assert.That(m1.IsFrozen, Is.False);
            Assert.That(m2.CurrentHealth, Is.LessThan(m2HpBeforeThaw));
        }

        [Test]
        public void ElementalAwakening_WizardLightning_ExtraChainsKillRefireAndShockShield()
        {
            var bus = new EventBus();
            var grid = new SpatialGrid2D<MonsterEntity>(4f);
            var player = PlayerClassFactory.CreatePlayer(1, CharacterClassType.Wizard, Vector2D.Zero, bus, "chain_lightning");
            player.ProgressionFlags = new PlayerProgressionFlags
            {
                MElecChainCountBoost = true,
                MElecExtraChainCount = 3,
                MElecChainOnKill = true,
                MElecShockShield = true,
                MElecShockShieldChance = 1.0f
            };

            // 1. Extra chain count (+3 -> 4+3 = 7)
            for (int i = 0; i < 7; i++) SpawnTestMonster(grid, 100 + i, new Vector2D(1f + i * 0.5f, 0f), 500f, bus);
            int chainHits = 0;
            bus.Subscribe<ChainLightningExecutedEvent>(e => chainHits = Math.Max(chainHits, e.TargetPositions.Count));
            var cl = new ChainLightningEffect(20f, 4, 5.0f);
            var ctx = new SkillContext { CasterEntity = player, CasterPosition = Vector2D.Zero, BaseDamage = 10f, AreaMultiplier = 1f, TargetGrid = grid, EventBus = bus };
            cl.ApplyEffect(ctx, new List<Vector2D> { new Vector2D(1f, 0f) });
            Assert.That(chainHits, Is.EqualTo(7));

            // 2. Kill shocked enemy refires chain
            var weak = SpawnTestMonster(grid, 200, new Vector2D(-2f, 0f), 10f, bus);
            var neighbor = SpawnTestMonster(grid, 201, new Vector2D(-3f, 0f), 200f, bus);
            weak.ApplyShock(5f, 1f);
            CombatHitResolver.ResolveHit(player, weak, 50f, DamageType.Lightning, Vector2D.Zero, grid, bus, RuneModifiers.None, "chain_lightning");
            Assert.That(weak.IsDead, Is.True);
            Assert.That(neighbor.CurrentHealth, Is.LessThan(200f));

            // 3. Shock shield counter when player takes damage
            player.Update(0.05f, grid); // cache grid
            float neighborHpBefore = neighbor.CurrentHealth;
            player.TakeDamage(15f);
            Assert.That(neighbor.CurrentHealth, Is.LessThan(neighborHpBefore));
        }

        [Test]
        public void ElementalAwakening_WarriorAndRanger_BurnChillFreezeShockAmplifyWork()
        {
            var bus = new EventBus();
            var grid = new SpatialGrid2D<MonsterEntity>(4f);

            var warrior = PlayerClassFactory.CreatePlayer(2, CharacterClassType.Warrior, Vector2D.Zero, bus);
            warrior.ProgressionFlags = new PlayerProgressionFlags
            {
                WFireBurnOnHit = true,
                WFireBurnDuration = 3f,
                WElecShockOnHit = true,
                WElecShockAmplify = 0.15f,
                WIceStompFreeze = true,
                WIceFreezeDuration = 1.5f
            };

            var m = SpawnTestMonster(grid, 300, new Vector2D(1f, 0f), 500f, bus);
            CombatHitResolver.ResolveHit(warrior, m, 20f, DamageType.Default, Vector2D.Zero, grid, bus, RuneModifiers.None, "slash");
            Assert.That(m.IsBurning, Is.True);
            Assert.That(m.IsShocked, Is.True);
            Assert.That(m.ShockDamageAmplify, Is.EqualTo(0.15f).Within(0.001f));

            // Shocked enemy takes 15% amplified damage
            float hpBefore = m.CurrentHealth;
            m.TakeDamage(100f, false, DamageType.Default, Vector2D.Zero);
            Assert.That(hpBefore - m.CurrentHealth, Is.EqualTo(115f).Within(0.1f));

            // Stomp freezes enemy
            CombatHitResolver.ResolveHit(warrior, m, 10f, DamageType.Default, Vector2D.Zero, grid, bus, RuneModifiers.None, "ground_stomp");
            Assert.That(m.IsFrozen, Is.True);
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
            // Also verify RuneManager fallback lookup for evolved skill ID
            Assert.That(runeMgr.GetModifiersForSkill("meteor_strike").RuneId, Is.EqualTo("rune_power"));
        }

        [Test]
        public void RuneSystem_LeechChainDetonateAndChaosRunes_ExecuteViaCombatHitResolver()
        {
            var bus = new EventBus();
            var grid = new SpatialGrid2D<MonsterEntity>(4f);
            var player = PlayerClassFactory.CreatePlayer(1, CharacterClassType.Warrior, Vector2D.Zero, bus);
            player.TakeDamage(50f); // Lower HP so Leech heals
            float hpBefore = player.CurrentHealth;

            // 1. Leech + Chain + Detonate combined rune modifiers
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

            Assert.That(player.CurrentHealth, Is.GreaterThan(hpBefore)); // Leech healed
            Assert.That(m1.IsDead, Is.True);
            // m2 took BOTH Chain (65% of 50 = 32.5) AND Detonate (50% of 50 = 25) -> >= 57.5 dmg
            Assert.That(m2.CurrentHealth, Is.LessThan(250f));

            // 2. Chaos Rune produces varied damage when Random is provided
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
            Assert.That(projMgr.ActiveCount, Is.EqualTo(3)); // 1 base + 2 split
            Assert.That(projMgr.ActiveProjectiles[0].RemainingPierce, Is.EqualTo(5)); // 2 + 1 + 2 pierce rune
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
            Assert.That(enemy.CurrentHealth, Is.LessThan(300f)); // Vanguard Slam hit enemy

            // Cooldown blocks immediate second switch
            Assert.That(party.TrySwitchLeader(CharacterClassType.Ranger, grid), Is.False);

            // After 2.6s cooldown expires, CycleNextLeader switches Warrior -> Ranger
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

            // Sync passive to inactive heroes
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

            // Off-field hero regenerates HP passively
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

            // Kill Wizard -> Warrior must auto-swap in, NO Game Over yet
            wiz.TakeDamage(9999f);
            party.Update(0.05f, grid);
            Assert.That(party.ActiveLeaderClass, Is.EqualTo(CharacterClassType.Warrior));
            Assert.That(playerDiedEvents, Is.EqualTo(0));

            // Kill Warrior (last remaining unlocked hero) -> Game Over fires!
            war.Update(2.0f, grid); // Wait out emergency invincibility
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

            // Fill 6 passive slots at max level 1
            for (int i = 1; i <= 6; i++) wiz.AddOrUpgradePassive($"passive_p{i}", 1);

            // Max out starting fireball skill too
            var fb = wiz.GetSkill("fireball");
            while (!fb.IsMaxLevel) fb.LevelUp();

            // Roll rewards: p7 and p8 MUST NOT be offered because 6 slots are full -> fallback bonuses appear!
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

        [Test]
        public void UnifiedSaveManager_SaveLoadReset_AndLegacyMigrationWithFrostNovaToBlizzard()
        {
            var storage = new MemoryUnifiedSaveStorage();
            var mgr = new UnifiedSaveManager(storage);

            var legacyTree = new SkillTreeSaveData { GoldCount = 1200, RubyCount = 10, ClearCount = 2 };
            var legacyForge = new ForgeSaveData();
            legacyForge.SetRuneLevel("rune_rapid", 4);
            legacyForge.SetEquippedRune("frost_nova", "rune_rapid");
            var legacyMeta = new MetaUpgradeSaveData { TotalGold = 800 };
            legacyMeta.SetLevel(MetaUpgradeApplier.UpgradeHealth, 3);

            mgr.MigrateFromLegacy(legacyTree, legacyForge, legacyMeta, "blizzard");

            Assert.That(mgr.Data.SkillTree.GoldCount, Is.EqualTo(1200));
            Assert.That(mgr.Data.SkillTree.ClearCount, Is.EqualTo(2));
            Assert.That(mgr.Data.Forge.GetEquippedRuneId("blizzard"), Is.EqualTo("rune_rapid"));
            Assert.That(mgr.Data.Forge.GetEquippedRuneId("frost_nova"), Is.Empty);
            Assert.That(mgr.Data.MetaUpgradeLevels.Get(MetaUpgradeApplier.UpgradeHealth), Is.EqualTo(3));
            Assert.That(mgr.GetSelectedWizardStartSkill(), Is.EqualTo("blizzard"));

            mgr.ResetAllProgression();
            Assert.That(mgr.Data.SkillTree.GoldCount, Is.EqualTo(0));
            Assert.That(mgr.Data.Forge.GetRuneLevel("rune_rapid"), Is.EqualTo(0));
            Assert.That(mgr.Data.MetaUpgradeLevels.Count, Is.EqualTo(0));
        }

        [Test]
        public void UnifiedSaveManager_SingleGoldWallet_SyncsSkillTreeAndMetaShop()
        {
            var storage = new MemoryUnifiedSaveStorage();
            var unified = new UnifiedSaveManager(storage);
            var skillTree = new SkillTreeManager(unified.CreateSkillTreeStorageAdapter());
            var metaShop = new MetaShopManager(unified.CreateMetaShopStorageAdapter());

            skillTree.AddGold(1000);
            Assert.That(metaShop.TotalGold, Is.EqualTo(1000));

            // Purchase Max Health Lv.1 (100G) in MetaShop -> SkillTree gold drops to 900G!
            Assert.That(metaShop.TryPurchaseUpgrade(MetaUpgradeApplier.UpgradeHealth), Is.True);
            Assert.That(metaShop.TotalGold, Is.EqualTo(900));
            Assert.That(skillTree.GetGoldCount(), Is.EqualTo(900));
        }
    }
}
