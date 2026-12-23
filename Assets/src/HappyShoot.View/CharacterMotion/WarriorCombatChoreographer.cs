using UnityEngine;
using HappyShoot.Domain.Combat;
using HappyShoot.View.Cameras;
using HappyShoot.View.Utils;

namespace HappyShoot.View.CharacterMotion
{
    /// <summary>
    /// Cute-yet-exhilarating 4-beat Warrior combat choreographer (0-GC):
    /// - 3-hit Greatsword combo (Forehand -> Backhand -> Hop Overhead Slam) + 0.45s Follow-Through Hold + smooth return
    /// - Ground Stomp / Earthshaker leap-and-slam with blade tremor
    /// - Whirlwind / Tempest 8-direction chibi spin with extended blade & 360-degree ribbon
    /// </summary>
    public sealed class WarriorCombatChoreographer
    {
        private enum State
        {
            Idle,
            Anticipation,
            SlashSwing,
            SlashSettle,
            FollowThroughHold,
            ReturnToRest,
            GroundStomp,
            Whirlwind
        }

        private static readonly HeroSpriteHelper.ViewDirection[] SpinDirs =
        {
            HeroSpriteHelper.ViewDirection.Front,
            HeroSpriteHelper.ViewDirection.FrontDiagonal,
            HeroSpriteHelper.ViewDirection.Side,
            HeroSpriteHelper.ViewDirection.BackDiagonal,
            HeroSpriteHelper.ViewDirection.Back,
            HeroSpriteHelper.ViewDirection.BackDiagonal,
            HeroSpriteHelper.ViewDirection.Side,
            HeroSpriteHelper.ViewDirection.FrontDiagonal
        };

        private static readonly bool[] SpinFlipLeft =
        {
            false, false, false, false, false, true, true, true
        };

        private static readonly Color GoldInner = new Color(1.0f, 0.72f, 0.16f, 0.90f);
        private static readonly Color GoldOuter = new Color(1.0f, 0.99f, 0.92f, 1.0f);
        private static readonly Color BloodInner = new Color(0.92f, 0.12f, 0.30f, 0.92f);
        private static readonly Color BloodOuter = new Color(1.0f, 0.88f, 0.93f, 1.0f);
        private static readonly Color CycloneInner = new Color(0.26f, 0.80f, 0.98f, 0.86f);
        private static readonly Color CycloneOuter = new Color(0.92f, 0.99f, 1.0f, 1.0f);

        private State _state = State.Idle;
        private float _stateTimer;
        private float _stateDuration;

        private int _comboStep;
        private float _baseAngle;
        private float _startAngle;
        private float _overshootAngle;
        private float _settleAngle;
        private float _currentAngle;
        private float _returnStartAngle;
        private bool _isHeavyThirdOrBlood;
        private Vector2 _actionDir = Vector2.right;

        private bool _isEarthshaker;
        private float _whirlwindSpinAngle;
        private bool _whirlwindTempest;
        private Color _activeWeaponTint = Color.white;

        private bool _isBloodEaterActive;
        private bool _isPeakSmearFrame;
        private bool _hasInfusionRibbon;
        private Color _infusionInner;
        private Color _infusionOuter;

        private ProceduralSlashRibbonMesh _ribbonMesh;

        public bool IsControllingWeapon => _state != State.Idle;
        public bool IsActivelyAttacking => _state == State.SlashSwing || _state == State.SlashSettle || _state == State.GroundStomp || _state == State.Whirlwind;
        public bool IsPeakSmearFrame => _isPeakSmearFrame;
        public bool IsBloodEaterSwing => _isBloodEaterActive;
        public Color ActiveWeaponTint => _activeWeaponTint;

        public void SetInfusionRibbonColors(bool active, Color inner, Color outer)
        {
            _hasInfusionRibbon = active;
            _infusionInner = inner;
            _infusionOuter = outer;
        }

        public void Initialize(ProceduralSlashRibbonMesh ribbonMesh)
        {
            _ribbonMesh = ribbonMesh;
        }

        public void Reset()
        {
            _state = State.Idle;
            _stateTimer = 0f;
            _comboStep = 0;
            _isBloodEaterActive = false;
            _isPeakSmearFrame = false;
            _activeWeaponTint = Color.white;
            _ribbonMesh?.ClearImmediate();
        }

        public void TriggerAnticipation(string skillId, Vector2 aimDir, float leadSeconds)
        {
            if (_state == State.SlashSwing || _state == State.GroundStomp || _state == State.Whirlwind)
                return;

            _actionDir = aimDir.sqrMagnitude > 0.001f ? aimDir.normalized : Vector2.right;
            _baseAngle = Mathf.Atan2(_actionDir.y, _actionDir.x) * Mathf.Rad2Deg;

            int nextCombo = (_state == State.FollowThroughHold) ? ((_comboStep + 1) % 3) : 0;
            float sign = (nextCombo == 1) ? 1f : -1f;
            _startAngle = _baseAngle + sign * 96f;
            _state = State.Anticipation;
            _stateDuration = Mathf.Clamp(leadSeconds, 0.04f, 0.18f);
            _stateTimer = _stateDuration;
        }

        public void TriggerSlash(
            float dirAngle,
            float arcAngle,
            float radius,
            bool isBloodEater,
            bool emitCameraFeedback)
        {
            if (_state == State.FollowThroughHold || _state == State.SlashSettle)
            {
                _comboStep = (_comboStep + 1) % 3;
            }
            else if (_state != State.Anticipation)
            {
                _comboStep = 0;
            }

            float halfArc = Mathf.Max(25f, arcAngle * 0.5f);
            _baseAngle = dirAngle;
            float rad = dirAngle * Mathf.Deg2Rad;
            _actionDir = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad));
            _isHeavyThirdOrBlood = isBloodEater || _comboStep == 2;
            _isBloodEaterActive = isBloodEater;
            _activeWeaponTint = isBloodEater
                ? new Color(1.0f, 0.42f, 0.52f, 1f)
                : (_hasInfusionRibbon ? Color.Lerp(Color.white, _infusionOuter, 0.35f) : Color.white);

            bool isBackhand = (_comboStep == 1) && !isBloodEater;
            if (isBackhand)
            {
                _startAngle = _baseAngle + halfArc;
                _settleAngle = _baseAngle - halfArc;
                _overshootAngle = _settleAngle - 16f;
            }
            else
            {
                _startAngle = _baseAngle - halfArc;
                _settleAngle = _baseAngle + halfArc;
                _overshootAngle = _settleAngle + (_isHeavyThirdOrBlood ? 20f : 14f);
            }

            _currentAngle = _startAngle;
            _state = State.SlashSwing;
            _stateDuration = _isHeavyThirdOrBlood ? 0.072f : 0.056f;
            _stateTimer = _stateDuration;

            if (emitCameraFeedback)
            {
                CameraFollowView.Instance?.TriggerShake("slash", 0.11f, _isHeavyThirdOrBlood ? 0.20f : 0.14f, isHeavy: _isHeavyThirdOrBlood);
                CameraFollowView.Instance?.TriggerDirectionalKick(_actionDir, _isHeavyThirdOrBlood ? 0.11f : 0.08f);
            }

            if (_ribbonMesh != null && CharacterMotionRuntime.ActiveConfig.EnableSlashRibbonMesh)
            {
                float clampedR = Mathf.Clamp(radius, 1.4f, 4.8f);
                Color innerCol = _hasInfusionRibbon ? _infusionInner : (isBloodEater ? BloodInner : GoldInner);
                Color outerCol = _hasInfusionRibbon ? _infusionOuter : (isBloodEater ? BloodOuter : GoldOuter);
                _ribbonMesh.BeginSlash(clampedR * 0.24f, clampedR * 0.96f, innerCol, outerCol);
                _ribbonMesh.PushAngleSample(_startAngle);
            }
        }

        public void TriggerGroundStomp(Vector2 dir, bool isEarthshaker)
        {
            _actionDir = dir.sqrMagnitude > 0.001f ? dir.normalized : Vector2.right;
            _isEarthshaker = isEarthshaker;
            _activeWeaponTint = isEarthshaker ? new Color(1.0f, 0.85f, 0.45f, 1f) : Color.white;
            _state = State.GroundStomp;
            _stateDuration = 0.35f; // 0.05 crouch + 0.11 leap + 0.05 slam + 0.14 tremor
            _stateTimer = _stateDuration;
            _ribbonMesh?.ClearImmediate();
        }

        public void TriggerWhirlwind(bool isTempest)
        {
            _whirlwindTempest = isTempest;
            _whirlwindSpinAngle = 0f;
            _activeWeaponTint = isTempest ? new Color(0.70f, 0.95f, 1.0f, 1f) : Color.white;
            _state = State.Whirlwind;
            _stateDuration = isTempest ? 0.42f : 0.32f;
            _stateTimer = _stateDuration;

            if (_ribbonMesh != null && CharacterMotionRuntime.ActiveConfig.EnableSlashRibbonMesh)
            {
                Color innerCol = _hasInfusionRibbon ? _infusionInner : CycloneInner;
                Color outerCol = _hasInfusionRibbon ? _infusionOuter : CycloneOuter;
                _ribbonMesh.BeginSlash(0.45f, isTempest ? 2.8f : 2.15f, innerCol, outerCol);
                _ribbonMesh.PushAngleSample(0f);
            }
        }

        public HeroBodyPoseOffset UpdateAndApplyWeapon(
            float dt,
            float charScale,
            float hop,
            bool visualFacingLeft,
            Transform weaponPivot,
            Transform weaponVisual,
            SpriteRenderer weaponSr,
            float worldY)
        {
            _ribbonMesh?.TickFade(dt);
            _isPeakSmearFrame = false;
            var pose = HeroBodyPoseOffset.Identity;
            float restAngle = visualFacingLeft ? 135f : -45f;
            float handX = (visualFacingLeft ? -0.28f : 0.28f) * charScale;
            float handY = -0.10f * charScale;

            if (_state == State.Idle)
            {
                ApplyWeaponTransform(weaponPivot, weaponVisual, weaponSr, new Vector3(handX, handY + hop, 0f), restAngle, 1.3f * charScale, worldY, 1, Color.white);
                return pose;
            }

            _stateTimer -= dt;
            float elapsed = _stateDuration - Mathf.Max(0f, _stateTimer);
            float t = _stateDuration > 0.0001f ? Mathf.Clamp01(elapsed / _stateDuration) : 1f;

            switch (_state)
            {
                case State.Anticipation:
                    {
                        float pull = Mathf.Sin(t * Mathf.PI * 0.5f);
                        _currentAngle = Mathf.LerpAngle(restAngle, _startAngle, pull);
                        pose.Offset = -_actionDir * (0.06f * pull);
                        pose.ScaleMulX = 1f + 0.06f * pull;
                        pose.ScaleMulY = 1f - 0.06f * pull;
                        pose.TiltZ = (_actionDir.x >= 0f ? 1f : -1f) * 9f * pull;
                        ApplyWeaponTransform(weaponPivot, weaponVisual, weaponSr, new Vector3(handX * 0.85f, handY + hop + 0.04f * pull, 0f), _currentAngle, 1.34f * charScale, worldY, 2, _activeWeaponTint);
                        if (_stateTimer <= 0f) _state = State.Idle;
                        break;
                    }

                case State.SlashSwing:
                    {
                        // Fast ease-out cubic whip swing
                        _isPeakSmearFrame = t >= 0.12f && t <= 0.68f;
                        float ease = 1f - Mathf.Pow(1f - t, 3f);
                        float prevAngle = _currentAngle;
                        _currentAngle = Mathf.Lerp(_startAngle, _overshootAngle, ease);

                        if (_ribbonMesh != null && CharacterMotionRuntime.ActiveConfig.EnableSlashRibbonMesh)
                        {
                            // Sub-step 2 samples with a single GPU mesh upload per frame
                            _ribbonMesh.PushAngleSample(Mathf.Lerp(prevAngle, _currentAngle, 0.5f), rebuildNow: false);
                            _ribbonMesh.PushAngleSample(_currentAngle, rebuildNow: true);
                        }

                        float lunge = Mathf.Sin(t * Mathf.PI * 0.5f);
                        pose.Offset = _actionDir * ((_isHeavyThirdOrBlood ? 0.18f : 0.13f) * lunge);
                        pose.JumpHeight = _isHeavyThirdOrBlood ? Mathf.Sin(t * Mathf.PI) * 0.24f : 0f;
                        pose.ScaleMulX = 1f + 0.12f * Mathf.Sin(t * Mathf.PI);
                        pose.ScaleMulY = 1f - 0.09f * Mathf.Sin(t * Mathf.PI);
                        pose.TiltZ = (_actionDir.x >= 0f ? -1f : 1f) * 12f * lunge;

                        float bladeStretch = 1.35f + 0.22f * Mathf.Sin(t * Mathf.PI);
                        ApplyWeaponTransform(weaponPivot, weaponVisual, weaponSr, new Vector3(pose.Offset.x * 0.45f, (handY * 0.4f) + hop + pose.JumpHeight, 0f), _currentAngle, bladeStretch * charScale, worldY, 2, _activeWeaponTint);

                        if (_stateTimer <= 0f)
                        {
                            _ribbonMesh?.EndSlash(0.11f);
                            _state = State.SlashSettle;
                            _stateDuration = 0.06f;
                            _stateTimer = _stateDuration;
                        }
                        break;
                    }

                case State.SlashSettle:
                    {
                        _currentAngle = Mathf.Lerp(_overshootAngle, _settleAngle, Mathf.SmoothStep(0f, 1f, t));
                        float landingSquash = _isHeavyThirdOrBlood ? Mathf.Sin(t * Mathf.PI) * 0.14f : 0f;
                        pose.ScaleMulX = 1f + landingSquash;
                        pose.ScaleMulY = 1f - landingSquash * 0.85f;
                        pose.Offset = _actionDir * (0.09f * (1f - t));
                        ApplyWeaponTransform(weaponPivot, weaponVisual, weaponSr, new Vector3(handX * 0.5f, handY + hop, 0f), _currentAngle, 1.32f * charScale, worldY, 2, _activeWeaponTint);

                        if (_stateTimer <= 0f)
                        {
                            _state = State.FollowThroughHold;
                            _stateDuration = CharacterMotionRuntime.ActiveConfig.GetClampedFollowThroughHoldSeconds();
                            _stateTimer = _stateDuration;
                        }
                        break;
                    }

                case State.FollowThroughHold:
                    {
                        // Hold blade calmly at the swing endpoint ready to chain into backhand 2nd hit
                        float microBreathe = Mathf.Sin(elapsed * 9f) * 2.5f;
                        ApplyWeaponTransform(weaponPivot, weaponVisual, weaponSr, new Vector3(handX * 0.7f, handY + hop, 0f), _settleAngle + microBreathe, 1.30f * charScale, worldY, 2, Color.white);
                        if (_stateTimer <= 0f)
                        {
                            _returnStartAngle = _settleAngle;
                            _state = State.ReturnToRest;
                            _stateDuration = 0.15f;
                            _stateTimer = _stateDuration;
                        }
                        break;
                    }

                case State.ReturnToRest:
                    {
                        float smooth = Mathf.SmoothStep(0f, 1f, t);
                        _currentAngle = Mathf.LerpAngle(_returnStartAngle, restAngle, smooth);
                        ApplyWeaponTransform(weaponPivot, weaponVisual, weaponSr, new Vector3(handX, handY + hop, 0f), _currentAngle, 1.30f * charScale, worldY, 1, Color.white);
                        if (_stateTimer <= 0f)
                        {
                            _comboStep = 0;
                            _activeWeaponTint = Color.white;
                            _state = State.Idle;
                        }
                        break;
                    }

                case State.GroundStomp:
                    {
                        float peakH = _isEarthshaker ? 0.60f : 0.46f;
                        float weaponAngle;
                        Vector3 wPos;

                        if (elapsed < 0.05f)
                        {
                            // Phase 1: Cute crouch
                            float p = elapsed / 0.05f;
                            pose.ScaleMulX = 1f + 0.18f * p;
                            pose.ScaleMulY = 1f - 0.18f * p;
                            weaponAngle = Mathf.LerpAngle(restAngle, 95f, p);
                            wPos = new Vector3(handX * 0.5f, handY + 0.10f * p, 0f);
                        }
                        else if (elapsed < 0.16f)
                        {
                            // Phase 2: Air leap raising sword high overhead
                            float p = (elapsed - 0.05f) / 0.11f;
                            pose.JumpHeight = Mathf.Sin(p * Mathf.PI * 0.5f) * peakH;
                            pose.ScaleMulX = 0.90f;
                            pose.ScaleMulY = 1.14f;
                            weaponAngle = 90f;
                            wPos = new Vector3(0f, pose.JumpHeight + 0.36f * charScale, 0f);
                        }
                        else if (elapsed < 0.21f)
                        {
                            // Phase 3: Vertical slam down
                            float p = (elapsed - 0.16f) / 0.05f;
                            pose.JumpHeight = Mathf.Lerp(peakH, 0f, p * p);
                            pose.ScaleMulX = Mathf.Lerp(0.92f, 1.24f, p);
                            pose.ScaleMulY = Mathf.Lerp(1.12f, 0.78f, p);
                            weaponAngle = Mathf.Lerp(90f, -90f, p);
                            wPos = new Vector3(_actionDir.x * 0.20f * p, pose.JumpHeight + Mathf.Lerp(0.32f, -0.18f, p) * charScale, 0f);
                        }
                        else
                        {
                            // Phase 4: Grounded blade tremor & bounce settle
                            float p = Mathf.Clamp01((elapsed - 0.21f) / 0.14f);
                            float decay = 1f - p;
                            float tremor = Mathf.Sin(elapsed * 85f) * 7f * decay;
                            pose.ScaleMulX = 1f + 0.20f * decay;
                            pose.ScaleMulY = 1f - 0.18f * decay;
                            weaponAngle = -90f + tremor;
                            wPos = new Vector3(_actionDir.x * 0.20f * decay, -0.18f * charScale * decay + handY * p, 0f);
                        }

                        ApplyWeaponTransform(weaponPivot, weaponVisual, weaponSr, wPos, weaponAngle, 1.42f * charScale, worldY, 2, _activeWeaponTint);
                        if (_stateTimer <= 0f)
                        {
                            _activeWeaponTint = Color.white;
                            _state = State.Idle;
                        }
                        break;
                    }

                case State.Whirlwind:
                    {
                        float spinSpeed = _whirlwindTempest ? 1620f : 1440f;
                        float prevSpin = _whirlwindSpinAngle;
                        _whirlwindSpinAngle += spinSpeed * dt;

                        if (_ribbonMesh != null && CharacterMotionRuntime.ActiveConfig.EnableSlashRibbonMesh)
                        {
                            _ribbonMesh.PushAngleSample(Mathf.Lerp(prevSpin, _whirlwindSpinAngle, 0.5f), rebuildNow: false);
                            _ribbonMesh.PushAngleSample(_whirlwindSpinAngle, rebuildNow: true);
                        }

                        // Cycle 8-direction chibi sprites rapidly like a cute spinning top
                        int dirIdx = ((int)(elapsed / 0.035f)) & 7;
                        pose.OverrideViewDirection = true;
                        pose.ForcedViewDir = SpinDirs[dirIdx];
                        pose.ForcedFacingLeft = SpinFlipLeft[dirIdx];
                        pose.JumpHeight = 0.09f;
                        pose.ScaleMulX = 1.12f;
                        pose.ScaleMulY = 0.92f;

                        ApplyWeaponTransform(weaponPivot, weaponVisual, weaponSr, new Vector3(0f, 0.02f + hop, 0f), _whirlwindSpinAngle, 1.48f * charScale, worldY, 2, _activeWeaponTint);

                        if (_stateTimer <= 0f)
                        {
                            _ribbonMesh?.EndSlash(0.10f);
                            _activeWeaponTint = Color.white;
                            _state = State.Idle;
                        }
                        break;
                    }
            }

            return pose;
        }

        private static void ApplyWeaponTransform(
            Transform weaponPivot,
            Transform weaponVisual,
            SpriteRenderer weaponSr,
            Vector3 localPos,
            float rotZ,
            float scale,
            float worldY,
            int sortOffset,
            Color tint)
        {
            if (weaponPivot != null)
            {
                weaponPivot.localPosition = localPos;
                weaponPivot.localRotation = Quaternion.Euler(0f, 0f, rotZ);
            }
            if (weaponVisual != null)
            {
                weaponVisual.localScale = Vector3.one * scale;
            }
            if (weaponSr != null)
            {
                weaponSr.flipX = false;
                weaponSr.flipY = false;
                weaponSr.color = tint;
                SortingLayerHelper.ApplyActorYSort(weaponSr, worldY, sortOffset);
            }
        }
    }
}
