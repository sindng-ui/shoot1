using System;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Events;

namespace HappyShoot.Domain.Stats
{
    public readonly struct SkillDamageSummary
    {
        public readonly string SkillId;
        public readonly string DisplayName;
        public readonly CharacterClassType SourceClass;
        public readonly float TotalDamage;
        public readonly float Dps;
        public readonly float SharePercent;
        public readonly int HitCount;
        public readonly int CritCount;

        public SkillDamageSummary(
            string skillId, string displayName, CharacterClassType sourceClass,
            float totalDamage, float dps, float sharePercent, int hitCount, int critCount)
        {
            SkillId = skillId;
            DisplayName = displayName;
            SourceClass = sourceClass;
            TotalDamage = totalDamage;
            Dps = dps;
            SharePercent = sharePercent;
            HitCount = hitCount;
            CritCount = critCount;
        }
    }

    public readonly struct HeroContributionSummary
    {
        public readonly CharacterClassType HeroClass;
        public readonly float TotalDamage;
        public readonly float SharePercent;

        public HeroContributionSummary(CharacterClassType heroClass, float totalDamage, float sharePercent)
        {
            HeroClass = heroClass;
            TotalDamage = totalDamage;
            SharePercent = sharePercent;
        }
    }

    public sealed class DamageMeterReport
    {
        public float TotalDamage { get; set; }
        public float OverallDps { get; set; }
        public float MaxSingleHit { get; set; }
        public string MaxSingleHitSkillName { get; set; } = "-";
        public int TotalHits { get; set; }
        public int TotalCrits { get; set; }
        public int MeltCount { get; set; }
        public int OverloadCount { get; set; }
        public int SuperconductCount { get; set; }
        public int ResonanceCount { get; set; }
        public float TotalReactionDamage { get; set; }
        public int FieldObjectsActivated { get; set; }
        public int LeaderSwitchCount { get; set; }
        public CharacterClassType MvpHeroClass { get; set; } = CharacterClassType.Wizard;
        public string PlayStyleTitle { get; set; } = "원정대의 선봉장";
        public SkillDamageSummary[] TopSkills { get; set; } = Array.Empty<SkillDamageSummary>();
        public HeroContributionSummary[] HeroContributions { get; set; } = Array.Empty<HeroContributionSummary>();
    }

    /// <summary>
    /// Zero-GC per-run combat analytics tracker for skills, heroes, elemental reactions, and MVP titles.
    /// Uses a fixed preallocated slot array with zero allocations during combat hot paths.
    /// </summary>
    public sealed class DamageMeterTracker
    {
        public static DamageMeterTracker ActiveTracker { get; set; }

        private const int MaxSkillSlots = 32;

        private struct SkillSlot
        {
            public string SkillId;
            public CharacterClassType SourceClass;
            public float TotalDamage;
            public int HitCount;
            public int CritCount;
        }

        private readonly SkillSlot[] _slots = new SkillSlot[MaxSkillSlots];
        private int _slotCount;

        private readonly float[] _heroDamage = new float[3]; // 0=Wizard, 1=Warrior, 2=Ranger
        private readonly int[] _reactionCounts = new int[3]; // 0=Melt, 1=Overload, 2=Superconduct
        private readonly float[] _reactionDamages = new float[3];

        public float TotalDamage { get; private set; }
        public float MaxSingleHit { get; private set; }
        public string MaxSingleHitSkillId { get; private set; } = string.Empty;
        public int TotalHits { get; private set; }
        public int TotalCrits { get; private set; }
        public int ResonanceCount { get; private set; }
        public int FieldObjectsActivated { get; private set; }
        public int LeaderSwitchCount { get; private set; }
        public int TotalReactionCount => _reactionCounts[0] + _reactionCounts[1] + _reactionCounts[2];
        public float TotalReactionDamage => _reactionDamages[0] + _reactionDamages[1] + _reactionDamages[2];

        public void Reset()
        {
            _slotCount = 0;
            for (int i = 0; i < MaxSkillSlots; i++) _slots[i] = default;
            for (int i = 0; i < 3; i++)
            {
                _heroDamage[i] = 0f;
                _reactionCounts[i] = 0;
                _reactionDamages[i] = 0f;
            }
            TotalDamage = 0f;
            MaxSingleHit = 0f;
            MaxSingleHitSkillId = string.Empty;
            TotalHits = 0;
            TotalCrits = 0;
            ResonanceCount = 0;
            FieldObjectsActivated = 0;
            LeaderSwitchCount = 0;
        }

        public void RecordSkillDamage(string skillId, CharacterClassType sourceClass, float damage, bool isCritical)
        {
            if (damage <= 0f) return;
            string key = string.IsNullOrEmpty(skillId) ? "basic_attack" : skillId;

            TotalDamage += damage;
            TotalHits++;
            if (isCritical) TotalCrits++;

            if (damage > MaxSingleHit)
            {
                MaxSingleHit = damage;
                MaxSingleHitSkillId = key;
            }

            _heroDamage[ClassToIndex(sourceClass)] += damage;

            int idx = FindOrAllocateSlot(key, sourceClass);
            if (idx >= 0)
            {
                _slots[idx].TotalDamage += damage;
                _slots[idx].HitCount++;
                if (isCritical) _slots[idx].CritCount++;
            }
        }

        public void RecordReactionDamage(ElementalReactionType reactionType, CharacterClassType sourceClass, float damage, bool isResonance)
        {
            int rIdx = (int)reactionType;
            if (rIdx >= 0 && rIdx < 3)
            {
                _reactionCounts[rIdx]++;
                if (damage > 0f) _reactionDamages[rIdx] += damage;
            }
            if (isResonance) ResonanceCount++;

            if (damage > 0f)
            {
                string skillKey = reactionType switch
                {
                    ElementalReactionType.Melt => "reaction_melt",
                    ElementalReactionType.Overload => "reaction_overload",
                    ElementalReactionType.Superconduct => "reaction_superconduct",
                    _ => "reaction_melt"
                };
                RecordSkillDamage(skillKey, sourceClass, damage, isCritical: false);
            }
        }

        public void RecordFieldObjectActivated() => FieldObjectsActivated++;
        public void RecordLeaderSwitched() => LeaderSwitchCount++;

        public DamageMeterReport BuildReport(float elapsedSeconds)
        {
            float safeSec = Math.Max(1.0f, elapsedSeconds);
            float total = TotalDamage;
            float invTotal = total > 0.001f ? (100f / total) : 0f;

            // Insertion sort indices by TotalDamage descending (<= 32 items)
            var order = new int[_slotCount];
            for (int i = 0; i < _slotCount; i++) order[i] = i;
            for (int i = 1; i < _slotCount; i++)
            {
                int cur = order[i];
                float curDmg = _slots[cur].TotalDamage;
                int j = i - 1;
                while (j >= 0 && _slots[order[j]].TotalDamage < curDmg)
                {
                    order[j + 1] = order[j];
                    j--;
                }
                order[j + 1] = cur;
            }

            int topCount = Math.Min(6, _slotCount);
            var topSkills = new SkillDamageSummary[topCount];
            for (int i = 0; i < topCount; i++)
            {
                ref readonly var s = ref _slots[order[i]];
                topSkills[i] = new SkillDamageSummary(
                    s.SkillId,
                    GetSkillDisplayName(s.SkillId),
                    s.SourceClass,
                    s.TotalDamage,
                    s.TotalDamage / safeSec,
                    s.TotalDamage * invTotal,
                    s.HitCount,
                    s.CritCount);
            }

            var heroContribs = new HeroContributionSummary[3];
            CharacterClassType[] classes = { CharacterClassType.Wizard, CharacterClassType.Warrior, CharacterClassType.Ranger };
            CharacterClassType mvp = CharacterClassType.Wizard;
            float bestHeroDmg = -1f;
            for (int i = 0; i < 3; i++)
            {
                float dmg = _heroDamage[i];
                heroContribs[i] = new HeroContributionSummary(classes[i], dmg, dmg * invTotal);
                if (dmg > bestHeroDmg)
                {
                    bestHeroDmg = dmg;
                    mvp = classes[i];
                }
            }

            return new DamageMeterReport
            {
                TotalDamage = total,
                OverallDps = total / safeSec,
                MaxSingleHit = MaxSingleHit,
                MaxSingleHitSkillName = string.IsNullOrEmpty(MaxSingleHitSkillId) ? "-" : GetSkillDisplayName(MaxSingleHitSkillId),
                TotalHits = TotalHits,
                TotalCrits = TotalCrits,
                MeltCount = _reactionCounts[0],
                OverloadCount = _reactionCounts[1],
                SuperconductCount = _reactionCounts[2],
                ResonanceCount = ResonanceCount,
                TotalReactionDamage = TotalReactionDamage,
                FieldObjectsActivated = FieldObjectsActivated,
                LeaderSwitchCount = LeaderSwitchCount,
                MvpHeroClass = mvp,
                PlayStyleTitle = ResolvePlayStyleTitle(total),
                TopSkills = topSkills,
                HeroContributions = heroContribs
            };
        }

        private string ResolvePlayStyleTitle(float totalDmg)
        {
            if (TotalReactionCount >= 12 || (totalDmg > 0f && TotalReactionDamage / totalDmg >= 0.22f))
                return "원소 연금술사";
            if (FieldObjectsActivated >= 6)
                return "폭발물 전문가";
            if (LeaderSwitchCount >= 10)
                return "원정대 지휘관";
            if (TotalHits >= 20 && (float)TotalCrits / TotalHits >= 0.35f)
                return "치명타의 달인";
            if (totalDmg >= 250000f)
                return "무자비한 학살자";
            return "철벽의 수호자";
        }

        private int FindOrAllocateSlot(string skillId, CharacterClassType sourceClass)
        {
            for (int i = 0; i < _slotCount; i++)
            {
                if (string.Equals(_slots[i].SkillId, skillId, StringComparison.Ordinal))
                    return i;
            }
            if (_slotCount >= MaxSkillSlots) return -1;
            int idx = _slotCount++;
            _slots[idx] = new SkillSlot { SkillId = skillId, SourceClass = sourceClass };
            return idx;
        }

        private static int ClassToIndex(CharacterClassType cls) => cls switch
        {
            CharacterClassType.Wizard => 0,
            CharacterClassType.Warrior => 1,
            CharacterClassType.Ranger => 2,
            _ => 0
        };

        public static string GetSkillDisplayName(string skillId) => skillId switch
        {
            "fireball" => "화염구",
            "meteor_strike" => "메테오 스트라이크",
            "blizzard" => "블리자드",
            "glacial_cataclysm" => "글레이셜 카타클리즘",
            "chain_lightning" => "연쇄 번개",
            "gigastorm_lightning" => "기가스톰 체인",
            "frost_nova" => "서리 폭발",
            "slash" => "대검 베기",
            "blood_eater" => "블러드 이터",
            "whirlwind" => "휠윈드",
            "tempest_whirlwind" => "템페스트 휠윈드",
            "ground_stomp" => "지면 강타",
            "earthshaker" => "어스쉐이커",
            "bow" => "관통 화살",
            "storm_bow" => "폭풍의 활",
            "glaive" => "윈드 글레이브",
            "phantom_glaive" => "팬텀 글레이브",
            "arrow_rain" => "화살비",
            "stellar_rain" => "스텔라 레인",
            "orbit_blades" => "수호의 칼날",
            "tag_wizard" => "태그: 비전 폭발",
            "tag_warrior" => "태그: 수호의 강타",
            "tag_ranger" => "태그: 질풍 사격",
            "companion_warrior" => "동료 전사",
            "companion_ranger" => "동료 궁수",
            "companion_wizard" => "동료 마법사",
            "field_barrel" => "폭발 화약통",
            "reaction_melt" => "원소반응: 융해",
            "reaction_overload" => "원소반응: 과부하",
            "reaction_superconduct" => "원소반응: 초전도",
            _ => skillId
        };
    }
}
