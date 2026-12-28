using UnityEngine;
using HappyShoot.Domain.Combat;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Skills;

namespace HappyShoot.View.CharacterMotion
{
    /// <summary>
    /// Warrior combat choreography & SlashRibbonMesh attachment strategy for HeroCharacterRigView.
    /// </summary>
    public sealed class WarriorRigStrategy : IHeroCombatChoreographer
    {
        private readonly WarriorCombatChoreographer _choreo = new WarriorCombatChoreographer();
        private ProceduralSlashRibbonMesh _slashRibbon;
        private bool _cachedSmearActive;

        public CharacterClassType SupportedClass => CharacterClassType.Warrior;

        public void AttachVisuals(in HeroRigAttachmentContext ctx)
        {
            var ribbonGo = new GameObject("SlashRibbonMesh");
            ribbonGo.transform.SetParent(ctx.RootTransform, false);
            ribbonGo.transform.localPosition = Vector3.zero;
            _slashRibbon = ribbonGo.AddComponent<ProceduralSlashRibbonMesh>();
            _slashRibbon.EnsureInitialized();
            _choreo.Initialize(_slashRibbon);
        }

        public void SetActiveClassVisuals(bool isActive)
        {
            if (!isActive)
            {
                _cachedSmearActive = false;
                _slashRibbon?.ClearImmediate();
            }
        }

        public void SyncInfusion(ElementalWeaponInfusionView infusion)
        {
            if (infusion == null) return;
            bool hasRibbon = infusion.TryGetRibbonColors(out Color infIn, out Color infOut);
            _choreo.SetInfusionRibbonColors(hasRibbon, infIn, infOut);
        }

        public void ApplyIdleCharmOverlay(in IdleCharmOutput idleCharm, bool isAttacking)
        {
            // Warrior has no dedicated idle attachment beyond shared weapon flourish.
        }

        public void TriggerAnticipation(string skillId, Vector2 aimDir, float leadSeconds)
        {
            _choreo.TriggerAnticipation(skillId, aimDir, leadSeconds);
        }

        public bool TriggerSkillAction(in HeroSkillActionRequest req, out HeroDustWindRequest dustWind)
        {
            dustWind = HeroDustWindRequest.None;
            switch (req.SkillId)
            {
                case SkillIds.Slash:
                case SkillIds.BloodEater:
                {
                    bool isBlood = req.IsEvolved || req.SkillId == SkillIds.BloodEater;
                    float dirDeg = Mathf.Atan2(req.AimDir.y, req.AimDir.x) * Mathf.Rad2Deg;
                    _choreo.TriggerSlash(dirDeg, req.ArcAngleDeg, req.Radius, isBlood, req.EmitCameraFeedback);
                    float rad = dirDeg * Mathf.Deg2Rad;
                    dustWind = new HeroDustWindRequest(
                        new Vector2(Mathf.Cos(rad), Mathf.Sin(rad)),
                        Mathf.Max(4.5f, req.Radius * 1.8f),
                        isBlood ? 8.5f : 5.5f);
                    return true;
                }

                case SkillIds.GroundStomp:
                case SkillIds.Earthshaker:
                {
                    bool isEarthshaker = req.IsEvolved || req.SkillId == SkillIds.Earthshaker;
                    _choreo.TriggerGroundStomp(req.AimDir, isEarthshaker);
                    dustWind = new HeroDustWindRequest(
                        req.AimDir,
                        isEarthshaker ? 9.0f : 6.8f,
                        isEarthshaker ? 11.0f : 8.0f);
                    return true;
                }

                case SkillIds.Whirlwind:
                case SkillIds.TempestWhirlwind:
                {
                    bool isTempest = req.IsEvolved || req.SkillId == SkillIds.TempestWhirlwind;
                    _choreo.TriggerWhirlwind(isTempest);
                    dustWind = new HeroDustWindRequest(
                        Vector2.zero,
                        isTempest ? 8.5f : 6.5f,
                        isTempest ? 10.0f : 7.0f);
                    return true;
                }

                default:
                    return false;
            }
        }

        public void UpdatePose(in HeroCombatUpdateContext ctx, out HeroCombatUpdateResult result)
        {
            result = HeroCombatUpdateResult.Identity;
            result.BodyPose = _choreo.UpdateAndApplyWeapon(
                ctx.DeltaTime,
                ctx.CharScale,
                ctx.LocomotionHop,
                ctx.VisualFacingLeft,
                ctx.WeaponPivot,
                ctx.WeaponVisual,
                ctx.WeaponRenderer,
                ctx.WorldY);
            result.IsActivelyAttacking = _choreo.IsActivelyAttacking;

            bool wantSmear = CharacterMotionRuntime.ActiveConfig.EnableWeaponSmearFrames && _choreo.IsPeakSmearFrame;
            if (wantSmear != _cachedSmearActive)
            {
                _cachedSmearActive = wantSmear;
                result.RequestWeaponSpriteRefresh = true;
                result.RequestedSmear = wantSmear;
                result.RequestedBloodSmear = _choreo.IsBloodEaterSwing || ctx.WeaponVisualState.IsBloodEater;
            }
        }

        public void Reset()
        {
            _cachedSmearActive = false;
            _choreo.Reset();
        }
    }
}
