using System.Collections.Generic;
using UnityEngine;
using HappyShoot.Domain.Combat;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.Spatial;
using HappyShoot.View.Cameras;
using HappyShoot.View.Monsters;
using HappyShoot.View.Player;

namespace HappyShoot.View.SideScroll
{
    /// <summary>
    /// Interactive speed boost ring in side-scrolling corridor.
    /// When passed through, grants 3.5s of Hyper-Speed Overdrive:
    /// - +70% Move Speed
    /// - Roadkill Shockwave: Stomps and blasts away any monsters in path with 100 damage!
    /// Strictly modular and under 500 lines.
    /// </summary>
    public class SpeedBoostRingView : MonoBehaviour
    {
        private PlayerView _playerView;
        private MonsterSpawnerView _mainSpawner;
        private bool _collected;
        private static Sprite _ringSprite;

        public void Initialize(PlayerView playerView, MonsterSpawnerView mainSpawner = null)
        {
            _playerView = playerView;
            _mainSpawner = mainSpawner;

            var sr = gameObject.GetComponent<SpriteRenderer>();
            if (sr == null) sr = gameObject.AddComponent<SpriteRenderer>();
            sr.sprite = GetOrCreateRingSprite();
            sr.sortingOrder = 14;
        }

        private void Update()
        {
            if (_collected || _playerView == null) return;

            // Rotate ring continuously
            transform.Rotate(0f, 0f, 110f * Time.deltaTime);

            if (Vector2.Distance(transform.position, _playerView.transform.position) <= 1.4f)
            {
                TriggerSpeedBoost();
            }
        }

        private void TriggerSpeedBoost()
        {
            _collected = true;

            // Audio & Camera Juice
            _playerView.EventBus?.Publish(new Domain.Events.PlaySoundEvent(Domain.Events.SoundEffectType.WeaponEvolve));
            CameraFollowView.Instance?.TriggerShake(null, 0.4f, 0.3f);

            // Grant 3.5s Hyper-Speed Overdrive & Roadkill buff to Player
            var playerGo = _playerView.gameObject;
            var existingBuff = playerGo.GetComponent<SideScrollHyperSpeedBuff>();
            if (existingBuff == null)
            {
                existingBuff = playerGo.AddComponent<SideScrollHyperSpeedBuff>();
            }
            existingBuff.Activate(3.5f, _playerView, _mainSpawner);

            Destroy(gameObject);
        }

        public static Sprite GetOrCreateRingSprite(int size = 32)
        {
            if (_ringSprite != null) return _ringSprite;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            var pixels = new Color[size * size];
            float c = size * 0.5f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dist = Vector2.Distance(new Vector2(x, y), new Vector2(c, c));
                    if (dist >= 10f && dist <= 14f)
                        pixels[y * size + x] = new Color(0.25f, 0.95f, 1.0f, 0.95f);
                    else
                        pixels[y * size + x] = Color.clear;
                }
            }
            tex.SetPixels(pixels);
            tex.Apply(false, true);
            _ringSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
            return _ringSprite;
        }
    }

    /// <summary>
    /// Temporary Hyper-Speed Roadkill Overdrive buff component on Player.
    /// </summary>
    public class SideScrollHyperSpeedBuff : MonoBehaviour
    {
        private float _remainingTimer;
        private PlayerView _playerView;
        private MonsterSpawnerView _mainSpawner;
        private float _originalSpeed;
        private bool _hasCapturedOriginalSpeed;

        private readonly Queue<PlayerDashGhostTrail> _ghostRing = new Queue<PlayerDashGhostTrail>(16);
        private GameObject _ghostPoolRoot;
        private float _trailTimer;
        private const float TrailInterval = 0.05f;
        private const int MaxGhosts = 16;

        public void Activate(float duration, PlayerView playerView, MonsterSpawnerView mainSpawner)
        {
            _remainingTimer = duration;
            _playerView = playerView;
            _mainSpawner = mainSpawner;
            _trailTimer = 0f;

            if (_ghostPoolRoot == null)
            {
                _ghostPoolRoot = new GameObject("HyperSpeedGhostPool");
            }

            if (_playerView?.Entity != null)
            {
                if (!_hasCapturedOriginalSpeed)
                {
                    _originalSpeed = _playerView.Entity.Stats.MoveSpeed;
                    _hasCapturedOriginalSpeed = true;
                }
                _playerView.Entity.Stats = SideScrollCombatResolver.CreateHyperSpeedStats(_playerView.Entity.Stats, _originalSpeed, 1.7f);
            }
        }

        private void Update()
        {
            if (_remainingTimer <= 0f) return;

            float dt = Time.deltaTime;
            _remainingTimer -= dt;

            _trailTimer -= dt;
            if (_trailTimer <= 0f)
            {
                _trailTimer = TrailInterval;
                SpawnAfterimageTrail();
            }

            // Roadkill shockwave delegated to Domain SideScrollCombatResolver (SpatialGrid2D O(k))
            if (_playerView != null)
            {
                SideScrollCombatResolver.ResolveHyperSpeedRoadkill(
                    new Vector2D(_playerView.transform.position.x, _playerView.transform.position.y),
                    radius: 1.8f,
                    damage: 100f,
                    grid: _mainSpawner?.MonsterGrid,
                    fallbackSpawner: _mainSpawner?.DomainSpawner);
            }

            if (_remainingTimer <= 0f)
            {
                ForceExpire();
            }
        }

        public void ForceExpire()
        {
            _remainingTimer = 0f;
            RestoreOriginalSpeedIfNeeded();
            Cleanup();
            if (Application.isPlaying) Destroy(this);
            else DestroyImmediate(this);
        }

        private void RestoreOriginalSpeedIfNeeded()
        {
            if (_hasCapturedOriginalSpeed && _playerView?.Entity != null)
            {
                _playerView.Entity.Stats = SideScrollCombatResolver.RestoreBaseSpeedStats(_playerView.Entity.Stats, _originalSpeed);
                _hasCapturedOriginalSpeed = false;
            }
        }

        private void SpawnAfterimageTrail()
        {
            if (_playerView == null || _playerView.BodyRenderer == null) return;
            var sr = _playerView.BodyRenderer;
            if (sr.sprite == null) return;

            PlayerDashGhostTrail trail;
            if (_ghostRing.Count >= MaxGhosts)
            {
                trail = _ghostRing.Dequeue();
            }
            else
            {
                var go = new GameObject($"HyperGhostTrail_{_ghostRing.Count}");
                go.transform.SetParent(_ghostPoolRoot != null ? _ghostPoolRoot.transform : null, false);
                trail = go.AddComponent<PlayerDashGhostTrail>();
            }

            _ghostRing.Enqueue(trail);
            Sprite ghostSprite = _playerView.RigView != null
                ? _playerView.RigView.GetCompositeGhostSprite()
                : sr.sprite;
            if (ghostSprite == null) ghostSprite = sr.sprite;
            trail.Spawn(_playerView.transform.position, ghostSprite, sr.flipX, sr.transform.lossyScale, sr.sortingOrder, 0.35f);
        }

        private void Cleanup()
        {
            if (_ghostPoolRoot != null)
            {
                if (Application.isPlaying) Destroy(_ghostPoolRoot);
                else DestroyImmediate(_ghostPoolRoot);
                _ghostPoolRoot = null;
            }
            _ghostRing.Clear();
        }

        private void OnDestroy()
        {
            RestoreOriginalSpeedIfNeeded();
            Cleanup();
        }
    }
}
