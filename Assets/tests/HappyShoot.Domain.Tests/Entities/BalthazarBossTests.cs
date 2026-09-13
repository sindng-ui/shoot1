using NUnit.Framework;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.Spatial;

namespace HappyShoot.Domain.Tests.Entities
{
    [TestFixture]
    public class BalthazarBossTests
    {
        private EventBus _eventBus;
        private PlayerEntity _player;
        private ArcaneCoreEntity _core;

        [SetUp]
        public void SetUp()
        {
            _eventBus = new EventBus();
            _player = new PlayerEntity(1, CharacterStats.Default, new Vector2D(20f, 0f), _eventBus);
            _core = new ArcaneCoreEntity(Vector2D.Zero, maxHealth: 2500f, defenseArmor: 10f, auraRadius: 5.0f, eventBus: _eventBus);
        }

        [Test]
        public void MonsterDefinition_BalthazarBossPresets_ConfiguredCorrectly()
        {
            // Phase 1: Dread Juggernaut (Siege Tank)
            var juggernautDef = MonsterDefinition.GetDefinition(MonsterType.BossDreadJuggernaut);
            Assert.That(juggernautDef.BaseMaxHealth, Is.EqualTo(65000f));
            Assert.That(juggernautDef.BaseMoveSpeed, Is.EqualTo(1.4f));
            Assert.That(juggernautDef.BaseDamage, Is.EqualTo(55f));
            Assert.That(juggernautDef.DefaultTargetType, Is.EqualTo(MonsterTargetType.Core));
            Assert.That(juggernautDef.ExpValue, Is.EqualTo(1500));
            Assert.That(juggernautDef.GoldValue, Is.EqualTo(5000));

            // Phase 2: Berserk Balthazar (Warlord Body)
            var balthazarDef = MonsterDefinition.GetDefinition(MonsterType.BossBerserkBalthazar);
            Assert.That(balthazarDef.BaseMaxHealth, Is.EqualTo(40000f));
            Assert.That(balthazarDef.BaseMoveSpeed, Is.EqualTo(3.8f));
            Assert.That(balthazarDef.BaseDamage, Is.EqualTo(70f));
            Assert.That(balthazarDef.DefaultTargetType, Is.EqualTo(MonsterTargetType.HybridClosest));
            Assert.That(balthazarDef.ExpValue, Is.EqualTo(2500));
            Assert.That(balthazarDef.GoldValue, Is.EqualTo(10000));
        }

        [Test]
        public void BossDreadJuggernaut_AdvancesTowardsArcaneCore_IgnoresDistantPlayer()
        {
            var def = MonsterDefinition.GetDefinition(MonsterType.BossDreadJuggernaut);
            var tank = new MonsterEntity();
            tank.InitializeFromDefinition(501, def, new Vector2D(15.0f, 0f), _eventBus);

            Assert.That(tank.TargetMode, Is.EqualTo(MonsterTargetType.Core));

            // Core is at (0, 0), Player is at (20, 0).
            // Tank starts at (15, 0). If it targeted player, X would increase. Targeting Core, X must decrease.
            float startX = tank.Position.X;
            tank.UpdateAI(_player, _core, 0.5f);

            Assert.That(tank.Position.X, Is.LessThan(startX), "Tank should advance left towards the Arcane Core at (0, 0)");
        }

        [Test]
        public void BossBerserkBalthazar_HybridTargeting_TracksCloserTarget()
        {
            var def = MonsterDefinition.GetDefinition(MonsterType.BossBerserkBalthazar);
            var boss = new MonsterEntity();
            // Boss is at (18, 0). Player is at (20, 0) [dist 2]. Core is at (0, 0) [dist 18].
            boss.InitializeFromDefinition(502, def, new Vector2D(18.0f, 0f), _eventBus);

            Assert.That(boss.TargetMode, Is.EqualTo(MonsterTargetType.HybridClosest));

            float startX = boss.Position.X;
            boss.UpdateAI(_player, _core, 0.1f);

            // Since player (20, 0) is much closer than core (0, 0), boss moves towards player (+X)
            Assert.That(boss.Position.X, Is.GreaterThan(startX), "Berserk Balthazar should chase the nearby Player");

            // Now put boss at (2, 0). Player is at (20, 0) [dist 18]. Core is at (0, 0) [dist 2].
            var bossNearCore = new MonsterEntity();
            bossNearCore.InitializeFromDefinition(503, def, new Vector2D(2.0f, 0f), _eventBus);

            float startNearX = bossNearCore.Position.X;
            bossNearCore.UpdateAI(_player, _core, 0.1f);

            // Core is closer, boss moves towards core (-X)
            Assert.That(bossNearCore.Position.X, Is.LessThan(startNearX), "Berserk Balthazar should target the closer Arcane Core");
        }

        [Test]
        public void BossDreadJuggernaut_TakesDamageAndDies_PublishesMonsterDiedEvent()
        {
            var def = MonsterDefinition.GetDefinition(MonsterType.BossDreadJuggernaut);
            var tank = new MonsterEntity();
            tank.InitializeFromDefinition(504, def, new Vector2D(10f, 0f), _eventBus);

            bool diedEventFired = false;
            _eventBus.Subscribe<MonsterDiedEvent>(e =>
            {
                if (e.MonsterId == 504)
                {
                    diedEventFired = true;
                }
            });

            // Deal lethal damage
            tank.TakeDamage(70000f);

            Assert.That(tank.IsDead, Is.True);
            Assert.That(diedEventFired, Is.True, "MonsterDiedEvent must be published upon boss tank destruction");
        }
    }
}
