using NUnit.Framework;
using HappyShoot.Domain.Combat;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Skills;
using HappyShoot.Domain.Skills.Targeters;
using HappyShoot.Domain.Skills.Triggers;
using HappyShoot.Domain.Spatial;

namespace HappyShoot.Domain.Tests
{
    [TestFixture]
    public class Phase7StageBRigTests
    {
        private sealed class DummyEffect : ISkillEffect
        {
            public void ApplyEffect(SkillContext context, System.Collections.Generic.IList<Vector2D> targetPositions) { }
        }

        private static CompositeSkill MakeSkill(string id, int level)
        {
            var skill = new CompositeSkill(id, id, new CooldownTrigger(1f), new SelfTargeter(), new DummyEffect());
            for (int i = 1; i < level; i++) skill.LevelUp();
            return skill;
        }

        [Test]
        public void HeroWeaponTierResolver_Warrior_ResolvesBaseMasterAndBloodEaterTiers()
        {
            var p = new PlayerEntity(1, new CharacterStats(), Vector2D.Zero) { ClassType = CharacterClassType.Warrior };
            p.AddSkill(MakeSkill("slash", 1));
            var t1 = HeroWeaponTierResolver.ResolveForPlayer(p);
            Assert.AreEqual(HeroWeaponTier.Tier1Base, t1.Tier);
            Assert.IsFalse(t1.IsBloodEater);

            p.RemoveSkill("slash");
            p.AddSkill(MakeSkill("slash", 5));
            var t2 = HeroWeaponTierResolver.ResolveForPlayer(p);
            Assert.AreEqual(HeroWeaponTier.Tier2Master, t2.Tier);

            p.AddSkill(MakeSkill("blood_eater", 1));
            var t3 = HeroWeaponTierResolver.ResolveForPlayer(p);
            Assert.AreEqual(HeroWeaponTier.Tier3Evolved, t3.Tier);
            Assert.IsTrue(t3.IsBloodEater);
        }

        [Test]
        public void HeroWeaponTierResolver_Wizard_ResolvesInfernoGlacialAndGigastormElements()
        {
            var p = new PlayerEntity(2, new CharacterStats(), Vector2D.Zero) { ClassType = CharacterClassType.Wizard };
            p.AddSkill(MakeSkill("fireball", 2));
            Assert.AreEqual(HeroWeaponTier.Tier1Base, HeroWeaponTierResolver.ResolveForPlayer(p).Tier);

            p.RemoveSkill("fireball");
            p.AddSkill(MakeSkill("blizzard", 5));
            var master = HeroWeaponTierResolver.ResolveForPlayer(p);
            Assert.AreEqual(HeroWeaponTier.Tier2Master, master.Tier);
            Assert.AreEqual(WizardStaffElement.Arcane, master.StaffElement);

            p.AddSkill(MakeSkill("meteor_strike", 1));
            var inferno = HeroWeaponTierResolver.ResolveForPlayer(p);
            Assert.AreEqual(HeroWeaponTier.Tier3Evolved, inferno.Tier);
            Assert.AreEqual(WizardStaffElement.Inferno, inferno.StaffElement);

            p.RemoveSkill("meteor_strike");
            p.AddSkill(MakeSkill("glacial_cataclysm", 1));
            var glacial = HeroWeaponTierResolver.ResolveForPlayer(p);
            Assert.AreEqual(HeroWeaponTier.Tier3Evolved, glacial.Tier);
            Assert.AreEqual(WizardStaffElement.Glacial, glacial.StaffElement);

            p.RemoveSkill("glacial_cataclysm");
            p.AddSkill(MakeSkill("gigastorm_lightning", 1));
            var storm = HeroWeaponTierResolver.ResolveForPlayer(p);
            Assert.AreEqual(HeroWeaponTier.Tier3Evolved, storm.Tier);
            Assert.AreEqual(WizardStaffElement.Gigastorm, storm.StaffElement);
        }

        [Test]
        public void HeroWeaponTierResolver_Ranger_ResolvesBaseMasterAndStormBowTiers()
        {
            var p = new PlayerEntity(3, new CharacterStats(), Vector2D.Zero) { ClassType = CharacterClassType.Ranger };
            p.AddSkill(MakeSkill("bow", 3));
            Assert.AreEqual(HeroWeaponTier.Tier1Base, HeroWeaponTierResolver.ResolveForPlayer(p).Tier);

            p.RemoveSkill("bow");
            p.AddSkill(MakeSkill("bow", 5));
            Assert.AreEqual(HeroWeaponTier.Tier2Master, HeroWeaponTierResolver.ResolveForPlayer(p).Tier);

            p.AddSkill(MakeSkill("storm_bow", 1));
            var t3 = HeroWeaponTierResolver.ResolveForPlayer(p);
            Assert.AreEqual(HeroWeaponTier.Tier3Evolved, t3.Tier);
            Assert.IsTrue(t3.IsStormBow);
        }

        [Test]
        public void HeroWeaponTierResolver_Companion_ResolvesMasterTierAtLevelFive()
        {
            var owner = new PlayerEntity(10, new CharacterStats(), Vector2D.Zero);
            var comp = new CompanionEntity(CompanionType.Warrior, owner, Vector2D.Zero);
            Assert.AreEqual(HeroWeaponTier.Tier1Base, HeroWeaponTierResolver.ResolveForCompanion(comp).Tier);

            for (int i = 0; i < 4; i++) comp.Skills[0].LevelUp();
            Assert.AreEqual(HeroWeaponTier.Tier2Master, HeroWeaponTierResolver.ResolveForCompanion(comp).Tier);
        }

        [Test]
        public void HeroWeaponTierResolver_NullEntities_ReturnDefaultSafely()
        {
            Assert.AreEqual(HeroWeaponTier.Tier1Base, HeroWeaponTierResolver.ResolveForPlayer(null).Tier);
            Assert.AreEqual(HeroWeaponTier.Tier1Base, HeroWeaponTierResolver.ResolveForCompanion(null).Tier);
        }

        [Test]
        public void CharacterMotionConfigData_StageBFlags_DefaultEnabled()
        {
            var cfg = new CharacterMotionConfigData();
            Assert.IsTrue(cfg.EnableArticulatedParts);
            Assert.IsTrue(cfg.EnableWeaponSmearFrames);
        }
    }
}
