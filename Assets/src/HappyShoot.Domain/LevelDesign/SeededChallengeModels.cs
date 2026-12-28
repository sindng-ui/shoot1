using System;
using HappyShoot.Domain.Combat;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Events;

namespace HappyShoot.Domain.LevelDesign
{
    public enum ChallengeCadence
    {
        Daily = 0,
        Weekly = 1,
        Custom = 2
    }

    public enum ChallengeRank
    {
        C = 0,
        B = 1,
        A = 2,
        S = 3
    }

    /// <summary>
    /// Immutable deterministic descriptor for a Daily, Weekly, or Custom Seeded Challenge run ("오늘의 차원 균열").
    /// </summary>
    public readonly struct SeededChallengeDescriptor
    {
        public const float DefaultChallengeDurationSeconds = 300.0f;

        public readonly string ChallengeId;
        public readonly ChallengeCadence Cadence;
        public readonly int DeterministicSeed;
        public readonly GameAct TargetAct;
        public readonly CharacterClassType RecommendedClass;
        public readonly EndlessMutatorId Mutator1;
        public readonly EndlessMutatorId Mutator2;
        public readonly float DurationSeconds;
        public readonly int FirstClearBonusGold;
        public readonly int FirstClearBonusGems;

        public string SeedCodeDisplay => $"{ChallengeId} #{Math.Abs(DeterministicSeed % 1000000):D6}";

        public SeededChallengeDescriptor(
            string challengeId,
            ChallengeCadence cadence,
            int deterministicSeed,
            GameAct targetAct,
            CharacterClassType recommendedClass,
            EndlessMutatorId mutator1,
            EndlessMutatorId mutator2,
            float durationSeconds = DefaultChallengeDurationSeconds,
            int firstClearBonusGold = 0,
            int firstClearBonusGems = 0)
        {
            ChallengeId = challengeId ?? string.Empty;
            Cadence = cadence;
            DeterministicSeed = deterministicSeed;
            TargetAct = targetAct;
            RecommendedClass = recommendedClass;
            Mutator1 = mutator1;
            Mutator2 = mutator2;
            DurationSeconds = durationSeconds > 0f ? durationSeconds : DefaultChallengeDurationSeconds;
            FirstClearBonusGold = Math.Max(0, firstClearBonusGold);
            FirstClearBonusGems = Math.Max(0, firstClearBonusGems);
        }
    }

    /// <summary>
    /// Zero-GC score & rank breakdown for a Seeded Challenge run.
    /// </summary>
    public readonly struct ChallengeRunScoreBreakdown
    {
        public readonly int KillScore;
        public readonly int BossScore;
        public readonly int ReactionScore;
        public readonly int SurvivalScore;
        public readonly int VictoryBonus;
        public readonly int TotalScore;
        public readonly ChallengeRank Rank;

        public ChallengeRunScoreBreakdown(
            int killScore,
            int bossScore,
            int reactionScore,
            int survivalScore,
            int victoryBonus)
        {
            KillScore = killScore;
            BossScore = bossScore;
            ReactionScore = reactionScore;
            SurvivalScore = survivalScore;
            VictoryBonus = victoryBonus;
            TotalScore = killScore + bossScore + reactionScore + survivalScore + victoryBonus;
            Rank = TotalScore >= 8000 ? ChallengeRank.S
                : (TotalScore >= 5000 ? ChallengeRank.A
                : (TotalScore >= 2500 ? ChallengeRank.B : ChallengeRank.C));
        }

        public static string GetRankLabel(ChallengeRank rank) => rank switch
        {
            ChallengeRank.S => "S",
            ChallengeRank.A => "A",
            ChallengeRank.B => "B",
            _ => "C"
        };
    }
}
