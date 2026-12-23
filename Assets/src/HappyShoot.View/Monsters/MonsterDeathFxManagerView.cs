using UnityEngine;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Events;
using HappyShoot.View.Utils;

namespace HappyShoot.View.Monsters
{
    /// <summary>
    /// Presentation manager for juicy death burst particle FX per monster archetype,
    /// backed by an O(1) Stack-based 64-slot PooledActiveList.
    /// </summary>
    public class MonsterDeathFxManagerView : MonoBehaviour
    {
        private sealed class DeathParticle
        {
            public GameObject GameObject;
            public Transform Transform;
            public SpriteRenderer Renderer;
            public Vector2 Position;
            public Vector2 Velocity;
            public float InitialLifetime;
            public float CurrentLifetime;
            public Color BaseColor;
        }

        private const int PoolSize = 64;
        private const int MaxParticlesPerFrame = 16;
        private readonly PooledActiveList<DeathParticle> _pool = new PooledActiveList<DeathParticle>(PoolSize);
        private EventBus _eventBus;
        private static Sprite _cachedParticleSprite;
        private int _lastSpawnFrame = -1;
        private int _particlesThisFrame;

        public void Initialize(EventBus eventBus)
        {
            _eventBus = eventBus;
            _eventBus?.Subscribe<MonsterDiedEvent>(OnMonsterDied);

            var sparkSprite = GetOrCreateParticleSprite();
            _pool.Prewarm(PoolSize, i =>
            {
                var go = new GameObject($"DeathParticle_{i + 1}");
                go.transform.SetParent(transform, false);
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = sparkSprite;
                SortingLayerHelper.ApplyLayer(sr, SortingLayerHelper.VfxProjectilesId, 28);
                go.SetActive(false);
                return new DeathParticle { GameObject = go, Transform = go.transform, Renderer = sr };
            });
        }

        private void OnDestroy() => _eventBus?.Unsubscribe<MonsterDiedEvent>(OnMonsterDied);

        private static Sprite GetOrCreateParticleSprite()
        {
            if (_cachedParticleSprite != null) return _cachedParticleSprite;
            var tex = new Texture2D(4, 4, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            Color[] pixels = new Color[16];
            for (int i = 0; i < 16; i++) pixels[i] = Color.clear;
            pixels[1] = Color.white; pixels[2] = Color.white;
            pixels[4] = Color.white; pixels[5] = Color.white; pixels[6] = Color.white; pixels[7] = Color.white;
            pixels[8] = Color.white; pixels[9] = Color.white; pixels[10] = Color.white; pixels[11] = Color.white;
            pixels[13] = Color.white; pixels[14] = Color.white;
            tex.SetPixels(pixels);
            tex.Apply(false, true);
            _cachedParticleSprite = Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4);
            return _cachedParticleSprite;
        }

        private void OnMonsterDied(MonsterDiedEvent evt)
        {
            int frame = Time.frameCount;
            if (_lastSpawnFrame != frame)
            {
                _lastSpawnFrame = frame;
                _particlesThisFrame = 0;
            }

            bool isBoss = evt.IsBoss || evt.MonsterType == MonsterType.Boss || evt.MonsterType == MonsterType.Boss3;
            if (!isBoss && _particlesThisFrame >= MaxParticlesPerFrame) return;

            Vector2 origin = new Vector2(evt.Position.X, evt.Position.Y);
            Color baseColor = GetDeathColor(evt.MonsterType);
            int count = (isBoss || evt.MonsterType == MonsterType.Golem || evt.MonsterType == MonsterType.Abomination) ? 6 : 4;
            if (!isBoss)
            {
                int remaining = MaxParticlesPerFrame - _particlesThisFrame;
                if (count > remaining) count = remaining;
                if (count <= 0) return;
            }
            _particlesThisFrame += count;

            for (int i = 0; i < count; i++)
            {
                float rad = ((360f / count) * i + Random.Range(-25f, 25f)) * Mathf.Deg2Rad;
                Vector2 velocity = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad)) * Random.Range(1.8f, 3.8f);
                SpawnParticle(origin, velocity, baseColor, Random.Range(0.25f, 0.40f));
            }
        }

        private static Color GetDeathColor(MonsterType type) => type switch
        {
            MonsterType.FireImp => new Color(1.0f, 0.45f, 0.15f, 1.0f),
            MonsterType.ToxicSpider => new Color(0.65f, 1.0f, 0.20f, 1.0f),
            MonsterType.DarkKnight => new Color(0.75f, 0.35f, 1.0f, 1.0f),
            MonsterType.Golem => new Color(1.0f, 0.80f, 0.30f, 1.0f),
            MonsterType.Boss => new Color(1.0f, 0.20f, 0.35f, 1.0f),
            MonsterType.Boss3 => new Color(0.20f, 0.85f, 1.0f, 1.0f),
            MonsterType.Wraith => new Color(0.35f, 0.85f, 0.95f, 1.0f),
            MonsterType.Necromancer => new Color(0.60f, 0.20f, 0.85f, 1.0f),
            MonsterType.Abomination => new Color(0.40f, 0.55f, 0.30f, 1.0f),
            MonsterType.Reaper => new Color(0.85f, 0.10f, 0.20f, 1.0f),
            MonsterType.Bat => new Color(0.85f, 0.30f, 0.95f, 1.0f),
            MonsterType.Skeleton => new Color(0.95f, 0.92f, 0.85f, 1.0f),
            _ => new Color(0.35f, 0.95f, 0.45f, 1.0f)
        };

        private void SpawnParticle(Vector2 origin, Vector2 velocity, Color color, float lifetime)
        {
            var p = _pool.Acquire();
            if (p == null) return;

            p.Position = origin;
            p.Velocity = velocity;
            p.InitialLifetime = lifetime;
            p.CurrentLifetime = lifetime;
            p.BaseColor = color;

            p.Transform.position = new Vector3(origin.x, origin.y, 0f);
            p.Transform.localScale = Vector3.one * 0.8f;
            p.Renderer.color = color;
            p.GameObject.SetActive(true);
        }

        private void Update()
        {
            if (_pool.ActiveCount == 0) return;
            float dt = Time.deltaTime;
            for (int i = _pool.ActiveCount - 1; i >= 0; i--)
            {
                var p = _pool[i];
                p.CurrentLifetime -= dt;
                if (p.CurrentLifetime <= 0f)
                {
                    p.GameObject.SetActive(false);
                    _pool.ReleaseAt(i);
                    continue;
                }

                float progress = 1.0f - (p.CurrentLifetime / p.InitialLifetime);
                p.Position += p.Velocity * dt;
                p.Velocity = Vector2.Lerp(p.Velocity, Vector2.zero, dt * 5f);
                p.Transform.position = new Vector3(p.Position.x, p.Position.y, 0f);
                p.Transform.localScale = Vector3.one * Mathf.Lerp(0.85f, 0.1f, progress);

                Color c = p.BaseColor;
                c.a = Mathf.Sin((1f - progress) * Mathf.PI * 0.5f);
                p.Renderer.color = c;
            }
        }
    }
}
