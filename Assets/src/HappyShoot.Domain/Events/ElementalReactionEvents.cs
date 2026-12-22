using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Spatial;

namespace HappyShoot.Domain.Events
{
    public enum ElementalReactionType
    {
        Melt = 0,         // Fire + Ice: +65% burst + 2.6m steam AoE + vulnerability
        Overload = 1,     // Fire + Lightning: 0.85x 3.5m blast + knockback + guard break
        Superconduct = 2  // Ice + Lightning: 0.55x cryo-chain (up to 4) + freeze/shock + +25% amp
    }

    /// <summary>
    /// Published whenever two opposing elemental statuses combine into a combo reaction.
    /// </summary>
    public readonly struct ElementalReactionTriggeredEvent : IDomainEvent
    {
        public readonly ElementalReactionType ReactionType;
        public readonly Vector2D Position;
        public readonly float BonusDamage;
        public readonly int AffectedCount;
        public readonly int TargetMonsterId;
        public readonly bool IsTagResonance;
        public readonly CharacterClassType SourceClass;

        public ElementalReactionTriggeredEvent(
            ElementalReactionType reactionType,
            Vector2D position,
            float bonusDamage,
            int affectedCount,
            int targetMonsterId,
            bool isTagResonance,
            CharacterClassType sourceClass)
        {
            ReactionType = reactionType;
            Position = position;
            BonusDamage = bonusDamage;
            AffectedCount = affectedCount;
            TargetMonsterId = targetMonsterId;
            IsTagResonance = isTagResonance;
            SourceClass = sourceClass;
        }
    }
}
