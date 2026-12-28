using System;
using System.Collections.Generic;
using HappyShoot.Domain.Common;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Forge;
using HappyShoot.Domain.Meta;
using HappyShoot.Domain.Progression;

namespace HappyShoot.Domain.Save
{
    /// <summary>
    /// Versioned unified persistent save payload consolidating SkillTree, Magic Forge,
    /// MetaShop (Expedition Shared Upgrades), starting preferences, and lifetime stats.
    /// Uses JsonUtility-compatible SerializableDict mirrors for Dictionary fields.
    /// </summary>
    [Serializable]
    public class UnifiedSaveData
    {
        public const int CurrentSchemaVersion = 4;

        public int SchemaVersion = CurrentSchemaVersion;
        public string LastSavedUtc = "";
        public string AppVersion = Common.AppVersion.Current;

        public SkillTreeSaveData SkillTree = new SkillTreeSaveData();
        public ForgeSaveData Forge = new ForgeSaveData();

        // Serializable mirror for MetaUpgradeSaveData.UpgradeLevels (JsonUtility skips Dictionary)
        public SerializableDict MetaUpgradeLevels = new SerializableDict();

        public int SelectedStartingClass = (int)CharacterClassType.Wizard;
        public string SelectedWizardStartSkill = "fireball";
        public string SelectedWarriorStartSkill = "slash";
        public string SelectedRangerStartSkill = "bow";

        public int TotalRunsPlayed;
        public int TotalKillsLifetime;
        public float BestSurvivalTimeSeconds;
        public bool TutorialCompleted = false;

        // Phase 5: 4-Act Campaign Progression, Endless Mode Records, Achievements & Lifetime Stats
        public int HighestClearedAct = 0;
        public int Act1ClearCount = 0;
        public int Act2ClearCount = 0;
        public int Act3ClearCount = 0;
        public int Act4ClearCount = 0;
        public float EndlessBestTimeSeconds = 0f;
        public int EndlessBestWave = 0;
        public int EndlessBestKills = 0;
        public List<string> UnlockedAchievementIds = new List<string>();
        public List<string> ClaimedAchievementIds = new List<string>();
        public int TotalReactionsLifetime = 0;
        public int TotalBossesDefeated = 0;
        public int TotalFieldObjectsActivated = 0;
        public int TotalSwitchCount = 0;

        // Phase 10: Ascension (Calamity Contract), Ancient Relics & Run Bounties
        public int HighestAscensionUnlocked = 0;
        public int SelectedAscensionTier = 0;
        public int HighestAscensionCleared = 0;
        public List<string> UnlockedRelicIds = new List<string>();
        public int TotalBountiesCompleted = 0;
        public int TotalProjectilesReflected = 0;

        // Phase 19: Endless Gem Blessing, Codex & Bestiary, Daily/Weekly Seeded Challenge (Schema v4 Additive)
        public int SelectedEndlessGemBlessing = -1; // -1 = None, 0 = Ruby, 1 = Emerald, 2 = Amethyst
        public SerializableDict BestiaryKills = new SerializableDict();
        public List<string> DiscoveredEvolutionIds = new List<string>();
        public string LastDailyChallengeId = "";
        public int DailyChallengeBestScore = 0;
        public bool DailyChallengeRewardClaimed = false;
        public string LastWeeklyChallengeId = "";
        public int WeeklyChallengeBestScore = 0;
        public bool WeeklyChallengeRewardClaimed = false;

        [NonSerialized]
        private MetaUpgradeSaveData _runtimeMetaShop;

        /// <summary>
        /// Runtime MetaShop save object synchronized with SkillTree.GoldCount and MetaUpgradeLevels.
        /// </summary>
        public MetaUpgradeSaveData GetOrSyncRuntimeMetaShop()
        {
            if (_runtimeMetaShop == null)
            {
                _runtimeMetaShop = new MetaUpgradeSaveData();
            }

            if (SkillTree == null) SkillTree = new SkillTreeSaveData();
            if (MetaUpgradeLevels == null) MetaUpgradeLevels = new SerializableDict();

            _runtimeMetaShop.TotalGold = SkillTree.GoldCount;
            _runtimeMetaShop.UpgradeLevels.Clear();
            for (int i = 0; i < MetaUpgradeLevels.Keys.Count; i++)
            {
                string key = MetaUpgradeLevels.Keys[i];
                if (!string.IsNullOrEmpty(key))
                {
                    _runtimeMetaShop.UpgradeLevels[key] = MetaUpgradeLevels.Values[i];
                }
            }

            return _runtimeMetaShop;
        }

        /// <summary>
        /// Flushes runtime MetaShop dictionary and unified gold back into serializable fields.
        /// </summary>
        public void FlushRuntimeMetaShop(MetaUpgradeSaveData metaShopData)
        {
            if (metaShopData == null) return;
            _runtimeMetaShop = metaShopData;

            if (SkillTree == null) SkillTree = new SkillTreeSaveData();
            if (MetaUpgradeLevels == null) MetaUpgradeLevels = new SerializableDict();

            SkillTree.GoldCount = Math.Max(0, metaShopData.TotalGold);
            MetaUpgradeLevels.Clear();
            if (metaShopData.UpgradeLevels != null)
            {
                foreach (var kvp in metaShopData.UpgradeLevels)
                {
                    if (!string.IsNullOrEmpty(kvp.Key) && kvp.Value > 0)
                    {
                        MetaUpgradeLevels.Set(kvp.Key, kvp.Value);
                    }
                }
            }
        }
    }
}
