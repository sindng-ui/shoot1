using System;
using UnityEngine;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.Save;
using HappyShoot.Domain.Session;
using HappyShoot.View.UI;

namespace HappyShoot.View.Hub
{
    /// <summary>
    /// Centralized expedition destination &amp; Editor/Dev launch preferences shared across
    /// HubSanctuaryController, HubPortalGateUiView, HubSanctuaryHudView, and SettingsDialogUiView.
    /// Produces type-safe ExpeditionLaunchRequest values with zero legacy int startPhase magic numbers.
    /// </summary>
    public static class HubExpeditionPreferences
    {
        private const string TargetPrefsKey = "HubSelectedLaunchTarget";

        private static bool _loaded;
        private static MainMenuLaunchTarget _selectedTarget = MainMenuLaunchTarget.Act1;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        private static bool _isDevMode;
        private static Act1StartPhase _act1StartPhase = Act1StartPhase.Phase1;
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

        public static Act1StartPhase Act1StartPhase
        {
            get
            {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
                return _act1StartPhase;
#else
                return Act1StartPhase.Phase1;
#endif
            }
            set
            {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
                int clamped = Mathf.Clamp((int)value, (int)Act1StartPhase.Phase1, (int)Act1StartPhase.Phase3);
                var next = (Act1StartPhase)clamped;
                if (_act1StartPhase == next) return;
                _act1StartPhase = next;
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
            if (raw >= (int)MainMenuLaunchTarget.Act1 && raw <= (int)MainMenuLaunchTarget.SideScroll)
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
            _act1StartPhase = Act1StartPhase.Phase1;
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
                case MainMenuLaunchTarget.SideScroll: return saveManager.IsActUnlocked(GameAct.Act2) || saveManager.Data.HighestClearedAct >= 1;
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

        public static ExpeditionLaunchRequest BuildLaunchRequest(
            MainMenuLaunchTarget target,
            CharacterClassType startingLeader,
            string wizardStartSkillId,
            int ascensionTier,
            string leaderStartSkillId = null)
        {
            bool dev = IsDevMode;
            bool sandbox = IsSkillTestMode;
            Act1StartPhase phase = dev ? Act1StartPhase : Act1StartPhase.Phase1;

            switch (target)
            {
                case MainMenuLaunchTarget.Act2:
                    return ExpeditionLaunchRequest.CreateForAct2(startingLeader, wizardStartSkillId, ascensionTier, dev, sandbox, leaderStartSkillId);
                case MainMenuLaunchTarget.Act3:
                    return ExpeditionLaunchRequest.CreateForAct3(startingLeader, wizardStartSkillId, ascensionTier, dev, sandbox, leaderStartSkillId);
                case MainMenuLaunchTarget.Act4:
                    return ExpeditionLaunchRequest.CreateForAct4(startingLeader, wizardStartSkillId, ascensionTier, dev, sandbox, leaderStartSkillId);
                case MainMenuLaunchTarget.Endless:
                    return ExpeditionLaunchRequest.CreateForEndless(startingLeader, wizardStartSkillId, ascensionTier, dev, sandbox, leaderStartSkillId);
                case MainMenuLaunchTarget.SideScroll:
                    return ExpeditionLaunchRequest.CreateForSideScroll(startingLeader, wizardStartSkillId, ascensionTier, dev, leaderStartSkillId);
                default:
                    return ExpeditionLaunchRequest.CreateForAct1(startingLeader, wizardStartSkillId, ascensionTier, phase, dev, sandbox, leaderStartSkillId);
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
                case MainMenuLaunchTarget.SideScroll: return "차원 회랑";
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
                case MainMenuLaunchTarget.SideScroll: return new Color(0.28f, 0.92f, 1.0f, 1f);
                default: return new Color(1.0f, 0.56f, 0.22f, 1f);
            }
        }
    }
}
