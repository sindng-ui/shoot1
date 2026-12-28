using System;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.Skills;

namespace HappyShoot.Domain.Leveling
{
    /// <summary>
    /// Manages player level progression, dynamic experience thresholds, and level-up event triggers.
    /// Strictly modular and under 500 lines.
    /// </summary>
    public class LevelSystem
    {
        public int Level { get; private set; } = 1;
        public int CurrentExp { get; private set; } = 0;
        public int RequiredExp => CalculateRequiredExp(Level);
        public float NormalizedProgress => (float)CurrentExp / RequiredExp;

        public ExpConfig Config { get; set; }

        private readonly EventBus _eventBus;

        public event Action<int> OnLevelUp;

        public LevelSystem(EventBus eventBus = null, int startingLevel = 1, ExpConfig config = null)
        {
            _eventBus = eventBus;
            Level = Math.Max(1, startingLevel);
            CurrentExp = 0;
            Config = config;
        }

        public int CalculateRequiredExp(int level)
        {
            int lv = Math.Max(1, level);
            int baseExp = Config != null ? Config.BaseRequiredExp : 4;
            float growth = Config != null ? Config.ExpGrowthFactor : 0.85f;
            float baseCurve = (baseExp + (lv * 4.0f) + (lv * lv * 1.5f)) * growth;

            // Phase 10: 3-tier S-curve pacing (Lv1-6 hook preserved, Lv7-18 strategy ramp, Lv19+ breakthrough)
            float tierMult = 1.0f;
            if (lv >= 7 && lv <= 18)
            {
                tierMult = 1.0f + ((lv - 6) * 0.08f);
            }
            else if (lv > 18)
            {
                tierMult = 1.96f + ((lv - 18) * 0.10f);
            }

            return Math.Max(1, (int)Math.Round(baseCurve * tierMult));
        }

        public static int GetPacingTier(int level)
        {
            if (level <= 6) return 1;
            if (level <= 18) return 2;
            return 3;
        }

        /// <summary>
        /// Adds experience, handling multiple sequential level-ups and carrying over overflow.
        /// </summary>
        public void AddExp(int amount)
        {
            if (amount <= 0) return;

            CurrentExp += amount;
            _eventBus?.Publish(new ExpGainedEvent(amount, CurrentExp, RequiredExp));

            while (CurrentExp >= RequiredExp)
            {
                CurrentExp -= RequiredExp;
                Level++;

                OnLevelUp?.Invoke(Level);
                _eventBus?.Publish(new PlayerLevelUpEvent(Level));
            }
        }

        /// <summary>
        /// Resets level and experience back to starting level for zero-reload run restarts or Hub return.
        /// </summary>
        public void Reset(int startingLevel = 1)
        {
            Level = Math.Max(1, startingLevel);
            CurrentExp = 0;
            _eventBus?.Publish(new ExpGainedEvent(0, CurrentExp, RequiredExp));
        }
    }
}
