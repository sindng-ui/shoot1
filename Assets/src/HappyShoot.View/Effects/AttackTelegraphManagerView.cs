using UnityEngine;
using HappyShoot.Domain.Events;
using HappyShoot.View.Utils;

namespace HappyShoot.View.Effects
{
    /// <summary>
    /// Zero-GC O(1) Stack-pooled Attack Telegraph manager:
    /// Circle AoE rings (16), Line/Laser strips (12), and Cone/Fan wedges (8).
    /// </summary>
    public class AttackTelegraphManagerView : MonoBehaviour
    {
        public static AttackTelegraphManagerView Instance { get; private set; }

        private sealed class CircleTelegraph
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
        }

        private sealed class LineTelegraph
        {
            public GameObject Root;
            public Transform Tf;
            public SpriteRenderer Sr;
            public float Elapsed;
            public float Duration;
            public float Length;
            public float Width;
            public Color BaseColor;
        }

        private sealed class ConeTelegraph
        {
            public GameObject Root;
            public Transform Tf;
            public SpriteRenderer Sr;
            public float Elapsed;
            public float Duration;
            public float Radius;
            public float ArcScaleY;
            public Color BaseColor;
        }

        private const int CirclePoolSize = 16;
        private const int LinePoolSize = 12;
        private const int ConePoolSize = 8;

        private readonly PooledActiveList<CircleTelegraph> _circles = new PooledActiveList<CircleTelegraph>(CirclePoolSize);
        private readonly PooledActiveList<LineTelegraph> _lines = new PooledActiveList<LineTelegraph>(LinePoolSize);
        private readonly PooledActiveList<ConeTelegraph> _cones = new PooledActiveList<ConeTelegraph>(ConePoolSize);

        private EventBus _eventBus;
        private static Sprite _staticConeSprite;
        private static Sprite _staticLineSprite;
        private Sprite _circleSprite;
        private Sprite _coneSprite;
        private Sprite _lineSprite;

        private void Awake() { if (Instance == null) Instance = this; }
        private void OnDestroy() { if (Instance == this) Instance = null; }

        public void Initialize(EventBus eventBus)
        {
            _eventBus = eventBus;
            _circleSprite = SpriteAtlasProvider.TryGetSprite("telegraph_circle") ?? SpriteHelper.GetOrCreateWarningCircleSprite(64);
            _coneSprite = SpriteAtlasProvider.TryGetSprite("telegraph_cone") ?? (_staticConeSprite != null ? _staticConeSprite : (_staticConeSprite = CreateFallbackConeSprite()));
            _lineSprite = _staticLineSprite != null ? _staticLineSprite : (_staticLineSprite = CreateLineSprite());

            _circles.Prewarm(CirclePoolSize, i =>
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
                return new CircleTelegraph { Root = root, OuterTf = root.transform, OuterSr = outerSr, FillTf = fillGo.transform, FillSr = fillSr };
            });

            _lines.Prewarm(LinePoolSize, i =>
            {
                var root = new GameObject($"TelegraphLine_{i}");
                root.transform.SetParent(transform, false);
                var sr = root.AddComponent<SpriteRenderer>();
                sr.sprite = _lineSprite;
                SortingLayerHelper.ApplyLayer(sr, SortingLayerHelper.GroundDecalId, 20);
                root.SetActive(false);
                return new LineTelegraph { Root = root, Tf = root.transform, Sr = sr };
            });

            _cones.Prewarm(ConePoolSize, i =>
            {
                var root = new GameObject($"TelegraphCone_{i}");
                root.transform.SetParent(transform, false);
                var sr = root.AddComponent<SpriteRenderer>();
                sr.sprite = _coneSprite;
                SortingLayerHelper.ApplyLayer(sr, SortingLayerHelper.GroundDecalId, 20);
                root.SetActive(false);
                return new ConeTelegraph { Root = root, Tf = root.transform, Sr = sr };
            });
        }

        public void SpawnCircleTelegraph(Vector2 pos, float radius, float duration, Color color, bool playSound = true)
        {
            if (duration <= 0.02f || radius <= 0.05f) return;
            var c = _circles.Acquire(recycleOldestWhenFull: true);
            if (c == null) return;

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
            var l = _lines.Acquire(recycleOldestWhenFull: true);
            if (l == null) return;

            Vector2 normDir = dir.sqrMagnitude > 0.0001f ? dir.normalized : Vector2.right;
            l.Elapsed = 0f;
            l.Duration = duration;
            l.Length = length;
            l.Width = Mathf.Max(0.15f, width);
            l.BaseColor = color;
            l.Tf.position = new Vector3(origin.x, origin.y, 0f);
            l.Tf.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(normDir.y, normDir.x) * Mathf.Rad2Deg);
            l.Tf.localScale = new Vector3(length, l.Width * 0.35f, 1f);
            l.Sr.color = new Color(color.r, color.g, color.b, 0.65f);
            l.Root.SetActive(true);

            if (playSound) _eventBus?.Publish(new PlaySoundEvent(SoundEffectType.TelegraphWarning, 0.60f));
        }

        public void SpawnConeTelegraph(Vector2 origin, Vector2 dir, float radius, float arcDegrees, float duration, Color color, bool playSound = true)
        {
            if (duration <= 0.02f || radius <= 0.1f) return;
            var cn = _cones.Acquire(recycleOldestWhenFull: true);
            if (cn == null) return;

            Vector2 normDir = dir.sqrMagnitude > 0.0001f ? dir.normalized : Vector2.right;
            cn.Elapsed = 0f;
            cn.Duration = duration;
            cn.Radius = radius;
            cn.ArcScaleY = Mathf.Clamp(arcDegrees / 120f, 0.35f, 1.6f);
            cn.BaseColor = color;
            cn.Tf.position = new Vector3(origin.x, origin.y, 0f);
            cn.Tf.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(normDir.y, normDir.x) * Mathf.Rad2Deg);
            cn.Tf.localScale = new Vector3(radius, radius * cn.ArcScaleY, 1f);
            cn.Sr.color = new Color(color.r, color.g, color.b, 0.50f);
            cn.Root.SetActive(true);

            if (playSound) _eventBus?.Publish(new PlaySoundEvent(SoundEffectType.TelegraphWarning, 0.65f));
        }

        public void ClearAll()
        {
            _circles.ReleaseAll(c => { if (c.Root != null) c.Root.SetActive(false); });
            _lines.ReleaseAll(l => { if (l.Root != null) l.Root.SetActive(false); });
            _cones.ReleaseAll(cn => { if (cn.Root != null) cn.Root.SetActive(false); });
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            for (int i = _circles.ActiveCount - 1; i >= 0; i--)
            {
                var c = _circles[i];
                c.Elapsed += dt;
                if (c.Elapsed >= c.Duration) { c.Root.SetActive(false); _circles.ReleaseAt(i); continue; }

                float progress = Mathf.Clamp01(c.Elapsed / c.Duration);
                c.FillTf.localScale = Vector3.one * Mathf.Lerp(0.08f, 1.0f, progress);
                if (c.Duration - c.Elapsed <= 0.15f)
                {
                    Color flashCol = Color.Lerp(c.BaseColor, Color.white, Mathf.PingPong(c.Elapsed * 32f, 1f) * 0.85f);
                    c.OuterSr.color = new Color(flashCol.r, flashCol.g, flashCol.b, 0.95f);
                    c.FillSr.color = new Color(flashCol.r, flashCol.g, flashCol.b, 0.60f);
                }
                else
                {
                    c.OuterSr.color = new Color(c.BaseColor.r, c.BaseColor.g, c.BaseColor.b, 0.65f + progress * 0.25f);
                    c.FillSr.color = new Color(c.BaseColor.r, c.BaseColor.g, c.BaseColor.b, 0.22f + progress * 0.30f);
                }
            }

            for (int i = _lines.ActiveCount - 1; i >= 0; i--)
            {
                var l = _lines[i];
                l.Elapsed += dt;
                if (l.Elapsed >= l.Duration) { l.Root.SetActive(false); _lines.ReleaseAt(i); continue; }

                float progress = Mathf.Clamp01(l.Elapsed / l.Duration);
                l.Tf.localScale = new Vector3(l.Length, Mathf.Lerp(l.Width * 0.35f, l.Width, progress), 1f);
                Color col = (l.Duration - l.Elapsed <= 0.15f)
                    ? Color.Lerp(l.BaseColor, Color.white, Mathf.PingPong(l.Elapsed * 30f, 1f) * 0.85f)
                    : l.BaseColor;
                l.Sr.color = new Color(col.r, col.g, col.b, 0.45f + progress * 0.50f);
            }

            for (int i = _cones.ActiveCount - 1; i >= 0; i--)
            {
                var cn = _cones[i];
                cn.Elapsed += dt;
                if (cn.Elapsed >= cn.Duration) { cn.Root.SetActive(false); _cones.ReleaseAt(i); continue; }

                float progress = Mathf.Clamp01(cn.Elapsed / cn.Duration);
                float scaleFactor = Mathf.Lerp(0.45f, 1.0f, Mathf.Sin(progress * Mathf.PI * 0.5f));
                cn.Tf.localScale = new Vector3(cn.Radius * scaleFactor, cn.Radius * cn.ArcScaleY * scaleFactor, 1f);
                Color col = (cn.Duration - cn.Elapsed <= 0.15f)
                    ? Color.Lerp(cn.BaseColor, Color.white, Mathf.PingPong(cn.Elapsed * 30f, 1f) * 0.85f)
                    : cn.BaseColor;
                cn.Sr.color = new Color(col.r, col.g, col.b, 0.35f + progress * 0.50f);
            }
        }

        private static Sprite CreateLineSprite()
        {
            const int w = 16; const int h = 16;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
            var px = new Color[w * h];
            for (int y = 0; y < h; y++)
            {
                float ny = Mathf.Abs((y - (h - 1) * 0.5f) / (h * 0.5f));
                float a = ny > 0.78f ? 1.0f : 0.48f;
                for (int x = 0; x < w; x++) px[y * w + x] = new Color(1f, 1f, 1f, a);
            }
            tex.SetPixels(px);
            tex.Apply(false, true);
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
                    else px[y * size + x] = Color.clear;
                }
            }
            tex.SetPixels(px);
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(4f / size, 0.5f), size);
        }
    }
}
