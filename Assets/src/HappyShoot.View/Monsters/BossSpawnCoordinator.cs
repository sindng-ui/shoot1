using System;
using UnityEngine;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.Leveling;
using HappyShoot.Domain.Progression;
using HappyShoot.Domain.Spatial;
using HappyShoot.View.Config;
using HappyShoot.View.Player;
using HappyShoot.View.Projectiles;

namespace HappyShoot.View.Monsters
{
    /// <summary>
    /// Coordinates Act 1 Boss 1/2/3 spawning, defeat progression, dramatic kill juice,
    /// and 3rd-clear Dimension Portal handoff. Extracted from MonsterSpawnerView for SRP.
    /// </summary>
    internal sealed class BossSpawnCoordinator
    {
        private bool _spawnedBoss1;
        private bool _spawnedBoss2;
        private bool _spawnedBoss3;
        private MonsterEntity _activeBoss;

        public void ResetForPhase(int phaseNumber)
        {
            _spawnedBoss1 = phaseNumber >= 2;
            _spawnedBoss2 = phaseNumber >= 3;
            _spawnedBoss3 = false;
            _activeBoss = null;
        }

        public void ClearActiveBoss() => _activeBoss = null;

        public void ResetAll()
        {
            _spawnedBoss1 = false;
            _spawnedBoss2 = false;
            _spawnedBoss3 = false;
            _activeBoss = null;
        }

        public void CheckBossSpawns(
            float elapsedTime,
            Vector2D playerPos,
            WavePhaseController phaseCtrl,
            MonsterSpawner domainSpawner,
            LevelSystem levelSystem,
            PlayerView playerView,
            EnemyProjectileManagerView enemyProjManager,
            BossLaserBeamManagerView laserManager,
            BossHazardZoneManagerView hazardManager,
            ArchLichPatternController lichPatternCtrl,
            Action<MonsterEntity> ensureView)
        {
            if (_spawnedBoss1 && !phaseCtrl.Boss1Defeated && (_activeBoss == null || _activeBoss.IsDead || !_activeBoss.IsActive))
                phaseCtrl.OnBossDefeated(1);

            if (_spawnedBoss2 && !phaseCtrl.Boss2Defeated && (_activeBoss == null || _activeBoss.IsDead || !_activeBoss.IsActive))
                phaseCtrl.OnBossDefeated(2);

            var monsterCfg = SkillConfigRepository.Instance.GetConfig()?.Monsters;
            float hpScale = MonsterScalingCalculator.GetExpGrowthHpScale(levelSystem, elapsedTime);
            float dmgScale = MonsterScalingCalculator.AscensionDamageMultiplier;

            if (elapsedTime >= 90f && !_spawnedBoss1)
            {
                _spawnedBoss1 = true;
                var cfg = monsterCfg?.Boss;
                var boss = domainSpawner.SpawnBoss(
                    playerPos, "Goblin King",
                    hp: (cfg != null ? cfg.MaxHealth : 800f) * hpScale,
                    speed: (cfg != null ? cfg.MoveSpeed : 2.2f) * MonsterScalingCalculator.AscensionSpeedMultiplier,
                    damage: (cfg != null ? cfg.ContactDamage : 25f) * dmgScale,
                    exp: cfg != null ? cfg.ExpValue : 30,
                    gold: cfg != null ? cfg.GoldValue : 100);
                BindBoss(boss, ensureView, laserManager, hazardManager);
            }
            else if (phaseCtrl.CurrentPhase == WavePhaseController.Phase.Boss2Spawned && !_spawnedBoss2)
            {
                _spawnedBoss2 = true;
                var cfg = monsterCfg?.Boss2;
                var boss = domainSpawner.SpawnBoss(
                    playerPos, "Dragon Fiend",
                    hp: (cfg != null ? cfg.MaxHealth : 7500f) * hpScale,
                    speed: (cfg != null ? cfg.MoveSpeed : 2.6f) * MonsterScalingCalculator.AscensionSpeedMultiplier,
                    damage: (cfg != null ? cfg.ContactDamage : 50f) * dmgScale,
                    exp: cfg != null ? cfg.ExpValue : 200,
                    gold: cfg != null ? cfg.GoldValue : 800,
                    type: MonsterType.Boss2);
                BindBoss(boss, ensureView, laserManager, hazardManager);
            }
            else if (phaseCtrl.CurrentPhase == WavePhaseController.Phase.Boss3Spawned && !_spawnedBoss3)
            {
                _spawnedBoss3 = true;
                var cfg = monsterCfg?.Boss3;
                var boss = domainSpawner.SpawnBoss(
                    playerPos, "Arch-Lich Malakar",
                    hp: (cfg != null ? cfg.MaxHealth : 45000f) * hpScale,
                    speed: (cfg != null ? cfg.MoveSpeed : 2.8f) * MonsterScalingCalculator.AscensionSpeedMultiplier,
                    damage: (cfg != null ? cfg.ContactDamage : 80f) * dmgScale,
                    exp: cfg != null ? cfg.ExpValue : 800,
                    gold: cfg != null ? cfg.GoldValue : 3000,
                    type: MonsterType.Boss3);
                BindBoss(boss, ensureView, laserManager, hazardManager);
                lichPatternCtrl?.Initialize(boss, playerView, enemyProjManager, domainSpawner, ensureView);
            }
        }

        private void BindBoss(
            MonsterEntity boss,
            Action<MonsterEntity> ensureView,
            BossLaserBeamManagerView laserManager,
            BossHazardZoneManagerView hazardManager)
        {
            ensureView?.Invoke(boss);
            _activeBoss = boss;
            laserManager?.SetActiveBoss(boss);
            hazardManager?.SetActiveBoss(boss);
        }

        public void HandleBossDied(
            BossDiedEvent evt,
            bool allowAct1Progression,
            WavePhaseController phaseCtrl,
            SkillTreeManager skillTreeManager,
            UI.StageVictoryUiView victoryUiView,
            PlayerView playerView,
            ArchLichPatternController lichPatternCtrl,
            BossLaserBeamManagerView laserManager,
            BossHazardZoneManagerView hazardManager,
            Action clearAllViews,
            Action<Vector3> spawnDimensionPortal)
        {
            Utils.HitStopManager.Instance?.TriggerTieredHitStop(Utils.HitStopTier.Dramatic, 0.095f, 0.02f);
            Utils.HitStopManager.Instance?.TriggerFinisherSlowMo(0.22f, 0.52f, bypassCooldown: true);
            Cameras.CameraFollowView.Instance?.TriggerZoomPunch(0.55f, 0.45f);
            Cameras.CameraFollowView.Instance?.TriggerShake("boss_kill", 0.35f, 0.36f);
            if (playerView != null)
            {
                Vector2 kickDir = new Vector2(playerView.transform.position.x - evt.Position.X, playerView.transform.position.y - evt.Position.Y);
                Cameras.CameraFollowView.Instance?.TriggerDirectionalKick(kickDir, 0.22f);
            }

            if (!allowAct1Progression)
            {
                laserManager?.ClearBoss();
                hazardManager?.ClearBoss();
                _activeBoss = null;
                return;
            }

            string name = evt.BossName ?? "";
            bool isThirdBoss = name.IndexOf("Lich", StringComparison.OrdinalIgnoreCase) >= 0 || name == "Arch-Lich Malakar" || _spawnedBoss3;
            bool isSecondBoss = !isThirdBoss && (name.IndexOf("Dragon", StringComparison.OrdinalIgnoreCase) >= 0 || name == "Dragon Fiend" || (_spawnedBoss2 && !_spawnedBoss3));

            if (isThirdBoss)
            {
                phaseCtrl.OnBossDefeated(3);
                lichPatternCtrl?.Clear();
                clearAllViews?.Invoke();

                bool isThirdClearOrMore = skillTreeManager != null && skillTreeManager.ClearCount >= 2;
                if (isThirdClearOrMore)
                {
                    Vector3 spawnPos = playerView != null ? playerView.transform.position + new Vector3(2.5f, 0f, 0f) : Vector3.zero;
                    spawnDimensionPortal?.Invoke(spawnPos);
                }
                else
                {
                    victoryUiView?.ShowVictoryPopup();
                }
            }
            else if (isSecondBoss) phaseCtrl.OnBossDefeated(2);
            else phaseCtrl.OnBossDefeated(1);

            laserManager?.ClearBoss();
            hazardManager?.ClearBoss();
            _activeBoss = null;
        }
    }
}
