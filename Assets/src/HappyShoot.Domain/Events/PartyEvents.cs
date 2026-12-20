using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Spatial;

namespace HappyShoot.Domain.Events
{
    /// <summary>
    /// Published when the active expedition leader switches between Wizard, Warrior, and Ranger.
    /// </summary>
    public readonly struct LeaderSwitchedEvent : IDomainEvent
    {
        public readonly CharacterClassType PreviousLeader;
        public readonly CharacterClassType NewLeader;
        public readonly bool TagInTriggered;
        public readonly Vector2D Position;
        public readonly string TagInSkillName;

        public LeaderSwitchedEvent(
            CharacterClassType previousLeader,
            CharacterClassType newLeader,
            bool tagInTriggered,
            Vector2D position,
            string tagInSkillName = "")
        {
            PreviousLeader = previousLeader;
            NewLeader = newLeader;
            TagInTriggered = tagInTriggered;
            Position = position;
            TagInSkillName = tagInSkillName ?? "";
        }
    }

    /// <summary>
    /// Published when a hero executes their signature Tag-In entrance skill upon switching in.
    /// </summary>
    public readonly struct TagInSkillExecutedEvent : IDomainEvent
    {
        public readonly CharacterClassType ClassType;
        public readonly string SkillName;
        public readonly Vector2D Position;
        public readonly float Radius;

        public TagInSkillExecutedEvent(CharacterClassType classType, string skillName, Vector2D position, float radius)
        {
            ClassType = classType;
            SkillName = skillName ?? "";
            Position = position;
            Radius = radius;
        }
    }

    /// <summary>
    /// Published when a downed off-field expedition member recovers and becomes switchable again.
    /// </summary>
    public readonly struct PartyMemberRevivedEvent : IDomainEvent
    {
        public readonly CharacterClassType ClassType;

        public PartyMemberRevivedEvent(CharacterClassType classType)
        {
            ClassType = classType;
        }
    }
}
