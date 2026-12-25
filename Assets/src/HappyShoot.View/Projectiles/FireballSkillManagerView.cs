using UnityEngine;
using HappyShoot.Domain.Combat;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.Spatial;
using HappyShoot.View.Cameras;
using HappyShoot.View.Monsters;
using HappyShoot.View.Utils;

namespace HappyShoot.View.Projectiles
{
    /// <summary>
    /// Presentation manager for Wizard Fireball primary spell, backed by O(1) Stack pooling.
    /// Delegates explosion damage and burn DoT to Domain SkillCombatResolver.
    /// </summary>
    public class FireballSkillManagerView : MonoBehaviour
    {
        private sealed class ActiveFireballComet
        {
            public GameObject Root;
            public SpriteRenderer Renderer;
            public Vector2 StartPos;
            public Vector2 TargetPos;
            public float Elapsed;
            public float TotalDuration;
            public float Radius;
            public float Damage;
            public float SparkTimer;
            public float FlipTimer;
            public bool FlipY;
            public float BaseScale;
            public float BaseAngle;
        }

        private sealed class ActiveFireballExplosion
        {
            public GameObject Root;
            public SpriteRenderer Renderer;
            public float TargetScale;
            public float RotSpeed;
            public float Elapsed;
            public float Duration;
            public float MaxOpacity;
        }

        private sealed class ActiveEmberSpark
        {
            public GameObject Root;
            public SpriteRenderer Renderer;
            public Vector2 Position;
            public Vector2 Velocity;
            public float Elapsed;
            public float Lifetime;
        }

        private const int CometPoolSize = 16;
        private const int ExplosionPoolSize = 16;
        private const int EmberPoolSize = 48;

        private readonly PooledActiveList<ActiveFireballComet> _cometPool = new PooledActiveList<ActiveFireballComet>(CometPoolSize);
        private readonly PooledActiveList<ActiveFireballExplosion> _explosionPool = new PooledActiveList<ActiveFireballExplosion>(ExplosionPoolSize);
        private readonly PooledActiveList<ActiveEmberSpark> _emberPool = new PooledActiveList<ActiveEmberSpark>(EmberPoolSize);

        private EventBus _eventBus;
        private MonsterSpawnerView _spawnerView;
        private Player.PlayerView _playerView;
        private Sprite _cometSprite;
        private Sprite _explosionSprite;
        private Sprite _emberSprite;

        public void Initialize(EventBus eventBus, MonsterSpawnerView spawnerView = null, Player.PlayerView playerView = null)
        {
            _eventBus = eventBus;
            _spawnerView = spawnerView;
            _playerView = playerView;
            _cometSprite = CustomSkillSpriteLoader.GetOrCreateFireballCometSprite();
            _explosionSprite = CustomSkillSpriteLoader.GetOrCreateFireballExplosionSprite();
            _emberSprite = WizardSkillSpriteHelper.GetOrCreateEmberSparkSprite();

            PrewarmPools();
            _eventBus?.Subscribe<FireballLaunchedEvent>(OnFireballLaunched);
        }

        private void OnDestroy()
        {
            _eventBus?.Unsubscribe<FireballLaunchedEvent>(OnFireballLaunched);
        }

        private void PrewarmPools()
        {
            _cometPool.Prewarm(CometPoolSize, i =>
            {
                var go = CreateSpriteGo($"FireballComet_{i}", _cometSprite, 18, out var sr);
                return new ActiveFireballComet { Root = go, Renderer = sr };
            });
            _explosionPool.Prewarm(ExplosionPoolSize, i =>
            {
                var go = CreateSpriteGo($"FireballExplosion_{i}", _explosionSprite, 19, out var sr);
                return new ActiveFireballExplosion { Root = go, Renderer = sr };
            });
            _emberPool.Prewarm(EmberPoolSize, i =>
            {
                var go = CreateSpriteGo($"FireballEmber_{i}", _emberSprite, 20, out var sr);
                return new ActiveEmberSpark { Root = go, Renderer = sr };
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

        private void OnFireballLaunched(FireballLaunchedEvent evt)
        {
            var comet = _cometPool.Acquire();
            if (comet == null) return;

            Vector2 start = new Vector2(evt.StartPosition.X, evt.StartPosition.Y);
            Vector2 target = new Vector2(evt.TargetPosition.X, evt.TargetPosition.Y);
            float dist = Vector2.Distance(start, target);
            float speed = evt.Speed > 0f ? evt.Speed : 18f;

            comet.StartPos = start;
            comet.TargetPos = target;
            comet.Elapsed = 0f;
            comet.TotalDuration = Mathf.Clamp(dist / speed, 0.08f, 0.60f);
            comet.Radius = evt.Radius;
            comet.Damage = evt.Damage;
            comet.SparkTimer = 0f;

            Vector2 dir = (target - start).normalized;
            float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;

            float projScale = 0.50f;
            var cfg = Config.SkillConfigRepository.Instance?.GetConfig()?.Fireball;
            if (cfg != null && cfg.ProjectileScale > 0.05f) projScale = cfg.ProjectileScale;

            comet.BaseScale = projScale;
            comet.BaseAngle = angle;
            comet.FlipTimer = 0f;
            comet.FlipY = false;
            comet.Renderer.flipY = false;

            comet.Root.transform.position = start;
            comet.Root.transform.rotation = Quaternion.Euler(0f, 0f, angle);
            comet.Root.transform.localScale = Vector3.one * projScale;
            comet.Renderer.color = Color.white;
            comet.Root.SetActive(true);
        }

        private void SpawnExplosion(Vector2 pos, float radius)
        {
            CameraFollowView.Instance?.TriggerShake("fireball", duration: 0.14f, intensity: 0.22f, isHeavy: false);
            if (_playerView != null)
            {
                Vector2 kick = new Vector2(_playerView.transform.position.x - pos.x, _playerView.transform.position.y - pos.y);
                CameraFollowView.Instance?.TriggerDirectionalKick(kick, 0.11f);
            }

            var exp = _explosionPool.Acquire();
            if (exp != null)
            {
                exp.TargetScale = Mathf.Max(0.8f, radius * 1.05f);
                exp.RotSpeed = Random.Range(-180f, 180f);
                exp.Elapsed = 0f;

                var fbCfg = Config.SkillConfigRepository.Instance.GetConfig()?.Fireball;
                exp.Duration = (fbCfg != null && fbCfg.HitEffectDuration > 0.01f) ? fbCfg.HitEffectDuration : 0.26f;
                exp.MaxOpacity = (fbCfg != null && fbCfg.HitEffectOpacity > 0.01f) ? fbCfg.HitEffectOpacity : 1.0f;

                exp.Root.transform.position = pos;
                exp.Root.transform.rotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
                exp.Root.transform.localScale = Vector3.one * (exp.TargetScale * 0.2f);
                exp.Renderer.color = new Color(1f, 1f, 1f, exp.MaxOpacity);
                exp.Root.SetActive(true);
            }

            for (int spawned = 0; spawned < 8; spawned++)
            {
                var ember = _emberPool.Acquire();
                if (ember == null) break;

                ember.Position = pos;
                float angle = (spawned * 45f + Random.Range(-12f, 12f)) * Mathf.Deg2Rad;
                float speed = Random.Range(4.5f, 9.0f);
                ember.Velocity = new Vector2(Mathf.Cos(angle) * speed, Mathf.Sin(angle) * speed);
                ember.Elapsed = 0f;
                ember.Lifetime = Random.Range(0.25f, 0.45f);

                ember.Root.transform.position = pos;
                ember.Root.transform.localScale = Vector3.one * Random.Range(0.8f, 1.3f);
                ember.Renderer.color = new Color(1.0f, Random.Range(0.6f, 0.95f), 0.15f, 1f);
                ember.Root.SetActive(true);
            }
        }

        private void SpawnFlightEmber(Vector2 pos)
        {
            var ember = _emberPool.Acquire();
            if (ember == null) return;

            ember.Position = pos + Random.insideUnitCircle * 0.15f;
            float angle = Random.Range(0f, 360f) * Mathf.Deg2Rad;
            float speed = Random.Range(1.0f, 2.5f);
            ember.Velocity = new Vector2(Mathf.Cos(angle) * speed, Mathf.Sin(angle) * speed);
            ember.Elapsed = 0f;
            ember.Lifetime = Random.Range(0.12f, 0.22f);

            ember.Root.transform.position = ember.Position;
            ember.Root.transform.localScale = Vector3.one * 0.75f;
            ember.Renderer.color = new Color(1.0f, 0.55f, 0.1f, 0.85f);
            ember.Root.SetActive(true);
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            for (int i = _cometPool.ActiveCount - 1; i >= 0; i--)
            {
                var c = _cometPool[i];
                c.Elapsed += dt;
                float progress = Mathf.Clamp01(c.Elapsed / c.TotalDuration);
                Vector2 curPos = Vector2.Lerp(c.StartPos, c.TargetPos, progress);
                c.Root.transform.position = curPos;

                c.FlipTimer += dt;
                if (c.FlipTimer >= 0.072f)
                {
                    c.FlipTimer = 0f;
                    c.FlipY = !c.FlipY;
                    c.Renderer.flipY = c.FlipY;
                }

                c.Root.transform.rotation = Quaternion.Euler(0f, 0f, c.BaseAngle + Mathf.Sin(c.Elapsed * 32f) * 3.2f);
                c.Root.transform.localScale = Vector3.one * (c.BaseScale * (1f + Mathf.Sin(c.Elapsed * 26f) * 0.06f));

                c.SparkTimer += dt;
                if (c.SparkTimer >= 0.035f)
                {
                    c.SparkTimer = 0f;
                    SpawnFlightEmber(curPos);
                }

                if (progress >= 1.0f)
                {
                    c.Root.SetActive(false);
                    _cometPool.ReleaseAt(i);
                    SpawnExplosion(c.TargetPos, c.Radius);
                    SkillCombatResolver.ResolveFireballExplosion(
                        _playerView?.Entity, new Vector2D(c.TargetPos.x, c.TargetPos.y),
                        c.Radius, c.Damage, _spawnerView?.MonsterGrid, _eventBus);
                    _eventBus?.Publish(new PlaySoundEvent(SoundEffectType.Fireball, volume: 0.90f));
                }
            }

            for (int i = _explosionPool.ActiveCount - 1; i >= 0; i--)
            {
                var exp = _explosionPool[i];
                exp.Elapsed += dt;
                float progress = Mathf.Clamp01(exp.Elapsed / exp.Duration);

                float scale = Mathf.Lerp(exp.TargetScale * 0.2f, exp.TargetScale, Mathf.Sin(progress * Mathf.PI * 0.5f));
                exp.Root.transform.localScale = Vector3.one * scale;
                exp.Root.transform.Rotate(0f, 0f, exp.RotSpeed * dt);

                Color col = Color.Lerp(Color.white, new Color(1f, 0.45f, 0.1f, 1f), progress);
                col.a = Utils.SkillVfxOpacityHelper.Apply(Mathf.Clamp01(1.0f - progress * progress) * exp.MaxOpacity);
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
                ember.Velocity *= Mathf.Pow(0.18f, dt);
                ember.Root.transform.position = ember.Position;

                Color col = ember.Renderer.color;
                col.a = Utils.SkillVfxOpacityHelper.Apply(1.0f - (ember.Elapsed / ember.Lifetime));
                ember.Renderer.color = col;
            }
        }
    }
}
