using System;
using NUnit.Framework;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.Gems;
using HappyShoot.Domain.Progression;
using HappyShoot.Domain.Projectiles;
using HappyShoot.Domain.Session;
using HappyShoot.Domain.Settings;
using HappyShoot.Domain.Skills;
using HappyShoot.Domain.Skills.Effects;
using HappyShoot.Domain.Spatial;
using HappyShoot.Domain.UI;

namespace HappyShoot.Domain.Tests
{
    [TestFixture]
    public class Phase8PerfAndRegressionTests
    {
        [TearDown]
        public void TearDown()
        {
            GameSettings.SetShowDamageText(true);
        }

        [Test]
        public void GameSessionEntity_ContinuousCampaignWatermark_PreventsDuplicateSettlementAcrossActs()
        {
            var bus = new EventBus();
            var session = new GameSessionEntity(bus);
            session.StartGame(GameAct.Act1, GamePlayMode.TopDownSurvival);

            // Act 1 earned 500G and 10R/4E/2A
            session.AddGold(500);
            Assert.AreEqual(500, session.ConsumeUnsettledGold());
            session.ConsumeUnsettledGems(10, 4, 2, out int dr1, out int de1, out int da1);
            Assert.AreEqual(10, dr1);
            Assert.AreEqual(4, de1);
            Assert.AreEqual(2, da1);
            Assert.IsTrue(session.TryConsumeRunClearCountIncrement());

            // Seamless Act 2 carry-over: earn 300G more, 5R/2E/1A more
            session.ResumeForNextAct(GameAct.Act2, GamePlayMode.BastionDefense);
            session.AddGold(300);
            Assert.AreEqual(300, session.ConsumeUnsettledGold());
            session.ConsumeUnsettledGems(15, 6, 3, out int dr2, out int de2, out int da2);
            Assert.AreEqual(5, dr2);
            Assert.AreEqual(2, de2);
            Assert.AreEqual(1, da2);
            Assert.IsFalse(session.TryConsumeRunClearCountIncrement());

            // Act 3 death with zero extra earnings settles 0
            session.ResumeForNextAct(GameAct.Act3, GamePlayMode.Act3Volcano);
            Assert.AreEqual(0, session.ConsumeUnsettledGold());
            session.ConsumeUnsettledGems(15, 6, 3, out int dr3, out int de3, out int da3);
            Assert.AreEqual(0, dr3);
            Assert.AreEqual(0, de3);
            Assert.AreEqual(0, da3);

            // ResetSession clears watermarks cleanly
            session.ResetSession();
            session.AddGold(120);
            Assert.AreEqual(120, session.ConsumeUnsettledGold());
            Assert.IsTrue(session.TryConsumeRunClearCountIncrement());
        }

        [Test]
        public void DamageTextManager_EnforcesActiveCapDotThrottleAndPriorityBudget()
        {
            var bus = new EventBus();
            var mgr = new DamageTextManager(bus, initialCapacity: 32);

            // Burst 40 DoT events in a single frame -> capped strictly at 3 DoTs/frame
            for (int i = 0; i < 40; i++)
            {
                bus.Publish(new MonsterDamagedEvent(i + 1, 12f, 50f, 100f, new Vector2D(i, 0f), damageType: DamageType.BurnDot));
            }
            Assert.LessOrEqual(mgr.ActiveCount, 3);

            // Next frame: burst 30 normal hits -> capped at 10/frame
            mgr.Update(0.016f);
            int beforeNormal = mgr.ActiveCount;
            for (int i = 0; i < 30; i++)
            {
                bus.Publish(new MonsterDamagedEvent(i + 100, 20f, 50f, 100f, new Vector2D(i, 1f)));
            }
            Assert.AreEqual(10, mgr.ActiveCount - beforeNormal);

            // Critical hits still get priority headroom above normal frame cap
            int beforeCrit = mgr.ActiveCount;
            bus.Publish(new MonsterDamagedEvent(999, 250f, 0f, 100f, Vector2D.Zero, isCritical: true));
            Assert.AreEqual(beforeCrit + 1, mgr.ActiveCount);

            // Fill across frames to verify hard cap of 64 active entities
            for (int f = 0; f < 10; f++)
            {
                mgr.Update(0.01f);
                for (int i = 0; i < 12; i++)
                {
                    bus.Publish(new MonsterDamagedEvent(f * 20 + i, 30f, 50f, 100f, Vector2D.Zero));
                }
            }
            Assert.LessOrEqual(mgr.ActiveCount, DamageTextManager.MaxActiveTexts);

            // ShowDamageText OFF blocks new domain spawns completely
            mgr.Clear();
            GameSettings.SetShowDamageText(false);
            bus.Publish(new MonsterDamagedEvent(777, 100f, 0f, 100f, Vector2D.Zero, isCritical: true));
            Assert.AreEqual(0, mgr.ActiveCount);
        }

        [Test]
        public void OrbitingBladesEffect_RepeatedTicksRespectDebounceWithoutPerFrameListAllocation()
        {
            var grid = new SpatialGrid2D<MonsterEntity>(cellSize: 2.0f);
            var spawner = new MonsterSpawner(grid);
            var monster = spawner.SpawnMonster("Dummy", 5000f, 0f, 0f, 1, 1, new Vector2D(2f, 0f));
            var effect = new OrbitingBladesEffect(baseDamage: 10f, orbitRadius: 2.0f, rotationSpeed: 0f, bladeCount: 2);
            var ctx = new SkillContext
            {
                CasterId = 1,
                CasterPosition = Vector2D.Zero,
                BaseDamage = 10f,
                AreaMultiplier = 1.0f,
                TargetGrid = grid
            };

            // Initial hit
            effect.Update(0.016f, ctx);
            float hpAfterFirst = monster.CurrentHealth;
            Assert.Less(hpAfterFirst, 5000f);

            // Within 0.22s debounce window -> should not hit again
            effect.Update(0.05f, ctx);
            Assert.AreEqual(hpAfterFirst, monster.CurrentHealth);

            // Past 0.22s debounce window -> hits again
            effect.Update(0.25f, ctx);
            Assert.Less(monster.CurrentHealth, hpAfterFirst);

            // Warm up prune cycle, then verify 0-GC steady ticks
            for (int i = 0; i < 10; i++) effect.Update(0.20f, ctx);
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 20; i++) effect.Update(0.016f, ctx);
            long allocated = GC.GetAllocatedBytesForCurrentThread() - before;
            Assert.AreEqual(0L, allocated, "OrbitingBladesEffect.Update must allocate 0 bytes in steady state.");
        }

        [Test]
        public void GemManager_SwapBackCollection_CollectsAllGemsAccurately()
        {
            var mgr = new GemManager(eventBus: null, initialCapacity: 64);
            int totalExp = 0;
            mgr.OnExpCollected += exp => totalExp += exp;

            for (int i = 0; i < 50; i++)
            {
                mgr.SpawnGem(new Vector2D(0.1f, 0.1f), expValue: 2);
            }
            Assert.AreEqual(50, mgr.ActiveCount);

            mgr.Update(Vector2D.Zero, pickupRadius: 3.0f, deltaTime: 0.05f);
            Assert.AreEqual(0, mgr.ActiveCount);
            Assert.AreEqual(100, totalExp);
        }

        [Test]
        public void EventBus_ReEntrantMultiUnsubscribeAndClear_SafeAndZeroGc()
        {
            var bus = new EventBus();
            int h1Count = 0, h2Count = 0, h3Count = 0, h4Count = 0;
            Action<PlayerMovedEvent> h1 = null, h2 = null, h3 = null, h4 = null;

            h1 = _ => { h1Count++; };
            h2 = _ => { h2Count++; };
            h3 = _ => { h3Count++; };
            h4 = _ =>
            {
                h4Count++;
                // Unsubscribe 2 other handlers and self inside active Publish loop
                bus.Unsubscribe(h2);
                bus.Unsubscribe(h3);
                bus.Unsubscribe(h4);
            };

            bus.Subscribe(h1);
            bus.Subscribe(h2);
            bus.Subscribe(h3);
            bus.Subscribe(h4);

            Assert.DoesNotThrow(() => bus.Publish(new PlayerMovedEvent(1, Vector2D.Zero)));
            Assert.AreEqual(1, h4Count);
            Assert.AreEqual(0, h3Count, "Unsubscribed handler must not fire after removal.");
            Assert.AreEqual(0, h2Count, "Unsubscribed handler must not fire after removal.");
            Assert.AreEqual(1, h1Count, "Remaining active handler must still fire.");

            // Steady-state Publish must remain 0 bytes GC
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 64; i++)
            {
                bus.Publish(new PlayerMovedEvent(1, new Vector2D(i, 0f)));
            }
            long allocated = GC.GetAllocatedBytesForCurrentThread() - before;
            Assert.AreEqual(0L, allocated, "EventBus.Publish must allocate 0 bytes.");

            // Re-entrant Clear() inside handler must not throw
            bus.Subscribe<PlayerMovedEvent>(_ => bus.Clear());
            Assert.DoesNotThrow(() => bus.Publish(new PlayerMovedEvent(1, Vector2D.Zero)));
        }

        [Test]
        public void MonsterSpawner_And_ProjectileManager_SwapBackAndActiveCap_PreserveIntegrity()
        {
            var grid = new SpatialGrid2D<MonsterEntity>(cellSize: 3.5f);
            var spawner = new MonsterSpawner(grid, eventBus: null, initialPoolSize: 32);
            var monsters = new MonsterEntity[20];
            for (int i = 0; i < 20; i++)
            {
                monsters[i] = spawner.SpawnMonster("Slime", 10f, 1f, 1f, 1, 1, new Vector2D(i, 0f));
            }
            Assert.AreEqual(20, spawner.ActiveCount);

            // Kill even-indexed monsters (middle slots) -> swap-back removes exactly 10 cleanly
            for (int i = 0; i < 20; i += 2) monsters[i].TakeDamage(999f);
            spawner.Update(Vector2D.Zero, 0.016f);
            Assert.AreEqual(10, spawner.ActiveCount);

            // ProjectileManager enforces 256 active cap and swap-back expiration cleanly
            var projMgr = new ProjectileManager(initialCapacity: 64);
            for (int i = 0; i < 300; i++)
            {
                projMgr.LaunchProjectile(Vector2D.Zero, Vector2D.Right, speed: 5f, damage: 10f, pierceCount: 1, lifetime: 0.1f);
            }
            Assert.AreEqual(256, projMgr.ActiveCount, "ProjectileManager must cap active projectiles to match View pool.");

            projMgr.Update(0.2f, grid);
            Assert.AreEqual(0, projMgr.ActiveCount);
        }

        [Test]
        public void MonsterDefinition_FromConfig_CachesUnchangedTuningWithZeroGc()
        {
            var cfg = new MonsterTuningConfigData();
            var d1 = MonsterDefinition.FromConfig(MonsterType.Slime, cfg);
            var d2 = MonsterDefinition.FromConfig(MonsterType.Slime, cfg);
            Assert.AreSame(d1, d2, "Unchanged tuning config should return cached MonsterDefinition.");

            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 100; i++)
            {
                _ = MonsterDefinition.Slime;
                _ = MonsterDefinition.FromConfig(MonsterType.Slime, cfg);
                _ = MonsterDefinition.FromConfig(MonsterType.Bat, null);
            }
            long allocated = GC.GetAllocatedBytesForCurrentThread() - before;
            Assert.AreEqual(0L, allocated, "MonsterDefinition static properties and cached FromConfig must be 0-GC.");

            // Mutating tuning config immediately produces updated definition
            cfg.Slime.MaxHealth += 50f;
            var d3 = MonsterDefinition.FromConfig(MonsterType.Slime, cfg);
            Assert.AreNotSame(d1, d3);
            Assert.AreEqual(cfg.Slime.MaxHealth, d3.BaseMaxHealth, 0.001f);
        }

        [Test]
        public void ExpeditionParty_OffFieldHero_DoesNotTriggerDuplicateThawShards()
        {
            var bus = new EventBus();
            var grid = new SpatialGrid2D<MonsterEntity>(cellSize: 3.5f);
            var spawner = new MonsterSpawner(grid, bus, initialPoolSize: 8);
            var target = spawner.SpawnMonster("Target", 500f, 0f, 0f, 1, 1, new Vector2D(0.5f, 0f));

            var wizard = PlayerClassFactory.CreatePlayer(1, CharacterClassType.Wizard, Vector2D.Zero, bus);
            var warrior = PlayerClassFactory.CreatePlayer(2, CharacterClassType.Warrior, Vector2D.Zero, bus);
            var ranger = PlayerClassFactory.CreatePlayer(3, CharacterClassType.Ranger, Vector2D.Zero, bus);

            var iceFlags = wizard.ProgressionFlags;
            iceFlags.MIceShardOnThaw = true;
            wizard.ProgressionFlags = iceFlags;

            // Populate _lastEnemyGrid on Wizard while active, then swap to Warrior so Wizard is off-field
            wizard.Update(0.016f, grid);
            var party = new ExpeditionParty(
                wizard, warrior, ranger,
                warriorUnlocked: true, rangerUnlocked: true,
                startingLeader: CharacterClassType.Warrior, eventBus: bus);

            Assert.IsFalse(wizard.IsActiveFieldLeader);
            Assert.IsTrue(warrior.IsActiveFieldLeader);

            float hpBefore = target.CurrentHealth;
            bus.Publish(new MonsterThawedEvent(999, Vector2D.Zero));
            Assert.AreEqual(hpBefore, target.CurrentHealth, "Off-field Wizard must not fire thaw shards while benched.");

            // Switch back to Wizard -> now thaw shards fire normally
            party.TrySwitchLeader(CharacterClassType.Wizard, grid, projMgr: null);
            Assert.IsTrue(wizard.IsActiveFieldLeader);
            bus.Publish(new MonsterThawedEvent(999, Vector2D.Zero));
            Assert.Less(target.CurrentHealth, hpBefore, "Active field leader Wizard must trigger thaw shards.");
        }
    }
}
