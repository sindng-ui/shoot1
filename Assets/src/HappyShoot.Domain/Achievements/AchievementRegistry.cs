using System.Collections.Generic;

namespace HappyShoot.Domain.Achievements
{
    /// <summary>
    /// Canonical registry of all 15 Phase 5 campaign, combat, synergy, and endless milestones.
    /// </summary>
    public static class AchievementRegistry
    {
        private static readonly AchievementDefinition[] _all =
        {
            new AchievementDefinition(
                "first_blood", "첫 출격의 증표", "몬스터 누적 100마리 처치", "skull",
                AchievementCategory.Combat, targetValue: 100, rewardGold: 200),
            new AchievementDefinition(
                "slayer_1000", "군단 분쇄자", "몬스터 누적 1,000마리 처치", "sword",
                AchievementCategory.Combat, targetValue: 1000, rewardGold: 500, rewardRuby: 2),
            new AchievementDefinition(
                "slayer_5000", "불멸의 사신", "몬스터 누적 5,000마리 처치", "skull",
                AchievementCategory.Combat, targetValue: 5000, rewardGold: 1200, rewardRuby: 3, rewardEmerald: 3, rewardAmethyst: 3),

            new AchievementDefinition(
                "reaction_novice", "원소 연금술사", "한 판에서 원소 반응 10회 발동", "fire",
                AchievementCategory.Synergy, targetValue: 10, rewardGold: 300, rewardEmerald: 2),
            new AchievementDefinition(
                "reaction_master", "대융합의 지배자", "누적 원소 반응 100회 발동", "lightning",
                AchievementCategory.Synergy, targetValue: 100, rewardGold: 800, rewardRuby: 3, rewardEmerald: 3, rewardAmethyst: 3),
            new AchievementDefinition(
                "tag_master", "원정대 지휘관", "한 판에서 리더 스위칭 15회 수행", "party",
                AchievementCategory.Synergy, targetValue: 15, rewardGold: 350, rewardAmethyst: 2),
            new AchievementDefinition(
                "evolution_awakened", "궁극의 진화", "스킬 진화 1회 달성", "star",
                AchievementCategory.Synergy, targetValue: 1, rewardGold: 300, rewardRuby: 2),
            new AchievementDefinition(
                "field_tactician", "전장의 전략가", "필드 인터랙션 오브젝트 누적 20회 활용", "explosion",
                AchievementCategory.Synergy, targetValue: 20, rewardGold: 400, rewardEmerald: 2),

            new AchievementDefinition(
                "act1_conqueror", "Act 1 정복자", "Act 1 최종 보스 격파", "crown",
                AchievementCategory.Campaign, targetValue: 1, rewardGold: 500, rewardRuby: 2, rewardEmerald: 2, rewardAmethyst: 2),
            new AchievementDefinition(
                "act2_defender", "Act 2 요새 수호자", "Act 2 요새 수호 & 마차 탈출 성공", "bastion",
                AchievementCategory.Campaign, targetValue: 1, rewardGold: 800, rewardRuby: 3, rewardEmerald: 3, rewardAmethyst: 3),
            new AchievementDefinition(
                "act3_volcano", "Act 3 화산의 패자", "Act 3 화산 군주 이그니스 격파", "fire",
                AchievementCategory.Campaign, targetValue: 1, rewardGold: 1200, rewardRuby: 5),
            new AchievementDefinition(
                "act4_void", "Act 4 공허의 종결자", "Act 4 공허 황제 오블리비온 격파", "portal",
                AchievementCategory.Campaign, targetValue: 1, rewardGold: 2000, rewardRuby: 6, rewardEmerald: 6, rewardAmethyst: 6),

            new AchievementDefinition(
                "endless_5min", "무한의 생존자", "무한 모드 5분(300초) 돌파", "timer",
                AchievementCategory.Endless, targetValue: 300, rewardGold: 600, rewardAmethyst: 3),
            new AchievementDefinition(
                "endless_10min", "영원의 도전자", "무한 모드 10분(600초) 돌파", "trophy",
                AchievementCategory.Endless, targetValue: 600, rewardGold: 1500, rewardRuby: 5, rewardEmerald: 5, rewardAmethyst: 5),
            new AchievementDefinition(
                "dps_legend", "전설의 화력", "한 판 누적 피해량 500,000 달성", "crit",
                AchievementCategory.Combat, targetValue: 500000, rewardGold: 1000, rewardRuby: 4, rewardEmerald: 4, rewardAmethyst: 4)
        };

        public static IReadOnlyList<AchievementDefinition> All => _all;

        public static AchievementDefinition FindById(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            for (int i = 0; i < _all.Length; i++)
            {
                if (_all[i].Id == id) return _all[i];
            }
            return null;
        }
    }
}
