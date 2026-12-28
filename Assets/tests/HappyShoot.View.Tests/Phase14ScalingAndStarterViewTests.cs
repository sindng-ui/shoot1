using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.LevelDesign;
using HappyShoot.Domain.Leveling;
using HappyShoot.Domain.Session;
using HappyShoot.Domain.Spatial;
using HappyShoot.View.Background;
using HappyShoot.View.Flow;
using HappyShoot.View.Monsters;
using HappyShoot.View.Player;
using HappyShoot.View.UI.Core;
using HappyShoot.View.Utils;

namespace HappyShoot.View.Tests
{
    [TestFixture]
    public class Phase14ScalingAndStarterViewTests
    {
        private readonly List<GameObject> _created = new List<GameObject>();

        private sealed class StubModeController : IGameModeController
        {
            public GamePlayMode ModeId { get; }
            public GameAct DefaultAct { get; }
            public bool IsModeActive { get; private set; }

            public StubModeController(GamePlayMode modeId, GameAct defaultAct)
            {
                ModeId = modeId;
                DefaultAct = defaultAct;
            }

            public void Enter(in ModeTransitionContext ctx) => IsModeActive = true;
            public void Tick(float dt) { }
            public void Exit() => IsModeActive = false;
            public void ResetForNewRun() => IsModeActive = false;
        }

        [TearDown]
        public void TearDown()
        {
            MonsterScalingCalculator.ResetModifiers();
            DifficultyCurveResolver.ResetToDefault();
            ExpeditionStarterBoost.ResetToDefault();
            TimeScaleManager.ResetAll();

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
            var awake = mb.GetType().GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic);
            awake?.Invoke(mb, null);
        }

        [Test]
        public void MonsterScalingCalculator_UnifiedCampaignAndEndlessScaling_ReflectsAscensionContract()
        {
            var levelSys = new LevelSystem(startingLevel: 15);
            MonsterScalingCalculator.ApplyAscensionContract(AscensionContract.ForTier(0));
            var act3Asc0 = MonsterScalingCalculator.GetCampaignScaling(GameAct.Act3, levelSys, 60f);
            var endAsc0 = MonsterScalingCalculator.GetEndlessScaling(currentWave: 4, isBoss: false);

            var tier5 = AscensionContract.ForTier(5);
            MonsterScalingCalculator.ApplyAscensionContract(tier5);
            var act3Asc5 = MonsterScalingCalculator.GetCampaignScaling(GameAct.Act3, levelSys, 60f);
            var endAsc5 = MonsterScalingCalculator.GetEndlessScaling(currentWave: 4, isBoss: false);

            Assert.Greater(act3Asc5.HpMultiplier, act3Asc0.HpMultiplier * 2.0f);
            Assert.Greater(act3Asc5.DamageMultiplier, act3Asc0.DamageMultiplier * 1.5f);
            Assert.AreEqual(endAsc0.HpMultiplier * tier5.MonsterHpMult, endAsc5.HpMultiplier, 0.01f);
            Assert.AreEqual(endAsc0.DamageMultiplier * tier5.MonsterDamageMult, endAsc5.DamageMultiplier, 0.01f);
        }

        [Test]
        public void MonsterSpawnerView_SpawnSiegeMonster_AppliesAct2DifficultyAndAscensionScaling()
        {
            var eventBus = new EventBus();
            var levelSys = new LevelSystem(eventBus, startingLevel: 10);

            var playerGo = Track(new GameObject("P14SiegePlayer"));
            var playerView = playerGo.AddComponent<PlayerView>();
            InvokeAwake(playerView);

            var spawnerGo = Track(new GameObject("P14SiegeSpawner"));
            var spawner = spawnerGo.AddComponent<MonsterSpawnerView>();
            InvokeAwake(spawner);
            spawner.Initialize(playerView, levelSys);

            MonsterScalingCalculator.ApplyAscensionContract(AscensionContract.ForTier(0));
            var mAsc0 = spawner.SpawnSiegeMonster(MonsterType.BomberGoblin, new Vector2D(5f, 0f), elapsedSeconds: 30f);

            MonsterScalingCalculator.ApplyAscensionContract(AscensionContract.ForTier(5));
            var mAsc5 = spawner.SpawnSiegeMonster(MonsterType.BomberGoblin, new Vector2D(6f, 0f), elapsedSeconds: 30f);

            Assert.IsNotNull(mAsc0);
            Assert.IsNotNull(mAsc5);
            Assert.Greater(mAsc5.MaxHealth, mAsc0.MaxHealth * 2.0f,
                "Act 2 siege monsters must scale with AscensionContract instead of hardcoded 1.0f.");
        }

        [Test]
        public void GameFlowDirector_LaunchStandaloneAct3_AppliesStarterBoost_WhileAct1AndSandboxSkipBoost()
        {
            var eventBus = new EventBus();
            var session = new GameSessionEntity(eventBus);
            var levelSys = new LevelSystem(eventBus, startingLevel: 1);

            var camGo = Track(new GameObject("P14FlowCam"));
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;

            var bgGo = Track(new GameObject("P14FlowBg"));
            var bg = bgGo.AddComponent<BackgroundManager>();
            bg.Initialize(cam, eventBus);

            var playerGo = Track(new GameObject("P14FlowPlayer"));
            var playerView = playerGo.AddComponent<PlayerView>();
            InvokeAwake(playerView);

            var directorGo = Track(new GameObject("P14FlowDirector"));
            var director = directorGo.AddComponent<GameFlowDirector>();
            director.Initialize(new GameRuntimeContext
            {
                MainCamera = cam,
                BackgroundManager = bg,
                PlayerView = playerView,
                EventBus = eventBus,
                GameSession = session,
                LevelSystem = levelSys
            });

            director.RegisterMode(new StubModeController(GamePlayMode.TopDownSurvival, GameAct.Act1));
            director.RegisterMode(new StubModeController(GamePlayMode.Act3Volcano, GameAct.Act3));
            director.RegisterMode(new StubModeController(GamePlayMode.Sandbox, GameAct.Act1));

            // 1. Standalone Act 3 launch -> Lv.13 + start skill Lv.5 + 250G
            director.LaunchExpedition(ExpeditionLaunchRequest.CreateForAct3(CharacterClassType.Wizard));
            Assert.AreEqual(13, levelSys.Level);
            Assert.AreEqual(250, session.GoldEarned);
            Assert.AreEqual(5, playerView.Entity.Skills[0].Level);

            // 2. Act 1 launch -> resets cleanly to Lv.1 with no starter boost
            director.LaunchExpedition(ExpeditionLaunchRequest.CreateForAct1(CharacterClassType.Wizard));
            Assert.AreEqual(1, levelSys.Level);
            Assert.AreEqual(0, session.GoldEarned);
            Assert.AreEqual(1, playerView.Entity.Skills[0].Level);

            // 3. Sandbox launch -> Lv.1 with no starter boost
            director.LaunchExpedition(ExpeditionLaunchRequest.CreateForSandbox(CharacterClassType.Wizard));
            Assert.AreEqual(1, levelSys.Level);
            Assert.AreEqual(1, playerView.Entity.Skills[0].Level);
        }
    }
}
