using NUnit.Framework;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.Spatial;

namespace HappyShoot.Domain.Tests.Entities
{
    [TestFixture]
    public class SiegeMonsterAiTests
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
        public void MonsterDefinition_SiegePresets_HaveCorrectTargetTypes()
        {
            var golemDef = MonsterDefinition.GetDefinition(MonsterType.BatteringRamGolem);
            Assert.That(golemDef.DefaultTargetType, Is.EqualTo(MonsterTargetType.Core));

            var bomberDef = MonsterDefinition.GetDefinition(MonsterType.BomberGoblin);
            Assert.That(bomberDef.DefaultTargetType, Is.EqualTo(MonsterTargetType.Core));

            var phalanxDef = MonsterDefinition.GetDefinition(MonsterType.IroncladPhalanx);
            Assert.That(phalanxDef.DefaultTargetType, Is.EqualTo(MonsterTargetType.HybridClosest));

            var mortarDef = MonsterDefinition.GetDefinition(MonsterType.BoneMortar);
            Assert.That(mortarDef.DefaultTargetType, Is.EqualTo(MonsterTargetType.Core));
        }

        [Test]
        public void Golem_PrioritizesCore_MovesTowardCore_AndDealsDoubleDamageToCore()
        {
            var def = MonsterDefinition.GetDefinition(MonsterType.BatteringRamGolem);
            var golem = new MonsterEntity();
            golem.InitializeFromDefinition(101, def, new Vector2D(5.0f, 0f), _eventBus);

            Assert.That(golem.TargetMode, Is.EqualTo(MonsterTargetType.Core));

            // Move AI: Core is at (0, 0), Player is at (20, 0). Golem should move towards (0, 0)
            float initialX = golem.Position.X;
            golem.UpdateAI(_player, _core, 0.1f);

            Assert.That(golem.Position.X, Is.LessThan(initialX), "Golem should advance left towards Arcane Core at (0,0)");

            // Move Golem right on top of Core to trigger contact attack
            var contactGolem = new MonsterEntity();
            contactGolem.InitializeFromDefinition(102, def, new Vector2D(0.5f, 0f), _eventBus);

            float initialCoreHp = _core.CurrentHealth;
            contactGolem.UpdateAI(_player, _core, 0.1f);

            // Battering Ram Golem contact damage = 50. Core armor = 10.
            // 2x damage to core = 100 raw damage. Net damage = 100 - 10 = 90.
            Assert.That(_core.CurrentHealth, Is.EqualTo(initialCoreHp - 90f).Within(1e-3f));
        }

        [Test]
        public void BomberGoblin_PrimesExplosion_AndSelfDestructsWithAoe()
        {
            var def = MonsterDefinition.GetDefinition(MonsterType.BomberGoblin);
            var bomber = new MonsterEntity();
            // Spawn 1.5m away from core (within 2.0m priming radius)
            bomber.InitializeFromDefinition(201, def, new Vector2D(1.5f, 0f), _eventBus);

            Assert.That(bomber.IsPrimingExplosion, Is.False);

            // First AI tick triggers explosion priming
            bomber.UpdateAI(_player, _core, 0.1f);
            Assert.That(bomber.IsPrimingExplosion, Is.True, "Bomber should enter priming state within 2m");
            Assert.That(bomber.ExplosionCountdown, Is.EqualTo(1.4f).Within(1e-3f));

            // Fast forward remaining 1.4s countdown
            float initialCoreHp = _core.CurrentHealth;
            bomber.UpdateAI(_player, _core, 1.45f);

            // Bomber should have detonated: 150 AoE damage - 10 core armor = 140 damage
            Assert.That(bomber.IsDead, Is.True, "Bomber should die upon detonation");
            Assert.That(_core.CurrentHealth, Is.EqualTo(initialCoreHp - 140f).Within(1e-3f));
        }

        [Test]
        public void IroncladPhalanx_FrontalGuard_Mitigates85PercentDamage_FromFrontOnly()
        {
            var def = MonsterDefinition.GetDefinition(MonsterType.IroncladPhalanx);
            var phalanx = new MonsterEntity();
            // Spawn at (8, 0): closer to Core (8m) than Player (12m), so hybrid AI targets Core
            phalanx.InitializeFromDefinition(301, def, new Vector2D(8.0f, 0f), _eventBus);

            // Move towards core at (0, 0) -> Facing direction will be (-1, 0) (facing left)
            phalanx.UpdateAI(_player, _core, 0.1f);

            Assert.That(phalanx.FacingDirection.X, Is.LessThan(0f), "Phalanx should face left towards core");

            float maxHp = phalanx.MaxHealth;

            // Attack 1: From Front (Left side: x = 5f, y = 0f)
            // 100 raw damage with 85% mitigation = 15 effective damage
            var frontAttackPos = new Vector2D(5.0f, 0f);
            phalanx.TakeDamage(100f, frontAttackPos);

            Assert.That(phalanx.CurrentHealth, Is.EqualTo(maxHp - 15f).Within(1e-3f), "Frontal attack should be 85% mitigated");

            // Attack 2: From Behind (Right side: x = 15f, y = 0f)
            // 100 raw damage with 0% mitigation = 100 effective damage
            var rearAttackPos = new Vector2D(15.0f, 0f);
            phalanx.TakeDamage(100f, rearAttackPos);

            Assert.That(phalanx.CurrentHealth, Is.EqualTo(maxHp - 15f - 100f).Within(1e-3f), "Flanking rear attack should deal full 100% damage");
        }

        [Test]
        public void SiegeMonster_FallbacksToPlayer_WhenCoreIsNull()
        {
            var def = MonsterDefinition.GetDefinition(MonsterType.BatteringRamGolem);
            var golem = new MonsterEntity();
            // Golem at (0, 0), Player at (10, 0), Core is null
            golem.InitializeFromDefinition(401, def, Vector2D.Zero, _eventBus);

            golem.UpdateAI(_player, null, 0.1f);

            Assert.That(golem.Position.X, Is.GreaterThan(0f), "Golem should fallback to chasing player to the right when core is null");
        }

        [Test]
        public void SiegeMonster_FallbacksToPlayer_WhenCoreIsDead()
        {
            var def = MonsterDefinition.GetDefinition(MonsterType.BatteringRamGolem);
            var golem = new MonsterEntity();
            golem.InitializeFromDefinition(402, def, Vector2D.Zero, _eventBus);

            // Destroy the core
            _core.TakeDamage(99999f);
            Assert.That(_core.IsDestroyed, Is.True);

            golem.UpdateAI(_player, _core, 0.1f);

            Assert.That(golem.Position.X, Is.GreaterThan(0f), "Golem should target player once core is destroyed");
        }
    }
}
