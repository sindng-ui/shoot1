using System;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.Progression;

namespace HappyShoot.Domain.Combat
{
    public enum BossFinisherKind
    {
        None = 0,
        GroggyBreakFinisher = 1,
        FeverFinisher = 2,
        TranscendentFinisher = 3
    }

    public readonly struct BossFinisherOutcome
    {
        public readonly BossFinisherKind Kind;
        public readonly int BonusGemCount;
        public readonly GemType BonusGemType;
        public readonly float FeverRefundPercent;

        public bool IsTriggered => Kind != BossFinisherKind.None;

        public BossFinisherOutcome(
            BossFinisherKind kind,
            int bonusGemCount,
            GemType bonusGemType,
            float feverRefundPercent)
        {
            Kind = kind;
            BonusGemCount = bonusGemCount;
            BonusGemType = bonusGemType;
            FeverRefundPercent = feverRefundPercent;
        }
    }

    /// <summary>
    /// Zero-GC Pure Domain resolver for Killer Feature #2 (Boss Break/Fever Finisher Cut-in + Bonus Gem)
    /// and Bonus B (Transcendent Finisher when Groggy + Fever overlap).
    /// </summary>
    public static class BossFinisherResolver
    {
        public const float TranscendentFeverRefundPercent = 35.0f;

        public static BossFinisherOutcome Evaluate(BossDiedEvent diedEvt, bool isFeverActive, int seedOrRoll)
        {
            BossFinisherKind kind;
            int bonusGems;
            float feverRefund = 0f;

            if (diedEvt.WasGroggy && isFeverActive)
            {
                kind = BossFinisherKind.TranscendentFinisher;
                bonusGems = 2;
                feverRefund = TranscendentFeverRefundPercent;
            }
            else if (diedEvt.WasGroggy)
            {
                kind = BossFinisherKind.GroggyBreakFinisher;
                bonusGems = 1;
            }
            else if (isFeverActive)
            {
                kind = BossFinisherKind.FeverFinisher;
                bonusGems = 1;
            }
            else
            {
                return default;
            }

            int safeRoll = seedOrRoll == int.MinValue ? 0 : Math.Abs(seedOrRoll);
            GemType gemType = (GemType)(safeRoll % 3);
            return new BossFinisherOutcome(kind, bonusGems, gemType, feverRefund);
        }

        public static BossFinisherOutcome TryExecuteFinisher(
            BossDiedEvent diedEvt,
            bool isFeverActive,
            EventBus eventBus,
            int seedOrRoll)
        {
            BossFinisherOutcome outcome = Evaluate(diedEvt, isFeverActive, seedOrRoll);
            if (!outcome.IsTriggered)
            {
                return outcome;
            }

            eventBus?.Publish(new BossFinisherExecutedEvent(
                diedEvt.BossId,
                diedEvt.BossName,
                outcome.Kind,
                outcome.BonusGemCount,
                outcome.BonusGemType,
                outcome.FeverRefundPercent,
                diedEvt.Position));

            eventBus?.Publish(new PlaySoundEvent(SoundEffectType.SupernovaBlast, 1.15f));
            return outcome;
        }
    }
}
