using TMPro;
using UnityEngine;
using UnityEngine.UI;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Events;
using HappyShoot.View.Companion;
using HappyShoot.View.UI.Core;

namespace HappyShoot.View.UI
{
    /// <summary>
    /// Mobile-optimized (88x88) one-touch tactical stance toggle button mounted on UiLayer.Hud SafeAreaRoot.
    /// Uses dedicated Image sprite icons (sword/shield), TextMeshProUGUI labels, and dynamic PC/Mobile hints.
    /// </summary>
    public class CompanionTacticsButtonView : MonoBehaviour
    {
        private GameObject _buttonRoot;
        private RectTransform _buttonRt;
        private Button _button;
        private Image _bgImage;
        private Image _borderImage;
        private Image _stanceIcon;
        private TMP_Text _modeLabel;
        private TMP_Text _hotkeyLabel;

        private CompanionManagerView _companionManager;
        private EventBus _eventBus;
        private Monsters.MonsterSpawnerView _spawnerView;

        private CompanionTacticsMode _currentMode = CompanionTacticsMode.Assault;
        private float _punchTimer = 0f;
        private Vector3 _baseScale = Vector3.one;

        private static Sprite _circleSprite;
        private static Sprite _ringSprite;

        public void Initialize(
            Canvas parentCanvas,
            CompanionManagerView companionManager,
            EventBus eventBus,
            Monsters.MonsterSpawnerView spawnerView)
        {
            _companionManager = companionManager;
            _eventBus = eventBus;
            _spawnerView = spawnerView;

            BuildUi();
            UpdateVisuals(immediate: true);

            _eventBus?.Subscribe<CompanionTacticsChangedEvent>(OnTacticsChanged);
            InputDevicePromptHelper.OnTouchModeChanged += OnInputModeChanged;
        }

        private void OnDestroy()
        {
            _eventBus?.Unsubscribe<CompanionTacticsChangedEvent>(OnTacticsChanged);
            InputDevicePromptHelper.OnTouchModeChanged -= OnInputModeChanged;
        }

        private void OnInputModeChanged(bool _) => UpdateVisuals(immediate: true);

        private void BuildUi()
        {
            var canvasMgr = UiCanvasManager.EnsureInitialized();

            var btnGo = new GameObject("CompanionTacticsButton", typeof(RectTransform));
            _buttonRoot = btnGo;

            var rt = btnGo.GetComponent<RectTransform>();
            _buttonRt = rt;
            rt.anchorMin = new Vector2(1f, 0f);
            rt.anchorMax = new Vector2(1f, 0f);
            rt.pivot = new Vector2(1f, 0f);
            rt.anchoredPosition = new Vector2(-22f, 148f);
            rt.sizeDelta = new Vector2(88f, 88f); // Mobile thumb-friendly 48dp+ target
            canvasMgr.Mount(UiLayer.Hud, rt, subPriority: 35, insideSafeArea: true);

            _baseScale = rt.localScale;

            _bgImage = btnGo.AddComponent<Image>();
            _bgImage.sprite = GetOrCreateCircleSprite();
            _bgImage.type = Image.Type.Simple;
            _bgImage.color = new Color(0.10f, 0.12f, 0.16f, 0.88f);

            var borderGo = new GameObject("Border", typeof(RectTransform));
            borderGo.transform.SetParent(btnGo.transform, false);
            var borderRt = borderGo.GetComponent<RectTransform>();
            borderRt.anchorMin = Vector2.zero;
            borderRt.anchorMax = Vector2.one;
            borderRt.sizeDelta = Vector2.zero;
            _borderImage = borderGo.AddComponent<Image>();
            _borderImage.sprite = GetOrCreateRingSprite();
            _borderImage.type = Image.Type.Simple;
            _borderImage.color = new Color(1f, 0.5f, 0.2f, 0.9f);
            _borderImage.raycastTarget = false;

            // Dedicated Sprite Icon (top-center)
            var iconGo = new GameObject("StanceIcon", typeof(RectTransform));
            iconGo.transform.SetParent(btnGo.transform, false);
            var iconRt = iconGo.GetComponent<RectTransform>();
            iconRt.anchorMin = new Vector2(0.5f, 1f);
            iconRt.anchorMax = new Vector2(0.5f, 1f);
            iconRt.pivot = new Vector2(0.5f, 1f);
            iconRt.anchoredPosition = new Vector2(0f, -10f);
            iconRt.sizeDelta = new Vector2(28f, 28f);
            _stanceIcon = iconGo.AddComponent<Image>();
            _stanceIcon.preserveAspect = true;
            _stanceIcon.raycastTarget = false;

            _modeLabel = UiTextFactory.Create(
                btnGo.transform, "Label", "돌격", 17f, TextAlignmentOptions.Center,
                new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, -6f), new Vector2(0f, 24f),
                Color.white, FontStyles.Bold, withOutline: true);

            _hotkeyLabel = UiTextFactory.Create(
                btnGo.transform, "HotkeyLabel", "[T] 호위", 11f, TextAlignmentOptions.Center,
                new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 10f), new Vector2(0f, 18f),
                new Color(0.82f, 0.88f, 0.96f, 0.88f), FontStyles.Normal, withOutline: false);

            _button = btnGo.AddComponent<Button>();
            _button.targetGraphic = _bgImage;
            _button.onClick.AddListener(OnButtonClicked);
        }

        private void Update()
        {
            bool hasCompanions = _companionManager != null && _companionManager.HasAnyCompanionActive;
            if (_buttonRoot != null && _buttonRoot.activeSelf != hasCompanions)
            {
                _buttonRoot.SetActive(hasCompanions);
            }

            if (!hasCompanions) return;

            if (!Utils.TimeScaleManager.IsPaused)
            {
                var kb = UnityEngine.InputSystem.Keyboard.current;
                if (kb != null && kb.tKey.wasPressedThisFrame)
                {
                    OnButtonClicked();
                }
            }

            if (_punchTimer > 0f && _buttonRt != null)
            {
                _punchTimer -= Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(1f - (_punchTimer / 0.16f));
                float s = (t < 0.5f)
                    ? Mathf.Lerp(1.0f, 0.84f, t * 2f)
                    : Mathf.Lerp(0.84f, 1.0f, (t - 0.5f) * 2f);
                _buttonRt.localScale = _baseScale * s;
            }
        }

        private void OnButtonClicked()
        {
            _punchTimer = 0.16f;
            var nextMode = (_currentMode == CompanionTacticsMode.Assault)
                ? CompanionTacticsMode.DefendCore
                : CompanionTacticsMode.Assault;
            SetTacticsMode(nextMode);
            _eventBus?.Publish(new PlaySoundEvent(SoundEffectType.GemCollect, 0.8f));
        }

        public void SetTacticsMode(CompanionTacticsMode mode)
        {
            _currentMode = mode;
            _companionManager?.SetTacticsModeForAll(mode);
            UpdateVisuals(immediate: false);
        }

        private void OnTacticsChanged(CompanionTacticsChangedEvent evt)
        {
            if (_currentMode != evt.NewMode)
            {
                _currentMode = evt.NewMode;
                UpdateVisuals(immediate: false);
            }
        }

        private void UpdateVisuals(bool immediate)
        {
            if (_modeLabel == null || _borderImage == null) return;

            string hint = InputDevicePromptHelper.TacticsHint;
            if (_currentMode == CompanionTacticsMode.Assault)
            {
                if (_stanceIcon != null) _stanceIcon.sprite = UiIconProvider.GetIcon(UiIconRichText.Sword);
                _modeLabel.text = "돌격";
                _modeLabel.color = new Color(1.0f, 0.75f, 0.45f);
                _borderImage.color = new Color(1.0f, 0.45f, 0.15f, 0.95f);
                _bgImage.color = new Color(0.18f, 0.08f, 0.05f, 0.90f);
                _hotkeyLabel.text = $"{hint} 호위";
            }
            else
            {
                if (_stanceIcon != null) _stanceIcon.sprite = UiIconProvider.GetIcon(UiIconRichText.Shield);
                _modeLabel.text = "수호";
                _modeLabel.color = new Color(0.45f, 0.95f, 1.0f);
                _borderImage.color = new Color(0.20f, 0.80f, 1.0f, 0.95f);
                _bgImage.color = new Color(0.04f, 0.12f, 0.20f, 0.90f);
                _hotkeyLabel.text = $"{hint} 방어";
            }
        }

        private static Sprite GetOrCreateCircleSprite()
        {
            if (_circleSprite != null) return _circleSprite;
            const int size = 64;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            var colors = new Color32[size * size];
            float center = size * 0.5f;
            float radius = center - 1.5f;
            float innerRadius = radius - 3.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dist = Mathf.Sqrt((x - center) * (x - center) + (y - center) * (y - center));
                    int idx = y * size + x;
                    if (dist > radius) colors[idx] = new Color32(0, 0, 0, 0);
                    else if (dist >= innerRadius) colors[idx] = new Color32(255, 255, 255, 255);
                    else colors[idx] = new Color32(230, 230, 230, 240);
                }
            }
            tex.SetPixels32(colors);
            tex.Apply(false, true);
            _circleSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 64);
            return _circleSprite;
        }

        private static Sprite GetOrCreateRingSprite()
        {
            if (_ringSprite != null) return _ringSprite;
            const int size = 64;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            var colors = new Color32[size * size];
            float center = size * 0.5f;
            float radius = center - 1.5f;
            float innerRadius = radius - 4.0f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dist = Mathf.Sqrt((x - center) * (x - center) + (y - center) * (y - center));
                    int idx = y * size + x;
                    colors[idx] = (dist <= radius && dist >= innerRadius)
                        ? new Color32(255, 255, 255, 255)
                        : new Color32(0, 0, 0, 0);
                }
            }
            tex.SetPixels32(colors);
            tex.Apply(false, true);
            _ringSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 64);
            return _ringSprite;
        }
    }
}
