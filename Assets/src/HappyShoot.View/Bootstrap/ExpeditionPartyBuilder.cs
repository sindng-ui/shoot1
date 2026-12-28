using System.Collections.Generic;
using HappyShoot.Domain.Codex;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.Forge;
using HappyShoot.Domain.Meta;
using HappyShoot.Domain.Progression;
using HappyShoot.Domain.Spatial;
using HappyShoot.View.Config;
using HappyShoot.View.UI;

namespace HappyShoot.View.Bootstrap
{
    /// <summary>
    /// Builds the 3-hero ExpeditionParty (Wizard, Warrior, Ranger) at run start,
    /// applying shared MetaShop upgrades, per-class SkillTree stats & elemental flags,
    /// live sandbox config, and inscribed runes to each hero entity.
    /// Extracted to keep GameBootstrap cleanly modular and under 600 lines.
    /// </summary>
    public static class ExpeditionPartyBuilder
    {
        public static ExpeditionParty BuildParty(
            Vector2D startPos,
            EventBus eventBus,
            SkillTreeManager skillTreeManager,
            MetaShopManager metaShopManager,
            RuneManager runeManager,
            CharacterClassType startingLeader,
            string wizardStartSkillId,
            bool unlockAllForAct2 = false,
            string leaderStartSkillId = null,
            CodexMilestoneBonuses? codexBonuses = null)
        {
            var defs = HeroClassCatalog.AllDefinitions;
            var slots = new List<PartyMemberSlot>(defs.Count);

            for (int i = 0; i < defs.Count; i++)
            {
                HeroClassDefinition def = defs[i];
                string startSkillId = null;
                if (def.ClassType == startingLeader && HeroClassCatalog.IsValidStartSkillForClass(def.ClassType, leaderStartSkillId))
                {
                    startSkillId = leaderStartSkillId;
                }
                else if (def.ClassType == CharacterClassType.Wizard)
                {
                    startSkillId = wizardStartSkillId;
                }
                var hero = CreateConfiguredHero(i + 1, def.ClassType, startPos, eventBus, skillTreeManager, metaShopManager, runeManager, startSkillId, codexBonuses);

                bool unlocked = def.UnlockedByDefault || unlockAllForAct2;
                if (!unlocked && skillTreeManager != null)
                {
                    if (def.ClassType == CharacterClassType.Warrior) unlocked = skillTreeManager.IsWarriorUnlocked;
                    else if (def.ClassType == CharacterClassType.Ranger) unlocked = skillTreeManager.IsRangerUnlocked;
                }

                slots.Add(new PartyMemberSlot(def.ClassType, hero, unlocked, slotIndex: i));
            }

            return new ExpeditionParty(slots, startingLeader: startingLeader, eventBus: eventBus);
        }

        private static PlayerEntity CreateConfiguredHero(
            int id,
            CharacterClassType classType,
            Vector2D startPos,
            EventBus eventBus,
            SkillTreeManager skillTreeManager,
            MetaShopManager metaShopManager,
            RuneManager runeManager,
            string startSkillId,
            CodexMilestoneBonuses? codexBonuses = null)
        {
            var hero = PlayerClassFactory.CreatePlayer(id, classType, startPos, eventBus, startSkillId);

            // 1. Shared Expedition MetaShop Upgrades (8 universal stats)
            if (metaShopManager != null)
            {
                hero.Stats = MetaUpgradeApplier.ApplyUpgrades(hero.Stats, metaShopManager.SaveData);
            }

            // 2. Class-Specific Constellation Skill Tree Stats & Elemental Awakening Flags
            if (skillTreeManager != null)
            {
                hero.Stats = SkillTreeApplier.ApplyStats(hero.Stats, skillTreeManager, classType);
                hero.ProgressionFlags = SkillTreeApplier.BuildFlags(skillTreeManager, classType);
            }

            // 3. Apply Codex Bestiary Milestone permanent expedition bonuses (capped)
            if (codexBonuses.HasValue && (codexBonuses.Value.MaxHealthBonusRatio > 0f || codexBonuses.Value.AttackPowerBonusRatio > 0f))
            {
                var s = hero.Stats;
                var b = codexBonuses.Value;
                hero.Stats = new CharacterStats(
                    s.MaxHealth * (1f + b.MaxHealthBonusRatio), s.HealthRegen, s.MoveSpeed,
                    s.AttackPowerMultiplier * (1f + b.AttackPowerBonusRatio),
                    s.Armor, s.CritChance, s.CritDamageMultiplier, s.CooldownReduction,
                    s.AreaMultiplier, s.ProjectileSpeedMultiplier, s.ExtraProjectiles, s.PickupRadius);
            }

            // 4. Apply custom sandbox crit/stat tuning if configured
            var config = SkillConfigRepository.Instance.GetConfig();
            if (config?.CritStat != null && config.CritStat.IsCustom)
            {
                var s = hero.Stats;
                var c = config.CritStat;
                hero.Stats = new CharacterStats(
                    s.MaxHealth, s.HealthRegen, c.MoveSpeed, c.AttackPowerMultiplier,
                    c.Armor, c.CritChance, c.CritDamageMultiplier, c.CooldownReduction,
                    s.AreaMultiplier, s.ProjectileSpeedMultiplier, s.ExtraProjectiles, s.PickupRadius);
            }

            // Ensure CurrentHealth reflects augmented MaxHealth at run start
            hero.Heal(hero.Stats.MaxHealth);

            // 4. Sync starting weapon config & inscribed rune
            foreach (var skill in hero.Skills)
            {
                SkillLiveApplier.ApplyLive(hero, skill.Id, config, false);
                SkillConfigRepository.Instance.ApplyConfigToSkillLevel(skill, skill.Level);
                SkillRegistryHelper.ApplyRuneToSkill(skill, runeManager);
            }

            return hero;
        }
    }
}
