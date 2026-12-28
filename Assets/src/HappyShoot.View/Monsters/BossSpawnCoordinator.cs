using System;
using UnityEngine;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.Leveling;
using HappyShoot.Domain.Progression;
using HappyShoot.Domain.Spatial;
using HappyShoot.Domain.Waves;
using HappyShoot.View.Config;
using HappyShoot.View.Player;
using HappyShoot.View.Projectiles;

namespace HappyShoot.View.Monsters
{
    /// <summary>
    /// Coordinates Act 1 Boss 1/2/3 spawning, defeat progression, dramatic kill juice,
    /// unified BossPatternDispatcher binding, and 3rd-clear Dimension Portal handoff.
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
            Act1WaveDirector waveDirector,
            MonsterSpawner domainSpawner,
            LevelSystem levelSystem,
            PlayerView playerView,
            EnemyProjectileManagerView enemyProjManager,
            BossPatternDispatcher bossDispatcher,
            EventBus eventBus,
            Action<MonsterEntity> ensureView,
            Action onBoss3FailsafeDefeated = null)
        {
            if (_spawnedBoss1 && !waveDirector.Boss1Defeated && (_activeBoss == null || _activeBoss.IsDead || !_activeBoss.IsActive))
                waveDirector.OnBossDefeated(1);

            if (_spawnedBoss2 && !waveDirector.Boss2Defeated && (_activeBoss == null || _activeBoss.IsDead || !_activeBoss.IsActive))
                waveDirector.OnBossDefeated(2);

            if (_spawnedBoss3 && !waveDirector.Boss3Defeated && (_activeBoss == null || _activeBoss.IsDead || !_activeBoss.IsActive))
            {
                waveDirector.OnBossDefeated(3);
                _activeBoss = null;
                onBoss3FailsafeDefeated?.Invoke();
                return;
            }

            var monsterCfg = SkillConfigRepository.Instance.GetConfig()?.Monsters;
            float hpScale = MonsterScalingCalculator.GetExpGrowthHpScale(levelSystem, elapsedTime);
            float dmgScale = MonsterScalingCalculator.AscensionDamageMultiplier;

            if (elapsedTime >= Act1WaveDirector.Boss1SpawnTime && !_spawnedBoss1)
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
                BindBoss(boss, playerView, enemyProjManager, domainSpawner, bossDispatcher, eventBus, ensureView);
            }
            else if (waveDirector.CurrentPhase == Act1WavePhase.Boss2Spawned && !_spawnedBoss2)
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
                BindBoss(boss, playerView, enemyProjManager, domainSpawner, bossDispatcher, eventBus, ensureView);
            }
            else if (waveDirector.CurrentPhase == Act1WavePhase.Boss3Spawned && !_spawnedBoss3)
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
                BindBoss(boss, playerView, enemyProjManager, domainSpawner, bossDispatcher, eventBus, ensureView);
            }
        }

        private void BindBoss(
            MonsterEntity boss,
            PlayerView playerView,
            EnemyProjectileManagerView enemyProjManager,
            MonsterSpawner domainSpawner,
            BossPatternDispatcher bossDispatcher,
            EventBus eventBus,
            Action<MonsterEntity> ensureView)
        {
            ensureView?.Invoke(boss);
            _activeBoss = boss;
            var bindCtx = new BossPatternBindContext(
                boss, playerView, enemyProjManager, domainSpawner, null, eventBus, ensureView);
            bossDispatcher?.TryBind(in bindCtx);
        }

        public void HandleBossDied(
            BossDiedEvent evt,
            bool allowAct1Progression,
            Act1WaveDirector waveDirector,
            SkillTreeManager skillTreeManager,
            UI.StageVictoryUiView victoryUiView,
            PlayerView playerView,
            BossPatternDispatcher bossDispatcher,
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
                _activeBoss = null;
                return;
            }

            string name = evt.BossName ?? "";
            bool isThirdBoss = name.IndexOf("Lich", StringComparison.OrdinalIgnoreCase) >= 0 || name == "Arch-Lich Malakar" || _spawnedBoss3;
            bool isSecondBoss = !isThirdBoss && (name.IndexOf("Dragon", StringComparison.OrdinalIgnoreCase) >= 0 || name == "Dragon Fiend" || (_spawnedBoss2 && !_spawnedBoss3));

            if (isThirdBoss)
            {
                waveDirector.OnBossDefeated(3);
                bossDispatcher?.ClearAll();
                clearAllViews?.Invoke();

                bool isSideScrollBridgeUnlocked = skillTreeManager != null && skillTreeManager.ClearCount >= 1;
                if (isSideScrollBridgeUnlocked)
                {
                    Vector3 spawnPos = playerView != null ? playerView.transform.position + new Vector3(3.0f, 0f, 0f) : Vector3.zero;
                    spawnDimensionPortal?.Invoke(spawnPos);
                }
                else
                {
                    victoryUiView?.ShowVictoryPopup();
                }
            }
            else if (isSecondBoss) waveDirector.OnBossDefeated(2);
            else waveDirector.OnBossDefeated(1);

            bossDispatcher?.ClearAll();
            _activeBoss = null;
        }
    }
}
