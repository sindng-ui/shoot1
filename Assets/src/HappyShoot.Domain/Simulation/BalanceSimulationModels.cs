using System;
using HappyShoot.Domain.Combat;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.Skills;

namespace HappyShoot.Domain.Simulation
{
    public enum BalanceScenarioKind
    {
        Act1Survival = 0,
        Act2Bastion = 1,
        Act3Volcano = 2,
        Act4VoidCitadel = 3,
        BossArena = 4,
        PartyTriadAct1 = 5,
        PartyTriadAct4 = 6
    }

    public enum BalanceMetaTier
    {
        NoMeta = 0,
        MidMeta = 1,
        EndgameMeta = 2
    }

    /// <summary>
    /// Backward-compatible v1 simulation options preserved for existing Stage 5 tests and CLI callers.
    /// </summary>
    public sealed class BalanceSimulationOptions
    {
        public CharacterClassType HeroClass { get; set; } = CharacterClassType.Wizard;
        public string WizardStartSkillId { get; set; } = SkillIds.Fireball;
        public float DurationSeconds { get; set; } = 180f;
        public float FixedDeltaTime { get; set; } = 1f / 30f;
        public int Seed { get; set; } = 1001;
        public bool AutoLevelUpSkills { get; set; } = true;
    }

    /// <summary>
    /// Phase 20 v2 simulation options supporting Acts 1~4, Boss TTK Arena, 3-Hero Party Triad,
    /// Ascension Tiers 0~10, Meta Progression profiles, and SSOT skill_configs.json loading.
    /// </summary>
    public sealed class BalanceSimulationV2Options
    {
        public CharacterClassType HeroClass { get; set; } = CharacterClassType.Wizard;
        public string StartSkillId { get; set; }
        public BalanceScenarioKind Scenario { get; set; } = BalanceScenarioKind.Act1Survival;
        public float DurationSeconds { get; set; } = 180f;
        public float FixedDeltaTime { get; set; } = 1f / 20f;
        public int Seed { get; set; } = 1001;
        public int AscensionTier { get; set; } = 0;
        public bool EnablePartyTriad { get; set; } = false;
        public BalanceMetaTier MetaTier { get; set; } = BalanceMetaTier.NoMeta;
        public bool AutoLevelUpSkills { get; set; } = true;
        public bool EnableEvolutions { get; set; } = true;
        public bool UseConfigSsot { get; set; } = true;
        public SkillConfigData ConfigOverride { get; set; }

        // Boss Arena benchmark parameters
        public MonsterType ArenaBossType { get; set; } = MonsterType.Boss;
        public BossVariantId ArenaBossVariant { get; set; } = BossVariantId.None;
        public GameAct ArenaAct { get; set; } = GameAct.Act1;
        public int ArenaBuildLevel { get; set; } = 7;
        public float ArenaReferenceElapsedSec { get; set; } = 90f;
        public int ArenaEvolutionCount { get; set; } = 0;
        public string ArenaLabel { get; set; }
    }

    public readonly struct BossTtkRecord
    {
        public readonly string BossName;
        public readonly MonsterType BossType;
        public readonly BossVariantId Variant;
        public readonly float SpawnedAtSec;
        public readonly float DefeatedAtSec;
        public readonly float TtkSeconds;
        public readonly bool Defeated;
        public readonly BossCombatPhase HighestPhase;
        public readonly int GroggyCount;

        public BossTtkRecord(
            string bossName,
            MonsterType bossType,
            BossVariantId variant,
            float spawnedAtSec,
            float defeatedAtSec,
            float ttkSeconds,
            bool defeated,
            BossCombatPhase highestPhase,
            int groggyCount)
        {
            BossName = bossName ?? "-";
            BossType = bossType;
            Variant = variant;
            SpawnedAtSec = spawnedAtSec;
            DefeatedAtSec = defeatedAtSec;
            TtkSeconds = ttkSeconds;
            Defeated = defeated;
            HighestPhase = highestPhase;
            GroggyCount = groggyCount;
        }
    }

    public readonly struct SkillShareRecord
    {
        public readonly string SkillId;
        public readonly float TotalDamage;
        public readonly float SharePercent;
        public readonly float CoreSkillSharePercent;
        public readonly bool IsCoreSkill;

        public SkillShareRecord(
            string skillId,
            float totalDamage,
            float sharePercent,
            float coreSkillSharePercent,
            bool isCoreSkill)
        {
            SkillId = skillId ?? "-";
            TotalDamage = totalDamage;
            SharePercent = sharePercent;
            CoreSkillSharePercent = coreSkillSharePercent;
            IsCoreSkill = isCoreSkill;
        }
    }

    public sealed class BalanceSimulationReport
    {
        // Preserved v1 fields
        public CharacterClassType HeroClass { get; set; }
        public int Seed { get; set; }
        public float SimulatedSeconds { get; set; }
        public float SurvivedSeconds { get; set; }
        public bool SurvivedFullDuration { get; set; }
        public int FinalLevel { get; set; }
        public int TotalKills { get; set; }
        public float TotalDamage { get; set; }
        public float OverallDps { get; set; }
        public int PeakActiveMonsters { get; set; }
        public int FinalHpPercent { get; set; }
        public string TopSkillId { get; set; } = "-";
        public float TopSkillSharePercent { get; set; }

        // Extended v2 telemetry fields
        public BalanceScenarioKind Scenario { get; set; } = BalanceScenarioKind.Act1Survival;
        public GameAct Act { get; set; } = GameAct.Act1;
        public int AscensionTier { get; set; }
        public bool IsPartyMode { get; set; }
        public BalanceMetaTier MetaTier { get; set; } = BalanceMetaTier.NoMeta;
        public string ScenarioLabel { get; set; } = "";
        public int ReactionCount { get; set; }
        public int TagSwitchCount { get; set; }
        public int TrinityBurstCount { get; set; }
        public int FeverCount { get; set; }
        public int DashCount { get; set; }
        public int BulletsClearedByDash { get; set; }
        public int CoreHpPercent { get; set; } = 100;
        public BossTtkRecord[] BossRecords { get; set; } = Array.Empty<BossTtkRecord>();
        public SkillShareRecord[] SkillShares { get; set; } = Array.Empty<SkillShareRecord>();
        public float MaxCoreSkillSharePercent { get; set; }
        public float MinCoreSkillSharePercent { get; set; }
    }

    public readonly struct BalanceKpiGateResult
    {
        public readonly string GateId;
        public readonly string Name;
        public readonly bool Passed;
        public readonly string MeasuredSummary;
        public readonly string TargetSummary;

        public BalanceKpiGateResult(
            string gateId,
            string name,
            bool passed,
            string measuredSummary,
            string targetSummary)
        {
            GateId = gateId ?? "";
            Name = name ?? "";
            Passed = passed;
            MeasuredSummary = measuredSummary ?? "";
            TargetSummary = targetSummary ?? "";
        }
    }

    public sealed class BalanceKpiSummary
    {
        public bool AllPassed { get; set; }
        public int PassedCount { get; set; }
        public int TotalCount { get; set; }
        public BalanceKpiGateResult[] Gates { get; set; } = Array.Empty<BalanceKpiGateResult>();
    }

    public sealed class BalanceMatrixReport
    {
        public BalanceSimulationReport[] Hero180Reports { get; set; } = Array.Empty<BalanceSimulationReport>();
        public BalanceSimulationReport[] Hero330Reports { get; set; } = Array.Empty<BalanceSimulationReport>();
        public BalanceSimulationReport[] BossTtkReports { get; set; } = Array.Empty<BalanceSimulationReport>();
        public BalanceSimulationReport[] CampaignActReports { get; set; } = Array.Empty<BalanceSimulationReport>();
        public BalanceSimulationReport[] AscensionNoMetaReports { get; set; } = Array.Empty<BalanceSimulationReport>();
        public BalanceSimulationReport[] AscensionEndgamePartyReports { get; set; } = Array.Empty<BalanceSimulationReport>();
        public BalanceKpiSummary KpiSummary { get; set; } = new BalanceKpiSummary();
    }
}
