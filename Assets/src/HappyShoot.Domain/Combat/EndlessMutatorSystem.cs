using System;
using HappyShoot.Domain.Common;
using HappyShoot.Domain.Entities;

namespace HappyShoot.Domain.Combat
{
    public enum EndlessMutatorId
    {
        GlassCannon = 0,
        SwarmProtocol = 1,
        VolatileCorpses = 2,
        ArcaneSurge = 3,
        TitanBounty = 4,
        HyperTempo = 5,
        ElementalChaos = 6,
        RelicOverload = 7
    }

    public readonly struct EndlessMutatorDefinition
    {
        public readonly EndlessMutatorId Id;
        public readonly string TitleKo;
        public readonly string ChallengeKo;
        public readonly string RewardKo;
        public readonly float EnemyHpMult;
        public readonly float EnemyDamageMult;
        public readonly float EnemySpawnRateMult;
        public readonly float EnemySpeedMult;
        public readonly float PlayerApBonus;
        public readonly float PlayerCritBonus;
        public readonly float PlayerCdrBonus;
        public readonly float PlayerMoveBonus;
        public readonly int PlayerExtraProjectiles;
        public readonly float RewardBonusMult;
        public readonly int BossBonusGems;

        public EndlessMutatorDefinition(
            EndlessMutatorId id,
            string titleKo,
            string challengeKo,
            string rewardKo,
            float enemyHpMult = 1.0f,
            float enemyDamageMult = 1.0f,
            float enemySpawnRateMult = 1.0f,
            float enemySpeedMult = 1.0f,
            float playerApBonus = 0f,
            float playerCritBonus = 0f,
            float playerCdrBonus = 0f,
            float playerMoveBonus = 0f,
            int playerExtraProjectiles = 0,
            float rewardBonusMult = 1.0f,
            int bossBonusGems = 0)
        {
            Id = id;
            TitleKo = titleKo;
            ChallengeKo = challengeKo;
            RewardKo = rewardKo;
            EnemyHpMult = enemyHpMult;
            EnemyDamageMult = enemyDamageMult;
            EnemySpawnRateMult = enemySpawnRateMult;
            EnemySpeedMult = enemySpeedMult;
            PlayerApBonus = playerApBonus;
            PlayerCritBonus = playerCritBonus;
            PlayerCdrBonus = playerCdrBonus;
            PlayerMoveBonus = playerMoveBonus;
            PlayerExtraProjectiles = playerExtraProjectiles;
            RewardBonusMult = rewardBonusMult;
            BossBonusGems = bossBonusGems;
        }
    }

    public struct EndlessMutatorModifiers
    {
        public float EnemyHpMult;
        public float EnemyDamageMult;
        public float EnemySpawnRateMult;
        public float EnemySpeedMult;
        public float PlayerApBonus;
        public float PlayerCritBonus;
        public float PlayerCdrBonus;
        public float PlayerMoveBonus;
        public int PlayerExtraProjectiles;
        public float RewardBonusMult;
        public int BossBonusGems;

        public static EndlessMutatorModifiers Identity => new EndlessMutatorModifiers
        {
            EnemyHpMult = 1.0f,
            EnemyDamageMult = 1.0f,
            EnemySpawnRateMult = 1.0f,
            EnemySpeedMult = 1.0f,
            RewardBonusMult = 1.0f
        };
    }

    /// <summary>
    /// Zero-GC Pure C# 5-Wave Endless Mode Risk-Reward Mutator Draft system (8 curated mutators).
    /// </summary>
    public sealed class EndlessMutatorSystem
    {
        public const int MutatorCount = 8;
        public const int DraftChoiceCount = 3;

        private static readonly EndlessMutatorDefinition[] Catalog =
        {
            new EndlessMutatorDefinition(EndlessMutatorId.GlassCannon, "유리 대포", "적 피해 +35%", "영웅 공격력 +30% · 보상 +25%", enemyDamageMult: 1.35f, playerApBonus: 0.30f, rewardBonusMult: 1.25f),
            new EndlessMutatorDefinition(EndlessMutatorId.SwarmProtocol, "군단 침공", "적 스폰 +35%", "보상 +40% · 이속 +10%", enemySpawnRateMult: 1.35f, playerMoveBonus: 0.10f, rewardBonusMult: 1.40f),
            new EndlessMutatorDefinition(EndlessMutatorId.VolatileCorpses, "불안정 핵", "적 피해 +20%", "적 체력 -15% · 치명타 +10%", enemyHpMult: 0.85f, enemyDamageMult: 1.20f, playerCritBonus: 0.10f),
            new EndlessMutatorDefinition(EndlessMutatorId.ArcaneSurge, "비전 폭주", "적 이속 +15%", "쿨다운 감소 +18% · 투사체 +1", enemySpeedMult: 1.15f, playerCdrBonus: 0.18f, playerExtraProjectiles: 1),
            new EndlessMutatorDefinition(EndlessMutatorId.TitanBounty, "거신 현상금", "적 체력 +30%", "보스 보석 +2 · 보상 +50%", enemyHpMult: 1.30f, rewardBonusMult: 1.50f, bossBonusGems: 2),
            new EndlessMutatorDefinition(EndlessMutatorId.HyperTempo, "초가속 전장", "적 이속 +20%", "영웅 이속 +18% · 쿨감 +12%", enemySpeedMult: 1.20f, playerCdrBonus: 0.12f, playerMoveBonus: 0.18f),
            new EndlessMutatorDefinition(EndlessMutatorId.ElementalChaos, "원소 대혼돈", "적 스폰 +20%", "공격력 +22% · 치명타 +8%", enemySpawnRateMult: 1.20f, playerApBonus: 0.22f, playerCritBonus: 0.08f),
            new EndlessMutatorDefinition(EndlessMutatorId.RelicOverload, "성물 과부하", "적 체력 +25%", "공격력 +25% · 보스 보석 +1", enemyHpMult: 1.25f, playerApBonus: 0.25f, bossBonusGems: 1)
        };

        private readonly int[] _stackCounts = new int[MutatorCount];
        private readonly EndlessMutatorId[] _candidatePool = new EndlessMutatorId[MutatorCount];
        private EndlessMutatorModifiers _modifiers = EndlessMutatorModifiers.Identity;

        public int TotalSelectedCount { get; private set; }
        public ref readonly EndlessMutatorModifiers Modifiers => ref _modifiers;

        public static ref readonly EndlessMutatorDefinition GetDefinition(EndlessMutatorId id)
        {
            int idx = (int)id;
            if ((uint)idx >= MutatorCount) return ref Catalog[0];
            return ref Catalog[idx];
        }

        public int GetStackCount(EndlessMutatorId id)
        {
            int idx = (int)id;
            return (uint)idx < MutatorCount ? _stackCounts[idx] : 0;
        }

        public void Reset()
        {
            for (int i = 0; i < MutatorCount; i++) _stackCounts[i] = 0;
            TotalSelectedCount = 0;
            _modifiers = EndlessMutatorModifiers.Identity;
        }

        public int RollDraftChoices(IRandomSource random, EndlessMutatorId[] outBuffer)
        {
            if (outBuffer == null || outBuffer.Length < DraftChoiceCount) return 0;

            int poolCount = 0;
            for (int i = 0; i < MutatorCount; i++)
            {
                if (_stackCounts[i] == 0) _candidatePool[poolCount++] = (EndlessMutatorId)i;
            }
            if (poolCount < DraftChoiceCount)
            {
                poolCount = 0;
                for (int i = 0; i < MutatorCount; i++) _candidatePool[poolCount++] = (EndlessMutatorId)i;
            }

            // Fisher-Yates partial shuffle for 3 distinct choices (0-GC)
            for (int i = 0; i < DraftChoiceCount; i++)
            {
                int swapIdx = random != null ? i + random.NextInt(poolCount - i) : i;
                var tmp = _candidatePool[i];
                _candidatePool[i] = _candidatePool[swapIdx];
                _candidatePool[swapIdx] = tmp;
                outBuffer[i] = _candidatePool[i];
            }
            return DraftChoiceCount;
        }

        public bool TrySelectMutator(EndlessMutatorId id)
        {
            int idx = (int)id;
            if ((uint)idx >= MutatorCount) return false;
            _stackCounts[idx]++;
            TotalSelectedCount++;
            RebuildModifiers();
            return true;
        }

        public void ApplyToPlayer(PlayerEntity player)
        {
            if (player == null) return;
            player.ApplyEndlessMutatorBonuses(
                _modifiers.PlayerApBonus,
                _modifiers.PlayerCritBonus,
                _modifiers.PlayerCdrBonus,
                _modifiers.PlayerMoveBonus,
                _modifiers.PlayerExtraProjectiles);
        }

        private void RebuildModifiers()
        {
            var m = EndlessMutatorModifiers.Identity;
            for (int i = 0; i < MutatorCount; i++)
            {
                int stacks = _stackCounts[i];
                if (stacks <= 0) continue;
                ref readonly var def = ref Catalog[i];
                for (int s = 0; s < stacks; s++)
                {
                    m.EnemyHpMult *= def.EnemyHpMult;
                    m.EnemyDamageMult *= def.EnemyDamageMult;
                    m.EnemySpawnRateMult *= def.EnemySpawnRateMult;
                    m.EnemySpeedMult *= def.EnemySpeedMult;
                    m.PlayerApBonus += def.PlayerApBonus;
                    m.PlayerCritBonus += def.PlayerCritBonus;
                    m.PlayerCdrBonus += def.PlayerCdrBonus;
                    m.PlayerMoveBonus += def.PlayerMoveBonus;
                    m.PlayerExtraProjectiles += def.PlayerExtraProjectiles;
                    m.RewardBonusMult *= def.RewardBonusMult;
                    m.BossBonusGems += def.BossBonusGems;
                }
            }
            _modifiers = m;
        }
    }
}
