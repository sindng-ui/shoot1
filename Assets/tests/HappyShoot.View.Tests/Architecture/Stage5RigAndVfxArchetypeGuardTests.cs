using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using HappyShoot.Domain.Combat;
using HappyShoot.Domain.Common;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.Session;
using HappyShoot.Domain.Skills;
using HappyShoot.Domain.Spatial;
using HappyShoot.View.CharacterMotion;
using HappyShoot.View.Player;
using HappyShoot.View.Projectiles;
using HappyShoot.View.UI;
using HappyShoot.View.Utils;

namespace HappyShoot.View.Tests.Architecture
{
    [TestFixture]
    public class Stage5RigAndVfxArchetypeGuardTests
    {
        private readonly List<GameObject> _created = new List<GameObject>();

        [TearDown]
        public void TearDown()
        {
            for (int i = _created.Count - 1; i >= 0; i--)
            {
                if (_created[i] != null) UnityEngine.Object.DestroyImmediate(_created[i]);
            }
            _created.Clear();
        }

        private GameObject Track(GameObject go)
        {
            if (go != null) _created.Add(go);
            return go;
        }

        [Test]
        public void HeroCharacterRigView_StrategyPattern_SwitchesAll3ClassesWithPreservedHierarchyAndZeroErrors()
        {
            var strategies = HeroRigStrategyRegistry.CreateAllStrategies();
            Assert.AreEqual(3, strategies.Length);
            Assert.IsInstanceOf<WarriorRigStrategy>(strategies[(int)CharacterClassType.Warrior]);
            Assert.IsInstanceOf<RangerRigStrategy>(strategies[(int)CharacterClassType.Ranger]);
            Assert.IsInstanceOf<WizardRigStrategy>(strategies[(int)CharacterClassType.Wizard]);

            var go = Track(new GameObject("Stage5_RigStrategyTest"));
            var rig = go.AddComponent<HeroCharacterRigView>();
            rig.Initialize(CharacterClassType.Warrior, isPlayer: true);

            CharacterClassType[] order =
            {
                CharacterClassType.Warrior,
                CharacterClassType.Ranger,
                CharacterClassType.Wizard,
                CharacterClassType.Warrior
            };

            string[] sampleSkills = { SkillIds.Slash, SkillIds.Bow, SkillIds.Fireball, SkillIds.Whirlwind };

            for (int i = 0; i < order.Length; i++)
            {
                rig.SetClassType(order[i]);
                rig.TriggerAnticipation(sampleSkills[i], Vector2.right, 0.12f);
                rig.TriggerSkillVisual(sampleSkills[i], Vector2.right, 3.0f, 150f, 2, isEvolved: i % 2 == 1);
                if (order[i] == CharacterClassType.Ranger) rig.TriggerGlaiveCatch();
                rig.UpdateTopDown(0.016f, new Vector3(0.05f, 0f, 0f), HeroSpriteHelper.ViewDirection.Side, targetFacingLeft: false, worldY: 0f);

                Assert.IsNotNull(go.transform.Find("BodyVisual"));
                Assert.IsNotNull(go.transform.Find("BlobShadow"));
                Assert.IsNotNull(go.transform.Find("WeaponPivot/WeaponVisual"));
                Assert.IsNotNull(rig.BodyRenderer.sprite);
                Assert.IsNotNull(rig.WeaponRenderer.sprite);
            }
        }

        [Test]
        public void PlayerView_UnifiedSkillVisualTriggerEvent_FiltersByCasterIdAndDrivesRig()
        {
            var go = Track(new GameObject("Stage5_PlayerViewTriggerTest"));
            var pv = go.AddComponent<PlayerView>();
            typeof(PlayerView).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic)?.Invoke(pv, null);
            Assert.IsNotNull(pv.Entity);
            Assert.IsNotNull(pv.EventBus);
            Assert.IsNotNull(pv.RigView);

            int leaderId = pv.Entity.Id;

            // Mismatched casterId (companion or other hero) must be ignored cleanly
            Assert.DoesNotThrow(() =>
            {
                pv.EventBus.Publish(new SkillVisualTriggerEvent(leaderId + 99, SkillIds.Fireball, Vector2D.Zero, Vector2D.Right, 2.5f, 0f, 1, false));
            });

            // Matching casterId drives all archetypes cleanly
            string[] skills = { SkillIds.Slash, SkillIds.BloodEater, SkillIds.Bow, SkillIds.Glaive, SkillIds.Fireball, SkillIds.Blizzard };
            Assert.DoesNotThrow(() =>
            {
                for (int i = 0; i < skills.Length; i++)
                {
                    pv.EventBus.Publish(new SkillVisualTriggerEvent(leaderId, skills[i], Vector2D.Zero, Vector2D.Right, 3.0f, 150f, 1, i == 1));
                }
            });
        }

        [Test]
        public void UnifiedFourVfxRenderers_SyncWithDomainSimulation_RespectOpacitySideScrollAndLiveTuning_AndClearAll()
        {
            var bus = new EventBus();
            var rng = new SeededRandomSource(99);
            using var sim = new SkillFieldSimulation(bus, rng);
            var session = new GameSessionEntity(bus);
            var leader = PlayerClassFactory.CreatePlayer(1, CharacterClassType.Wizard, Vector2D.Zero, bus);
            var emptyGrid = new SpatialGrid2D<MonsterEntity>(4f);

            var cometGo = Track(new GameObject("Stage5_CometVfx"));
            var cometVfx = cometGo.AddComponent<CometExplosionVfxView>();
            cometVfx.Initialize(bus, sim);

            var zoneGo = Track(new GameObject("Stage5_ZoneVfx"));
            var zoneVfx = zoneGo.AddComponent<PersistentZoneVfxView>();
            zoneVfx.Initialize(bus, sim);
            zoneVfx.SetGameSession(session);

            var radialGo = Track(new GameObject("Stage5_RadialVfx"));
            var radialVfx = radialGo.AddComponent<RadialSlashWaveVfxView>();
            radialVfx.Initialize(bus, radialGo.transform);

            var chainGo = Track(new GameObject("Stage5_ChainVfx"));
            var chainVfx = chainGo.AddComponent<ChainBoomerangVfxView>();
            chainVfx.Initialize(bus, sim);

            // Publish representative events across all 4 VFX archetypes
            bus.Publish(new FireballLaunchedEvent(Vector2D.Zero, new Vector2D(8f, 0f), 2.5f, 30f, 12f));
            bus.Publish(new BlizzardExecutedEvent(new Vector2D(3f, 0f), 3.5f, 3.0f, 0.4f, 15f, 0.35f, 2f, true));
            bus.Publish(new GlacialCataclysmExecutedEvent(new Vector2D(-3f, 0f), 4.0f, 3.0f, 0.4f, 20f, 0.4f, 2f, 2f, 50f, 0.8f, 100f, true, true));
            bus.Publish(new ArrowRainExecutedEvent(new Vector2D(2f, 2f), 3.0f, 1.5f, 20, 12f));
            bus.Publish(new GroundStompExecutedEvent(Vector2D.Zero, Vector2D.Right, 5f, 1.2f, 1, new[] { new Vector2D(2f, 0f) }));
            bus.Publish(new WhirlwindExecutedEvent(Vector2D.Zero, 3.0f));
            bus.Publish(new BloodEaterExecutedEvent(1, Vector2D.Zero, 0f, 3.5f, 150f, 45f, 5f));
            bus.Publish(new FrostNovaExecutedEvent(Vector2D.Zero, 3.5f, 25f));
            bus.Publish(new WindGlaiveExecutedEvent(Vector2D.Zero, Vector2D.Right, 25f, 8f, 14f, 1));
            bus.Publish(new ChainLightningExecutedEvent(Vector2D.Zero, new List<Vector2D> { new Vector2D(2f, 1f), new Vector2D(4f, 0f) }, 25f));

            // Live tuning updates decal opacity without singletons
            bus.Publish(new SkillZoneLiveTuningEvent(isCataclysm: false, hasDecalOpacity: true, decalOpacity: 0.62f));
            bus.Publish(new SkillZoneLiveTuningEvent(isCataclysm: true, hasDecalOpacity: true, decalOpacity: 0.78f));
            Assert.That(zoneVfx.BlizzardDecalOpacity, Is.EqualTo(0.62f).Within(0.005f));
            Assert.That(zoneVfx.CataclysmDecalOpacity, Is.EqualTo(0.78f).Within(0.005f));

            sim.Tick(0.05f, leader, emptyGrid, isSideScrollMode: false);
            Assert.Greater(sim.ActiveCometCount, 0);
            Assert.Greater(sim.ActiveStormZoneCount, 0);
            Assert.Greater(sim.ActiveArrowRainCount, 0);
            Assert.Greater(sim.ActiveBoomerangCount, 0);
            Assert.Greater(radialVfx.ActiveVisualCount, 0);
            Assert.Greater(chainVfx.ActiveVisualCount, 0);

            // ClearAll resets both simulation and all 4 renderers
            sim.ClearAll();
            cometVfx.ClearAll();
            zoneVfx.ClearAll();
            radialVfx.ClearAll();
            chainVfx.ClearAll();

            Assert.AreEqual(0, cometVfx.ActiveVisualCount);
            Assert.AreEqual(0, zoneVfx.ActiveStormVisualCount);
            Assert.AreEqual(0, zoneVfx.ActiveRainVisualCount);
            Assert.AreEqual(0, radialVfx.ActiveVisualCount);
            Assert.AreEqual(0, chainVfx.ActiveVisualCount);
        }

        [Test]
        public void PerformanceDiagnosticsHudView_DisplaysZeroGcSkillFieldTelemetry()
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            var bus = new EventBus();
            var session = new GameSessionEntity(bus);
            using var sim = new SkillFieldSimulation(bus, new SeededRandomSource(12));

            var hudGo = Track(new GameObject("Stage5_PerfHudTelemetry"));
            var perfHud = hudGo.AddComponent<PerformanceDiagnosticsHudView>();
            perfHud.Initialize(session, null, null, null);
            perfHud.SetSkillFieldSimulation(sim);

            bus.Publish(new FireballLaunchedEvent(Vector2D.Zero, new Vector2D(10f, 0f), 2f, 20f, 10f));
            bus.Publish(new BlizzardExecutedEvent(new Vector2D(3f, 0f), 3f, 3f, 0.5f, 10f, 0.3f, 1f, true));
            bus.Publish(new ArrowRainExecutedEvent(new Vector2D(2f, 0f), 2.5f, 2f, 16, 10f));
            bus.Publish(new WindGlaiveExecutedEvent(Vector2D.Zero, Vector2D.Right, 15f, 8f, 12f, 1));

            perfHud.SetVisible(true);
            Assert.AreEqual("Fields: C:1 Z:1 R:1 G:1", perfHud.CurrentFieldsTelemetryText);

            sim.ClearAll();
            perfHud.SetVisible(true);
            Assert.AreEqual("Fields: C:0 Z:0 R:0 G:0", perfHud.CurrentFieldsTelemetryText);
            perfHud.SetVisible(false);
#else
            Assert.Pass("PerformanceDiagnosticsHudView is compiled out in Release builds.");
#endif
        }

        [Test]
        public void Stage5StaticGuards_Legacy11SkillManagersDeleted_AndViewSingletonsAtMost8()
        {
            Assembly viewAsm = typeof(CometExplosionVfxView).Assembly;
            string[] deletedLegacyNames =
            {
                "FireballSkillManagerView", "MeteorStrikeManagerView", "BlizzardManagerView",
                "GlacialCataclysmManagerView", "ArrowRainManagerView", "WindGlaiveManagerView",
                "BloodEaterManagerView", "GroundStompManagerView", "WhirlwindManagerView",
                "MagicSkillManagerView", "StormBowManagerView"
            };

            Type[] allTypes = viewAsm.GetTypes();
            var typeNames = new HashSet<string>(StringComparer.Ordinal);
            var singletons = new List<string>();
            const BindingFlags staticPub = BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly;

            for (int i = 0; i < allTypes.Length; i++)
            {
                Type t = allTypes[i];
                typeNames.Add(t.Name);
                if (t.GetProperty("Instance", staticPub) != null || t.GetField("Instance", staticPub) != null)
                {
                    singletons.Add(t.FullName);
                }
            }

            for (int i = 0; i < deletedLegacyNames.Length; i++)
            {
                Assert.IsFalse(typeNames.Contains(deletedLegacyNames[i]), $"Legacy manager {deletedLegacyNames[i]} must remain deleted.");
            }

            Type[] unifiedTypes =
            {
                typeof(CometExplosionVfxView),
                typeof(PersistentZoneVfxView),
                typeof(RadialSlashWaveVfxView),
                typeof(ChainBoomerangVfxView)
            };
            for (int i = 0; i < unifiedTypes.Length; i++)
            {
                Assert.IsNull(unifiedTypes[i].GetProperty("Instance", staticPub), $"{unifiedTypes[i].Name} must NOT be a singleton.");
                Assert.IsNull(unifiedTypes[i].GetField("Instance", staticPub), $"{unifiedTypes[i].Name} must NOT have static Instance field.");
            }

            Assert.LessOrEqual(singletons.Count, 8, $"Stage 5 View singleton limit exceeded ({singletons.Count} > 8): {string.Join(", ", singletons)}");
        }
    }
}
