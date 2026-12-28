using System.Collections.Generic;
using NUnit.Framework;
using HappyShoot.Domain.Combat;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.Forge;
using HappyShoot.Domain.Skills;
using HappyShoot.Domain.Spatial;
using HappyShoot.Domain.Stats;

namespace HappyShoot.Domain.Tests
{
    [TestFixture]
    public class Phase5ElementalAndRoleTests
    {
        [SetUp]
        public void SetUp() => DamageMeterTracker.ActiveTracker = null;

        [TearDown]
        public void TearDown() => DamageMeterTracker.ActiveTracker = null;

        private static MonsterEntity CreateMonster(int id, Vector2D pos, float hp = 1000f, MonsterType type = MonsterType.Slime, EventBus bus = null)
        {
            var m = new MonsterEntity();
            m.Initialize(id, type.ToString(), hp, 2f, 15f, 10, 10, pos, bus, type);
            return m;
        }

        private static PlayerEntity CreateHero(int id, CharacterClassType cls, Vector2D pos, EventBus bus)
        {
            var p = PlayerClassFactory.CreatePlayer(id, cls, pos, bus, "fireball");
            p.Stats = new CharacterStats(200f, 0f, 5f, 1.0f, 0f, 0f, 1.5f, 0f, 1f, 1f, 0, 2f);
            p.Heal(200f);
            return p;
        }

        [Test]
        public void MeltReaction_FireOnChilled_DealsBonusSteamAoEAndAppliesVulnerability()
        {
            var bus = new EventBus();
            var grid = new SpatialGrid2D<MonsterEntity>(2.0f);
            var caster = CreateHero(1, CharacterClassType.Wizard, Vector2D.Zero, bus);
            var target = CreateMonster(1, new Vector2D(2f, 0f), 1000f, MonsterType.Slime, bus);
            var neighbor = CreateMonster(2, new Vector2D(3.5f, 0f), 1000f, MonsterType.Slime, bus);
            grid.Register(target);
            grid.Register(neighbor);

            target.ApplyChill(3.0f, 0.40f);
            var reactions = new List<ElementalReactionTriggeredEvent>();
            bus.Subscribe<ElementalReactionTriggeredEvent>(e => reactions.Add(e));

            CombatHitResolver.ResolveHit(caster, target, 100f, DamageType.Fireball, caster.Position, grid, bus, RuneModifiers.None, "fireball");

            Assert.That(reactions.Count, Is.EqualTo(1));
            Assert.That(reactions[0].ReactionType, Is.EqualTo(ElementalReactionType.Melt));
            Assert.That(target.VulnerabilityTimer, Is.GreaterThan(0f));
            Assert.That(target.CurrentHealth, Is.LessThan(850f)); // 100 base + 65+ melt bonus
            Assert.That(neighbor.CurrentHealth, Is.LessThan(1000f)); // Steam AoE splashed neighbor
        }

        [Test]
        public void MeltReaction_IceOnBurning_AlsoTriggersMelt()
        {
            var bus = new EventBus();
            var grid = new SpatialGrid2D<MonsterEntity>(2.0f);
            var caster = CreateHero(1, CharacterClassType.Wizard, Vector2D.Zero, bus);
            var target = CreateMonster(1, new Vector2D(2f, 0f), 1000f, MonsterType.Slime, bus);
            grid.Register(target);

            target.ApplyBurn(5.0f, 5f);
            ElementalReactionType? fired = null;
            bus.Subscribe<ElementalReactionTriggeredEvent>(e => fired = e.ReactionType);

            CombatHitResolver.ResolveHit(caster, target, 100f, DamageType.Ice, caster.Position, grid, bus, RuneModifiers.None, "blizzard");
            Assert.That(fired, Is.EqualTo(ElementalReactionType.Melt));
        }

        [Test]
        public void OverloadReaction_FireOnShocked_KnocksBackAndBreaksPhalanxGuard()
        {
            var bus = new EventBus();
            var grid = new SpatialGrid2D<MonsterEntity>(2.0f);
            var caster = CreateHero(1, CharacterClassType.Wizard, Vector2D.Zero, bus);
            var phalanx = CreateMonster(1, new Vector2D(2f, 0f), 2000f, MonsterType.IroncladPhalanx, bus);
            var neighbor = CreateMonster(2, new Vector2D(3.5f, 0f), 1000f, MonsterType.Slime, bus);
            grid.Register(phalanx);
            grid.Register(neighbor);

            phalanx.ApplyShock(5.0f, 5f);
            Vector2D neighborBefore = neighbor.Position;
            ElementalReactionType? fired = null;
            bus.Subscribe<ElementalReactionTriggeredEvent>(e => fired = e.ReactionType);

            CombatHitResolver.ResolveHit(caster, phalanx, 100f, DamageType.Fireball, caster.Position, grid, bus, RuneModifiers.None, "fireball");

            Assert.That(fired, Is.EqualTo(ElementalReactionType.Overload));
            Assert.That(phalanx.IsGuardBroken, Is.True);
            Assert.That(phalanx.IsFrontalGuard(new Vector2D(4f, 0f)), Is.False);
            Assert.That(Vector2D.SqrDistance(neighbor.Position, neighborBefore), Is.GreaterThan(0.5f));
        }

        [Test]
        public void SuperconductReaction_IceOnShocked_SpreadsFreezeAndShockAmplify()
        {
            var bus = new EventBus();
            var grid = new SpatialGrid2D<MonsterEntity>(2.0f);
            var caster = CreateHero(1, CharacterClassType.Wizard, Vector2D.Zero, bus);
            var target = CreateMonster(1, new Vector2D(2f, 0f), 1000f, MonsterType.Slime, bus);
            var neighbor = CreateMonster(2, new Vector2D(4.0f, 0f), 1000f, MonsterType.Slime, bus);
            grid.Register(target);
            grid.Register(neighbor);

            target.ApplyShock(5.0f, 5f);
            ElementalReactionType? fired = null;
            bus.Subscribe<ElementalReactionTriggeredEvent>(e => fired = e.ReactionType);

            CombatHitResolver.ResolveHit(caster, target, 100f, DamageType.Ice, caster.Position, grid, bus, RuneModifiers.None, "blizzard");

            Assert.That(fired, Is.EqualTo(ElementalReactionType.Superconduct));
            Assert.That(target.IsFrozen, Is.True);
            Assert.That(neighbor.IsFrozen, Is.True);
            Assert.That(neighbor.ShockDamageAmplify, Is.GreaterThanOrEqualTo(0.25f));
        }

        [Test]
        public void ElementalReaction_RespectsOneSecondInternalCooldown()
        {
            var bus = new EventBus();
            var grid = new SpatialGrid2D<MonsterEntity>(2.0f);
            var caster = CreateHero(1, CharacterClassType.Wizard, Vector2D.Zero, bus);
            var target = CreateMonster(1, new Vector2D(2f, 0f), 2000f, MonsterType.Slime, bus);
            grid.Register(target);
            target.ApplyChill(5.0f, 0.4f);

            int reactionCount = 0;
            bus.Subscribe<ElementalReactionTriggeredEvent>(_ => reactionCount++);

            CombatHitResolver.ResolveHit(caster, target, 100f, DamageType.Fireball, caster.Position, grid, bus, RuneModifiers.None, "fireball");
            CombatHitResolver.ResolveHit(caster, target, 100f, DamageType.Fireball, caster.Position, grid, bus, RuneModifiers.None, "fireball");
            Assert.That(reactionCount, Is.EqualTo(1));

            target.UpdateStatusEffects(1.1f);
            CombatHitResolver.ResolveHit(caster, target, 100f, DamageType.Fireball, caster.Position, grid, bus, RuneModifiers.None, "fireball");
            Assert.That(reactionCount, Is.EqualTo(2));
        }

        [Test]
        public void TagResonanceCombo_BoostsReactionDamageAndRefundsPartySwitchCooldown()
        {
            var bus = new EventBus();
            var grid = new SpatialGrid2D<MonsterEntity>(2.0f);
            var wiz = CreateHero(1, CharacterClassType.Wizard, Vector2D.Zero, bus);
            var war = CreateHero(2, CharacterClassType.Warrior, Vector2D.Zero, bus);
            var ran = CreateHero(3, CharacterClassType.Ranger, Vector2D.Zero, bus);
            var party = new ExpeditionParty(wiz, war, ran, warriorUnlocked: true, rangerUnlocked: true, CharacterClassType.Wizard, bus);

            Assert.That(party.TrySwitchLeader(CharacterClassType.Warrior, grid), Is.True);
            float cdBefore = party.SwitchCooldownRemaining;
            Assert.That(war.HasActiveTagSynergyBuff, Is.True);

            var target = CreateMonster(1, new Vector2D(2f, 0f), 2000f, MonsterType.Slime, bus);
            grid.Register(target);
            target.ApplyChill(4.0f, 0.4f);

            ElementalReactionTriggeredEvent captured = default;
            bus.Subscribe<ElementalReactionTriggeredEvent>(e => captured = e);

            CombatHitResolver.ResolveHit(war, target, 100f, DamageType.Fireball, war.Position, grid, bus, RuneModifiers.None, "fireball");

            Assert.That(captured.IsTagResonance, Is.True);
            Assert.That(captured.BonusDamage, Is.EqualTo(100f * 0.65f * 1.35f).Within(0.1f));
            Assert.That(party.SwitchCooldownRemaining, Is.EqualTo(cdBefore - 1.0f).Within(0.05f));
        }

        [Test]
        public void WarriorTankRole_TauntCryRedirectsMonstersAndAegisReducesLeaderDamage()
        {
            var bus = new EventBus();
            var grid = new SpatialGrid2D<MonsterEntity>(2.0f);
            var leader = CreateHero(1, CharacterClassType.Wizard, Vector2D.Zero, bus);
            var warriorComp = new CompanionEntity(CompanionType.Warrior, leader, new Vector2D(2.0f, 0f), bus);
            var mob = CreateMonster(1, new Vector2D(4.0f, 0f), 500f, MonsterType.Slime, bus);
            grid.Register(mob);

            bool triggered = CompanionRoleResolver.TickRoleAbility(warriorComp, leader, grid, bus);

            Assert.That(triggered, Is.True);
            Assert.That(mob.IsTaunted, Is.True);
            Assert.That(leader.HasCompanionAegis, Is.True);

            // Verify Aegis reduces incoming raw damage by 12%
            float hpBefore = leader.CurrentHealth;
            leader.TakeDamage(100f);
            Assert.That(hpBefore - leader.CurrentHealth, Is.EqualTo(88f).Within(0.1f));

            // Verify taunted monster moves toward warrior (2,0) instead of leader (-5,0)
            leader.SetPosition(new Vector2D(-5f, 0f));
            mob.UpdateAI(leader, 0.2f);
            Assert.That(mob.Position.X, Is.LessThan(4.0f));
        }

        [Test]
        public void RangerDpsRole_HuntersMarkTargetsBossAndAmplifiesPartyDamage()
        {
            var bus = new EventBus();
            var grid = new SpatialGrid2D<MonsterEntity>(2.0f);
            var leader = CreateHero(1, CharacterClassType.Wizard, Vector2D.Zero, bus);
            var rangerComp = new CompanionEntity(CompanionType.Ranger, leader, new Vector2D(1f, 0f), bus);

            var slime = CreateMonster(1, new Vector2D(3f, 0f), 50f, MonsterType.Slime, bus);
            var boss = CreateMonster(2, new Vector2D(6f, 0f), 5000f, MonsterType.Boss, bus);
            grid.Register(slime);
            grid.Register(boss);

            bool triggered = CompanionRoleResolver.TickRoleAbility(rangerComp, leader, grid, bus);
            Assert.That(triggered, Is.True);
            Assert.That(boss.IsMarked, Is.True);
            Assert.That(slime.IsMarked, Is.False);

            float hpBefore = boss.CurrentHealth;
            boss.TakeDamage(100f);
            Assert.That(hpBefore - boss.CurrentHealth, Is.EqualTo(125f).Within(0.1f));
        }

        [Test]
        public void RangerDpsRole_PrioritizesBossAndAppliesExecutionShotUnder30PercentHp()
        {
            var bus = new EventBus();
            var grid = new SpatialGrid2D<MonsterEntity>(2.0f);
            var leader = CreateHero(1, CharacterClassType.Wizard, Vector2D.Zero, bus);
            var rangerComp = new CompanionEntity(CompanionType.Ranger, leader, Vector2D.Zero, bus);

            var slime = CreateMonster(1, new Vector2D(3f, 0f), 100f, MonsterType.Slime, bus);
            var boss = CreateMonster(2, new Vector2D(5f, 0f), 1000f, MonsterType.Boss, bus);
            grid.Register(slime);
            grid.Register(boss);

            var best = CompanionCombatResolver.FindBestTarget(rangerComp, leader.Position, null, 12f, false, grid);
            Assert.That(best.Id, Is.EqualTo(boss.Id));

            // Execution Shot check when target <= 30% HP
            slime.TakeDamage(75f); // 25% HP remaining
            float execDmg = CompanionCombatResolver.ApplyRoleDamageBonus(rangerComp, slime, 100f);
            Assert.That(execDmg, Is.EqualTo(140f).Within(0.1f));
        }

        [Test]
        public void WizardSupportRole_HealsLeaderGrantsArcaneSurgeAndPrimesEnemies()
        {
            var bus = new EventBus();
            var grid = new SpatialGrid2D<MonsterEntity>(2.0f);
            var leader = CreateHero(1, CharacterClassType.Warrior, Vector2D.Zero, bus);
            leader.TakeDamage(80f);
            float hpAfterHit = leader.CurrentHealth;

            var wizComp = new CompanionEntity(CompanionType.Wizard, leader, new Vector2D(1f, 0f), bus);
            var mob = CreateMonster(1, new Vector2D(3f, 0f), 500f, MonsterType.Slime, bus);
            grid.Register(mob);

            bool triggered = CompanionRoleResolver.TickRoleAbility(wizComp, leader, grid, bus);
            Assert.That(triggered, Is.True);
            Assert.That(leader.CurrentHealth, Is.GreaterThan(hpAfterHit));
            Assert.That(leader.HasArcaneSurgeBuff, Is.True);
            Assert.That(leader.EffectiveCooldownReduction, Is.EqualTo(CooldownHastePolicy.ToEffectiveCdr(0.10f)).Within(0.001f));
            Assert.That(mob.IsChilled || mob.IsShocked, Is.True);
        }

        [Test]
        public void CompanionEntity_MapsTrinityRolesAndTicksRoleAbilityCooldown()
        {
            var leader = CreateHero(1, CharacterClassType.Wizard, Vector2D.Zero, null);
            var war = new CompanionEntity(CompanionType.Warrior, leader, Vector2D.Zero);
            var ran = new CompanionEntity(CompanionType.Ranger, leader, Vector2D.Zero);
            var wiz = new CompanionEntity(CompanionType.Wizard, leader, Vector2D.Zero);

            Assert.That(war.Role, Is.EqualTo(CompanionRole.Tank));
            Assert.That(ran.Role, Is.EqualTo(CompanionRole.Dps));
            Assert.That(wiz.Role, Is.EqualTo(CompanionRole.Support));

            war.TriggerRoleAbilityCooldown(5.0f);
            Assert.That(war.IsRoleAbilityReady, Is.False);
            war.Update(5.1f);
            Assert.That(war.IsRoleAbilityReady, Is.True);
        }

        [Test]
        public void Act3AndAct4NewMonsters_HaveValidDefinitionsAndBossFlags()
        {
            MonsterType[] newTypes =
            {
                MonsterType.MagmaSlime, MonsterType.ObsidianGolem, MonsterType.CinderWyvern, MonsterType.BossIgnisLord,
                MonsterType.VoidStalker, MonsterType.RiftWeaver, MonsterType.AbyssalKnight, MonsterType.BossOblivionEmperor
            };

            foreach (var t in newTypes)
            {
                var def = MonsterDefinition.FromConfig(t, null);
                Assert.That(def.Type, Is.EqualTo(t));
                Assert.That(def.BaseMaxHealth, Is.GreaterThan(0f));
            }

            var ignis = CreateMonster(10, Vector2D.Zero, 10000f, MonsterType.BossIgnisLord);
            var oblivion = CreateMonster(11, Vector2D.Zero, 10000f, MonsterType.BossOblivionEmperor);
            Assert.That(ignis.IsBoss, Is.True);
            Assert.That(oblivion.IsBoss, Is.True);
        }

        [Test]
        public void PlayerEntity_FieldPylonBuffBoostsCooldownReductionAndExpiresCleanly()
        {
            var hero = CreateHero(1, CharacterClassType.Wizard, Vector2D.Zero, null);
            hero.SetFieldPylonBuff(2.0f, 0.30f, 0.20f, 0.15f);
            Assert.That(hero.HasFieldPylonBuff, Is.True);
            Assert.That(hero.EffectiveCooldownReduction, Is.EqualTo(CooldownHastePolicy.ToEffectiveCdr(0.20f)).Within(0.001f));

            hero.Update(2.5f, null);
            Assert.That(hero.HasFieldPylonBuff, Is.False);
            Assert.That(hero.EffectiveCooldownReduction, Is.EqualTo(0f).Within(0.001f));
        }

        [Test]
        public void MonsterEntity_VulnerabilityAndMarkStackMultiplicativelyOnDamage()
        {
            var mob = CreateMonster(1, Vector2D.Zero, 1000f);
            mob.ApplyVulnerability(3.0f, 0.15f);
            mob.ApplyMark(5.0f, 0.25f);
            mob.TakeDamage(100f);

            // 100 * 1.15 * 1.25 = 143.75
            Assert.That(1000f - mob.CurrentHealth, Is.EqualTo(143.75f).Within(0.1f));
        }

        [Test]
        public void MonsterEntity_OnDespawn_ResetsAllPhase5DebuffsAndReactionIcd()
        {
            var mob = CreateMonster(1, Vector2D.Zero, 1000f);
            mob.SetReactionCooldown(1.0f);
            mob.ApplyVulnerability(3.0f, 0.2f);
            mob.ApplyTaunt(new Vector2D(5f, 5f), 3.0f);
            mob.ApplyMark(5.0f, 0.25f);
            mob.ApplyGuardBreak(4.0f);

            mob.OnDespawn();

            Assert.That(mob.CanTriggerReaction, Is.True);
            Assert.That(mob.IsTaunted, Is.False);
            Assert.That(mob.IsMarked, Is.False);
            Assert.That(mob.IsGuardBroken, Is.False);
        }
    }
}
