using System.Collections.Generic;
using UnityEngine;
using HappyShoot.Domain.Events;
using HappyShoot.View.Utils;

namespace HappyShoot.View.Projectiles
{
    /// <summary>
    /// Unified non-singleton VFX renderer #3: Radial Shockwaves, Cyclones, Blood Drain &amp; Frost Novas.
    /// Consolidates GroundStompManagerView, WhirlwindManagerView, BloodEaterManagerView,
    /// and the FrostNova/BlizzardNova/IceShatter portion of MagicSkillManagerView (0-GC pools).
    /// </summary>
    public sealed partial class RadialSlashWaveVfxView : MonoBehaviour
    {
        private const int RupturePoolSize = 48;
        private const int WhirlwindPoolSize = 16;
        private const int BloodParticlePoolSize = 48;
        private const int BloodOrbPoolSize = 48;
        private const int NovaPoolSize = 12;
        private const int IceShardPoolSize = 32;

        private readonly PooledActiveList<RuptureWaveVisual> _rupturePool = new PooledActiveList<RuptureWaveVisual>(RupturePoolSize);
        private readonly PooledActiveList<WhirlwindVisual> _whirlwindPool = new PooledActiveList<WhirlwindVisual>(WhirlwindPoolSize);
        private readonly PooledActiveList<BloodParticleVisual> _bloodParticlePool = new PooledActiveList<BloodParticleVisual>(BloodParticlePoolSize);
        private readonly PooledActiveList<BloodDrainOrbVisual> _bloodOrbPool = new PooledActiveList<BloodDrainOrbVisual>(BloodOrbPoolSize);
        private readonly PooledActiveList<RadialNovaVisual> _novaPool = new PooledActiveList<RadialNovaVisual>(NovaPoolSize);
        private readonly PooledActiveList<IceShardVisual> _iceShardPool = new PooledActiveList<IceShardVisual>(IceShardPoolSize);
        private readonly List<PendingRuptureWave> _pendingRuptures = new List<PendingRuptureWave>(64);

        private EventBus _eventBus;
        private Transform _playerTransform;
        private bool _prewarmed;

        public int ActiveVisualCount =>
            _rupturePool.ActiveCount + _whirlwindPool.ActiveCount + _bloodParticlePool.ActiveCount +
            _bloodOrbPool.ActiveCount + _novaPool.ActiveCount + _iceShardPool.ActiveCount + _pendingRuptures.Count;

        public void Initialize(EventBus eventBus, Transform playerTransform)
        {
            _eventBus = eventBus;
            _playerTransform = playerTransform;
            PrewarmPools();

            if (_eventBus != null)
            {
                _eventBus.Subscribe<GroundStompExecutedEvent>(OnGroundStompExecuted);
                _eventBus.Subscribe<EarthshakerExecutedEvent>(OnEarthshakerExecuted);
                _eventBus.Subscribe<WhirlwindExecutedEvent>(OnWhirlwindExecuted);
                _eventBus.Subscribe<TempestWhirlwindExecutedEvent>(OnTempestWhirlwindExecuted);
                _eventBus.Subscribe<BloodEaterExecutedEvent>(OnBloodEaterExecuted);
                _eventBus.Subscribe<FrostNovaExecutedEvent>(OnFrostNovaExecuted);
                _eventBus.Subscribe<BlizzardNovaExecutedEvent>(OnBlizzardNovaExecuted);
                _eventBus.Subscribe<MonsterShatteredEvent>(OnMonsterShattered);
            }
        }

        private void OnDestroy()
        {
            if (_eventBus == null) return;
            _eventBus.Unsubscribe<GroundStompExecutedEvent>(OnGroundStompExecuted);
            _eventBus.Unsubscribe<EarthshakerExecutedEvent>(OnEarthshakerExecuted);
            _eventBus.Unsubscribe<WhirlwindExecutedEvent>(OnWhirlwindExecuted);
            _eventBus.Unsubscribe<TempestWhirlwindExecutedEvent>(OnTempestWhirlwindExecuted);
            _eventBus.Unsubscribe<BloodEaterExecutedEvent>(OnBloodEaterExecuted);
            _eventBus.Unsubscribe<FrostNovaExecutedEvent>(OnFrostNovaExecuted);
            _eventBus.Unsubscribe<BlizzardNovaExecutedEvent>(OnBlizzardNovaExecuted);
            _eventBus.Unsubscribe<MonsterShatteredEvent>(OnMonsterShattered);
        }

        public void ClearAll()
        {
            _pendingRuptures.Clear();
            for (int i = _rupturePool.ActiveCount - 1; i >= 0; i--) { _rupturePool[i].GameObject.SetActive(false); _rupturePool.ReleaseAt(i); }
            for (int i = _whirlwindPool.ActiveCount - 1; i >= 0; i--) { _whirlwindPool[i].GameObject.SetActive(false); _whirlwindPool.ReleaseAt(i); }
            for (int i = _bloodParticlePool.ActiveCount - 1; i >= 0; i--) { _bloodParticlePool[i].Root.SetActive(false); _bloodParticlePool.ReleaseAt(i); }
            for (int i = _bloodOrbPool.ActiveCount - 1; i >= 0; i--) { _bloodOrbPool[i].Root.SetActive(false); _bloodOrbPool.ReleaseAt(i); }
            for (int i = _novaPool.ActiveCount - 1; i >= 0; i--) { _novaPool[i].GameObject.SetActive(false); _novaPool.ReleaseAt(i); }
            for (int i = _iceShardPool.ActiveCount - 1; i >= 0; i--) { _iceShardPool[i].GameObject.SetActive(false); _iceShardPool.ReleaseAt(i); }
        }

        private void PrewarmPools()
        {
            if (_prewarmed) return;
            _prewarmed = true;

            var waveSprite = SpriteHelper.GetOrCreateUpheavalWaveSprite();
            var chunkSprite = SpriteHelper.GetOrCreateUpheavalChunkSprite();
            var whiteSprite = SpriteHelper.GetOrCreateWhiteSprite();
            var bladeSprite = SpriteHelper.GetOrCreateWhirlwindBladeSprite();
            var bloodSprite = SpriteHelper.GetOrCreateBloodOrbSprite();
            var frostSprite = CustomSkillSpriteLoader.GetOrCreateFrostNovaRingSprite();
            var iceShardSprite = CustomSkillSpriteLoader.GetOrCreateIceShardSprite();

            _rupturePool.Prewarm(RupturePoolSize, i => CreateRuptureVisual(i, waveSprite, chunkSprite, whiteSprite));
            _whirlwindPool.Prewarm(WhirlwindPoolSize, i => CreateWhirlwindVisual(i, bladeSprite, whiteSprite));
            _bloodParticlePool.Prewarm(BloodParticlePoolSize, i =>
            {
                var go = CreateSimpleGo($"BloodDebris_{i}", bloodSprite, 22, out var sr);
                return new BloodParticleVisual { Root = go, Renderer = sr };
            });
            _bloodOrbPool.Prewarm(BloodOrbPoolSize, i =>
            {
                var go = CreateSimpleGo($"BloodOrb_{i}", bloodSprite, 23, out var sr);
                return new BloodDrainOrbVisual { Root = go, Renderer = sr };
            });
            _novaPool.Prewarm(NovaPoolSize, i =>
            {
                var go = CreateSimpleGo($"FrostNova_{i}", frostSprite, 26, out var sr);
                return new RadialNovaVisual { GameObject = go, Transform = go.transform, Renderer = sr };
            });
            _iceShardPool.Prewarm(IceShardPoolSize, i =>
            {
                var go = CreateSimpleGo($"IceShard_{i}", iceShardSprite, 27, out var sr);
                return new IceShardVisual { GameObject = go, Transform = go.transform, Renderer = sr };
            });
        }

        private GameObject CreateSimpleGo(string name, Sprite sprite, int order, out SpriteRenderer sr)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            SortingLayerHelper.ApplyLayer(sr, SortingLayerHelper.VfxProjectilesId, order);
            go.SetActive(false);
            return go;
        }

        private void Update() => TickVisuals(Time.deltaTime);

        public void TickVisuals(float dt)
        {
            if (dt <= 0f || ActiveVisualCount == 0) return;

            for (int q = _pendingRuptures.Count - 1; q >= 0; q--)
            {
                var item = _pendingRuptures[q];
                item.DelayTimer -= dt;
                if (item.DelayTimer <= 0f)
                {
                    int last = _pendingRuptures.Count - 1;
                    if (q != last) _pendingRuptures[q] = _pendingRuptures[last];
                    _pendingRuptures.RemoveAt(last);
                    SpawnRuptureVisual(item.Position, item.ForwardDir, item.Radius, item.IsEarthshaker);
                }
                else
                {
                    _pendingRuptures[q] = item;
                }
            }

            TickRuptures(dt);
            TickWhirlwinds(dt);
            TickBlood(dt);
            TickNovasAndShards(dt);
        }

        private void TickRuptures(float dt)
        {
            for (int i = _rupturePool.ActiveCount - 1; i >= 0; i--)
            {
                var fx = _rupturePool[i];
                fx.Timer += dt;
                float progress = Mathf.Clamp01(fx.Timer / fx.Duration);
                float surge = Mathf.Sin(Mathf.Clamp01(fx.Timer / 0.045f) * Mathf.PI * 0.5f);
                fx.WaveTransform.localScale = Vector3.Lerp(fx.WaveTargetScale * 0.5f, fx.WaveTargetScale, surge);

                float alpha = progress > 0.45f ? Mathf.Clamp01((1.0f - progress) / 0.55f) : 1.0f;
                Color wc = fx.WaveRenderer.color;
                wc.a = SkillVfxOpacityHelper.Apply(alpha);
                fx.WaveRenderer.color = wc;

                float chunkRise = Mathf.Sin(Mathf.Clamp01(fx.Timer / 0.06f) * Mathf.PI * 0.5f);
                for (int c = 0; c < fx.Chunks.Count; c++)
                {
                    var chunk = fx.Chunks[c];
                    chunk.Transform.localScale = Vector3.Lerp(Vector3.zero, chunk.TargetScale, chunkRise);
                    Color cc = chunk.Renderer.color;
                    cc.a = SkillVfxOpacityHelper.Apply(alpha);
                    chunk.Renderer.color = cc;
                }

                for (int d = 0; d < fx.Debris.Count; d++)
                {
                    var debris = fx.Debris[d];
                    if (!debris.IsActive) continue;
                    debris.Lifetime -= dt;
                    if (debris.Lifetime <= 0f)
                    {
                        debris.IsActive = false;
                        debris.Transform.gameObject.SetActive(false);
                        continue;
                    }
                    debris.Velocity.y -= debris.Gravity * dt;
                    debris.Transform.localPosition += debris.Velocity * dt;
                    Color dc = debris.Renderer.color;
                    dc.a = SkillVfxOpacityHelper.Apply(Mathf.Clamp01(debris.Lifetime / (debris.MaxLifetime * 0.4f)));
                    debris.Renderer.color = dc;
                }

                if (fx.Timer >= fx.Duration)
                {
                    fx.GameObject.SetActive(false);
                    _rupturePool.ReleaseAt(i);
                }
            }
        }

        private void TickWhirlwinds(float dt)
        {
            for (int i = _whirlwindPool.ActiveCount - 1; i >= 0; i--)
            {
                var fx = _whirlwindPool[i];
                fx.Timer += dt;
                float progress = Mathf.Clamp01(fx.Timer / fx.Duration);
                fx.Transform.Rotate(0f, 0f, -fx.RotationSpeed * dt);
                fx.Transform.localScale = Vector3.one * Mathf.Lerp(fx.TargetScale * 0.4f, fx.TargetScale, Mathf.Clamp01(fx.Timer / 0.04f));

                Color c = fx.Renderer.color;
                c.a = SkillVfxOpacityHelper.Apply(progress > 0.50f ? Mathf.Clamp01((1.0f - progress) / 0.50f) : 1.0f);
                fx.Renderer.color = c;

                for (int s = 0; s < fx.Sparks.Count; s++)
                {
                    var sp = fx.Sparks[s];
                    if (!sp.IsActive) continue;
                    sp.Lifetime -= dt;
                    if (sp.Lifetime <= 0f)
                    {
                        sp.IsActive = false;
                        sp.Transform.gameObject.SetActive(false);
                        continue;
                    }
                    sp.Transform.localPosition += sp.Velocity * dt;
                    sp.Velocity *= Mathf.Pow(0.1f, dt);
                    Color sc = sp.Renderer.color;
                    sc.a = SkillVfxOpacityHelper.Apply(Mathf.Clamp01(sp.Lifetime / sp.MaxLifetime));
                    sp.Renderer.color = sc;
                }

                if (fx.Timer >= fx.Duration)
                {
                    fx.GameObject.SetActive(false);
                    _whirlwindPool.ReleaseAt(i);
                }
            }
        }

        private void TickBlood(float dt)
        {
            for (int i = _bloodParticlePool.ActiveCount - 1; i >= 0; i--)
            {
                var p = _bloodParticlePool[i];
                p.Elapsed += dt;
                if (p.Elapsed >= p.Lifetime)
                {
                    p.Root.SetActive(false);
                    _bloodParticlePool.ReleaseAt(i);
                    continue;
                }
                p.Position += p.Velocity * dt;
                p.Velocity *= Mathf.Pow(0.12f, dt);
                p.Root.transform.position = p.Position;
                Color c = p.Renderer.color;
                c.a = SkillVfxOpacityHelper.Apply(Mathf.Clamp01(1.0f - p.Elapsed / p.Lifetime));
                p.Renderer.color = c;
            }

            for (int i = _bloodOrbPool.ActiveCount - 1; i >= 0; i--)
            {
                var o = _bloodOrbPool[i];
                o.Elapsed += dt;
                float progress = Mathf.Clamp01(o.Elapsed / o.Duration);
                Vector2 targetPos = o.TargetTransform != null ? (Vector2)o.TargetTransform.position : o.CurveControl;
                float u = 1f - progress;
                Vector2 pos = (u * u * o.StartPos) + (2f * u * progress * o.CurveControl) + (progress * progress * targetPos);
                o.Root.transform.position = pos;
                o.Root.transform.localScale = Vector3.one * (Mathf.Sin(progress * Mathf.PI) * 0.4f + 0.9f);

                if (progress >= 1.0f || (o.TargetTransform != null && Vector2.Distance(pos, targetPos) < 0.35f))
                {
                    o.Root.SetActive(false);
                    _bloodOrbPool.ReleaseAt(i);
                    SpawnBloodBurst(targetPos, isAbsorption: true);
                }
            }
        }

        private void TickNovasAndShards(float dt)
        {
            for (int i = _novaPool.ActiveCount - 1; i >= 0; i--)
            {
                var item = _novaPool[i];
                item.Timer -= dt;
                float progress = 1.0f - Mathf.Clamp01(item.Timer / item.Duration);
                float thrust = 1.0f - Mathf.Pow(1.0f - progress, 4.2f);
                item.Transform.localScale = Vector3.one * (item.TargetScale * thrust);
                float alpha = SkillVfxOpacityHelper.Apply(Mathf.Pow(1.0f - progress, 0.85f));
                float flash = Mathf.Max(0f, 1.0f - progress * 4.0f);
                item.Renderer.color = Color.Lerp(
                    new Color(0.35f, 0.88f, 1.0f, alpha * item.MaxOpacity),
                    new Color(0.95f, 1.0f, 1.0f, alpha * item.MaxOpacity), flash);
                if (item.Timer <= 0f)
                {
                    item.GameObject.SetActive(false);
                    _novaPool.ReleaseAt(i);
                }
            }

            for (int i = _iceShardPool.ActiveCount - 1; i >= 0; i--)
            {
                var item = _iceShardPool[i];
                item.Timer += dt;
                item.Transform.position += (Vector3)(item.Velocity * dt);
                item.Velocity *= Mathf.Pow(0.15f, dt);
                item.Transform.Rotate(0f, 0f, item.RotSpeed * dt);
                float t = item.Timer / item.Lifetime;
                Color col = item.Renderer.color;
                col.a = SkillVfxOpacityHelper.Apply(Mathf.Clamp01((1.0f - t) * 1.6f));
                item.Renderer.color = col;
                if (t >= 1.0f)
                {
                    item.GameObject.SetActive(false);
                    _iceShardPool.ReleaseAt(i);
                }
            }
        }
    }
}
