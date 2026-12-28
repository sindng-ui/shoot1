using System;
using System.Collections.Generic;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.Save;

namespace HappyShoot.Domain.Codex
{
    public enum CodexEvolutionMatchState
    {
        None = 0,
        PartialMatch = 1,
        ReadyNow = 2,
        Evolved = 3
    }

    /// <summary>
    /// Capped permanent expedition bonuses unlocked by Bestiary kill milestones (zero inflation).
    /// </summary>
    public readonly struct CodexMilestoneBonuses
    {
        public const float MaxHpCap = 0.12f;
        public const float MaxAttackCap = 0.08f;
        public const float MaxGoldCap = 0.15f;

        public readonly int CompletedMilestones;
        public readonly int TotalMilestones;
        public readonly float MaxHealthBonusRatio;
        public readonly float AttackPowerBonusRatio;
        public readonly float GoldGainBonusRatio;

        public CodexMilestoneBonuses(
            int completedMilestones,
            int totalMilestones,
            float maxHealthBonusRatio,
            float attackPowerBonusRatio,
            float goldGainBonusRatio)
        {
            CompletedMilestones = completedMilestones;
            TotalMilestones = totalMilestones;
            MaxHealthBonusRatio = Math.Clamp(maxHealthBonusRatio, 0f, MaxHpCap);
            AttackPowerBonusRatio = Math.Clamp(attackPowerBonusRatio, 0f, MaxAttackCap);
            GoldGainBonusRatio = Math.Clamp(goldGainBonusRatio, 0f, MaxGoldCap);
        }

        public static CodexMilestoneBonuses Empty => new CodexMilestoneBonuses(0, CodexCatalog.BestiarySpeciesCount * 3, 0f, 0f, 0f);
    }

    /// <summary>
    /// Pure C# 0-GC Codex & Bestiary runtime tracker.
    /// Accumulates monster kills in a fixed int[29] array and flushes atomically to UnifiedSaveData on settlement.
    /// </summary>
    public sealed class CodexProgressTracker
    {
        private readonly int[] _killsByType = new int[CodexCatalog.BestiarySpeciesCount];
        private readonly HashSet<string> _discoveredEvolutions = new HashSet<string>(16);
        private EventBus _eventBus;
        private bool _isDirty;

        public bool IsDirty => _isDirty;
        public int DiscoveredEvolutionCount => _discoveredEvolutions.Count;

        public void LoadFromSave(UnifiedSaveData save)
        {
            Array.Clear(_killsByType, 0, _killsByType.Length);
            _discoveredEvolutions.Clear();
            _isDirty = false;
            if (save == null) return;

            if (save.BestiaryKills != null)
            {
                for (int i = 0; i < save.BestiaryKills.Keys.Count; i++)
                {
                    string key = save.BestiaryKills.Keys[i];
                    int val = save.BestiaryKills.Values[i];
                    if (val <= 0 || string.IsNullOrEmpty(key)) continue;
                    if (Enum.TryParse(key, out MonsterType type))
                    {
                        int idx = (int)type;
                        if ((uint)idx < (uint)_killsByType.Length) _killsByType[idx] = val;
                    }
                }
            }

            if (save.DiscoveredEvolutionIds != null)
            {
                for (int i = 0; i < save.DiscoveredEvolutionIds.Count; i++)
                {
                    string id = save.DiscoveredEvolutionIds[i];
                    if (!string.IsNullOrEmpty(id)) _discoveredEvolutions.Add(id);
                }
            }
        }

        public void FlushToSave(UnifiedSaveData save)
        {
            if (save == null) return;
            if (save.BestiaryKills == null) save.BestiaryKills = new Progression.SerializableDict();
            if (save.DiscoveredEvolutionIds == null) save.DiscoveredEvolutionIds = new List<string>();

            for (int i = 0; i < _killsByType.Length; i++)
            {
                if (_killsByType[i] > 0)
                {
                    save.BestiaryKills.Set(((MonsterType)i).ToString(), _killsByType[i]);
                }
            }

            foreach (var evoId in _discoveredEvolutions)
            {
                if (!save.DiscoveredEvolutionIds.Contains(evoId))
                {
                    save.DiscoveredEvolutionIds.Add(evoId);
                }
            }

            _isDirty = false;
        }

        public void BindEventBus(EventBus bus)
        {
            Unbind();
            _eventBus = bus;
            if (_eventBus == null) return;
            _eventBus.Subscribe<MonsterDiedEvent>(OnMonsterDied);
            _eventBus.Subscribe<SkillEvolvedEvent>(OnSkillEvolved);
        }

        public void Unbind()
        {
            if (_eventBus == null) return;
            _eventBus.Unsubscribe<MonsterDiedEvent>(OnMonsterDied);
            _eventBus.Unsubscribe<SkillEvolvedEvent>(OnSkillEvolved);
            _eventBus = null;
        }

        public void RecordKill(MonsterType type, int amount = 1)
        {
            if (amount <= 0) return;
            int idx = (int)type;
            if ((uint)idx < (uint)_killsByType.Length)
            {
                _killsByType[idx] += amount;
                _isDirty = true;
            }
        }

        public void RecordEvolutionDiscovered(string evolvedSkillId)
        {
            if (string.IsNullOrEmpty(evolvedSkillId)) return;
            if (_discoveredEvolutions.Add(evolvedSkillId))
            {
                _isDirty = true;
            }
        }

        public int GetKillCount(MonsterType type)
        {
            int idx = (int)type;
            return (uint)idx < (uint)_killsByType.Length ? _killsByType[idx] : 0;
        }

        public int GetMilestoneTier(MonsterType type)
        {
            var entry = CodexCatalog.GetBestiaryEntry(type);
            return entry.EvaluateTier(GetKillCount(type));
        }

        public bool IsEvolutionDiscovered(string evolvedSkillId)
        {
            return !string.IsNullOrEmpty(evolvedSkillId) && _discoveredEvolutions.Contains(evolvedSkillId);
        }

        public int GetTotalCompletedMilestones()
        {
            int total = 0;
            for (int i = 0; i < _killsByType.Length; i++)
            {
                total += CodexCatalog.GetBestiaryEntry((MonsterType)i).EvaluateTier(_killsByType[i]);
            }
            return total;
        }

        public CodexMilestoneBonuses ComputeMilestoneBonuses()
        {
            int completed = GetTotalCompletedMilestones();
            int totalPossible = CodexCatalog.BestiarySpeciesCount * 3;
            float hp = Math.Min(CodexMilestoneBonuses.MaxHpCap, completed * 0.0020f);     // +0.20% per milestone, cap +12%
            float ap = Math.Min(CodexMilestoneBonuses.MaxAttackCap, completed * 0.0015f); // +0.15% per milestone, cap +8%
            float gold = Math.Min(CodexMilestoneBonuses.MaxGoldCap, completed * 0.0025f); // +0.25% per milestone, cap +15%
            return new CodexMilestoneBonuses(completed, totalPossible, hp, ap, gold);
        }

        /// <summary>
        /// Bonus A: evaluates live party match status for an Evolution recipe so "ReadyNow!" and
        /// "PartialMatch" recipes auto-sort to the top when opening Codex during pause.
        /// </summary>
        public static CodexEvolutionMatchState EvaluateEvolutionStatus(EvolutionCodexEntry entry, PlayerEntity activeHero)
        {
            if (entry == null || activeHero == null) return CodexEvolutionMatchState.None;
            if (activeHero.HasSkill(entry.EvolvedSkillId)) return CodexEvolutionMatchState.Evolved;

            bool hasBase = activeHero.HasSkill(entry.BaseSkillId);
            bool hasPassive = activeHero.HasPassive(entry.RequiredPassiveId);
            if (hasBase && hasPassive) return CodexEvolutionMatchState.ReadyNow;
            if (hasBase || hasPassive) return CodexEvolutionMatchState.PartialMatch;
            return CodexEvolutionMatchState.None;
        }

        public static void SortEvolutionsForHero(List<EvolutionCodexEntry> buffer, PlayerEntity activeHero)
        {
            if (buffer == null) return;
            buffer.Clear();
            var all = CodexCatalog.Evolutions;
            for (int i = 0; i < all.Count; i++) buffer.Add(all[i]);
            if (activeHero == null) return;

            buffer.Sort((a, b) =>
            {
                int pa = GetSortPriority(EvaluateEvolutionStatus(a, activeHero));
                int pb = GetSortPriority(EvaluateEvolutionStatus(b, activeHero));
                return pb.CompareTo(pa);
            });
        }

        private static int GetSortPriority(CodexEvolutionMatchState state) => state switch
        {
            CodexEvolutionMatchState.ReadyNow => 3,
            CodexEvolutionMatchState.PartialMatch => 2,
            CodexEvolutionMatchState.Evolved => 1,
            _ => 0
        };

        private void OnMonsterDied(MonsterDiedEvent evt) => RecordKill(evt.MonsterType, 1);

        private void OnSkillEvolved(SkillEvolvedEvent evt) => RecordEvolutionDiscovered(evt.EvolvedSkillId);
    }
}
