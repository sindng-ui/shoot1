using System;
using System.Collections.Generic;
using HappyShoot.Domain.Combat;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.Settings;
using HappyShoot.Domain.Spatial;

namespace HappyShoot.Domain.Entities
{
    /// <summary>
    /// Pure C# damped knockback physics, weight resistance, monster poise (stagger armor),
    /// hitstun recovery, and knockback bowling collision propagation (zero-GC).
    /// </summary>
    public partial class MonsterEntity
    {
        private const float KnockbackDamping = 14.0f;
        private const float KnockbackStopSpeedSqr = 0.04f;
        private const float MaxKnockbackSpeed = 18.0f;
        private const float BowlingMinSpeedSqr = 16.0f;
        private const float BowlingDamageRatio = 0.25f;
        private const float BowlingCooldownDuration = 0.18f;
        private const float PoiseRegenDelaySeconds = 3.0f;

        private static readonly List<ISpatialEntity> _bowlingQueryBuffer = new List<ISpatialEntity>(16);

        public Vector2D KnockbackVelocity { get; private set; }
        public float HitstunTimer { get; private set; }
        public bool IsHitstunned => HitstunTimer > 0f;
        public float WeightResistance { get; private set; } = 1.0f;
        public float MaxPoise { get; private set; }
        public float CurrentPoise { get; private set; }
        public float PoiseRegenDelayTimer { get; private set; }
        public bool IsPoiseBroken => MaxPoise > 0f && CurrentPoise <= 0f && PoiseRegenDelayTimer > 0f;
        public bool IsElite => IsEliteMonsterType(Type) || Affix != LevelDesign.EliteAffixType.None;

        private float _bowlingCarryDamage;
        private float _bowlingCooldownTimer;

        public static bool IsEliteMonsterType(MonsterType type)
        {
            return type == MonsterType.Golem
                || type == MonsterType.DarkKnight
                || type == MonsterType.Abomination
                || type == MonsterType.Reaper
                || type == MonsterType.BatteringRamGolem
                || type == MonsterType.IroncladPhalanx
                || type == MonsterType.ObsidianGolem
                || type == MonsterType.AbyssalKnight
                || type == MonsterType.Boss
                || type == MonsterType.Boss2
                || type == MonsterType.Boss3
                || type == MonsterType.BossDreadJuggernaut
                || type == MonsterType.BossBerserkBalthazar
                || type == MonsterType.BossIgnisLord
                || type == MonsterType.BossOblivionEmperor;
        }

        private void InitializePhysicsAndPoise(MonsterType type)
        {
            KnockbackVelocity = Vector2D.Zero;
            HitstunTimer = 0f;
            PoiseRegenDelayTimer = 0f;
            _bowlingCarryDamage = 0f;
            _bowlingCooldownTimer = 0f;

            if (IsBoss)
            {
                WeightResistance = 0.10f;
                MaxPoise = 220f;
            }
            else if (type == MonsterType.Golem
                || type == MonsterType.BatteringRamGolem
                || type == MonsterType.Abomination
                || type == MonsterType.ObsidianGolem
                || type == MonsterType.DarkKnight
                || type == MonsterType.IroncladPhalanx
                || type == MonsterType.AbyssalKnight)
            {
                WeightResistance = 0.38f;
                MaxPoise = 75f;
            }
            else if (type == MonsterType.ToxicSpider
                || type == MonsterType.Necromancer
                || type == MonsterType.BoneMortar
                || type == MonsterType.Reaper
                || type == MonsterType.CinderWyvern
                || type == MonsterType.RiftWeaver)
            {
                WeightResistance = 0.72f;
                MaxPoise = 28f;
            }
            else
            {
                WeightResistance = 1.0f;
                MaxPoise = 0f;
            }

            CurrentPoise = MaxPoise;
        }

        private void ResetPhysicsAndPoise()
        {
            KnockbackVelocity = Vector2D.Zero;
            HitstunTimer = 0f;
            PoiseRegenDelayTimer = 0f;
            MaxPoise = 0f;
            CurrentPoise = 0f;
            WeightResistance = 1.0f;
            _bowlingCarryDamage = 0f;
            _bowlingCooldownTimer = 0f;
        }

        /// <summary>
        /// Applies directional knockback impulse, poise attrition, hitstun, and bowling carry state.
        /// Returns true if this hit caused a Poise Break.
        /// </summary>
        public bool ApplyHitImpact(
            Vector2D hitDir,
            float impulse,
            float poiseDamage,
            float carryDamage,
            bool isCritical,
            bool isGuardBlocked)
        {
            if (!IsActive || IsDead || impulse <= 0f) return false;

            var cfg = GameJuiceRuntime.ActiveConfig;
            Vector2D dir = hitDir.SqrMagnitude > 1e-4f
                ? hitDir.Normalized
                : new Vector2D(-FacingDirection.X, -FacingDirection.Y);
            if (dir.SqrMagnitude <= 1e-4f) dir = Vector2D.Right;

            float effImpulse = impulse;
            float effPoiseDmg = poiseDamage;
            if (isGuardBlocked)
            {
                effImpulse *= 0.25f;
                effPoiseDmg *= 0.20f;
            }

            bool poiseBroken = false;
            if (MaxPoise > 0f && cfg.EnablePoise)
            {
                if (CurrentPoise > 0f)
                {
                    CurrentPoise = Math.Max(0f, CurrentPoise - effPoiseDmg);
                    PoiseRegenDelayTimer = PoiseRegenDelaySeconds;

                    if (CurrentPoise <= 0f)
                    {
                        poiseBroken = true;
                        HitstunTimer = Math.Max(HitstunTimer, IsBoss ? 0.16f : 0.24f);
                        effImpulse *= 1.55f;
                    }
                    else
                    {
                        // Standing poise resists knockback so heavy foes feel weighty
                        effImpulse *= 0.22f;
                    }
                }
                else
                {
                    PoiseRegenDelayTimer = Math.Max(PoiseRegenDelayTimer, 1.5f);
                    HitstunTimer = Math.Max(HitstunTimer, isCritical ? 0.12f : 0.07f);
                }
            }
            else if (cfg.EnableHitReaction)
            {
                HitstunTimer = Math.Max(HitstunTimer, isCritical ? 0.11f : 0.06f);
            }

            if (cfg.EnableKnockback && cfg.KnockbackMultiplier > 0.001f)
            {
                float intensityScale = cfg.GetIntensityScaleFromSetting(GameSettings.GameJuiceIntensity);
                float finalImpulse = effImpulse * WeightResistance * cfg.KnockbackMultiplier * intensityScale;
                Vector2D nextVel = KnockbackVelocity + dir * finalImpulse;
                float speedSq = nextVel.SqrMagnitude;
                if (speedSq > MaxKnockbackSpeed * MaxKnockbackSpeed)
                {
                    nextVel = nextVel.Normalized * MaxKnockbackSpeed;
                }
                KnockbackVelocity = nextVel;

                if (cfg.EnableBowling && carryDamage > 0f && KnockbackVelocity.SqrMagnitude >= BowlingMinSpeedSqr)
                {
                    _bowlingCarryDamage = Math.Max(_bowlingCarryDamage, carryDamage);
                }
            }

            return poiseBroken;
        }

        private void UpdateKnockbackPhysics(float deltaTime)
        {
            if (deltaTime <= 0f) return;

            if (HitstunTimer > 0f)
            {
                HitstunTimer = Math.Max(0f, HitstunTimer - deltaTime);
            }

            if (_bowlingCooldownTimer > 0f)
            {
                _bowlingCooldownTimer = Math.Max(0f, _bowlingCooldownTimer - deltaTime);
            }

            if (PoiseRegenDelayTimer > 0f)
            {
                PoiseRegenDelayTimer = Math.Max(0f, PoiseRegenDelayTimer - deltaTime);
                if (PoiseRegenDelayTimer <= 0f && MaxPoise > 0f && CurrentPoise < MaxPoise)
                {
                    CurrentPoise = MaxPoise;
                }
            }

            float speedSq = KnockbackVelocity.SqrMagnitude;
            if (speedSq > KnockbackStopSpeedSqr)
            {
                Vector2D step = KnockbackVelocity * deltaTime;
                if (IsSideScrollMode)
                {
                    step = new Vector2D(step.X, 0f);
                }
                Position += step;

                float damp = (float)Math.Exp(-KnockbackDamping * deltaTime);
                KnockbackVelocity *= damp;

                if (KnockbackVelocity.SqrMagnitude <= KnockbackStopSpeedSqr)
                {
                    KnockbackVelocity = Vector2D.Zero;
                    _bowlingCarryDamage = 0f;
                }
            }
            else if (speedSq > 0f)
            {
                KnockbackVelocity = Vector2D.Zero;
                _bowlingCarryDamage = 0f;
            }
        }

        /// <summary>
        /// Checks for high-velocity knockback collision with neighboring monsters (Bowling effect).
        /// Strictly O(1) per call with zero allocations and per-frame global cap.
        /// </summary>
        public int TryResolveKnockbackBowling(ISpatialGrid2D grid, ref int frameBowlingBudget)
        {
            if (!IsActive || IsDead || grid == null || frameBowlingBudget <= 0) return 0;
            if (!GameJuiceRuntime.ActiveConfig.EnableBowling) return 0;
            if (_bowlingCooldownTimer > 0f || _bowlingCarryDamage <= 0f) return 0;

            float speedSq = KnockbackVelocity.SqrMagnitude;
            if (speedSq < BowlingMinSpeedSqr) return 0;

            int count = grid.QueryRadiusNonAlloc(Position, Radius + 0.55f, _bowlingQueryBuffer);
            for (int i = 0; i < count; i++)
            {
                if (_bowlingQueryBuffer[i] is MonsterEntity neighbor
                    && neighbor.IsActive
                    && !neighbor.IsDead
                    && neighbor.Id != Id
                    && neighbor._bowlingCooldownTimer <= 0f)
                {
                    frameBowlingBudget--;
                    _bowlingCooldownTimer = BowlingCooldownDuration;
                    neighbor._bowlingCooldownTimer = BowlingCooldownDuration;

                    float speed = (float)Math.Sqrt(speedSq);
                    float bowlDamage = Math.Max(1f, _bowlingCarryDamage * BowlingDamageRatio);
                    neighbor.TakeDamageWithImpact(
                        bowlDamage,
                        isCritical: false,
                        DamageType.Default,
                        sourcePosition: Position,
                        weightTier: HitWeightTier.Light,
                        knockbackImpulse: speed * 0.55f,
                        poiseDamage: 12f,
                        carryDamage: 0f);

                    KnockbackVelocity *= 0.55f;
                    _bowlingCarryDamage = 0f;
                    return 1;
                }
            }

            return 0;
        }
    }
}
