using UnityEngine;
using HappyShoot.Domain.Common;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.LevelDesign;
using HappyShoot.Domain.Leveling;
using HappyShoot.Domain.Waves;
using HappyShoot.View.Config;

namespace HappyShoot.View.Monsters
{
    /// <summary>
    /// Thin View adapter bridging Unity SkillConfigRepository and LevelSystem to Pure C# Domain
    /// DifficultyCurveResolver (SSOT) across Act 1~4 and Endless Survival.
    /// Extracted from MonsterSpawnerView to keep classes focused and under 500 lines.
    /// </summary>
    public static class MonsterScalingCalculator
    {
        private static AscensionContract _activeContract = AscensionContract.ForTier(0);

        public static AscensionContract ActiveContract => _activeContract;
        public static float AscensionHpMultiplier { get; set; } = 1.0f;
        public static float AscensionDamageMultiplier { get; set; } = 1.0f;
        public static float AscensionSpeedMultiplier { get; set; } = 1.0f;
        public static float ExternalSpawnRateMultiplier { get; set; } = 1.0f;

        public static void ApplyAscensionContract(AscensionContract contract)
        {
            _activeContract = contract;
            AscensionHpMultiplier = contract.MonsterHpMult;
            AscensionDamageMultiplier = contract.MonsterDamageMult;
            AscensionSpeedMultiplier = contract.MonsterSpeedMult;
        }

        public static void ResetModifiers()
        {
            _activeContract = AscensionContract.ForTier(0);
            AscensionHpMultiplier = 1.0f;
            AscensionDamageMultiplier = 1.0f;
            AscensionSpeedMultiplier = 1.0f;
            ExternalSpawnRateMultiplier = 1.0f;
        }

        private static AscensionContract BuildEffectiveContract()
        {
            return new AscensionContract(
                _activeContract.Tier,
                Mathf.Max(1.0f, AscensionHpMultiplier),
                Mathf.Max(1.0f, AscensionDamageMultiplier),
                Mathf.Max(1.0f, AscensionSpeedMultiplier),
                _activeContract.EliteAffixRateMult,
                _activeContract.EnemyProjectileSpeedMult,
                _activeContract.GoldRewardMult,
                _activeContract.GemDropBonusChance);
        }

        public static DifficultyScalingSnapshot GetCampaignScaling(
            GameAct act,
            LevelSystem levelSystem,
            float elapsedSeconds = 0f,
            bool isBoss = false)
        {
            var expCfg = SkillConfigRepository.Instance?.GetConfig()?.Exp;
            float ratio = expCfg != null ? expCfg.MobHpScalingRatio : 0.14f;
            float maxCap = (expCfg != null && expCfg.MobHpMaxCapMultiplier > 1.0f) ? expCfg.MobHpMaxCapMultiplier : 6.0f;
            int lv = levelSystem != null ? levelSystem.Level : DifficultyCurveResolver.GetActProfile(act).BaselineLevel;
            if (expCfg != null && !expCfg.EnableLevelExpScaling)
            {
                lv = DifficultyCurveResolver.GetActProfile(act).BaselineLevel;
            }

            AscensionContract contract = BuildEffectiveContract();
            return DifficultyCurveResolver.ComputeCampaignScaling(
                act, elapsedSeconds, lv, in contract, ratio, maxCap, isBoss);
        }

        public static DifficultyScalingSnapshot GetEndlessScaling(int currentWave, bool isBoss = false)
        {
            AscensionContract contract = BuildEffectiveContract();
            return DifficultyCurveResolver.ComputeEndlessScaling(currentWave, in contract, isBoss);
        }
        public static float GetBiasedSpawnAngle(Vector2 moveDir, IRandomSource rng = null)
        {
            if (moveDir.sqrMagnitude < 0.01f)
            {
                return rng != null ? rng.NextRange(0f, Mathf.PI * 2f) : Random.Range(0f, Mathf.PI * 2f);
            }

            float moveAngle = Mathf.Atan2(moveDir.y, moveDir.x);
            float roll = rng != null ? rng.NextFloat() : Random.value;
            if (roll < 0.10f)
            {
                float offsetDeg = rng != null ? rng.NextRange(-60f, 60f) : Random.Range(-60f, 60f);
                return moveAngle + offsetDeg * Mathf.Deg2Rad;
            }
            float rearDeg = rng != null ? rng.NextRange(60f, 300f) : Random.Range(60f, 300f);
            return moveAngle + rearDeg * Mathf.Deg2Rad;
        }

        public static float GetExpGrowthScale(LevelSystem levelSystem)
        {
            var expCfg = SkillConfigRepository.Instance.GetConfig()?.Exp;
            if (expCfg == null || !expCfg.EnableLevelExpScaling || levelSystem == null) return 1.0f;

            int currentLevel = levelSystem.Level;
            if (currentLevel <= 1) return 1.0f;

            int baseExp = levelSystem.CalculateRequiredExp(1);
            int currentReqExp = levelSystem.CalculateRequiredExp(currentLevel);
            if (baseExp <= 0) return 1.0f;

            float expIncrease = Mathf.Max(0f, ((float)currentReqExp / baseExp) - 1.0f);
            return Mathf.Max(1.0f, 1.0f + (expIncrease * expCfg.MobScalingRatio));
        }

        public static float GetExpGrowthHpScale(LevelSystem levelSystem, float elapsedSeconds = 0f)
        {
            var expCfg = SkillConfigRepository.Instance.GetConfig()?.Exp;
            float ratio = expCfg != null ? expCfg.MobHpScalingRatio : 0.14f;
            float maxCap = (expCfg != null && expCfg.MobHpMaxCapMultiplier > 1.0f) ? expCfg.MobHpMaxCapMultiplier : 6.0f;
            int lv = levelSystem != null ? levelSystem.Level : 1;
            if (expCfg != null && !expCfg.EnableLevelExpScaling) lv = 1;

            return Domain.LevelDesign.WavePacingDirector.ComputeEffectiveMobHpScale(
                elapsedSeconds, lv, AscensionHpMultiplier, ratio, maxCap);
        }

        public static float GetSpawnInterval(float time, Act1WaveDirector waveDirector, LevelSystem levelSystem)
        {
            bool isPostBoss1 = waveDirector != null && waveDirector.Boss1Defeated;
            float baseInterval = waveDirector != null ? waveDirector.GetBaseSpawnInterval(time) : 0.8f;

            float maxSpeedMult = isPostBoss1 ? 2.4f : 4.0f;
            float minInterval = isPostBoss1 ? 0.10f : 0.03f;
            float speedMult = Mathf.Clamp(Mathf.Sqrt(GetExpGrowthScale(levelSystem)) * Mathf.Clamp(ExternalSpawnRateMultiplier, 0.25f, 3.0f), 0.25f, maxSpeedMult);
            return Mathf.Max(minInterval, baseInterval / speedMult);
        }

        public static int GetMaxMonsters(float time, Act1WaveDirector waveDirector, LevelSystem levelSystem, int maxPoolCapacity, bool hasActiveBoss = false)
        {
            int baseMax = waveDirector != null
                ? waveDirector.GetBaseMaxMonsters(time, hasActiveBoss, out bool isPostBoss1)
                : GetFallbackPhase1Max(time, out isPostBoss1);

            if (isPostBoss1)
            {
                if (hasActiveBoss) return Mathf.Min(baseMax, maxPoolCapacity);
                int postBossCap = Mathf.Min(210, maxPoolCapacity);
                int scaledPost = Mathf.RoundToInt(baseMax * Mathf.Sqrt(GetExpGrowthScale(levelSystem)));
                return Mathf.Clamp(scaledPost, baseMax, postBossCap);
            }

            var expCfg = SkillConfigRepository.Instance.GetConfig()?.Exp;
            int capLimit = Mathf.Clamp(expCfg != null ? expCfg.MaxMonsterCapLimit : maxPoolCapacity, 100, maxPoolCapacity);
            int scaledMax = Mathf.RoundToInt(baseMax * GetExpGrowthScale(levelSystem));
            return Mathf.Clamp(scaledMax, baseMax, capLimit);
        }

        private static int GetFallbackPhase1Max(float time, out bool isPostBoss1)
        {
            isPostBoss1 = false;
            if (time < 55f) return 250;
            if (time < 70f) return 180;
            if (time < 175f) return 400;
            return 500;
        }
    }
}
