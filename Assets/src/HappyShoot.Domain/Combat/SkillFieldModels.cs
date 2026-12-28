using System.Collections.Generic;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Spatial;

namespace HappyShoot.Domain.Combat
{
    /// <summary>
    /// Pooled domain state for flying Fireball and piercing MeteorStrike comets.
    /// </summary>
    public sealed class ActiveCometField
    {
        public int Id;
        public bool IsMeteor;
        public Vector2D StartPos;
        public Vector2D TargetPos;
        public Vector2D Position;
        public Vector2D Direction;
        public float Speed;
        public float Elapsed;
        public float TotalDuration;
        public float DistanceTravelled;
        public float MaxDistance;
        public float Radius;
        public float Damage;
        public int PiercesRemaining;
        public float BaseAngleDeg;
        public readonly HashSet<int> HitMonsterIds = new HashSet<int>(16);
    }

    /// <summary>
    /// Pooled domain state for persistent Blizzard and Glacial Cataclysm storm zones.
    /// </summary>
    public sealed class ActiveStormZoneField
    {
        public int Id;
        public bool IsCataclysm;
        public Vector2D Center;
        public float Radius;
        public float Duration;
        public float Elapsed;
        public float TickInterval;
        public float NextTick;
        public float DamagePerTick;
        public float SlowFactor;
        public float ChillDuration;
        public float PullForce;
        public float GiantSpikeDamage;
        public float GiantSpikeInterval;
        public float NextGiantSpike;
        public float ShatterDamage;
        public bool EnableVortex;
        public bool EnableShatter;
        public bool NeedsSideScrollRecenter;
    }

    /// <summary>
    /// Pooled domain state for Glacial Cataclysm giant falling ice spikes.
    /// </summary>
    public sealed class ActiveGiantSpikeField
    {
        public int Id;
        public int ZoneId;
        public Vector2D StartPos;
        public Vector2D TargetPos;
        public Vector2D Position;
        public float Progress;
        public float Speed;
        public float Damage;
    }

    /// <summary>
    /// Preallocated falling arrow slot inside an ActiveArrowRainZoneField (0-GC).
    /// </summary>
    public struct ActiveRainArrowSlot
    {
        public Vector2D StartPos;
        public Vector2D TargetPos;
        public Vector2D Position;
        public float FallProgress;
        public float FallSpeed;
        public float LandTimer;
        public bool IsActive;
        public bool HasLanded;
    }

    /// <summary>
    /// Pooled domain state for ArrowRain and StellarRain bombardment zones.
    /// </summary>
    public sealed class ActiveArrowRainZoneField
    {
        public const int MaxArrowsPerZone = 64;

        public int Id;
        public bool IsStellar;
        public Vector2D Center;
        public float Radius;
        public float Duration;
        public float Elapsed;
        public float DamagePerArrow;
        public int ActiveArrowLimit;
        public readonly ActiveRainArrowSlot[] Arrows = new ActiveRainArrowSlot[MaxArrowsPerZone];
    }

    /// <summary>
    /// Pooled domain state for outward/returning WindGlaive, PhantomGlaive, and companion glaives.
    /// </summary>
    public sealed class ActiveBoomerangField
    {
        public int Id;
        public bool IsPhantom;
        public bool IsPrimaryBlade;
        public Vector2D StartPos;
        public Vector2D TargetPeakPos;
        public Vector2D Position;
        public float OutwardDuration;
        public float ReturnDuration;
        public float ElapsedTime;
        public float Damage;
        public float BladeScale;
        public float RotationAngleDeg;
        public bool IsReturning;
        public int ReturnCasterId;
        public bool IsCompanionReturn;
        public CompanionType CompanionType;
        public readonly HashSet<int> HitOutward = new HashSet<int>(16);
        public readonly HashSet<int> HitReturn = new HashSet<int>(16);
    }
}
