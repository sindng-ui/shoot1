param(
    [string]$UnityEditorRoot = "S:\Unity\hub\6000.7.1f1\Editor",
    [switch]$StrictHygiene
)

$ErrorActionPreference = "Stop"
$RepoRoot = (Resolve-Path (Join-Path $PSScriptRoot "..")).Path
Set-Location $RepoRoot

Write-Host "=== [Fast-Track CI] 1/2 Static Architecture & Hygiene Guardrails ===" -ForegroundColor Cyan

# 1. File line-count guardrail: EVERY .cs file under Assets/ must be <= 500 lines
$overLimit = Get-ChildItem -Path "Assets" -Recurse -Filter "*.cs" | ForEach-Object {
    $lineCount = (Get-Content $_.FullName).Count
    if ($lineCount -gt 500) {
        [PSCustomObject]@{ Lines = $lineCount; Path = $_.FullName.Replace($RepoRoot + '\', '') }
    }
}
if ($overLimit) {
    Write-Host "[FAIL] C# file(s) exceed 500-line limit:" -ForegroundColor Red
    $overLimit | Format-Table -AutoSize
    exit 1
}
Write-Host "[PASS] All C# files under Assets/ are <= 500 lines." -ForegroundColor Green

# 2. View combat leak guardrail (excluding DevCheatButtonHelper.cs)
$leaks = Get-ChildItem -Path "Assets\src\HappyShoot.View" -Recurse -Filter "*.cs" |
    Where-Object { $_.Name -ne "DevCheatButtonHelper.cs" } |
    Select-String -Pattern "CombatHitResolver\.ResolveHit|\.TakeDamage\(|\.ApplyBurn\(|\.ApplyChill\(|\.ApplyFreeze\(|\.ApplyShock\("
if ($leaks) {
    Write-Host "[FAIL] View layer combat mutation leak(s) detected:" -ForegroundColor Red
    $leaks | ForEach-Object { Write-Host "  $($_.Path):$($_.LineNumber): $($_.Line.Trim())" }
    exit 1
}
Write-Host "[PASS] 0 View combat/status leaks." -ForegroundColor Green

# 3. Zero-Blur UI guardrail
$blurs = Get-ChildItem -Path "Assets\src\HappyShoot.View\UI" -Recurse -Filter "*.cs" |
    Select-String -Pattern "GaussianBlur|BackdropBlur|TranslucentImage|UIBlur|UniversalBlur"
if ($blurs) {
    Write-Host "[FAIL] Prohibited UI Blur usage detected:" -ForegroundColor Red
    $blurs | ForEach-Object { Write-Host "  $($_.Path):$($_.LineNumber): $($_.Line.Trim())" }
    exit 1
}
Write-Host "[PASS] 0 UI Blur components." -ForegroundColor Green

# 4. Empty / 1-line stub .cs file guardrail under Assets/src/ (Always FAIL since Stage 1)
$emptyStubs = @()
Get-ChildItem -Path "Assets\src" -Recurse -Filter "*.cs" | ForEach-Object {
    $rawLines = @(Get-Content $_.FullName)
    $nonEmpty = @($rawLines | Where-Object { -not [string]::IsNullOrWhiteSpace($_) })
    $joined = $rawLines -join "`n"
    $isStub = ($nonEmpty.Count -le 1) -or ($rawLines.Count -le 2 -and ($joined -notmatch "\b(class|struct|enum|interface|record)\b"))
    if ($isStub) {
        $emptyStubs += $_.FullName.Replace($RepoRoot + '\', '')
    }
}
if ($emptyStubs.Count -gt 0) {
    Write-Host "[FAIL] Empty/1-line stub .cs file(s) detected:" -ForegroundColor Red
    $emptyStubs | ForEach-Object { Write-Host "  $_" }
    exit 1
}
Write-Host "[PASS] 0 empty stub .cs files." -ForegroundColor Green

# 5. Duplicate Assets/Config/skill_configs.json SSOT guardrail (Always FAIL since Stage 1)
if (Test-Path "Assets\Config\skill_configs.json") {
    Write-Host "[FAIL] Duplicate config detected: Assets\Config\skill_configs.json (SSOT is Assets\Resources\Config\skill_configs.json)." -ForegroundColor Red
    exit 1
}
Write-Host "[PASS] 0 duplicate skill_configs.json files (SSOT clean)." -ForegroundColor Green

# 6. Standardized Resources/ path guardrail (Always FAIL since Stage 2)
$legacyResourceIssues = @()
if (Test-Path "Assets\Resources\Resources") { $legacyResourceIssues += "Legacy folder exists: Assets\Resources\Resources (use Assets\Resources\Drops)" }
if (Test-Path "Assets\Resources\Vfx\Phase11B") { $legacyResourceIssues += "Legacy folder exists: Assets\Resources\Vfx\Phase11B (use Assets\Resources\Vfx\Battle)" }
if (Test-Path "Assets\Resources\Monsters\DarkNight") { $legacyResourceIssues += "Legacy folder exists: Assets\Resources\Monsters\DarkNight (use Assets\Resources\Monsters\DarkKnight)" }
if (Test-Path "Assets\Resources") {
    $lowerSkills = Get-ChildItem -Path "Assets\Resources" -Directory | Where-Object { $_.Name -ceq "skills" }
    if ($lowerSkills) { $legacyResourceIssues += "Legacy lowercase folder exists: Assets\Resources\skills (use Assets\Resources\Skills)" }
}
$legacyCodeRefs = @()
foreach ($scanDir in @("Assets\src", "Assets\Editor")) {
    if (Test-Path $scanDir) {
        $legacyCodeRefs += Get-ChildItem -Path $scanDir -Recurse -Filter "*.cs" |
            Select-String -CaseSensitive -Pattern 'Resources/Resources|"Resources/|Vfx/Phase11B|Monsters/DarkNight|"skills/|Resources/skills'
    }
}
foreach ($hit in $legacyCodeRefs) {
    $legacyResourceIssues += "Legacy path ref: $($hit.Path.Replace($RepoRoot + '\', '')):$($hit.LineNumber): $($hit.Line.Trim())"
}
if ($legacyResourceIssues.Count -gt 0) {
    Write-Host "[FAIL] Non-standard legacy Resources/ path(s) detected:" -ForegroundColor Red
    $legacyResourceIssues | ForEach-Object { Write-Host "  $_" }
    exit 1
}
Write-Host "[PASS] 0 legacy non-standard Resources/ paths (Drops/Skills/Vfx/Battle/DarkKnight clean)." -ForegroundColor Green

# 7. Stage 5 legacy 11 individual skill manager deletion guardrail
$legacySkillManagers = @(
    "FireballSkillManagerView.cs",
    "MeteorStrikeManagerView.cs",
    "BlizzardManagerView.cs",
    "GlacialCataclysmManagerView.cs",
    "ArrowRainManagerView.cs",
    "WindGlaiveManagerView.cs",
    "BloodEaterManagerView.cs",
    "GroundStompManagerView.cs",
    "WhirlwindManagerView.cs",
    "MagicSkillManagerView.cs",
    "StormBowManagerView.cs"
)
$foundLegacyManagers = Get-ChildItem -Path "Assets\src\HappyShoot.View" -Recurse -Filter "*.cs" |
    Where-Object { $legacySkillManagers -contains $_.Name }
if ($foundLegacyManagers) {
    Write-Host "[FAIL] Legacy individual skill manager file(s) re-introduced (use unified 4 VFX renderers + SkillFieldSimulation):" -ForegroundColor Red
    $foundLegacyManagers | ForEach-Object { Write-Host "  $($_.FullName.Replace($RepoRoot + '\', ''))" }
    exit 1
}
Write-Host "[PASS] 0 legacy individual skill manager Views (Stage 5 4-archetype VFX pipeline intact)." -ForegroundColor Green

# 8. APP_MAP.md lightweight hub guardrail (must stay <= 250 lines and <= 15 KB)
$appMapPath = Join-Path $RepoRoot "APP_MAP.md"
if (-not (Test-Path $appMapPath)) {
    Write-Host "[FAIL] APP_MAP.md not found at repo root." -ForegroundColor Red
    exit 1
}
$appMapLines = (Get-Content $appMapPath).Count
$appMapBytes = (Get-Item $appMapPath).Length
if ($appMapLines -gt 250 -or $appMapBytes -gt 15360) {
    Write-Host "[FAIL] APP_MAP.md exceeded lightweight hub budget (lines=$appMapLines/250, bytes=$appMapBytes/15360). Move details into docs/app_map/ category maps." -ForegroundColor Red
    exit 1
}
Write-Host "[PASS] APP_MAP.md lightweight hub check ($appMapLines lines, $appMapBytes bytes <= 15 KB)." -ForegroundColor Green

Write-Host "=== [Fast-Track CI] 2/2 Pure C# Domain NUnit Test Suite ===" -ForegroundColor Cyan

# Resolve dotnet SDK (prefer system SDK if available, else Unity bundled DotNetSdk)
$dotnetExe = $null
$sysDotnet = Get-Command dotnet -ErrorAction SilentlyContinue
if ($sysDotnet) {
    $sdks = & $sysDotnet.Source --list-sdks 2>$null
    if ($LASTEXITCODE -eq 0 -and $sdks) {
        $dotnetExe = $sysDotnet.Source
    }
}
if (-not $dotnetExe) {
    $unityDotnet = Join-Path $UnityEditorRoot "Data\DotNetSdk\dotnet.exe"
    if (Test-Path $unityDotnet) {
        $dotnetExe = $unityDotnet
    }
}
if (-not $dotnetExe) {
    Write-Host "[FAIL] No .NET SDK found (checked PATH and $UnityEditorRoot)." -ForegroundColor Red
    exit 1
}

$sdkVersion = (& $dotnetExe --list-sdks | Select-Object -Last 1).Split(' ')[0]
$majorVer = $sdkVersion.Split('.')[0]
$tfm = "net$majorVer.0"
$nunitDll = Join-Path $UnityEditorRoot "Data\Resources\PackageManager\BuiltInPackages\com.unity.ext.nunit\net472\unity-custom\nunit.framework.dll"

$tmpDir = Join-Path ([System.IO.Path]::GetTempPath()) ("hs_domain_ci_" + [Guid]::NewGuid().ToString("N"))
New-Item -ItemType Directory -Path $tmpDir -Force | Out-Null

try {
    if (Test-Path $nunitDll) {
        # Offline zero-NuGet fast runner using Unity's bundled nunit.framework.dll
        $runnerCs = @'
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;

internal static class FastNUnitRunner
{
    public static int Main()
    {
        var asm = typeof(FastNUnitRunner).Assembly;
        var fixtures = asm.GetTypes()
            .Where(t => t.IsClass && !t.IsAbstract && t.GetCustomAttributes(typeof(TestFixtureAttribute), true).Length > 0)
            .OrderBy(t => t.FullName)
            .ToList();

        int passed = 0, failed = 0, skipped = 0;
        var failures = new List<string>();

        foreach (var fixture in fixtures)
        {
            var instance = Activator.CreateInstance(fixture);
            var methods = fixture.GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static);
            var oneTimeSetUps = methods.Where(m => m.GetCustomAttributes(typeof(OneTimeSetUpAttribute), true).Length > 0).ToList();
            var oneTimeTearDowns = methods.Where(m => m.GetCustomAttributes(typeof(OneTimeTearDownAttribute), true).Length > 0).ToList();
            var setUps = methods.Where(m => m.GetCustomAttributes(typeof(SetUpAttribute), true).Length > 0).ToList();
            var tearDowns = methods.Where(m => m.GetCustomAttributes(typeof(TearDownAttribute), true).Length > 0).ToList();
            var tests = methods.Where(m =>
                m.GetCustomAttributes(typeof(TestAttribute), true).Length > 0 ||
                m.GetCustomAttributes(typeof(TestCaseAttribute), true).Length > 0)
                .OrderBy(m => m.Name)
                .ToList();

            foreach (var m in oneTimeSetUps) m.Invoke(m.IsStatic ? null : instance, null);

            foreach (var test in tests)
            {
                if (test.GetCustomAttributes(typeof(IgnoreAttribute), true).Length > 0)
                {
                    skipped++;
                    continue;
                }

                var testCases = test.GetCustomAttributes(typeof(TestCaseAttribute), true).Cast<TestCaseAttribute>().ToList();
                var argSets = testCases.Count > 0 ? testCases.Select(tc => tc.Arguments).ToList() : new List<object[]> { null };

                foreach (var args in argSets)
                {
                    try
                    {
                        foreach (var s in setUps) s.Invoke(s.IsStatic ? null : instance, null);
                        test.Invoke(test.IsStatic ? null : instance, args);
                        foreach (var td in tearDowns) td.Invoke(td.IsStatic ? null : instance, null);
                        passed++;
                    }
                    catch (TargetInvocationException tie)
                    {
                        failed++;
                        failures.Add($"[FAIL] {fixture.Name}.{test.Name}: {tie.InnerException?.Message}");
                    }
                    catch (Exception ex)
                    {
                        failed++;
                        failures.Add($"[FAIL] {fixture.Name}.{test.Name}: {ex.Message}");
                    }
                }
            }

            foreach (var m in oneTimeTearDowns) m.Invoke(m.IsStatic ? null : instance, null);
        }

        Console.WriteLine($"[FastNUnitRunner] Total: {passed + failed + skipped} | Passed: {passed} | Failed: {failed} | Skipped: {skipped}");
        foreach (var f in failures) Console.Error.WriteLine(f);
        return failed == 0 ? 0 : 1;
    }
}
'@
        Set-Content -Path (Join-Path $tmpDir "Program.cs") -Value $runnerCs -Encoding UTF8

        $csproj = @"
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <OutputType>Exe</OutputType>
    <TargetFramework>$tfm</TargetFramework>
    <EnableDefaultCompileItems>false</EnableDefaultCompileItems>
    <NoWarn>CS0168;CS0219;CS0414;CS0649;CS1701;CS1702</NoWarn>
  </PropertyGroup>
  <ItemGroup>
    <Reference Include="nunit.framework">
      <HintPath>$nunitDll</HintPath>
    </Reference>
  </ItemGroup>
  <ItemGroup>
    <Compile Include="Program.cs" />
    <Compile Include="$RepoRoot\Assets\src\HappyShoot.Domain\**\*.cs" />
    <Compile Include="$RepoRoot\Assets\tests\HappyShoot.Domain.Tests\**\*.cs" />
  </ItemGroup>
</Project>
"@
        $csprojPath = Join-Path $tmpDir "HappyShoot.Domain.FastTests.csproj"
        Set-Content -Path $csprojPath -Value $csproj -Encoding UTF8
        & $dotnetExe run --project $csprojPath --nologo
        if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
    }
    else {
        $csproj = @"
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>$tfm</TargetFramework>
    <IsPackable>false</IsPackable>
    <EnableDefaultCompileItems>false</EnableDefaultCompileItems>
    <NoWarn>CS0168;CS0219;CS0414;CS0649</NoWarn>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="Microsoft.NET.Test.Sdk" Version="17.11.1" />
    <PackageReference Include="NUnit" Version="3.14.0" />
    <PackageReference Include="NUnit3TestAdapter" Version="4.6.0" />
  </ItemGroup>
  <ItemGroup>
    <Compile Include="$RepoRoot\Assets\src\HappyShoot.Domain\**\*.cs" />
    <Compile Include="$RepoRoot\Assets\tests\HappyShoot.Domain.Tests\**\*.cs" />
  </ItemGroup>
</Project>
"@
        $csprojPath = Join-Path $tmpDir "HappyShoot.Domain.Tests.csproj"
        Set-Content -Path $csprojPath -Value $csproj -Encoding UTF8
        & $dotnetExe test $csprojPath --verbosity normal
        if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
    }
}
finally {
    if (Test-Path $tmpDir) { Remove-Item -Recurse -Force $tmpDir -ErrorAction SilentlyContinue }
}

Write-Host "=== [Fast-Track CI] ALL CHECKS PASSED ===" -ForegroundColor Green
