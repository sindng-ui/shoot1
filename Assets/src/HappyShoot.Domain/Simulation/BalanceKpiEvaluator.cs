using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using HappyShoot.Domain.Combat;
using HappyShoot.Domain.Common;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Skills;

namespace HappyShoot.Domain.Simulation
{
    public interface IBalanceKpiPolicy
    {
        BalanceKpiSummary Evaluate(BalanceMatrixReport matrix);
    }

    /// <summary>
    /// Evaluates the 5 Master Game Content Blueprint (Ch. 9) Balance KPI Gates.
    /// Open/Closed: custom threshold policies can implement IBalanceKpiPolicy without modifying simulator code.
    /// </summary>
    public sealed class MasterBlueprintKpiPolicy : IBalanceKpiPolicy
    {
        public float MaxHeroDpsDeviationPercent { get; set; } = 15.0f;
        public float MaxCoreSkillSharePercent { get; set; } = 45.0f;
        public float MinCoreSkillSharePercent { get; set; } = 10.0f;
        public float Boss1MinTtkSec { get; set; } = 20.0f;
        public float Boss1MaxTtkSec { get; set; } = 35.0f;
        public float Boss2MinTtkSec { get; set; } = 30.0f;
        public float Boss2MaxTtkSec { get; set; } = 45.0f;
        public float Boss3MinTtkSec { get; set; } = 50.0f;
        public float Boss3MaxTtkSec { get; set; } = 80.0f;
        public float Tier0MinSurvivalPct { get; set; } = 75.0f;
        public float Tier0MaxSurvivalPct { get; set; } = 100.0f;
        public float Tier3MinSurvivalPct { get; set; } = 35.0f;
        public float Tier3MaxSurvivalPct { get; set; } = 75.0f;
        public float Tier6MaxSurvivalPct { get; set; } = 20.0f;
        public float Tier10MaxSurvivalPct { get; set; } = 5.0f;
        public float Tier10EndgamePartyMinSurvivalPct { get; set; } = 50.0f;

        public BalanceKpiSummary Evaluate(BalanceMatrixReport matrix)
        {
            var gates = new List<BalanceKpiGateResult>(12);
            if (matrix == null)
            {
                return new BalanceKpiSummary { AllPassed = false, Gates = Array.Empty<BalanceKpiGateResult>() };
            }

            EvaluateClassBalance(matrix.Hero180Reports, "KPI-1A", "Hero DPS Balance (180s)", gates);
            EvaluateClassBalance(matrix.Hero330Reports, "KPI-1B", "Hero DPS Balance (330s)", gates);
            EvaluateSkillDiversity(matrix.Hero180Reports, gates);
            EvaluateBossTtk(matrix.BossTtkReports, gates);
            EvaluateAscensionLadder(matrix.AscensionNoMetaReports, matrix.AscensionEndgamePartyReports, gates);
            EvaluatePartyTriad(matrix.CampaignActReports, gates);

            int passed = 0;
            for (int i = 0; i < gates.Count; i++)
            {
                if (gates[i].Passed) passed++;
            }

            return new BalanceKpiSummary
            {
                AllPassed = gates.Count > 0 && passed == gates.Count,
                PassedCount = passed,
                TotalCount = gates.Count,
                Gates = gates.ToArray()
            };
        }

        private void EvaluateClassBalance(BalanceSimulationReport[] reports, string id, string name, List<BalanceKpiGateResult> gates)
        {
            if (reports == null || reports.Length == 0) return;

            float wDps = AverageHeroDps(reports, CharacterClassType.Warrior);
            float rDps = AverageHeroDps(reports, CharacterClassType.Ranger);
            float zDps = AverageHeroDps(reports, CharacterClassType.Wizard);
            float mean = (wDps + rDps + zDps) / 3f;
            if (mean <= 0.01f)
            {
                gates.Add(new BalanceKpiGateResult(id, name, false, "0 DPS", $"<= ±{MaxHeroDpsDeviationPercent:F0}%"));
                return;
            }

            float maxDev = Math.Max(
                Math.Abs(wDps - mean) / mean * 100f,
                Math.Max(Math.Abs(rDps - mean) / mean * 100f, Math.Abs(zDps - mean) / mean * 100f));

            bool pass = maxDev <= MaxHeroDpsDeviationPercent;
            string measured = string.Format(CultureInfo.InvariantCulture,
                "±{0:F1}% (W={1:F0}, R={2:F0}, Z={3:F0})", maxDev, wDps, rDps, zDps);
            gates.Add(new BalanceKpiGateResult(id, name, pass, measured, $"<= ±{MaxHeroDpsDeviationPercent:F0}%"));
        }

        private void EvaluateSkillDiversity(BalanceSimulationReport[] reports, List<BalanceKpiGateResult> gates)
        {
            if (reports == null || reports.Length == 0) return;

            CharacterClassType[] heroes = { CharacterClassType.Warrior, CharacterClassType.Ranger, CharacterClassType.Wizard };
            float worstMax = 0f, worstMin = 100f;
            var detailSb = new StringBuilder();

            for (int h = 0; h < heroes.Length; h++)
            {
                string[] core = DefaultBalanceBuildPolicy.Instance.GetCoreSkillPool(heroes[h]);
                var totals = new float[core.Length];
                int runs = 0;
                for (int i = 0; i < reports.Length; i++)
                {
                    if (reports[i].HeroClass != heroes[h]) continue;
                    runs++;
                    for (int s = 0; s < core.Length; s++)
                    {
                        totals[s] += BalanceKpiEvaluator.FindCoreFamilyShare(reports[i].SkillShares, core[s]);
                    }
                }
                if (runs == 0) continue;

                float hMax = 0f, hMin = 100f;
                for (int s = 0; s < core.Length; s++)
                {
                    float pct = totals[s] / runs;
                    if (pct > hMax) hMax = pct;
                    if (pct < hMin) hMin = pct;
                }
                if (hMax > worstMax) worstMax = hMax;
                if (hMin < worstMin) worstMin = hMin;
                if (h > 0) detailSb.Append("; ");
                detailSb.AppendFormat(CultureInfo.InvariantCulture, "{0}[{1:F1}%..{2:F1}%]", heroes[h], hMin, hMax);
            }

            bool pass = worstMax <= MaxCoreSkillSharePercent && worstMin >= MinCoreSkillSharePercent;
            gates.Add(new BalanceKpiGateResult(
                "KPI-2", "Core Skill Diversity (4 Skills)", pass,
                string.Format(CultureInfo.InvariantCulture, "{0:F1}%..{1:F1}% ({2})", worstMin, worstMax, detailSb),
                string.Format(CultureInfo.InvariantCulture, "{0:F0}%..{1:F0}%", MinCoreSkillSharePercent, MaxCoreSkillSharePercent)));
        }

        private void EvaluateBossTtk(BalanceSimulationReport[] reports, List<BalanceKpiGateResult> gates)
        {
            if (reports == null || reports.Length == 0) return;
            CheckBossGroup(reports, MonsterType.Boss, "KPI-3A", "Act1 Boss1 TTK (Goblin King)", Boss1MinTtkSec, Boss1MaxTtkSec, gates);
            CheckBossGroup(reports, MonsterType.Boss2, "KPI-3B", "Act1 Boss2 TTK (Dragon Fiend)", Boss2MinTtkSec, Boss2MaxTtkSec, gates);
            CheckBossGroup(reports, MonsterType.Boss3, "KPI-3C", "Act1 Boss3 TTK (Arch-Lich)", Boss3MinTtkSec, Boss3MaxTtkSec, gates);
        }

        private static void CheckBossGroup(
            BalanceSimulationReport[] reports, MonsterType targetType, string id, string name,
            float minSec, float maxSec, List<BalanceKpiGateResult> gates)
        {
            float ttkSum = 0f;
            int total = 0, kills = 0;
            for (int i = 0; i < reports.Length; i++)
            {
                var recs = reports[i].BossRecords;
                if (recs == null || recs.Length == 0) continue;
                var b = recs[0];
                if (b.BossType != targetType || b.Variant != BossVariantId.None) continue;
                total++;
                ttkSum += b.TtkSeconds;
                if (b.Defeated) kills++;
            }
            if (total == 0) return;

            float avgTtk = ttkSum / total;
            bool pass = kills == total && avgTtk >= minSec && avgTtk <= maxSec;
            gates.Add(new BalanceKpiGateResult(
                id, name, pass,
                string.Format(CultureInfo.InvariantCulture, "{0:F1}s (Kills={1}/{2})", avgTtk, kills, total),
                string.Format(CultureInfo.InvariantCulture, "{0:F0}~{1:F0}s (100% kill)", minSec, maxSec)));
        }

        private void EvaluateAscensionLadder(
            BalanceSimulationReport[] noMeta, BalanceSimulationReport[] endgameParty, List<BalanceKpiGateResult> gates)
        {
            if (noMeta != null && noMeta.Length > 0)
            {
                AddTierGate(noMeta, 0, "KPI-4A", "Ascension T0 NoMeta Survival", Tier0MinSurvivalPct, Tier0MaxSurvivalPct, gates);
                AddTierGate(noMeta, 3, "KPI-4B", "Ascension T3 NoMeta Survival", Tier3MinSurvivalPct, Tier3MaxSurvivalPct, gates);
                AddTierGate(noMeta, 6, "KPI-4C", "Ascension T6 NoMeta Wall", 0f, Tier6MaxSurvivalPct, gates);
                AddTierGate(noMeta, 10, "KPI-4D", "Ascension T10 NoMeta Impossible", 0f, Tier10MaxSurvivalPct, gates);
            }

            if (endgameParty != null && endgameParty.Length > 0)
            {
                int surv = 0;
                for (int i = 0; i < endgameParty.Length; i++) if (endgameParty[i].SurvivedFullDuration) surv++;
                float pct = surv * 100f / endgameParty.Length;
                gates.Add(new BalanceKpiGateResult(
                    "KPI-4E", "Ascension T10 Endgame 3-Hero Clearable", pct >= Tier10EndgamePartyMinSurvivalPct,
                    string.Format(CultureInfo.InvariantCulture, "{0:F0}% ({1}/{2})", pct, surv, endgameParty.Length),
                    string.Format(CultureInfo.InvariantCulture, ">= {0:F0}%", Tier10EndgamePartyMinSurvivalPct)));
            }
        }

        private static void AddTierGate(
            BalanceSimulationReport[] reports, int tier, string id, string name, float minPct, float maxPct, List<BalanceKpiGateResult> gates)
        {
            int n = 0, surv = 0;
            for (int i = 0; i < reports.Length; i++)
            {
                if (reports[i].AscensionTier != tier) continue;
                n++;
                if (reports[i].SurvivedFullDuration) surv++;
            }
            if (n == 0) return;
            float pct = surv * 100f / n;
            gates.Add(new BalanceKpiGateResult(
                id, name, pct >= minPct && pct <= maxPct,
                string.Format(CultureInfo.InvariantCulture, "{0:F0}% ({1}/{2})", pct, surv, n),
                string.Format(CultureInfo.InvariantCulture, "{0:F0}~{1:F0}%", minPct, maxPct)));
        }

        private static void EvaluatePartyTriad(BalanceSimulationReport[] reports, List<BalanceKpiGateResult> gates)
        {
            if (reports == null || reports.Length == 0) return;
            int partyRuns = 0, reactions = 0, bursts = 0, tags = 0;
            for (int i = 0; i < reports.Length; i++)
            {
                if (!reports[i].IsPartyMode) continue;
                partyRuns++;
                reactions += reports[i].ReactionCount;
                bursts += reports[i].TrinityBurstCount;
                tags += reports[i].TagSwitchCount;
            }
            if (partyRuns == 0) return;
            bool pass = reactions > 0 && bursts > 0 && tags > 0;
            gates.Add(new BalanceKpiGateResult(
                "KPI-5", "3-Hero Party Triad Synergy", pass,
                $"Tags={tags}, Reactions={reactions}, Trinity={bursts}",
                "Tags>0 & Reactions>0 & Trinity>0"));
        }

        private static float AverageHeroDps(BalanceSimulationReport[] reports, CharacterClassType cls)
        {
            float sum = 0f; int cnt = 0;
            for (int i = 0; i < reports.Length; i++)
            {
                if (reports[i].HeroClass == cls) { sum += reports[i].OverallDps; cnt++; }
            }
            return cnt > 0 ? sum / cnt : 0f;
        }
    }

    public static class BalanceKpiEvaluator
    {
        public static BalanceKpiSummary Evaluate(BalanceMatrixReport matrix, IBalanceKpiPolicy policy = null)
        {
            policy ??= new MasterBlueprintKpiPolicy();
            return policy.Evaluate(matrix);
        }

        public static string GetEvolvedCounterpart(string baseSkillId) => baseSkillId switch
        {
            SkillIds.Slash => SkillIds.BloodEater,
            SkillIds.GroundStomp => SkillIds.Earthshaker,
            SkillIds.Whirlwind => SkillIds.TempestWhirlwind,
            SkillIds.Orbital => SkillIds.SolarWheel,
            SkillIds.Bow => SkillIds.StormBow,
            SkillIds.Glaive => SkillIds.PhantomGlaive,
            SkillIds.ArrowRain => SkillIds.StellarRain,
            SkillIds.Fireball => SkillIds.MeteorStrike,
            SkillIds.Blizzard => SkillIds.GlacialCataclysm,
            SkillIds.FrostNova => SkillIds.BlizzardNova,
            SkillIds.ChainLightning => SkillIds.GigastormLightning,
            _ => null
        };

        public static float FindCoreFamilyShare(SkillShareRecord[] shares, string baseSkillId)
        {
            if (shares == null) return 0f;
            string evolvedId = GetEvolvedCounterpart(baseSkillId);
            float sum = 0f;
            for (int i = 0; i < shares.Length; i++)
            {
                if (shares[i].SkillId == baseSkillId || (evolvedId != null && shares[i].SkillId == evolvedId))
                {
                    sum += shares[i].CoreSkillSharePercent;
                }
            }
            return sum;
        }
    }

    public static class BalanceReportFormatter
    {
        public static string FormatMarkdown(BalanceMatrixReport matrix, string title = "Phase 20 Balance Matrix Report")
        {
            var sb = new StringBuilder(4096);
            sb.AppendLine($"# {title}");
            sb.AppendLine();
            sb.AppendLine($"> **AppVersion**: `{AppVersion.Current}` ({AppVersion.ReleaseDate}) | **KPI Gates**: **{matrix.KpiSummary.PassedCount}/{matrix.KpiSummary.TotalCount} ({(matrix.KpiSummary.AllPassed ? "ALL PASS" : "FAIL")})**");
            sb.AppendLine();
            sb.AppendLine("## 1. Master Blueprint KPI Gates");
            sb.AppendLine();
            sb.AppendLine("| ID | Gate | Status | Measured | Target |");
            sb.AppendLine("| :--- | :--- | :---: | :--- | :--- |");
            foreach (var g in matrix.KpiSummary.Gates)
            {
                sb.AppendLine($"| {g.GateId} | {g.Name} | {(g.Passed ? "PASS" : "FAIL")} | {g.MeasuredSummary} | {g.TargetSummary} |");
            }

            AppendHeroSection(sb, "## 2. 3-Hero Balance & Skill Diversity (Act 1 180s)", matrix.Hero180Reports);
            AppendHeroSection(sb, "## 3. 3-Hero Late Scaling (Act 1 330s)", matrix.Hero330Reports);
            AppendBossSection(sb, matrix.BossTtkReports);
            AppendCampaignSection(sb, matrix.CampaignActReports);
            AppendAscensionSection(sb, matrix.AscensionNoMetaReports, matrix.AscensionEndgamePartyReports);
            return sb.ToString();
        }

        public static string FormatCsv(BalanceMatrixReport matrix)
        {
            var sb = new StringBuilder(2048);
            sb.AppendLine("Section,Scenario,Hero,Party,Meta,Ascension,Seed,SurvivedSec,SurvivedFull,FinalLevel,Kills,OverallDps,TopSkill,TopSharePct,Reactions,TrinityBursts");
            AppendCsvRows(sb, "Hero180", matrix.Hero180Reports);
            AppendCsvRows(sb, "Hero330", matrix.Hero330Reports);
            AppendCsvRows(sb, "BossTtk", matrix.BossTtkReports);
            AppendCsvRows(sb, "Campaign", matrix.CampaignActReports);
            AppendCsvRows(sb, "AscensionSolo", matrix.AscensionNoMetaReports);
            AppendCsvRows(sb, "AscensionParty", matrix.AscensionEndgamePartyReports);
            return sb.ToString();
        }

        private static void AppendHeroSection(StringBuilder sb, string heading, BalanceSimulationReport[] reports)
        {
            if (reports == null || reports.Length == 0) return;
            sb.AppendLine().AppendLine(heading).AppendLine();
            sb.AppendLine("| Hero | Seeds | Surv% | Avg Lv | Avg Kills | Avg DPS | Core Skill Shares (Normalized 4-Skill %) |");
            sb.AppendLine("| :--- | :---: | :---: | :---: | :---: | :---: | :--- |");
            CharacterClassType[] order = { CharacterClassType.Warrior, CharacterClassType.Ranger, CharacterClassType.Wizard };
            foreach (var cls in order)
            {
                string[] core = DefaultBalanceBuildPolicy.Instance.GetCoreSkillPool(cls);
                var coreSum = new float[core.Length];
                int n = 0, surv = 0; float dps = 0f, lv = 0f, kills = 0f;
                foreach (var r in reports)
                {
                    if (r.HeroClass != cls) continue;
                    n++; if (r.SurvivedFullDuration) surv++;
                    dps += r.OverallDps; lv += r.FinalLevel; kills += r.TotalKills;
                    for (int s = 0; s < core.Length; s++) coreSum[s] += BalanceKpiEvaluator.FindCoreFamilyShare(r.SkillShares, core[s]);
                }
                if (n == 0) continue;
                var sh = new StringBuilder();
                for (int s = 0; s < core.Length; s++)
                {
                    if (s > 0) sh.Append(", ");
                    sh.AppendFormat(CultureInfo.InvariantCulture, "{0}:{1:F1}%", core[s], coreSum[s] / n);
                }
                sb.AppendLine(string.Format(CultureInfo.InvariantCulture,
                    "| {0} | {1} | {2:F0}% | {3:F1} | {4:F0} | {5:F1} | {6} |",
                    cls, n, surv * 100f / n, lv / n, kills / n, dps / n, sh));
            }
        }

        private static void AppendBossSection(StringBuilder sb, BalanceSimulationReport[] reports)
        {
            if (reports == null || reports.Length == 0) return;
            sb.AppendLine().AppendLine("## 4. Boss TTK Benchmark (8 Bosses × 3 Heroes)").AppendLine();
            sb.AppendLine("| Boss | Runs | Kills | Avg TTK (s) | Max Phase | Avg Breaks |");
            sb.AppendLine("| :--- | :---: | :---: | :---: | :---: | :---: |");
            var seen = new List<string>();
            foreach (var r in reports) if (!seen.Contains(r.ScenarioLabel)) seen.Add(r.ScenarioLabel);
            foreach (var label in seen)
            {
                int n = 0, kills = 0, groggy = 0; float ttk = 0f; BossCombatPhase maxPh = BossCombatPhase.PhaseA;
                foreach (var r in reports)
                {
                    if (r.ScenarioLabel != label || r.BossRecords == null || r.BossRecords.Length == 0) continue;
                    var b = r.BossRecords[0];
                    n++; ttk += b.TtkSeconds; if (b.Defeated) kills++; groggy += b.GroggyCount;
                    if (b.HighestPhase > maxPh) maxPh = b.HighestPhase;
                }
                if (n == 0) continue;
                sb.AppendLine(string.Format(CultureInfo.InvariantCulture,
                    "| {0} | {1} | {2}/{1} | {3:F1}s | {4} | {5:F1} |",
                    label, n, kills, ttk / n, maxPh, groggy / (double)n));
            }
        }

        private static void AppendCampaignSection(StringBuilder sb, BalanceSimulationReport[] reports)
        {
            if (reports == null || reports.Length == 0) return;
            sb.AppendLine().AppendLine("## 5. Campaign Acts (Act 1~4) & 3-Hero Party Triad").AppendLine();
            sb.AppendLine("| Scenario | Party | Meta | Surv(s) | Clear | DPS | Kills | Tags | Reactions | Trinity | Core HP% |");
            sb.AppendLine("| :--- | :---: | :---: | :---: | :---: | :---: | :---: | :---: | :---: | :---: | :---: |");
            foreach (var r in reports)
            {
                sb.AppendLine(string.Format(CultureInfo.InvariantCulture,
                    "| {0} | {1} | {2} | {3:F1} | {4} | {5:F1} | {6} | {7} | {8} | {9} | {10}% |",
                    r.ScenarioLabel, r.IsPartyMode ? "3-Hero" : "Solo", r.MetaTier, r.SurvivedSeconds,
                    r.SurvivedFullDuration ? "YES" : "NO", r.OverallDps, r.TotalKills,
                    r.TagSwitchCount, r.ReactionCount, r.TrinityBurstCount, r.CoreHpPercent));
            }
        }

        private static void AppendAscensionSection(StringBuilder sb, BalanceSimulationReport[] solo, BalanceSimulationReport[] party)
        {
            sb.AppendLine().AppendLine("## 6. Ascension Ladder (T0 / T3 / T6 / T10)").AppendLine();
            sb.AppendLine("| Group | Samples | Survival % | Avg Surv(s) | Avg DPS | Avg Kills |");
            sb.AppendLine("| :--- | :---: | :---: | :---: | :---: | :---: |");
            int[] tiers = { 0, 3, 6, 10 };
            foreach (int t in tiers) AppendAscRow(sb, solo, t, $"T{t} NoMeta Solo");
            AppendAscRow(sb, party, 10, "T10 Endgame 3-Hero Party");
        }

        private static void AppendAscRow(StringBuilder sb, BalanceSimulationReport[] list, int tier, string label)
        {
            if (list == null) return;
            int n = 0, surv = 0; float survSec = 0f, dps = 0f, kills = 0f;
            foreach (var r in list)
            {
                if (r.AscensionTier != tier) continue;
                n++; if (r.SurvivedFullDuration) surv++;
                survSec += r.SurvivedSeconds; dps += r.OverallDps; kills += r.TotalKills;
            }
            if (n == 0) return;
            sb.AppendLine(string.Format(CultureInfo.InvariantCulture,
                "| {0} | {1} | {2:F0}% | {3:F1}s | {4:F1} | {5:F0} |",
                label, n, surv * 100f / n, survSec / n, dps / n, kills / n));
        }

        private static void AppendCsvRows(StringBuilder sb, string section, BalanceSimulationReport[] reports)
        {
            if (reports == null) return;
            foreach (var r in reports)
            {
                sb.AppendLine(string.Format(CultureInfo.InvariantCulture,
                    "{0},{1},{2},{3},{4},{5},{6},{7:F1},{8},{9},{10},{11:F1},{12},{13:F1},{14},{15}",
                    section, r.ScenarioLabel, r.HeroClass, r.IsPartyMode, r.MetaTier, r.AscensionTier,
                    r.Seed, r.SurvivedSeconds, r.SurvivedFullDuration, r.FinalLevel, r.TotalKills,
                    r.OverallDps, r.TopSkillId, r.TopSkillSharePercent, r.ReactionCount, r.TrinityBurstCount));
            }
        }
    }
}
