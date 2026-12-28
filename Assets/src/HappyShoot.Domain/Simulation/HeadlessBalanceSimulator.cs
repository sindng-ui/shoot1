using System;
using System.Collections.Generic;
using HappyShoot.Domain.Combat;
using HappyShoot.Domain.Common;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.Leveling;
using HappyShoot.Domain.Projectiles;
using HappyShoot.Domain.Skills;
using HappyShoot.Domain.Skills.Effects;
using HappyShoot.Domain.Skills.Targeters;
using HappyShoot.Domain.Skills.Triggers;
using HappyShoot.Domain.Spatial;
using HappyShoot.Domain.Stats;
using HappyShoot.Domain.Waves;

namespace HappyShoot.Domain.Simulation
{
    /// <summary>
    /// Pure C# headless deterministic balance simulator (zero UnityEngine dependency).
    /// Preserves v1 Run/RunAllHeroes APIs and provides v2 full-matrix scenarios:
    /// Act 1~4, 8-boss TTK arena, 3-Hero Party Triad, Ascension 0/3/6/10 ladder, and 0-GC checks.
    /// </summary>
    public static partial class HeadlessBalanceSimulator
    {
        public static BalanceSimulationReport Run(BalanceSimulationOptions options)
        {
            options ??= new BalanceSimulationOptions();
            float duration = Math.Max(1f, options.DurationSeconds);
            float dt = Math.Clamp(options.FixedDeltaTime, 1f / 120f, 0.1f);

            var previousTracker = DamageMeterTracker.ActiveTracker;
            SkillFieldSimulation skillFieldSim = null;

            try
            {
                var eventBus = new EventBus();
                var rng = new SeededRandomSource(options.Seed);
                var grid = new SpatialGrid2D<MonsterEntity>(cellSize: 4.0f);
                var spawner = new MonsterSpawner(grid, eventBus, initialPoolSize: 256);
                var projManager = new ProjectileManager(initialCapacity: 128, eventBus: eventBus);
                skillFieldSim = new SkillFieldSimulation(eventBus, rng);
                var waveDirector = new Act1WaveDirector(rng);
                var tracker = new DamageMeterTracker();
                DamageMeterTracker.ActiveTracker = tracker;

                var levelSystem = new LevelSystem(eventBus, startingLevel: 1, config: new ExpConfig());
                var player = PlayerClassFactory.CreatePlayer(
                    id: 1, classType: options.HeroClass, startPosition: Vector2D.Zero,
                    eventBus: eventBus, startSkillId: options.WizardStartSkillId);
                player.SetRandomSeed(options.Seed);

                int totalKills = 0;
                eventBus.Subscribe<MonsterDiedEvent>(evt =>
                {
                    totalKills++;
                    if (options.AutoLevelUpSkills && evt.ExpValue > 0) levelSystem.AddExp(evt.ExpValue);
                });

                int upgradeCursor = 0;
                levelSystem.OnLevelUp += _ =>
                {
                    if (options.AutoLevelUpSkills) ApplyV1Upgrade(player, ref upgradeCursor);
                };

                for (int i = 0; i < 6; i++)
                {
                    float angle = i * ((float)Math.PI * 2f / 6f);
                    spawner.SpawnDefinitionAroundPlayer(
                        player.Position, 5.5f, angle, MonsterDefinition.FromConfig(MonsterType.Slime, null), hpMultiplier: 1f);
                }

                float elapsed = 0f, spawnTimer = 0f;
                int peakMonsters = spawner.ActiveCount;
                int totalSteps = (int)Math.Ceiling(duration / dt);

                for (int step = 0; step < totalSteps; step++)
                {
                    if (player.IsDead) break;
                    float stepDt = Math.Min(dt, duration - elapsed);
                    if (stepDt <= 0f) break;

                    UpdateV1Kiting(player, spawner.ActiveMonsters, elapsed, stepDt);
                    spawnTimer -= stepDt;
                    if (spawnTimer <= 0f)
                    {
                        float interval = waveDirector.GetBaseSpawnInterval(elapsed);
                        int cap = waveDirector.GetBaseMaxMonsters(elapsed, hasActiveBoss: false, out _);
                        spawnTimer = interval;
                        if (spawner.ActiveCount < cap)
                        {
                            MonsterDefinition def = waveDirector.RollArchetype(elapsed);
                            float angle = rng.NextRange(0f, (float)Math.PI * 2f);
                            float radius = rng.NextRange(9.0f, 12.5f);
                            spawner.SpawnDefinitionAroundPlayer(player.Position, radius, angle, def, hpMultiplier: 1f);
                        }
                    }

                    waveDirector.Update(stepDt);
                    player.Update(stepDt, grid, projManager);
                    projManager.Update(stepDt, grid);
                    skillFieldSim.Tick(stepDt, player, grid, isSideScrollMode: false);
                    spawner.Update(player, stepDt);

                    if (spawner.ActiveCount > peakMonsters) peakMonsters = spawner.ActiveCount;
                    elapsed += stepDt;
                }

                var dmgReport = tracker.BuildReport(Math.Max(1f, elapsed));
                string topId = dmgReport.TopSkills != null && dmgReport.TopSkills.Length > 0 ? dmgReport.TopSkills[0].SkillId : "-";
                float topShare = dmgReport.TopSkills != null && dmgReport.TopSkills.Length > 0 ? dmgReport.TopSkills[0].SharePercent : 0f;
                int hpPct = player.Stats.MaxHealth > 0f
                    ? (int)Math.Round(Math.Clamp(player.CurrentHealth / player.Stats.MaxHealth, 0f, 1f) * 100f) : 0;

                return new BalanceSimulationReport
                {
                    HeroClass = options.HeroClass,
                    Seed = options.Seed,
                    SimulatedSeconds = duration,
                    SurvivedSeconds = elapsed,
                    SurvivedFullDuration = !player.IsDead && elapsed >= duration - 0.05f,
                    FinalLevel = levelSystem.Level,
                    TotalKills = totalKills,
                    TotalDamage = dmgReport.TotalDamage,
                    OverallDps = dmgReport.OverallDps,
                    PeakActiveMonsters = peakMonsters,
                    FinalHpPercent = hpPct,
                    TopSkillId = topId,
                    TopSkillSharePercent = topShare
                };
            }
            finally
            {
                skillFieldSim?.Dispose();
                DamageMeterTracker.ActiveTracker = previousTracker;
            }
        }

        public static BalanceSimulationReport[] RunAllHeroes(float durationSeconds = 180f, int seeds = 3, int baseSeed = 1001)
        {
            int seedCount = Math.Max(1, seeds);
            CharacterClassType[] classes = { CharacterClassType.Warrior, CharacterClassType.Ranger, CharacterClassType.Wizard };
            var results = new BalanceSimulationReport[classes.Length * seedCount];
            int idx = 0;
            for (int c = 0; c < classes.Length; c++)
            {
                for (int s = 0; s < seedCount; s++)
                {
                    results[idx++] = Run(new BalanceSimulationOptions
                    {
                        HeroClass = classes[c], DurationSeconds = durationSeconds, Seed = baseSeed + s
                    });
                }
            }
            return results;
        }

        public static BalanceSimulationReport RunV2(
            BalanceSimulationV2Options options,
            IBalanceActorBrain actorBrain = null,
            IBalanceBuildPolicy buildPolicy = null)
        {
            return ExecuteV2Internal(options, actorBrain, buildPolicy, measureAllocSteps: 0, out _);
        }

        public static long MeasureSteadyStateStepAllocationBytes(
            BalanceSimulationV2Options options,
            int warmupSteps = 60,
            int measuredSteps = 120)
        {
            options ??= new BalanceSimulationV2Options { DurationSeconds = 15f, Seed = 2026 };
            ExecuteV2Internal(options, null, null, measureAllocSteps: Math.Max(10, measuredSteps), out long bytes, warmupSteps: Math.Max(10, warmupSteps));
            return bytes;
        }

        public static BalanceSimulationReport[] RunHeroComparison(
            float durationSeconds = 180f, int seeds = 3, int baseSeed = 2001, SkillConfigData config = null)
        {
            config ??= SkillBalanceJsonReader.LoadFromResourcesOrDefault();
            int n = Math.Max(1, seeds);
            CharacterClassType[] heroes = { CharacterClassType.Warrior, CharacterClassType.Ranger, CharacterClassType.Wizard };
            var results = new BalanceSimulationReport[heroes.Length * n];
            int k = 0;
            for (int h = 0; h < heroes.Length; h++)
            {
                for (int s = 0; s < n; s++)
                {
                    results[k++] = RunV2(new BalanceSimulationV2Options
                    {
                        Scenario = BalanceScenarioKind.Act1Survival, HeroClass = heroes[h],
                        DurationSeconds = durationSeconds, Seed = baseSeed + s, ConfigOverride = config
                    });
                }
            }
            return results;
        }

        public static BalanceSimulationReport[] RunBossTtkMatrix(int seeds = 2, int baseSeed = 3001, SkillConfigData config = null)
        {
            config ??= SkillBalanceJsonReader.LoadFromResourcesOrDefault();
            int n = Math.Max(1, seeds);
            var presets = new (string Label, GameAct Act, MonsterType Type, BossVariantId Var, int Lv, int Evo, float RefSec, BalanceMetaTier Meta)[]
            {
                ("Act1 Boss1 Goblin King", GameAct.Act1, MonsterType.Boss, BossVariantId.None, 8, 0, 120f, BalanceMetaTier.NoMeta),
                ("Act1 Boss2 Dragon Fiend", GameAct.Act1, MonsterType.Boss2, BossVariantId.None, 13, 1, 210f, BalanceMetaTier.NoMeta),
                ("Act1 Boss3 Arch-Lich", GameAct.Act1, MonsterType.Boss3, BossVariantId.None, 18, 2, 300f, BalanceMetaTier.NoMeta),
                ("Act2 Mid Dread Juggernaut", GameAct.Act2, MonsterType.BossDreadJuggernaut, BossVariantId.None, 16, 1, 180f, BalanceMetaTier.MidMeta),
                ("Act2 Final Balthazar", GameAct.Act2, MonsterType.BossBerserkBalthazar, BossVariantId.None, 20, 2, 240f, BalanceMetaTier.MidMeta),
                ("Act3 Mid Magma Colossus", GameAct.Act3, MonsterType.Boss2, BossVariantId.MagmaColossus, 22, 2, 180f, BalanceMetaTier.MidMeta),
                ("Act3 Final Ignis", GameAct.Act3, MonsterType.BossIgnisLord, BossVariantId.None, 25, 3, 270f, BalanceMetaTier.MidMeta),
                ("Act4 Final Oblivion Emperor", GameAct.Act4, MonsterType.BossOblivionEmperor, BossVariantId.None, 28, 3, 300f, BalanceMetaTier.EndgameMeta)
            };

            CharacterClassType[] heroes = { CharacterClassType.Warrior, CharacterClassType.Ranger, CharacterClassType.Wizard };
            var results = new List<BalanceSimulationReport>(presets.Length * heroes.Length * n);
            for (int p = 0; p < presets.Length; p++)
            {
                var pr = presets[p];
                for (int h = 0; h < heroes.Length; h++)
                {
                    for (int s = 0; s < n; s++)
                    {
                        results.Add(RunV2(new BalanceSimulationV2Options
                        {
                            Scenario = BalanceScenarioKind.BossArena, HeroClass = heroes[h],
                            DurationSeconds = 110f, Seed = baseSeed + p * 31 + h * 7 + s,
                            MetaTier = pr.Meta, ConfigOverride = config,
                            ArenaAct = pr.Act, ArenaBossType = pr.Type, ArenaBossVariant = pr.Var,
                            ArenaBuildLevel = pr.Lv, ArenaEvolutionCount = pr.Evo,
                            ArenaReferenceElapsedSec = pr.RefSec, ArenaLabel = pr.Label
                        }));
                    }
                }
            }
            return results.ToArray();
        }

        public static BalanceSimulationReport[] RunCampaignActMatrix(int seeds = 2, int baseSeed = 4001, SkillConfigData config = null)
        {
            config ??= SkillBalanceJsonReader.LoadFromResourcesOrDefault();
            int n = Math.Max(1, seeds);
            var scenarios = new (BalanceScenarioKind Kind, float Dur, BalanceMetaTier Meta, bool Party, string Label)[]
            {
                (BalanceScenarioKind.Act1Survival, 180f, BalanceMetaTier.NoMeta, false, "Act1 Survival Solo"),
                (BalanceScenarioKind.Act2Bastion, 180f, BalanceMetaTier.MidMeta, false, "Act2 Bastion Solo"),
                (BalanceScenarioKind.Act3Volcano, 180f, BalanceMetaTier.MidMeta, false, "Act3 Volcano Solo"),
                (BalanceScenarioKind.Act4VoidCitadel, 180f, BalanceMetaTier.EndgameMeta, false, "Act4 Void Solo"),
                (BalanceScenarioKind.PartyTriadAct1, 180f, BalanceMetaTier.MidMeta, true, "Act1 3-Hero Party Triad"),
                (BalanceScenarioKind.PartyTriadAct4, 180f, BalanceMetaTier.EndgameMeta, true, "Act4 3-Hero Party Triad")
            };

            var results = new BalanceSimulationReport[scenarios.Length * n];
            int idx = 0;
            for (int i = 0; i < scenarios.Length; i++)
            {
                var sc = scenarios[i];
                for (int s = 0; s < n; s++)
                {
                    results[idx++] = RunV2(new BalanceSimulationV2Options
                    {
                        Scenario = sc.Kind, HeroClass = CharacterClassType.Warrior,
                        DurationSeconds = sc.Dur, Seed = baseSeed + i * 19 + s,
                        MetaTier = sc.Meta, EnablePartyTriad = sc.Party, ConfigOverride = config,
                        ArenaLabel = sc.Label
                    });
                }
            }
            return results;
        }

        public static void RunAscensionLadder(
            out BalanceSimulationReport[] noMetaReports,
            out BalanceSimulationReport[] endgamePartyReports,
            int[] tiers = null, float durationSeconds = 180f, int seeds = 4, int baseSeed = 5001, SkillConfigData config = null)
        {
            config ??= SkillBalanceJsonReader.LoadFromResourcesOrDefault();
            tiers ??= new[] { 0, 3, 6, 10 };
            int n = Math.Max(1, seeds);
            CharacterClassType[] heroes = { CharacterClassType.Warrior, CharacterClassType.Ranger, CharacterClassType.Wizard };

            var soloList = new List<BalanceSimulationReport>(tiers.Length * heroes.Length * n);
            for (int t = 0; t < tiers.Length; t++)
            {
                for (int h = 0; h < heroes.Length; h++)
                {
                    for (int s = 0; s < n; s++)
                    {
                        soloList.Add(RunV2(new BalanceSimulationV2Options
                        {
                            Scenario = BalanceScenarioKind.Act1Survival, HeroClass = heroes[h],
                            AscensionTier = tiers[t], MetaTier = BalanceMetaTier.NoMeta,
                            DurationSeconds = durationSeconds, Seed = baseSeed + t * 100 + h * 17 + s, ConfigOverride = config
                        }));
                    }
                }
            }

            var partyList = new List<BalanceSimulationReport>(n);
            for (int s = 0; s < n; s++)
            {
                partyList.Add(RunV2(new BalanceSimulationV2Options
                {
                    Scenario = BalanceScenarioKind.PartyTriadAct1, HeroClass = CharacterClassType.Warrior,
                    AscensionTier = 10, MetaTier = BalanceMetaTier.EndgameMeta, EnablePartyTriad = true,
                    DurationSeconds = durationSeconds, Seed = baseSeed + 900 + s, ConfigOverride = config
                }));
            }

            noMetaReports = soloList.ToArray();
            endgamePartyReports = partyList.ToArray();
        }

        public static BalanceMatrixReport RunFullMatrix(int seeds = 3, int baseSeed = 2001, SkillConfigData config = null)
        {
            config ??= SkillBalanceJsonReader.LoadFromResourcesOrDefault();
            RunAscensionLadder(out var ascNoMeta, out var ascParty, new[] { 0, 3, 6, 10 }, 180f, Math.Max(4, seeds), baseSeed + 3000, config);
            var matrix = new BalanceMatrixReport
            {
                Hero180Reports = RunHeroComparison(180f, seeds, baseSeed, config),
                Hero330Reports = RunHeroComparison(330f, Math.Max(2, seeds - 1), baseSeed + 500, config),
                BossTtkReports = RunBossTtkMatrix(Math.Max(2, seeds - 1), baseSeed + 1000, config),
                CampaignActReports = RunCampaignActMatrix(Math.Max(2, seeds - 1), baseSeed + 2000, config),
                AscensionNoMetaReports = ascNoMeta,
                AscensionEndgamePartyReports = ascParty
            };
            matrix.KpiSummary = BalanceKpiEvaluator.Evaluate(matrix);
            return matrix;
        }

        private static void UpdateV1Kiting(PlayerEntity player, IReadOnlyList<MonsterEntity> monsters, float elapsed, float dt)
        {
            MonsterEntity nearest = null;
            float bestDistSq = float.MaxValue;
            Vector2D repulsion = Vector2D.Zero;
            for (int i = 0; i < monsters.Count; i++)
            {
                var m = monsters[i];
                if (m == null || !m.IsActive || m.IsDead) continue;
                Vector2D toM = m.Position - player.Position;
                float dSq = toM.SqrMagnitude;
                if (dSq < bestDistSq) { bestDistSq = dSq; nearest = m; }
                if (dSq < 12.25f && dSq > 0.0001f) repulsion -= toM / (float)Math.Sqrt(dSq);
            }
            if (nearest != null)
            {
                Vector2D aim = nearest.Position - player.Position;
                player.AimDirection = aim.SqrMagnitude > 0.0001f ? aim.Normalized : Vector2D.Right;
                player.AimTargetPosition = nearest.Position;
            }
            else
            {
                player.AimDirection = Vector2D.Right;
                player.AimTargetPosition = player.Position + new Vector2D(5f, 0f);
            }
            Vector2D moveDir = repulsion.SqrMagnitude > 0.01f
                ? repulsion.Normalized
                : new Vector2D((float)Math.Cos(elapsed * 0.65f), (float)Math.Sin(elapsed * 0.65f));
            player.Move(moveDir, dt);
        }

        private static void ApplyV1Upgrade(PlayerEntity player, ref int cursor)
        {
            string[] pool = player.ClassType switch
            {
                CharacterClassType.Warrior => new[] { SkillIds.Slash, SkillIds.GroundStomp, SkillIds.Whirlwind, SkillIds.Orbital },
                CharacterClassType.Ranger => new[] { SkillIds.Bow, SkillIds.Glaive, SkillIds.ArrowRain, SkillIds.Orbital },
                _ => new[] { SkillIds.Fireball, SkillIds.Blizzard, SkillIds.FrostNova, SkillIds.ChainLightning }
            };
            string targetId = pool[cursor++ % pool.Length];
            var existing = player.GetSkill(targetId);
            if (existing != null) { if (!existing.IsMaxLevel) existing.LevelUp(); return; }
            ISkill created = targetId switch
            {
                SkillIds.Slash => new CompositeSkill(SkillIds.Slash, "Greatsword Slash", new CooldownTrigger(1.1f), new ClosestEnemyTargeter(), new GreatswordSlashEffect(35f, 3.0f, 150f), range: 3.3f),
                SkillIds.GroundStomp => new CompositeSkill(SkillIds.GroundStomp, "Ground Stomp", new CooldownTrigger(2.5f), new ClosestEnemyTargeter(), new GroundStompEffect(36f, 6.2f, 1.35f, 1), range: 6.2f),
                SkillIds.Whirlwind => new CompositeSkill(SkillIds.Whirlwind, "Whirlwind", new CooldownTrigger(2.2f), new ClosestEnemyTargeter(), new WhirlwindEffect(30f, 3.4f), range: 3.7f),
                SkillIds.Bow => new CompositeSkill(SkillIds.Bow, "Piercing Arrow", new CooldownTrigger(0.68f), new ClosestEnemyTargeter(), new PiercingArrowEffect(33f, 18f, 1, 999, 18f)),
                SkillIds.Glaive => new CompositeSkill(SkillIds.Glaive, "Wind Glaive", new CooldownTrigger(1.70f), new ClosestEnemyTargeter(), new WindGlaiveEffect(36f, 8.5f, 16f, 1), range: 8.5f),
                SkillIds.ArrowRain => new CompositeSkill(SkillIds.ArrowRain, "Arrow Rain", new CooldownTrigger(2.8f), new ClosestEnemyTargeter(), new ArrowRainEffect(25f, 3.2f, 2.0f, 24), range: 8.0f),
                SkillIds.Fireball => new CompositeSkill(SkillIds.Fireball, "Fireball", new CooldownTrigger(1.25f), new ClosestEnemyTargeter(), new FireballEffect(34f, 2.2f, 18f, 1), range: 9.0f),
                SkillIds.Blizzard => new CompositeSkill(SkillIds.Blizzard, "Blizzard", new CooldownTrigger(3.2f), new ClosestEnemyTargeter(), new BlizzardEffect(18f, 3.5f, 4.0f, 0.4f, 0.35f, 2.0f, true), range: 8.0f),
                SkillIds.FrostNova => new CompositeSkill(SkillIds.FrostNova, "Frost Nova", new CooldownTrigger(2.8f), new ClosestEnemyTargeter(), new FrostNovaEffect(26f, 3.8f, 2.5f), range: 4.5f),
                SkillIds.ChainLightning => new CompositeSkill(SkillIds.ChainLightning, "Chain Lightning", new CooldownTrigger(2.1f), new ClosestEnemyTargeter(), new ChainLightningEffect(28f, 4, 5.5f), range: 8.0f),
                SkillIds.Orbital => new CompositeSkill(SkillIds.Orbital, "Orbiting Blades", new CooldownTrigger(0.25f), new SelfTargeter(), new OrbitingBladesEffect(18f, 2.4f, 4.5f, 2), range: 0f),
                _ => null
            };
            if (created != null) player.AddSkill(created);
        }
    }
}
