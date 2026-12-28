using System;
using System.Collections.Generic;
using HappyShoot.Domain.Common;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.Forge;
using HappyShoot.Domain.Skills;
using HappyShoot.Domain.Spatial;
using HappyShoot.Domain.Waves;

namespace HappyShoot.Domain.Combat
{
    public sealed class VoidRiftAnchor
    {
        public int Id { get; set; }
        public Vector2D Position { get; set; }
        public float MaxHealth { get; set; } = 320f;
        public float CurrentHealth { get; set; } = 320f;
        public float RemainingLifetime { get; set; } = 18.0f;
        public bool IsActive { get; set; }
    }

    public readonly struct Act4VoidStepResult
    {
        public readonly bool ShouldSpawnMob;
        public readonly MonsterType MobType;
        public readonly bool ShouldSpawnBoss;
        public readonly bool ShouldSpawnRift;
        public readonly int CurrentWave;
        public readonly bool ShouldSpawnMidBoss;
        public readonly bool PhaseAdvanced;

        public Act4VoidStepResult(
            bool shouldSpawnMob, MonsterType mobType, bool shouldSpawnBoss, bool shouldSpawnRift, int currentWave,
            bool shouldSpawnMidBoss = false, bool phaseAdvanced = false)
        {
            ShouldSpawnMob = shouldSpawnMob;
            MobType = mobType;
            ShouldSpawnBoss = shouldSpawnBoss;
            ShouldSpawnRift = shouldSpawnRift;
            CurrentWave = currentWave;
            ShouldSpawnMidBoss = shouldSpawnMidBoss;
            PhaseAdvanced = phaseAdvanced;
        }
    }

    public readonly struct OblivionBossCommand
    {
        public readonly bool EnteredPhase2;
        public readonly bool FireCrossLasers;
        public readonly bool FireSpiralBarrage;
        public readonly bool PulseSafeRingCollapse;
        public readonly bool SafeInsideRing;
        public readonly bool IsPhase2;
        public readonly BossCombatPhase Phase;
        public readonly bool JustEnteredPhaseC;
        public readonly bool IsPhaseC;

        public OblivionBossCommand(
            bool enteredPhase2, bool fireCrossLasers, bool fireSpiralBarrage,
            bool pulseSafeRingCollapse, bool safeInsideRing, bool isPhase2,
            BossCombatPhase phase = BossCombatPhase.PhaseA, bool justEnteredPhaseC = false)
        {
            EnteredPhase2 = enteredPhase2;
            FireCrossLasers = fireCrossLasers;
            FireSpiralBarrage = fireSpiralBarrage;
            PulseSafeRingCollapse = pulseSafeRingCollapse;
            SafeInsideRing = safeInsideRing;
            IsPhase2 = isPhase2;
            Phase = phase;
            JustEnteredPhaseC = justEnteredPhaseC;
            IsPhaseC = phase >= BossCombatPhase.PhaseC;
        }
    }

    /// <summary>
    /// Pure C# Act 4 (Void Citadel) 100-second campaign simulation:
    /// - Destructible Void Rift Anchors every 16s (destroying them resets all party Tag-In CDs + 6.5m shockwave!)
    /// - Void Emperor Oblivion 2-phase boss combat patterns (Phase 2 Dimensional Collapse at < 50% HP).
    /// </summary>
    public sealed class Act4VoidSimulation
    {
        public const float Phase2StartTime = 100.0f;
        public const float Phase3StartTime = 200.0f;
        public const float MidBossSpawnTime = 130.0f;
        public const float BossSpawnTime = 265.0f;
        public const float RiftSpawnInterval = 16.0f;
        public const float RiftShockwaveRadius = 6.5f;
        public const float RiftShockwaveDamage = 320f;
        public const int MaxActiveRifts = 4;

        private static readonly List<ISpatialEntity> _queryBuffer = new List<ISpatialEntity>(64);
        private readonly List<VoidRiftAnchor> _activeRifts = new List<VoidRiftAnchor>(MaxActiveRifts);
        private readonly IRandomSource _random;

        private int _riftIdCounter = 70000;
        private float _mobTimer;
        private float _riftTimer = 9.0f;
        private float _bossPatternTimer = 2.5f;
        private int _bossPatternStep;
        private bool _nextSafeInside = true;

        public float ElapsedTime { get; private set; }
        public int CurrentWave { get; private set; } = 1;
        public bool MidBossSpawned { get; private set; }
        public bool BossSpawned { get; private set; }
        public bool IsBossPhase2 { get; private set; }
        public bool IsBossPhase3 { get; private set; }
        public IReadOnlyList<VoidRiftAnchor> ActiveRifts => _activeRifts;

        public Act4VoidSimulation(int? seed = null)
            : this(seed.HasValue ? (IRandomSource)new SeededRandomSource(seed.Value) : new SystemRandomSource())
        {
        }

        public Act4VoidSimulation(IRandomSource randomSource)
        {
            _random = randomSource ?? new SystemRandomSource();
        }

        public void Reset()
        {
            ElapsedTime = 0f;
            CurrentWave = 1;
            MidBossSpawned = false;
            BossSpawned = false;
            _mobTimer = 0f;
            _riftTimer = 9.0f;
            _activeRifts.Clear();
            ResetBossPatternState();
        }

        public void ResetBossPatternState()
        {
            IsBossPhase2 = false;
            IsBossPhase3 = false;
            _bossPatternTimer = 2.5f;
            _bossPatternStep = 0;
            _nextSafeInside = true;
        }

        public Act4VoidStepResult Update(float deltaTime)
        {
            if (deltaTime <= 0f) return default;
            ElapsedTime += deltaTime;
            int prevWave = CurrentWave;
            CurrentWave = ElapsedTime < Phase2StartTime ? 1 : (ElapsedTime < Phase3StartTime ? 2 : 3);
            bool phaseAdvanced = CurrentWave > prevWave;

            for (int i = _activeRifts.Count - 1; i >= 0; i--)
            {
                _activeRifts[i].RemainingLifetime -= deltaTime;
                if (_activeRifts[i].RemainingLifetime <= 0f || !_activeRifts[i].IsActive)
                {
                    _activeRifts[i].IsActive = false;
                    _activeRifts.RemoveAt(i);
                }
            }

            bool spawnMidBoss = false;
            if (!MidBossSpawned && ElapsedTime >= MidBossSpawnTime)
            {
                MidBossSpawned = true;
                spawnMidBoss = true;
            }

            bool spawnBoss = false;
            if (!BossSpawned && ElapsedTime >= BossSpawnTime)
            {
                BossSpawned = true;
                spawnBoss = true;
            }

            bool spawnRift = false;
            _riftTimer -= deltaTime;
            if (_riftTimer <= 0f && _activeRifts.Count < MaxActiveRifts)
            {
                _riftTimer = RiftSpawnInterval;
                spawnRift = true;
            }

            bool spawnMob = false;
            MonsterType mobType = MonsterType.VoidStalker;
            _mobTimer -= deltaTime;
            if (_mobTimer <= 0f)
            {
                var phaseDef = CampaignWaveSchedules.Act4Void.GetPhaseByIndex(CurrentWave - 1);
                _mobTimer = BossSpawned ? 1.40f : phaseDef.BaseSpawnInterval;
                spawnMob = true;
                mobType = phaseDef.MonsterPool.Roll(_random);
            }

            return new Act4VoidStepResult(spawnMob, mobType, spawnBoss, spawnRift, CurrentWave, spawnMidBoss, phaseAdvanced);
        }

        public int WeakenActiveRifts(float hpMultiplier = 0.50f)
        {
            float clamped = Math.Clamp(hpMultiplier, 0.10f, 0.95f);
            int affected = 0;
            for (int i = 0; i < _activeRifts.Count; i++)
            {
                var r = _activeRifts[i];
                if (!r.IsActive) continue;
                r.CurrentHealth = Math.Max(1f, r.CurrentHealth * clamped);
                affected++;
            }
            return affected;
        }

        public VoidRiftAnchor SpawnVoidRift(Vector2D position, float maxHealth = 320f)
        {
            if (_activeRifts.Count >= MaxActiveRifts) return null;
            var rift = new VoidRiftAnchor
            {
                Id = ++_riftIdCounter,
                Position = position,
                MaxHealth = maxHealth,
                CurrentHealth = maxHealth,
                RemainingLifetime = 18.0f,
                IsActive = true
            };
            _activeRifts.Add(rift);
            return rift;
        }

        /// <summary>
        /// Applies damage to any Void Rift within radius of an attack or player proximity strike.
        /// Destroying a rift unleashes a 6.5m shockwave on nearby enemies and resets all party Tag-In cooldowns!
        /// </summary>
        public int DamageVoidRiftsNear(
            Vector2D origin,
            float radius,
            float damage,
            PlayerEntity leader,
            ExpeditionParty party,
            ISpatialGrid2D monsterGrid,
            EventBus eventBus)
        {
            if (damage <= 0f || _activeRifts.Count == 0) return 0;
            float rSqr = radius * radius;
            int destroyed = 0;

            for (int i = _activeRifts.Count - 1; i >= 0; i--)
            {
                var rift = _activeRifts[i];
                if (!rift.IsActive) continue;
                if (Vector2D.SqrDistance(rift.Position, origin) > rSqr) continue;

                rift.CurrentHealth -= damage;
                if (rift.CurrentHealth <= 0f)
                {
                    rift.IsActive = false;
                    _activeRifts.RemoveAt(i);
                    destroyed++;

                    // Reward: reset all Tag-In cooldowns + instant switch cooldown refund + 6.5m void shockwave!
                    party?.ResetAllTagInCooldowns();
                    party?.ReduceSwitchCooldown(ExpeditionParty.SwitchCooldownDuration);

                    if (monsterGrid != null)
                    {
                        float blast = RiftShockwaveDamage * (leader != null ? leader.Stats.AttackPowerMultiplier : 1.0f);
                        int hit = monsterGrid.QueryRadiusNonAlloc(rift.Position, RiftShockwaveRadius, _queryBuffer);
                        for (int j = 0; j < hit; j++)
                        {
                            if (_queryBuffer[j] is MonsterEntity m && m.IsActive && !m.IsDead)
                            {
                                CombatHitResolver.ResolveHit(
                                    leader, m, blast, DamageType.Lightning, rift.Position, monsterGrid,
                                    eventBus, RuneModifiers.None, "void_rift_shatter", isBonusProc: true);
                                if (m.IsBoss && m.IsActive && !m.IsDead)
                                {
                                    m.ApplyBossBreakDamage(BossBreakSource.GimmickCounterplay);
                                }
                            }
                        }
                    }

                    eventBus?.Publish(new PlaySoundEvent(SoundEffectType.SupernovaBlast, 1.0f));
                    eventBus?.Publish(new BattleBannerEvent(
                        "공허 균열 파괴!", "전원 태그-인 쿨다운 즉시 초기화 + 공허 충격파!", "portal", 2.2f, colorTheme: 2));
                }
            }
            return destroyed;
        }

        /// <summary>
        /// Resolves Phase 2 Dimensional Collapse safe-ring pulse damage against the player.
        /// </summary>
        public static bool ResolveSafeRingCollapse(
            Vector2D center, float safeBoundaryRadius, bool safeInside, PlayerEntity player, float damage = 55f)
        {
            if (player == null || player.IsDead) return false;
            float distSqr = Vector2D.SqrDistance(player.Position, center);
            float bSqr = safeBoundaryRadius * safeBoundaryRadius;
            bool isUnsafe = safeInside ? (distSqr > bSqr) : (distSqr < bSqr);
            if (isUnsafe)
            {
                player.TakeDamage(damage);
                return true;
            }
            return false;
        }

        public OblivionBossCommand UpdateBossPattern(MonsterEntity boss, float deltaTime)
        {
            if (boss == null || !boss.IsActive || boss.IsDead || deltaTime <= 0f) return default;

            BossCombatPhase phase = boss.BossPhase;
            bool enteredPhase2 = false;
            if (!IsBossPhase2 && (phase >= BossCombatPhase.PhaseB || (boss.MaxHealth > 0f && boss.CurrentHealth <= boss.MaxHealth * 0.65f)))
            {
                IsBossPhase2 = true;
                enteredPhase2 = true;
            }

            bool justEnteredPhaseC = false;
            if (!IsBossPhase3 && (phase >= BossCombatPhase.PhaseC || (boss.MaxHealth > 0f && boss.CurrentHealth <= boss.MaxHealth * 0.30f)))
            {
                IsBossPhase3 = true;
                justEnteredPhaseC = true;
            }

            if (boss.IsBossGroggy || boss.IsInPhaseBreather)
            {
                return new OblivionBossCommand(enteredPhase2, false, false, false, _nextSafeInside, IsBossPhase2, phase, justEnteredPhaseC);
            }

            _bossPatternTimer -= deltaTime * boss.BossPhaseTempoMultiplier;
            if (_bossPatternTimer > 0f)
            {
                return new OblivionBossCommand(enteredPhase2, false, false, false, _nextSafeInside, IsBossPhase2, phase, justEnteredPhaseC);
            }

            _bossPatternTimer = IsBossPhase3 ? 2.85f : (IsBossPhase2 ? 3.4f : 4.2f);
            int step = _bossPatternStep++ % (IsBossPhase2 ? 3 : 2);
            bool safeInside = _nextSafeInside;
            if (step == 2) _nextSafeInside = !_nextSafeInside;

            return new OblivionBossCommand(
                enteredPhase2,
                fireCrossLasers: step == 0,
                fireSpiralBarrage: step == 1,
                pulseSafeRingCollapse: step == 2,
                safeInsideRing: safeInside,
                isPhase2: IsBossPhase2,
                phase: phase,
                justEnteredPhaseC: justEnteredPhaseC);
        }

        private MonsterType RollVoidMob()
        {
            return CampaignWaveSchedules.Act4Void.GetPhaseByIndex(CurrentWave - 1).MonsterPool.Roll(_random);
        }
    }
}
