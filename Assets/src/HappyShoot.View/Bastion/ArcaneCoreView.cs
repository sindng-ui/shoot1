using System.Collections;
using UnityEngine;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.Spatial;
using HappyShoot.View.Utils;

namespace HappyShoot.View.Bastion
{
    /// <summary>
    /// Master presentation view for the Arcane Core (Bastion Magic Crystal).
    /// Manages crystal visual rendering, floating bobbing animation, damage feedback (flash/shake),
    /// the 5m aura ring, the world-space health bar, and spectacular shatter FX on destruction.
    /// Strictly modular and under 300 lines.
    /// </summary>
    public class ArcaneCoreView : MonoBehaviour
    {
        private ArcaneCoreEntity _entity;
        private EventBus _eventBus;
        private Monsters.MonsterSpawnerView _spawnerView;
        private Player.PlayerView _playerView;
        private readonly System.Collections.Generic.List<MonsterEntity> _queryBuffer = new System.Collections.Generic.List<MonsterEntity>(64);
        private bool _auraBuffApplied;

        private SpriteRenderer _crystalSr;
        private ArcaneCoreAuraRingView _auraRingView;
        private ArcaneCoreHealthBarView _healthBarView;

        // 3 Orbiting Defense Crystals
        private Transform[] _orbitingCrystalTransforms;
        private SpriteRenderer[] _orbitingCrystalSrs;
        private float _orbitAngle;
        private float _turretCooldown;

        private Vector3 _basePosition;
        private Vector3 _baseScale = new Vector3(1.6f, 1.6f, 1.0f);
        private Color _baseColor = Color.white;
        private Coroutine _flashCoroutine;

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

            transform.position = new Vector3((float)entity.Position.X, (float)entity.Position.Y, 0f);
            _basePosition = transform.position;

            SetupVisuals();
            SubscribeEvents();
        }

        private void SetupVisuals()
        {
            // 1. Core Crystal SpriteRenderer
            _crystalSr = gameObject.AddComponent<SpriteRenderer>();
            _crystalSr.sprite = ArcaneCoreSpriteFactory.GetOrCreateCrystalSprite();
            HitFlashMaterialHelper.ApplyHitFlashMaterial(_crystalSr);
            SortingLayerHelper.ApplyActorYSort(_crystalSr, transform.position.y, 0);
            transform.localScale = _baseScale;

            // 2. Child 5m Guardian Aura Ring (Ground Decal)
            var ringGo = new GameObject("AuraRing");
            ringGo.transform.SetParent(transform, false);
            ringGo.transform.localPosition = new Vector3(0f, -0.4f, 0f);
            _auraRingView = ringGo.AddComponent<ArcaneCoreAuraRingView>();

            // 3. Child Floating World Health Bar
            var hpBarGo = new GameObject("HealthBar");
            hpBarGo.transform.SetParent(transform, false);
            _healthBarView = hpBarGo.AddComponent<ArcaneCoreHealthBarView>();
            _healthBarView.Initialize(transform, _entity != null ? _entity.MaxHealth : 2500f);

            // 4. 3 Orbiting Defense Crystals (Turret Guardians)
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
            if (_entity == null || _entity.IsDestroyed) return;

            float dt = Time.deltaTime;
            _entity.Update(dt);

            // Subtle mystical levitation bobbing
            float bobbing = Mathf.Sin(Time.time * 2.5f) * 0.08f;
            transform.position = _basePosition + new Vector3(0f, bobbing, 0f);

            // Orbiting Defense Crystals animation
            _orbitAngle += dt * 65f;
            if (_orbitingCrystalTransforms != null)
            {
                float radius = 1.65f;
                for (int i = 0; i < _orbitingCrystalTransforms.Length; i++)
                {
                    if (_orbitingCrystalTransforms[i] == null) continue;
                    float rad = (_orbitAngle + i * 120f) * Mathf.Deg2Rad;
                    _orbitingCrystalTransforms[i].localPosition = new Vector3(Mathf.Cos(rad) * radius, Mathf.Sin(rad) * (radius * 0.65f), 0f);
                    if (_orbitingCrystalSrs[i] != null)
                    {
                        SortingLayerHelper.ApplyActorYSort(_orbitingCrystalSrs[i], _orbitingCrystalTransforms[i].position.y, 2);
                    }
                }
            }

            // Guardian Aura buff (+20% ATK, +15% SPD, +5 HP/s) when player stands within 5.5m aura
            if (_playerView != null && _playerView.Entity != null && !_playerView.Entity.IsDead)
            {
                bool inAura = _entity.IsInsideAura(_playerView.Entity.Position);
                if (inAura != _auraBuffApplied)
                {
                    _auraBuffApplied = inAura;
                    _playerView.Entity.SetAuraBuff(
                        inAura,
                        Mathf.Max(0f, _entity.AuraDamageBuffMultiplier - 1f),
                        Mathf.Max(0f, _entity.AuraSpeedBuffMultiplier - 1f));
                }
                if (inAura && _entity.AuraHealthRegenPerSecond > 0f)
                {
                    _playerView.Entity.Heal(_entity.AuraHealthRegenPerSecond * dt);
                }
            }

            // Auto-fire lightning turret pulse to nearby siege enemies
            _turretCooldown -= dt;
            if (_turretCooldown <= 0f)
            {
                _turretCooldown = 2.2f;
                FireCrystalTurretPulse();
            }
        }

        private void OnDisable()
        {
            ClearAuraBuff();
        }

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
            if (_healthBarView != null)
            {
                _healthBarView.UpdateHealth(evt.CurrentHealth, evt.MaxHealth);
            }

            // Hit feedback: Red flash & scale punch
            if (_flashCoroutine != null) StopCoroutine(_flashCoroutine);
            _flashCoroutine = StartCoroutine(HitFeedbackRoutine());

            // Audio & Juice
            _eventBus?.Publish(new PlaySoundEvent(SoundEffectType.PlayerHurt, 1.2f));
        }

        private void OnCoreHealed(ArcaneCoreHealedEvent evt)
        {
            if (_healthBarView != null)
            {
                _healthBarView.UpdateHealth(evt.CurrentHealth, evt.MaxHealth);
            }
        }

        private void OnCoreDestroyed(ArcaneCoreDestroyedEvent evt)
        {
            Debug.Log("[ArcaneCoreView] 💥 Arcane Core SHATTERED! Triggering explosion effect!");
            ClearAuraBuff();

            if (_flashCoroutine != null) StopCoroutine(_flashCoroutine);

            // Hide main crystal body
            if (_crystalSr != null) _crystalSr.enabled = false;
            if (_auraRingView != null) _auraRingView.gameObject.SetActive(false);
            if (_healthBarView != null) _healthBarView.gameObject.SetActive(false);

            if (_orbitingCrystalTransforms != null)
            {
                for (int i = 0; i < _orbitingCrystalTransforms.Length; i++)
                {
                    if (_orbitingCrystalTransforms[i] != null)
                    {
                        _orbitingCrystalTransforms[i].gameObject.SetActive(false);
                    }
                }
            }

            // Spawn 16 crystal shards scattering outwards
            SpawnShatterShards();

            // Audio
            _eventBus?.Publish(new PlaySoundEvent(SoundEffectType.PlayerHurt, 2.0f));
        }

        private void OnCoreEnergyChanged(ArcaneCoreEnergyChangedEvent evt)
        {
            _healthBarView?.UpdateEnergy(evt.CurrentEnergy, evt.MaxEnergy);

            // Auto-discharge Supernova once 100% full
            if (evt.CurrentEnergy >= evt.MaxEnergy && _entity != null && !_entity.IsDestroyed)
            {
                _entity.TryReleaseSupernova(radius: 10.0f, damage: 1500f);
            }
        }

        private void OnSupernova(ArcaneCoreSupernovaEvent evt)
        {
            Debug.Log("[ArcaneCoreView] 💥 CATACLYSMIC SUPERNOVA RELEASED!");

            // Apply actual AoE damage & outward knockback to siege enemies
            ApplySupernovaDamage(evt);

            // Screen shake & Dramatic Hit-Stop
            Cameras.CameraFollowView.Instance?.TriggerShake("supernova", duration: 0.35f, intensity: 0.45f);
            HitStopManager.Instance?.TriggerTieredHitStop(HitStopTier.Dramatic, 0.10f, 0.03f);

            // Massive expanding Nova Shockwave ring
            SpawnSupernovaShockwave(evt.Radius);

            // Audio
            _eventBus?.Publish(new PlaySoundEvent(SoundEffectType.SupernovaBlast, 1.4f));
        }

        private void ApplySupernovaDamage(ArcaneCoreSupernovaEvent evt)
        {
            if (_spawnerView == null) _spawnerView = FindFirstObjectByType<Monsters.MonsterSpawnerView>();
            if (_spawnerView == null || _spawnerView.DomainSpawner == null) return;

            bool isFullWipeout = evt.Damage >= 99999f;
            if (isFullWipeout)
            {
                var active = _spawnerView.DomainSpawner.ActiveMonsters;
                for (int i = active.Count - 1; i >= 0; i--)
                {
                    var m = active[i];
                    if (m == null || !m.IsActive || m.IsDead) continue;
                    m.TakeDamage(evt.Damage, isCritical: false, DamageType.Lightning, evt.Center);
                }
                return;
            }

            if (_spawnerView.MonsterGrid == null) return;
            _queryBuffer.Clear();
            int count = _spawnerView.MonsterGrid.QueryRadiusNonAlloc(evt.Center, evt.Radius, _queryBuffer);
            for (int i = 0; i < count; i++)
            {
                var m = _queryBuffer[i];
                if (m == null || !m.IsActive || m.IsDead) continue;

                m.TakeDamage(evt.Damage, isCritical: false, DamageType.Lightning, evt.Center);
                if (!m.IsDead)
                {
                    Vector2D push = m.Position - evt.Center;
                    Vector2D pushDir = push.SqrMagnitude > 0.001f ? push.Normalized : Vector2D.Right;
                    m.ApplyDisplacement(pushDir * 3.5f);
                    _spawnerView.MonsterGrid.UpdatePosition(m);
                }
            }
        }

        private void SpawnSupernovaShockwave(float targetRadius)
        {
            var waveGo = new GameObject("SupernovaWave");
            waveGo.transform.position = transform.position;
            var sr = waveGo.AddComponent<SpriteRenderer>();
            sr.sprite = CustomSkillSpriteLoader.GetOrCreateFrostNovaRingSprite() ?? ArcaneCoreSpriteFactory.GetOrCreateCrystalSprite();
            SortingLayerHelper.ApplyLayer(sr, SortingLayerHelper.VfxProjectilesId, 30);
            sr.color = new Color(0.9f, 0.85f, 1.0f, 0.95f);

            StartCoroutine(SupernovaShockwaveRoutine(waveGo, sr, targetRadius));
        }

        private IEnumerator SupernovaShockwaveRoutine(GameObject waveGo, SpriteRenderer sr, float targetRadius)
        {
            float duration = 0.42f;
            float elapsed = 0f;
            Vector3 startScale = Vector3.one * 0.5f;
            Vector3 endScale = Vector3.one * (targetRadius * 2.0f);

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float easeOut = Mathf.Sin(t * Mathf.PI * 0.5f);

                if (waveGo != null)
                {
                    waveGo.transform.localScale = Vector3.Lerp(startScale, endScale, easeOut);
                }
                if (sr != null)
                {
                    Color c = sr.color;
                    c.a = Mathf.Lerp(0.95f, 0f, t);
                    sr.color = c;
                }
                yield return null;
            }

            if (waveGo != null) Destroy(waveGo);
        }

        private void FireCrystalTurretPulse()
        {
            if (_entity == null || _entity.IsDestroyed) return;

            // Find closest monster within 7.5m (zero-alloc reusable buffer + cached spawner)
            if (_spawnerView == null) _spawnerView = FindFirstObjectByType<Monsters.MonsterSpawnerView>();
            if (_spawnerView == null || _spawnerView.MonsterGrid == null) return;

            _queryBuffer.Clear();
            int count = _spawnerView.MonsterGrid.QueryRadiusNonAlloc(_entity.Position, 7.5f, _queryBuffer);
            MonsterEntity target = null;
            float closestDist = float.MaxValue;

            for (int i = 0; i < count; i++)
            {
                var m = _queryBuffer[i];
                if (m == null || !m.IsActive || m.IsDead) continue;
                float dist = (float)(m.Position - _entity.Position).Magnitude;
                if (dist < closestDist)
                {
                    closestDist = dist;
                    target = m;
                }
            }

            if (target != null)
            {
                // Deal 250 turret damage with core origin so IroncladPhalanx frontal guard evaluates properly
                target.TakeDamage(250f, isCritical: false, DamageType.Lightning, _entity.Position);
                _eventBus?.Publish(new PlaySoundEvent(SoundEffectType.ShockTick, 0.8f));
            }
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
            int shardCount = 16;
            Sprite shardSprite = ArcaneCoreSpriteFactory.GetOrCreateShardSprite();

            for (int i = 0; i < shardCount; i++)
            {
                float angle = (i / (float)shardCount) * Mathf.PI * 2f;
                Vector3 dir = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f);

                var shardGo = new GameObject($"CoreShard_{i}");
                shardGo.transform.position = transform.position + dir * 0.3f;
                shardGo.transform.localScale = Vector3.one * 1.5f;

                var sr = shardGo.AddComponent<SpriteRenderer>();
                sr.sprite = shardSprite;
                SortingLayerHelper.ApplyLayer(sr, SortingLayerHelper.VfxProjectilesId, 25);
                sr.color = new Color(0.3f, 0.85f, 1.0f, 0.95f);

                shardGo.AddComponent<ArcaneCoreShardParticle>().Launch(dir * Random.Range(4f, 8f));
            }
        }

        private void OnDestroy()
        {
            ClearAuraBuff();
            UnsubscribeEvents();
        }
    }

    /// <summary>
    /// Lightweight physical particle for crystal shards on core destruction.
    /// </summary>
    public class ArcaneCoreShardParticle : MonoBehaviour
    {
        private Vector3 _velocity;
        private float _lifetime = 1.2f;
        private SpriteRenderer _sr;

        public void Launch(Vector3 velocity)
        {
            _velocity = velocity;
            _sr = GetComponent<SpriteRenderer>();
            Destroy(gameObject, _lifetime);
        }

        private void Update()
        {
            transform.position += _velocity * Time.deltaTime;
            _velocity = Vector3.Lerp(_velocity, Vector3.zero, Time.deltaTime * 3.5f);
            transform.Rotate(0f, 0f, 360f * Time.deltaTime);

            if (_sr != null)
            {
                Color c = _sr.color;
                c.a = Mathf.MoveTowards(c.a, 0f, Time.deltaTime / _lifetime);
                _sr.color = c;
            }
        }
    }
}
