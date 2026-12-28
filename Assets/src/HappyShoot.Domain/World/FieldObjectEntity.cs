using System;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.Spatial;

namespace HappyShoot.Domain.World
{
    /// <summary>
    /// Pure C# pooled interactive tactical field object entity (Explosive Barrel, Healing Shrine, Power Pylon, Gold Magnet Obelisk).
    /// </summary>
    public sealed class FieldObjectEntity
    {
        public int Id { get; private set; }
        public FieldObjectType Type { get; private set; }
        public Vector2D Position { get; private set; }
        public bool IsActive { get; private set; }
        public bool IsConsumed { get; private set; }

        // Barrel fuse state
        public bool IsFusing { get; private set; }
        public float FuseRemaining { get; private set; }

        // Channeling progress (0..1) for Shrine / Pylon / Obelisk
        public float ActivationProgress { get; private set; }
        public float RequiredChannelTime { get; private set; }
        public float InteractionRadius { get; private set; }

        // Active Pylon aura duration
        public bool IsAuraActive { get; private set; }
        public float AuraRemaining { get; private set; }
        public float AuraRadius { get; private set; }

        public float LifetimeRemaining { get; private set; }

        public void Spawn(int id, FieldObjectType type, Vector2D position)
        {
            Id = id;
            Type = type;
            Position = position;
            IsActive = true;
            IsConsumed = false;
            IsFusing = false;
            FuseRemaining = 0f;
            ActivationProgress = 0f;
            IsAuraActive = false;
            AuraRemaining = 0f;
            AuraRadius = 7.0f;
            LifetimeRemaining = 55.0f;

            switch (type)
            {
                case FieldObjectType.ExplosiveBarrel:
                    InteractionRadius = 1.35f;
                    RequiredChannelTime = 0f;
                    break;
                case FieldObjectType.HealingShrine:
                    InteractionRadius = 2.0f;
                    RequiredChannelTime = 1.5f;
                    break;
                case FieldObjectType.PowerPylon:
                    InteractionRadius = 2.0f;
                    RequiredChannelTime = 1.0f;
                    break;
                case FieldObjectType.GoldMagnetObelisk:
                    InteractionRadius = 1.9f;
                    RequiredChannelTime = 0.8f;
                    break;
                case FieldObjectType.CoreRepairKit:
                    InteractionRadius = 2.0f;
                    RequiredChannelTime = 1.0f;
                    break;
                case FieldObjectType.CoolingCrystal:
                    InteractionRadius = 2.0f;
                    RequiredChannelTime = 0.8f;
                    AuraRadius = 6.5f;
                    break;
                case FieldObjectType.AncientLightningRod:
                case FieldObjectType.DimensionalStabilizer:
                default:
                    InteractionRadius = 2.0f;
                    RequiredChannelTime = 0.8f;
                    break;
            }
        }

        public void IgniteFuse(float fuseDuration = 0.25f)
        {
            if (!IsActive || IsConsumed || Type != FieldObjectType.ExplosiveBarrel) return;
            if (!IsFusing)
            {
                IsFusing = true;
                FuseRemaining = Math.Max(0.05f, fuseDuration);
            }
            else if (fuseDuration < FuseRemaining)
            {
                FuseRemaining = Math.Max(0.05f, fuseDuration);
            }
        }

        public bool AdvanceFuse(float deltaTime)
        {
            if (!IsFusing || !IsActive || IsConsumed) return false;
            FuseRemaining -= deltaTime;
            return FuseRemaining <= 0f;
        }

        public bool AdvanceChannel(float deltaTime, bool playerInside)
        {
            if (!IsActive || IsConsumed || IsAuraActive || RequiredChannelTime <= 0f) return false;
            if (playerInside)
            {
                ActivationProgress = Math.Min(1.0f, ActivationProgress + (deltaTime / RequiredChannelTime));
                return ActivationProgress >= 1.0f;
            }
            if (ActivationProgress > 0f)
            {
                ActivationProgress = Math.Max(0f, ActivationProgress - (deltaTime * 0.45f));
            }
            return false;
        }

        public void ActivateAura(float duration = 10.0f)
        {
            IsAuraActive = true;
            AuraRemaining = duration;
            ActivationProgress = 1.0f;
        }

        public bool TickAura(float deltaTime)
        {
            if (!IsAuraActive) return false;
            AuraRemaining -= deltaTime;
            if (AuraRemaining <= 0f)
            {
                AuraRemaining = 0f;
                IsAuraActive = false;
                Consume();
                return true;
            }
            return false;
        }

        public bool TickLifetime(float deltaTime)
        {
            if (!IsActive || IsAuraActive || IsFusing) return false;
            LifetimeRemaining -= deltaTime;
            if (LifetimeRemaining <= 0f)
            {
                Consume();
                return true;
            }
            return false;
        }

        public void Consume()
        {
            IsConsumed = true;
            IsActive = false;
            IsFusing = false;
            IsAuraActive = false;
        }
    }
}
