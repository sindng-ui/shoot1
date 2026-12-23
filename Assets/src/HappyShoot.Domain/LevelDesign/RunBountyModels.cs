namespace HappyShoot.Domain.LevelDesign
{
    public enum RunBountyMetric
    {
        ReflectProjectiles = 0,
        BarrelKills = 1,
        EliteKills = 2,
        TriggerFever = 3,
        CompleteCursedShrine = 4,
        DefeatTreasureGoblin = 5,
        ElementalReactions = 6,
        FieldObjectsActivated = 7,
        SurviveSeconds = 8,
        DefeatBoss = 9
    }

    public sealed class RunBountyInstance
    {
        public string Id { get; }
        public string Title { get; }
        public RunBountyMetric Metric { get; }
        public int TargetCount { get; }
        public int GoldReward { get; }
        public int GemReward { get; }
        public int CurrentCount { get; private set; }
        public bool IsCompleted => CurrentCount >= TargetCount;

        public RunBountyInstance(string id, string title, RunBountyMetric metric, int targetCount, int goldReward, int gemReward)
        {
            Id = id;
            Title = title;
            Metric = metric;
            TargetCount = targetCount;
            GoldReward = goldReward;
            GemReward = gemReward;
        }

        public bool AddProgress(int delta)
        {
            if (IsCompleted || delta <= 0) return false;
            CurrentCount += delta;
            if (CurrentCount >= TargetCount)
            {
                CurrentCount = TargetCount;
                return true;
            }
            return false;
        }

        public void SetProgress(int value)
        {
            if (IsCompleted) return;
            if (value >= TargetCount) CurrentCount = TargetCount;
            else if (value > CurrentCount) CurrentCount = value;
        }
    }
}
