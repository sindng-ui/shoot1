using System;
using System.Collections.Generic;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.Spatial;

namespace HappyShoot.Domain.Combat
{
    /// <summary>
    /// Pure C# zero-allocation combat resolver for Boss special attacks:
    /// Balthazar Siege Laser (with player bodyblock), Balthazar Leap Shockwave,
    /// Boss Hazard AoE Zones, and 6-directional Boss Doom Laser Beams.
    /// </summary>
    public static class BossCombatResolver
    {
        /// <summary>
        /// Resolves Balthazar Phase 1 Siege Laser. If the player stands within 1.0m of the
        /// boss-to-target ray segment, the player intercepts the beam (60 dmg) and mitigates core damage (150 -> 40).
        /// </summary>
        public static bool ResolveBalthazarSiegeLaser(
            Vector2D bossPos,
            Vector2D targetPos,
            PlayerEntity player,
            ArcaneCoreEntity core,
            EventBus eventBus,
            MonsterEntity boss = null)
        {
            Vector2D offset = targetPos - bossPos;
            float dist = offset.Magnitude;
            Vector2D dir = dist > 1e-4f ? offset / dist : Vector2D.Left;

            bool playerBlocked = false;
            if (player != null && !player.IsDead)
            {
                Vector2D toPlayer = player.Position - bossPos;
                float proj = Vector2D.Dot(toPlayer, dir);
                if (proj > 0f && proj < dist)
                {
                    Vector2D closestPt = bossPos + dir * proj;
                    if (Vector2D.SqrDistance(closestPt, player.Position) < 1.0f)
                    {
                        playerBlocked = true;
                        player.TakeDamage(60f);
                        eventBus?.Publish(new PlaySoundEvent(SoundEffectType.PlayerHurt, 1.3f));
                        if (boss != null && boss.IsBoss && boss.IsActive && !boss.IsDead)
                        {
                            boss.ApplyBossBreakDamage(BossBreakSource.GimmickCounterplay);
                        }
                    }
                }
            }

            if (core != null && core.IsActive && !core.IsDead)
            {
                float coreDmg = playerBlocked ? 40f : 150f;
                core.TakeDamage(coreDmg);
            }

            return playerBlocked;
        }

        /// <summary>
        /// Resolves Balthazar Phase 2 parabolic leap landing shockwave against player (45 dmg) and core (80 dmg).
        /// </summary>
        public static void ResolveBalthazarLeapShockwave(
            Vector2D landPos,
            float radius,
            PlayerEntity player,
            ArcaneCoreEntity core)
        {
            float radiusSqr = radius * radius;

            if (player != null && !player.IsDead)
            {
                if (Vector2D.SqrDistance(landPos, player.Position) <= radiusSqr)
                {
                    player.TakeDamage(45f);
                }
            }

            if (core != null && core.IsActive && !core.IsDead)
            {
                if (Vector2D.SqrDistance(landPos, core.Position) <= radiusSqr)
                {
                    core.TakeDamage(80f);
                }
            }
        }

        /// <summary>
        /// Resolves a single damage tick for a Boss Magma Hazard AoE zone.
        /// </summary>
        public static bool ResolveBossHazardTick(
            Vector2D zonePos,
            float zoneRadius,
            float damagePerSec,
            float tickInterval,
            PlayerEntity player,
            float playerRadius = 0.45f)
        {
            if (player == null || player.IsDead || tickInterval <= 0f) return false;

            float combined = zoneRadius + playerRadius;
            if (Vector2D.SqrDistance(player.Position, zonePos) <= combined * combined)
            {
                player.TakeDamage(damagePerSec * tickInterval);
                return true;
            }

            return false;
        }

        /// <summary>
        /// Resolves point-to-segment collision for Boss 6-directional Doom Laser Beams against the player.
        /// Applies at most one beam hit per tick.
        /// </summary>
        public static bool ResolveBossLaserBeamsTick(
            Vector2D bossPos,
            IReadOnlyList<Vector2D> firingBeamDirections,
            float beamLength,
            float beamMaxWidth,
            float damagePerSec,
            float tickInterval,
            PlayerEntity player,
            float playerRadius = 0.45f)
        {
            if (player == null || player.IsDead || firingBeamDirections == null || firingBeamDirections.Count == 0)
                return false;

            Vector2D playerPos = player.Position;
            float hitThreshold = (beamMaxWidth * 0.5f) + playerRadius;
            float hitThresholdSqr = hitThreshold * hitThreshold;

            for (int i = 0; i < firingBeamDirections.Count; i++)
            {
                Vector2D dir = firingBeamDirections[i];
                Vector2D toPlayer = playerPos - bossPos;
                float proj = Math.Clamp(Vector2D.Dot(toPlayer, dir), 0f, beamLength);
                Vector2D closest = bossPos + dir * proj;

                if (Vector2D.SqrDistance(playerPos, closest) < hitThresholdSqr)
                {
                    player.TakeDamage(damagePerSec * tickInterval);
                    return true;
                }
            }

            return false;
        }
    }
}
