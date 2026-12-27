using System;
using System.Collections.Generic;
using NUnit.Framework;
using HappyShoot.Domain.Combat;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.LevelDesign;
using HappyShoot.Domain.Spatial;

namespace HappyShoot.Domain.Tests
{
    [TestFixture]
    public class Phase12CombatPacingAndCounterplayTests
    {
        [Test]
        public void MonsterEntity_RangedAttack_BlockedOutOfRange_AndTriggersWindupInFinal035s()
        {
            var grid = new SpatialGrid2D<MonsterEntity>(4f);
            var spawner = new MonsterSpawner(grid);
            var player = new PlayerEntity(1, CharacterStats.Default, Vector2D.Zero);

            // Spawn DarkKnight far off-screen at 20m -> must NOT fire or wind up while out of 11.5m range
            var dk = spawner.SpawnByDefinition(MonsterDefinition.DarkKnight, new Vector2D(20f, 0f));
            Assert.That(dk.AttackInterval, Is.EqualTo(3.4f).Within(0.01f));

            dk.UpdateAI(player, 0.5f);
            Assert.That(dk.IsInRangedFireDistance, Is.False);
            Assert.That(dk.HasPendingRangedAttack, Is.False);
            Assert.That(dk.IsRangedWindupActive, Is.False);

            // Move inside fire distance (9m) and advance to final 0.20s before firing
            dk.SetPosition(new Vector2D(9f, 0f));
            dk.UpdateAI(player, 3.20f);
            Assert.That(dk.IsInRangedFireDistance, Is.True);
            Assert.That(dk.HasPendingRangedAttack, Is.False);
            Assert.That(dk.IsRangedWindupActive, Is.True, "Ranged mob must flag windup telegraph in final 0.35s.");

            // Final 0.25s crosses 3.4s interval -> triggers ranged shot
            dk.UpdateAI(player, 0.25f);
            Assert.That(dk.HasPendingRangedAttack, Is.True);
            Assert.That(dk.IsRangedWindupActive, Is.False);
        }

        [Test]
        public void EnemyProjectileSimulation_NonBossSoftCapAndStaggeredCadence_PreservesBossPriority()
        {
            var sim = new EnemyProjectileSimulation(capacity: 64)
            {
                MaxNonBossActiveProjectiles = 4,
                NonBossGlobalFireCooldown = 0.22f
            };
            var player = new PlayerEntity(1, CharacterStats.Default, new Vector2D(50f, 0f));

            // First non-boss shot succeeds and activates 0.22s global cooldown
            int first = sim.Spawn(Vector2D.Zero, Vector2D.Right, 3f, 10f, 5f, 0.2f, EnemyProjectileKind.Bone, isBossOrElite: false, enforceNonBossBudget: true);
            Assert.That(first, Is.GreaterThanOrEqualTo(0));

            // Immediate second non-boss shot is throttled by staggered cadence
            int blockedByCadence = sim.Spawn(Vector2D.Zero, Vector2D.Right, 3f, 10f, 5f, 0.2f, EnemyProjectileKind.Bone, isBossOrElite: false, enforceNonBossBudget: true);
            Assert.That(blockedByCadence, Is.EqualTo(-1));

            // Boss/Elite projectile bypasses non-boss cadence and cap
            int bossShot = sim.Spawn(Vector2D.Zero, Vector2D.Right, 4f, 30f, 5f, 0.25f, EnemyProjectileKind.BossFlame, isBossOrElite: true, enforceNonBossBudget: false);
            Assert.That(bossShot, Is.GreaterThanOrEqualTo(0));

            // Fill remaining non-boss soft cap slots (3 more -> total 4 non-boss)
            for (int i = 0; i < 3; i++)
            {
                sim.Update(0.25f, player, null, null);
                int idx = sim.Spawn(Vector2D.Zero, Vector2D.Right, 3f, 10f, 5f, 0.2f, EnemyProjectileKind.DarkSlash, isBossOrElite: false, enforceNonBossBudget: true);
                Assert.That(idx, Is.GreaterThanOrEqualTo(0));
            }
            Assert.That(sim.ActiveNonBossCount, Is.EqualTo(4));

            // Next non-boss shot after cooldown is still blocked by soft cap = 4
            sim.Update(0.30f, player, null, null);
            int blockedByCap = sim.Spawn(Vector2D.Zero, Vector2D.Right, 3f, 10f, 5f, 0.2f, EnemyProjectileKind.SoulOrb, isBossOrElite: false, enforceNonBossBudget: true);
            Assert.That(blockedByCap, Is.EqualTo(-1));

            // Boss shots continue unhindered
            int bossShot2 = sim.Spawn(Vector2D.Zero, Vector2D.Right, 4f, 30f, 5f, 0.25f, EnemyProjectileKind.BossFlame, isBossOrElite: true, enforceNonBossBudget: false);
            Assert.That(bossShot2, Is.GreaterThanOrEqualTo(0));
        }

        [Test]
        public void EnemyProjectileSimulation_ClearEnemyProjectilesInRadius_RemovesEnemyMissilesAndKeepsReflected_ZeroGc()
        {
            var bus = new EventBus();
            var sim = new EnemyProjectileSimulation(capacity: 16);
            var player = new PlayerEntity(1, CharacterStats.Default, Vector2D.Zero, bus);

            // Create 1 reflected friendly projectile near center first (must NOT be cleared!)
            player.SetMirrorReflector(10f, 2.3f, 2.5f);
            int reflectedSlot = sim.Spawn(new Vector2D(0.8f, 0.2f), Vector2D.Left, 4f, 15f, 4f, 0.2f, EnemyProjectileKind.Bone);
            sim.Update(0.01f, player, null, null, null, bus);
            Assert.That(sim.GetSlot(reflectedSlot).IsReflected, Is.True);
            player.ClearPhase10Modifiers();

            // Now spawn 2 close non-reflected enemy missiles (inside 1.85m) and 1 far enemy missile (5m)
            sim.Spawn(new Vector2D(1.0f, 0f), Vector2D.Left, 3f, 15f, 4f, 0.2f, EnemyProjectileKind.Bone);
            sim.Spawn(new Vector2D(-1.2f, 0.5f), Vector2D.Right, 3f, 15f, 4f, 0.2f, EnemyProjectileKind.DarkSlash);
            sim.Spawn(new Vector2D(5.0f, 0f), Vector2D.Left, 3f, 15f, 4f, 0.2f, EnemyProjectileKind.SoulOrb);

            int cleared = sim.ClearEnemyProjectilesInRadius(Vector2D.Zero, 1.85f, bus);
            Assert.That(cleared, Is.EqualTo(2), "Only the 2 nearby non-reflected enemy missiles must be cleared.");
            Assert.That(sim.ActiveCount, Is.EqualTo(2), "Far enemy missile and reflected friendly missile must remain.");

            // Warmup & verify 0-GC on empty/no-hit radius scans
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 100; i++)
            {
                sim.ClearEnemyProjectilesInRadius(new Vector2D(100f, 100f), 1.85f, null);
            }
            long alloc = GC.GetAllocatedBytesForCurrentThread() - before;
            Assert.That(alloc, Is.EqualTo(0L), "Dash bullet-clear radius scan must allocate 0 bytes.");
        }

        [Test]
        public void WavePressureBalancer_RangedCapSubstitutionAndDirectionalSector_LeavesEscapeLane()
        {
            Assert.That(WavePressureBalancer.GetMaxConcurrentRangedMobs(1, false), Is.EqualTo(5));
            Assert.That(WavePressureBalancer.GetMaxConcurrentRangedMobs(2, false), Is.EqualTo(7));
            Assert.That(WavePressureBalancer.GetMaxConcurrentRangedMobs(2, true), Is.EqualTo(4));

            // Below cap -> keeps DarkKnight; at cap -> substitutes FireImp in Phase 2
            Assert.That(WavePressureBalancer.SubstituteMeleeIfRangedCapped(MonsterType.DarkKnight, 3, 2, isBossActive: true), Is.EqualTo(MonsterType.DarkKnight));
            Assert.That(WavePressureBalancer.SubstituteMeleeIfRangedCapped(MonsterType.DarkKnight, 4, 2, isBossActive: true), Is.EqualTo(MonsterType.FireImp));
            Assert.That(WavePressureBalancer.SubstituteMeleeIfRangedCapped(MonsterType.Necromancer, 8, 3, isBossActive: false), Is.EqualTo(MonsterType.Wraith));

            // Directional sector rotation shifts angle every 6 seconds and leaves open escape lanes
            var balancer = new WavePressureBalancer();
            float a0 = balancer.ComputeDirectionalSpawnAngle(Vector2D.Right, 0.5f, 0.2f);
            float initialSector = balancer.CurrentSectorAngle;
            balancer.Update(WavePressureBalancer.DefaultSectorHoldSeconds + 0.1f);
            Assert.That(balancer.CurrentSectorAngle, Is.Not.EqualTo(initialSector).Within(0.05f));
            Assert.That(a0, Is.InRange(0f, (float)(Math.PI * 2.0)));
        }

        [Test]
        public void WavePacingDirector_CalmAndBossShowdownMultipliers_ProvideBreathingRoom()
        {
            var director = new WavePacingDirector(seed: 1);
            Assert.That(director.CurrentPhase, Is.EqualTo(WaveTensionPhase.Calm));
            Assert.That(director.SpawnRateMultiplier, Is.LessThanOrEqualTo(0.60f));

            director.IsBossActive = true;
            director.Update(0.1f);
            Assert.That(director.CurrentPhase, Is.EqualTo(WaveTensionPhase.BossShowdown));
            Assert.That(director.SpawnRateMultiplier, Is.LessThanOrEqualTo(0.30f));
        }

        [Test]
        public void DashConfigData_DefaultsToTwoChargesAndSnappyCooldown()
        {
            var cfg = new DashConfigData();
            Assert.That(cfg.MaxCharges, Is.EqualTo(2));
            Assert.That(cfg.Cooldown, Is.LessThanOrEqualTo(3.5f));
            Assert.That(cfg.InvincibleDuration, Is.GreaterThanOrEqualTo(0.28f));
        }
    }
}
