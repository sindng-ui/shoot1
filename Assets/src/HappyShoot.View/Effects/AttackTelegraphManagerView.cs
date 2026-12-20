using UnityEngine;
using HappyShoot.Domain.Events;
using HappyShoot.View.Utils;

namespace HappyShoot.View.Effects
{
    /// <summary>
    /// Zero-GC pooled Attack Telegraph manager providing crystal-clear combat warnings:
    /// 1) Expanding fill-up Circle AoE rings (16 pool)
    /// 2) Directional Line / Laser lock-on strips (12 pool)
    /// 3) Directional Cone / Fan warning wedges (8 pool)
    /// All rendered on GroundDecal layer with high-contrast final 0.15s flash.
    /// </summary>
    public class AttackTelegraphManagerView : MonoBehaviour
    {
        public static AttackTelegraphManagerView Instance { get; private set; }

        private struct CircleTelegraph
        {
            public GameObject Root;
            public Transform OuterTf;
            public SpriteRenderer OuterSr;
            public Transform FillTf;
            public SpriteRenderer FillSr;
            public float Elapsed;
            public float Duration;
            public float Diameter;
            public Color BaseColor;
            public bool IsActive;
        }

        private struct LineTelegraph
        {
            public GameObject Root;
            public Transform Tf;
            public SpriteRenderer Sr;
            public float Elapsed;
            public float Duration;
            public float Length;
            public float Width;
            public Color BaseColor;
            public bool IsActive;
        }

        private struct ConeTelegraph
        {
            public GameObject Root;
            public Transform Tf;
            public SpriteRenderer Sr;
            public float Elapsed;
            public float Duration;
            public float Radius;
            public float ArcScaleY;
            public Color BaseColor;
            public bool IsActive;
        }

        private const int CirclePoolSize = 16;
        private const int LinePoolSize = 12;
        private const int ConePoolSize = 8;

        private readonly CircleTelegraph[] _circles = new CircleTelegraph[CirclePoolSize];
        private readonly LineTelegraph[] _lines = new LineTelegraph[LinePoolSize];
        private readonly ConeTelegraph[] _cones = new ConeTelegraph[ConePoolSize];

        private EventBus _eventBus;
        private Sprite _circleSprite;
        private Sprite _coneSprite;
        private Sprite _lineSprite;

        private void Awake()
        {
            if (Instance == null) Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void Initialize(EventBus eventBus)
        {
            _eventBus = eventBus;
            _circleSprite = SpriteAtlasProvider.TryGetSprite("telegraph_circle") ?? SpriteHelper.GetOrCreateWarningCircleSprite(64);
            _coneSprite = SpriteAtlasProvider.TryGetSprite("telegraph_cone") ?? CreateFallbackConeSprite();
            _lineSprite = CreateLineSprite();

            PrewarmCircles();
            PrewarmLines();
            PrewarmCones();
        }

        private void PrewarmCircles()
        {
            for (int i = 0; i < CirclePoolSize; i++)
            {
                var root = new GameObject($"TelegraphCircle_{i}");
                root.transform.SetParent(transform, false);

                var outerSr = root.AddComponent<SpriteRenderer>();
                outerSr.sprite = _circleSprite;
                SortingLayerHelper.ApplyLayer(outerSr, SortingLayerHelper.GroundDecalId, 20);

                var fillGo = new GameObject("Fill");
                fillGo.transform.SetParent(root.transform, false);
                var fillSr = fillGo.AddComponent<SpriteRenderer>();
                fillSr.sprite = _circleSprite;
                SortingLayerHelper.ApplyLayer(fillSr, SortingLayerHelper.GroundDecalId, 21);

                root.SetActive(false);
                _circles[i] = new CircleTelegraph
                {
                    Root = root,
                    OuterTf = root.transform,
                    OuterSr = outerSr,
                    FillTf = fillGo.transform,
                    FillSr = fillSr,
                    IsActive = false
                };
            }
        }

        private void PrewarmLines()
        {
            for (int i = 0; i < LinePoolSize; i++)
            {
                var root = new GameObject($"TelegraphLine_{i}");
                root.transform.SetParent(transform, false);
                var sr = root.AddComponent<SpriteRenderer>();
                sr.sprite = _lineSprite;
                SortingLayerHelper.ApplyLayer(sr, SortingLayerHelper.GroundDecalId, 20);
                root.SetActive(false);

                _lines[i] = new LineTelegraph
                {
                    Root = root,
                    Tf = root.transform,
                    Sr = sr,
                    IsActive = false
                };
            }
        }

        private void PrewarmCones()
        {
            for (int i = 0; i < ConePoolSize; i++)
            {
                var root = new GameObject($"TelegraphCone_{i}");
                root.transform.SetParent(transform, false);
                var sr = root.AddComponent<SpriteRenderer>();
                sr.sprite = _coneSprite;
                SortingLayerHelper.ApplyLayer(sr, SortingLayerHelper.GroundDecalId, 20);
                root.SetActive(false);

                _cones[i] = new ConeTelegraph
                {
                    Root = root,
                    Tf = root.transform,
                    Sr = sr,
                    IsActive = false
                };
            }
        }

        public void SpawnCircleTelegraph(Vector2 pos, float radius, float duration, Color color, bool playSound = true)
        {
            if (duration <= 0.02f || radius <= 0.05f) return;

            int slot = -1;
            for (int i = 0; i < CirclePoolSize; i++)
            {
                if (!_circles[i].IsActive) { slot = i; break; }
            }
            if (slot < 0) slot = 0;

            ref var c = ref _circles[slot];
            c.IsActive = true;
            c.Elapsed = 0f;
            c.Duration = duration;
            c.Diameter = radius * 2.0f;
            c.BaseColor = color;

            c.OuterTf.position = new Vector3(pos.x, pos.y, 0f);
            c.OuterTf.localScale = new Vector3(c.Diameter, c.Diameter, 1f);
            c.OuterSr.color = new Color(color.r, color.g, color.b, 0.72f);

            c.FillTf.localScale = Vector3.one * 0.05f;
            c.FillSr.color = new Color(color.r, color.g, color.b, 0.35f);
            c.Root.SetActive(true);

            if (playSound) _eventBus?.Publish(new PlaySoundEvent(SoundEffectType.TelegraphWarning, 0.65f));
        }

        public void SpawnLineTelegraph(Vector2 origin, Vector2 dir, float length, float width, float duration, Color color, bool playSound = true)
        {
            if (duration <= 0.02f || length <= 0.1f) return;

            int slot = -1;
            for (int i = 0; i < LinePoolSize; i++)
            {
                if (!_lines[i].IsActive) { slot = i; break; }
            }
            if (slot < 0) slot = 0;

            Vector2 normDir = dir.sqrMagnitude > 0.0001f ? dir.normalized : Vector2.right;
            float angleDeg = Mathf.Atan2(normDir.y, normDir.x) * Mathf.Rad2Deg;

            ref var l = ref _lines[slot];
            l.IsActive = true;
            l.Elapsed = 0f;
            l.Duration = duration;
            l.Length = length;
            l.Width = Mathf.Max(0.15f, width);
            l.BaseColor = color;

            l.Tf.position = new Vector3(origin.x, origin.y, 0f);
            l.Tf.rotation = Quaternion.Euler(0f, 0f, angleDeg);
            l.Tf.localScale = new Vector3(length, l.Width * 0.35f, 1f);
            l.Sr.color = new Color(color.r, color.g, color.b, 0.65f);
            l.Root.SetActive(true);

            if (playSound) _eventBus?.Publish(new PlaySoundEvent(SoundEffectType.TelegraphWarning, 0.60f));
        }

        public void SpawnConeTelegraph(Vector2 origin, Vector2 dir, float radius, float arcDegrees, float duration, Color color, bool playSound = true)
        {
            if (duration <= 0.02f || radius <= 0.1f) return;

            int slot = -1;
            for (int i = 0; i < ConePoolSize; i++)
            {
                if (!_cones[i].IsActive) { slot = i; break; }
            }
            if (slot < 0) slot = 0;

            Vector2 normDir = dir.sqrMagnitude > 0.0001f ? dir.normalized : Vector2.right;
            float angleDeg = Mathf.Atan2(normDir.y, normDir.x) * Mathf.Rad2Deg;

            ref var cn = ref _cones[slot];
            cn.IsActive = true;
            cn.Elapsed = 0f;
            cn.Duration = duration;
            cn.Radius = radius;
            cn.ArcScaleY = Mathf.Clamp(arcDegrees / 120f, 0.35f, 1.6f);
            cn.BaseColor = color;

            cn.Tf.position = new Vector3(origin.x, origin.y, 0f);
            cn.Tf.rotation = Quaternion.Euler(0f, 0f, angleDeg);
            cn.Tf.localScale = new Vector3(radius, radius * cn.ArcScaleY, 1f);
            cn.Sr.color = new Color(color.r, color.g, color.b, 0.50f);
            cn.Root.SetActive(true);

            if (playSound) _eventBus?.Publish(new PlaySoundEvent(SoundEffectType.TelegraphWarning, 0.65f));
        }

        public void ClearAll()
        {
            for (int i = 0; i < CirclePoolSize; i++)
            {
                _circles[i].IsActive = false;
                if (_circles[i].Root != null) _circles[i].Root.SetActive(false);
            }
            for (int i = 0; i < LinePoolSize; i++)
            {
                _lines[i].IsActive = false;
                if (_lines[i].Root != null) _lines[i].Root.SetActive(false);
            }
            for (int i = 0; i < ConePoolSize; i++)
            {
                _cones[i].IsActive = false;
                if (_cones[i].Root != null) _cones[i].Root.SetActive(false);
            }
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            for (int i = 0; i < CirclePoolSize; i++)
            {
                if (!_circles[i].IsActive) continue;
                ref var c = ref _circles[i];
                c.Elapsed += dt;
                if (c.Elapsed >= c.Duration)
                {
                    c.IsActive = false;
                    c.Root.SetActive(false);
                    continue;
                }

                float progress = Mathf.Clamp01(c.Elapsed / c.Duration);
                float remaining = c.Duration - c.Elapsed;
                bool finalFlash = remaining <= 0.15f;

                c.FillTf.localScale = Vector3.one * Mathf.Lerp(0.08f, 1.0f, progress);
                if (finalFlash)
                {
                    float blink = Mathf.PingPong(c.Elapsed * 32f, 1f);
                    Color flashCol = Color.Lerp(c.BaseColor, Color.white, blink * 0.85f);
                    c.OuterSr.color = new Color(flashCol.r, flashCol.g, flashCol.b, 0.95f);
                    c.FillSr.color = new Color(flashCol.r, flashCol.g, flashCol.b, 0.60f);
                }
                else
                {
                    c.OuterSr.color = new Color(c.BaseColor.r, c.BaseColor.g, c.BaseColor.b, 0.65f + progress * 0.25f);
                    c.FillSr.color = new Color(c.BaseColor.r, c.BaseColor.g, c.BaseColor.b, 0.22f + progress * 0.30f);
                }
            }

            for (int i = 0; i < LinePoolSize; i++)
            {
                if (!_lines[i].IsActive) continue;
                ref var l = ref _lines[i];
                l.Elapsed += dt;
                if (l.Elapsed >= l.Duration)
                {
                    l.IsActive = false;
                    l.Root.SetActive(false);
                    continue;
                }

                float progress = Mathf.Clamp01(l.Elapsed / l.Duration);
                float remaining = l.Duration - l.Elapsed;
                float width = Mathf.Lerp(l.Width * 0.35f, l.Width, progress);
                l.Tf.localScale = new Vector3(l.Length, width, 1f);

                Color col = remaining <= 0.15f
                    ? Color.Lerp(l.BaseColor, Color.white, Mathf.PingPong(l.Elapsed * 30f, 1f) * 0.85f)
                    : l.BaseColor;
                l.Sr.color = new Color(col.r, col.g, col.b, 0.45f + progress * 0.50f);
            }

            for (int i = 0; i < ConePoolSize; i++)
            {
                if (!_cones[i].IsActive) continue;
                ref var cn = ref _cones[i];
                cn.Elapsed += dt;
                if (cn.Elapsed >= cn.Duration)
                {
                    cn.IsActive = false;
                    cn.Root.SetActive(false);
                    continue;
                }

                float progress = Mathf.Clamp01(cn.Elapsed / cn.Duration);
                float remaining = cn.Duration - cn.Elapsed;
                float scaleFactor = Mathf.Lerp(0.45f, 1.0f, Mathf.Sin(progress * Mathf.PI * 0.5f));
                cn.Tf.localScale = new Vector3(cn.Radius * scaleFactor, cn.Radius * cn.ArcScaleY * scaleFactor, 1f);

                Color col = remaining <= 0.15f
                    ? Color.Lerp(cn.BaseColor, Color.white, Mathf.PingPong(cn.Elapsed * 30f, 1f) * 0.85f)
                    : cn.BaseColor;
                cn.Sr.color = new Color(col.r, col.g, col.b, 0.35f + progress * 0.50f);
            }
        }

        private static Sprite CreateLineSprite()
        {
            const int w = 16;
            const int h = 16;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
            var px = new Color[w * h];
            for (int y = 0; y < h; y++)
            {
                float ny = Mathf.Abs((y - (h - 1) * 0.5f) / (h * 0.5f));
                float a = ny > 0.78f ? 1.0f : 0.48f;
                for (int x = 0; x < w; x++)
                {
                    px[y * w + x] = new Color(1f, 1f, 1f, a);
                }
            }
            tex.SetPixels(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0f, 0.5f), h);
        }

        private static Sprite CreateFallbackConeSprite()
        {
            const int size = 64;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
            var px = new Color[size * size];
            Vector2 origin = new Vector2(4f, size * 0.5f);
            float maxR = size - 8f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 d = new Vector2(x, y) - origin;
                    float dist = d.magnitude;
                    if (dist < 1f || dist > maxR) { px[y * size + x] = Color.clear; continue; }
                    float ang = Mathf.Abs(Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
                    if (ang <= 60f)
                    {
                        bool rim = dist >= maxR - 3f || ang >= 55f;
                        px[y * size + x] = new Color(1f, 1f, 1f, rim ? 0.92f : 0.38f);
                    }
                    else
                    {
                        px[y * size + x] = Color.clear;
                    }
                }
            }
            tex.SetPixels(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(4f / size, 0.5f), size);
        }
    }
}
