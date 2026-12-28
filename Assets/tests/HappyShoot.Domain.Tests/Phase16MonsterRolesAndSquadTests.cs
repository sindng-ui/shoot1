using System;
using System.Collections.Generic;
using NUnit.Framework;
using HappyShoot.Domain.Combat;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.LevelDesign;
using HappyShoot.Domain.Spatial;
using HappyShoot.Domain.Waves;

namespace HappyShoot.Domain.Tests
{
    [TestFixture]
    public sealed class Phase16MonsterRolesAndSquadTests
    {
        [Test]
        public void MonsterArchetypeCatalog_CoversAll29SpeciesAcross8Roles_AndEnablesAbyssalShieldAndWyvern3Shot()
        {
            var seenRoles = new HashSet<MonsterTacticalRole>();
            for (int i = 0; i < MonsterArchetypeCatalog.ArchetypeCount; i++)
            {
                ref readonly var spec = ref MonsterArchetypeCatalog.Get((MonsterType)i);
                seenRoles.Add(spec.TacticalRole);
            }

            Assert.That(seenRoles.Count, Is.EqualTo(8), "All 8 tactical roles must be represented across 29 species.");
            Assert.That(MonsterArchetypeCatalog.Get(MonsterType.AbyssalKnight).SpecialBehavior, Is.EqualTo(MonsterSpecialBehaviorKind.AbyssalGuard));
            var abyssal = new MonsterEntity();
            abyssal.InitializeFromDefinition(999, MonsterArchetypeCatalog.GetBaseDefinition(MonsterType.AbyssalKnight), Vector2D.Zero);
            Assert.That(abyssal.IsFrontalGuard(new Vector2D(3f, 0f)), Is.True);
            abyssal.ApplyGuardBreak(4f);
            Assert.That(abyssal.IsFrontalGuard(new Vector2D(3f, 0f)), Is.False);
            Assert.That(MonsterArchetypeCatalog.Get(MonsterType.CinderWyvern).RangedProfile.BurstCount, Is.EqualTo(3));
            Assert.That(MonsterArchetypeCatalog.Get(MonsterType.FireImp).SpecialBehavior, Is.EqualTo(MonsterSpecialBehaviorKind.ChargerDash));
            Assert.That(MonsterArchetypeCatalog.Get(MonsterType.Reaper).SpecialBehavior, Is.EqualTo(MonsterSpecialBehaviorKind.ChargerDash));
            Assert.That(MonsterArchetypeCatalog.Get(MonsterType.VoidStalker).SpecialBehavior, Is.EqualTo(MonsterSpecialBehaviorKind.PhaseBlink));
            Assert.That(MonsterArchetypeCatalog.Get(MonsterType.RiftWeaver).SpecialBehavior, Is.EqualTo(MonsterSpecialBehaviorKind.EvasiveBlink));
            Assert.That(MonsterArchetypeCatalog.Get(MonsterType.ToxicSpider).SpecialBehavior, Is.EqualTo(MonsterSpecialBehaviorKind.PoisonTrailDenier));
            Assert.That(MonsterArchetypeCatalog.Get(MonsterType.MagmaSlime).SpecialBehavior, Is.EqualTo(MonsterSpecialBehaviorKind.MagmaEmberDeath));
            Assert.That(MonsterArchetypeCatalog.Get(MonsterType.ObsidianGolem).SpecialBehavior, Is.EqualTo(MonsterSpecialBehaviorKind.ObsidianShardBurst));
            Assert.That(MonsterArchetypeCatalog.Get(MonsterType.Necromancer).SpecialBehavior, Is.EqualTo(MonsterSpecialBehaviorKind.NecroSummoner));
        }

        [Test]
        public void ChargerDash_EntersWindupThenLunges_AndFreezeInterruptAwardsBonusAFeverCharge()
        {
            var bus = new EventBus();
            var grid = new SpatialGrid2D<MonsterEntity>(4f);
            var spawner = new MonsterSpawner(grid, bus, 16);
            var player = PlayerClassFactory.CreatePlayer(1, CharacterClassType.Wizard, Vector2D.Zero, bus);
            var fever = new FeverGaugeSystem(bus);

            int interruptedCount = 0;
            bus.Subscribe<MonsterActionInterruptedEvent>(e =>
            {
                interruptedCount++;
                fever.AddBonusCharge(e.FeverBonusCharge, player);
            });

            var reaper = spawner.SpawnByDefinition(MonsterArchetypeCatalog.GetBaseDefinition(MonsterType.Reaper), new Vector2D(7.5f, 0f));

            // Advance past initial 0.65s tactical cooldown -> enters 0.45s dash windup
            bool enteredWindupOrDash = false;
            for (int i = 0; i < 15; i++)
            {
                spawner.Update(player, 0.1f);
                if (reaper.IsChargeWindupActive || reaper.IsChargingDash) { enteredWindupOrDash = true; break; }
            }
            Assert.That(enteredWindupOrDash, Is.True);

            // Spawn fresh Reaper to test Interrupt Bonus A directly during windup
            var reaper2 = spawner.SpawnByDefinition(MonsterArchetypeCatalog.GetBaseDefinition(MonsterType.Reaper), new Vector2D(7.5f, 0f));
            for (int i = 0; i < 12; i++)
            {
                spawner.Update(player, 0.1f);
                if (reaper2.IsChargeWindupActive) break;
            }
            Assert.That(reaper2.IsChargeWindupActive, Is.True);

            reaper2.ApplyFreeze(1.2f);
            Assert.That(reaper2.IsChargeWindupActive, Is.False);
            Assert.That(interruptedCount, Is.EqualTo(1));
            Assert.That(fever.Charge, Is.EqualTo(MonsterEntity.InterruptFeverBonusCharge).Within(0.01f));
        }

        [Test]
        public void TacticalBehaviors_VoidStalkerBlink_RiftWeaverEvade_NecroSummonCap_AndDeathGimmicksWork()
        {
            var bus = new EventBus();
            var grid = new SpatialGrid2D<MonsterEntity>(4f);
            var spawner = new MonsterSpawner(grid, bus, 32);
            var player = PlayerClassFactory.CreatePlayer(1, CharacterClassType.Wizard, Vector2D.Zero, bus);

            int blinkEvents = 0;
            float stalkerBlinkLandingDist = 0f;
            int shardBurstCount = 0;
            bus.Subscribe<MonsterBlinkEvent>(e =>
            {
                blinkEvents++;
                if (e.MonsterType == MonsterType.VoidStalker) stalkerBlinkLandingDist = e.ToPosition.Magnitude;
            });
            bus.Subscribe<MonsterDeathShardBurstEvent>(e => shardBurstCount += e.ShardCount);

            // 1. VoidStalker flank blink & RiftWeaver evasive back-blink
            var stalker = spawner.SpawnByDefinition(MonsterArchetypeCatalog.GetBaseDefinition(MonsterType.VoidStalker), new Vector2D(8.5f, 0f));
            var weaver = spawner.SpawnByDefinition(MonsterArchetypeCatalog.GetBaseDefinition(MonsterType.RiftWeaver), new Vector2D(2.0f, 0f));
            float weaverDistBefore = weaver.Position.Magnitude;

            for (int i = 0; i < 15; i++) spawner.Update(player, 0.1f);
            Assert.That(blinkEvents, Is.GreaterThanOrEqualTo(2));
            Assert.That(weaver.Position.Magnitude, Is.GreaterThan(weaverDistBefore));
            Assert.That(stalkerBlinkLandingDist, Is.GreaterThanOrEqualTo(2.0f));

            // 2. Necromancer summons up to 4 Skeleton minions (2 per cast, capped at 4)
            var necro = spawner.SpawnByDefinition(MonsterArchetypeCatalog.GetBaseDefinition(MonsterType.Necromancer), new Vector2D(7.0f, 0f));
            for (int i = 0; i < 150; i++) spawner.Update(player, 0.1f);
            Assert.That(necro.ActiveSummonedCount, Is.EqualTo(MonsterEntity.MaxMinionsPerNecromancer));

            // 3. Death gimmicks: MagmaSlime -> MagmaEmber, ToxicSpider -> PoisonPuddle, ObsidianGolem -> 4-way shard burst
            spawner.HazardZones.ClearAll();
            var magma = spawner.SpawnByDefinition(MonsterArchetypeCatalog.GetBaseDefinition(MonsterType.MagmaSlime), new Vector2D(10f, 0f));
            var spider = spawner.SpawnByDefinition(MonsterArchetypeCatalog.GetBaseDefinition(MonsterType.ToxicSpider), new Vector2D(11f, 0f));
            var obsidian = spawner.SpawnByDefinition(MonsterArchetypeCatalog.GetBaseDefinition(MonsterType.ObsidianGolem), new Vector2D(12f, 0f));

            magma.TakeDamage(99999f);
            spider.TakeDamage(99999f);
            obsidian.TakeDamage(99999f);
            spawner.Update(player, 0.05f);

            Assert.That(spawner.HazardZones.ActiveCount, Is.GreaterThanOrEqualTo(2));
            Assert.That(shardBurstCount, Is.EqualTo(4));
        }

        [Test]
        public void MonsterHazardZoneSimulation_CapsAt24Zones_AppliesDotRespectingInvincibility_AndZeroGcHotPath()
        {
            var sim = new MonsterHazardZoneSimulation();
            var player = PlayerClassFactory.CreatePlayer(1, CharacterClassType.Warrior, Vector2D.Zero);

            for (int i = 0; i < 32; i++)
            {
                sim.SpawnZone(MonsterHazardKind.PoisonPuddle, new Vector2D(i * 0.1f, 0f), 1.5f, 3.0f, 8.0f);
            }
            Assert.That(sim.ActiveCount, Is.EqualTo(MonsterHazardZoneSimulation.MaxZones));

            float hpBefore = player.CurrentHealth;
            sim.Tick(0.25f, player);
            Assert.That(player.CurrentHealth, Is.LessThan(hpBefore));

            // GodMode protects player cleanly
            player.IsGodMode = true;
            float hpGod = player.CurrentHealth;
            sim.Tick(0.6f, player);
            Assert.That(player.CurrentHealth, Is.EqualTo(hpGod));

            // 0-GC hot-path assertion
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 60; i++) sim.Tick(0.016f, player);
            long allocated = GC.GetAllocatedBytesForCurrentThread() - before;
            Assert.That(allocated, Is.EqualTo(0L));
        }

        [Test]
        public void EliteAffixes6_AegisShieldAbsorbsShreds2xOnOverloadRegens_AndDualAffixFoundationWorks()
        {
            var bus = new EventBus();
            var grid = new SpatialGrid2D<MonsterEntity>(4f);
            var spawner = new MonsterSpawner(grid, bus, 8);

            var elite = spawner.SpawnByDefinition(MonsterArchetypeCatalog.GetBaseDefinition(MonsterType.Golem), new Vector2D(4f, 0f));
            elite.ApplyEliteAffix(EliteAffixType.Aegis);

            Assert.That(elite.HasAffix(EliteAffixType.Aegis), Is.True);
            Assert.That(elite.MaxAegisShield, Is.EqualTo(elite.MaxHealth * MonsterEntity.AegisShieldMaxHpRatio).Within(0.5f));
            float hpBefore = elite.CurrentHealth;
            float shieldBefore = elite.CurrentAegisShield;

            // Overload shreds Aegis shield at 2.0x effectiveness
            elite.TakeDamage(50f, false, DamageType.ReactionOverload, Vector2D.Zero);
            Assert.That(elite.CurrentAegisShield, Is.EqualTo(shieldBefore - 100f).Within(0.5f));
            Assert.That(elite.CurrentHealth, Is.EqualTo(hpBefore).Within(0.01f));

            // After 5.0s regen delay without damage, Aegis regenerates smoothly
            float afterHitShield = elite.CurrentAegisShield;
            for (int i = 0; i < 60; i++) elite.UpdateStatusEffects(0.1f);
            Assert.That(elite.CurrentAegisShield, Is.GreaterThan(afterHitShield));

            // Dual affix foundation: add PhaseBlink as secondary affix
            elite.ApplySecondaryEliteAffix(EliteAffixType.PhaseBlink);
            Assert.That(elite.HasAffix(EliteAffixType.Aegis), Is.True);
            Assert.That(elite.HasAffix(EliteAffixType.PhaseBlink), Is.True);
        }

        [Test]
        public void SquadFormationDirector_BuildsAll4Formations_TriggersBonusBCaptainBreak_AndZeroGcHotPath()
        {
            var bus = new EventBus();
            var grid = new SpatialGrid2D<MonsterEntity>(4f);
            var spawner = new MonsterSpawner(grid, bus, 64);
            var player = PlayerClassFactory.CreatePlayer(1, CharacterClassType.Ranger, Vector2D.Zero, bus);
            var director = new SquadFormationDirector(eventBus: bus);

            // Suppressed during BossShowdown
            int suppressed = director.TryAdvanceAndBuildSquad(30f, 40f, GameAct.Act1, Vector2D.Zero, Vector2D.Right, isBossActive: true, 1f, out _, out _);
            Assert.That(suppressed, Is.EqualTo(0));

            // Verify all 4 formations across Act 1, Act 3, Act 4
            Assert.That(director.BuildFormationImmediate(SquadFormationKind.EncirclementRing, GameAct.Act1, 45f, Vector2D.Zero, Vector2D.Right, out _), Is.EqualTo(16));
            Assert.That(director.BuildFormationImmediate(SquadFormationKind.PhalanxEscort, GameAct.Act3, 50f, Vector2D.Zero, Vector2D.Right, out int escortId), Is.EqualTo(4));
            Assert.That(director.BuildFormationImmediate(SquadFormationKind.CrossCharge, GameAct.Act4, 60f, Vector2D.Zero, Vector2D.Right, out _), Is.EqualTo(4));
            Assert.That(director.BuildFormationImmediate(SquadFormationKind.SiegeWave, GameAct.Act4, 75f, Vector2D.Zero, Vector2D.Right, out _), Is.EqualTo(5));

            // Bonus B: Killing Squad Captain weakens surviving squadmates for 1.5s (+15% Vulnerability)
            int captainBreakEvents = 0;
            bus.Subscribe<SquadCaptainBrokenEvent>(e => { if (e.WeakenedMembersCount >= 3) captainBreakEvents++; });

            int count = director.BuildFormationImmediate(SquadFormationKind.PhalanxEscort, GameAct.Act1, 100f, Vector2D.Zero, Vector2D.Right, out int squadId);
            MonsterEntity captain = null;
            var mates = new List<MonsterEntity>();
            for (int i = 0; i < count; i++)
            {
                var req = director.GetPlannedMember(i);
                var m = spawner.SpawnByDefinition(MonsterArchetypeCatalog.GetBaseDefinition(req.Type), req.Position);
                m.AssignSquadRole(squadId, req.IsCaptain);
                if (req.IsCaptain) captain = m;
                else mates.Add(m);
            }

            Assert.That(captain, Is.Not.Null);
            captain.TakeDamage(99999f);
            spawner.Update(player, 0.05f);

            Assert.That(captainBreakEvents, Is.EqualTo(1));
            for (int i = 0; i < mates.Count; i++)
            {
                Assert.That(mates[i].VulnerabilityTimer, Is.GreaterThan(1.0f));
                Assert.That(mates[i].VulnerabilityAmplify, Is.EqualTo(0.15f).Within(0.001f));
            }

            // 0-GC hot-path check on TryAdvanceAndBuildSquad ticking
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 60; i++)
            {
                director.TryAdvanceAndBuildSquad(0.016f, 60f, GameAct.Act1, Vector2D.Zero, Vector2D.Right, isBossActive: false, 1f, out _, out _);
            }
            long allocated = GC.GetAllocatedBytesForCurrentThread() - before;
            Assert.That(allocated, Is.EqualTo(0L));
        }
    }
}
