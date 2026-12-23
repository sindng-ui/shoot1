using NUnit.Framework;
using HappyShoot.Domain.Combat;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.Forge;
using HappyShoot.Domain.Skills;
using HappyShoot.Domain.Skills.Targeters;
using HappyShoot.Domain.Skills.Triggers;
using HappyShoot.Domain.Spatial;

namespace HappyShoot.Domain.Tests
{
    [TestFixture]
    public class Phase7StageDPartyTests
    {
        private sealed class DummyEffect : ISkillEffect
        {
            public void ApplyEffect(SkillContext context, System.Collections.Generic.IList<Vector2D> targetPositions) { }
        }

        private static CompositeSkill MakeSkill(string id, int level, string runeId = null, int runeLevel = 0)
        {
            var skill = new CompositeSkill(id, id, new CooldownTrigger(1f), new SelfTargeter(), new DummyEffect());
            for (int i = 1; i < level; i++) skill.LevelUp();
            if (!string.IsNullOrEmpty(runeId))
            {
                skill.Rune = new RuneModifiers
                {
                    RuneId = runeId,
                    RuneLevel = runeLevel,
                    DamageMultiplier = 1f,
                    CooldownMultiplier = 1f,
                    AreaMultiplier = 1f
                };
            }
            return skill;
        }

        [TearDown]
        public void TearDown()
        {
            CharacterMotionRuntime.ResetToDefault();
        }

        [Test]
        public void CharacterMotionConfig_StageDDefaults_AreAllEnabled()
        {
            var cfg = new CharacterMotionConfigData();
            Assert.IsTrue(cfg.EnablePartyTagInChoreography);
            Assert.IsTrue(cfg.EnableVisualEvolutionAura);
            Assert.IsTrue(cfg.EnableElementalWeaponInfusion);
            Assert.IsTrue(cfg.EnableTacticsAndVictoryCeremony);
        }

        [Test]
        public void HeroStageDResolver_PlayerEvolution_ScalesRunesAuraAndForgeGlowFromLv1ToEvolved()
        {
            var p = new PlayerEntity(1, new CharacterStats(), Vector2D.Zero) { ClassType = CharacterClassType.Warrior };
            p.AddSkill(MakeSkill("slash", 1));
            var s1 = HeroStageDResolver.ResolveEvolutionForPlayer(p);
            Assert.AreEqual(HeroWeaponTier.Tier1Base, s1.Tier);
            Assert.AreEqual(0, s1.FloatingRuneCount);
            Assert.IsFalse(s1.HasEvolutionAura);
            Assert.AreEqual(ForgeRuneGlowTheme.None, s1.RuneGlow);

            // Lv.5 Master skill + Ruby Forge rune Lv.5 -> 1 floating rune + Ruby glow + Aura
            p.RemoveSkill("slash");
            p.AddSkill(MakeSkill("slash", 5, "rune_rapid", 5));
            var s2 = HeroStageDResolver.ResolveEvolutionForPlayer(p);
            Assert.AreEqual(HeroWeaponTier.Tier2Master, s2.Tier);
            Assert.AreEqual(1, s2.FloatingRuneCount);
            Assert.IsTrue(s2.HasEvolutionAura);
            Assert.AreEqual(ForgeRuneGlowTheme.RubyCrimson, s2.RuneGlow);
            Assert.AreEqual(5, s2.MaxRuneLevel);

            // Tier 3 Evolved skill + Legendary Forge rune Lv.8 -> 3 floating runes + LegendaryGold glow
            p.RemoveSkill("slash");
            p.AddSkill(MakeSkill("blood_eater", 1, "rune_detonate", 8));
            var s3 = HeroStageDResolver.ResolveEvolutionForPlayer(p);
            Assert.AreEqual(HeroWeaponTier.Tier3Evolved, s3.Tier);
            Assert.AreEqual(3, s3.FloatingRuneCount);
            Assert.IsTrue(s3.HasEvolutionAura);
            Assert.AreEqual(ForgeRuneGlowTheme.LegendaryGold, s3.RuneGlow);
            Assert.AreEqual(8, s3.MaxRuneLevel);
        }

        [Test]
        public void HeroStageDResolver_ClassifyForgeRuneGlow_CoversAllRuneFamilies()
        {
            Assert.AreEqual(ForgeRuneGlowTheme.None, HeroStageDResolver.ClassifyForgeRuneGlow(null));
            Assert.AreEqual(ForgeRuneGlowTheme.RubyCrimson, HeroStageDResolver.ClassifyForgeRuneGlow("rune_leech"));
            Assert.AreEqual(ForgeRuneGlowTheme.EmeraldVerdant, HeroStageDResolver.ClassifyForgeRuneGlow("rune_power"));
            Assert.AreEqual(ForgeRuneGlowTheme.AmethystArcane, HeroStageDResolver.ClassifyForgeRuneGlow("rune_pierce"));
            Assert.AreEqual(ForgeRuneGlowTheme.LegendaryGold, HeroStageDResolver.ClassifyForgeRuneGlow("rune_chaos"));
        }

        [Test]
        public void HeroStageDResolver_CompanionEvolution_GrantsAuraAndRuneAtLv5()
        {
            var owner = new PlayerEntity(1, new CharacterStats(), Vector2D.Zero);
            var comp = new CompanionEntity(CompanionType.Ranger, owner, Vector2D.Zero);

            var low = HeroStageDResolver.ResolveEvolutionForCompanion(comp);
            Assert.AreEqual(HeroWeaponTier.Tier1Base, low.Tier);
            Assert.AreEqual(0, low.FloatingRuneCount);
            Assert.IsFalse(low.HasEvolutionAura);

            for (int i = 0; i < 4; i++) comp.LevelUpRandomSkill();
            var master = HeroStageDResolver.ResolveEvolutionForCompanion(comp);
            Assert.AreEqual(HeroWeaponTier.Tier2Master, master.Tier);
            Assert.AreEqual(1, master.FloatingRuneCount);
            Assert.IsTrue(master.HasEvolutionAura);
        }

        [Test]
        public void HeroStageDResolver_InfusionMapping_CoversAllReactionsAndTagIns()
        {
            Assert.AreEqual(WeaponInfusionElement.Fire, HeroStageDResolver.ResolveInfusionFromReaction(ElementalReactionType.Melt));
            Assert.AreEqual(WeaponInfusionElement.Lightning, HeroStageDResolver.ResolveInfusionFromReaction(ElementalReactionType.Overload));
            Assert.AreEqual(WeaponInfusionElement.Frost, HeroStageDResolver.ResolveInfusionFromReaction(ElementalReactionType.Superconduct));

            Assert.AreEqual(WeaponInfusionElement.Frost, HeroStageDResolver.ResolveInfusionFromTagIn(CharacterClassType.Warrior, CharacterClassType.Wizard));
            Assert.AreEqual(WeaponInfusionElement.Fire, HeroStageDResolver.ResolveInfusionFromTagIn(CharacterClassType.Ranger, CharacterClassType.Warrior));
            Assert.AreEqual(WeaponInfusionElement.Lightning, HeroStageDResolver.ResolveInfusionFromTagIn(CharacterClassType.Wizard, CharacterClassType.Ranger));
            Assert.AreEqual(WeaponInfusionElement.Arcane, HeroStageDResolver.ResolveInfusionFromTagIn(CharacterClassType.Wizard, CharacterClassType.Wizard));
        }

        [Test]
        public void HeroStageDResolver_ResolveTagInPose_MapsAllThreeClasses()
        {
            Assert.AreEqual(HeroCeremonyPoseType.TagInWarriorMeteor, HeroStageDResolver.ResolveTagInPose(CharacterClassType.Warrior));
            Assert.AreEqual(HeroCeremonyPoseType.TagInWizardPortal, HeroStageDResolver.ResolveTagInPose(CharacterClassType.Wizard));
            Assert.AreEqual(HeroCeremonyPoseType.TagInRangerVolley, HeroStageDResolver.ResolveTagInPose(CharacterClassType.Ranger));
        }
    }
}
