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
        private Sprite _exp1Sprite;
        private Sprite _exp2Sprite;
        private int _cachedExpValue;

        private static readonly Color SuperMergedGemColor = new Color(1.0f, 0.92f, 0.45f, 1f);

        private void Awake()
        {
            _transform = transform;
            _spriteRenderer = GetComponent<SpriteRenderer>();
        }

        public void Bind(ExpGemEntity entity)
        {
            Bind(entity,
                CustomResourceSpriteLoader.TryGetExp1Sprite() ?? SpriteHelper.GetOrCreateGemSprite(),
                CustomResourceSpriteLoader.TryGetExp2Sprite() ?? SpriteHelper.GetOrCreateGemSprite());
        }

        public void Bind(ExpGemEntity entity, Sprite exp1Sprite, Sprite exp2Sprite)
        {
            _entity = entity;
            _exp1Sprite = exp1Sprite;
            _exp2Sprite = exp2Sprite;
            _cachedExpValue = -1;
            _transform.position = new Vector3(entity.Position.X, entity.Position.Y, 0f);
            ApplyExpVisual(entity.ExpValue);
            gameObject.SetActive(true);
        }

        private void ApplyExpVisual(int expValue)
        {
            _cachedExpValue = expValue;
            if (expValue >= 50)
            {
                _spriteRenderer.sprite = _exp2Sprite;
                _spriteRenderer.color = SuperMergedGemColor;
                _transform.localScale = Vector3.one * 1.0f;
            }
            else if (expValue >= 10)
            {
                _spriteRenderer.sprite = _exp2Sprite;
                _spriteRenderer.color = Color.white;
                _transform.localScale = Vector3.one * 0.85f;
            }
            else
            {
                _spriteRenderer.sprite = _exp1Sprite;
                _spriteRenderer.color = Color.white;
                _transform.localScale = Vector3.one * 0.70f;
            }
        }

        /// <summary>
        /// Syncs position only while magnetized and updates merged tier visual cleanly (0-GC).
        /// </summary>
        public bool UpdateView()
        {
            if (_entity == null || !_entity.IsActive)
            {
                _entity = null;
                gameObject.SetActive(false);
                return false;
            }

            if (_entity.ExpValue != _cachedExpValue)
            {
                ApplyExpVisual(_entity.ExpValue);
            }

            if (_entity.IsMagnetized)
            {
                _transform.position = new Vector3(_entity.Position.X, _entity.Position.Y, 0f);
            }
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
        private Sprite _exp2GemSprite;
        private Camera _mainCam;
        private System.Func<int, ExpGemView> _createGemFactory;
        private System.Func<int, VacuumOrbView> _createVacuumFactory;
        private SpriteRenderer _flashSr;
        private float _flashTimer;
        private const float FlashDuration = 0.22f;
        private Coroutine _vacuumSequenceCoroutine;
        private VacuumBannerTextView _bannerTextView;

        public GemManager DomainManager => _domainManager;
        public int ActiveGemViewCount => _viewPool.ActiveCount;

        public void ClearAll()
        {
            if (_vacuumSequenceCoroutine != null)
            {
                StopCoroutine(_vacuumSequenceCoroutine);
                _vacuumSequenceCoroutine = null;
            }
            _domainManager?.ClearAll();
            _viewPool.ReleaseAll(v => { if (v != null) v.gameObject.SetActive(false); });
            _vacuumViewPool.ReleaseAll(v => { if (v != null) v.gameObject.SetActive(false); });
            _flashTimer = 0f;
            if (_flashSr != null) _flashSr.color = Color.clear;
        }

        public void Initialize(EventBus eventBus, PlayerView playerView = null)
        {
            _playerView = playerView;
            _createGemFactory = CreateNewGemView;
            _createVacuumFactory = CreateNewVacuumOrbView;
            _domainManager = new GemManager(eventBus, initialCapacity: MaxPrewarmedCapacity);
            _domainManager.OnGemSpawned += SpawnGemView;
            _domainManager.OnVacuumOrbSpawned += SpawnVacuumOrbView;
            _domainManager.OnVacuumOrbCollected += OnVacuumOrbCollected;

            _defaultGemSprite = CustomResourceSpriteLoader.TryGetExp1Sprite() ?? SpriteHelper.GetOrCreateGemSprite();
            _exp2GemSprite = CustomResourceSpriteLoader.TryGetExp2Sprite() ?? SpriteHelper.GetOrCreateGemSprite();
            _viewPool.Prewarm(MaxPrewarmedCapacity, _createGemFactory);
            _vacuumViewPool.Prewarm(8, _createVacuumFactory);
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
            var view = _viewPool.Acquire(_createGemFactory);
            view?.Bind(entity, _defaultGemSprite, _exp2GemSprite);
        }

        private void SpawnVacuumOrbView(VacuumOrbEntity entity)
        {
            var view = _vacuumViewPool.Acquire(_createVacuumFactory);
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

            if (_mainCam == null) _mainCam = Camera.main;
            if (_mainCam != null && _mainCam.orthographic)
            {
                float halfH = _mainCam.orthographicSize * 1.10f;
                float halfW = _mainCam.orthographicSize * _mainCam.aspect * 1.10f;
                Vector3 camPos = _mainCam.transform.position;
                float minX = camPos.x - halfW;
                float maxX = camPos.x + halfW;
                float minY = camPos.y - halfH;
                float maxY = camPos.y + halfH;
                _domainManager.TriggerScreenVacuum(pos => pos.X >= minX && pos.X <= maxX && pos.Y >= minY && pos.Y <= maxY);
            }
            else
            {
                _domainManager.TriggerScreenVacuum(null);
            }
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
