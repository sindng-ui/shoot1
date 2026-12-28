using System;
using HappyShoot.Domain.Combat;
using HappyShoot.Domain.Events;

namespace HappyShoot.Domain.Entities
{
    /// <summary>
    /// Phase 17 SRP partial for MonsterEntity:
    /// - Standardized 3-Phase Boss Lifecycle (Phase A 100~65%, Phase B 65~30%, Phase C 30~0% Enrage)
    /// - Bonus A Phase-Transition Breather (0.60s pattern pause + projectile clear pulse, no boss invulnerability)
    /// - Golden Break / Stagger Gauge -> 3.5s Groggy (+40% incoming damage, movement/attack freeze, +25% Fever)
    /// - OCP BossVariantId override support for Act 3/4 Mid-Bosses without altering 29 MonsterType species.
    /// </summary>
    public partial class MonsterEntity
    {
        private IBossPhasePolicy _bossPhasePolicy = DefaultBossPhasePolicy.Instance;

        public BossVariantId BossVariant { get; private set; }
        public bool IsBossOverride { get; private set; }
        public BossCombatPhase BossPhase { get; private set; }
        public IBossPhasePolicy BossPhasePolicy => _bossPhasePolicy ?? DefaultBossPhasePolicy.Instance;
        public float BossPhaseTempoMultiplier => BossPhasePolicy.GetPhaseTempoMultiplier(BossPhase);

        public float MaxBreakGauge { get; private set; }
        public float CurrentBreakGauge { get; private set; }
        public float BreakGaugeNormalized => MaxBreakGauge > 0f ? Math.Clamp(CurrentBreakGauge / MaxBreakGauge, 0f, 1f) : 0f;

        public float GroggyTimer { get; private set; }
        public bool IsBossGroggy => IsBoss && GroggyTimer > 0f;
        public float PhaseBreatherTimer { get; private set; }
        public bool IsInPhaseBreather => IsBoss && PhaseBreatherTimer > 0f;
        public float BossBreakRecoveryCooldown { get; private set; }
        public int GroggyCountThisFight { get; private set; }

        public void ResetBossLifecycleState()
        {
            _bossPhasePolicy = DefaultBossPhasePolicy.Instance;
            BossVariant = BossVariantId.None;
            IsBossOverride = false;
            BossPhase = BossCombatPhase.PhaseA;
            MaxBreakGauge = 0f;
            CurrentBreakGauge = 0f;
            GroggyTimer = 0f;
            PhaseBreatherTimer = 0f;
            BossBreakRecoveryCooldown = 0f;
            GroggyCountThisFight = 0;
        }

        public void InitializeBossLifecycle(IBossPhasePolicy policy = null)
        {
            _bossPhasePolicy = policy ?? DefaultBossPhasePolicy.Instance;
            BossPhase = BossCombatPhase.PhaseA;
            MaxBreakGauge = _bossPhasePolicy.GetMaxBreakGauge(Type, BossVariant);
            CurrentBreakGauge = 0f;
            GroggyTimer = 0f;
            PhaseBreatherTimer = 0f;
            BossBreakRecoveryCooldown = 0f;
            GroggyCountThisFight = 0;
        }

        public void ConfigureAsBossVariant(
            BossVariantId variantId,
            float hpMultiplier = 1.0f,
            float damageMultiplier = 1.0f,
            IBossPhasePolicy policy = null)
        {
            if (variantId == BossVariantId.None) return;

            ref readonly BossVariantSpec spec = ref BossEncounterCatalog.GetVariant(variantId);
            BossVariant = variantId;
            IsBossOverride = true;
            TypeName = spec.DisplayName;
            MaxHealth = spec.BaseMaxHealth * Math.Max(0.1f, hpMultiplier);
            CurrentHealth = MaxHealth;
            MoveSpeed = spec.BaseMoveSpeed;
            ContactDamage = spec.BaseDamage * Math.Max(0.1f, damageMultiplier);
            Radius = spec.Radius;
            ExpValue = spec.ExpValue;
            GoldValue = spec.GoldValue;

            InitializeBossLifecycle(policy);
            _eventBus?.Publish(new BossSpawnedEvent(Id, TypeName, MaxHealth, Position));
        }

        public float GetGroggyDamageAmplify()
        {
            return IsBossGroggy ? BossPhasePolicy.GroggyDamageAmplify : 0f;
        }

        public bool EvaluateBossPhaseTransition()
        {
            if (!IsBoss || !IsActive || IsDead || MaxHealth <= 0f) return false;

            IBossPhasePolicy policy = BossPhasePolicy;
            float hpRatio = CurrentHealth / MaxHealth;
            BossCombatPhase targetPhase = BossPhase;

            if (hpRatio <= policy.GetPhaseCThreshold(Type, BossVariant))
            {
                targetPhase = BossCombatPhase.PhaseC;
            }
            else if (hpRatio <= policy.GetPhaseBThreshold(Type, BossVariant) && BossPhase < BossCombatPhase.PhaseB)
            {
                targetPhase = BossCombatPhase.PhaseB;
            }

            if (targetPhase <= BossPhase) return false;

            BossCombatPhase prevPhase = BossPhase;
            BossPhase = targetPhase;
            PhaseBreatherTimer = Math.Max(PhaseBreatherTimer, policy.PhaseTransitionBreatherSeconds);

            _eventBus?.Publish(new BossPhaseTransitionedEvent(Id, TypeName, prevPhase, targetPhase, hpRatio, Position));
            _eventBus?.Publish(new SetBgmTensionEvent(true, targetPhase == BossCombatPhase.PhaseC ? 1.35f : 1.15f));
            _eventBus?.Publish(new BossPhaseBreatherPulseEvent(Id, Position, policy.PhaseBreatherClearRadius, targetPhase));
            _eventBus?.Publish(new PlaySoundEvent(SoundEffectType.BossRoar, targetPhase == BossCombatPhase.PhaseC ? 1.35f : 1.15f));
            return true;
        }

        public bool ApplyBossBreakDamage(BossBreakSource source, float? customBaseAmount = null)
        {
            if (!IsBoss || !IsActive || IsDead || IsBossGroggy || BossBreakRecoveryCooldown > 0f)
            {
                return false;
            }

            IBossPhasePolicy policy = BossPhasePolicy;
            if (MaxBreakGauge <= 0f)
            {
                MaxBreakGauge = policy.GetMaxBreakGauge(Type, BossVariant);
            }

            float baseAmount = customBaseAmount.HasValue ? customBaseAmount.Value : policy.GetDefaultBreakAmount(source);
            float gain = policy.ResolveBreakGain(source, baseAmount);
            if (gain <= 0f) return false;

            CurrentBreakGauge += gain;
            if (CurrentBreakGauge >= MaxBreakGauge)
            {
                CurrentBreakGauge = 0f;
                GroggyTimer = policy.GroggyDurationSeconds;
                GroggyCountThisFight++;
                BossBreakRecoveryCooldown = 0f;

                _eventBus?.Publish(new BossBreakUpdatedEvent(Id, 0f, MaxBreakGauge, isGroggy: true, GroggyTimer));
                _eventBus?.Publish(new BossGroggyStateChangedEvent(
                    Id, TypeName, isGroggy: true, GroggyTimer, policy.GroggyFeverBonus, Position));
                _eventBus?.Publish(new PlaySoundEvent(SoundEffectType.MagicExplosion, 1.10f));
                return true;
            }

            _eventBus?.Publish(new BossBreakUpdatedEvent(Id, CurrentBreakGauge, MaxBreakGauge, isGroggy: false, 0f));
            return false;
        }

        private void TickBossPhaseAndBreak(float dt)
        {
            if (!IsBoss || dt <= 0f) return;

            if (PhaseBreatherTimer > 0f)
            {
                PhaseBreatherTimer = Math.Max(0f, PhaseBreatherTimer - dt);
            }

            if (BossBreakRecoveryCooldown > 0f)
            {
                BossBreakRecoveryCooldown = Math.Max(0f, BossBreakRecoveryCooldown - dt);
            }

            if (GroggyTimer > 0f)
            {
                GroggyTimer -= dt;
                if (GroggyTimer <= 0f)
                {
                    GroggyTimer = 0f;
                    BossBreakRecoveryCooldown = BossPhasePolicy.BreakRecoveryCooldownSeconds;
                    _eventBus?.Publish(new BossGroggyStateChangedEvent(
                        Id, TypeName, isGroggy: false, 0f, 0f, Position));
                    _eventBus?.Publish(new BossBreakUpdatedEvent(Id, CurrentBreakGauge, MaxBreakGauge, isGroggy: false, 0f));
                }
            }
        }
    }
}
