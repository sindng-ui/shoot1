using UnityEngine;
using HappyShoot.Domain.Entities;
using HappyShoot.View.Cameras;
using HappyShoot.View.Config;
using HappyShoot.View.Utils;

namespace HappyShoot.View.Player
{
    /// <summary>
    /// Handles PlayerView weapon postures, Ranger bow recoil, Wizard staff casting pulse, and Warrior slash arcs.
    /// </summary>
    public sealed class PlayerWeaponAnimator
    {
        private const float SlashDuration = 0.18f;
        private const float RangerRecoilDuration = 0.14f;
        private const float WizardCastPulseDuration = 0.18f;

        private GameObject _weaponPivotGo, _weaponGo, _slashPivotGo, _slashVisualGo;
        private SpriteRenderer _weaponSr, _slashVisualSr;

        private float _slashVisualTimer, _slashBaseAngle, _slashHalfArc = 75f;
        private float _rangerRecoilTimer;
        private Vector2 _lastShootAimDir = Vector2.right;
        private float _wizardCastPulseTimer;

        public SpriteRenderer WeaponRenderer => _weaponSr;

        public void Initialize(
            GameObject weaponPivotGo, GameObject weaponGo, SpriteRenderer weaponSr,
            GameObject slashPivotGo, GameObject slashVisualGo, SpriteRenderer slashVisualSr)
        {
            _weaponPivotGo = weaponPivotGo;
            _weaponGo = weaponGo;
            _weaponSr = weaponSr;
            _slashPivotGo = slashPivotGo;
            _slashVisualGo = slashVisualGo;
            _slashVisualSr = slashVisualSr;
        }

        public void Reset()
        {
            _slashVisualTimer = 0f;
            _rangerRecoilTimer = 0f;
            _wizardCastPulseTimer = 0f;
            if (_slashPivotGo != null) _slashPivotGo.SetActive(false);
            if (_weaponPivotGo != null) _weaponPivotGo.transform.rotation = Quaternion.identity;
        }

        public void ApplyCharacterScale(float charScale)
        {
            if (_weaponGo != null) _weaponGo.transform.localScale = Vector3.one * (1.3f * charScale);
            if (_slashVisualGo != null) _slashVisualGo.transform.localScale = Vector3.one * (1.5f * charScale);
        }

        public void ApplyClassWeaponSprite(CharacterClassType classType)
        {
            if (_weaponSr != null) _weaponSr.sprite = HeroSpriteHelper.GetWeaponSprite(classType, 32);
        }

        public void TriggerRangerRecoil(Vector2 dir)
        {
            _rangerRecoilTimer = RangerRecoilDuration;
            _lastShootAimDir = dir.sqrMagnitude > 0.001f ? dir.normalized : Vector2.right;
        }

        public void TriggerWizardCastPulse() => _wizardCastPulseTimer = WizardCastPulseDuration;

        public void ExecuteSlashVisual(float playerY, float dirAngle, float arcAngle, float radius, Sprite sprite, Color weaponColor)
        {
            _slashBaseAngle = dirAngle;
            _slashHalfArc = Mathf.Max(15f, arcAngle * 0.5f);
            _slashVisualTimer = SlashDuration;
            CameraFollowView.Instance?.TriggerShake("slash", 0.12f, 0.18f);
            float rad = dirAngle * Mathf.Deg2Rad;
            CameraFollowView.Instance?.TriggerDirectionalKick(new Vector2(Mathf.Cos(rad), Mathf.Sin(rad)), 0.09f);

            if (_slashVisualSr != null) _slashVisualSr.sprite = sprite;
            if (_weaponSr != null)
            {
                _weaponSr.color = weaponColor;
                SortingLayerHelper.ApplyActorYSort(_weaponSr, playerY, 2);
            }

            if (_slashPivotGo == null) return;
            _slashPivotGo.SetActive(true);
            float initialAngle = _slashBaseAngle - _slashHalfArc;
            _slashPivotGo.transform.rotation = Quaternion.Euler(0f, 0f, initialAngle);
            if (_weaponPivotGo != null) _weaponPivotGo.transform.rotation = Quaternion.Euler(0f, 0f, initialAngle);
            if (_slashVisualSr != null)
            {
                _slashVisualSr.transform.localScale = Vector3.one * Mathf.Max(0.5f, radius / 3.52f);
                _slashVisualSr.transform.localPosition = Vector3.zero;
                _slashVisualSr.color = Color.white;
            }
        }

        public void ApplyRecoilKickback(GameObject bodyVisualGo)
        {
            if (_rangerRecoilTimer > 0f && bodyVisualGo != null)
            {
                float p = Mathf.Clamp01(1.0f - (_rangerRecoilTimer / RangerRecoilDuration));
                float snap = Mathf.Sin(p * Mathf.PI);
                bodyVisualGo.transform.localPosition += new Vector3(-_lastShootAimDir.x * snap * 0.06f, 0f, 0f);
            }
        }

        public void UpdateWeaponAndClassVisuals(
            float dt,
            CharacterClassType classType,
            float playerY,
            float hop,
            float charScale,
            bool isFacingLeft,
            HeroSpriteHelper.ViewDirection newDir)
        {
            if (_slashVisualTimer > 0f || _weaponPivotGo == null) return;

            if (classType == CharacterClassType.Ranger)
            {
                float recoilX = 0f, recoilY = 0f, bowScaleBonus = 0f;
                if (_rangerRecoilTimer > 0f)
                {
                    _rangerRecoilTimer -= dt;
                    float p = Mathf.Clamp01(1.0f - (_rangerRecoilTimer / RangerRecoilDuration));
                    float snap = Mathf.Sin(p * Mathf.PI);
                    recoilX = -_lastShootAimDir.x * snap * 0.12f;
                    recoilY = -_lastShootAimDir.y * snap * 0.08f;
                    bowScaleBonus = snap * 0.22f;
                }

                float sideOffset = (isFacingLeft ? -0.24f : 0.24f) * charScale;
                float handY = -0.16f * charScale;
                _weaponPivotGo.transform.localPosition = new Vector3(sideOffset + (recoilX * charScale), handY + (recoilY * charScale) + hop, 0f);
                _weaponPivotGo.transform.rotation = Quaternion.Euler(0f, 0f, isFacingLeft ? 25f : -25f);
                if (_weaponSr != null) _weaponSr.flipX = isFacingLeft;
                if (_weaponGo != null) _weaponGo.transform.localScale = Vector3.one * ((1.2f + bowScaleBonus) * charScale);
            }
            else if (classType == CharacterClassType.Wizard)
            {
                float castProgress = (_wizardCastPulseTimer > 0f) ? Mathf.Clamp01(1.0f - (_wizardCastPulseTimer / WizardCastPulseDuration)) : 0f;
                if (_wizardCastPulseTimer > 0f) _wizardCastPulseTimer -= dt;

                var staffOffsets = SkillConfigRepository.Instance?.GetConfig()?.WizardStaffOffsets;
                var placement = WizardWeaponPlacementHelper.CalculatePlacement(newDir, isFacingLeft, castProgress, staffOffsets);
                _weaponPivotGo.transform.localPosition = new Vector3(
                    placement.LocalPosition.x * charScale,
                    (placement.LocalPosition.y * charScale) + hop,
                    0f);
                _weaponPivotGo.transform.rotation = Quaternion.Euler(0f, 0f, placement.RotationZ);
                if (_weaponSr != null)
                {
                    _weaponSr.flipX = placement.FlipX;
                    int weaponOffset = placement.SortingOrder - 16;
                    SortingLayerHelper.ApplyActorYSort(_weaponSr, playerY, weaponOffset);
                }
                if (_weaponGo != null) _weaponGo.transform.localScale = placement.Scale * charScale;
            }
            else
            {
                float warriorHandX = (isFacingLeft ? -0.28f : 0.28f) * charScale;
                float warriorHandY = -0.10f * charScale;
                _weaponPivotGo.transform.localPosition = new Vector3(warriorHandX, warriorHandY + hop, 0f);
                _weaponPivotGo.transform.rotation = Quaternion.Euler(0f, 0f, isFacingLeft ? 135f : -45f);
                if (_weaponGo != null) _weaponGo.transform.localScale = Vector3.one * (1.3f * charScale);
            }

            if (_weaponSr != null)
            {
                _weaponSr.flipY = false;
                if (classType != CharacterClassType.Wizard)
                {
                    if (classType == CharacterClassType.Warrior) _weaponSr.flipX = false;
                    int offset = (newDir == HeroSpriteHelper.ViewDirection.Back || newDir == HeroSpriteHelper.ViewDirection.BackDiagonal) ? -1 : 1;
                    SortingLayerHelper.ApplyActorYSort(_weaponSr, playerY, offset);
                }
            }
        }

        public void UpdateSlashVisuals(float dt, float playerY, SpriteRenderer bodySr)
        {
            if (_slashVisualTimer <= 0f) return;

            _slashVisualTimer -= dt;
            float progress = Mathf.Clamp01(1.0f - (_slashVisualTimer / SlashDuration));
            float currentAngle = _slashBaseAngle + Mathf.Lerp(-_slashHalfArc, _slashHalfArc, Mathf.SmoothStep(0f, 1f, progress));

            if (_slashPivotGo != null) _slashPivotGo.transform.rotation = Quaternion.Euler(0f, 0f, currentAngle);
            if (_weaponPivotGo != null) _weaponPivotGo.transform.rotation = Quaternion.Euler(0f, 0f, currentAngle);

            if (_slashVisualSr != null)
            {
                Color c = _slashVisualSr.color;
                c.a = Mathf.Sin(progress * Mathf.PI) * 0.95f;
                _slashVisualSr.color = c;
            }

            if (_slashVisualTimer <= 0f)
            {
                if (_slashPivotGo != null) _slashPivotGo.SetActive(false);
                if (_weaponSr != null) SortingLayerHelper.ApplyActorYSort(_weaponSr, playerY, 1);
                if (_weaponPivotGo != null)
                {
                    bool isFlipped = bodySr != null && bodySr.flipX;
                    _weaponPivotGo.transform.rotation = Quaternion.Euler(0f, 0f, isFlipped ? 135f : -45f);
                }
            }
        }
    }
}
