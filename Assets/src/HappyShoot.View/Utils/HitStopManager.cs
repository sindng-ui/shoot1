using UnityEngine;

namespace HappyShoot.View.Utils
{
    public enum HitStopTier
    {
        Light = 0,
        Heavy = 1,
        Dramatic = 2
    }

    /// <summary>
    /// Tiered Zero-GC Hit-Stop (Micro-freeze / Frame Pause) coordinator.
    /// Priority rules: higher tiers immediately override active lower tiers;
    /// lower tiers never interrupt an active higher tier. Respects GameSettings.HitStopEnabled.
    /// </summary>
    public class HitStopManager : MonoBehaviour
    {
        public static HitStopManager Instance { get; private set; }

        private float _remainingHitStopTime = 0f;
        private bool _isHitStopping = false;
        private HitStopTier _activeTier = HitStopTier.Light;

        private float _lastLightTime = -10f;
        private float _lastHeavyTime = -10f;

        private const float LightDebounceCooldown = 0.18f;
        private const float HeavyDebounceCooldown = 0.22f;

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
            }
            else if (Instance != this)
            {
                Destroy(gameObject);
            }
        }

        private void OnDestroy()
        {
            if (_isHitStopping)
            {
                _isHitStopping = false;
                TimeScaleManager.ClearHitStopScale();
            }
            if (Instance == this)
            {
                Instance = null;
            }
        }

        /// <summary>
        /// Triggers a tiered hit-stop respecting priority and per-tier debounce.
        /// </summary>
        public void TriggerTieredHitStop(HitStopTier tier, float customDuration = -1f, float customSlowScale = -1f)
        {
            if (!gameObject.activeInHierarchy) return;
            if (!Domain.Settings.GameSettings.HitStopEnabled) return;
            if (TimeScaleManager.IsPaused) return;

            float duration;
            float slowScale;

            switch (tier)
            {
                case HitStopTier.Dramatic:
                    duration = customDuration > 0f ? customDuration : 0.115f;
                    slowScale = customSlowScale > 0f ? customSlowScale : 0.02f;
                    break;
                case HitStopTier.Heavy:
                    duration = customDuration > 0f ? customDuration : 0.048f;
                    slowScale = customSlowScale > 0f ? customSlowScale : 0.10f;
                    break;
                case HitStopTier.Light:
                default:
                    duration = customDuration > 0f ? customDuration : 0.028f;
                    slowScale = customSlowScale > 0f ? customSlowScale : 0.22f;
                    break;
            }

            if (duration <= 0f) return;

            // Priority guard: never let a lower tier interrupt an active higher tier
            if (_isHitStopping && tier < _activeTier) return;
            if (_isHitStopping && tier == _activeTier && _remainingHitStopTime > duration) return;

            float now = Time.unscaledTime;
            if (tier == HitStopTier.Light)
            {
                if (now - _lastLightTime < LightDebounceCooldown) return;
                _lastLightTime = now;
            }
            else if (tier == HitStopTier.Heavy)
            {
                if (now - _lastHeavyTime < HeavyDebounceCooldown) return;
                _lastHeavyTime = now;
            }
            // Dramatic bypasses debounce

            _activeTier = tier;
            _remainingHitStopTime = Mathf.Max(_isHitStopping && tier == _activeTier ? _remainingHitStopTime : 0f, duration);
            _isHitStopping = true;
            TimeScaleManager.SetHitStopScale(slowScale);
        }

        /// <summary>
        /// Backward-compatible Light hit-stop entry point.
        /// </summary>
        public void TriggerHitStop(float duration = 0.035f, float slowScale = 0.20f)
        {
            TriggerTieredHitStop(HitStopTier.Light, duration, slowScale);
        }

        /// <summary>
        /// Backward-compatible Dramatic hit-stop entry point (Vacuum Orb, Boss Kill, Supernova).
        /// </summary>
        public void TriggerDramaticFreeze(float duration = 0.10f, float slowScale = 0.02f)
        {
            TriggerTieredHitStop(HitStopTier.Dramatic, duration, slowScale);
        }

        /// <summary>
        /// Immediately cancels any active hit-stop and restores timescale via TimeScaleManager.
        /// </summary>
        public void CancelHitStop()
        {
            _remainingHitStopTime = 0f;
            _isHitStopping = false;
            _activeTier = HitStopTier.Light;
            TimeScaleManager.ClearHitStopScale();
        }

        private void Update()
        {
            if (!_isHitStopping) return;

            if (TimeScaleManager.IsPaused)
            {
                CancelHitStop();
                return;
            }

            _remainingHitStopTime -= Time.unscaledDeltaTime;
            if (_remainingHitStopTime <= 0f)
            {
                CancelHitStop();
            }
        }
    }
}
