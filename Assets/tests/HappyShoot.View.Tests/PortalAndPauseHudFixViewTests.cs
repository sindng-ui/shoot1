using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using HappyShoot.Domain.Combat;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.Gems;
using HappyShoot.Domain.Leveling;
using HappyShoot.Domain.Progression;
using HappyShoot.Domain.Session;
using HappyShoot.Domain.Spatial;
using HappyShoot.Domain.Waves;
using HappyShoot.View.Flow;
using HappyShoot.View.Modes;
using HappyShoot.View.Monsters;
using HappyShoot.View.Player;
using HappyShoot.View.SideScroll;
using HappyShoot.View.UI;
using HappyShoot.View.Utils;

namespace HappyShoot.View.Tests
{
    [TestFixture]
    public sealed class PortalAndPauseHudFixViewTests
    {
        private readonly List<GameObject> _createdObjects = new List<GameObject>();

        [TearDown]
        public void TearDown()
        {
            for (int i = _createdObjects.Count - 1; i >= 0; i--)
            {
                if (_createdObjects[i] != null) Object.DestroyImmediate(_createdObjects[i]);
            }
            _createdObjects.Clear();
            TimeScaleManager.ResetAll();
        }

        private GameObject Track(GameObject go)
        {
            _createdObjects.Add(go);
            return go;
        }

        [Test]
        public void DimensionPortalView_AppliesExplicitSortingLayers_SoVfxNeverHidesPortal()
        {
            var portalGo = Track(new GameObject("TestDimensionPortal"));
            var portal = portalGo.AddComponent<DimensionPortalView>();
            portal.Initialize(playerView: null, onEnteredCallback: null);

            Assert.That(portal.ShadowRenderer, Is.Not.Null);
            Assert.That(portal.GlowRenderer, Is.Not.Null);
            Assert.That(portal.CoreRenderer, Is.Not.Null);
            Assert.That(portal.FrameRenderer, Is.Not.Null);

            Assert.That(portal.ShadowRenderer.sortingLayerID, Is.EqualTo(SortingLayerHelper.GroundDecalId));
            Assert.That(portal.GlowRenderer.sortingLayerID, Is.EqualTo(SortingLayerHelper.VfxProjectilesId));
            Assert.That(portal.CoreRenderer.sortingLayerID, Is.EqualTo(SortingLayerHelper.VfxProjectilesId));
            Assert.That(portal.FrameRenderer.sortingLayerID, Is.EqualTo(SortingLayerHelper.VfxProjectilesId));
            Assert.That(portal.FrameRenderer.sortingOrder, Is.GreaterThan(portal.CoreRenderer.sortingOrder));
        }

        [Test]
        public void Act1SurvivalModeController_SpawnDimensionPortal_SuppressesSpawns_VacuumsGems_AndPublishesBanner()
        {
            var bus = new EventBus();
            var session = new GameSessionEntity(bus);
            session.StartGame();

            var playerGo = Track(new GameObject("TestPlayer"));
            var playerView = playerGo.AddComponent<PlayerView>();
            var wizard = PlayerClassFactory.CreatePlayer(1, CharacterClassType.Wizard, Vector2D.Zero, bus);
            playerView.BindPartyEntity(wizard, isGameStarted: true);

            var levelSystem = new LevelSystem(bus);
            var spawnerGo = Track(new GameObject("TestSpawner"));
            var spawnerView = spawnerGo.AddComponent<MonsterSpawnerView>();
            spawnerView.Initialize(playerView, levelSystem);

            var gemManager = new GemManager(bus, initialCapacity: 16);
            var gem1 = gemManager.SpawnGem(new Vector2D(15f, 0f), 10);
            var stone1 = gemManager.SpawnGemStone(new Vector2D(-12f, 5f), GemType.Amethyst);

            int bannerCount = 0;
            bus.Subscribe<BattleBannerEvent>(e => { if (e.Title.Contains("차원문")) bannerCount++; });

            var act1Go = Track(new GameObject("TestAct1Ctrl"));
            var act1Ctrl = act1Go.AddComponent<Act1SurvivalModeController>();
            act1Ctrl.Initialize(
                playerView, spawnerView, null, levelSystem,
                new SkillTreeManager(new MemorySkillTreeStorage()), null, null, bus);
            act1Ctrl.SetGemManager(gemManager);

            act1Ctrl.Enter(new ModeTransitionContext(GameAct.Act1, GamePlayMode.TopDownSurvival));
            act1Ctrl.WaveDirector.OnBossDefeated(3);
            act1Ctrl.SpawnDimensionPortal(new Vector3(4f, 2f, 0f));

            Assert.That(act1Ctrl.HasActiveDimensionPortal, Is.True);
            Assert.That(act1Ctrl.TryGetActiveDimensionPortalPosition(out Vector3 portalPos), Is.True);
            Assert.That(portalPos.x, Is.EqualTo(4f).Within(0.01f));
            Assert.That(spawnerView.IsSpawningSuppressed, Is.True);
            Assert.That(bannerCount, Is.EqualTo(1));

            // Bonus #2: Field EXP gems and gem stones are immediately magnetized
            Assert.That(gem1.IsMagnetized, Is.True);
            Assert.That(stone1.IsMagnetized, Is.True);

            // Subsequent ticks while StageClear/Portal active must NOT spawn Wraiths
            int beforeCount = spawnerView.DomainSpawner.ActiveCount;
            for (int i = 0; i < 10; i++) act1Ctrl.Tick(0.5f);
            Assert.That(spawnerView.DomainSpawner.ActiveCount, Is.EqualTo(beforeCount));
        }

        [Test]
        public void PauseMenuUiView_DisplaysSkillHasteAndEffectiveCdrSummary_OnOpen()
        {
            var bus = new EventBus();
            var session = new GameSessionEntity(bus);
            session.StartGame();

            var playerGo = Track(new GameObject("TestPausePlayer"));
            var playerView = playerGo.AddComponent<PlayerView>();
            var wizard = PlayerClassFactory.CreatePlayer(1, CharacterClassType.Wizard, Vector2D.Zero, bus);
            playerView.BindPartyEntity(wizard, isGameStarted: true);

            // Add 0.35 haste on top of Wizard base 0.15 -> 50 Haste -> 33.3% effective CDR -> 1.50x
            var s = playerView.Entity.Stats;
            playerView.Entity.Stats = new CharacterStats(
                s.MaxHealth, s.HealthRegen, s.MoveSpeed, s.AttackPowerMultiplier, s.Armor,
                s.CritChance, s.CritDamageMultiplier, 0.50f, s.AreaMultiplier,
                s.ProjectileSpeedMultiplier, s.ExtraProjectiles, s.PickupRadius);

            var pauseGo = Track(new GameObject("TestPauseMenu"));
            var pauseView = pauseGo.AddComponent<PauseMenuUiView>();
            pauseView.SetPlayerView(playerView);
            pauseView.Initialize(session, bus);

            pauseView.ShowPauseMenu();

            string summary = pauseView.CombatStatsSummaryText;
            Assert.That(summary, Does.Contain("스킬 가속 50"));
            Assert.That(summary, Does.Contain("33.3%"));
            Assert.That(summary, Does.Contain($"상한 {CooldownHastePolicy.MaxEffectiveCdr * 100f:0}%"));
            Assert.That(summary, Does.Contain("1.50x"));
        }

        [Test]
        public void OffscreenIndicatorOverlayView_AcceptsDimensionPortalProvider_WithoutErrors()
        {
            var bus = new EventBus();
            var session = new GameSessionEntity(bus);
            session.StartGame();

            var overlayGo = Track(new GameObject("TestOffscreenOverlay"));
            var overlay = overlayGo.AddComponent<OffscreenIndicatorOverlayView>();
            overlay.Initialize(null, null, null, null, session);

            bool invoked = false;
            overlay.SetDimensionPortalProvider((out Vector3 pos) =>
            {
                invoked = true;
                pos = new Vector3(40f, 0f, 0f);
                return true;
            });

            Assert.That(overlay.MaxIndicatorSlots, Is.EqualTo(OffscreenIndicatorOverlayView.MaxSlots));
            Assert.That(invoked, Is.False); // Only queried during active camera update
        }
    }
}
