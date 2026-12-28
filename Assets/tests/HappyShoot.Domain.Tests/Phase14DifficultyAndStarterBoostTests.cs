using System;
using NUnit.Framework;
using HappyShoot.Domain.Common;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.LevelDesign;
using HappyShoot.Domain.Leveling;
using HappyShoot.Domain.Session;
using HappyShoot.Domain.Spatial;
using HappyShoot.Domain.Waves;

namespace HappyShoot.Domain.Tests
{
    [TestFixture]
    public class Phase14DifficultyAndStarterBoostTests
    {
        private sealed class FixedTestDifficultyPolicy : IDifficultyCurvePolicy
        {
            public ActDifficultyProfile GetActProfile(GameAct act) =>
                new ActDifficultyProfile(act, 5, 2.0f, 1.5f, 10.0f, 1.0f);

            public DifficultyScalingSnapshot ComputeCampaignScaling(
                GameAct act, float elapsedSeconds, int playerLevel, in AscensionContract contract,
                float expHpRatio = 0.14f, float maxCapMultiplier = 6.0f, bool isBoss = false) =>
                new DifficultyScalingSnapshot(2.5f, 1.75f, 1.1f, 5, 10.0f);

            public DifficultyScalingSnapshot ComputeEndlessScaling(
                int currentWave, in AscensionContract contract, bool isBoss = false) =>
                new DifficultyScalingSnapshot(3.0f, 2.0f, 1.2f, 1, 3.0f);
        }

        private sealed class FixedTestStarterPolicy : IStarterBoostPolicy
        {
            public ExpeditionStarterProfile Resolve(GameAct act, GamePlayMode mode, bool isCarryOver, bool isSandbox)
            {
                if (isCarryOver || isSandbox) return ExpeditionStarterProfile.None;
                return new ExpeditionStarterProfile(true, 10, 4, 2, 1, 99);
            }
        }

        [TearDown]
        public void TearDown()
        {
            DifficultyCurveResolver.ResetToDefault();
            ExpeditionStarterBoost.ResetToDefault();
        }

        [Test]
        public void DifficultyCurveResolver_CampaignScaling_IsMonotonicAcrossActsTimeLevelAndAscension_AndZeroGc()
        {
            var asc0 = AscensionContract.ForTier(0);
            var asc5 = AscensionContract.ForTier(5);
            var asc10 = AscensionContract.ForTier(10);

            var a1Start = DifficultyCurveResolver.ComputeCampaignScaling(GameAct.Act1, 0f, 1, in asc0);
            var a2Start = DifficultyCurveResolver.ComputeCampaignScaling(GameAct.Act2, 0f, 7, in asc0);
            var a3Start = DifficultyCurveResolver.ComputeCampaignScaling(GameAct.Act3, 0f, 13, in asc0);
            var a4Start = DifficultyCurveResolver.ComputeCampaignScaling(GameAct.Act4, 0f, 19, in asc0);

            Assert.That(a1Start.HpMultiplier, Is.EqualTo(1.0f).Within(0.001f));
            Assert.That(a2Start.HpMultiplier, Is.GreaterThan(a1Start.HpMultiplier));
            Assert.That(a3Start.HpMultiplier, Is.GreaterThan(a2Start.HpMultiplier));
            Assert.That(a4Start.HpMultiplier, Is.GreaterThan(a3Start.HpMultiplier));

            var a1Late = DifficultyCurveResolver.ComputeCampaignScaling(GameAct.Act1, 240f, 16, in asc0);
            Assert.That(a1Late.HpMultiplier, Is.GreaterThan(a1Start.HpMultiplier));
            Assert.That(a1Late.DamageMultiplier, Is.GreaterThan(a1Start.DamageMultiplier));

            var a3Asc5 = DifficultyCurveResolver.ComputeCampaignScaling(GameAct.Act3, 60f, 16, in asc5);
            var a3Asc10 = DifficultyCurveResolver.ComputeCampaignScaling(GameAct.Act3, 60f, 16, in asc10);
            Assert.That(a3Asc5.HpMultiplier, Is.GreaterThan(a3Start.HpMultiplier * 2.0f));
            Assert.That(a3Asc10.HpMultiplier, Is.GreaterThan(a3Asc5.HpMultiplier));
            Assert.That(a3Asc10.DamageMultiplier, Is.GreaterThan(a3Asc5.DamageMultiplier));
            Assert.That(a3Asc10.SpeedMultiplier, Is.GreaterThan(1.25f));

            // Act 1 HP curve matches WavePacingDirector.ComputeEffectiveMobHpScale identically
            float legacyHp = WavePacingDirector.ComputeEffectiveMobHpScale(180f, 12, asc5.MonsterHpMult, 0.14f, 6.0f);
            var unifiedA1 = DifficultyCurveResolver.ComputeCampaignScaling(GameAct.Act1, 180f, 12, in asc5, 0.14f, 6.0f);
            Assert.That(unifiedA1.HpMultiplier, Is.EqualTo(legacyHp).Within(0.0001f));

            // 0-GC hot-path verification
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 200; i++)
            {
                var snap = DifficultyCurveResolver.ComputeCampaignScaling(GameAct.Act4, 120f, 22, in asc5);
                if (snap.HpMultiplier <= 0f) Assert.Fail("Invalid HP multiplier.");
            }
            long alloc = GC.GetAllocatedBytesForCurrentThread() - before;
            Assert.That(alloc, Is.EqualTo(0L), "DifficultyCurveResolver.ComputeCampaignScaling must allocate 0 bytes.");
        }

        [Test]
        public void DifficultyCurveResolver_BossSoftFactor_PreventsLateBossSpongeWhilePreservingAscensionThreat()
        {
            var asc5 = AscensionContract.ForTier(5);
            var mobSnap = DifficultyCurveResolver.ComputeCampaignScaling(GameAct.Act4, 180f, 26, in asc5, isBoss: false);
            var bossSnap = DifficultyCurveResolver.ComputeCampaignScaling(GameAct.Act4, 180f, 26, in asc5, isBoss: true);

            Assert.That(bossSnap.HpMultiplier, Is.LessThan(mobSnap.HpMultiplier),
                "Late-Act boss soft factor should compress compounding time/level excess.");
            Assert.That(bossSnap.HpMultiplier, Is.GreaterThanOrEqualTo(asc5.MonsterHpMult),
                "Boss HP must still honor full Ascension HP threat.");
        }

        [Test]
        public void DifficultyCurveResolver_EndlessScaling_CombinesWavePolynomialWithAscensionContract()
        {
            var asc0 = AscensionContract.ForTier(0);
            var asc4 = AscensionContract.ForTier(4);

            var w1Asc0 = DifficultyCurveResolver.ComputeEndlessScaling(1, in asc0, isBoss: false);
            var w6Asc0 = DifficultyCurveResolver.ComputeEndlessScaling(6, in asc0, isBoss: false);
            var w6Asc4 = DifficultyCurveResolver.ComputeEndlessScaling(6, in asc4, isBoss: false);
            var w6BossAsc4 = DifficultyCurveResolver.ComputeEndlessScaling(6, in asc4, isBoss: true);

            Assert.That(w1Asc0.HpMultiplier, Is.EqualTo(1.0f).Within(0.001f));
            Assert.That(w6Asc0.HpMultiplier, Is.GreaterThan(2.5f));
            Assert.That(w6Asc4.HpMultiplier, Is.EqualTo(w6Asc0.HpMultiplier * asc4.MonsterHpMult).Within(0.001f));
            Assert.That(w6Asc4.DamageMultiplier, Is.EqualTo(w6Asc0.DamageMultiplier * asc4.MonsterDamageMult).Within(0.001f));
            Assert.That(w6BossAsc4.HpMultiplier, Is.LessThan(w6Asc4.HpMultiplier));
        }

        [Test]
        public void DifficultyCurveResolver_CustomPolicyInjection_FollowsOcpAndDipAndResetsCleanly()
        {
            DifficultyCurveResolver.ActivePolicy = new FixedTestDifficultyPolicy();
            var asc0 = AscensionContract.ForTier(0);

            var snap = DifficultyCurveResolver.ComputeCampaignScaling(GameAct.Act1, 0f, 1, in asc0);
            Assert.That(snap.HpMultiplier, Is.EqualTo(2.5f).Within(0.001f));
            Assert.That(snap.DamageMultiplier, Is.EqualTo(1.75f).Within(0.001f));

            DifficultyCurveResolver.ResetToDefault();
            var defaultSnap = DifficultyCurveResolver.ComputeCampaignScaling(GameAct.Act1, 0f, 1, in asc0);
            Assert.That(defaultSnap.HpMultiplier, Is.EqualTo(1.0f).Within(0.001f));
        }

        [Test]
        public void Act1WaveDirector_Phase1LateBand_SpawnsGolemBefore90sBoss1()
        {
            var director = new Act1WaveDirector(new SeededRandomSource(20261228));
            int golemCount = 0;

            for (int i = 0; i < 80; i++)
            {
                float t = 62f + (i % 25);
                if (director.RollMonsterType(t) == MonsterType.Golem)
                {
                    golemCount++;
                }
            }

            Assert.That(golemCount, Is.GreaterThan(0),
                "Phase 1 late band (60s..90s) must spawn Golems before Boss 1 enters at 90s.");
            Assert.That(CampaignWaveSchedules.Act1Phase1.ResolveByElapsedTime(65f).Id, Is.EqualTo("a1_p1_late"));
        }

        [Test]
        public void WavePressureBalancer_DataDrivenFallbackOverload_UsesBiomeSpecificMeleeSubstitute()
        {
            MonsterType act3Sub = WavePressureBalancer.SubstituteMeleeIfRangedCapped(
                MonsterType.CinderWyvern, activeRangedCount: 10, phaseNumber: 2, isBossActive: false, MonsterType.MagmaSlime);
            MonsterType act4Sub = WavePressureBalancer.SubstituteMeleeIfRangedCapped(
                MonsterType.RiftWeaver, activeRangedCount: 10, phaseNumber: 3, isBossActive: false, MonsterType.VoidStalker);
            MonsterType uncapped = WavePressureBalancer.SubstituteMeleeIfRangedCapped(
                MonsterType.RiftWeaver, activeRangedCount: 2, phaseNumber: 3, isBossActive: false, MonsterType.VoidStalker);

            Assert.That(act3Sub, Is.EqualTo(MonsterType.MagmaSlime));
            Assert.That(act4Sub, Is.EqualTo(MonsterType.VoidStalker));
            Assert.That(uncapped, Is.EqualTo(MonsterType.RiftWeaver));
        }

        [Test]
        public void ExpeditionStarterBoost_StandaloneAct2To4Profiles_ApplyLevelSkillsRelicsAndGold_AndSkipCarryOverOrSandbox()
        {
            var bus = new EventBus();
            var session = new GameSessionEntity(bus);
            session.StartAct3Volcano();
            var levelSystem = new LevelSystem(bus, startingLevel: 1);
            var relicManager = new RelicManager(bus, seed: 42);
            var fever = new FeverGaugeSystem(bus);

            var wiz = PlayerClassFactory.CreatePlayer(1, CharacterClassType.Wizard, Vector2D.Zero, bus);
            var war = PlayerClassFactory.CreatePlayer(2, CharacterClassType.Warrior, Vector2D.Zero, bus);
            var rng = PlayerClassFactory.CreatePlayer(3, CharacterClassType.Ranger, Vector2D.Zero, bus);
            var party = new ExpeditionParty(wiz, war, rng, warriorUnlocked: true, rangerUnlocked: true, CharacterClassType.Wizard, bus);

            // Standalone Act 3 must apply Lv.13, start skill Lv.5, 5 draft picks, 1 relic, +250G
            var act3Result = ExpeditionStarterBoost.ApplyStandaloneBoost(
                GameAct.Act3, GamePlayMode.Act3Volcano, isCarryOver: false, isSandbox: false,
                levelSystem, party, relicManager, fever, session);

            Assert.That(act3Result.Applied, Is.True);
            Assert.That(levelSystem.Level, Is.EqualTo(13));
            Assert.That(act3Result.BonusRewardPicks, Is.EqualTo(5));
            Assert.That(act3Result.RelicsEquipped, Is.EqualTo(1));
            Assert.That(relicManager.EquippedCount, Is.EqualTo(1));
            Assert.That(session.GoldEarned, Is.EqualTo(250));
            Assert.That(wiz.Skills[0].Level, Is.EqualTo(5));
            Assert.That(war.Skills[0].Level, Is.EqualTo(5));
            Assert.That(rng.Skills[0].Level, Is.EqualTo(5));

            // Carry-over, Sandbox, Act 1, and Endless must NOT apply standalone starter boosts
            Assert.That(ExpeditionStarterBoost.ResolveProfile(GameAct.Act3, GamePlayMode.Act3Volcano, isCarryOver: true, isSandbox: false).HasBoost, Is.False);
            Assert.That(ExpeditionStarterBoost.ResolveProfile(GameAct.Act4, GamePlayMode.Act4VoidCitadel, isCarryOver: false, isSandbox: true).HasBoost, Is.False);
            Assert.That(ExpeditionStarterBoost.ResolveProfile(GameAct.Act1, GamePlayMode.TopDownSurvival, isCarryOver: false, isSandbox: false).HasBoost, Is.False);
            Assert.That(ExpeditionStarterBoost.ResolveProfile(GameAct.Act1, GamePlayMode.EndlessSurvival, isCarryOver: false, isSandbox: false).HasBoost, Is.False);

            // Verify Act 2 and Act 4 standalone profiles
            var act2Profile = ExpeditionStarterBoost.ResolveProfile(GameAct.Act2, GamePlayMode.BastionDefense, false, false);
            var act4Profile = ExpeditionStarterBoost.ResolveProfile(GameAct.Act4, GamePlayMode.Act4VoidCitadel, false, false);
            Assert.That(act2Profile.StartingLevel, Is.EqualTo(7));
            Assert.That(act2Profile.BonusRewardPicks, Is.EqualTo(3));
            Assert.That(act4Profile.StartingLevel, Is.EqualTo(19));
            Assert.That(act4Profile.BonusRelicCount, Is.EqualTo(2));
            Assert.That(act4Profile.BonusRewardPicks, Is.EqualTo(6));
        }

        [Test]
        public void ExpeditionStarterBoost_CustomPolicyInjection_FollowsOcpAndResetsCleanly()
        {
            ExpeditionStarterBoost.ActivePolicy = new FixedTestStarterPolicy();
            var custom = ExpeditionStarterBoost.ResolveProfile(GameAct.Act1, GamePlayMode.TopDownSurvival, false, false);
            Assert.That(custom.HasBoost, Is.True);
            Assert.That(custom.StartingLevel, Is.EqualTo(10));

            ExpeditionStarterBoost.ResetToDefault();
            var restored = ExpeditionStarterBoost.ResolveProfile(GameAct.Act1, GamePlayMode.TopDownSurvival, false, false);
            Assert.That(restored.HasBoost, Is.False);
        }
    }
}
