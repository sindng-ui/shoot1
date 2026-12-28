using System.Collections.Generic;
using NUnit.Framework;
using HappyShoot.Domain.Combat;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.Forge;
using HappyShoot.Domain.LevelDesign;
using HappyShoot.Domain.Skills;
using HappyShoot.Domain.Skills.Effects;
using HappyShoot.Domain.Skills.Targeters;
using HappyShoot.Domain.Skills.Triggers;
using HappyShoot.Domain.Spatial;

namespace HappyShoot.Domain.Tests
{
    [TestFixture]
    public sealed class CooldownHasteAndFeverPacingTests
    {
        private sealed class CountingEffect : ISkillEffect
        {
            public int Casts { get; private set; }
            public void ApplyEffect(SkillContext context, IList<Vector2D> targetPositions) => Casts++;
        }

        [Test]
        public void CooldownHastePolicy_ScalesCastRateLinearly_AndEnforcesHardCapsAndFloors()
        {
            // Ability Haste formula: H / (100 + H) -> linear cast rate (1 + H/100)
            Assert.That(CooldownHastePolicy.ToEffectiveCdr(0f), Is.EqualTo(0f).Within(1e-4f));
            Assert.That(CooldownHastePolicy.ToEffectiveCdr(0.50f), Is.EqualTo(1f / 3f).Within(1e-4f));
            Assert.That(CooldownHastePolicy.ToEffectiveCdr(1.00f), Is.EqualTo(0.50f).Within(1e-4f));

            Assert.That(CooldownHastePolicy.ToCastRateMultiplier(CooldownHastePolicy.ToEffectiveCdr(0f)), Is.EqualTo(1.00f).Within(1e-3f));
            Assert.That(CooldownHastePolicy.ToCastRateMultiplier(CooldownHastePolicy.ToEffectiveCdr(0.50f)), Is.EqualTo(1.50f).Within(1e-3f));
            Assert.That(CooldownHastePolicy.ToCastRateMultiplier(CooldownHastePolicy.ToEffectiveCdr(1.00f)), Is.EqualTo(2.00f).Within(1e-3f));

            // Extreme haste (500 Haste) must hard-cap at 62% effective CDR
            Assert.That(CooldownHastePolicy.ToEffectiveCdr(5.00f), Is.EqualTo(CooldownHastePolicy.MaxEffectiveCdr).Within(1e-4f));

            // Combined with Swiftness Rune (0.65x), scale cannot drop below 0.35f (max 2.86x speed)
            float combined = CooldownHastePolicy.ComputeCooldownScale(CooldownHastePolicy.MaxEffectiveCdr, 0.65f);
            Assert.That(combined, Is.EqualTo(CooldownHastePolicy.MinEffectiveCooldownScale).Within(1e-4f));

            // Standard active skill (0.50s base) cannot drop below 0.22s absolute floor
            float shortSkillScale = CooldownHastePolicy.ComputeEffectiveScaleForBaseCooldown(0.50f, CooldownHastePolicy.MaxEffectiveCdr, 0.50f);
            Assert.That(0.50f * shortSkillScale, Is.EqualTo(CooldownHastePolicy.MinAbsoluteCooldownSeconds).Within(1e-4f));

            // Orbital skill (0.20s base <= 0.22s) preserves its native base cooldown behavior without being inflated
            float orbitalScale = CooldownHastePolicy.ComputeEffectiveScaleForBaseCooldown(0.20f, 0f, 1f);
            Assert.That(orbitalScale, Is.EqualTo(1.0f).Within(1e-4f));
        }

        [Test]
        public void CompositeSkill_WithMaxStackedHasteAndRune_NeverExceeds286xCastSpeed()
        {
            var grid = new SpatialGrid2D<MonsterEntity>(4f);
            var stats = new CharacterStats(100f, 0f, 5f, 1f, 0f, 0f, 1.5f, cooldownReduction: 1.0f, 1f, 1f, 0, 2f);
            var player = new PlayerEntity(1, stats, Vector2D.Zero);
            player.SetFeverBuff(10f, 0.30f, 0.25f, 0.12f);
            player.SetOverdriveFrenzy(8f, 1.0f, 0.35f, 1);

            var effect = new CountingEffect();
            var skill = new CompositeSkill("meteor_test", "Meteor Test", new CooldownTrigger(1.50f), new SelfTargeter(), effect, range: 5f)
            {
                Rune = new RuneModifiers { RuneId = "swift_test", RuneLevel = 10, CooldownMultiplier = 0.65f }
            };
            player.AddSkill(skill);

            // Simulate 5.25 seconds at 0.05s steps. Min effective cooldown = 1.50 * 0.35 = 0.525s -> <= 11 casts (1 initial + 10)
            for (int i = 0; i < 105; i++)
            {
                player.Update(0.05f, grid);
            }

            Assert.That(effect.Casts, Is.InRange(9, 12), $"Expected bounded casts (9..12), got {effect.Casts}");
        }

        [Test]
        public void CompanionEntity_UsesAbilityHasteDiminishingReturns()
        {
            var stats = new CharacterStats(100f, 0f, 5f, 1f, 0f, 0f, 1.5f, cooldownReduction: 1.0f, 1f, 1f, 0, 2f);
            var owner = new PlayerEntity(1, stats, Vector2D.Zero);
            var companion = new CompanionEntity(CompanionType.Warrior, owner, Vector2D.Zero);

            float effCdr = companion.GetEffectiveCooldownReduction();
            Assert.That(effCdr, Is.EqualTo(CooldownHastePolicy.ToEffectiveCdr(1.0f * companion.PassiveScale)).Within(1e-4f));
            Assert.That(companion.CalculateEffectiveCooldown(1.0f), Is.GreaterThanOrEqualTo(0.35f));
        }

        [Test]
        public void FeverGaugeSystem_EnforcesPreciousCadence_Cooldown_ProgressiveScaling_AndAwakeningShockwave()
        {
            var bus = new EventBus();
            var grid = new SpatialGrid2D<MonsterEntity>(4f);
            var spawner = new MonsterSpawner(grid, bus);
            var player = new PlayerEntity(1, CharacterStats.Default, Vector2D.Zero, bus);

            var nearMob = spawner.SpawnMonster("Near", 300f, 2f, 5f, 1, 1, new Vector2D(3.0f, 0f), MonsterType.Slime);
            var farMob = spawner.SpawnMonster("Far", 300f, 2f, 5f, 1, 1, new Vector2D(12.0f, 0f), MonsterType.Slime);

            var fever = new FeverGaugeSystem(bus) { ActiveMonsterGrid = grid };

            // 50 normal kills must NOT trigger Fever (50 * 0.85 = 42.5 < 100)
            for (int i = 0; i < 50; i++) fever.RegisterKill(isBoss: false, isElite: false, player);
            Assert.That(fever.IsFeverActive, Is.False);
            Assert.That(fever.Charge, Is.EqualTo(42.5f).Within(0.05f));

            // Next 68 normal kills reach 100.3 -> triggers 1st Fever + Awakening Shockwave
            for (int i = 0; i < 68; i++) fever.RegisterKill(isBoss: false, isElite: false, player);
            Assert.That(fever.IsFeverActive, Is.True);
            Assert.That(fever.FeverTriggerCount, Is.EqualTo(1));

            // Bonus #1: Awakening Shockwave knocks back & damages nearby monster within 5.5m, ignores far monster at 12m
            Assert.That(fever.LastShockwaveAffectedCount, Is.EqualTo(1));
            Assert.That(nearMob.KnockbackVelocity.SqrMagnitude, Is.GreaterThan(1.0f));
            Assert.That(nearMob.CurrentHealth, Is.LessThan(300f));
            Assert.That(farMob.KnockbackVelocity.SqrMagnitude, Is.EqualTo(0f));
            Assert.That(farMob.CurrentHealth, Is.EqualTo(300f));

            // Expire Fever -> enters 18s cooldown, blocks both kills and bonus charge
            fever.Update(10.5f, player);
            Assert.That(fever.IsFeverActive, Is.False);
            Assert.That(fever.IsOnCooldown, Is.True);
            Assert.That(fever.CooldownRemaining, Is.EqualTo(FeverGaugeSystem.PostFeverCooldownSeconds).Within(0.01f));

            fever.AddBonusCharge(50f, player);
            Assert.That(fever.Charge, Is.EqualTo(0f));

            // Progressive threshold scales: 100 -> 125 -> 150 ... capped at 250
            Assert.That(fever.RequiredCharge, Is.EqualTo(125f).Within(0.01f));
            for (int t = 0; t < 8; t++)
            {
                fever.TriggerFever(player);
            }
            Assert.That(fever.RequiredCharge, Is.EqualTo(250f).Within(0.01f));
        }
    }
}
