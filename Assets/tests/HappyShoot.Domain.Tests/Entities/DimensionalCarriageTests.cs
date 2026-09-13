using NUnit.Framework;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.Spatial;

namespace HappyShoot.Domain.Tests.Entities
{
    [TestFixture]
    public class DimensionalCarriageTests
    {
        private EventBus _eventBus;
        private DimensionalCarriageEntity _carriage;

        [SetUp]
        public void SetUp()
        {
            _eventBus = new EventBus();
            _carriage = new DimensionalCarriageEntity(new Vector2D(0f, 0f), maxHealth: 3000f, defenseArmor: 10f, targetDuration: 45f, eventBus: _eventBus);
        }

        [Test]
        public void Carriage_Constructor_InitializesWithCorrectHpAndArmor()
        {
            Assert.That(_carriage.MaxHealth, Is.EqualTo(3000f));
            Assert.That(_carriage.CurrentHealth, Is.EqualTo(3000f));
            Assert.That(_carriage.DefenseArmor, Is.EqualTo(10f));
            Assert.That(_carriage.TargetDuration, Is.EqualTo(45f));
            Assert.That(_carriage.Progress, Is.EqualTo(0f));
            Assert.That(_carriage.RemainingTime, Is.EqualTo(45f));
            Assert.That(_carriage.IsDestroyed, Is.False);
            Assert.That(_carriage.IsEscaped, Is.False);
        }

        [Test]
        public void Carriage_TakeDamage_AppliesArmorMitigationAndFiresEvent()
        {
            float reportedDamage = 0f;
            _eventBus.Subscribe<CarriageDamagedEvent>(e => reportedDamage = e.Damage);

            // Raw damage 100 - 10 armor = 90
            _carriage.TakeDamage(100f);

            Assert.That(_carriage.CurrentHealth, Is.EqualTo(2910f));
            Assert.That(reportedDamage, Is.EqualTo(90f));

            // Test i-frame: immediate follow-up attack within 0.12s is blocked
            _carriage.TakeDamage(100f);
            Assert.That(_carriage.CurrentHealth, Is.EqualTo(2910f), "Damage during i-frame must be mitigated");
        }

        [Test]
        public void Carriage_Repair_RestoresHealthUpToMax()
        {
            _carriage.TakeDamage(500f);
            Assert.That(_carriage.CurrentHealth, Is.LessThan(3000f));

            _carriage.Repair(1000f);
            Assert.That(_carriage.CurrentHealth, Is.EqualTo(3000f), "Repair must not exceed MaxHealth");
        }

        [Test]
        public void Carriage_Update_AdvancesProgressTowardsCompletion()
        {
            float reportedProgress = 0f;
            _eventBus.Subscribe<CarriageProgressUpdatedEvent>(e => reportedProgress = e.Progress);

            // Advance 22.5s (half of 45s target duration)
            _carriage.Update(22.5f);

            Assert.That(_carriage.Progress, Is.EqualTo(0.5f).Within(1e-3f));
            Assert.That(_carriage.RemainingTime, Is.EqualTo(22.5f).Within(1e-3f));
            Assert.That(reportedProgress, Is.EqualTo(0.5f).Within(1e-3f));
            Assert.That(_carriage.IsEscaped, Is.False);
        }

        [Test]
        public void Carriage_Escaped_WhenProgressReachesOne()
        {
            bool escapedEventFired = false;
            _eventBus.Subscribe<CarriageEscapedEvent>(_ => escapedEventFired = true);

            // Advance full 45s
            _carriage.Update(45.0f);

            Assert.That(_carriage.Progress, Is.EqualTo(1.0f));
            Assert.That(_carriage.RemainingTime, Is.EqualTo(0f));
            Assert.That(_carriage.IsEscaped, Is.True);
            Assert.That(escapedEventFired, Is.True, "CarriageEscapedEvent must fire when progress reaches 100%");
        }

        [Test]
        public void Carriage_HeroMountOffsets_CalculatesWorldPositionsCorrectly()
        {
            _carriage.Position = new Vector2D(10f, 5f);

            // Wizard: (10 + 0, 5 + 0.15)
            Assert.That(_carriage.WizardWorldPosition.X, Is.EqualTo(10f).Within(1e-3f));
            Assert.That(_carriage.WizardWorldPosition.Y, Is.EqualTo(5.15f).Within(1e-3f));

            // Warrior: (10 - 1.25, 5 - 0.2)
            Assert.That(_carriage.WarriorWorldPosition.X, Is.EqualTo(8.75f).Within(1e-3f));
            Assert.That(_carriage.WarriorWorldPosition.Y, Is.EqualTo(4.8f).Within(1e-3f));

            // Ranger: (10 + 1.25, 5 + 0.35)
            Assert.That(_carriage.RangerWorldPosition.X, Is.EqualTo(11.25f).Within(1e-3f));
            Assert.That(_carriage.RangerWorldPosition.Y, Is.EqualTo(5.35f).Within(1e-3f));
        }
    }
}
