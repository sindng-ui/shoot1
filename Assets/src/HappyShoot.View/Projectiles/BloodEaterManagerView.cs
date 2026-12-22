using System.Collections.Generic;
using UnityEngine;
using HappyShoot.Domain.Events;
using HappyShoot.View.Cameras;
using HappyShoot.View.Utils;

namespace HappyShoot.View.Projectiles
{
    /// <summary>
    /// Presentation manager for Blood Eater (Evolved Greatsword) ultimate skill.
    /// Spawns crimson blood essence orbs from hit enemies traveling in curved paths towards the player for life-steal.
    /// Strictly modular and under 500 lines.
    /// </summary>
    public class BloodEaterManagerView : MonoBehaviour
    {
        private class ActiveBloodParticle
        {
            public GameObject Root;
            public SpriteRenderer Renderer;
            public Vector2 Position;
            public Vector2 Velocity;
            public float Elapsed;
            public float Lifetime;
        }

        private class ActiveLifeDrainOrb
        {
            public GameObject Root;
            public SpriteRenderer Renderer;
            public Vector2 StartPos;
            public Transform TargetTransform;
            public float Elapsed;
            public float Duration;
            public Vector2 CurveControl;
        }

        private PooledActiveList<ActiveBloodParticle> _particlePool;
        private PooledActiveList<ActiveLifeDrainOrb> _orbPool;
        private int _particleCount;
        private int _orbCount;

        private EventBus _eventBus;
        private Transform _playerTransform;
        private Sprite _orbSprite;

        public void Initialize(EventBus eventBus, Transform playerTransform)
        {
            _eventBus = eventBus;
            _playerTransform = playerTransform;
            _orbSprite = SpriteHelper.GetOrCreateBloodOrbSprite();

            PrewarmPools();
            _eventBus?.Subscribe<BloodEaterExecutedEvent>(OnBloodEaterExecuted);
        }

        private void OnDestroy()
        {
            _eventBus?.Unsubscribe<BloodEaterExecutedEvent>(OnBloodEaterExecuted);
        }

        private void PrewarmPools()
        {
            if (_particlePool != null) return;

            _particlePool = new PooledActiveList<ActiveBloodParticle>(32, CreateParticleInstance, maxCapacity: 64);
            _orbPool = new PooledActiveList<ActiveLifeDrainOrb>(32, CreateOrbInstance, maxCapacity: 64);
            _particlePool.Prewarm(32);
            _orbPool.Prewarm(32);
        }

        private ActiveBloodParticle CreateParticleInstance()
        {
            var go = new GameObject($"BloodDebris_{_particleCount++}");
            go.transform.SetParent(transform, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = _orbSprite;
            Utils.SortingLayerHelper.ApplyLayer(sr, Utils.SortingLayerHelper.VfxProjectilesId, 22);
            go.SetActive(false);
            return new ActiveBloodParticle { Root = go, Renderer = sr };
        }

        private ActiveLifeDrainOrb CreateOrbInstance()
        {
            var go = new GameObject($"BloodDrainOrb_{_orbCount++}");
            go.transform.SetParent(transform, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = _orbSprite;
            Utils.SortingLayerHelper.ApplyLayer(sr, Utils.SortingLayerHelper.VfxProjectilesId, 23);
            go.SetActive(false);
            return new ActiveLifeDrainOrb { Root = go, Renderer = sr };
        }

        private void OnBloodEaterExecuted(BloodEaterExecutedEvent evt)
        {
            if (_orbPool == null) PrewarmPools();

            CameraFollowView.Instance?.TriggerShake("blood_eater", duration: 0.18f, intensity: 0.24f);

            if (evt.HitPositions != null && evt.HitPositions.Count > 0 && _playerTransform != null)
            {
                int maxOrbsToSpawn = Mathf.Min(evt.HitPositions.Count * 2, 24);
                int spawnedOrbs = 0;

                for (int h = 0; h < evt.HitPositions.Count && spawnedOrbs < maxOrbsToSpawn; h++)
                {
                    Vector2 hitPos = new Vector2((float)evt.HitPositions[h].X, (float)evt.HitPositions[h].Y);
                    int orbsFromThisEnemy = (h % 2 == 0) ? 2 : 1;

                    for (int o = 0; o < orbsFromThisEnemy && spawnedOrbs < maxOrbsToSpawn; o++)
                    {
                        var orb = _orbPool.Rent();
                        if (orb == null) break;

                        orb.StartPos = hitPos + Random.insideUnitCircle * 0.25f;
                        orb.TargetTransform = _playerTransform;
                        orb.Elapsed = 0f;
                        orb.Duration = Random.Range(0.28f, 0.42f);

                        Vector2 toPlayer = (Vector2)_playerTransform.position - hitPos;
                        Vector2 perp = new Vector2(-toPlayer.y, toPlayer.x).normalized;
                        float curveOffset = Random.Range(-1.8f, 1.8f);
                        orb.CurveControl = hitPos + (toPlayer * 0.5f) + (perp * curveOffset);

                        orb.Root.transform.position = orb.StartPos;
                        orb.Root.transform.localScale = Vector3.one * Random.Range(0.9f, 1.35f);
                        orb.Renderer.color = new Color(1.0f, 0.15f, 0.25f, 1.0f);
                        orb.Root.SetActive(true);
                        spawnedOrbs++;
                    }

                    SpawnBloodSplatter(hitPos, count: 2);
                }
            }
        }

        private void SpawnBloodSplatter(Vector2 position, int count)
        {
            if (_particlePool == null) return;
            for (int i = 0; i < count; i++)
            {
                var p = _particlePool.Rent();
                if (p == null) break;

                p.Position = position;
                float angle = Random.Range(0f, 360f) * Mathf.Deg2Rad;
                float speed = Random.Range(3.5f, 7.0f);
                p.Velocity = new Vector2(Mathf.Cos(angle) * speed, Mathf.Sin(angle) * speed);
                p.Elapsed = 0f;
                p.Lifetime = Random.Range(0.18f, 0.30f);
                p.Root.transform.position = position;
                p.Root.transform.localScale = Vector3.one * Random.Range(0.5f, 0.9f);
                p.Renderer.color = new Color(0.95f, 0.10f, 0.20f, 1.0f);
                p.Root.SetActive(true);
            }
        }

        private void SpawnAbsorptionBurst(Vector2 position)
        {
            if (_particlePool == null) return;
            for (int i = 0; i < 2; i++)
            {
                var p = _particlePool.Rent();
                if (p == null) break;

                p.Position = position;
                float angle = Random.Range(0f, 360f) * Mathf.Deg2Rad;
                float speed = Random.Range(1.5f, 3.5f);
                p.Velocity = new Vector2(Mathf.Cos(angle) * speed, Mathf.Sin(angle) * speed);
                p.Elapsed = 0f;
                p.Lifetime = Random.Range(0.15f, 0.25f);
                p.Root.transform.position = position;
                p.Root.transform.localScale = Vector3.one * 0.7f;
                p.Renderer.color = new Color(1.0f, 0.45f, 0.60f, 1.0f);
                p.Root.SetActive(true);
            }
        }

        private void Update()
        {
            if (_particlePool == null || _orbPool == null) return;
            if (_particlePool.ActiveCount == 0 && _orbPool.ActiveCount == 0) return;

            float dt = Time.deltaTime;

            // 1. Update Active Blood Particles (O(active))
            var activeParticles = _particlePool.ActiveItems;
            for (int i = activeParticles.Count - 1; i >= 0; i--)
            {
                var p = activeParticles[i];
                p.Elapsed += dt;
                if (p.Elapsed >= p.Lifetime)
                {
                    p.Root.SetActive(false);
                    _particlePool.ReturnAt(i);
                    continue;
                }

                p.Position += p.Velocity * dt;
                p.Velocity *= Mathf.Pow(0.12f, dt);
                p.Root.transform.position = p.Position;

                float alpha = Mathf.Clamp01(1.0f - (p.Elapsed / p.Lifetime));
                Color c = p.Renderer.color;
                c.a = alpha;
                p.Renderer.color = c;
            }

            // 2. Update Active Life Drain Absorption Orbs (O(active))
            var activeOrbs = _orbPool.ActiveItems;
            for (int i = activeOrbs.Count - 1; i >= 0; i--)
            {
                var o = activeOrbs[i];
                o.Elapsed += dt;
                float progress = Mathf.Clamp01(o.Elapsed / o.Duration);

                Vector2 targetPos = (o.TargetTransform != null)
                    ? (Vector2)o.TargetTransform.position
                    : o.CurveControl;

                float u = 1f - progress;
                Vector2 currentPos = (u * u * o.StartPos) + (2f * u * progress * o.CurveControl) + (progress * progress * targetPos);

                o.Root.transform.position = currentPos;

                float scaleMod = Mathf.Sin(progress * Mathf.PI) * 0.4f + 0.9f;
                o.Root.transform.localScale = Vector3.one * scaleMod;

                if (progress >= 1.0f || (o.TargetTransform != null && Vector2.Distance(currentPos, targetPos) < 0.35f))
                {
                    o.Root.SetActive(false);
                    _orbPool.ReturnAt(i);
                    SpawnAbsorptionBurst(targetPos);
                }
            }
        }
    }
}
