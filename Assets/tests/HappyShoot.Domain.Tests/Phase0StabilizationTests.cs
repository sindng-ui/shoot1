using System.Collections.Generic;
using NUnit.Framework;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.Skills;
using HappyShoot.Domain.Skills.Effects;
using HappyShoot.Domain.Skills.Targeters;
using HappyShoot.Domain.Skills.Triggers;
using HappyShoot.Domain.Spatial;

namespace HappyShoot.Domain.Tests
{
    [TestFixture]
    public class Phase0StabilizationTests
    {
        private class DummyEffect : ISkillEffect
        {
            public int TriggerCount { get; private set; }
            public void ApplyEffect(SkillContext context, IList<Vector2D> targetPositions) => TriggerCount++;
        }

        [Test]
        public void CompositeSkill_AppliesPlayerCooldownReduction_AndRespectsAbilityHasteCap()
        {
            var grid = new SpatialGrid2D<MonsterEntity>(cellSize: 4f);
            // 0.50 raw haste (50 Haste) -> 50 / 150 = 33.33% effective CDR -> 2.0s cooldown becomes 1.333s
            var stats50 = new CharacterStats(100f, 0f, 5f, 1f, 0f, 0f, 1.5f, cooldownReduction: 0.50f, 1f, 1f, 0, 2f);
            var player = new PlayerEntity(1, stats50, Vector2D.Zero);
            var effect = new DummyEffect();
            var skill = new CompositeSkill("test_cdr", "Test CDR", new CooldownTrigger(2.0f), new SelfTargeter(), effect, range: 5f);
            player.AddSkill(skill);

            // First trigger is immediate at dt > 0, second triggers after ~1.333s (not at 1.25s)
            player.Update(0.01f, grid);
            Assert.That(effect.TriggerCount, Is.EqualTo(1));

            player.Update(1.25f, grid);
            Assert.That(effect.TriggerCount, Is.EqualTo(1));

            player.Update(0.12f, grid);
            Assert.That(effect.TriggerCount, Is.EqualTo(2));

            // Extreme stacked haste (1.00 permanent + 2.00 overdrive = 300 Haste -> 75% uncapped, hard-capped at 62% CDR -> 0.76s cooldown)
            var stats100 = new CharacterStats(100f, 0f, 5f, 1f, 0f, 0f, 1.5f, cooldownReduction: 1.50f, 1f, 1f, 0, 2f);
            var clampedPlayer = new PlayerEntity(2, stats100, Vector2D.Zero);
            clampedPlayer.SetOverdriveFrenzy(duration: 10f, cdrBonus: 2.0f);
            Assert.That(clampedPlayer.EffectiveCooldownReduction, Is.EqualTo(Combat.CooldownHastePolicy.MaxEffectiveCdr).Within(0.001f));

            var effect2 = new DummyEffect();
            clampedPlayer.AddSkill(new CompositeSkill("test_clamp", "Test Clamp", new CooldownTrigger(2.0f), new SelfTargeter(), effect2, range: 5f));

            clampedPlayer.Update(0.01f, grid);
            Assert.That(effect2.TriggerCount, Is.EqualTo(1));
            clampedPlayer.Update(0.70f, grid);
            Assert.That(effect2.TriggerCount, Is.EqualTo(1));
            clampedPlayer.Update(0.10f, grid);
            Assert.That(effect2.TriggerCount, Is.EqualTo(2));
        }

        [Test]
        public void MonsterDefinition_FromConfig_ReturnsPhase3AndPursuitArchetypes_NotSlime()
        {
            var cfg = new MonsterTuningConfigData();

            var wraith = MonsterDefinition.FromConfig(MonsterType.Wraith, cfg);
            var necro = MonsterDefinition.FromConfig(MonsterType.Necromancer, cfg);
            var abom = MonsterDefinition.FromConfig(MonsterType.Abomination, cfg);
            var reaper = MonsterDefinition.FromConfig(MonsterType.Reaper, cfg);
            var gargoyle = MonsterDefinition.FromConfig(MonsterType.PursuitGargoyle, cfg);

            Assert.That(wraith.Type, Is.EqualTo(MonsterType.Wraith));
            Assert.That(necro.Type, Is.EqualTo(MonsterType.Necromancer));
            Assert.That(abom.Type, Is.EqualTo(MonsterType.Abomination));
            Assert.That(reaper.Type, Is.EqualTo(MonsterType.Reaper));
            Assert.That(gargoyle.Type, Is.EqualTo(MonsterType.PursuitGargoyle));
            Assert.That(abom.BaseMaxHealth, Is.GreaterThan(500f));
        }

        [Test]
        public void MonsterEntity_IsBoss_AndSpawnBoss2_AreRecognizedProperly()
        {
            var grid = new SpatialGrid2D<MonsterEntity>(4f);
            var spawner = new MonsterSpawner(grid, new EventBus());

            var b1 = spawner.SpawnBoss(Vector2D.Zero, "Goblin King", 1000f, 2f, 20f, type: MonsterType.Boss);
            var b2 = spawner.SpawnBoss(Vector2D.Zero, "Dragon Fiend", 3500f, 2.5f, 35f, type: MonsterType.Boss2);
            var b3 = spawner.SpawnBoss(Vector2D.Zero, "Arch-Lich", 10000f, 2.8f, 50f, type: MonsterType.Boss3);
            var jug = spawner.SpawnByDefinition(MonsterDefinition.BossDreadJuggernaut, Vector2D.Zero);
            var bal = spawner.SpawnByDefinition(MonsterDefinition.BossBerserkBalthazar, Vector2D.Zero);

            Assert.That(b1.Type, Is.EqualTo(MonsterType.Boss));
            Assert.That(b2.Type, Is.EqualTo(MonsterType.Boss2));
            Assert.That(b3.Type, Is.EqualTo(MonsterType.Boss3));
            Assert.That(b1.IsBoss, Is.True);
            Assert.That(b2.IsBoss, Is.True);
            Assert.That(b3.IsBoss, Is.True);
            Assert.That(jug.IsBoss, Is.True);
            Assert.That(bal.IsBoss, Is.True);
        }

        [Test]
        public void PlayerEntity_HitInvincibility_DashInvincibility_AndAuraBuff_WorkCorrectly()
        {
            var grid = new SpatialGrid2D<MonsterEntity>(4f);
            var player = new PlayerEntity(1, CharacterStats.Default, Vector2D.Zero);
            player.HitInvincibilityDuration = 0.45f;

            // Hit 1 deals damage and activates i-frame
            player.TakeDamage(20f);
            Assert.That(player.CurrentHealth, Is.EqualTo(80f).Within(1e-4f));
            Assert.That(player.IsInvincible, Is.True);

            // Immediate repeat hit is blocked
            player.TakeDamage(20f);
            Assert.That(player.CurrentHealth, Is.EqualTo(80f).Within(1e-4f));

            // After 0.5s, i-frame expires and next hit lands
            player.Update(0.50f, grid);
            Assert.That(player.IsInvincible, Is.False);
            player.TakeDamage(10f);
            Assert.That(player.CurrentHealth, Is.EqualTo(70f).Within(1e-4f));

            // Dash invincibility blocks incoming hit
            player.Update(0.50f, grid);
            player.GrantInvincibility(0.25f);
            Assert.That(player.IsInvincible, Is.True);
            player.TakeDamage(30f);
            Assert.That(player.CurrentHealth, Is.EqualTo(70f).Within(1e-4f));

            // Aura buff boosts move speed cleanly and reverts cleanly
            player.SetAuraBuff(true, attackBonus: 0.20f, moveSpeedBonus: 0.20f);
            Assert.That(player.HasAuraBuff, Is.True);
            player.Move(Vector2D.Right, 1.0f);
            Assert.That(player.Position.X, Is.EqualTo(6.0f).Within(1e-3f));

            player.SetAuraBuff(false);
            Assert.That(player.HasAuraBuff, Is.False);
            player.Move(Vector2D.Right, 1.0f);
            Assert.That(player.Position.X, Is.EqualTo(11.0f).Within(1e-3f));
        }

        [Test]
        public void CompanionEntity_RebindOwner_UpdatesOwnerAndPublishesTacticsEvent()
        {
            var bus = new EventBus();
            var oldOwner = PlayerClassFactory.CreatePlayer(1, CharacterClassType.Warrior, Vector2D.Zero, bus);
            var newOwner = PlayerClassFactory.CreatePlayer(2, CharacterClassType.Wizard, Vector2D.Zero, bus);
            var companion = new CompanionEntity(CompanionType.Warrior, oldOwner, Vector2D.Zero, bus);

            Assert.That(companion.Owner, Is.SameAs(oldOwner));
            companion.RebindOwner(newOwner);
            Assert.That(companion.Owner, Is.SameAs(newOwner));

            CompanionTacticsMode? notifiedMode = null;
            bus.Subscribe<CompanionTacticsChangedEvent>(e => notifiedMode = e.NewMode);
            companion.SetTacticsMode(CompanionTacticsMode.DefendCore);
            Assert.That(notifiedMode, Is.EqualTo(CompanionTacticsMode.DefendCore));
        }

        [Test]
        public void DimensionalCarriageEntity_ZeroOrNegativeDamage_DoesNotDealDamageOrEmitEvent()
        {
            var bus = new EventBus();
            int damagedEvents = 0;
            bus.Subscribe<CarriageDamagedEvent>(_ => damagedEvents++);

            var carriage = new DimensionalCarriageEntity(Vector2D.Zero, maxHealth: 3000f, defenseArmor: 10f, eventBus: bus);
            carriage.TakeDamage(0f);
            carriage.TakeDamage(-25f);

            Assert.That(carriage.CurrentHealth, Is.EqualTo(3000f));
            Assert.That(damagedEvents, Is.EqualTo(0));
        }
    }
}
