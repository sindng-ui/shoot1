using System;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Skills;
using HappyShoot.Domain.Skills.Evolution;

namespace HappyShoot.Domain.Leveling
{
    public enum RewardCategory
    {
        NewActiveSkill,
        UpgradeActiveSkill,
        NewPassive,
        UpgradePassive,
        EvolveSkill,
        ConsumableBonus,
        Relic
    }

    public enum RewardRarity
    {
        Common = 0,
        Rare = 1,
        Epic = 2,
        Legendary = 3
    }

    public class SkillRewardOption
    {
        public string Id { get; }
        public string Title { get; }
        public string Description { get; }
        public RewardCategory Category { get; }
        public RewardRarity Rarity { get; }
        public int LevelGain { get; }
        public int CurrentLevel { get; }
        public int NextLevel { get; }
        public Func<ISkill> SkillFactory { get; }
        public Action<PlayerEntity> CustomApplier { get; }
        public SkillEvolutionRecipe EvolutionRecipe { get; }

        public SkillRewardOption(
            string id,
            string title,
            string description,
            RewardCategory category,
            int currentLevel,
            int nextLevel,
            Func<ISkill> skillFactory = null,
            Action<PlayerEntity> customApplier = null,
            SkillEvolutionRecipe evolutionRecipe = null,
            Action<PlayerEntity> passiveApplier = null,
            RewardRarity rarity = RewardRarity.Common,
            int levelGain = 1)
        {
            Id = id;
            Title = title;
            Description = description;
            Category = category;
            Rarity = rarity;
            LevelGain = Math.Max(1, levelGain);
            CurrentLevel = currentLevel;
            NextLevel = nextLevel;
            SkillFactory = skillFactory;
            CustomApplier = customApplier ?? passiveApplier;
            EvolutionRecipe = evolutionRecipe;
        }
    }

    public class PassiveDefinition
    {
        public string Id { get; }
        public string Title { get; }
        public string Description { get; }
        public int MaxLevel { get; }
        public Action<PlayerEntity, int> ApplyLevel { get; }
        public string[] SynergySkillIds { get; }

        public PassiveDefinition(
            string id,
            string title,
            string description,
            int maxLevel,
            Action<PlayerEntity, int> applyLevel,
            string[] synergySkillIds = null)
        {
            Id = id;
            Title = title;
            Description = description;
            MaxLevel = maxLevel;
            ApplyLevel = applyLevel;
            SynergySkillIds = synergySkillIds ?? Array.Empty<string>();
        }
    }
}
