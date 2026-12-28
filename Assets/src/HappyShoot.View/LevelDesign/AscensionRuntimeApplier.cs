using UnityEngine;
using HappyShoot.Domain.Combat;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.Gems;
using HappyShoot.Domain.LevelDesign;
using HappyShoot.Domain.Spatial;
using HappyShoot.Domain.World;
using HappyShoot.View.Monsters;
using HappyShoot.View.Projectiles;

namespace HappyShoot.View.LevelDesign
{
    /// <summary>
    /// SRP helper extracted from BattleEventManagerView (keeping it strictly <= 500 lines)
    /// that applies all 10 cumulative Ascension mutators (T1..T10) at run start, boss Phase B, and Hub reset.
    /// </summary>
    internal sealed class AscensionRuntimeApplier
    {
        private bool _pendingOpeningEscortElite;
        private float _openingEscortTimer;

        public void ApplyForNewRun(
            in AscensionContract contract,
            WavePacingDirector pacing,
            BattleEventDirector events,
            FieldObjectManager fieldObjects,
            MonsterSpawnerView spawnerView,
            EnemyProjectileManagerView enemyProj,
            GemManager gemManager,
            PlayerEntity leader,
            RelicManager relics,
            FeverGaugeSystem fever,
            EventBus bus)
        {
            var rules = contract.Mutators;
            MonsterScalingCalculator.ApplyAscensionContract(contract);

            pacing?.Reset();
            pacing?.ApplyAscensionMutators(in rules);

            events?.Reset();
            events?.ApplyAscensionMutators(in rules);

            WavePressureBalancer.GlobalBonusRangedCap = rules.BonusRangedMobCap;

            if (fieldObjects != null)
            {
                fieldObjects.SpawnIntervalMultiplier = rules.FieldObjectIntervalMultiplier;
            }

            if (leader != null)
            {
                leader.SetHealingEfficiencyMultiplier(rules.HealingEfficiencyMultiplier);
            }

            if (spawnerView != null)
            {
                spawnerView.DomainSpawner.ActiveBossPhasePolicy = contract.Tier >= 6
                    ? new AscensionBossPhasePolicy(rules)
                    : null;
            }

            if (rules.GrantLegendaryRelicAtStart && relics != null)
            {
                if (relics.TryEquipLegendaryRelic(leader, fever))
                {
                    bus?.Publish(new BattleBannerEvent(
                        "재앙 10단계 특전 — 종말 군주의 축복!",
                        "전설 고대 성물 1종이 출격과 동시에 장착되었습니다!",
                        "star", 3.0f, colorTheme: 4));
                }
            }

            if (gemManager != null)
            {
                float relicGem = relics != null ? relics.GetRelicGemDropBonus() : 0f;
                gemManager.BonusGemDropChance = contract.GemDropBonusChance + relicGem;
                gemManager.BonusExpMultiplier = 1.0f;
            }

            if (enemyProj != null)
            {
                enemyProj.ProjectileSpeedMultiplier = contract.EnemyProjectileSpeedMult;
                enemyProj.EnemyTimeScale = 1.0f;
            }

            _pendingOpeningEscortElite = rules.SpawnOpeningEscortElite;
            _openingEscortTimer = 6.0f;
        }

        public void TickOpeningEscort(float dt, PlayerEntity leader, MonsterSpawnerView spawnerView)
        {
            if (!_pendingOpeningEscortElite || leader == null || spawnerView == null) return;
            _openingEscortTimer -= dt;
            if (_openingEscortTimer > 0f) return;

            _pendingOpeningEscortElite = false;
            Vector2D pos = leader.Position + new Vector2D(10.5f, 3.5f);
            spawnerView.SpawnAffixElite(pos, EliteAffixType.Barrage);
        }

        public void HandleBossPhaseTransition(
            BossPhaseTransitionedEvent evt,
            in AscensionContract contract,
            MonsterSpawnerView spawnerView,
            EventBus bus)
        {
            if (!contract.Mutators.BossPhaseBSpawnsEscortElite || evt.NewPhase != BossCombatPhase.PhaseB || spawnerView == null)
                return;

            Vector2D escortPos = evt.Position + new Vector2D(4.2f, 2.6f);
            spawnerView.SpawnAffixElite(escortPos, EliteAffixType.Aegis);
            bus?.Publish(new BattleBannerEvent(
                "재앙 9단계 — 파멸의 전조!",
                "보스의 부름에 보호막 호위 정예가 전장에 난입했습니다!",
                "boss", 2.4f, colorTheme: 3));
        }

        public void ResetGlobalState(MonsterSpawnerView spawnerView, FieldObjectManager fieldObjects)
        {
            _pendingOpeningEscortElite = false;
            _openingEscortTimer = 0f;
            WavePressureBalancer.GlobalBonusRangedCap = 0;
            MonsterScalingCalculator.ResetModifiers();
            if (spawnerView != null) spawnerView.DomainSpawner.ActiveBossPhasePolicy = null;
            if (fieldObjects != null) fieldObjects.SpawnIntervalMultiplier = 1.0f;
        }
    }
}
