using UnityEngine;
using HappyShoot.Domain.Combat;
using HappyShoot.Domain.Events;
using HappyShoot.View.Background;
using HappyShoot.View.Utils;

namespace HappyShoot.View.Effects
{
    /// <summary>
    /// Phase 7 Stage E 16-slot O(1) pooled Impact Cut-Line VFX (0-GC, Zero-Blur).
    /// Flashes a crisp 1-2 frame pure-white / radiant-gold diagonal iai slash line on
    /// Poise Breaks and Heavy/Finisher Critical Hits, while pushing ambient battlefield dust.
    /// </summary>
    public sealed class ImpactCutLineVfxView : MonoBehaviour
    {
        public const int PoolCapacity = 16;

        private sealed class CutLineItem
        {
            public GameObject Go;
            public Transform Tf;
            public SpriteRenderer Sr;
            public float Age;
            public float Duration;
            public float TargetLength;
            public float BaseThickness;
            public Color FlashColor;
        }

        private static Sprite _cutLineSprite;

        private PooledActiveList<CutLineItem> _pool;
        private EventBus _eventBus;
        private bool _initialized;
        private int _flipSign = 1;

        public int ActiveCount => _pool != null ? _pool.ActiveCount : 0;
        public int TotalCreated => _pool != null ? _pool.TotalCreated : 0;

        public void Initialize(EventBus eventBus = null)
        {
            if (_initialized) return;
            _initialized = true;
            _eventBus = eventBus;

            EnsureSprite();
            _pool = new PooledActiveList<CutLineItem>(PoolCapacity);
            _pool.Prewarm(PoolCapacity, CreateItem);

            _eventBus?.Subscribe<MonsterDamagedEvent>(OnMonsterDamaged);
            _eventBus?.Subscribe<BossFinisherExecutedEvent>(OnBossFinisherExecuted);
        }

        private void OnDestroy()
        {
            _eventBus?.Unsubscribe<MonsterDamagedEvent>(OnMonsterDamaged);
            _eventBus?.Unsubscribe<BossFinisherExecutedEvent>(OnBossFinisherExecuted);
        }

        private CutLineItem CreateItem(int index)
        {
            var go = new GameObject($"ImpactCutLine_{index}");
            go.transform.SetParent(transform, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = _cutLineSprite;
            SortingLayerHelper.ApplyLayer(sr, SortingLayerHelper.VfxProjectilesId, 40);
            go.SetActive(false);
            return new CutLineItem { Go = go, Tf = go.transform, Sr = sr };
        }

        private void OnMonsterDamaged(MonsterDamagedEvent evt)
        {
            if (!CharacterMotionRuntime.ActiveConfig.EnableImpactCutLineVfx) return;
            if (!HeroStageEShaderMath.ShouldTriggerCutLine(evt.IsCritical, evt.IsPoiseBreak, evt.IsKillingBlow, evt.WeightTier))
                return;

            Vector3 pos = new Vector3(evt.Position.X, evt.Position.Y, 0f);
            Vector2 dir = new Vector2(evt.HitDirection.X, evt.HitDirection.Y);
            SpawnCutLine(pos, dir, evt.IsPoiseBreak);

            BackgroundAmbientDustView.Instance?.ApplyWindImpulse(
                new Vector2(pos.x, pos.y),
                dir,
                radius: evt.IsPoiseBreak ? 7.5f : 5.5f,
                force: evt.IsPoiseBreak ? 9.5f : 6.0f);
        }

        private void OnBossFinisherExecuted(BossFinisherExecutedEvent evt)
        {
            Vector3 pos = new Vector3(evt.Position.X, evt.Position.Y, 0f);
            Color gold = new Color(1.00f, 0.92f, 0.32f, 1.00f);
            SpawnSingleLine(pos, 32f, 6.2f, 0.30f, 0.16f, gold);
            SpawnSingleLine(pos, 148f, 6.2f, 0.30f, 0.16f, Color.white);
            SpawnSingleLine(pos, 90f, 5.4f, 0.24f, 0.15f, gold);
        }

        public void SpawnCutLine(Vector3 worldPos, Vector2 dir, bool isPoiseBreak)
        {
            if (!_initialized) Initialize();

            float angleDeg;
            if (dir.sqrMagnitude > 0.001f)
            {
                angleDeg = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg + (_flipSign * 18f);
            }
            else
            {
                angleDeg = _flipSign * 36f;
            }
            _flipSign = -_flipSign;

            Color primaryColor = isPoiseBreak
                ? new Color(1.00f, 0.92f, 0.42f, 1.00f)
                : new Color(1.00f, 0.99f, 0.92f, 1.00f);

            SpawnSingleLine(worldPos, angleDeg, isPoiseBreak ? 4.4f : 3.2f, isPoiseBreak ? 0.24f : 0.16f, isPoiseBreak ? 0.11f : 0.085f, primaryColor);

            // Poise Break adds a dramatic second crisp golden cross-slash!
            if (isPoiseBreak)
            {
                SpawnSingleLine(worldPos, angleDeg + 82f, 3.3f, 0.17f, 0.10f, Color.white);
            }
        }

        private void SpawnSingleLine(Vector3 worldPos, float angleDeg, float targetLength, float thickness, float duration, Color color)
        {
            var item = _pool.Acquire(null, recycleOldestWhenFull: true);
            if (item == null) return;

            item.Age = 0f;
            item.Duration = duration;
            item.TargetLength = targetLength;
            item.BaseThickness = thickness;
            item.FlashColor = color;

            item.Tf.position = new Vector3(worldPos.x, worldPos.y, -0.4f);
            item.Tf.localRotation = Quaternion.Euler(0f, 0f, angleDeg);
            item.Tf.localScale = new Vector3(targetLength * 0.45f, thickness * 1.45f, 1f);
            item.Sr.color = Color.white;
            if (!item.Go.activeSelf) item.Go.SetActive(true);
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
                var item = _pool[i];
                item.Age += dt;
                float u = item.Age / item.Duration;
                if (u >= 1f)
                {
                    item.Go.SetActive(false);
                    _pool.ReleaseAt(i);
                    continue;
                }

                // Rapid snap-extend along slash axis while snapping razor-thin vertically
                float len = Mathf.Lerp(item.TargetLength * 0.45f, item.TargetLength, 1f - ((1f - u) * (1f - u)));
                float thick = u < 0.25f
                    ? Mathf.Lerp(item.BaseThickness * 1.45f, item.BaseThickness, u / 0.25f)
                    : Mathf.Lerp(item.BaseThickness, 0.015f, (u - 0.25f) / 0.75f);
                item.Tf.localScale = new Vector3(len, thick, 1f);

                Color c = u < 0.30f ? Color.white : item.FlashColor;
                c.a = u < 0.45f ? 1f : Mathf.Lerp(1f, 0f, (u - 0.45f) / 0.55f);
                item.Sr.color = c;
            }
        }

        private static void EnsureSprite()
        {
            if (_cutLineSprite != null) return;
            const int w = 32;
            const int h = 8;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                name = "ImpactCutLinePixel",
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };
            var px = new Color[w * h];
            float cx = (w - 1) * 0.5f;
            float cy = (h - 1) * 0.5f;

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float nx = Mathf.Abs(x - cx) / cx; // 0 center -> 1 tip
                    float ny = Mathf.Abs(y - cy) / cy;
                    float maxHalfY = Mathf.Max(0.08f, 1.0f - (nx * nx));
                    if (ny <= maxHalfY)
                    {
                        bool core = ny <= maxHalfY * 0.55f;
                        px[y * w + x] = core ? Color.white : new Color(1f, 0.96f, 0.78f, 0.82f);
                    }
                }
            }
            tex.SetPixels(px);
            tex.Apply(false, true);
            _cutLineSprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 32f);
        }
    }
}
