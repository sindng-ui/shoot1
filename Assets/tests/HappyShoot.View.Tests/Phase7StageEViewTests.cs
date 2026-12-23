using NUnit.Framework;
using UnityEngine;
using HappyShoot.Domain.Combat;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.Spatial;
using HappyShoot.View.Background;
using HappyShoot.View.CharacterMotion;
using HappyShoot.View.Effects;
using HappyShoot.View.Utils;

namespace HappyShoot.View.Tests
{
    [TestFixture]
    public class Phase7StageEViewTests
    {
        [TearDown]
        public void TearDown()
        {
            CharacterMotionRuntime.ResetToDefault();
        }

        [Test]
        public void HeroChibiShader_LoadsZeroBlurUnlitShaderAndUpdatesRimGlintShear()
        {
            HeroChibiShaderController.ClearSharedCacheForTests();
            Material sharedMat = HeroChibiShaderController.GetSharedHeroMaterial();
            Assert.IsNotNull(sharedMat, "HeroChibiUnlit shared material must load.");
            Assert.AreEqual("HappyShoot/HeroChibiUnlit", sharedMat.shader.name);

            var go = new GameObject("StageEShaderRig");
            try
            {
                var rig = go.AddComponent<HeroCharacterRigView>();
                rig.Initialize(CharacterClassType.Warrior, isPlayer: true);

                rig.UpdateTopDown(0.02f, new Vector3(0.16f, 0f, 0f), HeroSpriteHelper.ViewDirection.Side, false, 0f);
                Assert.Greater(rig.ShaderController.LastRimIntensity, 0.2f);
                Assert.Greater(Mathf.Abs(rig.ShaderController.LastShear.x), 0.01f);

                // Disabling shader zeroes rim & shear cleanly
                CharacterMotionRuntime.ActiveConfig.EnableHeroChibiShader = false;
                rig.UpdateTopDown(0.02f, new Vector3(0.16f, 0f, 0f), HeroSpriteHelper.ViewDirection.Side, false, 0f);
                Assert.AreEqual(0f, rig.ShaderController.LastRimIntensity, 0.0001f);
                Assert.AreEqual(0f, rig.ShaderController.LastShear.x, 0.0001f);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void HeroDynamicShadowView_ShrinksAndFadesDuringHighJumpPose()
        {
            var go = new GameObject("StageEShadowRig");
            try
            {
                var rig = go.AddComponent<HeroCharacterRigView>();
                rig.Initialize(CharacterClassType.Warrior, isPlayer: true);

                rig.UpdateTopDown(0.016f, Vector3.zero, HeroSpriteHelper.ViewDirection.Front, false, 0f);
                float groundScaleX = rig.DynamicShadow.CurrentShadowScale.x;
                float groundAlpha = rig.DynamicShadow.CurrentShadowAlpha;

                // Trigger high meteor Tag-In jump
                rig.TriggerStageDPose(HeroCeremonyPoseType.TagInWarriorMeteor, 0.40f);
                rig.UpdateTopDown(0.02f, Vector3.zero, HeroSpriteHelper.ViewDirection.Front, false, 0f);

                Assert.Less(rig.DynamicShadow.CurrentShadowScale.x, groundScaleX * 0.85f);
                Assert.Less(rig.DynamicShadow.CurrentShadowAlpha, groundAlpha * 0.85f);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void BackgroundAmbientDustView_ApplyWindImpulse_PushesNearbyMotesAndDecays()
        {
            var camGo = new GameObject("StageEDustCam");
            var dustGo = new GameObject("StageEAmbientDust");
            try
            {
                var dust = dustGo.AddComponent<BackgroundAmbientDustView>();
                dust.Initialize(camGo.transform);
                Assert.AreEqual(28, dust.ParticleCountValue);

                // Push huge radius wind impulse so all motes inside viewport react
                dust.ApplyWindImpulse(Vector2.zero, Vector2.right, radius: 40f, force: 10f);

                float peakMag = 0f;
                for (int i = 0; i < dust.ParticleCountValue; i++)
                {
                    peakMag = Mathf.Max(peakMag, dust.GetParticleImpulse(i).magnitude);
                }
                Assert.Greater(peakMag, 2.0f, "Ambient dust motes should react to wind impulse.");

                // Decay over 1.2s
                for (int step = 0; step < 30; step++)
                {
                    dust.Tick(0.04f, step * 0.04f);
                }

                float decayedMag = 0f;
                for (int i = 0; i < dust.ParticleCountValue; i++)
                {
                    decayedMag = Mathf.Max(decayedMag, dust.GetParticleImpulse(i).magnitude);
                }
                Assert.Less(decayedMag, peakMag * 0.20f, "Wind impulse should decay smoothly.");
            }
            finally
            {
                Object.DestroyImmediate(dustGo);
                Object.DestroyImmediate(camGo);
            }
        }

        [Test]
        public void ImpactCutLineVfxView_Prewarms16Slots_RespondsToPoiseAndHeavyCritAndRecycles()
        {
            var go = new GameObject("StageECutLinePool");
            try
            {
                var bus = new EventBus();
                var vfx = go.AddComponent<ImpactCutLineVfxView>();
                vfx.Initialize(bus);
                Assert.AreEqual(ImpactCutLineVfxView.PoolCapacity, vfx.TotalCreated);

                // Light non-killing crit should NOT spawn a cut-line
                bus.Publish(new MonsterDamagedEvent(
                    1, 20f, 80f, 100f, Vector2D.Zero,
                    isCritical: true, DamageType.Default, Vector2D.Right,
                    wasBlockedByShield: false, isPoiseBreak: false, isKillingBlow: false, HitWeightTier.Light));
                Assert.AreEqual(0, vfx.ActiveCount);

                // Poise break spawns 2 crossed golden cut-lines!
                bus.Publish(new MonsterDamagedEvent(
                    1, 80f, 20f, 100f, Vector2D.Zero,
                    isCritical: false, DamageType.Default, Vector2D.Right,
                    wasBlockedByShield: false, isPoiseBreak: true, isKillingBlow: false, HitWeightTier.Heavy));
                Assert.AreEqual(2, vfx.ActiveCount);

                // Stress recycle beyond 16 slots -> pool never grows
                for (int i = 0; i < 24; i++)
                {
                    vfx.SpawnCutLine(Vector3.zero, Vector2.right, isPoiseBreak: false);
                }
                Assert.AreEqual(ImpactCutLineVfxView.PoolCapacity, vfx.TotalCreated);
                Assert.LessOrEqual(vfx.ActiveCount, ImpactCutLineVfxView.PoolCapacity);

                // Tick past lifetime -> all return to inactive pool cleanly
                for (int i = 0; i < 10; i++) vfx.Tick(0.03f);
                Assert.AreEqual(0, vfx.ActiveCount);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }
    }
}
