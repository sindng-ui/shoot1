using System;
using NUnit.Framework;
using HappyShoot.Domain.Combat;

namespace HappyShoot.Domain.Tests
{
    [TestFixture]
    public class Phase7StageCCharmTests
    {
        [TearDown]
        public void TearDown()
        {
            CharacterMotionRuntime.ResetToDefault();
        }

        [Test]
        public void CharacterMotionConfig_StageCDefaultsAndClamping_StayWithinSafeBounds()
        {
            var cfg = new CharacterMotionConfigData();
            Assert.IsTrue(cfg.EnableSecondaryPhysics);
            Assert.IsTrue(cfg.EnableEyeExpressions);
            Assert.IsTrue(cfg.EnableClassDashChoreography);
            Assert.IsTrue(cfg.EnableFootstepDust);
            Assert.IsTrue(cfg.EnableIdleCharm);
            Assert.AreEqual(4.0f, cfg.IdleCharmDelaySeconds, 0.001f);

            cfg.ClothStiffness = 999f;
            cfg.ClothDamping = 0.01f;
            cfg.IdleCharmDelaySeconds = 0.1f;

            Assert.AreEqual(32.0f, cfg.GetClampedClothStiffness(), 0.001f);
            Assert.AreEqual(0.55f, cfg.GetClampedClothDamping(), 0.001f);
            Assert.AreEqual(1.5f, cfg.GetClampedIdleCharmDelay(), 0.001f);
        }

        [Test]
        public void HeroExpressionResolver_EnforcesPriority_HurtOverHappyOverAttackOverLowHp()
        {
            Assert.AreEqual(HeroExpressionState.Hurt,
                HeroExpressionResolver.Resolve(isHurt: true, isHappy: true, isAttacking: true, hpRatio: 0.10f));

            Assert.AreEqual(HeroExpressionState.Happy,
                HeroExpressionResolver.Resolve(isHurt: false, isHappy: true, isAttacking: true, hpRatio: 0.10f));

            Assert.AreEqual(HeroExpressionState.AttackFocus,
                HeroExpressionResolver.Resolve(isHurt: false, isHappy: false, isAttacking: true, hpRatio: 0.10f));

            Assert.AreEqual(HeroExpressionState.LowHp,
                HeroExpressionResolver.Resolve(isHurt: false, isHappy: false, isAttacking: false, hpRatio: 0.25f));

            Assert.AreEqual(HeroExpressionState.Normal,
                HeroExpressionResolver.Resolve(isHurt: false, isHappy: false, isAttacking: false, hpRatio: 0.80f));

            Assert.AreEqual(HeroExpressionState.Normal,
                HeroExpressionResolver.Resolve(isHurt: false, isHappy: false, isAttacking: false, hpRatio: 0.0f));
        }

        [Test]
        public void VerletChain4Solver_ResetInitializesExactVerticalRestPose()
        {
            var solver = new VerletChain4Solver(0.15f);
            solver.Reset(1.0f, 2.0f, 0.15f);

            for (int i = 0; i < VerletChain4Solver.NodeCount; i++)
            {
                var n = solver.GetNode(i);
                Assert.AreEqual(1.0f, n.X, 0.0001f);
                Assert.AreEqual(2.0f - (i * 0.15f), n.Y, 0.0001f);
            }
            Assert.AreEqual(0f, solver.ComputeTailAngleDeg(), 0.001f);
        }

        [Test]
        public void VerletChain4Solver_HorizontalWindForce_ProducesBoundedTrailingAngle()
        {
            var solver = new VerletChain4Solver(0.14f);
            for (int i = 0; i < 30; i++)
            {
                solver.Step(0.016f, 0f, 0f, externalForceX: -28f, externalForceY: 0f, stiffness: 14f, damping: 0.86f, segmentLength: 0.14f, maxDeviation: 0.45f);
            }

            float angle = solver.ComputeTailAngleDeg();
            Assert.Less(angle, -5.0f, "Leftward wind force should trail cape to negative angle.");
            Assert.GreaterOrEqual(angle, -52.0f, "Tail angle must stay within [-52, 52] deg.");
        }

        [Test]
        public void VerletChain4Solver_ExtremeDtSpikeAndNaN_RemainFiniteAndBounded()
        {
            var solver = new VerletChain4Solver(0.14f);
            solver.Step(5.0f, float.NaN, float.PositiveInfinity, 50000f, -50000f, 14f, 0.86f, 0.14f, 0.45f);
            solver.Step(10.0f, 0f, 0f, -50000f, 50000f, 14f, 0.86f, 0.14f, 0.45f);

            for (int i = 0; i < VerletChain4Solver.NodeCount; i++)
            {
                var n = solver.GetNode(i);
                Assert.IsTrue(float.IsFinite(n.X) && float.IsFinite(n.Y), $"Node {i} must remain finite.");
                float dist = MathF.Sqrt((n.X * n.X) + (n.Y * n.Y));
                Assert.LessOrEqual(dist, 0.46f, $"Node {i} must respect maxDeviation.");
            }
            Assert.IsTrue(float.IsFinite(solver.ComputeTailAngleDeg()));
        }

        [Test]
        public void VerletChain4Solver_SuddenStopImpulse_ReversesCapeSwayDirection()
        {
            var solver = new VerletChain4Solver(0.14f);
            // Sprint right -> cape trails left (negative X force)
            for (int i = 0; i < 25; i++)
            {
                solver.Step(0.016f, 0f, 0f, externalForceX: -25f, externalForceY: 0f, stiffness: 14f, damping: 0.86f, segmentLength: 0.14f, maxDeviation: 0.45f);
            }
            float sprintAngle = solver.ComputeTailAngleDeg();
            Assert.Less(sprintAngle, -5f);

            // Sudden stop surge -> forward (+X) deceleration impulse swings cape toward positive side
            for (int i = 0; i < 18; i++)
            {
                solver.Step(0.016f, 0f, 0f, externalForceX: 35f, externalForceY: 2f, stiffness: 14f, damping: 0.86f, segmentLength: 0.14f, maxDeviation: 0.45f);
            }
            float surgeAngle = solver.ComputeTailAngleDeg();
            Assert.Greater(surgeAngle, sprintAngle + 10f, "Sudden deceleration impulse should swing cape forward.");
        }
    }
}
