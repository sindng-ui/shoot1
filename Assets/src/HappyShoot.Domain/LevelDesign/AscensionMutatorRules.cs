using System;
using HappyShoot.Domain.Combat;
using HappyShoot.Domain.Entities;

namespace HappyShoot.Domain.LevelDesign
{
    /// <summary>
    /// OCP/DIP policy resolving cumulative battlefield mutators for Ascension Tier 0..10.
    /// </summary>
    public interface IAscensionMutatorPolicy
    {
        AscensionMutatorRules Resolve(int tier);
    }

    /// <summary>
    /// Zero-GC immutable snapshot of all active battlefield rule mutators for an Ascension tier (0..10).
    /// Each tier cumulatively activates its signature battlefield hazard without mutating core entity loops.
    /// </summary>
    public readonly struct AscensionMutatorRules
    {
        public readonly int Tier;
        public readonly float SwarmRushSpawnBonus;          // T1+: +15% SwarmRush spawn density
        public readonly bool SpawnOpeningEscortElite;       // T2+: escort elite joins early run
        public readonly int BonusRangedMobCap;              // T3+: +2 concurrent ranged mob cap
        public readonly float CalmDurationReductionSeconds; // T4+: Calm phase shortened by 4s (20s -> 16s)
        public readonly float SquadFrequencyMultiplier;     // T4+: +25% tactical squad pacing
        public readonly float WeatherIntervalMultiplier;    // T5+: -30% weather cycle interval (150s -> 105s)
        public readonly float BloodMoonEnemySpeedBonus;     // T5+: +10% enemy speed during BloodMoon
        public readonly float BossBreakGaugeMultiplier;     // T6+: +25% boss break gauge capacity
        public readonly float BossPhaseBThreshold;          // T6+: 65% -> 72% early Phase B transition
        public readonly float HealingEfficiencyMultiplier;  // T7+: -25% healing efficiency (0.75x)
        public readonly float FieldObjectIntervalMultiplier;// T7+: +25% field object spawn interval
        public readonly float DualAffixEliteChance;         // T8+: 35% Dual-Affix elite chance
        public readonly float BossPhaseCThreshold;          // T9+: 30% -> 38% early Phase C enrage
        public readonly bool BossPhaseBSpawnsEscortElite;   // T9+: boss Phase B summons escort elite
        public readonly float CursedShrineGoldMultiplier;   // T10: 1.5x Cursed Shrine completion gold
        public readonly bool GrantLegendaryRelicAtStart;    // T10: 1 free Legendary Relic on launch
        public readonly bool UnlocksGoldenConquerorTitle;   // T10: golden title & aura badge unlocked

        public AscensionMutatorRules(
            int tier,
            float swarmRushSpawnBonus,
            bool spawnOpeningEscortElite,
            int bonusRangedMobCap,
            float calmDurationReductionSeconds,
            float squadFrequencyMultiplier,
            float weatherIntervalMultiplier,
            float bloodMoonEnemySpeedBonus,
            float bossBreakGaugeMultiplier,
            float bossPhaseBThreshold,
            float healingEfficiencyMultiplier,
            float fieldObjectIntervalMultiplier,
            float dualAffixEliteChance,
            float bossPhaseCThreshold,
            bool bossPhaseBSpawnsEscortElite,
            float cursedShrineGoldMultiplier,
            bool grantLegendaryRelicAtStart,
            bool unlocksGoldenConquerorTitle)
        {
            Tier = tier;
            SwarmRushSpawnBonus = swarmRushSpawnBonus;
            SpawnOpeningEscortElite = spawnOpeningEscortElite;
            BonusRangedMobCap = bonusRangedMobCap;
            CalmDurationReductionSeconds = calmDurationReductionSeconds;
            SquadFrequencyMultiplier = squadFrequencyMultiplier;
            WeatherIntervalMultiplier = weatherIntervalMultiplier;
            BloodMoonEnemySpeedBonus = bloodMoonEnemySpeedBonus;
            BossBreakGaugeMultiplier = bossBreakGaugeMultiplier;
            BossPhaseBThreshold = bossPhaseBThreshold;
            HealingEfficiencyMultiplier = healingEfficiencyMultiplier;
            FieldObjectIntervalMultiplier = fieldObjectIntervalMultiplier;
            DualAffixEliteChance = dualAffixEliteChance;
            BossPhaseCThreshold = bossPhaseCThreshold;
            BossPhaseBSpawnsEscortElite = bossPhaseBSpawnsEscortElite;
            CursedShrineGoldMultiplier = cursedShrineGoldMultiplier;
            GrantLegendaryRelicAtStart = grantLegendaryRelicAtStart;
            UnlocksGoldenConquerorTitle = unlocksGoldenConquerorTitle;
        }

        public static IAscensionMutatorPolicy ActivePolicy { get; set; } = DefaultAscensionMutatorPolicy.Instance;

        public static AscensionMutatorRules ForTier(int tier)
        {
            var policy = ActivePolicy ?? DefaultAscensionMutatorPolicy.Instance;
            return policy.Resolve(tier);
        }
    }

    public sealed class DefaultAscensionMutatorPolicy : IAscensionMutatorPolicy
    {
        public static readonly DefaultAscensionMutatorPolicy Instance = new DefaultAscensionMutatorPolicy();

        public AscensionMutatorRules Resolve(int tier)
        {
            int t = Math.Clamp(tier, 0, AscensionContract.MaxTier);
            return new AscensionMutatorRules(
                tier: t,
                swarmRushSpawnBonus: t >= 1 ? 0.15f : 0f,
                spawnOpeningEscortElite: t >= 2,
                bonusRangedMobCap: t >= 3 ? 2 : 0,
                calmDurationReductionSeconds: t >= 4 ? 4.0f : 0f,
                squadFrequencyMultiplier: t >= 4 ? 1.25f : 1.0f,
                weatherIntervalMultiplier: t >= 5 ? 0.70f : 1.0f,
                bloodMoonEnemySpeedBonus: t >= 5 ? 1.10f : 1.0f,
                bossBreakGaugeMultiplier: t >= 6 ? 1.25f : 1.0f,
                bossPhaseBThreshold: t >= 6 ? 0.72f : 0.65f,
                healingEfficiencyMultiplier: t >= 7 ? 0.75f : 1.0f,
                fieldObjectIntervalMultiplier: t >= 7 ? 1.25f : 1.0f,
                dualAffixEliteChance: t >= 8 ? 0.35f : 0f,
                bossPhaseCThreshold: t >= 9 ? 0.38f : 0.30f,
                bossPhaseBSpawnsEscortElite: t >= 9,
                cursedShrineGoldMultiplier: t >= 10 ? 1.50f : 1.0f,
                grantLegendaryRelicAtStart: t >= 10,
                unlocksGoldenConquerorTitle: t >= 10);
        }
    }

    /// <summary>
    /// OCP decorator over IBossPhasePolicy applying Ascension T6 (Break +25%, Phase B 72%)
    /// and T9 (Phase C 38%) without modifying MonsterEntity.BossPhaseAndBreak.cs.
    /// </summary>
    public sealed class AscensionBossPhasePolicy : IBossPhasePolicy
    {
        private readonly IBossPhasePolicy _inner;
        private readonly AscensionMutatorRules _rules;

        public AscensionBossPhasePolicy(AscensionMutatorRules rules, IBossPhasePolicy inner = null)
        {
            _rules = rules;
            _inner = inner ?? DefaultBossPhasePolicy.Instance;
        }

        public float GroggyDurationSeconds => _inner.GroggyDurationSeconds;
        public float GroggyDamageAmplify => _inner.GroggyDamageAmplify;
        public float GroggyFeverBonus => _inner.GroggyFeverBonus;
        public float BreakRecoveryCooldownSeconds => _inner.BreakRecoveryCooldownSeconds;
        public float PhaseTransitionBreatherSeconds => _inner.PhaseTransitionBreatherSeconds;
        public float PhaseBreatherClearRadius => _inner.PhaseBreatherClearRadius;

        public float GetPhaseBThreshold(MonsterType type, BossVariantId variant)
        {
            return Math.Max(_inner.GetPhaseBThreshold(type, variant), _rules.BossPhaseBThreshold);
        }

        public float GetPhaseCThreshold(MonsterType type, BossVariantId variant)
        {
            return Math.Max(_inner.GetPhaseCThreshold(type, variant), _rules.BossPhaseCThreshold);
        }

        public float GetPhaseTempoMultiplier(BossCombatPhase phase) => _inner.GetPhaseTempoMultiplier(phase);

        public float GetMaxBreakGauge(MonsterType type, BossVariantId variant)
        {
            return _inner.GetMaxBreakGauge(type, variant) * Math.Max(1.0f, _rules.BossBreakGaugeMultiplier);
        }

        public float GetDefaultBreakAmount(BossBreakSource source) => _inner.GetDefaultBreakAmount(source);

        public float ResolveBreakGain(BossBreakSource source, float baseAmount) => _inner.ResolveBreakGain(source, baseAmount);
    }
}
