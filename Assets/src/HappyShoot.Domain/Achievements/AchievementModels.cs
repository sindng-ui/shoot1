using HappyShoot.Domain.Events;

namespace HappyShoot.Domain.Achievements
{
    public enum AchievementCategory
    {
        Combat = 0,
        Synergy = 1,
        Campaign = 2,
        Endless = 3
    }

    public sealed class AchievementDefinition
    {
        public string Id { get; }
        public string Title { get; }
        public string Description { get; }
        public string IconKey { get; }
        public AchievementCategory Category { get; }
        public int TargetValue { get; }
        public int RewardGold { get; }
        public int RewardRuby { get; }
        public int RewardEmerald { get; }
        public int RewardAmethyst { get; }

        public AchievementDefinition(
            string id,
            string title,
            string description,
            string iconKey,
            AchievementCategory category,
            int targetValue,
            int rewardGold,
            int rewardRuby = 0,
            int rewardEmerald = 0,
            int rewardAmethyst = 0)
        {
            Id = id;
            Title = title;
            Description = description;
            IconKey = iconKey;
            Category = category;
            TargetValue = targetValue;
            RewardGold = rewardGold;
            RewardRuby = rewardRuby;
            RewardEmerald = rewardEmerald;
            RewardAmethyst = rewardAmethyst;
        }
    }

    public readonly struct AchievementProgressSnapshot
    {
        public readonly AchievementDefinition Definition;
        public readonly int CurrentValue;
        public readonly bool IsUnlocked;
        public readonly bool IsClaimed;

        public AchievementProgressSnapshot(AchievementDefinition def, int currentValue, bool isUnlocked, bool isClaimed)
        {
            Definition = def;
            CurrentValue = currentValue;
            IsUnlocked = isUnlocked;
            IsClaimed = isClaimed;
        }
    }

    public readonly struct AchievementUnlockedEvent : IDomainEvent
    {
        public readonly string AchievementId;
        public readonly string Title;
        public readonly string Description;
        public readonly string IconKey;
        public readonly int RewardGold;

        public AchievementUnlockedEvent(string id, string title, string description, string iconKey, int rewardGold)
        {
            AchievementId = id;
            Title = title;
            Description = description;
            IconKey = iconKey;
            RewardGold = rewardGold;
        }
    }
}
