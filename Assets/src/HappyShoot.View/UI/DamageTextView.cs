using System.Collections.Generic;
using TMPro;
using UnityEngine;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.UI;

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
        private static TMP_FontAsset _sharedFont;

        private float _spawnTimer = 0f;
        private float _targetBaseScale = 1.0f;
        private Color _baseColor = Color.white;

        private void Awake()
        {
            _tmp = GetComponent<TextMeshPro>();
            _tmp.alignment = TextAlignmentOptions.Center;
            _tmp.textWrappingMode = TextWrappingModes.NoWrap;
            _tmp.sortingLayerID = Utils.SortingLayerHelper.WorldUiId;
            _tmp.sortingOrder = 50;

            var rt = GetComponent<RectTransform>();
            if (rt != null)
            {
                rt.sizeDelta = new Vector2(6f, 2f);
            }

            InitFont();
        }

        private void InitFont()
        {
            if (_sharedFont == null)
            {
                _sharedFont = DamageFontHelper.GetDamageTmpFont();
            }

            if (_sharedFont != null)
            {
                _tmp.font = _sharedFont;
                if (_sharedFont.material != null)
                {
                    _tmp.fontSharedMaterial = _sharedFont.material;
                }
            }
        }

        public void Bind(DamageTextEntity entity)
        {
            _entity = entity;
            _spawnTimer = 0f;
            transform.position = new Vector3(entity.Position.X, entity.Position.Y, -2.5f);

            _tmp.text = DamageNumberCache.GetString(entity.DamageValue, entity.IsCritical);
            _baseColor = DamageColorPalette.GetColor(entity.DamageType, entity.IsCritical);
            _tmp.color = _baseColor;
            _tmp.fontStyle = FontStyles.Bold;

            var uiCfg = Config.SkillConfigRepository.Instance.GetConfig()?.UiScale;
            float dmgScaleMul = (uiCfg != null && uiCfg.DamageTextScale > 0.01f) ? uiCfg.DamageTextScale : 1.0f;

            if (entity.IsCritical)
            {
                _tmp.fontSize = 6.2f;
                _targetBaseScale = 1.0f * dmgScaleMul;
                transform.localRotation = Quaternion.Euler(0f, 0f, -12f);
                transform.localScale = Vector3.one * (_targetBaseScale * 1.45f);
            }
            else
            {
                _tmp.fontSize = 4.2f;
                _targetBaseScale = 1.0f * dmgScaleMul;
                transform.localRotation = Quaternion.identity;
                transform.localScale = Vector3.one * _targetBaseScale;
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

            _spawnTimer += Time.deltaTime;

            if (_entity.IsCritical)
            {
                float pop = Mathf.Lerp(1.45f, 1.0f, Mathf.Clamp01(_spawnTimer * 10f));
                transform.localScale = Vector3.one * (_targetBaseScale * pop);
            }
            else
            {
                transform.localScale = Vector3.one * _targetBaseScale;
            }

            transform.position = new Vector3(_entity.Position.X, _entity.Position.Y, -2.5f);

            Color c = _baseColor;
            c.a = _baseColor.a * _entity.Alpha;
            _tmp.color = c;
        }
    }

    /// <summary>
    /// Synchronizes DamageTextManager with Unity scene view pool (64 zero-allocation views with LRU recycling).
    /// </summary>
    public class DamageTextManagerView : MonoBehaviour
    {
        private const int MaxPoolSize = 64;
        private DamageTextManager _domainManager;
        private readonly List<DamageTextView> _viewPool = new List<DamageTextView>(MaxPoolSize);

        public DamageTextManager DomainManager => _domainManager;

        public void Initialize(EventBus eventBus)
        {
            _domainManager = new DamageTextManager(eventBus, initialCapacity: 32);
            _domainManager.OnTextSpawned += SpawnTextView;
        }

        private void Update()
        {
            if (_domainManager == null) return;

            _domainManager.Update(Time.deltaTime);

            for (int i = 0; i < _viewPool.Count; i++)
            {
                var view = _viewPool[i];
                if (view != null && view.gameObject.activeSelf)
                {
                    view.UpdateView();
                }
            }
        }

        public void SpawnTextView(DamageTextEntity entity)
        {
            if (!HappyShoot.Domain.Settings.GameSettings.ShowDamageText) return;

            for (int i = 0; i < _viewPool.Count; i++)
            {
                if (!_viewPool[i].gameObject.activeSelf)
                {
                    _viewPool[i].Bind(entity);
                    return;
                }
            }

            if (_viewPool.Count < MaxPoolSize)
            {
                var go = new GameObject($"DamageText_{_viewPool.Count + 1}");
                go.transform.SetParent(transform);
                var view = go.AddComponent<DamageTextView>();
                view.Bind(entity);
                _viewPool.Add(view);
                return;
            }

            if (_viewPool.Count > 0)
            {
                var recycled = _viewPool[0];
                _viewPool.RemoveAt(0);
                recycled.Bind(entity);
                _viewPool.Add(recycled);
            }
        }
    }
}
