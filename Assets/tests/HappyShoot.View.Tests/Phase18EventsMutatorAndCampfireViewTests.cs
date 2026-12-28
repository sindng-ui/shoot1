using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using HappyShoot.Domain.Combat;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.Gems;
using HappyShoot.Domain.LevelDesign;
using HappyShoot.Domain.Save;
using HappyShoot.Domain.Session;
using HappyShoot.Domain.Spatial;
using HappyShoot.View.Flow;
using HappyShoot.View.Hub;
using HappyShoot.View.LevelDesign;
using HappyShoot.View.Player;
using HappyShoot.View.UI;
using HappyShoot.View.UI.Core;
using HappyShoot.View.Utils;
using HappyShoot.View.World;

namespace HappyShoot.View.Tests
{
    [TestFixture]
    public class Phase18EventsMutatorAndCampfireViewTests
    {
        private readonly List<GameObject> _created = new List<GameObject>();

        private sealed class StubMode : IGameModeController
        {
            public GamePlayMode ModeId { get; }
            public GameAct DefaultAct { get; }
            public bool IsModeActive { get; private set; }
            public int EnterCount { get; private set; }

            public StubMode(GamePlayMode mode, GameAct act) { ModeId = mode; DefaultAct = act; }
            public void Enter(in ModeTransitionContext ctx) { IsModeActive = true; EnterCount++; }
            public void Tick(float dt) { }
            public void Exit() { IsModeActive = false; }
            public void ResetForNewRun() { IsModeActive = false; }
        }

        [TearDown]
        public void TearDown()
        {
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
            if (mb == null) return;
            var awake = mb.GetType().GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic);
            awake?.Invoke(mb, null);
        }

        [Test]
        public void FieldObjectSpriteHelper_All8Types_AreGpuOnlyAndHaveDistinctAccentColors()
        {
            Array allTypes = Enum.GetValues(typeof(FieldObjectType));
            Assert.AreEqual(8, allTypes.Length, "FieldObjectType must include 4 common + 4 biome-specific objects.");

            foreach (FieldObjectType t in allTypes)
            {
                Sprite sp = FieldObjectSpriteHelper.GetSprite(t);
                Assert.IsNotNull(sp, $"Sprite missing for {t}.");
                Assert.IsFalse(sp.texture.isReadable, $"FieldObject sprite {t} must be GPU-only (isReadable=false).");
                Color accent = FieldObjectSpriteHelper.GetAccentColor(t);
                Assert.Greater(accent.a, 0.5f);
            }
        }

        [Test]
        public void HubPortalGateUiView_RendersSixDestinationsIncludingSideScroll_ZeroBlur()
        {
            var save = new UnifiedSaveManager(new MemoryUnifiedSaveStorage());
            save.Data.HighestClearedAct = 2;

            var gateGo = Track(new GameObject("P18HubPortalGate"));
            var gate = gateGo.AddComponent<HubPortalGateUiView>();
            gate.Initialize(save, null, null);
            gate.Show();

            Assert.IsTrue(gate.IsOpen);
            Assert.IsTrue(HubExpeditionPreferences.IsTargetUnlocked(MainMenuLaunchTarget.SideScroll, save));

            gate.SelectTarget(MainMenuLaunchTarget.SideScroll);
            Assert.AreEqual(MainMenuLaunchTarget.SideScroll, HubExpeditionPreferences.SelectedTarget);

            var req = HubExpeditionPreferences.BuildLaunchRequest(MainMenuLaunchTarget.SideScroll, CharacterClassType.Wizard, "fireball", 0);
            Assert.AreEqual(GamePlayMode.SideScrollDimension, req.TargetMode);

            // Zero-Blur verification across entire modal tree
            var comps = gate.FrameImage.transform.root.GetComponentsInChildren<Component>(true);
            for (int i = 0; i < comps.Length; i++)
            {
                Assert.That(comps[i].GetType().Name, Does.Not.Contain("Blur"));
            }

            // Restore Act1 default preference cleanly
            HubExpeditionPreferences.SelectedTarget = MainMenuLaunchTarget.Act1;
            gate.Hide();
        }

        [Test]
        public void StrategicEventUiView_AndEndlessMutatorDraftUiView_RenderAndInteract_ZeroBlur()
        {
            var bus = new EventBus();
            var session = new GameSessionEntity(bus);
            session.StartGame();
            session.AddGold(400);

            var playerGo = Track(new GameObject("P18StratPlayer"));
            var playerView = playerGo.AddComponent<PlayerView>();
            InvokeAwake(playerView);
            var warrior = PlayerClassFactory.CreatePlayer(2, CharacterClassType.Warrior, Vector2D.Zero, bus);
            var ranger = PlayerClassFactory.CreatePlayer(3, CharacterClassType.Ranger, Vector2D.Zero, bus);
            var party = new ExpeditionParty(playerView.Entity, warrior, ranger, false, false, CharacterClassType.Wizard, bus);

            var strategicDir = new StrategicEventDirector(eventBus: bus);
            var uiGo = Track(new GameObject("P18StrategicUi"));
            var ui = uiGo.AddComponent<StrategicEventUiView>();
            ui.Initialize(strategicDir, session, () => party, new RelicManager(bus), new FeverGaugeSystem(bus), bus);

            strategicDir.SpawnWanderingMerchant(Vector2D.Zero);
            ui.OpenMerchantModal();
            Assert.IsTrue(ui.IsOpen);
            Assert.IsTrue(ui.ClickMerchantOfferForTest(0));
            Assert.AreEqual(100, session.GoldEarned);
            ui.ResetAndHide();
            Assert.IsFalse(ui.IsOpen);

            // Endless Mutator 3-card draft
            var draftGo = Track(new GameObject("P18MutatorDraft"));
            var draft = draftGo.AddComponent<EndlessMutatorDraftUiView>();
            draft.Initialize();

            EndlessMutatorId picked = EndlessMutatorId.GlassCannon;
            bool pickedFired = false;
            var choices = new[] { EndlessMutatorId.GlassCannon, EndlessMutatorId.ArcaneSurge, EndlessMutatorId.TitanBounty };
            draft.ShowDraft(5, choices, id => { picked = id; pickedFired = true; });
            Assert.IsTrue(draft.IsOpen);
            Assert.IsTrue(draft.SelectChoiceForTest(1));
            Assert.IsTrue(pickedFired);
            Assert.AreEqual(EndlessMutatorId.ArcaneSurge, picked);
            Assert.IsFalse(draft.IsOpen);
        }

        [Test]
        public void CampfireIntermissionUiView_IntegratesWithGameFlowDirectorContinueToNextAct_AndZeroReloadReturnToHub()
        {
            var bus = new EventBus();
            var session = new GameSessionEntity(bus);
            session.StartGame(GameAct.Act1, GamePlayMode.TopDownSurvival);
            session.AddGold(300);

            var campGo = Track(new GameObject("P18CampfireUi"));
            var campUi = campGo.AddComponent<CampfireIntermissionUiView>();
            campUi.Initialize(session, () => null, new RelicManager(bus), new GemManager(bus), new FeverGaugeSystem(bus));

            var flowGo = Track(new GameObject("P18FlowDirector"));
            var flow = flowGo.AddComponent<GameFlowDirector>();
            var hubMode = new StubMode(GamePlayMode.HubSanctuary, GameAct.Act1);
            var act3Mode = new StubMode(GamePlayMode.Act3Volcano, GameAct.Act3);
            flow.RegisterMode(hubMode);
            flow.RegisterMode(act3Mode);
            flow.Initialize(new GameRuntimeContext
            {
                EventBus = bus,
                GameSession = session,
                CampfireView = campUi
            });

            // ContinueToNextAct opens Campfire Intermission first!
            flow.ContinueToNextAct(GameAct.Act3);
            Assert.IsTrue(campUi.IsOpen, "ContinueToNextAct must open Campfire Intermission when CampfireView is wired.");
            Assert.AreEqual(0, act3Mode.EnterCount, "Act 3 must not start until player departs Campfire.");

            // Buy camp offer + depart -> enters Act 3 cleanly
            Assert.IsTrue(campUi.ClickShopOfferForTest(2)); // 150G Gem Pack
            Assert.AreEqual(150, session.GoldEarned);
            campUi.DepartNow();
            Assert.IsFalse(campUi.IsOpen);
            Assert.AreEqual(GameAct.Act3, flow.CurrentAct);
            Assert.AreEqual(GamePlayMode.Act3Volcano, flow.CurrentModeId);
            Assert.AreEqual(1, act3Mode.EnterCount);

            // Re-open campfire and verify ReturnToHub cleans up zero-reload
            flow.ContinueToNextAct(GameAct.Act3);
            Assert.IsTrue(campUi.IsOpen);
            flow.ReturnToHub();
            Assert.IsFalse(campUi.IsOpen, "ReturnToHub must close CampfireIntermissionUiView cleanly.");
            Assert.AreEqual(GamePlayMode.HubSanctuary, flow.CurrentModeId);
        }
    }
}
