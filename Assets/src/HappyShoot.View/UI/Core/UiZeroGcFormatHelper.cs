using TMPro;
using UnityEngine;

namespace HappyShoot.View.UI.Core
{
    /// <summary>
    /// Pre-cached zero-allocation formatting tables and TMP_Text.SetText helpers for 60fps 0-GC HUD updates.
    /// </summary>
    public static class UiZeroGcFormatHelper
    {
        private const int MaxCachedLevel = 99;
        private const int MaxCachedInteger = 2048;
        private const int MaxCachedTenths = 300; // 0.0 .. 30.0

        private static readonly string[] LevelLabels;
        private static readonly string[] IntegerStrings;
        private static readonly string[] TenthsStrings;

        static UiZeroGcFormatHelper()
        {
            LevelLabels = new string[MaxCachedLevel + 1];
            for (int i = 0; i <= MaxCachedLevel; i++)
            {
                LevelLabels[i] = "Lv." + i;
            }

            IntegerStrings = new string[MaxCachedInteger + 1];
            for (int i = 0; i <= MaxCachedInteger; i++)
            {
                IntegerStrings[i] = i.ToString();
            }

            TenthsStrings = new string[MaxCachedTenths + 1];
            for (int i = 0; i <= MaxCachedTenths; i++)
            {
                int whole = i / 10;
                int frac = i % 10;
                TenthsStrings[i] = whole + "." + frac;
            }
        }

        public static string GetLevelLabel(int level)
        {
            if ((uint)level <= MaxCachedLevel) return LevelLabels[level];
            return "Lv." + level;
        }

        public static string GetIntegerString(int value)
        {
            if ((uint)value <= MaxCachedInteger) return IntegerStrings[value];
            return value.ToString();
        }

        public static string GetTenthsString(float value)
        {
            int tenths = Mathf.Clamp(Mathf.RoundToInt(value * 10f), 0, MaxCachedTenths);
            return TenthsStrings[tenths];
        }

        public static void SetIntegerText(TMP_Text target, int value)
        {
            if (target == null) return;
            target.SetText("{0}", value);
        }

        public static void SetGoldText(TMP_Text target, int gold)
        {
            if (target == null) return;
            target.SetText("{0} G", gold);
        }

        public static void SetRatioText(TMP_Text target, int current, int max)
        {
            if (target == null) return;
            target.SetText("{0} / {1}", current, max);
        }

        public static void SetExpText(TMP_Text target, int current, int required, int percent)
        {
            if (target == null) return;
            target.SetText("EXP {0} / {1} ({2}%)", current, required, percent);
        }
    }
}
