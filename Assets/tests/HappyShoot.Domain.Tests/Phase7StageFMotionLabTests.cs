using System;
using NUnit.Framework;
using HappyShoot.Domain.Combat;
using HappyShoot.Domain.Common;
using HappyShoot.Domain.Entities;

namespace HappyShoot.Domain.Tests
{
    [TestFixture]
    public class Phase7StageFMotionLabTests
    {
        [TearDown]
        public void TearDown()
        {
            CharacterMotionRuntime.ResetToDefault();
        }

        [Test]
        public void AppVersion_UpdatedToV100()
        {
            Assert.That(AppVersion.Current, Is.EqualTo("v1.0.0"));
            var ver = Version.Parse(AppVersion.Current.TrimStart('v'));
            Assert.That(ver, Is.GreaterThanOrEqualTo(new Version(1, 0, 0)));
            Assert.That(AppVersion.VersionText, Does.Contain("v1.0.0"));
        }

        [Test]
        public void CharacterMotionConfig_StageFFlags_DefaultEnabled()
        {
            var cfg = new CharacterMotionConfigData();
            Assert.IsTrue(cfg.EnableMonsterPartMotion);
            Assert.IsTrue(cfg.EnableMonsterDangerGlint);
        }

        [Test]
        public void MonsterStageFMotionMath_ClassifyArchetype_CoversAllCategories()
        {
            Assert.AreEqual(MonsterMotionArchetype.SlimeHop, MonsterStageFMotionMath.ClassifyArchetype(MonsterType.Slime));
            Assert.AreEqual(MonsterMotionArchetype.SlimeHop, MonsterStageFMotionMath.ClassifyArchetype(MonsterType.MagmaSlime));
            Assert.AreEqual(MonsterMotionArchetype.WingedFlap, MonsterStageFMotionMath.ClassifyArchetype(MonsterType.Bat));
            Assert.AreEqual(MonsterMotionArchetype.WingedFlap, MonsterStageFMotionMath.ClassifyArchetype(MonsterType.CinderWyvern));
            Assert.AreEqual(MonsterMotionArchetype.ArmedMelee, MonsterStageFMotionMath.ClassifyArchetype(MonsterType.Skeleton));
            Assert.AreEqual(MonsterMotionArchetype.ArmedMelee, MonsterStageFMotionMath.ClassifyArchetype(MonsterType.DarkKnight));
            Assert.AreEqual(MonsterMotionArchetype.HeavyBrute, MonsterStageFMotionMath.ClassifyArchetype(MonsterType.Golem));
            Assert.AreEqual(MonsterMotionArchetype.BossOverlord, MonsterStageFMotionMath.ClassifyArchetype(MonsterType.Boss));
            Assert.AreEqual(MonsterMotionArchetype.BossOverlord, MonsterStageFMotionMath.ClassifyArchetype(MonsterType.BossDreadJuggernaut));
            Assert.AreEqual(MonsterMotionArchetype.BossOverlord, MonsterStageFMotionMath.ClassifyArchetype(MonsterType.BossIgnisLord));
            Assert.AreEqual(MonsterMotionArchetype.BossOverlord, MonsterStageFMotionMath.ClassifyArchetype(MonsterType.BossOblivionEmperor));
        }

        [Test]
        public void MonsterStageFMotionMath_EvaluateMotion_ProducesHopWingsDangerGlintAndBossEnrage()
        {
            // Slime airborne apex
            var slimeAir = MonsterStageFMotionMath.EvaluateMotion(MonsterType.Slime, animTimer: 1.35f, hpRatio: 1.0f, isTelegraphing: false);
            Assert.Greater(slimeAir.JumpHeight, 0.15f);

            // Bat flapping wings
            var batFlap = MonsterStageFMotionMath.EvaluateMotion(MonsterType.Bat, animTimer: 0.50f, hpRatio: 1.0f, isTelegraphing: false);
            Assert.Greater(MathF.Abs(batFlap.WingAngleDeg), 10f);
            Assert.Greater(batFlap.JumpHeight, 0.05f);

            // Armed Skeleton telegraph windup + danger glint
            var skelTele = MonsterStageFMotionMath.EvaluateMotion(MonsterType.Skeleton, animTimer: 1.0f, hpRatio: 1.0f, isTelegraphing: true, telegraphProgress: 0.8f);
            Assert.IsTrue(skelTele.DangerGlintActive);
            Assert.Less(skelTele.WeaponWindupDeg, -20f);

            // Boss full HP vs enraged (<50% HP)
            var bossCalm = MonsterStageFMotionMath.EvaluateMotion(MonsterType.Boss3, animTimer: 1.0f, hpRatio: 0.90f, isTelegraphing: false);
            Assert.IsFalse(bossCalm.DangerGlintActive);
            Assert.AreEqual(0f, bossCalm.BossEnragePulse, 0.001f);

            var bossEnraged = MonsterStageFMotionMath.EvaluateMotion(MonsterType.Boss3, animTimer: 0.40f, hpRatio: 0.35f, isTelegraphing: false);
            Assert.IsTrue(bossEnraged.DangerGlintActive);
            Assert.Greater(bossEnraged.BossEnragePulse, 0f);
        }

        [Test]
        public void MonsterStageFMotionMath_ComputeMonsterShadowScale_ShrinksAndSoftensOnHop()
        {
            MonsterStageFMotionMath.ComputeMonsterShadowScale(1.2f, 0.6f, 0f, out float gx, out float gy, out float ga);
            MonsterStageFMotionMath.ComputeMonsterShadowScale(1.2f, 0.6f, 0.34f, out float ax, out float ay, out float aa);

            Assert.Less(ax, gx);
            Assert.Less(ay, gy);
            Assert.Less(aa, ga);
        }
    }
}
