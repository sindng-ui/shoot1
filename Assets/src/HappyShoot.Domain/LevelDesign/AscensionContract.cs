using System;

namespace HappyShoot.Domain.LevelDesign
{
    /// <summary>
    /// Pure C# Ascension (Calamity Contract) Tier 0..10 difficulty & reward scaling ruleset,
    /// plus staged MetaShop upgrade cap progression to prevent early-game meta inflation.
    /// </summary>
    public readonly struct AscensionContract
    {
        public const int MaxTier = 10;

        public readonly int Tier;
        public readonly float MonsterHpMult;
        public readonly float MonsterDamageMult;
        public readonly float MonsterSpeedMult;
        public readonly float EliteAffixRateMult;
        public readonly float EnemyProjectileSpeedMult;
        public readonly float GoldRewardMult;
        public readonly float GemDropBonusChance;

        public AscensionContract(
            int tier,
            float monsterHpMult,
            float monsterDamageMult,
            float monsterSpeedMult,
            float eliteAffixRateMult,
            float enemyProjectileSpeedMult,
            float goldRewardMult,
            float gemDropBonusChance)
        {
            Tier = tier;
            MonsterHpMult = monsterHpMult;
            MonsterDamageMult = monsterDamageMult;
            MonsterSpeedMult = monsterSpeedMult;
            EliteAffixRateMult = eliteAffixRateMult;
            EnemyProjectileSpeedMult = enemyProjectileSpeedMult;
            GoldRewardMult = goldRewardMult;
            GemDropBonusChance = gemDropBonusChance;
        }

        public static AscensionContract ForTier(int tier)
        {
            int t = Math.Clamp(tier, 0, MaxTier);
            if (t == 0)
            {
                return new AscensionContract(0, 1.0f, 1.0f, 1.0f, 1.0f, 1.0f, 1.0f, 0f);
            }

            float hp = 1.0f + (t * 0.25f) + (t * t * 0.025f);
            float dmg = 1.0f + (t * 0.14f);
            float spd = 1.0f + Math.Min(0.30f, t * 0.03f);
            float eliteRate = t >= 2 ? 1.0f + (t - 1) * 0.18f : 1.0f;
            float projSpd = t >= 3 ? 1.0f + (t - 2) * 0.06f : 1.0f;
            float goldMult = 1.0f + (t * 0.30f);
            float gemBonus = t * 0.005f;

            return new AscensionContract(t, hp, dmg, spd, eliteRate, projSpd, goldMult, gemBonus);
        }

        public static string GetTierTitle(int tier)
        {
            int t = Math.Clamp(tier, 0, MaxTier);
            switch (t)
            {
                case 0: return "재앙 0단계 — 표준 원정";
                case 1: return "재앙 1단계 — 짙어지는 그림자";
                case 2: return "재앙 2단계 — 정예의 행진";
                case 3: return "재앙 3단계 — 탄막 폭풍";
                case 4: return "재앙 4단계 — 광란의 무리";
                case 5: return "재앙 5단계 — 혈월의 서약";
                case 6: return "재앙 6단계 — 심연의 가호";
                case 7: return "재앙 7단계 — 불사의 군단";
                case 8: return "재앙 8단계 — 공허의 압박";
                case 9: return "재앙 9단계 — 파멸의 전조";
                default: return "재앙 10단계 — 종말의 심연";
            }
        }

        public static string GetTierSummary(int tier)
        {
            var c = ForTier(tier);
            if (c.Tier == 0)
            {
                return "표준 밸런스 · 보상 x1.0";
            }

            int hpPct = (int)Math.Round((c.MonsterHpMult - 1f) * 100f);
            int dmgPct = (int)Math.Round((c.MonsterDamageMult - 1f) * 100f);
            int goldPct = (int)Math.Round((c.GoldRewardMult - 1f) * 100f);
            string extra = c.Tier >= 3 ? " · 탄막 가속" : (c.Tier >= 2 ? " · 엘리트 증가" : string.Empty);
            return $"적 HP +{hpPct}% · 공격 +{dmgPct}%{extra} | 골드 +{goldPct}%";
        }

        /// <summary>
        /// Computes the progressive MetaShop upgrade cap based on campaign & Ascension progress.
        /// Prevents early Act 1 from being trivialized by fully maxed permanent upgrades.
        /// </summary>
        public static int GetMetaUpgradeCap(
            string upgradeId,
            int baseMaxLevel,
            int highestClearedAct,
            int highestAscensionCleared)
        {
            if (baseMaxLevel <= 1) return baseMaxLevel;

            float ratio;
            if (highestAscensionCleared >= 2 || highestClearedAct >= 3)
            {
                ratio = 1.0f;
            }
            else if (highestClearedAct >= 2 || highestAscensionCleared >= 1)
            {
                ratio = 0.80f;
            }
            else if (highestClearedAct >= 1)
            {
                ratio = 0.65f;
            }
            else
            {
                ratio = 0.40f;
            }

            int cap = (int)Math.Ceiling(baseMaxLevel * ratio);
            return Math.Clamp(cap, 1, baseMaxLevel);
        }
    }
}
