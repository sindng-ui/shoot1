using System.Collections.Generic;
using UnityEngine;
using HappyShoot.Domain.Achievements;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Forge;
using HappyShoot.Domain.Hub;
using HappyShoot.Domain.Meta;
using HappyShoot.Domain.Progression;
using HappyShoot.Domain.Spatial;
using HappyShoot.View.Bootstrap;
using HappyShoot.View.UI;
using HappyShoot.View.UI.Core;

namespace HappyShoot.View.Hub
{
    /// <summary>
    /// Modular helper extracted from HubSanctuaryController to keep every file strictly <= 500 lines.
    /// Handles Hub hero preview stat/rune sync, notification badge evaluation, Combat HUD visibility toggling,
    /// and Hub modal state queries/closing.
    /// </summary>
    internal sealed class HubSanctuarySessionHelper
    {
        private readonly List<GameObject> _hiddenCombatHudObjects = new List<GameObject>(8);
        private PlayerHealthBarView _playerHealthBar;

        public void ApplyHubHeroSetup(
            BootstrappedSystems sys,
            MetaShopManager metaShopManager,
            SkillTreeManager skillTreeManager,
            RuneManager runeManager,
            CharacterClassType cls,
            string startSkillId,
            Vector2D fallbackPos,
            bool inTrainingZone)
        {
            if (sys?.PlayerView == null) return;

            Vector2D pos = sys.PlayerView.Entity != null ? sys.PlayerView.Entity.Position : fallbackPos;
            sys.PlayerView.SetClassType(cls, startSkillId);
            var entity = sys.PlayerView.Entity;
            if (entity == null) return;

            entity.SetPosition(pos);
            if (metaShopManager != null)
            {
                entity.Stats = MetaUpgradeApplier.ApplyUpgrades(entity.Stats, metaShopManager.SaveData);
            }
            if (skillTreeManager != null)
            {
                entity.Stats = SkillTreeApplier.ApplyStats(entity.Stats, skillTreeManager, cls);
                entity.ProgressionFlags = SkillTreeApplier.BuildFlags(skillTreeManager, cls);
            }
            if (runeManager != null)
            {
                for (int i = 0; i < entity.Skills.Count; i++)
                {
                    SkillRegistryHelper.ApplyRuneToSkill(entity.Skills[i], runeManager);
                }
            }

            entity.SuppressSkills = !inTrainingZone;
            entity.IsGodMode = true;
        }

        public void SetCombatHudVisible(BootstrappedSystems sys, bool visible)
        {
            if (!visible)
            {
                _hiddenCombatHudObjects.Clear();
                var safeRoot = UiCanvasManager.EnsureInitialized().GetLayerSafeAreaRoot(UiLayer.Hud);
                if (safeRoot != null)
                {
                    for (int i = 0; i < safeRoot.childCount; i++)
                    {
                        var child = safeRoot.GetChild(i).gameObject;
                        if (child.name == "HubSanctuaryHudRoot") continue;
                        if (child.activeSelf)
                        {
                            child.SetActive(false);
                            _hiddenCombatHudObjects.Add(child);
                        }
                    }
                }
                if (_playerHealthBar == null && sys?.PlayerView != null)
                {
                    _playerHealthBar = sys.PlayerView.GetComponentInChildren<PlayerHealthBarView>(true);
                }
                if (_playerHealthBar != null) _playerHealthBar.gameObject.SetActive(false);
            }
            else
            {
                for (int i = 0; i < _hiddenCombatHudObjects.Count; i++)
                {
                    if (_hiddenCombatHudObjects[i] != null) _hiddenCombatHudObjects[i].SetActive(true);
                }
                _hiddenCombatHudObjects.Clear();
                if (_playerHealthBar != null) _playerHealthBar.gameObject.SetActive(true);
            }
        }

        public bool IsAnyHubModalOpen(BootstrappedUiContext ui, HubPortalGateUiView portalGate, HubSquadLoadoutUiView squadLoadout = null)
        {
            return (portalGate != null && portalGate.IsOpen)
                || (squadLoadout != null && squadLoadout.IsOpen)
                || (ui?.MagicForgeView != null && ui.MagicForgeView.IsOpen)
                || (ui?.MetaShopUiView != null && ui.MetaShopUiView.IsOpen)
                || (ui?.SkillTreeUiView != null && ui.SkillTreeUiView.IsOpen)
                || (ui?.CodexView != null && ui.CodexView.IsOpen)
                || (ui?.SeededChallengeView != null && ui.SeededChallengeView.IsOpen)
                || (ui?.Campaign?.AchievementDialog != null && ui.Campaign.AchievementDialog.IsOpen)
                || (ui?.SettingsDialogView != null && ui.SettingsDialogView.IsVisible);
        }

        public bool CloseTopModalIfAny(BootstrappedUiContext ui, HubPortalGateUiView portalGate, HubSquadLoadoutUiView squadLoadout = null)
        {
            if (ui?.SettingsDialogView != null && ui.SettingsDialogView.IsVisible) { ui.SettingsDialogView.Hide(); return true; }
            if (ui?.CodexView != null && ui.CodexView.IsOpen) { ui.CodexView.Hide(); return true; }
            if (ui?.SeededChallengeView != null && ui.SeededChallengeView.IsOpen) { ui.SeededChallengeView.Hide(); return true; }
            if (squadLoadout != null && squadLoadout.IsOpen) { squadLoadout.Hide(); return true; }
            if (portalGate != null && portalGate.IsOpen) { portalGate.Hide(); return true; }
            if (ui?.MagicForgeView != null && ui.MagicForgeView.IsOpen) { ui.MagicForgeView.Hide(); return true; }
            if (ui?.MetaShopUiView != null && ui.MetaShopUiView.IsOpen) { ui.MetaShopUiView.HideShop(); return true; }
            if (ui?.SkillTreeUiView != null && ui.SkillTreeUiView.IsOpen) { ui.SkillTreeUiView.Hide(); return true; }
            if (ui?.Campaign?.AchievementDialog != null && ui.Campaign.AchievementDialog.IsOpen) { ui.Campaign.AchievementDialog.Hide(); return true; }
            return false;
        }

        public HubBadgeSnapshot ComputeBadges(
            MetaShopManager metaShopManager,
            RuneManager runeManager,
            SkillTreeManager skillTreeManager,
            AchievementManager achievementManager,
            bool constellationUnlocked)
        {
            bool shopAlert = false;
            if (metaShopManager != null)
            {
                int gold = metaShopManager.TotalGold;
                foreach (var kvp in metaShopManager.Definitions)
                {
                    int lv = metaShopManager.SaveData.GetLevel(kvp.Key);
                    if (lv < kvp.Value.MaxLevel && gold >= kvp.Value.GetCostForLevel(lv))
                    {
                        shopAlert = true;
                        break;
                    }
                }
            }

            bool forgeAlert = false;
            if (runeManager != null && skillTreeManager != null)
            {
                var wallet = skillTreeManager.SaveData;
                foreach (var kvp in runeManager.Definitions)
                {
                    var def = kvp.Value;
                    if (!runeManager.IsUnlocked(def.Id)
                        && wallet.GetGems(GemType.Ruby) >= def.UnlockRubyCost
                        && wallet.GetGems(GemType.Emerald) >= def.UnlockEmeraldCost
                        && wallet.GetGems(GemType.Amethyst) >= def.UnlockAmethystCost)
                    {
                        forgeAlert = true;
                        break;
                    }
                }
            }

            int unclaimed = achievementManager != null ? achievementManager.UnclaimedCount : 0;
            return new HubBadgeSnapshot(forgeAlert, shopAlert, constellationUnlocked, unclaimed);
        }

        public void SpawnTrainingZoneDummies(BootstrappedSystems sys)
        {
            if (sys?.SpawnerView == null) return;
            sys.SpawnerView.IsSpawningSuppressed = true;
            sys.SpawnerView.ClearAllMonstersAndBosses();
            var scarecrowSprite = HubFacilitySpriteFactory.GetTrainingTargetSprite();
            sys.SpawnerView.SpawnStaticHubDummy(new Vector2D(13.8f, -3.55f), scarecrowSprite);
            sys.SpawnerView.SpawnStaticHubDummy(new Vector2D(15.2f, -3.75f), scarecrowSprite);
        }

        public void SyncHubProgressVisuals(
            HubSanctuaryState state,
            HubWorldVisualBuilder worldBuilder,
            HubCampNpcView campNpcView,
            HubSanctuaryHudView hubHud,
            MetaShopManager metaShopManager,
            RuneManager runeManager,
            SkillTreeManager skillTreeManager,
            AchievementManager achievementManager,
            Domain.Save.UnifiedSaveManager saveManager,
            CharacterClassType activeLeader,
            string selectedStartSkillId,
            HubFacilityDefinition currentNearest)
        {
            saveManager?.SyncSkillTreeGoldToMeta();
            bool constellationUnlocked = skillTreeManager != null && skillTreeManager.ClearCount >= 1;
            bool warriorUnlocked = skillTreeManager != null && skillTreeManager.IsWarriorUnlocked;
            bool rangerUnlocked = skillTreeManager != null && skillTreeManager.IsRangerUnlocked;

            var badges = ComputeBadges(metaShopManager, runeManager, skillTreeManager, achievementManager, constellationUnlocked);
            var selectedTarget = HubExpeditionPreferences.ValidateUnlockedTarget(saveManager);
            worldBuilder?.RefreshConstellationAltarVisual(constellationUnlocked);
            worldBuilder?.SetPortalDestinationTheme(selectedTarget);
            worldBuilder?.RefreshPortalActOrbs(
                saveManager != null && saveManager.IsActUnlocked(Domain.Events.GameAct.Act2),
                saveManager != null && saveManager.IsActUnlocked(Domain.Events.GameAct.Act3),
                saveManager != null && saveManager.IsActUnlocked(Domain.Events.GameAct.Act4));

            if (worldBuilder != null)
            {
                foreach (var kvp in worldBuilder.Interactables)
                {
                    var view = kvp.Value;
                    view.SetLockedState(!state.IsFacilityUnlocked(view.Definition, constellationUnlocked));
                    view.SetAlertVisible(state.HasFacilityAlert(view.Definition, badges));
                }
            }

            campNpcView?.SyncForLeader(activeLeader, warriorUnlocked, rangerUnlocked);

            int gold = skillTreeManager != null ? skillTreeManager.GetGoldCount() : 0;
            int ruby = skillTreeManager != null ? skillTreeManager.GetGemCount(GemType.Ruby) : 0;
            int emerald = skillTreeManager != null ? skillTreeManager.GetGemCount(GemType.Emerald) : 0;
            int amethyst = skillTreeManager != null ? skillTreeManager.GetGemCount(GemType.Amethyst) : 0;
            int ascTier = saveManager != null ? saveManager.Data.SelectedAscensionTier : 0;
            hubHud?.RefreshWallet(gold, ruby, emerald, amethyst);
            hubHud?.RefreshDestinationBanner(selectedTarget, ascTier);
            hubHud?.RefreshLeaderBanner(activeLeader, selectedStartSkillId);
            hubHud?.RefreshAlerts(badges);
            if (currentNearest != null)
            {
                bool locked = !state.IsFacilityUnlocked(currentNearest, constellationUnlocked);
                hubHud?.SetPrompt(currentNearest, locked, selectedTarget, HubExpeditionPreferences.HasAlternativeDestinationOrAscension(saveManager));
            }
        }

        public void ApplyPortalSuctionFrame(BootstrappedSystems sys, Vector3 startPos, Vector3 targetPos, float progress, float dt)
        {
            if (sys?.PlayerView == null) return;
            Vector3 pos = Vector3.Lerp(startPos, targetPos, Mathf.SmoothStep(0f, 1f, progress));
            sys.PlayerView.transform.position = pos;
            sys.PlayerView.Entity?.SetPosition(new Vector2D(pos.x, pos.y));
            sys.PlayerView.transform.localScale = Vector3.one * Mathf.Lerp(0.9f, 0.06f, progress);
            sys.PlayerView.transform.Rotate(0f, 0f, dt * 680f);
        }

        public void RestoreBattleStateFromHub(BootstrappedSystems sys, Player.PlayerInputHandler inputHandler)
        {
            sys?.SpawnerView?.ClearAllMonstersAndBosses();
            if (sys?.SpawnerView != null) sys.SpawnerView.IsSpawningSuppressed = false;
            sys?.ProjManagerView?.ClearAll();

            sys?.BackgroundManager?.SetTilesVisible(true);
            Cameras.AimReticleView.SuppressInHub = false;
            SetCombatHudVisible(sys, visible: true);

            if (sys?.PlayerView != null)
            {
                sys.PlayerView.transform.position = Vector3.zero;
                sys.PlayerView.transform.localScale = Vector3.one * 0.9f;
                sys.PlayerView.transform.rotation = Quaternion.identity;
                if (sys.PlayerView.Entity != null)
                {
                    sys.PlayerView.Entity.SetPosition(Vector2D.Zero);
                    sys.PlayerView.Entity.SuppressSkills = false;
                    sys.PlayerView.Entity.IsGodMode = false;
                }
            }
            if (inputHandler != null) inputHandler.IsInputLocked = false;
            if (sys?.CamFollow != null)
            {
                sys.CamFollow.TargetOrthoSize = 9.0f;
                sys.CamFollow.SnapToTarget();
            }
            ScreenTransitionView.Instance?.PlayRevealFadeIn(0.42f, new Color(0.05f, 0.04f, 0.14f, 0.94f));
        }

        public static string GetSavedStartSkillForClass(Domain.Save.UnifiedSaveManager saveManager, CharacterClassType cls)
        {
            if (saveManager != null) return saveManager.GetStartSkillForClass(cls);
            string fallback = HeroClassCatalog.Get(cls).DefaultStartSkillId;
            string saved = PlayerPrefs.GetString(StartSkillSelectorView.GetPrefsKeyForClass(cls), fallback);
            return HeroClassCatalog.IsValidStartSkillForClass(cls, saved) ? saved : fallback;
        }

        public static void SaveStartSkillForClass(Domain.Save.UnifiedSaveManager saveManager, CharacterClassType cls, string skillId)
        {
            if (!HeroClassCatalog.IsValidStartSkillForClass(cls, skillId)) return;
            PlayerPrefs.SetString(StartSkillSelectorView.GetPrefsKeyForClass(cls), skillId);
            PlayerPrefs.Save();
            saveManager?.SetStartSkillForClass(cls, skillId);
        }

        public static string CycleStartSkillForClass(Domain.Save.UnifiedSaveManager saveManager, CharacterClassType cls, string currentSkillId, out string displayName)
        {
            var options = StartSkillSelectorView.GetOptionsForClass(cls);
            int curIdx = 0;
            for (int i = 0; i < options.Length; i++)
            {
                if (options[i].Id == currentSkillId) { curIdx = i; break; }
            }
            var next = options[(curIdx + 1) % options.Length];
            SaveStartSkillForClass(saveManager, cls, next.Id);
            displayName = next.Name;
            return next.Id;
        }

        public static void QuitApplication()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
