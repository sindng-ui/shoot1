using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using NUnit.Framework;
using HappyShoot.Domain.Common;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.Leveling;
using HappyShoot.Domain.Progression;
using HappyShoot.Domain.Save;
using HappyShoot.Domain.Skills;
using HappyShoot.Domain.Skills.Evolution;
using HappyShoot.Domain.Spatial;
using HappyShoot.Domain.UI;

namespace HappyShoot.Domain.Tests
{
    [TestFixture]
    public class Phase3UiUxAndMobileTests
    {
        [Test]
        public void AppVersion_UpdatedToV070()
        {
            Assert.IsTrue(
                string.CompareOrdinal(AppVersion.Current, "v0.7.0") >= 0,
                $"Expected AppVersion >= v0.7.0, got {AppVersion.Current}");
        }

        [Test]
        public void SafeAreaCalculator_StandardNotch_ReturnsNormalizedAnchors()
        {
            var anchors = SafeAreaCalculator.ComputeNormalizedAnchors(100f, 50f, 1720f, 980f, 1920, 1080);

            Assert.AreEqual(100f / 1920f, anchors.MinX, 0.0001f);
            Assert.AreEqual(50f / 1080f, anchors.MinY, 0.0001f);
            Assert.AreEqual(1820f / 1920f, anchors.MaxX, 0.0001f);
            Assert.AreEqual(1030f / 1080f, anchors.MaxY, 0.0001f);
        }

        [Test]
        public void SafeAreaCalculator_ZeroOrInvalidScreen_SafelyFallsBackToFullScreen()
        {
            var zero = SafeAreaCalculator.ComputeNormalizedAnchors(0f, 0f, 0f, 0f, 0, 0);
            Assert.AreEqual(0f, zero.MinX);
            Assert.AreEqual(0f, zero.MinY);
            Assert.AreEqual(1f, zero.MaxX);
            Assert.AreEqual(1f, zero.MaxY);

            var nan = SafeAreaCalculator.ComputeNormalizedAnchors(float.NaN, 0f, 100f, 100f, 1920, 1080);
            Assert.AreEqual(0f, nan.MinX);
            Assert.AreEqual(1f, nan.MaxX);

            var clamped = SafeAreaCalculator.ComputeNormalizedAnchors(-50f, -20f, 3000f, 2000f, 1920, 1080);
            Assert.AreEqual(0f, clamped.MinX);
            Assert.AreEqual(0f, clamped.MinY);
            Assert.AreEqual(1f, clamped.MaxX);
            Assert.AreEqual(1f, clamped.MaxY);
        }

        [Test]
        public void SafeAreaCalculator_SimulatedPresets_ApplyExpectedInsets()
        {
            var notch = SafeAreaCalculator.ComputeSimulatedRect(1920, 1080, SafeAreaSimPreset.NotchLandscape);
            var notchAnchors = SafeAreaCalculator.ComputeNormalizedAnchors(notch.X, notch.Y, notch.Width, notch.Height, 1920, 1080);
            Assert.Greater(notchAnchors.MinX, 0.04f);
            Assert.Less(notchAnchors.MaxX, 0.96f);
            Assert.Greater(notchAnchors.MinY, 0.03f);

            var punch = SafeAreaCalculator.ComputeSimulatedRect(1920, 1080, SafeAreaSimPreset.PunchHoleLandscape);
            var punchAnchors = SafeAreaCalculator.ComputeNormalizedAnchors(punch.X, punch.Y, punch.Width, punch.Height, 1920, 1080);
            Assert.Greater(punchAnchors.MinX, 0.03f);
            Assert.Greater(punchAnchors.MaxX, 0.98f);
        }

        [Test]
        public void LevelUpQueue_SingleLevelUp_BeginsAndCompletesCleanly()
        {
            var q = new LevelUpQueue();
            q.Enqueue(2);

            Assert.IsFalse(q.IsActive);
            Assert.AreEqual(1, q.PendingCount);
            Assert.IsTrue(q.TryBeginNext(out int lv));
            Assert.AreEqual(2, lv);
            Assert.IsTrue(q.IsActive);
            Assert.AreEqual(0, q.PendingCount);
            Assert.AreEqual(1, q.TotalRemainingCount);

            Assert.IsFalse(q.CompleteCurrentAndTryNext(out int next));
            Assert.AreEqual(0, next);
            Assert.IsFalse(q.IsActive);
            Assert.AreEqual(0, q.TotalRemainingCount);
        }

        [Test]
        public void LevelUpQueue_MultiLevelUpBurst_DequeuesAllLevelsInFifoOrder()
        {
            var q = new LevelUpQueue();
            q.Enqueue(3);
            q.Enqueue(4);
            q.Enqueue(5);

            Assert.IsTrue(q.TryBeginNext(out int first));
            Assert.AreEqual(3, first);
            Assert.AreEqual(2, q.PendingCount);
            Assert.AreEqual(3, q.TotalRemainingCount);

            Assert.IsTrue(q.CompleteCurrentAndTryNext(out int second));
            Assert.AreEqual(4, second);
            Assert.AreEqual(1, q.PendingCount);

            Assert.IsTrue(q.CompleteCurrentAndTryNext(out int third));
            Assert.AreEqual(5, third);
            Assert.AreEqual(0, q.PendingCount);

            Assert.IsFalse(q.CompleteCurrentAndTryNext(out _));
            Assert.IsFalse(q.IsActive);
        }

        [Test]
        public void LevelUpQueue_EnqueueWhileActive_IncrementsPendingAndContinuesSeamless()
        {
            var q = new LevelUpQueue();
            q.Enqueue(2);
            Assert.IsTrue(q.TryBeginNext(out int lv2));
            Assert.AreEqual(2, lv2);

            // Second level-up arrives while first popup is open
            q.Enqueue(3);
            Assert.IsFalse(q.TryBeginNext(out _));
            Assert.AreEqual(1, q.PendingCount);

            Assert.IsTrue(q.CompleteCurrentAndTryNext(out int lv3));
            Assert.AreEqual(3, lv3);
            Assert.IsFalse(q.CompleteCurrentAndTryNext(out _));
        }

        [Test]
        public void LevelUpQueue_Clear_ResetsStateCompletely()
        {
            var q = new LevelUpQueue();
            q.Enqueue(2);
            q.Enqueue(3);
            q.TryBeginNext(out _);
            q.Clear();

            Assert.IsFalse(q.IsActive);
            Assert.AreEqual(0, q.ActiveLevel);
            Assert.AreEqual(0, q.PendingCount);
            Assert.AreEqual(0, q.TotalRemainingCount);
        }

        [Test]
        public void OnboardingTutorial_ActionTriggers_AdvanceAll4StepsAndComplete()
        {
            var tracker = new OnboardingTutorialTracker();
            var visited = new List<TutorialStep>();
            bool? completedSkipped = null;

            tracker.OnStepChanged += s => visited.Add(s);
            tracker.OnCompleted += skipped => completedSkipped = skipped;

            tracker.Start();
            Assert.AreEqual(TutorialStep.Move, tracker.CurrentStep);

            tracker.NotifyMovedDistance(1.2f);
            Assert.AreEqual(TutorialStep.Move, tracker.CurrentStep);
            tracker.NotifyMovedDistance(1.5f);
            Assert.AreEqual(TutorialStep.Dash, tracker.CurrentStep);

            tracker.NotifyDashed();
            Assert.AreEqual(TutorialStep.CollectExp, tracker.CurrentStep);

            tracker.NotifyExpOrLevelGained();
            Assert.AreEqual(TutorialStep.SwitchAndTactics, tracker.CurrentStep);

            tracker.NotifyLeaderSwitchedOrTacticsChanged();
            Assert.IsTrue(tracker.IsCompleted);
            Assert.IsFalse(tracker.IsActive);
            Assert.AreEqual(false, completedSkipped);
            Assert.AreEqual(5, visited.Count);
        }

        [Test]
        public void OnboardingTutorial_FreezesTimerWhilePaused()
        {
            var tracker = new OnboardingTutorialTracker(7.5f);
            tracker.Start();

            tracker.Update(10.0f, isPaused: true);
            Assert.AreEqual(TutorialStep.Move, tracker.CurrentStep);
            Assert.AreEqual(0f, tracker.StepElapsed, 0.0001f);

            tracker.Update(4.0f, isPaused: false);
            Assert.AreEqual(4.0f, tracker.StepElapsed, 0.0001f);
            Assert.AreEqual(TutorialStep.Move, tracker.CurrentStep);
        }

        [Test]
        public void OnboardingTutorial_AutoAdvancesWithin30SecondsTotal()
        {
            var tracker = new OnboardingTutorialTracker();
            tracker.Start();

            for (int i = 0; i < 60; i++)
            {
                tracker.Update(0.5f, isPaused: false);
            }

            Assert.IsTrue(tracker.IsCompleted);
            Assert.IsFalse(tracker.WasSkipped);
            Assert.LessOrEqual(tracker.TotalElapsed, 30.01f);
        }

        [Test]
        public void OnboardingTutorial_Skip_CompletesImmediatelyWithSkippedFlag()
        {
            var tracker = new OnboardingTutorialTracker();
            bool? wasSkipped = null;
            tracker.OnCompleted += s => wasSkipped = s;

            tracker.Start();
            tracker.Skip();

            Assert.IsTrue(tracker.IsCompleted);
            Assert.IsTrue(tracker.WasSkipped);
            Assert.AreEqual(true, wasSkipped);
            Assert.AreEqual(TutorialStep.Completed, tracker.CurrentStep);
        }

        [Test]
        public void OnboardingTutorial_Reset_AllowsReplayingTutorial()
        {
            var tracker = new OnboardingTutorialTracker();
            tracker.Start();
            tracker.Skip();
            Assert.IsTrue(tracker.IsCompleted);

            tracker.Reset();
            Assert.IsFalse(tracker.IsCompleted);
            Assert.IsFalse(tracker.WasSkipped);
            tracker.Start();
            Assert.IsTrue(tracker.IsActive);
            Assert.AreEqual(TutorialStep.Move, tracker.CurrentStep);
        }

        [Test]
        public void UnifiedSaveManager_PersistsTutorialCompleted_AndSupportsReset()
        {
            var storage = new MemoryUnifiedSaveStorage();
            var mgr = new UnifiedSaveManager(storage);
            Assert.IsFalse(mgr.IsTutorialCompleted);

            mgr.MarkTutorialCompleted();
            Assert.IsTrue(mgr.IsTutorialCompleted);

            var reloaded = new UnifiedSaveManager(storage);
            Assert.IsTrue(reloaded.IsTutorialCompleted);

            reloaded.ResetTutorial();
            Assert.IsFalse(reloaded.IsTutorialCompleted);

            var reloadedAgain = new UnifiedSaveManager(storage);
            Assert.IsFalse(reloadedAgain.IsTutorialCompleted);
        }

        [Test]
        public void UnifiedSaveManager_VeteranSaveWithClearCount_AutoMarksTutorialCompleted()
        {
            var storage = new MemoryUnifiedSaveStorage();
            var seed = new UnifiedSaveData { TutorialCompleted = false };
            seed.SkillTree.ClearCount = 1;
            storage.Save(seed);

            var mgr = new UnifiedSaveManager(storage);
            Assert.IsTrue(mgr.IsTutorialCompleted);
        }

        [Test]
        public void SkillRewardManager_GeneratedTitlesAndDescriptions_ContainZeroRawEmojis()
        {
            var bus = new EventBus();
            var evoMgr = new SkillEvolutionManager(bus);
            var rewardMgr = new SkillRewardManager(evoMgr);
            rewardMgr.RegisterPassive("passive_fang", "흡혈귀의 이빨", "공격력 +15%", 5, (p, lv) => { });
            rewardMgr.RegisterPassive("passive_ring", "황금 반지", "자석 반경 +0.5m", 5, (p, lv) => { });

            var player = new PlayerEntity(1, CharacterStats.Default, Vector2D.Zero, bus)
            {
                ClassType = CharacterClassType.Wizard
            };

            // Roll normal rewards
            var normalOptions = rewardMgr.RollRewards(player, 3);
            AssertRawEmojiFree(normalOptions);

            // Max out passives to also verify fallback consumable bonus rewards
            player.AddOrUpgradePassive("passive_fang", 5);
            for (int i = 0; i < 4; i++) player.AddOrUpgradePassive("passive_fang", 5);
            player.AddOrUpgradePassive("passive_ring", 5);
            for (int i = 0; i < 4; i++) player.AddOrUpgradePassive("passive_ring", 5);

            var fallbackOptions = rewardMgr.RollRewards(player, 3);
            Assert.AreEqual(3, fallbackOptions.Count);
            AssertRawEmojiFree(fallbackOptions);
        }

        private static void AssertRawEmojiFree(IReadOnlyList<SkillRewardOption> options)
        {
            var emojiRegex = new Regex(@"[\uD83C-\uDBFF][\uDC00-\uDFFF]|[\u2600-\u27BF\u231A-\u23FF\u2B50]");
            for (int i = 0; i < options.Count; i++)
            {
                Assert.IsFalse(emojiRegex.IsMatch(options[i].Title ?? ""), $"Emoji found in Title: {options[i].Title}");
                Assert.IsFalse(emojiRegex.IsMatch(options[i].Description ?? ""), $"Emoji found in Description: {options[i].Description}");
            }
        }
    }
}
