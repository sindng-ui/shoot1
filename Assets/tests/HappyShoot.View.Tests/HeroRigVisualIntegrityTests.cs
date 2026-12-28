using System;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using HappyShoot.Domain.Combat;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.Spatial;
using HappyShoot.View.CharacterMotion;
using HappyShoot.View.Companion;
using HappyShoot.View.Player;
using HappyShoot.View.Utils;

namespace HappyShoot.View.Tests
{
    [TestFixture]
    public class HeroRigVisualIntegrityTests
    {
        private static readonly int ShearXyId = Shader.PropertyToID("_ShearXY");
        private static readonly int ShearPivotWsId = Shader.PropertyToID("_ShearPivotWS");

        private readonly List<GameObject> _createdObjects = new List<GameObject>();

        [TearDown]
        public void TearDown()
        {
            for (int i = _createdObjects.Count - 1; i >= 0; i--)
            {
                if (_createdObjects[i] != null) UnityEngine.Object.DestroyImmediate(_createdObjects[i]);
            }
            _createdObjects.Clear();
            CharacterMotionRuntime.ResetToDefault();
        }

        private GameObject Track(GameObject go)
        {
            if (go != null) _createdObjects.Add(go);
            return go;
        }

        [Test]
        public void HeroChibiUnlit_DeclaresDisableBatchingAndWorldPivotShearProperties()
        {
            string repoRoot = ResolveRepoRoot();
            Assert.IsNotNull(repoRoot, "Repository root containing HeroChibiUnlit.shader must resolve.");

            string shaderPath = Path.Combine(repoRoot, "Assets", "Resources", "Shaders", "HeroChibiUnlit.shader");
            string src = File.ReadAllText(shaderPath);

            StringAssert.Contains("\"DisableBatching\"=\"True\"", src,
                "HeroChibiUnlit must declare DisableBatching=True so URP 2D dynamic batching never bakes world coords into positionOS.");
            StringAssert.Contains("_ShearPivotWS", src,
                "HeroChibiUnlit must declare _ShearPivotWS for batching-immune pivot-relative shear.");
            StringAssert.Contains("TransformObjectToWorld", src,
                "HeroChibiUnlit vertex shader must transform to world space before applying pivot-relative shear.");
            StringAssert.Contains("clamp(shearArm", src,
                "HeroChibiUnlit must clamp shear lever arm to prevent vertex detachment.");

            HeroChibiShaderController.ClearSharedCacheForTests();
            Material sharedMat = HeroChibiShaderController.GetSharedHeroMaterial();
            Assert.IsNotNull(sharedMat, "Shared HeroChibiUnlit material must load.");
            Assert.AreEqual("HappyShoot/HeroChibiUnlit", sharedMat.shader.name);
            Assert.IsTrue(sharedMat.shader.isSupported, "HeroChibiUnlit must compile and be supported on URP.");
        }

        [Test]
        public void HeroChibiShaderController_SyncsWorldPivotAcrossBodyHeadCape_FarFromOrigin()
        {
            var go = Track(new GameObject("WizardFarOriginRig"));
            go.transform.position = new Vector3(-35f, -20f, 0f);
            var rig = go.AddComponent<HeroCharacterRigView>();
            rig.Initialize(CharacterClassType.Wizard, isPlayer: true);

            rig.UpdateTopDown(0.02f, new Vector3(0f, -0.10f, 0f), HeroSpriteHelper.ViewDirection.Front, false, -20f);

            Vector3 expectedPivot = rig.BodyVisualTransform.position;
            var block = new MaterialPropertyBlock();

            AssertPivotSynced(rig.BodyRenderer, block, expectedPivot, expectShearYNegative: true, "BodyRenderer");
            AssertPivotSynced(rig.DualHandRig.HeadRenderer, block, expectedPivot, expectShearYNegative: true, "HeadRenderer");
            AssertPivotSynced(rig.DualHandRig.CapeRenderer, block, expectedPivot, expectShearYNegative: true, "CapeRenderer");

            AssertNoShear(rig.WeaponRenderer, block, "WeaponRenderer");
            AssertNoShear(rig.DualHandRig.FootLeftRenderer, block, "FootLeftRenderer");
            AssertNoShear(rig.DualHandRig.HandFrontRenderer, block, "HandFrontRenderer");

            // Move far away while keeping identical constant velocity -> dirty check MUST still update _ShearPivotWS!
            go.transform.position = new Vector3(120f, -85f, 0f);
            rig.UpdateTopDown(0.02f, new Vector3(0f, -0.10f, 0f), HeroSpriteHelper.ViewDirection.Front, false, -85f);

            Vector3 movedPivot = rig.BodyVisualTransform.position;
            AssertPivotSynced(rig.BodyRenderer, block, movedPivot, expectShearYNegative: true, "MovedBodyRenderer");
            AssertPivotSynced(rig.DualHandRig.HeadRenderer, block, movedPivot, expectShearYNegative: true, "MovedHeadRenderer");
            AssertPivotSynced(rig.DualHandRig.CapeRenderer, block, movedPivot, expectShearYNegative: true, "MovedCapeRenderer");

            // Disabling shader resets both _ShearXY and _ShearPivotWS cleanly
            CharacterMotionRuntime.ActiveConfig.EnableHeroChibiShader = false;
            rig.UpdateTopDown(0.02f, new Vector3(0f, -0.10f, 0f), HeroSpriteHelper.ViewDirection.Front, false, -85f);

            AssertNoShear(rig.BodyRenderer, block, "DisabledBodyRenderer");
            AssertNoShear(rig.DualHandRig.HeadRenderer, block, "DisabledHeadRenderer");
            AssertNoShear(rig.DualHandRig.CapeRenderer, block, "DisabledCapeRenderer");
        }

        [Test]
        public void CompanionLocomotionHelper_Hysteresis_Separation_Smoothing_AndFacingDeadzone()
        {
            // 1. Melee chase hysteresis around 1.5m prevents 30-60Hz stop/start chattering
            Assert.IsFalse(CompanionLocomotionHelper.EvaluateMeleeChase(wasChasing: false, distToTarget: 1.50f));
            Assert.IsTrue(CompanionLocomotionHelper.EvaluateMeleeChase(wasChasing: false, distToTarget: 1.66f));
            Assert.IsTrue(CompanionLocomotionHelper.EvaluateMeleeChase(wasChasing: true, distToTarget: 1.50f));
            Assert.IsTrue(CompanionLocomotionHelper.EvaluateMeleeChase(wasChasing: true, distToTarget: 1.30f));
            Assert.IsFalse(CompanionLocomotionHelper.EvaluateMeleeChase(wasChasing: true, distToTarget: 1.20f));
            Assert.IsFalse(CompanionLocomotionHelper.EvaluateMeleeChase(wasChasing: false, distToTarget: 1.50f));

            // 2. Smooth velocity ramping accelerates gradually and decelerates to zero without overshoot
            Vector2 velocity = Vector2.zero;
            Vector3 pos = Vector3.zero;
            Vector3 target = new Vector3(0.4f, 0f, 0f);
            pos = CompanionLocomotionHelper.StepSmoothedPosition(pos, target, shouldMoveToTarget: true, moveSpeed: 5f, dt: 0.02f, Vector2.zero, ref velocity);
            Assert.Greater(velocity.x, 0.1f);
            Assert.Less(velocity.x, 5.0f, "First frame must ramp smoothly instead of snapping to full speed.");

            for (int i = 0; i < 60; i++)
            {
                pos = CompanionLocomotionHelper.StepSmoothedPosition(pos, target, shouldMoveToTarget: true, moveSpeed: 5f, dt: 0.02f, Vector2.zero, ref velocity);
            }
            Assert.LessOrEqual(pos.x, target.x + 0.001f, "Smoothed arrival must never overshoot target.");

            for (int i = 0; i < 40; i++)
            {
                pos = CompanionLocomotionHelper.StepSmoothedPosition(pos, pos, shouldMoveToTarget: false, moveSpeed: 5f, dt: 0.02f, Vector2.zero, ref velocity);
            }
            Assert.AreEqual(0f, velocity.magnitude, 0.001f, "Velocity must decay cleanly to zero when stopping.");

            // 3. Facing X-axis deadzone preserves horizontal flip during straight vertical walks
            CompanionLocomotionHelper.ResolveFacing(new Vector3(0.01f, -0.10f, 0f), Vector3.zero, null, currentFacingLeft: true, out var downDir, out bool keptLeft);
            Assert.AreEqual(HeroSpriteHelper.ViewDirection.Front, downDir);
            Assert.IsTrue(keptLeft, "Tiny X noise within deadzone must preserve previous facing.");

            CompanionLocomotionHelper.ResolveFacing(new Vector3(0.08f, -0.10f, 0f), Vector3.zero, null, currentFacingLeft: true, out _, out bool flippedRight);
            Assert.IsFalse(flippedRight, "Clear rightward delta beyond deadzone must flip right.");

            // 4. O(1) separation pushes overlapping companions/leader apart deterministically and clamps to MaxSeparationRatio
            var playerGo = Track(new GameObject("SepPlayer"));
            var playerView = playerGo.AddComponent<PlayerView>();
            var mgrGo = Track(new GameObject("SepManager"));
            var mgr = mgrGo.AddComponent<CompanionManagerView>();
            mgr.Initialize(playerView, null, null, playerView.EventBus, null);
            mgr.SetWarriorActive(true);
            mgr.SetRangerActive(true);

            Vector3 overlapPos = new Vector3(10f, 10f, 0f);
            playerGo.transform.position = overlapPos;
            mgr.WarriorView.transform.position = overlapPos;
            mgr.RangerView.transform.position = overlapPos;

            Vector2 sep = CompanionLocomotionHelper.ComputeSeparationVelocity(overlapPos, overlapPos, mgr.WarriorView, mgr, maxSpeed: 5f);
            Assert.IsTrue(float.IsFinite(sep.x) && float.IsFinite(sep.y));
            Assert.Greater(sep.magnitude, 0.1f, "Overlapping companion must receive non-zero deterministic separation.");
            Assert.LessOrEqual(sep.magnitude, 5f * CompanionLocomotionHelper.MaxSeparationRatio + 0.001f);
        }

        [Test]
        public void CompanionView_WarpOver18m_SyncsEntityPositionAndResetsLocomotion()
        {
            var playerGo = Track(new GameObject("WarpPlayer"));
            var playerView = playerGo.AddComponent<PlayerView>();

            var compGo = Track(new GameObject("WarpWarrior"));
            compGo.transform.position = Vector3.zero;
            var compEntity = new CompanionEntity(CompanionType.Warrior, playerView.Entity, Vector2D.Zero, playerView.EventBus);
            var compView = compGo.AddComponent<CompanionView>();
            compView.Initialize(compEntity, playerView, null, null, playerView.EventBus);

            // First nudge velocity non-zero via small offset
            playerGo.transform.position = new Vector3(6f, 0f, 0f);
            compView.TickMovementForTests(0.02f);
            Assert.Greater(compView.CurrentVelocity.magnitude, 0.05f);

            // Now move player >18m away to trigger emergency warp
            playerGo.transform.position = new Vector3(25f, -15f, 0f);
            compView.TickMovementForTests(0.016f);

            float distErr = Vector2.Distance(
                new Vector2(compView.Entity.Position.X, compView.Entity.Position.Y),
                new Vector2(compView.transform.position.x, compView.transform.position.y));
            Assert.Less(distErr, 0.001f, "Emergency >18m warp must synchronize Entity.Position immediately.");
            Assert.AreEqual(Vector2.zero, compView.CurrentVelocity, "Emergency warp must reset locomotion velocity.");
            Assert.IsFalse(compView.IsMeleeChasing, "Emergency warp must reset melee chase state.");
        }

        private static void AssertPivotSynced(
            SpriteRenderer sr,
            MaterialPropertyBlock block,
            Vector3 expectedPivot,
            bool expectShearYNegative,
            string label)
        {
            Assert.IsNotNull(sr, $"{label} must exist.");
            sr.GetPropertyBlock(block);
            Vector4 pivot = block.GetVector(ShearPivotWsId);
            Vector4 shear = block.GetVector(ShearXyId);

            Assert.AreEqual(1f, pivot.z, 0.001f, $"{label} _ShearPivotWS.z must be enabled (1.0) while shearing.");
            Assert.AreEqual(expectedPivot.x, pivot.x, 0.01f, $"{label} _ShearPivotWS.x must match world pivot.");
            Assert.AreEqual(expectedPivot.y, pivot.y, 0.01f, $"{label} _ShearPivotWS.y must match world pivot.");
            if (expectShearYNegative)
            {
                Assert.Less(shear.y, -0.005f, $"{label} _ShearXY.y must reflect downward movement.");
            }
        }

        private static void AssertNoShear(SpriteRenderer sr, MaterialPropertyBlock block, string label)
        {
            Assert.IsNotNull(sr, $"{label} must exist.");
            sr.GetPropertyBlock(block);
            Vector4 pivot = block.GetVector(ShearPivotWsId);
            Vector4 shear = block.GetVector(ShearXyId);

            Assert.AreEqual(0f, shear.x, 0.0001f, $"{label} _ShearXY.x must be zero.");
            Assert.AreEqual(0f, shear.y, 0.0001f, $"{label} _ShearXY.y must be zero.");
            Assert.AreEqual(0f, pivot.z, 0.0001f, $"{label} _ShearPivotWS.z must be zero.");
        }

        private static string ResolveRepoRoot()
        {
            string dir = Directory.GetCurrentDirectory();
            for (int depth = 0; depth <= 6 && !string.IsNullOrEmpty(dir); depth++)
            {
                if (File.Exists(Path.Combine(dir, "Assets", "Resources", "Shaders", "HeroChibiUnlit.shader")))
                {
                    return dir;
                }
                dir = Directory.GetParent(dir)?.FullName;
            }
            return null;
        }
    }
}
