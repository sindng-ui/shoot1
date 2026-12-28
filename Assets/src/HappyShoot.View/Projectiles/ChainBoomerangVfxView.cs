using UnityEngine;
using HappyShoot.Domain.Combat;
using HappyShoot.Domain.Events;
using HappyShoot.View.Cameras;
using HappyShoot.View.Companion;
using HappyShoot.View.Player;
using HappyShoot.View.Utils;

namespace HappyShoot.View.Projectiles
{
    /// <summary>
    /// Unified non-singleton VFX renderer #4: Boomerang Glaives &amp; Fractal Chain Lightning.
    /// Consolidates WindGlaiveManagerView (removing its singleton) and the ChainLightning/Gigastorm
    /// portion of MagicSkillManagerView. Syncs active glaives from Pure C# Domain SkillFieldSimulation.
    /// </summary>
    public sealed class ChainBoomerangVfxView : MonoBehaviour
    {
        private sealed class BoomerangVisualSlot
        {
            public GameObject Root;
            public Transform Tf;
            public SpriteRenderer Renderer;
        }

        private sealed class LightningSegmentVisual
        {
            public GameObject GameObject;
            public Transform Transform;
            public SpriteRenderer Renderer;
            public float Timer;
            public float Duration;
            public float BaseWidth;
            public float BaseLength;
            public float BaseAngle;
            public Color BaseColor;
            public float FlipTimer;
        }

        private sealed class ElectricSparkVisual
        {
            public GameObject GameObject;
            public Transform Transform;
            public SpriteRenderer Renderer;
            public float Timer;
            public float Lifetime;
            public float MaxOpacity;
            public Vector2 Velocity;
        }

        private const int MaxBoomerangVisuals = SkillFieldSimulation.MaxBoomerangs;
        private const int LightningPoolSize = 180;
        private const int SparkPoolSize = 24;

        private readonly BoomerangVisualSlot[] _glaiveSlots = new BoomerangVisualSlot[MaxBoomerangVisuals];
        private readonly PooledActiveList<LightningSegmentVisual> _lightningPool = new PooledActiveList<LightningSegmentVisual>(LightningPoolSize);
        private readonly PooledActiveList<ElectricSparkVisual> _sparkPool = new PooledActiveList<ElectricSparkVisual>(SparkPoolSize);

        private EventBus _eventBus;
        private SkillFieldSimulation _simulation;
        private PlayerView _playerView;
        private CompanionManagerView _companionManager;
        private int _activeGlaiveVisualCount;
        private bool _prewarmed;

        public int ActiveGlaiveVisualCount => _activeGlaiveVisualCount;
        public int ActiveVisualCount => _activeGlaiveVisualCount + _lightningPool.ActiveCount + _sparkPool.ActiveCount;

        public void SetCompanionManager(CompanionManagerView companionManager) => _companionManager = companionManager;

        public void Initialize(EventBus eventBus, SkillFieldSimulation simulation, PlayerView playerView = null)
        {
            _eventBus = eventBus;
            _simulation = simulation;
            _playerView = playerView;

            PrewarmPools();
            if (_eventBus != null)
            {
                _eventBus.Subscribe<WindGlaiveExecutedEvent>(OnWindGlaiveExecuted);
                _eventBus.Subscribe<PhantomGlaiveExecutedEvent>(OnPhantomGlaiveExecuted);
                _eventBus.Subscribe<GlaiveCaughtEvent>(OnGlaiveCaught);
                _eventBus.Subscribe<ChainLightningExecutedEvent>(OnChainLightningExecuted);
                _eventBus.Subscribe<GigastormLightningExecutedEvent>(OnGigastormLightningExecuted);
            }
        }

        private void OnDestroy()
        {
            if (_eventBus == null) return;
            _eventBus.Unsubscribe<WindGlaiveExecutedEvent>(OnWindGlaiveExecuted);
            _eventBus.Unsubscribe<PhantomGlaiveExecutedEvent>(OnPhantomGlaiveExecuted);
            _eventBus.Unsubscribe<GlaiveCaughtEvent>(OnGlaiveCaught);
            _eventBus.Unsubscribe<ChainLightningExecutedEvent>(OnChainLightningExecuted);
            _eventBus.Unsubscribe<GigastormLightningExecutedEvent>(OnGigastormLightningExecuted);
        }

        public void ClearAll()
        {
            for (int i = 0; i < MaxBoomerangVisuals; i++)
            {
                if (_glaiveSlots[i]?.Root != null && _glaiveSlots[i].Root.activeSelf)
                {
                    _glaiveSlots[i].Root.SetActive(false);
                }
            }
            _activeGlaiveVisualCount = 0;

            for (int i = _lightningPool.ActiveCount - 1; i >= 0; i--)
            {
                _lightningPool[i].GameObject.SetActive(false);
                _lightningPool.ReleaseAt(i);
            }
            for (int i = _sparkPool.ActiveCount - 1; i >= 0; i--)
            {
                _sparkPool[i].GameObject.SetActive(false);
                _sparkPool.ReleaseAt(i);
            }
        }

        private void PrewarmPools()
        {
            if (_prewarmed) return;
            _prewarmed = true;

            var glaiveSprite = SkillSpriteHelper.GetOrCreateWindGlaiveSprite();
            var beamSprite = CustomSkillSpriteLoader.GetOrCreateChainLightningSprite();
            var sparkSprite = CustomSkillSpriteLoader.GetOrCreateLightningSparkSprite();

            for (int i = 0; i < MaxBoomerangVisuals; i++)
            {
                var go = CreateSpriteGo($"WindGlaive_{i}", glaiveSprite, 18, out var sr);
                go.transform.localScale = Vector3.one * 0.70f;
                _glaiveSlots[i] = new BoomerangVisualSlot { Root = go, Tf = go.transform, Renderer = sr };
            }

            _lightningPool.Prewarm(LightningPoolSize, i =>
            {
                var go = CreateSpriteGo($"Lightning_{i}", beamSprite, 28, out var sr);
                return new LightningSegmentVisual { GameObject = go, Transform = go.transform, Renderer = sr };
            });

            _sparkPool.Prewarm(SparkPoolSize, i =>
            {
                var go = CreateSpriteGo($"ElecSpark_{i}", sparkSprite, 29, out var sr);
                return new ElectricSparkVisual { GameObject = go, Transform = go.transform, Renderer = sr };
            });
        }

        private GameObject CreateSpriteGo(string name, Sprite sprite, int order, out SpriteRenderer sr)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            SortingLayerHelper.ApplyLayer(sr, SortingLayerHelper.VfxProjectilesId, order);
            go.SetActive(false);
            return go;
        }

        private void OnWindGlaiveExecuted(WindGlaiveExecutedEvent _)
        {
            var sh = SkillVfxSpecCatalog.WindGlaiveShake;
            CameraFollowView.Instance?.TriggerShake(sh.Key, sh.Duration, sh.Intensity, sh.IsHeavy);
        }

        private void OnPhantomGlaiveExecuted(PhantomGlaiveExecutedEvent _)
        {
            var sh = SkillVfxSpecCatalog.PhantomGlaiveShake;
            CameraFollowView.Instance?.TriggerShake(sh.Key, sh.Duration, sh.Intensity, sh.IsHeavy);
        }

        private void OnGlaiveCaught(GlaiveCaughtEvent evt)
        {
            if (evt.IsCompanionReturn)
            {
                _companionManager?.TriggerCompanionGlaiveCatch(evt.CompanionType);
            }
            else
            {
                _playerView?.RigView?.TriggerGlaiveCatch();
            }
        }

        private void OnChainLightningExecuted(ChainLightningExecutedEvent e)
        {
            if (e.TargetPositions == null || e.TargetPositions.Count == 0) return;
            Vector3 prev = new Vector3(e.StartPosition.X, e.StartPosition.Y, 0f);
            for (int t = 0; t < e.TargetPositions.Count; t++)
            {
                Vector3 cur = new Vector3(e.TargetPositions[t].X, e.TargetPositions[t].Y, 0f);
                SpawnFractalLightning(prev, cur, isGigastorm: false);
                SpawnNodeSpark(cur, isGigastorm: false);
                prev = cur;
            }
            var sh = SkillVfxSpecCatalog.ChainLightningShake;
            CameraFollowView.Instance?.TriggerShake(sh.Key, sh.Duration, sh.Intensity, sh.IsHeavy);
        }

        private void OnGigastormLightningExecuted(GigastormLightningExecutedEvent e)
        {
            if (e.TargetPositions == null || e.TargetPositions.Count == 0) return;
            Vector3 prev = new Vector3(e.StartPosition.X, e.StartPosition.Y, 0f);
            for (int t = 0; t < e.TargetPositions.Count; t++)
            {
                Vector3 cur = new Vector3(e.TargetPositions[t].X, e.TargetPositions[t].Y, 0f);
                SpawnFractalLightning(prev, cur, isGigastorm: true);
                SpawnNodeSpark(cur, isGigastorm: true);
                prev = cur;
            }
            var sh = SkillVfxSpecCatalog.GigastormShake;
            CameraFollowView.Instance?.TriggerShake(sh.Key, sh.Duration, sh.Intensity, sh.IsHeavy);
        }

        private void SpawnFractalLightning(Vector3 from, Vector3 to, bool isGigastorm)
        {
            Vector3 diff = to - from;
            float totalDist = diff.magnitude;
            if (totalDist < 0.05f) return;

            Vector3 dir = diff / totalDist;
            Vector3 perp = new Vector3(-dir.y, dir.x, 0f);
            int segments = (totalDist < 2.0f) ? 1 : ((totalDist < 4.5f) ? 2 : 3);
            Vector3 cur = from;
            float sideBias = Random.value > 0.5f ? 1f : -1f;

            for (int s = 1; s <= segments; s++)
            {
                float t = (s == segments) ? 1f : (segments == 2 ? Random.Range(0.36f, 0.64f) : (s == 1 ? Random.Range(0.26f, 0.44f) : Random.Range(0.58f, 0.74f)));
                float waveFactor = (s == 1) ? sideBias * Random.Range(0.45f, 0.95f) : -sideBias * Random.Range(0.25f, 0.65f);
                float jitter = (s == segments) ? 0f : waveFactor * Mathf.Min(totalDist * (isGigastorm ? 0.20f : 0.18f), isGigastorm ? 0.95f : 0.85f);
                Vector3 next = (s == segments) ? to : (Vector3.Lerp(from, to, t) + perp * jitter);

                if (isGigastorm)
                {
                    SpawnSingleSegment(cur, next, 2.0f, new Color(0.12f, 0.80f, 1.0f, 0.95f), 28, duration: 0.16f);
                    SpawnSingleSegment(cur, next, 1.05f, new Color(1.0f, 1.0f, 0.95f, 1.0f), 29, duration: 0.16f);
                }
                else
                {
                    SpawnSingleSegment(cur, next, 1.45f, new Color(0.20f, 0.85f, 1.0f, 0.95f), 28, duration: 0.15f);
                    SpawnSingleSegment(cur, next, 0.70f, Color.white, 29, duration: 0.15f);
                }
                cur = next;
            }

            if (isGigastorm && totalDist > 1.4f)
            {
                Vector3 forkMid = Vector3.Lerp(from, to, Random.Range(0.35f, 0.65f)) + perp * (-sideBias * Random.Range(0.40f, 0.80f));
                SpawnSingleSegment(from, forkMid, 0.70f, new Color(0.25f, 0.75f, 1.0f, 0.75f), 28, duration: 0.12f);
                SpawnSingleSegment(forkMid, to, 0.70f, new Color(0.25f, 0.75f, 1.0f, 0.75f), 28, duration: 0.12f);
            }
        }

        private void SpawnSingleSegment(Vector3 from, Vector3 to, float width, Color color, int sortOrder, float duration)
        {
            Vector3 diff = to - from;
            float dist = diff.magnitude;
            if (dist < 0.05f) return;

            var item = _lightningPool.Acquire();
            if (item == null) return;

            item.Timer = duration;
            item.Duration = duration;
            item.BaseWidth = width;
            item.BaseLength = dist * 1.20f + 0.18f;
            item.BaseColor = color;
            item.FlipTimer = 0f;
            item.BaseAngle = Mathf.Atan2(diff.y, diff.x) * Mathf.Rad2Deg;

            item.Transform.position = (from + to) * 0.5f;
            item.Transform.rotation = Quaternion.Euler(0f, 0f, item.BaseAngle);
            item.Transform.localScale = new Vector3(item.BaseLength, width, 1f);
            item.Renderer.color = color;
            SortingLayerHelper.ApplyLayer(item.Renderer, SortingLayerHelper.VfxProjectilesId, sortOrder);
            item.Renderer.flipX = Random.value > 0.5f;
            item.Renderer.flipY = Random.value > 0.5f;
            item.GameObject.SetActive(true);
        }

        private void SpawnNodeSpark(Vector3 pos, bool isGigastorm)
        {
            int count = isGigastorm ? 3 : 2;
            var clCfg = Config.SkillConfigRepository.Instance?.GetConfig()?.ChainLightning;
            float hitDur = isGigastorm ? 0.22f : ((clCfg != null && clCfg.HitEffectDuration > 0.01f) ? clCfg.HitEffectDuration : 0.20f);
            float hitOpacity = isGigastorm ? 0.75f : ((clCfg != null && clCfg.HitEffectOpacity > 0.01f) ? clCfg.HitEffectOpacity : 0.70f);

            for (int s = 0; s < count; s++)
            {
                var item = _sparkPool.Acquire();
                if (item == null) break;
                item.Transform.position = pos;
                item.Transform.localScale = Vector3.one * Random.Range(0.80f, 1.25f);
                item.Timer = 0f;
                item.Lifetime = hitDur;
                item.MaxOpacity = hitOpacity;
                if (isGigastorm)
                {
                    float angle = (s * 120f + Random.Range(-20f, 20f)) * Mathf.Deg2Rad;
                    item.Velocity = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * Random.Range(2.0f, 3.5f);
                    item.Renderer.color = (s % 2 == 0) ? new Color(1.0f, 0.98f, 0.40f, hitOpacity) : new Color(0.40f, 0.95f, 1.0f, hitOpacity);
                }
                else
                {
                    item.Velocity = Random.insideUnitCircle * Random.Range(1.2f, 2.5f);
                    item.Renderer.color = new Color(0.98f, 1.0f, 0.45f, hitOpacity);
                }
                item.GameObject.SetActive(true);
            }
        }

        private void Update() => TickVisuals(Time.deltaTime);

        public void TickVisuals(float dt)
        {
            if (dt < 0f) return;
            SyncBoomerangs();
            if (dt <= 0f) return;

            for (int i = _lightningPool.ActiveCount - 1; i >= 0; i--)
            {
                var item = _lightningPool[i];
                item.Timer -= dt;
                item.FlipTimer += dt;
                if (item.FlipTimer >= 0.030f)
                {
                    item.FlipTimer = 0f;
                    item.Renderer.flipX = Random.value > 0.5f;
                    item.Renderer.flipY = Random.value > 0.5f;
                    item.Transform.localScale = new Vector3(item.BaseLength, item.BaseWidth * Random.Range(0.80f, 1.30f), 1f);
                    item.Transform.rotation = Quaternion.Euler(0f, 0f, item.BaseAngle + Random.Range(-2.5f, 2.5f));
                }

                float alpha = SkillVfxOpacityHelper.Apply(Mathf.Clamp01(item.Timer / item.Duration));
                item.Renderer.color = new Color(item.BaseColor.r, item.BaseColor.g, item.BaseColor.b, alpha * item.BaseColor.a * Random.Range(0.85f, 1.15f));

                if (item.Timer <= 0f)
                {
                    item.GameObject.SetActive(false);
                    _lightningPool.ReleaseAt(i);
                }
            }

            for (int i = _sparkPool.ActiveCount - 1; i >= 0; i--)
            {
                var item = _sparkPool[i];
                item.Timer += dt;
                item.Transform.position += (Vector3)(item.Velocity * dt);
                item.Velocity *= Mathf.Pow(0.10f, dt);
                float t = item.Timer / item.Lifetime;
                Color col = item.Renderer.color;
                col.a = SkillVfxOpacityHelper.Apply(Mathf.Clamp01((1.0f - t) * item.MaxOpacity));
                item.Renderer.color = col;
                if (t >= 1.0f)
                {
                    item.GameObject.SetActive(false);
                    _sparkPool.ReleaseAt(i);
                }
            }
        }

        private void SyncBoomerangs()
        {
            int count = _simulation != null ? Mathf.Min(_simulation.ActiveBoomerangCount, MaxBoomerangVisuals) : 0;
            for (int i = 0; i < count; i++)
            {
                var field = _simulation.GetActiveBoomerang(i);
                var slot = _glaiveSlots[i];
                if (!slot.Root.activeSelf) slot.Root.SetActive(true);

                slot.Tf.position = new Vector3(field.Position.X, field.Position.Y, -0.2f);
                slot.Tf.rotation = Quaternion.Euler(0f, 0f, field.RotationAngleDeg);
                slot.Tf.localScale = Vector3.one * (0.70f * field.BladeScale);
                slot.Renderer.color = (!field.IsPhantom || field.IsPrimaryBlade)
                    ? Color.white
                    : new Color(0.35f, 1.0f, 0.85f, 0.85f);
            }

            for (int i = count; i < _activeGlaiveVisualCount; i++)
            {
                _glaiveSlots[i].Root.SetActive(false);
            }
            _activeGlaiveVisualCount = count;
        }
    }
}
