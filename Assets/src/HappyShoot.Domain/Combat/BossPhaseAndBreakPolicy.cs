using HappyShoot.Domain.Entities;

namespace HappyShoot.Domain.Combat
{
    public enum BossCombatPhase
    {
        PhaseA = 0,
        PhaseB = 1,
        PhaseC = 2
    }

    public enum BossBreakSource
    {
        ElementalReaction = 0,
        OverloadReaction = 1,
        TagInEntrance = 2,
        ReflectedProjectile = 3,
        GimmickCounterplay = 4,
        HeavyStomp = 5,
        TacticalInterrupt = 6,
        TrinityBurst = 7
    }

    public enum BossVariantId
    {
        None = 0,
        MagmaColossus = 1,
        VoidExecutor = 2
    }

    /// <summary>
    /// OCP/DIP policy defining 3-phase HP thresholds, tempo scaling, break gauge capacity,
    /// source multipliers, groggy vulnerability, and phase-transition breather rules.
    /// Future Ascension mutators can swap this policy without touching MonsterEntity.
    /// </summary>
    public interface IBossPhasePolicy
    {
        float GetPhaseBThreshold(MonsterType type, BossVariantId variant);
        float GetPhaseCThreshold(MonsterType type, BossVariantId variant);
        float GetPhaseTempoMultiplier(BossCombatPhase phase);
        float GetMaxBreakGauge(MonsterType type, BossVariantId variant);
        float GetDefaultBreakAmount(BossBreakSource source);
        float ResolveBreakGain(BossBreakSource source, float baseAmount);

        float GroggyDurationSeconds { get; }
        float GroggyDamageAmplify { get; }
        float GroggyFeverBonus { get; }
        float BreakRecoveryCooldownSeconds { get; }
        float PhaseTransitionBreatherSeconds { get; }
        float PhaseBreatherClearRadius { get; }
    }

    public sealed class DefaultBossPhasePolicy : IBossPhasePolicy
    {
        public static readonly DefaultBossPhasePolicy Instance = new DefaultBossPhasePolicy();

        public float GroggyDurationSeconds => 3.5f;
        public float GroggyDamageAmplify => 0.40f;
        public float GroggyFeverBonus => 25.0f;
        public float BreakRecoveryCooldownSeconds => 2.0f;
        public float PhaseTransitionBreatherSeconds => 0.60f;
        public float PhaseBreatherClearRadius => 8.5f;

        public float GetPhaseBThreshold(MonsterType type, BossVariantId variant) => 0.65f;
        public float GetPhaseCThreshold(MonsterType type, BossVariantId variant) => 0.30f;

        public float GetPhaseTempoMultiplier(BossCombatPhase phase)
        {
            switch (phase)
            {
                case BossCombatPhase.PhaseB: return 1.15f;
                case BossCombatPhase.PhaseC: return 1.32f;
                default: return 1.0f;
            }
        }

        public float GetMaxBreakGauge(MonsterType type, BossVariantId variant)
        {
            if (variant != BossVariantId.None)
            {
                return 130f;
            }

            switch (type)
            {
                case MonsterType.Boss:
                    return 100f;
                case MonsterType.Boss2:
                    return 130f;
                case MonsterType.Boss3:
                case MonsterType.BossDreadJuggernaut:
                case MonsterType.BossBerserkBalthazar:
                case MonsterType.BossIgnisLord:
                case MonsterType.BossOblivionEmperor:
                    return 160f;
                default:
                    return 120f;
            }
        }

        public float GetDefaultBreakAmount(BossBreakSource source)
        {
            switch (source)
            {
                case BossBreakSource.ElementalReaction: return 18f;
                case BossBreakSource.OverloadReaction: return 18f;
                case BossBreakSource.TagInEntrance: return 22f;
                case BossBreakSource.ReflectedProjectile: return 28f;
                case BossBreakSource.GimmickCounterplay: return 35f;
                case BossBreakSource.HeavyStomp: return 12f;
                case BossBreakSource.TacticalInterrupt: return 32f;
                case BossBreakSource.TrinityBurst: return 15f;
                default: return 10f;
            }
        }

        public float ResolveBreakGain(BossBreakSource source, float baseAmount)
        {
            if (baseAmount <= 0f) return 0f;
            switch (source)
            {
                case BossBreakSource.OverloadReaction:
                    return baseAmount * 2.0f;
                case BossBreakSource.HeavyStomp:
                    return baseAmount * 1.60f;
                default:
                    return baseAmount;
            }
        }
    }
}
