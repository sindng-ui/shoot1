using TMPro;
using UnityEngine;
using UnityEngine.UI;
using HappyShoot.View.UI.Core;
using HappyShoot.View.Utils;

namespace HappyShoot.View.UI
{
    /// <summary>
    /// Compact 0-GC Endless Mode Wave, Difficulty Multiplier, and Personal Best badge (UiLayer.Hud, SafeArea, Zero Blur).
    /// </summary>
    public sealed class EndlessHudView : MonoBehaviour
    {
        private GameObject _root;
        private TMP_Text _labelText;
        private int _cachedWave = -1;
        private int _cachedMultTenths = -1;
        private int _cachedBestSec = -1;

        public void Initialize()
        {
            var canvasMgr = UiCanvasManager.EnsureInitialized();

            _root = new GameObject("EndlessModeHudBadge", typeof(RectTransform));
            var rt = _root.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 1f);
            rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(0f, -64f);
            rt.sizeDelta = new Vector2(460f, 44f);
            canvasMgr.Mount(UiLayer.Hud, rt, subPriority: 42, insideSafeArea: true);

            var bg = _root.AddComponent<Image>();
            bg.sprite = SpriteHelper.GetOrCreateWhiteSprite();
            bg.color = new Color(0.14f, 0.06f, 0.22f, 0.90f);
            bg.raycastTarget = false;

            var outline = _root.AddComponent<Outline>();
            outline.effectColor = new Color(0.86f, 0.42f, 1.0f, 0.88f);
            outline.effectDistance = new Vector2(2f, -2f);

            _labelText = UiTextFactory.CreateStretch(
                _root.transform, "Label", "", 16f, new Color(1.0f, 0.92f, 0.55f),
                TextAlignmentOptions.Center, FontStyles.Bold, withOutline: true);

            _root.SetActive(false);
        }

        public void Show()
        {
            _cachedWave = -1;
            if (_root != null) _root.SetActive(true);
        }

        public void Hide()
        {
            if (_root != null) _root.SetActive(false);
        }

        public void UpdateDisplay(int wave, float hpMultiplier, float bestSeconds)
        {
            if (_labelText == null) return;
            int multTenths = Mathf.RoundToInt(hpMultiplier * 10f);
            int bestSec = Mathf.FloorToInt(bestSeconds);
            if (wave == _cachedWave && multTenths == _cachedMultTenths && bestSec == _cachedBestSec)
                return;

            _cachedWave = wave;
            _cachedMultTenths = multTenths;
            _cachedBestSec = bestSec;

            int bm = bestSec / 60;
            int bs = bestSec % 60;
            _labelText.text = $"{UiIconRichText.Tag(UiIconRichText.Skull)} 무한 Wave {wave}  |  강도 x{hpMultiplier:F1}  |  {UiIconRichText.Tag(UiIconRichText.Trophy)} 최고 {bm:D2}:{bs:D2}";
        }
    }
}
