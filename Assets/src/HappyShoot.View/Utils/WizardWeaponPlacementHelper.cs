using UnityEngine;
using HappyShoot.Domain.Skills;

namespace HappyShoot.View.Utils
{
    /// <summary>
    /// 8-direction enum specifically for Wizard Staff placement tuning.
    /// </summary>
    public enum WizardStaffDirection
    {
        East = 0,        // 0° (Side, Right)
        SouthEast = 1,   // -45° (FrontDiagonal, Right) - Note: specifically requested by user
        South = 2,       // -90° (Front)
        SouthWest = 3,   // -135° (FrontDiagonal, Left)
        West = 4,        // 180° (Side, Left)
        NorthWest = 5,   // 135° (BackDiagonal, Left)
        North = 6,       // 90° (Back)
        NorthEast = 7    // 45° (BackDiagonal, Right)
    }

    /// <summary>
    /// Pure calculation helper for wizard staff placement, angles, and hand-snapping.
    /// Strictly modular and easily unit-testable across all 8+ view directions.
    /// </summary>
    public static class WizardWeaponPlacementHelper
    {
        public struct StaffPlacement
        {
            public Vector3 LocalPosition;
            public float RotationZ;
            public bool FlipX;
            public int SortingOrder;
            public Vector3 Scale;
            public Vector2 HandCenterWorld; // The actual target right-hand position for verification
            public WizardStaffDirection Direction;
        }

        /// <summary>
        /// Maps HeroSpriteHelper.ViewDirection and facingLeft to the 8-directional staff enum.
        /// </summary>
        public static WizardStaffDirection GetStaffDirection(HeroSpriteHelper.ViewDirection viewDir, bool isFacingLeft)
        {
            switch (viewDir)
            {
                case HeroSpriteHelper.ViewDirection.Side:
                    return isFacingLeft ? WizardStaffDirection.West : WizardStaffDirection.East;

                case HeroSpriteHelper.ViewDirection.FrontDiagonal:
                    return isFacingLeft ? WizardStaffDirection.SouthWest : WizardStaffDirection.SouthEast;

                case HeroSpriteHelper.ViewDirection.BackDiagonal:
                    return isFacingLeft ? WizardStaffDirection.NorthWest : WizardStaffDirection.NorthEast;

                case HeroSpriteHelper.ViewDirection.Back:
                    return WizardStaffDirection.North;

                case HeroSpriteHelper.ViewDirection.Front:
                default:
                    return WizardStaffDirection.South;
            }
        }

        /// <summary>
        /// Converts WizardStaffDirection back to ViewDirection and isFacingLeft (for previewing).
        /// </summary>
        public static void GetViewDirectionFromStaffDirection(WizardStaffDirection dir, out HeroSpriteHelper.ViewDirection viewDir, out bool isFacingLeft)
        {
            switch (dir)
            {
                case WizardStaffDirection.East:
                    viewDir = HeroSpriteHelper.ViewDirection.Side;
                    isFacingLeft = false;
                    break;
                case WizardStaffDirection.SouthEast:
                    viewDir = HeroSpriteHelper.ViewDirection.FrontDiagonal;
                    isFacingLeft = false;
                    break;
                case WizardStaffDirection.South:
                    viewDir = HeroSpriteHelper.ViewDirection.Front;
                    isFacingLeft = false;
                    break;
                case WizardStaffDirection.SouthWest:
                    viewDir = HeroSpriteHelper.ViewDirection.FrontDiagonal;
                    isFacingLeft = true;
                    break;
                case WizardStaffDirection.West:
                    viewDir = HeroSpriteHelper.ViewDirection.Side;
                    isFacingLeft = true;
                    break;
                case WizardStaffDirection.NorthWest:
                    viewDir = HeroSpriteHelper.ViewDirection.BackDiagonal;
                    isFacingLeft = true;
                    break;
                case WizardStaffDirection.North:
                    viewDir = HeroSpriteHelper.ViewDirection.Back;
                    isFacingLeft = false;
                    break;
                case WizardStaffDirection.NorthEast:
                    viewDir = HeroSpriteHelper.ViewDirection.BackDiagonal;
                    isFacingLeft = false;
                    break;
                default:
                    viewDir = HeroSpriteHelper.ViewDirection.Front;
                    isFacingLeft = false;
                    break;
            }
        }

        /// <summary>
        /// Calculates exact staff placement so it is gripped firmly in the wizard's dominant right hand.
        /// If customOffsets is provided, applies tuned per-direction offset settings.
        /// </summary>
        public static StaffPlacement CalculatePlacement(
            HeroSpriteHelper.ViewDirection viewDir,
            bool isFacingLeft,
            float castPulseProgress = 0f,
            WizardStaffOffsetsConfig customOffsets = null)
        {
            float pulse = Mathf.Sin(castPulseProgress * Mathf.PI);
            float castAngleOffset = isFacingLeft ? -pulse * 14f : pulse * 14f;
            float castHeightOffset = pulse * 0.05f;

            WizardStaffDirection staffDir = GetStaffDirection(viewDir, isFacingLeft);

            // Check if tuned configuration is available
            WizardStaffDirectionOffset tunedOffset = customOffsets?.GetOffsetByDirectionIndex((int)staffDir);
            if (tunedOffset != null)
            {
                float scaleVal = tunedOffset.Scale > 0.01f ? tunedOffset.Scale : 1.25f;
                return new StaffPlacement
                {
                    LocalPosition = new Vector3(tunedOffset.OffsetX, tunedOffset.OffsetY + castHeightOffset, 0f),
                    RotationZ = tunedOffset.RotationZ + castAngleOffset,
                    FlipX = tunedOffset.FlipX,
                    SortingOrder = tunedOffset.SortingOrder,
                    Scale = Vector3.one * scaleVal,
                    HandCenterWorld = new Vector2(tunedOffset.OffsetX, tunedOffset.OffsetY),
                    Direction = staffDir
                };
            }

            // Fallback default calculation
            bool isDiag = (viewDir == HeroSpriteHelper.ViewDirection.FrontDiagonal);
            bool isSide = (viewDir == HeroSpriteHelper.ViewDirection.Side);
            bool isBack = (viewDir == HeroSpriteHelper.ViewDirection.Back || viewDir == HeroSpriteHelper.ViewDirection.BackDiagonal);

            float handX = isSide ? (isFacingLeft ? -0.22f : 0.22f)
                        : (isDiag ? (isFacingLeft ? -0.26f : 0.26f)
                        : (isFacingLeft ? -0.28f : 0.28f));
            float handY = isBack ? -0.14f : -0.16f;

            float baseAngle = isFacingLeft ? 22f : -22f;
            bool weaponFlip = isFacingLeft;
            int sortingOrder = isBack ? 15 : 17;

            return new StaffPlacement
            {
                LocalPosition = new Vector3(handX, handY + castHeightOffset, 0f),
                RotationZ = baseAngle + castAngleOffset,
                FlipX = weaponFlip,
                SortingOrder = sortingOrder,
                Scale = Vector3.one * 1.25f,
                HandCenterWorld = new Vector2(handX, handY),
                Direction = staffDir
            };
        }
    }
}
