using UnityEngine;
using HappyShoot.Domain.Combat;
using HappyShoot.Domain.Entities;
using HappyShoot.View.Utils;

namespace HappyShoot.View.CharacterMotion
{
    /// <summary>
    /// Phase 7 Stage E zero-GC MaterialPropertyBlock controller for HappyShoot/HeroChibiUnlit (Zero-Blur).
    /// Drives 1px silhouette rim highlight, diagonal weapon metallic/gem glint sweep, and velocity shear
    /// while remaining 100% compatible with HitFlashMaterialHelper (_FlashColor / _FlashAmount).
    /// </summary>
    public sealed class HeroChibiShaderController
    {
        private static readonly int RimColorId = Shader.PropertyToID("_RimColor");
        private static readonly int RimIntensityId = Shader.PropertyToID("_RimIntensity");
        private static readonly int GlintColorId = Shader.PropertyToID("_GlintColor");
        private static readonly int GlintPhaseId = Shader.PropertyToID("_GlintPhase");
        private static readonly int GlintStrengthId = Shader.PropertyToID("_GlintStrength");
        private static readonly int ShearXyId = Shader.PropertyToID("_ShearXY");
        private static readonly int ShearPivotWsId = Shader.PropertyToID("_ShearPivotWS");

        private static Material _sharedHeroMaterial;
        private static bool _shaderSearched;
        private static MaterialPropertyBlock _sharedBlock;

        private float _glintTimer;
        private float _lastRimIntensity;
        private float _lastGlintPhase = -2f;
        private Vector2 _lastShear;

        private bool _wasDisabledCleared;
        private bool _hasAppliedBlock;
        private Color _appliedRimColor;
        private float _appliedRimIntensity;
        private float _appliedGlintPhase = -2f;
        private float _appliedGlintStrength;
        private Vector2 _appliedShear;
        private Vector2 _appliedPivot;
        private bool _appliedPivotActive;

        public float LastRimIntensity => _lastRimIntensity;
        public float LastGlintPhase => _lastGlintPhase;
        public Vector2 LastShear => _lastShear;
        public Vector2 LastAppliedPivot => _appliedPivot;

        public static Material GetSharedHeroMaterial()
        {
            if (_sharedHeroMaterial != null) return _sharedHeroMaterial;
            if (_shaderSearched) return HitFlashMaterialHelper.GetSharedFlashMaterial();
            _shaderSearched = true;

            Shader shader = Shader.Find("HappyShoot/HeroChibiUnlit");
            if (shader == null)
            {
                shader = Resources.Load<Shader>("Shaders/HeroChibiUnlit");
            }

            if (shader != null)
            {
                _sharedHeroMaterial = new Material(shader)
                {
                    name = "Shared_HeroChibiUnlit"
                };
                return _sharedHeroMaterial;
            }

            return HitFlashMaterialHelper.GetSharedFlashMaterial();
        }

        public static void ClearSharedCacheForTests()
        {
            _shaderSearched = false;
            if (_sharedHeroMaterial != null)
            {
                if (Application.isPlaying) Object.Destroy(_sharedHeroMaterial);
                else Object.DestroyImmediate(_sharedHeroMaterial);
                _sharedHeroMaterial = null;
            }
        }

        public void Reset()
        {
            _glintTimer = 0f;
            _lastRimIntensity = 0f;
            _lastGlintPhase = -2f;
            _lastShear = Vector2.zero;
            _wasDisabledCleared = false;
            _hasAppliedBlock = false;
            _appliedPivot = Vector2.zero;
            _appliedPivotActive = false;
        }

        public void ApplyMaterialToRig(SpriteRenderer bodySr, HeroDualHandRigController dualHandRig, SpriteRenderer weaponSr)
        {
            Material mat = GetSharedHeroMaterial();
            if (mat == null) return;

            AssignMat(bodySr, mat);
            AssignMat(weaponSr, mat);
            if (dualHandRig != null)
            {
                AssignMat(dualHandRig.HeadRenderer, mat);
                AssignMat(dualHandRig.FootLeftRenderer, mat);
                AssignMat(dualHandRig.FootRightRenderer, mat);
                AssignMat(dualHandRig.HandFrontRenderer, mat);
                AssignMat(dualHandRig.HandBackRenderer, mat);
                AssignMat(dualHandRig.CapeRenderer, mat);
            }
        }

        public void UpdateShaderProperties(
            float dt,
            CharacterClassType classType,
            Vector3 deltaMove,
            bool isDashing,
            bool isAttacking,
            in HeroEvolutionVisualSnapshot evo,
            WeaponInfusionElement infusion,
            SpriteRenderer bodySr,
            HeroDualHandRigController dualHandRig,
            SpriteRenderer weaponSr)
        {
            var cfg = CharacterMotionRuntime.ActiveConfig;
            if (!cfg.EnableHeroChibiShader)
            {
                _lastRimIntensity = 0f;
                _lastGlintPhase = -2f;
                _lastShear = Vector2.zero;
                _hasAppliedBlock = false;
                _appliedPivot = Vector2.zero;
                _appliedPivotActive = false;
                if (!_wasDisabledCleared)
                {
                    _wasDisabledCleared = true;
                    ApplyBlockToAll(bodySr, dualHandRig, weaponSr, Color.white, 0f, Color.white, -2f, 0f, Vector2.zero, Vector4.zero);
                }
                return;
            }
            _wasDisabledCleared = false;

            float stepDt = dt > 0f ? Mathf.Clamp(dt, 0.001f, 0.05f) : 0f;
            Vector2 vel = stepDt > 0f ? new Vector2(deltaMove.x / stepDt, deltaMove.y / stepDt) : Vector2.zero;

            // 1. Dynamic 1px rim highlight color & intensity
            Color rimColor = ResolveRimColor(classType, in evo, infusion);
            float baseRim = cfg.GetClampedRimIntensity();
            float tierBoost = evo.Tier >= HeroWeaponTier.Tier3Evolved ? 0.25f : (evo.Tier >= HeroWeaponTier.Tier2Master ? 0.12f : 0f);
            float actionBoost = (isDashing ? 0.30f : 0f) + (isAttacking ? 0.14f : 0f);
            _lastRimIntensity = Mathf.Clamp(baseRim + tierBoost + actionBoost, 0f, 1.25f);

            // 2. Periodic diagonal metallic/gem glint sweep across weapon
            float glintCycle = (evo.Tier >= HeroWeaponTier.Tier2Master || infusion != WeaponInfusionElement.None) ? 1.85f : 2.60f;
            _glintTimer = (_glintTimer + stepDt) % glintCycle;
            float sweepU = _glintTimer / 0.55f;
            _lastGlintPhase = sweepU <= 1.0f ? Mathf.Lerp(-0.35f, 2.35f, sweepU) : -2.0f;
            float glintStrength = cfg.GetClampedGlintStrength()
                * (evo.Tier >= HeroWeaponTier.Tier3Evolved ? 1.25f : (evo.MaxRuneLevel >= 1 ? 1.12f : 1.0f));
            Color glintColor = Color.Lerp(Color.white, rimColor, 0.45f);

            // 3. Smooth clamped velocity directional shear anchored to unified character world pivot
            float shearScale = cfg.GetClampedShearStrength() * (isDashing ? 1.35f : 1.0f);
            HeroStageEShaderMath.ComputeVelocityShear(vel.x, vel.y, shearScale, out float targetSx, out float targetSy);
            if (stepDt > 0f)
            {
                float smoothT = Mathf.Clamp01(stepDt * 18f);
                _lastShear = Vector2.Lerp(_lastShear, new Vector2(targetSx, targetSy), smoothT);
                if (_lastShear.sqrMagnitude < 0.000004f && targetSx == 0f && targetSy == 0f)
                {
                    _lastShear = Vector2.zero;
                }
            }
            else
            {
                _lastShear = Vector2.zero;
            }

            Vector3 pivotPos = bodySr != null ? bodySr.transform.position : Vector3.zero;
            bool hasActiveShear = _lastShear.sqrMagnitude > 0.000004f;
            Vector4 shearPivotWs = hasActiveShear ? new Vector4(pivotPos.x, pivotPos.y, 1f, 0f) : Vector4.zero;
            bool pivotDirty = (hasActiveShear != _appliedPivotActive)
                || (hasActiveShear && (Mathf.Abs(_appliedPivot.x - pivotPos.x) > 0.001f || Mathf.Abs(_appliedPivot.y - pivotPos.y) > 0.001f));

            bool dirty = !_hasAppliedBlock
                || pivotDirty
                || Mathf.Abs(_appliedRimIntensity - _lastRimIntensity) > 0.005f
                || Mathf.Abs(_appliedGlintPhase - _lastGlintPhase) > 0.01f
                || Mathf.Abs(_appliedGlintStrength - glintStrength) > 0.005f
                || Mathf.Abs(_appliedShear.x - _lastShear.x) > 0.002f
                || Mathf.Abs(_appliedShear.y - _lastShear.y) > 0.002f
                || _appliedRimColor != rimColor;

            if (!dirty) return;

            _hasAppliedBlock = true;
            _appliedRimColor = rimColor;
            _appliedRimIntensity = _lastRimIntensity;
            _appliedGlintPhase = _lastGlintPhase;
            _appliedGlintStrength = glintStrength;
            _appliedShear = _lastShear;
            _appliedPivot = new Vector2(pivotPos.x, pivotPos.y);
            _appliedPivotActive = hasActiveShear;

            ApplyBlockToAll(bodySr, dualHandRig, weaponSr, rimColor, _lastRimIntensity, glintColor, _lastGlintPhase, glintStrength, _lastShear, shearPivotWs);
        }

        private static void ApplyBlockToAll(
            SpriteRenderer bodySr,
            HeroDualHandRigController dualHandRig,
            SpriteRenderer weaponSr,
            Color rimColor,
            float rimIntensity,
            Color glintColor,
            float glintPhase,
            float glintStrength,
            Vector2 shear,
            Vector4 shearPivotWs)
        {
            if (_sharedBlock == null) _sharedBlock = new MaterialPropertyBlock();

            ApplyBlock(bodySr, rimColor, rimIntensity, glintColor, -2f, 0f, shear, shearPivotWs);
            if (dualHandRig != null)
            {
                ApplyBlock(dualHandRig.HeadRenderer, rimColor, rimIntensity, glintColor, -2f, 0f, shear, shearPivotWs);
                ApplyBlock(dualHandRig.CapeRenderer, rimColor, rimIntensity * 0.85f, glintColor, -2f, 0f, shear, shearPivotWs);
                ApplyBlock(dualHandRig.FootLeftRenderer, rimColor, rimIntensity * 0.6f, glintColor, -2f, 0f, Vector2.zero, Vector4.zero);
                ApplyBlock(dualHandRig.FootRightRenderer, rimColor, rimIntensity * 0.6f, glintColor, -2f, 0f, Vector2.zero, Vector4.zero);
                ApplyBlock(dualHandRig.HandFrontRenderer, rimColor, rimIntensity * 0.8f, glintColor, -2f, 0f, Vector2.zero, Vector4.zero);
                ApplyBlock(dualHandRig.HandBackRenderer, rimColor, rimIntensity * 0.7f, glintColor, -2f, 0f, Vector2.zero, Vector4.zero);
            }
            // Weapon gets crisp metallic/gem glint sweep + rim highlight (no vertex shear so grip stays locked!)
            ApplyBlock(weaponSr, rimColor, rimIntensity * 0.75f, glintColor, glintPhase, glintStrength, Vector2.zero, Vector4.zero);
        }

        private static void ApplyBlock(
            SpriteRenderer sr,
            Color rimColor,
            float rimIntensity,
            Color glintColor,
            float glintPhase,
            float glintStrength,
            Vector2 shear,
            Vector4 shearPivotWs)
        {
            if (sr == null) return;
            sr.GetPropertyBlock(_sharedBlock);
            _sharedBlock.SetColor(RimColorId, rimColor);
            _sharedBlock.SetFloat(RimIntensityId, rimIntensity);
            _sharedBlock.SetColor(GlintColorId, glintColor);
            _sharedBlock.SetFloat(GlintPhaseId, glintPhase);
            _sharedBlock.SetFloat(GlintStrengthId, glintStrength);
            _sharedBlock.SetVector(ShearXyId, new Vector4(shear.x, shear.y, 0f, 0f));
            _sharedBlock.SetVector(ShearPivotWsId, shearPivotWs);
            sr.SetPropertyBlock(_sharedBlock);
        }

        private static Color ResolveRimColor(CharacterClassType classType, in HeroEvolutionVisualSnapshot evo, WeaponInfusionElement infusion)
        {
            if (infusion != WeaponInfusionElement.None)
            {
                return infusion switch
                {
                    WeaponInfusionElement.Fire => new Color(1.00f, 0.56f, 0.20f, 1f),
                    WeaponInfusionElement.Frost => new Color(0.48f, 0.94f, 1.00f, 1f),
                    WeaponInfusionElement.Lightning => new Color(1.00f, 0.96f, 0.44f, 1f),
                    _ => new Color(0.84f, 0.56f, 1.00f, 1f)
                };
            }

            if (evo.RuneGlow != ForgeRuneGlowTheme.None)
            {
                return HeroVisualEvolutionController.ResolveRuneGlowColor(evo.RuneGlow);
            }

            return classType switch
            {
                CharacterClassType.Warrior => new Color(1.00f, 0.84f, 0.42f, 1f),
                CharacterClassType.Wizard => new Color(0.62f, 0.86f, 1.00f, 1f),
                _ => new Color(0.56f, 1.00f, 0.68f, 1f)
            };
        }

        private static void AssignMat(SpriteRenderer sr, Material mat)
        {
            if (sr != null) sr.sharedMaterial = mat;
        }
    }
}
