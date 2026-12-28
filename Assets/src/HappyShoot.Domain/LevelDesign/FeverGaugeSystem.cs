using System;
using System.Collections.Generic;
using HappyShoot.Domain.Combat;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.Spatial;

namespace HappyShoot.Domain.LevelDesign
{
    /// <summary>
    /// Pure C# Kill-Streak Awakening Fever Gauge.
    /// Tuned as a precious, high-impact climax (~50-60s cadence in late waves):
    /// - Progressive required charge scales per activation (100 -> 125 -> 150 ... up to 250)
    /// - 18s post-Fever cooldown prevents instant chain-retrigger loops
    /// - Triggers a 0-GC radial Awakening Shockwave knockback around the hero on activation
    /// </summary>
    public sealed class FeverGaugeSystem
    {
        public const float MaxCharge = 100f;
        public const float BaseFeverDuration = 10.0f;
        public const float PostFeverCooldownSeconds = 18.0f;
        public const float TriggerScalingStep = 0.25f;
        public const float MaxTriggerScalingBonus = 1.50f;

        public const float NormalKillCharge = 0.85f;
        public const float EliteKillCharge = 6.5f;
        public const float BossKillCharge = 25.0f;

        public const float ShockwaveRadius = 5.5f;
        public const float ShockwaveKnockbackImpulse = 12.0f;
        public const float ShockwavePoiseDamage = 35f;

        private const float IdleDecayDelay = 3.5f;
        private const float IdleDecayRate = 3.0f;

        private readonly EventBus _eventBus;
        private readonly List<ISpatialEntity> _shockwaveQueryBuffer = new List<ISpatialEntity>(64);
        private float _charge;
        private float _feverRemaining;
        private float _cooldownRemaining;
        private float _idleTimer;

        public ISpatialGrid2D ActiveMonsterGrid { get; set; }

        public float Charge => _charge;
        public float RequiredCharge => MaxCharge * (1f + Math.Min(MaxTriggerScalingBonus, TriggerScalingStep * FeverTriggerCount));
        public bool IsFeverActive => _feverRemaining > 0f;
        public bool IsOnCooldown => _cooldownRemaining > 0f && !IsFeverActive;
        public float FeverRemaining => _feverRemaining;
        public float CooldownRemaining => _cooldownRemaining;
        public float NormalizedCooldown => PostFeverCooldownSeconds > 0f ? Math.Clamp(_cooldownRemaining / PostFeverCooldownSeconds, 0f, 1f) : 0f;
        public float NormalizedCharge => IsFeverActive
            ? Math.Clamp(_feverRemaining / Math.Max(0.1f, ActiveFeverMaxDuration), 0f, 1f)
            : (IsOnCooldown ? 0f : Math.Clamp(_charge / Math.Max(1f, RequiredCharge), 0f, 1f));
        public float ActiveFeverMaxDuration { get; private set; } = BaseFeverDuration;
        public int FeverTriggerCount { get; private set; }
        public int LastShockwaveAffectedCount { get; private set; }

        public float ChargeRateMultiplier { get; set; } = 1.0f;
        public float BonusDurationSeconds { get; set; } = 0f;

        public FeverGaugeSystem(EventBus eventBus = null)
        {
            _eventBus = eventBus;
        }

        public void Reset()
        {
            _charge = 0f;
            _feverRemaining = 0f;
            _cooldownRemaining = 0f;
            _idleTimer = 0f;
            FeverTriggerCount = 0;
            LastShockwaveAffectedCount = 0;
            ActiveFeverMaxDuration = BaseFeverDuration;
        }

        public void RegisterKill(bool isBoss, bool isElite, PlayerEntity leader)
        {
            if (IsFeverActive || IsOnCooldown) return;

            float baseGain = isBoss ? BossKillCharge : (isElite ? EliteKillCharge : NormalKillCharge);
            float req = RequiredCharge;
            _charge = Math.Min(req, _charge + baseGain * Math.Max(0.5f, ChargeRateMultiplier));
            _idleTimer = 0f;

            if (_charge >= req)
            {
                TriggerFever(leader);
            }
            else
            {
                _eventBus?.Publish(new FeverStateChangedEvent(false, NormalizedCharge, 0f));
            }
        }

        /// <summary>
        /// Grants direct bonus Fever charge (e.g., Interrupt Counter / Boss Groggy / Elemental Conduit)
        /// without heap allocations. Respects post-Fever cooldown to prevent instant re-trigger loops.
        /// </summary>
        public void AddBonusCharge(float amount, PlayerEntity leader)
        {
            if (IsFeverActive || IsOnCooldown || amount <= 0f) return;

            float req = RequiredCharge;
            _charge = Math.Min(req, _charge + amount);
            _idleTimer = 0f;
            if (_charge >= req)
            {
                TriggerFever(leader);
            }
            else
            {
                _eventBus?.Publish(new FeverStateChangedEvent(false, NormalizedCharge, 0f));
            }
        }

        public void TriggerFever(PlayerEntity leader)
        {
            _cooldownRemaining = 0f;
            _charge = RequiredCharge;
            ActiveFeverMaxDuration = BaseFeverDuration + Math.Max(0f, BonusDurationSeconds);
            _feverRemaining = ActiveFeverMaxDuration;
            FeverTriggerCount++;

            leader?.SetFeverBuff(ActiveFeverMaxDuration, attackBonus: 0.30f, cdrBonus: 0.25f, moveSpeedBonus: 0.12f);
            TriggerAwakeningShockwave(leader);

            _eventBus?.Publish(new FeverStateChangedEvent(true, 1.0f, _feverRemaining));
            _eventBus?.Publish(new SetBgmTensionEvent(true));
            _eventBus?.Publish(new BattleBannerEvent(
                "각성 피버 발동!",
                $"{ActiveFeverMaxDuration:0}초간 각성 충격파 · 공격력 +30% · 스킬 가속 +25 · 이속 +12%!",
                "star",
                2.2f,
                colorTheme: 4));
            _eventBus?.Publish(new PlaySoundEvent(SoundEffectType.WeaponEvolve, 0.90f));
        }

        private void TriggerAwakeningShockwave(PlayerEntity leader)
        {
            LastShockwaveAffectedCount = 0;
            if (leader == null || leader.IsDead || ActiveMonsterGrid == null) return;

            int count = ActiveMonsterGrid.QueryRadiusNonAlloc(leader.Position, ShockwaveRadius, _shockwaveQueryBuffer);
            if (count <= 0) return;

            float shockDamage = 15f * leader.Stats.AttackPowerMultiplier;
            int affected = 0;
            for (int i = 0; i < count; i++)
            {
                if (_shockwaveQueryBuffer[i] is MonsterEntity monster && monster.IsActive && !monster.IsDead)
                {
                    monster.TakeDamageWithImpact(
                        shockDamage,
                        isCritical: false,
                        DamageType.Default,
                        leader.Position,
                        HitWeightTier.Heavy,
                        ShockwaveKnockbackImpulse,
                        ShockwavePoiseDamage,
                        shockDamage);
                    affected++;
                }
            }
            LastShockwaveAffectedCount = affected;
        }

        public void Update(float deltaTime, PlayerEntity leader)
        {
            if (deltaTime <= 0f) return;

            if (_feverRemaining > 0f)
            {
                _feverRemaining -= deltaTime;
                if (_feverRemaining <= 0f)
                {
                    _feverRemaining = 0f;
                    _charge = 0f;
                    _cooldownRemaining = PostFeverCooldownSeconds;
                    _eventBus?.Publish(new FeverStateChangedEvent(false, 0f, 0f));
                    _eventBus?.Publish(new SetBgmTensionEvent(false));
                }
                return;
            }

            if (_cooldownRemaining > 0f)
            {
                _cooldownRemaining = Math.Max(0f, _cooldownRemaining - deltaTime);
                return;
            }

            if (_charge > 0f)
            {
                _idleTimer += deltaTime;
                if (_idleTimer >= IdleDecayDelay)
                {
                    _charge = Math.Max(0f, _charge - IdleDecayRate * deltaTime);
                }
            }
        }
    }
}
