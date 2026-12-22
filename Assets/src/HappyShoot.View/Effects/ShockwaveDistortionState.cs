using UnityEngine;
using HappyShoot.Domain.Combat;
using HappyShoot.Domain.Settings;

namespace HappyShoot.View.Effects
{
    /// <summary>
    /// Zero-GC static ring buffer holding up to 4 concurrent screen-space shockwave distortion ripples.
    /// When ActiveCount == 0, ShockwaveDistortionRendererFeature skips its URP RenderGraph pass completely (0.00ms idle cost).
    /// </summary>
    public static class ShockwaveDistortionState
    {
        public const int MaxWaves = 4;

        private struct WaveSlot
        {
            public bool Active;
            public Vector3 WorldPosition;
            public float StartRadius;
            public float MaxRadius;
            public float Elapsed;
            public float Duration;
            public float BaseStrength;
            public float Thickness;
            public float EdgeHighlight;
        }

        private static readonly WaveSlot[] _slots = new WaveSlot[MaxWaves];
        private static int _nextRecycleIndex;

        public static readonly Vector4[] WaveData = new Vector4[MaxWaves];
        public static readonly Vector4[] WaveStyle = new Vector4[MaxWaves];
        public static int ActiveCount { get; private set; }

        public static void Trigger(
            Vector3 worldPosition,
            float maxRadius = 0.28f,
            float duration = 0.28f,
            float strength = 0.032f,
            float thickness = 0.055f,
            float edgeHighlight = 0.55f)
        {
            if (!GameSettings.ShockwaveEnabled) return;
            var cfg = GameJuiceRuntime.ActiveConfig;
            if (!cfg.EnableShockwave || cfg.ShockwaveStrength <= 0.01f) return;

            float intensityScale = cfg.GetIntensityScaleFromSetting(GameSettings.GameJuiceIntensity);
            float scaledStrength = Mathf.Clamp(strength * cfg.ShockwaveStrength * intensityScale, 0.004f, 0.095f);

            int slotIdx = -1;
            for (int i = 0; i < MaxWaves; i++)
            {
                if (!_slots[i].Active)
                {
                    slotIdx = i;
                    break;
                }
            }

            if (slotIdx < 0)
            {
                slotIdx = _nextRecycleIndex % MaxWaves;
                _nextRecycleIndex++;
            }

            _slots[slotIdx] = new WaveSlot
            {
                Active = true,
                WorldPosition = worldPosition,
                StartRadius = 0.02f,
                MaxRadius = Mathf.Clamp(maxRadius, 0.08f, 0.90f),
                Elapsed = 0f,
                Duration = Mathf.Clamp(duration, 0.10f, 1.0f),
                BaseStrength = scaledStrength,
                Thickness = Mathf.Clamp(thickness, 0.02f, 0.16f),
                EdgeHighlight = Mathf.Clamp01(edgeHighlight)
            };
        }

        public static void Tick(float unscaledDeltaTime, Camera cam)
        {
            if (cam == null || !GameSettings.ShockwaveEnabled || !GameJuiceRuntime.ActiveConfig.EnableShockwave)
            {
                ActiveCount = 0;
                return;
            }

            float aspect = cam.aspect > 0.1f ? cam.aspect : (16f / 9f);
            int packedCount = 0;

            for (int i = 0; i < MaxWaves; i++)
            {
                if (!_slots[i].Active) continue;

                _slots[i].Elapsed += unscaledDeltaTime;
                if (_slots[i].Elapsed >= _slots[i].Duration)
                {
                    _slots[i].Active = false;
                    continue;
                }

                float t = Mathf.Clamp01(_slots[i].Elapsed / _slots[i].Duration);
                // Fast initial expansion (ease-out quad) and smooth quadratic dissipation
                float easeOut = 1f - (1f - t) * (1f - t);
                float currentRadius = Mathf.Lerp(_slots[i].StartRadius, _slots[i].MaxRadius, easeOut);
                float fade = (1f - t) * (1f - t);
                float currentStrength = _slots[i].BaseStrength * fade;
                float currentHighlight = _slots[i].EdgeHighlight * fade;

                Vector3 vp = cam.WorldToViewportPoint(_slots[i].WorldPosition);
                if (vp.z < 0f) continue;

                WaveData[packedCount] = new Vector4(vp.x, vp.y, currentRadius, currentStrength);
                WaveStyle[packedCount] = new Vector4(_slots[i].Thickness, aspect, currentHighlight, 0f);
                packedCount++;
            }

            ActiveCount = packedCount;
        }

        public static void Clear()
        {
            for (int i = 0; i < MaxWaves; i++)
            {
                _slots[i].Active = false;
                WaveData[i] = Vector4.zero;
                WaveStyle[i] = Vector4.zero;
            }
            ActiveCount = 0;
            _nextRecycleIndex = 0;
        }
    }
}
