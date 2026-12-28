using System;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.LevelDesign;
using HappyShoot.Domain.Spatial;

namespace HappyShoot.Domain.Entities
{
    /// <summary>
    /// Phase 16 zero-GC tactical behavior engine for MonsterEntity (SRP partial split).
    /// Drives Charger telegraphed dashes, VoidStalker/PhaseBlink flank blinks, RiftWeaver evasive blinks,
    /// ToxicSpider poison trails, Necromancer skeleton summons (max 4 active minions per summoner),
    /// and Bonus A Interrupt Counter (+6% Fever &amp; stagger on Freeze/PoiseBreak during windup).
    /// </summary>
    public partial class MonsterEntity
    {
        public const float ChargerWindupDuration = 0.45f;
        public const float ChargerDashDuration = 0.38f;
        public const float ChargerDashSpeedMultiplier = 2.6f;
        public const float SummonWindupDuration = 0.50f;
        public const int MaxMinionsPerNecromancer = 4;
        public const float InterruptFeverBonusCharge = 6.0f;

        private float _tacticalCooldownTimer;
        private float _blinkAffixCooldownTimer;
        private float _tacticalActiveTimer;
        private Vector2D _chargeDirection = Vector2D.Right;
        private int _blinkFlankParity;

        public bool IsChargeWindupActive { get; private set; }
        public bool IsChargingDash { get; private set; }
        public bool IsSummoningWindupActive { get; private set; }
        public bool IsTacticalWindupActive => IsChargeWindupActive || IsSummoningWindupActive;
        public float TacticalWindupProgress { get; private set; }
        public int ActiveSummonedCount { get; set; }

        internal void ResetTacticalBehaviorState()
        {
            _tacticalCooldownTimer = 0.65f;
            _blinkAffixCooldownTimer = 1.6f;
            _tacticalActiveTimer = 0f;
            _chargeDirection = Vector2D.Right;
            _blinkFlankParity = (Id & 1) == 0 ? 1 : -1;
            IsChargeWindupActive = false;
            IsChargingDash = false;
            IsSummoningWindupActive = false;
            TacticalWindupProgress = 0f;
            ActiveSummonedCount = 0;
        }

        /// <summary>
        /// Bonus A: Cancels an active Charger dash or Necromancer summon windup when Frozen or Poise-Broken,
        /// staggering the monster for 1.0s and awarding +6% Fever gauge via MonsterActionInterruptedEvent.
        /// </summary>
        public bool TryInterruptTacticalWindup(bool fromPoiseBreak)
        {
            if (!IsTacticalWindupActive || !IsActive || IsDead) return false;

            IsChargeWindupActive = false;
            IsSummoningWindupActive = false;
            IsChargingDash = false;
            TacticalWindupProgress = 0f;
            _tacticalActiveTimer = 0f;
            _tacticalCooldownTimer = Math.Max(_tacticalCooldownTimer, 3.5f);
            HitstunTimer = Math.Max(HitstunTimer, 1.0f);

            _eventBus?.Publish(new MonsterActionInterruptedEvent(Id, Position, Type, InterruptFeverBonusCharge));
            _eventBus?.Publish(new PlaySoundEvent(SoundEffectType.ShieldBlock, volume: 0.85f));
            return true;
        }

        /// <summary>
        /// Advances role-specific tactical behavior. Returns true when this frame's locomotion
        /// is fully driven by the tactical state (windup hold or high-speed dash lunge).
        /// </summary>
        internal bool TickTacticalBehavior(Vector2D targetPos, float deltaTime, float effectiveMoveSpeed)
        {
            if (IsSideScrollMode || IsFleeingGoblin || IsBoss || deltaTime <= 0f) return false;

            ref readonly MonsterArchetypeSpec spec = ref MonsterArchetypeCatalog.Get(Type);
            MonsterSpecialBehaviorKind behavior = spec.SpecialBehavior;

            if (_tacticalCooldownTimer > 0f) _tacticalCooldownTimer = Math.Max(0f, _tacticalCooldownTimer - deltaTime);
            if (_blinkAffixCooldownTimer > 0f) _blinkAffixCooldownTimer = Math.Max(0f, _blinkAffixCooldownTimer - deltaTime);

            // 1. Active Charger Dash windup -> lunge state machine
            if (IsChargeWindupActive)
            {
                _tacticalActiveTimer -= deltaTime;
                TacticalWindupProgress = Math.Clamp(1f - (_tacticalActiveTimer / ChargerWindupDuration), 0f, 1f);
                if (_tacticalActiveTimer <= 0f)
                {
                    IsChargeWindupActive = false;
                    IsChargingDash = true;
                    TacticalWindupProgress = 0f;
                    _tacticalActiveTimer = ChargerDashDuration;
                }
                return true;
            }

            if (IsChargingDash)
            {
                _tacticalActiveTimer -= deltaTime;
                Position += _chargeDirection * (effectiveMoveSpeed * ChargerDashSpeedMultiplier * deltaTime);
                if (_tacticalActiveTimer <= 0f)
                {
                    IsChargingDash = false;
                    _tacticalCooldownTimer = Type == MonsterType.Reaper ? 4.0f : 2.8f;
                }
                return true;
            }

            // 2. Active Necromancer Summoning circle windup -> spawn request
            if (IsSummoningWindupActive)
            {
                _tacticalActiveTimer -= deltaTime;
                TacticalWindupProgress = Math.Clamp(1f - (_tacticalActiveTimer / SummonWindupDuration), 0f, 1f);
                if (_tacticalActiveTimer <= 0f)
                {
                    IsSummoningWindupActive = false;
                    TacticalWindupProgress = 0f;
                    _tacticalCooldownTimer = 6.0f;
                    int toSummon = Math.Min(2, Math.Max(0, MaxMinionsPerNecromancer - ActiveSummonedCount));
                    if (toSummon > 0)
                    {
                        _eventBus?.Publish(new MonsterSummonRequestedEvent(Id, Position, MonsterType.Skeleton, toSummon));
                    }
                }
                return true;
            }

            Vector2D diff = targetPos - Position;
            float distSqr = diff.SqrMagnitude;

            // 3. Archetype-specific behavior triggers (zero MonsterType switches in dispatch)
            switch (behavior)
            {
                case MonsterSpecialBehaviorKind.ChargerDash:
                    if (_tacticalCooldownTimer <= 0f && distSqr >= 1.44f && distSqr <= 81.0f) // 1.2m .. 9.0m
                    {
                        _chargeDirection = diff.Normalized;
                        FacingDirection = _chargeDirection;
                        IsChargeWindupActive = true;
                        _tacticalActiveTimer = ChargerWindupDuration;
                        TacticalWindupProgress = 0f;
                        return true;
                    }
                    break;

                case MonsterSpecialBehaviorKind.PhaseBlink:
                    if (_tacticalCooldownTimer <= 0f && distSqr >= 4.84f && distSqr <= 121.0f) // 2.2m .. 11.0m
                    {
                        ExecuteFlankBlink(targetPos, diff, blinkDist: 4.2f);
                        _tacticalCooldownTimer = 5.0f;
                    }
                    break;

                case MonsterSpecialBehaviorKind.EvasiveBlink:
                    if (_tacticalCooldownTimer <= 0f && distSqr > 0.01f && distSqr <= 10.24f) // < 3.2m
                    {
                        Vector2D from = Position;
                        Vector2D away = new Vector2D(-diff.X, -diff.Y).Normalized;
                        Position += away * 3.8f;
                        _tacticalCooldownTimer = 6.0f;
                        _eventBus?.Publish(new MonsterBlinkEvent(Id, from, Position, Type));
                    }
                    break;

                case MonsterSpecialBehaviorKind.PoisonTrailDenier:
                    if (_tacticalCooldownTimer <= 0f && distSqr <= 132.25f) // <= 11.5m
                    {
                        _tacticalCooldownTimer = 2.6f;
                        float dot = Math.Max(4f, ContactDamage * 0.30f);
                        _eventBus?.Publish(new MonsterHazardZoneSpawnedEvent(
                            MonsterHazardKind.PoisonPuddle, Position, radius: 1.45f, duration: 3.0f, damagePerTick: dot, sourceMonsterId: Id));
                    }
                    break;

                case MonsterSpecialBehaviorKind.NecroSummoner:
                    if (_tacticalCooldownTimer <= 0f && ActiveSummonedCount < MaxMinionsPerNecromancer && distSqr <= 156.25f)
                    {
                        IsSummoningWindupActive = true;
                        _tacticalActiveTimer = SummonWindupDuration;
                        TacticalWindupProgress = 0f;
                        _eventBus?.Publish(new MonsterHazardZoneSpawnedEvent(
                            MonsterHazardKind.SummonCircle, Position, radius: 1.65f, duration: SummonWindupDuration, damagePerTick: 0f, sourceMonsterId: Id));
                        return true;
                    }
                    break;
            }

            // 4. PhaseBlink Elite Affix (can coexist with any non-PhaseBlink species!)
            if (HasAffix(EliteAffixType.PhaseBlink) && behavior != MonsterSpecialBehaviorKind.PhaseBlink &&
                _blinkAffixCooldownTimer <= 0f && distSqr >= 9.0f && distSqr <= 110.25f)
            {
                ExecuteFlankBlink(targetPos, diff, blinkDist: 3.8f);
                _blinkAffixCooldownTimer = 5.5f;
            }

            return false;
        }

        private void ExecuteFlankBlink(Vector2D targetPos, Vector2D toTarget, float blinkDist)
        {
            Vector2D from = Position;
            float dist = toTarget.Magnitude;
            Vector2D dir = dist > 0.001f ? (toTarget / dist) : Vector2D.Right;
            Vector2D perp = new Vector2D(-dir.Y * _blinkFlankParity, dir.X * _blinkFlankParity);
            _blinkFlankParity = -_blinkFlankParity;

            // Step toward target flank while keeping >= 2.0m fairness buffer from player
            float maxForward = Math.Max(0f, dist - 2.2f);
            float forwardStep = Math.Min(blinkDist * 0.78f, maxForward);
            Vector2D dest = from + dir * forwardStep + perp * (blinkDist * 0.45f);
            Vector2D toDest = dest - targetPos;
            if (toDest.SqrMagnitude < 4.0f)
            {
                Vector2D safeDir = toDest.SqrMagnitude > 0.001f ? toDest.Normalized : perp;
                dest = targetPos + safeDir * 2.1f;
            }

            Position = dest;
            _eventBus?.Publish(new MonsterBlinkEvent(Id, from, dest, Type));
        }
    }
}
