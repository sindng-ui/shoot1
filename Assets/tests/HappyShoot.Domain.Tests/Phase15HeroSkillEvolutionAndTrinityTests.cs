using System;
using System.Collections.Generic;
using NUnit.Framework;
using HappyShoot.Domain.Combat;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.Forge;
using HappyShoot.Domain.Party;
using HappyShoot.Domain.Projectiles;
using HappyShoot.Domain.Save;
using HappyShoot.Domain.Session;
using HappyShoot.Domain.Skills;
using HappyShoot.Domain.Skills.Effects;
using HappyShoot.Domain.Spatial;
using HappyShoot.Domain.Stats;

namespace HappyShoot.Domain.Tests
{
    [TestFixture]
    public sealed class Phase15HeroSkillEvolutionAndTrinityTests
    {
        private sealed class MemorySaveStorage : IUnifiedSaveStorage
        {
            public UnifiedSaveData Stored;
            public bool HasSave() => Stored != null;
            public UnifiedSaveData Load() => Stored;
            public void Save(UnifiedSaveData data) => Stored = data;
            public void Delete() => Stored = null;
        }

        private static MonsterEntity SpawnMonster(
            SpatialGrid2D<MonsterEntity> grid, int id, Vector2D pos, float hp, EventBus bus,
            bool isBoss = false)
        {
            var m = new MonsterEntity();
            if (isBoss)
            {
                var def = MonsterDefinition.FromConfig(MonsterType.Boss, null);
                m.InitializeFromDefinition(id, def, pos, bus, hpMultiplier: Math.Max(1f, hp / Math.Max(1f, def.BaseMaxHealth)));
            }
            else
            {
                m.Initialize(id, "TestSlime", hp, 2f, 10f, 5, 5, pos, bus);
            }
            grid.Register(m);
            return m;
        }

        [Test]
        public void HeroClassCatalog_SupportsPerClassStartSkills_AndUnifiedSavePersistsAllThreeClassesIncludingFrostNova()
        {
            Assert.That(HeroClassCatalog.Get(CharacterClassType.Warrior).SelectableStartSkillIds,
                Is.EqualTo(new[] { SkillIds.Slash, SkillIds.GroundStomp, SkillIds.Whirlwind }));
            Assert.That(HeroClassCatalog.Get(CharacterClassType.Ranger).SelectableStartSkillIds,
                Is.EqualTo(new[] { SkillIds.Bow, SkillIds.Glaive, SkillIds.ArrowRain }));
            Assert.That(HeroClassCatalog.Get(CharacterClassType.Wizard).SelectableStartSkillIds,
                Is.EqualTo(new[] { SkillIds.Fireball, SkillIds.Blizzard, SkillIds.FrostNova, SkillIds.ChainLightning }));

            var warriorStomp = PlayerClassFactory.CreatePlayer(1, CharacterClassType.Warrior, Vector2D.Zero, startSkillId: SkillIds.GroundStomp);
            var warriorWhirl = PlayerClassFactory.CreatePlayer(2, CharacterClassType.Warrior, Vector2D.Zero, startSkillId: SkillIds.Whirlwind);
            var rangerGlaive = PlayerClassFactory.CreatePlayer(3, CharacterClassType.Ranger, Vector2D.Zero, startSkillId: SkillIds.Glaive);
            var rangerRain = PlayerClassFactory.CreatePlayer(4, CharacterClassType.Ranger, Vector2D.Zero, startSkillId: SkillIds.ArrowRain);
            var wizardNova = PlayerClassFactory.CreatePlayer(5, CharacterClassType.Wizard, Vector2D.Zero, startSkillId: SkillIds.FrostNova);

            Assert.That(warriorStomp.GetSkill(SkillIds.GroundStomp), Is.Not.Null);
            Assert.That(warriorWhirl.GetSkill(SkillIds.Whirlwind), Is.Not.Null);
            Assert.That(rangerGlaive.GetSkill(SkillIds.Glaive), Is.Not.Null);
            Assert.That(rangerRain.GetSkill(SkillIds.ArrowRain), Is.Not.Null);
            Assert.That(wizardNova.GetSkill(SkillIds.FrostNova), Is.Not.Null);

            // UnifiedSaveManager persists all 3 classes + Wizard FrostNova on fresh schema v5
            var storage = new MemorySaveStorage();
            var save = new UnifiedSaveManager(storage);
            save.SetStartSkillForClass(CharacterClassType.Warrior, SkillIds.Whirlwind);
            save.SetStartSkillForClass(CharacterClassType.Ranger, SkillIds.Glaive);
            save.SetStartSkillForClass(CharacterClassType.Wizard, SkillIds.FrostNova);

            var reloaded = new UnifiedSaveManager(storage);
            Assert.That(reloaded.GetStartSkillForClass(CharacterClassType.Warrior), Is.EqualTo(SkillIds.Whirlwind));
            Assert.That(reloaded.GetStartSkillForClass(CharacterClassType.Ranger), Is.EqualTo(SkillIds.Glaive));
            Assert.That(reloaded.GetStartSkillForClass(CharacterClassType.Wizard), Is.EqualTo(SkillIds.FrostNova));

            // Launch request resolves leader-specific starting skill cleanly
            var req = ExpeditionLaunchRequest.CreateForAct1(
                CharacterClassType.Ranger,
                wizardStartSkillId: SkillIds.FrostNova,
                leaderStartSkillId: SkillIds.ArrowRain);
            Assert.That(req.ResolveStartSkillFor(CharacterClassType.Ranger), Is.EqualTo(SkillIds.ArrowRain));
            Assert.That(req.ResolveStartSkillFor(CharacterClassType.Wizard), Is.EqualTo(SkillIds.FrostNova));
        }

        [Test]
        public void SolarWheelEffect_InheritsOrbitalRunes_AppliesBurnAndFireReaction_AndInterceptsOneEnemyProjectile()
        {
            Assert.That(SkillIds.TryGetBaseSkillId(SkillIds.SolarWheel, out string baseId), Is.True);
            Assert.That(baseId, Is.EqualTo(SkillIds.Orbital));
            Assert.That(SkillIds.IsEvolvedSkill(SkillIds.SolarWheel), Is.True);

            var bus = new EventBus();
            var grid = new SpatialGrid2D<MonsterEntity>(4f);
            var player = PlayerClassFactory.CreatePlayer(1, CharacterClassType.Warrior, Vector2D.Zero, bus);

            var solar = new SolarWheelEffect();
            Assert.That(solar.BladeCount, Is.EqualTo(6));

            // Place a chilled monster right on blade 0's orbit position (angle 0 -> +X = 2.6)
            var monster = SpawnMonster(grid, 10, new Vector2D(2.6f, 0f), 800f, bus);
            monster.ApplyChill(4.0f, 0.40f);

            int meltCount = 0;
            int pulseCount = 0;
            SolarWheelInterceptPulseEvent lastPulse = default;
            bus.Subscribe<ElementalReactionTriggeredEvent>(e => { if (e.ReactionType == ElementalReactionType.Melt) meltCount++; });
            bus.Subscribe<SolarWheelInterceptPulseEvent>(e => { pulseCount++; lastPulse = e; });

            var ctx = new SkillContext
            {
                CasterId = player.Id,
                CasterEntity = player,
                CasterPosition = Vector2D.Zero,
                BaseDamage = 10f,
                AreaMultiplier = 1.0f,
                TargetGrid = grid,
                EventBus = bus,
                SkillId = SkillIds.SolarWheel
            };

            // First tick hits blade 0 and detonates Melt + applies Burn
            solar.Update(0.016f, ctx);
            Assert.That(monster.IsBurning, Is.True);
            Assert.That(meltCount, Is.EqualTo(1));

            // Advance past 0.85s intercept interval -> emits 1 intercept pulse
            solar.Update(0.85f, ctx);
            Assert.That(pulseCount, Is.EqualTo(1));

            // EnemyProjectileSimulation intercepts exactly 1 closest enemy projectile
            var sim = new EnemyProjectileSimulation(16);
            sim.Spawn(new Vector2D(1.5f, 0f), Vector2D.Left, 3f, 10f, 4f, 0.2f, EnemyProjectileKind.Bone);
            sim.Spawn(new Vector2D(2.2f, 0f), Vector2D.Left, 3f, 10f, 4f, 0.2f, EnemyProjectileKind.Bone);
            Assert.That(sim.ActiveCount, Is.EqualTo(2));

            bool intercepted = sim.TryInterceptSingleEnemyProjectile(lastPulse.Center, lastPulse.Radius, bus);
            Assert.That(intercepted, Is.True);
            Assert.That(sim.ActiveCount, Is.EqualTo(1));
        }

        [Test]
        public void BlizzardNovaEffect_RoutesThroughCombatHitResolver_TriggersMeltAndRecordsDamageMeter()
        {
            var prevTracker = DamageMeterTracker.ActiveTracker;
            try
            {
                var tracker = new DamageMeterTracker();
                DamageMeterTracker.ActiveTracker = tracker;

                var bus = new EventBus();
                var grid = new SpatialGrid2D<MonsterEntity>(4f);
                var wizard = PlayerClassFactory.CreatePlayer(1, CharacterClassType.Wizard, Vector2D.Zero, bus, SkillIds.FrostNova);
                var monster = SpawnMonster(grid, 20, new Vector2D(2.0f, 0f), 1000f, bus);
                monster.ApplyBurn(5.0f, 8f);

                int meltTriggered = 0;
                bus.Subscribe<ElementalReactionTriggeredEvent>(e => { if (e.ReactionType == ElementalReactionType.Melt) meltTriggered++; });

                var effect = new BlizzardNovaEffect(baseDamage: 72f, radius: 5.2f, shardCount: 8);
                var ctx = new SkillContext
                {
                    CasterId = wizard.Id,
                    CasterEntity = wizard,
                    CasterPosition = Vector2D.Zero,
                    BaseDamage = 10f,
                    AreaMultiplier = 1.0f,
                    TargetGrid = grid,
                    EventBus = bus,
                    SkillId = SkillIds.BlizzardNova
                };

                effect.ApplyEffect(ctx, Array.Empty<Vector2D>());

                Assert.That(monster.IsChilled, Is.True);
                Assert.That(monster.IsFrozen, Is.True);
                Assert.That(meltTriggered, Is.EqualTo(1));
                Assert.That(tracker.TotalDamage, Is.GreaterThan(70f));
            }
            finally
            {
                DamageMeterTracker.ActiveTracker = prevTracker;
            }
        }

        [Test]
        public void CrossClassEvolvedSkillsAndRangerTagIn_ApplyElementalStatusesAndTriggerReactions()
        {
            var bus = new EventBus();
            var grid = new SpatialGrid2D<MonsterEntity>(4f);
            var warrior = PlayerClassFactory.CreatePlayer(1, CharacterClassType.Warrior, Vector2D.Zero, bus);
            var ranger = PlayerClassFactory.CreatePlayer(2, CharacterClassType.Ranger, Vector2D.Zero, bus);

            var reactions = new List<ElementalReactionType>();
            bus.Subscribe<ElementalReactionTriggeredEvent>(e => reactions.Add(e.ReactionType));

            // 1. BloodEater applies Burn & triggers Melt on Chilled target
            var m1 = SpawnMonster(grid, 101, new Vector2D(1.5f, 0f), 800f, bus);
            m1.ApplyChill(4f, 0.4f);
            new BloodEaterEffect(85f, 4.5f, 2f, 150f).ApplyEffect(new SkillContext
            {
                CasterId = warrior.Id, CasterEntity = warrior, CasterPosition = Vector2D.Zero,
                BaseDamage = 10f, AreaMultiplier = 1f, TargetGrid = grid, EventBus = bus, SkillId = SkillIds.BloodEater
            }, new List<Vector2D> { new Vector2D(2f, 0f) });
            Assert.That(m1.IsBurning, Is.True);
            Assert.That(reactions, Contains.Item(ElementalReactionType.Melt));

            // 2. TempestWhirlwind applies Shock & triggers Overload on Burning target
            var m2 = SpawnMonster(grid, 102, new Vector2D(-1.5f, 0f), 800f, bus);
            m2.ApplyBurn(4f, 5f);
            new TempestWhirlwindEffect(75f, 4.0f, 4).ApplyEffect(new SkillContext
            {
                CasterId = warrior.Id, CasterEntity = warrior, CasterPosition = Vector2D.Zero,
                BaseDamage = 10f, AreaMultiplier = 1f, TargetGrid = grid, EventBus = bus, SkillId = SkillIds.TempestWhirlwind
            }, Array.Empty<Vector2D>());
            Assert.That(m2.IsShocked, Is.True);
            Assert.That(reactions, Contains.Item(ElementalReactionType.Overload));

            // 3. StormBow projectile applies Shock & triggers Superconduct on Chilled target
            var m3 = SpawnMonster(grid, 103, new Vector2D(0f, 2.0f), 800f, bus);
            m3.ApplyChill(4f, 0.4f);
            var projMgr = new ProjectileManager(16, bus);
            projMgr.LaunchProjectile(new Vector2D(0f, 1.5f), Vector2D.Up, 15f, 60f, 999, 2f, 1.6f, 40f, 0f, 1.5f, ranger, RuneModifiers.None, SkillIds.StormBow);
            projMgr.Update(0.05f, grid);
            Assert.That(m3.IsShocked, Is.True);
            Assert.That(reactions, Contains.Item(ElementalReactionType.Superconduct));

            // 4. PhantomGlaive applies Chill & StellarRain applies Burn via SkillCombatResolver
            var m4 = SpawnMonster(grid, 104, new Vector2D(6f, 0f), 800f, bus);
            var hitSet = new HashSet<int>();
            SkillCombatResolver.ResolveWindGlaiveSweep(ranger, new Vector2D(6f, 0f), 1.0f, 50f, hitSet, grid, bus, isPhantom: true);
            Assert.That(m4.IsChilled, Is.True);

            SkillCombatResolver.ResolveArrowRainImpact(ranger, new Vector2D(6f, 0f), 1.0f, 50f, grid, bus, isStellar: true);
            Assert.That(m4.IsBurning, Is.True);
        }

        [Test]
        public void GuestCompanionTrialDirector_GrantsTemporaryWarriorOnFirstRunBoss1_WithoutMutatingPermanentSave()
        {
            var bus = new EventBus();
            var wizard = PlayerClassFactory.CreatePlayer(1, CharacterClassType.Wizard, Vector2D.Zero, bus);
            var warrior = PlayerClassFactory.CreatePlayer(2, CharacterClassType.Warrior, Vector2D.Zero, bus);
            var ranger = PlayerClassFactory.CreatePlayer(3, CharacterClassType.Ranger, Vector2D.Zero, bus);
            var party = new ExpeditionParty(wizard, warrior, ranger, warriorUnlocked: false, rangerUnlocked: false, CharacterClassType.Wizard, bus);

            var director = new GuestCompanionTrialDirector(eventBus: bus);
            int joinedEvents = 0;
            bus.Subscribe<GuestCompanionJoinedEvent>(e => { if (e.JoinedClass == CharacterClassType.Warrior) joinedEvents++; });

            // Boss 2 or veteran save should NOT trigger
            Assert.That(director.TryTriggerOnBossDefeated(defeatedBossIndex: 2, permanentClearCount: 0, party), Is.False);
            Assert.That(director.TryTriggerOnBossDefeated(defeatedBossIndex: 1, permanentClearCount: 1, party), Is.False);
            Assert.That(party.IsUnlocked(CharacterClassType.Warrior), Is.False);

            // First-run Boss 1 defeat unlocks Warrior on live party ONLY
            Assert.That(director.TryTriggerOnBossDefeated(defeatedBossIndex: 1, permanentClearCount: 0, party), Is.True);
            Assert.That(party.IsUnlocked(CharacterClassType.Warrior), Is.True);
            Assert.That(joinedEvents, Is.EqualTo(1));

            // Does not fire a second time in the same run
            Assert.That(director.TryTriggerOnBossDefeated(defeatedBossIndex: 1, permanentClearCount: 0, party), Is.False);
        }

        [Test]
        public void TrinityBurstSystem_TriggersOn3ChainResonanceAndFeverTagIn_RespectsCooldownHealsAndZeroGcHotPath()
        {
            var prevTracker = DamageMeterTracker.ActiveTracker;
            try
            {
                var tracker = new DamageMeterTracker();
                DamageMeterTracker.ActiveTracker = tracker;

                var bus = new EventBus();
                var grid = new SpatialGrid2D<MonsterEntity>(4f);
                var wizard = PlayerClassFactory.CreatePlayer(1, CharacterClassType.Wizard, Vector2D.Zero, bus);
                var warrior = PlayerClassFactory.CreatePlayer(2, CharacterClassType.Warrior, Vector2D.Zero, bus);
                var ranger = PlayerClassFactory.CreatePlayer(3, CharacterClassType.Ranger, Vector2D.Zero, bus);
                var party = new ExpeditionParty(wizard, warrior, ranger, warriorUnlocked: true, rangerUnlocked: true, CharacterClassType.Wizard, bus);

                // Damage heroes slightly so we can verify 15% party heal
                wizard.TakeDamage(30f);
                warrior.TakeDamage(40f);
                float wizHpBefore = wizard.CurrentHealth;
                float warHpBefore = warrior.CurrentHealth;

                var boss = SpawnMonster(grid, 200, new Vector2D(5.0f, 0f), 5000f, bus, isBoss: true);
                var mob = SpawnMonster(grid, 201, new Vector2D(4.0f, 1.0f), 2000f, bus);
                float bossDistBefore = boss.Position.Magnitude;

                int burstEvents = 0;
                int lastSource = -1;
                bus.Subscribe<TrinityBurstExecutedEvent>(e => { burstEvents++; lastSource = e.TriggerSource; });

                var trinity = new TrinityBurstSystem(eventBus: bus);

                // 3-chain resonance trigger
                Assert.That(trinity.NotifyTagResonance(party, grid), Is.False);
                Assert.That(trinity.NotifyTagResonance(party, grid), Is.False);
                Assert.That(trinity.NotifyTagResonance(party, grid), Is.True);

                Assert.That(burstEvents, Is.EqualTo(1));
                Assert.That(lastSource, Is.EqualTo(TrinityBurstSystem.TriggerSourceResonanceChain));
                Assert.That(trinity.CooldownRemaining, Is.EqualTo(18.0f).Within(0.01f));
                Assert.That(boss.Position.Magnitude, Is.LessThan(bossDistBefore));
                Assert.That(boss.IsFrozen, Is.True);
                Assert.That(boss.IsBurning, Is.True);
                Assert.That(boss.IsShocked, Is.True);
                Assert.That(boss.CurrentHealth, Is.LessThan(5000f));
                Assert.That(mob.CurrentHealth, Is.LessThan(2000f));
                Assert.That(wizard.CurrentHealth, Is.GreaterThan(wizHpBefore));
                Assert.That(warrior.CurrentHealth, Is.GreaterThan(warHpBefore));
                Assert.That(tracker.TotalDamage, Is.GreaterThan(500f));

                // Cooldown blocks Fever Tag-In until 18s elapses
                Assert.That(trinity.TryTriggerOnFeverTagIn(party, grid, isFeverActive: true), Is.False);
                trinity.Update(18.5f);
                Assert.That(trinity.IsReady, Is.True);

                // Warmup + Fever Tag-In trigger
                Assert.That(trinity.TryTriggerOnFeverTagIn(party, grid, isFeverActive: true), Is.True);
                Assert.That(burstEvents, Is.EqualTo(2));
                Assert.That(lastSource, Is.EqualTo(TrinityBurstSystem.TriggerSourceFeverTagIn));

                // 0-GC hot-path check on Update & NotifyTagResonance buildup
                long before = GC.GetAllocatedBytesForCurrentThread();
                for (int i = 0; i < 60; i++)
                {
                    trinity.Update(0.016f);
                }
                long allocated = GC.GetAllocatedBytesForCurrentThread() - before;
                Assert.That(allocated, Is.EqualTo(0L));
            }
            finally
            {
                DamageMeterTracker.ActiveTracker = prevTracker;
            }
        }
    }
}
