using NUnit.Framework;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.Spatial;

namespace HappyShoot.Domain.Tests.Entities
{
    [TestFixture]
    public class CompanionTacticsTests
    {
        private EventBus _eventBus;
        private PlayerEntity _player;

        [SetUp]
        public void Setup()
        {
            _eventBus = new EventBus();
            _player = new PlayerEntity(1, CharacterStats.Default, new Vector2D(0, 0), _eventBus);
        }

        [Test]
        public void Companion_DefaultTacticsMode_IsAssault()
        {
            var warrior = new CompanionEntity(CompanionType.Warrior, _player, new Vector2D(1, 1), _eventBus);
            var ranger = new CompanionEntity(CompanionType.Ranger, _player, new Vector2D(-1, -1), _eventBus);

            Assert.That(warrior.TacticsMode, Is.EqualTo(CompanionTacticsMode.Assault));
            Assert.That(ranger.TacticsMode, Is.EqualTo(CompanionTacticsMode.Assault));
        }

        [Test]
        public void Companion_SetTacticsMode_SwitchesModeAndFiresEvent()
        {
            var warrior = new CompanionEntity(CompanionType.Warrior, _player, new Vector2D(0, 0), _eventBus);
            CompanionTacticsMode receivedMode = CompanionTacticsMode.Assault;
            int eventCallCount = 0;

            _eventBus.Subscribe<CompanionTacticsChangedEvent>(evt =>
            {
                receivedMode = evt.NewMode;
                eventCallCount++;
            });

            warrior.SetTacticsMode(CompanionTacticsMode.DefendCore);

            Assert.That(warrior.TacticsMode, Is.EqualTo(CompanionTacticsMode.DefendCore));
            Assert.That(eventCallCount, Is.EqualTo(1));
            Assert.That(receivedMode, Is.EqualTo(CompanionTacticsMode.DefendCore));
        }

        [Test]
        public void Companion_ToggleTacticsMode_CyclesBetweenModes()
        {
            var ranger = new CompanionEntity(CompanionType.Ranger, _player, new Vector2D(0, 0), _eventBus);

            Assert.That(ranger.TacticsMode, Is.EqualTo(CompanionTacticsMode.Assault));

            ranger.ToggleTacticsMode();
            Assert.That(ranger.TacticsMode, Is.EqualTo(CompanionTacticsMode.DefendCore));

            ranger.ToggleTacticsMode();
            Assert.That(ranger.TacticsMode, Is.EqualTo(CompanionTacticsMode.Assault));
        }

        [Test]
        public void Companion_TacticsMode_SameValue_DoesNotFireDuplicateEvent()
        {
            var warrior = new CompanionEntity(CompanionType.Warrior, _player, new Vector2D(0, 0), _eventBus);
            int eventCallCount = 0;

            _eventBus.Subscribe<CompanionTacticsChangedEvent>(_ => eventCallCount++);

            warrior.SetTacticsMode(CompanionTacticsMode.Assault); // Already Assault
            Assert.That(eventCallCount, Is.EqualTo(0));

            warrior.SetTacticsMode(CompanionTacticsMode.DefendCore);
            Assert.That(eventCallCount, Is.EqualTo(1));

            warrior.SetTacticsMode(CompanionTacticsMode.DefendCore); // Already DefendCore
            Assert.That(eventCallCount, Is.EqualTo(1));
        }
    }
}
