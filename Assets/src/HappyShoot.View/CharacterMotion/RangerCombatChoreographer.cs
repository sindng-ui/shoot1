using UnityEngine;
using HappyShoot.View.Utils;

namespace HappyShoot.View.CharacterMotion
{
    /// <summary>
    /// Nimble chibi Ranger combat choreographer (0-GC):
    /// - 360-degree dynamic bow aiming with draw tension & bow flex
    /// - High-frequency bowstring twang vibration & nocked multishot arrows
    /// - Arrow Rain / Stellar Rain 75-degree skyward volley pose
    /// - Wind Glaive / Phantom Glaive 360-degree spin throw + return catch recoil
    /// </summary>
    public sealed class RangerCombatChoreographer
    {
        private static readonly Color NormalArrowColor = new Color(1.0f, 0.93f, 0.45f, 0.95f);
        private static readonly Color StormArrowColor = new Color(0.45f, 0.98f, 1.0f, 1.0f);

        private static Sprite _cachedPixelBarSprite;

        private RangerActionStyle _actionStyle = RangerActionStyle.None;
        private float _actionTimer;
        private float _actionDuration;

        private float _drawTension;
        private float _anticipationTimer;
        private float _anticipationDuration = 0.09f;
        private float _twangTimer;
        private float _aimHoldTimer;
        private Vector2 _aimDir = Vector2.right;
        private float _smoothedBowAngle;
        private int _nockedArrowCount = 1;
        private bool _isStormArrow;
        private bool _hasInfusionTint;
        private Color _infusionArrowTint;

        public float CurrentDrawTension => _drawTension;
        public int CurrentBowDrawState => _drawTension >= 0.65f ? 2 : (_drawTension >= 0.15f ? 1 : 0);
        public bool IsActivelyFiring => _actionTimer > 0f || _drawTension > 0.05f;

        public void SetInfusionArrowTint(bool active, Color tint)
        {
            _hasInfusionTint = active;
            _infusionArrowTint = tint;
        }

        public static Sprite GetOrCreateThinBarSprite()
        {
            if (_cachedPixelBarSprite != null) return _cachedPixelBarSprite;
            var tex = new Texture2D(4, 2, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            Color[] px = new Color[8];
            for (int i = 0; i < px.Length; i++) px[i] = Color.white;
            tex.SetPixels(px);
            tex.Apply(false, true);
            _cachedPixelBarSprite = Sprite.Create(tex, new Rect(0, 0, 4, 2), new Vector2(0.5f, 0.5f), 4f);
            return _cachedPixelBarSprite;
        }

        public void Reset()
        {
            _actionStyle = RangerActionStyle.None;
            _actionTimer = 0f;
            _drawTension = 0f;
            _anticipationTimer = 0f;
            _twangTimer = 0f;
            _aimHoldTimer = 0f;
            _nockedArrowCount = 1;
            _isStormArrow = false;
        }

        public void TriggerAnticipation(string skillId, Vector2 aimDir, float leadSeconds)
        {
            if (_actionStyle == RangerActionStyle.GlaiveSpinThrow || _actionStyle == RangerActionStyle.SkywardVolley)
                return;

            _aimDir = aimDir.sqrMagnitude > 0.001f ? aimDir.normalized : Vector2.right;
            _anticipationDuration = Mathf.Clamp(leadSeconds, 0.04f, 0.18f);
            _anticipationTimer = _anticipationDuration;
            _aimHoldTimer = 0.25f;
            _isStormArrow = !string.IsNullOrEmpty(skillId) && skillId.Contains("storm");
        }

        public void TriggerBowShot(Vector2 dir, int arrowCount, bool isStormBow)
        {
            _aimDir = dir.sqrMagnitude > 0.001f ? dir.normalized : Vector2.right;
            _nockedArrowCount = Mathf.Clamp(arrowCount, 1, 3);
            _isStormArrow = isStormBow;
            _anticipationTimer = 0f;
            _drawTension = 0f;
            _twangTimer = 0.11f;
            _aimHoldTimer = 0.26f;

            _actionStyle = RangerActionStyle.BowShot;
            _actionDuration = 0.15f;
            _actionTimer = _actionDuration;
        }

        public void TriggerArrowRain(bool isStellarRain)
        {
            _isStormArrow = isStellarRain;
            _anticipationTimer = 0f;
            _drawTension = 0f;
            _twangTimer = 0.14f;
            _aimHoldTimer = 0.30f;

            _actionStyle = RangerActionStyle.SkywardVolley;
            _actionDuration = 0.28f;
            _actionTimer = _actionDuration;
        }

        public void TriggerGlaiveThrow(Vector2 dir, bool isPhantom)
        {
            _aimDir = dir.sqrMagnitude > 0.001f ? dir.normalized : Vector2.right;
            _isStormArrow = isPhantom;
            _anticipationTimer = 0f;
            _drawTension = 0f;

            _actionStyle = RangerActionStyle.GlaiveSpinThrow;
            _actionDuration = 0.24f;
            _actionTimer = _actionDuration;
        }

        public void TriggerGlaiveCatch()
        {
            if (_actionStyle == RangerActionStyle.GlaiveSpinThrow || _actionStyle == RangerActionStyle.SkywardVolley)
                return;

            _actionStyle = RangerActionStyle.GlaiveCatch;
            _actionDuration = 0.12f;
            _actionTimer = _actionDuration;
        }

        public HeroBodyPoseOffset UpdateAndApplyWeapon(
            float dt,
            float charScale,
            float hop,
            bool visualFacingLeft,
            HeroSpriteHelper.ViewDirection viewDir,
            Transform weaponPivot,
            Transform weaponVisual,
            SpriteRenderer weaponSr,
            Transform stringUpper,
            Transform stringLower,
            SpriteRenderer[] nockedArrows,
            float worldY)
        {
            var pose = HeroBodyPoseOffset.Identity;
            float facingSign = visualFacingLeft ? -1f : 1f;

            if (_anticipationTimer > 0f)
            {
                _anticipationTimer = Mathf.Max(0f, _anticipationTimer - dt);
                float p = 1f - (_anticipationTimer / Mathf.Max(0.01f, _anticipationDuration));
                _drawTension = Mathf.SmoothStep(0f, 1f, p);
            }
            else
            {
                _drawTension = Mathf.MoveTowards(_drawTension, 0f, dt * 12f);
            }

            if (_twangTimer > 0f) _twangTimer = Mathf.Max(0f, _twangTimer - dt);
            if (_aimHoldTimer > 0f) _aimHoldTimer = Mathf.Max(0f, _aimHoldTimer - dt);

            float restAngle = visualFacingLeft ? 20f : -20f;
            float targetBowAngle = restAngle;
            bool bowAimingActive = _aimHoldTimer > 0f || _drawTension > 0.02f;
            if (bowAimingActive)
            {
                float rawAngle = Mathf.Atan2(_aimDir.y, _aimDir.x) * Mathf.Rad2Deg;
                // Keep bow sprite upright relative to flipX
                targetBowAngle = visualFacingLeft ? (rawAngle - 180f) : rawAngle;
            }

            Vector2 bowExtraOffset = Vector2.zero;
            float bowScaleX = 1.20f;
            float bowScaleY = 1.20f;

            if (_drawTension > 0.01f)
            {
                // Bow bends tautly as string pulls back
                bowScaleX = 1.20f * (1f - 0.12f * _drawTension);
                bowScaleY = 1.20f * (1f + 0.12f * _drawTension);
                pose.TiltZ = facingSign * 5f * _drawTension;
            }

            if (_actionTimer > 0f)
            {
                _actionTimer = Mathf.Max(0f, _actionTimer - dt);
                float t = _actionDuration > 0.0001f ? Mathf.Clamp01(1f - (_actionTimer / _actionDuration)) : 1f;

                switch (_actionStyle)
                {
                    case RangerActionStyle.BowShot:
                        {
                            float snap = Mathf.Sin(t * Mathf.PI);
                            bowExtraOffset = -_aimDir * (0.11f * snap);
                            bowScaleX *= 1f + 0.16f * snap;
                            bowScaleY *= 1f - 0.10f * snap;
                            pose.Offset = -_aimDir * (0.075f * snap);
                            pose.TiltZ = (_aimDir.x >= 0f ? 1f : -1f) * 7f * snap;
                            break;
                        }

                    case RangerActionStyle.SkywardVolley:
                        {
                            // Kneel low & aim bow 75 degrees skyward!
                            float env = Mathf.Sin(t * Mathf.PI);
                            targetBowAngle = visualFacingLeft ? -72f : 72f;
                            bowExtraOffset = new Vector2(0f, 0.24f * env);
                            bowScaleX *= 1f + 0.14f * env;
                            bowScaleY *= 1f + 0.10f * env;
                            pose.Offset = new Vector2(0f, -0.06f * env);
                            pose.ScaleMulX = 1f + 0.12f * env;
                            pose.ScaleMulY = 1f - 0.12f * env;
                            pose.TiltZ = facingSign * 10f * env;
                            break;
                        }

                    case RangerActionStyle.GlaiveSpinThrow:
                        {
                            // Cute 360-degree acrobatic body spin toss!
                            float spinEase = 1f - Mathf.Pow(1f - t, 2f);
                            pose.BodySpinAngleZ = -facingSign * 360f * spinEase;
                            pose.JumpHeight = Mathf.Sin(t * Mathf.PI) * 0.16f;
                            pose.Offset = _aimDir * (0.12f * Mathf.Sin(t * Mathf.PI));
                            bowExtraOffset = _aimDir * (0.14f * Mathf.Sin(t * Mathf.PI));
                            break;
                        }

                    case RangerActionStyle.GlaiveCatch:
                        {
                            // Snappy catch bounce recoil when glaive returns
                            float bounce = Mathf.Sin(t * Mathf.PI);
                            pose.ScaleMulX = 1f + 0.13f * bounce;
                            pose.ScaleMulY = 1f - 0.10f * bounce;
                            pose.TiltZ = facingSign * 8f * bounce;
                            break;
                        }
                }

                if (_actionTimer <= 0f) _actionStyle = RangerActionStyle.None;
            }

            _smoothedBowAngle = Mathf.LerpAngle(_smoothedBowAngle, targetBowAngle, Mathf.Clamp01(dt * 26f));

            float sideOffset = facingSign * 0.24f * charScale;
            float handY = -0.15f * charScale;
            if (weaponPivot != null)
            {
                weaponPivot.localPosition = new Vector3(
                    sideOffset + bowExtraOffset.x * charScale,
                    handY + bowExtraOffset.y * charScale + hop + pose.JumpHeight,
                    0f);
                weaponPivot.localRotation = Quaternion.Euler(0f, 0f, _smoothedBowAngle);
            }

            if (weaponVisual != null)
            {
                weaponVisual.localScale = new Vector3(bowScaleX * charScale, bowScaleY * charScale, 1f);
            }

            if (weaponSr != null)
            {
                weaponSr.flipX = visualFacingLeft;
                weaponSr.flipY = false;
                weaponSr.color = Color.white;
                bool isBack = viewDir == HeroSpriteHelper.ViewDirection.Back || viewDir == HeroSpriteHelper.ViewDirection.BackDiagonal;
                SortingLayerHelper.ApplyActorYSort(weaponSr, worldY, isBack ? -1 : 1);
            }

            UpdateBowstringAndArrows(visualFacingLeft, charScale, stringUpper, stringLower, nockedArrows);
            return pose;
        }

        private void UpdateBowstringAndArrows(
            bool visualFacingLeft,
            float charScale,
            Transform stringUpper,
            Transform stringLower,
            SpriteRenderer[] nockedArrows)
        {
            float pullBack = _drawTension * 0.18f;
            float twang = _twangTimer > 0f ? Mathf.Sin((_twangTimer / 0.11f) * Mathf.PI * 6f) * 0.055f * (_twangTimer / 0.11f) : 0f;
            float sign = visualFacingLeft ? 1f : -1f; // Pull toward archer body
            float midX = (sign * (0.05f + pullBack + twang)) * charScale;
            float halfH = 0.24f * charScale;
            float tipX = (sign * 0.04f) * charScale;

            bool showString = _drawTension > 0.02f || _twangTimer > 0.001f;
            PositionStringSegment(stringUpper, showString, new Vector2(tipX, halfH), new Vector2(midX, 0f));
            PositionStringSegment(stringLower, showString, new Vector2(tipX, -halfH), new Vector2(midX, 0f));

            if (nockedArrows == null) return;
            bool showArrows = _drawTension > 0.08f;
            int count = showArrows ? Mathf.Clamp(_nockedArrowCount, 1, nockedArrows.Length) : 0;
            Color arrowCol = _hasInfusionTint ? _infusionArrowTint : (_isStormArrow ? StormArrowColor : NormalArrowColor);

            for (int i = 0; i < nockedArrows.Length; i++)
            {
                var sr = nockedArrows[i];
                if (sr == null) continue;

                bool active = i < count;
                if (sr.enabled != active) sr.enabled = active;
                if (!active) continue;

                float fanDeg = count == 1 ? 0f : Mathf.Lerp(-14f, 14f, (float)i / (count - 1));
                sr.transform.localPosition = new Vector3(midX - sign * 0.14f * charScale, 0f, 0f);
                sr.transform.localRotation = Quaternion.Euler(0f, 0f, fanDeg);
                sr.transform.localScale = new Vector3(0.32f * charScale, 0.055f * charScale, 1f);
                sr.color = arrowCol;
            }
        }

        private static void PositionStringSegment(Transform seg, bool visible, Vector2 from, Vector2 to)
        {
            if (seg == null) return;
            if (seg.gameObject.activeSelf != visible) seg.gameObject.SetActive(visible);
            if (!visible) return;

            Vector2 diff = to - from;
            float len = diff.magnitude;
            float angle = Mathf.Atan2(diff.y, diff.x) * Mathf.Rad2Deg;
            seg.localPosition = (from + to) * 0.5f;
            seg.localRotation = Quaternion.Euler(0f, 0f, angle);
            seg.localScale = new Vector3(Mathf.Max(0.01f, len), 0.026f, 1f);
        }
    }
}
