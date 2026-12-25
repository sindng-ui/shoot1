using System.Collections.Generic;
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
    /// Presentation manager for Evolved Meteor Strike (Inferno Fireball),
    /// using O(1) Stack-backed pooling and delegating collision & explosion combat to SkillCombatResolver.
    /// </summary>
    public class MeteorStrikeManagerView : MonoBehaviour
    {
        private sealed class ActiveInfernoComet
        {
            public GameObject Root;
            public SpriteRenderer Renderer;
            public Vector2 StartPos;
            public Vector2 Direction;
            public float Speed;
            public float DistanceTravelled;
            public float MaxDistance;
            public float Radius;
            public float Damage;
            public int PiercesRemaining;
            public float SparkTimer;
            public float FlipTimer;
            public bool FlipY;
            public float BaseScale;
            public float BaseAngle;
            public readonly HashSet<int> HitMonsterIds = new HashSet<int>();
        }

        private sealed class ActiveInfernoExplosion
        {
            public GameObject Root;
            public SpriteRenderer Renderer;
            public float TargetScale;
            public float RotSpeed;
            public float Elapsed;
            public float Duration;
        }

        private sealed class ActiveInfernoEmber
        {
            public GameObject Root;
            public SpriteRenderer Renderer;
            public Vector2 Position;
            public Vector2 Velocity;
            public float Elapsed;
            public float Lifetime;
        }

        private const int CometPoolSize = 18;
        private const int ExplosionPoolSize = 24;
        private const int EmberPoolSize = 64;

        private readonly PooledActiveList<ActiveInfernoComet> _cometPool = new PooledActiveList<ActiveInfernoComet>(CometPoolSize);
        private readonly PooledActiveList<ActiveInfernoExplosion> _explosionPool = new PooledActiveList<ActiveInfernoExplosion>(ExplosionPoolSize);
        private readonly PooledActiveList<ActiveInfernoEmber> _emberPool = new PooledActiveList<ActiveInfernoEmber>(EmberPoolSize);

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
            _eventBus?.Subscribe<MeteorStrikeLaunchedEvent>(OnMeteorStrikeLaunched);
        }

        private void OnDestroy()
        {
            _eventBus?.Unsubscribe<MeteorStrikeLaunchedEvent>(OnMeteorStrikeLaunched);
        }

        private void PrewarmPools()
        {
            _cometPool.Prewarm(CometPoolSize, i =>
            {
                var go = CreateSpriteGo($"InfernoComet_{i}", _cometSprite, 24, out var sr);
                return new ActiveInfernoComet { Root = go, Renderer = sr };
            });

            _explosionPool.Prewarm(ExplosionPoolSize, i =>
            {
                var go = CreateSpriteGo($"InfernoExplosion_{i}", _explosionSprite, 25, out var sr);
                return new ActiveInfernoExplosion { Root = go, Renderer = sr };
            });

            _emberPool.Prewarm(EmberPoolSize, i =>
            {
                var go = CreateSpriteGo($"InfernoEmber_{i}", _emberSprite, 26, out var sr);
                return new ActiveInfernoEmber { Root = go, Renderer = sr };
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

        private void OnMeteorStrikeLaunched(MeteorStrikeLaunchedEvent evt)
        {
            var comet = _cometPool.Acquire();
            if (comet == null) return;

            Vector2 start = new Vector2(evt.StartPosition.X, evt.StartPosition.Y);
            Vector2 target = new Vector2(evt.TargetPosition.X, evt.TargetPosition.Y);
            Vector2 dir = (target - start).normalized;
            if (dir.sqrMagnitude < 0.001f) dir = Vector2.right;

            comet.StartPos = start;
            comet.Direction = dir;
            comet.Speed = evt.Speed > 0f ? evt.Speed : 15f;
            comet.DistanceTravelled = 0f;
            comet.MaxDistance = Mathf.Max(Vector2.Distance(start, target) + 4.0f, 10.0f);
            comet.Radius = evt.Radius;
            comet.Damage = evt.Damage;
            comet.PiercesRemaining = evt.MaxPierces;
            comet.SparkTimer = 0f;
            comet.HitMonsterIds.Clear();

            float projScale = 0.85f;
            var cfg = Config.SkillConfigRepository.Instance?.GetConfig()?.Fireball;
            if (cfg != null && cfg.ProjectileScale > 0.05f) projScale = cfg.ProjectileScale * 1.5f;

            float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
            comet.BaseScale = projScale;
            comet.BaseAngle = angle;
            comet.FlipTimer = 0f;
            comet.FlipY = false;
            comet.Renderer.flipY = false;

            comet.Root.transform.position = start;
            comet.Root.transform.rotation = Quaternion.Euler(0f, 0f, angle);
            comet.Root.transform.localScale = Vector3.one * projScale;
            comet.Renderer.color = new Color(1.0f, 0.45f, 0.15f, 1.0f);
            comet.Root.SetActive(true);
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            ISpatialGrid2D grid = _spawnerView != null ? _spawnerView.MonsterGrid : null;

            for (int i = _cometPool.ActiveCount - 1; i >= 0; i--)
            {
                var c = _cometPool[i];
                c.DistanceTravelled += c.Speed * dt;
                Vector2 curPos = c.StartPos + c.Direction * c.DistanceTravelled;
                c.Root.transform.position = curPos;

                c.FlipTimer += dt;
                if (c.FlipTimer >= 0.068f)
                {
                    c.FlipTimer = 0f;
                    c.FlipY = !c.FlipY;
                    c.Renderer.flipY = c.FlipY;
                }

                c.Root.transform.rotation = Quaternion.Euler(0f, 0f, c.BaseAngle + Mathf.Sin(c.DistanceTravelled * 4.5f) * 4.0f);
                c.Root.transform.localScale = Vector3.one * (c.BaseScale * (1f + Mathf.Sin(c.DistanceTravelled * 3.5f) * 0.08f));

                c.SparkTimer += dt;
                if (c.SparkTimer >= 0.025f)
                {
                    c.SparkTimer = 0f;
                    SpawnFlightEmber(curPos);
                }

                bool triggerExplosion = SkillCombatResolver.CheckMeteorCometCollision(
                    new Vector2D(curPos.x, curPos.y), 0.7f, c.HitMonsterIds, grid);

                if (triggerExplosion)
                {
                    SpawnExplosion(curPos, c.Radius);
                    SkillCombatResolver.ResolveMeteorExplosion(
                        _playerView?.Entity, new Vector2D(curPos.x, curPos.y), c.Radius, c.Damage, grid, _eventBus);

                    if (c.PiercesRemaining > 0) c.PiercesRemaining--;
                    else
                    {
                        c.Root.SetActive(false);
                        _cometPool.ReleaseAt(i);
                    }
                }
                else if (c.DistanceTravelled >= c.MaxDistance)
                {
                    c.Root.SetActive(false);
                    _cometPool.ReleaseAt(i);
                    SpawnExplosion(curPos, c.Radius);
                    SkillCombatResolver.ResolveMeteorExplosion(
                        _playerView?.Entity, new Vector2D(curPos.x, curPos.y), c.Radius, c.Damage, grid, _eventBus);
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

                Color col = Color.Lerp(Color.white, new Color(1f, 0.25f, 0.05f, 1f), progress);
                col.a = Utils.SkillVfxOpacityHelper.Apply(Mathf.Clamp01(1.0f - progress * progress) * 0.95f);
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
                ember.Velocity *= Mathf.Pow(0.20f, dt);
                ember.Root.transform.position = ember.Position;

                Color col = ember.Renderer.color;
                col.a = Utils.SkillVfxOpacityHelper.Apply(1.0f - (ember.Elapsed / ember.Lifetime));
                ember.Renderer.color = col;
            }
        }

        private void SpawnExplosion(Vector2 pos, float radius)
        {
            CameraFollowView.Instance?.TriggerShake("meteor_strike", duration: 0.16f, intensity: 0.26f);
            if (_playerView != null)
            {
                Vector2 kick = new Vector2(_playerView.transform.position.x - pos.x, _playerView.transform.position.y - pos.y);
                CameraFollowView.Instance?.TriggerDirectionalKick(kick, 0.16f);
            }
            HitStopManager.Instance?.TriggerTieredHitStop(HitStopTier.Heavy, 0.045f, 0.10f);

            var exp = _explosionPool.Acquire();
            if (exp != null)
            {
                exp.TargetScale = Mathf.Max(1.0f, radius * 1.15f);
                exp.RotSpeed = Random.Range(-200f, 200f);
                exp.Elapsed = 0f;
                exp.Duration = 0.28f;

                exp.Root.transform.position = pos;
                exp.Root.transform.rotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
                exp.Root.transform.localScale = Vector3.one * (exp.TargetScale * 0.2f);
                exp.Renderer.color = Color.white;
                exp.Root.SetActive(true);
            }

            for (int spawned = 0; spawned < 10; spawned++)
            {
                var ember = _emberPool.Acquire();
                if (ember == null) break;

                ember.Position = pos;
                float angle = (spawned * 36f + Random.Range(-10f, 10f)) * Mathf.Deg2Rad;
                float speed = Random.Range(5.0f, 10.0f);
                ember.Velocity = new Vector2(Mathf.Cos(angle) * speed, Mathf.Sin(angle) * speed);
                ember.Elapsed = 0f;
                ember.Lifetime = Random.Range(0.28f, 0.48f);

                ember.Root.transform.position = pos;
                ember.Root.transform.localScale = Vector3.one * Random.Range(0.9f, 1.4f);
                ember.Renderer.color = new Color(1.0f, Random.Range(0.4f, 0.85f), 0.1f, 1f);
                ember.Root.SetActive(true);
            }
        }

        private void SpawnFlightEmber(Vector2 pos)
        {
            var ember = _emberPool.Acquire();
            if (ember == null) return;

            ember.Position = pos + Random.insideUnitCircle * 0.2f;
            float angle = Random.Range(0f, 360f) * Mathf.Deg2Rad;
            float speed = Random.Range(1.2f, 3.0f);
            ember.Velocity = new Vector2(Mathf.Cos(angle) * speed, Mathf.Sin(angle) * speed);
            ember.Elapsed = 0f;
            ember.Lifetime = Random.Range(0.14f, 0.24f);

            ember.Root.transform.position = ember.Position;
            ember.Root.transform.localScale = Vector3.one * 0.85f;
            ember.Renderer.color = new Color(1.0f, 0.40f, 0.05f, 0.9f);
            ember.Root.SetActive(true);
        }
    }
}
