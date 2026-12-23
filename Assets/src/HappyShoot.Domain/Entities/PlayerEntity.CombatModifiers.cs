using System;
using HappyShoot.Domain.Spatial;

namespace HappyShoot.Domain.Entities
{
    /// <summary>
    /// Phase 10 Rule-Breaker, Fever Gauge, and Ancient Relic combat modifier hooks for PlayerEntity.
    /// Split into a partial file to keep PlayerEntity.cs strictly under 500 lines and 0-GC.
    /// </summary>
    public partial class PlayerEntity
    {
        // 1. Mirror Reflector Barrier (Bounces enemy projectiles back as boosted homing blasts!)
        private float _mirrorReflectTimer;
        private float _mirrorReflectRadius = 2.3f;
        private float _mirrorReflectDamageMult = 2.5f;

        // 2. Overdrive Frenzy (Future-power preview: huge CDR + speed + bonus projectile)
        private float _overdriveTimer;
        private float _overdriveCdrBonus;
        private float _overdriveMoveBonus;
        private int _overdriveExtraProjectiles;

        // 3. Awakening Fever Buff (Kill-streak 100% reward)
        private float _feverTimer;
        private float _feverAttackBonus;
        private float _feverCdrBonus;
        private float _feverMoveBonus;

        // 4. Relic passive hooks
        private float _relicAttackBonus;
        private float _relicMoveSpeedBonus;
        private float _relicBossDamageMultiplier = 1.0f;
        private bool _hasBerserkerHeartRelic;
        private bool _hasPrismCounterRelic;
        private float _prismAutoReflectCooldown;
        private float _relicMirrorDurationBonus;
        private float _relicMirrorDamageBonus;

        public bool HasMirrorReflector => _mirrorReflectTimer > 0f;
        public float MirrorReflectorRemaining => _mirrorReflectTimer;
        public float MirrorReflectRadius => _mirrorReflectRadius;
        public bool HasOverdriveFrenzy => _overdriveTimer > 0f;
        public float OverdriveFrenzyRemaining => _overdriveTimer;
        public bool HasFeverBuff => _feverTimer > 0f;
        public float FeverBuffRemaining => _feverTimer;
        public int BonusExtraProjectiles => _overdriveExtraProjectiles;
        public float RelicBossDamageMultiplier => _relicBossDamageMultiplier;
        public float RelicMirrorDurationBonus => _relicMirrorDurationBonus;
        public float RelicMirrorDamageBonus => _relicMirrorDamageBonus;

        public void SetMirrorReflector(float duration = 10.0f, float radius = 2.3f, float damageMultiplier = 2.5f)
        {
            if (duration <= 0f) return;
            _mirrorReflectTimer = Math.Max(_mirrorReflectTimer, duration + _relicMirrorDurationBonus);
            _mirrorReflectRadius = Math.Max(1.4f, radius);
            _mirrorReflectDamageMult = Math.Max(1.0f, damageMultiplier + _relicMirrorDamageBonus);
        }

        public void SetOverdriveFrenzy(float duration = 8.0f, float cdrBonus = 0.55f, float moveSpeedBonus = 0.35f, int extraProjectiles = 1)
        {
            if (duration <= 0f) return;
            _overdriveTimer = Math.Max(_overdriveTimer, duration);
            _overdriveCdrBonus = Math.Max(_overdriveCdrBonus, cdrBonus);
            _overdriveMoveBonus = Math.Max(_overdriveMoveBonus, moveSpeedBonus);
            _overdriveExtraProjectiles = Math.Max(_overdriveExtraProjectiles, extraProjectiles);
        }

        public void SetFeverBuff(float duration = 10.0f, float attackBonus = 0.30f, float cdrBonus = 0.20f, float moveSpeedBonus = 0.12f)
        {
            if (duration <= 0f) return;
            _feverTimer = Math.Max(_feverTimer, duration);
            _feverAttackBonus = Math.Max(_feverAttackBonus, attackBonus);
            _feverCdrBonus = Math.Max(_feverCdrBonus, cdrBonus);
            _feverMoveBonus = Math.Max(_feverMoveBonus, moveSpeedBonus);
        }

        public void ApplyRelicStatProfile(
            float attackBonus,
            float moveSpeedBonus,
            float bossDamageMultiplier,
            bool hasBerserkerHeart,
            bool hasPrismCounter,
            float mirrorDurationBonus,
            float mirrorDamageBonus)
        {
            _relicAttackBonus = Math.Max(0f, attackBonus);
            _relicMoveSpeedBonus = Math.Max(0f, moveSpeedBonus);
            _relicBossDamageMultiplier = Math.Max(1.0f, bossDamageMultiplier);
            _hasBerserkerHeartRelic = hasBerserkerHeart;
            _hasPrismCounterRelic = hasPrismCounter;
            _relicMirrorDurationBonus = Math.Max(0f, mirrorDurationBonus);
            _relicMirrorDamageBonus = Math.Max(0f, mirrorDamageBonus);
        }

        public void ClearPhase10Modifiers()
        {
            _mirrorReflectTimer = 0f;
            _overdriveTimer = 0f;
            _overdriveCdrBonus = 0f;
            _overdriveMoveBonus = 0f;
            _overdriveExtraProjectiles = 0;
            _feverTimer = 0f;
            _feverAttackBonus = 0f;
            _feverCdrBonus = 0f;
            _feverMoveBonus = 0f;
            _prismAutoReflectCooldown = 0f;
            ApplyRelicStatProfile(0f, 0f, 1.0f, false, false, 0f, 0f);
        }

        /// <summary>
        /// Checks whether an incoming enemy projectile at projectilePos is deflected by either
        /// an active Mirror Reflector shield or the Prism Counter Charm relic (10s auto-reflect).
        /// </summary>
        public bool TryReflectEnemyProjectile(Vector2D projectilePos, out Vector2D reflectNormal, out float damageMultiplier)
        {
            reflectNormal = Vector2D.Right;
            damageMultiplier = 1.0f;
            if (IsDead) return false;

            float dx = projectilePos.X - Position.X;
            float dy = projectilePos.Y - Position.Y;
            float distSqr = dx * dx + dy * dy;

            if (_mirrorReflectTimer > 0f)
            {
                float rSqr = _mirrorReflectRadius * _mirrorReflectRadius;
                if (distSqr <= rSqr)
                {
                    reflectNormal = distSqr > 0.0001f ? new Vector2D(dx, dy).Normalized : AimDirection;
                    damageMultiplier = _mirrorReflectDamageMult;
                    return true;
                }
            }

            if (_hasPrismCounterRelic && _prismAutoReflectCooldown <= 0f)
            {
                const float charmRadius = 2.5f;
                if (distSqr <= charmRadius * charmRadius)
                {
                    _prismAutoReflectCooldown = 10.0f;
                    reflectNormal = distSqr > 0.0001f ? new Vector2D(dx, dy).Normalized : AimDirection;
                    damageMultiplier = 2.0f + _relicMirrorDamageBonus;
                    return true;
                }
            }

            return false;
        }

        private float GetEffectiveRelicCritBonus()
        {
            if (_hasBerserkerHeartRelic && Stats.MaxHealth > 0f && CurrentHealth <= Stats.MaxHealth * 0.50f)
            {
                return Math.Max(0.15f, Stats.CritChance); // Effectively doubles crit chance (at least +15%)
            }
            return 0f;
        }

        private float GetEffectiveRelicAttackBonus()
        {
            float bonus = _relicAttackBonus;
            if (_hasBerserkerHeartRelic && Stats.MaxHealth > 0f && CurrentHealth <= Stats.MaxHealth * 0.50f)
            {
                bonus += 0.25f;
            }
            return bonus;
        }

        private void TickCombatModifiers(float deltaTime)
        {
            if (_mirrorReflectTimer > 0f)
            {
                _mirrorReflectTimer = Math.Max(0f, _mirrorReflectTimer - deltaTime);
            }

            if (_overdriveTimer > 0f)
            {
                _overdriveTimer -= deltaTime;
                if (_overdriveTimer <= 0f)
                {
                    _overdriveTimer = 0f;
                    _overdriveCdrBonus = 0f;
                    _overdriveMoveBonus = 0f;
                    _overdriveExtraProjectiles = 0;
                }
            }

            if (_feverTimer > 0f)
            {
                _feverTimer -= deltaTime;
                if (_feverTimer <= 0f)
                {
                    _feverTimer = 0f;
                    _feverAttackBonus = 0f;
                    _feverCdrBonus = 0f;
                    _feverMoveBonus = 0f;
                }
            }

            if (_prismAutoReflectCooldown > 0f)
            {
                _prismAutoReflectCooldown = Math.Max(0f, _prismAutoReflectCooldown - deltaTime);
            }
        }
    }
}
