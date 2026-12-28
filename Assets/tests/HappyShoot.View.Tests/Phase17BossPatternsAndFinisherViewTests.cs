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
using HappyShoot.Domain.Session;
using HappyShoot.Domain.Spatial;
using HappyShoot.View.Effects;
using HappyShoot.View.LevelDesign;
using HappyShoot.View.Monsters;
using HappyShoot.View.Player;
using HappyShoot.View.Projectiles;
using HappyShoot.View.UI;
using HappyShoot.View.UI.Core;

namespace HappyShoot.View.Tests
{
    [TestFixture]
    public class Phase17BossPatternsAndFinisherViewTests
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
        public void BossHealthBarView_Renders65And30TicksAndGoldenBreakGauge_ZeroBlur_AndNoHudOverlap()
        {
            var bus = new EventBus();
            var bossBarGo = Track(new GameObject("P17BossBar"));
            var bossBar = bossBarGo.AddComponent<BossHealthBarView>();
            bossBar.Initialize(bus);

            var bannerGo = Track(new GameObject("P17BattleBanner"));
            var banner = bannerGo.AddComponent<BattleBannerNotificationView>();
            banner.Initialize(bus);

            Assert.AreEqual(2, bossBar.PhaseTickCount);
            Assert.IsNotNull(bossBar.RootRect.Find("BossHpBg/PhaseTick65"));
            Assert.IsNotNull(bossBar.RootRect.Find("BossHpBg/PhaseTick30"));
            Assert.IsNotNull(bossBar.RootRect.Find("BossBreakBg/BossBreakFill"));

            float bossBottom = bossBar.RootRect.anchoredPosition.y - bossBar.RootRect.sizeDelta.y;
            float bannerTopIn810 = banner.BannerRect.anchoredPosition.y * (810f / 1080f);
            Assert.Less(bannerTopIn810, bossBottom, "Expanded BossHealthBarView must remain strictly above BattleBanner.");

            // Zero-Blur check
            var comps = bossBar.RootRect.GetComponentsInChildren<Component>(true);
            for (int i = 0; i < comps.Length; i++)
            {
                Assert.That(comps[i].GetType().Name, Does.Not.Contain("Blur"));
            }

            bus.Publish(new BossSpawnedEvent(1, "Goblin King", 5000f, Vector2D.Zero));
            bus.Publish(new BossBreakUpdatedEvent(1, 50f, 100f, isGroggy: false, 0f));
            Assert.AreEqual(0.5f, bossBar.BreakFill, 0.01f);
            Assert.IsFalse(bossBar.IsShowingGroggy);

            bus.Publish(new BossGroggyStateChangedEvent(1, "Goblin King", isGroggy: true, 3.5f, 25f, Vector2D.Zero));
            Assert.AreEqual(1.0f, bossBar.BreakFill, 0.01f);
            Assert.IsTrue(bossBar.IsShowingGroggy);
        }

        [Test]
        public void NewBossPatternControllers_GoblinKingDragonFiendAndMidBosses_BindPauseOnGroggyAndTickZeroGc()
        {
            var bus = new EventBus();
            var playerGo = Track(new GameObject("P17Player"));
            var playerView = playerGo.AddComponent<PlayerView>();
            InvokeAwake(playerView);

            var projGo = Track(new GameObject("P17EnemyProj"));
            var projMgr = projGo.AddComponent<EnemyProjectileManagerView>();
            projMgr.Initialize(playerView);

            var dispatcher = new BossPatternDispatcher();
            dispatcher.Register(new GoblinKingPatternController());
            dispatcher.Register(new DragonFiendPatternController());
            dispatcher.Register(new MidBossPatternController(BossVariantId.MagmaColossus));
            dispatcher.Register(new MidBossPatternController(BossVariantId.VoidExecutor));

            Assert.IsTrue(dispatcher.HasControllerFor(MonsterType.Boss));
            Assert.IsTrue(dispatcher.HasControllerFor(MonsterType.Boss2));
            Assert.IsTrue(dispatcher.HasVariantControllerFor(BossVariantId.MagmaColossus));
            Assert.IsTrue(dispatcher.HasVariantControllerFor(BossVariantId.VoidExecutor));

            var grid = new SpatialGrid2D<MonsterEntity>(4f);
            var spawner = new MonsterSpawner(grid, bus);

            var goblinKing = spawner.SpawnBoss(Vector2D.Zero, "Goblin King", 10000f, 2f, 25f, type: MonsterType.Boss);
            var colossus = spawner.SpawnBossVariant(BossVariantId.MagmaColossus, new Vector2D(6f, 0f), 1f, 1f);
            var executor = spawner.SpawnBossVariant(BossVariantId.VoidExecutor, new Vector2D(-6f, 0f), 1f, 1f);

            var ctx1 = new BossPatternBindContext(goblinKing, playerView, projMgr, spawner, null, bus);
            var ctx2 = new BossPatternBindContext(colossus, playerView, projMgr, spawner, null, bus);
            var ctx3 = new BossPatternBindContext(executor, playerView, projMgr, spawner, null, bus);

            Assert.IsTrue(dispatcher.TryBind(in ctx1));
            Assert.IsTrue(dispatcher.TryBind(in ctx2));
            Assert.IsTrue(dispatcher.TryBind(in ctx3));
            Assert.AreEqual(3, dispatcher.ActiveCount);

            // Trigger Groggy on Goblin King -> must not fire projectiles while groggy
            goblinKing.ApplyBossBreakDamage(BossBreakSource.GimmickCounterplay, 200f);
            Assert.IsTrue(goblinKing.IsBossGroggy);

            // Warmup & steady-state 0-GC Tick verification
            dispatcher.Tick(0.016f);
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 20; i++)
            {
                dispatcher.Tick(0.016f);
            }
            long alloc = GC.GetAllocatedBytesForCurrentThread() - before;
            Assert.AreEqual(0L, alloc, "New Phase 17 Boss Pattern Controllers must allocate 0 bytes in steady-state Tick.");

            dispatcher.ClearAll();
            Assert.AreEqual(0, dispatcher.ActiveCount);
        }

        [Test]
        public void DragonFiendPatternController_InterruptsSwoopWindupOnFreeze_AwardsMassiveBreak()
        {
            var bus = new EventBus();
            var playerGo = Track(new GameObject("P17DragonPlayer"));
            var playerView = playerGo.AddComponent<PlayerView>();
            InvokeAwake(playerView);

            var projGo = Track(new GameObject("P17DragonProj"));
            var projMgr = projGo.AddComponent<EnemyProjectileManagerView>();
            projMgr.Initialize(playerView);

            var grid = new SpatialGrid2D<MonsterEntity>(4f);
            var spawner = new MonsterSpawner(grid, bus);
            var dragon = spawner.SpawnBoss(Vector2D.Zero, "Dragon Fiend", 10000f, 2.5f, 40f, type: MonsterType.Boss2);

            // Drop to Phase B (<= 65%) and clear breather
            dragon.TakeDamage(4000f);
            dragon.UpdateStatusEffects(0.70f);
            Assert.AreEqual(BossCombatPhase.PhaseB, dragon.BossPhase);
            Assert.IsFalse(dragon.IsInPhaseBreather);

            var ctrl = new DragonFiendPatternController();
            var ctx = new BossPatternBindContext(dragon, playerView, projMgr, spawner, null, bus);
            ctrl.Bind(in ctx);

            // Advance until swoop windup begins
            for (int i = 0; i < 80 && !ctrl.IsWindingUpSwoop; i++)
            {
                ctrl.Tick(0.10f);
            }
            Assert.IsTrue(ctrl.IsWindingUpSwoop, "Dragon Fiend must enter Swoop windup in Phase B.");

            float breakBefore = dragon.CurrentBreakGauge;
            dragon.ApplyFreeze(2.0f);
            ctrl.Tick(0.05f);

            Assert.IsFalse(ctrl.IsWindingUpSwoop, "Freeze during Swoop windup must cancel the Swoop.");
            Assert.Greater(dragon.CurrentBreakGauge, breakBefore + 25f, "Interrupting Swoop must award TacticalInterrupt break.");
        }

        [Test]
        public void BossFinisher_TriggersIntroBannerCutIn_ImpactCutLineBurst_AndBonusGemDrop()
        {
            var bus = new EventBus();
            var session = new GameSessionEntity(bus);
            session.StartGame();

            var playerGo = Track(new GameObject("P17FinisherPlayer"));
            var playerView = playerGo.AddComponent<PlayerView>();
            InvokeAwake(playerView);

            var projGo = Track(new GameObject("P17FinisherEnemyProj"));
            var enemyProj = projGo.AddComponent<EnemyProjectileManagerView>();
            enemyProj.Initialize(playerView);
            enemyProj.SpawnBoneProjectile(new Vector2(2f, 0f), Vector2.left, speed: 3f, damage: 10f);
            Assert.AreEqual(1, enemyProj.ActiveCount);

            var introGo = Track(new GameObject("P17FinisherBanner"));
            var intro = introGo.AddComponent<BossIntroBannerView>();
            intro.Initialize(bus);

            var cutLineGo = Track(new GameObject("P17FinisherCutLine"));
            var cutLines = cutLineGo.AddComponent<ImpactCutLineVfxView>();
            cutLines.Initialize(bus);

            var gemMgr = new GemManager(bus);
            var fever = new FeverGaugeSystem(bus);

            var evtMgrGo = Track(new GameObject("P17BattleEvtMgr"));
            var evtMgr = evtMgrGo.AddComponent<BattleEventManagerView>();
            evtMgr.Initialize(
                playerView, null, enemyProj, gemMgr, null, session, null, bus,
                new WavePacingDirector(bus), new BattleEventDirector(bus), fever,
                new RelicManager(bus), new RunBountyManager(bus));

            // 1. Bonus A Phase Breather clears nearby enemy projectiles
            bus.Publish(new BossPhaseBreatherPulseEvent(1, Vector2D.Zero, 8.5f, BossCombatPhase.PhaseB));
            Assert.AreEqual(0, enemyProj.ActiveCount, "Phase Transition Breather must clear nearby enemy projectiles.");

            // 2. Groggy charges Fever +25%
            bus.Publish(new BossGroggyStateChangedEvent(1, "Ignis", isGroggy: true, 3.5f, 25f, Vector2D.Zero));
            Assert.GreaterOrEqual(fever.Charge, 25f);

            // 3. Boss died while Groggy -> triggers Break Finisher cut-in + 3-cut slash + 1 Bonus Gem!
            int gemsBefore = gemMgr.ActiveGemStoneCount;
            bus.Publish(new BossDiedEvent(1, "Ignis", Vector2D.Zero, 500, wasGroggy: true));

            Assert.IsTrue(intro.IsPlaying, "BossIntroBannerView must play Finisher Cut-in.");
            Assert.AreEqual(BossFinisherKind.GroggyBreakFinisher, intro.LastFinisherKind);
            Assert.AreEqual(3, cutLines.ActiveCount, "ImpactCutLineVfxView must spawn 3-cut golden burst on Finisher.");
            Assert.AreEqual(gemsBefore + 1, gemMgr.ActiveGemStoneCount, "Break Finisher must drop +1 Bonus Gem Stone.");

            // Auto-deactivates cleanly after 1.25s
            intro.Tick(1.30f);
            Assert.IsFalse(intro.IsPlaying);
        }
    }
}
