using System.Collections;
using UnityEngine;
using HappyShoot.Domain.Combat;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Events;
using HappyShoot.View.Utils;

namespace HappyShoot.View.Bastion
{
    /// <summary>
    /// Presentation View for the Arcane Core (Bastion Magic Crystal).
    /// Delegates aura buff/regen, turret fire, and Supernova combat to Domain BastionCombatResolver,
    /// and uses zero-allocation prewarmed pools for Supernova shockwaves and shatter shards (no runtime Destroy).
    /// </summary>
    public class ArcaneCoreView : MonoBehaviour
    {
        private sealed class PooledShockwave
        {
            public GameObject Root;
            public SpriteRenderer Renderer;
            public float Elapsed;
            public float Duration;
            public float TargetRadius;
        }

        private sealed class PooledShard
        {
            public GameObject Root;
            public SpriteRenderer Renderer;
            public Vector3 Velocity;
            public float Remaining;
            public float Lifetime;
        }

        private ArcaneCoreEntity _entity;
        private EventBus _eventBus;
        private Monsters.MonsterSpawnerView _spawnerView;
        private Player.PlayerView _playerView;
        private bool _auraBuffApplied;

        private SpriteRenderer _crystalSr;
        private ArcaneCoreAuraRingView _auraRingView;
        private ArcaneCoreHealthBarView _healthBarView;

        private Transform[] _orbitingCrystalTransforms;
        private SpriteRenderer[] _orbitingCrystalSrs;
        private float _orbitAngle;
        private float _turretCooldown;

        private Vector3 _basePosition;
        private readonly Vector3 _baseScale = new Vector3(1.6f, 1.6f, 1.0f);
        private readonly Color _baseColor = Color.white;
        private Coroutine _flashCoroutine;

        private readonly PooledActiveList<PooledShockwave> _shockwavePool = new PooledActiveList<PooledShockwave>(4);
        private readonly PooledActiveList<PooledShard> _shardPool = new PooledActiveList<PooledShard>(16);

        public ArcaneCoreEntity Entity => _entity;

        public void Initialize(
            ArcaneCoreEntity entity,
            EventBus eventBus,
            Monsters.MonsterSpawnerView spawnerView = null,
            Player.PlayerView playerView = null)
        {
            _entity = entity;
            _eventBus = eventBus;
            _spawnerView = spawnerView;
            _playerView = playerView;

            transform.position = new Vector3(entity.Position.X, entity.Position.Y, 0f);
            _basePosition = transform.position;

            SetupVisuals();
            PrewarmFxPools();
            SubscribeEvents();
        }

        private void SetupVisuals()
        {
            _crystalSr = gameObject.AddComponent<SpriteRenderer>();
            _crystalSr.sprite = ArcaneCoreSpriteFactory.GetOrCreateCrystalSprite();
            HitFlashMaterialHelper.ApplyHitFlashMaterial(_crystalSr);
            SortingLayerHelper.ApplyActorYSort(_crystalSr, transform.position.y, 0);
            transform.localScale = _baseScale;

            var ringGo = new GameObject("AuraRing");
            ringGo.transform.SetParent(transform, false);
            ringGo.transform.localPosition = new Vector3(0f, -0.4f, 0f);
            _auraRingView = ringGo.AddComponent<ArcaneCoreAuraRingView>();

            var hpBarGo = new GameObject("HealthBar");
            hpBarGo.transform.SetParent(transform, false);
            _healthBarView = hpBarGo.AddComponent<ArcaneCoreHealthBarView>();
            _healthBarView.Initialize(transform, _entity != null ? _entity.MaxHealth : 2500f);

            _orbitingCrystalTransforms = new Transform[3];
            _orbitingCrystalSrs = new SpriteRenderer[3];
            var crystalSprite = ArcaneCoreSpriteFactory.GetOrCreateCrystalSprite();

            for (int i = 0; i < 3; i++)
            {
                var orbGo = new GameObject($"OrbitingCrystal_{i}");
                orbGo.transform.SetParent(transform, false);
                _orbitingCrystalTransforms[i] = orbGo.transform;

                var sr = orbGo.AddComponent<SpriteRenderer>();
                sr.sprite = crystalSprite;
                SortingLayerHelper.ApplyActorYSort(sr, transform.position.y, 2);
                sr.color = new Color(0.4f, 0.9f, 1.0f, 0.95f);
                orbGo.transform.localScale = Vector3.one * 0.7f;
                _orbitingCrystalSrs[i] = sr;
            }
        }

        private void PrewarmFxPools()
        {
            var waveSprite = CustomSkillSpriteLoader.GetOrCreateFrostNovaRingSprite() ?? ArcaneCoreSpriteFactory.GetOrCreateCrystalSprite();
            _shockwavePool.Prewarm(4, i =>
            {
                var go = new GameObject($"SupernovaWave_{i}");
                go.transform.SetParent(transform, false);
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = waveSprite;
                SortingLayerHelper.ApplyLayer(sr, SortingLayerHelper.VfxProjectilesId, 30);
                go.SetActive(false);
                return new PooledShockwave { Root = go, Renderer = sr };
            });

            var shardSprite = ArcaneCoreSpriteFactory.GetOrCreateShardSprite();
            _shardPool.Prewarm(16, i =>
            {
                var go = new GameObject($"CoreShard_{i}");
                go.transform.SetParent(transform, false);
                go.transform.localScale = Vector3.one * 1.5f;
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = shardSprite;
                SortingLayerHelper.ApplyLayer(sr, SortingLayerHelper.VfxProjectilesId, 25);
                go.SetActive(false);
                return new PooledShard { Root = go, Renderer = sr };
            });
        }

        private void SubscribeEvents()
        {
            if (_eventBus == null) return;
            _eventBus.Subscribe<ArcaneCoreDamagedEvent>(OnCoreDamaged);
            _eventBus.Subscribe<ArcaneCoreHealedEvent>(OnCoreHealed);
            _eventBus.Subscribe<ArcaneCoreDestroyedEvent>(OnCoreDestroyed);
            _eventBus.Subscribe<ArcaneCoreEnergyChangedEvent>(OnCoreEnergyChanged);
            _eventBus.Subscribe<ArcaneCoreSupernovaEvent>(OnSupernova);
        }

        private void UnsubscribeEvents()
        {
            if (_eventBus == null) return;
            _eventBus.Unsubscribe<ArcaneCoreDamagedEvent>(OnCoreDamaged);
            _eventBus.Unsubscribe<ArcaneCoreHealedEvent>(OnCoreHealed);
            _eventBus.Unsubscribe<ArcaneCoreDestroyedEvent>(OnCoreDestroyed);
            _eventBus.Unsubscribe<ArcaneCoreEnergyChangedEvent>(OnCoreEnergyChanged);
            _eventBus.Unsubscribe<ArcaneCoreSupernovaEvent>(OnSupernova);
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            UpdatePooledFx(dt);

            if (_entity == null || _entity.IsDestroyed) return;

            _entity.Update(dt);

            float bobbing = Mathf.Sin(Time.time * 2.5f) * 0.08f;
            transform.position = _basePosition + new Vector3(0f, bobbing, 0f);

            _orbitAngle += dt * 65f;
            if (_orbitingCrystalTransforms != null)
            {
                const float radius = 1.65f;
                for (int i = 0; i < _orbitingCrystalTransforms.Length; i++)
                {
                    if (_orbitingCrystalTransforms[i] == null) continue;
                    float rad = (_orbitAngle + i * 120f) * Mathf.Deg2Rad;
                    _orbitingCrystalTransforms[i].localPosition = new Vector3(Mathf.Cos(rad) * radius, Mathf.Sin(rad) * (radius * 0.65f), 0f);
                    if (_orbitingCrystalSrs[i] != null)
                        SortingLayerHelper.ApplyActorYSort(_orbitingCrystalSrs[i], _orbitingCrystalTransforms[i].position.y, 2);
                }
            }

            BastionCombatResolver.TickGuardianAura(_entity, _playerView?.Entity, dt, ref _auraBuffApplied);

            _turretCooldown -= dt;
            if (_turretCooldown <= 0f)
            {
                _turretCooldown = 2.2f;
                if (_spawnerView == null) _spawnerView = FindFirstObjectByType<Monsters.MonsterSpawnerView>();
                BastionCombatResolver.FireCrystalTurret(_entity, _spawnerView?.MonsterGrid, _eventBus, range: 7.5f, damage: 250f);
            }
        }

        private void UpdatePooledFx(float dt)
        {
            for (int i = _shockwavePool.ActiveCount - 1; i >= 0; i--)
            {
                var wave = _shockwavePool[i];
                wave.Elapsed += dt;
                float t = Mathf.Clamp01(wave.Elapsed / wave.Duration);
                float easeOut = Mathf.Sin(t * Mathf.PI * 0.5f);
                wave.Root.transform.localScale = Vector3.Lerp(Vector3.one * 0.5f, Vector3.one * (wave.TargetRadius * 2.0f), easeOut);
                Color c = wave.Renderer.color;
                c.a = Mathf.Lerp(0.95f, 0f, t);
                wave.Renderer.color = c;

                if (wave.Elapsed >= wave.Duration)
                {
                    wave.Root.SetActive(false);
                    _shockwavePool.ReleaseAt(i);
                }
            }

            for (int i = _shardPool.ActiveCount - 1; i >= 0; i--)
            {
                var shard = _shardPool[i];
                shard.Remaining -= dt;
                if (shard.Remaining <= 0f)
                {
                    shard.Root.SetActive(false);
                    _shardPool.ReleaseAt(i);
                    continue;
                }

                shard.Root.transform.position += shard.Velocity * dt;
                shard.Velocity = Vector3.Lerp(shard.Velocity, Vector3.zero, dt * 3.5f);
                shard.Root.transform.Rotate(0f, 0f, 360f * dt);

                Color c = shard.Renderer.color;
                c.a = Mathf.Clamp01(shard.Remaining / shard.Lifetime);
                shard.Renderer.color = c;
            }
        }

        private void OnDisable() => ClearAuraBuff();

        private void ClearAuraBuff()
        {
            if (_auraBuffApplied)
            {
                _auraBuffApplied = false;
                _playerView?.Entity?.SetAuraBuff(false);
            }
        }

        private void OnCoreDamaged(ArcaneCoreDamagedEvent evt)
        {
            _healthBarView?.UpdateHealth(evt.CurrentHealth, evt.MaxHealth);
            if (_flashCoroutine != null) StopCoroutine(_flashCoroutine);
            _flashCoroutine = StartCoroutine(HitFeedbackRoutine());
            _eventBus?.Publish(new PlaySoundEvent(SoundEffectType.PlayerHurt, 1.2f));
        }

        private void OnCoreHealed(ArcaneCoreHealedEvent evt)
        {
            _healthBarView?.UpdateHealth(evt.CurrentHealth, evt.MaxHealth);
        }

        private void OnCoreDestroyed(ArcaneCoreDestroyedEvent evt)
        {
            ClearAuraBuff();
            if (_flashCoroutine != null) StopCoroutine(_flashCoroutine);

            if (_crystalSr != null) _crystalSr.enabled = false;
            if (_auraRingView != null) _auraRingView.gameObject.SetActive(false);
            if (_healthBarView != null) _healthBarView.gameObject.SetActive(false);

            if (_orbitingCrystalTransforms != null)
            {
                for (int i = 0; i < _orbitingCrystalTransforms.Length; i++)
                    if (_orbitingCrystalTransforms[i] != null) _orbitingCrystalTransforms[i].gameObject.SetActive(false);
            }

            SpawnShatterShards();
            _eventBus?.Publish(new PlaySoundEvent(SoundEffectType.PlayerHurt, 2.0f));
        }

        private void OnCoreEnergyChanged(ArcaneCoreEnergyChangedEvent evt)
        {
            _healthBarView?.UpdateEnergy(evt.CurrentEnergy, evt.MaxEnergy);
            if (evt.CurrentEnergy >= evt.MaxEnergy && _entity != null && !_entity.IsDestroyed)
            {
                _entity.TryReleaseSupernova(radius: 10.0f, damage: 1500f);
            }
        }

        private void OnSupernova(ArcaneCoreSupernovaEvent evt)
        {
            if (_spawnerView == null) _spawnerView = FindFirstObjectByType<Monsters.MonsterSpawnerView>();
            BastionCombatResolver.ResolveSupernova(evt, _spawnerView?.DomainSpawner, _spawnerView?.MonsterGrid);

            Cameras.CameraFollowView.Instance?.TriggerShake("supernova", duration: 0.35f, intensity: 0.45f);
            HitStopManager.Instance?.TriggerTieredHitStop(HitStopTier.Dramatic, 0.10f, 0.03f);

            var wave = _shockwavePool.Acquire(recycleOldestWhenFull: true);
            if (wave != null)
            {
                wave.Elapsed = 0f;
                wave.Duration = 0.42f;
                wave.TargetRadius = evt.Radius;
                wave.Root.transform.position = transform.position;
                wave.Root.transform.localScale = Vector3.one * 0.5f;
                wave.Renderer.color = new Color(0.9f, 0.85f, 1.0f, 0.95f);
                wave.Root.SetActive(true);
            }

            _eventBus?.Publish(new PlaySoundEvent(SoundEffectType.SupernovaBlast, 1.4f));
        }

        private IEnumerator HitFeedbackRoutine()
        {
            if (_crystalSr != null)
            {
                _crystalSr.color = new Color(1.0f, 0.4f, 0.4f, 1.0f);
                HitFlashMaterialHelper.SetFlash(_crystalSr, Color.white, 0.75f);
                transform.localScale = _baseScale * 1.15f;
            }

            yield return new WaitForSeconds(0.12f);

            if (_crystalSr != null)
            {
                _crystalSr.color = _baseColor;
                HitFlashMaterialHelper.ClearFlash(_crystalSr);
                transform.localScale = _baseScale;
            }
            _flashCoroutine = null;
        }

        private void SpawnShatterShards()
        {
            const int shardCount = 16;
            for (int i = 0; i < shardCount; i++)
            {
                var shard = _shardPool.Acquire(recycleOldestWhenFull: true);
                if (shard == null) break;

                float angle = (i / (float)shardCount) * Mathf.PI * 2f;
                Vector3 dir = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f);
                shard.Root.transform.position = transform.position + dir * 0.3f;
                shard.Root.transform.localScale = Vector3.one * 1.5f;
                shard.Renderer.color = new Color(0.3f, 0.85f, 1.0f, 0.95f);
                shard.Velocity = dir * Random.Range(4f, 8f);
                shard.Lifetime = 1.2f;
                shard.Remaining = 1.2f;
                shard.Root.SetActive(true);
            }
        }

        private void OnDestroy()
        {
            ClearAuraBuff();
            UnsubscribeEvents();
        }
    }
}
