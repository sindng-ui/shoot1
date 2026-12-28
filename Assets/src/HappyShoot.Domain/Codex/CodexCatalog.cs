using System;
using System.Collections.Generic;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Skills;

namespace HappyShoot.Domain.Codex
{
    /// <summary>
    /// Immutable SSOT entry for an Evolution Recipe displayed in the Codex & Pause screen.
    /// Matches SkillRegistryHelper.RegisterAllEvolutions 1:1.
    /// </summary>
    public sealed class EvolutionCodexEntry
    {
        public string BaseSkillId { get; }
        public string BaseSkillNameKo { get; }
        public string RequiredPassiveId { get; }
        public string RequiredPassiveNameKo { get; }
        public string EvolvedSkillId { get; }
        public string EvolvedSkillNameKo { get; }
        public string ClassLabelKo { get; }
        public string ElementTagKo { get; }
        public string SummaryKo { get; }

        public EvolutionCodexEntry(
            string baseSkillId,
            string baseSkillNameKo,
            string requiredPassiveId,
            string requiredPassiveNameKo,
            string evolvedSkillId,
            string evolvedSkillNameKo,
            string classLabelKo,
            string elementTagKo,
            string summaryKo)
        {
            BaseSkillId = baseSkillId;
            BaseSkillNameKo = baseSkillNameKo;
            RequiredPassiveId = requiredPassiveId;
            RequiredPassiveNameKo = requiredPassiveNameKo;
            EvolvedSkillId = evolvedSkillId;
            EvolvedSkillNameKo = evolvedSkillNameKo;
            ClassLabelKo = classLabelKo;
            ElementTagKo = elementTagKo;
            SummaryKo = summaryKo;
        }
    }

    /// <summary>
    /// Immutable SSOT entry for a Monster Bestiary record (all 29 MonsterType species).
    /// </summary>
    public sealed class BestiaryEntry
    {
        public MonsterType MonsterType { get; }
        public string DisplayNameKo { get; }
        public string ActLabelKo { get; }
        public string TacticalRoleKo { get; }
        public string CounterplayTipKo { get; }
        public bool IsBoss { get; }
        public int Tier1Kills { get; }
        public int Tier2Kills { get; }
        public int Tier3Kills { get; }

        public BestiaryEntry(
            MonsterType monsterType,
            string displayNameKo,
            string actLabelKo,
            string tacticalRoleKo,
            string counterplayTipKo,
            bool isBoss)
        {
            MonsterType = monsterType;
            DisplayNameKo = displayNameKo;
            ActLabelKo = actLabelKo;
            TacticalRoleKo = tacticalRoleKo;
            CounterplayTipKo = counterplayTipKo;
            IsBoss = isBoss;
            Tier1Kills = isBoss ? 1 : 25;
            Tier2Kills = isBoss ? 3 : 100;
            Tier3Kills = isBoss ? 10 : 300;
        }

        public int EvaluateTier(int kills)
        {
            if (kills >= Tier3Kills) return 3;
            if (kills >= Tier2Kills) return 2;
            if (kills >= Tier1Kills) return 1;
            return 0;
        }
    }

    /// <summary>
    /// Pure C# Single Source of Truth catalog for all 11 Evolution Recipes and all 29 Monster Bestiary species.
    /// </summary>
    public static class CodexCatalog
    {
        public const int EvolutionRecipeCount = 11;
        public const int BestiarySpeciesCount = MonsterArchetypeCatalog.ArchetypeCount;

        private static readonly EvolutionCodexEntry[] _evolutions =
        {
            new EvolutionCodexEntry(SkillIds.Slash, "대검 베기", SkillIds.PassiveFang, "흡혈귀의 이빨", SkillIds.BloodEater, "블러드 이터", "전사", "화염", "광역 흡혈 참격 + 3타 화염 검기 기폭"),
            new EvolutionCodexEntry(SkillIds.Whirlwind, "휠윈드", SkillIds.PassiveFeather, "바람의 깃털", SkillIds.TempestWhirlwind, "템페스트 휠윈드", "전사", "전격", "고속 회전 검파 + 주변 감전 연쇄"),
            new EvolutionCodexEntry(SkillIds.GroundStomp, "지면 강타", SkillIds.PassiveArmor, "강철 갑옷", SkillIds.Earthshaker, "어스셰이커 파쇄", "전사", "화염/빙결", "지각 균열 + 보스 브레이크 특효(+60%)"),
            new EvolutionCodexEntry(SkillIds.Bow, "관통 화살", SkillIds.PassiveFeather, "바람의 깃털", SkillIds.StormBow, "폭풍의 활", "궁수", "전격", "다중 관통 화살 + 폭풍 감전 폭발"),
            new EvolutionCodexEntry(SkillIds.Glaive, "칼바람 글레이브", SkillIds.PassiveCrit, "치명타의 눈", SkillIds.PhantomGlaive, "팬텀 글레이브", "궁수", "빙결", "환영 부메랑 다중 타격 + 동료 캐치 쿨감"),
            new EvolutionCodexEntry(SkillIds.ArrowRain, "화살비", SkillIds.PassiveRing, "황금 반지", SkillIds.StellarRain, "스텔라 레인", "궁수", "화염", "성운 화살 폭격 + 광역 화상 장판"),
            new EvolutionCodexEntry(SkillIds.Fireball, "화염구", SkillIds.PassiveRune, "마나 룬", SkillIds.MeteorStrike, "인페르노 화염구", "마법사", "화염", "관통 초대형 화염구 + 대폭발 융해 기폭"),
            new EvolutionCodexEntry(SkillIds.ChainLightning, "연쇄 번개", SkillIds.PassiveOvercharge, "과전류의 핵", SkillIds.GigastormLightning, "기가스톰 체인", "마법사", "전격", "다중 전류 스트림 + 과부하 가드 파쇄"),
            new EvolutionCodexEntry(SkillIds.Blizzard, "블리자드", SkillIds.PassiveHeart, "생명의 펜던트", SkillIds.GlacialCataclysm, "글레이셜 카타클리즘", "마법사", "빙결", "중력 소용돌이 흡인 + 거대 빙하창 파쇄"),
            new EvolutionCodexEntry(SkillIds.FrostNova, "서리 폭발", SkillIds.PassiveHeart, "생명의 펜던트", SkillIds.BlizzardNova, "블리자드 노바", "마법사", "빙결", "360도 즉발 빙결 파동 + 8방향 얼음 파편"),
            new EvolutionCodexEntry(SkillIds.Orbital, "수호의 검", SkillIds.PassiveIgnition, "발화의 불꽃", SkillIds.SolarWheel, "태양륜의 수호검", "공용", "화염", "6검 고속 공전 + 화상 궤적 + 근접 방어")
        };

        private static readonly BestiaryEntry[] _bestiary = BuildBestiary();

        public static IReadOnlyList<EvolutionCodexEntry> Evolutions => _evolutions;
        public static IReadOnlyList<BestiaryEntry> Bestiary => _bestiary;

        public static BestiaryEntry GetBestiaryEntry(MonsterType type)
        {
            int idx = (int)type;
            if ((uint)idx < (uint)_bestiary.Length) return _bestiary[idx];
            return _bestiary[0];
        }

        private static BestiaryEntry[] BuildBestiary()
        {
            var entries = new BestiaryEntry[BestiarySpeciesCount];
            Set(entries, MonsterType.Slime, "슬라임", "Act 1", "물량(Swarmer)", "빠르게 몰아 피버 게이지를 충전하세요.", false);
            Set(entries, MonsterType.Bat, "동굴 박쥐", "Act 1", "물량(Swarmer)", "체력이 낮고 빠르니 범위기·서리 폭발로 제압하세요.", false);
            Set(entries, MonsterType.Skeleton, "해골 궁수", "Act 1", "원거리(Ranged)", "대시 탄막 소거 또는 거울 반사로 역공하세요.", false);
            Set(entries, MonsterType.Golem, "바위 골렘", "Act 1", "중장갑(Bruiser)", "체력이 높아 과부하/관통 스킬이 효과적입니다.", false);
            Set(entries, MonsterType.Boss, "고블린 킹", "Act 1 P1", "보스(Boss)", "점프 찍기 회피 후 폭탄/화약통으로 브레이크를 유도하세요.", true);
            Set(entries, MonsterType.FireImp, "화염 임프", "Act 1 P2", "돌격(Charger)", "전조 후 가속 돌진을 수직 무빙으로 피하세요.", false);
            Set(entries, MonsterType.ToxicSpider, "독거미", "Act 1 P2", "지대장악(Denier)", "이동 경로의 독 웅덩이를 밟지 않도록 우회하세요.", false);
            Set(entries, MonsterType.DarkKnight, "암흑 기사", "Act 1 P2", "원거리(Ranged)", "붉은 검기 파동을 대시로 소거하며 접근하세요.", false);
            Set(entries, MonsterType.Wraith, "망령", "Act 1 P3", "돌격(Charger)", "빠른 지그재그 추격에 빙결/감속이 특효입니다.", false);
            Set(entries, MonsterType.Necromancer, "강령술사", "Act 1 P3", "소환(Summoner)", "소환 마법진이 끝나기 전 최우선 암살하세요.", false);
            Set(entries, MonsterType.Abomination, "흉물 거수", "Act 1 P3", "중장갑(Bruiser)", "둔중하지만 치명적이므로 융해 취약 후 폭딜하세요.", false);
            Set(entries, MonsterType.Reaper, "사신", "Act 1 P3", "돌격(Charger)", "0.45초 낫 전조를 포이즈 파괴로 끊으면 피버 보너스!", false);
            Set(entries, MonsterType.Boss3, "아크리치 말라카르", "Act 1 최종", "보스(Boss)", "Phase B 사령 의식진을 파괴하면 즉시 브레이크!", true);
            Set(entries, MonsterType.Boss2, "드래곤 핀드", "Act 1 P2", "보스(Boss)", "활강 돌진 전조에 빙결/과부하를 적중해 추락시키세요.", true);
            Set(entries, MonsterType.BatteringRamGolem, "공성 파성 골렘", "Act 2", "공성(Siege)", "아케인 코어를 직격하므로 전위에서 최우선 저지하세요.", false);
            Set(entries, MonsterType.BomberGoblin, "자폭 고블린", "Act 2", "공성(Siege)", "코어 도달 전 원거리에서 선제 폭파시키세요.", false);
            Set(entries, MonsterType.IroncladPhalanx, "철갑 방패병", "Act 2", "중장갑(Bruiser)", "정면 85% 방어를 과부하 가드파쇄 또는 측면 공격으로 돌파!", false);
            Set(entries, MonsterType.BoneMortar, "해골 박격포", "Act 2", "원거리(Ranged)", "장거리 곡사 포격을 피하며 빠르게 후방 제압하세요.", false);
            Set(entries, MonsterType.BossDreadJuggernaut, "드레드 저거넛", "Act 2 1단", "보스(Boss)", "코어 저격 레이저를 몸으로 막아 브레이크를 노리세요.", true);
            Set(entries, MonsterType.BossBerserkBalthazar, "철혈 군주 발타자르", "Act 2 2단", "보스(Boss)", "도약 지진 직후 경직 구간에 태그-인 폭딜을 퍼부으세요.", true);
            Set(entries, MonsterType.PursuitGargoyle, "추격 가고일", "Act 2 탈출", "돌격(Charger)", "마차 후방을 노리는 비행 개체를 우선 요격하세요.", false);
            Set(entries, MonsterType.MagmaSlime, "마그마 슬라임", "Act 3", "물량(Swarmer)", "사망 시 잔류하는 소형 용암 불씨를 주의하세요.", false);
            Set(entries, MonsterType.ObsidianGolem, "흑요석 골렘", "Act 3", "중장갑(Bruiser)", "사망 시 4방향 파편 탄막이 퍼지니 대각선으로 피하세요.", false);
            Set(entries, MonsterType.CinderWyvern, "잿빛 와이번", "Act 3", "원거리(Ranged)", "부채꼴 3발 화염탄을 거울 반사로 역공하면 쾌감!", false);
            Set(entries, MonsterType.BossIgnisLord, "화산 군주 이그니스", "Act 3 최종", "보스(Boss)", "냉각 수정으로 용암을 무효화하고 융해/과부하로 브레이크!", true);
            Set(entries, MonsterType.VoidStalker, "공허 추적자", "Act 4", "돌격(Charger)", "5초마다 점멸하므로 예고 위치를 읽고 반격하세요.", false);
            Set(entries, MonsterType.RiftWeaver, "균열 방직자", "Act 4", "원거리(Ranged)", "3연발 공허탄 후 회피 점멸하니 연쇄 번개로 추적하세요.", false);
            Set(entries, MonsterType.AbyssalKnight, "심연의 기사", "Act 4", "중장갑(Bruiser)", "정면 가드를 과부하로 깨뜨린 뒤 집중 화력 투사!", false);
            Set(entries, MonsterType.BossOblivionEmperor, "공허 황제 오블리비온", "Act 4 진보스", "보스(Boss)", "공허 균열 파괴 → 태그-인 초기화 → 3연속 강림 브레이크!", true);
            return entries;
        }

        private static void Set(
            BestiaryEntry[] arr,
            MonsterType type,
            string nameKo,
            string actKo,
            string roleKo,
            string tipKo,
            bool isBoss)
        {
            arr[(int)type] = new BestiaryEntry(type, nameKo, actKo, roleKo, tipKo, isBoss);
        }
    }
}
