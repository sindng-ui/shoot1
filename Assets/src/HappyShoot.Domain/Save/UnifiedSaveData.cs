using System;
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
        public const int CurrentSchemaVersion = 2;

        public int SchemaVersion = CurrentSchemaVersion;
        public string LastSavedUtc = "";
        public string AppVersion = Common.AppVersion.Current;

        public SkillTreeSaveData SkillTree = new SkillTreeSaveData();
        public ForgeSaveData Forge = new ForgeSaveData();

        // Serializable mirror for MetaUpgradeSaveData.UpgradeLevels (JsonUtility skips Dictionary)
        public SerializableDict MetaUpgradeLevels = new SerializableDict();

        public int SelectedStartingClass = (int)CharacterClassType.Wizard;
        public string SelectedWizardStartSkill = "fireball";

        public int TotalRunsPlayed;
        public int TotalKillsLifetime;
        public float BestSurvivalTimeSeconds;
        public bool TutorialCompleted = false;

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
