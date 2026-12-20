using System;
using System.Collections.Generic;
using System.Text;

namespace HappyShoot.View.UI.Core
{
    /// <summary>
    /// Canonical UI sprite icon keys, TMP inline sprite tag builders, and memoized emoji-to-sprite sanitizer.
    /// Ensures zero tofu boxes across PC, Android, and iOS TextMeshPro rendering.
    /// </summary>
    public static class UiIconRichText
    {
        public const string Wizard = "wizard";
        public const string Warrior = "warrior";
        public const string Ranger = "ranger";
        public const string Party = "party";
        public const string Crown = "crown";
        public const string Lock = "lock";
        public const string Unlock = "unlock";

        public const string Fire = "fire";
        public const string Ice = "ice";
        public const string Lightning = "lightning";
        public const string Sword = "sword";
        public const string Shield = "shield";
        public const string Bow = "bow";
        public const string Crit = "crit";
        public const string Explosion = "explosion";
        public const string Skull = "skull";
        public const string Magnet = "magnet";
        public const string Dash = "dash";

        public const string Gold = "gold";
        public const string Ruby = "ruby";
        public const string Emerald = "emerald";
        public const string Amethyst = "amethyst";
        public const string Gem = "gem";
        public const string Chest = "chest";
        public const string Star = "star";
        public const string Trophy = "trophy";
        public const string Reroll = "reroll";

        public const string Settings = "settings";
        public const string Play = "play";
        public const string Pause = "pause";
        public const string Restart = "restart";
        public const string Exit = "exit";
        public const string Save = "save";
        public const string SoundOn = "sound_on";
        public const string SoundOff = "sound_off";
        public const string Music = "music";
        public const string Display = "display";
        public const string Gamepad = "gamepad";
        public const string Bastion = "bastion";
        public const string Carriage = "carriage";
        public const string Portal = "portal";
        public const string Forge = "forge";
        public const string Shop = "shop";
        public const string Check = "check";
        public const string Cross = "cross";
        public const string Info = "info";
        public const string Warning = "warning";
        public const string Heart = "heart";
        public const string HeartBroken = "heart_broken";
        public const string Timer = "timer";
        public const string Exchange = "exchange";
        public const string Shake = "shake";

        public static readonly string[] AllIconKeys =
        {
            Wizard, Warrior, Ranger, Party, Crown, Lock, Unlock,
            Fire, Ice, Lightning, Sword, Shield, Bow, Crit, Explosion, Skull, Magnet, Dash,
            Gold, Ruby, Emerald, Amethyst, Gem, Chest, Star, Trophy, Reroll,
            Settings, Play, Pause, Restart, Exit, Save, SoundOn, SoundOff, Music, Display, Gamepad,
            Bastion, Carriage, Portal, Forge, Shop, Check, Cross, Info, Warning, Heart, HeartBroken,
            Timer, Exchange, Shake
        };

        private static readonly Dictionary<string, string> _tagCache = new Dictionary<string, string>(64, StringComparer.Ordinal);
        private static readonly Dictionary<string, string> _formatCache = new Dictionary<string, string>(256, StringComparer.Ordinal);
        private static readonly StringBuilder _sb = new StringBuilder(128);

        // Fallback mapping for dynamic/dev/sandbox strings that may contain legacy emoji code points
        private static readonly Dictionary<int, string> _codePointToIcon = new Dictionary<int, string>
        {
            { 0x1F9D9, Wizard }, { 0x1FA84, Wizard },
            { 0x1F6E1, Shield },
            { 0x1F3F9, Bow },
            { 0x1F465, Party }, { 0x1F9CD, Party },
            { 0x1F451, Crown },
            { 0x1F512, Lock }, { 0x1F513, Unlock },
            { 0x1F525, Fire }, { 0x1F30B, Fire }, { 0x2604, Fire },
            { 0x2744, Ice }, { 0x1F9CA, Ice }, { 0x1F328, Ice },
            { 0x26A1, Lightning },
            { 0x2694, Sword }, { 0x1F5E1, Sword }, { 0x1FA93, Sword },
            { 0x1F3AF, Crit },
            { 0x1F4A5, Explosion }, { 0x1F4A3, Explosion },
            { 0x1F480, Skull }, { 0x1F479, Skull }, { 0x1F47B, Skull }, { 0x1F9DB, Skull }, { 0x1F577, Skull }, { 0x1F987, Skull }, { 0x1F409, Skull },
            { 0x1F9F2, Magnet },
            { 0x1F4A8, Dash }, { 0x1F3C3, Dash }, { 0x1F45F, Dash }, { 0x1FAB6, Dash },
            { 0x1F4B0, Gold }, { 0x1F48D, Gold },
            { 0x1F534, Ruby },
            { 0x1F7E2, Emerald },
            { 0x1F7E3, Amethyst },
            { 0x1F48E, Gem }, { 0x1F52E, Gem }, { 0x1F535, Gem },
            { 0x1F381, Chest },
            { 0x2728, Star }, { 0x1F31F, Star }, { 0x2B50, Star }, { 0x1F389, Star },
            { 0x1F3C6, Trophy },
            { 0x1F3B2, Reroll },
            { 0x2699, Settings }, { 0x1F6E0, Settings }, { 0x1F527, Settings }, { 0x1F9EA, Settings },
            { 0x23E9, Play },
            { 0x23F8, Pause },
            { 0x1F504, Restart }, { 0x1F501, Restart },
            { 0x1F6AA, Exit }, { 0x1F5D1, Exit },
            { 0x1F4BE, Save },
            { 0x1F507, SoundOff },
            { 0x1F3B5, Music }, { 0x1F3BC, Music },
            { 0x1F5A5, Display }, { 0x1FA9F, Display }, { 0x1F50D, Display }, { 0x1F3A8, Display },
            { 0x1F3AE, Gamepad }, { 0x1F47E, Gamepad },
            { 0x1F3F0, Bastion },
            { 0x1F682, Carriage }, { 0x1F680, Carriage },
            { 0x1F300, Portal }, { 0x1F32A, Portal }, { 0x1F30A, Portal },
            { 0x2692, Forge }, { 0x1F528, Forge },
            { 0x1F3DB, Shop },
            { 0x2705, Check },
            { 0x274C, Cross }, { 0x1F6D1, Cross },
            { 0x1F4A1, Info }, { 0x1F4D6, Info }, { 0x1F4AC, Info }, { 0x1F4CA, Info }, { 0x1F4C8, Info }, { 0x1F4CF, Info }, { 0x1F4D0, Info },
            { 0x26A0, Warning },
            { 0x2764, Heart }, { 0x1F496, Heart }, { 0x1F49A, Heart }, { 0x1FA78, Heart },
            { 0x1F494, HeartBroken },
            { 0x23F1, Timer }, { 0x23F3, Timer },
            { 0x1F4B1, Exchange },
            { 0x1F4F3, Shake }
        };

        /// <summary>
        /// Returns a cached TMP inline sprite tag such as &lt;sprite name="gold"&gt;.
        /// </summary>
        public static string Tag(string iconName)
        {
            if (string.IsNullOrEmpty(iconName)) return string.Empty;
            if (!_tagCache.TryGetValue(iconName, out string tag))
            {
                tag = $"<sprite name=\"{iconName}\">";
                _tagCache[iconName] = tag;
            }
            return tag;
        }

        /// <summary>
        /// Returns an icon tag followed by a space and text.
        /// </summary>
        public static string WithIcon(string iconName, string text)
        {
            return string.IsNullOrEmpty(iconName) ? (text ?? string.Empty) : $"{Tag(iconName)} {text}";
        }

        /// <summary>
        /// Sanitizes any raw Unicode emoji sequences into crisp TMP sprite tags (memoized for 0-GC repeat calls).
        /// Fast-paths pure ASCII/Korean strings with zero allocations.
        /// </summary>
        public static string Format(string input)
        {
            if (string.IsNullOrEmpty(input)) return string.Empty;

            if (!ContainsPotentialEmoji(input))
            {
                return input;
            }

            if (_formatCache.TryGetValue(input, out string cached))
            {
                return cached;
            }

            _sb.Clear();
            int len = input.Length;
            for (int i = 0; i < len; i++)
            {
                char ch = input[i];

                // Skip variation selectors and ZWJ joiners
                if (ch == '\uFE0F' || ch == '\uFE0E' || ch == '\u200D' || ch == '\u2642' || ch == '\u2640')
                {
                    continue;
                }

                int codePoint;
                if (char.IsHighSurrogate(ch) && i + 1 < len && char.IsLowSurrogate(input[i + 1]))
                {
                    codePoint = char.ConvertToUtf32(ch, input[i + 1]);
                    i++;
                }
                else
                {
                    codePoint = ch;
                }

                if (_codePointToIcon.TryGetValue(codePoint, out string iconName))
                {
                    _sb.Append(Tag(iconName));
                    continue;
                }

                // Strip unmapped non-BMP emojis so TMP never shows tofu boxes
                if (codePoint > 0xFFFF)
                {
                    continue;
                }

                _sb.Append((char)codePoint);
            }

            string result = _sb.ToString();
            if (_formatCache.Count < 1024)
            {
                _formatCache[input] = result;
            }
            return result;
        }

        private static bool ContainsPotentialEmoji(string s)
        {
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                if (char.IsSurrogate(c) || c == '\uFE0F' || c == '\u200D'
                    || (c >= '\u231A' && c <= '\u23FF')
                    || (c >= '\u2600' && c <= '\u27BF' && c != '\u2605' && c != '\u2715' && c != '\u2713' && c != '\u2716' && c != '\u2794' && c != '\u27A1')
                    || c == '\u2B50')
                {
                    return true;
                }
            }
            return false;
        }
    }
}
