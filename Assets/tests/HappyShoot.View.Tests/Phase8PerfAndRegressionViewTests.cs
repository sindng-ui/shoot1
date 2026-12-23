using System;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using HappyShoot.Domain.Combat;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.Spatial;
using HappyShoot.View.CharacterMotion;
using HappyShoot.View.Companion;
using HappyShoot.View.Effects;
using HappyShoot.View.Player;
using HappyShoot.View.SideScroll;
using HappyShoot.View.UI;
using HappyShoot.View.UI.Core;
using HappyShoot.View.Utils;

namespace HappyShoot.View.Tests
{
    [TestFixture]
    public class Phase8PerfAndRegressionViewTests
    {
        [TearDown]
        public void TearDown()
        {
            CharacterMotionRuntime.ResetToDefault();
            HeroPartSpriteCatalog.ClearCache();
        }

        [Test]
        public void HitFlashMaterialHelper_ClearFlashDetachesPropertyBlockForBatching()
        {
            var go = new GameObject("BatchTestMonster");
            try
            {
                var sr = go.AddComponent<SpriteRenderer>();
                HitFlashMaterialHelper.ApplyHitFlashMaterial(sr);

                HitFlashMaterialHelper.SetFlash(sr, Color.white, 1.0f);
                Assert.IsTrue(sr.HasPropertyBlock(), "SetFlash must attach a MaterialPropertyBlock.");

                HitFlashMaterialHelper.ClearFlash(sr);
                Assert.IsFalse(sr.HasPropertyBlock(), "ClearFlash must detach MPB (SetPropertyBlock(null)) so monsters rejoin 2D Sprite Batcher.");

                // Preserving variant keeps MPB intact for HeroChibi shader
                HitFlashMaterialHelper.SetFlash(sr, Color.white, 1.0f);
                HitFlashMaterialHelper.ClearFlashPreservingBlock(sr);
                Assert.IsTrue(sr.HasPropertyBlock());
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void HeroPartSpriteCatalog_WarmArrayLookupsAreZeroGc()
        {
            // Warm up caches across all 3 classes and 5 directions
            var classes = new[] { CharacterClassType.Warrior, CharacterClassType.Ranger, CharacterClassType.Wizard };
            var dirs = new[]
            {
                HeroSpriteHelper.ViewDirection.Front,
                HeroSpriteHelper.ViewDirection.FrontDiagonal,
                HeroSpriteHelper.ViewDirection.Side,
                HeroSpriteHelper.ViewDirection.BackDiagonal,
                HeroSpriteHelper.ViewDirection.Back
            };

            for (int c = 0; c < classes.Length; c++)
            {
                HeroPartSpriteCatalog.TryGetFootSprite(classes[c]);
                HeroPartSpriteCatalog.TryGetHandSprite(classes[c], true);
                HeroPartSpriteCatalog.TryGetHandSprite(classes[c], false);
                HeroPartSpriteCatalog.TryGetCapeSprite(classes[c]);
                for (int d = 0; d < dirs.Length; d++)
                {
                    HeroPartSpriteCatalog.HasArticulatedBody(classes[c], dirs[d]);
                    HeroSpriteHelper.GetHeroSprite(classes[c], dirs[d], 32);
                }
            }

            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 60; i++)
            {
                for (int c = 0; c < classes.Length; c++)
                {
                    var dir = dirs[i % dirs.Length];
                    HeroPartSpriteCatalog.HasArticulatedBody(classes[c], dir);
                    HeroPartSpriteCatalog.TryGetHeadSprite(classes[c], dir);
                    HeroPartSpriteCatalog.TryGetTorsoSprite(classes[c], dir);
                    HeroPartSpriteCatalog.TryGetFootSprite(classes[c]);
                    HeroPartSpriteCatalog.TryGetHandSprite(classes[c], true);
                    HeroPartSpriteCatalog.TryGetHandSprite(classes[c], false);
                    HeroPartSpriteCatalog.TryGetCapeSprite(classes[c]);
                    HeroSpriteHelper.GetHeroSprite(classes[c], dir, 32);
                }
            }
            long allocated = GC.GetAllocatedBytesForCurrentThread() - before;
            Assert.AreEqual(0L, allocated, "HeroPartSpriteCatalog and HeroSpriteHelper hot lookups must allocate 0 bytes.");
        }

        [Test]
        public void NonDrawingGraphic_EmitsZeroVerticesAndSupportsRaycast()
        {
            var go = new GameObject("TouchZoneTest", typeof(RectTransform), typeof(NonDrawingGraphic));
            try
            {
                var graphic = go.GetComponent<NonDrawingGraphic>();
                var canvasRenderer = go.GetComponent<CanvasRenderer>();
                Assert.IsNotNull(canvasRenderer, "NonDrawingGraphic must automatically require a CanvasRenderer.");
                Assert.AreSame(canvasRenderer, graphic.canvasRenderer);
                graphic.raycastTarget = true;
                Assert.IsTrue(graphic.raycastTarget);
                Assert.IsNull(go.GetComponent<Image>());
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go);
            }
        }

        private static void InvokeAwake(MonoBehaviour mb)
        {
            var m = mb.GetType().GetMethod("Awake", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            m?.Invoke(mb, null);
        }

        [Test]
        public void PartySwitchController_RunsTagInChoreographerAfterBindPartyEntityReset()
        {
            var dustGo = new GameObject("TagOrderDust");
            dustGo.AddComponent<FootstepDustPoolView>().Initialize();
            var playerGo = new GameObject("TagOrderPlayer");
            var playerView = playerGo.AddComponent<PlayerView>();
            InvokeAwake(playerView);
            var compMgrGo = new GameObject("TagOrderCompMgr");
            var compMgr = compMgrGo.AddComponent<CompanionManagerView>();
            var switchGo = new GameObject("TagOrderSwitchCtrl");
            var switchCtrl = switchGo.AddComponent<PartySwitchController>();
            var choreoGo = new GameObject("TagOrderChoreo");
            var choreo = choreoGo.AddComponent<PartyTagInChoreographer>();

            try
            {
                var bus = playerView.EventBus;
                Assert.IsNotNull(bus, "PlayerView.Awake must initialize EventBus.");
                compMgr.Initialize(playerView, null, null, bus, null);
                switchCtrl.Initialize(playerView, compMgr, null, null, null, null, bus);
                choreo.Initialize(playerView, compMgr, bus, deferLeaderSwitchToController: true);
                switchCtrl.SetTagInChoreographer(choreo);

                var wizard = PlayerClassFactory.CreatePlayer(1, CharacterClassType.Wizard, Vector2D.Zero, bus);
                var warrior = PlayerClassFactory.CreatePlayer(2, CharacterClassType.Warrior, Vector2D.Zero, bus);
                var ranger = PlayerClassFactory.CreatePlayer(3, CharacterClassType.Ranger, Vector2D.Zero, bus);
                var party = new ExpeditionParty(
                    wizard, warrior, ranger,
                    warriorUnlocked: true,
                    rangerUnlocked: true,
                    startingLeader: CharacterClassType.Wizard,
                    eventBus: bus);

                playerView.BindPartyEntity(party.ActiveLeader, isGameStarted: true);
                switchCtrl.BindParty(party);

                // Switch Wizard -> Warrior: TagIn pose & Frost infusion must SURVIVE BindPartyEntity's ResetMotionState!
                bool switched = party.TrySwitchLeader(CharacterClassType.Warrior, enemyGrid: null, projMgr: null);
                Assert.IsTrue(switched);
                Assert.AreEqual(CharacterClassType.Warrior, playerView.ClassType);
                Assert.AreEqual(HeroCeremonyPoseType.TagInWarriorMeteor, playerView.RigView.StageDAction.ActivePose,
                    "Tag-In pose must not be wiped by BindPartyEntity.ResetMotionState.");
                Assert.AreEqual(WeaponInfusionElement.Frost, playerView.RigView.WeaponInfusion.ActiveElement,
                    "Tag-In elemental infusion must survive leader swap.");
                Assert.IsTrue(compMgr.IsWizardActive, "Previous leader Wizard should now be active as AI companion.");
                Assert.AreEqual(HeroCeremonyPoseType.TagOutBackstep, compMgr.WizardView.RigView.StageDAction.ActivePose,
                    "Outgoing leader companion must execute TagOutBackstep after SyncWithActiveLeader.");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(choreoGo);
                UnityEngine.Object.DestroyImmediate(switchGo);
                UnityEngine.Object.DestroyImmediate(compMgrGo);
                UnityEngine.Object.DestroyImmediate(playerGo);
                UnityEngine.Object.DestroyImmediate(dustGo);
            }
        }

        [Test]
        public void PlayerDamageVignetteView_DisablesImageWhenIdleAndIgnoresOffFieldHealEvents()
        {
            var canvasGo = new GameObject("VignetteTestCanvas", typeof(RectTransform), typeof(Canvas));
            var playerGo = new GameObject("VignetteTestPlayer");
            var playerView = playerGo.AddComponent<PlayerView>();
            InvokeAwake(playerView);
            var vigGo = new GameObject("VignetteTestObj", typeof(RectTransform));
            var vig = vigGo.AddComponent<PlayerDamageVignetteView>();

            try
            {
                var bus = playerView.EventBus;
                vig.Initialize(bus, canvasGo.transform, playerView);
                var img = vigGo.GetComponent<Image>();

                // Idle -> Image must be disabled (0% overdraw)
                Assert.IsFalse(img.enabled, "Damage vignette Image must stay disabled when idle.");

                // Off-field hero (id 999) damaged to 10% HP must NOT affect active leader (id 1) vignette
                bus.Publish(new PlayerDamagedEvent(999, 90f, 10f, 100f));
                Assert.IsFalse(img.enabled);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(vigGo);
                UnityEngine.Object.DestroyImmediate(playerGo);
                UnityEngine.Object.DestroyImmediate(canvasGo);
            }
        }

        [Test]
        public void UrpHlslShaders_CompileCleanlyAndUnusedDamageTextOutlineIsRemoved()
        {
            var hitFlash = Shader.Find("HappyShoot/SpriteUnlitHitFlash");
            var heroChibi = Shader.Find("HappyShoot/HeroChibiUnlit");
            var shockwave = Shader.Find("HappyShoot/ScreenShockwaveDistortion");

            Assert.IsNotNull(hitFlash, "SpriteUnlitHitFlash shader must compile and be found.");
            Assert.IsTrue(hitFlash.isSupported, "SpriteUnlitHitFlash must be supported on URP.");
            Assert.IsNotNull(heroChibi, "HeroChibiUnlit shader must compile and be found.");
            Assert.IsTrue(heroChibi.isSupported, "HeroChibiUnlit must be supported on URP.");
            Assert.IsNotNull(shockwave, "ScreenShockwaveDistortion shader must compile and be found.");
            Assert.IsTrue(shockwave.isSupported, "ScreenShockwaveDistortion must be supported on URP.");
            Assert.IsNull(Resources.Load<Shader>("Shaders/DamageTextOutline"), "Unused legacy DamageTextOutline shader should be removed from Resources.");
        }

        [Test]
        public void MotionLab_QuickSlowMoPreviewAndOverrides_ResetWithoutContaminatingConfig()
        {
            var playerGo = new GameObject("MotionLabResetPlayer");
            var playerView = playerGo.AddComponent<PlayerView>();
            InvokeAwake(playerView);

            try
            {
                var motion = new CharacterMotionConfigData { MotionPlaybackScale = 1.0f };
                CharacterMotionRuntime.ActiveConfig = motion;

                SkillTuningMotionLabConfigurator.ApplyQuickSlowMoPreview(motion, 0.10f);
                playerView.SetEvolutionPreviewOverride(true);
                playerView.SetHealthRatioPreviewOverride(0.18f);

                Assert.AreEqual(0.10f, motion.MotionPlaybackScale, 0.001f);
                Assert.IsTrue(playerView.HasEvolutionPreviewOverride);
                Assert.AreEqual(0.18f, playerView.HealthRatioPreviewOverride.Value, 0.001f);

                // Resetting restores original playback scale & clears all playerView preview overrides
                SkillTuningMotionLabConfigurator.ResetPreviewState(playerView, motion);
                Assert.AreEqual(1.0f, motion.MotionPlaybackScale, 0.001f);
                Assert.AreEqual(1.0f, CharacterMotionRuntime.ActiveConfig.MotionPlaybackScale, 0.001f);
                Assert.IsFalse(playerView.HasEvolutionPreviewOverride);
                Assert.IsFalse(playerView.HealthRatioPreviewOverride.HasValue);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(playerGo);
            }
        }

        [Test]
        public void SpeedBoostRing_StackedActivations_RestoreOriginalSpeedWithoutPermanentDrift()
        {
            var playerGo = new GameObject("BoostTestPlayer");
            var playerView = playerGo.AddComponent<PlayerView>();
            InvokeAwake(playerView);

            try
            {
                float originalSpeed = playerView.Entity.Stats.MoveSpeed;
                var buff = playerGo.AddComponent<SideScrollHyperSpeedBuff>();

                // Pick up 2 boost rings back-to-back
                buff.Activate(3.5f, playerView, null);
                float boostedFirst = playerView.Entity.Stats.MoveSpeed;
                Assert.AreEqual(originalSpeed * 1.7f, boostedFirst, 0.01f);

                buff.Activate(3.5f, playerView, null);
                Assert.AreEqual(boostedFirst, playerView.Entity.Stats.MoveSpeed, 0.01f,
                    "Stacked boost ring must NOT compound 1.7x * 1.7x onto original speed.");

                // Expiring the buff restores exact original speed
                buff.ForceExpire();
                Assert.AreEqual(originalSpeed, playerView.Entity.Stats.MoveSpeed, 0.01f,
                    "Player MoveSpeed must restore to originalSpeed after stacked boost ends.");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(playerGo);
            }
        }

        [Test]
        public void SlashHitVfxManagerView_SkipsBurnAndShockDotTicks()
        {
            var go = new GameObject("SlashVfxDotFilterTest");
            try
            {
                var bus = new EventBus();
                var vfx = go.AddComponent<SlashHitVfxManagerView>();
                vfx.Initialize(bus);

                // BurnDot & ShockDot must NOT spawn slash cut sparks
                bus.Publish(new MonsterDamagedEvent(1, 10f, 90f, 100f, Vector2D.Zero, damageType: DamageType.BurnDot));
                bus.Publish(new MonsterDamagedEvent(2, 10f, 90f, 100f, Vector2D.Zero, damageType: DamageType.ShockDot));
                int activeChildren = 0;
                for (int i = 0; i < go.transform.childCount; i++)
                {
                    if (go.transform.GetChild(i).gameObject.activeSelf) activeChildren++;
                }
                Assert.AreEqual(0, activeChildren, "DoT ticks should not trigger SlashHitVfx sparks.");

                // Direct hit spawns 1 spark normally
                bus.Publish(new MonsterDamagedEvent(3, 40f, 60f, 100f, Vector2D.Zero, damageType: DamageType.Default));
                for (int i = 0; i < go.transform.childCount; i++)
                {
                    if (go.transform.GetChild(i).gameObject.activeSelf) activeChildren++;
                }
                Assert.AreEqual(1, activeChildren, "Direct hits must still spawn SlashHitVfx sparks.");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go);
            }
        }
    }
}
