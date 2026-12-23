using TMPro;
using UnityEngine;
using HappyShoot.Domain.Combat;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.UI;
using HappyShoot.View.Utils;

namespace HappyShoot.View.UI
{
    /// <summary>
    /// High-impact 3D TextMeshPro floating damage numbers backed by bundled ExtraBold SDF font.
    /// Zero OS-font dependency, 1-pass SDF thick black outline, 0-GC string cache, and -12° crit tilt.
    /// </summary>
    [RequireComponent(typeof(TextMeshPro))]
    public class DamageTextView : MonoBehaviour
    {
        private DamageTextEntity _entity;
        private TextMeshPro _tmp;
        private Transform _transform;
        private static TMP_FontAsset _sharedFont;

        private float _spawnTimer;
        private float _targetBaseScale = 1.0f;
        private float _popStartScale = 1.22f;
        private float _popEndScale = 1.0f;
        private Color _baseColor = Color.white;
        private float _lastAppliedAlpha = -1f;
        private bool _popFinished;

        private void Awake()
        {
            _transform = transform;
            _tmp = GetComponent<TextMeshPro>();
            _tmp.alignment = TextAlignmentOptions.Center;
            _tmp.textWrappingMode = TextWrappingModes.NoWrap;
            _tmp.sortingLayerID = SortingLayerHelper.WorldUiId;
            _tmp.sortingOrder = 50;

            var rt = GetComponent<RectTransform>();
            if (rt != null) rt.sizeDelta = new Vector2(6f, 2f);

            if (_sharedFont == null) _sharedFont = DamageFontHelper.GetDamageTmpFont();
            if (_sharedFont != null)
            {
                _tmp.font = _sharedFont;
                if (_sharedFont.material != null) _tmp.fontSharedMaterial = _sharedFont.material;
            }
        }

        public void Bind(DamageTextEntity entity)
        {
            _entity = entity;
            _spawnTimer = 0f;
            _popFinished = false;
            if (_transform == null) _transform = transform;
            _transform.position = new Vector3(entity.Position.X, entity.Position.Y, -2.5f);

            _tmp.text = DamageNumberCache.GetString(entity.DamageValue, entity.IsCritical);
            _baseColor = DamageColorPalette.GetColor(entity.DamageType, entity.IsCritical);
            _tmp.color = _baseColor;
            _lastAppliedAlpha = _baseColor.a;
            _tmp.fontStyle = FontStyles.Bold;

            var uiCfg = Config.SkillConfigRepository.Instance.GetConfig()?.UiScale;
            float dmgScaleMul = (uiCfg != null && uiCfg.DamageTextScale > 0.01f) ? uiCfg.DamageTextScale : 1.0f;
            _targetBaseScale = dmgScaleMul;
            bool bounceEnabled = GameJuiceRuntime.ActiveConfig.EnableDamageBounce;

            bool isReaction = entity.DamageType == DamageType.ReactionMelt
                || entity.DamageType == DamageType.ReactionOverload
                || entity.DamageType == DamageType.ReactionSuperconduct;

            if (entity.WasBlockedByShield)
            {
                _baseColor = new Color(0.65f, 0.78f, 0.90f, 0.88f);
                _tmp.color = _baseColor;
                _lastAppliedAlpha = _baseColor.a;
                _tmp.fontSize = 3.2f;
                _transform.localRotation = Quaternion.identity;
                _popStartScale = 1.0f;
                _popEndScale = 0.92f;
            }
            else if (entity.IsCritical)
            {
                _tmp.fontSize = 6.4f;
                float tilt = -7f - ((entity.Id % 5) * 2f);
                _transform.localRotation = Quaternion.Euler(0f, 0f, tilt);
                _popStartScale = bounceEnabled ? 1.65f : 1.45f;
                _popEndScale = 1.05f;
            }
            else if (isReaction)
            {
                _tmp.fontSize = 5.5f;
                _transform.localRotation = Quaternion.Euler(0f, 0f, -6f);
                _popStartScale = bounceEnabled ? 1.42f : 1.15f;
                _popEndScale = 1.04f;
            }
            else
            {
                _tmp.fontSize = 4.2f;
                _transform.localRotation = Quaternion.identity;
                _popStartScale = bounceEnabled ? 1.22f : 1.0f;
                _popEndScale = 1.0f;
            }

            _transform.localScale = Vector3.one * (_targetBaseScale * _popStartScale);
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

            if (!_popFinished)
            {
                _spawnTimer += Time.deltaTime;
                float popT = Mathf.Clamp01(_spawnTimer / 0.11f);
                float eased = 1f - (1f - popT) * (1f - popT);
                float scale = _targetBaseScale * Mathf.Lerp(_popStartScale, _popEndScale, eased);
                _transform.localScale = Vector3.one * scale;
                if (popT >= 1f) _popFinished = true;
            }

            _transform.position = new Vector3(_entity.Position.X, _entity.Position.Y, -2.5f);

            float targetAlpha = _baseColor.a * _entity.Alpha;
            if (Mathf.Abs(_lastAppliedAlpha - targetAlpha) > 0.03f || (targetAlpha <= 0.001f && _lastAppliedAlpha > 0f))
            {
                _lastAppliedAlpha = targetAlpha;
                Color c = _baseColor;
                c.a = targetAlpha;
                _tmp.color = c;
            }
            return true;
        }
    }

    /// <summary>
    /// Synchronizes DamageTextManager with an O(1) Stack-backed 64-slot PooledActiveList with oldest recycling.
    /// </summary>
    public class DamageTextManagerView : MonoBehaviour
    {
        private const int MaxPoolSize = 64;
        private DamageTextManager _domainManager;
        private readonly PooledActiveList<DamageTextView> _viewPool = new PooledActiveList<DamageTextView>(MaxPoolSize);
        private System.Func<int, DamageTextView> _createFactory;

        public DamageTextManager DomainManager => _domainManager;

        public void Initialize(EventBus eventBus)
        {
            _createFactory = CreateDamageTextView;
            _domainManager = new DamageTextManager(eventBus, initialCapacity: 32);
            _domainManager.OnTextSpawned += SpawnTextView;
            _viewPool.Prewarm(32, _createFactory);
        }

        private void OnDestroy()
        {
            if (_domainManager != null) _domainManager.OnTextSpawned -= SpawnTextView;
        }

        private DamageTextView CreateDamageTextView(int index)
        {
            var go = new GameObject($"DamageText_{index + 1}");
            go.transform.SetParent(transform, false);
            var view = go.AddComponent<DamageTextView>();
            go.SetActive(false);
            return view;
        }

        private void Update()
        {
            if (_domainManager == null) return;

            _domainManager.Update(Time.deltaTime);

            for (int i = _viewPool.ActiveCount - 1; i >= 0; i--)
            {
                if (!_viewPool[i].UpdateView())
                {
                    _viewPool.ReleaseAt(i);
                }
            }
        }

        public void SpawnTextView(DamageTextEntity entity)
        {
            if (!Domain.Settings.GameSettings.ShowDamageText) return;

            var view = _viewPool.TotalCreated < MaxPoolSize
                ? _viewPool.Acquire(_createFactory)
                : _viewPool.Acquire(recycleOldestWhenFull: true);
            view?.Bind(entity);
        }
    }
}
