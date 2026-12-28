using UnityEngine;
using HappyShoot.Domain.Combat;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.Spatial;
using HappyShoot.View.Cameras;
using HappyShoot.View.Player;
using HappyShoot.View.Utils;

namespace HappyShoot.View.Projectiles
{
    /// <summary>
    /// Presentation View for Boss Hazard AoE Zones using O(1) Stack-backed PooledActiveList.
    /// Delegates hazard damage ticks to Domain BossCombatResolver.
    /// </summary>
    public class BossHazardZoneManagerView : MonoBehaviour
    {
        private enum ZoneState
        {
            Inactive = 0,
            Telegraph = 1,
            ActiveHazard = 2,
            FadeOut = 3
        }

        private sealed class HazardZone
        {
            public GameObject Root;
            public Transform Transform;
            public SpriteRenderer Renderer;
            public Vector2 Position;
            public float Radius;
            public float Damage;
            public float Timer;
            public float MaxTimer;
            public float TickTimer;
            public ZoneState State;
        }

        private const int PoolCapacity = 16;
        private const float TelegraphDuration = 1.2f;
        private const float ActiveDuration = 2.0f;
        private const float FadeDuration = 0.35f;
        private const float DamageTickInterval = 0.20f;

        private readonly PooledActiveList<HazardZone> _zonePool = new PooledActiveList<HazardZone>(PoolCapacity);

        private Sprite _warningSprite;
        private Sprite _magmaSprite;
        private EventBus _eventBus;
        private PlayerView _playerView;
        private MonsterEntity _boss;

        private float _fireInterval = 6.5f;
        private float _hazardDamage = 18.0f;
        private float _hazardRadius = 2.8f;
        private float _fireTimer;

        public bool DrivenExternally { get; set; }

        public void Initialize(EventBus eventBus, PlayerView playerView)
        {
            _eventBus = eventBus;
            _playerView = playerView;
            _warningSprite = SpriteHelper.GetOrCreateWarningCircleSprite(64);
            _magmaSprite = SpriteHelper.GetOrCreateHazardMagmaSprite(64);
            _fireTimer = 2.5f;

            _zonePool.Prewarm(PoolCapacity, i =>
            {
                var go = new GameObject($"BossHazard_{i + 1}");
                go.transform.SetParent(transform, false);
                var sr = go.AddComponent<SpriteRenderer>();
                SortingLayerHelper.ApplyLayer(sr, SortingLayerHelper.GroundDecalId, 10);
                go.SetActive(false);
                return new HazardZone { Root = go, Transform = go.transform, Renderer = sr, State = ZoneState.Inactive };
            });
        }

        public void SetActiveBoss(MonsterEntity boss)
        {
            _boss = boss;
            RefreshBossHazardConfig();
            _fireTimer = 2.5f;
        }

        public void ClearBoss()
        {
            _boss = null;
            _zonePool.ReleaseAll(z =>
            {
                z.State = ZoneState.Inactive;
                if (z.Root != null) z.Root.SetActive(false);
            });
        }

        private void RefreshBossHazardConfig()
        {
            var cfg = Config.SkillConfigRepository.Instance.GetConfig()?.Monsters?.Boss;
            if (cfg == null) return;
            _fireInterval = cfg.HazardInterval > 0.5f ? cfg.HazardInterval : 6.5f;
            _hazardDamage = cfg.HazardDamage > 0f ? cfg.HazardDamage : 18.0f;
            _hazardRadius = cfg.HazardRadius > 0.5f ? cfg.HazardRadius : 2.8f;
        }

        private void Update()
        {
            if (DrivenExternally) return;
            TickInternal(Time.deltaTime);
        }

        public void TickExternal(float dt)
        {
            TickInternal(dt);
        }

        private void TickInternal(float dt)
        {
            if (_boss == null || _boss.IsDead || !_boss.IsActive || dt <= 0f) return;

            _fireTimer -= dt;
            if (_fireTimer <= 0f)
            {
                RefreshBossHazardConfig();
                _fireTimer = _fireInterval;
                SpawnHazardAtPlayer();
            }

            UpdateActiveZones(dt);
        }

        private void SpawnHazardAtPlayer()
        {
            if (_playerView == null || _playerView.Entity == null || _playerView.Entity.IsDead) return;

            var zone = _zonePool.Acquire();
            if (zone == null) return;

            Vector2 targetPos = _playerView.transform.position;
            if (_playerView.CurrentMoveDirection.sqrMagnitude > 0.01f)
            {
                targetPos += _playerView.CurrentMoveDirection * 0.8f;
            }

            zone.State = ZoneState.Telegraph;
            zone.Position = targetPos;
            zone.Radius = _hazardRadius;
            zone.Damage = _hazardDamage;
            zone.Timer = TelegraphDuration;
            zone.MaxTimer = TelegraphDuration;
            zone.TickTimer = 0f;

            zone.Transform.position = new Vector3(targetPos.x, targetPos.y, 0f);
            float diameter = _hazardRadius * 2.0f;
            zone.Transform.localScale = new Vector3(diameter, diameter, 1f);

            zone.Renderer.sprite = _warningSprite;
            zone.Renderer.color = new Color(1f, 0.2f, 0.1f, 0.7f);
            SortingLayerHelper.ApplyLayer(zone.Renderer, SortingLayerHelper.GroundDecalId, 10);
            zone.Root.SetActive(true);
        }

        private void UpdateActiveZones(float dt)
        {
            if (_zonePool.ActiveCount == 0) return;
            var entity = _playerView?.Entity;

            for (int i = _zonePool.ActiveCount - 1; i >= 0; i--)
            {
                var z = _zonePool[i];
                z.Timer -= dt;

                if (z.State == ZoneState.Telegraph)
                {
                    float progress = 1f - Mathf.Clamp01(z.Timer / z.MaxTimer);
                    float pulse = 0.5f + 0.45f * Mathf.PingPong(progress * 7f, 1f);
                    z.Renderer.color = new Color(1.0f, 0.15f, 0.10f, pulse);

                    if (z.Timer <= 0f)
                    {
                        z.State = ZoneState.ActiveHazard;
                        z.Timer = ActiveDuration;
                        z.MaxTimer = ActiveDuration;
                        z.TickTimer = 0f;
                        z.Renderer.sprite = _magmaSprite;
                        z.Renderer.color = Color.white;
                        SortingLayerHelper.ApplyLayer(z.Renderer, SortingLayerHelper.GroundDecalId, 12);
                        CameraFollowView.Instance?.TriggerShake("hazard", 0.08f, 0.15f);
                    }
                }
                else if (z.State == ZoneState.ActiveHazard)
                {
                    float progress = 1f - Mathf.Clamp01(z.Timer / z.MaxTimer);
                    z.Renderer.color = new Color(1.0f, 1.0f, 1.0f, 0.85f + 0.15f * Mathf.Sin(progress * 24f));

                    z.TickTimer -= dt;
                    if (z.TickTimer <= 0f)
                    {
                        z.TickTimer = DamageTickInterval;
                        BossCombatResolver.ResolveBossHazardTick(
                            new Vector2D(z.Position.x, z.Position.y), z.Radius, z.Damage, DamageTickInterval, entity);
                    }

                    if (z.Timer <= 0f)
                    {
                        z.State = ZoneState.FadeOut;
                        z.Timer = FadeDuration;
                        z.MaxTimer = FadeDuration;
                    }
                }
                else if (z.State == ZoneState.FadeOut)
                {
                    z.Renderer.color = new Color(1f, 1f, 1f, Mathf.Clamp01(z.Timer / FadeDuration));
                    if (z.Timer <= 0f)
                    {
                        z.State = ZoneState.Inactive;
                        z.Root.SetActive(false);
                        _zonePool.ReleaseAt(i);
                    }
                }
            }
        }
    }
}
