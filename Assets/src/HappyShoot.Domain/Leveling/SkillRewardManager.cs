using System;
using System.Collections.Generic;
using System.Linq;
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
        ConsumableBonus
    }

    public class SkillRewardOption
    {
        public string Id { get; }
        public string Title { get; }
        public string Description { get; }
        public RewardCategory Category { get; }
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
            Action<PlayerEntity> passiveApplier = null)
        {
            Id = id;
            Title = title;
            Description = description;
            Category = category;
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

    /// <summary>
    /// Generates 3-4 random non-duplicate skill/passive/evolution upgrades on level up and applies selections.
    /// </summary>
    public class SkillRewardManager
    {
        private readonly Dictionary<string, (string title, string description, Func<ISkill> factory, CharacterClassType[] allowedClasses)> _allSkills
            = new Dictionary<string, (string, string, Func<ISkill>, CharacterClassType[])>();

        private readonly Dictionary<string, PassiveDefinition> _allPassives
            = new Dictionary<string, PassiveDefinition>();

        private readonly SkillEvolutionManager _evolutionManager;
        private readonly Random _random;
        private int _totalRollCount = 0;

        public IReadOnlyDictionary<string, (string title, string description, Func<ISkill> factory, CharacterClassType[] allowedClasses)> AllSkills => _allSkills;
        public IReadOnlyDictionary<string, PassiveDefinition> AllPassives => _allPassives;
        public SkillEvolutionManager EvolutionManager => _evolutionManager;
        public Action<ISkill, int> SkillLevelHook { get; set; }
        public Action<string, PassiveDefinition> OnPassiveApplied { get; set; }
        public Action<int> OnBonusGoldGranted { get; set; }
        public Action<float> OnPartyHealRequested { get; set; }
        public int MaxPassiveSlots { get; set; } = 6;

        public SkillRewardManager(SkillEvolutionManager evolutionManager = null, int? seed = null)
        {
            _evolutionManager = evolutionManager;
            _random = seed.HasValue ? new Random(seed.Value) : new Random();
        }

        public void RegisterSkill(string id, string title, string description, Func<ISkill> factory, CharacterClassType[] allowedClasses = null)
        {
            _allSkills[id] = (title, description, factory, allowedClasses);
        }

        public void RegisterPassive(
            string id,
            string title,
            string description,
            int maxLevel,
            Action<PlayerEntity, int> applyLevel,
            string[] synergySkillIds = null)
        {
            _allPassives[id] = new PassiveDefinition(id, title, description, maxLevel, applyLevel, synergySkillIds);
        }

        /// <summary>
        /// Grants or levels up a skill directly on the player entity (Used by Dev Mode / Debug tools).
        /// </summary>
        public bool GrantOrLevelUpSkillDirectly(PlayerEntity player, string skillId)
        {
            if (player == null || string.IsNullOrEmpty(skillId)) return false;

            var existing = player.GetSkill(skillId);
            if (existing != null)
            {
                if (!existing.IsMaxLevel)
                {
                    existing.LevelUp();
                    SkillLevelHook?.Invoke(existing, existing.Level);
                    return true;
                }
                return false;
            }

            if (_allSkills.TryGetValue(skillId, out var info) && info.factory != null)
            {
                var skill = info.factory.Invoke();
                SkillLevelHook?.Invoke(skill, 1);
                player.AddSkill(skill);
                return true;
            }

            // Check if it's an evolved skill
            if (_evolutionManager != null)
            {
                for (int i = 0; i < _evolutionManager.Recipes.Count; i++)
                {
                    var recipe = _evolutionManager.Recipes[i];
                    if (recipe.EvolvedSkillId == skillId && recipe.EvolvedSkillFactory != null)
                    {
                        var evolvedSkill = recipe.EvolvedSkillFactory.Invoke();
                        SkillLevelHook?.Invoke(evolvedSkill, 1);
                        player.AddSkill(evolvedSkill);
                        return true;
                    }
                }
            }

            return false;
        }

        /// <summary>
        /// Grants or upgrades a passive item directly on the player entity (Used by Dev Mode / Debug tools).
        /// </summary>
        public bool GrantOrUpgradePassiveDirectly(PlayerEntity player, string passiveId)
        {
            if (player == null || string.IsNullOrEmpty(passiveId)) return false;

            if (_allPassives.TryGetValue(passiveId, out var def))
            {
                int newLv = player.AddOrUpgradePassive(def.Id, def.MaxLevel);
                def.ApplyLevel(player, newLv);
                return true;
            }

            return false;
        }

        /// <summary>
        /// Rolls a list of reward options (usually 3) for the player upon leveling up.
        /// Evolutions are prioritized first if conditions are met.
        /// Enforces MaxPassiveSlots cap, applies 2.5x evolution-synergy weighting,
        /// supports excludeIds for gold rerolls, and provides max-build fallback bonuses.
        /// </summary>
        public List<SkillRewardOption> RollRewards(PlayerEntity player, int count = 3, ICollection<string> excludeIds = null)
        {
            if (player == null) throw new ArgumentNullException(nameof(player));
            _totalRollCount++;

            var result = new List<SkillRewardOption>();

            // 1. Check for ready Skill Evolutions (Top Priority)
            if (_evolutionManager != null)
            {
                var readyEvolutions = _evolutionManager.GetAvailableEvolutions(player);
                for (int i = 0; i < readyEvolutions.Count; i++)
                {
                    var evo = readyEvolutions[i];
                    result.Add(new SkillRewardOption(
                        id: evo.EvolvedSkillId,
                        title: $"[진화] {evo.EvolvedSkillName}",
                        description: $"{evo.BaseSkillId} + {evo.RequiredPassiveId} 합성! 궁극 무기로 진화합니다.",
                        category: RewardCategory.EvolveSkill,
                        currentLevel: 8,
                        nextLevel: 9,
                        evolutionRecipe: evo
                    ));
                }
            }

            if (result.Count >= count)
            {
                return result.Take(count).ToList();
            }

            var weightedPool = new List<(SkillRewardOption option, float weight)>();

            // 2. Evaluate active skills with Class Restrictions
            foreach (var kvp in _allSkills)
            {
                string skillId = kvp.Key;
                var info = kvp.Value;

                if (info.allowedClasses != null && info.allowedClasses.Length > 0)
                {
                    if (!info.allowedClasses.Contains(player.ClassType))
                    {
                        continue;
                    }
                }

                var existingSkill = player.Skills.FirstOrDefault(s => s.Id == skillId);
                if (existingSkill == null)
                {
                    if (_evolutionManager != null && _evolutionManager.IsBaseSkillEvolved(player, skillId))
                    {
                        continue;
                    }

                    weightedPool.Add((new SkillRewardOption(
                        id: skillId,
                        title: info.title,
                        description: info.description,
                        category: RewardCategory.NewActiveSkill,
                        currentLevel: 0,
                        nextLevel: 1,
                        skillFactory: info.factory
                    ), 1.3f));
                }
                else if (!existingSkill.IsMaxLevel)
                {
                    weightedPool.Add((new SkillRewardOption(
                        id: skillId,
                        title: $"{info.title} (Lv.{existingSkill.Level + 1})",
                        description: $"{info.title}의 위력과 성능을 Lv.{existingSkill.Level + 1}(으)로 강화합니다.",
                        category: RewardCategory.UpgradeActiveSkill,
                        currentLevel: existingSkill.Level,
                        nextLevel: existingSkill.Level + 1,
                        customApplier: p =>
                        {
                            existingSkill.LevelUp();
                            SkillLevelHook?.Invoke(existingSkill, existingSkill.Level);
                        }
                    ), 1.4f));
                }
            }

            // 3. Evaluate passives (enforce MaxPassiveSlots cap + 2.5x evolution synergy weighting)
            bool hasPassiveSlotRoom = player.PassiveLevels.Count < MaxPassiveSlots;
            foreach (var kvp in _allPassives)
            {
                string passiveId = kvp.Key;
                var def = kvp.Value;
                int currentLevel = player.GetPassiveLevel(passiveId);

                if (currentLevel == 0)
                {
                    if (!hasPassiveSlotRoom) continue;

                    bool isHighSynergy = HasHighLevelSynergySkill(player, def);
                    float weight = isHighSynergy ? 2.5f : 1.0f;
                    string desc = isHighSynergy ? $"[진화 재료] {def.Description}" : def.Description;

                    weightedPool.Add((new SkillRewardOption(
                        id: passiveId,
                        title: def.Title,
                        description: desc,
                        category: RewardCategory.NewPassive,
                        currentLevel: 0,
                        nextLevel: 1,
                        customApplier: p =>
                        {
                            int newLv = p.AddOrUpgradePassive(def.Id, def.MaxLevel);
                            def.ApplyLevel(p, newLv);
                            OnPassiveApplied?.Invoke(def.Id, def);
                        }
                    ), weight));
                }
                else if (currentLevel < def.MaxLevel)
                {
                    weightedPool.Add((new SkillRewardOption(
                        id: passiveId,
                        title: $"{def.Title} (Lv.{currentLevel + 1})",
                        description: $"{def.Description} (현재 효과 강화)",
                        category: RewardCategory.UpgradePassive,
                        currentLevel: currentLevel,
                        nextLevel: currentLevel + 1,
                        customApplier: p =>
                        {
                            int newLv = p.AddOrUpgradePassive(def.Id, def.MaxLevel);
                            def.ApplyLevel(p, newLv);
                            OnPassiveApplied?.Invoke(def.Id, def);
                        }
                    ), 1.15f));
                }
            }

            // Apply excludeIds preference for rerolls (only filter when enough alternatives exist)
            List<(SkillRewardOption option, float weight)> effectivePool = weightedPool;
            if (excludeIds != null && excludeIds.Count > 0)
            {
                var filtered = weightedPool.Where(e => !excludeIds.Contains(e.option.Id)).ToList();
                if (filtered.Count >= (count - result.Count))
                {
                    effectivePool = filtered;
                }
            }

            // 4. Guarantee at least 1 Active Skill in the first 3 rolls (or when player has few skills)
            bool isEarlyRoll = _totalRollCount <= 3 || player.Skills.Count <= 1;
            var activeEntries = effectivePool.Where(o => o.option.Category == RewardCategory.NewActiveSkill || o.option.Category == RewardCategory.UpgradeActiveSkill).ToList();

            if (isEarlyRoll && activeEntries.Count > 0 && !result.Any(r => r.Category == RewardCategory.NewActiveSkill || r.Category == RewardCategory.UpgradeActiveSkill))
            {
                int pickIdx = _random.Next(activeEntries.Count);
                var picked = activeEntries[pickIdx];
                result.Add(picked.option);
                effectivePool.Remove(picked);
            }

            // 5. Weighted random sampling without replacement
            while (result.Count < count && effectivePool.Count > 0)
            {
                int pickedIndex = PickWeightedIndex(effectivePool);
                result.Add(effectivePool[pickedIndex].option);
                effectivePool.RemoveAt(pickedIndex);
            }

            // 6. Max-build fallback bonuses when all skills & passives are maxed
            if (result.Count < count)
            {
                AppendFallbackBonuses(result, count);
            }

            return result;
        }

        private bool HasHighLevelSynergySkill(PlayerEntity player, PassiveDefinition def)
        {
            if (def.SynergySkillIds != null && def.SynergySkillIds.Length > 0)
            {
                for (int i = 0; i < def.SynergySkillIds.Length; i++)
                {
                    var s = player.GetSkill(def.SynergySkillIds[i]);
                    if (s != null && s.Level >= 3) return true;
                }
            }

            if (_evolutionManager != null)
            {
                for (int i = 0; i < _evolutionManager.Recipes.Count; i++)
                {
                    var r = _evolutionManager.Recipes[i];
                    if (r.RequiredPassiveId == def.Id)
                    {
                        var s = player.GetSkill(r.BaseSkillId);
                        if (s != null && s.Level >= 3) return true;
                    }
                }
            }

            return false;
        }

        private int PickWeightedIndex(List<(SkillRewardOption option, float weight)> entries)
        {
            float totalWeight = 0f;
            for (int i = 0; i < entries.Count; i++) totalWeight += Math.Max(0.01f, entries[i].weight);

            double roll = _random.NextDouble() * totalWeight;
            float acc = 0f;
            for (int i = 0; i < entries.Count; i++)
            {
                acc += Math.Max(0.01f, entries[i].weight);
                if (roll <= acc) return i;
            }
            return entries.Count - 1;
        }

        private void AppendFallbackBonuses(List<SkillRewardOption> result, int count)
        {
            SkillRewardOption[] fallbacks =
            {
                new SkillRewardOption(
                    "bonus_heal", "원정대 응급 회복", "모든 생존 원정대원의 체력을 30% 즉시 회복합니다.",
                    RewardCategory.ConsumableBonus, 0, 1,
                    customApplier: p =>
                    {
                        if (OnPartyHealRequested != null) OnPartyHealRequested.Invoke(0.30f);
                        else p.Heal(p.Stats.MaxHealth * 0.30f);
                    }),
                new SkillRewardOption(
                    "bonus_gold", "황금 보급 상자", "즉시 세션 골드 +120 G를 획득합니다.",
                    RewardCategory.ConsumableBonus, 0, 1,
                    customApplier: _ => OnBonusGoldGranted?.Invoke(120)),
                new SkillRewardOption(
                    "bonus_might", "한계 돌파", "현재 런의 공격력이 영구적으로 +3% 증가합니다.",
                    RewardCategory.ConsumableBonus, 0, 1,
                    customApplier: p =>
                    {
                        var s = p.Stats;
                        p.Stats = new CharacterStats(s.MaxHealth, s.HealthRegen, s.MoveSpeed, s.AttackPowerMultiplier + 0.03f,
                            s.Armor, s.CritChance, s.CritDamageMultiplier, s.CooldownReduction, s.AreaMultiplier,
                            s.ProjectileSpeedMultiplier, s.ExtraProjectiles, s.PickupRadius);
                    })
            };

            for (int i = 0; i < fallbacks.Length && result.Count < count; i++)
            {
                if (!result.Any(r => r.Id == fallbacks[i].Id))
                {
                    result.Add(fallbacks[i]);
                }
            }
        }

        /// <summary>
        /// Applies the selected reward to the player entity.
        /// </summary>
        public void ApplyReward(PlayerEntity player, SkillRewardOption selectedOption)
        {
            if (player == null || selectedOption == null) return;

            if (selectedOption.Category == RewardCategory.EvolveSkill && selectedOption.EvolutionRecipe != null)
            {
                if (_evolutionManager != null && _evolutionManager.EvolveSkill(player, selectedOption.EvolutionRecipe))
                {
                    var evolved = player.GetSkill(selectedOption.EvolutionRecipe.EvolvedSkillId);
                    if (evolved != null)
                    {
                        SkillLevelHook?.Invoke(evolved, evolved.Level);
                    }
                }
            }
            else if (selectedOption.Category == RewardCategory.NewActiveSkill && selectedOption.SkillFactory != null)
            {
                var skill = selectedOption.SkillFactory.Invoke();
                SkillLevelHook?.Invoke(skill, 1);
                player.AddSkill(skill);
            }
            else if (selectedOption.CustomApplier != null)
            {
                selectedOption.CustomApplier.Invoke(player);
            }

            player.NotifyLoadoutChanged();
        }
    }
}
