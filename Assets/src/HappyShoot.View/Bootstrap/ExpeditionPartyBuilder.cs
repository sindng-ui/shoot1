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
            bool unlockAllForAct2 = false)
        {
            var wizard = CreateConfiguredHero(1, CharacterClassType.Wizard, startPos, eventBus, skillTreeManager, metaShopManager, runeManager, wizardStartSkillId);
            var warrior = CreateConfiguredHero(2, CharacterClassType.Warrior, startPos, eventBus, skillTreeManager, metaShopManager, runeManager, null);
            var ranger = CreateConfiguredHero(3, CharacterClassType.Ranger, startPos, eventBus, skillTreeManager, metaShopManager, runeManager, null);

            bool warriorUnlocked = unlockAllForAct2 || (skillTreeManager != null && skillTreeManager.IsWarriorUnlocked);
            bool rangerUnlocked = unlockAllForAct2 || (skillTreeManager != null && skillTreeManager.IsRangerUnlocked);

            return new ExpeditionParty(
                wizard, warrior, ranger,
                warriorUnlocked: warriorUnlocked,
                rangerUnlocked: rangerUnlocked,
                startingLeader: startingLeader,
                eventBus: eventBus);
        }

        private static PlayerEntity CreateConfiguredHero(
            int id,
            CharacterClassType classType,
            Vector2D startPos,
            EventBus eventBus,
            SkillTreeManager skillTreeManager,
            MetaShopManager metaShopManager,
            RuneManager runeManager,
            string startSkillId)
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

            // 3. Apply custom sandbox crit/stat tuning if configured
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
