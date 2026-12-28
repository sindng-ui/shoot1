using System.Collections.Generic;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.Spatial;

namespace HappyShoot.Domain.Skills.Effects
{
    /// <summary>
    /// Evolved Wizard Ultimate Ice Skill: Glacial Cataclysm (evolved from Blizzard Lv.5 + Heart Pendant).
    /// Summons an apocalyptic permafrost vortex that pulls nearby foes to its eye with gravity force,
    /// delivers continuous blizzard tick damage, bombards with massive glacial spikes, and finishes with a cataclysmic shatter explosion.
    /// Strictly modular and under 500 lines.
    /// </summary>
    public class GlacialCataclysmEffect : ISkillEffect
    {
        public float BaseDamage { get; set; }
        public float Radius { get; set; }
        public float Duration { get; set; }
        public float TickInterval { get; set; }
        public float SlowFactor { get; set; }
        public float ChillDuration { get; set; }
        public float PullForce { get; set; }
        public float GiantSpikeDamage { get; set; }
        public float GiantSpikeInterval { get; set; }
        public float ShatterDamage { get; set; }
        public bool EnableVortex { get; set; } = false;
        public bool EnableShatter { get; set; } = false;

        public GlacialCataclysmEffect(
            float baseDamage = 35f,
            float radius = 6.0f,
            float duration = 5.0f,
            float tickInterval = 0.20f,
            float slowFactor = 0.35f,
            float chillDuration = 3.0f,
            float pullForce = 3.5f,
            float giantSpikeDamage = 120f,
            float giantSpikeInterval = 1.2f,
            float shatterDamage = 180f,
            bool enableVortex = false,
            bool enableShatter = false)
        {
            BaseDamage = baseDamage;
            Radius = radius;
            Duration = duration;
            TickInterval = tickInterval;
            SlowFactor = slowFactor;
            ChillDuration = chillDuration;
            PullForce = pullForce;
            GiantSpikeDamage = giantSpikeDamage;
            GiantSpikeInterval = giantSpikeInterval;
            ShatterDamage = shatterDamage;
            EnableVortex = enableVortex;
            EnableShatter = enableShatter;
        }

        public void ApplyEffect(SkillContext context, IList<Vector2D> targetPositions)
        {
            if (context == null) return;

            Vector2D center;
            if (targetPositions != null && targetPositions.Count > 0)
            {
                center = targetPositions[0];
            }
            else
            {
                Vector2D forward = context.AimDirection.SqrMagnitude > 0.01f ? context.AimDirection.Normalized : Vector2D.Right;
                center = context.CasterPosition + forward * 4.5f;
            }

            float effectiveRadius = Radius * context.AreaMultiplier;
            float effectiveDamage = BaseDamage * (context.BaseDamage / 10f);
            float effectiveSpikeDamage = GiantSpikeDamage * (context.BaseDamage / 10f);
            float effectiveShatterDamage = ShatterDamage * (context.BaseDamage / 10f);
            float effectiveSlow = SlowFactor;

            if (context.CasterEntity != null && context.CasterEntity.ProgressionFlags.MIceSlowBoost)
            {
                effectiveSlow = System.Math.Max(effectiveSlow, context.CasterEntity.ProgressionFlags.MIceSlowFactor);
            }

            if (context.ActiveRune.IsActive)
            {
                effectiveDamage = context.ActiveRune.ApplyDamage(effectiveDamage, context.Random);
                effectiveSpikeDamage = context.ActiveRune.ApplyDamage(effectiveSpikeDamage, context.Random);
                effectiveShatterDamage = context.ActiveRune.ApplyDamage(effectiveShatterDamage, context.Random);
                effectiveRadius = context.ActiveRune.ApplyArea(effectiveRadius, context.Random);
            }

            // Publish Audio & GlacialCataclysmExecutedEvent
            context.EventBus?.Publish(new PlaySoundEvent(SoundEffectType.MagicExplosion, volume: 0.95f));
            context.EventBus?.Publish(new GlacialCataclysmExecutedEvent(
                center,
                effectiveRadius,
                Duration,
                TickInterval,
                effectiveDamage,
                effectiveSlow,
                ChillDuration,
                PullForce,
                effectiveSpikeDamage,
                GiantSpikeInterval,
                effectiveShatterDamage,
                EnableVortex,
                EnableShatter));
            context.EventBus?.Publish(new SkillVisualTriggerEvent(
                context.CasterId, SkillIds.GlacialCataclysm, center, context.AimDirection, effectiveRadius, 0f, 1, isEvolved: true));
        }
    }
}
