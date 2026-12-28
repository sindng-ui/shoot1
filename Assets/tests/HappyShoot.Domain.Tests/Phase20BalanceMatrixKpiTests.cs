using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using HappyShoot.Domain.Combat;
using HappyShoot.Domain.Common;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.LevelDesign;
using HappyShoot.Domain.Simulation;
using HappyShoot.Domain.Skills;
using HappyShoot.Domain.Spatial;
using HappyShoot.Domain.Stats;
using HappyShoot.Domain.Waves;

namespace HappyShoot.Domain.Tests
{
    [TestFixture]
    public class Phase20BalanceMatrixKpiTests
    {
        private static SkillConfigData LoadSsotConfig()
        {
            string path = SkillBalanceJsonReader.TryResolveResourcesConfigPath(Environment.CurrentDirectory);
            if (string.IsNullOrEmpty(path))
            {
                path = SkillBalanceJsonReader.TryResolveResourcesConfigPath(AppContext.BaseDirectory);
            }
            Assert.That(path, Is.Not.Null.And.Not.Empty, "skill_configs.json SSOT file must be resolvable.");
            return SkillBalanceJsonReader.Parse(File.ReadAllText(path));
        }

        [Test]
        public void AppVersion_IsV200_WithValidReleaseDate()
        {
            Assert.That(AppVersion.Current, Is.EqualTo("v2.0.0"));
            Assert.That(AppVersion.ReleaseDate, Is.EqualTo("2026-12-28"));
            Assert.That(AppVersion.FullVersionText, Does.Contain("v2.0.0"));
        }

        [Test]
        public void SkillBalanceJsonReader_LoadsPolishedSsot_WithCleanNumbersAndMonotonicBlizzardCooldown()
        {
            SkillConfigData cfg = LoadSsotConfig();

            // Golden locked contracts preserved
            Assert.That(cfg.Exp.BaseRequiredExp, Is.EqualTo(5));
            Assert.That(cfg.Exp.VacuumDropChanceDenominator, Is.EqualTo(900));
            Assert.That(cfg.Exp.MaxMonsterCapLimit, Is.EqualTo(1200));
            Assert.That(cfg.Dash.MaxCharges, Is.EqualTo(2));
            Assert.That(cfg.Dash.Cooldown, Is.EqualTo(3.2f).Within(0.001f));
            Assert.That(cfg.Dash.InvincibleDuration, Is.EqualTo(0.3f).Within(0.001f));

            // Sandbox decimal residues cleaned up
            Assert.That(cfg.Slash.Damage, Is.EqualTo(MathF.Round(cfg.Slash.Damage)).Within(0.001f));
            Assert.That(cfg.BloodEater.Damage, Is.EqualTo(MathF.Round(cfg.BloodEater.Damage)).Within(0.001f));
            Assert.That(cfg.TempestWhirlwind.Damage, Is.EqualTo(MathF.Round(cfg.TempestWhirlwind.Damage)).Within(0.001f));
            Assert.That(cfg.MeteorStrike.Damage, Is.EqualTo(MathF.Round(cfg.MeteorStrike.Damage)).Within(0.001f));
            Assert.That(cfg.Monsters.Bat.MoveSpeed, Is.EqualTo(3.5f).Within(0.001f));

            // Blizzard Lv.1~5 cooldowns must be strictly monotonic non-increasing (Phase 19 Lv.5 6.0s regression fixed)
            var bliz = cfg.LevelTunings
                .Where(t => t.SkillId == SkillIds.Blizzard && t.HasCustomValues && t.Cooldown > 0f)
                .OrderBy(t => t.Level)
                .ToArray();
            Assert.That(bliz.Length, Is.EqualTo(5));
            for (int i = 1; i < bliz.Length; i++)
            {
                Assert.That(bliz[i].Cooldown, Is.LessThanOrEqualTo(bliz[i - 1].Cooldown),
                    $"Blizzard Lv.{bliz[i].Level} cooldown regressed vs Lv.{bliz[i - 1].Level}");
            }

            // ArrowRain Lv.5 overlap normalized (Duration / Cooldown <= 1.6)
            var rainLv5 = cfg.LevelTunings.First(t => t.SkillId == SkillIds.ArrowRain && t.Level == 5);
            Assert.That(rainLv5.Duration / rainLv5.Cooldown, Is.LessThanOrEqualTo(1.65f));
        }

        [Test]
        public void RelicManager_VolatileCorpses_ChainKillIsReentrancySafe()
        {
            var bus = new EventBus();
            var grid = new SpatialGrid2D<MonsterEntity>(4.0f);
            var spawner = new MonsterSpawner(grid, bus, initialPoolSize: 32);
            var player = PlayerClassFactory.CreatePlayer(1, CharacterClassType.Warrior, Vector2D.Zero, bus);
            var relics = new RelicManager(bus, seed: 42);
            relics.EnsureStarterUnlocks();
            Assert.That(relics.TryEquipRelic(RelicIds.VolatileCorpses, player), Is.True);

            bus.Subscribe<MonsterDiedEvent>(evt =>
            {
                relics.OnMonsterKilled(player, evt.Position, 200f, grid);
            });

            // Pack 20 low-HP slimes within VolatileCorpses blast radius (2.8m) to force re-entrant chain kills
            var def = new MonsterDefinition(MonsterType.Slime, "FragileSlime", 10f, 1f, 1f, 0.4f, 1, 1);
            for (int i = 0; i < 20; i++)
            {
                float a = i * 0.31f;
                spawner.SpawnByDefinition(def, new Vector2D(MathF.Cos(a) * 1.2f, MathF.Sin(a) * 1.2f));
            }

            Assert.DoesNotThrow(() =>
            {
                var first = spawner.ActiveMonsters[0];
                first.TakeDamage(50f, false, DamageType.Fireball);
                for (int i = 0; i < spawner.ActiveMonsters.Count; i++)
                {
                    if (!spawner.ActiveMonsters[i].IsDead)
                        spawner.ActiveMonsters[i].TakeDamage(50f, false, DamageType.Fireball);
                }
            });
        }

        [Test]
        public void HeadlessSimulatorV2_HeroComparison180s_PassesClassBalanceAndSkillDiversityKpis()
        {
            SkillConfigData cfg = LoadSsotConfig();
            var reports = HeadlessBalanceSimulator.RunHeroComparison(180f, seeds: 3, baseSeed: 2001, config: cfg);
            var matrix = new BalanceMatrixReport { Hero180Reports = reports };
            var summary = BalanceKpiEvaluator.Evaluate(matrix);

            Assert.That(summary.AllPassed, Is.True,
                string.Join(" | ", summary.Gates.Select(g => $"{g.GateId}:{g.Passed}({g.MeasuredSummary})")));
            Assert.That(reports.All(r => r.SkillShares.Length >= 4), Is.True);
        }

        [Test]
        public void HeadlessSimulatorV2_BossArena_Act1BossesPassTtkAndPhaseBreakTargets()
        {
            SkillConfigData cfg = LoadSsotConfig();
            var presets = new (string Label, MonsterType Type, int Lv, int Evo, float RefSec, float MinTtk, float MaxTtk)[]
            {
                ("Act1 Boss1 Goblin King", MonsterType.Boss, 8, 0, 120f, 20f, 35f),
                ("Act1 Boss2 Dragon Fiend", MonsterType.Boss2, 13, 1, 210f, 30f, 45f),
                ("Act1 Boss3 Arch-Lich", MonsterType.Boss3, 18, 2, 300f, 50f, 80f)
            };
            CharacterClassType[] heroes = { CharacterClassType.Warrior, CharacterClassType.Ranger, CharacterClassType.Wizard };

            for (int p = 0; p < presets.Length; p++)
            {
                var pr = presets[p];
                float ttkSum = 0f;
                int kills = 0;
                BossCombatPhase highestPhase = BossCombatPhase.PhaseA;

                for (int h = 0; h < heroes.Length; h++)
                {
                    var rep = HeadlessBalanceSimulator.RunV2(new BalanceSimulationV2Options
                    {
                        Scenario = BalanceScenarioKind.BossArena,
                        HeroClass = heroes[h],
                        DurationSeconds = 110f,
                        Seed = 3001 + p * 31 + h * 7,
                        ConfigOverride = cfg,
                        ArenaAct = GameAct.Act1,
                        ArenaBossType = pr.Type,
                        ArenaBuildLevel = pr.Lv,
                        ArenaEvolutionCount = pr.Evo,
                        ArenaReferenceElapsedSec = pr.RefSec,
                        ArenaLabel = pr.Label
                    });
                    Assert.That(rep.BossRecords.Length, Is.EqualTo(1));
                    var b = rep.BossRecords[0];
                    ttkSum += b.TtkSeconds;
                    if (b.Defeated) kills++;
                    if (b.HighestPhase > highestPhase) highestPhase = b.HighestPhase;
                }

                float avgTtk = ttkSum / heroes.Length;
                string perHero = "";
                if (kills < heroes.Length)
                {
                    perHero = $" (avgTtk={avgTtk:F1}s, maxPhase={highestPhase})";
                }
                Assert.That(kills, Is.EqualTo(heroes.Length), $"{pr.Label} must be defeated by all 3 heroes.{perHero}");
                Assert.That(avgTtk, Is.InRange(pr.MinTtk, pr.MaxTtk), $"{pr.Label} avg TTK={avgTtk:F1}s out of [{pr.MinTtk}..{pr.MaxTtk}]");
                Assert.That(highestPhase, Is.EqualTo(BossCombatPhase.PhaseC), $"{pr.Label} should transition through Phase C.");
            }
        }

        [Test]
        public void HeadlessSimulatorV2_CampaignActs2To4_RunWithDistinctActMechanics()
        {
            SkillConfigData cfg = LoadSsotConfig();

            var act2 = HeadlessBalanceSimulator.RunV2(new BalanceSimulationV2Options
            {
                Scenario = BalanceScenarioKind.Act2Bastion, HeroClass = CharacterClassType.Warrior,
                DurationSeconds = 90f, Seed = 4101, MetaTier = BalanceMetaTier.MidMeta, ConfigOverride = cfg
            });
            var act3 = HeadlessBalanceSimulator.RunV2(new BalanceSimulationV2Options
            {
                Scenario = BalanceScenarioKind.Act3Volcano, HeroClass = CharacterClassType.Warrior,
                DurationSeconds = 90f, Seed = 4201, MetaTier = BalanceMetaTier.MidMeta, ConfigOverride = cfg
            });
            var act4 = HeadlessBalanceSimulator.RunV2(new BalanceSimulationV2Options
            {
                Scenario = BalanceScenarioKind.Act4VoidCitadel, HeroClass = CharacterClassType.Warrior,
                DurationSeconds = 90f, Seed = 4301, MetaTier = BalanceMetaTier.EndgameMeta, ConfigOverride = cfg
            });

            Assert.That(act2.Act, Is.EqualTo(GameAct.Act2));
            Assert.That(act2.TotalKills, Is.GreaterThan(15));
            Assert.That(act3.Act, Is.EqualTo(GameAct.Act3));
            Assert.That(act3.SurvivedFullDuration, Is.True);
            Assert.That(act3.FinalLevel, Is.GreaterThanOrEqualTo(11));
            Assert.That(act4.Act, Is.EqualTo(GameAct.Act4));
            Assert.That(act4.SurvivedFullDuration, Is.True);
            Assert.That(act4.FinalLevel, Is.GreaterThanOrEqualTo(15));
        }

        [Test]
        public void HeadlessSimulatorV2_ThreeHeroPartyTriad_TriggersTagInReactionsAndTrinityBurst()
        {
            SkillConfigData cfg = LoadSsotConfig();
            var rep = HeadlessBalanceSimulator.RunV2(new BalanceSimulationV2Options
            {
                Scenario = BalanceScenarioKind.PartyTriadAct1,
                HeroClass = CharacterClassType.Warrior,
                DurationSeconds = 120f,
                Seed = 4501,
                MetaTier = BalanceMetaTier.MidMeta,
                EnablePartyTriad = true,
                ConfigOverride = cfg
            });

            Assert.That(rep.IsPartyMode, Is.True);
            Assert.That(rep.SurvivedFullDuration, Is.True);
            Assert.That(rep.TagSwitchCount, Is.GreaterThan(5));
            Assert.That(rep.ReactionCount, Is.GreaterThan(10));
            Assert.That(rep.TrinityBurstCount, Is.GreaterThan(0));
            Assert.That(rep.OverallDps, Is.GreaterThan(200f));
        }

        [Test]
        public void HeadlessSimulatorV2_AscensionLadder_ShowsMonotonicDifficultyAndEndgamePartyClear()
        {
            SkillConfigData cfg = LoadSsotConfig();
            HeadlessBalanceSimulator.RunAscensionLadder(
                out var noMeta, out var endgameParty,
                tiers: new[] { 0, 3, 6, 10 }, durationSeconds: 180f, seeds: 4, baseSeed: 4001, config: cfg);

            var matrix = new BalanceMatrixReport
            {
                AscensionNoMetaReports = noMeta,
                AscensionEndgamePartyReports = endgameParty
            };
            var summary = BalanceKpiEvaluator.Evaluate(matrix);

            Assert.That(summary.AllPassed, Is.True,
                string.Join(" | ", summary.Gates.Select(g => $"{g.GateId}:{g.Passed}({g.MeasuredSummary})")));
        }

        [Test]
        public void HeadlessSimulatorV2_HotTickLoop_IsDeterministicRestoresGlobalsAndBoundedAlloc()
        {
            SkillConfigData cfg = LoadSsotConfig();
            var prevTracker = DamageMeterTracker.ActiveTracker;
            int prevBonus = WavePressureBalancer.GlobalBonusRangedCap;
            bool prevChrono = MonsterEntity.GlobalChronoStasisActive;

            var opt = new BalanceSimulationV2Options
            {
                Scenario = BalanceScenarioKind.BossArena,
                HeroClass = CharacterClassType.Ranger,
                DurationSeconds = 20f,
                Seed = 7777,
                ConfigOverride = cfg,
                ArenaAct = GameAct.Act1,
                ArenaBossType = MonsterType.Boss,
                ArenaBuildLevel = 8
            };

            var r1 = HeadlessBalanceSimulator.RunV2(opt);
            var r2 = HeadlessBalanceSimulator.RunV2(opt);

            Assert.That(r1.TotalDamage, Is.EqualTo(r2.TotalDamage).Within(0.01f), "Same seed must be deterministic.");
            Assert.That(r1.SurvivedSeconds, Is.EqualTo(r2.SurvivedSeconds).Within(0.001f));
            Assert.That(DamageMeterTracker.ActiveTracker, Is.SameAs(prevTracker));
            Assert.That(WavePressureBalancer.GlobalBonusRangedCap, Is.EqualTo(prevBonus));
            Assert.That(MonsterEntity.GlobalChronoStasisActive, Is.EqualTo(prevChrono));

            // Steady-state allocation check across 100 hot ticks (after 60-tick warmup)
            long allocBytes = HeadlessBalanceSimulator.MeasureSteadyStateStepAllocationBytes(opt, warmupSteps: 60, measuredSteps: 100);
            Assert.That(allocBytes, Is.LessThan(8192),
                $"Steady-state 100-tick hot loop allocated {allocBytes} bytes (expected near-0 GC).");
        }

        private sealed class StrictOneGatePolicy : IBalanceKpiPolicy
        {
            public BalanceKpiSummary Evaluate(BalanceMatrixReport matrix) => new BalanceKpiSummary
            {
                AllPassed = true,
                PassedCount = 1,
                TotalCount = 1,
                Gates = new[] { new BalanceKpiGateResult("CUSTOM-1", "Custom OCP Gate", true, "OK", "OK") }
            };
        }

        [Test]
        public void BalanceKpiEvaluator_SupportsCustomOcpPolicy_AndFormatsMarkdownAndCsv()
        {
            var sample = new BalanceMatrixReport
            {
                Hero180Reports = new[]
                {
                    new BalanceSimulationReport
                    {
                        HeroClass = CharacterClassType.Warrior, Seed = 1, SurvivedSeconds = 180f,
                        SurvivedFullDuration = true, FinalLevel = 9, TotalKills = 250, OverallDps = 260f,
                        TopSkillId = SkillIds.Slash, TopSkillSharePercent = 30f,
                        SkillShares = new[] { new SkillShareRecord(SkillIds.Slash, 1000f, 30f, 30f, true) }
                    }
                }
            };

            sample.KpiSummary = BalanceKpiEvaluator.Evaluate(sample, new StrictOneGatePolicy());
            Assert.That(sample.KpiSummary.AllPassed, Is.True);
            Assert.That(sample.KpiSummary.Gates[0].GateId, Is.EqualTo("CUSTOM-1"));

            string md = BalanceReportFormatter.FormatMarkdown(sample, "Custom Report");
            string csv = BalanceReportFormatter.FormatCsv(sample);

            Assert.That(md, Does.Contain("# Custom Report"));
            Assert.That(md, Does.Contain("CUSTOM-1"));
            Assert.That(md, Does.Contain("v2.0.0"));
            Assert.That(csv, Does.Contain("Hero180"));
            Assert.That(csv, Does.Contain("Warrior"));
        }
    }
}
