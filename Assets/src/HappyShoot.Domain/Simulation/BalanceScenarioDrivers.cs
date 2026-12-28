using System;
using System.Collections.Generic;
using HappyShoot.Domain.Combat;
using HappyShoot.Domain.Common;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.LevelDesign;
using HappyShoot.Domain.Leveling;
using HappyShoot.Domain.Projectiles;
using HappyShoot.Domain.Session;
using HappyShoot.Domain.Skills;
using HappyShoot.Domain.Skills.Evolution;
using HappyShoot.Domain.Spatial;
using HappyShoot.Domain.Waves;
using HappyShoot.Domain.World;

namespace HappyShoot.Domain.Simulation
{
    public struct SimHazardZone
    {
        public Vector2D Center;
        public float Radius;
        public float TelegraphRemaining;
        public float ActiveRemaining;
        public float DamagePerSec;
        public float TickTimer;
        public bool IsMagmaPool;
        public bool IsActive;
    }

    public struct ActiveBossTracker
    {
        public MonsterEntity Entity;
        public string Name;
        public MonsterType Type;
        public BossVariantId Variant;
        public float SpawnedAt;
        public float PatternTimer;
        public int PatternStep;
        public BossCombatPhase HighestPhase;
        public bool PhaseBEscortSpawned;
        public bool IsTracked;
    }

    public sealed class BalanceScenarioContext
    {
        public const int MaxHazards = 12;
        public const int MaxTrackedBosses = 4;

        public BalanceSimulationV2Options Options;
        public SkillConfigData Config;
        public AscensionContract Contract;
        public AscensionMutatorRules Mutators;
        public GameAct ActiveAct;
        public EventBus EventBus;
        public IRandomSource Random;
        public SpatialGrid2D<MonsterEntity> MonsterGrid;
        public MonsterSpawner Spawner;
        public ProjectileManager Projectiles;
        public EnemyProjectileSimulation EnemyProjectiles;
        public SkillFieldSimulation SkillFields;
        public LevelSystem LevelSystem;
        public GameSessionEntity Session;
        public FeverGaugeSystem Fever;
        public RelicManager Relics;
        public TrinityBurstSystem TrinityBurst;
        public FieldObjectManager FieldObjects;
        public BattleEventDirector BattleEvents;
        public WavePacingDirector WavePacing;
        public WavePressureBalancer PressureBalancer;
        public SquadFormationDirector SquadDirector;
        public SkillEvolutionManager EvolutionManager;
        public IBalanceBuildPolicy BuildPolicy;
        public ExpeditionParty Party;
        public PlayerEntity SoloPlayer;
        public ArcaneCoreEntity ActiveCore;

        public readonly SimHazardZone[] ActiveHazards = new SimHazardZone[MaxHazards];
        public int ActiveHazardCount;
        public readonly ActiveBossTracker[] TrackedBosses = new ActiveBossTracker[MaxTrackedBosses];
        public readonly List<BossTtkRecord> CompletedBossRecords = new List<BossTtkRecord>(8);
        public readonly List<Vector2D> LaserDirBuffer = new List<Vector2D>(6);

        public float ElapsedSeconds;
        public int TotalKills;
        public int PeakActiveMonsters;
        public int ReactionCount;
        public int TagSwitchCount;
        public int DashCount;
        public int BulletsClearedByDash;
        public int UpgradeCursor;
        public bool ShouldTerminateEarly;

        public PlayerEntity ActiveLeader => Party != null ? Party.ActiveLeader : SoloPlayer;

        public void AddHazard(Vector2D center, float radius, float telegraph, float duration, float dps, bool isMagmaPool = false)
        {
            if (ActiveHazardCount >= MaxHazards) return;
            ActiveHazards[ActiveHazardCount++] = new SimHazardZone
            {
                Center = center,
                Radius = radius,
                TelegraphRemaining = telegraph,
                ActiveRemaining = duration,
                DamagePerSec = dps,
                TickTimer = 0f,
                IsMagmaPool = isMagmaPool,
                IsActive = true
            };
        }

        public void TrackBoss(MonsterEntity boss, string name, BossVariantId variant = BossVariantId.None)
        {
            if (boss == null) return;
            for (int i = 0; i < MaxTrackedBosses; i++)
            {
                if (!TrackedBosses[i].IsTracked)
                {
                    TrackedBosses[i] = new ActiveBossTracker
                    {
                        Entity = boss,
                        Name = name ?? boss.TypeName,
                        Type = boss.Type,
                        Variant = variant,
                        SpawnedAt = ElapsedSeconds,
                        PatternTimer = 2.2f,
                        PatternStep = 0,
                        HighestPhase = boss.BossPhase,
                        PhaseBEscortSpawned = false,
                        IsTracked = true
                    };
                    return;
                }
            }
        }

        public bool HasLiveTrackedBoss()
        {
            for (int i = 0; i < MaxTrackedBosses; i++)
            {
                var b = TrackedBosses[i].Entity;
                if (TrackedBosses[i].IsTracked && b != null && b.IsActive && !b.IsDead) return true;
            }
            return false;
        }
    }

    public interface IBalanceScenarioDriver
    {
        void Initialize(BalanceScenarioContext ctx);
        void Tick(BalanceScenarioContext ctx, float dt);
    }

    /// <summary>
    /// Zero-GC Pure C# enemy ranged attack &amp; boss pattern dispatcher mirroring MonsterRangedDispatchHelper
    /// and BossCombatResolver so headless simulations experience real bullet &amp; hazard pressure.
    /// </summary>
    internal static class EnemyRangedSimDispatcher
    {
        public static void DispatchPendingRanged(BalanceScenarioContext ctx)
        {
            var monsters = ctx.Spawner.ActiveMonsters;
            var leader = ctx.ActiveLeader;
            if (leader == null) return;

            Vector2D playerPos = leader.Position;
            float projSpeedMult = ctx.Contract.EnemyProjectileSpeedMult * ctx.BattleEvents.WeatherEnemyProjectileSpeedMultiplier;

            for (int i = 0; i < monsters.Count; i++)
            {
                var m = monsters[i];
                if (!m.IsRanged || !m.IsActive || m.IsDead || !m.HasPendingRangedAttack) continue;
                m.ConsumePendingAttack();

                bool isBossOrElite = m.IsBoss || m.HasEliteAffix;
                Vector2D diff = playerPos - m.Position;
                Vector2D dir = diff.SqrMagnitude > 0.0001f ? diff.Normalized : Vector2D.Left;
                ref readonly MonsterArchetypeSpec spec = ref MonsterArchetypeCatalog.Get(m.Type);
                var profile = spec.RangedProfile;

                if (m.Affix == EliteAffixType.Barrage &&
                    (profile.ProjectileKind == MonsterRangedProjectileKind.None || profile.ProjectileKind == MonsterRangedProjectileKind.Bone))
                {
                    FireSpread(ctx.EnemyProjectiles, EnemyProjectileKind.SoulOrb, m.Position, dir,
                        3.8f * projSpeedMult, Math.Max(14f, m.ContactDamage * 0.75f), 3, 0.28f, true, false);
                    continue;
                }

                if (profile.TargetCoreFirst && ctx.ActiveCore != null && !ctx.ActiveCore.IsDestroyed)
                {
                    Vector2D cd = ctx.ActiveCore.Position - m.Position;
                    dir = cd.SqrMagnitude > 0.0001f ? cd.Normalized : Vector2D.Left;
                }

                float speed = (profile.ProjectileSpeed > 0f ? profile.ProjectileSpeed : 2.75f) * projSpeedMult;
                float dmg = profile.FixedProjectileDamage > 0f
                    ? profile.FixedProjectileDamage * ctx.Contract.MonsterDamageMult
                    : m.ContactDamage * (profile.ContactDamageMultiplier > 0f ? profile.ContactDamageMultiplier : 0.8f);

                if (ctx.Config?.Monsters != null && ctx.Config.Monsters.TryGetProjectileOverride(m.Type, out float ovSpd, out float ovDmg))
                {
                    if (ovSpd > 0f) speed = ovSpd * projSpeedMult;
                    if (ovDmg > 0f) dmg = ovDmg * ctx.Contract.MonsterDamageMult;
                }

                EnemyProjectileKind kind = profile.ProjectileKind switch
                {
                    MonsterRangedProjectileKind.DarkSlash => EnemyProjectileKind.DarkSlash,
                    MonsterRangedProjectileKind.SoulOrb => EnemyProjectileKind.SoulOrb,
                    MonsterRangedProjectileKind.BossFlame => EnemyProjectileKind.BossFlame,
                    MonsterRangedProjectileKind.MortarShell => EnemyProjectileKind.MortarShell,
                    _ => EnemyProjectileKind.Bone
                };
                bool bypass = isBossOrElite || profile.BypassNonBossBudget;
                FireSpread(ctx.EnemyProjectiles, kind, m.Position, dir, speed, dmg,
                    Math.Max(1, profile.BurstCount), profile.SpreadStepRadians, bypass, !bypass);
            }
        }

        public static void TickHazardsAndBossPatterns(BalanceScenarioContext ctx, float dt)
        {
            var leader = ctx.ActiveLeader;
            if (leader == null) return;

            for (int i = ctx.ActiveHazardCount - 1; i >= 0; i--)
            {
                ref var hz = ref ctx.ActiveHazards[i];
                if (hz.TelegraphRemaining > 0f)
                {
                    hz.TelegraphRemaining -= dt;
                    continue;
                }
                hz.ActiveRemaining -= dt;
                if (hz.IsMagmaPool)
                {
                    Act3VolcanoSimulation.ResolveMagmaPoolTick(hz.Center, hz.Radius, dt, leader, ctx.MonsterGrid);
                }
                else
                {
                    hz.TickTimer -= dt;
                    if (hz.TickTimer <= 0f)
                    {
                        hz.TickTimer = 0.35f;
                        BossCombatResolver.ResolveBossHazardTick(hz.Center, hz.Radius, hz.DamagePerSec, 0.35f, leader);
                    }
                }
                if (hz.ActiveRemaining <= 0f)
                {
                    hz.IsActive = false;
                    int last = --ctx.ActiveHazardCount;
                    if (i != last) ctx.ActiveHazards[i] = ctx.ActiveHazards[last];
                }
            }

            float projSpdMult = ctx.Contract.EnemyProjectileSpeedMult;
            for (int i = 0; i < BalanceScenarioContext.MaxTrackedBosses; i++)
            {
                ref var tr = ref ctx.TrackedBosses[i];
                if (!tr.IsTracked) continue;
                var boss = tr.Entity;

                if (boss == null || boss.IsDead || !boss.IsActive)
                {
                    ctx.CompletedBossRecords.Add(new BossTtkRecord(
                        tr.Name, tr.Type, tr.Variant, tr.SpawnedAt, ctx.ElapsedSeconds,
                        Math.Max(0.1f, ctx.ElapsedSeconds - tr.SpawnedAt), true, tr.HighestPhase, boss != null ? boss.GroggyCountThisFight : 0));
                    tr.IsTracked = false;
                    continue;
                }

                if (boss.BossPhase > tr.HighestPhase) tr.HighestPhase = boss.BossPhase;

                // Ascension T9+: Boss Phase B summons 1 escort elite
                if (ctx.Mutators.BossPhaseBSpawnsEscortElite && !tr.PhaseBEscortSpawned && boss.BossPhase >= BossCombatPhase.PhaseB)
                {
                    tr.PhaseBEscortSpawned = true;
                    var escDef = MonsterDefinition.FromConfig(MonsterType.DarkKnight, ctx.Config?.Monsters);
                    var scale = DifficultyCurveResolver.ComputeCampaignScaling(ctx.ActiveAct, ctx.ElapsedSeconds, ctx.LevelSystem.Level, in ctx.Contract, isBoss: false);
                    var escort = ctx.Spawner.SpawnByDefinition(escDef, boss.Position + new Vector2D(3.5f, 0f), scale.HpMultiplier, scale.DamageMultiplier);
                    escort.ApplyEliteAffix(EliteAffixType.Molten);
                }

                if (boss.IsBossGroggy || boss.IsInPhaseBreather) continue;

                tr.PatternTimer -= dt * boss.BossPhaseTempoMultiplier;
                if (tr.PatternTimer > 0f) continue;

                int phaseIdx = (int)boss.BossPhase;
                float ascCadence = ctx.Options.AscensionTier >= 6 ? 0.85f : 1.0f;
                tr.PatternTimer = (phaseIdx >= 2 ? 2.5f : (phaseIdx == 1 ? 3.2f : 4.0f)) * ascCadence;
                int step = tr.PatternStep++ % 3;
                Vector2D toPlayer = leader.Position - boss.Position;
                Vector2D dir = toPlayer.SqrMagnitude > 0.001f ? toPlayer.Normalized : Vector2D.Left;
                float baseDmg = Math.Max(10f, boss.ContactDamage * 0.60f);

                bool isStarterBoss = tr.Type == MonsterType.Boss && ctx.Options.AscensionTier < 6;
                if (step == 0)
                {
                    int bolts = isStarterBoss
                        ? (phaseIdx >= 2 ? 5 : (phaseIdx == 1 ? 4 : 3))
                        : (phaseIdx >= 2 ? 10 : (phaseIdx == 1 ? 7 : 5));
                    float boltSpeed = (isStarterBoss ? 3.6f : 4.5f) * projSpdMult;
                    float stepRad = (float)(Math.PI * 2.0 / bolts);
                    float baseA = (float)Math.Atan2(dir.Y, dir.X);
                    for (int b = 0; b < bolts; b++)
                    {
                        float a = baseA + b * stepRad;
                        ctx.EnemyProjectiles.Spawn(boss.Position, new Vector2D((float)Math.Cos(a), (float)Math.Sin(a)),
                            boltSpeed, baseDmg, 4.0f, 0.30f, EnemyProjectileKind.BossFlame, isBossOrElite: true, enforceNonBossBudget: false);
                    }
                }
                else if (step == 1)
                {
                    ctx.AddHazard(leader.Position, radius: 2.6f + phaseIdx * 0.35f, telegraph: 1.0f, duration: 2.2f, dps: baseDmg * 1.15f);
                }
                else if (tr.Type == MonsterType.BossDreadJuggernaut && ctx.ActiveCore != null)
                {
                    BossCombatResolver.ResolveBalthazarSiegeLaser(boss.Position, ctx.ActiveCore.Position, leader, ctx.ActiveCore, ctx.EventBus, boss);
                }
                else if (tr.Type == MonsterType.BossOblivionEmperor && phaseIdx >= 1)
                {
                    Act4VoidSimulation.ResolveSafeRingCollapse(boss.Position, 6.2f, (tr.PatternStep & 1) == 0, leader, baseDmg * 0.9f);
                }
                else
                {
                    int spreadCount = isStarterBoss ? (phaseIdx >= 2 ? 3 : 2) : (phaseIdx >= 2 ? 5 : 3);
                    float spreadSpeed = (isStarterBoss ? 4.0f : 5.2f) * projSpdMult;
                    FireSpread(ctx.EnemyProjectiles, EnemyProjectileKind.SoulOrb, boss.Position, dir,
                        spreadSpeed, baseDmg, spreadCount, 0.24f, true, false);
                }
            }
        }

        public static void FireSpread(
            EnemyProjectileSimulation sim, EnemyProjectileKind kind, Vector2D origin, Vector2D dir,
            float speed, float damage, int count, float spreadRad, bool isBossOrElite, bool enforceBudget)
        {
            if (count <= 1)
            {
                sim.Spawn(origin, dir, speed, damage, 4.2f, 0.25f, kind, isBossOrElite, enforceBudget);
                return;
            }
            float baseAng = (float)Math.Atan2(dir.Y, dir.X);
            int half = count / 2;
            for (int s = -half; s <= half; s++)
            {
                float a = baseAng + s * spreadRad;
                sim.Spawn(origin, new Vector2D((float)Math.Cos(a), (float)Math.Sin(a)),
                    speed, damage, 4.2f, 0.25f, kind, isBossOrElite, s == 0 && enforceBudget);
            }
        }
    }

    public sealed class Act1ScenarioDriver : IBalanceScenarioDriver
    {
        private Act1WaveDirector _waveDirector;
        private float _spawnTimer;
        private bool _spawnedBoss1, _spawnedBoss2, _spawnedBoss3, _spawnedOpeningElite;
        private MonsterEntity _activeBoss;

        public void Initialize(BalanceScenarioContext ctx)
        {
            _waveDirector = new Act1WaveDirector(ctx.Random);
            ctx.Session.StartGame(GameAct.Act1, GamePlayMode.TopDownSurvival);
            _spawnTimer = 0.2f;

            // Pre-seed 6 slimes around player so combat begins smoothly
            var slimeDef = MonsterDefinition.FromConfig(MonsterType.Slime, ctx.Config?.Monsters);
            var scale = DifficultyCurveResolver.ComputeCampaignScaling(GameAct.Act1, 0f, 1, in ctx.Contract);
            for (int i = 0; i < 6; i++)
            {
                float a = i * ((float)Math.PI * 2f / 6f);
                Vector2D p = ctx.ActiveLeader.Position + new Vector2D((float)Math.Cos(a) * 6.0f, (float)Math.Sin(a) * 6.0f);
                ctx.Spawner.SpawnByDefinition(slimeDef, p, scale.HpMultiplier, scale.DamageMultiplier);
            }
        }

        public void Tick(BalanceScenarioContext ctx, float dt)
        {
            var leader = ctx.ActiveLeader;
            if (leader == null || leader.IsDead) return;

            bool hasBoss = _activeBoss != null && _activeBoss.IsActive && !_activeBoss.IsDead;
            if (_spawnedBoss1 && !_waveDirector.Boss1Defeated && !hasBoss) _waveDirector.OnBossDefeated(1);
            if (_spawnedBoss2 && !_waveDirector.Boss2Defeated && !hasBoss) _waveDirector.OnBossDefeated(2);
            if (_spawnedBoss3 && !_waveDirector.Boss3Defeated && !hasBoss) _waveDirector.OnBossDefeated(3);

            ctx.WavePacing.IsBossActive = hasBoss;
            var pace = ctx.WavePacing.Update(dt, ctx.Contract.EliteAffixRateMult);
            ctx.PressureBalancer.Update(dt);
            _waveDirector.Update(dt);

            if (pace.ShouldTriggerWildEvent)
            {
                ctx.BattleEvents.TriggerRandomWildEvent(leader.Position, hasBoss);
            }
            if (pace.ShouldSpawnAffixElite && ctx.Spawner.ActiveCount < 450)
            {
                SpawnElite(ctx, pace.EliteAffix, pace.SecondaryEliteAffix);
            }
            if (!_spawnedOpeningElite && ctx.Mutators.SpawnOpeningEscortElite && ctx.ElapsedSeconds >= 16f)
            {
                _spawnedOpeningElite = true;
                SpawnElite(ctx, EliteAffixType.Barrage, EliteAffixType.None);
            }

            // Regular waves with DifficultyCurveResolver + WavePressureBalancer
            _spawnTimer -= dt;
            if (_spawnTimer <= 0f)
            {
                float baseInt = _waveDirector.GetBaseSpawnInterval(ctx.ElapsedSeconds);
                float rateMult = Math.Max(0.25f, pace.SpawnRateMultiplier * ctx.BattleEvents.WeatherSpawnMultiplier);
                _spawnTimer = Math.Max(0.10f, baseInt / rateMult);

                int cap = Math.Min(320, _waveDirector.GetBaseMaxMonsters(ctx.ElapsedSeconds, hasBoss, out _));
                if (ctx.Spawner.ActiveCount < cap)
                {
                    MonsterType rolled = _waveDirector.RollMonsterType(ctx.ElapsedSeconds);
                    int activeRanged = WavePressureBalancer.CountActiveRangedNonBoss(ctx.Spawner.ActiveMonsters);
                    rolled = WavePressureBalancer.SubstituteMeleeIfRangedCapped(rolled, activeRanged, _waveDirector.ActiveMajorPhaseNumber, hasBoss);
                    float ang = ctx.PressureBalancer.ComputeDirectionalSpawnAngle(leader.AimDirection, ctx.Random.NextFloat(), ctx.Random.NextFloat());
                    var scale = DifficultyCurveResolver.ComputeCampaignScaling(GameAct.Act1, ctx.ElapsedSeconds, ctx.LevelSystem.Level, in ctx.Contract);
                    var def = MonsterDefinition.FromConfig(rolled, ctx.Config?.Monsters);
                    Vector2D pos = leader.Position + new Vector2D((float)Math.Cos(ang) * 11.5f, (float)Math.Sin(ang) * 11.5f);
                    ctx.Spawner.SpawnByDefinition(def, pos, scale.HpMultiplier, scale.DamageMultiplier);
                }
            }

            // Tactical squads
            int sqCount = ctx.SquadDirector.TryAdvanceAndBuildSquad(
                dt, ctx.ElapsedSeconds, GameAct.Act1, leader.Position, leader.AimDirection, hasBoss,
                1.0f / Math.Max(1.0f, ctx.Mutators.SquadFrequencyMultiplier), out _, out int sqId);
            if (sqCount > 0 && ctx.Spawner.ActiveCount < 420)
            {
                var scale = DifficultyCurveResolver.ComputeCampaignScaling(GameAct.Act1, ctx.ElapsedSeconds, ctx.LevelSystem.Level, in ctx.Contract);
                for (int i = 0; i < sqCount; i++)
                {
                    var req = ctx.SquadDirector.GetPlannedMember(i);
                    var def = MonsterDefinition.FromConfig(req.Type, ctx.Config?.Monsters);
                    var m = ctx.Spawner.SpawnByDefinition(def, req.Position, scale.HpMultiplier, scale.DamageMultiplier);
                    m.AssignSquadRole(sqId, req.IsCaptain);
                }
            }

            CheckAct1BossSpawns(ctx, leader.Position);
        }

        private void CheckAct1BossSpawns(BalanceScenarioContext ctx, Vector2D playerPos)
        {
            var scale = DifficultyCurveResolver.ComputeCampaignScaling(GameAct.Act1, ctx.ElapsedSeconds, ctx.LevelSystem.Level, in ctx.Contract, isBoss: true);
            if (!_spawnedBoss1 && ctx.ElapsedSeconds >= Act1WaveDirector.Boss1SpawnTime)
            {
                _spawnedBoss1 = true;
                var def = MonsterDefinition.FromConfig(MonsterType.Boss, ctx.Config?.Monsters);
                _activeBoss = ctx.Spawner.SpawnByDefinition(def, playerPos + new Vector2D(8f, 0f), scale.HpMultiplier, scale.DamageMultiplier);
                ctx.TrackBoss(_activeBoss, "Goblin King");
            }
            else if (!_spawnedBoss2 && _waveDirector.CurrentPhase == Act1WavePhase.Boss2Spawned)
            {
                _spawnedBoss2 = true;
                var def = MonsterDefinition.FromConfig(MonsterType.Boss2, ctx.Config?.Monsters);
                _activeBoss = ctx.Spawner.SpawnByDefinition(def, playerPos + new Vector2D(8.5f, 0f), scale.HpMultiplier, scale.DamageMultiplier);
                ctx.TrackBoss(_activeBoss, "Dragon Fiend");
            }
            else if (!_spawnedBoss3 && _waveDirector.CurrentPhase == Act1WavePhase.Boss3Spawned)
            {
                _spawnedBoss3 = true;
                var def = MonsterDefinition.FromConfig(MonsterType.Boss3, ctx.Config?.Monsters);
                _activeBoss = ctx.Spawner.SpawnByDefinition(def, playerPos + new Vector2D(9f, 0f), scale.HpMultiplier, scale.DamageMultiplier);
                ctx.TrackBoss(_activeBoss, "Arch-Lich Malakar");
            }
        }

        private static void SpawnElite(BalanceScenarioContext ctx, EliteAffixType primary, EliteAffixType secondary)
        {
            MonsterType t = ctx.ElapsedSeconds < 90f ? MonsterType.Skeleton : MonsterType.DarkKnight;
            var def = MonsterDefinition.FromConfig(t, ctx.Config?.Monsters);
            var scale = DifficultyCurveResolver.ComputeCampaignScaling(GameAct.Act1, ctx.ElapsedSeconds, ctx.LevelSystem.Level, in ctx.Contract);
            float ang = ctx.Random.NextRange(0f, (float)(Math.PI * 2.0));
            Vector2D pos = ctx.ActiveLeader.Position + new Vector2D((float)Math.Cos(ang) * 10.5f, (float)Math.Sin(ang) * 10.5f);
            var m = ctx.Spawner.SpawnByDefinition(def, pos, scale.HpMultiplier, scale.DamageMultiplier);
            m.ApplyEliteAffix(primary);
            if (secondary != EliteAffixType.None) m.ApplySecondaryEliteAffix(secondary);
        }
    }
}
