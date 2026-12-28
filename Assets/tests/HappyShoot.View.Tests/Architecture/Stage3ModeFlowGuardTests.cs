using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.Leveling;
using HappyShoot.Domain.Progression;
using HappyShoot.Domain.Save;
using HappyShoot.Domain.Session;
using HappyShoot.Domain.Spatial;
using HappyShoot.View.Audio;
using HappyShoot.View.Background;
using HappyShoot.View.Bastion;
using HappyShoot.View.Cameras;
using HappyShoot.View.Chests;
using HappyShoot.View.Companion;
using HappyShoot.View.Effects;
using HappyShoot.View.Flow;
using HappyShoot.View.Gems;
using HappyShoot.View.Hub;
using HappyShoot.View.Modes;
using HappyShoot.View.Monsters;
using HappyShoot.View.Player;
using HappyShoot.View.Projectiles;
using HappyShoot.View.SideScroll;
using HappyShoot.View.UI;
using HappyShoot.View.UI.Core;
using HappyShoot.View.Utils;

namespace HappyShoot.View.Tests.Architecture
{
    [TestFixture]
    public class Stage3ModeFlowGuardTests
    {
        private readonly List<GameObject> _created = new List<GameObject>();

        private sealed class FakeModeController : IGameModeController
        {
            public GamePlayMode ModeId { get; }
            public GameAct DefaultAct { get; }
            public bool IsModeActive { get; private set; }
            public int EnterCount { get; private set; }
            public int TickCount { get; private set; }
            public int ExitCount { get; private set; }
            public int ResetCount { get; private set; }
            public ModeTransitionContext LastContext { get; private set; }

            public FakeModeController(GamePlayMode modeId, GameAct defaultAct)
            {
                ModeId = modeId;
                DefaultAct = defaultAct;
            }

            public void Enter(in ModeTransitionContext ctx)
            {
                IsModeActive = true;
                EnterCount++;
                LastContext = ctx;
            }

            public void Tick(float dt) => TickCount++;
            public void Exit() { IsModeActive = false; ExitCount++; }
            public void ResetForNewRun() => ResetCount++;
        }

        [TearDown]
        public void TearDown()
        {
            TimeScaleManager.ResetAll();
            AimReticleView.SuppressInHub = false;

            for (int i = _created.Count - 1; i >= 0; i--)
            {
                if (_created[i] != null) UnityEngine.Object.DestroyImmediate(_created[i]);
            }
            _created.Clear();

            var cm = UnityEngine.Object.FindFirstObjectByType<UiCanvasManager>();
            if (cm != null) UnityEngine.Object.DestroyImmediate(cm.gameObject);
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
        public void GameFlowDirector_Full9ModeAtomicCycle_TicksOnlyActiveModeAndLeavesZeroContamination()
        {
            var eventBus = new EventBus();
            var session = new GameSessionEntity(eventBus);

            var camGo = Track(new GameObject("FlowTestCam"));
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;

            var bgGo = Track(new GameObject("FlowTestBg"));
            var bg = bgGo.AddComponent<BackgroundManager>();
            bg.Initialize(cam, eventBus);

            var directorGo = Track(new GameObject("FlowTestDirector"));
            var director = directorGo.AddComponent<GameFlowDirector>();

            var runtime = new GameRuntimeContext
            {
                MainCamera = cam,
                BackgroundManager = bg,
                EventBus = eventBus,
                GameSession = session
            };
            director.Initialize(runtime);

            var modes = new Dictionary<GamePlayMode, FakeModeController>
            {
                { GamePlayMode.HubSanctuary, new FakeModeController(GamePlayMode.HubSanctuary, GameAct.Act1) },
                { GamePlayMode.TopDownSurvival, new FakeModeController(GamePlayMode.TopDownSurvival, GameAct.Act1) },
                { GamePlayMode.SideScrollDimension, new FakeModeController(GamePlayMode.SideScrollDimension, GameAct.Act1) },
                { GamePlayMode.BastionDefense, new FakeModeController(GamePlayMode.BastionDefense, GameAct.Act2) },
                { GamePlayMode.CarriageEscape, new FakeModeController(GamePlayMode.CarriageEscape, GameAct.Act2) },
                { GamePlayMode.Act3Volcano, new FakeModeController(GamePlayMode.Act3Volcano, GameAct.Act3) },
                { GamePlayMode.Act4VoidCitadel, new FakeModeController(GamePlayMode.Act4VoidCitadel, GameAct.Act4) },
                { GamePlayMode.EndlessSurvival, new FakeModeController(GamePlayMode.EndlessSurvival, GameAct.Act1) },
                { GamePlayMode.Sandbox, new FakeModeController(GamePlayMode.Sandbox, GameAct.Act1) }
            };
            foreach (var kvp in modes) director.RegisterMode(kvp.Value);

            var cycle = new (GameAct Act, GamePlayMode Mode)[]
            {
                (GameAct.Act1, GamePlayMode.HubSanctuary),
                (GameAct.Act1, GamePlayMode.TopDownSurvival),
                (GameAct.Act1, GamePlayMode.SideScrollDimension),
                (GameAct.Act1, GamePlayMode.TopDownSurvival),
                (GameAct.Act2, GamePlayMode.BastionDefense),
                (GameAct.Act2, GamePlayMode.CarriageEscape),
                (GameAct.Act3, GamePlayMode.Act3Volcano),
                (GameAct.Act4, GamePlayMode.Act4VoidCitadel),
                (GameAct.Act1, GamePlayMode.EndlessSurvival),
                (GameAct.Act1, GamePlayMode.Sandbox),
                (GameAct.Act1, GamePlayMode.HubSanctuary)
            };

            for (int i = 0; i < cycle.Length; i++)
            {
                var step = cycle[i];
                Assert.IsTrue(director.TransitionTo(step.Act, step.Mode), $"Transition #{i} to {step.Mode} failed.");
                director.Tick(0.016f);

                Assert.AreEqual(step.Mode, director.CurrentModeId);
                Assert.AreEqual(step.Act, director.CurrentAct);
                Assert.AreEqual(step.Mode, session.CurrentMode);
                Assert.AreEqual(step.Act, session.CurrentAct);

                int activeCount = 0;
                foreach (var kvp in modes)
                {
                    if (kvp.Value.IsModeActive) activeCount++;
                }
                Assert.AreEqual(1, activeCount, $"Exactly 1 mode must be active after transitioning to {step.Mode}.");
                Assert.IsTrue(modes[step.Mode].IsModeActive);
            }

            Assert.AreEqual(cycle.Length, director.TransitionCount);
            Assert.AreEqual(2, modes[GamePlayMode.HubSanctuary].EnterCount);
            Assert.AreEqual(1, modes[GamePlayMode.HubSanctuary].ExitCount);
            Assert.AreEqual(2, modes[GamePlayMode.TopDownSurvival].TickCount);
            Assert.AreEqual(1, modes[GamePlayMode.BastionDefense].TickCount);
            Assert.IsFalse(TimeScaleManager.IsPaused);
        }

        [Test]
        public void BackgroundManager_DecouplesAudioViaBiomeThemeChangedEvent_AndHubEntryPreservesHubAmbience()
        {
            var eventBus = new EventBus();
            var session = new GameSessionEntity(eventBus);

            var camGo = Track(new GameObject("AudioDecoupleCam"));
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;

            var bgGo = Track(new GameObject("AudioDecoupleBg"));
            var bg = bgGo.AddComponent<BackgroundManager>();
            bg.Initialize(cam, eventBus);

            var ambGo = Track(new GameObject("AudioDecoupleAmbience"));
            var amb = ambGo.AddComponent<BiomeAmbiencePlayer>();
            amb.Initialize(null);

            using (var coord = new BattleAudioEventCoordinator(eventBus, soundMgr: null, ambience: amb))
            {
                var directorGo = Track(new GameObject("AudioDecoupleDirector"));
                var director = directorGo.AddComponent<GameFlowDirector>();
                director.Initialize(new GameRuntimeContext
                {
                    MainCamera = cam,
                    BackgroundManager = bg,
                    EventBus = eventBus,
                    GameSession = session
                });
                director.RegisterMode(new FakeModeController(GamePlayMode.HubSanctuary, GameAct.Act1));
                director.RegisterMode(new FakeModeController(GamePlayMode.Act3Volcano, GameAct.Act3));

                // Entering Hub via GameFlowDirector MUST keep HubSanctuary ambience (not overwritten by Act1!)
                director.EnterHub();
                Assert.AreEqual(AmbienceBiomeKind.HubSanctuary, amb.CurrentBiome,
                    "Hub entry must keep HubSanctuary ambience without spurious Act1 BiomeThemeChangedEvent.");

                // Switching to Act 3 publishes BiomeThemeChangedEvent -> ambience switches cleanly to Act3
                director.TransitionTo(GameAct.Act3, GamePlayMode.Act3Volcano);
                Assert.AreEqual(AmbienceBiomeKind.Act3, amb.CurrentBiome);

                // Direct biome rotation (e.g. Endless wave biome cycle) updates ambience purely via EventBus
                bg.SetBiomeTheme(GameAct.Act4);
                Assert.AreEqual(AmbienceBiomeKind.Act4, amb.CurrentBiome);
            }
        }

        [Test]
        public void GameFlowDirector_ReturnToHub_ClearsRunPoolsResetsSessionAndRestoresHubWithoutReload()
        {
            var eventBus = new EventBus();
            var session = new GameSessionEntity(eventBus);
            var levelSys = new LevelSystem(eventBus, startingLevel: 1);
            levelSys.AddExp(250);
            Assert.Greater(levelSys.Level, 1);

            var playerGo = Track(new GameObject("ReturnHubPlayer"));
            var playerView = playerGo.AddComponent<PlayerView>();
            InvokeAwake(playerView);

            var spawnerGo = Track(new GameObject("ReturnHubSpawner"));
            var spawner = spawnerGo.AddComponent<MonsterSpawnerView>();
            InvokeAwake(spawner);
            spawner.Initialize(playerView, levelSys);
            spawner.SpawnScaledMonster(MonsterType.Slime, new Vector2D(3f, 0f), 1f, 1f);
            Assert.Greater(spawner.ActiveViewCount, 0);

            var chestGo = Track(new GameObject("ReturnHubChests"));
            var chestView = chestGo.AddComponent<TreasureChestManagerView>();
            chestView.Initialize(playerView, null);
            chestView.DomainManager.SpawnChest(new Vector2D(2f, 2f), 100);
            Assert.AreEqual(1, chestView.DomainManager.ActiveCount);

            var directorGo = Track(new GameObject("ReturnHubDirector"));
            var director = directorGo.AddComponent<GameFlowDirector>();
            var act1Fake = new FakeModeController(GamePlayMode.TopDownSurvival, GameAct.Act1);
            var hubFake = new FakeModeController(GamePlayMode.HubSanctuary, GameAct.Act1);
            director.Initialize(new GameRuntimeContext
            {
                EventBus = eventBus,
                GameSession = session,
                LevelSystem = levelSys,
                PlayerView = playerView,
                SpawnerView = spawner,
                ChestView = chestView
            });
            director.RegisterMode(act1Fake);
            director.RegisterMode(hubFake);

            director.TransitionTo(GameAct.Act1, GamePlayMode.TopDownSurvival);
            session.AddKill(15);
            session.AddGold(200);
            TimeScaleManager.PushPause("pause_menu");
            Assert.IsTrue(TimeScaleManager.IsPaused);

            director.ReturnToHub();

            Assert.AreEqual(GamePlayMode.HubSanctuary, director.CurrentModeId);
            Assert.IsTrue(hubFake.IsModeActive);
            Assert.IsFalse(act1Fake.IsModeActive);
            Assert.AreEqual(1, act1Fake.ExitCount);
            Assert.AreEqual(1, act1Fake.ResetCount);
            Assert.AreEqual(0, spawner.ActiveViewCount, "ReturnToHub must clear active monster views.");
            Assert.AreEqual(0, chestView.DomainManager.ActiveCount, "ReturnToHub must clear active chests.");
            Assert.AreEqual(1, levelSys.Level, "ReturnToHub must reset LevelSystem to Lv.1.");
            Assert.AreEqual(0, session.KillCount);
            Assert.AreEqual(0, session.GoldEarned);
            Assert.AreEqual(GameState.None, session.CurrentState);
            Assert.IsFalse(TimeScaleManager.IsPaused, "ReturnToHub must clear pause stack cleanly.");
        }

        [Test]
        public void SideScrollModeController_EnterAndExit_RestoresStatsCameraCompanionsAndUsesZeroFindObjectsByType()
        {
            var camGo = Track(new GameObject("SideScrollGuardCam"));
            var cam = camGo.AddComponent<Camera>();
            cam.tag = "MainCamera";
            cam.orthographic = true;
            cam.orthographicSize = 9.0f;
            var camFollow = camGo.AddComponent<CameraFollowView>();
            camFollow.TargetOrthoSize = 9.0f;

            var bgGo = Track(new GameObject("SideScrollGuardBg"));
            var bg = bgGo.AddComponent<BackgroundManager>();
            bg.Initialize(cam);

            var playerGo = Track(new GameObject("SideScrollGuardPlayer"));
            var playerView = playerGo.AddComponent<PlayerView>();
            InvokeAwake(playerView);
            var inputHandler = playerGo.AddComponent<PlayerInputHandler>();
            InvokeAwake(inputHandler);
            var baseStats = playerView.Entity.Stats;

            var spawnerGo = Track(new GameObject("SideScrollGuardSpawner"));
            var spawner = spawnerGo.AddComponent<MonsterSpawnerView>();
            InvokeAwake(spawner);
            spawner.Initialize(playerView);
            spawner.SpawnScaledMonster(MonsterType.Slime, new Vector2D(5f, 0f), 1f, 1f);

            var compMgrGo = Track(new GameObject("SideScrollGuardCompMgr"));
            var compMgr = compMgrGo.AddComponent<CompanionManagerView>();
            compMgr.Initialize(playerView, spawner, null, playerView.EventBus, null);
            compMgr.SetWarriorActive(true); // Active companion
            // Ranger stays locked/inactive -> MUST remain inactive after SideScroll exit!
            Assert.IsTrue(compMgr.IsWarriorActive);
            Assert.IsFalse(compMgr.IsRangerActive);

            var session = new GameSessionEntity(playerView.EventBus);
            var sideGo = Track(new GameObject("SideScrollGuardCtrl"));
            var sideCtrl = sideGo.AddComponent<SideScrollModeController>();
            sideCtrl.Initialize(playerView, compMgr, spawner, null, camFollow, session, null, null, bg);

            var enterCtx = new ModeTransitionContext(GameAct.Act1, GamePlayMode.SideScrollDimension);
            sideCtrl.Enter(in enterCtx);

            Assert.IsTrue(sideCtrl.IsModeActive);
            Assert.IsFalse(bg.gameObject.activeSelf);
            Assert.IsTrue(spawner.IsSpawningSuppressed);
            Assert.AreEqual(0, spawner.ActiveViewCount);
            Assert.IsTrue(inputHandler.IsSideScrollMode);
            Assert.IsNotNull(inputHandler.ActiveSideScrollPlatformManager);
            Assert.IsFalse(compMgr.IsWarriorActive, "Active companion must be hidden during SideScroll.");
            Assert.IsFalse(compMgr.IsRangerActive);
            Assert.IsTrue(camFollow.LockYAxis);
            Assert.AreEqual(7.5f, camFollow.TargetOrthoSize, 0.001f);
            Assert.Greater(playerView.Entity.Stats.AttackPowerMultiplier, baseStats.AttackPowerMultiplier);

            sideCtrl.Exit();

            Assert.IsFalse(sideCtrl.IsModeActive);
            Assert.IsTrue(bg.gameObject.activeSelf);
            Assert.IsFalse(spawner.IsSpawningSuppressed);
            Assert.IsFalse(inputHandler.IsSideScrollMode);
            Assert.IsNull(inputHandler.ActiveSideScrollPlatformManager, "SideScrollPlatformManager must detach on Exit.");
            Assert.IsTrue(compMgr.IsWarriorActive, "Previously active companion must restore on Exit.");
            Assert.IsFalse(compMgr.IsRangerActive, "Locked companion must NEVER be resurrected on Exit.");
            Assert.IsFalse(camFollow.LockYAxis);
            Assert.AreEqual(9.0f, camFollow.TargetOrthoSize, 0.001f);
            Assert.AreEqual(0f, camFollow.OffsetX, 0.001f);
            Assert.AreEqual(baseStats.AttackPowerMultiplier, playerView.Entity.Stats.AttackPowerMultiplier, 0.001f);

            // Static source check: SideScrollModeController.cs must contain ZERO FindObjectsByType calls
            string repoRoot = ResolveRepoRoot();
            Assert.IsNotNull(repoRoot);
            string srcPath = Path.Combine(repoRoot, "Assets", "src", "HappyShoot.View", "SideScroll", "SideScrollModeController.cs");
            string src = File.ReadAllText(srcPath);
            Assert.That(src, Does.Not.Contain("FindObjectsByType"), "SideScrollModeController must not call FindObjectsByType.");
        }

        [Test]
        public void Stage3SingletonDiet_12RemovedTypesHaveNoInstance_AndF3HudTracksFlowTelemetry()
        {
            Type[] removedSingletonTypes =
            {
                typeof(BastionDefenseController),
                typeof(RailShooterEscapeController),
                typeof(EndlessModeController),
                typeof(SideScrollModeController),
                typeof(SideScrollPlatformManager),
                typeof(HubSanctuaryController),
                typeof(BiomeAmbiencePlayer),
                typeof(SoundManagerView),
                typeof(BackgroundManager),
                typeof(ImpactCutLineVfxView),
                typeof(VacuumBannerTextView),
                typeof(GameFlowDirector)
            };

            const BindingFlags flags = BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly;
            for (int i = 0; i < removedSingletonTypes.Length; i++)
            {
                Type t = removedSingletonTypes[i];
                Assert.IsNull(t.GetProperty("Instance", flags), $"{t.Name} must not expose public static Instance property.");
                Assert.IsNull(t.GetField("Instance", flags), $"{t.Name} must not expose public static Instance field.");
            }

            // Legacy combined Act3Act4CampaignController must be split and removed
            Assembly viewAsm = typeof(GameFlowDirector).Assembly;
            Assert.IsNull(viewAsm.GetType("HappyShoot.View.Modes.Act3Act4CampaignController"),
                "Act3Act4CampaignController must be split into Act3VolcanoModeController & Act4VoidCitadelModeController.");
            Assert.IsNotNull(typeof(Act3VolcanoModeController));
            Assert.IsNotNull(typeof(Act4VoidCitadelModeController));
            Assert.IsNotNull(typeof(Act1SurvivalModeController));
            Assert.IsNotNull(typeof(SandboxModeController));

#if UNITY_EDITOR || DEVELOPMENT_BUILD
            var bus = new EventBus();
            var session = new GameSessionEntity(bus);
            var directorGo = Track(new GameObject("F3TelemetryDirector"));
            var director = directorGo.AddComponent<GameFlowDirector>();
            director.Initialize(new GameRuntimeContext { EventBus = bus, GameSession = session });
            director.RegisterMode(new FakeModeController(GamePlayMode.HubSanctuary, GameAct.Act1));
            director.RegisterMode(new FakeModeController(GamePlayMode.Act4VoidCitadel, GameAct.Act4));

            var hudGo = Track(new GameObject("F3TelemetryHud"));
            var perfHud = hudGo.AddComponent<PerformanceDiagnosticsHudView>();
            perfHud.Initialize(session, null, null, null);
            perfHud.SetFlowDirector(director);

            director.EnterHub();
            perfHud.SetVisible(true);
            Assert.That(perfHud.CurrentFlowTelemetryText, Does.Contain("HubSanctuary"));
            Assert.That(perfHud.CurrentFlowTelemetryText, Does.Contain("Tx:1"));

            director.TransitionTo(GameAct.Act4, GamePlayMode.Act4VoidCitadel);
            perfHud.SetVisible(true);
            Assert.That(perfHud.CurrentFlowTelemetryText, Does.Contain("Act4Void"));
            Assert.That(perfHud.CurrentFlowTelemetryText, Does.Contain("Tx:2"));
#endif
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
