using System;
using HappyShoot.Domain.Common;
using HappyShoot.Domain.Entities;

namespace HappyShoot.Domain.Waves
{
    public enum Act1WavePhase
    {
        Phase1 = 0,
        Phase2Wave1 = 1,
        Phase2Wave2 = 2,
        Phase2Wave3 = 3,
        Boss2Spawned = 4,
        Phase3Wave1 = 5,
        Phase3Wave2 = 6,
        Phase3Wave3 = 7,
        Phase3Wave4 = 8,
        Boss3Spawned = 9,
        StageClear = 10
    }

    /// <summary>
    /// Pure C# Domain wave director for Act 1 (Top-Down Survival).
    /// Migrated from View WavePhaseController with injected IRandomSource for 100% deterministic
    /// seeded replay and data-driven WeightedMonsterPool tables (0-GC).
    /// </summary>
    public sealed class Act1WaveDirector
    {
        public const float Boss1SpawnTime = 90f;

        // Phase 2 intervals - Act 1 extended pacing (Boss 2 at +105s)
        public const float Wave2IntroTime = 35f;
        public const float Wave3IntroTime = 70f;
        public const float Wave4IntroTime = 105f;

        // Phase 3 intervals - Act 1 extended climax (Boss 3 at +120s, total Act 1 ~5.5 min)
        public const float P3Wave2IntroTime = 30f;
        public const float P3Wave3IntroTime = 60f;
        public const float P3Wave4IntroTime = 90f;
        public const float P3Boss3IntroTime = 120f;

        private readonly IRandomSource _random;
        private float _phaseTimer;

        public IRandomSource Random => _random;
        public Act1WavePhase CurrentPhase { get; private set; } = Act1WavePhase.Phase1;
        public bool Boss1Defeated { get; private set; }
        public bool Boss2Defeated { get; private set; }
        public bool Boss3Defeated { get; private set; }
        public float PhaseTimer => _phaseTimer;
        public int ActiveMajorPhaseNumber => Boss2Defeated ? 3 : (Boss1Defeated ? 2 : 1);

        public Act1WaveDirector(IRandomSource random = null)
        {
            _random = random ?? new SystemRandomSource();
        }

        public void OnBossDefeated(int bossIndex)
        {
            if (bossIndex == 1 && !Boss1Defeated)
            {
                Boss1Defeated = true;
                CurrentPhase = Act1WavePhase.Phase2Wave1;
                _phaseTimer = 0f;
            }
            else if (bossIndex == 2 && !Boss2Defeated)
            {
                Boss2Defeated = true;
                CurrentPhase = Act1WavePhase.Phase3Wave1;
                _phaseTimer = 0f;
            }
            else if (bossIndex >= 3)
            {
                Boss3Defeated = true;
                CurrentPhase = Act1WavePhase.StageClear;
            }
        }

        public void OnBossDefeated(bool isBoss2)
        {
            OnBossDefeated(isBoss2 ? 2 : 1);
        }

        public void JumpToPhase(int phaseNumber)
        {
            _phaseTimer = 0f;
            if (phaseNumber <= 1)
            {
                Boss1Defeated = false;
                Boss2Defeated = false;
                Boss3Defeated = false;
                CurrentPhase = Act1WavePhase.Phase1;
            }
            else if (phaseNumber == 2)
            {
                Boss1Defeated = true;
                Boss2Defeated = false;
                Boss3Defeated = false;
                CurrentPhase = Act1WavePhase.Phase2Wave1;
            }
            else
            {
                Boss1Defeated = true;
                Boss2Defeated = true;
                Boss3Defeated = false;
                CurrentPhase = Act1WavePhase.Phase3Wave1;
            }
        }

        public void Update(float deltaTime)
        {
            if (!Boss1Defeated || deltaTime <= 0f) return;

            if (!Boss2Defeated)
            {
                if (CurrentPhase == Act1WavePhase.Boss2Spawned) return;

                _phaseTimer += deltaTime;
                if (CurrentPhase == Act1WavePhase.Phase2Wave1 && _phaseTimer >= Wave2IntroTime)
                {
                    CurrentPhase = Act1WavePhase.Phase2Wave2;
                }
                else if (CurrentPhase == Act1WavePhase.Phase2Wave2 && _phaseTimer >= Wave3IntroTime)
                {
                    CurrentPhase = Act1WavePhase.Phase2Wave3;
                }
                else if (CurrentPhase == Act1WavePhase.Phase2Wave3 && _phaseTimer >= Wave4IntroTime)
                {
                    CurrentPhase = Act1WavePhase.Boss2Spawned;
                }
                return;
            }

            if (!Boss3Defeated)
            {
                if (CurrentPhase == Act1WavePhase.Boss3Spawned) return;

                _phaseTimer += deltaTime;
                if (CurrentPhase == Act1WavePhase.Phase3Wave1 && _phaseTimer >= P3Wave2IntroTime)
                {
                    CurrentPhase = Act1WavePhase.Phase3Wave2;
                }
                else if (CurrentPhase == Act1WavePhase.Phase3Wave2 && _phaseTimer >= P3Wave3IntroTime)
                {
                    CurrentPhase = Act1WavePhase.Phase3Wave3;
                }
                else if (CurrentPhase == Act1WavePhase.Phase3Wave3 && _phaseTimer >= P3Wave4IntroTime)
                {
                    CurrentPhase = Act1WavePhase.Phase3Wave4;
                }
                else if (CurrentPhase == Act1WavePhase.Phase3Wave4 && _phaseTimer >= P3Boss3IntroTime)
                {
                    CurrentPhase = Act1WavePhase.Boss3Spawned;
                }
            }
        }

        public MonsterType RollMonsterType(float gameTime)
        {
            if (Boss2Defeated) return RollPhase3Type();
            if (Boss1Defeated) return RollPhase2Type();
            return RollPhase1Type(gameTime);
        }

        public MonsterType RollPhase1Type(float gameTime)
        {
            var phase = CampaignWaveSchedules.Act1Phase1.ResolveByElapsedTime(gameTime);
            return phase != null ? phase.MonsterPool.Roll(_random) : MonsterType.Slime;
        }

        public MonsterType RollPhase2Type()
        {
            int idx = CurrentPhase switch
            {
                Act1WavePhase.Phase2Wave1 => 0,
                Act1WavePhase.Phase2Wave2 => 1,
                Act1WavePhase.Phase2Wave3 or Act1WavePhase.Boss2Spawned => 2,
                _ => -1
            };
            if (idx < 0) return MonsterType.Slime;
            return CampaignWaveSchedules.Act1Phase2.GetPhaseByIndex(idx).MonsterPool.Roll(_random);
        }

        public MonsterType RollPhase3Type()
        {
            int idx = CurrentPhase switch
            {
                Act1WavePhase.Phase3Wave1 => 0,
                Act1WavePhase.Phase3Wave2 => 1,
                Act1WavePhase.Phase3Wave3 => 2,
                Act1WavePhase.Phase3Wave4 or Act1WavePhase.Boss3Spawned => 3,
                _ => -1
            };
            if (idx < 0) return MonsterType.Wraith;
            return CampaignWaveSchedules.Act1Phase3.GetPhaseByIndex(idx).MonsterPool.Roll(_random);
        }

        public MonsterDefinition RollArchetype(float gameTime, MonsterTuningConfigData cfg = null)
        {
            return MonsterDefinition.FromConfig(RollMonsterType(gameTime), cfg);
        }

        public float GetBaseSpawnInterval(float gameTime)
        {
            if (Boss1Defeated)
            {
                return CurrentPhase switch
                {
                    Act1WavePhase.Phase2Wave1 => CampaignWaveSchedules.Act1Phase2.GetPhaseByIndex(0).BaseSpawnInterval,
                    Act1WavePhase.Phase2Wave2 => CampaignWaveSchedules.Act1Phase2.GetPhaseByIndex(1).BaseSpawnInterval,
                    Act1WavePhase.Phase2Wave3 => CampaignWaveSchedules.Act1Phase2.GetPhaseByIndex(2).BaseSpawnInterval,
                    Act1WavePhase.Boss2Spawned or Act1WavePhase.Boss3Spawned => 0.55f,
                    _ => 0.26f
                };
            }

            // Phase 1 smooth ramp aligned to 0..90s Boss 1 timeline (0..30s early, 30..60s mid, 60..90s late+Golem)
            if (gameTime < 30f) return Math.Max(0.42f, 0.80f * (float)Math.Pow(0.980f, gameTime));
            if (gameTime < 60f) return Math.Max(0.28f, 0.55f * (float)Math.Pow(0.982f, gameTime - 30f));
            if (gameTime < Boss1SpawnTime) return Math.Max(0.18f, 0.36f * (float)Math.Pow(0.982f, gameTime - 60f));
            return 0.42f;
        }

        public int GetBaseMaxMonsters(float gameTime, bool hasActiveBoss, out bool isPostBoss1)
        {
            isPostBoss1 = Boss1Defeated;
            if (isPostBoss1)
            {
                return hasActiveBoss ? 75 : 155;
            }

            if (gameTime < 55f) return 250;
            if (gameTime < 70f) return 180;
            if (gameTime < 175f) return 400;
            return 500;
        }
    }
}
