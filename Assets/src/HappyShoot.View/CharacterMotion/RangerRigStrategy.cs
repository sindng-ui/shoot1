using UnityEngine;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Skills;
using HappyShoot.View.Utils;

namespace HappyShoot.View.CharacterMotion
{
    /// <summary>
    /// Ranger combat choreography & dynamic bowstring/nocked-arrow attachment strategy for HeroCharacterRigView.
    /// </summary>
    public sealed class RangerRigStrategy : IHeroCombatChoreographer
    {
        private readonly RangerCombatChoreographer _choreo = new RangerCombatChoreographer();
        private Transform _bowStringUpperTf;
        private Transform _bowStringLowerTf;
        private SpriteRenderer[] _nockedArrows;
        private int _cachedBowDrawState = -1;

        public CharacterClassType SupportedClass => CharacterClassType.Ranger;

        public void AttachVisuals(in HeroRigAttachmentContext ctx)
        {
            Sprite barSprite = RangerCombatChoreographer.GetOrCreateThinBarSprite();

            var upperGo = CreateSpriteChild("BowStringUpper", out var upperSr, 18, ctx.WeaponPivot);
            upperSr.sprite = barSprite;
            upperSr.color = new Color(0.95f, 0.96f, 1.0f, 0.85f);
            SortingLayerHelper.ApplyActorYSort(upperSr, ctx.RootTransform.position.y, 2);
            upperGo.SetActive(false);
            _bowStringUpperTf = upperGo.transform;

            var lowerGo = CreateSpriteChild("BowStringLower", out var lowerSr, 18, ctx.WeaponPivot);
            lowerSr.sprite = barSprite;
            lowerSr.color = new Color(0.95f, 0.96f, 1.0f, 0.85f);
            SortingLayerHelper.ApplyActorYSort(lowerSr, ctx.RootTransform.position.y, 2);
            lowerGo.SetActive(false);
            _bowStringLowerTf = lowerGo.transform;

            _nockedArrows = new SpriteRenderer[3];
            for (int i = 0; i < _nockedArrows.Length; i++)
            {
                var arrowGo = CreateSpriteChild($"NockedArrow_{i}", out var arrowSr, 19, ctx.WeaponPivot);
                arrowSr.sprite = barSprite;
                SortingLayerHelper.ApplyActorYSort(arrowSr, ctx.RootTransform.position.y, 3);
                arrowSr.enabled = false;
                _nockedArrows[i] = arrowSr;
            }
        }

        public void SetActiveClassVisuals(bool isActive)
        {
            _cachedBowDrawState = -1;
            SetAttachmentsVisible(false);
        }

        public void SyncInfusion(ElementalWeaponInfusionView infusion)
        {
            if (infusion == null) return;
            bool hasArrow = infusion.TryGetWeaponAccentColor(out Color arrowCol);
            _choreo.SetInfusionArrowTint(hasArrow, arrowCol);
        }

        public void ApplyIdleCharmOverlay(in IdleCharmOutput idleCharm, bool isAttacking)
        {
            // Ranger has no separate idle charm attachment.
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
                case SkillIds.Bow:
                case SkillIds.PiercingArrowAlias:
                case SkillIds.StormBow:
                    _choreo.TriggerBowShot(req.AimDir, req.Count, req.IsEvolved || req.SkillId == SkillIds.StormBow);
                    return true;

                case SkillIds.ArrowRain:
                case SkillIds.StellarRain:
                    _choreo.TriggerArrowRain(req.IsEvolved || req.SkillId == SkillIds.StellarRain);
                    return true;

                case SkillIds.Glaive:
                case SkillIds.WindGlaiveAlias:
                case SkillIds.PhantomGlaive:
                    _choreo.TriggerGlaiveThrow(req.AimDir, req.IsEvolved || req.SkillId == SkillIds.PhantomGlaive);
                    return true;

                case SkillIds.GlaiveCatchAction:
                    _choreo.TriggerGlaiveCatch();
                    return true;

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
                ctx.ViewDir,
                ctx.WeaponPivot,
                ctx.WeaponVisual,
                ctx.WeaponRenderer,
                _bowStringUpperTf,
                _bowStringLowerTf,
                _nockedArrows,
                ctx.WorldY);
            result.IsActivelyAttacking = _choreo.IsActivelyFiring;
            result.RangerDrawTension = _choreo.CurrentDrawTension;

            int drawState = _choreo.CurrentBowDrawState;
            if (drawState != _cachedBowDrawState)
            {
                _cachedBowDrawState = drawState;
                result.RequestWeaponSpriteRefresh = true;
                result.RequestedBowDrawState = drawState;
            }
        }

        public void Reset()
        {
            _cachedBowDrawState = -1;
            _choreo.Reset();
            SetAttachmentsVisible(false);
        }

        private void SetAttachmentsVisible(bool visible)
        {
            if (_bowStringUpperTf != null) _bowStringUpperTf.gameObject.SetActive(visible);
            if (_bowStringLowerTf != null) _bowStringLowerTf.gameObject.SetActive(visible);
            if (_nockedArrows == null) return;
            for (int i = 0; i < _nockedArrows.Length; i++)
            {
                if (_nockedArrows[i] != null) _nockedArrows[i].enabled = visible;
            }
        }

        private static GameObject CreateSpriteChild(string name, out SpriteRenderer sr, int sortingOrder, Transform parent)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            sr = go.AddComponent<SpriteRenderer>();
            sr.sortingOrder = sortingOrder;
            return go;
        }
    }
}
