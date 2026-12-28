using System.Collections.Generic;
using UnityEngine;

namespace HappyShoot.View.Projectiles
{
    internal sealed class StompDebrisVisual
    {
        public Transform Transform;
        public SpriteRenderer Renderer;
        public Vector3 Velocity;
        public float Gravity;
        public float Lifetime;
        public float MaxLifetime;
        public bool IsActive;
    }

    internal sealed class StompChunkVisual
    {
        public GameObject GameObject;
        public Transform Transform;
        public SpriteRenderer Renderer;
        public Vector3 TargetScale;
    }

    internal sealed class RuptureWaveVisual
    {
        public GameObject GameObject;
        public Transform Transform;
        public SpriteRenderer WaveRenderer;
        public Transform WaveTransform;
        public float Timer;
        public float Duration;
        public Vector3 WaveTargetScale;
        public readonly List<StompChunkVisual> Chunks = new List<StompChunkVisual>(2);
        public readonly List<StompDebrisVisual> Debris = new List<StompDebrisVisual>(8);
    }

    internal struct PendingRuptureWave
    {
        public Vector2 Position;
        public Vector2 ForwardDir;
        public float Radius;
        public float DelayTimer;
        public bool IsEarthshaker;
    }

    internal sealed class WhirlwindSparkVisual
    {
        public Transform Transform;
        public SpriteRenderer Renderer;
        public Vector3 Velocity;
        public float Lifetime;
        public float MaxLifetime;
        public bool IsActive;
    }

    internal sealed class WhirlwindVisual
    {
        public GameObject GameObject;
        public Transform Transform;
        public SpriteRenderer Renderer;
        public float TargetScale;
        public float Timer;
        public float Duration;
        public float RotationSpeed;
        public readonly List<WhirlwindSparkVisual> Sparks = new List<WhirlwindSparkVisual>(8);
    }

    internal sealed class BloodParticleVisual
    {
        public GameObject Root;
        public SpriteRenderer Renderer;
        public Vector2 Position;
        public Vector2 Velocity;
        public float Elapsed;
        public float Lifetime;
    }

    internal sealed class BloodDrainOrbVisual
    {
        public GameObject Root;
        public SpriteRenderer Renderer;
        public Vector2 StartPos;
        public Transform TargetTransform;
        public float Elapsed;
        public float Duration;
        public Vector2 CurveControl;
    }

    internal sealed class RadialNovaVisual
    {
        public GameObject GameObject;
        public Transform Transform;
        public SpriteRenderer Renderer;
        public float Timer;
        public float Duration;
        public float TargetScale;
        public float MaxOpacity;
    }

    internal sealed class IceShardVisual
    {
        public GameObject GameObject;
        public Transform Transform;
        public SpriteRenderer Renderer;
        public float Timer;
        public float Lifetime;
        public Vector2 Velocity;
        public float RotSpeed;
    }
}
