using System;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.Leveling;
using HappyShoot.Domain.Session;
using HappyShoot.Domain.Skills;

namespace HappyShoot.Domain.LevelDesign
{
    /// <summary>
    /// Immutable starter draft profile granted when launching Act 2~4 standalone from the Hub
    /// so players enter late-game Acts with authentic build power and immediate draft choices.
    /// </summary>
    public readonly struct ExpeditionStarterProfile
    {
        public static readonly ExpeditionStarterProfile None = new ExpeditionStarterProfile(false, 1, 1, 0, 0, 0);

        public readonly bool HasBoost;
        public readonly int StartingLevel;
        public readonly int TargetStartSkillLevel;
        public readonly int BonusRewardPicks;
        public readonly int BonusRelicCount;
        public readonly int BonusGold;

        public ExpeditionStarterProfile(
            bool hasBoost,
            int startingLevel,
            int targetStartSkillLevel,
            int bonusRewardPicks,
            int bonusRelicCount,
            int bonusGold)
        {
            HasBoost = hasBoost;
            StartingLevel = Math.Max(1, startingLevel);
            TargetStartSkillLevel = Math.Max(1, targetStartSkillLevel);
            BonusRewardPicks = Math.Max(0, bonusRewardPicks);
            BonusRelicCount = Math.Max(0, bonusRelicCount);
            BonusGold = Math.Max(0, bonusGold);
        }
    }

    /// <summary>
    /// Zero-GC summary returned after applying a standalone starter boost to Pure C# Domain state.
    /// Presentation layers inspect BonusRewardPicks to drive UI draft queues cleanly (SRP/DIP).
    /// </summary>
    public readonly struct StarterBoostApplyResult
    {
        public static readonly StarterBoostApplyResult Skipped = new StarterBoostApplyResult(false, ExpeditionStarterProfile.None, 0, 0, 0);

        public readonly bool Applied;
        public readonly ExpeditionStarterProfile Profile;
        public readonly int SkillLevelsGranted;
        public readonly int RelicsEquipped;
        public readonly int BonusGoldGranted;

        public int BonusRewardPicks => Applied ? Profile.BonusRewardPicks : 0;

        public StarterBoostApplyResult(
            bool applied,
            ExpeditionStarterProfile profile,
            int skillLevelsGranted,
            int relicsEquipped,
            int bonusGoldGranted)
        {
            Applied = applied;
            Profile = profile;
            SkillLevelsGranted = skillLevelsGranted;
            RelicsEquipped = relicsEquipped;
            BonusGoldGranted = bonusGoldGranted;
        }
    }

    /// <summary>
    /// OCP / DIP policy interface resolving standalone expedition starter boosts.
    /// </summary>
    public interface IStarterBoostPolicy
    {
        ExpeditionStarterProfile Resolve(GameAct act, GamePlayMode mode, bool isCarryOver, bool isSandbox);
    }

    /// <summary>
    /// Standard data-driven standalone starter boost table (Act 2 Lv.7 / Act 3 Lv.13 / Act 4 Lv.19).
    /// Always returns None for continuous carry-over runs, Act 1, Endless, SideScroll, Hub, or Sandbox.
    /// </summary>
    public sealed class DefaultStarterBoostPolicy : IStarterBoostPolicy
    {
        // Indexed by (int)GameAct (1..4); index 0 unused fallback.
        private static readonly ExpeditionStarterProfile[] ProfilesByAct =
        {
            ExpeditionStarterProfile.None,
            ExpeditionStarterProfile.None,
            new ExpeditionStarterProfile(hasBoost: true, startingLevel: 7,  targetStartSkillLevel: 3, bonusRewardPicks: 3, bonusRelicCount: 0, bonusGold: 120),
            new ExpeditionStarterProfile(hasBoost: true, startingLevel: 13, targetStartSkillLevel: 5, bonusRewardPicks: 5, bonusRelicCount: 1, bonusGold: 250),
            new ExpeditionStarterProfile(hasBoost: true, startingLevel: 19, targetStartSkillLevel: 6, bonusRewardPicks: 6, bonusRelicCount: 2, bonusGold: 400)
        };

        public ExpeditionStarterProfile Resolve(GameAct act, GamePlayMode mode, bool isCarryOver, bool isSandbox)
        {
            if (isCarryOver || isSandbox)
            {
                return ExpeditionStarterProfile.None;
            }

            if (mode != GamePlayMode.BastionDefense
                && mode != GamePlayMode.Act3Volcano
                && mode != GamePlayMode.Act4VoidCitadel)
            {
                return ExpeditionStarterProfile.None;
            }

            int idx = (int)act;
            if ((uint)idx < (uint)ProfilesByAct.Length)
            {
                return ProfilesByAct[idx];
            }
            return ExpeditionStarterProfile.None;
        }
    }

    /// <summary>
    /// Pure C# Domain coordinator applying standalone Act 2~4 starter boosts with zero View dependencies.
    /// </summary>
    public static class ExpeditionStarterBoost
    {
        public static readonly IStarterBoostPolicy DefaultPolicy = new DefaultStarterBoostPolicy();
        private static IStarterBoostPolicy _activePolicy = DefaultPolicy;

        public static IStarterBoostPolicy ActivePolicy
        {
            get => _activePolicy;
            set => _activePolicy = value ?? DefaultPolicy;
        }

        public static void ResetToDefault()
        {
            _activePolicy = DefaultPolicy;
        }

        public static ExpeditionStarterProfile ResolveProfile(GameAct act, GamePlayMode mode, bool isCarryOver, bool isSandbox)
        {
            return _activePolicy.Resolve(act, mode, isCarryOver, isSandbox);
        }

        public static StarterBoostApplyResult ApplyStandaloneBoost(
            GameAct act,
            GamePlayMode mode,
            bool isCarryOver,
            bool isSandbox,
            LevelSystem levelSystem,
            ExpeditionParty party,
            RelicManager relicManager = null,
            FeverGaugeSystem feverSystem = null,
            GameSessionEntity session = null,
            Action<ISkill, int> skillLevelHook = null)
        {
            ExpeditionStarterProfile profile = _activePolicy.Resolve(act, mode, isCarryOver, isSandbox);
            if (!profile.HasBoost)
            {
                return StarterBoostApplyResult.Skipped;
            }

            levelSystem?.Reset(profile.StartingLevel);

            int skillLevelsGranted = 0;
            if (party != null && profile.TargetStartSkillLevel > 1)
            {
                var slots = party.Slots;
                for (int i = 0; i < slots.Count; i++)
                {
                    var slot = slots[i];
                    if (slot == null || !slot.IsUnlocked || slot.Hero == null) continue;
                    if (slot.Hero.Skills == null || slot.Hero.Skills.Count == 0) continue;

                    ISkill startSkill = slot.Hero.Skills[0];
                    if (startSkill == null) continue;

                    while (startSkill.Level < profile.TargetStartSkillLevel && !startSkill.IsMaxLevel)
                    {
                        startSkill.LevelUp();
                        skillLevelHook?.Invoke(startSkill, startSkill.Level);
                        skillLevelsGranted++;
                    }
                    slot.Hero.NotifyLoadoutChanged();
                }
            }

            int relicsEquipped = 0;
            if (relicManager != null && profile.BonusRelicCount > 0)
            {
                PlayerEntity leader = party?.ActiveLeader;
                for (int i = 0; i < profile.BonusRelicCount && relicManager.HasFreeSlot; i++)
                {
                    RelicDefinition rolled = relicManager.RollAvailableRelic();
                    if (rolled == null) break;
                    if (relicManager.TryEquipRelic(rolled.Id, leader, feverSystem))
                    {
                        relicsEquipped++;
                    }
                }
            }

            int goldGranted = 0;
            if (session != null && profile.BonusGold > 0)
            {
                session.AddGold(profile.BonusGold);
                goldGranted = profile.BonusGold;
            }

            return new StarterBoostApplyResult(
                applied: true,
                profile: profile,
                skillLevelsGranted: skillLevelsGranted,
                relicsEquipped: relicsEquipped,
                bonusGoldGranted: goldGranted);
        }
    }
}
