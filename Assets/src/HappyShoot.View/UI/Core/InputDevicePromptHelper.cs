using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace HappyShoot.View.UI.Core
{
    /// <summary>
    /// Zero-GC input prompt tracker that dynamically switches button hints between
    /// PC (Keyboard/Mouse) and Mobile (Touch) based on the player's latest input device.
    /// </summary>
    public static class InputDevicePromptHelper
    {
        private static bool _isTouchMode = Application.isMobilePlatform;
        private static bool _initialized;

        public static bool IsTouchMode
        {
            get
            {
                if (!_initialized)
                {
                    _initialized = true;
                    _isTouchMode = Application.isMobilePlatform;
                }
                return _isTouchMode;
            }
        }

        public static event Action<bool> OnTouchModeChanged;

        public static string MoveHint => IsTouchMode ? "화면 좌측 드래그" : "WASD / 방향키";
        public static string DashHint => IsTouchMode ? "[우측 탭]" : "[Space]";
        public static string DashSlotShortLabel => IsTouchMode ? "탭" : "Space";
        public static string SwitchHint => IsTouchMode ? "[초상화 탭]" : "[1/2/3 / Tab]";
        public static string TacticsHint => IsTouchMode ? "터치" : "[T]";
        public static string RerollHint => IsTouchMode ? "[터치]" : "[R]";
        public static string ConfirmHint => IsTouchMode ? "[ 터치하여 확인 ]" : "[ 스페이스 / 클릭 ] 확인";

        /// <summary>
        /// Polled once per frame by UiCanvasManager (0-GC).
        /// </summary>
        public static void Poll()
        {
            if (!_initialized)
            {
                _initialized = true;
                _isTouchMode = Application.isMobilePlatform;
            }

            var ts = Touchscreen.current;
            if (ts != null && ts.primaryTouch.press.wasPressedThisFrame)
            {
                SetTouchMode(true);
                return;
            }

            var kb = Keyboard.current;
            if (kb != null && kb.anyKey.wasPressedThisFrame)
            {
                SetTouchMode(false);
                return;
            }

            var mouse = Mouse.current;
            if (mouse != null && (mouse.leftButton.wasPressedThisFrame || mouse.rightButton.wasPressedThisFrame))
            {
                SetTouchMode(false);
            }
        }

        public static void SetTouchMode(bool isTouch)
        {
            if (_isTouchMode == isTouch) return;
            _isTouchMode = isTouch;
            OnTouchModeChanged?.Invoke(_isTouchMode);
        }
    }
}
