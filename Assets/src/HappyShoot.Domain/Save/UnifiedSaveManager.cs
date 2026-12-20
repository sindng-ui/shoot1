using System;
using HappyShoot.Domain.Common;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Forge;
using HappyShoot.Domain.Meta;
using HappyShoot.Domain.Progression;

namespace HappyShoot.Domain.Save
{
    /// <summary>
    /// Single-source-of-truth save coordinator consolidating SkillTree, Magic Forge,
    /// MetaShop (shared expedition upgrades), starting preferences, and lifetime stats.
    /// Provides backward-compatible storage adapters with unified single gold wallet sync.
    /// </summary>
    public class UnifiedSaveManager
    {
        private readonly IUnifiedSaveStorage _storage;
        private UnifiedSaveData _data;
        private MetaUpgradeSaveData _sharedMetaRuntime;

        public UnifiedSaveData Data => _data;
        public event Action OnSaved;

        public UnifiedSaveManager(IUnifiedSaveStorage storage)
        {
            _storage = storage ?? throw new ArgumentNullException(nameof(storage));
            _data = _storage.Load() ?? new UnifiedSaveData();
            EnsureIntegrityAndMigrateSchema();
            _sharedMetaRuntime = _data.GetOrSyncRuntimeMetaShop();
        }

        public bool HasExistingSave => _storage.HasSave();

        /// <summary>
        /// Ensures all sub-containers exist and applies forward schema migrations
        /// (e.g., migrating legacy "frost_nova" rune slot binding to "blizzard").
        /// </summary>
        private void EnsureIntegrityAndMigrateSchema()
        {
            if (_data == null) _data = new UnifiedSaveData();
            if (_data.SkillTree == null) _data.SkillTree = new SkillTreeSaveData();
            if (_data.SkillTree.NodeLevels == null) _data.SkillTree.NodeLevels = new SerializableDict();
            if (_data.Forge == null) _data.Forge = new ForgeSaveData();
            if (_data.Forge.RuneLevels == null) _data.Forge.RuneLevels = new SerializableDict();
            if (_data.Forge.RuneSlotBindings == null) _data.Forge.RuneSlotBindings = new SerializableStringDict();
            if (_data.MetaUpgradeLevels == null) _data.MetaUpgradeLevels = new SerializableDict();

            // Migrate legacy frost_nova rune binding -> blizzard if blizzard is unbound
            string legacyFrostRune = _data.Forge.GetEquippedRuneId("frost_nova");
            if (!string.IsNullOrEmpty(legacyFrostRune))
            {
                if (string.IsNullOrEmpty(_data.Forge.GetEquippedRuneId("blizzard")))
                {
                    _data.Forge.SetEquippedRune("blizzard", legacyFrostRune);
                }
                _data.Forge.ClearEquippedRune("frost_nova");
            }

            if (string.IsNullOrEmpty(_data.SelectedWizardStartSkill) || _data.SelectedWizardStartSkill == "frost_nova")
            {
                _data.SelectedWizardStartSkill = "fireball";
            }

            // Veteran players with prior clears or multiple runs skip first-run tutorial automatically
            if (!_data.TutorialCompleted && (_data.SkillTree.ClearCount >= 1 || _data.TotalRunsPlayed >= 2))
            {
                _data.TutorialCompleted = true;
            }

            _data.SchemaVersion = UnifiedSaveData.CurrentSchemaVersion;
        }

        /// <summary>
        /// Merges legacy v1 PlayerPrefs payloads into unified schema v2 without data loss.
        /// </summary>
        public void MigrateFromLegacy(
            SkillTreeSaveData legacyTree,
            ForgeSaveData legacyForge,
            MetaUpgradeSaveData legacyMeta,
            string legacyStartSkill = null)
        {
            if (legacyTree != null)
            {
                _data.SkillTree.GoldCount = Math.Max(_data.SkillTree.GoldCount, legacyTree.GoldCount);
                _data.SkillTree.RubyCount = Math.Max(_data.SkillTree.RubyCount, legacyTree.RubyCount);
                _data.SkillTree.EmeraldCount = Math.Max(_data.SkillTree.EmeraldCount, legacyTree.EmeraldCount);
                _data.SkillTree.AmethystCount = Math.Max(_data.SkillTree.AmethystCount, legacyTree.AmethystCount);
                _data.SkillTree.ClearCount = Math.Max(_data.SkillTree.ClearCount, legacyTree.ClearCount);

                if (legacyTree.WarriorBranch != 0) _data.SkillTree.WarriorBranch = legacyTree.WarriorBranch;
                if (legacyTree.RangerBranch != 0) _data.SkillTree.RangerBranch = legacyTree.RangerBranch;
                if (legacyTree.WizardBranch != 0) _data.SkillTree.WizardBranch = legacyTree.WizardBranch;

                if (legacyTree.NodeLevels != null)
                {
                    for (int i = 0; i < legacyTree.NodeLevels.Keys.Count; i++)
                    {
                        string k = legacyTree.NodeLevels.Keys[i];
                        int v = legacyTree.NodeLevels.Values[i];
                        if (!string.IsNullOrEmpty(k) && v > _data.SkillTree.GetNodeLevel(k))
                        {
                            _data.SkillTree.SetNodeLevel(k, v);
                        }
                    }
                }
            }

            if (legacyForge != null)
            {
                if (legacyForge.RuneLevels != null)
                {
                    for (int i = 0; i < legacyForge.RuneLevels.Keys.Count; i++)
                    {
                        string k = legacyForge.RuneLevels.Keys[i];
                        int v = legacyForge.RuneLevels.Values[i];
                        if (!string.IsNullOrEmpty(k) && v > _data.Forge.GetRuneLevel(k))
                        {
                            _data.Forge.SetRuneLevel(k, v);
                        }
                    }
                }

                if (legacyForge.RuneSlotBindings != null)
                {
                    for (int i = 0; i < legacyForge.RuneSlotBindings.Keys.Count; i++)
                    {
                        string skillId = legacyForge.RuneSlotBindings.Keys[i];
                        string runeId = legacyForge.RuneSlotBindings.Values[i];
                        if (!string.IsNullOrEmpty(skillId) && !string.IsNullOrEmpty(runeId))
                        {
                            _data.Forge.SetEquippedRune(skillId, runeId);
                        }
                    }
                }
            }

            if (legacyMeta != null)
            {
                // Avoid double-counting: take max of SkillTree gold and MetaShop gold
                _data.SkillTree.GoldCount = Math.Max(_data.SkillTree.GoldCount, legacyMeta.TotalGold);
                if (legacyMeta.UpgradeLevels != null)
                {
                    foreach (var kvp in legacyMeta.UpgradeLevels)
                    {
                        if (!string.IsNullOrEmpty(kvp.Key) && kvp.Value > _data.MetaUpgradeLevels.Get(kvp.Key))
                        {
                            _data.MetaUpgradeLevels.Set(kvp.Key, kvp.Value);
                        }
                    }
                }
            }

            if (!string.IsNullOrEmpty(legacyStartSkill))
            {
                _data.SelectedWizardStartSkill = legacyStartSkill;
            }

            EnsureIntegrityAndMigrateSchema();
            _sharedMetaRuntime = _data.GetOrSyncRuntimeMetaShop();
            Save();
        }

        public ISkillTreeStorage CreateSkillTreeStorageAdapter() => new SkillTreeStorageAdapter(this);

        public ISaveStorage CreateMetaShopStorageAdapter() => new MetaShopStorageAdapter(this);

        public Action CreateForgeSaveCallback() => Save;

        public void RecordRunSummary(float survivalSeconds, int kills)
        {
            _data.TotalRunsPlayed++;
            if (kills > 0) _data.TotalKillsLifetime += kills;
            if (survivalSeconds > _data.BestSurvivalTimeSeconds)
            {
                _data.BestSurvivalTimeSeconds = survivalSeconds;
            }
            Save();
        }

        public void SetStartingPreferences(CharacterClassType classType, string wizardStartSkill)
        {
            _data.SelectedStartingClass = (int)classType;
            if (!string.IsNullOrEmpty(wizardStartSkill))
            {
                _data.SelectedWizardStartSkill = wizardStartSkill;
            }
            Save();
        }

        public CharacterClassType GetSelectedStartingClass()
        {
            if (Enum.IsDefined(typeof(CharacterClassType), _data.SelectedStartingClass))
            {
                return (CharacterClassType)_data.SelectedStartingClass;
            }
            return CharacterClassType.Wizard;
        }

        public string GetSelectedWizardStartSkill()
        {
            return string.IsNullOrEmpty(_data.SelectedWizardStartSkill) ? "fireball" : _data.SelectedWizardStartSkill;
        }

        public bool IsTutorialCompleted => _data != null && _data.TutorialCompleted;

        public void MarkTutorialCompleted()
        {
            if (_data == null) return;
            _data.TutorialCompleted = true;
            Save();
        }

        public void ResetTutorial()
        {
            if (_data == null) return;
            _data.TutorialCompleted = false;
            _storage.Save(_data);
            OnSaved?.Invoke();
        }

        /// <summary>
        /// Atomically resets SkillTree, Magic Forge, MetaShop, and run stats in a single commit.
        /// </summary>
        public void ResetAllProgression()
        {
            _data.SkillTree.RubyCount = 0;
            _data.SkillTree.EmeraldCount = 0;
            _data.SkillTree.AmethystCount = 0;
            _data.SkillTree.GoldCount = 0;
            _data.SkillTree.ClearCount = 0;
            _data.SkillTree.NodeLevels.Clear();
            _data.SkillTree.WarriorBranch = 0;
            _data.SkillTree.RangerBranch = 0;
            _data.SkillTree.WizardBranch = 0;

            _data.Forge.RuneLevels.Clear();
            _data.Forge.RuneSlotBindings.Keys.Clear();
            _data.Forge.RuneSlotBindings.Values.Clear();
            _data.Forge.CrystalLevels.Clear();
            _data.Forge.EquippedCrystals.Clear();
            _data.Forge.ReforgeUnlocks.Clear();
            _data.Forge.ActiveReforges.Keys.Clear();
            _data.Forge.ActiveReforges.Values.Clear();

            _data.MetaUpgradeLevels.Clear();
            if (_sharedMetaRuntime != null)
            {
                _sharedMetaRuntime.TotalGold = 0;
                _sharedMetaRuntime.UpgradeLevels.Clear();
            }

            _data.SelectedStartingClass = (int)CharacterClassType.Wizard;
            _data.SelectedWizardStartSkill = "fireball";
            _data.TotalRunsPlayed = 0;
            _data.TotalKillsLifetime = 0;
            _data.BestSurvivalTimeSeconds = 0f;
            _data.TutorialCompleted = false;

            Save();
        }

        public void SyncSkillTreeGoldToMeta()
        {
            if (_sharedMetaRuntime != null && _data?.SkillTree != null)
            {
                _sharedMetaRuntime.TotalGold = _data.SkillTree.GoldCount;
            }
        }

        public void Save()
        {
            EnsureIntegrityAndMigrateSchema();
            SyncSkillTreeGoldToMeta();
            _data.LastSavedUtc = DateTime.UtcNow.ToString("O");
            _data.AppVersion = AppVersion.Current;
            _storage.Save(_data);
            OnSaved?.Invoke();
        }

        private sealed class SkillTreeStorageAdapter : ISkillTreeStorage
        {
            private readonly UnifiedSaveManager _owner;
            public SkillTreeStorageAdapter(UnifiedSaveManager owner) => _owner = owner;

            public SkillTreeSaveData Load() => _owner._data.SkillTree;

            public void Save(SkillTreeSaveData data)
            {
                if (data != null && !ReferenceEquals(_owner._data.SkillTree, data))
                {
                    _owner._data.SkillTree = data;
                }
                _owner.SyncSkillTreeGoldToMeta();
                _owner.Save();
            }
        }

        private sealed class MetaShopStorageAdapter : ISaveStorage
        {
            private readonly UnifiedSaveManager _owner;
            public MetaShopStorageAdapter(UnifiedSaveManager owner) => _owner = owner;

            public MetaUpgradeSaveData Load()
            {
                _owner._sharedMetaRuntime = _owner._data.GetOrSyncRuntimeMetaShop();
                return _owner._sharedMetaRuntime;
            }

            public void Save(MetaUpgradeSaveData data)
            {
                _owner._data.FlushRuntimeMetaShop(data);
                _owner.Save();
            }
        }
    }
}
