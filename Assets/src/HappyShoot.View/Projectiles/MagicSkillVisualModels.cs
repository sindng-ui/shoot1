using UnityEngine;

namespace HappyShoot.View.Projectiles
{
    public class FrostNovaInstance
    {
        public GameObject GameObject;
        public Transform Transform;
        public SpriteRenderer Renderer;
        public float TargetScale;
        public float Timer;
        public float Duration;
        public float RotSpeed;
        public float MaxOpacity = 1f;
        public bool IsActive;
    }

    public class LightningSegment
    {
        public GameObject GameObject;
        public Transform Transform;
        public SpriteRenderer Renderer;
        public Color BaseColor;
        public float BaseWidth;
        public float BaseLength;
        public float BaseAngle;
        public Vector3 BasePosition;
        public Vector3 PerpDir;
        public float Timer;
        public float Duration;
        public float FlipTimer;
        public bool IsActive;
    }

    public class IceShardInstance
    {
        public GameObject GameObject;
        public Transform Transform;
        public SpriteRenderer Renderer;
        public Vector2 Velocity;
        public float RotSpeed;
        public float Timer;
        public float Lifetime;
        public bool IsActive;
    }

    public class ElectricSparkInstance
    {
        public GameObject GameObject;
        public Transform Transform;
        public SpriteRenderer Renderer;
        public Vector2 Velocity;
        public float Timer;
        public float Lifetime;
        public float MaxOpacity = 1f;
        public bool IsActive;
    }
}
