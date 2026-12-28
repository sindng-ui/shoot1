using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.Session;
using HappyShoot.Domain.Skills;
using HappyShoot.Domain.Spatial;
using HappyShoot.View.Assets;
using HappyShoot.View.Modes;
using HappyShoot.View.Monsters;
using HappyShoot.View.Player;
using HappyShoot.View.Projectiles;
using HappyShoot.View.UI;

namespace HappyShoot.View.Tests.Architecture
{
    [TestFixture]
    public class Stage4BossPatternAndVisualGuardTests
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

        private static void InvokeAwake(MonoBehaviour mb)
        {
            if (mb == null) return;
            var awake = mb.GetType().GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic);
            awake?.Invoke(mb, null);
        }

        [Test]
        public void BossPatternDispatcher_RegistersAll7BossTypes_BindsTicksAndAutoClearsOnDeath_ZeroGc()
        {
            var bus = new EventBus();
            var playerGo = Track(new GameObject("BossDispatchPlayer"));
            var playerView = playerGo.AddComponent<PlayerView>();
            InvokeAwake(playerView);

            var projGo = Track(new GameObject("BossDispatchEnemyProj"));
            var projMgr = projGo.AddComponent<EnemyProjectileManagerView>();
            projMgr.Initialize(playerView);

            var laserGo = Track(new GameObject("BossDispatchLaser"));
            var laserMgr = laserGo.AddComponent<BossLaserBeamManagerView>();
            laserMgr.Initialize(bus, playerView);

            var hazardGo = Track(new GameObject("BossDispatchHazard"));
            var hazardMgr = hazardGo.AddComponent<BossHazardZoneManagerView>();
            hazardMgr.Initialize(bus, playerView);

            var lichGo = Track(new GameObject("BossDispatchLich"));
            var lichCtrl = lichGo.AddComponent<ArchLichPatternController>();

            var balthazarGo = Track(new GameObject("BossDispatchBalthazar"));
            var balthazarCtrl = balthazarGo.AddComponent<BalthazarBossPatternController>();

            var dispatcher = new BossPatternDispatcher();
            dispatcher.Register(new Act1ClassicBossPatternController(laserMgr, hazardMgr));
            dispatcher.Register(lichCtrl);
            dispatcher.Register(balthazarCtrl);
            dispatcher.Register(new IgnisBossPatternController());
            dispatcher.Register(new OblivionBossPatternController());

            MonsterType[] all7Bosses =
            {
                MonsterType.Boss,
                MonsterType.Boss2,
                MonsterType.Boss3,
                MonsterType.BossDreadJuggernaut,
                MonsterType.BossBerserkBalthazar,
                MonsterType.BossIgnisLord,
                MonsterType.BossOblivionEmperor
            };

            for (int i = 0; i < all7Bosses.Length; i++)
            {
                Assert.IsTrue(dispatcher.HasControllerFor(all7Bosses[i]), $"Missing boss pattern controller for {all7Bosses[i]}.");
            }
            Assert.AreEqual(2, dispatcher.GetRegisteredControllerCount(MonsterType.Boss3),
                "Boss3 must compose both Act1ClassicBossPatternController and ArchLichPatternController.");

            // Bind Boss3 (2 controllers) + Ignis (1 controller) + Oblivion (1 controller) -> 4 active
            var grid = new SpatialGrid2D<MonsterEntity>(4f);
            var spawner = new MonsterSpawner(grid, bus);
            var boss3 = spawner.SpawnByDefinition(MonsterDefinition.GetDefinition(MonsterType.Boss3), new Vector2D(5f, 0f));
            var ignis = spawner.SpawnByDefinition(MonsterDefinition.GetDefinition(MonsterType.BossIgnisLord), new Vector2D(6f, 0f));
            var oblivion = spawner.SpawnByDefinition(MonsterDefinition.GetDefinition(MonsterType.BossOblivionEmperor), new Vector2D(7f, 0f));

            var ctx3 = new BossPatternBindContext(boss3, playerView, projMgr, spawner, null, bus);
            var ctxIgnis = new BossPatternBindContext(ignis, playerView, projMgr, spawner, null, bus);
            var ctxObliv = new BossPatternBindContext(oblivion, playerView, projMgr, spawner, null, bus);

            Assert.IsTrue(dispatcher.TryBind(in ctx3));
            Assert.IsTrue(dispatcher.TryBind(in ctxIgnis));
            Assert.IsTrue(dispatcher.TryBind(in ctxObliv));
            Assert.AreEqual(4, dispatcher.ActiveCount);

            // Warmup tick then kill all 3 -> auto-clear reduces ActiveCount to 0 cleanly
            dispatcher.Tick(0.016f);
            boss3.TakeDamage(999999f);
            ignis.TakeDamage(999999f);
            oblivion.TakeDamage(999999f);
            dispatcher.Tick(0.016f);
            Assert.AreEqual(0, dispatcher.ActiveCount, "Dead bosses must auto-clear from BossPatternDispatcher.");

            // Bind Ignis alone and verify steady-state 0-GC Tick
            var ignis2 = spawner.SpawnByDefinition(MonsterDefinition.GetDefinition(MonsterType.BossIgnisLord), new Vector2D(6f, 0f));
            var ctxIgnis2 = new BossPatternBindContext(ignis2, playerView, projMgr, spawner, null, bus);
            dispatcher.TryBind(in ctxIgnis2);
            dispatcher.Tick(0.016f);

            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 20; i++)
            {
                dispatcher.Tick(0.016f);
            }
            long alloc = GC.GetAllocatedBytesForCurrentThread() - before;
            Assert.AreEqual(0L, alloc, "BossPatternDispatcher.Tick must allocate 0 bytes in steady state.");

            dispatcher.ClearAll();
            Assert.AreEqual(0, dispatcher.ActiveCount);
        }

        [Test]
        public void EndlessModeController_BossRushSpawns_BindActiveBossPatternViaDispatcher()
        {
            var bus = new EventBus();
            var session = new GameSessionEntity(bus);
            session.StartGame(GameAct.Act1, GamePlayMode.EndlessSurvival);

            var playerGo = Track(new GameObject("EndlessBossPlayer"));
            var playerView = playerGo.AddComponent<PlayerView>();
            InvokeAwake(playerView);

            var spawnerGo = Track(new GameObject("EndlessBossSpawner"));
            var spawner = spawnerGo.AddComponent<MonsterSpawnerView>();
            InvokeAwake(spawner);
            spawner.Initialize(playerView);

            var projGo = Track(new GameObject("EndlessBossEnemyProj"));
            var projMgr = projGo.AddComponent<EnemyProjectileManagerView>();
            projMgr.Initialize(playerView);

            var laserGo = Track(new GameObject("EndlessLaser"));
            var laserMgr = laserGo.AddComponent<BossLaserBeamManagerView>();
            laserMgr.Initialize(bus, playerView);

            var hazardGo = Track(new GameObject("EndlessHazard"));
            var hazardMgr = hazardGo.AddComponent<BossHazardZoneManagerView>();
            hazardMgr.Initialize(bus, playerView);

            var dispatcher = new BossPatternDispatcher();
            dispatcher.Register(new Act1ClassicBossPatternController(laserMgr, hazardMgr));
            dispatcher.Register(new IgnisBossPatternController());
            dispatcher.Register(new OblivionBossPatternController());

            var endlessGo = Track(new GameObject("EndlessBossCtrl"));
            var endless = endlessGo.AddComponent<EndlessModeController>();
            endless.Initialize(playerView, spawner, null, session, null, null, null, bus);
            endless.SetBossPatternDispatcher(dispatcher, projMgr);
            endless.StartEndlessMode();

            // Advance 61 seconds -> triggers first Endless Boss Rush (Boss 1) and binds pattern!
            for (int i = 0; i < 61; i++)
            {
                endless.Tick(1.0f);
            }

            Assert.GreaterOrEqual(dispatcher.ActiveCount, 1, "Endless Boss Rush must bind spawned boss to BossPatternDispatcher.");

            endless.Exit();
            Assert.AreEqual(0, dispatcher.ActiveCount, "Exiting Endless mode must clear active boss patterns.");
        }

        [Test]
        public void MonsterVisualRegistry_AndPresetHelper_CoverAll29TypesAccentDeathColorsAndArchetypeJellyMotion()
        {
            Array allTypes = Enum.GetValues(typeof(MonsterType));
            Assert.AreEqual(29, allTypes.Length);

            foreach (MonsterType t in allTypes)
            {
                ref readonly MonsterVisualSpec spec = ref MonsterVisualRegistry.GetSpec(t);
                Assert.Greater(spec.AccentPartColor.a, 0f, $"AccentPartColor alpha must be > 0 for {t}.");
                Assert.Greater(spec.DeathBurstColor.a, 0f, $"DeathBurstColor alpha must be > 0 for {t}.");

                MonsterVisualPresetHelper.EvaluateIdleJellyMotion(t, 1.25f, out float sx, out float sy, out float tz);
                Assert.IsFalse(float.IsNaN(sx) || float.IsNaN(sy) || float.IsNaN(tz), $"NaN jelly motion for {t}.");
            }
        }

        [Test]
        public void MonsterTuningConfig_Overrides_RoundTripThroughUnityJsonUtility_AndLegacySkillConfigsUnchanged()
        {
            var data = new SkillConfigData();
            data.Monsters.Overrides.Add(new MonsterTuningOverrideEntry(
                MonsterType.BossIgnisLord, maxHealth: 120000f, moveSpeed: 2.9f, contactDamage: 90f, expValue: 3000, goldValue: 8000, visualScale: 1.25f));
            data.Monsters.Overrides.Add(new MonsterTuningOverrideEntry(
                MonsterType.BoneMortar, maxHealth: 1100f, projectileSpeed: 4.5f, projectileDamage: 65f));

            string json = JsonUtility.ToJson(data, true);
            var restored = JsonUtility.FromJson<SkillConfigData>(json);
            Assert.IsNotNull(restored?.Monsters?.Overrides);
            Assert.AreEqual(2, restored.Monsters.Overrides.Count);

            var ignis = MonsterDefinition.FromConfig(MonsterType.BossIgnisLord, restored.Monsters);
            Assert.That(ignis.BaseMaxHealth, Is.EqualTo(120000f).Within(0.01f));
            Assert.That(restored.Monsters.GetVisualScale(MonsterType.BossIgnisLord), Is.EqualTo(1.25f).Within(0.001f));

            var mortar = MonsterDefinition.FromConfig(MonsterType.BoneMortar, restored.Monsters);
            Assert.That(mortar.BaseMaxHealth, Is.EqualTo(1100f).Within(0.01f));
            Assert.AreEqual(MonsterTargetType.Core, mortar.DefaultTargetType);
            Assert.IsTrue(restored.Monsters.TryGetProjectileOverride(MonsterType.BoneMortar, out float spd, out float dmg));
            Assert.That(spd, Is.EqualTo(4.5f).Within(0.001f));
            Assert.That(dmg, Is.EqualTo(65f).Within(0.001f));
        }

        [Test]
        public void Stage4StaticGuards_WavePhaseControllerRemoved_MonsterTypeSwitchZero_AndSandboxTabsCoverAll29Species()
        {
            string repoRoot = ResolveRepoRoot();
            Assert.IsNotNull(repoRoot);

            // 1. Legacy View WavePhaseController.cs must be removed
            string legacyWavePath = Path.Combine(repoRoot, "Assets", "src", "HappyShoot.View", "Monsters", "WavePhaseController.cs");
            Assert.IsFalse(File.Exists(legacyWavePath), "Legacy View WavePhaseController.cs must be migrated to Domain and removed.");

            // 2. MonsterType.cs must have zero MonsterType switch cases
            string monsterTypePath = Path.Combine(repoRoot, "Assets", "src", "HappyShoot.Domain", "Entities", "MonsterType.cs");
            string monsterTypeSrc = File.ReadAllText(monsterTypePath);
            Assert.That(monsterTypeSrc, Does.Not.Contain("case MonsterType."), "MonsterType.cs must delegate to MonsterArchetypeCatalog with zero switches.");

            // 3. Bonus A: Sandbox 3-page monster tabs cover ALL 29 MonsterType species + Zero-Blur
            var covered = new HashSet<MonsterType>();
            for (int p = 0; p < SkillTuningMonsterTabController.Pages.Length; p++)
            {
                var page = SkillTuningMonsterTabController.Pages[p];
                for (int i = 0; i < page.Length; i++)
                {
                    if (!page[i].IsVoidCore)
                    {
                        covered.Add(page[i].Type);
                    }
                }
            }

            Array allTypes = Enum.GetValues(typeof(MonsterType));
            Assert.AreEqual(allTypes.Length, covered.Count, "Sandbox monster tuning tabs must cover all 29 MonsterType species.");
            foreach (MonsterType t in allTypes)
            {
                Assert.IsTrue(covered.Contains(t), $"Sandbox monster tuning tabs missing {t}.");
            }

            // Build Sandbox MonsterTabController live in EditMode to verify Zero-Blur & page switching
            var root = Track(new GameObject("SandboxTabTestRoot", typeof(RectTransform)));
            int changeCount = 0;
            var tabs = SkillTuningMonsterTabController.Create(root.transform, () => changeCount++);
            tabs.SetVisible(true);
            tabs.SelectPage(1);
            Assert.AreEqual(1, tabs.CurrentPage);
            Assert.IsFalse(tabs.IsLegacyAct1Tab);
            Assert.AreEqual(MonsterType.Wraith, tabs.SelectedOverrideType);
            tabs.SelectPage(2);
            Assert.AreEqual(2, tabs.CurrentPage);
            Assert.AreEqual(MonsterType.MagmaSlime, tabs.SelectedOverrideType);
            Assert.AreEqual(2, changeCount);

            var comps = root.GetComponentsInChildren<Component>(true);
            for (int i = 0; i < comps.Length; i++)
            {
                Assert.That(comps[i].GetType().Name, Does.Not.Contain("Blur"));
            }
        }

        private static string ResolveRepoRoot()
        {
            string dir = Directory.GetCurrentDirectory();
            for (int depth = 0; depth <= 6 && !string.IsNullOrEmpty(dir); depth++)
            {
                if (File.Exists(Path.Combine(dir, "Assets", "Resources", "Config", "skill_configs.json")))
                    return dir;
                dir = Directory.GetParent(dir)?.FullName;
            }
            return null;
        }
    }
}
