using System;
using System.Collections.Generic;
using NUnit.Framework;
using HappyShoot.Domain.Combat;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.Forge;
using HappyShoot.Domain.Skills;
using HappyShoot.Domain.Spatial;
using HappyShoot.Domain.Stats;

namespace HappyShoot.Domain.Tests
{
    [TestFixture]
    public class Phase17BossPhaseBreakAndFinisherTests
    {
        private static PlayerEntity CreateHero(EventBus bus)
        {
            var stats = new CharacterStats(120f, 0f, 5f, 1.0f, 0f, 0f, 1.5f, 0f, 1.0f, 1.0f, 0, 2.5f);
            var hero = new PlayerEntity(1, stats, Vector2D.Zero, bus);
            hero.ClassType = CharacterClassType.Warrior;
            return hero;
        }

        [Test]
        public void Boss3PhaseTransitions_TriggerAt65And30Percent_EmitEventsAndBreatherPulse()
        {
            var bus = new EventBus();
            var phaseEvents = new List<BossPhaseTransitionedEvent>();
            var breatherEvents = new List<BossPhaseBreatherPulseEvent>();
            var tensionEvents = new List<SetBgmTensionEvent>();

            bus.Subscribe<BossPhaseTransitionedEvent>(e => phaseEvents.Add(e));
            bus.Subscribe<BossPhaseBreatherPulseEvent>(e => breatherEvents.Add(e));
            bus.Subscribe<SetBgmTensionEvent>(e => tensionEvents.Add(e));

            var grid = new SpatialGrid2D<MonsterEntity>(4f);
            var spawner = new MonsterSpawner(grid, bus);
            var boss = spawner.SpawnBoss(Vector2D.Zero, "Goblin King", hp: 1000f, speed: 2f, damage: 25f, type: MonsterType.Boss);

            Assert.That(boss.BossPhase, Is.EqualTo(BossCombatPhase.PhaseA));
            Assert.That(boss.BossPhaseTempoMultiplier, Is.EqualTo(1.0f).Within(0.001f));

            // Drop to 70% -> still Phase A
            boss.TakeDamage(300f);
            Assert.That(boss.BossPhase, Is.EqualTo(BossCombatPhase.PhaseA));
            Assert.That(phaseEvents.Count, Is.EqualTo(0));

            // Drop to 60% (<= 65%) -> Phase B + 0.60s breather pulse
            boss.TakeDamage(100f);
            Assert.That(boss.BossPhase, Is.EqualTo(BossCombatPhase.PhaseB));
            Assert.That(boss.BossPhaseTempoMultiplier, Is.EqualTo(1.15f).Within(0.001f));
            Assert.That(boss.IsInPhaseBreather, Is.True);
            Assert.That(phaseEvents.Count, Is.EqualTo(1));
            Assert.That(phaseEvents[0].NewPhase, Is.EqualTo(BossCombatPhase.PhaseB));
            Assert.That(breatherEvents.Count, Is.EqualTo(1));
            Assert.That(breatherEvents[0].ClearRadius, Is.EqualTo(8.5f).Within(0.01f));
            Assert.That(tensionEvents.Count, Is.GreaterThanOrEqualTo(1));

            // Drop to 25% (<= 30%) -> Phase C Enrage
            boss.TakeDamage(350f);
            Assert.That(boss.BossPhase, Is.EqualTo(BossCombatPhase.PhaseC));
            Assert.That(boss.BossPhaseTempoMultiplier, Is.EqualTo(1.32f).Within(0.001f));
            Assert.That(phaseEvents.Count, Is.EqualTo(2));
            Assert.That(phaseEvents[1].PreviousPhase, Is.EqualTo(BossCombatPhase.PhaseB));
            Assert.That(phaseEvents[1].NewPhase, Is.EqualTo(BossCombatPhase.PhaseC));
            Assert.That(breatherEvents.Count, Is.EqualTo(2));
        }

        [Test]
        public void BossBreakGauge_Overload2xTagInStompAndCounterplay_TriggersGroggyWith40PctDamageAmp()
        {
            var bus = new EventBus();
            var groggyEvents = new List<BossGroggyStateChangedEvent>();
            bus.Subscribe<BossGroggyStateChangedEvent>(e => groggyEvents.Add(e));

            var grid = new SpatialGrid2D<MonsterEntity>(4f);
            var spawner = new MonsterSpawner(grid, bus);
            var hero = CreateHero(bus);
            var boss = spawner.SpawnBoss(Vector2D.Zero, "Goblin King", hp: 10000f, speed: 2f, damage: 25f, type: MonsterType.Boss);
            Assert.That(boss.MaxBreakGauge, Is.EqualTo(100f).Within(0.01f));

            // 1. Overload Reaction -> 2.0x break (18 * 2 = 36)
            boss.ApplyBurn(5f, 1f);
            CombatHitResolver.ResolveHit(hero, boss, 100f, DamageType.Lightning, Vector2D.Zero, grid, bus, RuneModifiers.None, SkillIds.ChainLightning);
            Assert.That(boss.CurrentBreakGauge, Is.EqualTo(36f).Within(0.01f));

            // 2. Tag-In Entrance -> +22 (total 58)
            CombatHitResolver.ResolveHit(hero, boss, 100f, DamageType.Default, Vector2D.Zero, grid, bus, RuneModifiers.None, SkillIds.TagWarrior);
            Assert.That(boss.CurrentBreakGauge, Is.EqualTo(58f).Within(0.01f));

            // 3. Heavy Stomp / Earthshaker -> 12 * 1.6 = +19.2 (total 77.2)
            CombatHitResolver.ResolveHit(hero, boss, 100f, DamageType.Default, Vector2D.Zero, grid, bus, RuneModifiers.None, SkillIds.Earthshaker);
            Assert.That(boss.CurrentBreakGauge, Is.EqualTo(77.2f).Within(0.01f));

            // 4. Balthazar Siege Laser Bodyblock Counterplay -> +35 -> crosses 100 -> GROGGY!
            hero.SetPosition(new Vector2D(4f, 0f));
            bool blocked = BossCombatResolver.ResolveBalthazarSiegeLaser(
                new Vector2D(8f, 0f), Vector2D.Zero, hero, null, bus, boss);
            Assert.That(blocked, Is.True);
            Assert.That(boss.IsBossGroggy, Is.True);
            Assert.That(boss.GroggyTimer, Is.EqualTo(3.5f).Within(0.01f));
            Assert.That(boss.GroggyCountThisFight, Is.EqualTo(1));
            Assert.That(groggyEvents.Count, Is.EqualTo(1));
            Assert.That(groggyEvents[0].IsGroggy, Is.True);
            Assert.That(groggyEvents[0].FeverBonusCharge, Is.EqualTo(25f).Within(0.01f));

            // Verify +40% incoming damage amplification while Groggy
            float hpBefore = boss.CurrentHealth;
            boss.TakeDamage(1000f, isCritical: false, DamageType.Default);
            float actualDamage = hpBefore - boss.CurrentHealth;
            Assert.That(actualDamage, Is.EqualTo(1400f).Within(1.0f));
        }

        [Test]
        public void BossGroggy_FreezesMovementAndRangedAttacks_AndRecoversWithCooldown()
        {
            var bus = new EventBus();
            var groggyEvents = new List<BossGroggyStateChangedEvent>();
            bus.Subscribe<BossGroggyStateChangedEvent>(e => groggyEvents.Add(e));

            var grid = new SpatialGrid2D<MonsterEntity>(4f);
            var spawner = new MonsterSpawner(grid, bus);
            var boss = spawner.SpawnBoss(Vector2D.Zero, "Arch-Lich Malakar", hp: 20000f, speed: 3f, damage: 40f, type: MonsterType.Boss3);
            boss.SetPosition(new Vector2D(5f, 0f));

            // Trigger Groggy directly via reflected shots / counterplay
            boss.ApplyBossBreakDamage(BossBreakSource.GimmickCounterplay, 200f);
            Assert.That(boss.IsBossGroggy, Is.True);

            Vector2D startPos = boss.Position;
            for (int i = 0; i < 20; i++)
            {
                boss.UpdateAI(Vector2D.Zero, 0.1f); // 2.0s elapsed
            }
            Assert.That(boss.Position.X, Is.EqualTo(startPos.X).Within(0.001f), "Groggy boss must not move.");
            Assert.That(boss.HasPendingRangedAttack, Is.False, "Groggy boss must not trigger ranged attacks.");
            Assert.That(boss.IsBossGroggy, Is.True);

            // Advance another 1.6s -> Groggy ends (total 3.6s > 3.5s) + 2.0s recovery cooldown starts
            for (int i = 0; i < 16; i++)
            {
                boss.UpdateAI(Vector2D.Zero, 0.1f);
            }
            Assert.That(boss.IsBossGroggy, Is.False);
            Assert.That(boss.BossBreakRecoveryCooldown, Is.GreaterThan(0f));
            Assert.That(groggyEvents.Count, Is.EqualTo(2));
            Assert.That(groggyEvents[1].IsGroggy, Is.False);

            // Break damage ignored during recovery cooldown
            bool gained = boss.ApplyBossBreakDamage(BossBreakSource.TagInEntrance);
            Assert.That(gained, Is.False);
            Assert.That(boss.CurrentBreakGauge, Is.EqualTo(0f).Within(0.001f));
        }

        [Test]
        public void BossEncounterCatalog_MidBossVariants_Preserve29SpeciesAndSpawnAsBosses()
        {
            Assert.That(Enum.GetValues(typeof(MonsterType)).Length, Is.EqualTo(29));

            var bus = new EventBus();
            var spawned = new List<BossSpawnedEvent>();
            bus.Subscribe<BossSpawnedEvent>(e => spawned.Add(e));

            var grid = new SpatialGrid2D<MonsterEntity>(4f);
            var spawner = new MonsterSpawner(grid, bus);

            var colossus = spawner.SpawnBossVariant(BossVariantId.MagmaColossus, new Vector2D(4f, 0f), 1.0f, 1.0f);
            var executor = spawner.SpawnBossVariant(BossVariantId.VoidExecutor, new Vector2D(8f, 0f), 1.0f, 1.0f);

            Assert.That(colossus.IsBoss, Is.True);
            Assert.That(colossus.BossVariant, Is.EqualTo(BossVariantId.MagmaColossus));
            Assert.That(colossus.Type, Is.EqualTo(MonsterType.ObsidianGolem));
            Assert.That(colossus.TypeName, Is.EqualTo("Magma Colossus"));

            Assert.That(executor.IsBoss, Is.True);
            Assert.That(executor.BossVariant, Is.EqualTo(BossVariantId.VoidExecutor));
            Assert.That(executor.Type, Is.EqualTo(MonsterType.AbyssalKnight));
            Assert.That(executor.TypeName, Is.EqualTo("Void Executor"));
            Assert.That(spawned.Count, Is.EqualTo(2));

            // Act 3 & Act 4 Mid-Boss timeline triggers cleanly at 45s & 50s
            var act3Sim = new Act3VolcanoSimulation(seed: 7);
            var act3Step = act3Sim.Update(Act3VolcanoSimulation.MidBossSpawnTime);
            Assert.That(act3Step.ShouldSpawnMidBoss, Is.True);
            Assert.That(act3Sim.MidBossSpawned, Is.True);

            var act4Sim = new Act4VoidSimulation(seed: 7);
            var act4Step = act4Sim.Update(Act4VoidSimulation.MidBossSpawnTime);
            Assert.That(act4Step.ShouldSpawnMidBoss, Is.True);
            Assert.That(act4Sim.MidBossSpawned, Is.True);
        }

        [Test]
        public void BossFinisherResolver_EvaluatesNoneGroggyFeverAndTranscendentOutcomes()
        {
            var bus = new EventBus();
            var finisherEvents = new List<BossFinisherExecutedEvent>();
            bus.Subscribe<BossFinisherExecutedEvent>(e => finisherEvents.Add(e));

            var normalDeath = new BossDiedEvent(10, "Goblin King", Vector2D.Zero, 500, wasGroggy: false);
            var noneOut = BossFinisherResolver.TryExecuteFinisher(normalDeath, isFeverActive: false, bus, seedOrRoll: 1);
            Assert.That(noneOut.IsTriggered, Is.False);
            Assert.That(finisherEvents.Count, Is.EqualTo(0));

            var groggyDeath = new BossDiedEvent(11, "Dragon Fiend", Vector2D.Zero, 1000, wasGroggy: true);
            var breakOut = BossFinisherResolver.TryExecuteFinisher(groggyDeath, isFeverActive: false, bus, seedOrRoll: 2);
            Assert.That(breakOut.Kind, Is.EqualTo(BossFinisherKind.GroggyBreakFinisher));
            Assert.That(breakOut.BonusGemCount, Is.EqualTo(1));
            Assert.That(finisherEvents.Count, Is.EqualTo(1));

            var feverOut = BossFinisherResolver.TryExecuteFinisher(normalDeath, isFeverActive: true, bus, seedOrRoll: 3);
            Assert.That(feverOut.Kind, Is.EqualTo(BossFinisherKind.FeverFinisher));
            Assert.That(feverOut.BonusGemCount, Is.EqualTo(1));
            Assert.That(finisherEvents.Count, Is.EqualTo(2));

            var transcendentOut = BossFinisherResolver.TryExecuteFinisher(groggyDeath, isFeverActive: true, bus, seedOrRoll: 4);
            Assert.That(transcendentOut.Kind, Is.EqualTo(BossFinisherKind.TranscendentFinisher));
            Assert.That(transcendentOut.BonusGemCount, Is.EqualTo(2));
            Assert.That(transcendentOut.FeverRefundPercent, Is.EqualTo(35f).Within(0.01f));
            Assert.That(finisherEvents.Count, Is.EqualTo(3));
        }

        [Test]
        public void BossPhaseAndBreak_SteadyStateUpdateAndBreakGain_AllocateZeroBytes()
        {
            var bus = new EventBus();
            var grid = new SpatialGrid2D<MonsterEntity>(4f);
            var spawner = new MonsterSpawner(grid, bus);
            var boss = spawner.SpawnBoss(Vector2D.Zero, "Ignis", hp: 50000f, speed: 2f, damage: 40f, type: MonsterType.BossIgnisLord);

            // Warmup
            boss.ApplyBossBreakDamage(BossBreakSource.ElementalReaction, 1f);
            boss.UpdateAI(Vector2D.Zero, 0.016f);

            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 40; i++)
            {
                boss.ApplyBossBreakDamage(BossBreakSource.ElementalReaction, 0.5f);
                boss.UpdateAI(Vector2D.Zero, 0.016f);
            }
            long alloc = GC.GetAllocatedBytesForCurrentThread() - before;
            Assert.That(alloc, Is.EqualTo(0L), "Steady-state Boss Phase/Break ticking must allocate 0 bytes.");
        }
    }
}
