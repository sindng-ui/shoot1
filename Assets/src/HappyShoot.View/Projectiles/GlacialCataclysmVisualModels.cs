using System.Collections.Generic;
using UnityEngine;

namespace HappyShoot.View.Projectiles
{
    internal sealed class FallingGlacialSpike
    {
        public Transform Transform;
        public SpriteRenderer Renderer;
        public Vector3 StartPos;
        public Vector3 TargetPos;
        public float Progress;
        public float Speed;
        public bool IsActive;
        public bool IsGiant;
    }

    internal sealed class CataclysmZoneVisual
    {
        public Vector3 Center;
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
        public float DecalOpacity;
        public bool EnableVortex;
        public bool EnableShatter;
        public bool IsActive;

        public Transform RootTransform;
        public GameObject RootGo;
        public Transform RuneCirclePivot;
        public Transform RuneCircleTransform;
        public SpriteRenderer RuneCircleRenderer;
        public Transform VortexPivot;
        public Transform VortexTransform;
        public SpriteRenderer VortexRenderer;

        public readonly List<FallingGlacialSpike> Spikes = new List<FallingGlacialSpike>(8);
    }
}
