using UnityEngine;
using HappyShoot.Domain.Combat;
using HappyShoot.Domain.Entities;
using HappyShoot.View.Utils;

namespace HappyShoot.View.CharacterMotion
{
    /// <summary>
    /// Phase 7 Stage B articulated chibi rig controller (0-GC):
    /// - Seamless Head/Hat layer with cute secondary bounce & cast nod
    /// - Upper/Lower body independence: alternating 2-foot stride cycle underneath torso
    /// - True 2-Hand Weapon Grip IK locking FrontHand & BackHand onto sword/staff/bowstring
    /// - Flowing CapeTail accessory behind torso with motion sway (Stage C Verlet ready)
    /// </summary>
    public sealed class HeroDualHandRigController
    {
        private Transform _root;
        private Transform _bodyVisualTf;
        private SpriteRenderer _torsoSr;

        private GameObject _headGo;
        private SpriteRenderer _headSr;
        private GameObject _footLeftGo, _footRightGo;
        private SpriteRenderer _footLeftSr, _footRightSr;
        private GameObject _handBackGo, _handFrontGo;
        private SpriteRenderer _handBackSr, _handFrontSr;
        private GameObject _capeGo;
        private SpriteRenderer _capeSr;

        private float _stridePhase;
        private float _headLagY;
        private float _capeSwayZ;
        private bool _partsActive;
        private Color _currentTint = Color.white;
        private CharacterClassType _cachedSpriteClass;
        private HeroSpriteHelper.ViewDirection _cachedSpriteDir;
        private bool _hasCachedBodySprites;

        public SpriteRenderer HeadRenderer => _headSr;
        public SpriteRenderer FootLeftRenderer => _footLeftSr;
        public SpriteRenderer FootRightRenderer => _footRightSr;
        public SpriteRenderer HandFrontRenderer => _handFrontSr;
        public SpriteRenderer HandBackRenderer => _handBackSr;
        public SpriteRenderer CapeRenderer => _capeSr;
        public bool IsUsingArticulatedParts => _partsActive;

        public void Initialize(Transform root, Transform bodyVisualTf, SpriteRenderer torsoSr)
        {
            _root = root;
            _bodyVisualTf = bodyVisualTf;
            _torsoSr = torsoSr;

            _headGo = CreatePart("HeadVisual", out _headSr, _bodyVisualTf);
            _footLeftGo = CreatePart("FootLeft", out _footLeftSr, _root);
            _footRightGo = CreatePart("FootRight", out _footRightSr, _root);
            _handBackGo = CreatePart("HandBack", out _handBackSr, _root);
            _handFrontGo = CreatePart("HandFront", out _handFrontSr, _root);
            _capeGo = CreatePart("CapeVisual", out _capeSr, _root);

            SetPartsVisible(false);
        }

        public void Reset()
        {
            _stridePhase = 0f;
            _headLagY = 0f;
            _capeSwayZ = 0f;
            _hasCachedBodySprites = false;
            ApplyUnifiedTint(Color.white);
        }

        public void ApplyUnifiedTint(Color tint)
        {
            _currentTint = tint;
            if (_torsoSr != null) _torsoSr.color = tint;
            if (_headSr != null) _headSr.color = tint;
            if (_footLeftSr != null) _footLeftSr.color = tint;
            if (_footRightSr != null) _footRightSr.color = tint;
            if (_handBackSr != null) _handBackSr.color = tint;
            if (_handFrontSr != null) _handFrontSr.color = tint;
            if (_capeSr != null) _capeSr.color = tint;
        }

        public void ApplyUnifiedHitFlash(Color flashColor, float amount)
        {
            SetFlashIfValid(_torsoSr, flashColor, amount);
            SetFlashIfValid(_headSr, flashColor, amount);
            SetFlashIfValid(_footLeftSr, flashColor, amount);
            SetFlashIfValid(_footRightSr, flashColor, amount);
            SetFlashIfValid(_handBackSr, flashColor, amount);
            SetFlashIfValid(_handFrontSr, flashColor, amount);
            SetFlashIfValid(_capeSr, flashColor, amount);
        }

        public void ClearUnifiedHitFlash()
        {
            ClearFlashIfValid(_torsoSr);
            ClearFlashIfValid(_headSr);
            ClearFlashIfValid(_footLeftSr);
            ClearFlashIfValid(_footRightSr);
            ClearFlashIfValid(_handBackSr);
            ClearFlashIfValid(_handFrontSr);
            ClearFlashIfValid(_capeSr);
        }

        public void UpdateArticulatedRig(
            float dt,
            CharacterClassType classType,
            HeroSpriteHelper.ViewDirection viewDir,
            bool visualFacingLeft,
            float charScale,
            Vector3 deltaMove,
            float totalHop,
            in HeroBodyPoseOffset combatPose,
            Transform weaponPivot,
            bool isAttacking,
            float rangerDrawTension,
            float worldY,
            in SecondaryPhysicsPose secondaryPose = default,
            float extraHeadOffsetY = 0f)
        {
            bool wantParts = CharacterMotionRuntime.ActiveConfig.EnableArticulatedParts
                          && HeroPartSpriteCatalog.HasArticulatedBody(classType, viewDir);

            if (!wantParts)
            {
                if (_partsActive)
                {
                    _partsActive = false;
                    _hasCachedBodySprites = false;
                    SetPartsVisible(false);
                }
                if (_torsoSr != null && (!_hasCachedBodySprites || _cachedSpriteClass != classType || _cachedSpriteDir != viewDir))
                {
                    _cachedSpriteClass = classType;
                    _cachedSpriteDir = viewDir;
                    _hasCachedBodySprites = true;
                    _torsoSr.sprite = HeroSpriteHelper.GetHeroSprite(classType, viewDir, 32);
                }
                return;
            }

            if (!_partsActive)
            {
                _partsActive = true;
                _hasCachedBodySprites = false;
                SetPartsVisible(true);
            }

            // 1. Apply segmented Torso & Head sprites only when class or direction changes
            if (!_hasCachedBodySprites || _cachedSpriteClass != classType || _cachedSpriteDir != viewDir)
            {
                _cachedSpriteClass = classType;
                _cachedSpriteDir = viewDir;
                _hasCachedBodySprites = true;
                _torsoSr.sprite = HeroPartSpriteCatalog.TryGetTorsoSprite(classType, viewDir);
                _headSr.sprite = HeroPartSpriteCatalog.TryGetHeadSprite(classType, viewDir);
            }
            _headSr.flipX = visualFacingLeft;
            _headSr.color = _currentTint;

            // Cute secondary head bounce lag, Verlet headgear sway & Wizard Blink delayed hat drop
            float targetLag = Mathf.Clamp((totalHop * 0.10f) + (combatPose.JumpHeight * 0.08f), -0.025f, 0.045f);
            _headLagY = Mathf.Lerp(_headLagY, targetLag, Mathf.Clamp01(dt * 20f));
            float secHeadX = secondaryPose.IsActive ? secondaryPose.HeadOffset.x : 0f;
            float secHeadY = secondaryPose.IsActive ? secondaryPose.HeadOffset.y : 0f;
            float secHeadTilt = secondaryPose.IsActive ? secondaryPose.HeadTiltZ : 0f;
            _headGo.transform.localPosition = new Vector3(secHeadX, _headLagY + secHeadY + extraHeadOffsetY, 0f);
            _headGo.transform.localRotation = Quaternion.Euler(0f, 0f, (-combatPose.TiltZ * 0.25f) + secHeadTilt);
            SortingLayerHelper.ApplyActorYSort(_headSr, worldY, 1);

            // 2. Independent 2-Foot Alternating Stride Cycle
            UpdateIndependentFeet(dt, classType, viewDir, visualFacingLeft, charScale, deltaMove, combatPose, worldY);

            // 3. Flowing CapeTail behind torso (Verlet secondary physics when enabled)
            UpdateCapeAccessory(dt, classType, viewDir, visualFacingLeft, charScale, deltaMove, totalHop, combatPose, secondaryPose, worldY);

            // 4. True 2-Hand Weapon Grip IK
            UpdateDualHandGripIk(classType, viewDir, visualFacingLeft, charScale, totalHop, combatPose, weaponPivot, isAttacking, rangerDrawTension, worldY);
        }

        private void UpdateIndependentFeet(
            float dt,
            CharacterClassType classType,
            HeroSpriteHelper.ViewDirection viewDir,
            bool visualFacingLeft,
            float charScale,
            Vector3 deltaMove,
            in HeroBodyPoseOffset combatPose,
            float worldY)
        {
            Sprite footSp = HeroPartSpriteCatalog.TryGetFootSprite(classType);
            bool showFeet = footSp != null;
            if (_footLeftGo.activeSelf != showFeet) _footLeftGo.SetActive(showFeet);
            if (_footRightGo.activeSelf != showFeet) _footRightGo.SetActive(showFeet);
            if (!showFeet) return;

            _footLeftSr.sprite = footSp;
            _footRightSr.sprite = footSp;
            _footLeftSr.flipX = visualFacingLeft;
            _footRightSr.flipX = visualFacingLeft;

            bool isMoving = deltaMove.sqrMagnitude > 0.00008f;
            float freq = classType == CharacterClassType.Ranger ? 19f : (classType == CharacterClassType.Wizard ? 13f : 16f);
            if (isMoving) _stridePhase += dt * freq;
            else _stridePhase = Mathf.Lerp(_stridePhase, Mathf.Round(_stridePhase / Mathf.PI) * Mathf.PI, Mathf.Clamp01(dt * 14f));

            float strideAmpX = isMoving ? (classType == CharacterClassType.Wizard ? 0.09f : 0.14f) * charScale : 0f;
            float liftAmpY = isMoving ? (classType == CharacterClassType.Wizard ? 0.055f : 0.095f) * charScale : 0f;
            float baseFootY = -0.25f * charScale + combatPose.JumpHeight;
            float stanceHalfX = (viewDir == HeroSpriteHelper.ViewDirection.Side ? 0.06f : 0.13f) * charScale;
            float footScale = 1.15f * charScale;

            float sinL = Mathf.Sin(_stridePhase);
            float liftL = Mathf.Max(0f, Mathf.Cos(_stridePhase)) * liftAmpY;
            float sinR = Mathf.Sin(_stridePhase + Mathf.PI);
            float liftR = Mathf.Max(0f, Mathf.Cos(_stridePhase + Mathf.PI)) * liftAmpY;

            _footLeftGo.transform.localPosition = new Vector3(-stanceHalfX + sinL * strideAmpX + combatPose.Offset.x * 0.4f, baseFootY + liftL, 0f);
            _footLeftGo.transform.localRotation = Quaternion.Euler(0f, 0f, -sinL * 14f);
            _footLeftGo.transform.localScale = Vector3.one * footScale;

            _footRightGo.transform.localPosition = new Vector3(stanceHalfX + sinR * strideAmpX + combatPose.Offset.x * 0.4f, baseFootY + liftR, 0f);
            _footRightGo.transform.localRotation = Quaternion.Euler(0f, 0f, -sinR * 14f);
            _footRightGo.transform.localScale = Vector3.one * footScale;

            SortingLayerHelper.ApplyActorYSort(_footLeftSr, worldY, -1);
            SortingLayerHelper.ApplyActorYSort(_footRightSr, worldY, -1);
        }

        private void UpdateCapeAccessory(
            float dt,
            CharacterClassType classType,
            HeroSpriteHelper.ViewDirection viewDir,
            bool visualFacingLeft,
            float charScale,
            Vector3 deltaMove,
            float totalHop,
            in HeroBodyPoseOffset combatPose,
            in SecondaryPhysicsPose secondaryPose,
            float worldY)
        {
            Sprite capeSp = HeroPartSpriteCatalog.TryGetCapeSprite(classType);
            // On Back view, the original sprite already depicts the full back cape seamlessly
            bool showCape = capeSp != null && viewDir != HeroSpriteHelper.ViewDirection.Back;
            if (_capeGo.activeSelf != showCape) _capeGo.SetActive(showCape);
            if (!showCape) return;

            _capeSr.sprite = capeSp;
            _capeSr.flipX = visualFacingLeft;

            float facingSign = visualFacingLeft ? -1f : 1f;
            float capeStretchY = 1f;
            Vector2 capeVerletOffset = Vector2.zero;

            if (secondaryPose.IsActive)
            {
                _capeSwayZ = secondaryPose.CapeAngleZ;
                capeStretchY = secondaryPose.CapeStretchY;
                capeVerletOffset = secondaryPose.CapeOffset * charScale;
            }
            else
            {
                float targetSway = Mathf.Clamp(-deltaMove.x * 110f, -24f, 24f) - combatPose.TiltZ * 0.9f;
                _capeSwayZ = Mathf.Lerp(_capeSwayZ, targetSway, Mathf.Clamp01(dt * 12f));
            }

            float backOffsetX = viewDir == HeroSpriteHelper.ViewDirection.Side ? (-facingSign * 0.10f * charScale) : 0f;
            _capeGo.transform.localPosition = new Vector3(
                backOffsetX + (combatPose.Offset.x * 0.6f) + capeVerletOffset.x,
                (0.04f * charScale) + totalHop + combatPose.JumpHeight + capeVerletOffset.y,
                0f);
            _capeGo.transform.localRotation = Quaternion.Euler(0f, 0f, _capeSwayZ);
            float baseScale = 1.20f * charScale;
            _capeGo.transform.localScale = new Vector3(baseScale, baseScale * capeStretchY, 1f);

            SortingLayerHelper.ApplyActorYSort(_capeSr, worldY, -2);
        }

        private void UpdateDualHandGripIk(
            CharacterClassType classType,
            HeroSpriteHelper.ViewDirection viewDir,
            bool visualFacingLeft,
            float charScale,
            float totalHop,
            in HeroBodyPoseOffset combatPose,
            Transform weaponPivot,
            bool isAttacking,
            float rangerDrawTension,
            float worldY)
        {
            Sprite frontSp = HeroPartSpriteCatalog.TryGetHandSprite(classType, isFront: true);
            Sprite backSp = HeroPartSpriteCatalog.TryGetHandSprite(classType, isFront: false);
            bool showHands = frontSp != null && backSp != null && weaponPivot != null;
            if (_handFrontGo.activeSelf != showHands) _handFrontGo.SetActive(showHands);
            if (_handBackGo.activeSelf != showHands) _handBackGo.SetActive(showHands);
            if (!showHands) return;

            _handFrontSr.sprite = frontSp;
            _handBackSr.sprite = backSp;
            _handFrontSr.flipX = visualFacingLeft;
            _handBackSr.flipX = visualFacingLeft;

            float handScale = 1.05f * charScale;
            Vector3 wPos = weaponPivot.localPosition;
            float wRotRad = weaponPivot.localRotation.eulerAngles.z * Mathf.Deg2Rad;
            Vector3 wRight = new Vector3(Mathf.Cos(wRotRad), Mathf.Sin(wRotRad), 0f);
            float facingSign = visualFacingLeft ? -1f : 1f;
            bool isBackView = viewDir == HeroSpriteHelper.ViewDirection.Back || viewDir == HeroSpriteHelper.ViewDirection.BackDiagonal;

            Vector3 frontPos;
            Vector3 backPos;

            if (classType == CharacterClassType.Warrior)
            {
                // Both armored gauntlets lock tightly onto the greatsword hilt & pommel
                frontPos = wPos + wRight * (0.04f * charScale);
                backPos = wPos - wRight * (0.09f * charScale);
            }
            else if (classType == CharacterClassType.Wizard)
            {
                // Front hand grips staff shaft; off-hand gestures dynamically upward when casting
                frontPos = wPos;
                float castLift = isAttacking ? 0.16f : 0.0f;
                backPos = new Vector3(
                    -facingSign * 0.24f * charScale + combatPose.Offset.x,
                    (-0.12f + castLift) * charScale + totalHop + combatPose.JumpHeight,
                    0f);
            }
            else
            {
                // Front archer glove holds bow riser; back glove pulls bowstring nock point!
                Vector3 bowForward = visualFacingLeft ? -wRight : wRight;
                frontPos = wPos + bowForward * (0.05f * charScale);
                float pullDist = (0.07f + rangerDrawTension * 0.21f) * charScale;
                backPos = wPos - bowForward * pullDist;
            }

            _handFrontGo.transform.localPosition = frontPos;
            _handFrontGo.transform.localScale = Vector3.one * handScale;
            _handBackGo.transform.localPosition = backPos;
            _handBackGo.transform.localScale = Vector3.one * (handScale * 0.94f);

            int frontOrder = isBackView && !isAttacking ? -1 : 3;
            int backOrder = isBackView ? -2 : (classType == CharacterClassType.Warrior ? 2 : -1);
            SortingLayerHelper.ApplyActorYSort(_handFrontSr, worldY, frontOrder);
            SortingLayerHelper.ApplyActorYSort(_handBackSr, worldY, backOrder);
        }

        private void SetPartsVisible(bool visible)
        {
            if (_headGo != null) _headGo.SetActive(visible);
            if (_footLeftGo != null) _footLeftGo.SetActive(visible);
            if (_footRightGo != null) _footRightGo.SetActive(visible);
            if (_handBackGo != null) _handBackGo.SetActive(visible);
            if (_handFrontGo != null) _handFrontGo.SetActive(visible);
            if (_capeGo != null) _capeGo.SetActive(visible);
        }

        private static GameObject CreatePart(string name, out SpriteRenderer sr, Transform parent)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            sr = go.AddComponent<SpriteRenderer>();
            HitFlashMaterialHelper.ApplyHitFlashMaterial(sr);
            return go;
        }

        private static void SetFlashIfValid(SpriteRenderer sr, Color col, float amt)
        {
            if (sr != null && sr.gameObject.activeInHierarchy) HitFlashMaterialHelper.SetFlash(sr, col, amt);
        }

        private static void ClearFlashIfValid(SpriteRenderer sr)
        {
            if (sr != null) HitFlashMaterialHelper.ClearFlashPreservingBlock(sr);
        }
    }
}
