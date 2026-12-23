using System;
using NUnit.Framework;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.Hub;
using HappyShoot.Domain.Session;
using HappyShoot.Domain.Spatial;

namespace HappyShoot.Domain.Tests
{
    [TestFixture]
    public class Phase9HubSanctuaryTests
    {
        [Test]
        public void GameSession_EnterHubSanctuary_BlocksBattleSpawningAndTransitionsCleanlyToBattle()
        {
            var bus = new EventBus();
            var session = new GameSessionEntity(bus);

            session.EnterHubSanctuary();

            Assert.IsTrue(session.IsHubSanctuary);
            Assert.AreEqual(GamePlayMode.HubSanctuary, session.CurrentMode);
            Assert.AreEqual(GameState.None, session.CurrentState);
            Assert.IsFalse(session.IsPlaying);
            Assert.IsFalse(session.AllowStandardSpawning);
            Assert.IsFalse(session.AllowFieldObjects);

            // Elapsed time must not advance while walking in Hub Sanctuary
            session.Update(5.0f);
            Assert.AreEqual(0f, session.ElapsedTime, 0.0001f);

            // Launching into battle switches seamlessly out of HubSanctuary to TopDownSurvival + Playing
            session.StartGame();
            Assert.IsFalse(session.IsHubSanctuary);
            Assert.AreEqual(GamePlayMode.TopDownSurvival, session.CurrentMode);
            Assert.IsTrue(session.IsPlaying);
            Assert.IsTrue(session.AllowStandardSpawning);
        }

        [Test]
        public void PlayerEntity_SuppressSkills_PreventsSkillExecutionInPeacefulHubAndResumesInTrainingZone()
        {
            var bus = new EventBus();
            var player = PlayerClassFactory.CreatePlayer(1, CharacterClassType.Wizard, Vector2D.Zero, bus, "fireball");
            var grid = new SpatialGrid2D<MonsterEntity>(3.5f);
            var spawner = new MonsterSpawner(grid, bus, initialPoolSize: 4);
            spawner.SpawnMonster("Dummy", 1000f, 0f, 0f, 1, 0, new Vector2D(2f, 0f), MonsterType.Golem);

            int launched = 0;
            bus.Subscribe<FireballLaunchedEvent>(_ => launched++);

            player.SuppressSkills = true;
            for (int i = 0; i < 30; i++) player.Update(0.1f, grid);
            Assert.AreEqual(0, launched, "Peaceful Hub must suppress automatic skill firing.");

            player.SuppressSkills = false;
            for (int i = 0; i < 30; i++) player.Update(0.1f, grid);
            Assert.Greater(launched, 0, "Entering Training Yard (SuppressSkills=false) must allow skills to fire.");
        }

        [Test]
        public void HubWalkableRegion_DefaultConceptC_AllowsIslandsAndBridgesAndClampsVoid()
        {
            var region = HubWalkableRegion.CreateDefaultWorldTreeSanctuary();

            // Main island center, NE constellation islet, SE training islet, and both starlight bridges are walkable
            Assert.IsTrue(region.IsWalkable(new Vector2D(0f, 0f)), "Main island center must be walkable.");
            Assert.IsTrue(region.IsWalkable(new Vector2D(9.4f, 2.45f)), "NE starlight bridge must be walkable.");
            Assert.IsTrue(region.IsWalkable(new Vector2D(14.58f, 4.0f)), "NE constellation islet must be walkable.");
            Assert.IsTrue(region.IsWalkable(new Vector2D(9.0f, -3.2f)), "SE starlight bridge must be walkable.");
            Assert.IsTrue(region.IsWalkable(new Vector2D(14.05f, -4.6f)), "SE training islet must be walkable.");

            // Deep cosmic abyss outside islands must not be walkable
            Assert.IsFalse(region.IsWalkable(new Vector2D(0f, -15f)));
            Assert.IsFalse(region.IsWalkable(new Vector2D(-14f, 0f)));
            Assert.IsFalse(region.IsWalkable(new Vector2D(14.0f, 0f)), "Gap between NE and SE islets must be unwalkable void.");

            // Clamping prevents high-speed dash from escaping into space
            Vector2D clamped = region.ClampPosition(new Vector2D(0f, -4.0f), new Vector2D(0f, -25.0f));
            Assert.IsTrue(region.IsWalkable(clamped), "Clamped position must remain safely inside walkable bounds.");
            Assert.IsFalse(float.IsNaN(clamped.X) || float.IsNaN(clamped.Y));

            // Training zone checks
            Assert.IsFalse(region.IsInsideTrainingZone(new Vector2D(0f, 0f)));
            Assert.IsTrue(region.IsInsideTrainingZone(new Vector2D(14.05f, -4.55f)));

            // Future satellite island dynamic expansion works cleanly
            Assert.IsFalse(region.IsWalkable(new Vector2D(-12f, 5f)));
            region.AddIsland(-12f, 5f, 2.5f, 2.0f, islandId: 3);
            region.AddBridge(new Vector2D(-6.5f, 2.6f), new Vector2D(-10.0f, 4.2f), 1.0f);
            Assert.IsTrue(region.IsWalkable(new Vector2D(-12f, 5f)), "Dynamically added satellite islet must be walkable.");
        }

        [Test]
        public void HubFacilityRegistry_SupportsDefaultEightFacilitiesAndCustomVillagePlugins()
        {
            var registry = HubFacilityRegistry.CreateDefaultWorldTreeSanctuary();
            Assert.AreEqual(8, registry.Facilities.Count);
            Assert.IsNotNull(registry.FindById("battle_portal"));
            Assert.IsNotNull(registry.FindById("magic_forge"));
            Assert.IsNotNull(registry.FindById("expedition_shop"));
            Assert.IsNotNull(registry.FindById("constellation_altar"));
            Assert.IsNotNull(registry.FindById("expansion_slot_1"));

            // Register a future village expansion facility cleanly
            registry.RegisterFacility(new HubFacilityDefinition(
                id: "alchemy_cauldron",
                type: HubFacilityType.ExpansionSlot,
                displayName: "연금술 가마",
                promptVerb: "물약 제조",
                subtitle: "1회성 출격 버프",
                position: new Vector2D(-12f, 5f),
                interactRadius: 2.2f,
                islandId: 3,
                customActionId: "open_alchemy"));

            Assert.AreEqual(9, registry.Facilities.Count);
            var added = registry.FindById("alchemy_cauldron");
            Assert.IsNotNull(added);
            Assert.AreEqual("open_alchemy", added.CustomActionId);
        }

        [Test]
        public void HubSanctuaryState_ProximityIsZeroGc_AndTracksUnlocksBadgesAndRollingDps()
        {
            var state = new HubSanctuaryState();

            // Warm up
            var forge = state.FindNearestInteractable(new Vector2D(-4.8f, 0.95f));
            Assert.IsNotNull(forge);
            Assert.AreEqual("magic_forge", forge.Id);

            // 0-GC proximity check
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 200; i++)
            {
                state.FindNearestInteractable(new Vector2D(0f, 5.2f));
                state.WalkableRegion.ClampPosition(new Vector2D(0f, 0f), new Vector2D(1f, 1f));
            }
            long alloc = GC.GetAllocatedBytesForCurrentThread() - before;
            Assert.AreEqual(0L, alloc, "Hub proximity lookup & walkable clamp must be 0-GC.");

            // Unlock & badge rules
            var altar = state.Registry.FindById("constellation_altar");
            var trophy = state.Registry.FindById("trophy_board");
            Assert.IsFalse(state.IsFacilityUnlocked(altar, isConstellationUnlocked: false));
            Assert.IsTrue(state.IsFacilityUnlocked(altar, isConstellationUnlocked: true));

            var badges = new HubBadgeSnapshot(hasForgeAlert: true, hasShopAlert: false, hasConstellationUnlocked: true, unclaimedAchievements: 2);
            Assert.IsTrue(state.HasFacilityAlert(forge, badges));
            Assert.IsTrue(state.HasFacilityAlert(trophy, badges));
            Assert.IsFalse(state.HasFacilityAlert(state.Registry.FindById("expedition_shop"), badges));

            // 10-second rolling DPS ring buffer
            state.RecordTrainingDamage(250f, currentTime: 10.0f);
            state.RecordTrainingDamage(250f, currentTime: 11.0f);
            Assert.AreEqual(500f, state.TotalTrainingDamage, 0.01f);
            Assert.Greater(state.GetRollingDps(11.0f), 100f);

            // After 12 seconds with no hits, rolling DPS drops to 0
            Assert.AreEqual(0f, state.GetRollingDps(24.0f), 0.001f);
        }
    }
}
