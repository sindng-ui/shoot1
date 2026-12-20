using UnityEngine;
using UnityEngine.UI;
using HappyShoot.View.Utils;

namespace HappyShoot.View.Bastion
{
    /// <summary>
    /// World-space floating health bar positioned above the Arcane Core crystal.
    /// Displays current/max health, animated damage catch-up bar, and low HP flashing.
    /// Strictly modular and under 250 lines.
    /// </summary>
    public class ArcaneCoreHealthBarView : MonoBehaviour
    {
        private Slider _mainSlider;
        private Image _fillImage;
        private Image _catchUpFillImage;
        private Image _energyFillImage;
        private Text _hpText;
        private Text _supernovaText;

        private float _targetFill = 1.0f;
        private float _currentCatchUpFill = 1.0f;
        private float _energyFill = 0.0f;
        private float _maxHp = 2500f;
        private float _currentHp = 2500f;

        public void Initialize(Transform coreTransform, float maxHealth)
        {
            _maxHp = maxHealth;
            _currentHp = maxHealth;

            BuildWorldCanvas(coreTransform);
            UpdateHealth(maxHealth, maxHealth);
        }

        private void BuildWorldCanvas(Transform parent)
        {
            var canvasGo = new GameObject("CoreHealthCanvas");
            canvasGo.transform.SetParent(parent, false);
            canvasGo.transform.localPosition = new Vector3(0f, 1.85f, 0f);

            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.sortingOrder = 30;

            var rt = canvasGo.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(220f, 32f);
            rt.localScale = Vector3.one * 0.01f; // 2.2m x 0.32m world size

            // 1. Background Frame
            var bgGo = new GameObject("Bg");
            bgGo.transform.SetParent(canvasGo.transform, false);
            var bgRt = bgGo.AddComponent<RectTransform>();
            bgRt.anchorMin = Vector2.zero;
            bgRt.anchorMax = Vector2.one;
            bgRt.sizeDelta = Vector2.zero;

            var bgImg = bgGo.AddComponent<Image>();
            bgImg.sprite = SpriteHelper.GetOrCreateWhiteSprite();
            bgImg.color = new Color(0.08f, 0.04f, 0.16f, 0.88f);

            var outline = bgGo.AddComponent<Outline>();
            outline.effectColor = new Color(0.5f, 0.2f, 0.9f, 0.85f);
            outline.effectDistance = new Vector2(1.5f, -1.5f);

            // 2. Catch-up Delay Fill (Yellow-White)
            var catchUpGo = new GameObject("CatchUpFill");
            catchUpGo.transform.SetParent(bgGo.transform, false);
            var catchUpRt = catchUpGo.AddComponent<RectTransform>();
            catchUpRt.anchorMin = Vector2.zero;
            catchUpRt.anchorMax = new Vector2(1f, 1f);
            catchUpRt.sizeDelta = Vector2.zero;

            _catchUpFillImage = catchUpGo.AddComponent<Image>();
            _catchUpFillImage.sprite = SpriteHelper.GetOrCreateWhiteSprite();
            _catchUpFillImage.color = new Color(1.0f, 0.85f, 0.3f, 0.9f);

            // 3. Main Health Fill (Cyan to Red)
            var fillGo = new GameObject("MainFill");
            fillGo.transform.SetParent(bgGo.transform, false);
            var fillRt = fillGo.AddComponent<RectTransform>();
            fillRt.anchorMin = Vector2.zero;
            fillRt.anchorMax = new Vector2(1f, 1f);
            fillRt.sizeDelta = Vector2.zero;

            _fillImage = fillGo.AddComponent<Image>();
            _fillImage.sprite = SpriteHelper.GetOrCreateWhiteSprite();
            _fillImage.color = new Color(0.15f, 0.85f, 1.0f, 0.95f); // Arcane Cyan

            // 4. HP Text
            var textGo = new GameObject("HpText");
            textGo.transform.SetParent(bgGo.transform, false);
            var textRt = textGo.AddComponent<RectTransform>();
            textRt.anchorMin = Vector2.zero;
            textRt.anchorMax = Vector2.one;
            textRt.sizeDelta = Vector2.zero;

            _hpText = textGo.AddComponent<Text>();
            _hpText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            _hpText.fontSize = 14;
            _hpText.alignment = TextAnchor.MiddleCenter;
            _hpText.color = Color.white;
            _hpText.text = $"💎 {_currentHp:N0} / {_maxHp:N0}";

            var textOutline = textGo.AddComponent<Outline>();
            textOutline.effectColor = Color.black;
            textOutline.effectDistance = new Vector2(1f, -1f);

            // 5. Supernova Energy Gauge Bar (Bottom of HP bar)
            var energyBarGo = new GameObject("EnergyBarBg");
            energyBarGo.transform.SetParent(canvasGo.transform, false);
            var energyBarRt = energyBarGo.AddComponent<RectTransform>();
            energyBarRt.anchoredPosition = new Vector2(0f, -22f);
            energyBarRt.sizeDelta = new Vector2(220f, 10f);

            var energyBgImg = energyBarGo.AddComponent<Image>();
            energyBgImg.sprite = SpriteHelper.GetOrCreateWhiteSprite();
            energyBgImg.color = new Color(0.05f, 0.02f, 0.12f, 0.90f);

            var energyFillGo = new GameObject("EnergyFill");
            energyFillGo.transform.SetParent(energyBarGo.transform, false);
            var energyFillRt = energyFillGo.AddComponent<RectTransform>();
            energyFillRt.anchorMin = Vector2.zero;
            energyFillRt.anchorMax = new Vector2(0f, 1f);
            energyFillRt.sizeDelta = Vector2.zero;

            _energyFillImage = energyFillGo.AddComponent<Image>();
            _energyFillImage.sprite = SpriteHelper.GetOrCreateWhiteSprite();
            _energyFillImage.color = new Color(1.0f, 0.82f, 0.2f, 0.95f);

            // 6. Supernova Ready Alert Text
            var snTextGo = new GameObject("SupernovaText");
            snTextGo.transform.SetParent(energyBarGo.transform, false);
            var snTextRt = snTextGo.AddComponent<RectTransform>();
            snTextRt.anchorMin = Vector2.zero;
            snTextRt.anchorMax = Vector2.one;
            snTextRt.sizeDelta = Vector2.zero;

            _supernovaText = snTextGo.AddComponent<Text>();
            _supernovaText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            _supernovaText.fontSize = 11;
            _supernovaText.alignment = TextAnchor.MiddleCenter;
            _supernovaText.color = Color.white;
            _supernovaText.text = "⚡ ARCANE CHARGING 0%";
        }

        public void UpdateHealth(float currentHp, float maxHp)
        {
            _currentHp = Mathf.Max(0f, currentHp);
            _maxHp = Mathf.Max(1f, maxHp);
            _targetFill = Mathf.Clamp01(_currentHp / _maxHp);

            if (_hpText != null)
            {
                int pct = Mathf.RoundToInt(_targetFill * 100f);
                _hpText.text = $"💎 {_currentHp:N0} / {_maxHp:N0} ({pct}%)";
            }

            if (_fillImage != null)
            {
                _fillImage.rectTransform.anchorMax = new Vector2(_targetFill, 1f);

                // Color tint based on remaining health
                if (_targetFill > 0.5f)
                {
                    _fillImage.color = Color.Lerp(new Color(0.2f, 0.9f, 0.5f), new Color(0.15f, 0.85f, 1.0f), (_targetFill - 0.5f) * 2f);
                }
                else if (_targetFill > 0.25f)
                {
                    _fillImage.color = Color.Lerp(new Color(1.0f, 0.6f, 0.1f), new Color(0.2f, 0.9f, 0.5f), (_targetFill - 0.25f) * 4f);
                }
                else
                {
                    _fillImage.color = new Color(1.0f, 0.2f, 0.2f); // Critical Red
                }
            }
        }

        public void UpdateEnergy(float currentEnergy, float maxEnergy)
        {
            _energyFill = Mathf.Clamp01(currentEnergy / Mathf.Max(0.001f, maxEnergy));
            if (_energyFillImage != null)
            {
                _energyFillImage.rectTransform.anchorMax = new Vector2(_energyFill, 1f);
            }

            if (_supernovaText != null)
            {
                if (_energyFill >= 1.0f)
                {
                    _supernovaText.text = "💥 SUPERNOVA READY! (100%)";
                    _supernovaText.color = Color.yellow;
                }
                else
                {
                    int pct = Mathf.RoundToInt(_energyFill * 100f);
                    _supernovaText.text = $"⚡ ARCANE CHARGING ({pct}%)";
                    _supernovaText.color = new Color(0.85f, 0.9f, 1f, 0.85f);
                }
            }
        }

        private void Update()
        {
            // Smooth catch-up delay animation
            if (_currentCatchUpFill > _targetFill)
            {
                _currentCatchUpFill = Mathf.MoveTowards(_currentCatchUpFill, _targetFill, Time.deltaTime * 0.45f);
                if (_catchUpFillImage != null)
                {
                    _catchUpFillImage.rectTransform.anchorMax = new Vector2(_currentCatchUpFill, 1f);
                }
            }
            else if (_currentCatchUpFill < _targetFill)
            {
                _currentCatchUpFill = _targetFill;
                if (_catchUpFillImage != null)
                {
                    _catchUpFillImage.rectTransform.anchorMax = new Vector2(_currentCatchUpFill, 1f);
                }
            }

            // Low health alert pulse
            if (_targetFill <= 0.25f && _fillImage != null)
            {
                float flash = Mathf.PingPong(Time.time * 4f, 1f);
                _fillImage.color = Color.Lerp(new Color(1.0f, 0.2f, 0.2f), new Color(1.0f, 0.7f, 0.7f), flash);
            }
        }
    }
}
