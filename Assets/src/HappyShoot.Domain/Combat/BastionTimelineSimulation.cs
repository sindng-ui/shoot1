using System;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Waves;

namespace HappyShoot.Domain.Combat
{
    public readonly struct BastionTimelineStepResult
    {
        public int SpawnWaveNumber { get; }
        public bool FinalRushJustTriggered { get; }
        public bool DefenseCompleted { get; }

        public BastionTimelineStepResult(int spawnWaveNumber, bool finalRushJustTriggered, bool defenseCompleted)
        {
            SpawnWaveNumber = spawnWaveNumber;
            FinalRushJustTriggered = finalRushJustTriggered;
            DefenseCompleted = defenseCompleted;
        }
    }

    /// <summary>
    /// Pure C# 120-second Act 2 Bastion Defense 4-wave timeline state machine.
    /// </summary>
    public class BastionDefenseTimeline
    {
        public const float TotalDefenseDuration = 120f;
        public const float Wave1Duration = 40f;
        public const float Wave2Duration = 80f;
        public const float Wave3Duration = 110f;

        public float WaveTimer { get; private set; }
        public float RemainingTime => Math.Max(0f, TotalDefenseDuration - WaveTimer);
        public int CurrentSiegeWave { get; private set; } = 1;
        public bool IsFinalRushTriggered { get; private set; }
        public bool IsCompleted { get; private set; }

        private float _spawnSubTimer;

        public static MonsterType[] GetSiegeSquad(int waveNumber)
        {
            return CampaignWaveSchedules.GetAct2BastionSquad(waveNumber);
        }

        public void Reset()
        {
            WaveTimer = 0f;
            CurrentSiegeWave = 1;
            _spawnSubTimer = 0f;
            IsFinalRushTriggered = false;
            IsCompleted = false;
        }

        public BastionTimelineStepResult Update(float deltaTime)
        {
            if (IsCompleted || deltaTime <= 0f) return default;

            WaveTimer += deltaTime;
            _spawnSubTimer -= deltaTime;

            int spawnWave = 0;
            bool rushJustTriggered = false;

            if (WaveTimer < Wave1Duration)
            {
                CurrentSiegeWave = 1;
                if (_spawnSubTimer <= 0f)
                {
                    _spawnSubTimer = 3.5f;
                    spawnWave = 1;
                }
            }
            else if (WaveTimer < Wave2Duration)
            {
                CurrentSiegeWave = 2;
                if (_spawnSubTimer <= 0f)
                {
                    _spawnSubTimer = 4.0f;
                    spawnWave = 2;
                }
            }
            else if (WaveTimer < Wave3Duration)
            {
                CurrentSiegeWave = 3;
                if (_spawnSubTimer <= 0f)
                {
                    _spawnSubTimer = 4.5f;
                    spawnWave = 3;
                }
            }
            else if (WaveTimer < TotalDefenseDuration)
            {
                CurrentSiegeWave = 4;
                if (!IsFinalRushTriggered)
                {
                    IsFinalRushTriggered = true;
                    rushJustTriggered = true;
                }

                if (_spawnSubTimer <= 0f)
                {
                    _spawnSubTimer = 1.8f;
                    spawnWave = 4;
                }
            }
            else
            {
                IsCompleted = true;
                return new BastionTimelineStepResult(0, false, defenseCompleted: true);
            }

            return new BastionTimelineStepResult(spawnWave, rushJustTriggered, defenseCompleted: false);
        }
    }

    public readonly struct CarriagePursuitSquad
    {
        public bool ShouldSpawn { get; }
        public MonsterType PrimaryType { get; }
        public MonsterType SecondaryType { get; }

        public CarriagePursuitSquad(bool shouldSpawn, MonsterType primaryType, MonsterType secondaryType)
        {
            ShouldSpawn = shouldSpawn;
            PrimaryType = primaryType;
            SecondaryType = secondaryType;
        }
    }

    /// <summary>
    /// Pure C# 45-second Act 2 Step 5 Dimensional Carriage pursuit wave scheduler.
    /// </summary>
    public class CarriagePursuitTimeline
    {
        private float _spawnTimer;

        public static MonsterType[] GetSiegeSquad(int waveNumber)
        {
            return CampaignWaveSchedules.GetAct2BastionSquad(waveNumber);
        }

        public void Reset()
        {
            _spawnTimer = 0f;
        }

        public CarriagePursuitSquad Update(float deltaTime, float elapsedEscapeTime)
        {
            if (deltaTime <= 0f) return default;

            _spawnTimer -= deltaTime;
            if (_spawnTimer > 0f) return default;

            if (elapsedEscapeTime < 15f)
            {
                _spawnTimer = 2.2f;
                return new CarriagePursuitSquad(true, MonsterType.Bat, MonsterType.PursuitGargoyle);
            }
            if (elapsedEscapeTime < 30f)
            {
                _spawnTimer = 2.5f;
                return new CarriagePursuitSquad(true, MonsterType.FireImp, MonsterType.Wraith);
            }

            _spawnTimer = 2.8f;
            return new CarriagePursuitSquad(true, MonsterType.PursuitGargoyle, MonsterType.Reaper);
        }
    }
}
