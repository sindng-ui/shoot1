using UnityEngine;
using HappyShoot.Domain.Combat;
using HappyShoot.Domain.Entities;
using HappyShoot.View.Config;
using HappyShoot.View.Utils;

namespace HappyShoot.View.CharacterMotion
{
    /// <summary>
    /// Unified character rig and 4-beat motion hub shared by PlayerView and CompanionView.
    /// Preserves legacy child hierarchy names (BodyVisual, BlobShadow, WeaponPivot, WeaponVisual)
    /// and WizardWeaponPlacementHelper.CalculatePlacement contract (15 View tests 100% intact).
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

        private SpriteRenderer _staffOrbSr;
        private Transform _bowStringUpperTf;
        private Transform _bowStringLowerTf;
        private SpriteRenderer[] _nockedArrows;
        private ProceduralSlashRibbonMesh _slashRibbon;

        private readonly HeroLocomotionAndFlipAnimator _locomotion = new HeroLocomotionAndFlipAnimator();
        private readonly HeroDualHandRigController _dualHandRig = new HeroDualHandRigController();
        private readonly HeroStageCCharmBundle _charmBundle = new HeroStageCCharmBundle();
        private readonly HeroStageDEVisualCoordinator _stageDE = new HeroStageDEVisualCoordinator();
        private readonly WarriorCombatChoreographer _warriorChoreo = new WarriorCombatChoreographer();
        private readonly WizardCombatChoreographer _wizardChoreo = new WizardCombatChoreographer();
        private readonly RangerCombatChoreographer _rangerChoreo = new RangerCombatChoreographer();

        private HeroWeaponVisualState _weaponVisualState = HeroWeaponVisualState.Default;
        private int _cachedBowDrawState = -1;
        private bool _cachedSmearActive;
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
            _cachedBowDrawState = -1;
            _cachedSmearActive = false;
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

            // Living Wizard staff orb (visible only for Wizard)
            var orbGo = CreateSpriteChild("StaffOrbVisual", out _staffOrbSr, 18, _weaponGo.transform);
            orbGo.transform.localPosition = new Vector3(0f, 0.30f, 0f);
            _staffOrbSr.sprite = WizardCombatChoreographer.GetOrCreateStaffOrbSprite();
            SortingLayerHelper.ApplyActorYSort(_staffOrbSr, transform.position.y, 2);
            orbGo.SetActive(false);

            // Dynamic Ranger bowstring & nocked arrows (visible only for Ranger)
            var barSprite = RangerCombatChoreographer.GetOrCreateThinBarSprite();
            var upperGo = CreateSpriteChild("BowStringUpper", out var upperSr, 18, _weaponPivotGo.transform);
            upperSr.sprite = barSprite;
            upperSr.color = new Color(0.95f, 0.96f, 1.0f, 0.85f);
            SortingLayerHelper.ApplyActorYSort(upperSr, transform.position.y, 2);
            upperGo.SetActive(false);
            _bowStringUpperTf = upperGo.transform;

            var lowerGo = CreateSpriteChild("BowStringLower", out var lowerSr, 18, _weaponPivotGo.transform);
            lowerSr.sprite = barSprite;
            lowerSr.color = new Color(0.95f, 0.96f, 1.0f, 0.85f);
            SortingLayerHelper.ApplyActorYSort(lowerSr, transform.position.y, 2);
            lowerGo.SetActive(false);
            _bowStringLowerTf = lowerGo.transform;

            _nockedArrows = new SpriteRenderer[3];
            for (int i = 0; i < _nockedArrows.Length; i++)
            {
                var arrowGo = CreateSpriteChild($"NockedArrow_{i}", out var arrowSr, 19, _weaponPivotGo.transform);
                arrowSr.sprite = barSprite;
                SortingLayerHelper.ApplyActorYSort(arrowSr, transform.position.y, 3);
                arrowSr.enabled = false;
                _nockedArrows[i] = arrowSr;
            }

            // 0-GC Procedural Slash Ribbon Mesh (Warrior)
            var ribbonGo = new GameObject("SlashRibbonMesh");
            ribbonGo.transform.SetParent(transform, false);
            ribbonGo.transform.localPosition = Vector3.zero;
            _slashRibbon = ribbonGo.AddComponent<ProceduralSlashRibbonMesh>();
            _slashRibbon.EnsureInitialized();
            _warriorChoreo.Initialize(_slashRibbon);
            _stageDE.Initialize(transform, _weaponPivotGo.transform, _shadowGo, _shadowSr, _bodySr, _dualHandRig, _weaponSr);
        }

        public void SetClassType(CharacterClassType classType)
        {
            _classType = classType;
            _weaponVisualState = HeroWeaponVisualState.Default;
            _cachedBowDrawState = -1;
            _cachedSmearActive = false;
            ResetMotionState();

            if (_bodySr != null)
            {
                _bodySr.sprite = HeroSpriteHelper.GetHeroSprite(_classType, _currentViewDir, 32);
                _dualHandRig.ApplyUnifiedTint(Color.white);
            }
            RefreshActiveWeaponSprite(bowDrawState: 0, useSmear: false, isBloodSmear: false);
            if (_staffOrbSr != null)
            {
                _staffOrbSr.gameObject.SetActive(_classType == CharacterClassType.Wizard);
            }
            SetRangerAttachmentsVisible(false);
        }

        public void ResetMotionState()
        {
            _locomotion.Reset(_locomotion.VisualFacingLeft);
            _dualHandRig.Reset();
            _charmBundle.Reset();
            _stageDE.Reset(_charScaleMultiplier);
            _warriorChoreo.Reset();
            _wizardChoreo.Reset();
            _rangerChoreo.Reset();
            SetRangerAttachmentsVisible(false);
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
            if (_classType == CharacterClassType.Warrior) _warriorChoreo.TriggerAnticipation(skillId, aimDir, leadSeconds);
            else if (_classType == CharacterClassType.Wizard) _wizardChoreo.TriggerAnticipation(skillId, aimDir, leadSeconds);
            else if (_classType == CharacterClassType.Ranger) _rangerChoreo.TriggerAnticipation(skillId, aimDir, leadSeconds);
        }

        public void TriggerWarriorSlash(float dirAngleDeg, float arcAngleDeg, float radius, bool isBloodEater)
        {
            if (_classType != CharacterClassType.Warrior) return;
            _warriorChoreo.TriggerSlash(dirAngleDeg, arcAngleDeg, radius, isBloodEater, emitCameraFeedback: _isPlayer);
            float rad = dirAngleDeg * Mathf.Deg2Rad;
            EmitDustWind(new Vector2(Mathf.Cos(rad), Mathf.Sin(rad)), Mathf.Max(4.5f, radius * 1.8f), isBloodEater ? 8.5f : 5.5f);
        }

        public void TriggerWarriorGroundStomp(Vector2 dir, bool isEarthshaker)
        {
            if (_classType != CharacterClassType.Warrior) return;
            _warriorChoreo.TriggerGroundStomp(dir, isEarthshaker);
            EmitDustWind(dir, isEarthshaker ? 9.0f : 6.8f, isEarthshaker ? 11.0f : 8.0f);
        }

        public void TriggerWarriorWhirlwind(bool isTempest)
        {
            if (_classType != CharacterClassType.Warrior) return;
            _warriorChoreo.TriggerWhirlwind(isTempest);
            EmitDustWind(Vector2.zero, isTempest ? 8.5f : 6.5f, isTempest ? 10.0f : 7.0f);
        }

        public void TriggerWizardCast(string skillId, Vector2 aimDir)
        {
            if (_classType != CharacterClassType.Wizard) return;
            _wizardChoreo.TriggerCast(skillId, aimDir);
            bool heavySpell = skillId == "meteor_strike" || skillId == "glacial_cataclysm" || skillId == "blizzard" || skillId == "gigastorm_lightning";
            EmitDustWind(aimDir, heavySpell ? 9.0f : 5.5f, heavySpell ? 9.5f : 4.5f);
        }

        private void EmitDustWind(Vector2 dir, float radius, float force) =>
            Background.BackgroundAmbientDustView.Instance?.ApplyWindImpulse(new Vector2(transform.position.x, transform.position.y), dir, radius, force);
        public void TriggerRangerShot(Vector2 dir, int arrowCount = 1, bool isStormBow = false) { if (_classType == CharacterClassType.Ranger) _rangerChoreo.TriggerBowShot(dir, arrowCount, isStormBow); }
        public void TriggerRangerArrowRain(bool isStellarRain = false) { if (_classType == CharacterClassType.Ranger) _rangerChoreo.TriggerArrowRain(isStellarRain); }
        public void TriggerRangerGlaiveThrow(Vector2 dir, bool isPhantom = false) { if (_classType == CharacterClassType.Ranger) _rangerChoreo.TriggerGlaiveThrow(dir, isPhantom); }
        public void TriggerGlaiveCatch() { if (_classType == CharacterClassType.Ranger) _rangerChoreo.TriggerGlaiveCatch(); }

        public void TriggerSkillVisual(string skillId, Vector2 aimDir, float radius = 2.5f, float arcAngle = 150f, int count = 1, bool isEvolved = false)
        {
            if (!_isPlayer && !CharacterMotionRuntime.ActiveConfig.EnableCompanionFullMotion)
            {
                if (skillId == "slash" || skillId == "blood_eater")
                {
                    TriggerWarriorSlash(Mathf.Atan2(aimDir.y, aimDir.x) * Mathf.Rad2Deg, arcAngle, radius, isEvolved || skillId == "blood_eater");
                }
                return;
            }

            switch (skillId)
            {
                case "slash":
                case "blood_eater":
                    TriggerWarriorSlash(Mathf.Atan2(aimDir.y, aimDir.x) * Mathf.Rad2Deg, arcAngle, radius, isEvolved || skillId == "blood_eater");
                    break;
                case "ground_stomp":
                case "earthshaker":
                    TriggerWarriorGroundStomp(aimDir, isEvolved || skillId == "earthshaker");
                    break;
                case "whirlwind":
                case "tempest_whirlwind":
                    TriggerWarriorWhirlwind(isEvolved || skillId == "tempest_whirlwind");
                    break;
                case "bow":
                case "piercing_arrow":
                case "storm_bow":
                    TriggerRangerShot(aimDir, count, isEvolved || skillId == "storm_bow");
                    break;
                case "arrow_rain":
                case "stellar_rain":
                    TriggerRangerArrowRain(isEvolved || skillId == "stellar_rain");
                    break;
                case "glaive":
                case "wind_glaive":
                case "phantom_glaive":
                    TriggerRangerGlaiveThrow(aimDir, isEvolved || skillId == "phantom_glaive");
                    break;
                default:
                    if (_classType == CharacterClassType.Wizard) TriggerWizardCast(skillId, aimDir);
                    break;
            }
        }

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
            _stageDE.SyncCombatInfusions(_warriorChoreo, _rangerChoreo);

            if (_classType == CharacterClassType.Warrior)
            {
                combatPose = _warriorChoreo.UpdateAndApplyWeapon(
                    scaledDt, _charScaleMultiplier, _locomotion.CurrentHop, visualFacingLeft,
                    _weaponPivotGo.transform, _weaponGo.transform, _weaponSr, worldY);
                isActivelyAttacking = _warriorChoreo.IsActivelyAttacking;
                bool wantSmear = CharacterMotionRuntime.ActiveConfig.EnableWeaponSmearFrames && _warriorChoreo.IsPeakSmearFrame;
                if (wantSmear != _cachedSmearActive)
                {
                    _cachedSmearActive = wantSmear;
                    RefreshActiveWeaponSprite(0, wantSmear, _warriorChoreo.IsBloodEaterSwing || _weaponVisualState.IsBloodEater);
                }
            }
            else if (_classType == CharacterClassType.Wizard)
            {
                combatPose = _wizardChoreo.Evaluate(scaledDt, visualFacingLeft, out var overlay, out var orbCol, out var orbScale);
                isActivelyAttacking = overlay.ForceFrontSorting;
                ApplyWizardStaff(resolvedDir, visualFacingLeft, overlay, orbCol, orbScale, worldY, combatPose.JumpHeight);
            }
            else if (_classType == CharacterClassType.Ranger)
            {
                combatPose = _rangerChoreo.UpdateAndApplyWeapon(
                    scaledDt, _charScaleMultiplier, _locomotion.CurrentHop, visualFacingLeft, resolvedDir,
                    _weaponPivotGo.transform, _weaponGo.transform, _weaponSr,
                    _bowStringUpperTf, _bowStringLowerTf, _nockedArrows, worldY);
                isActivelyAttacking = _rangerChoreo.IsActivelyFiring;
                rangerTension = _rangerChoreo.CurrentDrawTension;
                int drawState = _rangerChoreo.CurrentBowDrawState;
                if (drawState != _cachedBowDrawState)
                {
                    _cachedBowDrawState = drawState;
                    RefreshActiveWeaponSprite(drawState, false, false);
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
                _staffOrbSr, in idleCharm, bodyAlpha);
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

        private void ApplyWizardStaff(
            HeroSpriteHelper.ViewDirection viewDir,
            bool visualFacingLeft,
            WizardCombatChoreographer.StaffOverlay overlay,
            Color orbColor,
            float orbScale,
            float worldY,
            float jumpHeight)
        {
            var staffOffsets = SkillConfigRepository.Instance?.GetConfig()?.WizardStaffOffsets;
            var placement = WizardWeaponPlacementHelper.CalculatePlacement(viewDir, visualFacingLeft, 0f, staffOffsets);

            _weaponPivotGo.transform.localPosition = new Vector3(
                (placement.LocalPosition.x + overlay.LocalPosOffset.x) * _charScaleMultiplier,
                ((placement.LocalPosition.y + overlay.LocalPosOffset.y) * _charScaleMultiplier) + _locomotion.CurrentHop + jumpHeight,
                0f);
            _weaponPivotGo.transform.localRotation = Quaternion.Euler(0f, 0f, placement.RotationZ + overlay.AngleDelta);

            if (_weaponSr != null)
            {
                _weaponSr.flipX = placement.FlipX;
                _weaponSr.flipY = false;
                _weaponSr.color = Color.white;
                int baseOffset = placement.SortingOrder - 16;
                int finalOffset = overlay.ForceFrontSorting ? Mathf.Max(2, baseOffset) : baseOffset;
                SortingLayerHelper.ApplyActorYSort(_weaponSr, worldY, finalOffset);

                if (_staffOrbSr != null)
                {
                    if (!_staffOrbSr.gameObject.activeSelf) _staffOrbSr.gameObject.SetActive(true);
                    _staffOrbSr.color = orbColor;
                    _staffOrbSr.transform.localScale = Vector3.one * orbScale;
                    SortingLayerHelper.ApplyActorYSort(_staffOrbSr, worldY, finalOffset + 1);
                }
            }

            if (_weaponGo != null)
            {
                _weaponGo.transform.localScale = placement.Scale * (overlay.ScaleMultiplier * _charScaleMultiplier);
            }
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

        private void SetRangerAttachmentsVisible(bool visible)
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
