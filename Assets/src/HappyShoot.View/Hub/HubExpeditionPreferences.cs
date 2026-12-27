using System;
using UnityEngine;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.Save;
using HappyShoot.View.UI;

namespace HappyShoot.View.Hub
{
    /// <summary>
    /// Centralized expedition destination & Editor/Dev launch preferences shared across
    /// HubSanctuaryController, HubPortalGateUiView, HubSanctuaryHudView, and SettingsDialogUiView.
    /// Persists the player's chosen Act/Mode so walking into the north portal launches instantly.
    /// </summary>
    public static class HubExpeditionPreferences
    {
        private const string TargetPrefsKey = "HubSelectedLaunchTarget";

        private static bool _loaded;
        private static MainMenuLaunchTarget _selectedTarget = MainMenuLaunchTarget.Act1;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        private static bool _isDevMode;
        private static int _startPhase = 1;
        private static bool _isSkillTestMode;
#endif

        public static event Action OnPreferencesChanged;

        public static MainMenuLaunchTarget SelectedTarget
        {
            get
            {
                EnsureLoaded();
                return _selectedTarget;
            }
            set
            {
                EnsureLoaded();
                if (_selectedTarget == value) return;
                _selectedTarget = value;
                PlayerPrefs.SetInt(TargetPrefsKey, (int)_selectedTarget);
                PlayerPrefs.Save();
                OnPreferencesChanged?.Invoke();
            }
        }

        public static bool IsDevMode
        {
            get
            {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
                return _isDevMode;
#else
                return false;
#endif
            }
            set
            {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
                if (_isDevMode == value) return;
                _isDevMode = value;
                OnPreferencesChanged?.Invoke();
#endif
            }
        }

        public static int StartPhase
        {
            get
            {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
                return _startPhase;
#else
                return 1;
#endif
            }
            set
            {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
                int clamped = Mathf.Clamp(value, 1, 4);
                if (_startPhase == clamped) return;
                _startPhase = clamped;
                OnPreferencesChanged?.Invoke();
#endif
            }
        }

        public static bool IsSkillTestMode
        {
            get
            {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
                return _isSkillTestMode;
#else
                return false;
#endif
            }
            set
            {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
                if (_isSkillTestMode == value) return;
                _isSkillTestMode = value;
                OnPreferencesChanged?.Invoke();
#endif
            }
        }

        public static void EnsureLoaded()
        {
            if (_loaded) return;
            _loaded = true;
            int raw = PlayerPrefs.GetInt(TargetPrefsKey, (int)MainMenuLaunchTarget.Act1);
            if (raw >= (int)MainMenuLaunchTarget.Act1 && raw <= (int)MainMenuLaunchTarget.Endless)
            {
                _selectedTarget = (MainMenuLaunchTarget)raw;
            }
            else
            {
                _selectedTarget = MainMenuLaunchTarget.Act1;
            }
        }

        public static void ResetDevOverridesForTests()
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            _isDevMode = false;
            _startPhase = 1;
            _isSkillTestMode = false;
#endif
        }

        public static bool IsTargetUnlocked(MainMenuLaunchTarget target, UnifiedSaveManager saveManager)
        {
            if (IsDevMode || target == MainMenuLaunchTarget.Act1) return true;
            if (saveManager == null) return false;
            switch (target)
            {
                case MainMenuLaunchTarget.Act2: return saveManager.IsActUnlocked(GameAct.Act2);
                case MainMenuLaunchTarget.Act3: return saveManager.IsActUnlocked(GameAct.Act3);
                case MainMenuLaunchTarget.Act4: return saveManager.IsActUnlocked(GameAct.Act4);
                case MainMenuLaunchTarget.Endless: return saveManager.IsEndlessUnlocked;
                default: return true;
            }
        }

        public static MainMenuLaunchTarget ValidateUnlockedTarget(UnifiedSaveManager saveManager)
        {
            var cur = SelectedTarget;
            if (!IsTargetUnlocked(cur, saveManager))
            {
                SelectedTarget = MainMenuLaunchTarget.Act1;
                return MainMenuLaunchTarget.Act1;
            }
            return cur;
        }

        public static bool HasAlternativeDestinationOrAscension(UnifiedSaveManager saveManager)
        {
            if (IsDevMode) return true;
            if (saveManager == null) return false;
            return saveManager.IsActUnlocked(GameAct.Act2)
                || saveManager.IsEndlessUnlocked
                || saveManager.Data.HighestAscensionUnlocked > 0;
        }

        public static int ResolveTargetPhase(MainMenuLaunchTarget target)
        {
            switch (target)
            {
                case MainMenuLaunchTarget.Act2: return 4;
                case MainMenuLaunchTarget.Act3: return 5;
                case MainMenuLaunchTarget.Act4: return 6;
                case MainMenuLaunchTarget.Endless: return 7;
                default:
#if UNITY_EDITOR || DEVELOPMENT_BUILD
                    return IsDevMode ? StartPhase : 1;
#else
                    return 1;
#endif
            }
        }

        public static string GetDestinationDisplayName(MainMenuLaunchTarget target)
        {
            switch (target)
            {
                case MainMenuLaunchTarget.Act2: return "Act 2 요새";
                case MainMenuLaunchTarget.Act3: return "Act 3 화산";
                case MainMenuLaunchTarget.Act4: return "Act 4 공허";
                case MainMenuLaunchTarget.Endless: return "무한 모드";
                default: return "Act 1 던전";
            }
        }

        public static Color GetDestinationAccentColor(MainMenuLaunchTarget target)
        {
            switch (target)
            {
                case MainMenuLaunchTarget.Act2: return new Color(0.24f, 0.88f, 0.82f, 1f);
                case MainMenuLaunchTarget.Act3: return new Color(1.0f, 0.34f, 0.16f, 1f);
                case MainMenuLaunchTarget.Act4: return new Color(0.74f, 0.34f, 1.0f, 1f);
                case MainMenuLaunchTarget.Endless: return new Color(1.0f, 0.84f, 0.24f, 1f);
                default: return new Color(1.0f, 0.56f, 0.22f, 1f);
            }
        }
    }
}
