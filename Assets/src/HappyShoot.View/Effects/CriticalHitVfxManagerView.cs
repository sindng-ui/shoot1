using UnityEngine;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.Spatial;
using HappyShoot.View.Utils;

namespace HappyShoot.View.Effects
{
    /// <summary>
    /// Lightweight, zero-allocation visual effects manager for impactful Critical Strike Starburst VFX.
    /// Strictly modular and under 500 lines.
    /// </summary>
    public class CriticalHitVfxManagerView : MonoBehaviour
    {
        private class CritVfxItem
        {
            public GameObject GameObject;
            public Transform Transform;
            public SpriteRenderer Renderer;
            public float RemainingTime;
            public float Duration;
            public float BaseScale;
            public bool IsActive;
        }

        private const int MaxPoolCapacity = 64;
        private const int MaxSpawnsPerFrame = 8;
        private readonly PooledActiveList<CritVfxItem> _pool = new PooledActiveList<CritVfxItem>(32);
        private EventBus _eventBus;
        private static Sprite _sparkSprite;
        private int _lastSpawnFrame = -1;
        private int _spawnsThisFrame;

        public void Initialize(EventBus eventBus)
        {
            _eventBus = eventBus;
            _eventBus?.Subscribe<MonsterDamagedEvent>(OnMonsterDamaged);

            if (_sparkSprite == null)
            {
                _sparkSprite = SpriteAtlasProvider.TryGetSprite("vfx_crit_starburst") ?? CreateCritSparkSprite();
            }

            _pool.Prewarm(32, CreateNewItem);
        }

        private void OnDestroy()
        {
            _eventBus?.Unsubscribe<MonsterDamagedEvent>(OnMonsterDamaged);
        }

        private void OnMonsterDamaged(MonsterDamagedEvent evt)
        {
            if (evt.IsCritical || evt.IsPoiseBreak)
            {
                SpawnCritVfx(evt.Position);

                bool allowGlobalHitStop = evt.IsPoiseBreak
                    || (evt.IsCritical && evt.IsKillingBlow && evt.WeightTier >= Domain.Combat.HitWeightTier.Ultimate);
                if (allowGlobalHitStop)
                {
                    var expCfg = Config.SkillConfigRepository.Instance.GetConfig()?.Exp;
                    if (expCfg == null || expCfg.EnableHitStop)
                    {
                        float duration = expCfg != null ? Mathf.Min(expCfg.HitStopDuration, 0.045f) : 0.036f;
                        float slowScale = evt.IsPoiseBreak ? 0.22f : 0.35f;
                        var tier = evt.IsPoiseBreak ? Utils.HitStopTier.Heavy : Utils.HitStopTier.Light;
                        Utils.HitStopManager.Instance?.TriggerTieredHitStop(tier, duration, slowScale);
                    }
                }

                if (evt.IsKillingBlow && evt.IsPoiseBreak && evt.WeightTier >= Domain.Combat.HitWeightTier.Heavy)
                {
                    Utils.HitStopManager.Instance?.TriggerFinisherSlowMo(-1f, 0.16f, bypassCooldown: false);
                }
            }
        }

        public void SpawnCritVfx(Vector2D position)
        {
            int frame = Time.frameCount;
            if (_lastSpawnFrame != frame)
            {
                _lastSpawnFrame = frame;
                _spawnsThisFrame = 0;
            }
            if (_spawnsThisFrame >= MaxSpawnsPerFrame) return;
            _spawnsThisFrame++;

            var item = _pool.TotalCreated < MaxPoolCapacity
                ? _pool.Acquire(CreateNewItem)
                : _pool.Acquire(recycleOldestWhenFull: true);
            if (item == null) return;

            item.Transform.position = new Vector3(position.X, position.Y, -0.5f);
            item.Transform.rotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
            item.Duration = 0.18f;
            item.RemainingTime = item.Duration;
            item.BaseScale = Random.Range(1.8f, 2.3f);
            item.Transform.localScale = Vector3.one * (item.BaseScale * 0.4f);
            item.Renderer.color = new Color(1f, 0.95f, 0.35f, 1f);
            item.GameObject.SetActive(true);
            item.IsActive = true;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f || _pool.ActiveCount == 0) return;

            for (int i = _pool.ActiveCount - 1; i >= 0; i--)
            {
                var item = _pool[i];
                item.RemainingTime -= dt;
                if (item.RemainingTime <= 0f)
                {
                    item.IsActive = false;
                    item.GameObject.SetActive(false);
                    _pool.ReleaseAt(i);
                    continue;
                }

                float progress = 1f - (item.RemainingTime / item.Duration);
                float scale = progress < 0.3f
                    ? Mathf.Lerp(item.BaseScale * 0.4f, item.BaseScale * 1.35f, progress / 0.3f)
                    : Mathf.Lerp(item.BaseScale * 1.35f, item.BaseScale * 0.9f, (progress - 0.3f) / 0.7f);
                float alpha = progress < 0.2f ? 1f : Mathf.Lerp(1f, 0f, (progress - 0.2f) / 0.8f);

                item.Transform.localScale = Vector3.one * scale;
                item.Renderer.color = new Color(1f, 0.90f, 0.25f, alpha);
            }
        }

        private CritVfxItem CreateNewItem(int index)
        {
            var go = new GameObject($"CritSpark_{index + 1}");
            go.transform.SetParent(transform, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = _sparkSprite;
            Utils.SortingLayerHelper.ApplyLayer(sr, Utils.SortingLayerHelper.VfxProjectilesId, 35);
            go.SetActive(false);

            return new CritVfxItem
            {
                GameObject = go,
                Transform = go.transform,
                Renderer = sr,
                IsActive = false
            };
        }

        private static Sprite CreateCritSparkSprite()
        {
            int size = 64;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            Color[] pixels = new Color[size * size];
            for (int i = 0; i < pixels.Length; i++) pixels[i] = Color.clear;

            int cx = size / 2;
            int cy = size / 2;

            Color coreWhite = Color.white;
            Color neonGold = new Color(1.0f, 0.85f, 0.15f, 1f);
            Color outerOrange = new Color(1.0f, 0.50f, 0.05f, 0.8f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    int dx = Mathf.Abs(x - cx);
                    int dy = Mathf.Abs(y - cy);

                    // 1. Primary Cross Beam (Horizontal & Vertical)
                    float crossVal = 0f;
                    if (dx < 3 && dy < 28) crossVal = Mathf.Max(crossVal, 1f - (float)dy / 28f);
                    if (dy < 3 && dx < 28) crossVal = Mathf.Max(crossVal, 1f - (float)dx / 28f);

                    // 2. Secondary Diagonal Spark (X-shape)
                    int diagDist = Mathf.Abs(dx - dy);
                    int maxDist = Mathf.Max(dx, dy);
                    float diagVal = 0f;
                    if (diagDist < 3 && maxDist < 18) diagVal = 1f - (float)maxDist / 18f;

                    // 3. Central Radial Glow
                    float radialDist = Mathf.Sqrt(dx * dx + dy * dy);
                    float radialVal = radialDist <= 7f ? 1f - radialDist / 7f : 0f;

                    float combined = Mathf.Clamp01(crossVal * 1.2f + diagVal * 0.8f + radialVal * 1.5f);
                    if (combined > 0.05f)
                    {
                        if (radialDist <= 2.5f)
                        {
                            pixels[y * size + x] = Color.Lerp(neonGold, coreWhite, 1f - radialDist / 2.5f);
                        }
                        else if (combined > 0.6f)
                        {
                            pixels[y * size + x] = neonGold;
                        }
                        else
                        {
                            Color c = outerOrange;
                            c.a = combined;
                            pixels[y * size + x] = c;
                        }
                    }
                }
            }

            tex.SetPixels(pixels);
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 32);
        }
    }
}
