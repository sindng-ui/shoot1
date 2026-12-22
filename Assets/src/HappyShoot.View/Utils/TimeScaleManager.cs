using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HappyShoot.View.Utils
{
    /// <summary>
    /// Centralized pause reason stack and timescale coordinator.
    /// Prevents overlapping popups, menus, hit-stop, and dev speed toggles from fighting over Time.timeScale.
    /// </summary>
    public static class TimeScaleManager
    {
        private static readonly HashSet<string> _pauseReasons = new HashSet<string>();
        private static float _baseTimeScale = 1.0f;
        private static bool _isHitStopActive = false;
        private static float _hitStopScale = 1.0f;
        private static bool _isSlowMoActive = false;
        private static float _slowMoScale = 1.0f;
        private static bool _sceneHookRegistered = false;

        public static bool IsPaused => _pauseReasons.Count > 0;
        public static int PauseCount => _pauseReasons.Count;
        public static float BaseTimeScale => _baseTimeScale;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void RegisterSceneResetHook()
        {
            if (_sceneHookRegistered) return;
            _sceneHookRegistered = true;
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            ResetAll();
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            ResetAll();
        }

        public static bool HasPauseReason(string reason)
        {
            return !string.IsNullOrEmpty(reason) && _pauseReasons.Contains(reason);
        }

        public static void PushPause(string reason)
        {
            if (string.IsNullOrEmpty(reason)) reason = "default";
            _pauseReasons.Add(reason);
            Apply();
        }

        public static void PopPause(string reason)
        {
            if (string.IsNullOrEmpty(reason)) reason = "default";
            _pauseReasons.Remove(reason);
            Apply();
        }

        public static void SetBaseTimeScale(float scale)
        {
            _baseTimeScale = Mathf.Clamp(scale, 0.1f, 8.0f);
            Apply();
        }

        public static void SetHitStopScale(float slowScale)
        {
            if (IsPaused) return;
            _isHitStopActive = true;
            _hitStopScale = Mathf.Clamp(slowScale, 0.01f, 1.0f);
            Apply();
        }

        public static void ClearHitStopScale()
        {
            if (!_isHitStopActive) return;
            _isHitStopActive = false;
            _hitStopScale = 1.0f;
            Apply();
        }

        public static void SetSlowMotionScale(float slowScale)
        {
            if (IsPaused) return;
            _isSlowMoActive = true;
            _slowMoScale = Mathf.Clamp(slowScale, 0.08f, 1.0f);
            Apply();
        }

        public static void ClearSlowMotionScale()
        {
            if (!_isSlowMoActive) return;
            _isSlowMoActive = false;
            _slowMoScale = 1.0f;
            Apply();
        }

        public static void ResetAll()
        {
            _pauseReasons.Clear();
            _baseTimeScale = 1.0f;
            _isHitStopActive = false;
            _hitStopScale = 1.0f;
            _isSlowMoActive = false;
            _slowMoScale = 1.0f;
            Time.timeScale = 1.0f;
        }

        private static void Apply()
        {
            if (_pauseReasons.Count > 0)
            {
                Time.timeScale = 0f;
            }
            else if (_isHitStopActive)
            {
                Time.timeScale = _hitStopScale;
            }
            else if (_isSlowMoActive)
            {
                Time.timeScale = _slowMoScale;
            }
            else
            {
                Time.timeScale = _baseTimeScale;
            }
        }
    }
}
