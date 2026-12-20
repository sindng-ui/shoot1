using System;
using UnityEngine;
using HappyShoot.Domain.UI;

namespace HappyShoot.View.UI.Core
{
    /// <summary>
    /// Zero-GC RectTransform fitter that respects Screen.safeArea across all notched/punch-hole mobile devices.
    /// Supports an Editor/Dev Notch Simulator preset for instant PC verification without mobile builds.
    /// No Blur, zero per-frame allocations.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public class SafeAreaFitter : MonoBehaviour
    {
        private static SafeAreaSimPreset _simulatedPreset = SafeAreaSimPreset.None;

        public static SafeAreaSimPreset SimulatedPreset
        {
            get => _simulatedPreset;
            set
            {
                if (_simulatedPreset == value) return;
                _simulatedPreset = value;
                OnSimulatedPresetChanged?.Invoke();
            }
        }

        public static event Action OnSimulatedPresetChanged;

        private RectTransform _rectTransform;
        private Rect _lastSafeArea = new Rect(-1f, -1f, -1f, -1f);
        private int _lastWidth = -1;
        private int _lastHeight = -1;
        private SafeAreaSimPreset _lastPreset = (SafeAreaSimPreset)(-1);

        private void Awake()
        {
            _rectTransform = GetComponent<RectTransform>();
            ApplyIfChanged(force: true);
        }

        private void OnEnable()
        {
            OnSimulatedPresetChanged += HandlePresetChanged;
            ApplyIfChanged(force: true);
        }

        private void OnDisable()
        {
            OnSimulatedPresetChanged -= HandlePresetChanged;
        }

        private void Update()
        {
            ApplyIfChanged(force: false);
        }

        private void HandlePresetChanged()
        {
            ApplyIfChanged(force: true);
        }

        public void ApplyIfChanged(bool force)
        {
            if (_rectTransform == null) _rectTransform = GetComponent<RectTransform>();
            if (_rectTransform == null) return;

            int w = Screen.width;
            int h = Screen.height;
            Rect currentSafe = GetEffectiveSafeArea(w, h, _simulatedPreset);

            if (!force
                && currentSafe == _lastSafeArea
                && w == _lastWidth
                && h == _lastHeight
                && _simulatedPreset == _lastPreset)
            {
                return;
            }

            _lastSafeArea = currentSafe;
            _lastWidth = w;
            _lastHeight = h;
            _lastPreset = _simulatedPreset;

            var anchors = SafeAreaCalculator.ComputeNormalizedAnchors(
                currentSafe.x, currentSafe.y, currentSafe.width, currentSafe.height, w, h);

            _rectTransform.anchorMin = new Vector2(anchors.MinX, anchors.MinY);
            _rectTransform.anchorMax = new Vector2(anchors.MaxX, anchors.MaxY);
            _rectTransform.offsetMin = Vector2.zero;
            _rectTransform.offsetMax = Vector2.zero;
        }

        public static Rect GetEffectiveSafeArea(int screenWidth, int screenHeight, SafeAreaSimPreset preset)
        {
            if (preset != SafeAreaSimPreset.None)
            {
                var sim = SafeAreaCalculator.ComputeSimulatedRect(screenWidth, screenHeight, preset);
                return new Rect(sim.X, sim.Y, sim.Width, sim.Height);
            }
            return Screen.safeArea;
        }

        public static RectTransform CreateSafeAreaChild(Transform parent, string name = "SafeAreaRoot")
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            go.AddComponent<SafeAreaFitter>();
            return rt;
        }

        public static string GetPresetDisplayName(SafeAreaSimPreset preset)
        {
            switch (preset)
            {
                case SafeAreaSimPreset.NotchLandscape: return "iPhone 노치";
                case SafeAreaSimPreset.PunchHoleLandscape: return "갤럭시 펀치홀";
                default: return "꺼짐 (실제 기기)";
            }
        }
    }
}
