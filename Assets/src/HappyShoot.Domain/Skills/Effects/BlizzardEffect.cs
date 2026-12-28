using System.Collections.Generic;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.Spatial;

namespace HappyShoot.Domain.Skills.Effects
{
    /// <summary>
    /// Wizard signature ice skill: Summons a persistent howling blizzard storm at a target location.
    /// Traps and chills enemies inside, dealing periodic damage, slowing their movement,
    /// and causing them to shatter into ice shards when slain.
    /// Strictly modular and under 500 lines.
    /// </summary>
    public class BlizzardEffect : ISkillEffect, ILevelableEffect
    {
        public float BaseDamage { get; set; }
        public float Radius { get; set; }
        public float Duration { get; set; }
        public float TickInterval { get; set; }
        public float SlowFactor { get; set; }
        public float ChillDuration { get; set; }
        public bool EnableVortex { get; set; } = true;

        private readonly float _initialDamage;
        private readonly float _initialRadius;
        private readonly float _initialDuration;
        private readonly float _initialTickInterval;
        private readonly float _initialSlowFactor;
        private readonly float _initialChillDuration;

        public BlizzardEffect(
            float baseDamage = 18f,
            float radius = 3.2f,
            float duration = 3.0f,
            float tickInterval = 0.30f,
            float slowFactor = 0.40f,
            float chillDuration = 2.5f,
            bool enableVortex = true)
        {
            BaseDamage = baseDamage;
            Radius = radius;
            Duration = duration;
            TickInterval = tickInterval;
            SlowFactor = slowFactor;
            ChillDuration = chillDuration;
            EnableVortex = enableVortex;

            _initialDamage = baseDamage;
            _initialRadius = radius;
            _initialDuration = duration;
            _initialTickInterval = tickInterval;
            _initialSlowFactor = slowFactor;
            _initialChillDuration = chillDuration;
        }

        public void OnLevelUp(int newLevel)
        {
            // Lv.1: 18 dmg, 3.2m, 3.0s, 0.30s tick -> Lv.5: 38 dmg, 4.8m, 4.6s, 0.22s tick
            BaseDamage = _initialDamage + 5.0f * (newLevel - 1);
            Radius = _initialRadius + 0.40f * (newLevel - 1);
            Duration = _initialDuration + 0.40f * (newLevel - 1);
            TickInterval = System.Math.Max(0.15f, _initialTickInterval - 0.02f * (newLevel - 1));
            SlowFactor = System.Math.Max(0.25f, _initialSlowFactor - 0.025f * (newLevel - 1));
            ChillDuration = _initialChillDuration + 0.25f * (newLevel - 1);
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
                center = context.CasterPosition + forward * 4.0f;
            }

            float effectiveRadius = Radius * context.AreaMultiplier;
            float effectiveDamage = BaseDamage * (context.BaseDamage / 10f);
            float effectiveSlow = SlowFactor;

            if (context.CasterEntity != null && context.CasterEntity.ProgressionFlags.MIceSlowBoost)
            {
                effectiveSlow = System.Math.Max(effectiveSlow, context.CasterEntity.ProgressionFlags.MIceSlowFactor);
            }

            if (context.ActiveRune.IsActive)
            {
                effectiveDamage = context.ActiveRune.ApplyDamage(effectiveDamage, context.Random);
                effectiveRadius = context.ActiveRune.ApplyArea(effectiveRadius, context.Random);
            }

            // Publish Audio & BlizzardExecutedEvent
            context.EventBus?.Publish(new PlaySoundEvent(SoundEffectType.MagicExplosion, volume: 0.80f));
            context.EventBus?.Publish(new BlizzardExecutedEvent(
                center,
                effectiveRadius,
                Duration,
                TickInterval,
                effectiveDamage,
                effectiveSlow,
                ChillDuration,
                EnableVortex));
            context.EventBus?.Publish(new SkillVisualTriggerEvent(
                context.CasterId, SkillIds.Blizzard, center, context.AimDirection, effectiveRadius, 0f, 1, isEvolved: false));
        }
    }
}
