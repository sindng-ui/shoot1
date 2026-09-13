using System.Collections;
using UnityEngine;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.Spatial;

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

        private SpriteRenderer _crystalSr;
        private ArcaneCoreAuraRingView _auraRingView;
        private ArcaneCoreHealthBarView _healthBarView;

        private Vector3 _basePosition;
        private Vector3 _baseScale = new Vector3(1.6f, 1.6f, 1.0f);
        private Color _baseColor = Color.white;
        private Coroutine _flashCoroutine;

        public ArcaneCoreEntity Entity => _entity;

        public void Initialize(ArcaneCoreEntity entity, EventBus eventBus)
        {
            _entity = entity;
            _eventBus = eventBus;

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
            _crystalSr.sortingOrder = 5; // Above ground, alongside characters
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
        }

        private void SubscribeEvents()
        {
            if (_eventBus == null) return;

            _eventBus.Subscribe<ArcaneCoreDamagedEvent>(OnCoreDamaged);
            _eventBus.Subscribe<ArcaneCoreHealedEvent>(OnCoreHealed);
            _eventBus.Subscribe<ArcaneCoreDestroyedEvent>(OnCoreDestroyed);
        }

        private void UnsubscribeEvents()
        {
            if (_eventBus == null) return;

            _eventBus.Unsubscribe<ArcaneCoreDamagedEvent>(OnCoreDamaged);
            _eventBus.Unsubscribe<ArcaneCoreHealedEvent>(OnCoreHealed);
            _eventBus.Unsubscribe<ArcaneCoreDestroyedEvent>(OnCoreDestroyed);
        }

        private void Update()
        {
            if (_entity == null || _entity.IsDestroyed) return;

            _entity.Update(Time.deltaTime);

            // Subtle mystical levitation bobbing
            float bobbing = Mathf.Sin(Time.time * 2.5f) * 0.08f;
            transform.position = _basePosition + new Vector3(0f, bobbing, 0f);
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

            if (_flashCoroutine != null) StopCoroutine(_flashCoroutine);

            // Hide main crystal body
            if (_crystalSr != null) _crystalSr.enabled = false;
            if (_auraRingView != null) _auraRingView.gameObject.SetActive(false);
            if (_healthBarView != null) _healthBarView.gameObject.SetActive(false);

            // Spawn 16 crystal shards scattering outwards
            SpawnShatterShards();

            // Audio
            _eventBus?.Publish(new PlaySoundEvent(SoundEffectType.PlayerHurt, 2.0f));
        }

        private IEnumerator HitFeedbackRoutine()
        {
            if (_crystalSr != null)
            {
                _crystalSr.color = new Color(1.0f, 0.3f, 0.3f, 1.0f);
                transform.localScale = _baseScale * 1.15f;
            }

            yield return new WaitForSeconds(0.12f);

            if (_crystalSr != null)
            {
                _crystalSr.color = _baseColor;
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
                sr.sortingOrder = 10;
                sr.color = new Color(0.3f, 0.85f, 1.0f, 0.95f);

                shardGo.AddComponent<ArcaneCoreShardParticle>().Launch(dir * Random.Range(4f, 8f));
            }
        }

        private void OnDestroy()
        {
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
