using NUnit.Framework;
using UnityEngine;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Hub;
using HappyShoot.Domain.Spatial;
using HappyShoot.View.Background;
using HappyShoot.View.Cameras;
using HappyShoot.View.Hub;
using HappyShoot.View.Monsters;
using HappyShoot.View.UI.Core;

namespace HappyShoot.View.Tests
{
    [TestFixture]
    public class Phase9HubSanctuaryViewTests
    {
        [TearDown]
        public void TearDown()
        {
            AimReticleView.SuppressInHub = false;
        }

        [Test]
        public void HubCosmicVoidShader_CompilesAndIsSupportedOnUrp()
        {
            var shader = Shader.Find("HappyShoot/HubCosmicVoid");
            Assert.IsNotNull(shader, "HappyShoot/HubCosmicVoid URP 2D HLSL shader must compile and be found.");
            Assert.IsTrue(shader.isSupported, "HubCosmicVoid shader must be supported on URP.");
        }

        [Test]
        public void HubSpriteFactories_UploadGpuOnlyTexturesAndZeroReadableLeaks()
        {
            var sprites = new[]
            {
                HubTerrainSpriteFactory.GetMainIslandSprite(),
                HubTerrainSpriteFactory.GetSatelliteIsletSprite(true),
                HubTerrainSpriteFactory.GetSatelliteIsletSprite(false),
                HubTerrainSpriteFactory.GetStarlightBridgeSprite(),
                HubTerrainSpriteFactory.GetSpiritTreeSprite(0),
                HubTerrainSpriteFactory.GetSpiritTreeSprite(1),
                HubTerrainSpriteFactory.GetDriftingRockSprite(0),
                HubTerrainSpriteFactory.GetSoftGlowSprite(),
                HubFacilitySpriteFactory.GetCampfireBaseSprite(),
                HubFacilitySpriteFactory.GetCampfireFlameSprite(0),
                HubFacilitySpriteFactory.GetMagicForgeSprite(),
                HubFacilitySpriteFactory.GetExpeditionWagonSprite(),
                HubFacilitySpriteFactory.GetConstellationAltarSprite(true),
                HubFacilitySpriteFactory.GetConstellationAltarSprite(false),
                HubFacilitySpriteFactory.GetTrophyBoardSprite(),
                HubFacilitySpriteFactory.GetTrainingTargetSprite(),
                HubFacilitySpriteFactory.GetExpansionPedestalSprite(),
                HubFacilitySpriteFactory.GetInteractRingSprite(),
                HubFacilitySpriteFactory.GetAlertBadgeSprite()
            };

            for (int i = 0; i < sprites.Length; i++)
            {
                Assert.IsNotNull(sprites[i], $"Hub sprite at index {i} must not be null.");
                Assert.IsNotNull(sprites[i].texture, $"Hub sprite texture at index {i} must not be null.");
                Assert.IsFalse(sprites[i].texture.isReadable, $"Hub texture at index {i} must call Apply(false, true) to release CPU copy.");
            }
        }

        [Test]
        public void HubWorldVisualBuilder_CreatesAllEightRegisteredFacilities()
        {
            var camGo = new GameObject("HubTestCam");
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            var worldGo = new GameObject("HubTestWorldRoot");

            try
            {
                var builder = worldGo.AddComponent<HubWorldVisualBuilder>();
                var registry = HubFacilityRegistry.CreateDefaultWorldTreeSanctuary();
                builder.BuildWorld(cam, registry);

                Assert.AreEqual(8, builder.Interactables.Count, "All 8 registered Concept C facilities must be instantiated.");
                Assert.IsTrue(builder.Interactables.ContainsKey("battle_portal"));
                Assert.IsTrue(builder.Interactables.ContainsKey("magic_forge"));
                Assert.IsTrue(builder.Interactables.ContainsKey("constellation_altar"));
                Assert.IsTrue(builder.Interactables.ContainsKey("training_yard"));
                Assert.IsTrue(builder.Interactables.ContainsKey("expansion_slot_1"));
            }
            finally
            {
                Object.DestroyImmediate(worldGo);
                Object.DestroyImmediate(camGo);
            }
        }

        [Test]
        public void BackgroundManager_SetTilesVisible_TogglesDungeonFloorForHubSanctuary()
        {
            var camGo = new GameObject("BgToggleCam");
            var cam = camGo.AddComponent<Camera>();
            var bgGo = new GameObject("BgToggleManager");

            try
            {
                var bg = bgGo.AddComponent<BackgroundManager>();
                bg.Initialize(cam);
                Assert.Greater(bgGo.transform.childCount, 0);

                bg.SetTilesVisible(false);
                for (int i = 0; i < bgGo.transform.childCount; i++)
                {
                    Assert.IsFalse(bgGo.transform.GetChild(i).gameObject.activeSelf, "Battle tiles should hide during Hub Sanctuary.");
                }

                bg.SetTilesVisible(true);
                for (int i = 0; i < bgGo.transform.childCount; i++)
                {
                    Assert.IsTrue(bgGo.transform.GetChild(i).gameObject.activeSelf, "Battle tiles must restore on expedition launch.");
                }
            }
            finally
            {
                Object.DestroyImmediate(bgGo);
                Object.DestroyImmediate(camGo);
            }
        }

        [Test]
        public void HubCustomArtLoader_LoadsAllNineConceptCPngAssetsGpuOnly()
        {
            HubCustomArtLoader.ClearCache();
            var assets = new[]
            {
                HubCustomArtLoader.SanctuaryTerrain,
                HubCustomArtLoader.MagicForge,
                HubCustomArtLoader.ExpeditionWagon,
                HubCustomArtLoader.ConstellationAltar,
                HubCustomArtLoader.SpiritTree,
                HubCustomArtLoader.TrophyBoard,
                HubCustomArtLoader.Campfire,
                HubCustomArtLoader.TrainingDummy,
                HubCustomArtLoader.ExpansionPedestal
            };

            for (int i = 0; i < assets.Length; i++)
            {
                Assert.IsNotNull(assets[i], $"Concept C PNG asset #{i} must load from Resources/Hub/.");
                Assert.IsNotNull(assets[i].texture);
                Assert.IsFalse(assets[i].texture.isReadable, $"Concept C PNG asset #{i} must be GPU-only (isReadable == false).");
            }
        }

        [Test]
        public void HubSanctuaryHudView_MountsOnPopupLayerImmuneToCombatHudZoom()
        {
            var hudGo = new GameObject("TestHubHud");
            try
            {
                var hud = hudGo.AddComponent<HubSanctuaryHudView>();
                hud.Initialize(null, null, null, null, null, null, null, null, null);

                var popupSafe = UiCanvasManager.EnsureInitialized().GetLayerSafeAreaRoot(UiLayer.Popup);
                var mounted = popupSafe.Find("HubSanctuaryHudRoot");
                Assert.IsNotNull(mounted, "HubSanctuaryHudRoot must mount on UiLayer.Popup SafeAreaRoot to prevent HudMasterScale clipping.");
                Object.DestroyImmediate(mounted.gameObject);
            }
            finally
            {
                Object.DestroyImmediate(hudGo);
            }
        }

        [Test]
        public void MonsterView_SetCustomSpriteOverride_ReplacesGolemWithScarecrowAndResetsOnRebind()
        {
            var go = new GameObject("TestDummyMonster");
            try
            {
                var view = go.AddComponent<MonsterView>();
                var awake = typeof(MonsterView).GetMethod("Awake", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                awake?.Invoke(view, null);

                var entity = new MonsterEntity();
                entity.Initialize(1, "훈련 허수아비", 999999f, 0f, 0f, 1, 0, Vector2D.Zero, eventBus: null, type: MonsterType.Golem);
                view.Bind(entity);

                var scarecrow = HubFacilitySpriteFactory.GetTrainingTargetSprite();
                view.SetCustomSpriteOverride(scarecrow, 1.0f);
                Assert.AreSame(scarecrow, go.GetComponent<SpriteRenderer>().sprite);

                // Re-binding for normal combat restores Golem preset sprite
                view.Bind(entity);
                Assert.AreNotSame(scarecrow, go.GetComponent<SpriteRenderer>().sprite);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }
    }
}
