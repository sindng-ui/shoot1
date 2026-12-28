using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using HappyShoot.Domain.Combat;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.LevelDesign;
using HappyShoot.Domain.Spatial;
using HappyShoot.Domain.Waves;
using HappyShoot.View.Monsters;
using HappyShoot.View.Player;
using HappyShoot.View.Projectiles;

namespace HappyShoot.View.Tests
{
    [TestFixture]
    public sealed class Phase16TacticalVisualAndSquadViewTests
    {
        private readonly List<GameObject> _created = new List<GameObject>();

        [TearDown]
        public void TearDown()
        {
            for (int i = _created.Count - 1; i >= 0; i--)
            {
                if (_created[i] != null) Object.DestroyImmediate(_created[i]);
            }
            _created.Clear();
        }

        private GameObject Track(string name)
        {
            var go = new GameObject(name);
            _created.Add(go);
            return go;
        }

        private static void InvokeAwake(Component c)
        {
            c.GetType().GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic)?.Invoke(c, null);
        }

        [Test]
        public void MonsterEliteAffixVisual_RendersAegisShieldHaloAndHidesWhenDepleted_AndPhaseBlinkOrbs()
        {
            var rootGo = Track("TestAegisEliteRoot");
            var vis = new MonsterEliteAffixVisual();
            vis.Initialize(rootGo.transform);

            var aegisMob = new MonsterEntity();
            aegisMob.InitializeFromDefinition(1, MonsterArchetypeCatalog.GetBaseDefinition(MonsterType.Golem), Vector2D.Zero);
            aegisMob.ApplyEliteAffix(EliteAffixType.Aegis);

            vis.OnBind(aegisMob);
            Assert.That(vis.IsActive, Is.True);
            Assert.That(vis.HasAuraVisible, Is.True);
            Assert.That(vis.HasCrownVisible, Is.True);

            // Shatter Aegis shield -> halo hides cleanly on next Tick
            aegisMob.TakeDamage(aegisMob.MaxAegisShield + 5f, false, DamageType.ReactionOverload, Vector2D.Right);
            vis.Tick(0.016f, 1.0f, aegisMob);
            Assert.That(vis.HasAuraVisible, Is.False);

            // PhaseBlink renders aura + crown + 2 violet phase orbs
            var blinkMob = new MonsterEntity();
            blinkMob.InitializeFromDefinition(2, MonsterArchetypeCatalog.GetBaseDefinition(MonsterType.DarkKnight), Vector2D.Zero);
            blinkMob.ApplyEliteAffix(EliteAffixType.PhaseBlink);
            vis.OnBind(blinkMob);
            Assert.That(vis.HasAuraVisible, Is.True);
            Assert.That(vis.ActiveOrbitCount, Is.EqualTo(2));
        }

        [Test]
        public void MonsterRangedTelegraphVisual_ActivatesOnChargerDashAndNecroSummonWindups()
        {
            var rootGo = Track("TestTelegraphRoot");
            var telegraph = new MonsterRangedTelegraphVisual();
            telegraph.Initialize(rootGo.transform);

            var bus = new EventBus();
            var reaper = new MonsterEntity();
            reaper.InitializeFromDefinition(10, MonsterArchetypeCatalog.GetBaseDefinition(MonsterType.Reaper), new Vector2D(7.5f, 0f), bus);
            telegraph.OnBind(reaper);

            for (int i = 0; i < 15; i++)
            {
                reaper.UpdateAI(Vector2D.Zero, 0.1f);
                if (reaper.IsChargeWindupActive) break;
            }
            Assert.That(reaper.IsChargeWindupActive, Is.True);

            telegraph.Tick(reaper, 0.5f);
            Assert.That(telegraph.IsVisible, Is.True);
        }

        [Test]
        public void MonsterTacticalHazardView_SyncsPooledGroundZonesAndHandlesEvents()
        {
            var bus = new EventBus();
            var hazardGo = Track("TestTacticalHazardView");
            var hazardView = hazardGo.AddComponent<MonsterTacticalHazardView>();
            hazardView.Initialize(bus);

            var sim = new MonsterHazardZoneSimulation();
            sim.SpawnZone(MonsterHazardKind.PoisonPuddle, new Vector2D(1f, 0f), 1.5f, 3.0f, 5f);
            sim.SpawnZone(MonsterHazardKind.MagmaEmber, new Vector2D(2f, 0f), 1.3f, 1.5f, 6f);
            sim.SpawnZone(MonsterHazardKind.SummonCircle, new Vector2D(3f, 0f), 1.6f, 0.5f, 0f);

            hazardView.SyncFromSimulation(sim, 0.016f);
            Assert.That(hazardView.VisibleZoneCount, Is.EqualTo(3));

            bus.Publish(new MonsterBlinkEvent(1, Vector2D.Zero, new Vector2D(3f, 0f), MonsterType.VoidStalker));
            bus.Publish(new MonsterActionInterruptedEvent(2, Vector2D.Zero, MonsterType.Reaper, 6f));
            bus.Publish(new SquadCaptainBrokenEvent(1, Vector2D.Zero, 3));

            Assert.That(hazardView.BlinkVisualCount, Is.EqualTo(1));
            Assert.That(hazardView.InterruptVisualCount, Is.EqualTo(1));
            Assert.That(hazardView.CaptainBreakVisualCount, Is.EqualTo(1));
        }

        [Test]
        public void MonsterSpawnerViewAndSquadHelper_FireDeathShardsAndSpawnSquadWithCaptain()
        {
            var playerGo = Track("TestSquadPlayer");
            var playerView = playerGo.AddComponent<PlayerView>();
            InvokeAwake(playerView);

            var projGo = Track("TestEnemyProj");
            var enemyProj = projGo.AddComponent<EnemyProjectileManagerView>();
            enemyProj.Initialize(playerView);
            enemyProj.SetEventBus(playerView.EventBus);

            var spawnerGo = Track("TestSquadSpawner");
            var spawnerView = spawnerGo.AddComponent<MonsterSpawnerView>();
            InvokeAwake(spawnerView);
            spawnerView.Initialize(playerView);
            spawnerView.SetEnemyProjectileManager(enemyProj);

            // 1. Death shard burst event fires 4 radial projectiles
            playerView.EventBus.Publish(new MonsterDeathShardBurstEvent(Vector2D.Zero, MonsterType.ObsidianGolem, 4, 20f, 4.6f));
            Assert.That(enemyProj.ActiveCount, Is.EqualTo(4));

            // 2. Squad helper spawns PhalanxEscort with 4 members & 1 assigned Captain
            var director = new SquadFormationDirector(eventBus: playerView.EventBus);
            int spawned = MonsterSquadSpawnHelper.SpawnFormationImmediate(
                director, SquadFormationKind.PhalanxEscort, spawnerView, GameAct.Act1, 2, 100f,
                Vector2D.Zero, Vector2.right, 1.0f, 1.0f, MonsterType.Slime);

            Assert.That(spawned, Is.EqualTo(4));
            int captains = 0;
            var active = spawnerView.DomainSpawner.ActiveMonsters;
            for (int i = 0; i < active.Count; i++)
            {
                if (active[i].IsSquadCaptain) captains++;
            }
            Assert.That(captains, Is.EqualTo(1));
        }
    }
}
