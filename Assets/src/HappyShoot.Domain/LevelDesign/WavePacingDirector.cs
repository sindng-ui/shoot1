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
        public readonly bool ShouldTriggerWildEvent;

        public WavePacingStepResult(
            WaveTensionPhase currentPhase,
            bool phaseChanged,
            float spawnRateMultiplier,
            bool shouldSpawnAffixElite,
            EliteAffixType eliteAffix,
            bool shouldTriggerWildEvent)
        {
            CurrentPhase = currentPhase;
            PhaseChanged = phaseChanged;
            SpawnRateMultiplier = spawnRateMultiplier;
            ShouldSpawnAffixElite = shouldSpawnAffixElite;
            EliteAffix = eliteAffix;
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

        public WaveTensionPhase CurrentPhase { get; private set; } = WaveTensionPhase.Calm;
        public float ElapsedTime => _elapsed;
        public bool IsBossActive { get; set; }

        public float SpawnRateMultiplier
        {
            get
            {
                switch (CurrentPhase)
                {
                    case WaveTensionPhase.SwarmRush: return 1.65f;
                    case WaveTensionPhase.EliteHunt: return 1.15f;
                    case WaveTensionPhase.WildEvent: return 0.90f;
                    case WaveTensionPhase.BossShowdown: return 0.65f;
                    default: return 0.95f;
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
            CurrentPhase = WaveTensionPhase.Calm;
            IsBossActive = false;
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
            bool triggerWild = false;

            if (IsBossActive)
            {
                CurrentPhase = WaveTensionPhase.BossShowdown;
            }
            else
            {
                float cycleLen = CalmDuration + SwarmRushDuration;
                _cycleTimer += deltaTime;
                if (_cycleTimer >= cycleLen) _cycleTimer -= cycleLen;
                CurrentPhase = _cycleTimer < CalmDuration ? WaveTensionPhase.Calm : WaveTensionPhase.SwarmRush;
            }

            float freqMult = Math.Clamp(eliteFrequencyMultiplier, 0.5f, 3.0f);
            _eliteTimer -= deltaTime * freqMult;
            if (_eliteTimer <= 0f)
            {
                _eliteTimer = BaseEliteInterval;
                spawnElite = true;
                affix = RollEliteAffix();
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

            return new WavePacingStepResult(CurrentPhase, changed, SpawnRateMultiplier, spawnElite, affix, triggerWild);
        }

        private EliteAffixType RollEliteAffix()
        {
            // Rotate early elites so players reliably experience Barrage (synergizes with MirrorReflector!)
            _eliteSpawnCount++;
            if (_eliteSpawnCount == 1) return EliteAffixType.Barrage;
            if (_eliteSpawnCount == 2) return EliteAffixType.Molten;
            int roll = _random.Next(4);
            return (EliteAffixType)(roll + 1);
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
            float minutes = Math.Max(0f, elapsedSeconds) / 60.0f;
            float timeScale = 1.0f + (minutes * 0.22f) + (minutes * minutes * 0.045f);
            int lvDelta = Math.Max(0, playerLevel - 1);
            float levelScale = 1.0f + ((float)Math.Sqrt(lvDelta) * Math.Max(0f, expConfigRatio) * 1.45f);

            float combined = timeScale * levelScale * Math.Max(1.0f, ascensionHpMult);
            float cap = Math.Max(2.0f, maxCapMultiplier * Math.Max(1.0f, ascensionHpMult));
            return Math.Clamp(combined, 1.0f, cap);
        }
    }
}
