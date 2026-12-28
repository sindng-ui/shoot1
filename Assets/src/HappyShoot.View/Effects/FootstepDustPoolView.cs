using UnityEngine;
using HappyShoot.Domain.Events;
using HappyShoot.View.Background;
using HappyShoot.View.Utils;

namespace HappyShoot.View.Effects
{
    /// <summary>
    /// 32-slot O(1) pooled biome-aware footstep dust, dash spark, and blink/roll ring emitter (0-GC, Zero-Blur).
    /// Automatically tints footstep puffs for Act 1-2 Stone, Act 3 Volcano embers, and Act 4 Void motes.
    /// </summary>
    public sealed class FootstepDustPoolView : MonoBehaviour
    {
        public const int PoolCapacity = 32;

        private sealed class DustPuff
        {
            public GameObject Go;
            public Transform Tf;
            public SpriteRenderer Sr;
            public Vector3 Velocity;
            public float Age;
            public float Duration;
            public float StartScale;
            public float EndScale;
            public float SpinSpeed;
            public Color BaseColor;
            public bool IsRing;
        }

        private static FootstepDustPoolView _instance;
        public static FootstepDustPoolView Instance => _instance != null ? _instance : null;

        private static Sprite _dustSprite;
        private static Sprite _sparkSprite;
        private static Sprite _ringSprite;

        private PooledActiveList<DustPuff> _pool;
        private EventBus _eventBus;
        private GameAct _currentAct = GameAct.Act1;
        private uint _rngState = 0x51A7F31Cu;
        private bool _initialized;

        public int ActiveCount => _pool != null ? _pool.ActiveCount : 0;
        public int TotalCreated => _pool != null ? _pool.TotalCreated : 0;

        public void Initialize(EventBus eventBus = null)
        {
            if (eventBus != null && !ReferenceEquals(_eventBus, eventBus))
            {
                UnsubscribeEvents();
                _eventBus = eventBus;
                _eventBus.Subscribe<BiomeThemeChangedEvent>(OnBiomeThemeChanged);
                _eventBus.Subscribe<GameModeChangedEvent>(OnGameModeChanged);
            }

            if (_initialized) return;
            _initialized = true;
            _instance = this;

            EnsureSprites();
            _pool = new PooledActiveList<DustPuff>(PoolCapacity);
            _pool.Prewarm(PoolCapacity, CreatePuff);
        }

        private void OnBiomeThemeChanged(BiomeThemeChangedEvent evt) => _currentAct = evt.Act;
        private void OnGameModeChanged(GameModeChangedEvent evt) => _currentAct = evt.NewAct;

        private void UnsubscribeEvents()
        {
            if (_eventBus == null) return;
            _eventBus.Unsubscribe<BiomeThemeChangedEvent>(OnBiomeThemeChanged);
            _eventBus.Unsubscribe<GameModeChangedEvent>(OnGameModeChanged);
        }

        private void Awake()
        {
            if (_instance == null) _instance = this;
        }

        private void OnDestroy()
        {
            UnsubscribeEvents();
            if (_instance == this) _instance = null;
        }

        private DustPuff CreatePuff(int index)
        {
            var go = new GameObject($"FootstepDust_{index}");
            go.transform.SetParent(transform, false);
            var sr = go.AddComponent<SpriteRenderer>();
            SortingLayerHelper.ApplyLayer(sr, SortingLayerHelper.GroundDecalId, 4);
            go.SetActive(false);
            return new DustPuff { Go = go, Tf = go.transform, Sr = sr };
        }

        public void SpawnFootstepDust(Vector3 worldPos, Vector2 moveDir, float scale = 1.0f)
        {
            if (!_initialized) Initialize();

            GameAct act = _currentAct;
            Color col = ResolveBiomeDustColor(act);
            bool isVolcanoEmber = act == GameAct.Act3 && (NextFloat01() > 0.45f);

            Vector2 opposite = moveDir.sqrMagnitude > 0.001f ? -moveDir.normalized : Vector2.zero;
            float jitterX = (NextFloat01() - 0.5f) * 0.22f;
            float jitterY = (NextFloat01() - 0.5f) * 0.12f;
            float riseSpeed = act == GameAct.Act3 ? (0.85f + NextFloat01() * 0.55f) : (0.35f + NextFloat01() * 0.30f);

            Vector3 spawnPos = new Vector3(worldPos.x + jitterX, worldPos.y - 0.28f + jitterY, 0f);
            Vector3 vel = new Vector3(opposite.x * 0.65f + (NextFloat01() - 0.5f) * 0.35f, opposite.y * 0.35f + riseSpeed, 0f);
            float baseScale = (0.34f + NextFloat01() * 0.16f) * Mathf.Clamp(scale, 0.5f, 2.0f);

            SpawnInternal(
                spawnPos,
                vel,
                col,
                isVolcanoEmber ? _sparkSprite : _dustSprite,
                baseScale,
                baseScale * (isVolcanoEmber ? 0.35f : 1.55f),
                isVolcanoEmber ? 0.30f : 0.28f,
                (NextFloat01() - 0.5f) * 180f,
                isRing: false);
        }

        public void SpawnBurstDust(
            Vector3 worldPos,
            Vector2 dir,
            Color color,
            int count = 3,
            float speed = 1.6f,
            float scale = 1.0f,
            bool useSpark = false)
        {
            if (!_initialized) Initialize();

            int clampedCount = Mathf.Clamp(count, 1, 8);
            Vector2 baseDir = dir.sqrMagnitude > 0.001f ? dir.normalized : Vector2.up;
            float baseAngle = Mathf.Atan2(baseDir.y, baseDir.x);

            for (int i = 0; i < clampedCount; i++)
            {
                float spread = (NextFloat01() - 0.5f) * 1.45f;
                float ang = baseAngle + spread;
                float spd = speed * (0.65f + NextFloat01() * 0.70f);
                Vector3 vel = new Vector3(Mathf.Cos(ang) * spd, Mathf.Sin(ang) * spd + 0.32f, 0f);
                Vector3 offset = new Vector3((NextFloat01() - 0.5f) * 0.24f, -0.18f + (NextFloat01() - 0.5f) * 0.16f, 0f);
                float s0 = (0.34f + NextFloat01() * 0.14f) * Mathf.Clamp(scale, 0.4f, 2.2f);
                float s1 = useSpark ? (s0 * 0.25f) : (s0 * 1.65f);

                SpawnInternal(
                    worldPos + offset,
                    vel,
                    color,
                    useSpark ? _sparkSprite : _dustSprite,
                    s0,
                    s1,
                    useSpark ? 0.24f : 0.30f,
                    (NextFloat01() - 0.5f) * 260f,
                    isRing: false);
            }
        }

        public void SpawnRingPulse(
            Vector3 worldPos,
            Color color,
            float startScale = 0.45f,
            float endScale = 1.55f,
            float duration = 0.24f)
        {
            if (!_initialized) Initialize();

            SpawnInternal(
                new Vector3(worldPos.x, worldPos.y - 0.05f, 0f),
                Vector3.zero,
                color,
                _ringSprite,
                startScale,
                endScale,
                Mathf.Clamp(duration, 0.08f, 0.65f),
                95f,
                isRing: true);
        }

        private void SpawnInternal(
            Vector3 pos,
            Vector3 vel,
            Color color,
            Sprite sprite,
            float startScale,
            float endScale,
            float duration,
            float spinSpeed,
            bool isRing)
        {
            var puff = _pool.Acquire(null, recycleOldestWhenFull: true);
            if (puff == null) return;

            puff.Velocity = vel;
            puff.Age = 0f;
            puff.Duration = duration;
            puff.StartScale = startScale;
            puff.EndScale = endScale;
            puff.SpinSpeed = spinSpeed;
            puff.BaseColor = color;
            puff.IsRing = isRing;

            puff.Tf.position = pos;
            puff.Tf.localScale = Vector3.one * startScale;
            puff.Tf.localRotation = Quaternion.Euler(0f, 0f, NextFloat01() * 360f);
            puff.Sr.sprite = sprite;
            puff.Sr.color = color;
            SortingLayerHelper.ApplyLayer(
                puff.Sr,
                isRing ? SortingLayerHelper.ActorsId : SortingLayerHelper.GroundDecalId,
                isRing ? -4 : 5);
            if (!puff.Go.activeSelf) puff.Go.SetActive(true);
        }

        private void Update()
        {
            Tick(Time.deltaTime);
        }

        public void Tick(float dt)
        {
            if (_pool == null || _pool.ActiveCount == 0 || dt <= 0f) return;

            for (int i = _pool.ActiveCount - 1; i >= 0; i--)
            {
                var p = _pool[i];
                p.Age += dt;
                float u = p.Age / p.Duration;
                if (u >= 1f)
                {
                    p.Go.SetActive(false);
                    _pool.ReleaseAt(i);
                    continue;
                }

                if (!p.IsRing)
                {
                    p.Tf.position += p.Velocity * dt;
                    p.Velocity *= Mathf.Max(0f, 1f - dt * 4.5f);
                }

                float easeOut = 1f - ((1f - u) * (1f - u));
                float scale = Mathf.Lerp(p.StartScale, p.EndScale, easeOut);
                p.Tf.localScale = Vector3.one * scale;
                p.Tf.Rotate(0f, 0f, p.SpinSpeed * dt);

                Color c = p.BaseColor;
                c.a = p.BaseColor.a * (1f - (u * u));
                p.Sr.color = c;
            }
        }

        public static Color ResolveBiomeDustColor(GameAct act) => act switch
        {
            GameAct.Act2 => new Color(0.70f, 0.86f, 0.80f, 0.78f),
            GameAct.Act3 => new Color(1.00f, 0.48f, 0.22f, 0.88f),
            GameAct.Act4 => new Color(0.68f, 0.48f, 1.00f, 0.85f),
            _ => new Color(0.86f, 0.82f, 0.74f, 0.78f)
        };

        private float NextFloat01()
        {
            _rngState = (_rngState * 1664525u) + 1013904223u;
            return ((_rngState >> 8) & 0xFFFFu) / 65535f;
        }

        private static void EnsureSprites()
        {
            if (_dustSprite != null) return;
            _dustSprite = BuildPixelSprite("DustPuffPixel", 16, (x, y, cx, cy) =>
            {
                float d1 = Vector2.Distance(new Vector2(x, y), new Vector2(cx - 2f, cy - 0.5f));
                float d2 = Vector2.Distance(new Vector2(x, y), new Vector2(cx + 2.2f, cy - 0.8f));
                float d3 = Vector2.Distance(new Vector2(x, y), new Vector2(cx, cy + 1.8f));
                float d = Mathf.Min(d1, Mathf.Min(d2, d3));
                if (d > 4.4f) return Color.clear;
                return d < 2.7f ? Color.white : new Color(0.92f, 0.92f, 0.92f, 0.75f);
            });

            _sparkSprite = BuildPixelSprite("SparkDiamondPixel", 16, (x, y, cx, cy) =>
            {
                float md = Mathf.Abs(x - cx) + Mathf.Abs(y - cy);
                if (md > 5.2f) return Color.clear;
                return md < 2.6f ? Color.white : new Color(1f, 0.95f, 0.85f, 0.85f);
            });

            _ringSprite = BuildPixelSprite("RuneRingPixel", 16, (x, y, cx, cy) =>
            {
                float r = Vector2.Distance(new Vector2(x, y), new Vector2(cx, cy));
                if (r >= 4.9f && r <= 6.7f) return Color.white;
                return Color.clear;
            });
        }

        private static Sprite BuildPixelSprite(string name, int size, System.Func<int, int, float, float, Color> pixelFn)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = name,
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };
            float c = (size - 1) * 0.5f;
            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    pixels[y * size + x] = pixelFn(x, y, c, c);
                }
            }
            tex.SetPixels(pixels);
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 24f);
        }
    }
}
