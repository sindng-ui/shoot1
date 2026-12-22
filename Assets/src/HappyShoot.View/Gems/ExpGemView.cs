using System.Collections;
using UnityEngine;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.Gems;
using HappyShoot.Domain.Spatial;
using HappyShoot.View.Player;
using HappyShoot.View.Utils;

namespace HappyShoot.View.Gems
{
    /// <summary>
    /// Unity MonoBehaviour representing a single experience gem.
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public class ExpGemView : MonoBehaviour
    {
        private ExpGemEntity _entity;
        private SpriteRenderer _spriteRenderer;
        private Transform _transform;

        private void Awake()
        {
            _transform = transform;
            _spriteRenderer = GetComponent<SpriteRenderer>();
        }

        public void Bind(ExpGemEntity entity)
        {
            _entity = entity;
            _transform.position = new Vector3(entity.Position.X, entity.Position.Y, 0f);

            if (entity.ExpValue >= 10)
            {
                _spriteRenderer.sprite = CustomResourceSpriteLoader.TryGetExp2Sprite() ?? SpriteHelper.GetOrCreateGemSprite();
                _spriteRenderer.color = Color.white;
                _transform.localScale = Vector3.one * 0.85f;
            }
            else
            {
                _spriteRenderer.sprite = CustomResourceSpriteLoader.TryGetExp1Sprite() ?? SpriteHelper.GetOrCreateGemSprite();
                _spriteRenderer.color = Color.white;
                _transform.localScale = Vector3.one * 0.70f;
            }

            gameObject.SetActive(true);
        }

        /// <summary>
        /// Syncs position from domain entity; returns false when despawned so the manager can release in O(1).
        /// </summary>
        public bool UpdateView()
        {
            if (_entity == null || !_entity.IsActive)
            {
                _entity = null;
                gameObject.SetActive(false);
                return false;
            }

            _transform.position = new Vector3(_entity.Position.X, _entity.Position.Y, 0f);
            return true;
        }
    }

    /// <summary>
    /// Synchronizes experience gem spawning and collection with the Unity scene using an O(1) Stack-backed
    /// 1,500-slot PooledActiveList (O(1) spawn, O(active) per-frame sync).
    /// </summary>
    public class GemManagerView : MonoBehaviour
    {
        [SerializeField] private PlayerView _playerView;

        private const int MaxPrewarmedCapacity = 1500;
        private GemManager _domainManager;
        private readonly PooledActiveList<ExpGemView> _viewPool = new PooledActiveList<ExpGemView>(MaxPrewarmedCapacity);
        private readonly PooledActiveList<VacuumOrbView> _vacuumViewPool = new PooledActiveList<VacuumOrbView>(8);

        private Sprite _defaultGemSprite;
        private SpriteRenderer _flashSr;
        private float _flashTimer;
        private const float FlashDuration = 0.22f;
        private Coroutine _vacuumSequenceCoroutine;
        private VacuumBannerTextView _bannerTextView;

        public GemManager DomainManager => _domainManager;
        public int ActiveGemViewCount => _viewPool.ActiveCount;

        public void Initialize(EventBus eventBus, PlayerView playerView = null)
        {
            _playerView = playerView;
            _domainManager = new GemManager(eventBus, initialCapacity: MaxPrewarmedCapacity);
            _domainManager.OnGemSpawned += SpawnGemView;
            _domainManager.OnVacuumOrbSpawned += SpawnVacuumOrbView;
            _domainManager.OnVacuumOrbCollected += OnVacuumOrbCollected;

            _defaultGemSprite = CustomResourceSpriteLoader.TryGetExp1Sprite() ?? SpriteHelper.GetOrCreateGemSprite();
            _viewPool.Prewarm(MaxPrewarmedCapacity, CreateNewGemView);
            _vacuumViewPool.Prewarm(8, CreateNewVacuumOrbView);
            BuildFlashVisual();
        }

        private void OnDestroy()
        {
            if (_domainManager != null)
            {
                _domainManager.OnGemSpawned -= SpawnGemView;
                _domainManager.OnVacuumOrbSpawned -= SpawnVacuumOrbView;
                _domainManager.OnVacuumOrbCollected -= OnVacuumOrbCollected;
            }
        }

        private void BuildFlashVisual()
        {
            var flashGo = new GameObject("VacuumFlashOverlay");
            flashGo.transform.SetParent(transform, false);
            _flashSr = flashGo.AddComponent<SpriteRenderer>();
            _flashSr.sprite = SpriteHelper.GetOrCreateBlobShadowSprite();
            SortingLayerHelper.ApplyLayer(_flashSr, SortingLayerHelper.VfxProjectilesId, 45);
            _flashSr.color = Color.clear;
            flashGo.transform.localScale = Vector3.one * 35f;
        }

        private ExpGemView CreateNewGemView(int index)
        {
            var go = new GameObject($"GemView_{index + 1}");
            go.transform.SetParent(transform, false);
            go.transform.localScale = Vector3.one * 0.70f;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = _defaultGemSprite;
            SortingLayerHelper.ApplyLayer(sr, SortingLayerHelper.DropsId, 5);

            var view = go.AddComponent<ExpGemView>();
            go.SetActive(false);
            return view;
        }

        private VacuumOrbView CreateNewVacuumOrbView(int index)
        {
            var go = new GameObject($"VacuumOrbView_{index + 1}");
            go.transform.SetParent(transform, false);
            var view = go.AddComponent<VacuumOrbView>();
            go.SetActive(false);
            return view;
        }

        public void SetPlayerView(PlayerView playerView) => _playerView = playerView;

        private void Update()
        {
            if (_domainManager == null || _playerView == null || _playerView.Entity == null || _playerView.Entity.IsDead)
                return;

            float dt = Time.deltaTime;
            _domainManager.Update(_playerView.Entity.Position, _playerView.Entity.Stats.PickupRadius, dt);

            for (int i = _viewPool.ActiveCount - 1; i >= 0; i--)
            {
                if (!_viewPool[i].UpdateView())
                {
                    _viewPool.ReleaseAt(i);
                }
            }

            for (int i = _vacuumViewPool.ActiveCount - 1; i >= 0; i--)
            {
                var view = _vacuumViewPool[i];
                view.UpdateView(dt);
                if (!view.gameObject.activeSelf)
                {
                    _vacuumViewPool.ReleaseAt(i);
                }
            }

            if (_flashTimer > 0f)
            {
                _flashTimer -= dt;
                float p = Mathf.Clamp01(_flashTimer / FlashDuration);
                if (_flashSr != null)
                {
                    _flashSr.transform.position = _playerView.transform.position;
                    _flashSr.color = new Color(0.4f, 0.95f, 1.0f, p * 0.55f);
                }
            }
        }

        public void SpawnGemView(ExpGemEntity entity)
        {
            var view = _viewPool.Acquire(CreateNewGemView);
            view?.Bind(entity);
        }

        private void SpawnVacuumOrbView(VacuumOrbEntity entity)
        {
            var view = _vacuumViewPool.Acquire(CreateNewVacuumOrbView);
            view?.Bind(entity);
        }

        private void OnVacuumOrbCollected(VacuumOrbEntity orb) => TriggerVacuumWithDramaticPause();

        public void TriggerVacuumWithDramaticPause()
        {
            if (_vacuumSequenceCoroutine != null) StopCoroutine(_vacuumSequenceCoroutine);
            _vacuumSequenceCoroutine = StartCoroutine(VacuumSequenceRoutine());
        }

        private IEnumerator VacuumSequenceRoutine()
        {
            float freezeDuration = _domainManager != null ? _domainManager.VacuumFreezeDuration : 0.10f;

            if (freezeDuration > 0.001f)
                HitStopManager.Instance?.TriggerDramaticFreeze(freezeDuration, 0.02f);

            Cameras.CameraFollowView.Instance?.TriggerShake("meteor_strike", 0.28f, 0.24f);

            string bannerText = _domainManager != null && !string.IsNullOrEmpty(_domainManager.VacuumBannerText)
                ? _domainManager.VacuumBannerText
                : "VACUUM!";
            Vector3 bannerPos = _playerView != null ? _playerView.transform.position : transform.position;
            GetOrCreateBannerView().Show(bannerPos, bannerText, freezeDuration);

            _playerView?.EventBus?.Publish(new PlaySoundEvent(SoundEffectType.WindGlaiveHit));
            _flashTimer = FlashDuration;

            if (freezeDuration > 0.001f)
                yield return new WaitForSecondsRealtime(freezeDuration);

            bool IsPositionOnScreen(Vector2D pos)
            {
                if (Camera.main == null) return true;
                Vector3 vp = Camera.main.WorldToViewportPoint(new Vector3(pos.X, pos.Y, 0f));
                return vp.x >= -0.05f && vp.x <= 1.05f && vp.y >= -0.05f && vp.y <= 1.05f && vp.z > 0;
            }

            _domainManager.TriggerScreenVacuum(IsPositionOnScreen);
            _playerView?.EventBus?.Publish(new PlaySoundEvent(SoundEffectType.WeaponEvolve));
            _vacuumSequenceCoroutine = null;
        }

        private VacuumBannerTextView GetOrCreateBannerView()
        {
            if (_bannerTextView != null) return _bannerTextView;
            var existing = FindFirstObjectByType<VacuumBannerTextView>();
            if (existing != null) return _bannerTextView = existing;

            var go = new GameObject("VacuumBannerTextView");
            _bannerTextView = go.AddComponent<VacuumBannerTextView>();
            return _bannerTextView;
        }
    }
}
