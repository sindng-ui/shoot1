using System.Collections.Generic;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.Spatial;

namespace HappyShoot.Domain.Combat
{
    /// <summary>
    /// Pure C# zero-allocation resolver for Companion Trinity Role abilities:
    /// - Tank (Warrior): 8s Taunt Cry (5.5m, 3.5s) + passive 5m Aegis Guard (-12% dmg to leader).
    /// - Dps (Ranger): 6s Hunter's Mark (12m, highest-HP/Boss priority, +25% party dmg for 5s).
    /// - Support (Wizard): 9s Arcane Surge & Mend (8% leader heal, +10% CDR & +15% AP for 4s, plus elemental priming).
    /// </summary>
    public static class CompanionRoleResolver
    {
        public const float TankTauntCooldown = 8.0f;
        public const float TankTauntRadius = 5.5f;
        public const float TankTauntDuration = 3.5f;
        public const float TankAegisRadius = 5.0f;
        public const float TankAegisReduction = 0.12f;

        public const float DpsMarkCooldown = 6.0f;
        public const float DpsMarkRange = 12.0f;
        public const float DpsMarkDuration = 5.0f;
        public const float DpsMarkAmplify = 0.25f;

        public const float SupportSurgeCooldown = 9.0f;
        public const float SupportHealRatio = 0.08f;
        public const float SupportSurgeDuration = 4.0f;
        public const float SupportPrimeRadius = 7.5f;

        private static readonly List<MonsterEntity> QueryBuffer = new List<MonsterEntity>(64);
        private static bool _primeChillToggle = true;

        public static bool TickRoleAbility(
            CompanionEntity companion,
            PlayerEntity leader,
            SpatialGrid2D<MonsterEntity> grid,
            EventBus eventBus)
        {
            if (companion == null || leader == null || leader.IsDead) return false;

            switch (companion.Role)
            {
                case CompanionRole.Tank:
                    return TickTankRole(companion, leader, grid, eventBus);

                case CompanionRole.Dps:
                    return TickDpsRole(companion, grid, eventBus);

                case CompanionRole.Support:
                    return TickSupportRole(companion, leader, grid, eventBus);

                default:
                    return false;
            }
        }

        private static bool TickTankRole(
            CompanionEntity companion,
            PlayerEntity leader,
            SpatialGrid2D<MonsterEntity> grid,
            EventBus eventBus)
        {
            float distSqr = Vector2D.SqrDistance(companion.Position, leader.Position);
            leader.SetCompanionAegis(distSqr <= TankAegisRadius * TankAegisRadius, TankAegisReduction);

            if (!companion.IsRoleAbilityReady || grid == null) return false;

            int count = grid.QueryRadiusNonAlloc(companion.Position, TankTauntRadius, QueryBuffer);
            int taunted = 0;
            for (int i = 0; i < count; i++)
            {
                var m = QueryBuffer[i];
                if (m == null || !m.IsActive || m.IsDead) continue;
                m.ApplyTaunt(companion.Position, TankTauntDuration);
                taunted++;
            }

            if (taunted == 0) return false;

            companion.TriggerRoleAbilityCooldown(TankTauntCooldown);
            eventBus?.Publish(new CompanionRoleAbilityTriggeredEvent(
                companion.Type, CompanionRole.Tank, "도발 함성", companion.Position, taunted));
            eventBus?.Publish(new PlaySoundEvent(SoundEffectType.ShieldBlock, 0.85f));
            return true;
        }

        private static bool TickDpsRole(
            CompanionEntity companion,
            SpatialGrid2D<MonsterEntity> grid,
            EventBus eventBus)
        {
            if (!companion.IsRoleAbilityReady || grid == null) return false;

            int count = grid.QueryRadiusNonAlloc(companion.Position, DpsMarkRange, QueryBuffer);
            MonsterEntity best = null;
            float bestPriority = -1f;

            for (int i = 0; i < count; i++)
            {
                var m = QueryBuffer[i];
                if (m == null || !m.IsActive || m.IsDead) continue;

                float priority = m.MaxHealth + (m.IsBoss ? 1000000f : 0f) + (m.IsMarked ? -500f : 0f);
                if (priority > bestPriority)
                {
                    bestPriority = priority;
                    best = m;
                }
            }

            if (best == null) return false;

            best.ApplyMark(DpsMarkDuration, DpsMarkAmplify);
            companion.TriggerRoleAbilityCooldown(DpsMarkCooldown);
            eventBus?.Publish(new CompanionRoleAbilityTriggeredEvent(
                companion.Type, CompanionRole.Dps, "약점 표식", best.Position, 1));
            eventBus?.Publish(new PlaySoundEvent(SoundEffectType.CritHit, 0.70f));
            return true;
        }

        private static bool TickSupportRole(
            CompanionEntity companion,
            PlayerEntity leader,
            SpatialGrid2D<MonsterEntity> grid,
            EventBus eventBus)
        {
            if (!companion.IsRoleAbilityReady) return false;

            leader.Heal(leader.Stats.MaxHealth * SupportHealRatio);
            leader.SetCompanionArcaneSurge(SupportSurgeDuration, cdrBonus: 0.10f, attackBonus: 0.15f);

            int primed = 0;
            if (grid != null)
            {
                int count = grid.QueryRadiusNonAlloc(companion.Position, SupportPrimeRadius, QueryBuffer);
                bool applyChill = _primeChillToggle;
                _primeChillToggle = !_primeChillToggle;

                for (int i = 0; i < count && primed < 4; i++)
                {
                    var m = QueryBuffer[i];
                    if (m == null || !m.IsActive || m.IsDead) continue;

                    if (applyChill) m.ApplyChill(3.0f, 0.35f);
                    else m.ApplyShock(3.0f, 4.0f, 0.10f);
                    primed++;
                }
            }

            companion.TriggerRoleAbilityCooldown(SupportSurgeCooldown);
            eventBus?.Publish(new CompanionRoleAbilityTriggeredEvent(
                companion.Type, CompanionRole.Support, "비전 가속", companion.Position, primed));
            eventBus?.Publish(new PlaySoundEvent(SoundEffectType.GemCollect, 0.85f));
            return true;
        }
    }
}
