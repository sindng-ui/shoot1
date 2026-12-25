using NUnit.Framework;
using UnityEngine;
using HappyShoot.Domain.Background;
using HappyShoot.Domain.Events;
using HappyShoot.View.Background;
using HappyShoot.View.SideScroll;

namespace HappyShoot.View.Tests
{
    [TestFixture]
    public class Phase11ABiomeBackgroundViewTests
    {
        [Test]
        public void BattleBiomeAtmosphereShader_CompilesAndIsSupportedOnUrp()
        {
            var shader = Shader.Find("HappyShoot/BattleBiomeAtmosphere");
            Assert.IsNotNull(shader, "HappyShoot/BattleBiomeAtmosphere URP 2D HLSL shader must compile and be found.");
            Assert.IsTrue(shader.isSupported, "BattleBiomeAtmosphere shader must be supported on URP.");
        }

        [Test]
        public void BiomeArtLoader_LoadsAll28PngAssetsGpuOnly()
        {
            BiomeArtLoader.ClearCache();
            GameAct[] acts = { GameAct.Act1, GameAct.Act2, GameAct.Act3, GameAct.Act4 };

            for (int a = 0; a < acts.Length; a++)
            {
                var baseTile = BiomeArtLoader.TryGetGroundTile(acts[a], isAccent: false);
                var accentTile = BiomeArtLoader.TryGetGroundTile(acts[a], isAccent: true);

                Assert.IsNotNull(baseTile, $"Base ground tile for {acts[a]} must load from Resources/Biomes/Tiles/.");
                Assert.IsNotNull(accentTile, $"Accent ground tile for {acts[a]} must load from Resources/Biomes/Tiles/.");
                Assert.IsFalse(baseTile.texture.isReadable, $"Base tile texture for {acts[a]} must be GPU-only (isReadable == false).");
                Assert.IsFalse(accentTile.texture.isReadable, $"Accent tile texture for {acts[a]} must be GPU-only (isReadable == false).");

                for (int p = 0; p < 4; p++)
                {
                    var prop = BiomeArtLoader.TryGetBiomeProp(acts[a], p);
                    Assert.IsNotNull(prop, $"Prop #{p} for {acts[a]} must load from Resources/Biomes/Props/.");
                    Assert.IsFalse(prop.texture.isReadable, $"Prop #{p} texture for {acts[a]} must be GPU-only (isReadable == false).");
                }
            }

            for (int i = 0; i < 4; i++)
            {
                var lm = BiomeArtLoader.TryGetSideScrollLandmark(i);
                Assert.IsNotNull(lm, $"SideScroll landmark #{i} must load from Resources/Biomes/SideScroll/.");
                Assert.IsFalse(lm.texture.isReadable, $"SideScroll landmark #{i} must be GPU-only (isReadable == false).");
            }
        }

        [Test]
        public void BackgroundSpriteHelper_ProceduralBiomeParticlesAndGlow_AreGpuOnly()
        {
            var sprites = new[]
            {
                BackgroundSpriteHelper.GetAmbientParticleSprite(BiomeParticleMode.FireflyLeaf),
                BackgroundSpriteHelper.GetAmbientParticleSprite(BiomeParticleMode.ArcaneSpark),
                BackgroundSpriteHelper.GetAmbientParticleSprite(BiomeParticleMode.VolcanoEmber),
                BackgroundSpriteHelper.GetAmbientParticleSprite(BiomeParticleMode.VoidWisp),
                BackgroundSpriteHelper.GetOrCreateSoftGlowSprite(),
                BackgroundSpriteHelper.GetOrCreatePropShadowSprite()
            };

            for (int i = 0; i < sprites.Length; i++)
            {
                Assert.IsNotNull(sprites[i], $"Procedural biome sprite #{i} must not be null.");
                Assert.IsNotNull(sprites[i].texture);
                Assert.IsFalse(sprites[i].texture.isReadable, $"Procedural biome sprite #{i} must release CPU memory via Apply(false, true).");
            }
        }

        [Test]
        public void BackgroundManager_SetBiomeTheme_SwitchesAllFourActsAndTogglesAllChildrenCleanly()
        {
            var camGo = new GameObject("Phase11ATestCam");
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            var bgGo = new GameObject("Phase11ABgManager");

            try
            {
                var bg = bgGo.AddComponent<BackgroundManager>();
                bg.Initialize(cam);

                GameAct[] acts = { GameAct.Act1, GameAct.Act2, GameAct.Act3, GameAct.Act4 };
                for (int i = 0; i < acts.Length; i++)
                {
                    bg.SetBiomeTheme(acts[i]);
                    Assert.AreEqual(acts[i], bg.CurrentAct);
                    Assert.IsNotNull(bg.PropSystemView);
                    Assert.AreEqual(acts[i], bg.PropSystemView.CurrentAct);
                    Assert.IsNotNull(bg.AtmosphereOverlayView);
                    Assert.AreEqual(i, bg.AtmosphereOverlayView.CurrentBiomeMode);
                }

                bg.SetTilesVisible(false);
                for (int c = 0; c < bgGo.transform.childCount; c++)
                {
                    Assert.IsFalse(bgGo.transform.GetChild(c).gameObject.activeSelf, "All BackgroundManager children must hide in Hub.");
                }

                bg.SetTilesVisible(true);
                for (int c = 0; c < bgGo.transform.childCount; c++)
                {
                    Assert.IsTrue(bgGo.transform.GetChild(c).gameObject.activeSelf, "All BackgroundManager children must restore in battle.");
                }
            }
            finally
            {
                Object.DestroyImmediate(bgGo);
                Object.DestroyImmediate(camGo);
            }
        }

        [Test]
        public void BackgroundManager_CarriageScroll_ActivatesCanyonLanePropsAndResetsOnStop()
        {
            var camGo = new GameObject("CarriageTestCam");
            var cam = camGo.AddComponent<Camera>();
            var bgGo = new GameObject("CarriageBgManager");

            try
            {
                var bg = bgGo.AddComponent<BackgroundManager>();
                bg.Initialize(cam);
                bg.SetBiomeTheme(GameAct.Act2);

                Assert.IsFalse(bg.PropSystemView.IsCarriageLaneMode);

                bg.SetAutoScrollVelocity(new Vector2(-16f, 0f));
                Assert.IsTrue(bg.PropSystemView.IsCarriageLaneMode);

                bg.SetAutoScrollVelocity(Vector2.zero);
                Assert.IsFalse(bg.PropSystemView.IsCarriageLaneMode);
            }
            finally
            {
                Object.DestroyImmediate(bgGo);
                Object.DestroyImmediate(camGo);
            }
        }

        [Test]
        public void SideScrollBackgroundView_InitializesWithCosmicVoidAndParallaxLayers()
        {
            var camGo = new GameObject("SideScrollTestCam");
            var cam = camGo.AddComponent<Camera>();
            var ssGo = new GameObject("SideScrollBgTest");

            try
            {
                var view = ssGo.AddComponent<SideScrollBackgroundView>();
                view.Initialize(cam.transform);

                Assert.IsTrue(view.HasCosmicBackdrop, "SideScrollBackgroundView should mount HubCosmicVoid shader backdrop.");
                Assert.AreEqual(3, view.ParallaxLayerCount, "SideScrollBackgroundView must build 3 parallax depth tiers.");
                Assert.AreEqual(3, ssGo.transform.childCount);
            }
            finally
            {
                Object.DestroyImmediate(ssGo);
                Object.DestroyImmediate(camGo);
            }
        }
    }
}
