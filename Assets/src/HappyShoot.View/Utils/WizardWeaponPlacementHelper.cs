using UnityEngine;

namespace HappyShoot.View.Utils
{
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
        }

        /// <summary>
        /// Calculates exact staff placement so it is gripped firmly in the wizard's dominant right hand.
        /// </summary>
        public static StaffPlacement CalculatePlacement(
            HeroSpriteHelper.ViewDirection viewDir,
            bool isFacingLeft,
            float castPulseProgress = 0f)
        {
            float pulse = Mathf.Sin(castPulseProgress * Mathf.PI);
            float castAngleOffset = isFacingLeft ? -pulse * 14f : pulse * 14f;
            float castHeightOffset = pulse * 0.05f;

            bool isDiag = (viewDir == HeroSpriteHelper.ViewDirection.FrontDiagonal);
            bool isSide = (viewDir == HeroSpriteHelper.ViewDirection.Side);
            bool isBack = (viewDir == HeroSpriteHelper.ViewDirection.Back || viewDir == HeroSpriteHelper.ViewDirection.BackDiagonal);

            // Dominant hand position correctly aligned with chibi wizard sleeves & gloves:
            // - Side: Hand at +/- 0.22m
            // - Diagonal: Hand at +/- 0.26m
            // - Front / Back: Symmetrical hands at +/- 0.28m, height at -0.16m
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
                HandCenterWorld = new Vector2(handX, handY)
            };
        }
    }
}
