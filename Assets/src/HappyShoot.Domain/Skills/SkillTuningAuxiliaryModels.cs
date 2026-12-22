using System;

namespace HappyShoot.Domain.Skills
{
    [Serializable]
    public class CharacterScaleConfig
    {
        public float WarriorScale = 1.0f;
        public float RangerScale = 1.0f;
        public float WizardScale = 1.0f;
        public bool IsCustom = false;
    }

    [Serializable]
    public class CompanionTuningConfig
    {
        public float FinalDamageScale = 0.3333333f;
        public float PassiveScale = 0.3333333f;
        public float RegroupRadius = 5.0f;
        public float RegroupArrivalDistance = 2.6f;
        public float MoveSpeedMultiplier = 1.0f;
        public float WarriorEngageRange = 3.8f;
        public float RangerSnipingRange = 12.0f;
        public bool PrioritizeProtectWizard = false;
    }

    [Serializable]
    public class CritStatConfig
    {
        public float CritChance = 0.10f;
        public float CritDamageMultiplier = 1.50f;
        public float AttackPowerMultiplier = 1.00f;
        public float MoveSpeed = 5.00f;
        public float Armor = 0f;
        public float CooldownReduction = 0f;
        public bool IsCustom = false;
    }

    [Serializable]
    public class WizardStaffDirectionOffset
    {
        public float OffsetX = 0.26f;
        public float OffsetY = -0.16f;
        public float RotationZ = -22f;
        public int SortingOrder = 17;
        public float Scale = 1.25f;
        public bool FlipX = false;

        public WizardStaffDirectionOffset Clone()
        {
            return new WizardStaffDirectionOffset
            {
                OffsetX = this.OffsetX,
                OffsetY = this.OffsetY,
                RotationZ = this.RotationZ,
                SortingOrder = this.SortingOrder,
                Scale = this.Scale,
                FlipX = this.FlipX
            };
        }
    }

    [Serializable]
    public class WizardStaffOffsetsConfig
    {
        public WizardStaffDirectionOffset East = new WizardStaffDirectionOffset { OffsetX = 0.22f, OffsetY = -0.16f, RotationZ = -22f, SortingOrder = 17, Scale = 1.25f, FlipX = false };
        public WizardStaffDirectionOffset SouthEast = new WizardStaffDirectionOffset { OffsetX = 0.26f, OffsetY = -0.16f, RotationZ = -22f, SortingOrder = 17, Scale = 1.25f, FlipX = false };
        public WizardStaffDirectionOffset South = new WizardStaffDirectionOffset { OffsetX = 0.28f, OffsetY = -0.16f, RotationZ = -22f, SortingOrder = 17, Scale = 1.25f, FlipX = false };
        public WizardStaffDirectionOffset SouthWest = new WizardStaffDirectionOffset { OffsetX = -0.26f, OffsetY = -0.16f, RotationZ = 22f, SortingOrder = 17, Scale = 1.25f, FlipX = true };
        public WizardStaffDirectionOffset West = new WizardStaffDirectionOffset { OffsetX = -0.22f, OffsetY = -0.16f, RotationZ = 22f, SortingOrder = 17, Scale = 1.25f, FlipX = true };
        public WizardStaffDirectionOffset NorthWest = new WizardStaffDirectionOffset { OffsetX = -0.26f, OffsetY = -0.14f, RotationZ = 22f, SortingOrder = 15, Scale = 1.25f, FlipX = true };
        public WizardStaffDirectionOffset North = new WizardStaffDirectionOffset { OffsetX = 0.28f, OffsetY = -0.14f, RotationZ = -22f, SortingOrder = 15, Scale = 1.25f, FlipX = false };
        public WizardStaffDirectionOffset NorthEast = new WizardStaffDirectionOffset { OffsetX = 0.26f, OffsetY = -0.14f, RotationZ = -22f, SortingOrder = 15, Scale = 1.25f, FlipX = false };

        public bool IsCustom = false;

        public WizardStaffDirectionOffset GetOffsetByDirectionIndex(int dirIdx) => dirIdx switch
        {
            0 => East,
            1 => SouthEast,
            2 => South,
            3 => SouthWest,
            4 => West,
            5 => NorthWest,
            6 => North,
            7 => NorthEast,
            _ => SouthEast
        };
    }

    [Serializable]
    public class ExpConfig
    {
        public float GemExpMultiplier = 1.0f;
        public int BaseRequiredExp = 4;
        public float ExpGrowthFactor = 0.85f;
        public bool EnableLevelExpScaling = true;
        public float MobScalingRatio = 0.30f;
        public float MobHpScalingRatio = 0.10f;
        public float MobHpMaxCapMultiplier = 5.0f;
        public int MaxMonsterCapLimit = 1200;

        public bool EnableHitStop = true;
        public float HitStopDuration = 0.035f;
        public float HitStopSlowScale = 0.20f;
        public float MasterCameraShakeScale = 100f;

        public int VacuumDropChanceDenominator = 200;
        public float VacuumFreezeDuration = 0.10f;
        public string VacuumBannerText = "VACUUM!";
    }

    [Serializable]
    public class PassiveConfigData
    {
        public float FangAttackPowerPercent = 15f;
        public float FeatherMoveSpeed = 0.6f;
        public float FeatherProjSpeedPercent = 15f;
        public float RuneCooldownReductionPercent = 10f;
        public float RuneAreaMultiplierPercent = 15f;
        public float ArmorAmount = 5f;
        public float RingPickupRadius = 1.5f;
        public float HeartMaxHp = 30f;
        public float HeartHpRegen = 1.5f;
        public float IgnitionAttackPowerPercent = 10f;
        public float OverchargeCooldownReductionPercent = 6f;
        public float CritEyeChancePercent = 8f;
        public float CritEyeDamageMultiplierPercent = 5f;
    }

    [Serializable]
    public class UiScaleConfig
    {
        public float TitleScale = 1.0f;
        public float TitleFontScale = 1.0f;
        public float HudMasterScale = 1.0f;
        public float CurrencyScale = 1.0f;
        public float PlayerHealthBarScale = 1.0f;
        public float ExpBarScale = 1.0f;
        public float HudHpBarScale = 1.0f;
        public float LevelUpCardScale = 1.0f;
        public float LevelUpHeaderScale = 1.0f;
        public float HudFontScale = 1.0f;
        public float LevelUpFontScale = 1.0f;
        public float DamageTextScale = 1.0f;
        public bool IsCustom = false;
    }
}
