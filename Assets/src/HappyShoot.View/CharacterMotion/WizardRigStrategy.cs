using UnityEngine;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Skills;
using HappyShoot.View.Config;
using HappyShoot.View.Utils;

namespace HappyShoot.View.CharacterMotion
{
    /// <summary>
    /// Wizard combat choreography & living StaffOrbVisual attachment strategy for HeroCharacterRigView.
    /// Preserves WizardWeaponPlacementHelper.CalculatePlacement contract 100% (15 View tests intact).
    /// </summary>
    public sealed class WizardRigStrategy : IHeroCombatChoreographer
    {
        private static readonly Vector3 StaffOrbBaseLocalPos = new Vector3(0f, 0.30f, 0f);

        private readonly WizardCombatChoreographer _choreo = new WizardCombatChoreographer();
        private SpriteRenderer _staffOrbSr;

        public CharacterClassType SupportedClass => CharacterClassType.Wizard;
        public SpriteRenderer StaffOrbRenderer => _staffOrbSr;

        public void AttachVisuals(in HeroRigAttachmentContext ctx)
        {
            var orbGo = new GameObject("StaffOrbVisual");
            orbGo.transform.SetParent(ctx.WeaponVisual, false);
            orbGo.transform.localPosition = StaffOrbBaseLocalPos;
            _staffOrbSr = orbGo.AddComponent<SpriteRenderer>();
            _staffOrbSr.sortingOrder = 18;
            _staffOrbSr.sprite = WizardCombatChoreographer.GetOrCreateStaffOrbSprite();
            SortingLayerHelper.ApplyActorYSort(_staffOrbSr, ctx.RootTransform.position.y, 2);
            orbGo.SetActive(false);
        }

        public void SetActiveClassVisuals(bool isActive)
        {
            if (_staffOrbSr != null)
            {
                _staffOrbSr.gameObject.SetActive(isActive);
                if (!isActive) _staffOrbSr.transform.localPosition = StaffOrbBaseLocalPos;
            }
        }

        public void SyncInfusion(ElementalWeaponInfusionView infusion)
        {
            // Wizard staff orb uses spell element coloring from WizardCombatChoreographer.
        }

        public void ApplyIdleCharmOverlay(in IdleCharmOutput idleCharm, bool isAttacking)
        {
            if (_staffOrbSr == null) return;
            if (idleCharm.IsCharming && !isAttacking)
            {
                _staffOrbSr.transform.localPosition = new Vector3(
                    StaffOrbBaseLocalPos.x,
                    StaffOrbBaseLocalPos.y + idleCharm.StaffOrbBounceY,
                    0f);
            }
            else
            {
                _staffOrbSr.transform.localPosition = StaffOrbBaseLocalPos;
            }
        }

        public void TriggerAnticipation(string skillId, Vector2 aimDir, float leadSeconds)
        {
            _choreo.TriggerAnticipation(skillId, aimDir, leadSeconds);
        }

        public bool TriggerSkillAction(in HeroSkillActionRequest req, out HeroDustWindRequest dustWind)
        {
            _choreo.TriggerCast(req.SkillId, req.AimDir);
            bool heavySpell = req.SkillId == SkillIds.MeteorStrike
                || req.SkillId == SkillIds.GlacialCataclysm
                || req.SkillId == SkillIds.Blizzard
                || req.SkillId == SkillIds.GigastormLightning;
            dustWind = new HeroDustWindRequest(
                req.AimDir,
                heavySpell ? 9.0f : 5.5f,
                heavySpell ? 9.5f : 4.5f);
            return true;
        }

        public void UpdatePose(in HeroCombatUpdateContext ctx, out HeroCombatUpdateResult result)
        {
            result = HeroCombatUpdateResult.Identity;
            result.BodyPose = _choreo.Evaluate(
                ctx.DeltaTime,
                ctx.VisualFacingLeft,
                out var overlay,
                out var orbCol,
                out var orbScale);
            result.IsActivelyAttacking = overlay.ForceFrontSorting;

            ApplyWizardStaff(ctx, overlay, orbCol, orbScale, result.BodyPose.JumpHeight);
        }

        public void Reset()
        {
            _choreo.Reset();
            if (_staffOrbSr != null) _staffOrbSr.transform.localPosition = StaffOrbBaseLocalPos;
        }

        private void ApplyWizardStaff(
            in HeroCombatUpdateContext ctx,
            WizardCombatChoreographer.StaffOverlay overlay,
            Color orbColor,
            float orbScale,
            float jumpHeight)
        {
            var staffOffsets = SkillConfigRepository.Instance?.GetConfig()?.WizardStaffOffsets;
            var placement = WizardWeaponPlacementHelper.CalculatePlacement(ctx.ViewDir, ctx.VisualFacingLeft, 0f, staffOffsets);

            if (ctx.WeaponPivot != null)
            {
                ctx.WeaponPivot.localPosition = new Vector3(
                    (placement.LocalPosition.x + overlay.LocalPosOffset.x) * ctx.CharScale,
                    ((placement.LocalPosition.y + overlay.LocalPosOffset.y) * ctx.CharScale) + ctx.LocomotionHop + jumpHeight,
                    0f);
                ctx.WeaponPivot.localRotation = Quaternion.Euler(0f, 0f, placement.RotationZ + overlay.AngleDelta);
            }

            if (ctx.WeaponRenderer != null)
            {
                ctx.WeaponRenderer.flipX = placement.FlipX;
                ctx.WeaponRenderer.flipY = false;
                ctx.WeaponRenderer.color = Color.white;
                int baseOffset = placement.SortingOrder - 16;
                int finalOffset = overlay.ForceFrontSorting ? Mathf.Max(2, baseOffset) : baseOffset;
                SortingLayerHelper.ApplyActorYSort(ctx.WeaponRenderer, ctx.WorldY, finalOffset);

                if (_staffOrbSr != null)
                {
                    if (!_staffOrbSr.gameObject.activeSelf) _staffOrbSr.gameObject.SetActive(true);
                    _staffOrbSr.color = orbColor;
                    _staffOrbSr.transform.localScale = Vector3.one * orbScale;
                    SortingLayerHelper.ApplyActorYSort(_staffOrbSr, ctx.WorldY, finalOffset + 1);
                }
            }

            if (ctx.WeaponVisual != null)
            {
                ctx.WeaponVisual.localScale = placement.Scale * (overlay.ScaleMultiplier * ctx.CharScale);
            }
        }
    }
}
