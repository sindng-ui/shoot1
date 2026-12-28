using HappyShoot.Domain.Events;
using HappyShoot.Domain.Skills;
using HappyShoot.Domain.Spatial;

namespace HappyShoot.Domain.Entities
{
    public enum CharacterClassType
    {
        Warrior,
        Ranger,
        Wizard
    }

    /// <summary>
    /// Data-driven factory that produces pre-configured PlayerEntity instances via HeroClassCatalog (O(1), 0-GC lookup).
    /// </summary>
    public static class PlayerClassFactory
    {
        public static PlayerEntity CreatePlayer(
            int id,
            CharacterClassType classType,
            Vector2D startPosition,
            EventBus eventBus = null,
            string startSkillId = null)
        {
            HeroClassDefinition def = HeroClassCatalog.Get(classType);
            ISkill startingSkill = def.CreateStartingSkill(startSkillId);

            var player = new PlayerEntity(id, def.BaseStats, startPosition, eventBus);
            player.ClassType = classType;
            player.HitInvincibilityDuration = def.HitInvincibilityDuration;
            player.AddSkill(startingSkill);
            return player;
        }
    }
}
