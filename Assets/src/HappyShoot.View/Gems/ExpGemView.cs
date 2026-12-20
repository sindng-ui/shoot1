using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.Gems;
using HappyShoot.Domain.Spatial;
using HappyShoot.View.Player;

namespace HappyShoot.View.Gems
{
    /// <summary>
    /// Unity MonoBehaviour representing a single experience gem.
    /// Enhanced with color coding by exp value and high performance rendering.
    /// Strictly modular and under 500 lines.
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

            if (_spriteRenderer.sprite == null)
            {
                _spriteRenderer.sprite = Utils.SpriteHelper.GetOrCreateGemSprite();
            }

            // High-res visual assignment based on exp value
            if (entity.ExpValue >= 10)
            {
                _spriteRenderer.sprite = Utils.CustomResourceSpriteLoader.TryGetExp2Sprite() ?? Utils.SpriteHelper.GetOrCreateGemSprite();
                _spriteRenderer.color = Color.white;
                _transform.localScale = Vector3.one * 0.85f;
            }
            else
            {
                _spriteRenderer.sprite = Utils.CustomResourceSpriteLoader.TryGetExp1Sprite() ?? Utils.SpriteHelper.GetOrCreateGemSprite();
                _spriteRenderer.color = Color.white;
                _transform.localScale = Vector3.one * 0.70f;
            }

            gameObject.SetActive(true);
        }

        public void UpdateView()
        {
            if (_entity == null || !_entity.IsActive)
            {
                gameObject.SetActive(false);
                return;
            }

            _transform.position = new Vector3(_entity.Position.X, _entity.Position.Y, 0f);
        }
    }

    /// <summary>
    /// Synchronizes experience gem spawning and collection with the Unity scene using a massive 1,500+ prewarmed zero-allocation pool.
    /// Automatically expands dynamically if player defeats massive hordes across the entire arena.
    /// Strictly modular and under 500 lines.
    /// </summary>
    public class GemManagerView : MonoBehaviour
    {
        [SerializeField] private PlayerView _playerView;

        private const int MaxPrewarmedCapacity = 1500;
        private GemManager _domainManager;
        private readonly List<ExpGemView> _viewPool = new List<ExpGemView>(MaxPrewarmedCapacity);
        private readonly List<VacuumOrbView> _vacuumViewPool = new List<VacuumOrbView>(8);

        private SpriteRenderer _flashSr;
        private float _flashTimer;
        private const float FlashDuration = 0.22f;
        private Coroutine _vacuumSequenceCoroutine;
        private VacuumBannerTextView _bannerTextView;

        public GemManager DomainManager => _domainManager;

        public void Initialize(EventBus eventBus, PlayerView playerView = null)
        {
            _playerView = playerView;
            _domainManager = new GemManager(eventBus, initialCapacity: MaxPrewarmedCapacity);
            _domainManager.OnGemSpawned += SpawnGemView;
            _domainManager.OnVacuumOrbSpawned += SpawnVacuumOrbView;
            _domainManager.OnVacuumOrbCollected += OnVacuumOrbCollected;

            PrewarmViewPool(MaxPrewarmedCapacity);
            BuildFlashVisual();
        }

        private void BuildFlashVisual()
        {
            var flashGo = new GameObject("VacuumFlashOverlay");
            flashGo.transform.SetParent(transform, false);
            _flashSr = flashGo.AddComponent<SpriteRenderer>();
            _flashSr.sprite = Utils.SpriteHelper.GetOrCreateBlobShadowSprite(); // Clean circular smooth gradient
            Utils.SortingLayerHelper.ApplyLayer(_flashSr, Utils.SortingLayerHelper.VfxProjectilesId, 45);
            _flashSr.color = Color.clear;
            flashGo.transform.localScale = Vector3.one * 35f; // Covers entire camera viewport
        }

        private void PrewarmViewPool(int count)
        {
            if (_viewPool.Count > 0) return;

            var gemSprite = Utils.CustomResourceSpriteLoader.TryGetExp1Sprite() ?? Utils.SpriteHelper.GetOrCreateGemSprite();

            for (int i = 0; i < count; i++)
            {
                CreateNewGemView(i + 1, gemSprite);
            }
        }

        private ExpGemView CreateNewGemView(int index, Sprite gemSprite)
        {
            var go = new GameObject($"GemView_{index}");
            go.transform.SetParent(transform, false);
            go.transform.localScale = Vector3.one * 0.70f;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = gemSprite;
            Utils.SortingLayerHelper.ApplyLayer(sr, Utils.SortingLayerHelper.DropsId, 5);

            var view = go.AddComponent<ExpGemView>();
            go.SetActive(false);
            _viewPool.Add(view);
            return view;
        }

        public void SetPlayerView(PlayerView playerView)
        {
            _playerView = playerView;
        }

        private void Update()
        {
            if (_domainManager == null || _playerView == null || _playerView.Entity == null || _playerView.Entity.IsDead)
                return;

            float dt = Time.deltaTime;
            Vector2D playerPos = _playerView.Entity.Position;
            float pickupRadius = _playerView.Entity.Stats.PickupRadius;

            _domainManager.Update(playerPos, pickupRadius, dt);

            // 1. Update Exp Gem Views
            for (int i = 0; i < _viewPool.Count; i++)
            {
                var view = _viewPool[i];
                if (view.gameObject.activeSelf)
                {
                    view.UpdateView();
                }
            }

            // 2. Update Vacuum Orb Views
            for (int i = 0; i < _vacuumViewPool.Count; i++)
            {
                var view = _vacuumViewPool[i];
                if (view.gameObject.activeSelf)
                {
                    view.UpdateView(dt);
                }
            }

            // 3. Update Screen Vacuum Flash Effect
            if (_flashTimer > 0f)
            {
                _flashTimer -= dt;
                float p = Mathf.Clamp01(_flashTimer / FlashDuration);
                if (_flashSr != null)
                {
                    _flashSr.transform.position = _playerView.transform.position;
                    // Radiant Cyan-White flash
                    _flashSr.color = new Color(0.4f, 0.95f, 1.0f, p * 0.55f);
                }
            }
        }

        public void SpawnGemView(ExpGemEntity entity)
        {
            for (int i = 0; i < _viewPool.Count; i++)
            {
                if (!_viewPool[i].gameObject.activeSelf)
                {
                    _viewPool[i].Bind(entity);
                    return;
                }
            }

            var gemSprite = Utils.CustomResourceSpriteLoader.TryGetExp1Sprite() ?? Utils.SpriteHelper.GetOrCreateGemSprite();
            var newView = CreateNewGemView(_viewPool.Count + 1, gemSprite);
            newView.Bind(entity);
        }

        private void SpawnVacuumOrbView(VacuumOrbEntity entity)
        {
            for (int i = 0; i < _vacuumViewPool.Count; i++)
            {
                if (!_vacuumViewPool[i].gameObject.activeSelf)
                {
                    _vacuumViewPool[i].Bind(entity);
                    return;
                }
            }

            var go = new GameObject($"VacuumOrbView_{_vacuumViewPool.Count + 1}");
            go.transform.SetParent(transform, false);
            var view = go.AddComponent<VacuumOrbView>();
            view.Bind(entity);
            _vacuumViewPool.Add(view);
        }

        private void OnVacuumOrbCollected(VacuumOrbEntity orb)
        {
            TriggerVacuumWithDramaticPause();
        }

        /// <summary>
        /// Triggers dramatic 0.1s hit-stop freeze & camera shake first, then pulls all on-screen gems.
        /// </summary>
        public void TriggerVacuumWithDramaticPause()
        {
            if (_vacuumSequenceCoroutine != null)
            {
                StopCoroutine(_vacuumSequenceCoroutine);
            }
            _vacuumSequenceCoroutine = StartCoroutine(VacuumSequenceRoutine());
        }

        private IEnumerator VacuumSequenceRoutine()
        {
            float freezeDuration = _domainManager != null ? _domainManager.VacuumFreezeDuration : 0.10f;

            // 1. 순간 정적/정지 (Dramatic Freeze) & 카메라 쿵! 강렬한 셰이크
            if (freezeDuration > 0.001f)
            {
                Utils.HitStopManager.Instance?.TriggerDramaticFreeze(freezeDuration, 0.02f);
            }
            Cameras.CameraFollowView.Instance?.TriggerShake("meteor_strike", 0.28f, 0.24f);

            // 💬 눈부시고 화려한 임팩트 텍스트 팝업 (예: "VACUUM!")
            string bannerText = _domainManager != null && !string.IsNullOrEmpty(_domainManager.VacuumBannerText)
                ? _domainManager.VacuumBannerText
                : "VACUUM!";
            Vector3 bannerPos = _playerView != null ? _playerView.transform.position : transform.position;
            GetOrCreateBannerView().Show(bannerPos, bannerText, freezeDuration);

            // 습득 찰나의 강렬한 효과음 & 전체 화면 눈부신 플래시
            _playerView?.EventBus?.Publish(new Domain.Events.PlaySoundEvent(Domain.Events.SoundEffectType.WindGlaiveHit));
            _flashTimer = FlashDuration;

            // 2. 설정된 시간 동안 정적 대기 (Unscaled Time)
            if (freezeDuration > 0.001f)
            {
                yield return new WaitForSecondsRealtime(freezeDuration);
            }

            // 3. 정적 후: 화면 내 모든 경험치 구슬 및 영구 보석이 플레이어에게 쭈우욱 흡수 발동!
            bool IsPositionOnScreen(Vector2D pos)
            {
                if (Camera.main == null) return true;
                Vector3 vp = Camera.main.WorldToViewportPoint(new Vector3(pos.X, pos.Y, 0f));
                return vp.x >= -0.05f && vp.x <= 1.05f && vp.y >= -0.05f && vp.y <= 1.05f && vp.z > 0;
            }

            int count = _domainManager.TriggerScreenVacuum(IsPositionOnScreen);

            // 4. 시원하게 빨려 들어오는 웅장한 사운드 재생
            _playerView?.EventBus?.Publish(new Domain.Events.PlaySoundEvent(Domain.Events.SoundEffectType.WeaponEvolve));

            _vacuumSequenceCoroutine = null;
        }

        private VacuumBannerTextView GetOrCreateBannerView()
        {
            if (_bannerTextView != null) return _bannerTextView;

            var existing = FindFirstObjectByType<VacuumBannerTextView>();
            if (existing != null)
            {
                _bannerTextView = existing;
                return _bannerTextView;
            }

            var go = new GameObject("VacuumBannerTextView");
            _bannerTextView = go.AddComponent<VacuumBannerTextView>();
            return _bannerTextView;
        }
    }
}
