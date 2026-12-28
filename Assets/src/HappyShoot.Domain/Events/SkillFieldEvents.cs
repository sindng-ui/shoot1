using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Spatial;

namespace HappyShoot.Domain.Events
{
    /// <summary>
    /// Fired by Pure C# Domain SkillFieldSimulation when a Fireball or MeteorStrike comet detonates.
    /// </summary>
    public readonly struct SkillCometExplodedEvent : IDomainEvent
    {
        public readonly bool IsMeteor;
        public readonly Vector2D Position;
        public readonly float Radius;

        public SkillCometExplodedEvent(bool isMeteor, Vector2D position, float radius)
        {
            IsMeteor = isMeteor;
            Position = position;
            Radius = radius;
        }
    }

    /// <summary>
    /// Fired when a Glacial Cataclysm giant glacial spike lands and resolves splash freeze damage.
    /// </summary>
    public readonly struct CataclysmGiantSpikeImpactEvent : IDomainEvent
    {
        public readonly int ZoneId;
        public readonly Vector2D Position;
        public readonly float SplashRadius;

        public CataclysmGiantSpikeImpactEvent(int zoneId, Vector2D position, float splashRadius)
        {
            ZoneId = zoneId;
            Position = position;
            SplashRadius = splashRadius;
        }
    }

    /// <summary>
    /// Fired when a Glacial Cataclysm storm expires with EnableShatter active and resolves shatter damage.
    /// </summary>
    public readonly struct CataclysmShatterEvent : IDomainEvent
    {
        public readonly int ZoneId;
        public readonly Vector2D Center;
        public readonly float Radius;

        public CataclysmShatterEvent(int zoneId, Vector2D center, float radius)
        {
            ZoneId = zoneId;
            Center = center;
            Radius = radius;
        }
    }

    /// <summary>
    /// Fired when a returning Wind/Phantom Glaive reaches its thrower (leader or companion).
    /// </summary>
    public readonly struct GlaiveCaughtEvent : IDomainEvent
    {
        public readonly int ReturnCasterId;
        public readonly bool IsCompanionReturn;
        public readonly CompanionType CompanionType;

        public GlaiveCaughtEvent(int returnCasterId, bool isCompanionReturn, CompanionType companionType = CompanionType.Ranger)
        {
            ReturnCasterId = returnCasterId;
            IsCompanionReturn = isCompanionReturn;
            CompanionType = companionType;
        }
    }

    /// <summary>
    /// Live tuning event replacing static BlizzardManagerView/GlacialCataclysmManagerView singleton setters.
    /// Consumed by both Domain SkillFieldSimulation and View PersistentZoneVfxView (0-GC).
    /// </summary>
    public readonly struct SkillZoneLiveTuningEvent : IDomainEvent
    {
        public readonly bool IsCataclysm;
        public readonly bool HasVortex;
        public readonly bool EnableVortex;
        public readonly bool HasShatter;
        public readonly bool EnableShatter;
        public readonly bool HasDecalOpacity;
        public readonly float DecalOpacity;
        public readonly bool HasPullForce;
        public readonly float PullForce;

        public SkillZoneLiveTuningEvent(
            bool isCataclysm,
            bool hasVortex = false,
            bool enableVortex = false,
            bool hasShatter = false,
            bool enableShatter = false,
            bool hasDecalOpacity = false,
            float decalOpacity = 0.35f,
            bool hasPullForce = false,
            float pullForce = 0f)
        {
            IsCataclysm = isCataclysm;
            HasVortex = hasVortex;
            EnableVortex = enableVortex;
            HasShatter = hasShatter;
            EnableShatter = enableShatter;
            HasDecalOpacity = hasDecalOpacity;
            DecalOpacity = decalOpacity;
            HasPullForce = hasPullForce;
            PullForce = pullForce;
        }
    }
}
