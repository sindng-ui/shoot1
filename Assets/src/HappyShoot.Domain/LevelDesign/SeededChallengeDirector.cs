using System;
using System.Globalization;
using HappyShoot.Domain.Combat;
using HappyShoot.Domain.Common;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.Save;

namespace HappyShoot.Domain.LevelDesign
{
    /// <summary>
    /// OCP/DIP policy generating deterministic Daily/Weekly/Custom Seeded Challenge descriptors
    /// via platform-independent FNV-1a 32-bit hashing and SeededRandomSource.
    /// </summary>
    public interface ISeededChallengePolicy
    {
        SeededChallengeDescriptor CreateDaily(DateTime utcDate);
        SeededChallengeDescriptor CreateWeekly(DateTime utcDate);
        SeededChallengeDescriptor CreateCustom(int customSeed);
    }

    public sealed class DefaultSeededChallengePolicy : ISeededChallengePolicy
    {
        public static readonly DefaultSeededChallengePolicy Instance = new DefaultSeededChallengePolicy();

        public const int DailyFirstClearGold = 400;
        public const int DailyFirstClearGems = 3;
        public const int WeeklyFirstClearGold = 1200;
        public const int WeeklyFirstClearGems = 9;

        public SeededChallengeDescriptor CreateDaily(DateTime utcDate)
        {
            DateTime d = utcDate.Kind == DateTimeKind.Utc ? utcDate.Date : utcDate.ToUniversalTime().Date;
            string id = $"D-{d:yyyyMMdd}";
            int seed = ComputeStableFnv1aSeed(id);
            return BuildFromSeed(id, ChallengeCadence.Daily, seed, DailyFirstClearGold, DailyFirstClearGems);
        }

        public SeededChallengeDescriptor CreateWeekly(DateTime utcDate)
        {
            DateTime d = utcDate.Kind == DateTimeKind.Utc ? utcDate.Date : utcDate.ToUniversalTime().Date;
            int weekNum = CultureInfo.InvariantCulture.Calendar.GetWeekOfYear(
                d, CalendarWeekRule.FirstFourDayWeek, DayOfWeek.Monday);
            string id = $"W-{d.Year}-W{weekNum:D2}";
            int seed = ComputeStableFnv1aSeed(id);
            return BuildFromSeed(id, ChallengeCadence.Weekly, seed, WeeklyFirstClearGold, WeeklyFirstClearGems);
        }

        public SeededChallengeDescriptor CreateCustom(int customSeed)
        {
            int normalized = customSeed == 0 ? 1337 : Math.Abs(customSeed);
            string id = $"C-{normalized}";
            return BuildFromSeed(id, ChallengeCadence.Custom, normalized, 0, 0);
        }

        private static SeededChallengeDescriptor BuildFromSeed(
            string id,
            ChallengeCadence cadence,
            int seed,
            int bonusGold,
            int bonusGems)
        {
            var rng = new SeededRandomSource(seed);
            int actRoll = rng.NextInt(4);
            GameAct act = actRoll switch
            {
                0 => GameAct.Act1,
                1 => GameAct.Act2,
                2 => GameAct.Act3,
                _ => GameAct.Act4
            };

            CharacterClassType recommended = (CharacterClassType)rng.NextInt(3);

            int m1Idx = rng.NextInt(EndlessMutatorSystem.MutatorCount);
            int m2Offset = 1 + rng.NextInt(EndlessMutatorSystem.MutatorCount - 1);
            int m2Idx = (m1Idx + m2Offset) % EndlessMutatorSystem.MutatorCount;

            return new SeededChallengeDescriptor(
                challengeId: id,
                cadence: cadence,
                deterministicSeed: seed,
                targetAct: act,
                recommendedClass: recommended,
                mutator1: (EndlessMutatorId)m1Idx,
                mutator2: (EndlessMutatorId)m2Idx,
                durationSeconds: SeededChallengeDescriptor.DefaultChallengeDurationSeconds,
                firstClearBonusGold: bonusGold,
                firstClearBonusGems: bonusGems);
        }

        /// <summary>
        /// Platform-independent FNV-1a 32-bit hash ensuring identical seeds across .NET / IL2CPP / Unity runs.
        /// </summary>
        public static int ComputeStableFnv1aSeed(string key)
        {
            unchecked
            {
                uint hash = 2166136261u;
                if (!string.IsNullOrEmpty(key))
                {
                    for (int i = 0; i < key.Length; i++)
                    {
                        hash ^= key[i];
                        hash *= 16777619u;
                    }
                }
                int signed = (int)(hash & 0x7FFFFFFFu);
                return signed == 0 ? 1 : signed;
            }
        }
    }

    /// <summary>
    /// Pure C# coordinator for Daily, Weekly, and Custom Seeded Challenges:
    /// deterministic generation, S/A/B/C scoring, and anti-duplicate first-clear reward persistence.
    /// </summary>
    public static class SeededChallengeDirector
    {
        public static ISeededChallengePolicy ActivePolicy { get; set; } = DefaultSeededChallengePolicy.Instance;

        public static SeededChallengeDescriptor CreateDailyChallenge(DateTime utcDate)
            => (ActivePolicy ?? DefaultSeededChallengePolicy.Instance).CreateDaily(utcDate);

        public static SeededChallengeDescriptor CreateWeeklyChallenge(DateTime utcDate)
            => (ActivePolicy ?? DefaultSeededChallengePolicy.Instance).CreateWeekly(utcDate);

        public static SeededChallengeDescriptor CreateCustomChallenge(int customSeed)
            => (ActivePolicy ?? DefaultSeededChallengePolicy.Instance).CreateCustom(customSeed);

        public static ChallengeRunScoreBreakdown EvaluateScore(
            int kills,
            int bossesDefeated,
            int reactions,
            float survivalSeconds,
            bool victory)
        {
            int killScore = Math.Max(0, kills) * 8;
            int bossScore = Math.Max(0, bossesDefeated) * 1200;
            int reactionScore = Math.Max(0, reactions) * 25;
            int survivalScore = (int)Math.Round(Math.Clamp(survivalSeconds, 0f, 600f) * 6f);
            int victoryBonus = victory ? 2500 : 0;
            return new ChallengeRunScoreBreakdown(killScore, bossScore, reactionScore, survivalScore, victoryBonus);
        }

        public static int GetSavedBestScore(UnifiedSaveData save, in SeededChallengeDescriptor desc)
        {
            if (save == null) return 0;
            if (desc.Cadence == ChallengeCadence.Daily)
                return string.Equals(save.LastDailyChallengeId, desc.ChallengeId, StringComparison.Ordinal) ? save.DailyChallengeBestScore : 0;
            if (desc.Cadence == ChallengeCadence.Weekly)
                return string.Equals(save.LastWeeklyChallengeId, desc.ChallengeId, StringComparison.Ordinal) ? save.WeeklyChallengeBestScore : 0;
            return 0;
        }

        public static bool IsFirstClearRewardClaimed(UnifiedSaveData save, in SeededChallengeDescriptor desc)
        {
            if (save == null) return false;
            if (desc.Cadence == ChallengeCadence.Daily)
                return string.Equals(save.LastDailyChallengeId, desc.ChallengeId, StringComparison.Ordinal) && save.DailyChallengeRewardClaimed;
            if (desc.Cadence == ChallengeCadence.Weekly)
                return string.Equals(save.LastWeeklyChallengeId, desc.ChallengeId, StringComparison.Ordinal) && save.WeeklyChallengeRewardClaimed;
            return true; // Custom seed has no bonus reward
        }

        public static void RecordResultToSave(
            UnifiedSaveData save,
            in SeededChallengeDescriptor desc,
            int totalScore,
            bool eligibleForFirstReward,
            out bool isNewBest,
            out bool grantedFirstReward)
        {
            isNewBest = false;
            grantedFirstReward = false;
            if (save == null || desc.Cadence == ChallengeCadence.Custom) return;

            if (desc.Cadence == ChallengeCadence.Daily)
            {
                if (!string.Equals(save.LastDailyChallengeId, desc.ChallengeId, StringComparison.Ordinal))
                {
                    save.LastDailyChallengeId = desc.ChallengeId;
                    save.DailyChallengeBestScore = 0;
                    save.DailyChallengeRewardClaimed = false;
                }
                if (totalScore > save.DailyChallengeBestScore)
                {
                    save.DailyChallengeBestScore = totalScore;
                    isNewBest = true;
                }
                if (eligibleForFirstReward && !save.DailyChallengeRewardClaimed)
                {
                    save.DailyChallengeRewardClaimed = true;
                    grantedFirstReward = true;
                }
            }
            else if (desc.Cadence == ChallengeCadence.Weekly)
            {
                if (!string.Equals(save.LastWeeklyChallengeId, desc.ChallengeId, StringComparison.Ordinal))
                {
                    save.LastWeeklyChallengeId = desc.ChallengeId;
                    save.WeeklyChallengeBestScore = 0;
                    save.WeeklyChallengeRewardClaimed = false;
                }
                if (totalScore > save.WeeklyChallengeBestScore)
                {
                    save.WeeklyChallengeBestScore = totalScore;
                    isNewBest = true;
                }
                if (eligibleForFirstReward && !save.WeeklyChallengeRewardClaimed)
                {
                    save.WeeklyChallengeRewardClaimed = true;
                    grantedFirstReward = true;
                }
            }
        }
    }
}
