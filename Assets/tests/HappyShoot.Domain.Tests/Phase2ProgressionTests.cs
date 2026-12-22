using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using HappyShoot.Domain.Common;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.Forge;
using HappyShoot.Domain.Meta;
using HappyShoot.Domain.Progression;
using HappyShoot.Domain.Save;
using HappyShoot.Domain.Skills;
using HappyShoot.Domain.Skills.Effects;
using HappyShoot.Domain.Skills.Evolution;
using HappyShoot.Domain.Skills.Targeters;
using HappyShoot.Domain.Skills.Triggers;
using HappyShoot.Domain.Spatial;

namespace HappyShoot.Domain.Tests
{
    [TestFixture]
    public class Phase2ProgressionTests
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
            Assert.That(mgr.TryUnlockNode("w_ice1"), Is.False);

            Assert.That(mgr.TryUnlockNode("r_crit1"), Is.True);
            Assert.That(mgr.TryUnlockNode("r_elec1"), Is.True);
            Assert.That(mgr.GetAwakenedBranch(CharacterClassType.Ranger), Is.EqualTo(BranchType.Lightning));

            var warriorStats = SkillTreeApplier.ApplyStats(CharacterStats.Default, mgr, CharacterClassType.Warrior);
            Assert.That(warriorStats.CooldownReduction, Is.GreaterThan(CharacterStats.Default.CooldownReduction));

            int refunded = mgr.ResetAwakening(CharacterClassType.Warrior);
            Assert.That(refunded, Is.EqualTo(150));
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

            Assert.That(mgr.TryBuyGemWithGold(GemType.Amethyst, 3), Is.False);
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

            Assert.That(ElementalAwakeningProcessor.ComputeBurnDot(player, 10f), Is.EqualTo(15f).Within(0.01f));

            float launchedRadius = 0f;
            bus.Subscribe<FireballLaunchedEvent>(e => launchedRadius = e.Radius);
            var fb = new FireballEffect(35f, 2.0f, 14f, 1);
            var ctx = new SkillContext { CasterEntity = player, CasterPosition = Vector2D.Zero, BaseDamage = 10f, AreaMultiplier = 1f, TargetGrid = grid, EventBus = bus };
            fb.ApplyEffect(ctx, new List<Vector2D> { new Vector2D(3f, 0f) });
            Assert.That(launchedRadius, Is.EqualTo(2.6f).Within(0.01f));

            int blastCount = 0;
            bus.Subscribe<FireballExplodedEvent>(_ => blastCount++);
            var m1 = SpawnTestMonster(grid, 10, new Vector2D(2f, 0f), 300f, bus);
            var m2 = SpawnTestMonster(grid, 11, new Vector2D(2.5f, 0f), 300f, bus);
            var m3 = SpawnTestMonster(grid, 12, new Vector2D(3f, 0f), 300f, bus);
            m1.ApplyBurn(5f, 2f);
            m2.ApplyBurn(5f, 2f);
            m3.ApplyBurn(5f, 2f);

            player.AwakeningProcessor.Tick(player, 1.1f, grid, null, bus);
            Assert.That(blastCount, Is.GreaterThanOrEqualTo(4));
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

            float emittedSlow = 0f;
            bus.Subscribe<BlizzardExecutedEvent>(e => emittedSlow = e.SlowFactor);
            var bliz = new BlizzardEffect(18f, 3f, 3f, 0.3f, 0.40f, 2.5f);
            var ctx = new SkillContext { CasterEntity = player, CasterPosition = Vector2D.Zero, BaseDamage = 10f, AreaMultiplier = 1f, TargetGrid = grid, EventBus = bus };
            bliz.ApplyEffect(ctx, new List<Vector2D> { new Vector2D(2f, 0f) });
            Assert.That(emittedSlow, Is.EqualTo(0.60f).Within(0.01f));

            var m1 = SpawnTestMonster(grid, 20, new Vector2D(2f, 0f), 200f, bus);
            var m2 = SpawnTestMonster(grid, 21, new Vector2D(3f, 0f), 200f, bus);

            player.Update(0.6f, grid);
            Assert.That(m1.IsChilled, Is.True);

            CombatHitResolver.ResolveHit(player, m1, 10f, DamageType.Ice, Vector2D.Zero, grid, bus, RuneModifiers.None, "blizzard");
            Assert.That(m1.IsFrozen, Is.True);

            float m2HpBeforeThaw = m2.CurrentHealth;
            m1.UpdateStatusEffects(2.0f);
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

            for (int i = 0; i < 7; i++) SpawnTestMonster(grid, 100 + i, new Vector2D(1f + i * 0.5f, 0f), 500f, bus);
            int chainHits = 0;
            bus.Subscribe<ChainLightningExecutedEvent>(e => chainHits = Math.Max(chainHits, e.TargetPositions.Count));
            var cl = new ChainLightningEffect(20f, 4, 5.0f);
            var ctx = new SkillContext { CasterEntity = player, CasterPosition = Vector2D.Zero, BaseDamage = 10f, AreaMultiplier = 1f, TargetGrid = grid, EventBus = bus };
            cl.ApplyEffect(ctx, new List<Vector2D> { new Vector2D(1f, 0f) });
            Assert.That(chainHits, Is.EqualTo(7));

            var weak = SpawnTestMonster(grid, 200, new Vector2D(-2f, 0f), 10f, bus);
            var neighbor = SpawnTestMonster(grid, 201, new Vector2D(-3f, 0f), 200f, bus);
            weak.ApplyShock(5f, 1f);
            CombatHitResolver.ResolveHit(player, weak, 50f, DamageType.Lightning, Vector2D.Zero, grid, bus, RuneModifiers.None, "chain_lightning");
            Assert.That(weak.IsDead, Is.True);
            Assert.That(neighbor.CurrentHealth, Is.LessThan(200f));

            player.Update(0.05f, grid);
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

            float hpBefore = m.CurrentHealth;
            m.TakeDamage(100f, false, DamageType.Default, Vector2D.Zero);
            Assert.That(hpBefore - m.CurrentHealth, Is.EqualTo(115f).Within(0.1f));

            CombatHitResolver.ResolveHit(warrior, m, 10f, DamageType.Default, Vector2D.Zero, grid, bus, RuneModifiers.None, "ground_stomp");
            Assert.That(m.IsFrozen, Is.True);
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

            Assert.That(metaShop.TryPurchaseUpgrade(MetaUpgradeApplier.UpgradeHealth), Is.True);
            Assert.That(metaShop.TotalGold, Is.EqualTo(900));
            Assert.That(skillTree.GetGoldCount(), Is.EqualTo(900));
        }
    }
}
