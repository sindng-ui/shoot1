using System.Collections.Generic;
using NUnit.Framework;
using HappyShoot.Domain.Combat;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.Spatial;

namespace HappyShoot.Domain.Tests
{
    [TestFixture]
    public class Phase4DomainCombatTests
    {
        private static MonsterEntity SpawnMonster(
            SpatialGrid2D<MonsterEntity> grid, int id, Vector2D pos,
            float hp = 200f, MonsterType type = MonsterType.Slime, EventBus bus = null)
        {
            var m = new MonsterEntity();
            m.Initialize(id, type.ToString(), hp, 2f, 10f, 5, 5, pos, bus, type);
            grid.Register(m);
            return m;
        }

        [Test]
        public void SkillCombatResolver_FireballExplosion_DealsDamageAndAppliesBurn()
        {
            var bus = new EventBus();
            var grid = new SpatialGrid2D<MonsterEntity>(2f);
            var caster = PlayerClassFactory.CreatePlayer(1, CharacterClassType.Wizard, Vector2D.Zero, bus, "fireball");
            var near = SpawnMonster(grid, 1, new Vector2D(3f, 0f), 200f, MonsterType.Slime, bus);
            var far = SpawnMonster(grid, 2, new Vector2D(12f, 0f), 200f, MonsterType.Slime, bus);

            int hits = SkillCombatResolver.ResolveFireballExplosion(caster, new Vector2D(3f, 0f), 2.5f, 40f, grid, bus);
            Assert.That(hits, Is.EqualTo(1));
            Assert.That(near.CurrentHealth, Is.LessThan(200f));
            Assert.That(near.IsBurning, Is.True);
            Assert.That(far.CurrentHealth, Is.EqualTo(200f));
        }

        [Test]
        public void SkillCombatResolver_MeteorCometCollision_TracksUniqueHitIds()
        {
            var grid = new SpatialGrid2D<MonsterEntity>(2f);
            var m = SpawnMonster(grid, 42, new Vector2D(2f, 0f), 200f);
            var hitIds = new HashSet<int>();

            Assert.That(SkillCombatResolver.CheckMeteorCometCollision(new Vector2D(2.1f, 0f), 1.0f, hitIds, grid), Is.True);
            Assert.That(SkillCombatResolver.CheckMeteorCometCollision(new Vector2D(2.1f, 0f), 1.0f, hitIds, grid), Is.False);
        }

        [Test]
        public void SkillCombatResolver_BlizzardTick_EllipticalVsSideScrollFiltering()
        {
            var bus = new EventBus();
            var grid = new SpatialGrid2D<MonsterEntity>(2f);
            var caster = PlayerClassFactory.CreatePlayer(1, CharacterClassType.Wizard, Vector2D.Zero, bus, "blizzard");
            // Point (0, 2.5): outside top-down ellipse (r=3 -> ry=2.16) but inside side-scroll circle (r=3)
            var edgeMonster = SpawnMonster(grid, 10, new Vector2D(0f, 2.5f), 200f, MonsterType.Slime, bus);

            int topDownHits = SkillCombatResolver.ResolveBlizzardTick(caster, Vector2D.Zero, 3.0f, 20f, 0.4f, 2f, isSideScrollMode: false, grid, bus);
            Assert.That(topDownHits, Is.EqualTo(0));
            Assert.That(edgeMonster.IsChilled, Is.False);

            int sideScrollHits = SkillCombatResolver.ResolveBlizzardTick(caster, Vector2D.Zero, 3.0f, 20f, 0.4f, 2f, isSideScrollMode: true, grid, bus);
            Assert.That(sideScrollHits, Is.EqualTo(1));
            Assert.That(edgeMonster.IsChilled, Is.True);
        }

        [Test]
        public void SkillCombatResolver_CataclysmClusterPullGiantSpikeAndShatter()
        {
            var bus = new EventBus();
            var grid = new SpatialGrid2D<MonsterEntity>(2f);
            var caster = PlayerClassFactory.CreatePlayer(1, CharacterClassType.Wizard, Vector2D.Zero, bus);
            var m1 = SpawnMonster(grid, 1, new Vector2D(4f, 0f), 500f, MonsterType.Slime, bus);
            var m2 = SpawnMonster(grid, 2, new Vector2D(6f, 0f), 500f, MonsterType.Slime, bus);

            var center = SkillCombatResolver.ComputeClusterCenter(new Vector2D(5f, 0f), 4f, new Vector2D(5f, 0f), grid);
            Assert.That(center.X, Is.EqualTo(5f).Within(0.01f));

            bool picked = SkillCombatResolver.TrySelectSmartSpikeTarget(center, 4f, false, new System.Random(1), grid, out var spikePos);
            Assert.That(picked, Is.True);
            Assert.That(spikePos.X, Is.GreaterThanOrEqualTo(4f));

            float m1BeforeX = m1.Position.X;
            int pulled = SkillCombatResolver.ApplyCataclysmGravityPull(center, 4f, 5f, 0.2f, grid);
            Assert.That(pulled, Is.EqualTo(2));
            Assert.That(m1.Position.X, Is.GreaterThan(m1BeforeX));

            int spikeHits = SkillCombatResolver.ResolveCataclysmGiantSpikeImpact(caster, m1.Position, 1.5f, 80f, 1.5f, grid, bus);
            Assert.That(spikeHits, Is.GreaterThanOrEqualTo(1));

            int shatterHits = SkillCombatResolver.ResolveCataclysmShatter(caster, center, 4f, 100f, grid, bus);
            Assert.That(shatterHits, Is.EqualTo(2));
            Assert.That(m2.CurrentHealth, Is.LessThan(500f));
        }

        [Test]
        public void SkillCombatResolver_ArrowRainAndWindGlaiveSweep()
        {
            var bus = new EventBus();
            var grid = new SpatialGrid2D<MonsterEntity>(2f);
            var caster = PlayerClassFactory.CreatePlayer(1, CharacterClassType.Ranger, Vector2D.Zero, bus);
            var m = SpawnMonster(grid, 1, new Vector2D(2f, 0f), 300f, MonsterType.Slime, bus);

            int rainHits = SkillCombatResolver.ResolveArrowRainImpact(caster, new Vector2D(2f, 0f), 1.5f, 30f, grid, bus);
            Assert.That(rainHits, Is.EqualTo(1));

            var hitIds = new HashSet<int>();
            int glaiveHits1 = SkillCombatResolver.ResolveWindGlaiveSweep(caster, new Vector2D(2f, 0f), 1.0f, 35f, hitIds, grid, bus);
            int glaiveHits2 = SkillCombatResolver.ResolveWindGlaiveSweep(caster, new Vector2D(2f, 0f), 1.0f, 35f, hitIds, grid, bus);
            Assert.That(glaiveHits1, Is.EqualTo(1));
            Assert.That(glaiveHits2, Is.EqualTo(0));
        }

        [Test]
        public void CompanionCombatResolver_DefendCorePrioritizesSiegeMonsters_AndResolvesSkills()
        {
            var bus = new EventBus();
            var grid = new SpatialGrid2D<MonsterEntity>(2f);
            var owner = PlayerClassFactory.CreatePlayer(1, CharacterClassType.Wizard, Vector2D.Zero, bus);
            var comp = new CompanionEntity(CompanionType.Warrior, owner, new Vector2D(1f, 0f));
            comp.SetTacticsMode(CompanionTacticsMode.DefendCore);
            var core = new ArcaneCoreEntity(Vector2D.Zero, 2500f, 15f, 5f, bus);

            var slimeNear = SpawnMonster(grid, 1, new Vector2D(2f, 0f), 200f, MonsterType.Slime, bus);
            var bomber = SpawnMonster(grid, 2, new Vector2D(4.5f, 0f), 200f, MonsterType.BomberGoblin, bus);

            var best = CompanionCombatResolver.FindBestTarget(comp, owner.Position, core, 10f, false, grid);
            Assert.That(best, Is.Not.Null);
            Assert.That(best.Id, Is.EqualTo(bomber.Id));

            int slashHits = CompanionCombatResolver.ResolveSlash(comp, Vector2D.Right, 50f, 3.0f, 150f, grid, bus);
            Assert.That(slashHits, Is.EqualTo(1));
            Assert.That(slimeNear.CurrentHealth, Is.LessThan(200f));

            int wwHits = CompanionCombatResolver.ResolveWhirlwind(comp, 40f, 4.0f, grid, bus);
            Assert.That(wwHits, Is.EqualTo(2));

            int stompHits = CompanionCombatResolver.ResolveGroundStomp(comp, Vector2D.Right, 35f, 5.0f, 1.0f, 1, grid, bus);
            Assert.That(stompHits, Is.EqualTo(2));

            int chainHits = CompanionCombatResolver.ResolveWizardChainLightning(comp, 30f, 3, 5f, grid, bus);
            Assert.That(chainHits, Is.EqualTo(2));
        }

        [Test]
        public void BastionCombatResolver_AuraTurretSupernovaSoulAndCarriageCollisions()
        {
            var bus = new EventBus();
            var grid = new SpatialGrid2D<MonsterEntity>(2f);
            var spawner = new MonsterSpawner(grid, bus, 16);
            var player = PlayerClassFactory.CreatePlayer(1, CharacterClassType.Wizard, new Vector2D(1f, 0f), bus);
            player.TakeDamage(20f);
            float hpBefore = player.CurrentHealth;

            var core = new ArcaneCoreEntity(Vector2D.Zero, 2500f, 15f, 5f, bus);
            bool auraApplied = false;
            Assert.That(BastionCombatResolver.TickGuardianAura(core, player, 1.0f, ref auraApplied), Is.True);
            Assert.That(auraApplied, Is.True);
            Assert.That(player.CurrentHealth, Is.GreaterThan(hpBefore));

            var m = spawner.SpawnByDefinition(MonsterDefinition.GetDefinition(MonsterType.Slime), new Vector2D(3f, 0f));
            var turretTarget = BastionCombatResolver.FireCrystalTurret(core, grid, bus, range: 7.5f, damage: 10f);
            Assert.That(turretTarget, Is.Not.Null);
            Assert.That(turretTarget.Id, Is.EqualTo(m.Id));

            float energyGain = BastionCombatResolver.HarvestSoulEnergy(core, new Vector2D(2f, 0f));
            Assert.That(energyGain, Is.GreaterThan(0f));

            int novaHits = BastionCombatResolver.ResolveSupernova(new ArcaneCoreSupernovaEvent(core, Vector2D.Zero, 10f, 99999f), spawner, grid);
            Assert.That(novaHits, Is.EqualTo(1));
            Assert.That(m.IsDead, Is.True);

            // Carriage monster collision
            var carriage = new DimensionalCarriageEntity(Vector2D.Zero, 3000f, 10f, 45f, bus);
            var m2 = spawner.SpawnByDefinition(MonsterDefinition.GetDefinition(MonsterType.Slime), new Vector2D(0.5f, 0f));
            int collisions = BastionCombatResolver.ResolveCarriageMonsterCollisions(carriage, grid);
            Assert.That(collisions, Is.EqualTo(1));
            Assert.That(carriage.CurrentHealth, Is.LessThan(3000f));
            Assert.That(m2.Position.X, Is.GreaterThan(0.5f));
        }

        [Test]
        public void BastionTimelineSimulation_120sWavesAnd45sCarriagePursuit()
        {
            var defense = new BastionDefenseTimeline();
            int wavesTriggered = 0;
            bool finalRushSeen = false;
            bool completed = false;

            for (int sec = 0; sec < 125; sec++)
            {
                var step = defense.Update(1.0f);
                if (step.SpawnWaveNumber > 0) wavesTriggered++;
                if (step.FinalRushJustTriggered) finalRushSeen = true;
                if (step.DefenseCompleted) { completed = true; break; }
            }

            Assert.That(wavesTriggered, Is.GreaterThanOrEqualTo(4));
            Assert.That(finalRushSeen, Is.True);
            Assert.That(completed, Is.True);

            var pursuit = new CarriagePursuitTimeline();
            int squads = 0;
            for (int sec = 0; sec < 45; sec++)
            {
                var sq = pursuit.Update(1.0f, sec);
                if (sq.ShouldSpawn) squads++;
            }
            Assert.That(squads, Is.GreaterThanOrEqualTo(10));
        }

        [Test]
        public void EnemyProjectileSimulation_O1FreeListAndCarriageCorePlayerPriority()
        {
            var bus = new EventBus();
            var sim = new EnemyProjectileSimulation(capacity: 4);
            var player = PlayerClassFactory.CreatePlayer(1, CharacterClassType.Warrior, Vector2D.Zero, bus);
            var core = new ArcaneCoreEntity(new Vector2D(10f, 0f), 2500f, 0f, 5f, bus);
            var carriage = new DimensionalCarriageEntity(new Vector2D(20f, 0f), 3000f, 10f, 45f, bus);

            // Hit player
            int s1 = sim.Spawn(new Vector2D(0.1f, 0f), Vector2D.Left, 1f, 25f, 3f, 0.5f, EnemyProjectileKind.Bone);
            Assert.That(s1, Is.GreaterThanOrEqualTo(0));
            sim.Update(0.1f, player, core, carriage);
            Assert.That(sim.ActiveCount, Is.EqualTo(0));
            Assert.That(player.CurrentHealth, Is.LessThan(player.Stats.MaxHealth));

            // Hit core
            sim.Spawn(new Vector2D(10.1f, 0f), Vector2D.Left, 1f, 50f, 3f, 0.5f, EnemyProjectileKind.MortarShell);
            sim.Update(0.1f, player, core, carriage);
            Assert.That(core.CurrentHealth, Is.LessThan(2500f));

            // Hit carriage
            sim.Spawn(new Vector2D(20.1f, 0f), Vector2D.Left, 1f, 60f, 3f, 0.5f, EnemyProjectileKind.SoulOrb);
            sim.Update(0.1f, player, core, carriage);
            Assert.That(carriage.CurrentHealth, Is.LessThan(3000f));
        }

        [Test]
        public void BossCombatResolver_SiegeLaserBodyblockLeapHazardAndDoomLaser()
        {
            var bus = new EventBus();
            var player = PlayerClassFactory.CreatePlayer(1, CharacterClassType.Warrior, new Vector2D(5f, 0f), bus);
            var core = new ArcaneCoreEntity(Vector2D.Zero, 2500f, 0f, 5f, bus);

            // Player stands directly between boss (10,0) and core (0,0) -> bodyblock reduces core damage 150 -> 40
            bool blocked = BossCombatResolver.ResolveBalthazarSiegeLaser(new Vector2D(10f, 0f), Vector2D.Zero, player, core, bus);
            Assert.That(blocked, Is.True);
            Assert.That(core.CurrentHealth, Is.EqualTo(2460f).Within(0.1f));
            Assert.That(player.CurrentHealth, Is.LessThan(player.Stats.MaxHealth));

            // Leap shockwave (advance past core 0.15s i-frame)
            core.Update(0.2f);
            float coreHpBefore = core.CurrentHealth;
            BossCombatResolver.ResolveBalthazarLeapShockwave(new Vector2D(1f, 0f), 4.0f, player, core);
            Assert.That(core.CurrentHealth, Is.LessThan(coreHpBefore));

            // Hazard zone tick
            var player2 = PlayerClassFactory.CreatePlayer(2, CharacterClassType.Wizard, new Vector2D(2f, 2f), bus);
            Assert.That(BossCombatResolver.ResolveBossHazardTick(new Vector2D(2f, 2f), 2.0f, 40f, 0.25f, player2), Is.True);
            Assert.That(player2.CurrentHealth, Is.LessThan(player2.Stats.MaxHealth));

            // Doom laser beam tick
            var player3 = PlayerClassFactory.CreatePlayer(3, CharacterClassType.Wizard, new Vector2D(4f, 0.1f), bus);
            var dirs = new List<Vector2D> { Vector2D.Right };
            Assert.That(BossCombatResolver.ResolveBossLaserBeamsTick(Vector2D.Zero, dirs, 12f, 1.0f, 50f, 0.2f, player3), Is.True);
            Assert.That(player3.CurrentHealth, Is.LessThan(player3.Stats.MaxHealth));
        }

        [Test]
        public void SideScrollCombatResolver_VoidCoreCrystalAndHyperSpeedRoadkill()
        {
            var grid = new SpatialGrid2D<MonsterEntity>(2f);
            var boss = SpawnMonster(grid, 99, new Vector2D(10f, 0f), 1000f, MonsterType.Boss);
            Assert.That(SideScrollCombatResolver.ResolveVoidCoreProximityDamage(new Vector2D(10f, 0f), new Vector2D(8f, 0f), boss, 0.5f), Is.True);
            Assert.That(boss.CurrentHealth, Is.EqualTo(825f).Within(0.1f));

            var mob = SpawnMonster(grid, 100, new Vector2D(2f, 0f), 500f);
            int crystalHits = SideScrollCombatResolver.ResolveUnstableCrystalDetonation(Vector2D.Zero, 6.0f, 150f, grid);
            Assert.That(crystalHits, Is.EqualTo(1));
            Assert.That(mob.CurrentHealth, Is.EqualTo(350f).Within(0.1f));

            int roadkillHits = SideScrollCombatResolver.ResolveHyperSpeedRoadkill(new Vector2D(1f, 0f), 2.5f, 100f, grid);
            Assert.That(roadkillHits, Is.EqualTo(1));
            Assert.That(mob.CurrentHealth, Is.EqualTo(250f).Within(0.1f));

            var boosted = SideScrollCombatResolver.CreateHyperSpeedStats(CharacterStats.Default, 5.0f, 1.7f);
            Assert.That(boosted.MoveSpeed, Is.EqualTo(8.5f).Within(0.01f));
            var restored = SideScrollCombatResolver.RestoreBaseSpeedStats(boosted, 5.0f);
            Assert.That(restored.MoveSpeed, Is.EqualTo(5.0f).Within(0.01f));
        }

        [Test]
        public void EnemyProjectileSimulation_CapacityFull_ReturnsNegativeOneAndClearAllResets()
        {
            var sim = new EnemyProjectileSimulation(capacity: 2);
            int a = sim.Spawn(Vector2D.Zero, Vector2D.Right, 5f, 10f, 3f, 0.25f, EnemyProjectileKind.Bone);
            int b = sim.Spawn(Vector2D.Zero, Vector2D.Left, 5f, 10f, 3f, 0.25f, EnemyProjectileKind.Bone);
            int overflow = sim.Spawn(Vector2D.Zero, Vector2D.Up, 5f, 10f, 3f, 0.25f, EnemyProjectileKind.Bone);

            Assert.That(a, Is.GreaterThanOrEqualTo(0));
            Assert.That(b, Is.GreaterThanOrEqualTo(0));
            Assert.That(overflow, Is.EqualTo(-1));
            Assert.That(sim.ActiveCount, Is.EqualTo(2));

            int despawnCallbacks = 0;
            sim.OnSlotDespawned += _ => despawnCallbacks++;
            sim.ClearAll();

            Assert.That(sim.ActiveCount, Is.EqualTo(0));
            Assert.That(despawnCallbacks, Is.EqualTo(2));
            Assert.That(sim.Spawn(Vector2D.Zero, Vector2D.Right, 5f, 10f, 3f, 0.25f, EnemyProjectileKind.BossFlame), Is.GreaterThanOrEqualTo(0));
        }

        [Test]
        public void BossCombatResolver_SiegeLaserWithoutBodyblock_DealsFull150CoreDamage()
        {
            var bus = new EventBus();
            var player = PlayerClassFactory.CreatePlayer(1, CharacterClassType.Warrior, new Vector2D(0f, 8f), bus);
            var core = new ArcaneCoreEntity(Vector2D.Zero, 2500f, 0f, 5f, bus);

            bool blocked = BossCombatResolver.ResolveBalthazarSiegeLaser(new Vector2D(10f, 0f), Vector2D.Zero, player, core, bus);

            Assert.That(blocked, Is.False);
            Assert.That(core.CurrentHealth, Is.EqualTo(2350f).Within(0.1f));
            Assert.That(player.CurrentHealth, Is.EqualTo(player.Stats.MaxHealth));
        }
    }
}
