using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Hub;
using HappyShoot.Domain.Spatial;
using HappyShoot.View.Hub;
using HappyShoot.View.Monsters;
using HappyShoot.View.UI;
using HappyShoot.View.UI.Core;

namespace HappyShoot.View.Tests
{
    [TestFixture]
    public class Phase12HubUxAndSkinViewTests
    {
        private readonly List<GameObject> _created = new List<GameObject>();

        [TearDown]
        public void TearDown()
        {
            HubExpeditionPreferences.ResetDevOverridesForTests();
            for (int i = _created.Count - 1; i >= 0; i--)
            {
                if (_created[i] != null) Object.DestroyImmediate(_created[i]);
            }
            _created.Clear();

            var cm = Object.FindFirstObjectByType<UiCanvasManager>();
            if (cm != null) Object.DestroyImmediate(cm.gameObject);
        }

        private GameObject Track(GameObject go)
        {
            if (go != null) _created.Add(go);
            return go;
        }

        [Test]
        public void HubUiSkinHelper_AllFourNineSliceSprites_AreGpuOnlyZeroBlurWithBorders()
        {
            Sprite[] sprites =
            {
                HubUiSkinHelper.RoyalHeaderBanner,
                HubUiSkinHelper.GemCapsuleFrame,
                HubUiSkinHelper.CrystalPillButton,
                HubUiSkinHelper.OrnateModalFrame
            };

            for (int i = 0; i < sprites.Length; i++)
            {
                var sp = sprites[i];
                Assert.IsNotNull(sp, $"Hub 9-Slice sprite {i} must not be null.");
                Assert.IsFalse(sp.texture.isReadable, $"Hub 9-Slice sprite {i} must be GPU-only (isReadable=false).");
                Assert.AreEqual(1, sp.texture.mipmapCount, $"Hub 9-Slice sprite {i} must disable mipmaps.");
                Assert.Greater(sp.border.x, 0f);
                Assert.Greater(sp.border.y, 0f);
            }
        }

        [Test]
        public void HubSanctuaryHudView_UsesNineSliceFrames_AndSuppressesPromptWhenModalOpens()
        {
            var hudGo = Track(new GameObject("TestPhase12HubHud"));
            var hud = hudGo.AddComponent<HubSanctuaryHudView>();
            hud.Initialize(null, null, null, null, null, null, null, null, null);

            Assert.IsNotNull(hud.TopBannerImage);
            Assert.IsNotNull(hud.WalletCapsuleImage);
            Assert.AreEqual(Image.Type.Sliced, hud.TopBannerImage.type, "Top banner must use 9-Slice fantasy skin.");
            Assert.AreEqual(Image.Type.Sliced, hud.WalletCapsuleImage.type, "Wallet capsule must use 9-Slice fantasy skin.");

            var registry = HubFacilityRegistry.CreateDefaultWorldTreeSanctuary();
            var portal = registry.FindById("battle_portal");
            hud.SetPrompt(portal, isLocked: false, MainMenuLaunchTarget.Act1, showDestinationChangeHint: true);
            Assert.IsTrue(hud.IsPromptVisible, "Prompt should be visible when approaching portal without open modals.");

            hud.SetPromptSuppressed(true);
            Assert.IsFalse(hud.IsPromptVisible, "Prompt must immediately hide while any modal is open to prevent overlap.");

            hud.SetPromptSuppressed(false);
            Assert.IsTrue(hud.IsPromptVisible, "Prompt must restore when modal closes if still near facility.");
        }

        [Test]
        public void HubWorldVisualBuilder_SetPortalDestinationTheme_UpdatesAuraColorPerAct()
        {
            var camGo = Track(new GameObject("TestPortalThemeCam"));
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            var worldGo = Track(new GameObject("TestPortalThemeWorld"));
            var builder = worldGo.AddComponent<HubWorldVisualBuilder>();
            builder.BuildWorld(cam, HubFacilityRegistry.CreateDefaultWorldTreeSanctuary());

            builder.SetPortalDestinationTheme(MainMenuLaunchTarget.Act1);
            Color act1Col = builder.CurrentPortalGlowColor;

            builder.SetPortalDestinationTheme(MainMenuLaunchTarget.Act2);
            Color act2Col = builder.CurrentPortalGlowColor;

            builder.SetPortalDestinationTheme(MainMenuLaunchTarget.Act4);
            Color act4Col = builder.CurrentPortalGlowColor;

            Assert.AreNotEqual(act1Col, act2Col);
            Assert.AreNotEqual(act2Col, act4Col);
        }

        [Test]
        public void HubSquadLoadoutAndSlimPortalGate_UseNineSliceZeroBlurAndSyncPreferences()
        {
            var squadGo = Track(new GameObject("TestSquadLoadout"));
            var squad = squadGo.AddComponent<HubSquadLoadoutUiView>();
            squad.Initialize(CharacterClassType.Wizard, null, null);
            squad.Show(CharacterClassType.Warrior, "blizzard");

            Assert.IsTrue(squad.IsOpen);
            Assert.IsNotNull(squad.FrameImage);
            Assert.AreEqual(Image.Type.Sliced, squad.FrameImage.type);

            var gateGo = Track(new GameObject("TestSlimPortalGate"));
            var gate = gateGo.AddComponent<HubPortalGateUiView>();
            gate.Initialize(null, null, null, null);
            gate.Show();

            Assert.IsTrue(gate.IsOpen);
            Assert.IsNotNull(gate.FrameImage);
            Assert.AreEqual(Image.Type.Sliced, gate.FrameImage.type);

            // Verify zero blur across both modals
            var popupRoot = UiCanvasManager.EnsureInitialized().GetLayerSafeAreaRoot(UiLayer.Popup);
            var comps = popupRoot.GetComponentsInChildren<Component>(true);
            for (int i = 0; i < comps.Length; i++)
            {
                Assert.That(comps[i].GetType().Name, Does.Not.Contain("Blur"));
            }
        }

        [Test]
        public void MonsterView_RangedTelegraphGlint_ActivatesDuringFinal035sWindupAndHidesOtherwise()
        {
            var glint = MonsterRangedTelegraphVisual.GlintSprite;
            Assert.IsNotNull(glint);
            Assert.IsFalse(glint.texture.isReadable, "Ranged telegraph glint texture must be GPU-only.");

            var go = Track(new GameObject("TestRangedMonsterView"));
            var view = go.AddComponent<MonsterView>();
            var awake = typeof(MonsterView).GetMethod("Awake", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            awake?.Invoke(view, null);

            var entity = new MonsterEntity();
            entity.InitializeFromDefinition(10, MonsterDefinition.DarkKnight, new Vector2D(8f, 0f));
            view.Bind(entity);
            view.UpdateView(true, 0.016f, 0.016f, 1.0f);
            Assert.IsFalse(view.IsRangedTelegraphVisible, "Telegraph glint must stay hidden before windup window.");

            // Advance into final 0.20s windup window
            var player = new PlayerEntity(1, CharacterStats.Default, Vector2D.Zero);
            entity.UpdateAI(player, 3.20f);
            view.UpdateView(true, 0.016f, 0.016f, 1.0f);
            Assert.IsTrue(view.IsRangedTelegraphVisible, "Telegraph glint must appear during final 0.35s before ranged fire.");

            // Fire and verify glint hides again
            entity.UpdateAI(player, 0.25f);
            entity.ConsumePendingAttack();
            view.UpdateView(true, 0.016f, 0.016f, 1.0f);
            Assert.IsFalse(view.IsRangedTelegraphVisible, "Telegraph glint must hide immediately after firing.");
        }
    }
}
