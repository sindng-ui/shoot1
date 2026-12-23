using UnityEngine;
using HappyShoot.View.Utils;

namespace HappyShoot.View.CharacterMotion
{
    /// <summary>
    /// Zero-GC additive body pose offset produced by class combat choreographers
    /// and composed onto HeroCharacterRigView's base cute locomotion.
    /// </summary>
    public struct HeroBodyPoseOffset
    {
        public Vector2 Offset;
        public float JumpHeight;
        public float ScaleMulX;
        public float ScaleMulY;
        public float TiltZ;
        public bool OverrideViewDirection;
        public HeroSpriteHelper.ViewDirection ForcedViewDir;
        public bool ForcedFacingLeft;
        public float BodySpinAngleZ;

        public static HeroBodyPoseOffset Identity => new HeroBodyPoseOffset
        {
            Offset = Vector2.zero,
            JumpHeight = 0f,
            ScaleMulX = 1f,
            ScaleMulY = 1f,
            TiltZ = 0f,
            OverrideViewDirection = false,
            ForcedViewDir = HeroSpriteHelper.ViewDirection.Front,
            ForcedFacingLeft = false,
            BodySpinAngleZ = 0f
        };
    }

    public enum WizardCastStyle
    {
        None = 0,
        FireballThrust = 1,
        SkywardLiftSlam = 2,
        ConductorLift = 3,
        ArcaneLevitation = 4
    }

    public enum RangerActionStyle
    {
        None = 0,
        BowShot = 1,
        SkywardVolley = 2,
        GlaiveSpinThrow = 3,
        GlaiveCatch = 4
    }
}
