using System;
using HappyShoot.Domain.Events;

namespace HappyShoot.Domain.LevelDesign
{
    public enum WaveTensionPhase
    {
        Calm = 0,
        SwarmRush = 1,
        EliteHunt = 2,
        WildEvent = 3,
        BossShowdown = 4
    }

    public readonly struct WavePacingStepResult
    {
        public readonly WaveTensionPhase CurrentPhase;
        public readonly bool PhaseChanged;
        public readonly float SpawnRateMultiplier;
        public readonly bool ShouldSpawnAffixElite;
        public readonly EliteAffixType EliteAffix;
        public readonly EliteAffixType SecondaryEliteAffix;
        public readonly bool ShouldTriggerWildEvent;

        public WavePacingStepResult(
            WaveTensionPhase currentPhase,
            bool phaseChanged,
            float spawnRateMultiplier,
            bool shouldSpawnAffixElite,
            EliteAffixType eliteAffix,
            bool shouldTriggerWildEvent,
            EliteAffixType secondaryEliteAffix = EliteAffixType.None)
        {
            CurrentPhase = currentPhase;
            PhaseChanged = phaseChanged;
            SpawnRateMultiplier = spawnRateMultiplier;
            ShouldSpawnAffixElite = shouldSpawnAffixElite;
            EliteAffix = eliteAffix;
            SecondaryEliteAffix = secondaryEliteAffix;
            ShouldTriggerWildEvent = shouldTriggerWildEvent;
        }
    }

    /// <summary>
    /// Pure C# heartbeat tension wave director.
    /// Replaces flat linear spawning with alternating Calm -> SwarmRush -> EliteHunt -> WildEvent cycles
    /// and computes combined time + level + Ascension monster HP scaling.
    /// </summary>
    public sealed class WavePacingDirector
    {
        public const float CalmDuration = 20.0f;
        public const float SwarmRushDuration = 15.0f;
        public const float BaseEliteInterval = 50.0f;
        public const float BaseWildEventInterval = 58.0f;

        private readonly EventBus _eventBus;
        private readonly Random _random;

        private float _elapsed;
        private float _cycleTimer;
        private float _eliteTimer;
        private float _wildEventTimer;
        private int _eliteSpawnCount;
        private float _calmDuration = CalmDuration;
        private float _swarmRushSpawnBonus;
        private float _dualAffixChance;

        public WaveTensionPhase CurrentPhase { get; private set; } = WaveTensionPhase.Calm;
        public float ElapsedTime => _elapsed;
        public bool IsBossActive { get; set; }
        public float EffectiveCalmDuration => _calmDuration;
        public float DualAffixEliteChance => _dualAffixChance;

        public float SpawnRateMultiplier
        {
            get
            {
                switch (CurrentPhase)
                {
                    case WaveTensionPhase.SwarmRush: return 1.35f + _swarmRushSpawnBonus;
                    case WaveTensionPhase.EliteHunt: return 1.00f;
                    case WaveTensionPhase.WildEvent: return 0.80f;
                    case WaveTensionPhase.BossShowdown: return 0.28f;
                    default: return 0.55f;
                }
            }
        }

        public WavePacingDirector(EventBus eventBus = null, int? seed = null)
        {
            _eventBus = eventBus;
            _random = seed.HasValue ? new Random(seed.Value) : new Random();
            Reset();
        }

        public void Reset()
        {
            _elapsed = 0f;
            _cycleTimer = 0f;
            _eliteTimer = 38.0f;      // First affix elite enters before Boss 1
            _wildEventTimer = 46.0f;  // First rule-breaker orb appears as early monotony sets in
            _eliteSpawnCount = 0;
            _calmDuration = CalmDuration;
            _swarmRushSpawnBonus = 0f;
            _dualAffixChance = 0f;
            CurrentPhase = WaveTensionPhase.Calm;
            IsBossActive = false;
        }

        public void ApplyAscensionMutators(in AscensionMutatorRules rules)
        {
            _calmDuration = Math.Max(8.0f, CalmDuration - Math.Max(0f, rules.CalmDurationReductionSeconds));
            _swarmRushSpawnBonus = Math.Clamp(rules.SwarmRushSpawnBonus, 0f, 1.0f);
            _dualAffixChance = Math.Clamp(rules.DualAffixEliteChance, 0f, 1.0f);
        }

        public WavePacingStepResult Update(float deltaTime, float eliteFrequencyMultiplier = 1.0f)
        {
            if (deltaTime <= 0f)
            {
                return new WavePacingStepResult(CurrentPhase, false, SpawnRateMultiplier, false, EliteAffixType.None, false);
            }

            _elapsed += deltaTime;
            WaveTensionPhase prev = CurrentPhase;

            bool spawnElite = false;
            EliteAffixType affix = EliteAffixType.None;
            EliteAffixType secondaryAffix = EliteAffixType.None;
            bool triggerWild = false;

            if (IsBossActive)
            {
                CurrentPhase = WaveTensionPhase.BossShowdown;
            }
            else
            {
                float cycleLen = _calmDuration + SwarmRushDuration;
                _cycleTimer += deltaTime;
                if (_cycleTimer >= cycleLen) _cycleTimer -= cycleLen;
                CurrentPhase = _cycleTimer < _calmDuration ? WaveTensionPhase.Calm : WaveTensionPhase.SwarmRush;
            }

            float freqMult = Math.Clamp(eliteFrequencyMultiplier, 0.5f, 3.0f);
            _eliteTimer -= deltaTime * freqMult;
            if (_eliteTimer <= 0f)
            {
                _eliteTimer = BaseEliteInterval;
                spawnElite = true;
                affix = RollEliteAffix();
                if (_dualAffixChance > 0f && _random.NextDouble() < _dualAffixChance)
                {
                    secondaryAffix = RollDistinctSecondaryAffix(affix);
                }
                if (!IsBossActive) CurrentPhase = WaveTensionPhase.EliteHunt;
            }

            _wildEventTimer -= deltaTime;
            if (_wildEventTimer <= 0f)
            {
                _wildEventTimer = BaseWildEventInterval;
                triggerWild = true;
                if (!IsBossActive) CurrentPhase = WaveTensionPhase.WildEvent;
            }

            bool changed = prev != CurrentPhase;
            if (changed)
            {
                _eventBus?.Publish(new WaveTensionPhaseChangedEvent(prev, CurrentPhase, SpawnRateMultiplier));
            }

            return new WavePacingStepResult(CurrentPhase, changed, SpawnRateMultiplier, spawnElite, affix, triggerWild, secondaryAffix);
        }

        private EliteAffixType RollEliteAffix()
        {
            // Rotate early elites so players reliably experience Barrage (synergizes with MirrorReflector!)
            _eliteSpawnCount++;
            if (_eliteSpawnCount == 1) return EliteAffixType.Barrage;
            if (_eliteSpawnCount == 2) return EliteAffixType.Molten;
            int roll = _random.Next(EliteAffixProfile.TotalAffixCount);
            return EliteAffixProfile.RollFromIndex(roll);
        }

        private EliteAffixType RollDistinctSecondaryAffix(EliteAffixType primary)
        {
            int count = EliteAffixProfile.TotalAffixCount;
            if (count <= 1) return EliteAffixType.None;
            int idx = _random.Next(count);
            var candidate = EliteAffixProfile.RollFromIndex(idx);
            if (candidate == primary) candidate = EliteAffixProfile.RollFromIndex((idx + 1) % count);
            return candidate;
        }

        /// <summary>
        /// Computes combined time-curve + player-level + Ascension HP multiplier so monsters
        /// stay threatening through mid-game without becoming unfair sponges.
        /// </summary>
        public static float ComputeEffectiveMobHpScale(
            float elapsedSeconds,
            int playerLevel,
            float ascensionHpMult = 1.0f,
            float expConfigRatio = 0.14f,
            float maxCapMultiplier = 8.0f)
        {
            var contract = new AscensionContract(
                tier: 0,
                monsterHpMult: Math.Max(1.0f, ascensionHpMult),
                monsterDamageMult: 1.0f,
                monsterSpeedMult: 1.0f,
                eliteAffixRateMult: 1.0f,
                enemyProjectileSpeedMult: 1.0f,
                goldRewardMult: 1.0f,
                gemDropBonusChance: 0f);

            var snapshot = DifficultyCurveResolver.ComputeCampaignScaling(
                GameAct.Act1,
                elapsedSeconds,
                playerLevel,
                in contract,
                expHpRatio: expConfigRatio,
                maxCapMultiplier: maxCapMultiplier,
                isBoss: false);

            return snapshot.HpMultiplier;
        }
    }
}
