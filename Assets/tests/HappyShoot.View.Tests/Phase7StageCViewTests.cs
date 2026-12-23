using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using HappyShoot.Domain.Combat;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Events;
using HappyShoot.View.CharacterMotion;
using HappyShoot.View.Effects;
using HappyShoot.View.UI;
using HappyShoot.View.Utils;

namespace HappyShoot.View.Tests
{
    [TestFixture]
    public class Phase7StageCViewTests
    {
        [TearDown]
        public void TearDown()
        {
            CharacterMotionRuntime.ResetToDefault();
        }

        [Test]
        public void HeroEyeExpressionView_GeneratesPointSpritesForAllClassesAndExpressions()
        {
            var classes = new[] { CharacterClassType.Warrior, CharacterClassType.Wizard, CharacterClassType.Ranger };
            var states = new[]
            {
                HeroExpressionState.Normal,
                HeroExpressionState.AttackFocus,
                HeroExpressionState.Hurt,
                HeroExpressionState.LowHp,
                HeroExpressionState.Happy
            };

            for (int c = 0; c < classes.Length; c++)
            {
                Sprite blinkSp = HeroEyeExpressionView.GetExpressionSprite(classes[c], HeroExpressionState.Normal, isBlinking: true);
                Assert.IsNotNull(blinkSp);
                Assert.AreEqual(FilterMode.Point, blinkSp.texture.filterMode);

                for (int s = 0; s < states.Length; s++)
                {
                    Sprite sp = HeroEyeExpressionView.GetExpressionSprite(classes[c], states[s], isBlinking: false);
                    Assert.IsNotNull(sp, $"Missing eye sprite for {classes[c]} {states[s]}");
                    Assert.AreEqual(FilterMode.Point, sp.texture.filterMode);
                }
            }
        }

        [Test]
        public void HeroEyeExpressionView_HidesEyesOnBackViews_AndShowsOnFrontSide()
        {
            var go = new GameObject("StageCEyeRigTest");
            try
            {
                var rig = go.AddComponent<HeroCharacterRigView>();
                rig.Initialize(CharacterClassType.Wizard, isPlayer: true);

                rig.UpdateTopDown(0.016f, Vector3.zero, HeroSpriteHelper.ViewDirection.Front, false, 0f);
                Assert.IsTrue(rig.StageCCharm.EyeExpression.IsEyeOverlayVisible, "Eyes must be visible on Front.");

                rig.UpdateTopDown(0.016f, Vector3.zero, HeroSpriteHelper.ViewDirection.Side, false, 0f);
                Assert.IsTrue(rig.StageCCharm.EyeExpression.IsEyeOverlayVisible, "Eyes must be visible on Side.");

                rig.UpdateTopDown(0.016f, Vector3.zero, HeroSpriteHelper.ViewDirection.Back, false, 0f);
                Assert.IsFalse(rig.StageCCharm.EyeExpression.IsEyeOverlayVisible, "Eyes must hide on Back.");

                rig.UpdateTopDown(0.016f, Vector3.zero, HeroSpriteHelper.ViewDirection.BackDiagonal, false, 0f);
                Assert.IsFalse(rig.StageCCharm.EyeExpression.IsEyeOverlayVisible, "Eyes must hide on BackDiagonal.");
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void HeroCharacterRigView_StageC_DashExpressionsAndIdleCharmTickCleanlyForAll3Classes()
        {
            var dustGo = new GameObject("StageCDustPoolTest");
            var dustPool = dustGo.AddComponent<FootstepDustPoolView>();
            dustPool.Initialize();

            var classes = new[] { CharacterClassType.Warrior, CharacterClassType.Wizard, CharacterClassType.Ranger };
            try
            {
                for (int c = 0; c < classes.Length; c++)
                {
                    var heroGo = new GameObject($"StageCHero_{classes[c]}");
                    try
                    {
                        var rig = heroGo.AddComponent<HeroCharacterRigView>();
                        rig.Initialize(classes[c], isPlayer: true);

                        // Move & sudden stop (Verlet physics + footstep dust)
                        for (int i = 0; i < 20; i++)
                        {
                            rig.UpdateTopDown(0.02f, new Vector3(0.12f, 0f, 0f), HeroSpriteHelper.ViewDirection.Side, false, 0f);
                        }
                        rig.UpdateTopDown(0.02f, Vector3.zero, HeroSpriteHelper.ViewDirection.Front, false, 0f);

                        // 3-color Dash choreography
                        rig.TriggerDashVisual(Vector2.right, 0.20f);
                        for (int i = 0; i < 16; i++)
                        {
                            rig.UpdateTopDown(0.02f, new Vector3(0.15f, 0f, 0f), HeroSpriteHelper.ViewDirection.Side, false, 0f);
                        }

                        // Expressions: LowHp -> Happy -> Hurt priority checks
                        rig.SetHealthRatio(0.20f);
                        rig.UpdateTopDown(0.016f, Vector3.zero, HeroSpriteHelper.ViewDirection.Front, false, 0f);
                        Assert.AreEqual(HeroExpressionState.LowHp, rig.StageCCharm.EyeExpression.CurrentExpression);

                        rig.TriggerHappyExpression(1.0f);
                        rig.UpdateTopDown(0.016f, Vector3.zero, HeroSpriteHelper.ViewDirection.Front, false, 0f);
                        Assert.AreEqual(HeroExpressionState.Happy, rig.StageCCharm.EyeExpression.CurrentExpression);

                        rig.TriggerHurtExpression(0.25f);
                        rig.UpdateTopDown(0.016f, Vector3.zero, HeroSpriteHelper.ViewDirection.Front, false, 0f);
                        Assert.AreEqual(HeroExpressionState.Hurt, rig.StageCCharm.EyeExpression.CurrentExpression);

                        // Clear hurt & settle idle for 4.5s -> Idle Charm triggers!
                        rig.SetHealthRatio(1.0f);
                        for (int i = 0; i < 100; i++)
                        {
                            rig.UpdateTopDown(0.05f, Vector3.zero, HeroSpriteHelper.ViewDirection.Front, false, 0f);
                        }
                        Assert.IsTrue(rig.StageCCharm.IdleCharm.IsCharming, $"{classes[c]} should enter idle charm after 4s idle.");
                    }
                    finally
                    {
                        Object.DestroyImmediate(heroGo);
                    }
                }
            }
            finally
            {
                Object.DestroyImmediate(dustGo);
            }
        }

        [Test]
        public void FootstepDustPoolView_Prewarms32Slots_AndRecyclesWithoutGrowing()
        {
            var go = new GameObject("DustPoolCapTest");
            try
            {
                var pool = go.AddComponent<FootstepDustPoolView>();
                pool.Initialize();
                Assert.AreEqual(FootstepDustPoolView.PoolCapacity, pool.TotalCreated);

                for (int i = 0; i < 60; i++)
                {
                    pool.SpawnFootstepDust(new Vector3(i * 0.1f, 0f, 0f), Vector2.right, 1.0f);
                }
                pool.SpawnBurstDust(Vector3.zero, Vector2.up, Color.yellow, count: 6, speed: 2f, scale: 1f, useSpark: true);
                pool.SpawnRingPulse(Vector3.zero, Color.magenta, 0.4f, 1.5f, 0.2f);

                Assert.AreEqual(FootstepDustPoolView.PoolCapacity, pool.TotalCreated, "Pool must never exceed 32 prewarmed slots.");
                Assert.LessOrEqual(pool.ActiveCount, FootstepDustPoolView.PoolCapacity);

                // Tick past lifetime -> all return to inactive pool cleanly
                for (int i = 0; i < 30; i++) pool.Tick(0.05f);
                Assert.AreEqual(0, pool.ActiveCount, "Expired puffs must return cleanly to pool.");

                // Verify distinct biome colors
                Assert.AreNotEqual(
                    FootstepDustPoolView.ResolveBiomeDustColor(GameAct.Act1),
                    FootstepDustPoolView.ResolveBiomeDustColor(GameAct.Act3));
                Assert.AreNotEqual(
                    FootstepDustPoolView.ResolveBiomeDustColor(GameAct.Act3),
                    FootstepDustPoolView.ResolveBiomeDustColor(GameAct.Act4));
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void MainMenuHeroPreviewAnimator_InitializesCleanly_AndCreatesEyeOverlayWhenUnlocked()
        {
            var go = new GameObject("MenuPreviewTest", typeof(RectTransform));
            try
            {
                var rt = go.GetComponent<RectTransform>();
                rt.sizeDelta = new Vector2(150f, 150f);
                go.AddComponent<Image>();

                var anim = go.AddComponent<MainMenuHeroPreviewAnimator>();
                anim.Initialize(CharacterClassType.Wizard, isUnlocked: true, phaseOffset: 0.5f);
                anim.TriggerHappyBounce(1.0f);

                Assert.IsNotNull(go.transform.Find("PreviewEyeOverlay"), "Unlocked menu preview should create PreviewEyeOverlay.");
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }
    }
}
