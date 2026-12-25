using UnityEngine;
using HappyShoot.Domain.Settings;

namespace HappyShoot.View.Utils
{
    /// <summary>
    /// 0-GC helper applying the user's Skill VFX Opacity setting (20%..100%) strictly to ally large skill VFX.
    /// Enemy projectiles, boss lasers, hazard zones, and attack telegraphs intentionally bypass this helper
    /// so threat readability stays 100% crisp at all times.
    /// </summary>
    public static class SkillVfxOpacityHelper
    {
        public static float Opacity => GameSettings.SkillVfxOpacity;

        public static float Apply(float baseAlpha)
        {
            return Mathf.Clamp01(baseAlpha * GameSettings.SkillVfxOpacity);
        }

        public static Color Apply(Color color)
        {
            return new Color(color.r, color.g, color.b, Mathf.Clamp01(color.a * GameSettings.SkillVfxOpacity));
        }

        public static Color WithAlpha(float r, float g, float b, float baseAlpha)
        {
            return new Color(r, g, b, Mathf.Clamp01(baseAlpha * GameSettings.SkillVfxOpacity));
        }
    }
}
