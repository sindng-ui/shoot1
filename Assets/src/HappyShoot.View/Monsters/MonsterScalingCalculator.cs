using UnityEngine;
using HappyShoot.Domain.Leveling;
using HappyShoot.View.Config;

namespace HappyShoot.View.Monsters
{
    /// <summary>
    /// Computes EXP-proportional monster count scaling, square-root soft-capped HP scaling,
    /// wave spawn intervals, and directional rear-biased spawn angles.
    /// Extracted from MonsterSpawnerView to keep classes focused and under 500 lines.
    /// </summary>
    public static class MonsterScalingCalculator
    {
        public static float AscensionHpMultiplier { get; set; } = 1.0f;
        public static float AscensionDamageMultiplier { get; set; } = 1.0f;
        public static float AscensionSpeedMultiplier { get; set; } = 1.0f;
        public static float ExternalSpawnRateMultiplier { get; set; } = 1.0f;

        public static void ApplyAscensionContract(Domain.LevelDesign.AscensionContract contract)
        {
            AscensionHpMultiplier = contract.MonsterHpMult;
            AscensionDamageMultiplier = contract.MonsterDamageMult;
            AscensionSpeedMultiplier = contract.MonsterSpeedMult;
        }

        public static void ResetModifiers()
        {
            AscensionHpMultiplier = 1.0f;
            AscensionDamageMultiplier = 1.0f;
            AscensionSpeedMultiplier = 1.0f;
            ExternalSpawnRateMultiplier = 1.0f;
        }
        public static float GetBiasedSpawnAngle(Vector2 moveDir)
        {
            if (moveDir.sqrMagnitude < 0.01f) return Random.Range(0f, Mathf.PI * 2f);

            float moveAngle = Mathf.Atan2(moveDir.y, moveDir.x);
            if (Random.value < 0.10f)
            {
                return moveAngle + Random.Range(-60f, 60f) * Mathf.Deg2Rad;
            }
            return moveAngle + Random.Range(60f, 300f) * Mathf.Deg2Rad;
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

        public static float GetSpawnInterval(float time, WavePhaseController phaseCtrl, LevelSystem levelSystem)
        {
            float baseInterval;
            bool isPostBoss1 = phaseCtrl.Boss1Defeated;
            if (isPostBoss1)
            {
                switch (phaseCtrl.CurrentPhase)
                {
                    case WavePhaseController.Phase.Phase2Wave1: baseInterval = 0.42f; break;
                    case WavePhaseController.Phase.Phase2Wave2: baseInterval = 0.34f; break;
                    case WavePhaseController.Phase.Phase2Wave3: baseInterval = 0.28f; break;
                    case WavePhaseController.Phase.Boss2Spawned:
                    case WavePhaseController.Phase.Boss3Spawned: baseInterval = 0.55f; break;
                    default: baseInterval = 0.26f; break;
                }
            }
            else
            {
                if (time < 55f) baseInterval = Mathf.Max(0.12f, 0.8f * Mathf.Pow(0.965f, time));
                else if (time < 70f) baseInterval = 0.55f;
                else if (time < 175f) baseInterval = Mathf.Max(0.08f, 0.55f * Mathf.Pow(0.975f, time - 70f));
                else baseInterval = 0.05f;
            }

            float maxSpeedMult = isPostBoss1 ? 2.4f : 4.0f;
            float minInterval = isPostBoss1 ? 0.10f : 0.03f;
            float speedMult = Mathf.Clamp(Mathf.Sqrt(GetExpGrowthScale(levelSystem)) * Mathf.Clamp(ExternalSpawnRateMultiplier, 0.25f, 3.0f), 0.25f, maxSpeedMult);
            return Mathf.Max(minInterval, baseInterval / speedMult);
        }

        public static int GetMaxMonsters(float time, WavePhaseController phaseCtrl, LevelSystem levelSystem, int maxPoolCapacity, bool hasActiveBoss = false)
        {
            if (phaseCtrl.Boss1Defeated)
            {
                if (hasActiveBoss) return Mathf.Min(75, maxPoolCapacity);
                int postBossBase = 155;
                int postBossCap = Mathf.Min(210, maxPoolCapacity);
                int scaledPost = Mathf.RoundToInt(postBossBase * Mathf.Sqrt(GetExpGrowthScale(levelSystem)));
                return Mathf.Clamp(scaledPost, postBossBase, postBossCap);
            }

            int baseMax;
            if (time < 55f) baseMax = 250;
            else if (time < 70f) baseMax = 180;
            else if (time < 175f) baseMax = 400;
            else baseMax = 500;

            var expCfg = SkillConfigRepository.Instance.GetConfig()?.Exp;
            int capLimit = Mathf.Clamp(expCfg != null ? expCfg.MaxMonsterCapLimit : maxPoolCapacity, 100, maxPoolCapacity);
            int scaledMax = Mathf.RoundToInt(baseMax * GetExpGrowthScale(levelSystem));
            return Mathf.Clamp(scaledMax, baseMax, capLimit);
        }
    }
}
