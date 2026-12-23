using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using HappyShoot.Domain.Combat;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Skills;
using HappyShoot.Domain.Spatial;
using HappyShoot.View.CharacterMotion;
using HappyShoot.View.Monsters;
using HappyShoot.View.UI;

namespace HappyShoot.View.Tests
{
    [TestFixture]
    public class Phase7StageFViewTests
    {
        [TearDown]
        public void TearDown()
        {
            CharacterMotionRuntime.ResetToDefault();
        }

        private static MonsterEntity MakeMonster(MonsterType type, float maxHp = 100f)
        {
            var m = new MonsterEntity();
            m.Initialize(1, type.ToString(), maxHp, 2f, 10f, 1, 1, Vector2D.Zero, null, type);
            return m;
        }

        [Test]
        public void MonsterMotionChoreographer_SlimeHopSeparatesShadow_AndBatFlapsWings()
        {
            var rootGo = new GameObject("StageFMonsterRoot");
            var sr = rootGo.AddComponent<SpriteRenderer>();
            var shadowGo = new GameObject("BlobShadow");
            shadowGo.transform.SetParent(rootGo.transform, false);
            shadowGo.transform.localPosition = new Vector3(0f, -0.32f, 0f);
            shadowGo.transform.localScale = new Vector3(1.2f, 0.6f, 1f);
            var shadowSr = shadowGo.AddComponent<SpriteRenderer>();

            try
            {
                var choreo = new MonsterMotionChoreographer();
                choreo.Initialize(rootGo.transform, sr, shadowGo, shadowSr);

                // 1. Slime parabolic hop separates shadow downward cleanly
                var slime = MakeMonster(MonsterType.Slime);
                choreo.OnBind(MonsterType.Slime, shadowGo);
                Assert.IsFalse(choreo.AreWingsActive);
                choreo.UpdateMotion(slime, 0.016f, animTimer: 1.35f, locallyFrozen: false, isHurtJolt: false, baseScale: 1.4f,
                    out float slimeJump, out _, out _, out _);
                Assert.Greater(slimeJump, 0.15f);
                Assert.Less(shadowGo.transform.localPosition.y, -0.35f, "Shadow should stay grounded while Slime hops.");

                // 2. Rebind pooled monster as Bat -> Wing pair activates & flaps!
                var bat = MakeMonster(MonsterType.Bat);
                shadowGo.transform.localPosition = new Vector3(0f, -0.45f, 0f);
                choreo.OnBind(MonsterType.Bat, shadowGo);
                Assert.IsTrue(choreo.AreWingsActive);
                choreo.UpdateMotion(bat, 0.016f, animTimer: 0.50f, locallyFrozen: false, isHurtJolt: false, baseScale: 1.2f,
                    out float batHover, out _, out _, out _);
                Assert.Greater(batHover, 0.05f);
                Assert.Greater(Mathf.Abs(choreo.LastSample.WingAngleDeg), 10f);
            }
            finally
            {
                Object.DestroyImmediate(rootGo);
            }
        }

        [Test]
        public void MonsterMotionChoreographer_BossPartsActivate_AndDangerGlintFiresOnTelegraphOrEnrage()
        {
            var rootGo = new GameObject("StageFBossRoot");
            var sr = rootGo.AddComponent<SpriteRenderer>();
            var shadowGo = new GameObject("BlobShadow");
            shadowGo.transform.SetParent(rootGo.transform, false);
            var shadowSr = shadowGo.AddComponent<SpriteRenderer>();

            try
            {
                var choreo = new MonsterMotionChoreographer();
                choreo.Initialize(rootGo.transform, sr, shadowGo, shadowSr);

                var boss = MakeMonster(MonsterType.BossOblivionEmperor, maxHp: 1000f);
                choreo.OnBind(MonsterType.BossOblivionEmperor, shadowGo);
                Assert.IsTrue(choreo.AreBossPartsActive);

                // Full HP, no telegraph -> no danger glint
                choreo.UpdateMotion(boss, 0.016f, animTimer: 1.0f, false, false, 4.0f, out _, out _, out _, out _);
                Assert.IsFalse(choreo.IsDangerGlintVisible);

                // Explicit attack telegraph -> danger glint lights up!
                choreo.TriggerAttackTelegraph(0.30f);
                choreo.UpdateMotion(boss, 0.016f, animTimer: 1.1f, false, false, 4.0f, out _, out _, out _, out _);
                Assert.IsTrue(choreo.IsDangerGlintVisible);

                // Expire telegraph, drop HP below 50% -> Enrage roar keeps danger glint active!
                choreo.UpdateMotion(boss, 0.50f, animTimer: 1.5f, false, false, 4.0f, out _, out _, out _, out _);
                boss.TakeDamage(600f);
                choreo.UpdateMotion(boss, 0.016f, animTimer: 1.6f, false, false, 4.0f, out _, out _, out _, out _);
                Assert.IsTrue(choreo.IsDangerGlintVisible);
                Assert.Greater(choreo.LastSample.BossEnragePulse, 0f);
            }
            finally
            {
                Object.DestroyImmediate(rootGo);
            }
        }

        [Test]
        public void SkillTuningUiBuilder_RegistersMotionLabTabUnderSystemCategory()
        {
            bool found = false;
            foreach (var def in SkillTuningUiBuilder.AllSkillDefinitions)
            {
                if (def.id == "motion_lab_tuning" && def.cat == "system")
                {
                    found = true;
                    break;
                }
            }
            Assert.IsTrue(found, "motion_lab_tuning must be registered under the system category.");
        }

        [Test]
        public void SkillTuningMotionLabConfigurator_BuildsControlsAndDrivesLiveRigPreview()
        {
            var containerGo = new GameObject("MotionLabContainer", typeof(RectTransform));
            var heroGo = new GameObject("MotionLabHeroRig");
            try
            {
                var rig = heroGo.AddComponent<HeroCharacterRigView>();
                rig.Initialize(CharacterClassType.Warrior, isPlayer: true);

                var cfg = new SkillConfigData();
                var rows = new List<GameObject>();
                SkillTuningMotionLabConfigurator.ConfigureRows(cfg, containerGo.transform, playerView: null, rows.Add, rigOverride: rig);

                Assert.GreaterOrEqual(rows.Count, 30, "Motion Lab should build action bars, sliders, and feature toggles.");

                // Click 0.25x slow-motion button inside Row_MotionLab_Speed
                var speedRow = containerGo.transform.Find("Row_MotionLab_Speed");
                Assert.IsNotNull(speedRow);
                var slowBtn = speedRow.Find("Btn_1")?.GetComponent<Button>();
                Assert.IsNotNull(slowBtn);
                slowBtn.onClick.Invoke();
                Assert.AreEqual(0.25f, CharacterMotionRuntime.ActiveConfig.MotionPlaybackScale, 0.001f);

                // Click Tier 3 Evolved + Legendary Rune preview button inside Row_MotionLab_Evolution
                var evoRow = containerGo.transform.Find("Row_MotionLab_Evolution");
                Assert.IsNotNull(evoRow);
                var tier3Btn = evoRow.Find("Btn_2")?.GetComponent<Button>();
                Assert.IsNotNull(tier3Btn);
                tier3Btn.onClick.Invoke();
                Assert.AreEqual(HeroWeaponTier.Tier3Evolved, rig.WeaponVisualState.Tier);
                Assert.AreEqual(3, rig.EvolutionVisual.CurrentSnapshot.FloatingRuneCount);
            }
            finally
            {
                Object.DestroyImmediate(heroGo);
                Object.DestroyImmediate(containerGo);
            }
        }
    }
}
