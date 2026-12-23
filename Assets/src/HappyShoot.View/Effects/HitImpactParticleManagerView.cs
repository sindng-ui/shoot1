using UnityEngine;
using HappyShoot.Domain.Combat;
using HappyShoot.Domain.Events;
using HappyShoot.View.Utils;

namespace HappyShoot.View.Effects
{
    /// <summary>
    /// Zero-GC O(1) pooled directional impact spark & debris manager.
    /// Spawns velocity-stretched elemental/physical hit shards fanning out along the hit impulse direction.
    /// </summary>
    public sealed class HitImpactParticleManagerView : MonoBehaviour
    {
        private sealed class ImpactShard
        {
            public GameObject GameObject;
            public Transform Transform;
            public SpriteRenderer Renderer;
            public Vector2 Position;
            public Vector2 Velocity;
            public float Elapsed;
            public float Lifetime;
            public float BaseScale;
            public Color StartColor;
            public Color EndColor;
        }

        private const int PoolCapacity = 96;
        private const int MaxShardsPerFrame = 18;
        private readonly PooledActiveList<ImpactShard> _pool = new PooledActiveList<ImpactShard>(PoolCapacity);
        private EventBus _eventBus;
        private static Sprite _shardSprite;
        private int _lastSpawnFrame = -1;
        private int _shardsThisFrame;

        public void Initialize(EventBus eventBus)
        {
            _eventBus = eventBus;
            if (_shardSprite == null)
            {
                _shardSprite = CreateShardStreakSprite();
            }

            _pool.Prewarm(PoolCapacity, CreateShard);
            _eventBus?.Subscribe<MonsterDamagedEvent>(OnMonsterDamaged);
        }

        private void OnDestroy()
        {
            _eventBus?.Unsubscribe<MonsterDamagedEvent>(OnMonsterDamaged);
        }

        private ImpactShard CreateShard(int index)
        {
            var go = new GameObject($"ImpactShard_{index + 1}");
            go.transform.SetParent(transform, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = _shardSprite;
            SortingLayerHelper.ApplyLayer(sr, SortingLayerHelper.VfxProjectilesId, 34);
            go.SetActive(false);

            return new ImpactShard
            {
                GameObject = go,
                Transform = go.transform,
                Renderer = sr
            };
        }

        private void OnMonsterDamaged(MonsterDamagedEvent evt)
        {
            if (!GameJuiceRuntime.ActiveConfig.EnableHitParticles) return;
            if (evt.DamageType == DamageType.BurnDot || evt.DamageType == DamageType.ShockDot) return;

            int frame = Time.frameCount;
            if (_lastSpawnFrame != frame)
            {
                _lastSpawnFrame = frame;
                _shardsThisFrame = 0;
            }
            if (_shardsThisFrame >= MaxShardsPerFrame) return;

            Vector2 origin = new Vector2(evt.Position.X, evt.Position.Y);
            Vector2 hitDir = new Vector2(evt.HitDirection.X, evt.HitDirection.Y);
            if (hitDir.sqrMagnitude < 0.001f) hitDir = Vector2.right;
            else hitDir.Normalize();

            int count;
            if (evt.WasBlockedByShield) count = 4;
            else if (evt.IsPoiseBreak || (evt.IsCritical && evt.IsKillingBlow)) count = 8;
            else if (evt.IsCritical || evt.WeightTier >= HitWeightTier.Heavy) count = 6;
            else count = 3;

            int remaining = MaxShardsPerFrame - _shardsThisFrame;
            if (count > remaining) count = remaining;
            if (count <= 0) return;
            _shardsThisFrame += count;

            ResolveColors(evt, out Color startCol, out Color endCol);
            float baseAngle = Mathf.Atan2(hitDir.y, hitDir.x) * Mathf.Rad2Deg;
            float spread = evt.WasBlockedByShield ? 75f : 50f;
            float speedMul = (evt.IsCritical || evt.IsPoiseBreak) ? 1.32f : 1.0f;

            for (int i = 0; i < count; i++)
            {
                var shard = _pool.Acquire(recycleOldestWhenFull: true);
                if (shard == null) break;

                float angleDeg = baseAngle + Random.Range(-spread, spread);
                float rad = angleDeg * Mathf.Deg2Rad;
                float speed = Random.Range(4.8f, 9.8f) * speedMul;

                shard.Position = origin + new Vector2(Mathf.Cos(rad), Mathf.Sin(rad)) * 0.12f;
                shard.Velocity = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad)) * speed;
                shard.Elapsed = 0f;
                shard.Lifetime = Random.Range(0.14f, 0.26f);
                shard.BaseScale = Random.Range(0.45f, 0.85f) * (evt.IsCritical ? 1.25f : 1.0f);
                shard.StartColor = startCol;
                shard.EndColor = endCol;

                shard.Transform.position = new Vector3(shard.Position.x, shard.Position.y, -0.35f);
                shard.Transform.rotation = Quaternion.Euler(0f, 0f, angleDeg);
                shard.Transform.localScale = new Vector3(shard.BaseScale * 1.6f, shard.BaseScale * 0.65f, 1f);
                shard.Renderer.color = startCol;
                shard.GameObject.SetActive(true);
            }
        }

        private static void ResolveColors(MonsterDamagedEvent evt, out Color startCol, out Color endCol)
        {
            if (evt.WasBlockedByShield)
            {
                startCol = new Color(0.85f, 0.96f, 1.0f, 1f);
                endCol = new Color(0.35f, 0.72f, 1.0f, 0f);
                return;
            }
            if (evt.IsPoiseBreak || evt.IsCritical)
            {
                startCol = new Color(1.0f, 0.98f, 0.65f, 1f);
                endCol = new Color(1.0f, 0.55f, 0.10f, 0f);
                return;
            }

            switch (evt.DamageType)
            {
                case DamageType.Fireball:
                case DamageType.ReactionOverload:
                case DamageType.ReactionMelt:
                    startCol = new Color(1.0f, 0.82f, 0.30f, 1f);
                    endCol = new Color(1.0f, 0.30f, 0.05f, 0f);
                    break;
                case DamageType.Ice:
                case DamageType.ReactionSuperconduct:
                    startCol = new Color(0.85f, 0.98f, 1.0f, 1f);
                    endCol = new Color(0.25f, 0.78f, 1.0f, 0f);
                    break;
                case DamageType.Lightning:
                    startCol = new Color(1.0f, 1.0f, 0.70f, 1f);
                    endCol = new Color(0.65f, 0.85f, 1.0f, 0f);
                    break;
                default:
                    startCol = Color.white;
                    endCol = new Color(1.0f, 0.85f, 0.45f, 0f);
                    break;
            }
        }

        private void Update()
        {
            if (_pool.ActiveCount == 0) return;
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            float drag = Mathf.Exp(-7.5f * dt);
            for (int i = _pool.ActiveCount - 1; i >= 0; i--)
            {
                var s = _pool[i];
                s.Elapsed += dt;
                if (s.Elapsed >= s.Lifetime)
                {
                    s.GameObject.SetActive(false);
                    _pool.ReleaseAt(i);
                    continue;
                }

                float t = s.Elapsed / s.Lifetime;
                s.Velocity.y -= 11.5f * dt;
                s.Velocity *= drag;
                s.Position += s.Velocity * dt;

                s.Transform.position = new Vector3(s.Position.x, s.Position.y, -0.35f);
                float spd = s.Velocity.magnitude;
                if (spd > 0.2f)
                {
                    float ang = Mathf.Atan2(s.Velocity.y, s.Velocity.x) * Mathf.Rad2Deg;
                    s.Transform.rotation = Quaternion.Euler(0f, 0f, ang);
                }

                float stretchX = Mathf.Clamp(spd * 0.22f, 0.55f, 2.2f) * s.BaseScale * (1f - t * 0.45f);
                float thickY = s.BaseScale * Mathf.Lerp(0.70f, 0.18f, t);
                s.Transform.localScale = new Vector3(stretchX, thickY, 1f);
                s.Renderer.color = Color.Lerp(s.StartColor, s.EndColor, t);
            }
        }

        private static Sprite CreateShardStreakSprite()
        {
            const int w = 8;
            const int h = 4;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            Color[] pixels = new Color[w * h];
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    bool inside = (y == 1 || y == 2) || (x >= 2 && x <= 5);
                    pixels[y * w + x] = inside ? Color.white : Color.clear;
                }
            }
            tex.SetPixels(pixels);
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 16f);
        }
    }
}
