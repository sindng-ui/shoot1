using UnityEngine;
using HappyShoot.Domain.Combat;
using HappyShoot.Domain.Settings;

namespace HappyShoot.View.Utils
{
    public enum HitStopTier
    {
        Light = 0,
        Heavy = 1,
        Dramatic = 2
    }

    /// <summary>
    /// Tiered Zero-GC Hit-Stop (Micro-freeze) and Finishing-Blow Slow Motion coordinator.
    /// Priority rules: higher hit-stop tiers immediately override active lower tiers;
    /// Slow Motion runs cleanly beneath Hit-Stop and eases back smoothly to 1.0x.
    /// Respects GameSettings.HitStopEnabled and GameJuiceRuntime.ActiveConfig.
    /// </summary>
    public class HitStopManager : MonoBehaviour
    {
        public static HitStopManager Instance { get; private set; }

        private float _remainingHitStopTime = 0f;
        private bool _isHitStopping = false;
        private HitStopTier _activeTier = HitStopTier.Light;

        private bool _isSlowMoActive = false;
        private float _slowMoElapsed = 0f;
        private float _slowMoDuration = 0.35f;
        private float _slowMoTargetScale = 0.25f;
        private float _lastSlowMoTime = -10f;

        private float _lastLightTime = -10f;
        private float _lastHeavyTime = -10f;

        private const float LightDebounceCooldown = 0.65f;
        private const float HeavyDebounceCooldown = 0.85f;
        private const float FinisherSlowMoCooldown = 6.0f;

        public bool IsHitStopping => _isHitStopping;
        public bool IsSlowMoActive => _isSlowMoActive;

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
            CancelHitStop();
            CancelSlowMotion();
            if (Instance == this)
            {
                Instance = null;
            }
        }

        /// <summary>
        /// Triggers a tiered hit-stop respecting priority, GameJuice scaling, and per-tier debounce.
        /// </summary>
        public void TriggerTieredHitStop(HitStopTier tier, float customDuration = -1f, float customSlowScale = -1f)
        {
            if (!gameObject.activeInHierarchy) return;
            if (!GameSettings.HitStopEnabled) return;
            var juice = GameJuiceRuntime.ActiveConfig;
            if (!juice.EnableHitStop || juice.HitStopScale <= 0.01f) return;
            if (TimeScaleManager.IsPaused) return;

            float duration;
            float slowScale;

            switch (tier)
            {
                case HitStopTier.Dramatic:
                    duration = customDuration > 0f ? customDuration : 0.105f;
                    slowScale = customSlowScale > 0f ? customSlowScale : 0.02f;
                    break;
                case HitStopTier.Heavy:
                    duration = customDuration > 0f ? customDuration : 0.040f;
                    slowScale = customSlowScale > 0f ? customSlowScale : 0.22f;
                    break;
                case HitStopTier.Light:
                default:
                    duration = customDuration > 0f ? customDuration : 0.022f;
                    slowScale = customSlowScale > 0f ? customSlowScale : 0.55f;
                    break;
            }

            float intensityScale = juice.GetIntensityScaleFromSetting(GameSettings.GameJuiceIntensity);
            duration = Mathf.Clamp(duration * juice.HitStopScale * intensityScale, 0.01f, 0.45f);
            if (duration <= 0f) return;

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

            _activeTier = tier;
            _remainingHitStopTime = Mathf.Max(_isHitStopping && tier == _activeTier ? _remainingHitStopTime : 0f, duration);
            _isHitStopping = true;
            TimeScaleManager.SetHitStopScale(slowScale);
        }

        /// <summary>
        /// Triggers a cinematic Finishing-Blow Slow Motion with smooth ease-out time recovery.
        /// </summary>
        public void TriggerFinisherSlowMo(float slowScale = -1f, float duration = 0.35f, bool bypassCooldown = false)
        {
            if (!gameObject.activeInHierarchy) return;
            if (!GameSettings.HitStopEnabled) return;
            var juice = GameJuiceRuntime.ActiveConfig;
            if (!juice.EnableFinisherSlowMo) return;
            if (TimeScaleManager.IsPaused) return;

            float now = Time.unscaledTime;
            if (!bypassCooldown && (now - _lastSlowMoTime < FinisherSlowMoCooldown)) return;
            _lastSlowMoTime = now;

            float resolvedScale = slowScale > 0f ? slowScale : juice.FinisherSlowMoScale;
            _slowMoTargetScale = Mathf.Clamp(resolvedScale, 0.10f, 0.70f);
            _slowMoDuration = Mathf.Clamp(duration, 0.10f, 0.85f);
            _slowMoElapsed = 0f;
            _isSlowMoActive = true;
            TimeScaleManager.SetSlowMotionScale(_slowMoTargetScale);
        }

        public void TriggerHitStop(float duration = 0.035f, float slowScale = 0.20f)
        {
            TriggerTieredHitStop(HitStopTier.Light, duration, slowScale);
        }

        public void TriggerDramaticFreeze(float duration = 0.10f, float slowScale = 0.02f)
        {
            TriggerTieredHitStop(HitStopTier.Dramatic, duration, slowScale);
        }

        public void CancelHitStop()
        {
            _remainingHitStopTime = 0f;
            _isHitStopping = false;
            _activeTier = HitStopTier.Light;
            TimeScaleManager.ClearHitStopScale();
        }

        public void CancelSlowMotion()
        {
            _isSlowMoActive = false;
            _slowMoElapsed = 0f;
            TimeScaleManager.ClearSlowMotionScale();
        }

        private void Update()
        {
            if (!_isHitStopping && !_isSlowMoActive) return;

            if (TimeScaleManager.IsPaused)
            {
                if (_isHitStopping) CancelHitStop();
                if (_isSlowMoActive) CancelSlowMotion();
                return;
            }

            float udt = Time.unscaledDeltaTime;

            if (_isHitStopping)
            {
                _remainingHitStopTime -= udt;
                if (_remainingHitStopTime <= 0f)
                {
                    CancelHitStop();
                }
            }

            if (_isSlowMoActive && !_isHitStopping)
            {
                _slowMoElapsed += udt;
                float t = Mathf.Clamp01(_slowMoElapsed / _slowMoDuration);
                if (t >= 1f)
                {
                    CancelSlowMotion();
                }
                else if (t > 0.45f)
                {
                    float easeT = (t - 0.45f) / 0.55f;
                    float smooth = easeT * easeT * (3f - 2f * easeT);
                    TimeScaleManager.SetSlowMotionScale(Mathf.Lerp(_slowMoTargetScale, 1.0f, smooth));
                }
                else
                {
                    TimeScaleManager.SetSlowMotionScale(_slowMoTargetScale);
                }
            }
        }
    }
}
