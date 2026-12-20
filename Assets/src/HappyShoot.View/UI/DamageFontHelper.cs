using TMPro;
using UnityEngine;
using HappyShoot.View.Utils;

namespace HappyShoot.View.UI
{
    /// <summary>
    /// Provides bundled high-impact ExtraBold SDF font assets for floating damage numbers.
    /// Zero OS-font dependency across Windows, Android, and iOS.
    /// </summary>
    public static class DamageFontHelper
    {
        private const string BundledExtraBoldPath = "Fonts/Pretendard-ExtraBold";
        private static Font _damageFont;

        public static TMP_FontAsset GetDamageTmpFont()
        {
            return FontHelper.GetDamageTmpFont();
        }

        public static Font GetDamageFont()
        {
            if (_damageFont != null) return _damageFont;
            _damageFont = Resources.Load<Font>(BundledExtraBoldPath) ?? FontHelper.GetKoreanFont();
            return _damageFont;
        }
    }
}
