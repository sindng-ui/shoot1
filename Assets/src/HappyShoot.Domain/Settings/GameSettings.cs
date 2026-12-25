using System;
using HappyShoot.Domain.Combat;

namespace HappyShoot.Domain.Settings
{
    public interface ISettingsStorage
    {
        int GetInt(string key, int defaultValue);
        void SetInt(string key, int value);
        float GetFloat(string key, float defaultValue);
        void SetFloat(string key, float value);
        void Save();
    }

    /// <summary>
    /// Master Game Settings domain model.
    /// Pure C# decoupled from UnityEngine.
    /// </summary>
    public static class GameSettings
    {
        public static event Action OnSettingsChanged;

        private const string KeyAutoTarget = "Settings_AutoTarget";
        private const string KeyBgmVolume = "Settings_BgmVolume";
        private const string KeySfxVolume = "Settings_SfxVolume";
        private const string KeyIsMuted = "Settings_IsMuted";
        private const string KeyUiScale = "Settings_UiScale";
        private const string KeyShowDamage = "Settings_ShowDamage";
        private const string KeyScreenShake = "Settings_ScreenShake";
        private const string KeyHitStop = "Settings_HitStop";
        private const string KeyFullscreen = "Settings_Fullscreen";
        private const string KeyShockwave = "Settings_Shockwave";
        private const string KeyGameJuiceIntensity = "Settings_GameJuiceIntensity";
        private const string KeyPerformancePreset = "Settings_PerformancePreset";
        private const string KeyAmbienceVolume = "Settings_AmbienceVolume";
        private const string KeySkillVfxOpacity = "Settings_SkillVfxOpacity";
        private const string KeyCombatBanter = "Settings_CombatBanter";

        public static bool AutoTargeting { get; private set; } = true;
        public static float BgmVolume { get; private set; } = 0.6f;
        public static float SfxVolume { get; private set; } = 0.8f;
        public static float AmbienceVolume { get; private set; } = 0.55f;
        public static float SkillVfxOpacity { get; private set; } = 1.0f;
        public static bool CombatBanterEnabled { get; private set; } = true;
        public static bool IsMuted { get; private set; } = false;
        public static float UiScale { get; private set; } = 1.0f;
        public static bool ShowDamageText { get; private set; } = true;
        public static bool ScreenShake { get; private set; } = true;
        public static bool HitStopEnabled { get; private set; } = true;
        public static bool IsFullscreen { get; private set; } = true;
        public static bool ShockwaveEnabled { get; private set; } = true;
        public static int GameJuiceIntensity { get; private set; } = 1;
        public static int PerformancePreset { get; private set; } = 1;

        private static ISettingsStorage _storage;

        public static void InitializeStorage(ISettingsStorage storage)
        {
            _storage = storage;
            Load();
        }

        public static void Load()
        {
            if (_storage == null) return;

            AutoTargeting = _storage.GetInt(KeyAutoTarget, 1) == 1;
            BgmVolume = _storage.GetFloat(KeyBgmVolume, 0.6f);
            SfxVolume = _storage.GetFloat(KeySfxVolume, 0.8f);
            IsMuted = _storage.GetInt(KeyIsMuted, 0) == 1;
            UiScale = _storage.GetFloat(KeyUiScale, 1.0f);
            ShowDamageText = _storage.GetInt(KeyShowDamage, 1) == 1;
            ScreenShake = _storage.GetInt(KeyScreenShake, 1) == 1;
            HitStopEnabled = _storage.GetInt(KeyHitStop, 1) == 1;
            IsFullscreen = _storage.GetInt(KeyFullscreen, 1) == 1;
            ShockwaveEnabled = _storage.GetInt(KeyShockwave, 1) == 1;
            GameJuiceIntensity = Math.Max(0, Math.Min(2, _storage.GetInt(KeyGameJuiceIntensity, 1)));
            PerformancePreset = Math.Max(0, Math.Min(2, _storage.GetInt(KeyPerformancePreset, 1)));
            AmbienceVolume = Math.Max(0f, Math.Min(1f, _storage.GetFloat(KeyAmbienceVolume, 0.55f)));
            SkillVfxOpacity = Math.Max(0.20f, Math.Min(1f, _storage.GetFloat(KeySkillVfxOpacity, 1.0f)));
            CombatBanterEnabled = _storage.GetInt(KeyCombatBanter, 1) == 1;
        }

        public static void SetAutoTargeting(bool enable)
        {
            AutoTargeting = enable;
            _storage?.SetInt(KeyAutoTarget, enable ? 1 : 0);
            _storage?.Save();
            OnSettingsChanged?.Invoke();
        }

        public static void SetBgmVolume(float volume)
        {
            BgmVolume = Math.Max(0f, Math.Min(1f, volume));
            _storage?.SetFloat(KeyBgmVolume, BgmVolume);
            _storage?.Save();
            OnSettingsChanged?.Invoke();
        }

        public static void SetSfxVolume(float volume)
        {
            SfxVolume = Math.Max(0f, Math.Min(1f, volume));
            _storage?.SetFloat(KeySfxVolume, SfxVolume);
            _storage?.Save();
            OnSettingsChanged?.Invoke();
        }

        public static void SetMuted(bool mute)
        {
            IsMuted = mute;
            _storage?.SetInt(KeyIsMuted, mute ? 1 : 0);
            _storage?.Save();
            OnSettingsChanged?.Invoke();
        }

        public static void SetUiScale(float scale)
        {
            UiScale = Math.Max(0.8f, Math.Min(2.0f, scale));
            _storage?.SetFloat(KeyUiScale, UiScale);
            _storage?.Save();
            OnSettingsChanged?.Invoke();
        }

        public static void TriggerSettingsChanged()
        {
            OnSettingsChanged?.Invoke();
        }

        public static void SetShowDamageText(bool show)
        {
            ShowDamageText = show;
            _storage?.SetInt(KeyShowDamage, show ? 1 : 0);
            _storage?.Save();
            OnSettingsChanged?.Invoke();
        }

        public static void SetScreenShake(bool enable)
        {
            ScreenShake = enable;
            _storage?.SetInt(KeyScreenShake, enable ? 1 : 0);
            _storage?.Save();
            OnSettingsChanged?.Invoke();
        }

        public static void SetHitStopEnabled(bool enable)
        {
            HitStopEnabled = enable;
            _storage?.SetInt(KeyHitStop, enable ? 1 : 0);
            _storage?.Save();
            OnSettingsChanged?.Invoke();
        }

        public static void SetFullscreen(bool fullscreen)
        {
            IsFullscreen = fullscreen;
            _storage?.SetInt(KeyFullscreen, fullscreen ? 1 : 0);
            _storage?.Save();
            OnSettingsChanged?.Invoke();
        }

        public static void SetShockwaveEnabled(bool enable)
        {
            ShockwaveEnabled = enable;
            _storage?.SetInt(KeyShockwave, enable ? 1 : 0);
            _storage?.Save();
            OnSettingsChanged?.Invoke();
        }

        public static void SetGameJuiceIntensity(int intensity)
        {
            GameJuiceIntensity = Math.Max(0, Math.Min(2, intensity));
            _storage?.SetInt(KeyGameJuiceIntensity, GameJuiceIntensity);
            _storage?.Save();
            OnSettingsChanged?.Invoke();
        }

        public static void SetPerformancePreset(int preset)
        {
            PerformancePreset = Math.Max(0, Math.Min(2, preset));
            _storage?.SetInt(KeyPerformancePreset, PerformancePreset);
            _storage?.Save();
            OnSettingsChanged?.Invoke();
        }

        public static void SetAmbienceVolume(float volume)
        {
            AmbienceVolume = Math.Max(0f, Math.Min(1f, volume));
            _storage?.SetFloat(KeyAmbienceVolume, AmbienceVolume);
            _storage?.Save();
            OnSettingsChanged?.Invoke();
        }

        public static void SetSkillVfxOpacity(float opacity)
        {
            SkillVfxOpacity = Math.Max(0.20f, Math.Min(1f, opacity));
            _storage?.SetFloat(KeySkillVfxOpacity, SkillVfxOpacity);
            _storage?.Save();
            OnSettingsChanged?.Invoke();
        }

        public static void SetCombatBanterEnabled(bool enabled)
        {
            CombatBanterEnabled = enabled;
            _storage?.SetInt(KeyCombatBanter, enabled ? 1 : 0);
            _storage?.Save();
            OnSettingsChanged?.Invoke();
        }

        /// <summary>
        /// Applies the 3-tier Performance / Juice preset (0: Performance, 1: Balanced, 2: FullJuice)
        /// cleanly onto active GameJuice and CharacterMotion runtime configs.
        /// </summary>
        public static void ApplyPerformancePresetToRuntime(int preset, GameJuiceConfigData juiceCfg, CharacterMotionConfigData motionCfg)
        {
            int clamped = Math.Max(0, Math.Min(2, preset));
            if (clamped == 0)
            {
                if (juiceCfg != null)
                {
                    juiceCfg.ApplyPreset(GameJuicePreset.Subtle);
                    juiceCfg.EnableHitStop = false;
                    juiceCfg.EnableShockwave = false;
                    juiceCfg.EnableFinisherSlowMo = false;
                    juiceCfg.EnableCorpseLaunchAndDecal = false;
                }
                if (motionCfg != null) motionCfg.EnableMonsterPartMotion = false;
            }
            else if (clamped == 2)
            {
                juiceCfg?.ApplyPreset(GameJuicePreset.Overdrive);
                if (motionCfg != null) motionCfg.EnableMonsterPartMotion = true;
            }
            else
            {
                juiceCfg?.ApplyPreset(GameJuicePreset.Standard);
                if (motionCfg != null) motionCfg.EnableMonsterPartMotion = true;
            }
        }
    }
}
