using NUnit.Framework;
using UnityEngine;
using HappyShoot.Domain.Combat;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.Spatial;
using HappyShoot.View.CharacterMotion;
using HappyShoot.View.Effects;
using HappyShoot.View.Player;
using HappyShoot.View.Utils;

namespace HappyShoot.View.Tests
{
    [TestFixture]
    public class Phase7StageDViewTests
    {
        [TearDown]
        public void TearDown()
        {
            CharacterMotionRuntime.ResetToDefault();
        }

        [Test]
        public void HeroVisualEvolutionController_UpdatesAuraAndFloatingRunesAcrossTiers()
        {
            var go = new GameObject("StageDEvoTest");
            try
            {
                var rig = go.AddComponent<HeroCharacterRigView>();
                rig.Initialize(CharacterClassType.Wizard, isPlayer: true);

                rig.SetEvolutionSnapshot(HeroEvolutionVisualSnapshot.Default);
                rig.UpdateTopDown(0.016f, Vector3.zero, HeroSpriteHelper.ViewDirection.Front, false, 0f);
                Assert.IsFalse(rig.EvolutionVisual.IsAuraVisible);
                Assert.AreEqual(0, rig.EvolutionVisual.ActiveFloatingRuneCount);

                var tier3 = new HeroEvolutionVisualSnapshot(
                    HeroWeaponTier.Tier3Evolved,
                    WizardStaffElement.Inferno,
                    ForgeRuneGlowTheme.LegendaryGold,
                    maxRuneLevel: 8,
                    floatingRuneCount: 3,
                    hasEvolutionAura: true);
                rig.SetEvolutionSnapshot(tier3);
                rig.UpdateTopDown(0.016f, Vector3.zero, HeroSpriteHelper.ViewDirection.Front, false, 0f);
                Assert.IsTrue(rig.EvolutionVisual.IsAuraVisible);
                Assert.AreEqual(3, rig.EvolutionVisual.ActiveFloatingRuneCount);

                CharacterMotionRuntime.ActiveConfig.EnableVisualEvolutionAura = false;
                rig.UpdateTopDown(0.016f, Vector3.zero, HeroSpriteHelper.ViewDirection.Front, false, 0f);
                Assert.IsFalse(rig.EvolutionVisual.IsAuraVisible);
                Assert.AreEqual(0, rig.EvolutionVisual.ActiveFloatingRuneCount);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void ElementalWeaponInfusionView_SuppliesElementColorsAndExpiresCleanly()
        {
            var go = new GameObject("StageDInfusionTest");
            try
            {
                var rig = go.AddComponent<HeroCharacterRigView>();
                rig.Initialize(CharacterClassType.Warrior, isPlayer: true);

                Assert.IsFalse(rig.WeaponInfusion.IsInfused);
                rig.TriggerElementalInfusion(WeaponInfusionElement.Frost, 1.0f);
                Assert.IsTrue(rig.WeaponInfusion.IsInfused);
                Assert.AreEqual(WeaponInfusionElement.Frost, rig.WeaponInfusion.ActiveElement);
                Assert.IsTrue(rig.WeaponInfusion.TryGetRibbonColors(out Color inner, out Color outer));
                Assert.Greater(inner.b, inner.r, "Frost infusion should be cyan/blue dominant.");
                Assert.IsTrue(rig.WeaponInfusion.TryGetWeaponAccentColor(out _));

                // Tick past duration -> cleanly expires
                for (int i = 0; i < 30; i++)
                {
                    rig.UpdateTopDown(0.05f, Vector3.zero, HeroSpriteHelper.ViewDirection.Front, false, 0f);
                }
                Assert.IsFalse(rig.WeaponInfusion.IsInfused);
                Assert.AreEqual(WeaponInfusionElement.None, rig.WeaponInfusion.ActiveElement);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void HeroStageDActionAnimator_AllCeremonyAndTagInPosesTickCleanlyAcrossClasses()
        {
            var classes = new[] { CharacterClassType.Warrior, CharacterClassType.Wizard, CharacterClassType.Ranger };
            var poses = new[]
            {
                HeroCeremonyPoseType.TagInWarriorMeteor,
                HeroCeremonyPoseType.TagInWizardPortal,
                HeroCeremonyPoseType.TagInRangerVolley,
                HeroCeremonyPoseType.TagOutBackstep,
                HeroCeremonyPoseType.TacticsAssault,
                HeroCeremonyPoseType.TacticsDefend,
                HeroCeremonyPoseType.BossVictoryCeremony
            };

            for (int c = 0; c < classes.Length; c++)
            {
                var go = new GameObject($"StageDAction_{classes[c]}");
                try
                {
                    var rig = go.AddComponent<HeroCharacterRigView>();
                    rig.Initialize(classes[c], isPlayer: true);

                    for (int p = 0; p < poses.Length; p++)
                    {
                        rig.TriggerStageDPose(poses[p], 0.30f);
                        Assert.IsTrue(rig.StageDAction.IsActive);
                        for (int step = 0; step < 10; step++)
                        {
                            rig.UpdateTopDown(0.04f, Vector3.zero, HeroSpriteHelper.ViewDirection.Front, false, 0f);
                        }
                        Assert.IsFalse(rig.StageDAction.IsActive, $"Pose {poses[p]} should complete cleanly.");
                    }
                }
                finally
                {
                    Object.DestroyImmediate(go);
                }
            }
        }

        [Test]
        public void PartyTagInChoreographer_ActivatesSynergyTetherTagPoseAndElementalInfusion()
        {
            var dustGo = new GameObject("StageDDustPool");
            dustGo.AddComponent<FootstepDustPoolView>().Initialize();
            var heroGo = new GameObject("StageDLeaderRig");
            var rig = heroGo.AddComponent<HeroCharacterRigView>();
            rig.Initialize(CharacterClassType.Warrior, isPlayer: true);
            var choreoGo = new GameObject("StageDTagChoreo");
            var choreo = choreoGo.AddComponent<PartyTagInChoreographer>();

            try
            {
                var bus = new EventBus();
                choreo.Initialize(rig, heroGo.transform, companionManager: null, eventBus: bus);

                bus.Publish(new LeaderSwitchedEvent(
                    CharacterClassType.Wizard,
                    CharacterClassType.Warrior,
                    tagInTriggered: true,
                    Vector2D.Zero,
                    "수호의 강타"));

                Assert.IsTrue(choreo.IsSynergyTetherActive);
                Assert.Greater(choreo.SynergyRemainingSeconds, 2.5f);
                Assert.AreEqual(HeroCeremonyPoseType.TagInWarriorMeteor, rig.StageDAction.ActivePose);
                Assert.AreEqual(WeaponInfusionElement.Frost, rig.WeaponInfusion.ActiveElement);

                // Elemental reaction overrides with matching element infusion
                bus.Publish(new ElementalReactionTriggeredEvent(
                    ElementalReactionType.Overload, Vector2D.Zero, 100f, 3, 1, isTagResonance: true, CharacterClassType.Warrior));
                Assert.AreEqual(WeaponInfusionElement.Lightning, rig.WeaponInfusion.ActiveElement);

                // Tick synergy past 3s -> deactivates cleanly
                for (int i = 0; i < 40; i++) choreo.Tick(0.1f);
                Assert.IsFalse(choreo.IsSynergyTetherActive);
            }
            finally
            {
                Object.DestroyImmediate(choreoGo);
                Object.DestroyImmediate(heroGo);
                Object.DestroyImmediate(dustGo);
            }
        }

        [Test]
        public void PartyTacticsAndCeremonyView_ReactsToTacticsBossDiedAndVictoryEvents()
        {
            var dustGo = new GameObject("StageDCeremonyDust");
            dustGo.AddComponent<FootstepDustPoolView>().Initialize();
            var heroGo = new GameObject("StageDCeremonyRig");
            var rig = heroGo.AddComponent<HeroCharacterRigView>();
            rig.Initialize(CharacterClassType.Wizard, isPlayer: true);
            var ceremonyGo = new GameObject("StageDCeremonyCtrl");
            var ceremony = ceremonyGo.AddComponent<PartyTacticsAndCeremonyView>();

            try
            {
                var bus = new EventBus();
                ceremony.Initialize(rig, heroGo.transform, companionManager: null, eventBus: bus);

                bus.Publish(new CompanionTacticsChangedEvent(CompanionTacticsMode.DefendCore));
                Assert.AreEqual(CompanionTacticsMode.DefendCore, ceremony.LastTacticsMode);

                bus.Publish(new BossDiedEvent(99, "TestBoss", Vector2D.Zero, 500));
                Assert.IsTrue(ceremony.IsCeremonyActive);
                Assert.AreEqual(HeroCeremonyPoseType.BossVictoryCeremony, rig.StageDAction.ActivePose);

                bus.Publish(new GameStateChangedEvent(GameState.Playing, GameState.Victory));
                Assert.IsTrue(ceremony.IsCeremonyActive);
            }
            finally
            {
                Object.DestroyImmediate(ceremonyGo);
                Object.DestroyImmediate(heroGo);
                Object.DestroyImmediate(dustGo);
            }
        }
    }
}
