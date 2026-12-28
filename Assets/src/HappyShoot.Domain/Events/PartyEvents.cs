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

    /// <summary>
    /// Published when a first-run guest companion temporarily joins the expedition party
    /// for the current run only (zero permanent save mutation).
    /// </summary>
    public readonly struct GuestCompanionJoinedEvent : IDomainEvent
    {
        public readonly CharacterClassType JoinedClass;
        public readonly int DefeatedBossIndex;
        public readonly string BannerTitle;

        public GuestCompanionJoinedEvent(CharacterClassType joinedClass, int defeatedBossIndex, string bannerTitle)
        {
            JoinedClass = joinedClass;
            DefeatedBossIndex = defeatedBossIndex;
            BannerTitle = bannerTitle ?? "";
        }
    }

    /// <summary>
    /// Published when the 3-hero Trinity Burst combo ultimate executes (0-GC).
    /// TriggerSource: 0 = 3-chain Tag Resonance, 1 = Fever Tag-In.
    /// </summary>
    public readonly struct TrinityBurstExecutedEvent : IDomainEvent
    {
        public readonly Vector2D Center;
        public readonly float Radius;
        public readonly float TotalDamage;
        public readonly int AffectedCount;
        public readonly int TriggerSource;
        public readonly CharacterClassType InitiatorClass;

        public TrinityBurstExecutedEvent(
            Vector2D center,
            float radius,
            float totalDamage,
            int affectedCount,
            int triggerSource,
            CharacterClassType initiatorClass)
        {
            Center = center;
            Radius = radius;
            TotalDamage = totalDamage;
            AffectedCount = affectedCount;
            TriggerSource = triggerSource;
            InitiatorClass = initiatorClass;
        }
    }
}
