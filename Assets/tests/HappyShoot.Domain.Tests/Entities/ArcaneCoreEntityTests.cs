using NUnit.Framework;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.Spatial;

namespace HappyShoot.Domain.Tests.Entities
{
    [TestFixture]
    public class ArcaneCoreEntityTests
    {
        private EventBus _eventBus;
        private ArcaneCoreEntity _core;

        [SetUp]
        public void SetUp()
        {
            _eventBus = new EventBus();
            _core = new ArcaneCoreEntity(
                startPosition: Vector2D.Zero,
                maxHealth: 2500f,
                defenseArmor: 15f,
                auraRadius: 5.0f,
                eventBus: _eventBus
            );
        }

        [Test]
        public void Constructor_InitializesWithDefaultValues()
        {
            Assert.That(_core.Id, Is.EqualTo(ArcaneCoreEntity.CoreEntityId));
            Assert.That(_core.MaxHealth, Is.EqualTo(2500f));
            Assert.That(_core.CurrentHealth, Is.EqualTo(2500f));
            Assert.That(_core.DefenseArmor, Is.EqualTo(15f));
            Assert.That(_core.AuraRadius, Is.EqualTo(5.0f));
            Assert.That(_core.IsDestroyed, Is.False);
            Assert.That(_core.IsActive, Is.True);
            Assert.That(_core.Position.X, Is.EqualTo(0.0f).Within(1e-4f));
            Assert.That(_core.Position.Y, Is.EqualTo(0.0f).Within(1e-4f));
        }

        [Test]
        public void TakeDamage_WithArmorMitigation_CalculatesCorrectly()
        {
            float reportedDamage = 0f;
            float reportedHp = 0f;
            _eventBus.Subscribe<ArcaneCoreDamagedEvent>(evt =>
            {
                reportedDamage = evt.DamageTaken;
                reportedHp = evt.CurrentHealth;
            });

            // 50 raw damage - 15 armor = 35 effective damage
            _core.TakeDamage(50f);

            Assert.That(_core.CurrentHealth, Is.EqualTo(2465f).Within(1e-4f));
            Assert.That(reportedDamage, Is.EqualTo(35f).Within(1e-4f));
            Assert.That(reportedHp, Is.EqualTo(2465f).Within(1e-4f));
        }

        [Test]
        public void TakeDamage_LowDamage_DealsMinimumOneDamage()
        {
            // 10 raw damage is less than 15 armor -> must deal at least 1 damage
            _core.TakeDamage(10f);

            Assert.That(_core.CurrentHealth, Is.EqualTo(2499f).Within(1e-4f));
        }

        [Test]
        public void TakeDamage_InvincibilityFrame_BlocksImmediateFollowUp()
        {
            // First hit: 50 raw - 15 armor = 35 damage -> HP: 2465
            _core.TakeDamage(50f);
            Assert.That(_core.CurrentHealth, Is.EqualTo(2465f).Within(1e-4f));

            // Immediate second hit within 0.15s i-frame -> blocked!
            _core.TakeDamage(50f);
            Assert.That(_core.CurrentHealth, Is.EqualTo(2465f).Within(1e-4f));

            // Advance time past 0.15s i-frame
            _core.Update(0.20f);

            // Third hit after i-frame expires -> deals another 35 damage -> HP: 2430
            _core.TakeDamage(50f);
            Assert.That(_core.CurrentHealth, Is.EqualTo(2430f).Within(1e-4f));
        }

        [Test]
        public void TakeDamage_Lethal_DestroysCoreAndFiresDestroyedEvent()
        {
            bool destroyedFired = false;
            _eventBus.Subscribe<ArcaneCoreDestroyedEvent>(evt => destroyedFired = true);

            // Lethal hit
            _core.TakeDamage(3000f);

            Assert.That(_core.CurrentHealth, Is.EqualTo(0f));
            Assert.That(_core.IsDestroyed, Is.True);
            Assert.That(_core.IsActive, Is.False);
            Assert.That(destroyedFired, Is.True);
        }

        [Test]
        public void Heal_RepairsHealthUpToMax()
        {
            float healAmountReported = 0f;
            _eventBus.Subscribe<ArcaneCoreHealedEvent>(evt => healAmountReported = evt.HealAmount);

            // Deal 100 raw damage - 15 armor = 85 damage -> HP: 2415
            _core.TakeDamage(100f);
            Assert.That(_core.CurrentHealth, Is.EqualTo(2415f).Within(1e-4f));

            // Heal 50 -> HP: 2465
            _core.Heal(50f);
            Assert.That(_core.CurrentHealth, Is.EqualTo(2465f).Within(1e-4f));
            Assert.That(healAmountReported, Is.EqualTo(50f).Within(1e-4f));

            // Heal 100 -> clamped at MaxHealth (2500)
            _core.Heal(100f);
            Assert.That(_core.CurrentHealth, Is.EqualTo(2500f).Within(1e-4f));
        }

        [Test]
        public void IsInsideAura_CalculatesWithinAuraRadius()
        {
            // Aura Radius = 5.0m
            // Point (3, 4) distance = sqrt(9 + 16) = 5.0m -> Inside
            Assert.That(_core.IsInsideAura(new Vector2D(3.0f, 4.0f)), Is.True);

            // Point (0, 4.9) distance = 4.9m -> Inside
            Assert.That(_core.IsInsideAura(new Vector2D(0.0f, 4.9f)), Is.True);

            // Point (4, 4) distance = sqrt(32) ≈ 5.65m -> Outside
            Assert.That(_core.IsInsideAura(new Vector2D(4.0f, 4.0f)), Is.False);

            // Point (6, 0) distance = 6.0m -> Outside
            Assert.That(_core.IsInsideAura(new Vector2D(6.0f, 0.0f)), Is.False);
        }
    }
}
