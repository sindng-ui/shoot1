using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.LevelDesign;
using HappyShoot.Domain.Session;
using HappyShoot.Domain.Spatial;
using HappyShoot.View.Bastion;
using HappyShoot.View.Chests;
using HappyShoot.View.LevelDesign;
using HappyShoot.View.Monsters;
using HappyShoot.View.UI;
using HappyShoot.View.UI.Core;

namespace HappyShoot.View.Tests
{
    [TestFixture]
    public class Phase11CUiAndNavigationViewTests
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

            var st = ScreenTransitionView.Instance;
            if (st != null) Object.DestroyImmediate(st.gameObject);

            var cm = Object.FindFirstObjectByType<UiCanvasManager>();
            if (cm != null) Object.DestroyImmediate(cm.gameObject);
        }

        private GameObject Track(GameObject go)
        {
            if (go != null) _createdObjects.Add(go);
            return go;
        }

        [Test]
        public void FantasyUiSkinHelper_AllNineSliceSprites_AreGpuOnlyAndHaveValidBorders()
        {
            Sprite[] nineSliceSprites =
            {
                FantasyUiSkinHelper.PanelSlate,
                FantasyUiSkinHelper.PanelOrnateGold,
                FantasyUiSkinHelper.RarityCardFrame,
                FantasyUiSkinHelper.BarTrackFrame,
                FantasyUiSkinHelper.ButtonBevel
            };

            for (int i = 0; i < nineSliceSprites.Length; i++)
            {
                var sp = nineSliceSprites[i];
                Assert.IsNotNull(sp, $"9-Slice sprite index {i} must not be null.");
                Assert.IsFalse(sp.texture.isReadable, $"9-Slice sprite {i} must be GPU-only (isReadable=false).");
                Assert.AreEqual(1, sp.texture.mipmapCount, $"9-Slice sprite {i} must disable mipmaps.");
                Assert.Greater(sp.border.x, 0f, $"9-Slice sprite {i} must have positive left border.");
                Assert.Greater(sp.border.y, 0f, $"9-Slice sprite {i} must have positive bottom border.");
            }

            Sprite[] simpleSprites =
            {
                FantasyUiSkinHelper.DirectionalArrow,
                FantasyUiSkinHelper.IndicatorBadge
            };

            for (int i = 0; i < simpleSprites.Length; i++)
            {
                var sp = simpleSprites[i];
                Assert.IsNotNull(sp, $"Simple UI sprite index {i} must not be null.");
                Assert.IsFalse(sp.texture.isReadable, $"Simple UI sprite {i} must be GPU-only.");
                Assert.AreEqual(1, sp.texture.mipmapCount, $"Simple UI sprite {i} must disable mipmaps.");
            }
        }

        [Test]
        public void TopCenterHudStack_TimerFeverBuffBossCarriageBanner_HaveZeroVerticalOverlap()
        {
            var eventBus = new EventBus();
            var session = new GameSessionEntity(eventBus);
            session.StartGame();

            var hudHost = Track(new GameObject("TestHudHost"));
            var hudComponents = InGameHudBuilder.BuildHud(hudHost.transform);

            var phase10Go = Track(new GameObject("TestPhase10Hud"));
            var phase10Hud = phase10Go.AddComponent<Phase10HudOverlayView>();
            phase10Hud.Initialize(null, null, session);

            var bossGo = Track(new GameObject("TestBossBar"));
            var bossBar = bossGo.AddComponent<BossHealthBarView>();
            bossBar.Initialize(eventBus);

            var carriageGo = Track(new GameObject("TestCarriageBar", typeof(RectTransform)));
            var carriageBar = carriageGo.AddComponent<CarriageEscapeProgressBarView>();
            carriageBar.Initialize(eventBus, hudComponents.SafeRoot);

            var bannerGo = Track(new GameObject("TestBattleBanner"));
            var bannerView = bannerGo.AddComponent<BattleBannerNotificationView>();
            bannerView.Initialize(eventBus);

            // All Hud-layer rects are in 1440x810 reference space anchored at top (pivot Y = 1)
            float timerTop = hudComponents.TimerCapsuleRt.anchoredPosition.y;
            float timerBottom = timerTop - hudComponents.TimerCapsuleRt.sizeDelta.y;

            float feverTop = phase10Hud.FeverBarRect.anchoredPosition.y;
            float feverBottom = feverTop - phase10Hud.FeverBarRect.sizeDelta.y;

            float buffTop = phase10Hud.BuffPillRect.anchoredPosition.y;
            float buffBottom = buffTop - phase10Hud.BuffPillRect.sizeDelta.y;

            float bossTop = bossBar.RootRect.anchoredPosition.y;
            float bossBottom = bossTop - bossBar.RootRect.sizeDelta.y;

            float carriageTop = carriageBar.RootRect.anchoredPosition.y;

            // BattleBanner is on UiLayer.Overlay (1920x1080) -> convert to 810p HUD space (x 0.75)
            float bannerTopIn810 = bannerView.BannerRect.anchoredPosition.y * (810f / 1080f);

            Assert.Less(feverTop, timerBottom, $"Fever bar ({feverTop}) must sit strictly below Timer ({timerBottom}).");
            Assert.Less(buffTop, feverBottom, $"Buff pill ({buffTop}) must sit strictly below Fever bar ({feverBottom}).");
            Assert.Less(bossTop, buffBottom, $"Boss bar ({bossTop}) must sit strictly below Buff pill ({buffBottom}).");
            Assert.Less(carriageTop, buffBottom, $"Carriage bar ({carriageTop}) must sit strictly below Buff pill ({buffBottom}).");
            Assert.Less(bannerTopIn810, bossBottom, $"Battle banner in 810p ({bannerTopIn810}) must sit strictly below Boss bar ({bossBottom}).");
        }

        [Test]
        public void HpBarDamageTrailView_HoldsThenDrainsOnDamage_AndSnapsUpOnHeal()
        {
            var root = Track(new GameObject("TestHpSlider", typeof(RectTransform)));
            var fillArea = new GameObject("FillArea", typeof(RectTransform));
            fillArea.transform.SetParent(root.transform, false);
            var fill = new GameObject("Fill", typeof(RectTransform), typeof(Image));
            fill.transform.SetParent(fillArea.transform, false);

            var slider = root.AddComponent<Slider>();
            slider.fillRect = fill.GetComponent<RectTransform>();
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.value = 1f;

            var trail = HpBarDamageTrailView.AttachToSlider(slider, fillArea.transform, Color.yellow, holdDelay: 0.28f, drainSpeed: 2.0f);
            Assert.IsNotNull(trail);
            Assert.AreEqual(1f, trail.TrailFill, 0.001f);

            // Take 50% damage -> trail holds during 0.20s
            slider.value = 0.5f;
            trail.Tick(0.20f);
            Assert.AreEqual(1.0f, trail.TrailFill, 0.001f, "Trail must hold during initial damage hold delay.");

            // Past hold delay -> drains smoothly down to 0.5
            trail.Tick(0.15f); // consumes remaining 0.08s hold
            trail.Tick(0.15f); // drains ~0.30
            Assert.Less(trail.TrailFill, 0.95f, "Trail must start draining after hold delay.");
            trail.Tick(0.50f);
            Assert.AreEqual(0.5f, trail.TrailFill, 0.001f, "Trail must converge cleanly to target fill.");

            // Heal up -> snaps immediately
            slider.value = 0.9f;
            trail.Tick(0.016f);
            Assert.AreEqual(0.9f, trail.TrailFill, 0.001f, "Trail must snap upward immediately on heal.");
        }

        [Test]
        public void OffscreenIndicatorOverlayView_TracksOffscreenBossAndChest_HidesOnscreen_RespectsSixSlotCap()
        {
            var eventBus = new EventBus();
            var session = new GameSessionEntity(eventBus);
            session.StartGame();

            var camGo = Track(new GameObject("TestOrthoCam"));
            camGo.transform.position = new Vector3(0f, 0f, -10f);
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 9f;
            cam.aspect = 16f / 9f;

            var spawnerGo = Track(new GameObject("TestSpawner"));
            var spawnerView = spawnerGo.AddComponent<MonsterSpawnerView>();
            // Spawn off-screen Boss at (+40, 0) and an on-screen Boss at (+1, 0)
            var offscreenBoss = spawnerView.DomainSpawner.SpawnBoss(new Vector2D(32f, -8f), "TestBossFar", 1000f, 2f, 10f);
            Assert.IsTrue(offscreenBoss.IsBoss);
            offscreenBoss.SetPosition(new Vector2D(40f, 0f));

            var onscreenMob = spawnerView.DomainSpawner.SpawnMonster("OnscreenSlime", 100f, 1f, 5f, 5, 5, new Vector2D(1f, 0f));
            Assert.IsNotNull(onscreenMob);

            var chestGo = Track(new GameObject("TestChestMgr"));
            var chestView = chestGo.AddComponent<TreasureChestManagerView>();
            chestView.Initialize(null, null);
            // Spawn 1 on-screen chest + 7 off-screen chests (total off-screen targets = 1 boss + 7 chests = 8 > MaxSlots 6)
            chestView.DomainManager.SpawnChest(new Vector2D(0f, 0f), 100);
            for (int i = 0; i < 7; i++)
            {
                chestView.DomainManager.SpawnChest(new Vector2D(-35f - i * 4f, 15f), 100);
            }

            var indicatorGo = Track(new GameObject("TestOffscreenOverlay"));
            var overlay = indicatorGo.AddComponent<OffscreenIndicatorOverlayView>();
            overlay.Initialize(spawnerView, chestView, null, null, session);

            overlay.RefreshIndicators(cam, unscaledTime: 1.0f);

            Assert.AreEqual(OffscreenIndicatorOverlayView.MaxSlots, overlay.ActiveIndicatorCount,
                "Active indicators must be capped at MaxSlots (6).");
            Vector2 bossSlotPos = overlay.GetSlotPosition(0);
            Assert.Greater(bossSlotPos.x, 100f,
                "Slot 0 (highest priority off-screen Boss at +40, 0) must clamp to the right screen edge.");
        }

        [Test]
        public void BossIntroBannerView_ActivatesOnBossSpawned_AndAutoDisablesAfterDuration()
        {
            var eventBus = new EventBus();
            var go = Track(new GameObject("TestBossIntro"));
            var intro = go.AddComponent<BossIntroBannerView>();
            intro.Initialize(eventBus);

            Assert.IsFalse(intro.IsPlaying, "BossIntroBannerView must start inactive (0 idle overdraw).");

            eventBus.Publish(new BossSpawnedEvent(1, "IGNIS LORD", 5000f, Vector2D.Zero));
            Assert.IsTrue(intro.IsPlaying, "BossIntroBannerView must activate on BossSpawnedEvent.");
            Assert.AreEqual("IGNIS LORD", intro.LastBossName);

            intro.Tick(0.50f);
            Assert.IsTrue(intro.IsPlaying, "Banner must still be visible mid-animation.");

            intro.Tick(1.00f);
            Assert.IsFalse(intro.IsPlaying, "Banner must auto-deactivate after 1.35s duration.");
        }

        [Test]
        public void ScreenTransitionView_PlayRevealFadeIn_FadesAndDisablesWhenIdle()
        {
            var transition = ScreenTransitionView.EnsureCreated();
            Assert.IsFalse(transition.IsActive, "ScreenTransitionView must start deactivated.");

            transition.PlayRevealFadeIn(0.40f, new Color(0.05f, 0.04f, 0.14f, 0.94f));
            Assert.IsTrue(transition.IsActive);
            Assert.Greater(transition.CurrentAlpha, 0.85f);

            transition.Tick(0.20f);
            Assert.IsTrue(transition.IsActive);
            Assert.Greater(transition.CurrentAlpha, 0.10f);
            Assert.Less(transition.CurrentAlpha, 0.80f);

            transition.Tick(0.25f);
            Assert.IsFalse(transition.IsActive, "ScreenTransitionView must deactivate when fade finishes.");
            Assert.AreEqual(0f, transition.CurrentAlpha, 0.001f);
        }

        [Test]
        public void Phase10HudOverlayView_RelicVisualSlots_RenderThreeSlotsAndLightUpOnEquip()
        {
            var eventBus = new EventBus();
            var session = new GameSessionEntity(eventBus);
            session.StartGame();

            var relicMgr = new RelicManager(eventBus);
            var eventViewGo = Track(new GameObject("TestBattleEventMgr"));
            var eventView = eventViewGo.AddComponent<BattleEventManagerView>();
            eventView.Initialize(
                null, null, null, null, null, session, null, eventBus,
                new WavePacingDirector(eventBus),
                new BattleEventDirector(eventBus),
                new FeverGaugeSystem(eventBus),
                relicMgr,
                new RunBountyManager(eventBus));

            var hudGo = Track(new GameObject("TestPhase10RelicHud"));
            var hud = hudGo.AddComponent<Phase10HudOverlayView>();
            hud.Initialize(null, eventView, session);

            Assert.AreEqual(3, hud.VisualRelicSlotCount, "Phase10HudOverlayView must render 3 visual relic slots.");
            hud.ForceRefreshNow();
            Assert.AreEqual(0, hud.LitRelicSlotCount, "No relic slots should be lit before equipping.");

            bool equipped = relicMgr.TryEquipRelic(relicMgr.AllRelics[0].Id);
            Assert.IsTrue(equipped, "First starter relic must equip cleanly.");

            hud.ForceRefreshNow();
            Assert.AreEqual(1, hud.LitRelicSlotCount, "1 visual relic slot must light up after equipping 1 relic.");
        }
    }
}
