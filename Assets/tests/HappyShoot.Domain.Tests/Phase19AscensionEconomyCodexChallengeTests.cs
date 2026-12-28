using System;
using System.Collections.Generic;
using NUnit.Framework;
using HappyShoot.Domain.Codex;
using HappyShoot.Domain.Combat;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.Forge;
using HappyShoot.Domain.Gems;
using HappyShoot.Domain.LevelDesign;
using HappyShoot.Domain.Progression;
using HappyShoot.Domain.Save;
using HappyShoot.Domain.Session;
using HappyShoot.Domain.Skills;
using HappyShoot.Domain.Skills.Effects;
using HappyShoot.Domain.Skills.Targeters;
using HappyShoot.Domain.Skills.Triggers;
using HappyShoot.Domain.Spatial;
using HappyShoot.Domain.World;

namespace HappyShoot.Domain.Tests
{
    [TestFixture]
    public class Phase19AscensionEconomyCodexChallengeTests
    {
        private sealed class MemoryUnifiedStorage : IUnifiedSaveStorage
        {
            private UnifiedSaveData _saved;
            public bool HasSave() => _saved != null;
            public UnifiedSaveData Load() => _saved;
            public void Save(UnifiedSaveData data) => _saved = data;
            public void Delete() => _saved = null;
        }

        [TearDown]
        public void TearDown()
        {
            WavePressureBalancer.GlobalBonusRangedCap = 0;
            AscensionMutatorRules.ActivePolicy = DefaultAscensionMutatorPolicy.Instance;
            RuneTranscendencePolicy.ActivePolicy = DefaultRuneTranscendencePolicy.Instance;
            SeededChallengeDirector.ActivePolicy = DefaultSeededChallengePolicy.Instance;
            MonsterEntity.GlobalChronoStasisActive = false;
        }

        [Test]
        public void AscensionMutators_Tiers1To10_ActivateCumulativeBattlefieldRulesAndBossPolicy()
        {
            var t0 = AscensionContract.ForTier(0).Mutators;
            var t4 = AscensionContract.ForTier(4).Mutators;
            var t6 = AscensionContract.ForTier(6).Mutators;
            var t7 = AscensionContract.ForTier(7).Mutators;
            var t8 = AscensionContract.ForTier(8).Mutators;
            var t9 = AscensionContract.ForTier(9).Mutators;
            var t10 = AscensionContract.ForTier(10).Mutators;

            Assert.That(t0.SwarmRushSpawnBonus, Is.EqualTo(0f));
            Assert.That(t4.SwarmRushSpawnBonus, Is.EqualTo(0.15f).Within(0.001f));
            Assert.That(t4.BonusRangedMobCap, Is.EqualTo(2));
            Assert.That(t4.CalmDurationReductionSeconds, Is.EqualTo(4.0f).Within(0.01f));

            // T3 Ranged cap extension
            WavePressureBalancer.GlobalBonusRangedCap = t4.BonusRangedMobCap;
            Assert.That(WavePressureBalancer.GetMaxConcurrentRangedMobs(1, false), Is.EqualTo(7));

            // T4 Calm shortening + T1 SwarmRush boost + T8 Dual-Affix roll
            var pacing = new WavePacingDirector(seed: 42);
            pacing.ApplyAscensionMutators(in t8);
            Assert.That(pacing.EffectiveCalmDuration, Is.EqualTo(16.0f).Within(0.01f));
            Assert.That(pacing.DualAffixEliteChance, Is.EqualTo(0.35f).Within(0.001f));

            bool sawSwarm = false;
            bool sawDual = false;
            for (int i = 0; i < 600; i++)
            {
                var step = pacing.Update(1.0f, eliteFrequencyMultiplier: 2.0f);
                if (step.CurrentPhase == WaveTensionPhase.SwarmRush && step.SpawnRateMultiplier > 1.45f) sawSwarm = true;
                if (step.ShouldSpawnAffixElite && step.SecondaryEliteAffix != EliteAffixType.None) sawDual = true;
            }
            Assert.That(sawSwarm, Is.True, "T1+ must boost SwarmRush spawn rate to 1.50x");
            Assert.That(sawDual, Is.True, "T8+ must roll distinct secondary affixes at 35% chance");

            // T5 Weather interval reduction & BloodMoon speed bonus + T10 Cursed Shrine gold bonus
            var evtDir = new BattleEventDirector(seed: 5);
            evtDir.ApplyAscensionMutators(in t10);
            Assert.That(evtDir.EffectiveWeatherCycleInterval, Is.EqualTo(105.0f).Within(0.1f));
            evtDir.ForceWeather(BattleWeatherType.BloodMoon, 25f);
            Assert.That(evtDir.EnemySpeedBonusMultiplier, Is.EqualTo(1.10f).Within(0.01f));

            // T6 & T9 Boss Phase Policy OCP decorator
            var policyT9 = new AscensionBossPhasePolicy(t9);
            var spawner = new MonsterSpawner(new SpatialGrid2D<MonsterEntity>(4f));
            spawner.ActiveBossPhasePolicy = policyT9;
            var boss = spawner.SpawnBoss(Vector2D.Zero, "TestBoss", 1000f, 2f, 20f, 30, 100, MonsterType.Boss3);
            Assert.That(boss.MaxBreakGauge, Is.EqualTo(200f).Within(0.1f)); // 160 * 1.25
            boss.TakeDamage(300f); // 70% HP <= 72% T6 Phase B threshold!
            Assert.That(boss.BossPhase, Is.EqualTo(BossCombatPhase.PhaseB));
            boss.TakeDamage(330f); // 37% HP <= 38% T9 Phase C threshold!
            Assert.That(boss.BossPhase, Is.EqualTo(BossCombatPhase.PhaseC));

            // T7 Healing efficiency -25% & FieldObject interval +25%
            var player = new PlayerEntity(1, CharacterStats.Default, Vector2D.Zero);
            player.SetHealingEfficiencyMultiplier(t7.HealingEfficiencyMultiplier);
            player.TakeDamage(80f);
            float hpBefore = player.CurrentHealth;
            player.Heal(40f);
            Assert.That(player.CurrentHealth - hpBefore, Is.EqualTo(30f).Within(0.5f));

            var fieldMgr = new FieldObjectManager(seed: 1) { SpawnIntervalMultiplier = t7.FieldObjectIntervalMultiplier };
            Assert.That(fieldMgr.SpawnIntervalMultiplier, Is.EqualTo(1.25f).Within(0.001f));
            Assert.That(t10.GrantLegendaryRelicAtStart, Is.True);
            Assert.That(t10.UnlocksGoldenConquerorTitle, Is.True);
            Assert.That(AscensionContract.GetTierSummary(8), Does.Contain("이중 수식어"));
        }

        [Test]
        public void ActTargetedGemDropPolicy_AndGemManager_BiasDropsByActAndEndlessBlessing()
        {
            var bus = new EventBus();
            var gemMgr = new GemManager(bus, initialCapacity: 64, seed: 777);

            // Act 2 -> Ruby focus (~60%)
            gemMgr.ActiveAct = GameAct.Act2;
            gemMgr.ActiveMode = GamePlayMode.BastionDefense;
            int ruby = 0, emerald = 0, amethyst = 0;
            for (int i = 0; i < 600; i++)
            {
                var g = gemMgr.RollDropGemType();
                if (g == GemType.Ruby) ruby++;
                else if (g == GemType.Emerald) emerald++;
                else amethyst++;
            }
            Assert.That(ruby, Is.GreaterThan(emerald * 2), $"Act 2 must strongly favor Ruby ({ruby}/{emerald}/{amethyst})");

            // Act 4 -> Emerald + Amethyst focus (~45% each, Ruby ~10%)
            gemMgr.ActiveAct = GameAct.Act4;
            gemMgr.ActiveMode = GamePlayMode.Act4VoidCitadel;
            ruby = emerald = amethyst = 0;
            for (int i = 0; i < 600; i++)
            {
                var g = gemMgr.RollDropGemType();
                if (g == GemType.Ruby) ruby++;
                else if (g == GemType.Emerald) emerald++;
                else amethyst++;
            }
            Assert.That(emerald + amethyst, Is.GreaterThan(ruby * 5), $"Act 4 must favor Emerald+Amethyst ({ruby}/{emerald}/{amethyst})");

            // Endless + Amethyst Blessing -> ~65% Amethyst
            gemMgr.ActiveAct = GameAct.Act1;
            gemMgr.ActiveMode = GamePlayMode.EndlessSurvival;
            gemMgr.EndlessGemBlessing = GemType.Amethyst;
            ruby = emerald = amethyst = 0;
            for (int i = 0; i < 600; i++)
            {
                var g = gemMgr.RollDropGemType();
                if (g == GemType.Ruby) ruby++;
                else if (g == GemType.Emerald) emerald++;
                else amethyst++;
            }
            Assert.That(amethyst, Is.GreaterThan(320), $"Endless Amethyst blessing must yield ~65% ({ruby}/{emerald}/{amethyst})");
            Assert.That(ActTargetedGemDropPolicy.GetFarmingBadgeKo(GameAct.Act2, GamePlayMode.BastionDefense), Is.EqualTo("루비↑"));
            Assert.That(ActTargetedGemDropPolicy.GetFarmingBadgeKo(GameAct.Act1, GamePlayMode.EndlessSurvival, GemType.Emerald), Is.EqualTo("축복: 에메랄드↑"));
        }

        [Test]
        public void RelicManager_ExpandsTo18Relics_WithNewUnlocksAndZeroGcCombatHooks()
        {
            var bus = new EventBus();
            var grid = new SpatialGrid2D<MonsterEntity>(4f);
            var spawner = new MonsterSpawner(grid, bus);
            var player = new PlayerEntity(1, CharacterStats.Default, Vector2D.Zero, bus);
            var fever = new FeverGaugeSystem(bus);
            var relics = new RelicManager(bus, seed: 3);

            Assert.That(relics.AllRelics.Count, Is.EqualTo(18));

            var save = new UnifiedSaveData
            {
                HighestClearedAct = 4,
                HighestAscensionCleared = 5,
                TotalReactionsLifetime = 200,
                TotalSwitchCount = 40,
                TotalKillsLifetime = 2000,
                TotalBossesDefeated = 10,
                TotalBountiesCompleted = 5,
                TotalProjectilesReflected = 50
            };
            relics.SyncUnlocksFromSave(save);
            Assert.That(relics.UnlockedCount, Is.EqualTo(18), "All 18 relics should unlock when milestones are met");

            // Equip ElementalConduit, ShatterCoreRing, PhoenixEmberFeather
            Assert.That(relics.TryEquipRelic(RelicIds.ElementalConduit, player, fever), Is.True);
            Assert.That(relics.TryEquipRelic(RelicIds.ShatterCoreRing, player, fever), Is.True);
            Assert.That(relics.TryEquipRelic(RelicIds.PhoenixEmberFeather, player, fever), Is.True);

            Assert.That(player.RelicReactionDamageMultiplier, Is.EqualTo(1.35f).Within(0.01f));
            Assert.That(player.RelicBossBreakGainMultiplier, Is.EqualTo(1.35f).Within(0.01f));
            Assert.That(player.RelicGroggyDamageBonus, Is.EqualTo(0.20f).Within(0.01f));

            // ElementalConduit charges +2.5 Fever on reaction with 1.0s ICD
            relics.OnElementalReactionTriggered(player, fever);
            Assert.That(fever.Charge, Is.EqualTo(RelicManager.ElementalConduitFeverGain).Within(0.01f));
            // Immediate second reaction within 1.0s ICD is throttled
            relics.OnElementalReactionTriggered(player, fever);
            Assert.That(fever.Charge, Is.EqualTo(RelicManager.ElementalConduitFeverGain).Within(0.01f));
            // After ICD expires, next reaction charges again
            relics.Update(RelicManager.ElementalConduitIcdSeconds + 0.1f, player, grid);
            relics.OnElementalReactionTriggered(player, fever);
            Assert.That(fever.Charge, Is.EqualTo(RelicManager.ElementalConduitFeverGain * 2f).Within(0.01f));

            // PhoenixEmberFeather saves player ONCE from lethal hit with 45% HP + shockwave callback
            int phoenixProcs = 0;
            player.OnPhoenixReviveTriggered += p =>
            {
                phoenixProcs++;
                relics.OnPhoenixReviveTriggered(p, grid);
            };
            var nearMob = spawner.SpawnMonster("Slime", 300f, 1f, 5f, 1, 1, new Vector2D(2f, 0f), MonsterType.Slime);
            player.TakeDamage(9999f);
            Assert.That(phoenixProcs, Is.EqualTo(1));
            Assert.That(player.IsDead, Is.False);
            Assert.That(player.CurrentHealth, Is.EqualTo(player.Stats.MaxHealth * 0.45f).Within(1f));
            Assert.That(nearMob.CurrentHealth, Is.LessThan(300f), "Phoenix revive must damage nearby monsters");
            Assert.That(player.HasPhoenixFeatherAvailable, Is.False);
        }

        [Test]
        public void CodexCatalogAndTracker_TrackKillsEvolutionsMilestoneCapsAndBonusALiveSorting()
        {
            Assert.That(CodexCatalog.Evolutions.Count, Is.EqualTo(11));
            Assert.That(CodexCatalog.Bestiary.Count, Is.EqualTo(29));

            var bus = new EventBus();
            var tracker = new CodexProgressTracker();
            tracker.BindEventBus(bus);

            // Simulate 300 Slime kills (Tier 3) + 10 Boss3 kills (Tier 3) + 1 Evolution discovery
            for (int i = 0; i < 300; i++)
                bus.Publish(new MonsterDiedEvent(i + 1, Vector2D.Zero, 1, 1, MonsterType.Slime, false));
            for (int i = 0; i < 10; i++)
                bus.Publish(new MonsterDiedEvent(500 + i, Vector2D.Zero, 50, 100, MonsterType.Boss3, true));
            bus.Publish(new SkillEvolvedEvent(SkillIds.Orbital, SkillIds.SolarWheel, "태양륜의 수호검"));

            Assert.That(tracker.GetKillCount(MonsterType.Slime), Is.EqualTo(300));
            Assert.That(tracker.GetMilestoneTier(MonsterType.Slime), Is.EqualTo(3));
            Assert.That(tracker.GetMilestoneTier(MonsterType.Boss3), Is.EqualTo(3));
            Assert.That(tracker.IsEvolutionDiscovered(SkillIds.SolarWheel), Is.True);

            var bonuses = tracker.ComputeMilestoneBonuses();
            Assert.That(bonuses.CompletedMilestones, Is.EqualTo(6));
            Assert.That(bonuses.MaxHealthBonusRatio, Is.GreaterThan(0f).And.LessThanOrEqualTo(CodexMilestoneBonuses.MaxHpCap));
            Assert.That(bonuses.AttackPowerBonusRatio, Is.GreaterThan(0f).And.LessThanOrEqualTo(CodexMilestoneBonuses.MaxAttackCap));

            // Persistence round-trip into Schema v4 UnifiedSaveData
            var save = new UnifiedSaveData();
            tracker.FlushToSave(save);
            var reloaded = new CodexProgressTracker();
            reloaded.LoadFromSave(save);
            Assert.That(reloaded.GetKillCount(MonsterType.Slime), Is.EqualTo(300));
            Assert.That(reloaded.IsEvolutionDiscovered(SkillIds.SolarWheel), Is.True);

            // Bonus A: live party match sorts ReadyNow ("진화 임박!") recipe to index 0!
            var hero = new PlayerEntity(1, CharacterStats.Default, Vector2D.Zero);
            hero.AddSkill(new CompositeSkill(SkillIds.Orbital, "수호의 검", new CooldownTrigger(0.5f), new SelfTargeter(), new SolarWheelEffect()));
            hero.AddPassive(SkillIds.PassiveIgnition);

            var sorted = new List<EvolutionCodexEntry>(11);
            CodexProgressTracker.SortEvolutionsForHero(sorted, hero);
            Assert.That(sorted[0].EvolvedSkillId, Is.EqualTo(SkillIds.SolarWheel));
            Assert.That(CodexProgressTracker.EvaluateEvolutionStatus(sorted[0], hero), Is.EqualTo(CodexEvolutionMatchState.ReadyNow));
        }

        [Test]
        public void RuneTranscendence_RequiresLv10_ConsumesGoldAndThreeGems_AndRespectsStatCaps()
        {
            var forgeData = new ForgeSaveData();
            var runeMgr = new RuneManager(forgeData);
            RuneRegistry.RegisterAll(runeMgr);
            var wallet = new SkillTreeSaveData { GoldCount = 50000, RubyCount = 200, EmeraldCount = 200, AmethystCount = 200 };

            string runeId = "rune_rapid";
            Assert.That(runeMgr.TryUnlockRune(runeId, wallet), Is.True);
            // Blocked before Lv.10
            Assert.That(runeMgr.CanTranscendRune(runeId, wallet), Is.False);
            Assert.That(runeMgr.TryTranscendRune(runeId, wallet), Is.False);

            while (!runeMgr.IsMaxLevel(runeId))
            {
                Assert.That(runeMgr.TryUpgradeRune(runeId, wallet), Is.True);
            }
            Assert.That(runeMgr.EquipRune(SkillIds.Fireball, runeId), Is.True);

            var beforeMods = runeMgr.GetModifiersForSkill(SkillIds.Fireball);
            int goldBefore = wallet.GetGold();
            int rubyBefore = wallet.GetGems(GemType.Ruby);

            for (int t = 1; t <= RuneTranscendencePolicy.MaxTranscendenceTier; t++)
            {
                Assert.That(runeMgr.TryTranscendRune(runeId, wallet), Is.True);
                Assert.That(runeMgr.GetTranscendenceLevel(runeId), Is.EqualTo(t));
            }
            // Blocked beyond +5
            Assert.That(runeMgr.TryTranscendRune(runeId, wallet), Is.False);
            Assert.That(wallet.GetGold(), Is.LessThan(goldBefore));
            Assert.That(wallet.GetGems(GemType.Ruby), Is.LessThan(rubyBefore));

            var afterMods = runeMgr.GetModifiersForSkill(SkillIds.Fireball);
            Assert.That(afterMods.DamageMultiplier, Is.GreaterThan(beforeMods.DamageMultiplier).And.LessThanOrEqualTo(3.0f));
            Assert.That(afterMods.AreaMultiplier, Is.GreaterThan(beforeMods.AreaMultiplier).And.LessThanOrEqualTo(2.5f));
            Assert.That(afterMods.CooldownMultiplier, Is.GreaterThanOrEqualTo(0.25f));
        }

        [Test]
        public void SeededChallengeDirector_ProducesDeterministicDailyWeeklyCustomAndGuardsFirstReward()
        {
            var date = new DateTime(2026, 12, 28, 9, 0, 0, DateTimeKind.Utc);
            var d1 = SeededChallengeDirector.CreateDailyChallenge(date);
            var d2 = SeededChallengeDirector.CreateDailyChallenge(date.AddHours(10));
            var dNext = SeededChallengeDirector.CreateDailyChallenge(date.AddDays(1));
            var w1 = SeededChallengeDirector.CreateWeeklyChallenge(date);
            var c1 = SeededChallengeDirector.CreateCustomChallenge(987654);

            Assert.That(d1.ChallengeId, Is.EqualTo("D-20261228"));
            Assert.That(d1.DeterministicSeed, Is.EqualTo(d2.DeterministicSeed));
            Assert.That(d1.Mutator1, Is.Not.EqualTo(d1.Mutator2));
            Assert.That(d1.DeterministicSeed, Is.Not.EqualTo(dNext.DeterministicSeed));
            Assert.That(w1.Cadence, Is.EqualTo(ChallengeCadence.Weekly));
            Assert.That(w1.FirstClearBonusGold, Is.EqualTo(1200));
            Assert.That(c1.DeterministicSeed, Is.EqualTo(987654));
            Assert.That(c1.FirstClearBonusGold, Is.EqualTo(0));

            var breakdown = SeededChallengeDirector.EvaluateScore(kills: 400, bossesDefeated: 2, reactions: 40, survivalSeconds: 300f, victory: true);
            Assert.That(breakdown.Rank, Is.EqualTo(ChallengeRank.S));
            Assert.That(breakdown.TotalScore, Is.GreaterThanOrEqualTo(8000));

            // Persistence + anti-duplicate first-clear reward guard + Schema v4 compatibility
            var storage = new MemoryUnifiedStorage();
            var saveMgr = new UnifiedSaveManager(storage);
            Assert.That(saveMgr.Data.SchemaVersion, Is.EqualTo(4));

            SeededChallengeDirector.RecordResultToSave(saveMgr.Data, in d1, breakdown.TotalScore, true, out bool newBest1, out bool reward1);
            Assert.That(newBest1, Is.True);
            Assert.That(reward1, Is.True);

            SeededChallengeDirector.RecordResultToSave(saveMgr.Data, in d1, breakdown.TotalScore + 500, true, out bool newBest2, out bool reward2);
            Assert.That(newBest2, Is.True);
            Assert.That(reward2, Is.False, "First-clear reward must NOT be granted twice on the same daily challenge");

            var launchReq = ExpeditionLaunchRequest.CreateForSeededChallenge(in d1, CharacterClassType.Ranger);
            Assert.That(launchReq.IsSeededChallenge, Is.True);
            Assert.That(launchReq.DeterministicSeed, Is.EqualTo(d1.DeterministicSeed));

            // Full reset cleans Phase 19 fields too
            saveMgr.ResetAllProgression();
            Assert.That(saveMgr.Data.SelectedEndlessGemBlessing, Is.EqualTo(-1));
            Assert.That(saveMgr.Data.DailyChallengeBestScore, Is.EqualTo(0));
            Assert.That(saveMgr.Data.BestiaryKills.Count, Is.EqualTo(0));
        }

        [Test]
        public void Phase19HotPath_ZeroGcAllocationCheck_CodexAndGemDistribution()
        {
            var bus = new EventBus();
            var tracker = new CodexProgressTracker();
            tracker.BindEventBus(bus);
            var gemMgr = new GemManager(bus, initialCapacity: 64, seed: 11);
            gemMgr.ActiveAct = GameAct.Act3;
            gemMgr.ActiveMode = GamePlayMode.Act3Volcano;

            // Warm up
            for (int i = 0; i < 10; i++)
            {
                tracker.RecordKill(MonsterType.MagmaSlime);
                gemMgr.RollDropGemType();
            }

            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 500; i++)
            {
                tracker.RecordKill(MonsterType.MagmaSlime);
                gemMgr.RollDropGemType();
            }
            long allocated = GC.GetAllocatedBytesForCurrentThread() - before;
            Assert.That(allocated, Is.EqualTo(0), $"Phase 19 hot path must be 0-GC, allocated {allocated} bytes");
        }
    }
}
