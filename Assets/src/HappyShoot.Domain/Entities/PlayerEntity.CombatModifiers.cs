using System;
using HappyShoot.Domain.Events;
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

        // 5. Phase 18: Cooling Crystal Magma Immunity, Campfire Warmth, Blood Pact & Endless Mutator modifiers
        private float _magmaImmunityTimer;
        private float _campfireWarmthTimer;
        private bool _bloodPactApplied;
        private float _bloodPactApBonus;
        private float _bloodPactCritBonus;
        private float _mutatorApBonus;
        private float _mutatorCritBonus;
        private float _mutatorCdrBonus;
        private float _mutatorMoveBonus;
        private int _mutatorExtraProjectiles;

        // 6. Phase 19: Ascension T7 Healing Efficiency & 6 New Ancient Relic Hooks
        private float _healingEfficiencyMultiplier = 1.0f;
        private float _relicCdrBonus;
        private float _relicReactionDamageMult = 1.0f;
        private float _relicBossBreakGainMult = 1.0f;
        private float _relicGroggyDamageBonus;
        private float _relicTagSwitchCdReduction;
        private float _relicTagBurstTimer;
        private float _relicTagBurstApBonus;
        private bool _hasPhoenixFeatherRelic;
        private bool _phoenixFeatherConsumed;
        private float _relicMaxHpMultiplierApplied = 1.0f;

        public event Action<PlayerEntity> OnPhoenixReviveTriggered;

        public float RawCooldownHasteRatio => Math.Max(0f, Stats.CooldownReduction)
            + _tagCdrBonus + _arcaneSurgeCdrBonus + _pylonCdrBonus + _overdriveCdrBonus + _feverCdrBonus + _mutatorCdrBonus + _relicCdrBonus;
        public float TotalSkillHastePoints => RawCooldownHasteRatio * 100f;
        public bool HasMirrorReflector => _mirrorReflectTimer > 0f;
        public float MirrorReflectorRemaining => _mirrorReflectTimer;
        public float MirrorReflectRadius => _mirrorReflectRadius;
        public bool HasOverdriveFrenzy => _overdriveTimer > 0f;
        public float OverdriveFrenzyRemaining => _overdriveTimer;
        public bool HasFeverBuff => _feverTimer > 0f;
        public float FeverBuffRemaining => _feverTimer;
        public int BonusExtraProjectiles => _overdriveExtraProjectiles + _mutatorExtraProjectiles;
        public float RelicBossDamageMultiplier => _relicBossDamageMultiplier;
        public float RelicMirrorDurationBonus => _relicMirrorDurationBonus;
        public float RelicMirrorDamageBonus => _relicMirrorDamageBonus;
        public bool HasMagmaImmunity => _magmaImmunityTimer > 0f;
        public float MagmaImmunityRemaining => _magmaImmunityTimer;
        public bool HasCampfireWarmth => _campfireWarmthTimer > 0f;
        public float CampfireWarmthRemaining => _campfireWarmthTimer;
        public float CampfireWarmthFeverChargeMult => HasCampfireWarmth ? 1.25f : 1.0f;
        public bool HasBloodPact => _bloodPactApplied;
        public float HealingEfficiencyMultiplier => _healingEfficiencyMultiplier;
        public float RelicReactionDamageMultiplier => _relicReactionDamageMult;
        public float RelicBossBreakGainMultiplier => _relicBossBreakGainMult;
        public float RelicGroggyDamageBonus => _relicGroggyDamageBonus;
        public float RelicTagSwitchCooldownReduction => _relicTagSwitchCdReduction;
        public bool HasPhoenixFeatherAvailable => _hasPhoenixFeatherRelic && !_phoenixFeatherConsumed;

        public void SetHealingEfficiencyMultiplier(float multiplier)
        {
            _healingEfficiencyMultiplier = Math.Clamp(multiplier, 0.25f, 2.0f);
        }

        public void SetRelicTagBurstBuff(float duration = 4.0f, float apBonus = 0.22f)
        {
            if (duration <= 0f) return;
            _relicTagBurstTimer = Math.Max(_relicTagBurstTimer, duration);
            _relicTagBurstApBonus = Math.Max(_relicTagBurstApBonus, Math.Max(0f, apBonus));
        }

        public void ApplyPhase19RelicProfile(
            float cdrBonus,
            float reactionDamageMult,
            float bossBreakGainMult,
            float groggyDamageBonus,
            float tagSwitchCdReduction,
            bool hasPhoenixFeather,
            float maxHpMultiplier)
        {
            _relicCdrBonus = Math.Clamp(cdrBonus, 0f, 0.30f);
            _relicReactionDamageMult = Math.Max(1.0f, reactionDamageMult);
            _relicBossBreakGainMult = Math.Max(1.0f, bossBreakGainMult);
            _relicGroggyDamageBonus = Math.Max(0f, groggyDamageBonus);
            _relicTagSwitchCdReduction = Math.Max(0f, tagSwitchCdReduction);
            _hasPhoenixFeatherRelic = hasPhoenixFeather;

            float targetHpMult = Math.Max(1.0f, maxHpMultiplier);
            if (Math.Abs(targetHpMult - _relicMaxHpMultiplierApplied) > 0.001f && _relicMaxHpMultiplierApplied > 0.001f)
            {
                float ratio = targetHpMult / _relicMaxHpMultiplierApplied;
                _relicMaxHpMultiplierApplied = targetHpMult;
                var s = Stats;
                float nextMax = Math.Max(20f, s.MaxHealth * ratio);
                Stats = new CharacterStats(
                    nextMax, s.HealthRegen, s.MoveSpeed, s.AttackPowerMultiplier, s.Armor,
                    s.CritChance, s.CritDamageMultiplier, s.CooldownReduction, s.AreaMultiplier,
                    s.ProjectileSpeedMultiplier, s.ExtraProjectiles, s.PickupRadius);
                if (ratio > 1f) CurrentHealth = Math.Min(nextMax, CurrentHealth * ratio);
                else if (CurrentHealth > nextMax) CurrentHealth = nextMax;
            }
        }

        private bool TryTriggerRelicPhoenixRevive()
        {
            if (!_hasPhoenixFeatherRelic || _phoenixFeatherConsumed) return false;
            _phoenixFeatherConsumed = true;
            CurrentHealth = Math.Max(1f, Stats.MaxHealth * 0.45f);
            _invincibilityTimer = Math.Max(_invincibilityTimer, 2.0f);
            _eventBus?.Publish(new PlayerHealedEvent(Id, CurrentHealth, CurrentHealth, Stats.MaxHealth));
            _eventBus?.Publish(new BattleBannerEvent("불사조 잿빛 깃털 발동!", "치명 피해를 극복하고 화염 충격파와 함께 부활!", "fire", 2.6f, colorTheme: 1));
            _eventBus?.Publish(new PlaySoundEvent(SoundEffectType.SupernovaBlast, 1.0f));
            OnPhoenixReviveTriggered?.Invoke(this);
            return true;
        }

        public void SetMagmaImmunity(float duration = 8.0f)
        {
            if (duration <= 0f) return;
            _magmaImmunityTimer = Math.Max(_magmaImmunityTimer, duration);
        }

        public void SetCampfireWarmthBuff(float duration = 20.0f)
        {
            if (duration <= 0f) return;
            _campfireWarmthTimer = Math.Max(_campfireWarmthTimer, duration);
        }

        public bool ApplyBloodPact(float maxHpLossRatio = 0.20f, float apBonus = 0.28f, float critBonus = 0.12f)
        {
            if (_bloodPactApplied || IsDead) return false;
            _bloodPactApplied = true;
            _bloodPactApBonus = Math.Max(0f, apBonus);
            _bloodPactCritBonus = Math.Max(0f, critBonus);

            float newMaxHp = Math.Max(20f, Stats.MaxHealth * (1f - Math.Clamp(maxHpLossRatio, 0f, 0.50f)));
            var s = Stats;
            Stats = new CharacterStats(
                newMaxHp, s.HealthRegen, s.MoveSpeed, s.AttackPowerMultiplier, s.Armor,
                s.CritChance, s.CritDamageMultiplier, s.CooldownReduction, s.AreaMultiplier,
                s.ProjectileSpeedMultiplier, s.ExtraProjectiles, s.PickupRadius);
            if (CurrentHealth > newMaxHp) CurrentHealth = newMaxHp;
            return true;
        }

        public void ApplyEndlessMutatorBonuses(float apBonus, float critBonus, float cdrBonus, float moveBonus, int extraProjectiles)
        {
            _mutatorApBonus = Math.Max(0f, apBonus);
            _mutatorCritBonus = Math.Max(0f, critBonus);
            _mutatorCdrBonus = Math.Clamp(cdrBonus, 0f, 0.45f);
            _mutatorMoveBonus = Math.Max(0f, moveBonus);
            _mutatorExtraProjectiles = Math.Max(0, extraProjectiles);
        }

        private float GetExtraPhase18MoveSpeedBonus()
        {
            return _mutatorMoveBonus + (HasCampfireWarmth ? 0.15f : 0f);
        }

        public void SetMirrorReflector(float duration = 10.0f, float radius = 2.3f, float damageMultiplier = 2.5f)
        {
            if (duration <= 0f) return;
            _mirrorReflectTimer = Math.Max(_mirrorReflectTimer, duration + _relicMirrorDurationBonus);
            _mirrorReflectRadius = Math.Max(1.4f, radius);
            _mirrorReflectDamageMult = Math.Max(1.0f, damageMultiplier + _relicMirrorDamageBonus);
        }

        public void SetOverdriveFrenzy(float duration = 8.0f, float cdrBonus = 1.00f, float moveSpeedBonus = 0.35f, int extraProjectiles = 1)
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
            _magmaImmunityTimer = 0f;
            _campfireWarmthTimer = 0f;
            _bloodPactApplied = false;
            _bloodPactApBonus = 0f;
            _bloodPactCritBonus = 0f;
            _mutatorApBonus = 0f;
            _mutatorCritBonus = 0f;
            _mutatorCdrBonus = 0f;
            _mutatorMoveBonus = 0f;
            _mutatorExtraProjectiles = 0;
            _healingEfficiencyMultiplier = 1.0f;
            _relicCdrBonus = 0f;
            _relicReactionDamageMult = 1.0f;
            _relicBossBreakGainMult = 1.0f;
            _relicGroggyDamageBonus = 0f;
            _relicTagSwitchCdReduction = 0f;
            _relicTagBurstTimer = 0f;
            _relicTagBurstApBonus = 0f;
            _hasPhoenixFeatherRelic = false;
            _phoenixFeatherConsumed = false;
            _relicMaxHpMultiplierApplied = 1.0f;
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
            float bonus = _bloodPactCritBonus + _mutatorCritBonus;
            if (_hasBerserkerHeartRelic && Stats.MaxHealth > 0f && CurrentHealth <= Stats.MaxHealth * 0.50f)
            {
                bonus += Math.Max(0.15f, Stats.CritChance);
            }
            return bonus;
        }

        private float GetEffectiveRelicAttackBonus()
        {
            float bonus = _relicAttackBonus + _bloodPactApBonus + _mutatorApBonus + (_relicTagBurstTimer > 0f ? _relicTagBurstApBonus : 0f);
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

            if (_magmaImmunityTimer > 0f)
            {
                _magmaImmunityTimer = Math.Max(0f, _magmaImmunityTimer - deltaTime);
            }

            if (_campfireWarmthTimer > 0f)
            {
                _campfireWarmthTimer = Math.Max(0f, _campfireWarmthTimer - deltaTime);
            }

            if (_relicTagBurstTimer > 0f)
            {
                _relicTagBurstTimer -= deltaTime;
                if (_relicTagBurstTimer <= 0f)
                {
                    _relicTagBurstTimer = 0f;
                    _relicTagBurstApBonus = 0f;
                }
            }
        }
    }
}
