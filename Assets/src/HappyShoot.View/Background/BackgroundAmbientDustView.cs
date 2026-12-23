using UnityEngine;
using HappyShoot.Domain.Combat;
using HappyShoot.View.Utils;

namespace HappyShoot.View.Background
{
    /// <summary>
    /// Lightweight zero-allocation ambient floating dust motes / magical ember particles.
    /// Wraps around the camera viewport and reacts to combat wind shockwaves (< 0.01ms, 0-GC).
    /// </summary>
    public class BackgroundAmbientDustView : MonoBehaviour
    {
        private const int ParticleCount = 28;
        private const float ViewportPaddingX = 20.0f; // Covers wide screens
        private const float ViewportPaddingY = 12.0f;
        private const float MaxImpulseSpeed = 14.0f;

        private struct DustParticle
        {
            public Transform Transform;
            public SpriteRenderer Renderer;
            public Vector2 Velocity;
            public Vector2 ImpulseVelocity;
            public float BaseAlpha;
            public float PulseSpeed;
            public float PulseOffset;
        }

        private static BackgroundAmbientDustView _instance;
        public static BackgroundAmbientDustView Instance => _instance != null ? _instance : null;

        private DustParticle[] _particles;
        private Transform _cameraTransform;
        private Vector2 _scrollVelocity;

        public int ParticleCountValue => _particles != null ? _particles.Length : 0;

        private void Awake()
        {
            if (_instance == null) _instance = this;
        }

        private void OnDestroy()
        {
            if (_instance == this) _instance = null;
        }

        public void SetScrollVelocity(Vector2 velocity)
        {
            _scrollVelocity = velocity;
        }

        public Vector2 GetParticleImpulse(int index)
        {
            if (_particles == null || index < 0 || index >= _particles.Length) return Vector2.zero;
            return _particles[index].ImpulseVelocity;
        }

        /// <summary>
        /// Sweeps nearby ambient dust motes outward/along skill shockwave direction (< 0.01ms, 0-GC).
        /// </summary>
        public void ApplyWindImpulse(Vector2 origin, Vector2 dir, float radius, float force)
        {
            if (_particles == null || !CharacterMotionRuntime.ActiveConfig.EnableDustWindImpulse) return;

            for (int i = 0; i < _particles.Length; i++)
            {
                ref var p = ref _particles[i];
                if (p.Transform == null) continue;
                Vector3 pos = p.Transform.position;
                if (HeroStageEShaderMath.ComputeDustWindDelta(
                        pos.x, pos.y, origin.x, origin.y, dir.x, dir.y, radius, force,
                        out float dvx, out float dvy))
                {
                    Vector2 next = new Vector2(p.ImpulseVelocity.x + dvx, p.ImpulseVelocity.y + dvy);
                    float sqrMag = next.sqrMagnitude;
                    if (sqrMag > MaxImpulseSpeed * MaxImpulseSpeed)
                    {
                        next = next.normalized * MaxImpulseSpeed;
                    }
                    p.ImpulseVelocity = next;
                }
            }
        }

        public void Initialize(Transform cameraTransform)
        {
            _instance = this;
            _cameraTransform = cameraTransform;
            _particles = new DustParticle[ParticleCount];

            var dustSprite = BackgroundSpriteHelper.GetOrCreateDustMoteSprite();
            Vector3 camPos = cameraTransform != null ? cameraTransform.position : Vector3.zero;

            for (int i = 0; i < ParticleCount; i++)
            {
                var pGo = new GameObject($"DustMote_{i:D2}");
                pGo.transform.SetParent(transform);

                var sr = pGo.AddComponent<SpriteRenderer>();
                sr.sprite = dustSprite;
                SortingLayerHelper.ApplyLayer(sr, SortingLayerHelper.BackgroundId, -10);

                float randX = Random.Range(-ViewportPaddingX, ViewportPaddingX);
                float randY = Random.Range(-ViewportPaddingY, ViewportPaddingY);
                pGo.transform.position = new Vector3(camPos.x + randX, camPos.y + randY, 0f);

                float scale = Random.Range(0.6f, 1.4f);
                pGo.transform.localScale = Vector3.one * scale;

                // Subtle drifting velocity (mostly upwards and drifting sideways)
                float vx = Random.Range(-0.35f, 0.35f);
                float vy = Random.Range(0.15f, 0.55f);

                _particles[i] = new DustParticle
                {
                    Transform = pGo.transform,
                    Renderer = sr,
                    Velocity = new Vector2(vx, vy),
                    BaseAlpha = Random.Range(0.15f, 0.35f),
                    PulseSpeed = Random.Range(1.0f, 2.5f),
                    PulseOffset = Random.Range(0f, Mathf.PI * 2f)
                };
            }
        }

        private void LateUpdate()
        {
            Tick(Time.deltaTime, Time.time);
        }

        public void Tick(float dt, float time)
        {
            if (_particles == null || dt <= 0f) return;

            Vector3 camPos = _cameraTransform != null ? _cameraTransform.position : Vector3.zero;
            float decay = Mathf.Exp(-3.8f * dt);

            for (int i = 0; i < _particles.Length; i++)
            {
                ref var p = ref _particles[i];
                if (p.Transform == null) continue;

                Vector3 pos = p.Transform.position;

                // Gentle drift + optional auto-scroll parallax + wind shockwave impulse
                pos.x += (p.Velocity.x + _scrollVelocity.x + p.ImpulseVelocity.x) * dt;
                pos.y += (p.Velocity.y + _scrollVelocity.y + p.ImpulseVelocity.y) * dt;
                p.ImpulseVelocity *= decay;
                if (p.ImpulseVelocity.sqrMagnitude < 0.0004f) p.ImpulseVelocity = Vector2.zero;

                // Relative offset from camera
                float diffX = pos.x - camPos.x;
                float diffY = pos.y - camPos.y;

                // Horizontal wrap
                if (diffX > ViewportPaddingX)
                {
                    pos.x -= ViewportPaddingX * 2.0f;
                }
                else if (diffX < -ViewportPaddingX)
                {
                    pos.x += ViewportPaddingX * 2.0f;
                }

                // Vertical wrap
                if (diffY > ViewportPaddingY)
                {
                    pos.y -= ViewportPaddingY * 2.0f;
                }
                else if (diffY < -ViewportPaddingY)
                {
                    pos.y += ViewportPaddingY * 2.0f;
                }

                p.Transform.position = pos;

                // Subtle alpha breathing
                if (p.Renderer != null)
                {
                    float alphaMod = Mathf.Sin(time * p.PulseSpeed + p.PulseOffset) * 0.08f;
                    float finalAlpha = Mathf.Clamp01(p.BaseAlpha + alphaMod);
                    Color c = p.Renderer.color;
                    c.a = finalAlpha;
                    p.Renderer.color = c;
                }
            }
        }
    }
}
