using UnityEngine;
using HappyShoot.Domain.Combat;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Skills;
using HappyShoot.View.Utils;

namespace HappyShoot.View.CharacterMotion
{
    /// <summary>
    /// Unified character rig and 4-beat motion hub shared by PlayerView and CompanionView.
    /// Owns only the invariant core skeleton (BodyVisual, BlobShadow, WeaponPivot, WeaponVisual)
    /// and delegates class-specific attachments and combat choreography to IHeroCombatChoreographer strategies.
    /// </summary>
    public sealed class HeroCharacterRigView : MonoBehaviour
    {
        private CharacterClassType _classType = CharacterClassType.Warrior;
        private bool _isPlayer;
        private float _charScaleMultiplier = 1.0f;

        private GameObject _bodyVisualGo;
        private SpriteRenderer _bodySr;
        private GameObject _shadowGo;
        private SpriteRenderer _shadowSr;
        private GameObject _weaponPivotGo;
        private GameObject _weaponGo;
        private SpriteRenderer _weaponSr;

        private readonly HeroLocomotionAndFlipAnimator _locomotion = new HeroLocomotionAndFlipAnimator();
        private readonly HeroDualHandRigController _dualHandRig = new HeroDualHandRigController();
        private readonly HeroStageCCharmBundle _charmBundle = new HeroStageCCharmBundle();
        private readonly HeroStageDEVisualCoordinator _stageDE = new HeroStageDEVisualCoordinator();
        private IHeroCombatChoreographer[] _strategies;
        private IHeroCombatChoreographer _activeStrategy;

        private HeroWeaponVisualState _weaponVisualState = HeroWeaponVisualState.Default;
        private HeroSpriteHelper.ViewDirection _currentViewDir = HeroSpriteHelper.ViewDirection.Front;
        private HeroSpriteHelper.ViewDirection? _previewDirection;
        private bool? _previewFacingLeft;
        private bool _initialized;

        public SpriteRenderer BodyRenderer => _bodySr;
        public SpriteRenderer WeaponRenderer => _weaponSr;
        public Transform BodyVisualTransform => _bodyVisualGo != null ? _bodyVisualGo.transform : null;
        public HeroDualHandRigController DualHandRig => _dualHandRig;
        public HeroStageCCharmBundle StageCCharm => _charmBundle;
        public HeroVisualEvolutionController EvolutionVisual => _stageDE.EvolutionVisual;
        public ElementalWeaponInfusionView WeaponInfusion => _stageDE.WeaponInfusion;
        public HeroStageDActionAnimator StageDAction => _stageDE.StageDAction;
        public HeroDynamicShadowView DynamicShadow => _stageDE.DynamicShadow;
        public HeroChibiShaderController ShaderController => _stageDE.ShaderController;
        public IHeroCombatChoreographer ActiveStrategy => _activeStrategy;
        public HeroWeaponVisualState WeaponVisualState => _weaponVisualState;
        public HeroSpriteHelper.ViewDirection CurrentViewDirection => _currentViewDir;
        public bool IsFacingLeft => _locomotion.VisualFacingLeft;

        public Sprite GetCompositeGhostSprite() => HeroSpriteHelper.GetHeroSprite(_classType, _currentViewDir, 32);
        public void SetBodyTint(Color tint) => _charmBundle.SetBaseTint(tint);
        public void TriggerDashVisual(Vector2 dashDir, float duration) => _charmBundle.TriggerDash(_classType, dashDir, duration, transform.position);
        public void TriggerHurtExpression(float duration = 0.40f) => _charmBundle.TriggerHurt(duration);
        public void TriggerHappyExpression(float duration = 1.65f) => _charmBundle.TriggerHappy(duration);
        public void SetHealthRatio(float hpRatio) => _charmBundle.SetHealthRatio(hpRatio);
        public void SetAimDirection(Vector2 aimDir) => _charmBundle.SetAimDirection(aimDir);
        public void SetEvolutionSnapshot(in HeroEvolutionVisualSnapshot snapshot) => _stageDE.SetEvolutionSnapshot(in snapshot, _classType, transform.position);
        public void TriggerElementalInfusion(WeaponInfusionElement element, float duration = 4.0f) => _stageDE.TriggerElementalInfusion(element, duration);
        public void TriggerStageDPose(HeroCeremonyPoseType poseType, float duration = -1f) => _stageDE.TriggerStageDPose(poseType, duration);

        public void SetWeaponVisualState(HeroWeaponVisualState state)
        {
            if (_weaponVisualState.Equals(state) && _weaponSr != null && _weaponSr.sprite != null) return;
            _weaponVisualState = state;
            RefreshActiveWeaponSprite(bowDrawState: 0, useSmear: false, isBloodSmear: false);
        }

        public void Initialize(CharacterClassType classType, bool isPlayer)
        {
            _classType = classType;
            _isPlayer = isPlayer;

            if (!_initialized)
            {
                BuildHierarchy();
                _initialized = true;
            }

            SetClassType(classType);
        }

        private void BuildHierarchy()
        {
            _bodyVisualGo = CreateSpriteChild("BodyVisual", out _bodySr, 16, transform);
            HitFlashMaterialHelper.ApplyHitFlashMaterial(_bodySr);
            SortingLayerHelper.ApplyActorYSort(_bodySr, transform.position.y, 0);
            _bodyVisualGo.transform.localScale = Vector3.one * 1.5f;
            _dualHandRig.Initialize(transform, _bodyVisualGo.transform, _bodySr);
            _charmBundle.Initialize(_bodyVisualGo.transform, _dualHandRig);

            _shadowGo = CreateSpriteChild("BlobShadow", out _shadowSr, 0, transform);
            SortingLayerHelper.ApplyLayer(_shadowSr, SortingLayerHelper.GroundDecalId, 0);
            _shadowGo.transform.localPosition = new Vector3(0f, -0.36f, 0f);
            _shadowGo.transform.localScale = new Vector3(1.6f, 0.8f, 1f);
            _shadowSr.sprite = SpriteHelper.GetOrCreateBlobShadowSprite();

            _weaponPivotGo = new GameObject("WeaponPivot");
            _weaponPivotGo.transform.SetParent(transform, false);
            _weaponPivotGo.transform.localPosition = new Vector3(0.25f, -0.05f, 0f);

            _weaponGo = CreateSpriteChild("WeaponVisual", out _weaponSr, 17, _weaponPivotGo.transform);
            SortingLayerHelper.ApplyActorYSort(_weaponSr, transform.position.y, 1);
            _weaponGo.transform.localScale = Vector3.one * 1.3f;

            _strategies = HeroRigStrategyRegistry.CreateAllStrategies();
            var attachCtx = new HeroRigAttachmentContext(
                transform,
                _weaponPivotGo.transform,
                _weaponGo.transform,
                _weaponSr,
                _isPlayer);
            for (int i = 0; i < _strategies.Length; i++)
            {
                _strategies[i]?.AttachVisuals(in attachCtx);
            }

            _stageDE.Initialize(transform, _weaponPivotGo.transform, _shadowGo, _shadowSr, _bodySr, _dualHandRig, _weaponSr);
        }

        public void SetClassType(CharacterClassType classType)
        {
            _classType = classType;
            _weaponVisualState = HeroWeaponVisualState.Default;
            _activeStrategy = ResolveStrategy(classType);
            ResetMotionState();

            if (_bodySr != null)
            {
                _bodySr.sprite = HeroSpriteHelper.GetHeroSprite(_classType, _currentViewDir, 32);
                _dualHandRig.ApplyUnifiedTint(Color.white);
            }
            RefreshActiveWeaponSprite(bowDrawState: 0, useSmear: false, isBloodSmear: false);

            if (_strategies != null)
            {
                for (int i = 0; i < _strategies.Length; i++)
                {
                    var strategy = _strategies[i];
                    strategy?.SetActiveClassVisuals(ReferenceEquals(strategy, _activeStrategy));
                }
            }
        }

        public void ResetMotionState()
        {
            _locomotion.Reset(_locomotion.VisualFacingLeft);
            _dualHandRig.Reset();
            _charmBundle.Reset();
            _stageDE.Reset(_charScaleMultiplier);
            if (_strategies != null)
            {
                for (int i = 0; i < _strategies.Length; i++)
                {
                    _strategies[i]?.Reset();
                }
            }
            if (_weaponPivotGo != null) _weaponPivotGo.transform.localRotation = Quaternion.identity;
        }

        public void ApplyCharacterScale(float scaleMultiplier)
        {
            _charScaleMultiplier = Mathf.Max(0.5f, scaleMultiplier);
            if (_bodyVisualGo != null) _bodyVisualGo.transform.localScale = Vector3.one * (1.5f * _charScaleMultiplier);
            if (_shadowGo != null) _shadowGo.transform.localScale = new Vector3(1.6f * _charScaleMultiplier, 0.8f * _charScaleMultiplier, 1f);
            if (_weaponGo != null) _weaponGo.transform.localScale = Vector3.one * (1.3f * _charScaleMultiplier);
        }

        public void SetPreviewDirection(HeroSpriteHelper.ViewDirection? dir, bool? facingLeft) { _previewDirection = dir; _previewFacingLeft = facingLeft; }
        public float AdvanceSideScrollBob(bool isWalking, float dt) => _locomotion.AdvanceSideScrollBob(isWalking, dt);

        public void TriggerAnticipation(string skillId, Vector2 aimDir, float leadSeconds = 0.09f)
        {
            if (!_isPlayer && !CharacterMotionRuntime.ActiveConfig.EnableCompanionFullMotion) return;
            _activeStrategy?.TriggerAnticipation(skillId, aimDir, leadSeconds);
        }

        public void TriggerWarriorSlash(float dirAngleDeg, float arcAngleDeg, float radius, bool isBloodEater)
        {
            if (_classType != CharacterClassType.Warrior) return;
            float rad = dirAngleDeg * Mathf.Deg2Rad;
            DispatchSkillAction(new HeroSkillActionRequest(
                isBloodEater ? SkillIds.BloodEater : SkillIds.Slash,
                new Vector2(Mathf.Cos(rad), Mathf.Sin(rad)),
                radius,
                arcAngleDeg,
                count: 1,
                isEvolved: isBloodEater,
                emitCameraFeedback: _isPlayer));
        }

        public void TriggerWarriorGroundStomp(Vector2 dir, bool isEarthshaker)
        {
            if (_classType != CharacterClassType.Warrior) return;
            DispatchSkillAction(new HeroSkillActionRequest(
                isEarthshaker ? SkillIds.Earthshaker : SkillIds.GroundStomp,
                dir,
                isEvolved: isEarthshaker,
                emitCameraFeedback: _isPlayer));
        }

        public void TriggerWarriorWhirlwind(bool isTempest)
        {
            if (_classType != CharacterClassType.Warrior) return;
            DispatchSkillAction(new HeroSkillActionRequest(
                isTempest ? SkillIds.TempestWhirlwind : SkillIds.Whirlwind,
                Vector2.right,
                isEvolved: isTempest,
                emitCameraFeedback: _isPlayer));
        }

        public void TriggerWizardCast(string skillId, Vector2 aimDir)
        {
            if (_classType != CharacterClassType.Wizard) return;
            DispatchSkillAction(new HeroSkillActionRequest(skillId, aimDir, emitCameraFeedback: _isPlayer));
        }

        public void TriggerRangerShot(Vector2 dir, int arrowCount = 1, bool isStormBow = false)
        {
            if (_classType != CharacterClassType.Ranger) return;
            DispatchSkillAction(new HeroSkillActionRequest(
                isStormBow ? SkillIds.StormBow : SkillIds.Bow,
                dir,
                count: arrowCount,
                isEvolved: isStormBow,
                emitCameraFeedback: _isPlayer));
        }

        public void TriggerRangerArrowRain(bool isStellarRain = false)
        {
            if (_classType != CharacterClassType.Ranger) return;
            DispatchSkillAction(new HeroSkillActionRequest(
                isStellarRain ? SkillIds.StellarRain : SkillIds.ArrowRain,
                Vector2.right,
                isEvolved: isStellarRain,
                emitCameraFeedback: _isPlayer));
        }

        public void TriggerRangerGlaiveThrow(Vector2 dir, bool isPhantom = false)
        {
            if (_classType != CharacterClassType.Ranger) return;
            DispatchSkillAction(new HeroSkillActionRequest(
                isPhantom ? SkillIds.PhantomGlaive : SkillIds.Glaive,
                dir,
                isEvolved: isPhantom,
                emitCameraFeedback: _isPlayer));
        }

        public void TriggerGlaiveCatch()
        {
            if (_classType != CharacterClassType.Ranger) return;
            DispatchSkillAction(new HeroSkillActionRequest(SkillIds.GlaiveCatchAction, Vector2.right, emitCameraFeedback: false));
        }

        public void TriggerSkillVisual(string skillId, Vector2 aimDir, float radius = 2.5f, float arcAngle = 150f, int count = 1, bool isEvolved = false)
        {
            if (!_isPlayer && !CharacterMotionRuntime.ActiveConfig.EnableCompanionFullMotion)
            {
                if (skillId == SkillIds.Slash || skillId == SkillIds.BloodEater)
                {
                    TriggerWarriorSlash(Mathf.Atan2(aimDir.y, aimDir.x) * Mathf.Rad2Deg, arcAngle, radius, isEvolved || skillId == SkillIds.BloodEater);
                }
                return;
            }

            DispatchSkillAction(new HeroSkillActionRequest(skillId, aimDir, radius, arcAngle, count, isEvolved, emitCameraFeedback: _isPlayer));
        }

        private void DispatchSkillAction(in HeroSkillActionRequest req)
        {
            if (_activeStrategy == null) return;
            if (_activeStrategy.TriggerSkillAction(in req, out var dustWind) && dustWind.HasWind)
            {
                EmitDustWind(dustWind.Direction, dustWind.Radius, dustWind.Force);
            }
        }

        private void EmitDustWind(Vector2 dir, float radius, float force) =>
            Background.BackgroundAmbientDustView.Instance?.ApplyWindImpulse(new Vector2(transform.position.x, transform.position.y), dir, radius, force);

        public void UpdateTopDown(
            float dt,
            Vector3 deltaMove,
            HeroSpriteHelper.ViewDirection targetViewDir,
            bool targetFacingLeft,
            float worldY)
        {
            float scaledDt = dt * CharacterMotionRuntime.ActiveConfig.GetClampedPlaybackScale();
            bool isPreviewing = _previewDirection.HasValue;
            if (_previewDirection.HasValue) targetViewDir = _previewDirection.Value;
            if (_previewFacingLeft.HasValue) targetFacingLeft = _previewFacingLeft.Value;

            _locomotion.UpdateLocomotion(scaledDt, _classType, deltaMove, targetFacingLeft, instantSnapFlip: isPreviewing);

            bool visualFacingLeft = _locomotion.VisualFacingLeft;
            HeroSpriteHelper.ViewDirection resolvedDir = targetViewDir;
            HeroBodyPoseOffset combatPose = HeroBodyPoseOffset.Identity;
            bool isActivelyAttacking = false;
            float rangerTension = 0f;

            _stageDE.SyncCombatInfusion(_activeStrategy);
            if (_activeStrategy != null)
            {
                var updateCtx = new HeroCombatUpdateContext(
                    scaledDt,
                    _charScaleMultiplier,
                    _locomotion.CurrentHop,
                    visualFacingLeft,
                    resolvedDir,
                    worldY,
                    _weaponPivotGo != null ? _weaponPivotGo.transform : null,
                    _weaponGo != null ? _weaponGo.transform : null,
                    _weaponSr,
                    _weaponVisualState);

                _activeStrategy.UpdatePose(in updateCtx, out var result);
                combatPose = result.BodyPose;
                isActivelyAttacking = result.IsActivelyAttacking;
                rangerTension = result.RangerDrawTension;
                if (result.RequestWeaponSpriteRefresh)
                {
                    RefreshActiveWeaponSprite(result.RequestedBowDrawState, result.RequestedSmear, result.RequestedBloodSmear);
                }
            }

            _stageDE.EvaluateAndComposeStageD(scaledDt, _classType, visualFacingLeft, _charmBundle, ref combatPose, out var stageDWOffset, out float stageDWAngle, out bool stageDFocus);

            _charmBundle.PreComposeUpdate(
                scaledDt, _classType, transform.position, deltaMove, isActivelyAttacking || stageDFocus, visualFacingLeft, _charScaleMultiplier,
                ref combatPose, out var secondaryPose, out var idleCharm, out float headDropY, out float bodyAlpha);

            if (combatPose.OverrideViewDirection && !isPreviewing)
            {
                resolvedDir = combatPose.ForcedViewDir;
                visualFacingLeft = combatPose.ForcedFacingLeft;
            }

            _currentViewDir = resolvedDir;
            if (_bodySr != null)
            {
                _bodySr.flipX = visualFacingLeft;
                SortingLayerHelper.ApplyActorYSort(_bodySr, worldY, 0);
            }

            ApplyComposedBodyAndShadow(combatPose, bodyAlpha);
            _stageDE.ApplyStageDWeaponOverlay(_weaponPivotGo != null ? _weaponPivotGo.transform : null, isActivelyAttacking, _charScaleMultiplier, stageDWOffset, stageDWAngle);
            _dualHandRig.UpdateArticulatedRig(
                scaledDt, _classType, _currentViewDir, visualFacingLeft, _charScaleMultiplier,
                deltaMove, _locomotion.CurrentHop, in combatPose,
                _weaponPivotGo != null ? _weaponPivotGo.transform : null,
                isActivelyAttacking, rangerTension, worldY, in secondaryPose, headDropY);
            _charmBundle.PostComposeUpdate(
                scaledDt, _classType, _currentViewDir, visualFacingLeft, isActivelyAttacking || stageDFocus, _charScaleMultiplier, worldY,
                _bodyVisualGo != null ? _bodyVisualGo.transform : null,
                _weaponPivotGo != null ? _weaponPivotGo.transform : null,
                in idleCharm, bodyAlpha);
            _activeStrategy?.ApplyIdleCharmOverlay(in idleCharm, isActivelyAttacking || stageDFocus);
            _stageDE.PostUpdateVisuals(
                scaledDt, _classType, deltaMove, _charmBundle.DashChoreo.IsActive, isActivelyAttacking || stageDFocus,
                _charScaleMultiplier, worldY, bodyAlpha, _bodySr, _dualHandRig, _weaponSr);
        }

        private void RefreshActiveWeaponSprite(int bowDrawState, bool useSmear, bool isBloodSmear)
        {
            if (_weaponSr == null) return;
            if (useSmear && _classType == CharacterClassType.Warrior)
            {
                Sprite smear = HeroPartSpriteCatalog.TryGetSwordSmearSprite(isBloodSmear);
                if (smear != null)
                {
                    _weaponSr.sprite = smear;
                    return;
                }
            }
            _weaponSr.sprite = HeroPartSpriteCatalog.GetWeaponSprite(_classType, _weaponVisualState, bowDrawState);
        }

        private void ApplyComposedBodyAndShadow(in HeroBodyPoseOffset combatPose, float bodyAlpha)
        {
            float baseScale = 1.5f * _charScaleMultiplier;
            float totalHeight = _locomotion.CurrentHop + combatPose.JumpHeight;
            float sx = baseScale * _locomotion.CurrentSquashX * combatPose.ScaleMulX * _locomotion.PaperFlipScaleX;
            float sy = baseScale * _locomotion.CurrentSquashY * combatPose.ScaleMulY;

            if (_bodyVisualGo != null)
            {
                _bodyVisualGo.transform.localPosition = new Vector3(combatPose.Offset.x, totalHeight + combatPose.Offset.y, 0f);
                _bodyVisualGo.transform.localScale = new Vector3(sx, sy, 1f);
                _bodyVisualGo.transform.localRotation = Quaternion.Euler(0f, 0f, _locomotion.CurrentTiltZ + combatPose.TiltZ + combatPose.BodySpinAngleZ);
            }

            float landingSquashBoost = Mathf.Max(0f, (_locomotion.CurrentSquashX * combatPose.ScaleMulX) - 1f);
            _stageDE.UpdateDynamicShadow(totalHeight, _charScaleMultiplier, bodyAlpha, landingSquashBoost);
        }

        private IHeroCombatChoreographer ResolveStrategy(CharacterClassType classType)
        {
            if (_strategies == null || _strategies.Length == 0) return null;
            int idx = (int)classType;
            if ((uint)idx < (uint)_strategies.Length && _strategies[idx] != null)
            {
                return _strategies[idx];
            }
            return _strategies[0];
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
