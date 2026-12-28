using UnityEngine;
using HappyShoot.Domain.Combat;
using HappyShoot.Domain.Entities;

namespace HappyShoot.View.CharacterMotion
{
    /// <summary>
    /// Unified zero-GC Stage D + Stage E per-rig visual coordinator owned by HeroCharacterRigView.
    /// Consolidates Visual Evolution, Elemental Weapon Infusion, Stage D Ceremony/Tag-In actions,
    /// 2.5D Dynamic Shadow, and HeroChibiUnlit Shader MaterialPropertyBlock updates so HeroCharacterRigView
    /// stays cleanly modular and well under the 500-line guardrail.
    /// </summary>
    public sealed class HeroStageDEVisualCoordinator
    {
        private readonly HeroVisualEvolutionController _evolutionVisual = new HeroVisualEvolutionController();
        private readonly ElementalWeaponInfusionView _weaponInfusion = new ElementalWeaponInfusionView();
        private readonly HeroStageDActionAnimator _stageDAction = new HeroStageDActionAnimator();
        private readonly HeroDynamicShadowView _dynamicShadow = new HeroDynamicShadowView();
        private readonly HeroChibiShaderController _shaderController = new HeroChibiShaderController();

        public HeroVisualEvolutionController EvolutionVisual => _evolutionVisual;
        public ElementalWeaponInfusionView WeaponInfusion => _weaponInfusion;
        public HeroStageDActionAnimator StageDAction => _stageDAction;
        public HeroDynamicShadowView DynamicShadow => _dynamicShadow;
        public HeroChibiShaderController ShaderController => _shaderController;

        public void Initialize(
            Transform rootTf,
            Transform weaponPivotTf,
            GameObject shadowGo,
            SpriteRenderer shadowSr,
            SpriteRenderer bodySr,
            HeroDualHandRigController dualHandRig,
            SpriteRenderer weaponSr)
        {
            _evolutionVisual.Initialize(rootTf, weaponPivotTf);
            _weaponInfusion.Initialize(weaponPivotTf);
            _dynamicShadow.Initialize(shadowGo, shadowSr);
            _shaderController.ApplyMaterialToRig(bodySr, dualHandRig, weaponSr);
        }

        public void Reset(float charScale = 1.0f)
        {
            _evolutionVisual.Reset();
            _weaponInfusion.Reset();
            _stageDAction.Reset();
            _dynamicShadow.Reset(charScale);
            _shaderController.Reset();
        }

        public void SetEvolutionSnapshot(in HeroEvolutionVisualSnapshot snapshot, CharacterClassType classType, Vector3 worldPos)
        {
            _evolutionVisual.SetSnapshot(in snapshot, classType, worldPos);
        }

        public void TriggerElementalInfusion(WeaponInfusionElement element, float duration = 4.0f)
        {
            _weaponInfusion.TriggerInfusion(element, duration);
        }

        public void TriggerStageDPose(HeroCeremonyPoseType poseType, float duration = -1f)
        {
            _stageDAction.TriggerPose(poseType, duration);
        }

        public void SyncCombatInfusion(IHeroCombatChoreographer strategy)
        {
            strategy?.SyncInfusion(_weaponInfusion);
        }

        public void SyncCombatInfusions(WarriorCombatChoreographer warriorChoreo, RangerCombatChoreographer rangerChoreo)
        {
            bool hasRibbon = _weaponInfusion.TryGetRibbonColors(out Color infIn, out Color infOut);
            warriorChoreo?.SetInfusionRibbonColors(hasRibbon, infIn, infOut);

            bool hasArrow = _weaponInfusion.TryGetWeaponAccentColor(out Color arrowCol);
            rangerChoreo?.SetInfusionArrowTint(hasArrow, arrowCol);
        }

        public void EvaluateAndComposeStageD(
            float dt,
            CharacterClassType classType,
            bool visualFacingLeft,
            HeroStageCCharmBundle charmBundle,
            ref HeroBodyPoseOffset combatPose,
            out Vector2 stageDWeaponOffset,
            out float stageDWeaponAngle,
            out bool stageDFocus)
        {
            _stageDAction.Evaluate(
                dt,
                classType,
                visualFacingLeft,
                out var stageDPose,
                out stageDWeaponOffset,
                out stageDWeaponAngle,
                out bool stageDHappy,
                out stageDFocus);

            if (_stageDAction.IsActive)
            {
                combatPose.Offset += stageDPose.Offset;
                combatPose.JumpHeight += stageDPose.JumpHeight;
                combatPose.ScaleMulX *= stageDPose.ScaleMulX;
                combatPose.ScaleMulY *= stageDPose.ScaleMulY;
                combatPose.TiltZ += stageDPose.TiltZ;
                combatPose.BodySpinAngleZ += stageDPose.BodySpinAngleZ;
                if (stageDHappy) charmBundle.TriggerHappy(0.15f);
            }
        }

        public void ApplyStageDWeaponOverlay(Transform weaponPivotTf, bool isActivelyAttacking, float charScale, Vector2 wOffset, float wAngle)
        {
            if (!_stageDAction.IsActive || isActivelyAttacking || weaponPivotTf == null) return;
            Vector3 wp = weaponPivotTf.localPosition;
            weaponPivotTf.localPosition = new Vector3(
                wp.x + wOffset.x * charScale,
                wp.y + wOffset.y * charScale,
                wp.z);
            weaponPivotTf.localRotation = Quaternion.Euler(0f, 0f, weaponPivotTf.localRotation.eulerAngles.z + wAngle);
        }

        public void UpdateDynamicShadow(float totalJumpHeight, float charScale, float bodyAlpha, float landingSquashBoost = 0f)
        {
            _dynamicShadow.UpdateShadow(totalJumpHeight, charScale, bodyAlpha, landingSquashBoost);
        }

        public void PostUpdateVisuals(
            float dt,
            CharacterClassType classType,
            Vector3 deltaMove,
            bool isDashing,
            bool isAttacking,
            float charScale,
            float worldY,
            float bodyAlpha,
            SpriteRenderer bodySr,
            HeroDualHandRigController dualHandRig,
            SpriteRenderer weaponSr)
        {
            _evolutionVisual.Update(dt, charScale, worldY, bodyAlpha);
            _weaponInfusion.Update(dt, charScale, worldY);
            _shaderController.UpdateShaderProperties(
                dt,
                classType,
                deltaMove,
                isDashing,
                isAttacking,
                _evolutionVisual.CurrentSnapshot,
                _weaponInfusion.ActiveElement,
                bodySr,
                dualHandRig,
                weaponSr);
        }
    }
}
