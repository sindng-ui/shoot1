using TMPro;
using UnityEngine;

namespace HappyShoot.View.Utils
{
    /// <summary>
    /// Centralized bundled font & TextMeshPro SDF asset loader.
    /// Eliminates OS-font dependencies (Malgun Gothic / Impact) for consistent PC & Mobile rendering.
    /// </summary>
    public static class FontHelper
    {
        private const string BundledKoreanTtfPath = "Fonts/Pretendard-Bold";
        private const string KoreanSdfAssetPath = "Fonts/HappyShootKR_SDF";
        private const string KoreanSdfOutlineMatPath = "Fonts/HappyShootKR_SDF_Outline";
        private const string DamageSdfAssetPath = "Fonts/HappyShootDamage_SDF";
        private const string IconSpriteAssetPath = "Fonts/HappyShootIcons_SpriteAsset";

        private static Font _koreanFont;
        private static TMP_FontAsset _koreanTmpFont;
        private static Material _koreanOutlineMaterial;
        private static TMP_FontAsset _damageTmpFont;
        private static TMP_SpriteAsset _uiIconSpriteAsset;

        public static TMP_FontAsset GetKoreanTmpFont()
        {
            if (_koreanTmpFont != null) return _koreanTmpFont;

            _koreanTmpFont = Resources.Load<TMP_FontAsset>(KoreanSdfAssetPath);
            if (_koreanTmpFont == null)
            {
                _koreanTmpFont = TMP_Settings.defaultFontAsset;
            }
            return _koreanTmpFont;
        }

        public static Material GetKoreanTmpOutlineMaterial()
        {
            if (_koreanOutlineMaterial != null) return _koreanOutlineMaterial;

            _koreanOutlineMaterial = Resources.Load<Material>(KoreanSdfOutlineMatPath);
            if (_koreanOutlineMaterial == null)
            {
                var font = GetKoreanTmpFont();
                if (font != null) _koreanOutlineMaterial = font.material;
            }
            return _koreanOutlineMaterial;
        }

        public static TMP_FontAsset GetDamageTmpFont()
        {
            if (_damageTmpFont != null) return _damageTmpFont;

            _damageTmpFont = Resources.Load<TMP_FontAsset>(DamageSdfAssetPath);
            if (_damageTmpFont == null)
            {
                _damageTmpFont = GetKoreanTmpFont();
            }
            return _damageTmpFont;
        }

        public static TMP_SpriteAsset GetUiIconSpriteAsset()
        {
            if (_uiIconSpriteAsset != null) return _uiIconSpriteAsset;

            _uiIconSpriteAsset = Resources.Load<TMP_SpriteAsset>(IconSpriteAssetPath);
            if (_uiIconSpriteAsset == null)
            {
                _uiIconSpriteAsset = TMP_Settings.defaultSpriteAsset;
            }
            return _uiIconSpriteAsset;
        }

        public static Font GetKoreanFont()
        {
            if (_koreanFont != null) return _koreanFont;

            // Load bundled SIL OFL static Pretendard-Bold TrueType font (100% OS-independent)
            _koreanFont = Resources.Load<Font>(BundledKoreanTtfPath);
            return _koreanFont;
        }

        public static Font GetSystemDefaultFont() => GetKoreanFont();
    }
}
