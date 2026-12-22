using UnityEngine;
using HappyShoot.Domain.Entities;
using HappyShoot.View.Utils;

namespace HappyShoot.View.Companion
{
    /// <summary>
    /// Encapsulates AI companion bobbing, 5-direction sprite facing, shadow squash, and weapon posture animation.
    /// Extracted from CompanionView to satisfy single-responsibility and <= 500-line limits.
    /// </summary>
    internal sealed class CompanionVisualAnimator
    {
        private readonly Transform _rootTransform;
        private readonly GameObject _bodyVisualGo;
        private readonly SpriteRenderer _bodySr;
        private readonly GameObject _shadowGo;
        private readonly GameObject _weaponPivotGo;
        private readonly SpriteRenderer _weaponSr;
        private readonly CompanionSlashEffect _slashEffect;
        private readonly CompanionType _companionType;
        private readonly CharacterClassType _classType;

        private float _walkBobTimer;
        private float _charScaleMultiplier = 1.0f;
        private HeroSpriteHelper.ViewDirection _currentViewDir = HeroSpriteHelper.ViewDirection.Front;

        public CompanionVisualAnimator(
            Transform rootTransform,
            GameObject bodyVisualGo,
            SpriteRenderer bodySr,
            GameObject shadowGo,
            GameObject weaponPivotGo,
            SpriteRenderer weaponSr,
            CompanionSlashEffect slashEffect,
            CompanionType companionType,
            CharacterClassType classType)
        {
            _rootTransform = rootTransform;
            _bodyVisualGo = bodyVisualGo;
            _bodySr = bodySr;
            _shadowGo = shadowGo;
            _weaponPivotGo = weaponPivotGo;
            _weaponSr = weaponSr;
            _slashEffect = slashEffect;
            _companionType = companionType;
            _classType = classType;
        }

        public void SetScale(float scaleMultiplier)
        {
            _charScaleMultiplier = Mathf.Max(0.5f, scaleMultiplier);
            if (_bodyVisualGo != null) _bodyVisualGo.transform.localScale = Vector3.one * (1.5f * _charScaleMultiplier);
            if (_weaponSr != null && _weaponSr.transform != null) _weaponSr.transform.localScale = Vector3.one * (1.3f * _charScaleMultiplier);
            if (_shadowGo != null) _shadowGo.transform.localScale = new Vector3(1.6f * _charScaleMultiplier, 0.8f * _charScaleMultiplier, 1f);
        }

        public float AdvanceSideScrollBob(bool isWalking, float dt)
        {
            if (!isWalking) return 0f;
            _walkBobTimer += dt * 14f;
            return Mathf.Abs(Mathf.Sin(_walkBobTimer)) * 0.12f;
        }

        public void UpdateTopDownAnimation(float dt, Vector3 deltaMove, MonsterEntity currentTarget)
        {
            bool isMoving = deltaMove.sqrMagnitude > 0.0001f;
            float hop = 0f;
            float baseScale = 1.5f * _charScaleMultiplier;

            if (isMoving)
            {
                _walkBobTimer += dt * 16f;
                hop = Mathf.Abs(Mathf.Sin(_walkBobTimer)) * 0.14f;
                float squashY = Mathf.Sin(_walkBobTimer * 2f) * 0.10f;
                float tiltZ = Mathf.Sin(_walkBobTimer) * 8.5f;

                if (_bodyVisualGo != null)
                {
                    _bodyVisualGo.transform.localPosition = new Vector3(0f, hop, 0f);
                    _bodyVisualGo.transform.localScale = new Vector3(baseScale * (1f - squashY * 0.5f), baseScale * (1f + squashY), 1f);
                    _bodyVisualGo.transform.localRotation = Quaternion.Euler(0f, 0f, tiltZ);
                }
                if (_shadowGo != null)
                {
                    float shadowScale = 1f - (hop * 0.6f);
                    _shadowGo.transform.localScale = new Vector3(1.6f * _charScaleMultiplier * shadowScale, 0.8f * _charScaleMultiplier * shadowScale, 1f);
                }
            }
            else
            {
                _walkBobTimer += dt * 3.5f;
                float breatheY = Mathf.Sin(_walkBobTimer) * 0.03f;
                if (_bodyVisualGo != null)
                {
                    _bodyVisualGo.transform.localPosition = Vector3.zero;
                    _bodyVisualGo.transform.localScale = new Vector3(baseScale * (1f - breatheY * 0.5f), baseScale * (1f + breatheY), 1f);
                    _bodyVisualGo.transform.localRotation = Quaternion.identity;
                }
                if (_shadowGo != null)
                {
                    _shadowGo.transform.localScale = new Vector3(1.6f * _charScaleMultiplier, 0.8f * _charScaleMultiplier, 1f);
                }
            }

            Vector2 aimOrMoveDir;
            bool faceLeft;
            if (isMoving)
            {
                aimOrMoveDir = new Vector2(deltaMove.x, deltaMove.y);
                faceLeft = deltaMove.x < -0.01f;
            }
            else if (currentTarget != null && !currentTarget.IsDead)
            {
                aimOrMoveDir = new Vector2(currentTarget.Position.X - _rootTransform.position.x, currentTarget.Position.Y - _rootTransform.position.y);
                faceLeft = currentTarget.Position.X < _rootTransform.position.x;
            }
            else
            {
                aimOrMoveDir = Vector2.down;
                faceLeft = false;
            }

            if (aimOrMoveDir.sqrMagnitude > 0.0001f)
            {
                float angleDeg = Mathf.Atan2(aimOrMoveDir.y, aimOrMoveDir.x) * Mathf.Rad2Deg;
                var newDir = EvaluateViewDirection(angleDeg);
                if (newDir != _currentViewDir || (_bodySr != null && _bodySr.sprite == null))
                {
                    _currentViewDir = newDir;
                    if (_bodySr != null) _bodySr.sprite = HeroSpriteHelper.GetHeroSprite(_classType, _currentViewDir, 32);
                }
            }

            if (_bodySr != null) _bodySr.flipX = faceLeft;

            if (_slashEffect == null || !_slashEffect.IsSlashing)
            {
                if (_weaponPivotGo != null)
                {
                    float compHandX = (faceLeft ? -0.26f : 0.26f) * _charScaleMultiplier;
                    float compHandY = -0.08f * _charScaleMultiplier;
                    _weaponPivotGo.transform.localPosition = new Vector3(compHandX, compHandY + hop, 0f);
                    float weaponWobble = isMoving ? Mathf.Sin(_walkBobTimer) * 8f : 0f;
                    float baseRestAngle = _companionType == CompanionType.Warrior
                        ? (faceLeft ? 135f : -45f)
                        : (faceLeft ? 25f : -25f);
                    _weaponPivotGo.transform.localRotation = Quaternion.Euler(0f, 0f, baseRestAngle + weaponWobble);
                }

                if (_weaponSr != null)
                {
                    _weaponSr.transform.localScale = Vector3.one * (1.3f * _charScaleMultiplier);
                    _weaponSr.flipX = faceLeft;
                    bool isBack = _currentViewDir == HeroSpriteHelper.ViewDirection.Back || _currentViewDir == HeroSpriteHelper.ViewDirection.BackDiagonal;
                    SortingLayerHelper.ApplyActorYSort(_weaponSr, _rootTransform.position.y, isBack ? -1 : 1);
                }
            }
        }

        private static HeroSpriteHelper.ViewDirection EvaluateViewDirection(float angleDeg)
        {
            if (angleDeg >= -112.5f && angleDeg <= -67.5f) return HeroSpriteHelper.ViewDirection.Front;
            if ((angleDeg > -157.5f && angleDeg < -112.5f) || (angleDeg > -67.5f && angleDeg < -22.5f)) return HeroSpriteHelper.ViewDirection.FrontDiagonal;
            if (angleDeg >= 67.5f && angleDeg <= 112.5f) return HeroSpriteHelper.ViewDirection.Back;
            if ((angleDeg > 22.5f && angleDeg < 67.5f) || (angleDeg > 112.5f && angleDeg < 157.5f)) return HeroSpriteHelper.ViewDirection.BackDiagonal;
            return HeroSpriteHelper.ViewDirection.Side;
        }
    }
}
