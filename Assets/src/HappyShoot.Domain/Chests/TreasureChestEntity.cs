using System;
using System.Collections.Generic;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.Leveling;
using HappyShoot.Domain.Pool;
using HappyShoot.Domain.Spatial;

namespace HappyShoot.Domain.Chests
{
    /// <summary>
    /// Pure C# Treasure Chest entity dropped by bosses or elites.
    /// </summary>
    public class TreasureChestEntity : ISpatialEntity, IPoolable
    {
        public int Id { get; private set; }
        public Vector2D Position { get; private set; }
        public float Radius { get; set; } = 0.6f;
        public bool IsActive { get; private set; }
        public bool IsOpened { get; private set; }
        public int BonusGold { get; private set; } = 50;

        private EventBus _eventBus;

        public TreasureChestEntity()
        {
            IsActive = false;
        }

        public void Initialize(int id, Vector2D position, int bonusGold = 50, EventBus eventBus = null)
        {
            Id = id;
            Position = position;
            BonusGold = bonusGold;
            _eventBus = eventBus;
            IsOpened = false;
            IsActive = true;

            _eventBus?.Publish(new TreasureChestSpawnedEvent(Id, Position));
        }

        public void OnSpawn()
        {
            IsActive = true;
        }

        public void OnDespawn()
        {
            IsActive = false;
            _eventBus = null;
        }

        /// <summary>
        /// Opens the chest, rolling 1-5 instant skill rewards and granting bonus gold.
        /// </summary>
        public IReadOnlyList<SkillRewardOption> Open(PlayerEntity player, SkillRewardManager rewardManager, int rewardCount = 3)
        {
            return OpenInternal(player, rewardManager, Math.Clamp(rewardCount, 1, 5), jackpotTier: Math.Clamp(rewardCount, 1, 5), isChestRoll: true);
        }

        /// <summary>
        /// Opens the chest with a Vampire-Survivors style 1 / 3 / 5-star Jackpot Roulette roll!
        /// 45% Standard (1), 40% Triple (3), 15% MEGA JACKPOT (5) + scaled gold bonus.
        /// </summary>
        public IReadOnlyList<SkillRewardOption> OpenJackpot(PlayerEntity player, SkillRewardManager rewardManager, Random rng = null, int forcedTier = 0)
        {
            int tier = forcedTier;
            if (tier != 1 && tier != 3 && tier != 5)
            {
                var r = rng ?? new Random();
                int roll = r.Next(100);
                tier = roll < 45 ? 1 : (roll < 85 ? 3 : 5);
            }

            if (tier == 5) BonusGold = (int)Math.Round(BonusGold * 2.0f);
            else if (tier == 3) BonusGold = (int)Math.Round(BonusGold * 1.25f);

            return OpenInternal(player, rewardManager, tier, jackpotTier: tier, isChestRoll: true);
        }

        private IReadOnlyList<SkillRewardOption> OpenInternal(
            PlayerEntity player,
            SkillRewardManager rewardManager,
            int rewardCount,
            int jackpotTier,
            bool isChestRoll)
        {
            if (!IsActive || IsOpened) return Array.Empty<SkillRewardOption>();

            IsOpened = true;
            IsActive = false;

            var rewards = rewardManager != null && player != null
                ? rewardManager.RollRewards(player, count: rewardCount, excludeIds: null, playerLevel: 99, isChestRoll: isChestRoll)
                : new List<SkillRewardOption>();

            // Automatically apply rewards to player
            if (rewardManager != null && player != null)
            {
                for (int i = 0; i < rewards.Count; i++)
                {
                    rewardManager.ApplyReward(player, rewards[i]);
                }
            }

            _eventBus?.Publish(new TreasureChestOpenedEvent(Id, rewards, BonusGold, jackpotTier));
            return rewards;
        }
    }
}
