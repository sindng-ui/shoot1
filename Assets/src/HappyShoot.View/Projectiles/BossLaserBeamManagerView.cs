using System.Collections.Generic;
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
    /// True zero-allocation pooled manager for Boss 6-directional radial Doom Ray Laser Beams.
    /// Prewarms 18 beams in an O(1) Stack-backed pool (zero runtime Instantiate/Destroy) and
    /// delegates point-to-segment collision damage to Domain BossCombatResolver.
    /// </summary>
    public class BossLaserBeamManagerView : MonoBehaviour
    {
        private sealed class LaserBeamSlot
        {
            public GameObject Root;
            public Transform Transform;
            public SpriteRenderer Renderer;
            public Vector2 Direction;
            public float LifeTimer;
            public float MaxLife;
            public float ChargeTimer;
            public bool IsCharging;
        }

        private const int PoolCapacity = 18;
        private const float BeamLength = 18f;
        private const float BeamMaxWidth = 1.6f;
        private const float BeamMinWidth = 0.05f;
        private const float ChargeTime = 0.5f;
        private const float BeamDuration = 3.0f;
        private const float DamagePerSec = 25f;
        private const float DamageTickInterval = 0.15f;
        private const float FireInterval = 8.0f;

        private readonly PooledActiveList<LaserBeamSlot> _beamPool = new PooledActiveList<LaserBeamSlot>(PoolCapacity);
        private readonly List<Vector2D> _firingDirectionsBuffer = new List<Vector2D>(PoolCapacity);

        private EventBus _eventBus;
        private PlayerView _playerView;
        private MonsterEntity _boss;
        private float _dmgTick;
        private float _fireTimer;

        public bool DrivenExternally { get; set; }

        private static Sprite _beamSprite;

        public void Initialize(EventBus eventBus, PlayerView playerView)
        {
            _eventBus = eventBus;
            _playerView = playerView;
            _fireTimer = FireInterval * 0.4f;

            if (_beamPool.TotalCreated == 0)
            {
                var sprite = CreateBeamSprite();
                _beamPool.Prewarm(PoolCapacity, i =>
                {
                    var go = new GameObject($"BossLaser_{i + 1}");
                    go.transform.SetParent(transform, false);
                    var sr = go.AddComponent<SpriteRenderer>();
                    sr.sprite = sprite;
                    SortingLayerHelper.ApplyLayer(sr, SortingLayerHelper.VfxProjectilesId, 25);
                    go.SetActive(false);
                    return new LaserBeamSlot { Root = go, Transform = go.transform, Renderer = sr };
                });
            }
        }

        public void SetActiveBoss(MonsterEntity boss) => _boss = boss;

        public void ClearBoss()
        {
            _boss = null;
            _beamPool.ReleaseAll(b =>
            {
                if (b.Root != null) b.Root.SetActive(false);
            });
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
                _fireTimer = FireInterval;
                FireSixBeams();
            }

            UpdateBeams(dt);
        }

        private void FireSixBeams()
        {
            if (_boss == null) return;

            float baseAngle = Random.Range(0f, 360f);
            for (int i = 0; i < 6; i++)
            {
                float angle = (baseAngle + i * 60f) * Mathf.Deg2Rad;
                SpawnBeam(new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)));
            }
        }

        private void SpawnBeam(Vector2 direction)
        {
            var slot = _beamPool.Acquire(recycleOldestWhenFull: true);
            if (slot == null) return;

            slot.Direction = direction;
            slot.LifeTimer = ChargeTime + BeamDuration;
            slot.MaxLife = ChargeTime + BeamDuration;
            slot.ChargeTimer = ChargeTime;
            slot.IsCharging = true;
            slot.Root.SetActive(true);
        }

        private void UpdateBeams(float dt)
        {
            if (_beamPool.ActiveCount == 0) return;

            _dmgTick -= dt;

            Vector2 bossPos = _boss != null ? new Vector2(_boss.Position.X, _boss.Position.Y) : Vector2.zero;
            bool volleyFiredThisFrame = false;

            for (int i = _beamPool.ActiveCount - 1; i >= 0; i--)
            {
                var b = _beamPool[i];
                b.LifeTimer -= dt;

                if (b.IsCharging)
                {
                    b.ChargeTimer -= dt;
                    if (b.ChargeTimer <= 0f)
                    {
                        b.IsCharging = false;
                        volleyFiredThisFrame = true;
                    }
                }

                if (b.LifeTimer <= 0f || _boss == null || _boss.IsDead)
                {
                    b.Root.SetActive(false);
                    _beamPool.ReleaseAt(i);
                    continue;
                }

                float beamAge = (b.MaxLife - b.LifeTimer) - ChargeTime;
                float t = Mathf.Clamp01(beamAge / BeamDuration);
                float widthCurve = b.IsCharging
                    ? Mathf.Lerp(0.05f, 0.3f, 1f - b.ChargeTimer / ChargeTime)
                    : Mathf.Sin(t * Mathf.PI);
                float width = b.IsCharging ? BeamMaxWidth * 0.25f * widthCurve : BeamMaxWidth * widthCurve;

                b.Renderer.color = b.IsCharging
                    ? new Color(1.0f, 0.9f, 0.2f, 0.6f + widthCurve * 0.4f)
                    : Color.Lerp(new Color(1.0f, 0.3f, 0.05f, 0.95f), new Color(0.6f, 0.05f, 0.0f, 0.3f), t);

                b.Transform.position = new Vector3(bossPos.x, bossPos.y, -0.05f);
                b.Transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(b.Direction.y, b.Direction.x) * Mathf.Rad2Deg);
                b.Transform.localScale = new Vector3(BeamLength, Mathf.Max(BeamMinWidth, width), 1f);
            }

            if (volleyFiredThisFrame)
            {
                CameraFollowView.Instance?.TriggerShake("boss_laser", 0.22f, 0.26f);
                _eventBus?.Publish(new PlaySoundEvent(SoundEffectType.MagicExplosion, 1.1f));
            }

            if (_dmgTick <= 0f && _playerView != null)
            {
                _dmgTick = DamageTickInterval;
                _firingDirectionsBuffer.Clear();
                for (int i = 0; i < _beamPool.ActiveCount; i++)
                {
                    var b = _beamPool[i];
                    if (!b.IsCharging) _firingDirectionsBuffer.Add(new Vector2D(b.Direction.x, b.Direction.y));
                }

                if (_firingDirectionsBuffer.Count > 0)
                {
                    BossCombatResolver.ResolveBossLaserBeamsTick(
                        new Vector2D(bossPos.x, bossPos.y), _firingDirectionsBuffer,
                        BeamLength, BeamMaxWidth, DamagePerSec, DamageTickInterval, _playerView.Entity);
                }
            }
        }

        private static Sprite CreateBeamSprite()
        {
            if (_beamSprite != null) return _beamSprite;
            const int w = 64;
            const int h = 8;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
            var px = new Color[w * h];
            for (int y = 0; y < h; y++)
            {
                float fy = (y - h * 0.5f) / (h * 0.5f);
                float falloff = Mathf.Max(0f, 1f - fy * fy);
                for (int x = 0; x < w; x++)
                {
                    float fx = (float)x / w;
                    float xFade = Mathf.Lerp(0.3f, 1f, Mathf.Clamp01(fx * 4f)) * Mathf.Clamp01((1f - fx) * 4f);
                    px[y * w + x] = new Color(1f, 1f, 1f, falloff * xFade);
                }
            }
            tex.SetPixels(px);
            tex.Apply(false, true);
            _beamSprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0f, 0.5f), h);
            return _beamSprite;
        }
    }
}
