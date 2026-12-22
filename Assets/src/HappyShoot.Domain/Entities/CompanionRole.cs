using HappyShoot.Domain.Events;
using HappyShoot.Domain.Spatial;

namespace HappyShoot.Domain.Entities
{
    public enum CompanionRole
    {
        Tank = 0,    // Warrior: Taunt Cry + Aegis Guard aura (-12% dmg taken)
        Dps = 1,     // Ranger: Hunter's Mark (+25% party dmg) + Execution Shot (+40% <= 30% HP)
        Support = 2  // Wizard: Arcane Surge (+10% CDR, +15% AP, 8% heal) + Chill/Shock priming
    }

    /// <summary>
    /// Published whenever an AI companion triggers its signature Trinity role ability.
    /// </summary>
    public readonly struct CompanionRoleAbilityTriggeredEvent : IDomainEvent
    {
        public readonly CompanionType CompanionType;
        public readonly CompanionRole Role;
        public readonly string AbilityName;
        public readonly Vector2D Position;
        public readonly int AffectedCount;

        public CompanionRoleAbilityTriggeredEvent(
            CompanionType companionType,
            CompanionRole role,
            string abilityName,
            Vector2D position,
            int affectedCount)
        {
            CompanionType = companionType;
            Role = role;
            AbilityName = abilityName ?? string.Empty;
            Position = position;
            AffectedCount = affectedCount;
        }
    }
}
