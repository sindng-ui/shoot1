using System;
using HappyShoot.Domain.Events;

namespace HappyShoot.Domain.LevelDesign
{
    /// <summary>
    /// Immutable per-Act difficulty baseline profile (O(1) table row, zero-GC).
    /// </summary>
    public readonly struct ActDifficultyProfile
    {
        public readonly GameAct Act;
        public readonly int BaselineLevel;
        public readonly float BaseHpMultiplier;
        public readonly float BaseDamageMultiplier;
        public readonly float MaxHpCapMultiplier;
        public readonly float BossHpSoftFactor;

        public ActDifficultyProfile(
            GameAct act,
            int baselineLevel,
            float baseHpMultiplier,
            float baseDamageMultiplier,
            float maxHpCapMultiplier,
            float bossHpSoftFactor)
        {
            Act = act;
            BaselineLevel = Math.Max(1, baselineLevel);
            BaseHpMultiplier = Math.Max(0.5f, baseHpMultiplier);
            BaseDamageMultiplier = Math.Max(0.5f, baseDamageMultiplier);
            MaxHpCapMultiplier = Math.Max(2.0f, maxHpCapMultiplier);
            BossHpSoftFactor = Math.Clamp(bossHpSoftFactor, 0.25f, 1.0f);
        }
    }

    /// <summary>
    /// Immutable computed scaling output shared across Act 1~4 and Endless modes (zero-GC).
    /// </summary>
    public readonly struct DifficultyScalingSnapshot
    {
        public readonly float HpMultiplier;
        public readonly float DamageMultiplier;
        public readonly float SpeedMultiplier;
        public readonly int ActBaselineLevel;
        public readonly float EffectiveHpCap;

        public DifficultyScalingSnapshot(
            float hpMultiplier,
            float damageMultiplier,
            float speedMultiplier,
            int actBaselineLevel,
            float effectiveHpCap)
        {
            HpMultiplier = hpMultiplier;
            DamageMultiplier = damageMultiplier;
            SpeedMultiplier = speedMultiplier;
            ActBaselineLevel = actBaselineLevel;
            EffectiveHpCap = effectiveHpCap;
        }
    }

    /// <summary>
    /// OCP / DIP abstraction for difficulty curve evaluation across campaign Acts, Endless waves,
    /// and future special modes (e.g. Daily Seed Challenges) without modifying mode controllers.
    /// </summary>
    public interface IDifficultyCurvePolicy
    {
        ActDifficultyProfile GetActProfile(GameAct act);

        DifficultyScalingSnapshot ComputeCampaignScaling(
            GameAct act,
            float elapsedSeconds,
            int playerLevel,
            in AscensionContract contract,
            float expHpRatio = 0.14f,
            float maxCapMultiplier = 6.0f,
            bool isBoss = false);

        DifficultyScalingSnapshot ComputeEndlessScaling(
            int currentWave,
            in AscensionContract contract,
            bool isBoss = false);
    }

    /// <summary>
    /// Standard data-driven campaign &amp; endless difficulty curve policy (O(1) array lookup, 0-GC).
    /// Preserves Act 1 exact time + square-root level scaling while extending unified Ascension,
    /// time, and soft-level progression across Act 2, Act 3, Act 4, and Endless Survival.
    /// </summary>
    public sealed class DefaultDifficultyCurvePolicy : IDifficultyCurvePolicy
    {
        public const float TimeLinearRatePerMinute = 0.22f;
        public const float TimeQuadraticRatePerMinuteSq = 0.045f;
        public const float LevelSqrtCoefficient = 1.45f;
        public const float TimeDamageRatePerMinute = 0.04f;
        public const float MaxTimeDamageBonus = 0.45f;
        public const float EndlessBossHpFactor = 0.85f;

        // Indexed by (int)GameAct (1..4); index 0 holds Act1 fallback.
        private static readonly ActDifficultyProfile[] ActProfiles =
        {
            new ActDifficultyProfile(GameAct.Act1, baselineLevel: 1,  baseHpMultiplier: 1.00f, baseDamageMultiplier: 1.00f, maxHpCapMultiplier: 6.0f, bossHpSoftFactor: 1.00f),
            new ActDifficultyProfile(GameAct.Act1, baselineLevel: 1,  baseHpMultiplier: 1.00f, baseDamageMultiplier: 1.00f, maxHpCapMultiplier: 6.0f, bossHpSoftFactor: 1.00f),
            new ActDifficultyProfile(GameAct.Act2, baselineLevel: 7,  baseHpMultiplier: 1.08f, baseDamageMultiplier: 1.06f, maxHpCapMultiplier: 7.0f, bossHpSoftFactor: 0.85f),
            new ActDifficultyProfile(GameAct.Act3, baselineLevel: 13, baseHpMultiplier: 1.12f, baseDamageMultiplier: 1.10f, maxHpCapMultiplier: 8.0f, bossHpSoftFactor: 0.80f),
            new ActDifficultyProfile(GameAct.Act4, baselineLevel: 19, baseHpMultiplier: 1.16f, baseDamageMultiplier: 1.14f, maxHpCapMultiplier: 9.0f, bossHpSoftFactor: 0.75f)
        };

        public ActDifficultyProfile GetActProfile(GameAct act)
        {
            int idx = (int)act;
            if ((uint)idx < (uint)ActProfiles.Length)
            {
                return ActProfiles[idx];
            }
            return ActProfiles[1];
        }

        public DifficultyScalingSnapshot ComputeCampaignScaling(
            GameAct act,
            float elapsedSeconds,
            int playerLevel,
            in AscensionContract contract,
            float expHpRatio = 0.14f,
            float maxCapMultiplier = 6.0f,
            bool isBoss = false)
        {
            ActDifficultyProfile profile = GetActProfile(act);
            float ascHp = Math.Max(1.0f, contract.MonsterHpMult);
            float ascDmg = Math.Max(1.0f, contract.MonsterDamageMult);
            float ascSpd = Math.Max(1.0f, contract.MonsterSpeedMult);

            float minutes = Math.Max(0f, elapsedSeconds) / 60.0f;
            float timeScale = 1.0f + (minutes * TimeLinearRatePerMinute) + (minutes * minutes * TimeQuadraticRatePerMinuteSq);

            int lvDelta = Math.Max(0, playerLevel - profile.BaselineLevel);
            float levelScale = 1.0f + ((float)Math.Sqrt(lvDelta) * Math.Max(0f, expHpRatio) * LevelSqrtCoefficient);

            float rawHp = profile.BaseHpMultiplier * timeScale * levelScale * ascHp;
            if (isBoss && profile.BossHpSoftFactor < 1.0f)
            {
                // Keep full Ascension threat while gently damping compounding time/level excess on high-base late bosses
                float excess = Math.Max(0f, rawHp - ascHp);
                rawHp = ascHp + (excess * profile.BossHpSoftFactor);
            }

            float baseCap = Math.Max(maxCapMultiplier, profile.MaxHpCapMultiplier);
            float effectiveCap = Math.Max(2.0f, baseCap * ascHp);
            float finalHp = Math.Clamp(rawHp, 1.0f, effectiveCap);

            float timeDmgScale = 1.0f + Math.Min(MaxTimeDamageBonus, minutes * TimeDamageRatePerMinute);
            float finalDmg = Math.Max(1.0f, profile.BaseDamageMultiplier * timeDmgScale * ascDmg);

            return new DifficultyScalingSnapshot(finalHp, finalDmg, ascSpd, profile.BaselineLevel, effectiveCap);
        }

        public DifficultyScalingSnapshot ComputeEndlessScaling(
            int currentWave,
            in AscensionContract contract,
            bool isBoss = false)
        {
            int w = Math.Max(0, currentWave - 1);
            float ascHp = Math.Max(1.0f, contract.MonsterHpMult);
            float ascDmg = Math.Max(1.0f, contract.MonsterDamageMult);
            float ascSpd = Math.Max(1.0f, contract.MonsterSpeedMult);

            float waveHp = 1.0f + (0.22f * w) + (0.03f * w * w);
            float waveDmg = 1.0f + (0.10f * w);
            float bossFactor = isBoss ? EndlessBossHpFactor : 1.0f;

            float finalHp = Math.Max(1.0f, waveHp * bossFactor * ascHp);
            float finalDmg = Math.Max(1.0f, waveDmg * ascDmg);

            return new DifficultyScalingSnapshot(finalHp, finalDmg, ascSpd, actBaselineLevel: 1, effectiveHpCap: finalHp);
        }
    }

    /// <summary>
    /// Single Source of Truth facade for unified difficulty scaling across the entire game.
    /// Supports policy injection via ActivePolicy for OCP extensibility and deterministic unit tests.
    /// </summary>
    public static class DifficultyCurveResolver
    {
        public static readonly IDifficultyCurvePolicy DefaultPolicy = new DefaultDifficultyCurvePolicy();
        private static IDifficultyCurvePolicy _activePolicy = DefaultPolicy;

        public static IDifficultyCurvePolicy ActivePolicy
        {
            get => _activePolicy;
            set => _activePolicy = value ?? DefaultPolicy;
        }

        public static void ResetToDefault()
        {
            _activePolicy = DefaultPolicy;
        }

        public static ActDifficultyProfile GetActProfile(GameAct act)
        {
            return _activePolicy.GetActProfile(act);
        }

        public static DifficultyScalingSnapshot ComputeCampaignScaling(
            GameAct act,
            float elapsedSeconds,
            int playerLevel,
            in AscensionContract contract,
            float expHpRatio = 0.14f,
            float maxCapMultiplier = 6.0f,
            bool isBoss = false)
        {
            return _activePolicy.ComputeCampaignScaling(act, elapsedSeconds, playerLevel, in contract, expHpRatio, maxCapMultiplier, isBoss);
        }

        public static DifficultyScalingSnapshot ComputeEndlessScaling(
            int currentWave,
            in AscensionContract contract,
            bool isBoss = false)
        {
            return _activePolicy.ComputeEndlessScaling(currentWave, in contract, isBoss);
        }
    }
}
