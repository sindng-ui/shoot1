using System;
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
using HappyShoot.Domain.Stats;
using HappyShoot.Domain.Waves;
using HappyShoot.Domain.World;

namespace HappyShoot.Domain.Simulation
{
    public static partial class HeadlessBalanceSimulator
    {
        private static BalanceSimulationReport ExecuteV2Internal(
            BalanceSimulationV2Options options,
            IBalanceActorBrain actorBrain,
            IBalanceBuildPolicy buildPolicy,
            int measureAllocSteps,
            out long measuredAllocBytes,
            int warmupSteps = 60)
        {
            measuredAllocBytes = 0;
            options ??= new BalanceSimulationV2Options();
            float duration = Math.Max(1f, options.DurationSeconds);
            float dt = Math.Clamp(options.FixedDeltaTime, 1f / 120f, 0.1f);
            actorBrain ??= new DefaultBalanceActorBrain();
            buildPolicy ??= DefaultBalanceBuildPolicy.Instance;
            SkillConfigData config = options.ConfigOverride ?? (options.UseConfigSsot ? SkillBalanceJsonReader.LoadFromResourcesOrDefault() : new SkillConfigData());

            var prevTracker = DamageMeterTracker.ActiveTracker;
            int prevRangedBonus = WavePressureBalancer.GlobalBonusRangedCap;
            bool prevChrono = MonsterEntity.GlobalChronoStasisActive;
            var prevCurvePolicy = DifficultyCurveResolver.ActivePolicy;

            SkillFieldSimulation skillFields = null;
            try
            {
                var ctx = BuildScenarioContext(options, config, buildPolicy, out var tracker, out var driver);
                skillFields = ctx.SkillFields;
                driver.Initialize(ctx);
                actorBrain.Initialize(ctx, options.Seed);

                int totalSteps = (int)Math.Ceiling(duration / dt);
                long allocStart = 0;
                int allocStartStep = measureAllocSteps > 0 ? warmupSteps : -1;
                int allocEndStep = measureAllocSteps > 0 ? warmupSteps + measureAllocSteps : -1;

                for (int step = 0; step < totalSteps; step++)
                {
                    if (ctx.ShouldTerminateEarly || IsRunDefeated(ctx)) break;
                    float stepDt = Math.Min(dt, duration - ctx.ElapsedSeconds);
                    if (stepDt <= 0f) break;

                    if (step == allocStartStep)
                    {
                        GC.Collect();
                        GC.WaitForPendingFinalizers();
                        allocStart = GC.GetAllocatedBytesForCurrentThread();
                    }

                    TickV2Step(ctx, driver, actorBrain, stepDt);

                    if (step == allocEndStep)
                    {
                        measuredAllocBytes = Math.Max(0L, GC.GetAllocatedBytesForCurrentThread() - allocStart);
                        break;
                    }
                }

                for (int i = 0; i < BalanceScenarioContext.MaxTrackedBosses; i++)
                {
                    ref var tr = ref ctx.TrackedBosses[i];
                    if (!tr.IsTracked) continue;
                    var boss = tr.Entity;
                    bool dead = boss == null || boss.IsDead || !boss.IsActive;
                    ctx.CompletedBossRecords.Add(new BossTtkRecord(
                        tr.Name, tr.Type, tr.Variant, tr.SpawnedAt, ctx.ElapsedSeconds,
                        Math.Max(0.1f, ctx.ElapsedSeconds - tr.SpawnedAt), dead, tr.HighestPhase,
                        boss != null ? boss.GroggyCountThisFight : 0));
                    tr.IsTracked = false;
                }

                return BuildV2Report(ctx, tracker, duration);
            }
            finally
            {
                skillFields?.Dispose();
                DamageMeterTracker.ActiveTracker = prevTracker;
                WavePressureBalancer.GlobalBonusRangedCap = prevRangedBonus;
                MonsterEntity.GlobalChronoStasisActive = prevChrono;
                DifficultyCurveResolver.ActivePolicy = prevCurvePolicy;
            }
        }

        private static BalanceScenarioContext BuildScenarioContext(
            BalanceSimulationV2Options opt, SkillConfigData cfg, IBalanceBuildPolicy buildPolicy,
            out DamageMeterTracker tracker, out IBalanceScenarioDriver driver)
        {
            var eventBus = new EventBus();
            var rng = new SeededRandomSource(opt.Seed);
            var contract = AscensionContract.ForTier(opt.AscensionTier);
            var mutators = AscensionMutatorRules.ForTier(opt.AscensionTier);
            GameAct act = ResolveScenarioAct(opt);

            var grid = new SpatialGrid2D<MonsterEntity>(4.0f);
            var spawner = new MonsterSpawner(grid, eventBus, initialPoolSize: 320);
            spawner.ActiveBossPhasePolicy = new AscensionBossPhasePolicy(mutators);
            WavePressureBalancer.GlobalBonusRangedCap = mutators.BonusRangedMobCap;

            var proj = new ProjectileManager(160, eventBus);
            var enemyProj = new EnemyProjectileSimulation(256);
            var skillFields = new SkillFieldSimulation(eventBus, rng);
            tracker = new DamageMeterTracker();
            DamageMeterTracker.ActiveTracker = tracker;

            var expCfg = cfg.Exp ?? new ExpConfig();
            var levelSystem = new LevelSystem(eventBus, startingLevel: 1, config: expCfg);
            var session = new GameSessionEntity(eventBus);
            var fever = new FeverGaugeSystem(eventBus) { ActiveMonsterGrid = grid };
            var relics = new RelicManager(eventBus, opt.Seed);
            var trinity = new TrinityBurstSystem(null, eventBus);
            var fieldObjects = new FieldObjectManager(eventBus, opt.Seed) { SpawnIntervalMultiplier = mutators.FieldObjectIntervalMultiplier };
            var battleEvents = new BattleEventDirector(eventBus, opt.Seed);
            battleEvents.ApplyAscensionMutators(in mutators);
            var wavePacing = new WavePacingDirector(eventBus, opt.Seed);
            wavePacing.ApplyAscensionMutators(in mutators);
            var evolution = buildPolicy.CreateEvolutionManager(cfg, eventBus);

            bool useParty = opt.EnablePartyTriad || opt.Scenario == BalanceScenarioKind.PartyTriadAct1 || opt.Scenario == BalanceScenarioKind.PartyTriadAct4;
            ExpeditionParty party = null;
            PlayerEntity solo = null;

            if (useParty)
            {
                var wiz = PlayerClassFactory.CreatePlayer(1, CharacterClassType.Wizard, Vector2D.Zero, eventBus, opt.StartSkillId ?? SkillIds.Fireball);
                var war = PlayerClassFactory.CreatePlayer(2, CharacterClassType.Warrior, Vector2D.Zero, eventBus);
                var rngHero = PlayerClassFactory.CreatePlayer(3, CharacterClassType.Ranger, Vector2D.Zero, eventBus);
                party = new ExpeditionParty(wiz, war, rngHero, warriorUnlocked: true, rangerUnlocked: true, startingLeader: opt.HeroClass, eventBus: eventBus);
                for (int i = 0; i < party.Slots.Count; i++)
                {
                    var h = party.Slots[i].Hero;
                    h.SetRandomSeed(opt.Seed + i * 31);
                    h.SetHealingEfficiencyMultiplier(mutators.HealingEfficiencyMultiplier);
                    SyncStarterSkillsToSsot(h, buildPolicy, cfg);
                    buildPolicy.ApplyMetaProfile(h, opt.MetaTier, i == 0 ? relics : null, i == 0 ? fever : null, opt.AscensionTier);
                }
            }
            else
            {
                solo = PlayerClassFactory.CreatePlayer(1, opt.HeroClass, Vector2D.Zero, eventBus, opt.StartSkillId);
                solo.SetRandomSeed(opt.Seed);
                solo.SetHealingEfficiencyMultiplier(mutators.HealingEfficiencyMultiplier);
                SyncStarterSkillsToSsot(solo, buildPolicy, cfg);
                buildPolicy.ApplyMetaProfile(solo, opt.MetaTier, relics, fever, opt.AscensionTier);
            }

            var ctx = new BalanceScenarioContext
            {
                Options = opt, Config = cfg, Contract = contract, Mutators = mutators, ActiveAct = act,
                EventBus = eventBus, Random = rng, MonsterGrid = grid, Spawner = spawner,
                Projectiles = proj, EnemyProjectiles = enemyProj, SkillFields = skillFields,
                LevelSystem = levelSystem, Session = session, Fever = fever, Relics = relics,
                TrinityBurst = trinity, FieldObjects = fieldObjects, BattleEvents = battleEvents,
                WavePacing = wavePacing, PressureBalancer = new WavePressureBalancer(),
                SquadDirector = new SquadFormationDirector(null, eventBus), EvolutionManager = evolution,
                BuildPolicy = buildPolicy, Party = party, SoloPlayer = solo
            };

            WireScenarioEvents(ctx);
            driver = CreateScenarioDriver(opt.Scenario);
            return ctx;
        }

        private static void SyncStarterSkillsToSsot(PlayerEntity hero, IBalanceBuildPolicy policy, SkillConfigData cfg)
        {
            if (hero == null || cfg == null) return;
            var skills = hero.Skills;
            for (int i = 0; i < skills.Count; i++)
            {
                SkillBalanceJsonReader.ApplyLevelTuning(skills[i], skills[i].Level, cfg);
            }
        }

        private static void WireScenarioEvents(BalanceScenarioContext ctx)
        {
            var bus = ctx.EventBus;
            bus.Subscribe<MonsterDiedEvent>(evt =>
            {
                ctx.TotalKills++;
                if (ctx.Options.AutoLevelUpSkills && evt.ExpValue > 0 && ctx.Options.Scenario != BalanceScenarioKind.BossArena)
                {
                    ctx.LevelSystem.AddExp(evt.ExpValue);
                }
                bool isElite = evt.ExpValue >= 18 && !evt.IsBoss;
                ctx.Fever.RegisterKill(evt.IsBoss, isElite, ctx.ActiveLeader);
                ctx.Relics.OnMonsterKilled(ctx.ActiveLeader, evt.Position, Math.Max(40f, evt.ExpValue * 12f), ctx.MonsterGrid);
            });

            bus.Subscribe<ElementalReactionTriggeredEvent>(evt =>
            {
                ctx.ReactionCount++;
                ctx.Relics.OnElementalReactionTriggered(ctx.ActiveLeader, ctx.Fever);
                if (evt.IsTagResonance && ctx.Party != null)
                {
                    ctx.TrinityBurst.NotifyTagResonance(ctx.Party, ctx.MonsterGrid);
                }
            });

            bus.Subscribe<BossGroggyStateChangedEvent>(evt =>
            {
                if (evt.IsGroggy) ctx.Fever.AddBonusCharge(evt.FeverBonusCharge, ctx.ActiveLeader);
            });

            bus.Subscribe<BossPhaseBreatherPulseEvent>(evt =>
            {
                ctx.EnemyProjectiles.ClearEnemyProjectilesInRadius(evt.BossPosition, evt.ClearRadius, bus);
            });

            bus.Subscribe<SolarWheelInterceptPulseEvent>(evt =>
            {
                ctx.EnemyProjectiles.TryInterceptSingleEnemyProjectile(evt.Center, evt.Radius, bus);
            });

            bus.Subscribe<MonsterDeathShardBurstEvent>(evt =>
            {
                int count = Math.Clamp(evt.ShardCount, 1, 8);
                float stepA = (float)(Math.PI * 2.0 / count);
                float spd = Math.Max(2.5f, evt.Speed) * ctx.Contract.EnemyProjectileSpeedMult;
                for (int i = 0; i < count; i++)
                {
                    float a = 0.785398f + i * stepA;
                    ctx.EnemyProjectiles.Spawn(evt.Position, new Vector2D((float)Math.Cos(a), (float)Math.Sin(a)),
                        spd, evt.Damage, 3.2f, 0.22f, EnemyProjectileKind.DarkSlash, isBossOrElite: true, enforceNonBossBudget: false);
                }
            });

            if (ctx.Party != null)
            {
                for (int i = 0; i < ctx.Party.Slots.Count; i++)
                {
                    ctx.Party.Slots[i].Hero.OnPhoenixReviveTriggered += p => ctx.Relics.OnPhoenixReviveTriggered(p, ctx.MonsterGrid);
                }
            }
            else if (ctx.SoloPlayer != null)
            {
                ctx.SoloPlayer.OnPhoenixReviveTriggered += p => ctx.Relics.OnPhoenixReviveTriggered(p, ctx.MonsterGrid);
            }

            ctx.LevelSystem.OnLevelUp += newLevel =>
            {
                if (ctx.Options.AutoLevelUpSkills && ctx.Options.Scenario != BalanceScenarioKind.BossArena)
                {
                    ctx.BuildPolicy.ApplyDeterministicLevelUp(
                        ctx.ActiveLeader, ctx.Party, ctx.EvolutionManager, newLevel,
                        ctx.Options.EnableEvolutions, ctx.Config, ref ctx.UpgradeCursor);
                }
            };
        }

        private static void TickV2Step(
            BalanceScenarioContext ctx, IBalanceScenarioDriver driver, IBalanceActorBrain brain, float dt)
        {
            var leader = ctx.ActiveLeader;
            if (leader == null || leader.IsDead) return;

            ctx.Session.Update(dt);
            ctx.BattleEvents.Update(dt, leader, ctx.Spawner, ctx.Session, ctx.HasLiveTrackedBoss());
            float bloodMoonSpd = ctx.BattleEvents.ActiveWeather == BattleWeatherType.BloodMoon ? ctx.Mutators.BloodMoonEnemySpeedBonus : 1.0f;
            ctx.Spawner.EnemySpeedMultiplier = ctx.Contract.MonsterSpeedMult * bloodMoonSpd;
            ctx.Fever.Update(dt, leader);
            ctx.Relics.Update(dt, leader, ctx.MonsterGrid);
            ctx.TrinityBurst.Update(dt);
            if (ctx.Party != null) ctx.Party.Update(dt, ctx.MonsterGrid, ctx.Projectiles);

            brain.Tick(ctx, dt);
            leader = ctx.ActiveLeader;
            if (leader == null || leader.IsDead) return;

            driver.Tick(ctx, dt);
            if (ctx.ShouldTerminateEarly) return;

            leader.Update(dt, ctx.MonsterGrid, ctx.Projectiles);
            ctx.Projectiles.Update(dt, ctx.MonsterGrid);
            ctx.SkillFields.Tick(dt, leader, ctx.MonsterGrid, isSideScrollMode: false);
            ctx.Spawner.Update(leader, dt);
            EnemyRangedSimDispatcher.DispatchPendingRanged(ctx);
            EnemyRangedSimDispatcher.TickHazardsAndBossPatterns(ctx, dt);
            ctx.EnemyProjectiles.Update(dt, leader, ctx.ActiveCore, null);

            bool allowObjects = ctx.Options.Scenario != BalanceScenarioKind.BossArena;
            ctx.FieldObjects.Update(dt, leader, ctx.Party, ctx.MonsterGrid, null, ctx.Session, allowObjects, ctx.ActiveCore);

            if (ctx.Spawner.ActiveCount > ctx.PeakActiveMonsters) ctx.PeakActiveMonsters = ctx.Spawner.ActiveCount;
            ctx.ElapsedSeconds += dt;
        }

        private static BalanceSimulationReport BuildV2Report(
            BalanceScenarioContext ctx, DamageMeterTracker tracker, float duration)
        {
            var leader = ctx.ActiveLeader;
            float elapsed = Math.Max(0.1f, ctx.ElapsedSeconds);
            var summaries = tracker.BuildAllSkillSummaries(elapsed);
            string[] corePool = ctx.BuildPolicy.GetCoreSkillPool(ctx.Options.HeroClass);

            float coreSum = 0f;
            for (int i = 0; i < summaries.Length; i++)
            {
                if (IsCoreOrEvolved(summaries[i].SkillId, corePool)) coreSum += summaries[i].TotalDamage;
            }

            var shares = new SkillShareRecord[summaries.Length];
            for (int i = 0; i < summaries.Length; i++)
            {
                bool isCore = IsCoreOrEvolved(summaries[i].SkillId, corePool);
                float corePct = isCore && coreSum > 0.01f ? summaries[i].TotalDamage / coreSum * 100f : 0f;
                shares[i] = new SkillShareRecord(summaries[i].SkillId, summaries[i].TotalDamage, summaries[i].SharePercent, corePct, isCore);
            }

            float maxCore = 0f, minCore = 100f;
            for (int c = 0; c < corePool.Length; c++)
            {
                float combined = BalanceKpiEvaluator.FindCoreFamilyShare(shares, corePool[c]);
                if (combined > maxCore) maxCore = combined;
                if (combined < minCore) minCore = combined;
            }

            string topId = shares.Length > 0 ? shares[0].SkillId : "-";
            float topShare = shares.Length > 0 ? shares[0].SharePercent : 0f;
            bool coreOk = ctx.ActiveCore == null || !ctx.ActiveCore.IsDestroyed;
            bool defeated = IsRunDefeated(ctx);
            bool survivedFull = !defeated && coreOk && (ctx.ElapsedSeconds >= duration - 0.05f ||
                (ctx.Options.Scenario == BalanceScenarioKind.BossArena && ctx.CompletedBossRecords.Count > 0 && ctx.CompletedBossRecords[0].Defeated));

            int hpPct = leader != null && leader.Stats.MaxHealth > 0f
                ? (int)Math.Round(Math.Clamp(leader.CurrentHealth / leader.Stats.MaxHealth, 0f, 1f) * 100f) : 0;
            int corePctInt = ctx.ActiveCore != null && ctx.ActiveCore.MaxHealth > 0f
                ? (int)Math.Round(Math.Clamp(ctx.ActiveCore.CurrentHealth / ctx.ActiveCore.MaxHealth, 0f, 1f) * 100f) : 100;

            return new BalanceSimulationReport
            {
                HeroClass = ctx.Options.HeroClass,
                Seed = ctx.Options.Seed,
                Scenario = ctx.Options.Scenario,
                Act = ctx.ActiveAct,
                MetaTier = ctx.Options.MetaTier,
                AscensionTier = ctx.Options.AscensionTier,
                IsPartyMode = ctx.Party != null,
                ScenarioLabel = ctx.Options.ArenaLabel ?? ctx.Options.Scenario.ToString(),
                SimulatedSeconds = duration,
                SurvivedSeconds = ctx.ElapsedSeconds,
                SurvivedFullDuration = survivedFull,
                FinalLevel = ctx.LevelSystem.Level,
                TotalKills = ctx.TotalKills,
                TotalDamage = tracker.TotalDamage,
                OverallDps = tracker.TotalDamage / elapsed,
                PeakActiveMonsters = ctx.PeakActiveMonsters,
                FinalHpPercent = hpPct,
                TopSkillId = topId,
                TopSkillSharePercent = topShare,
                SkillShares = shares,
                MaxCoreSkillSharePercent = maxCore,
                MinCoreSkillSharePercent = minCore,
                BossRecords = ctx.CompletedBossRecords.ToArray(),
                ReactionCount = ctx.ReactionCount,
                TagSwitchCount = ctx.TagSwitchCount,
                TrinityBurstCount = ctx.TrinityBurst.ExecutionCount,
                FeverCount = ctx.Fever.FeverTriggerCount,
                DashCount = ctx.DashCount,
                BulletsClearedByDash = ctx.BulletsClearedByDash,
                CoreHpPercent = corePctInt
            };
        }

        private static bool IsCoreOrEvolved(string skillId, string[] corePool)
        {
            for (int i = 0; i < corePool.Length; i++)
            {
                if (skillId == corePool[i] || skillId == BalanceKpiEvaluator.GetEvolvedCounterpart(corePool[i])) return true;
            }
            return false;
        }

        private static bool IsRunDefeated(BalanceScenarioContext ctx)
        {
            if (ctx.ActiveCore != null && ctx.ActiveCore.IsDestroyed) return true;
            if (ctx.Party != null)
            {
                for (int i = 0; i < ctx.Party.Slots.Count; i++)
                {
                    if (ctx.Party.Slots[i].IsUnlocked && !ctx.Party.Slots[i].Hero.IsDead) return false;
                }
                return true;
            }
            return ctx.SoloPlayer == null || ctx.SoloPlayer.IsDead;
        }

        private static GameAct ResolveScenarioAct(BalanceSimulationV2Options opt) => opt.Scenario switch
        {
            BalanceScenarioKind.Act2Bastion => GameAct.Act2,
            BalanceScenarioKind.Act3Volcano => GameAct.Act3,
            BalanceScenarioKind.Act4VoidCitadel => GameAct.Act4,
            BalanceScenarioKind.PartyTriadAct4 => GameAct.Act4,
            BalanceScenarioKind.BossArena => opt.ArenaAct,
            _ => GameAct.Act1
        };

        private static IBalanceScenarioDriver CreateScenarioDriver(BalanceScenarioKind kind) => kind switch
        {
            BalanceScenarioKind.Act2Bastion => new Act2BastionScenarioDriver(),
            BalanceScenarioKind.Act3Volcano => new Act3VolcanoScenarioDriver(),
            BalanceScenarioKind.Act4VoidCitadel => new Act4VoidScenarioDriver(),
            BalanceScenarioKind.PartyTriadAct4 => new Act4VoidScenarioDriver(),
            BalanceScenarioKind.BossArena => new BossArenaScenarioDriver(),
            _ => new Act1ScenarioDriver()
        };
    }
}
