using System.Collections.Generic;
using UnityEngine;
using HappyShoot.View.Utils;

namespace HappyShoot.View.Projectiles
{
    /// <summary>
    /// Dedicated High-Impact VFX Presentation for Glacial Cataclysm's Shatter Burst.
    /// Features:
    /// 1. Radiant Central Permafrost Flash (Expanding white-cyan diamond flare).
    /// 2. Massive Ice Nova Shockwave Ring expanding rapidly to 1.3x zone radius.
    /// 3. 16 High-Velocity Ice Shards bursting outward in all directions with dynamic rotation and fade.
    /// 100% Zero-GC prewarmed pooling, strictly under 300 lines.
    /// </summary>
    public class GlacialCataclysmShatterFxView : MonoBehaviour
    {
        private class ShardItem
        {
            public Transform Transform;
            public SpriteRenderer Renderer;
            public Vector3 Velocity;
            public float RotSpeed;
            public float BaseScale;
        }

        private class ShatterInstance
        {
            public GameObject RootGo;
            public Transform RootTransform;
            public bool IsActive;
            public float Timer;
            public float MaxDuration;

            public Transform FlashTransform;
            public SpriteRenderer FlashRenderer;

            public Transform ShockwaveTransform;
            public SpriteRenderer ShockwaveRenderer;
            public float TargetRadius;

            public readonly List<ShardItem> Shards = new List<ShardItem>(16);
        }

        private const int PoolSize = 4;
        private const int ShardsPerInstance = 16;
        private readonly List<ShatterInstance> _pool = new List<ShatterInstance>(PoolSize);

        private Sprite _icicleSprite;
        private Sprite _shockwaveSprite;
        private Sprite _flashSprite;

        public void Initialize()
        {
            _icicleSprite = BlizzardSpriteHelper.GetOrCreateIcicleSprite();
            _shockwaveSprite = CustomSkillSpriteLoader.GetOrCreateFrostNovaRingSprite() ?? BlizzardSpriteHelper.GetOrCreateRuneCircleSprite();
            _flashSprite = SpriteHelper.GetOrCreateDiamondSprite() ?? SpriteHelper.GetOrCreateWhiteSprite();

            PrewarmPool();
        }

        private void PrewarmPool()
        {
            for (int i = 0; i < PoolSize; i++)
            {
                var instGo = new GameObject($"ShatterInstance_{i}");
                instGo.transform.SetParent(transform, false);

                var instance = new ShatterInstance
                {
                    RootGo = instGo,
                    RootTransform = instGo.transform,
                    IsActive = false,
                    MaxDuration = 0.55f
                };

                // 1. Central Diamond Flash
                var flashGo = new GameObject("CoreFlash");
                flashGo.transform.SetParent(instGo.transform, false);
                var flashSr = flashGo.AddComponent<SpriteRenderer>();
                flashSr.sprite = _flashSprite;
                flashSr.color = new Color(0.85f, 0.98f, 1f, 1f);
                Utils.SortingLayerHelper.ApplyLayer(flashSr, Utils.SortingLayerHelper.VfxProjectilesId, 30);
                instance.FlashTransform = flashGo.transform;
                instance.FlashRenderer = flashSr;

                // 2. Expanding Ice Nova Shockwave Ring
                var ringGo = new GameObject("ShockwaveRing");
                ringGo.transform.SetParent(instGo.transform, false);
                var ringSr = ringGo.AddComponent<SpriteRenderer>();
                ringSr.sprite = _shockwaveSprite;
                ringSr.color = new Color(0.60f, 0.92f, 1f, 0.95f);
                Utils.SortingLayerHelper.ApplyLayer(ringSr, Utils.SortingLayerHelper.VfxProjectilesId, 29);
                instance.ShockwaveTransform = ringGo.transform;
                instance.ShockwaveRenderer = ringSr;

                // 3. 16 Flying Shards
                for (int s = 0; s < ShardsPerInstance; s++)
                {
                    var shardGo = new GameObject($"Shard_{s}");
                    shardGo.transform.SetParent(instGo.transform, false);
                    var shardSr = shardGo.AddComponent<SpriteRenderer>();
                    shardSr.sprite = _icicleSprite;
                    shardSr.color = new Color(0.80f, 0.96f, 1f, 1f);
                    Utils.SortingLayerHelper.ApplyLayer(shardSr, Utils.SortingLayerHelper.VfxProjectilesId, 31);

                    instance.Shards.Add(new ShardItem
                    {
                        Transform = shardGo.transform,
                        Renderer = shardSr,
                        BaseScale = 1.8f
                    });
                }

                instGo.SetActive(false);
                _pool.Add(instance);
            }
        }

        public void PlayShatter(Vector3 center, float radius)
        {
            ShatterInstance target = null;
            for (int i = 0; i < _pool.Count; i++)
            {
                if (!_pool[i].IsActive)
                {
                    target = _pool[i];
                    break;
                }
            }
            if (target == null) target = _pool[0]; // Recycle oldest

            target.IsActive = true;
            target.Timer = 0f;
            target.TargetRadius = radius * 1.35f;
            target.RootTransform.position = center;
            target.RootGo.SetActive(true);

            // Setup Core Flash
            target.FlashTransform.localScale = Vector3.one * (radius * 0.85f);
            target.FlashTransform.localRotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 90f));
            target.FlashRenderer.color = new Color(0.90f, 0.98f, 1f, 1f);
            target.FlashTransform.gameObject.SetActive(true);

            // Setup Shockwave Ring (Y: 0.64x perspective)
            target.ShockwaveTransform.localScale = new Vector3(0.5f, 0.5f * 0.64f, 1f);
            target.ShockwaveRenderer.color = new Color(0.65f, 0.95f, 1f, 1.0f);
            target.ShockwaveTransform.gameObject.SetActive(true);

            // Setup 16 Flying Shards in all 360 directions
            for (int s = 0; s < target.Shards.Count; s++)
            {
                var shard = target.Shards[s];
                float baseAngle = (s / (float)target.Shards.Count) * Mathf.PI * 2f;
                float angle = baseAngle + Random.Range(-0.12f, 0.12f);
                Vector3 dir = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle) * 0.64f, 0f).normalized;

                shard.Transform.localPosition = Vector3.zero;
                float scale = Random.Range(1.6f, 2.4f); // Large prominent shards!
                shard.BaseScale = scale;
                shard.Transform.localScale = Vector3.one * scale;
                shard.Transform.localRotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));

                float speed = Random.Range(14f, 22f); // High-velocity explosion!
                shard.Velocity = dir * speed;
                shard.RotSpeed = Random.Range(-720f, 720f);

                shard.Renderer.color = new Color(0.85f, 0.97f, 1f, 1f);
                shard.Transform.gameObject.SetActive(true);
            }
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            for (int i = 0; i < _pool.Count; i++)
            {
                var inst = _pool[i];
                if (!inst.IsActive) continue;

                inst.Timer += dt;
                float t = inst.Timer / inst.MaxDuration;

                if (t >= 1.0f)
                {
                    inst.IsActive = false;
                    inst.RootGo.SetActive(false);
                    continue;
                }

                // 1. Core Flash Animation (Rapid pop and fadeout in 0.20s)
                float flashT = Mathf.Clamp01(inst.Timer / 0.20f);
                float flashScale = Mathf.Lerp(inst.TargetRadius * 0.65f, inst.TargetRadius * 1.05f, flashT);
                inst.FlashTransform.localScale = Vector3.one * flashScale;
                Color fc = inst.FlashRenderer.color;
                fc.a = Mathf.Lerp(1.0f, 0.0f, flashT);
                inst.FlashRenderer.color = fc;

                // 2. Shockwave Ring Animation (Rapid expansion with Y 0.64 perspective)
                float ringT = Mathf.Clamp01(inst.Timer / 0.38f);
                float curRadius = Mathf.Lerp(0.5f, inst.TargetRadius * 2.0f, Mathf.Sqrt(ringT));
                inst.ShockwaveTransform.localScale = new Vector3(curRadius, curRadius * 0.64f, 1f);
                Color rc = inst.ShockwaveRenderer.color;
                rc.a = Mathf.Lerp(1.0f, 0.0f, ringT * ringT);
                inst.ShockwaveRenderer.color = rc;

                // 3. Flying Shards Animation (Fast travel, spin, and smooth alpha fade)
                float shardAlpha = t < 0.6f ? 1.0f : Mathf.Clamp01((1.0f - t) / 0.4f);
                for (int s = 0; s < inst.Shards.Count; s++)
                {
                    var shard = inst.Shards[s];
                    shard.Transform.position += shard.Velocity * dt;
                    shard.Transform.Rotate(0f, 0f, shard.RotSpeed * dt);

                    Color sc = shard.Renderer.color;
                    sc.a = shardAlpha;
                    shard.Renderer.color = sc;
                }
            }
        }
    }
}
