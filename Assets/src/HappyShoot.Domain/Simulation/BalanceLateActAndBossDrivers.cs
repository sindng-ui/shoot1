using System;
using HappyShoot.Domain.Combat;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.LevelDesign;
using HappyShoot.Domain.Session;
using HappyShoot.Domain.Spatial;
using HappyShoot.Domain.Waves;

namespace HappyShoot.Domain.Simulation
{
    public sealed class Act3VolcanoScenarioDriver : IBalanceScenarioDriver
    {
        private Act3VolcanoSimulation _volcanoSim;

        public void Initialize(BalanceScenarioContext ctx)
        {
            _volcanoSim = new Act3VolcanoSimulation(ctx.Random);
            ctx.Session.StartAct3Volcano();

            var boost = ExpeditionStarterBoost.ApplyStandaloneBoost(GameAct.Act3, GamePlayMode.Act3Volcano, false, false, ctx.LevelSystem, ctx.Party, ctx.Relics, ctx.Fever, ctx.Session);
            if (ctx.Party == null)
            {
                ctx.LevelSystem.Reset(13);
                ctx.BuildPolicy.PrepareBossArenaBuild(ctx.ActiveLeader, null, ctx.EvolutionManager, 13, 1, ctx.Config);
            }
            else
            {
                for (int i = 0; i < boost.BonusRewardPicks + 7; i++)
                {
                    ctx.BuildPolicy.ApplyDeterministicLevelUp(ctx.ActiveLeader, ctx.Party, ctx.EvolutionManager, ctx.LevelSystem.Level, ctx.Options.EnableEvolutions, ctx.Config, ref ctx.UpgradeCursor);
                }
            }
        }

        public void Tick(BalanceScenarioContext ctx, float dt)
        {
            var leader = ctx.ActiveLeader;
            if (leader == null || leader.IsDead) return;

            ctx.PressureBalancer.Update(dt);
            var step = _volcanoSim.Update(dt);
            bool hasBoss = ctx.HasLiveTrackedBoss();

            if (step.ShouldSpawnMob && ctx.Spawner.ActiveCount < 300)
            {
                int ranged = WavePressureBalancer.CountActiveRangedNonBoss(ctx.Spawner.ActiveMonsters);
                var mobType = WavePressureBalancer.SubstituteMeleeIfRangedCapped(step.MobType, ranged, step.CurrentWave, hasBoss, MonsterType.MagmaSlime);
                float ang = ctx.PressureBalancer.ComputeDirectionalSpawnAngle(leader.AimDirection, ctx.Random.NextFloat(), ctx.Random.NextFloat());
                var scale = DifficultyCurveResolver.ComputeCampaignScaling(GameAct.Act3, ctx.ElapsedSeconds, ctx.LevelSystem.Level, in ctx.Contract);
                var def = MonsterDefinition.FromConfig(mobType, ctx.Config?.Monsters);
                ctx.Spawner.SpawnByDefinition(def, leader.Position + new Vector2D((float)Math.Cos(ang) * 12.5f, (float)Math.Sin(ang) * 12.5f), scale.HpMultiplier, scale.DamageMultiplier);
            }

            if (step.ShouldTriggerEruption)
            {
                for (int i = 0; i < step.EruptionZoneCount; i++)
                {
                    Vector2D p = leader.Position + new Vector2D(ctx.Random.NextRange(-7.0f, 7.0f), ctx.Random.NextRange(-5.0f, 5.0f));
                    ctx.AddHazard(p, 2.5f, 1.4f, 3.0f, Act3VolcanoSimulation.MagmaPoolPlayerDps, isMagmaPool: true);
                }
            }

            if (step.ShouldSpawnMidBoss)
            {
                var scale = DifficultyCurveResolver.ComputeCampaignScaling(GameAct.Act3, ctx.ElapsedSeconds, ctx.LevelSystem.Level, in ctx.Contract, isBoss: true);
                var mid = ctx.Spawner.SpawnBossVariant(BossVariantId.MagmaColossus, leader.Position + new Vector2D(0f, 9.5f), scale.HpMultiplier, scale.DamageMultiplier);
                ctx.TrackBoss(mid, "Magma Colossus", BossVariantId.MagmaColossus);
            }

            if (step.ShouldSpawnBoss)
            {
                var scale = DifficultyCurveResolver.ComputeCampaignScaling(GameAct.Act3, ctx.ElapsedSeconds, ctx.LevelSystem.Level, in ctx.Contract, isBoss: true);
                var def = MonsterDefinition.FromConfig(MonsterType.BossIgnisLord, ctx.Config?.Monsters);
                var boss = ctx.Spawner.SpawnByDefinition(def, leader.Position + new Vector2D(0f, 10.0f), scale.HpMultiplier, scale.DamageMultiplier);
                ctx.TrackBoss(boss, "Volcanic Lord Ignis");
            }

            int sqCount = ctx.SquadDirector.TryAdvanceAndBuildSquad(dt, ctx.ElapsedSeconds, GameAct.Act3, leader.Position, leader.AimDirection, hasBoss, 1.0f / Math.Max(1.0f, ctx.Mutators.SquadFrequencyMultiplier), out _, out int sqId);
            if (sqCount > 0 && ctx.Spawner.ActiveCount < 360)
            {
                var scale = DifficultyCurveResolver.ComputeCampaignScaling(GameAct.Act3, ctx.ElapsedSeconds, ctx.LevelSystem.Level, in ctx.Contract);
                for (int i = 0; i < sqCount; i++)
                {
                    var req = ctx.SquadDirector.GetPlannedMember(i);
                    var def = MonsterDefinition.FromConfig(req.Type, ctx.Config?.Monsters);
                    var m = ctx.Spawner.SpawnByDefinition(def, req.Position, scale.HpMultiplier, scale.DamageMultiplier);
                    m.AssignSquadRole(sqId, req.IsCaptain);
                }
            }
        }
    }

    public sealed class Act4VoidScenarioDriver : IBalanceScenarioDriver
    {
        private Act4VoidSimulation _voidSim;

        public void Initialize(BalanceScenarioContext ctx)
        {
            _voidSim = new Act4VoidSimulation(ctx.Random);
            ctx.Session.StartAct4VoidCitadel();

            var boost = ExpeditionStarterBoost.ApplyStandaloneBoost(GameAct.Act4, GamePlayMode.Act4VoidCitadel, false, false, ctx.LevelSystem, ctx.Party, ctx.Relics, ctx.Fever, ctx.Session);
            if (ctx.Party == null)
            {
                ctx.LevelSystem.Reset(19);
                ctx.BuildPolicy.PrepareBossArenaBuild(ctx.ActiveLeader, null, ctx.EvolutionManager, 19, 2, ctx.Config);
            }
            else
            {
                ctx.BuildPolicy.PrepareBossArenaBuild(ctx.ActiveLeader, ctx.Party, ctx.EvolutionManager, 19, 2, ctx.Config);
                for (int i = 0; i < boost.BonusRewardPicks; i++)
                {
                    ctx.BuildPolicy.ApplyDeterministicLevelUp(ctx.ActiveLeader, ctx.Party, ctx.EvolutionManager, ctx.LevelSystem.Level, ctx.Options.EnableEvolutions, ctx.Config, ref ctx.UpgradeCursor);
                }
            }
        }

        public void Tick(BalanceScenarioContext ctx, float dt)
        {
            var leader = ctx.ActiveLeader;
            if (leader == null || leader.IsDead) return;

            ctx.PressureBalancer.Update(dt);
            var step = _voidSim.Update(dt);
            bool hasBoss = ctx.HasLiveTrackedBoss();

            if (step.ShouldSpawnMob && ctx.Spawner.ActiveCount < 320)
            {
                int ranged = WavePressureBalancer.CountActiveRangedNonBoss(ctx.Spawner.ActiveMonsters);
                var mobType = WavePressureBalancer.SubstituteMeleeIfRangedCapped(step.MobType, ranged, step.CurrentWave, hasBoss, MonsterType.VoidStalker);
                float ang = ctx.PressureBalancer.ComputeDirectionalSpawnAngle(leader.AimDirection, ctx.Random.NextFloat(), ctx.Random.NextFloat());
                var scale = DifficultyCurveResolver.ComputeCampaignScaling(GameAct.Act4, ctx.ElapsedSeconds, ctx.LevelSystem.Level, in ctx.Contract);
                var def = MonsterDefinition.FromConfig(mobType, ctx.Config?.Monsters);
                ctx.Spawner.SpawnByDefinition(def, leader.Position + new Vector2D((float)Math.Cos(ang) * 12.5f, (float)Math.Sin(ang) * 12.5f), scale.HpMultiplier, scale.DamageMultiplier);
            }

            if (step.ShouldSpawnRift)
            {
                Vector2D riftPos = leader.Position + new Vector2D(ctx.Random.NextRange(-6.0f, 6.0f), ctx.Random.NextRange(-4.5f, 4.5f));
                _voidSim.SpawnVoidRift(riftPos);
            }

            if (_voidSim.ActiveRifts.Count > 0)
            {
                _voidSim.DamageVoidRiftsNear(leader.Position, 5.5f, 140f * dt, leader, ctx.Party, ctx.MonsterGrid, ctx.EventBus);
            }

            if (step.ShouldSpawnMidBoss)
            {
                var scale = DifficultyCurveResolver.ComputeCampaignScaling(GameAct.Act4, ctx.ElapsedSeconds, ctx.LevelSystem.Level, in ctx.Contract, isBoss: true);
                var mid = ctx.Spawner.SpawnBossVariant(BossVariantId.VoidExecutor, leader.Position + new Vector2D(0f, 9.5f), scale.HpMultiplier, scale.DamageMultiplier);
                ctx.TrackBoss(mid, "Void Executor", BossVariantId.VoidExecutor);
            }

            if (step.ShouldSpawnBoss)
            {
                var scale = DifficultyCurveResolver.ComputeCampaignScaling(GameAct.Act4, ctx.ElapsedSeconds, ctx.LevelSystem.Level, in ctx.Contract, isBoss: true);
                var def = MonsterDefinition.FromConfig(MonsterType.BossOblivionEmperor, ctx.Config?.Monsters);
                var boss = ctx.Spawner.SpawnByDefinition(def, leader.Position + new Vector2D(0f, 10.5f), scale.HpMultiplier, scale.DamageMultiplier);
                ctx.TrackBoss(boss, "Void Emperor Oblivion");
            }

            int sqCount = ctx.SquadDirector.TryAdvanceAndBuildSquad(dt, ctx.ElapsedSeconds, GameAct.Act4, leader.Position, leader.AimDirection, hasBoss, 1.0f / Math.Max(1.0f, ctx.Mutators.SquadFrequencyMultiplier), out _, out int sqId);
            if (sqCount > 0 && ctx.Spawner.ActiveCount < 380)
            {
                var scale = DifficultyCurveResolver.ComputeCampaignScaling(GameAct.Act4, ctx.ElapsedSeconds, ctx.LevelSystem.Level, in ctx.Contract);
                for (int i = 0; i < sqCount; i++)
                {
                    var req = ctx.SquadDirector.GetPlannedMember(i);
                    var def = MonsterDefinition.FromConfig(req.Type, ctx.Config?.Monsters);
                    var m = ctx.Spawner.SpawnByDefinition(def, req.Position, scale.HpMultiplier, scale.DamageMultiplier);
                    m.AssignSquadRole(sqId, req.IsCaptain);
                }
            }
        }
    }

    /// <summary>
    /// Isolated Boss TTK benchmark arena verifying standard-build Time-To-Kill, 3-Phase transitions,
    /// and Break/Groggy mechanics across Act 1 Boss 1~3 and Act 2~4 Mid/Final bosses.
    /// </summary>
    public sealed class BossArenaScenarioDriver : IBalanceScenarioDriver
    {
        private MonsterEntity _boss;
        private float _escortTimer = 7.5f;

        public void Initialize(BalanceScenarioContext ctx)
        {
            var opt = ctx.Options;
            ctx.Session.StartGame(opt.ArenaAct, GamePlayMode.TopDownSurvival);
            ctx.LevelSystem.Reset(Math.Max(1, opt.ArenaBuildLevel));
            ctx.BuildPolicy.PrepareBossArenaBuild(
                ctx.ActiveLeader, ctx.Party, ctx.EvolutionManager,
                Math.Max(1, opt.ArenaBuildLevel), Math.Max(0, opt.ArenaEvolutionCount), ctx.Config);

            var scale = DifficultyCurveResolver.ComputeCampaignScaling(
                opt.ArenaAct, opt.ArenaReferenceElapsedSec, opt.ArenaBuildLevel, in ctx.Contract, isBoss: true);

            Vector2D spawnPos = ctx.ActiveLeader.Position + new Vector2D(6.5f, 0f);
            if (opt.ArenaBossVariant != BossVariantId.None)
            {
                _boss = ctx.Spawner.SpawnBossVariant(opt.ArenaBossVariant, spawnPos, scale.HpMultiplier, scale.DamageMultiplier);
                string label = !string.IsNullOrEmpty(opt.ArenaLabel) ? opt.ArenaLabel : BossEncounterCatalog.GetVariant(opt.ArenaBossVariant).DisplayName;
                ctx.TrackBoss(_boss, label, opt.ArenaBossVariant);
            }
            else
            {
                var def = MonsterDefinition.FromConfig(opt.ArenaBossType, ctx.Config?.Monsters);
                _boss = ctx.Spawner.SpawnByDefinition(def, spawnPos, scale.HpMultiplier, scale.DamageMultiplier);
                string label = !string.IsNullOrEmpty(opt.ArenaLabel) ? opt.ArenaLabel : def.Name;
                ctx.TrackBoss(_boss, label);
            }
        }

        public void Tick(BalanceScenarioContext ctx, float dt)
        {
            if (_boss == null || _boss.IsDead || !_boss.IsActive)
            {
                // Let dispatcher finalize BossTtkRecord, then end early cleanly
                if (ctx.CompletedBossRecords.Count > 0)
                {
                    ctx.ShouldTerminateEarly = true;
                }
                return;
            }

            // Light escort adds (1 every 9s, max 3) for realistic AoE/Fever/status interplay without skewing boss TTK
            _escortTimer -= dt;
            if (_escortTimer <= 0f)
            {
                _escortTimer = 9.0f;
                if (ctx.Spawner.ActiveCount < 4)
                {
                    var def = MonsterDefinition.FromConfig(MonsterType.Slime, ctx.Config?.Monsters);
                    float a = ctx.Random.NextRange(0f, (float)(Math.PI * 2.0));
                    Vector2D p = _boss.Position + new Vector2D((float)Math.Cos(a) * 3.5f, (float)Math.Sin(a) * 3.5f);
                    ctx.Spawner.SpawnByDefinition(def, p, hpMultiplier: 1.5f, damageMultiplier: 0.6f);
                }
            }
        }
    }

    public sealed class Act2BastionScenarioDriver : IBalanceScenarioDriver
    {
        private readonly BastionDefenseTimeline _timeline = new BastionDefenseTimeline();
        private bool _auraApplied;
        private float _turretTimer = 1.4f;
        private bool _spawnedJuggernaut, _spawnedBalthazar;
        private MonsterEntity _juggernaut;

        public void Initialize(BalanceScenarioContext ctx)
        {
            ctx.Session.StartBastionDefense();
            ctx.ActiveCore = new ArcaneCoreEntity(Vector2D.Zero, ArcaneCoreEntity.DefaultMaxHealth, ArcaneCoreEntity.DefaultDefenseArmor, ArcaneCoreEntity.DefaultAuraRadius, ctx.EventBus);
            ctx.Spawner.ActiveCore = ctx.ActiveCore;

            var boost = ExpeditionStarterBoost.ApplyStandaloneBoost(GameAct.Act2, GamePlayMode.BastionDefense, false, false, ctx.LevelSystem, ctx.Party, ctx.Relics, ctx.Fever, ctx.Session);
            if (ctx.Party == null)
            {
                ctx.LevelSystem.Reset(7);
                ctx.BuildPolicy.PrepareBossArenaBuild(ctx.ActiveLeader, null, ctx.EvolutionManager, 7, 0, ctx.Config);
            }
            else
            {
                for (int i = 0; i < boost.BonusRewardPicks + 3; i++)
                {
                    ctx.BuildPolicy.ApplyDeterministicLevelUp(ctx.ActiveLeader, ctx.Party, ctx.EvolutionManager, ctx.LevelSystem.Level, ctx.Options.EnableEvolutions, ctx.Config, ref ctx.UpgradeCursor);
                }
            }

            ctx.EventBus.Subscribe<MonsterDiedEvent>(e => BastionCombatResolver.HarvestSoulEnergy(ctx.ActiveCore, e.Position));
            ctx.EventBus.Subscribe<ArcaneCoreSupernovaEvent>(e => BastionCombatResolver.ResolveSupernova(e, ctx.Spawner, ctx.MonsterGrid));
        }

        public void Tick(BalanceScenarioContext ctx, float dt)
        {
            if (ctx.ActiveCore == null || ctx.ActiveCore.IsDestroyed)
            {
                ctx.ShouldTerminateEarly = true;
                return;
            }

            ctx.ActiveCore.Update(dt);
            BastionCombatResolver.TickGuardianAura(ctx.ActiveCore, ctx.ActiveLeader, dt, ref _auraApplied);

            _turretTimer -= dt;
            if (_turretTimer <= 0f)
            {
                _turretTimer = 1.5f;
                BastionCombatResolver.FireCrystalTurret(ctx.ActiveCore, ctx.MonsterGrid, ctx.EventBus);
            }
            if (ctx.ActiveCore.IsSupernovaReady) ctx.ActiveCore.TryReleaseSupernova();

            var step = _timeline.Update(dt);
            if (step.SpawnWaveNumber > 0 && ctx.Spawner.ActiveCount < 240)
            {
                var squad = BastionDefenseTimeline.GetSiegeSquad(step.SpawnWaveNumber);
                var scale = DifficultyCurveResolver.ComputeCampaignScaling(GameAct.Act2, ctx.ElapsedSeconds, ctx.LevelSystem.Level, in ctx.Contract);
                for (int i = 0; i < squad.Length; i++)
                {
                    float a = ctx.Random.NextRange(0f, (float)(Math.PI * 2.0));
                    Vector2D pos = new Vector2D((float)Math.Cos(a) * 14f, (float)Math.Sin(a) * 14f);
                    var def = MonsterDefinition.FromConfig(squad[i], ctx.Config?.Monsters);
                    ctx.Spawner.SpawnByDefinition(def, pos, scale.HpMultiplier, scale.DamageMultiplier);
                }
            }

            if (step.DefenseCompleted && !_spawnedJuggernaut)
            {
                _spawnedJuggernaut = true;
                ctx.ActiveCore.ForceSupernova();
                var scale = DifficultyCurveResolver.ComputeCampaignScaling(GameAct.Act2, ctx.ElapsedSeconds, ctx.LevelSystem.Level, in ctx.Contract, isBoss: true);
                var def = MonsterDefinition.FromConfig(MonsterType.BossDreadJuggernaut, ctx.Config?.Monsters);
                _juggernaut = ctx.Spawner.SpawnByDefinition(def, new Vector2D(10f, 0f), scale.HpMultiplier, scale.DamageMultiplier);
                ctx.TrackBoss(_juggernaut, "Dread Juggernaut");
            }
            else if (_spawnedJuggernaut && !_spawnedBalthazar && (_juggernaut == null || _juggernaut.IsDead || !_juggernaut.IsActive))
            {
                _spawnedBalthazar = true;
                var scale = DifficultyCurveResolver.ComputeCampaignScaling(GameAct.Act2, ctx.ElapsedSeconds, ctx.LevelSystem.Level, in ctx.Contract, isBoss: true);
                var def = MonsterDefinition.FromConfig(MonsterType.BossBerserkBalthazar, ctx.Config?.Monsters);
                var boss = ctx.Spawner.SpawnByDefinition(def, new Vector2D(8.5f, 0f), scale.HpMultiplier, scale.DamageMultiplier);
                ctx.TrackBoss(boss, "Iron Warlord Balthazar");
            }
        }
    }
}
