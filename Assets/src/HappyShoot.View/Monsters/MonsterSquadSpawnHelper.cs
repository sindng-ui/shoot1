using UnityEngine;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.LevelDesign;
using HappyShoot.Domain.Spatial;
using HappyShoot.Domain.Waves;

namespace HappyShoot.View.Monsters
{
    /// <summary>
    /// Shared zero-GC View helper connecting Domain SquadFormationDirector to MonsterSpawnerView
    /// across Act 1, Act 3, Act 4, and Endless modes without duplicating logic or bloating MonsterSpawnerView.
    /// Enforces global pool capacity and WavePressureBalancer ranged caps on every squad spawn.
    /// </summary>
    public static class MonsterSquadSpawnHelper
    {
        public static int TryTickAndSpawnSquad(
            SquadFormationDirector director,
            MonsterSpawnerView spawnerView,
            GameAct act,
            int waveOrPhase,
            float dt,
            float elapsedSeconds,
            Vector2D playerPos,
            Vector2 moveDir,
            float hpMultiplier,
            float damageMultiplier,
            MonsterType rangedFallbackMelee,
            float intervalScale = 1.0f)
        {
            if (director == null || spawnerView == null || spawnerView.DomainSpawner == null) return 0;
            if (spawnerView.IsSpawningSuppressed) return 0;
            if (spawnerView.ActiveViewCount >= MonsterSpawnerView.MaxPoolCapacity - SquadFormationDirector.MaxMembersPerSquad)
            {
                return 0;
            }

            int planned = director.TryAdvanceAndBuildSquad(
                dt,
                elapsedSeconds,
                act,
                playerPos,
                new Vector2D(moveDir.x, moveDir.y),
                spawnerView.HasActiveBoss,
                intervalScale,
                out _,
                out int squadId);

            if (planned <= 0) return 0;
            return SpawnPlannedMembers(director, spawnerView, planned, squadId, waveOrPhase, hpMultiplier, damageMultiplier, rangedFallbackMelee);
        }

        public static int SpawnFormationImmediate(
            SquadFormationDirector director,
            SquadFormationKind formation,
            MonsterSpawnerView spawnerView,
            GameAct act,
            int waveOrPhase,
            float elapsedSeconds,
            Vector2D playerPos,
            Vector2 moveDir,
            float hpMultiplier,
            float damageMultiplier,
            MonsterType rangedFallbackMelee)
        {
            if (director == null || spawnerView == null || spawnerView.DomainSpawner == null) return 0;
            int planned = director.BuildFormationImmediate(
                formation, act, elapsedSeconds, playerPos, new Vector2D(moveDir.x, moveDir.y), out int squadId);
            if (planned <= 0) return 0;
            return SpawnPlannedMembers(director, spawnerView, planned, squadId, waveOrPhase, hpMultiplier, damageMultiplier, rangedFallbackMelee);
        }

        private static int SpawnPlannedMembers(
            SquadFormationDirector director,
            MonsterSpawnerView spawnerView,
            int plannedCount,
            int squadId,
            int waveOrPhase,
            float hpMultiplier,
            float damageMultiplier,
            MonsterType rangedFallbackMelee)
        {
            var activeMonsters = spawnerView.DomainSpawner.ActiveMonsters;
            int activeRanged = WavePressureBalancer.CountActiveRangedNonBoss(activeMonsters);
            bool bossActive = spawnerView.HasActiveBoss;
            int spawned = 0;

            for (int i = 0; i < plannedCount; i++)
            {
                if (spawnerView.ActiveViewCount >= MonsterSpawnerView.MaxPoolCapacity - 8) break;

                SquadSpawnRequest req = director.GetPlannedMember(i);
                MonsterType finalType = WavePressureBalancer.SubstituteMeleeIfRangedCapped(
                    req.Type, activeRanged, waveOrPhase, bossActive, rangedFallbackMelee);

                if (MonsterArchetypeCatalog.Get(finalType).IsRanged) activeRanged++;

                var monster = spawnerView.SpawnScaledMonster(finalType, req.Position, hpMultiplier, damageMultiplier);
                if (monster != null)
                {
                    monster.AssignSquadRole(squadId, req.IsCaptain);
                    spawned++;
                }
            }

            return spawned;
        }
    }
}
