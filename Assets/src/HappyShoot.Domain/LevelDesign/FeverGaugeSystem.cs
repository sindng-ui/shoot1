using System;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Events;

namespace HappyShoot.Domain.LevelDesign
{
    /// <summary>
    /// Pure C# Kill-Streak Awakening Fever Gauge (0..100).
    /// Creates a crisp 30-40s micro-goal loop during farming waves: hitting 100% triggers
    /// a 10s Awakening Fever spike (+30% AP, +20% CDR, +12% MoveSpeed, BGM tension).
    /// </summary>
    public sealed class FeverGaugeSystem
    {
        public const float MaxCharge = 100f;
        public const float BaseFeverDuration = 10.0f;
        private const float IdleDecayDelay = 3.5f;
        private const float IdleDecayRate = 6.0f;

        private readonly EventBus _eventBus;
        private float _charge;
        private float _feverRemaining;
        private float _idleTimer;

        public float Charge => _charge;
        public float NormalizedCharge => IsFeverActive ? Math.Clamp(_feverRemaining / Math.Max(0.1f, ActiveFeverMaxDuration), 0f, 1f) : Math.Clamp(_charge / MaxCharge, 0f, 1f);
        public bool IsFeverActive => _feverRemaining > 0f;
        public float FeverRemaining => _feverRemaining;
        public float ActiveFeverMaxDuration { get; private set; } = BaseFeverDuration;
        public int FeverTriggerCount { get; private set; }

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
            _idleTimer = 0f;
            FeverTriggerCount = 0;
            ActiveFeverMaxDuration = BaseFeverDuration;
        }

        public void RegisterKill(bool isBoss, bool isElite, PlayerEntity leader)
        {
            if (IsFeverActive) return;

            float baseGain = isBoss ? 35.0f : (isElite ? 12.0f : 2.2f);
            _charge = Math.Min(MaxCharge, _charge + baseGain * Math.Max(0.5f, ChargeRateMultiplier));
            _idleTimer = 0f;

            if (_charge >= MaxCharge)
            {
                TriggerFever(leader);
            }
            else
            {
                _eventBus?.Publish(new FeverStateChangedEvent(false, NormalizedCharge, 0f));
            }
        }

        /// <summary>
        /// Grants direct bonus Fever charge (e.g., Phase 16 Interrupt Counter +6% bonus) without allocations.
        /// </summary>
        public void AddBonusCharge(float amount, PlayerEntity leader)
        {
            if (IsFeverActive || amount <= 0f) return;
            _charge = Math.Min(MaxCharge, _charge + amount);
            _idleTimer = 0f;
            if (_charge >= MaxCharge)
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
            _charge = MaxCharge;
            ActiveFeverMaxDuration = BaseFeverDuration + Math.Max(0f, BonusDurationSeconds);
            _feverRemaining = ActiveFeverMaxDuration;
            FeverTriggerCount++;

            leader?.SetFeverBuff(ActiveFeverMaxDuration, attackBonus: 0.30f, cdrBonus: 0.20f, moveSpeedBonus: 0.12f);
            _eventBus?.Publish(new FeverStateChangedEvent(true, 1.0f, _feverRemaining));
            _eventBus?.Publish(new SetBgmTensionEvent(true));
            _eventBus?.Publish(new BattleBannerEvent("각성 피버 발동!", "10초간 공격력 +30% · 쿨감 +20% · 이동속도 +12%!", "star", 2.0f, colorTheme: 4));
            _eventBus?.Publish(new PlaySoundEvent(SoundEffectType.WeaponEvolve, 0.90f));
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
                    _eventBus?.Publish(new FeverStateChangedEvent(false, 0f, 0f));
                    _eventBus?.Publish(new SetBgmTensionEvent(false));
                }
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
