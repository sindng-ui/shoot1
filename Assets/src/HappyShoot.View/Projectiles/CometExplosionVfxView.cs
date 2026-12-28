using UnityEngine;
using HappyShoot.Domain.Combat;
using HappyShoot.Domain.Events;
using HappyShoot.View.Cameras;
using HappyShoot.View.Player;
using HappyShoot.View.Utils;

namespace HappyShoot.View.Projectiles
{
    /// <summary>
    /// Unified non-singleton VFX renderer #1: Comet, Explosion &amp; Blast Bursts.
    /// Consolidates FireballSkillManagerView, MeteorStrikeManagerView, and StormBowManagerView.
    /// Syncs flying comets from Pure C# Domain SkillFieldSimulation and renders zero-GC pooled explosions/embers/blasts.
    /// </summary>
    public sealed class CometExplosionVfxView : MonoBehaviour
    {
        private sealed class CometVisualSlot
        {
            public GameObject Root;
            public SpriteRenderer Renderer;
            public int BoundFieldId;
            public float FlipTimer;
            public float SparkTimer;
            public bool FlipY;
        }

        private sealed class ActiveExplosion
        {
            public GameObject Root;
            public SpriteRenderer Renderer;
            public float TargetScale;
            public float RotSpeed;
            public float Elapsed;
            public float Duration;
            public float MaxOpacity;
            public Color EndColor;
        }

        private sealed class ActiveEmber
        {
            public GameObject Root;
            public SpriteRenderer Renderer;
            public Vector2 Position;
            public Vector2 Velocity;
            public float Elapsed;
            public float Lifetime;
            public float DragBase;
        }

        private sealed class ActiveBlastBurst
        {
            public GameObject Root;
            public Transform Tf;
            public SpriteRenderer Renderer;
            public float Elapsed;
            public float Duration;
            public float MaxScale;
        }

        private const int CometVisualPoolSize = SkillFieldSimulation.MaxComets;
        private const int ExplosionPoolSize = 32;
        private const int EmberPoolSize = 96;
        private const int StormBlastPoolSize = 64;

        private readonly CometVisualSlot[] _cometSlots = new CometVisualSlot[CometVisualPoolSize];
        private readonly PooledActiveList<ActiveExplosion> _explosionPool = new PooledActiveList<ActiveExplosion>(ExplosionPoolSize);
        private readonly PooledActiveList<ActiveEmber> _emberPool = new PooledActiveList<ActiveEmber>(EmberPoolSize);
        private readonly PooledActiveList<ActiveBlastBurst> _blastPool = new PooledActiveList<ActiveBlastBurst>(StormBlastPoolSize);

        private EventBus _eventBus;
        private SkillFieldSimulation _simulation;
        private PlayerView _playerView;
        private Sprite _cometSprite;
        private Sprite _explosionSprite;
        private Sprite _emberSprite;
        private Sprite _stormBlastSprite;
        private int _activeCometVisualCount;
        private bool _prewarmed;

        public int ActiveVisualCount => _activeCometVisualCount + _explosionPool.ActiveCount + _emberPool.ActiveCount + _blastPool.ActiveCount;

        public void Initialize(EventBus eventBus, SkillFieldSimulation simulation, PlayerView playerView = null)
        {
            _eventBus = eventBus;
            _simulation = simulation;
            _playerView = playerView;

            _cometSprite = CustomSkillSpriteLoader.GetOrCreateFireballCometSprite();
            _explosionSprite = CustomSkillSpriteLoader.GetOrCreateFireballExplosionSprite();
            _emberSprite = WizardSkillSpriteHelper.GetOrCreateEmberSparkSprite();
            _stormBlastSprite = SkillSpriteHelper.GetOrCreateStormBlastSprite();

            PrewarmPools();
            _eventBus?.Subscribe<SkillCometExplodedEvent>(OnCometExploded);
            _eventBus?.Subscribe<StormArrowHitExplosionEvent>(OnStormArrowHitExplosion);
        }

        private void OnDestroy()
        {
            _eventBus?.Unsubscribe<SkillCometExplodedEvent>(OnCometExploded);
            _eventBus?.Unsubscribe<StormArrowHitExplosionEvent>(OnStormArrowHitExplosion);
        }

        public void ClearAll()
        {
            for (int i = 0; i < CometVisualPoolSize; i++)
            {
                if (_cometSlots[i]?.Root != null && _cometSlots[i].Root.activeSelf)
                {
                    _cometSlots[i].Root.SetActive(false);
                    _cometSlots[i].BoundFieldId = 0;
                }
            }
            _activeCometVisualCount = 0;

            for (int i = _explosionPool.ActiveCount - 1; i >= 0; i--)
            {
                _explosionPool[i].Root.SetActive(false);
                _explosionPool.ReleaseAt(i);
            }
            for (int i = _emberPool.ActiveCount - 1; i >= 0; i--)
            {
                _emberPool[i].Root.SetActive(false);
                _emberPool.ReleaseAt(i);
            }
            for (int i = _blastPool.ActiveCount - 1; i >= 0; i--)
            {
                _blastPool[i].Root.SetActive(false);
                _blastPool.ReleaseAt(i);
            }
        }

        private void PrewarmPools()
        {
            if (_prewarmed) return;
            _prewarmed = true;

            for (int i = 0; i < CometVisualPoolSize; i++)
            {
                var go = CreateSpriteGo($"Comet_{i}", _cometSprite, 20, out var sr);
                _cometSlots[i] = new CometVisualSlot { Root = go, Renderer = sr };
            }

            _explosionPool.Prewarm(ExplosionPoolSize, i =>
            {
                var go = CreateSpriteGo($"CometExplosion_{i}", _explosionSprite, 22, out var sr);
                return new ActiveExplosion { Root = go, Renderer = sr };
            });

            _emberPool.Prewarm(EmberPoolSize, i =>
            {
                var go = CreateSpriteGo($"CometEmber_{i}", _emberSprite, 24, out var sr);
                return new ActiveEmber { Root = go, Renderer = sr };
            });

            _blastPool.Prewarm(StormBlastPoolSize, i =>
            {
                var go = CreateSpriteGo($"StormBlast_{i}", _stormBlastSprite, 18, out var sr);
                return new ActiveBlastBurst { Root = go, Tf = go.transform, Renderer = sr };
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

        private void OnCometExploded(SkillCometExplodedEvent evt)
        {
            var spec = evt.IsMeteor ? SkillVfxSpecCatalog.MeteorSpec : SkillVfxSpecCatalog.FireballSpec;
            Vector2 pos = new Vector2(evt.Position.X, evt.Position.Y);

            CameraFollowView.Instance?.TriggerShake(spec.Shake.Key, spec.Shake.Duration, spec.Shake.Intensity, spec.Shake.IsHeavy);
            if (_playerView != null)
            {
                Vector2 kick = new Vector2(_playerView.transform.position.x - pos.x, _playerView.transform.position.y - pos.y);
                CameraFollowView.Instance?.TriggerDirectionalKick(kick, spec.KickStrength);
            }
            if (spec.TriggerHeavyHitStop)
            {
                HitStopManager.Instance?.TriggerTieredHitStop(HitStopTier.Heavy, 0.045f, 0.10f);
            }

            var exp = _explosionPool.Acquire(recycleOldestWhenFull: true);
            if (exp != null)
            {
                exp.TargetScale = Mathf.Max(spec.ExplosionMinScale, evt.Radius * spec.ExplosionScaleMultiplier);
                exp.RotSpeed = Random.Range(-200f, 200f);
                exp.Elapsed = 0f;
                exp.EndColor = spec.ExplosionEndColor;

                if (!evt.IsMeteor)
                {
                    var fbCfg = Config.SkillConfigRepository.Instance?.GetConfig()?.Fireball;
                    exp.Duration = (fbCfg != null && fbCfg.HitEffectDuration > 0.01f) ? fbCfg.HitEffectDuration : spec.DefaultExplosionDuration;
                    exp.MaxOpacity = (fbCfg != null && fbCfg.HitEffectOpacity > 0.01f) ? fbCfg.HitEffectOpacity : spec.DefaultExplosionOpacity;
                }
                else
                {
                    exp.Duration = spec.DefaultExplosionDuration;
                    exp.MaxOpacity = spec.DefaultExplosionOpacity;
                }

                exp.Root.transform.position = pos;
                exp.Root.transform.rotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
                exp.Root.transform.localScale = Vector3.one * (exp.TargetScale * 0.2f);
                exp.Renderer.color = new Color(1f, 1f, 1f, SkillVfxOpacityHelper.Apply(exp.MaxOpacity));
                exp.Root.SetActive(true);
            }

            float angleStep = 360f / spec.BurstEmberCount;
            for (int s = 0; s < spec.BurstEmberCount; s++)
            {
                var ember = _emberPool.Acquire();
                if (ember == null) break;

                ember.Position = pos;
                float angle = (s * angleStep + Random.Range(-11f, 11f)) * Mathf.Deg2Rad;
                float speed = evt.IsMeteor ? Random.Range(5.0f, 10.0f) : Random.Range(4.5f, 9.0f);
                ember.Velocity = new Vector2(Mathf.Cos(angle) * speed, Mathf.Sin(angle) * speed);
                ember.Elapsed = 0f;
                ember.Lifetime = evt.IsMeteor ? Random.Range(0.28f, 0.48f) : Random.Range(0.25f, 0.45f);
                ember.DragBase = evt.IsMeteor ? 0.20f : 0.18f;

                ember.Root.transform.position = pos;
                ember.Root.transform.localScale = Vector3.one * (evt.IsMeteor ? Random.Range(0.9f, 1.4f) : Random.Range(0.8f, 1.3f));
                ember.Renderer.color = evt.IsMeteor
                    ? new Color(1.0f, Random.Range(0.4f, 0.85f), 0.1f, 1f)
                    : new Color(1.0f, Random.Range(0.6f, 0.95f), 0.15f, 1f);
                ember.Root.SetActive(true);
            }
        }

        private void OnStormArrowHitExplosion(StormArrowHitExplosionEvent evt)
        {
            var blast = _blastPool.Acquire(recycleOldestWhenFull: true);
            if (blast == null) return;

            blast.Elapsed = 0f;
            blast.Duration = 0.16f;
            blast.MaxScale = Mathf.Max(1.0f, evt.Radius * 2.2f);
            blast.Tf.position = new Vector3(evt.Position.X, evt.Position.Y, -0.1f);
            blast.Tf.localScale = Vector3.one * 0.2f;
            blast.Tf.rotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
            blast.Renderer.color = new Color(0.2f, 1.0f, 0.95f, SkillVfxOpacityHelper.Apply(1.0f));
            blast.Root.SetActive(true);

            var sh = SkillVfxSpecCatalog.StormBowShake;
            CameraFollowView.Instance?.TriggerShake(sh.Key, sh.Duration, sh.Intensity, sh.IsHeavy);
        }

        private void SpawnFlightEmber(Vector2 pos, bool isMeteor)
        {
            var ember = _emberPool.Acquire();
            if (ember == null) return;

            var spec = isMeteor ? SkillVfxSpecCatalog.MeteorSpec : SkillVfxSpecCatalog.FireballSpec;
            ember.Position = pos + Random.insideUnitCircle * (isMeteor ? 0.20f : 0.15f);
            float angle = Random.Range(0f, 360f) * Mathf.Deg2Rad;
            float speed = isMeteor ? Random.Range(1.2f, 3.0f) : Random.Range(1.0f, 2.5f);
            ember.Velocity = new Vector2(Mathf.Cos(angle) * speed, Mathf.Sin(angle) * speed);
            ember.Elapsed = 0f;
            ember.Lifetime = isMeteor ? Random.Range(0.14f, 0.24f) : Random.Range(0.12f, 0.22f);
            ember.DragBase = isMeteor ? 0.20f : 0.18f;

            ember.Root.transform.position = ember.Position;
            ember.Root.transform.localScale = Vector3.one * (isMeteor ? 0.85f : 0.75f);
            ember.Renderer.color = spec.FlightEmberColor;
            ember.Root.SetActive(true);
        }

        private void Update() => TickVisuals(Time.deltaTime);

        public void TickVisuals(float dt)
        {
            if (dt < 0f) return;

            SyncCometVisuals(dt);
            if (dt <= 0f) return;

            for (int i = _explosionPool.ActiveCount - 1; i >= 0; i--)
            {
                var exp = _explosionPool[i];
                exp.Elapsed += dt;
                float progress = Mathf.Clamp01(exp.Elapsed / exp.Duration);

                float scale = Mathf.Lerp(exp.TargetScale * 0.2f, exp.TargetScale, Mathf.Sin(progress * Mathf.PI * 0.5f));
                exp.Root.transform.localScale = Vector3.one * scale;
                exp.Root.transform.Rotate(0f, 0f, exp.RotSpeed * dt);

                Color col = Color.Lerp(Color.white, exp.EndColor, progress);
                col.a = SkillVfxOpacityHelper.Apply(Mathf.Clamp01(1.0f - progress * progress) * exp.MaxOpacity);
                exp.Renderer.color = col;

                if (exp.Elapsed >= exp.Duration)
                {
                    exp.Root.SetActive(false);
                    _explosionPool.ReleaseAt(i);
                }
            }

            for (int i = _emberPool.ActiveCount - 1; i >= 0; i--)
            {
                var ember = _emberPool[i];
                ember.Elapsed += dt;
                if (ember.Elapsed >= ember.Lifetime)
                {
                    ember.Root.SetActive(false);
                    _emberPool.ReleaseAt(i);
                    continue;
                }

                ember.Position += ember.Velocity * dt;
                ember.Velocity *= Mathf.Pow(ember.DragBase, dt);
                ember.Root.transform.position = ember.Position;

                Color col = ember.Renderer.color;
                col.a = SkillVfxOpacityHelper.Apply(1.0f - (ember.Elapsed / ember.Lifetime));
                ember.Renderer.color = col;
            }

            for (int i = _blastPool.ActiveCount - 1; i >= 0; i--)
            {
                var blast = _blastPool[i];
                blast.Elapsed += dt;
                float progress = Mathf.Clamp01(blast.Elapsed / blast.Duration);

                float scale = Mathf.Lerp(0.3f, blast.MaxScale, Mathf.Sin(progress * Mathf.PI * 0.5f));
                float alpha = progress > 0.4f ? 1.0f - ((progress - 0.4f) / 0.6f) : 1.0f;
                blast.Tf.localScale = Vector3.one * scale;
                blast.Renderer.color = new Color(0.25f, 1.0f, 0.95f, SkillVfxOpacityHelper.Apply(alpha * 0.95f));

                if (progress >= 1.0f)
                {
                    blast.Root.SetActive(false);
                    _blastPool.ReleaseAt(i);
                }
            }
        }

        private void SyncCometVisuals(float dt)
        {
            int count = _simulation != null ? Mathf.Min(_simulation.ActiveCometCount, CometVisualPoolSize) : 0;
            var fbCfg = Config.SkillConfigRepository.Instance?.GetConfig()?.Fireball;

            for (int i = 0; i < count; i++)
            {
                var field = _simulation.GetActiveComet(i);
                var slot = _cometSlots[i];
                var spec = field.IsMeteor ? SkillVfxSpecCatalog.MeteorSpec : SkillVfxSpecCatalog.FireballSpec;

                if (slot.BoundFieldId != field.Id)
                {
                    slot.BoundFieldId = field.Id;
                    slot.FlipTimer = 0f;
                    slot.SparkTimer = 0f;
                    slot.FlipY = false;
                    slot.Renderer.flipY = false;
                    slot.Renderer.color = spec.CometTint;
                }

                if (!slot.Root.activeSelf) slot.Root.SetActive(true);

                Vector2 pos = new Vector2(field.Position.X, field.Position.Y);
                slot.Root.transform.position = pos;

                float baseScale = (fbCfg != null && fbCfg.ProjectileScale > 0.05f)
                    ? fbCfg.ProjectileScale * spec.ConfigScaleMultiplier
                    : spec.DefaultProjectileScale;

                slot.FlipTimer += dt;
                if (slot.FlipTimer >= spec.FlipInterval)
                {
                    slot.FlipTimer = 0f;
                    slot.FlipY = !slot.FlipY;
                    slot.Renderer.flipY = slot.FlipY;
                }

                float wobble = field.IsMeteor
                    ? Mathf.Sin(field.DistanceTravelled * 4.5f) * 4.0f
                    : Mathf.Sin(field.Elapsed * 32f) * 3.2f;
                float scalePulse = field.IsMeteor
                    ? 1f + Mathf.Sin(field.DistanceTravelled * 3.5f) * 0.08f
                    : 1f + Mathf.Sin(field.Elapsed * 26f) * 0.06f;

                slot.Root.transform.rotation = Quaternion.Euler(0f, 0f, field.BaseAngleDeg + wobble);
                slot.Root.transform.localScale = Vector3.one * (baseScale * scalePulse);

                slot.SparkTimer += dt;
                if (slot.SparkTimer >= spec.FlightEmberInterval)
                {
                    slot.SparkTimer = 0f;
                    SpawnFlightEmber(pos, field.IsMeteor);
                }
            }

            for (int i = count; i < _activeCometVisualCount; i++)
            {
                _cometSlots[i].Root.SetActive(false);
                _cometSlots[i].BoundFieldId = 0;
            }
            _activeCometVisualCount = count;
        }
    }
}
