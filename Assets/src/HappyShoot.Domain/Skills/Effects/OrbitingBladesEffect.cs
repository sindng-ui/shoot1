using System;
using System.Collections.Generic;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.Spatial;

namespace HappyShoot.Domain.Skills.Effects
{
    /// <summary>
    /// Orbiting Blades effect strictly bound to individual blade contact positions.
    /// Each blade hits enemies precisely at its orbital position (O(1) CPU, zero GC allocation).
    /// Power scales 1:1 with blade count (more blades = higher hit frequency).
    /// Strictly modular and under 500 lines.
    /// </summary>
    public class OrbitingBladesEffect : ISkillEffect, ILevelableEffect, ITickableEffect
    {
        public float BaseDamage { get; set; }
        public float OrbitRadius { get; set; }
        public float RotationSpeed { get; set; } // Radians per second (default: ~4.19 rad/s = 240 deg/s)
        public int BladeCount { get; set; }

        private float _currentAngle = 0f;
        private float _elapsedTime = 0f;
        private float _nextPruneTime = 1.5f;
        private readonly List<ISpatialEntity> _hitBuffer = new List<ISpatialEntity>(16);
        private readonly Dictionary<int, float> _monsterHitExpiry = new Dictionary<int, float>(64);
        private readonly List<int> _pruneKeysBuffer = new List<int>(64);

        public OrbitingBladesEffect(float baseDamage = 25f, float orbitRadius = 2.0f, float rotationSpeed = 4.18879f, int bladeCount = 2)
        {
            BaseDamage = baseDamage;
            OrbitRadius = orbitRadius;
            RotationSpeed = rotationSpeed;
            BladeCount = bladeCount;
        }

        public virtual void OnLevelUp(int newLevel)
        {
            BladeCount = 2 + (newLevel - 1);
            BaseDamage = 25f + (newLevel - 1) * 8f;
            OrbitRadius = 2.0f + (newLevel - 1) * 0.15f;
            RotationSpeed = 4.18879f + (newLevel - 1) * 0.35f;
        }

        public void ApplyEffect(SkillContext context, IList<Vector2D> targetPositions)
        {
            Update(0.016f, context);
        }

        public Vector2D GetBladePosition(Vector2D center, int bladeIndex, float areaMultiplier = 1.0f)
        {
            float effectiveRadius = OrbitRadius * areaMultiplier;
            float step = (float)(Math.PI * 2.0 / Math.Max(1, BladeCount));
            float bladeAngle = _currentAngle + bladeIndex * step;
            float bx = center.X + (float)Math.Cos(bladeAngle) * effectiveRadius;
            float by = center.Y + (float)Math.Sin(bladeAngle) * effectiveRadius;
            return new Vector2D(bx, by);
        }

        public void Update(float deltaTime, SkillContext context)
        {
            if (context?.TargetGrid == null || deltaTime <= 0f || BladeCount <= 0) return;

            // 1. Advance orbital angle & monotonic clock
            _elapsedTime += deltaTime;
            _currentAngle += RotationSpeed * deltaTime;
            if (_currentAngle >= (float)(Math.PI * 2.0))
            {
                _currentAngle -= (float)(Math.PI * 2.0);
            }

            // 2. Periodically prune expired debounce timestamps using preallocated buffer (strictly 0-GC)
            if (_monsterHitExpiry.Count > 0 && _elapsedTime >= _nextPruneTime)
            {
                _nextPruneTime = _elapsedTime + 1.5f;
                _pruneKeysBuffer.Clear();
                foreach (var kvp in _monsterHitExpiry)
                {
                    if (kvp.Value <= _elapsedTime) _pruneKeysBuffer.Add(kvp.Key);
                }
                for (int k = 0; k < _pruneKeysBuffer.Count; k++)
                {
                    _monsterHitExpiry.Remove(_pruneKeysBuffer[k]);
                }
            }

            float effectiveRadius = OrbitRadius * context.AreaMultiplier;
            float damage = BaseDamage * (context.BaseDamage / 10f);
            int effectiveBlades = BladeCount;

            if (context.ActiveRune.IsActive)
            {
                damage = context.ActiveRune.ApplyDamage(damage, context.Random);
                effectiveRadius = context.ActiveRune.ApplyArea(effectiveRadius, context.Random);
                effectiveBlades = Math.Max(1, BladeCount + context.ActiveRune.ExtraProjectiles);
            }

            float step = (float)(Math.PI * 2.0 / effectiveBlades);
            float bladeHitRadius = 0.65f; // Localized blade contact circle
            const float HitDebounce = 0.22f; // Minimum delay between hits from the same blade sweep

            bool hitAny = false;

            // 3. Query hit ONLY at each individual blade's current position
            for (int b = 0; b < effectiveBlades; b++)
            {
                float bladeAngle = _currentAngle + b * step;
                float bx = context.CasterPosition.X + (float)Math.Cos(bladeAngle) * effectiveRadius;
                float by = context.CasterPosition.Y + (float)Math.Sin(bladeAngle) * effectiveRadius;
                Vector2D bladePos = new Vector2D(bx, by);

                int count = context.TargetGrid.QueryRadiusNonAlloc(bladePos, bladeHitRadius, _hitBuffer);
                for (int i = 0; i < count; i++)
                {
                    if (_hitBuffer[i] is MonsterEntity monster && monster.IsActive && !monster.IsDead)
                    {
                        if (!_monsterHitExpiry.TryGetValue(monster.Id, out float expiry) || expiry <= _elapsedTime)
                        {
                            ResolveBladeHit(context, monster, damage, bladePos);
                            _monsterHitExpiry[monster.Id] = _elapsedTime + HitDebounce;
                            hitAny = true;
                        }
                    }
                }
            }

            if (hitAny)
            {
                context.EventBus?.Publish(new PlaySoundEvent(SoundEffectType.SlashAttack, volume: 0.35f));
            }

            OnAfterTick(deltaTime, context, effectiveRadius);
        }

        protected virtual void ResolveBladeHit(SkillContext context, MonsterEntity monster, float damage, Vector2D bladePos)
        {
            CombatHitResolver.ResolveHit(
                context.CasterEntity, monster, damage, DamageType.Default,
                bladePos, context.TargetGrid, context.EventBus, context.ActiveRune, context.SkillId ?? SkillIds.Orbital);
        }

        protected virtual void OnAfterTick(float deltaTime, SkillContext context, float effectiveRadius)
        {
        }
    }
}
