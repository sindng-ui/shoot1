using System;
using UnityEngine;
using HappyShoot.Domain.Combat;
using HappyShoot.Domain.Entities;
using HappyShoot.View.Utils;

namespace HappyShoot.View.CharacterMotion
{
    public readonly struct HeroRigAttachmentContext
    {
        public readonly Transform RootTransform;
        public readonly Transform WeaponPivot;
        public readonly Transform WeaponVisual;
        public readonly SpriteRenderer WeaponRenderer;
        public readonly bool IsPlayer;

        public HeroRigAttachmentContext(
            Transform rootTransform,
            Transform weaponPivot,
            Transform weaponVisual,
            SpriteRenderer weaponRenderer,
            bool isPlayer)
        {
            RootTransform = rootTransform;
            WeaponPivot = weaponPivot;
            WeaponVisual = weaponVisual;
            WeaponRenderer = weaponRenderer;
            IsPlayer = isPlayer;
        }
    }

    public readonly struct HeroCombatUpdateContext
    {
        public readonly float DeltaTime;
        public readonly float CharScale;
        public readonly float LocomotionHop;
        public readonly bool VisualFacingLeft;
        public readonly HeroSpriteHelper.ViewDirection ViewDir;
        public readonly float WorldY;
        public readonly Transform WeaponPivot;
        public readonly Transform WeaponVisual;
        public readonly SpriteRenderer WeaponRenderer;
        public readonly HeroWeaponVisualState WeaponVisualState;

        public HeroCombatUpdateContext(
            float deltaTime,
            float charScale,
            float locomotionHop,
            bool visualFacingLeft,
            HeroSpriteHelper.ViewDirection viewDir,
            float worldY,
            Transform weaponPivot,
            Transform weaponVisual,
            SpriteRenderer weaponRenderer,
            HeroWeaponVisualState weaponVisualState)
        {
            DeltaTime = deltaTime;
            CharScale = charScale;
            LocomotionHop = locomotionHop;
            VisualFacingLeft = visualFacingLeft;
            ViewDir = viewDir;
            WorldY = worldY;
            WeaponPivot = weaponPivot;
            WeaponVisual = weaponVisual;
            WeaponRenderer = weaponRenderer;
            WeaponVisualState = weaponVisualState;
        }
    }

    public struct HeroCombatUpdateResult
    {
        public HeroBodyPoseOffset BodyPose;
        public bool IsActivelyAttacking;
        public float RangerDrawTension;
        public bool RequestWeaponSpriteRefresh;
        public int RequestedBowDrawState;
        public bool RequestedSmear;
        public bool RequestedBloodSmear;

        public static HeroCombatUpdateResult Identity => new HeroCombatUpdateResult
        {
            BodyPose = HeroBodyPoseOffset.Identity
        };
    }

    public readonly struct HeroSkillActionRequest
    {
        public readonly string SkillId;
        public readonly Vector2 AimDir;
        public readonly float Radius;
        public readonly float ArcAngleDeg;
        public readonly int Count;
        public readonly bool IsEvolved;
        public readonly bool EmitCameraFeedback;

        public HeroSkillActionRequest(
            string skillId,
            Vector2 aimDir,
            float radius = 2.5f,
            float arcAngleDeg = 150f,
            int count = 1,
            bool isEvolved = false,
            bool emitCameraFeedback = true)
        {
            SkillId = skillId;
            AimDir = aimDir;
            Radius = radius;
            ArcAngleDeg = arcAngleDeg;
            Count = count;
            IsEvolved = isEvolved;
            EmitCameraFeedback = emitCameraFeedback;
        }
    }

    public readonly struct HeroDustWindRequest
    {
        public readonly bool HasWind;
        public readonly Vector2 Direction;
        public readonly float Radius;
        public readonly float Force;

        public HeroDustWindRequest(Vector2 direction, float radius, float force)
        {
            HasWind = true;
            Direction = direction;
            Radius = radius;
            Force = force;
        }

        public static HeroDustWindRequest None => default;
    }

    /// <summary>
    /// Class-specific combat choreography and weapon-attachment strategy owned by HeroCharacterRigView.
    /// Isolates class-unique attachments (SlashRibbon, Bowstring/Arrows, StaffOrb) and combat poses
    /// so new hero classes plug in without editing HeroCharacterRigView.
    /// </summary>
    public interface IHeroCombatChoreographer
    {
        CharacterClassType SupportedClass { get; }
        void AttachVisuals(in HeroRigAttachmentContext ctx);
        void SetActiveClassVisuals(bool isActive);
        void SyncInfusion(ElementalWeaponInfusionView infusion);
        void ApplyIdleCharmOverlay(in IdleCharmOutput idleCharm, bool isAttacking);
        void TriggerAnticipation(string skillId, Vector2 aimDir, float leadSeconds);
        bool TriggerSkillAction(in HeroSkillActionRequest req, out HeroDustWindRequest dustWind);
        void UpdatePose(in HeroCombatUpdateContext ctx, out HeroCombatUpdateResult result);
        void Reset();
    }

    /// <summary>
    /// Zero-GC O(1) registry mapping CharacterClassType to IHeroCombatChoreographer strategy factories.
    /// </summary>
    public static class HeroRigStrategyRegistry
    {
        private static readonly Func<IHeroCombatChoreographer>[] Factories =
        {
            () => new WarriorRigStrategy(),
            () => new RangerRigStrategy(),
            () => new WizardRigStrategy()
        };

        public static int RegisteredCount => Factories.Length;

        public static void RegisterFactory(CharacterClassType classType, Func<IHeroCombatChoreographer> factory)
        {
            int idx = (int)classType;
            if ((uint)idx < (uint)Factories.Length && factory != null)
            {
                Factories[idx] = factory;
            }
        }

        public static IHeroCombatChoreographer[] CreateAllStrategies()
        {
            var strategies = new IHeroCombatChoreographer[Factories.Length];
            for (int i = 0; i < Factories.Length; i++)
            {
                strategies[i] = Factories[i]();
            }
            return strategies;
        }
    }
}
