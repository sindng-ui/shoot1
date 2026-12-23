using UnityEngine;
using HappyShoot.Domain.Combat;
using HappyShoot.Domain.Events;
using HappyShoot.View.Utils;

namespace HappyShoot.View.Effects
{
    /// <summary>
    /// Zero-GC O(1) pooled Ranged Muzzle/Cast Flash (24 slots) & Projectile Tracer Streak (32 slots).
    /// Enhances firing juice for Ranger arrows and Wizard spell casts without blur or allocations.
    /// </summary>
    public sealed class MuzzleAndTracerVfxView : MonoBehaviour
    {
        private sealed class FlashSlot
        {
            public GameObject Go;
            public Transform Tf;
            public SpriteRenderer Sr;
            public float Elapsed;
            public float Duration;
            public float StartScale;
            public float EndScale;
            public Color BaseColor;
        }

        private sealed class TracerSlot
        {
            public GameObject Go;
            public Transform Tf;
            public SpriteRenderer Sr;
            public Vector2 Origin;
            public Vector2 Dir;
            public float Speed;
            public float Elapsed;
            public float Duration;
            public float Length;
            public Color BaseColor;
        }

        private const int FlashPoolSize = 24;
        private const int TracerPoolSize = 32;

        private readonly PooledActiveList<FlashSlot> _flashPool = new PooledActiveList<FlashSlot>(FlashPoolSize);
        private readonly PooledActiveList<TracerSlot> _tracerPool = new PooledActiveList<TracerSlot>(TracerPoolSize);

        private EventBus _eventBus;
        private static Sprite _flashSprite;
        private static Sprite _tracerSprite;

        public void Initialize(EventBus eventBus)
        {
            _eventBus = eventBus;
            if (_flashSprite == null) _flashSprite = CreateMuzzleStarSprite();
            if (_tracerSprite == null) _tracerSprite = CreateTracerBeamSprite();

            _flashPool.Prewarm(FlashPoolSize, CreateFlashSlot);
            _tracerPool.Prewarm(TracerPoolSize, CreateTracerSlot);

            if (_eventBus == null) return;
            _eventBus.Subscribe<PiercingArrowExecutedEvent>(OnPiercingArrow);
            _eventBus.Subscribe<StormBowExecutedEvent>(OnStormBow);
            _eventBus.Subscribe<FireballLaunchedEvent>(OnFireballLaunched);
            _eventBus.Subscribe<MeteorStrikeLaunchedEvent>(OnMeteorLaunched);
            _eventBus.Subscribe<ChainLightningExecutedEvent>(OnChainLightning);
            _eventBus.Subscribe<GigastormLightningExecutedEvent>(OnGigastormLightning);
        }

        private void OnDestroy()
        {
            if (_eventBus == null) return;
            _eventBus.Unsubscribe<PiercingArrowExecutedEvent>(OnPiercingArrow);
            _eventBus.Unsubscribe<StormBowExecutedEvent>(OnStormBow);
            _eventBus.Unsubscribe<FireballLaunchedEvent>(OnFireballLaunched);
            _eventBus.Unsubscribe<MeteorStrikeLaunchedEvent>(OnMeteorLaunched);
            _eventBus.Unsubscribe<ChainLightningExecutedEvent>(OnChainLightning);
            _eventBus.Unsubscribe<GigastormLightningExecutedEvent>(OnGigastormLightning);
        }

        private FlashSlot CreateFlashSlot(int index)
        {
            var go = new GameObject($"MuzzleFlash_{index + 1}");
            go.transform.SetParent(transform, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = _flashSprite;
            SortingLayerHelper.ApplyLayer(sr, SortingLayerHelper.VfxProjectilesId, 33);
            go.SetActive(false);
            return new FlashSlot { Go = go, Tf = go.transform, Sr = sr };
        }

        private TracerSlot CreateTracerSlot(int index)
        {
            var go = new GameObject($"ArrowTracer_{index + 1}");
            go.transform.SetParent(transform, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = _tracerSprite;
            SortingLayerHelper.ApplyLayer(sr, SortingLayerHelper.VfxProjectilesId, 12);
            go.SetActive(false);
            return new TracerSlot { Go = go, Tf = go.transform, Sr = sr };
        }

        private void OnPiercingArrow(PiercingArrowExecutedEvent evt)
        {
            if (!GameJuiceRuntime.ActiveConfig.EnableRangedMuzzleAndTracer) return;
            Vector2 dir = new Vector2(evt.TargetDirection.X, evt.TargetDirection.Y);
            if (dir.sqrMagnitude < 0.001f) dir = Vector2.right;
            else dir.Normalize();

            Vector2 muzzle = new Vector2(evt.Origin.X, evt.Origin.Y) + dir * 0.42f;
            Color gold = new Color(1.0f, 0.94f, 0.55f, 0.95f);
            SpawnFlash(muzzle, gold, 0.55f, 0.95f, 0.065f);
            SpawnTracer(muzzle, dir, gold, speed: 24f, length: 1.55f, duration: 0.09f);
        }

        private void OnStormBow(StormBowExecutedEvent evt)
        {
            if (!GameJuiceRuntime.ActiveConfig.EnableRangedMuzzleAndTracer) return;
            Vector2 dir = new Vector2(evt.TargetDirection.X, evt.TargetDirection.Y);
            if (dir.sqrMagnitude < 0.001f) dir = Vector2.right;
            else dir.Normalize();

            Vector2 muzzle = new Vector2(evt.Origin.X, evt.Origin.Y) + dir * 0.46f;
            Color cyan = new Color(0.35f, 0.98f, 1.0f, 1.0f);
            SpawnFlash(muzzle, cyan, 0.75f, 1.35f, 0.08f);
            SpawnTracer(muzzle, dir, cyan, speed: 28f, length: 2.1f, duration: 0.10f);
        }

        private void OnFireballLaunched(FireballLaunchedEvent evt)
        {
            if (!GameJuiceRuntime.ActiveConfig.EnableRangedMuzzleAndTracer) return;
            Vector2 origin = new Vector2(evt.StartPosition.X, evt.StartPosition.Y);
            SpawnFlash(origin, new Color(1.0f, 0.65f, 0.20f, 0.95f), 0.65f, 1.25f, 0.08f);
        }

        private void OnMeteorLaunched(MeteorStrikeLaunchedEvent evt)
        {
            if (!GameJuiceRuntime.ActiveConfig.EnableRangedMuzzleAndTracer) return;
            Vector2 origin = new Vector2(evt.StartPosition.X, evt.StartPosition.Y);
            SpawnFlash(origin, new Color(1.0f, 0.42f, 0.12f, 1.0f), 0.90f, 1.65f, 0.095f);
        }

        private void OnChainLightning(ChainLightningExecutedEvent evt)
        {
            if (!GameJuiceRuntime.ActiveConfig.EnableRangedMuzzleAndTracer) return;
            Vector2 origin = new Vector2(evt.StartPosition.X, evt.StartPosition.Y);
            SpawnFlash(origin, new Color(0.65f, 0.95f, 1.0f, 0.95f), 0.70f, 1.30f, 0.075f);
        }

        private void OnGigastormLightning(GigastormLightningExecutedEvent evt)
        {
            if (!GameJuiceRuntime.ActiveConfig.EnableRangedMuzzleAndTracer) return;
            Vector2 origin = new Vector2(evt.StartPosition.X, evt.StartPosition.Y);
            SpawnFlash(origin, new Color(0.80f, 0.98f, 1.0f, 1.0f), 0.95f, 1.75f, 0.09f);
        }

        private void SpawnFlash(Vector2 pos, Color col, float startScale, float endScale, float duration)
        {
            var slot = _flashPool.Acquire(recycleOldestWhenFull: true);
            if (slot == null) return;

            slot.Elapsed = 0f;
            slot.Duration = duration;
            slot.StartScale = startScale;
            slot.EndScale = endScale;
            slot.BaseColor = col;

            slot.Tf.position = new Vector3(pos.x, pos.y, -0.3f);
            slot.Tf.rotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 90f));
            slot.Tf.localScale = Vector3.one * startScale;
            slot.Sr.color = col;
            slot.Go.SetActive(true);
        }

        private void SpawnTracer(Vector2 origin, Vector2 dir, Color col, float speed, float length, float duration)
        {
            var slot = _tracerPool.Acquire(recycleOldestWhenFull: true);
            if (slot == null) return;

            slot.Origin = origin;
            slot.Dir = dir;
            slot.Speed = speed;
            slot.Elapsed = 0f;
            slot.Duration = duration;
            slot.Length = length;
            slot.BaseColor = col;

            float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
            slot.Tf.position = new Vector3(origin.x, origin.y, -0.25f);
            slot.Tf.rotation = Quaternion.Euler(0f, 0f, angle);
            slot.Tf.localScale = new Vector3(length, 0.16f, 1f);
            slot.Sr.color = col;
            slot.Go.SetActive(true);
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            for (int i = _flashPool.ActiveCount - 1; i >= 0; i--)
            {
                var f = _flashPool[i];
                f.Elapsed += dt;
                if (f.Elapsed >= f.Duration)
                {
                    f.Go.SetActive(false);
                    _flashPool.ReleaseAt(i);
                    continue;
                }

                float t = f.Elapsed / f.Duration;
                f.Tf.localScale = Vector3.one * Mathf.Lerp(f.StartScale, f.EndScale, t);
                Color c = f.BaseColor;
                c.a = (1f - t) * f.BaseColor.a;
                f.Sr.color = c;
            }

            for (int i = _tracerPool.ActiveCount - 1; i >= 0; i--)
            {
                var tr = _tracerPool[i];
                tr.Elapsed += dt;
                if (tr.Elapsed >= tr.Duration)
                {
                    tr.Go.SetActive(false);
                    _tracerPool.ReleaseAt(i);
                    continue;
                }

                float t = tr.Elapsed / tr.Duration;
                Vector2 curPos = tr.Origin + tr.Dir * (tr.Speed * tr.Elapsed);
                tr.Tf.position = new Vector3(curPos.x, curPos.y, -0.25f);
                tr.Tf.localScale = new Vector3(tr.Length * (1f + t * 0.45f), Mathf.Lerp(0.18f, 0.03f, t), 1f);
                Color c = tr.BaseColor;
                c.a = (1f - t) * 0.85f;
                tr.Sr.color = c;
            }
        }

        private static Sprite CreateMuzzleStarSprite()
        {
            const int size = 16;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            Color[] pixels = new Color[size * size];
            int c = size / 2;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    int dx = Mathf.Abs(x - c);
                    int dy = Mathf.Abs(y - c);
                    float cross = (dx <= 1 && dy <= 7) ? (1f - dy / 8f) : ((dy <= 1 && dx <= 7) ? (1f - dx / 8f) : 0f);
                    float core = Mathf.Max(0f, 1f - Mathf.Sqrt(dx * dx + dy * dy) / 3.5f);
                    float a = Mathf.Clamp01(Mathf.Max(cross, core));
                    pixels[y * size + x] = a > 0.05f ? new Color(1f, 1f, 1f, a) : Color.clear;
                }
            }
            tex.SetPixels(pixels);
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 20f);
        }

        private static Sprite CreateTracerBeamSprite()
        {
            const int w = 16;
            const int h = 4;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
            Color[] pixels = new Color[w * h];
            for (int y = 0; y < h; y++)
            {
                float vy = 1f - Mathf.Abs((y + 0.5f) / h - 0.5f) * 2f;
                for (int x = 0; x < w; x++)
                {
                    float vx = (float)(x + 1) / w;
                    pixels[y * w + x] = new Color(1f, 1f, 1f, vx * vy);
                }
            }
            tex.SetPixels(pixels);
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.0f, 0.5f), 16f);
        }
    }
}
