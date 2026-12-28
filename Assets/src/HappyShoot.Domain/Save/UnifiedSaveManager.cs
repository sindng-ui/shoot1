using System;
using System.Collections.Generic;
using HappyShoot.Domain.Common;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.Forge;
using HappyShoot.Domain.Meta;
using HappyShoot.Domain.Progression;
using HappyShoot.Domain.Skills;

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
            if (_data.Forge.RuneTranscendenceLevels == null) _data.Forge.RuneTranscendenceLevels = new SerializableDict();
            if (_data.Forge.RuneSlotBindings == null) _data.Forge.RuneSlotBindings = new SerializableStringDict();
            if (_data.MetaUpgradeLevels == null) _data.MetaUpgradeLevels = new SerializableDict();
            if (_data.UnlockedAchievementIds == null) _data.UnlockedAchievementIds = new List<string>();
            if (_data.ClaimedAchievementIds == null) _data.ClaimedAchievementIds = new List<string>();
            if (_data.UnlockedRelicIds == null) _data.UnlockedRelicIds = new List<string>();
            if (_data.BestiaryKills == null) _data.BestiaryKills = new SerializableDict();
            if (_data.DiscoveredEvolutionIds == null) _data.DiscoveredEvolutionIds = new List<string>();

            // Schema v3 -> v4 migration: ensure starter relics are unlocked & unlock Ascension 1 if Act 1 cleared
            for (int i = 0; i < LevelDesign.RelicIds.StarterIds.Length; i++)
            {
                string id = LevelDesign.RelicIds.StarterIds[i];
                if (!_data.UnlockedRelicIds.Contains(id)) _data.UnlockedRelicIds.Add(id);
            }
            if (_data.HighestClearedAct >= 1 && _data.HighestAscensionUnlocked < 1)
            {
                _data.HighestAscensionUnlocked = 1;
            }

            // Schema v2 -> v3 forward migration: veteran saves with ClearCount >= 1 retain Act 2 & Endless unlock
            if (_data.SkillTree.ClearCount >= 1)
            {
                if (_data.HighestClearedAct < 1) _data.HighestClearedAct = 1;
                if (_data.Act1ClearCount < _data.SkillTree.ClearCount)
                    _data.Act1ClearCount = _data.SkillTree.ClearCount;
            }

            // Legacy pre-v5 migration: migrate frost_nova rune binding -> blizzard & reset legacy start skill
            if (_data.SchemaVersion < UnifiedSaveData.CurrentSchemaVersion)
            {
                MigrateLegacyFrostNovaBindings();
            }

            if (string.IsNullOrEmpty(_data.SelectedWizardStartSkill) || !HeroClassCatalog.IsValidStartSkillForClass(CharacterClassType.Wizard, _data.SelectedWizardStartSkill))
                _data.SelectedWizardStartSkill = SkillIds.Fireball;
            if (string.IsNullOrEmpty(_data.SelectedWarriorStartSkill) || !HeroClassCatalog.IsValidStartSkillForClass(CharacterClassType.Warrior, _data.SelectedWarriorStartSkill))
                _data.SelectedWarriorStartSkill = SkillIds.Slash;
            if (string.IsNullOrEmpty(_data.SelectedRangerStartSkill) || !HeroClassCatalog.IsValidStartSkillForClass(CharacterClassType.Ranger, _data.SelectedRangerStartSkill))
                _data.SelectedRangerStartSkill = SkillIds.Bow;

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

            MigrateLegacyFrostNovaBindings();
            EnsureIntegrityAndMigrateSchema();
            _sharedMetaRuntime = _data.GetOrSyncRuntimeMetaShop();
            Save();
        }

        private void MigrateLegacyFrostNovaBindings()
        {
            string legacyFrostRune = _data.Forge.GetEquippedRuneId(SkillIds.FrostNova);
            if (!string.IsNullOrEmpty(legacyFrostRune))
            {
                if (string.IsNullOrEmpty(_data.Forge.GetEquippedRuneId(SkillIds.Blizzard)))
                    _data.Forge.SetEquippedRune(SkillIds.Blizzard, legacyFrostRune);
                _data.Forge.ClearEquippedRune(SkillIds.FrostNova);
            }
            if (string.IsNullOrEmpty(_data.SelectedWizardStartSkill) || _data.SelectedWizardStartSkill == SkillIds.FrostNova)
                _data.SelectedWizardStartSkill = SkillIds.Fireball;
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

        public void SetStartingPreferences(CharacterClassType classType, string startSkill)
        {
            _data.SelectedStartingClass = (int)classType;
            if (!string.IsNullOrEmpty(startSkill))
            {
                if (HeroClassCatalog.IsValidStartSkillForClass(classType, startSkill)) AssignStartSkillField(classType, startSkill);
                else if (HeroClassCatalog.IsValidStartSkillForClass(CharacterClassType.Wizard, startSkill)) _data.SelectedWizardStartSkill = startSkill;
            }
            Save();
        }

        public string GetStartSkillForClass(CharacterClassType classType)
        {
            string saved = classType switch
            {
                CharacterClassType.Warrior => _data.SelectedWarriorStartSkill,
                CharacterClassType.Ranger => _data.SelectedRangerStartSkill,
                _ => _data.SelectedWizardStartSkill
            };
            if (HeroClassCatalog.IsValidStartSkillForClass(classType, saved)) return saved;
            return HeroClassCatalog.Get(classType).DefaultStartSkillId;
        }

        public void SetStartSkillForClass(CharacterClassType classType, string skillId)
        {
            if (!HeroClassCatalog.IsValidStartSkillForClass(classType, skillId)) return;
            AssignStartSkillField(classType, skillId);
            Save();
        }

        private void AssignStartSkillField(CharacterClassType classType, string skillId)
        {
            switch (classType)
            {
                case CharacterClassType.Warrior: _data.SelectedWarriorStartSkill = skillId; break;
                case CharacterClassType.Ranger: _data.SelectedRangerStartSkill = skillId; break;
                default: _data.SelectedWizardStartSkill = skillId; break;
            }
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
            return string.IsNullOrEmpty(_data.SelectedWizardStartSkill) ? SkillIds.Fireball : _data.SelectedWizardStartSkill;
        }

        public bool IsEndlessUnlocked => _data != null && (_data.HighestClearedAct >= 1 || _data.SkillTree.ClearCount >= 1);

        public bool IsActUnlocked(GameAct act)
        {
            if (_data == null) return act == GameAct.Act1;
            int cleared = Math.Max(_data.HighestClearedAct, _data.SkillTree.ClearCount >= 1 ? 1 : 0);
            return act switch
            {
                GameAct.Act1 => true,
                GameAct.Act2 => cleared >= 1,
                GameAct.Act3 => cleared >= 2,
                GameAct.Act4 => cleared >= 3,
                _ => true
            };
        }

        public int GetActClearCount(GameAct act)
        {
            if (_data == null) return 0;
            return act switch
            {
                GameAct.Act1 => _data.Act1ClearCount,
                GameAct.Act2 => _data.Act2ClearCount,
                GameAct.Act3 => _data.Act3ClearCount,
                GameAct.Act4 => _data.Act4ClearCount,
                _ => 0
            };
        }

        public void RecordActClear(GameAct act)
        {
            if (_data == null) return;
            switch (act)
            {
                case GameAct.Act1: _data.Act1ClearCount++; break;
                case GameAct.Act2: _data.Act2ClearCount++; break;
                case GameAct.Act3: _data.Act3ClearCount++; break;
                case GameAct.Act4: _data.Act4ClearCount++; break;
            }
            if ((int)act > _data.HighestClearedAct)
            {
                _data.HighestClearedAct = (int)act;
            }
            Save();
        }

        public bool RecordEndlessRun(float survivalSeconds, int waveReached, int kills)
        {
            if (_data == null) return false;
            bool isNewBest = false;
            if (survivalSeconds > _data.EndlessBestTimeSeconds)
            {
                _data.EndlessBestTimeSeconds = survivalSeconds;
                isNewBest = true;
            }
            if (waveReached > _data.EndlessBestWave)
            {
                _data.EndlessBestWave = waveReached;
                isNewBest = true;
            }
            if (kills > _data.EndlessBestKills)
            {
                _data.EndlessBestKills = kills;
                isNewBest = true;
            }
            Save();
            return isNewBest;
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
            _data.Forge.RuneTranscendenceLevels?.Clear();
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
            _data.SelectedWizardStartSkill = SkillIds.Fireball;
            _data.SelectedWarriorStartSkill = SkillIds.Slash;
            _data.SelectedRangerStartSkill = SkillIds.Bow;
            _data.TotalRunsPlayed = 0;
            _data.TotalKillsLifetime = 0;
            _data.BestSurvivalTimeSeconds = 0f;
            _data.TutorialCompleted = false;
            _data.HighestClearedAct = 0;
            _data.Act1ClearCount = 0;
            _data.Act2ClearCount = 0;
            _data.Act3ClearCount = 0;
            _data.Act4ClearCount = 0;
            _data.EndlessBestTimeSeconds = 0f;
            _data.EndlessBestWave = 0;
            _data.EndlessBestKills = 0;
            _data.UnlockedAchievementIds.Clear();
            _data.ClaimedAchievementIds.Clear();
            _data.TotalReactionsLifetime = 0;
            _data.TotalBossesDefeated = 0;
            _data.TotalFieldObjectsActivated = 0;
            _data.TotalSwitchCount = 0;
            _data.HighestAscensionUnlocked = 0;
            _data.SelectedAscensionTier = 0;
            _data.HighestAscensionCleared = 0;
            _data.UnlockedRelicIds.Clear();
            _data.TotalBountiesCompleted = 0;
            _data.TotalProjectilesReflected = 0;
            _data.SelectedEndlessGemBlessing = -1;
            _data.BestiaryKills?.Clear();
            _data.DiscoveredEvolutionIds?.Clear();
            _data.LastDailyChallengeId = "";
            _data.DailyChallengeBestScore = 0;
            _data.DailyChallengeRewardClaimed = false;
            _data.LastWeeklyChallengeId = "";
            _data.WeeklyChallengeBestScore = 0;
            _data.WeeklyChallengeRewardClaimed = false;

            Save();
        }

        public void SetSelectedAscensionTier(int tier)
        {
            int clamped = Math.Clamp(tier, 0, Math.Min(LevelDesign.AscensionContract.MaxTier, _data.HighestAscensionUnlocked));
            _data.SelectedAscensionTier = clamped;
            Save();
        }

        public void RecordAscensionClear(int clearedTier)
        {
            int t = Math.Clamp(clearedTier, 0, LevelDesign.AscensionContract.MaxTier);
            if (t > _data.HighestAscensionCleared) _data.HighestAscensionCleared = t;
            int nextUnlock = Math.Min(LevelDesign.AscensionContract.MaxTier, Math.Max(_data.HighestAscensionUnlocked, t + 1));
            _data.HighestAscensionUnlocked = nextUnlock;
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
                if (data != null && !ReferenceEquals(_owner._data.SkillTree, data)) _owner._data.SkillTree = data;
                _owner.SyncSkillTreeGoldToMeta();
                _owner.Save();
            }
        }

        private sealed class MetaShopStorageAdapter : ISaveStorage
        {
            private readonly UnifiedSaveManager _owner;
            public MetaShopStorageAdapter(UnifiedSaveManager owner) => _owner = owner;
            public MetaUpgradeSaveData Load() => _owner._sharedMetaRuntime = _owner._data.GetOrSyncRuntimeMetaShop();
            public void Save(MetaUpgradeSaveData data) { _owner._data.FlushRuntimeMetaShop(data); _owner.Save(); }
        }
    }
}
