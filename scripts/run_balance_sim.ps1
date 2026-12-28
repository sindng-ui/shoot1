param(
    [float]$DurationSeconds = 180,
    [int]$Seeds = 3,
    [int]$BaseSeed = 1001,
    [string]$CsvOut = "",
    [switch]$Matrix,
    [switch]$GateCheck,
    [string]$ReportOut = "",
    [string]$UnityEditorRoot = "S:\Unity\hub\6000.7.1f1\Editor"
)

$ErrorActionPreference = "Stop"
$RepoRoot = (Resolve-Path (Join-Path $PSScriptRoot "..")).Path
Set-Location $RepoRoot

$modeLabel = if ($Matrix) { "Matrix v2" } else { "Classic v1" }
Write-Host "=== [Headless Balance Simulator | $modeLabel] Duration=${DurationSeconds}s | Seeds=${Seeds} | BaseSeed=${BaseSeed} | GateCheck=${GateCheck} ===" -ForegroundColor Cyan

# Resolve dotnet SDK (prefer PATH, fallback to Unity bundled DotNetSdk)
$dotnetExe = $null
$sysDotnet = Get-Command dotnet -ErrorAction SilentlyContinue
if ($sysDotnet) {
    $sdks = & $sysDotnet.Source --list-sdks 2>$null
    if ($LASTEXITCODE -eq 0 -and $sdks) { $dotnetExe = $sysDotnet.Source }
}
if (-not $dotnetExe) {
    $unityDotnet = Join-Path $UnityEditorRoot "Data\DotNetSdk\dotnet.exe"
    if (Test-Path $unityDotnet) { $dotnetExe = $unityDotnet }
}
if (-not $dotnetExe) {
    Write-Host "[FAIL] No .NET SDK found (checked PATH and $UnityEditorRoot)." -ForegroundColor Red
    exit 1
}

$sdkVersion = (& $dotnetExe --list-sdks | Select-Object -Last 1).Split(' ')[0]
$majorVer = $sdkVersion.Split('.')[0]
$tfm = "net$majorVer.0"

$tmpDir = Join-Path ([System.IO.Path]::GetTempPath()) ("hs_balance_sim_" + [Guid]::NewGuid().ToString("N"))
New-Item -ItemType Directory -Path $tmpDir -Force | Out-Null

try {
    $programCs = @'
using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Simulation;

internal static class BalanceSimRunner
{
    public static int Main(string[] args)
    {
        if (args.Length > 0 && args[0] == "--") args = args.Skip(1).ToArray();
        string mode = args.Length > 0 ? args[0] : "v1";
        float duration = args.Length > 1 && float.TryParse(args[1], NumberStyles.Float, CultureInfo.InvariantCulture, out float d) ? d : 180f;
        int seeds = args.Length > 2 && int.TryParse(args[2], out int s) ? s : 3;
        int baseSeed = args.Length > 3 && int.TryParse(args[3], out int b) ? b : 1001;
        string csvPath = args.Length > 4 ? args[4] : "";
        bool gateCheck = args.Length > 5 && string.Equals(args[5], "true", StringComparison.OrdinalIgnoreCase);
        string reportPath = args.Length > 6 ? args[6] : "";
        string repoRoot = args.Length > 7 ? args[7] : Environment.CurrentDirectory;

        if (string.Equals(mode, "matrix", StringComparison.OrdinalIgnoreCase))
        {
            var cfg = SkillBalanceJsonReader.LoadFromResourcesOrDefault(repoRoot);
            var matrix = HeadlessBalanceSimulator.RunFullMatrix(seeds, baseSeed, cfg);
            string md = BalanceReportFormatter.FormatMarkdown(matrix);
            Console.WriteLine(md);

            if (!string.IsNullOrWhiteSpace(reportPath))
            {
                string dir = Path.GetDirectoryName(reportPath);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir)) Directory.CreateDirectory(dir);
                File.WriteAllText(reportPath, md, Encoding.UTF8);
                Console.WriteLine($"[REPORT] Exported Markdown dashboard to: {reportPath}");
            }
            if (!string.IsNullOrWhiteSpace(csvPath))
            {
                string dir = Path.GetDirectoryName(csvPath);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir)) Directory.CreateDirectory(dir);
                File.WriteAllText(csvPath, BalanceReportFormatter.FormatCsv(matrix), Encoding.UTF8);
                Console.WriteLine($"[CSV] Exported matrix rows to: {csvPath}");
            }
            if (gateCheck && !matrix.KpiSummary.AllPassed)
            {
                Console.Error.WriteLine("[GATE FAIL] One or more Master Blueprint KPI gates failed.");
                return 2;
            }
            return 0;
        }

        var reports = HeadlessBalanceSimulator.RunAllHeroes(duration, seeds, baseSeed);
        Console.WriteLine();
        Console.WriteLine("Hero      | Seeds | AvgSurv(s) | Surv% | AvgLv | AvgKills |  AvgDPS  | PeakMob | TopSkill");
        Console.WriteLine("----------+-------+------------+-------+-------+----------+----------+---------+-------------------");

        var csv = new StringBuilder();
        csv.AppendLine("Hero,Seed,DurationSec,SurvivedSec,SurvivedFull,FinalLevel,TotalKills,TotalDamage,OverallDps,PeakMonsters,FinalHpPct,TopSkillId,TopSkillSharePct");
        foreach (var r in reports)
        {
            csv.AppendLine(string.Format(CultureInfo.InvariantCulture,
                "{0},{1},{2:F1},{3:F1},{4},{5},{6},{7:F1},{8:F1},{9},{10},{11},{12:F1}",
                r.HeroClass, r.Seed, r.SimulatedSeconds, r.SurvivedSeconds, r.SurvivedFullDuration,
                r.FinalLevel, r.TotalKills, r.TotalDamage, r.OverallDps, r.PeakActiveMonsters,
                r.FinalHpPercent, r.TopSkillId, r.TopSkillSharePercent));
        }

        CharacterClassType[] order = { CharacterClassType.Warrior, CharacterClassType.Ranger, CharacterClassType.Wizard };
        foreach (var cls in order)
        {
            var grp = reports.Where(x => x.HeroClass == cls).ToArray();
            float avgSurv = grp.Average(x => x.SurvivedSeconds);
            float survPct = grp.Count(x => x.SurvivedFullDuration) * 100f / grp.Length;
            double avgLv = grp.Average(x => x.FinalLevel);
            double avgKills = grp.Average(x => x.TotalKills);
            float avgDps = grp.Average(x => x.OverallDps);
            double avgPeak = grp.Average(x => x.PeakActiveMonsters);
            var topSkill = grp.GroupBy(x => x.TopSkillId).OrderByDescending(g => g.Count()).First().Key;

            Console.WriteLine(string.Format(CultureInfo.InvariantCulture,
                "{0,-9} | {1,5} | {2,10:F1} | {3,4:F0}% | {4,5:F1} | {5,8:F1} | {6,8:F1} | {7,7:F0} | {8}",
                cls, grp.Length, avgSurv, survPct, avgLv, avgKills, avgDps, avgPeak, topSkill));
        }

        if (!string.IsNullOrWhiteSpace(csvPath))
        {
            string dir = Path.GetDirectoryName(csvPath);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir)) Directory.CreateDirectory(dir);
            File.WriteAllText(csvPath, csv.ToString(), Encoding.UTF8);
            Console.WriteLine($"\n[CSV] Exported {reports.Length} rows to: {csvPath}");
        }

        Console.WriteLine();
        return 0;
    }
}
'@
    Set-Content -Path (Join-Path $tmpDir "Program.cs") -Value $programCs -Encoding UTF8

    $csproj = @"
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <OutputType>Exe</OutputType>
    <TargetFramework>$tfm</TargetFramework>
    <EnableDefaultCompileItems>false</EnableDefaultCompileItems>
    <NoWarn>CS0168;CS0219;CS0414;CS0649;CS1701;CS1702</NoWarn>
  </PropertyGroup>
  <ItemGroup>
    <Compile Include="Program.cs" />
    <Compile Include="$RepoRoot\Assets\src\HappyShoot.Domain\**\*.cs" />
  </ItemGroup>
</Project>
"@
    $csprojPath = Join-Path $tmpDir "HappyShoot.BalanceSim.csproj"
    Set-Content -Path $csprojPath -Value $csproj -Encoding UTF8

    $modeArg = if ($Matrix) { "matrix" } else { "v1" }
    $gateArg = if ($GateCheck) { "true" } else { "false" }
    $runArgs = @("run", "--project", $csprojPath, "--", $modeArg, "$DurationSeconds", "$Seeds", "$BaseSeed", $CsvOut, $gateArg, $ReportOut, $RepoRoot)
    & $dotnetExe @runArgs
    if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
}
finally {
    if (Test-Path $tmpDir) { Remove-Item -Recurse -Force $tmpDir -ErrorAction SilentlyContinue }
}

Write-Host "=== [Headless Balance Simulator] COMPLETED ===" -ForegroundColor Green
