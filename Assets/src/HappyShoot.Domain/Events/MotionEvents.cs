using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Spatial;

namespace HappyShoot.Domain.Events
{
    /// <summary>
    /// Zero-GC pre-anticipation event fired shortly before a skill cooldown completes
    /// so character animations can wind up with 0ms gameplay latency.
    /// </summary>
    public readonly struct SkillAnticipationEvent : IDomainEvent
    {
        public readonly int CasterId;
        public readonly bool IsCompanion;
        public readonly CompanionType CompanionType;
        public readonly string SkillId;
        public readonly Vector2D AimDirection;
        public readonly float LeadSeconds;

        public SkillAnticipationEvent(
            int casterId,
            bool isCompanion,
            CompanionType companionType,
            string skillId,
            Vector2D aimDirection,
            float leadSeconds)
        {
            CasterId = casterId;
            IsCompanion = isCompanion;
            CompanionType = companionType;
            SkillId = skillId;
            AimDirection = aimDirection;
            LeadSeconds = leadSeconds;
        }
    }

    /// <summary>
    /// Unified zero-GC event fired when any active skill executes so PlayerView/HeroCharacterRigView
    /// can trigger class-specific combat choreography via a single EventBus subscription filtered by CasterId.
    /// </summary>
    public readonly struct SkillVisualTriggerEvent : IDomainEvent
    {
        public readonly int CasterId;
        public readonly string SkillId;
        public readonly Vector2D Origin;
        public readonly Vector2D Direction;
        public readonly float Radius;
        public readonly float ArcAngleDegrees;
        public readonly int Count;
        public readonly bool IsEvolved;

        public SkillVisualTriggerEvent(
            int casterId,
            string skillId,
            Vector2D origin,
            Vector2D direction,
            float radius = 2.5f,
            float arcAngleDegrees = 150f,
            int count = 1,
            bool isEvolved = false)
        {
            CasterId = casterId;
            SkillId = skillId;
            Origin = origin;
            Direction = direction;
            Radius = radius;
            ArcAngleDegrees = arcAngleDegrees;
            Count = count;
            IsEvolved = isEvolved;
        }
    }
}
