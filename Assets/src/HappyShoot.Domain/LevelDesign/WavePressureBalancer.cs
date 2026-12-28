using System;
using System.Collections.Generic;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Spatial;

namespace HappyShoot.Domain.LevelDesign
{
    /// <summary>
    /// Pure C# zero-GC wave pressure balancer.
    /// Enforces per-phase concurrent ranged mob caps (substituting melee units when saturated)
    /// and drives rotating directional wave sectors so players always retain readable escape lanes
    /// instead of relentless 360-degree encirclement from Phase 2 onward.
    /// </summary>
    public sealed class WavePressureBalancer
    {
        public const float DefaultSectorHoldSeconds = 6.0f;
        public const float SectorHalfSpreadRadians = 0.84f;      // ~48 deg half-spread
        public const float FlankingSectorOffsetRadians = 2.10f;  // ~120 deg offset
        public const float FlankingHalfSpreadRadians = 0.45f;    // ~26 deg half-spread
        private const float TwoPi = (float)(Math.PI * 2.0);

        private float _sectorAngle;
        private float _sectorTimer;
        private int _rotationStep;
        private bool _initialized;

        public float CurrentSectorAngle => _sectorAngle;

        public void Reset()
        {
            _sectorAngle = 0f;
            _sectorTimer = 0f;
            _rotationStep = 0;
            _initialized = false;
        }

        public void Update(float deltaTime)
        {
            if (deltaTime <= 0f) return;
            _sectorTimer += deltaTime;
            if (_sectorTimer >= DefaultSectorHoldSeconds)
            {
                _sectorTimer -= DefaultSectorHoldSeconds;
                _rotationStep++;
                // Rotate by ~135 deg (+ subtle alternating drift) so assault waves shift cleanly
                float stepRad = (_rotationStep % 2 == 0) ? 2.18f : 2.62f;
                _sectorAngle = NormalizeAngle(_sectorAngle + stepRad);
            }
        }

        /// <summary>
        /// Computes a spawn angle concentrated into a primary directional sector (75%) and a flanking sector (25%),
        /// leaving an open >140-degree escape lane for kiting and counter-attacking.
        /// </summary>
        public float ComputeDirectionalSpawnAngle(Vector2D playerMoveDir, float spreadRoll01, float laneRoll01)
        {
            float clampedSpread = Math.Clamp(spreadRoll01, 0f, 1f);
            float clampedLane = Math.Clamp(laneRoll01, 0f, 1f);

            if (!_initialized)
            {
                _initialized = true;
                if (playerMoveDir.SqrMagnitude > 0.01f)
                {
                    // Start behind/flank of initial movement direction to avoid sudden head-on collisions
                    float moveAng = (float)Math.Atan2(playerMoveDir.Y, playerMoveDir.X);
                    _sectorAngle = NormalizeAngle(moveAng + 2.35f);
                }
                else
                {
                    _sectorAngle = 0.65f;
                }
            }

            float signedOffset = (clampedSpread * 2.0f) - 1.0f;
            if (clampedLane < 0.75f)
            {
                return NormalizeAngle(_sectorAngle + signedOffset * SectorHalfSpreadRadians);
            }

            return NormalizeAngle(_sectorAngle + FlankingSectorOffsetRadians + signedOffset * FlankingHalfSpreadRadians);
        }

        /// <summary>
        /// Ascension T3+ bonus concurrent ranged cap applied across all Acts (0 by default).
        /// </summary>
        public static int GlobalBonusRangedCap { get; set; } = 0;

        public static int GetMaxConcurrentRangedMobs(int phaseNumber, bool isBossActive)
        {
            int bonus = Math.Max(0, GlobalBonusRangedCap);
            if (isBossActive) return 4 + bonus;
            if (phaseNumber <= 1) return 5 + bonus;
            if (phaseNumber == 2) return 7 + bonus;
            return 8 + bonus;
        }

        public static bool IsRangedMonsterType(MonsterType type)
        {
            ref readonly MonsterArchetypeSpec spec = ref MonsterArchetypeCatalog.Get(type);
            return spec.IsRanged && !spec.IsBoss;
        }

        public static MonsterType SubstituteMeleeIfRangedCapped(
            MonsterType rolledType,
            int activeRangedCount,
            int phaseNumber,
            bool isBossActive)
        {
            MonsterType fallback = phaseNumber <= 1
                ? MonsterType.Slime
                : (phaseNumber == 2 ? MonsterType.FireImp : MonsterType.Wraith);
            return SubstituteMeleeIfRangedCapped(rolledType, activeRangedCount, phaseNumber, isBossActive, fallback);
        }

        /// <summary>
        /// Data-driven ranged-cap substitution shared across Act 1~4 and Endless modes (OCP).
        /// </summary>
        public static MonsterType SubstituteMeleeIfRangedCapped(
            MonsterType rolledType,
            int activeRangedCount,
            int phaseNumber,
            bool isBossActive,
            MonsterType fallbackMelee)
        {
            if (!IsRangedMonsterType(rolledType)) return rolledType;
            int cap = GetMaxConcurrentRangedMobs(phaseNumber, isBossActive);
            if (activeRangedCount < cap) return rolledType;
            return fallbackMelee;
        }

        public static int CountActiveRangedNonBoss(IReadOnlyList<MonsterEntity> activeMonsters)
        {
            if (activeMonsters == null) return 0;
            int rangedCount = 0;
            for (int i = 0; i < activeMonsters.Count; i++)
            {
                var m = activeMonsters[i];
                if (m != null && m.IsActive && !m.IsDead && !m.IsBoss && m.IsRanged)
                {
                    rangedCount++;
                }
            }
            return rangedCount;
        }

        private static float NormalizeAngle(float rad)
        {
            rad %= TwoPi;
            if (rad < 0f) rad += TwoPi;
            return rad;
        }
    }
}
