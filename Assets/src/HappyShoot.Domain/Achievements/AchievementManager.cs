using System;
using System.Collections.Generic;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.Progression;
using HappyShoot.Domain.Save;
using HappyShoot.Domain.Session;
using HappyShoot.Domain.Stats;

namespace HappyShoot.Domain.Achievements
{
    /// <summary>
    /// Event-driven Pure C# Achievement manager persisting unlocked/claimed milestones in UnifiedSaveManager.
    /// Zero per-frame polling; batches disk saves on unlock, claim, or run end.
    /// </summary>
    public sealed class AchievementManager
    {
        private readonly UnifiedSaveManager _saveManager;
        private readonly EventBus _eventBus;

        private int _runReactions;
        private int _runSwitches;
        private int _runEvolutions;
        private int _runKills;

        public int UnclaimedCount
        {
            get
            {
                var data = _saveManager?.Data;
                if (data == null || data.UnlockedAchievementIds == null) return 0;
                int count = 0;
                for (int i = 0; i < data.UnlockedAchievementIds.Count; i++)
                {
                    string id = data.UnlockedAchievementIds[i];
                    if (!data.ClaimedAchievementIds.Contains(id)) count++;
                }
                return count;
            }
        }

        public AchievementManager(UnifiedSaveManager saveManager, EventBus eventBus = null)
        {
            _saveManager = saveManager ?? throw new ArgumentNullException(nameof(saveManager));
            _eventBus = eventBus;

            if (_eventBus != null)
            {
                _eventBus.Subscribe<MonsterDiedEvent>(OnMonsterDied);
                _eventBus.Subscribe<ElementalReactionTriggeredEvent>(OnReactionTriggered);
                _eventBus.Subscribe<LeaderSwitchedEvent>(OnLeaderSwitched);
                _eventBus.Subscribe<SkillEvolvedEvent>(OnSkillEvolved);
                _eventBus.Subscribe<FieldObjectActivatedEvent>(OnFieldObjectActivated);
                _eventBus.Subscribe<BossDiedEvent>(OnBossDied);
            }
        }

        public void Dispose()
        {
            if (_eventBus == null) return;
            _eventBus.Unsubscribe<MonsterDiedEvent>(OnMonsterDied);
            _eventBus.Unsubscribe<ElementalReactionTriggeredEvent>(OnReactionTriggered);
            _eventBus.Unsubscribe<LeaderSwitchedEvent>(OnLeaderSwitched);
            _eventBus.Unsubscribe<SkillEvolvedEvent>(OnSkillEvolved);
            _eventBus.Unsubscribe<FieldObjectActivatedEvent>(OnFieldObjectActivated);
            _eventBus.Unsubscribe<BossDiedEvent>(OnBossDied);
        }

        public void ResetRunCounters()
        {
            _runReactions = 0;
            _runSwitches = 0;
            _runEvolutions = 0;
            _runKills = 0;
        }

        public bool IsUnlocked(string id) => _saveManager.Data.UnlockedAchievementIds.Contains(id);
        public bool IsClaimed(string id) => _saveManager.Data.ClaimedAchievementIds.Contains(id);

        private void OnMonsterDied(MonsterDiedEvent evt)
        {
            _runKills++;
            int lifetimeKills = _saveManager.Data.TotalKillsLifetime + _runKills;
            CheckThreshold("first_blood", lifetimeKills);
            CheckThreshold("slayer_1000", lifetimeKills);
            CheckThreshold("slayer_5000", lifetimeKills);
        }

        private void OnReactionTriggered(ElementalReactionTriggeredEvent evt)
        {
            _runReactions++;
            _saveManager.Data.TotalReactionsLifetime++;
            CheckThreshold("reaction_novice", _runReactions);
            CheckThreshold("reaction_master", _saveManager.Data.TotalReactionsLifetime);
        }

        private void OnLeaderSwitched(LeaderSwitchedEvent evt)
        {
            _runSwitches++;
            _saveManager.Data.TotalSwitchCount++;
            CheckThreshold("tag_master", _runSwitches);
        }

        private void OnSkillEvolved(SkillEvolvedEvent evt)
        {
            _runEvolutions++;
            CheckThreshold("evolution_awakened", _runEvolutions);
        }

        private void OnFieldObjectActivated(FieldObjectActivatedEvent evt)
        {
            _saveManager.Data.TotalFieldObjectsActivated++;
            CheckThreshold("field_tactician", _saveManager.Data.TotalFieldObjectsActivated);
        }

        private void OnBossDied(BossDiedEvent evt)
        {
            _saveManager.Data.TotalBossesDefeated++;
        }

        /// <summary>
        /// Evaluates campaign clears, endless survival milestones, and run damage thresholds (call on run end / wave milestone).
        /// </summary>
        public void EvaluateProgress(GameSessionEntity session = null, DamageMeterTracker meter = null)
        {
            var data = _saveManager.Data;
            int totalKills = data.TotalKillsLifetime + _runKills;
            CheckThreshold("first_blood", totalKills);
            CheckThreshold("slayer_1000", totalKills);
            CheckThreshold("slayer_5000", totalKills);
            CheckThreshold("reaction_novice", _runReactions);
            CheckThreshold("reaction_master", data.TotalReactionsLifetime);
            CheckThreshold("tag_master", _runSwitches);
            CheckThreshold("field_tactician", data.TotalFieldObjectsActivated);

            CheckThreshold("act1_conqueror", Math.Max(data.Act1ClearCount, data.SkillTree.ClearCount));
            CheckThreshold("act2_defender", data.Act2ClearCount);
            CheckThreshold("act3_volcano", data.Act3ClearCount);
            CheckThreshold("act4_void", data.Act4ClearCount);

            float endlessSec = data.EndlessBestTimeSeconds;
            if (session != null && session.IsEndlessMode && session.ElapsedTime > endlessSec)
            {
                endlessSec = session.ElapsedTime;
            }
            CheckThreshold("endless_5min", (int)endlessSec);
            CheckThreshold("endless_10min", (int)endlessSec);

            if (meter != null)
            {
                CheckThreshold("dps_legend", (int)meter.TotalDamage);
            }
        }

        public bool ClaimReward(string achievementId, SkillTreeManager wallet)
        {
            if (string.IsNullOrEmpty(achievementId) || wallet == null) return false;
            var def = AchievementRegistry.FindById(achievementId);
            if (def == null) return false;
            if (!IsUnlocked(achievementId) || IsClaimed(achievementId)) return false;

            _saveManager.Data.ClaimedAchievementIds.Add(achievementId);
            CreditReward(def, wallet);
            _saveManager.Save();
            return true;
        }

        public (int claimedCount, int totalGold, int totalGems) ClaimAllRewards(SkillTreeManager wallet)
        {
            if (wallet == null) return (0, 0, 0);

            int claimed = 0;
            int gold = 0;
            int gems = 0;
            var all = AchievementRegistry.All;
            for (int i = 0; i < all.Count; i++)
            {
                var def = all[i];
                if (IsUnlocked(def.Id) && !IsClaimed(def.Id))
                {
                    _saveManager.Data.ClaimedAchievementIds.Add(def.Id);
                    CreditReward(def, wallet);
                    claimed++;
                    gold += def.RewardGold;
                    gems += def.RewardRuby + def.RewardEmerald + def.RewardAmethyst;
                }
            }

            if (claimed > 0) _saveManager.Save();
            return (claimed, gold, gems);
        }

        public List<AchievementProgressSnapshot> BuildSnapshots(DamageMeterTracker activeMeter = null)
        {
            var all = AchievementRegistry.All;
            var result = new List<AchievementProgressSnapshot>(all.Count);
            var data = _saveManager.Data;

            for (int i = 0; i < all.Count; i++)
            {
                var def = all[i];
                bool unlocked = IsUnlocked(def.Id);
                bool claimed = IsClaimed(def.Id);
                int cur = GetCurrentProgressValue(def.Id, data, activeMeter);
                if (unlocked && cur < def.TargetValue) cur = def.TargetValue;
                result.Add(new AchievementProgressSnapshot(def, Math.Min(cur, def.TargetValue), unlocked, claimed));
            }
            return result;
        }

        private int GetCurrentProgressValue(string id, UnifiedSaveData data, DamageMeterTracker meter) => id switch
        {
            "first_blood" or "slayer_1000" or "slayer_5000" => data.TotalKillsLifetime + _runKills,
            "reaction_novice" => _runReactions,
            "reaction_master" => data.TotalReactionsLifetime,
            "tag_master" => _runSwitches,
            "evolution_awakened" => _runEvolutions,
            "field_tactician" => data.TotalFieldObjectsActivated,
            "act1_conqueror" => Math.Max(data.Act1ClearCount, data.SkillTree.ClearCount),
            "act2_defender" => data.Act2ClearCount,
            "act3_volcano" => data.Act3ClearCount,
            "act4_void" => data.Act4ClearCount,
            "endless_5min" or "endless_10min" => (int)data.EndlessBestTimeSeconds,
            "dps_legend" => meter != null ? (int)meter.TotalDamage : 0,
            _ => 0
        };

        private bool CheckThreshold(string id, int currentValue)
        {
            if (IsUnlocked(id)) return false;
            var def = AchievementRegistry.FindById(id);
            if (def == null || currentValue < def.TargetValue) return false;

            _saveManager.Data.UnlockedAchievementIds.Add(id);
            _saveManager.Save();
            _eventBus?.Publish(new AchievementUnlockedEvent(def.Id, def.Title, def.Description, def.IconKey, def.RewardGold));
            _eventBus?.Publish(new PlaySoundEvent(SoundEffectType.LevelUp, 0.90f));
            return true;
        }

        private static void CreditReward(AchievementDefinition def, SkillTreeManager wallet)
        {
            if (def.RewardGold > 0) wallet.AddGold(def.RewardGold);
            if (def.RewardRuby > 0) wallet.AddGems(GemType.Ruby, def.RewardRuby);
            if (def.RewardEmerald > 0) wallet.AddGems(GemType.Emerald, def.RewardEmerald);
            if (def.RewardAmethyst > 0) wallet.AddGems(GemType.Amethyst, def.RewardAmethyst);
        }
    }
}
