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
}
