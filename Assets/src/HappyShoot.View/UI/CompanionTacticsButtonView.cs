using UnityEngine;
using UnityEngine.UI;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Events;
using HappyShoot.View.Companion;

namespace HappyShoot.View.UI
{
    /// <summary>
    /// One-touch tactical stance toggle button for companions (Warrior and Ranger).
    /// Supports both mouse/touch clicks and PC 'T' hotkey.
    /// Modulates between Assault (Orange/Red) and DefendCore (Cyan/Blue) modes with punch scale juice.
    /// Strictly modular and under 250 lines.
    /// </summary>
    public class CompanionTacticsButtonView : MonoBehaviour
    {
        private GameObject _buttonRoot;
        private RectTransform _buttonRt;
        private Button _button;
        private Image _bgImage;
        private Image _borderImage;
        private Text _modeLabel;
        private Text _hotkeyLabel;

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

            BuildUi(parentCanvas);
            UpdateVisuals(immediate: true);

            _eventBus?.Subscribe<CompanionTacticsChangedEvent>(OnTacticsChanged);
        }

        private void OnDestroy()
        {
            _eventBus?.Unsubscribe<CompanionTacticsChangedEvent>(OnTacticsChanged);
        }

        private void BuildUi(Canvas canvas)
        {
            var btnGo = new GameObject("CompanionTacticsButton");
            btnGo.transform.SetParent(canvas.transform, false);
            _buttonRoot = btnGo;

            var rt = btnGo.AddComponent<RectTransform>();
            _buttonRt = rt;
            // Anchor to Bottom-Right, right above mobile dash or bottom controls
            rt.anchorMin = new Vector2(1f, 0f);
            rt.anchorMax = new Vector2(1f, 0f);
            rt.pivot = new Vector2(1f, 0f);
            rt.anchoredPosition = new Vector2(-24f, 150f);
            rt.sizeDelta = new Vector2(80f, 80f);

            _baseScale = rt.localScale;

            // 1. Background image
            _bgImage = btnGo.AddComponent<Image>();
            _bgImage.sprite = GetOrCreateCircleSprite();
            _bgImage.type = Image.Type.Simple;
            _bgImage.color = new Color(0.10f, 0.12f, 0.16f, 0.88f);

            // 2. Border glow image
            var borderGo = new GameObject("Border");
            borderGo.transform.SetParent(btnGo.transform, false);
            var borderRt = borderGo.AddComponent<RectTransform>();
            borderRt.anchorMin = Vector2.zero;
            borderRt.anchorMax = Vector2.one;
            borderRt.sizeDelta = Vector2.zero;
            _borderImage = borderGo.AddComponent<Image>();
            _borderImage.sprite = GetOrCreateRingSprite();
            _borderImage.type = Image.Type.Simple;
            _borderImage.color = new Color(1f, 0.5f, 0.2f, 0.9f);
            _borderImage.raycastTarget = false;

            // 3. Mode Title Label
            var labelGo = new GameObject("Label");
            labelGo.transform.SetParent(btnGo.transform, false);
            var labelRt = labelGo.AddComponent<RectTransform>();
            labelRt.anchorMin = Vector2.zero;
            labelRt.anchorMax = Vector2.one;
            labelRt.offsetMin = new Vector2(0f, 16f);
            labelRt.offsetMax = new Vector2(0f, -8f);

            _modeLabel = labelGo.AddComponent<Text>();
            _modeLabel.alignment = TextAnchor.MiddleCenter;
            _modeLabel.fontSize = 20;
            _modeLabel.fontStyle = FontStyle.Bold;
            _modeLabel.color = Color.white;
            var font = HappyShoot.View.Utils.FontHelper.GetSystemDefaultFont();
            if (font != null) _modeLabel.font = font;

            // 4. Hotkey / Subtitle Label
            var hotkeyGo = new GameObject("HotkeyLabel");
            hotkeyGo.transform.SetParent(btnGo.transform, false);
            var hotkeyRt = hotkeyGo.AddComponent<RectTransform>();
            hotkeyRt.anchorMin = Vector2.zero;
            hotkeyRt.anchorMax = Vector2.one;
            hotkeyRt.offsetMin = new Vector2(0f, 8f);
            hotkeyRt.offsetMax = new Vector2(0f, -48f);

            _hotkeyLabel = hotkeyGo.AddComponent<Text>();
            _hotkeyLabel.alignment = TextAnchor.MiddleCenter;
            _hotkeyLabel.fontSize = 12;
            _hotkeyLabel.fontStyle = FontStyle.Normal;
            _hotkeyLabel.color = new Color(0.8f, 0.85f, 0.95f, 0.8f);
            _hotkeyLabel.text = "[T] 전술";
            if (font != null) _hotkeyLabel.font = font;

            // 5. Button component
            _button = btnGo.AddComponent<Button>();
            _button.targetGraphic = _bgImage;
            _button.onClick.AddListener(OnButtonClicked);
        }

        private void Update()
        {
            // Auto-hide only the visible button root so this controller keeps updating when companions unlock later
            bool hasCompanions = _companionManager != null && _companionManager.HasAnyCompanionActive;
            if (_buttonRoot != null && _buttonRoot.activeSelf != hasCompanions)
            {
                _buttonRoot.SetActive(hasCompanions);
            }

            if (!hasCompanions) return;

            // PC Shortcut: 'T' key via New Input System (blocked while paused)
            if (!Utils.TimeScaleManager.IsPaused)
            {
                var kb = UnityEngine.InputSystem.Keyboard.current;
                if (kb != null && kb.tKey.wasPressedThisFrame)
                {
                    OnButtonClicked();
                }
            }

            // Punch scale animation applied to the visible button RectTransform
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

            // Toggle mode
            var nextMode = (_currentMode == CompanionTacticsMode.Assault)
                ? CompanionTacticsMode.DefendCore
                : CompanionTacticsMode.Assault;

            SetTacticsMode(nextMode);

            // Audio feedback via EventBus
            _eventBus?.Publish(new PlaySoundEvent(SoundEffectType.GemCollect, 0.8f));
        }

        public void SetTacticsMode(CompanionTacticsMode mode)
        {
            _currentMode = mode;

            // Synchronize all companions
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

            if (_currentMode == CompanionTacticsMode.Assault)
            {
                _modeLabel.text = "⚔️ 돌격";
                _modeLabel.color = new Color(1.0f, 0.75f, 0.45f);
                _borderImage.color = new Color(1.0f, 0.45f, 0.15f, 0.95f);
                _bgImage.color = new Color(0.18f, 0.08f, 0.05f, 0.90f);
                _hotkeyLabel.text = "[T] 호위";
            }
            else
            {
                _modeLabel.text = "🛡️ 수호";
                _modeLabel.color = new Color(0.45f, 0.95f, 1.0f);
                _borderImage.color = new Color(0.20f, 0.80f, 1.0f, 0.95f);
                _bgImage.color = new Color(0.04f, 0.12f, 0.20f, 0.90f);
                _hotkeyLabel.text = "[T] 방어";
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
                    float dx = x - center;
                    float dy = y - center;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    int idx = y * size + x;

                    if (dist > radius)
                    {
                        colors[idx] = new Color32(0, 0, 0, 0);
                    }
                    else if (dist >= innerRadius)
                    {
                        colors[idx] = new Color32(255, 255, 255, 255); // Outer ring border
                    }
                    else
                    {
                        colors[idx] = new Color32(230, 230, 230, 240); // Inner fill
                    }
                }
            }

            tex.SetPixels32(colors);
            tex.Apply();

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
                    float dx = x - center;
                    float dy = y - center;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    int idx = y * size + x;

                    if (dist <= radius && dist >= innerRadius)
                    {
                        colors[idx] = new Color32(255, 255, 255, 255);
                    }
                    else
                    {
                        colors[idx] = new Color32(0, 0, 0, 0);
                    }
                }
            }

            tex.SetPixels32(colors);
            tex.Apply();

            _ringSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 64);
            return _ringSprite;
        }
    }
}
