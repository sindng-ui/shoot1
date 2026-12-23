using TMPro;
using UnityEngine;
using UnityEngine.UI;
using HappyShoot.Domain.Events;
using HappyShoot.View.UI.Core;

namespace HappyShoot.View.UI
{
    /// <summary>
    /// Master Boss Health Bar mounted inside UiLayer.Hud SafeAreaRoot using TextMeshProUGUI + sprite icons.
    /// </summary>
    public class BossHealthBarView : MonoBehaviour
    {
        [Header("UI References")]
        [SerializeField] private GameObject _panelRoot;
        [SerializeField] private Slider _healthSlider;
        [SerializeField] private TMP_Text _bossNameText;
        [SerializeField] private TMP_Text _healthText;

        private float _targetFill;
        private float _currentFill;
        private int _cachedHpCur = -1;
        private int _cachedHpMax = -1;
        private EventBus _eventBus;

        public void Initialize(EventBus eventBus)
        {
            _eventBus = eventBus;
            EnsureUiElements();

            if (_eventBus != null)
            {
                _eventBus.Subscribe<BossSpawnedEvent>(OnBossSpawned);
                _eventBus.Subscribe<BossHealthUpdatedEvent>(OnBossHealthUpdated);
                _eventBus.Subscribe<BossDiedEvent>(OnBossDied);
            }

            if (_panelRoot != null) _panelRoot.SetActive(false);
        }

        private void OnDestroy()
        {
            if (_eventBus != null)
            {
                _eventBus.Unsubscribe<BossSpawnedEvent>(OnBossSpawned);
                _eventBus.Unsubscribe<BossHealthUpdatedEvent>(OnBossHealthUpdated);
                _eventBus.Unsubscribe<BossDiedEvent>(OnBossDied);
            }
        }

        private void Update()
        {
            if (_healthSlider != null && Mathf.Abs(_currentFill - _targetFill) > 0.001f)
            {
                _currentFill = Mathf.Lerp(_currentFill, _targetFill, Time.unscaledDeltaTime * 8f);
                _healthSlider.value = _currentFill;
            }
        }

        private void OnBossSpawned(BossSpawnedEvent evt)
        {
            CancelInvoke(nameof(HideBossBar));
            if (_panelRoot != null) _panelRoot.SetActive(true);
            if (_bossNameText != null)
            {
                string skull = UiIconRichText.Tag(UiIconRichText.Skull);
                _bossNameText.text = $"{skull} {evt.BossName.ToUpper()} {skull}";
            }

            _targetFill = 1f;
            _currentFill = 1f;
            if (_healthSlider != null) _healthSlider.value = 1f;
            UpdateHpText(evt.MaxHealth, evt.MaxHealth);
        }

        private void OnBossHealthUpdated(BossHealthUpdatedEvent evt)
        {
            float fill = evt.MaxHealth > 0f ? Mathf.Clamp01(evt.CurrentHealth / evt.MaxHealth) : 0f;
            _targetFill = fill;
            UpdateHpText(evt.CurrentHealth, evt.MaxHealth);
        }

        private void OnBossDied(BossDiedEvent evt)
        {
            _targetFill = 0f;
            Invoke(nameof(HideBossBar), 1.5f);
        }

        private void HideBossBar()
        {
            if (_panelRoot != null) _panelRoot.SetActive(false);
        }

        private void UpdateHpText(float current, float max)
        {
            int curInt = (int)current;
            int maxInt = (int)max;
            if (_healthText != null && (_cachedHpCur != curInt || _cachedHpMax != maxInt))
            {
                _cachedHpCur = curInt;
                _cachedHpMax = maxInt;
                UiZeroGcFormatHelper.SetRatioText(_healthText, curInt, maxInt);
            }
        }

        private void EnsureUiElements()
        {
            if (_panelRoot != null) return;

            var canvasMgr = UiCanvasManager.EnsureInitialized();

            _panelRoot = new GameObject("BossBarRoot", typeof(RectTransform));
            var rootRt = _panelRoot.GetComponent<RectTransform>();
            rootRt.anchorMin = new Vector2(0.5f, 1f);
            rootRt.anchorMax = new Vector2(0.5f, 1f);
            rootRt.pivot = new Vector2(0.5f, 1f);
            rootRt.anchoredPosition = new Vector2(0f, -64f);
            rootRt.sizeDelta = new Vector2(580f, 52f);
            canvasMgr.Mount(UiLayer.Hud, rootRt, subPriority: 40, insideSafeArea: true);

            string skull = UiIconRichText.Tag(UiIconRichText.Skull);
            _bossNameText = UiTextFactory.Create(
                _panelRoot.transform, "BossName", $"{skull} BOSS NAME {skull}", 18f, TextAlignmentOptions.Center,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, 0f), new Vector2(460f, 26f),
                new Color(1f, 0.35f, 0.35f, 1f), FontStyles.Bold, withOutline: true);

            var bgGo = CreateUiPanel(_panelRoot.transform, "BossHpBg", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 2f), new Vector2(540f, 22f), new Color(0.12f, 0.05f, 0.08f, 0.9f));
            var fillGo = CreateUiPanel(bgGo.transform, "BossHpFill", new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0f, 0.5f), Vector2.zero, Vector2.zero, new Color(0.9f, 0.15f, 0.25f, 1f));

            _healthSlider = bgGo.AddComponent<Slider>();
            _healthSlider.interactable = false;
            _healthSlider.transition = Selectable.Transition.None;
            _healthSlider.targetGraphic = bgGo.GetComponent<Image>();
            _healthSlider.fillRect = fillGo.GetComponent<RectTransform>();
            _healthSlider.minValue = 0f;
            _healthSlider.maxValue = 1f;
            _healthSlider.value = 1f;

            _healthText = UiTextFactory.Create(
                bgGo.transform, "HpText", "1000 / 1000", 14f, TextAlignmentOptions.Center,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(220f, 20f), Color.white, FontStyles.Bold, withOutline: true);
        }

        private GameObject CreateUiPanel(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 anchoredPos, Vector2 sizeDelta, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = pivot;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = sizeDelta;
            var img = go.AddComponent<Image>();
            img.sprite = Utils.SpriteHelper.GetOrCreateWhiteSprite();
            img.color = color;
            img.raycastTarget = false;
            return go;
        }
    }
}
