using UnityEngine;
using HappyShoot.Domain.Events;
using HappyShoot.View.Cameras;
using HappyShoot.View.Utils;

namespace HappyShoot.View.Projectiles
{
    /// <summary>
    /// Presentation View for Wizard's Chain Lightning, Gigastorm, Frost Nova, Blizzard Nova, and Ice Shatter VFX.
    /// Backed by O(1) Stack-based PooledActiveList pools (Nova 12 / Lightning 180 / Shards 32 / Sparks 24).
    /// </summary>
    public class MagicSkillManagerView : MonoBehaviour
    {
        private const int NovaPoolSize = 12;
        private const int LightningPoolSize = 180;
        private const int ShardPoolSize = 32;
        private const int SparkPoolSize = 24;

        private readonly PooledActiveList<FrostNovaInstance> _novaPool = new PooledActiveList<FrostNovaInstance>(NovaPoolSize);
        private readonly PooledActiveList<LightningSegment> _lightningPool = new PooledActiveList<LightningSegment>(LightningPoolSize);
        private readonly PooledActiveList<IceShardInstance> _shardPool = new PooledActiveList<IceShardInstance>(ShardPoolSize);
        private readonly PooledActiveList<ElectricSparkInstance> _sparkPool = new PooledActiveList<ElectricSparkInstance>(SparkPoolSize);

        private EventBus _eventBus;
        private Sprite _iceShardSprite;
        private Sprite _electricSparkSprite;

        public void Initialize(EventBus eventBus)
        {
            _eventBus = eventBus;
            _eventBus?.Subscribe<FrostNovaExecutedEvent>(OnFrostNovaExecuted);
            _eventBus?.Subscribe<BlizzardNovaExecutedEvent>(OnBlizzardNovaExecuted);
            _eventBus?.Subscribe<ChainLightningExecutedEvent>(OnChainLightningExecuted);
            _eventBus?.Subscribe<GigastormLightningExecutedEvent>(OnGigastormLightningExecuted);
            _eventBus?.Subscribe<MonsterShatteredEvent>(OnMonsterShattered);

            PrewarmPools();
        }

        private void OnDestroy()
        {
            _eventBus?.Unsubscribe<FrostNovaExecutedEvent>(OnFrostNovaExecuted);
            _eventBus?.Unsubscribe<BlizzardNovaExecutedEvent>(OnBlizzardNovaExecuted);
            _eventBus?.Unsubscribe<ChainLightningExecutedEvent>(OnChainLightningExecuted);
            _eventBus?.Unsubscribe<GigastormLightningExecutedEvent>(OnGigastormLightningExecuted);
            _eventBus?.Unsubscribe<MonsterShatteredEvent>(OnMonsterShattered);
        }

        private void PrewarmPools()
        {
            var frostSprite = CustomSkillSpriteLoader.GetOrCreateFrostNovaRingSprite();
            var lightningBeamSprite = CustomSkillSpriteLoader.GetOrCreateChainLightningSprite();
            _iceShardSprite = CustomSkillSpriteLoader.GetOrCreateIceShardSprite();
            _electricSparkSprite = CustomSkillSpriteLoader.GetOrCreateLightningSparkSprite();

            _novaPool.Prewarm(NovaPoolSize, i =>
            {
                var go = CreatePooledObject($"FrostNova_{i + 1}", frostSprite, 26);
                return new FrostNovaInstance { GameObject = go, Transform = go.transform, Renderer = go.GetComponent<SpriteRenderer>() };
            });
            _lightningPool.Prewarm(LightningPoolSize, i =>
            {
                var go = CreatePooledObject($"Lightning_{i + 1}", lightningBeamSprite, 28);
                return new LightningSegment { GameObject = go, Transform = go.transform, Renderer = go.GetComponent<SpriteRenderer>() };
            });
            _shardPool.Prewarm(ShardPoolSize, i =>
            {
                var go = CreatePooledObject($"IceShard_{i + 1}", _iceShardSprite, 27);
                return new IceShardInstance { GameObject = go, Transform = go.transform, Renderer = go.GetComponent<SpriteRenderer>() };
            });
            _sparkPool.Prewarm(SparkPoolSize, i =>
            {
                var go = CreatePooledObject($"ElecSpark_{i + 1}", _electricSparkSprite, 29);
                return new ElectricSparkInstance { GameObject = go, Transform = go.transform, Renderer = go.GetComponent<SpriteRenderer>() };
            });
        }

        private GameObject CreatePooledObject(string name, Sprite sprite, int sortingOrder)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            SortingLayerHelper.ApplyLayer(sr, SortingLayerHelper.VfxProjectilesId, sortingOrder);
            go.SetActive(false);
            return go;
        }

        private void OnFrostNovaExecuted(FrostNovaExecutedEvent e)
        {
            var fnCfg = Config.SkillConfigRepository.Instance.GetConfig()?.FrostNova;
            float hitDuration = (fnCfg != null && fnCfg.HitEffectDuration > 0.01f) ? fnCfg.HitEffectDuration : 0.40f;
            float hitOpacity = (fnCfg != null && fnCfg.HitEffectOpacity > 0.01f) ? fnCfg.HitEffectOpacity : 0.95f;

            var item = _novaPool.Acquire(recycleOldestWhenFull: true);
            if (item != null)
            {
                item.IsActive = true;
                item.Timer = hitDuration;
                item.Duration = hitDuration;
                item.MaxOpacity = hitOpacity;
                item.TargetScale = e.Radius * 2.0f;
                item.RotSpeed = 0f;
                item.Transform.position = new Vector3(e.CenterPosition.X, e.CenterPosition.Y, 0f);
                item.Transform.rotation = Quaternion.identity;
                item.Transform.localScale = Vector3.zero;
                item.Renderer.color = new Color(0.4f, 0.9f, 1.0f, hitOpacity);
                item.GameObject.SetActive(true);
            }
            CameraFollowView.Instance?.TriggerShake("frost_nova", duration: 0.14f, intensity: 0.18f, isHeavy: false);
        }

        private void OnBlizzardNovaExecuted(BlizzardNovaExecutedEvent e)
        {
            for (int w = 0; w < 2; w++)
            {
                var item = _novaPool.Acquire(recycleOldestWhenFull: true);
                if (item == null) break;
                item.IsActive = true;
                item.Timer = 0.46f + w * 0.08f;
                item.Duration = 0.46f + w * 0.08f;
                item.MaxOpacity = 1.0f;
                item.TargetScale = e.Radius * (2.0f + w * 0.25f);
                item.RotSpeed = 0f;
                item.Transform.position = new Vector3(e.CenterPosition.X, e.CenterPosition.Y, 0f);
                item.Transform.rotation = (w == 0) ? Quaternion.identity : Quaternion.Euler(0f, 0f, 22.5f);
                item.Transform.localScale = Vector3.zero;
                item.Renderer.color = (w == 0) ? new Color(0.3f, 0.9f, 1.0f, 1.0f) : new Color(0.7f, 1.0f, 1.0f, 0.85f);
                item.GameObject.SetActive(true);
            }

            Vector2 origin = new Vector2(e.CenterPosition.X, e.CenterPosition.Y);
            for (int s = 0; s < e.ShardCount; s++)
            {
                var item = _shardPool.Acquire();
                if (item == null) break;
                item.IsActive = true;
                item.Transform.position = origin;
                item.Transform.localScale = Vector3.one * Random.Range(0.85f, 1.15f);
                item.Timer = 0f;
                item.Lifetime = 0.48f;
                float angle = (s * (360f / e.ShardCount) + Random.Range(-5f, 5f)) * Mathf.Deg2Rad;
                item.Velocity = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * Random.Range(7.0f, 10.5f);
                item.RotSpeed = Random.Range(-500f, 500f);
                item.Renderer.color = new Color(0.95f, 1.0f, 1.0f, 1.0f);
                item.GameObject.SetActive(true);
            }

            CameraFollowView.Instance?.TriggerShake("blizzard_nova", duration: 0.18f, intensity: 0.25f);
        }

        private void OnGigastormLightningExecuted(GigastormLightningExecutedEvent e)
        {
            if (e.TargetPositions == null || e.TargetPositions.Count == 0) return;
            Vector3 prevPos = new Vector3(e.StartPosition.X, e.StartPosition.Y, 0f);

            for (int t = 0; t < e.TargetPositions.Count; t++)
            {
                Vector3 currentPos = new Vector3(e.TargetPositions[t].X, e.TargetPositions[t].Y, 0f);
                SpawnGigastormLightning(prevPos, currentPos);
                SpawnGigastormNodeSpark(currentPos);
                prevPos = currentPos;
            }
            CameraFollowView.Instance?.TriggerShake("gigastorm_lightning", duration: 0.15f, intensity: 0.22f);
        }

        private void SpawnGigastormLightning(Vector3 from, Vector3 to)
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
                float t = (s == segments) ? 1f : (segments == 2 ? Random.Range(0.36f, 0.64f) : (s == 1 ? Random.Range(0.26f, 0.42f) : Random.Range(0.58f, 0.74f)));
                float waveFactor = (s == 1) ? sideBias * Random.Range(0.50f, 0.95f) : -sideBias * Random.Range(0.30f, 0.65f);
                float jitter = (s == segments) ? 0f : waveFactor * Mathf.Min(totalDist * 0.20f, 0.95f);
                Vector3 next = (s == segments) ? to : (Vector3.Lerp(from, to, t) + perp * jitter);

                SpawnSingleSegment(cur, next, 2.0f, new Color(0.12f, 0.80f, 1.0f, 0.95f), 28, duration: 0.16f);
                SpawnSingleSegment(cur, next, 1.05f, new Color(1.0f, 1.0f, 0.95f, 1.0f), 29, duration: 0.16f);
                cur = next;
            }

            if (totalDist > 1.4f)
            {
                Vector3 forkMid = Vector3.Lerp(from, to, Random.Range(0.35f, 0.65f)) + perp * (-sideBias * Random.Range(0.40f, 0.80f));
                SpawnSingleSegment(from, forkMid, 0.70f, new Color(0.25f, 0.75f, 1.0f, 0.75f), 28, duration: 0.12f);
                SpawnSingleSegment(forkMid, to, 0.70f, new Color(0.25f, 0.75f, 1.0f, 0.75f), 28, duration: 0.12f);
            }
        }

        private void SpawnGigastormNodeSpark(Vector3 pos)
        {
            for (int spawned = 0; spawned < 3; spawned++)
            {
                var item = _sparkPool.Acquire();
                if (item == null) break;
                item.IsActive = true;
                item.Transform.position = pos;
                item.Transform.localScale = Vector3.one * Random.Range(0.85f, 1.25f);
                item.Timer = 0f;
                item.Lifetime = 0.22f;
                item.MaxOpacity = 0.75f;
                float angle = (spawned * 120f + Random.Range(-20f, 20f)) * Mathf.Deg2Rad;
                item.Velocity = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * Random.Range(2.0f, 3.5f);
                item.Renderer.color = (spawned % 2 == 0) ? new Color(1.0f, 0.98f, 0.40f, 0.75f) : new Color(0.40f, 0.95f, 1.0f, 0.75f);
                item.GameObject.SetActive(true);
            }
        }

        private void OnMonsterShattered(MonsterShatteredEvent e)
        {
            Vector2 origin = new Vector2(e.Position.X, e.Position.Y);
            for (int s = 0; s < 8; s++)
            {
                var item = _shardPool.Acquire();
                if (item == null) break;
                item.IsActive = true;
                item.Transform.position = origin;
                item.Transform.localScale = Vector3.one * Random.Range(0.45f, 0.65f);
                item.Timer = 0f;
                item.Lifetime = Random.Range(0.35f, 0.55f);
                float angle = Random.Range(0f, 360f) * Mathf.Deg2Rad;
                item.Velocity = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * Random.Range(3.5f, 8.0f);
                item.RotSpeed = Random.Range(-400f, 400f);
                item.Renderer.color = new Color(0.92f, 0.98f, 1.0f, 1.0f);
                item.GameObject.SetActive(true);
            }
        }

        private void OnChainLightningExecuted(ChainLightningExecutedEvent e)
        {
            if (e.TargetPositions == null || e.TargetPositions.Count == 0) return;
            Vector3 prevPos = new Vector3(e.StartPosition.X, e.StartPosition.Y, 0f);

            for (int t = 0; t < e.TargetPositions.Count; t++)
            {
                Vector3 currentPos = new Vector3(e.TargetPositions[t].X, e.TargetPositions[t].Y, 0f);
                SpawnFractalLightning(prevPos, currentPos);
                SpawnChainNodeSpark(currentPos);
                prevPos = currentPos;
            }
            CameraFollowView.Instance?.TriggerShake("chain_lightning", duration: 0.10f, intensity: 0.14f, isHeavy: false);
        }

        private void SpawnChainNodeSpark(Vector3 pos)
        {
            var clCfg = Config.SkillConfigRepository.Instance.GetConfig()?.ChainLightning;
            float hitDuration = (clCfg != null && clCfg.HitEffectDuration > 0.01f) ? clCfg.HitEffectDuration : 0.20f;
            float hitOpacity = (clCfg != null && clCfg.HitEffectOpacity > 0.01f) ? clCfg.HitEffectOpacity : 0.70f;

            for (int spawned = 0; spawned < 2; spawned++)
            {
                var item = _sparkPool.Acquire();
                if (item == null) break;
                item.IsActive = true;
                item.Transform.position = pos;
                item.Transform.localScale = Vector3.one * Random.Range(0.80f, 1.20f);
                item.Timer = 0f;
                item.Lifetime = hitDuration;
                item.MaxOpacity = hitOpacity;
                item.Velocity = Random.insideUnitCircle * Random.Range(1.2f, 2.5f);
                item.Renderer.color = new Color(0.98f, 1.0f, 0.45f, hitOpacity);
                item.GameObject.SetActive(true);
            }
        }

        private void SpawnFractalLightning(Vector3 from, Vector3 to)
        {
            Vector3 diff = to - from;
            float totalDist = diff.magnitude;
            if (totalDist < 0.05f) return;

            Vector3 perp = new Vector3(-diff.y, diff.x, 0f).normalized;
            int segments = (totalDist < 2.0f) ? 1 : ((totalDist < 4.5f) ? 2 : 3);
            Vector3 cur = from;
            float sideBias = Random.value > 0.5f ? 1f : -1f;

            for (int s = 1; s <= segments; s++)
            {
                float t = (s == segments) ? 1f : (segments == 2 ? Random.Range(0.38f, 0.62f) : (s == 1 ? Random.Range(0.28f, 0.44f) : Random.Range(0.60f, 0.74f)));
                float waveFactor = (s == 1) ? sideBias * Random.Range(0.45f, 0.85f) : -sideBias * Random.Range(0.25f, 0.60f);
                float jitter = (s == segments) ? 0f : waveFactor * Mathf.Min(totalDist * 0.18f, 0.85f);
                Vector3 next = (s == segments) ? to : (Vector3.Lerp(from, to, t) + perp * jitter);

                SpawnSingleSegment(cur, next, 1.45f, new Color(0.20f, 0.85f, 1.0f, 0.95f), 28, duration: 0.15f);
                SpawnSingleSegment(cur, next, 0.70f, Color.white, 29, duration: 0.15f);
                cur = next;
            }
        }

        private void SpawnSingleSegment(Vector3 from, Vector3 to, float width, Color color, int sortOrder, float duration = 0.14f)
        {
            Vector3 diff = to - from;
            float dist = diff.magnitude;
            if (dist < 0.05f) return;

            var item = _lightningPool.Acquire();
            if (item == null) return;

            item.IsActive = true;
            item.Timer = duration;
            item.Duration = duration;
            float length = dist * 1.20f + 0.18f;
            item.BaseWidth = width;
            item.BaseLength = length;
            item.BaseColor = color;
            item.FlipTimer = 0f;

            Vector3 mid = (from + to) * 0.5f;
            float angle = Mathf.Atan2(diff.y, diff.x) * Mathf.Rad2Deg;
            item.BaseAngle = angle;
            item.BasePosition = mid;

            item.Transform.position = mid;
            item.Transform.rotation = Quaternion.Euler(0f, 0f, angle);
            item.Transform.localScale = new Vector3(length, width, 1f);
            item.Renderer.color = color;
            SortingLayerHelper.ApplyLayer(item.Renderer, SortingLayerHelper.VfxProjectilesId, sortOrder);
            item.Renderer.flipX = Random.value > 0.5f;
            item.Renderer.flipY = Random.value > 0.5f;
            item.GameObject.SetActive(true);
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            for (int i = _novaPool.ActiveCount - 1; i >= 0; i--)
            {
                var item = _novaPool[i];
                item.Timer -= dt;
                float progress = 1.0f - Mathf.Clamp01(item.Timer / item.Duration);
                float thrust = 1.0f - Mathf.Pow(1.0f - progress, 4.2f);
                item.Transform.localScale = Vector3.one * (item.TargetScale * thrust);
                float alpha = Utils.SkillVfxOpacityHelper.Apply(Mathf.Pow(1.0f - progress, 0.85f));
                float flash = Mathf.Max(0f, 1.0f - progress * 4.0f);
                item.Renderer.color = Color.Lerp(
                    new Color(0.35f, 0.88f, 1.0f, alpha * item.MaxOpacity),
                    new Color(0.95f, 1.0f, 1.0f, alpha * item.MaxOpacity), flash);
                if (item.Timer <= 0f)
                {
                    item.IsActive = false;
                    item.GameObject.SetActive(false);
                    _novaPool.ReleaseAt(i);
                }
            }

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

                float alpha = Utils.SkillVfxOpacityHelper.Apply(Mathf.Clamp01(item.Timer / item.Duration));
                item.Renderer.color = new Color(item.BaseColor.r, item.BaseColor.g, item.BaseColor.b, alpha * item.BaseColor.a * Random.Range(0.85f, 1.15f));

                if (item.Timer <= 0f)
                {
                    item.IsActive = false;
                    item.GameObject.SetActive(false);
                    _lightningPool.ReleaseAt(i);
                }
            }

            for (int i = _shardPool.ActiveCount - 1; i >= 0; i--)
            {
                var item = _shardPool[i];
                item.Timer += dt;
                item.Transform.position += (Vector3)(item.Velocity * dt);
                item.Velocity *= Mathf.Pow(0.15f, dt);
                item.Transform.Rotate(0f, 0f, item.RotSpeed * dt);

                float t = item.Timer / item.Lifetime;
                Color col = item.Renderer.color;
                col.a = Utils.SkillVfxOpacityHelper.Apply(Mathf.Clamp01((1.0f - t) * 1.6f));
                item.Renderer.color = col;
                if (t >= 1.0f)
                {
                    item.IsActive = false;
                    item.GameObject.SetActive(false);
                    _shardPool.ReleaseAt(i);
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
                col.a = Utils.SkillVfxOpacityHelper.Apply(Mathf.Clamp01((1.0f - t) * item.MaxOpacity));
                item.Renderer.color = col;
                if (t >= 1.0f)
                {
                    item.IsActive = false;
                    item.GameObject.SetActive(false);
                    _sparkPool.ReleaseAt(i);
                }
            }
        }
    }
}
