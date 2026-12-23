using System;
using System.Collections.Generic;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.LevelDesign;
using HappyShoot.Domain.Skills;

namespace HappyShoot.Domain.Leveling
{
    /// <summary>
    /// Phase 10B Rarity Power Spikes (Common / Rare / Epic +2Lv / Legendary + Relic offers)
    /// and Evolution Level Gate extracted into a partial file to keep SkillRewardManager <= 500 lines.
    /// </summary>
    public partial class SkillRewardManager
    {
        public int MinEvolutionPlayerLevel { get; set; } = 0;
        public RelicManager ActiveRelicManager { get; set; }
        public FeverGaugeSystem ActiveFeverSystem { get; set; }
        public bool EnableRaritySpikes { get; set; } = false;

        private int _rollsSinceLastEpicOrHigher;

        public void ResetPityCounter()
        {
            _rollsSinceLastEpicOrHigher = 0;
        }

        private void ApplyRaritySpikesAndRelicOffer(
            PlayerEntity player,
            List<SkillRewardOption> options,
            bool isChestRoll,
            float rarityLuckBonus)
        {
            if (!EnableRaritySpikes || options == null || options.Count == 0) return;

            bool pityGuaranteed = _rollsSinceLastEpicOrHigher >= 5;
            bool rolledHighRarity = false;

            for (int i = 0; i < options.Count; i++)
            {
                var opt = options[i];
                if (opt.Category == RewardCategory.EvolveSkill || opt.Category == RewardCategory.Relic || opt.Category == RewardCategory.ConsumableBonus)
                {
                    if (opt.Rarity >= RewardRarity.Epic) rolledHighRarity = true;
                    continue;
                }

                bool forceSpike = pityGuaranteed && i == 0;
                RewardRarity rarity = RollCardRarity(isChestRoll, rarityLuckBonus, forceSpike);
                if (rarity >= RewardRarity.Epic) rolledHighRarity = true;

                if (rarity == RewardRarity.Common) continue;

                // Offer an Ancient Relic on Legendary roll (or chest roll) if a free slot & unlocked relic exist
                if (rarity == RewardRarity.Legendary && ActiveRelicManager != null && ActiveRelicManager.HasFreeSlot)
                {
                    var relic = ActiveRelicManager.RollAvailableRelic();
                    if (relic != null && !ContainsId(options, relic.Id))
                    {
                        options[i] = CreateRelicRewardOption(relic);
                        continue;
                    }
                }

                options[i] = UpgradeOptionWithRarity(player, opt, rarity);
            }

            _rollsSinceLastEpicOrHigher = rolledHighRarity ? 0 : (_rollsSinceLastEpicOrHigher + 1);
        }

        private RewardRarity RollCardRarity(bool isChestRoll, float luckBonus, bool forceSpike)
        {
            if (forceSpike)
            {
                return _random.Next(100) < 35 ? RewardRarity.Legendary : RewardRarity.Epic;
            }

            float luck = Math.Clamp(luckBonus + (isChestRoll ? 0.12f : 0f), 0f, 0.45f);
            double roll = _random.NextDouble();
            double legChance = 0.04 + luck * 0.35;
            double epicChance = 0.11 + luck * 0.45;
            double rareChance = 0.25 + luck * 0.20;

            if (roll < legChance) return RewardRarity.Legendary;
            if (roll < legChance + epicChance) return RewardRarity.Epic;
            if (roll < legChance + epicChance + rareChance) return RewardRarity.Rare;
            return RewardRarity.Common;
        }

        private SkillRewardOption CreateRelicRewardOption(RelicDefinition relic)
        {
            return new SkillRewardOption(
                id: relic.Id,
                title: $"[고대 성물] {relic.DisplayName}",
                description: relic.Description,
                category: RewardCategory.Relic,
                currentLevel: 0,
                nextLevel: 1,
                customApplier: p => ActiveRelicManager?.TryEquipRelic(relic.Id, p, ActiveFeverSystem),
                rarity: RewardRarity.Legendary,
                levelGain: 1);
        }

        private SkillRewardOption UpgradeOptionWithRarity(PlayerEntity player, SkillRewardOption opt, RewardRarity rarity)
        {
            int bonusGold = rarity == RewardRarity.Legendary ? 100 : (rarity == RewardRarity.Epic ? 50 : 25);
            float healRatio = rarity == RewardRarity.Legendary ? 0.15f : 0f;
            bool doubleLevel = rarity >= RewardRarity.Epic &&
                               (opt.Category == RewardCategory.UpgradeActiveSkill || opt.Category == RewardCategory.UpgradePassive);

            string rarityTag = rarity == RewardRarity.Legendary ? "[전설]" : (rarity == RewardRarity.Epic ? "[영웅]" : "[희귀]");
            string extraNote = doubleLevel
                ? $" (+2Lv 스파이크 · +{bonusGold}G{(healRatio > 0f ? " · HP 15%" : string.Empty)})"
                : $" (보너스 +{bonusGold}G{(healRatio > 0f ? " · HP 15%" : string.Empty)})";

            Action<PlayerEntity> baseApplier = opt.CustomApplier;
            Func<ISkill> skillFactory = opt.SkillFactory;

            Action<PlayerEntity> enhancedApplier = p =>
            {
                if (opt.Category == RewardCategory.NewActiveSkill && skillFactory != null)
                {
                    var skill = skillFactory.Invoke();
                    SkillLevelHook?.Invoke(skill, 1);
                    p.AddSkill(skill);
                    if (rarity >= RewardRarity.Epic && !skill.IsMaxLevel)
                    {
                        skill.LevelUp();
                        SkillLevelHook?.Invoke(skill, skill.Level);
                    }
                }
                else
                {
                    baseApplier?.Invoke(p);
                    if (doubleLevel) baseApplier?.Invoke(p);
                }

                if (bonusGold > 0) OnBonusGoldGranted?.Invoke(bonusGold);
                if (healRatio > 0f)
                {
                    if (OnPartyHealRequested != null) OnPartyHealRequested.Invoke(healRatio);
                    else p.Heal(p.Stats.MaxHealth * healRatio);
                }
            };

            return new SkillRewardOption(
                id: opt.Id,
                title: $"{rarityTag} {opt.Title}",
                description: opt.Description + extraNote,
                category: opt.Category,
                currentLevel: opt.CurrentLevel,
                nextLevel: opt.NextLevel + (doubleLevel ? 1 : 0),
                skillFactory: opt.SkillFactory,
                customApplier: enhancedApplier,
                evolutionRecipe: opt.EvolutionRecipe,
                rarity: rarity,
                levelGain: doubleLevel ? 2 : 1);
        }

        private static bool ContainsId(List<SkillRewardOption> list, string id)
        {
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i].Id == id) return true;
            }
            return false;
        }
    }
}
