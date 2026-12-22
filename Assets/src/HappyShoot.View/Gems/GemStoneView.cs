using UnityEngine;
using HappyShoot.Domain.Gems;
using HappyShoot.View.SkillTree;
using HappyShoot.View.Utils;

namespace HappyShoot.View.Gems
{
    /// <summary>
    /// Unity MonoBehaviour representing a single dropped progression gem stone (Ruby, Emerald, Amethyst).
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public class GemStoneView : MonoBehaviour
    {
        private GemStoneEntity _entity;
        private SpriteRenderer _spriteRenderer;
        private Transform _transform;
        private float _bobTimer;

        private void Awake()
        {
            _transform = transform;
            _spriteRenderer = GetComponent<SpriteRenderer>();
            SortingLayerHelper.ApplyLayer(_spriteRenderer, SortingLayerHelper.DropsId, 8);
        }

        public void Bind(GemStoneEntity entity)
        {
            _entity = entity;
            _transform.position = new Vector3(entity.Position.X, entity.Position.Y, 0f);
            _spriteRenderer.sprite = SkillTreeSpriteHelper.GetGemSprite(entity.GemType);
            _transform.localScale = Vector3.one * 0.90f;
            _bobTimer = (entity.Id % 10) * 0.5f;
            gameObject.SetActive(true);
        }

        public bool UpdateView(float deltaTime)
        {
            if (_entity == null || !_entity.IsActive)
            {
                _entity = null;
                gameObject.SetActive(false);
                return false;
            }

            _bobTimer += deltaTime * 4f;
            _transform.localScale = Vector3.one * (0.90f + (Mathf.Sin(_bobTimer) * 0.08f));
            _transform.position = new Vector3(_entity.Position.X, _entity.Position.Y, 0f);
            return true;
        }
    }

    /// <summary>
    /// Manages visual synchronization and O(1) Stack-backed pooling for progression gem stones.
    /// </summary>
    public class GemStoneManagerView : MonoBehaviour
    {
        private GemManager _gemManager;
        private readonly PooledActiveList<GemStoneView> _pool = new PooledActiveList<GemStoneView>(64);

        public void Initialize(GemManager gemManager)
        {
            _gemManager = gemManager;
            if (_gemManager != null) _gemManager.OnGemStoneSpawned += SpawnStoneView;
            _pool.Prewarm(32, CreateNewView);
        }

        private void OnDestroy()
        {
            if (_gemManager != null) _gemManager.OnGemStoneSpawned -= SpawnStoneView;
        }

        private GemStoneView CreateNewView(int index)
        {
            var go = new GameObject($"GemStoneView_{index + 1}");
            go.transform.SetParent(transform, false);
            var view = go.AddComponent<GemStoneView>();
            go.SetActive(false);
            return view;
        }

        public void SpawnStoneView(GemStoneEntity entity)
        {
            var view = _pool.Acquire(CreateNewView);
            view?.Bind(entity);
        }

        private void Update()
        {
            if (_pool.ActiveCount == 0) return;
            float dt = Time.deltaTime;
            for (int i = _pool.ActiveCount - 1; i >= 0; i--)
            {
                if (!_pool[i].UpdateView(dt))
                {
                    _pool.ReleaseAt(i);
                }
            }
        }
    }
}
