using UnityEngine;
using HappyShoot.Domain.Combat;
using HappyShoot.Domain.Entities;
using HappyShoot.View.Effects;
using HappyShoot.View.Utils;

namespace HappyShoot.View.CharacterMotion
{
    /// <summary>
    /// Phase 7 Stage C unified charm facade owned by HeroCharacterRigView (0-GC).
    /// Coordinates 4-node Verlet secondary physics, living eye expressions, 3-color class dash
    /// choreography, biome-aware footstep dust puffs, and 4s idle charm easter eggs.
    /// </summary>
    public sealed class HeroStageCCharmBundle
    {
        private const float StepDustDistance = 0.72f;

        private readonly HeroSecondaryPhysics _secondaryPhysics = new HeroSecondaryPhysics();
        private readonly HeroEyeExpressionView _eyeExpression = new HeroEyeExpressionView();
        private readonly HeroClassDashChoreographer _dashChoreo = new HeroClassDashChoreographer();
        private readonly HeroIdleCharmController _idleCharm = new HeroIdleCharmController();

        private HeroDualHandRigController _dualHandRig;
        private Color _baseTint = Color.white;
        private Vector3 _staffOrbBaseLocalPos = new Vector3(0f, 0.30f, 0f);
        private float _stepDistanceAccum;
        private bool _wasMoving;
        private Vector2 _lastMoveDir = Vector2.right;
        private float _hurtGraceTimer;

        public HeroSecondaryPhysics SecondaryPhysics => _secondaryPhysics;
        public HeroEyeExpressionView EyeExpression => _eyeExpression;
        public HeroClassDashChoreographer DashChoreo => _dashChoreo;
        public HeroIdleCharmController IdleCharm => _idleCharm;

        public void Initialize(Transform bodyVisualTf, HeroDualHandRigController dualHandRig)
        {
            _dualHandRig = dualHandRig;
            Transform initialEyeParent = dualHandRig != null && dualHandRig.HeadRenderer != null
                ? dualHandRig.HeadRenderer.transform
                : bodyVisualTf;
            _eyeExpression.Initialize(initialEyeParent);
        }

        public void Reset()
        {
            _secondaryPhysics.Reset();
            _eyeExpression.Reset();
            _dashChoreo.Reset();
            _idleCharm.Reset();
            _stepDistanceAccum = 0f;
            _wasMoving = false;
            _hurtGraceTimer = 0f;
            _baseTint = Color.white;
        }

        public void SetBaseTint(Color tint)
        {
            _baseTint = tint;
            ApplyTintedAlpha(_dashChoreo.CurrentBodyAlpha);
        }

        public void TriggerDash(CharacterClassType classType, Vector2 dashDir, float duration, Vector3 worldPos)
        {
            _dashChoreo.TriggerDash(classType, dashDir, duration, worldPos);
        }

        public void TriggerHurt(float duration = 0.40f)
        {
            _hurtGraceTimer = Mathf.Max(_hurtGraceTimer, duration);
            _eyeExpression.TriggerHurt(duration);
        }

        public void TriggerHappy(float duration = 1.65f) => _eyeExpression.TriggerHappy(duration);
        public void SetHealthRatio(float hpRatio) => _eyeExpression.SetHealthRatio(hpRatio);
        public void SetAimDirection(Vector2 aimDir) => _eyeExpression.SetAimDirection(aimDir);

        public void PreComposeUpdate(
            float dt,
            CharacterClassType classType,
            Vector3 worldPos,
            Vector3 deltaMove,
            bool isAttacking,
            bool facingLeft,
            float charScale,
            ref HeroBodyPoseOffset combatPose,
            out SecondaryPhysicsPose secondaryPose,
            out IdleCharmOutput idleCharm,
            out float headDropOffsetY,
            out float bodyAlpha)
        {
            if (_hurtGraceTimer > 0f) _hurtGraceTimer = Mathf.Max(0f, _hurtGraceTimer - dt);

            float moveDist = new Vector2(deltaMove.x, deltaMove.y).magnitude;
            bool isMoving = moveDist > 0.009f;
            if (isMoving) _lastMoveDir = new Vector2(deltaMove.x, deltaMove.y) / moveDist;

            // 1. Class-specific 3-color dash pose & blink hat drop
            HeroBodyPoseOffset dashPose = _dashChoreo.Update(dt, worldPos);
            headDropOffsetY = _dashChoreo.CurrentHeadDropOffsetY;
            bodyAlpha = _dashChoreo.CurrentBodyAlpha;
            if (_dashChoreo.IsActive)
            {
                ComposePose(ref combatPose, in dashPose);
            }

            // 2. 4s Idle Charm easter eggs
            idleCharm = _idleCharm.Update(
                dt,
                classType,
                isMoving,
                isAttacking,
                _dashChoreo.IsActive,
                _hurtGraceTimer > 0f,
                facingLeft);
            if (idleCharm.IsCharming)
            {
                ComposePose(ref combatPose, in idleCharm.BodyPose);
            }

            // 3. 4-node Verlet secondary cloth & headgear physics
            secondaryPose = _secondaryPhysics.Update(
                dt,
                classType,
                deltaMove,
                facingLeft,
                in combatPose,
                _dashChoreo.IsActive,
                _dashChoreo.CurrentDashDir,
                isAttacking);

            // 4. Biome-aware footstep dust & sharp-stop puff
            UpdateFootstepDust(worldPos, moveDist, isMoving, charScale);
        }

        public void PostComposeUpdate(
            float dt,
            CharacterClassType classType,
            HeroSpriteHelper.ViewDirection viewDir,
            bool facingLeft,
            bool isAttacking,
            float charScale,
            float worldY,
            Transform bodyVisualTf,
            Transform weaponPivotTf,
            in IdleCharmOutput idleCharm,
            float bodyAlpha)
        {
            PostComposeUpdate(
                dt, classType, viewDir, facingLeft, isAttacking, charScale, worldY,
                bodyVisualTf, weaponPivotTf, null, in idleCharm, bodyAlpha);
        }

        public void PostComposeUpdate(
            float dt,
            CharacterClassType classType,
            HeroSpriteHelper.ViewDirection viewDir,
            bool facingLeft,
            bool isAttacking,
            float charScale,
            float worldY,
            Transform bodyVisualTf,
            Transform weaponPivotTf,
            SpriteRenderer staffOrbSr,
            in IdleCharmOutput idleCharm,
            float bodyAlpha)
        {
            // Apply Wizard blink translucency cleanly on top of base tint
            ApplyTintedAlpha(bodyAlpha);

            // Apply cute idle weapon flourish & Wizard orb juggling additively (never during active combat!)
            if (idleCharm.IsCharming && !isAttacking)
            {
                if (weaponPivotTf != null)
                {
                    Vector3 lp = weaponPivotTf.localPosition;
                    weaponPivotTf.localPosition = new Vector3(
                        lp.x + idleCharm.WeaponPosOffset.x * charScale,
                        lp.y + idleCharm.WeaponPosOffset.y * charScale,
                        lp.z);
                    weaponPivotTf.localRotation = Quaternion.Euler(0f, 0f, weaponPivotTf.localRotation.eulerAngles.z + idleCharm.WeaponAngleDelta);
                }

                if (staffOrbSr != null && classType == CharacterClassType.Wizard)
                {
                    staffOrbSr.transform.localPosition = new Vector3(
                        _staffOrbBaseLocalPos.x,
                        _staffOrbBaseLocalPos.y + idleCharm.StaffOrbBounceY,
                        0f);
                }
            }
            else if (staffOrbSr != null && classType == CharacterClassType.Wizard)
            {
                staffOrbSr.transform.localPosition = _staffOrbBaseLocalPos;
            }

            // Update living expressive eyes over HeadVisual (or BodyVisual fallback)
            Transform eyeParent = (_dualHandRig != null && _dualHandRig.IsUsingArticulatedParts && _dualHandRig.HeadRenderer != null)
                ? _dualHandRig.HeadRenderer.transform
                : bodyVisualTf;

            _eyeExpression.Update(
                dt,
                classType,
                viewDir,
                facingLeft,
                isAttacking || _dashChoreo.IsActive,
                idleCharm.RequestHappySparkle,
                eyeParent,
                worldY,
                bodyAlpha);
        }

        private void ApplyTintedAlpha(float alphaMul)
        {
            if (_dualHandRig == null) return;
            Color tinted = _baseTint;
            tinted.a = _baseTint.a * Mathf.Clamp01(alphaMul);
            _dualHandRig.ApplyUnifiedTint(tinted);
        }

        private void UpdateFootstepDust(Vector3 worldPos, float moveDist, bool isMoving, float charScale)
        {
            if (!CharacterMotionRuntime.ActiveConfig.EnableFootstepDust || _dashChoreo.IsActive)
            {
                _wasMoving = isMoving;
                return;
            }

            var pool = FootstepDustPoolView.Instance;
            if (pool == null)
            {
                _wasMoving = isMoving;
                return;
            }

            if (isMoving)
            {
                _stepDistanceAccum += moveDist;
                if (_stepDistanceAccum >= StepDustDistance)
                {
                    _stepDistanceAccum -= StepDustDistance;
                    pool.SpawnFootstepDust(worldPos, _lastMoveDir, charScale);
                }
            }
            else if (_wasMoving)
            {
                // Sharp stop landing dust puff
                _stepDistanceAccum = 0f;
                pool.SpawnFootstepDust(worldPos, _lastMoveDir, charScale * 1.15f);
            }

            _wasMoving = isMoving;
        }

        private static void ComposePose(ref HeroBodyPoseOffset dst, in HeroBodyPoseOffset add)
        {
            dst.Offset += add.Offset;
            dst.JumpHeight += add.JumpHeight;
            dst.ScaleMulX *= add.ScaleMulX;
            dst.ScaleMulY *= add.ScaleMulY;
            dst.TiltZ += add.TiltZ;
            dst.BodySpinAngleZ += add.BodySpinAngleZ;
        }
    }
}
