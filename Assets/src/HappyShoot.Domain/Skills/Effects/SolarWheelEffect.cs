using System;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.Progression;
using HappyShoot.Domain.Spatial;

namespace HappyShoot.Domain.Skills.Effects
{
    /// <summary>
    /// Common Evolved Ultimate Skill: Solar Wheel (Evolved from Orbiting Blades + Passive Ignition).
    /// LSP-compliant specialization of OrbitingBladesEffect featuring 6 solar-flame blades,
    /// Fireball elemental damage + 4s Burn (enabling Melt/Overload reactions),
    /// and a periodic 0.85s 0-GC pulse that intercepts one enemy projectile within orbit radius.
    /// </summary>
    public sealed class SolarWheelEffect : OrbitingBladesEffect
    {
        public const float DefaultInterceptInterval = 0.85f;
        public const float BurnDurationSeconds = 4.0f;

        private float _interceptTimer;

        public float InterceptInterval { get; set; }
        public int InterceptPulseCount { get; private set; }

        public SolarWheelEffect(
            float baseDamage = 48f,
            float orbitRadius = 2.6f,
            float rotationSpeed = 5.6f,
            int bladeCount = 6,
            float interceptInterval = DefaultInterceptInterval)
            : base(baseDamage, orbitRadius, rotationSpeed, bladeCount)
        {
            InterceptInterval = Math.Max(0.25f, interceptInterval);
            _interceptTimer = 0f;
        }

        public override void OnLevelUp(int newLevel)
        {
            BladeCount = Math.Max(6, 6 + (newLevel - 1));
            BaseDamage = 48f + (newLevel - 1) * 10f;
            OrbitRadius = 2.6f + (newLevel - 1) * 0.12f;
            RotationSpeed = 5.6f + (newLevel - 1) * 0.25f;
        }

        protected override void ResolveBladeHit(SkillContext context, MonsterEntity monster, float damage, Vector2D bladePos)
        {
            float baseBurnDot = Math.Max(6f, damage * 0.14f);
            float burnDot = ElementalAwakeningProcessor.ComputeBurnDot(context.CasterEntity, baseBurnDot);
            monster.ApplyBurn(BurnDurationSeconds, burnDot);

            CombatHitResolver.ResolveHit(
                context.CasterEntity,
                monster,
                damage,
                DamageType.Fireball,
                bladePos,
                context.TargetGrid,
                context.EventBus,
                context.ActiveRune,
                context.SkillId ?? SkillIds.SolarWheel);
        }

        protected override void OnAfterTick(float deltaTime, SkillContext context, float effectiveRadius)
        {
            float step = deltaTime > 0f ? deltaTime : 0.2f;
            _interceptTimer += step;
            if (_interceptTimer < InterceptInterval) return;

            _interceptTimer -= InterceptInterval;
            InterceptPulseCount++;
            context.EventBus?.Publish(new SolarWheelInterceptPulseEvent(context.CasterPosition, effectiveRadius + 0.55f));
        }
    }
}
