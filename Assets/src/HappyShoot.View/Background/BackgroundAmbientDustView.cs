using UnityEngine;
using HappyShoot.Domain.Background;
using HappyShoot.Domain.Combat;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.Settings;
using HappyShoot.View.Utils;

namespace HappyShoot.View.Background
{
    /// <summary>
    /// Lightweight zero-allocation biome-aware ambient floating particles (fireflies, arcane sparks,
    /// volcanic embers, void wisps). Wraps around the camera viewport, scales by PerformancePreset,
    /// and reacts to combat wind shockwaves (< 0.01ms, 0-GC).
    /// </summary>
    public class BackgroundAmbientDustView : MonoBehaviour
    {
        private const int MaxParticleCount = 40;
        private const float ViewportPaddingX = 20.0f; // Covers wide screens
        private const float ViewportPaddingY = 12.0f;
        private const float MaxImpulseSpeed = 14.0f;

        private struct DustParticle
        {
            public GameObject Go;
            public Transform Transform;
            public SpriteRenderer Renderer;
            public Vector2 BaseVariance;
            public Vector2 Velocity;
            public Vector2 ImpulseVelocity;
            public Color BaseColor;
            public float BaseAlpha;
            public float PulseSpeed;
            public float PulseOffset;
        }

        private static BackgroundAmbientDustView _instance;
        public static BackgroundAmbientDustView Instance => _instance != null ? _instance : null;

        private DustParticle[] _particles;
        private Transform _cameraTransform;
        private Vector2 _scrollVelocity;
        private int _activeParticleCount = 28;
        private GameAct _currentAct = GameAct.Act1;

        public int ParticleCountValue => _particles != null ? _activeParticleCount : 0;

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

            for (int i = 0; i < _activeParticleCount; i++)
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
            _particles = new DustParticle[MaxParticleCount];
            _activeParticleCount = ResolveCountForPreset(GameSettings.PerformancePreset);

            var dustSprite = BackgroundSpriteHelper.GetAmbientParticleSprite(BiomeParticleMode.FireflyLeaf);
            Vector3 camPos = cameraTransform != null ? cameraTransform.position : Vector3.zero;

            for (int i = 0; i < MaxParticleCount; i++)
            {
                var pGo = new GameObject($"DustMote_{i:D2}");
                pGo.transform.SetParent(transform);

                var sr = pGo.AddComponent<SpriteRenderer>();
                sr.sprite = dustSprite;
                SortingLayerHelper.ApplyLayer(sr, SortingLayerHelper.BackgroundId, -1);

                float randX = Random.Range(-ViewportPaddingX, ViewportPaddingX);
                float randY = Random.Range(-ViewportPaddingY, ViewportPaddingY);
                pGo.transform.position = new Vector3(camPos.x + randX, camPos.y + randY, 0f);

                float scale = Random.Range(0.55f, 1.35f);
                pGo.transform.localScale = Vector3.one * scale;

                Vector2 variance = new Vector2(Random.Range(-0.35f, 0.35f), Random.Range(-0.18f, 0.35f));

                _particles[i] = new DustParticle
                {
                    Go = pGo,
                    Transform = pGo.transform,
                    Renderer = sr,
                    BaseVariance = variance,
                    Velocity = variance + new Vector2(0.25f, 0.20f),
                    BaseColor = Color.white,
                    BaseAlpha = Random.Range(0.22f, 0.48f),
                    PulseSpeed = Random.Range(1.2f, 2.8f),
                    PulseOffset = Random.Range(0f, Mathf.PI * 2f)
                };

                pGo.SetActive(i < _activeParticleCount);
            }

            SetBiomeTheme(_currentAct);
        }

        public void SetBiomeTheme(GameAct act)
        {
            _currentAct = act;
            if (_particles == null) return;

            var profile = BiomeThemeCatalog.GetProfile(act);
            Sprite sprite = BackgroundSpriteHelper.GetAmbientParticleSprite(profile.ParticleMode);
            Color colA = new Color(profile.ParticleColorA.R, profile.ParticleColorA.G, profile.ParticleColorA.B, profile.ParticleColorA.A);
            Color colB = new Color(profile.ParticleColorB.R, profile.ParticleColorB.G, profile.ParticleColorB.B, profile.ParticleColorB.A);

            for (int i = 0; i < _particles.Length; i++)
            {
                ref var p = ref _particles[i];
                if (p.Renderer == null) continue;

                Color chosen = (i & 1) == 0 ? colA : colB;
                p.Renderer.sprite = sprite;
                p.BaseColor = chosen;
                p.BaseAlpha = chosen.a * (0.65f + ((i * 17) % 10) * 0.04f);
                p.Velocity = new Vector2(profile.ParticleDriftX + p.BaseVariance.x, profile.ParticleDriftY + p.BaseVariance.y);
                p.Renderer.color = new Color(chosen.r, chosen.g, chosen.b, p.BaseAlpha);
            }
        }

        public void ApplyPerformancePreset(int preset)
        {
            _activeParticleCount = ResolveCountForPreset(preset);
            if (_particles == null) return;
            for (int i = 0; i < _particles.Length; i++)
            {
                bool shouldBeActive = i < _activeParticleCount;
                if (_particles[i].Go != null && _particles[i].Go.activeSelf != shouldBeActive)
                {
                    _particles[i].Go.SetActive(shouldBeActive);
                }
            }
        }

        private static int ResolveCountForPreset(int preset)
        {
            if (preset <= 0) return 14;
            if (preset >= 2) return MaxParticleCount;
            return 28;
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

            for (int i = 0; i < _activeParticleCount; i++)
            {
                ref var p = ref _particles[i];
                if (p.Transform == null) continue;

                Vector3 pos = p.Transform.position;

                // Gentle biome drift + optional auto-scroll parallax + wind shockwave impulse
                pos.x += (p.Velocity.x + _scrollVelocity.x + p.ImpulseVelocity.x) * dt;
                pos.y += (p.Velocity.y + _scrollVelocity.y + p.ImpulseVelocity.y) * dt;
                p.ImpulseVelocity *= decay;
                if (p.ImpulseVelocity.sqrMagnitude < 0.0004f) p.ImpulseVelocity = Vector2.zero;

                // Relative offset from camera
                float diffX = pos.x - camPos.x;
                float diffY = pos.y - camPos.y;

                if (diffX > ViewportPaddingX) pos.x -= ViewportPaddingX * 2.0f;
                else if (diffX < -ViewportPaddingX) pos.x += ViewportPaddingX * 2.0f;

                if (diffY > ViewportPaddingY) pos.y -= ViewportPaddingY * 2.0f;
                else if (diffY < -ViewportPaddingY) pos.y += ViewportPaddingY * 2.0f;

                p.Transform.position = pos;

                if (p.Renderer != null)
                {
                    float alphaMod = Mathf.Sin(time * p.PulseSpeed + p.PulseOffset) * 0.12f;
                    float finalAlpha = Mathf.Clamp01(p.BaseAlpha + alphaMod);
                    p.Renderer.color = new Color(p.BaseColor.r, p.BaseColor.g, p.BaseColor.b, finalAlpha);
                }
            }
        }
    }
}
