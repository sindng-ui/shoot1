using UnityEngine;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.Projectiles;
using HappyShoot.Domain.Spatial;
using HappyShoot.View.Cameras;
using HappyShoot.View.Utils;

namespace HappyShoot.View.Projectiles
{
    /// <summary>
    /// Unity MonoBehaviour representing a single player projectile in the scene.
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public class ProjectileView : MonoBehaviour
    {
        private ProjectileEntity _entity;
        private SpriteRenderer _spriteRenderer;
        private Transform _transform;

        private void Awake()
        {
            _transform = transform;
            _spriteRenderer = GetComponent<SpriteRenderer>();
        }

        public void Bind(ProjectileEntity entity)
        {
            _entity = entity;
            _transform.position = new Vector3(entity.Position.X, entity.Position.Y, 0f);
            _transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(entity.Direction.Y, entity.Direction.X) * Mathf.Rad2Deg);

            if (_spriteRenderer != null)
            {
                if (entity.HasExplosionOnHit)
                {
                    _spriteRenderer.sprite = SkillSpriteHelper.GetOrCreateStormArrowSprite();
                    _spriteRenderer.color = new Color(0.2f, 1.0f, 0.95f, 1.0f);
                    _transform.localScale = new Vector3(0.55f, 0.55f, 1f);
                }
                else
                {
                    _spriteRenderer.sprite = SkillSpriteHelper.GetOrCreatePiercingArrowSprite();
                    _spriteRenderer.color = new Color(1.0f, 0.90f, 0.35f, 1.0f);
                    _transform.localScale = new Vector3(0.52f, 0.52f, 1f);
                }
            }

            gameObject.SetActive(true);
        }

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
    /// Synchronizes ProjectileManager with an O(1) Stack-backed 128-slot PooledActiveList.
    /// </summary>
    public class ProjectileManagerView : MonoBehaviour
    {
        private const int MaxPoolCapacity = 256;
        private ProjectileManager _domainManager;
        private readonly PooledActiveList<ProjectileView> _viewPool = new PooledActiveList<ProjectileView>(MaxPoolCapacity);
        private System.Func<int, ProjectileView> _createViewDelegate;
        private Sprite _defaultArrowSprite;

        public ProjectileManager DomainManager => _domainManager;
        public int ActiveViewCount => _viewPool.ActiveCount;

        private void Awake()
        {
            _domainManager = new ProjectileManager(initialCapacity: MaxPoolCapacity);
            _domainManager.OnProjectileSpawned += SpawnProjectileView;
            _defaultArrowSprite = SkillSpriteHelper.GetOrCreatePiercingArrowSprite();
            _createViewDelegate = CreateProjectileView;
            _viewPool.Prewarm(MaxPoolCapacity, _createViewDelegate);
        }

        private void OnDestroy()
        {
            if (_domainManager != null) _domainManager.OnProjectileSpawned -= SpawnProjectileView;
        }

        public void Initialize(EventBus eventBus) => _domainManager?.SetEventBus(eventBus);

        public void ClearAll()
        {
            _domainManager?.DespawnAll();
            _viewPool.ReleaseAll(v => { if (v != null) v.gameObject.SetActive(false); });
        }

        private ProjectileView CreateProjectileView(int index)
        {
            var go = new GameObject($"ProjectileView_{index + 1}");
            go.transform.SetParent(transform, false);
            go.transform.localScale = new Vector3(0.52f, 0.52f, 1f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = _defaultArrowSprite;
            sr.color = new Color(1.0f, 0.90f, 0.35f, 1.0f);
            SortingLayerHelper.ApplyLayer(sr, SortingLayerHelper.VfxProjectilesId, 10);

            var view = go.AddComponent<ProjectileView>();
            go.SetActive(false);
            return view;
        }

        public void UpdateProjectiles(float deltaTime, SpatialGrid2D<MonsterEntity> monsterGrid)
        {
            if (_domainManager == null) return;

            _domainManager.Update(deltaTime, monsterGrid);

            for (int i = _viewPool.ActiveCount - 1; i >= 0; i--)
            {
                if (!_viewPool[i].UpdateView())
                {
                    _viewPool.ReleaseAt(i);
                }
            }
        }

        public void SpawnProjectileView(ProjectileEntity entity)
        {
            CameraFollowView.Instance?.TriggerShake("bow", duration: 0.06f, intensity: 0.08f, isHeavy: false);

            var view = _viewPool.TotalCreated < MaxPoolCapacity
                ? _viewPool.Acquire(_createViewDelegate ??= CreateProjectileView)
                : _viewPool.Acquire(recycleOldestWhenFull: true);
            view?.Bind(entity);
        }
    }
}
