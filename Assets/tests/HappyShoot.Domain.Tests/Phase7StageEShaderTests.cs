using NUnit.Framework;
using HappyShoot.Domain.Combat;

namespace HappyShoot.Domain.Tests
{
    [TestFixture]
    public class Phase7StageEShaderTests
    {
        [TearDown]
        public void TearDown()
        {
            CharacterMotionRuntime.ResetToDefault();
        }

        [Test]
        public void CharacterMotionConfig_StageEDefaultsAndClamping_StayWithinSafeBounds()
        {
            var cfg = new CharacterMotionConfigData();
            Assert.IsTrue(cfg.EnableHeroChibiShader);
            Assert.IsTrue(cfg.EnableDynamicShadow25D);
            Assert.IsTrue(cfg.EnableDustWindImpulse);
            Assert.IsTrue(cfg.EnableImpactCutLineVfx);

            cfg.HeroRimIntensity = 10f;
            cfg.HeroGlintStrength = -2f;
            cfg.HeroShearStrength = 99f;

            Assert.AreEqual(1.25f, cfg.GetClampedRimIntensity(), 0.001f);
            Assert.AreEqual(0.0f, cfg.GetClampedGlintStrength(), 0.001f);
            Assert.AreEqual(2.0f, cfg.GetClampedShearStrength(), 0.001f);
        }

        [Test]
        public void HeroStageEShaderMath_ComputeShadow25D_ShrinksAndSoftensWithJumpAndBlink()
        {
            HeroStageEShaderMath.ComputeShadow25D(0f, 1.0f, 1.0f, out float sxGround, out float syGround, out float aGround, out _);
            HeroStageEShaderMath.ComputeShadow25D(1.0f, 1.0f, 1.0f, out float sxAir, out float syAir, out float aAir, out _);
            HeroStageEShaderMath.ComputeShadow25D(0f, 1.0f, 0.2f, out _, out _, out float aBlink, out _);

            Assert.Less(sxAir, sxGround);
            Assert.Less(syAir, syGround);
            Assert.Less(aAir, aGround);
            Assert.Less(aBlink, aGround * 0.35f);
        }

        [Test]
        public void HeroStageEShaderMath_ComputeVelocityShear_ClampsAndHandlesZeroOrNaN()
        {
            HeroStageEShaderMath.ComputeVelocityShear(500f, -500f, 1.5f, out float sxMax, out float syMin);
            Assert.AreEqual(0.15f, sxMax, 0.0001f);
            Assert.AreEqual(-0.08f, syMin, 0.0001f);

            HeroStageEShaderMath.ComputeVelocityShear(10f, 10f, 0f, out float sxOff, out float syOff);
            Assert.AreEqual(0f, sxOff);
            Assert.AreEqual(0f, syOff);

            HeroStageEShaderMath.ComputeVelocityShear(float.NaN, 10f, 1f, out float sxNan, out float syNan);
            Assert.AreEqual(0f, sxNan);
            Assert.AreEqual(0f, syNan);
        }

        [Test]
        public void HeroStageEShaderMath_ComputeDustWindDelta_AppliesInsideRadiusAndIgnoresOutside()
        {
            bool hit = HeroStageEShaderMath.ComputeDustWindDelta(
                moteX: 2.0f, moteY: 0.0f,
                originX: 0.0f, originY: 0.0f,
                dirX: 1.0f, dirY: 0.0f,
                radius: 6.0f, force: 8.0f,
                out float dvx, out float dvy);

            Assert.IsTrue(hit);
            Assert.Greater(dvx, 3.0f);
            Assert.AreEqual(0f, dvy, 0.001f);

            bool miss = HeroStageEShaderMath.ComputeDustWindDelta(
                moteX: 10.0f, moteY: 0.0f,
                originX: 0.0f, originY: 0.0f,
                dirX: 1.0f, dirY: 0.0f,
                radius: 6.0f, force: 8.0f,
                out float mvx, out float mvy);

            Assert.IsFalse(miss);
            Assert.AreEqual(0f, mvx);
            Assert.AreEqual(0f, mvy);
        }

        [Test]
        public void HeroStageEShaderMath_ShouldTriggerCutLine_FiltersHeavyCritPoiseBreakAndFinisher()
        {
            Assert.IsTrue(HeroStageEShaderMath.ShouldTriggerCutLine(false, isPoiseBreak: true, false, HitWeightTier.Light));
            Assert.IsTrue(HeroStageEShaderMath.ShouldTriggerCutLine(true, false, false, HitWeightTier.Heavy));
            Assert.IsTrue(HeroStageEShaderMath.ShouldTriggerCutLine(true, false, isKillingBlow: true, HitWeightTier.Light));
            Assert.IsFalse(HeroStageEShaderMath.ShouldTriggerCutLine(true, false, false, HitWeightTier.Light));
            Assert.IsFalse(HeroStageEShaderMath.ShouldTriggerCutLine(false, false, true, HitWeightTier.Heavy));
        }
    }
}
