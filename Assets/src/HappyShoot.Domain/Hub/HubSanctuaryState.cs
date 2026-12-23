using System;
using HappyShoot.Domain.Spatial;

namespace HappyShoot.Domain.Hub
{
    public readonly struct HubBadgeSnapshot
    {
        public bool HasForgeAlert { get; }
        public bool HasShopAlert { get; }
        public bool HasConstellationUnlocked { get; }
        public int UnclaimedAchievements { get; }

        public HubBadgeSnapshot(
            bool hasForgeAlert,
            bool hasShopAlert,
            bool hasConstellationUnlocked,
            int unclaimedAchievements)
        {
            HasForgeAlert = hasForgeAlert;
            HasShopAlert = hasShopAlert;
            HasConstellationUnlocked = hasConstellationUnlocked;
            UnclaimedAchievements = unclaimedAchievements > 0 ? unclaimedAchievements : 0;
        }
    }

    /// <summary>
    /// Pure C# zero-GC state coordinator for the Playable Hub Sanctuary.
    /// Handles proximity facility lookup, unlock/badge resolution, and a 10-second rolling DPS ring buffer.
    /// </summary>
    public sealed class HubSanctuaryState
    {
        private const int DpsBucketCount = 20;
        private const float BucketDurationSeconds = 0.5f;
        private const float WindowDurationSeconds = DpsBucketCount * BucketDurationSeconds;

        private readonly float[] _bucketDamage = new float[DpsBucketCount];
        private readonly int[] _bucketStepId = new int[DpsBucketCount];

        public HubFacilityRegistry Registry { get; }
        public HubWalkableRegion WalkableRegion { get; }
        public float TotalTrainingDamage { get; private set; }

        public HubSanctuaryState(HubFacilityRegistry registry = null, HubWalkableRegion walkableRegion = null)
        {
            Registry = registry ?? HubFacilityRegistry.CreateDefaultWorldTreeSanctuary();
            WalkableRegion = walkableRegion ?? HubWalkableRegion.CreateDefaultWorldTreeSanctuary();
            ResetTrainingDps();
        }

        /// <summary>
        /// Zero-GC linear search for the nearest interactive facility within its interact radius.
        /// </summary>
        public HubFacilityDefinition FindNearestInteractable(Vector2D playerPos)
        {
            var facilities = Registry.Facilities;
            HubFacilityDefinition nearest = null;
            float bestDistSq = float.MaxValue;

            for (int i = 0; i < facilities.Count; i++)
            {
                var def = facilities[i];
                float dx = playerPos.X - def.Position.X;
                float dy = playerPos.Y - def.Position.Y;
                float distSq = dx * dx + dy * dy;
                float maxR = def.InteractRadius;
                if (distSq <= maxR * maxR && distSq < bestDistSq)
                {
                    bestDistSq = distSq;
                    nearest = def;
                }
            }

            return nearest;
        }

        public bool IsFacilityUnlocked(HubFacilityDefinition def, bool isConstellationUnlocked)
        {
            if (def == null) return false;
            if (def.RequiresBoss3Clear) return isConstellationUnlocked;
            return true;
        }

        public bool HasFacilityAlert(HubFacilityDefinition def, in HubBadgeSnapshot badges)
        {
            if (def == null) return false;
            switch (def.Type)
            {
                case HubFacilityType.MagicForge:
                    return badges.HasForgeAlert;
                case HubFacilityType.ExpeditionShop:
                    return badges.HasShopAlert;
                case HubFacilityType.TrophyBoard:
                    return badges.UnclaimedAchievements > 0;
                default:
                    return false;
            }
        }

        public void RecordTrainingDamage(float damage, float currentTime)
        {
            if (damage <= 0f || float.IsNaN(damage) || float.IsInfinity(damage)) return;
            if (currentTime < 0f) currentTime = 0f;

            TotalTrainingDamage += damage;
            int stepId = (int)(currentTime / BucketDurationSeconds);
            int idx = stepId % DpsBucketCount;
            if (_bucketStepId[idx] != stepId)
            {
                _bucketStepId[idx] = stepId;
                _bucketDamage[idx] = 0f;
            }
            _bucketDamage[idx] += damage;
        }

        public float GetRollingDps(float currentTime)
        {
            if (currentTime < 0f) currentTime = 0f;
            int currentStep = (int)(currentTime / BucketDurationSeconds);
            int minValidStep = currentStep - (DpsBucketCount - 1);

            float sum = 0f;
            int oldestActiveStep = currentStep;
            bool hasAny = false;

            for (int i = 0; i < DpsBucketCount; i++)
            {
                int sid = _bucketStepId[i];
                if (sid >= minValidStep && sid <= currentStep && _bucketDamage[i] > 0f)
                {
                    sum += _bucketDamage[i];
                    if (sid < oldestActiveStep) oldestActiveStep = sid;
                    hasAny = true;
                }
            }

            if (!hasAny) return 0f;
            float elapsedWindow = Math.Clamp((currentStep - oldestActiveStep + 1) * BucketDurationSeconds, 1.0f, WindowDurationSeconds);
            return sum / elapsedWindow;
        }

        public void ResetTrainingDps()
        {
            TotalTrainingDamage = 0f;
            for (int i = 0; i < DpsBucketCount; i++)
            {
                _bucketDamage[i] = 0f;
                _bucketStepId[i] = -1;
            }
        }
    }
}
