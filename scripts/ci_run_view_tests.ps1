param(
    [string]$UnityEditorRoot = "S:\Unity\hub\6000.7.1f1\Editor",
    [string]$TestFilter = "",
    [string]$ResultsPath = "",
    [switch]$RequireUnityRunner
)

$ErrorActionPreference = "Stop"
$RepoRoot = (Resolve-Path (Join-Path $PSScriptRoot "..")).Path
Set-Location $RepoRoot

function Test-UnityProjectLocked {
    param([string]$ProjectPath)

    $lockFile = Join-Path $ProjectPath "Temp\UnityLockfile"
    if (-not (Test-Path $lockFile)) {
        return $false
    }

    $normTarget = $ProjectPath.Replace('/', '\').TrimEnd('\').ToLowerInvariant()
    try {
        $unityProcs = Get-CimInstance Win32_Process -Filter "Name='Unity.exe'" -ErrorAction SilentlyContinue
        foreach ($p in $unityProcs) {
            if ([string]::IsNullOrEmpty($p.CommandLine)) { continue }
            $cmdNorm = $p.CommandLine.Replace('/', '\').ToLowerInvariant()
            if ($cmdNorm.Contains($normTarget) -and (-not $cmdNorm.Contains("-batchmode"))) {
                return $true
            }
        }
    }
    catch {
        # Fallback to file share lock probe
    }

    try {
        $fs = [System.IO.File]::Open($lockFile, [System.IO.FileMode]::Open, [System.IO.FileAccess]::ReadWrite, [System.IO.FileShare]::None)
        $fs.Close()
        return $false
    }
    catch {
        return $true
    }
}

function Resolve-DotNetSdk {
    param([string]$EditorRoot)

    $sysDotnet = Get-Command dotnet -ErrorAction SilentlyContinue
    if ($sysDotnet) {
        $sdks = & $sysDotnet.Source --list-sdks 2>$null
        if ($LASTEXITCODE -eq 0 -and $sdks) {
            return $sysDotnet.Source
        }
    }

    $unityDotnet = Join-Path $EditorRoot "Data\DotNetSdk\dotnet.exe"
    if (Test-Path $unityDotnet) {
        return $unityDotnet
    }

    return $null
}

function Invoke-OfflineFourAssemblyCompileCheck {
    param(
        [string]$ProjectRoot,
        [string]$EditorRoot
    )

    Write-Host "=== [View CI Fallback] Offline 4-Assembly Integrated Compile Verification ===" -ForegroundColor Cyan

    $dotnetExe = Resolve-DotNetSdk -EditorRoot $EditorRoot
    if (-not $dotnetExe) {
        Write-Host "[FAIL] No .NET SDK found (checked PATH and $EditorRoot)." -ForegroundColor Red
        return 1
    }

    $sdkVersion = (& $dotnetExe --list-sdks | Select-Object -Last 1).Split(' ')[0]
    $majorVer = $sdkVersion.Split('.')[0]
    $tfm = "net$majorVer.0"

    $nunitDll = Join-Path $EditorRoot "Data\Resources\PackageManager\BuiltInPackages\com.unity.ext.nunit\net472\unity-custom\nunit.framework.dll"
    $unityManagedDir = Join-Path $EditorRoot "Data\Managed\UnityEngine"
    $scriptAsmDir = Join-Path $ProjectRoot "Library\ScriptAssemblies"

    if (-not (Test-Path $unityManagedDir)) {
        Write-Host "[FAIL] Unity Managed directory not found: $unityManagedDir" -ForegroundColor Red
        return 1
    }
    if (-not (Test-Path $scriptAsmDir)) {
        Write-Host "[FAIL] Library/ScriptAssemblies not found: $scriptAsmDir" -ForegroundColor Red
        return 1
    }

    $refList = New-Object System.Collections.Generic.List[string]
    $seenNames = New-Object System.Collections.Generic.HashSet[string]([System.StringComparer]::OrdinalIgnoreCase)

    $addRef = {
        param([string]$dllPath)
        if (-not (Test-Path $dllPath)) { return }
        $asmName = [System.IO.Path]::GetFileNameWithoutExtension($dllPath)
        if ($seenNames.Add($asmName)) {
            $refList.Add($dllPath)
        }
    }

    # Modular UnityEngine & UnityEditor DLLs
    Get-ChildItem -Path $unityManagedDir -Filter "UnityEngine*Module.dll" | ForEach-Object { & $addRef $_.FullName }
    Get-ChildItem -Path $unityManagedDir -Filter "UnityEditor*Module.dll" | ForEach-Object { & $addRef $_.FullName }
    & $addRef (Join-Path $unityManagedDir "UnityEngine.dll")
    & $addRef (Join-Path $unityManagedDir "UnityEditor.dll")
    & $addRef (Join-Path $EditorRoot "Data\Managed\UnityEditor.Graphs.dll")

    # Package runtime assemblies from Library/ScriptAssemblies (excluding HappyShoot, Assembly-CSharp, and *.Editor.dll like Unity.TextMeshPro.Editor)
    Get-ChildItem -Path $scriptAsmDir -Filter "Unity*.dll" | ForEach-Object {
        if ($_.Name -notmatch "^(HappyShoot|Assembly-CSharp)" -and $_.Name -notmatch "\.Editor\.dll$") {
            & $addRef $_.FullName
        }
    }

    if (Test-Path $nunitDll) {
        & $addRef $nunitDll
    }

    $refXml = ($refList | ForEach-Object {
        $name = [System.IO.Path]::GetFileNameWithoutExtension($_)
        "    <Reference Include=`"$name`"><HintPath>$_</HintPath></Reference>"
    }) -join "`n"

    $tmpDir = Join-Path ([System.IO.Path]::GetTempPath()) ("hs_view_compile_" + [Guid]::NewGuid().ToString("N"))
    New-Item -ItemType Directory -Path $tmpDir -Force | Out-Null

    try {
        $csproj = @"
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>$tfm</TargetFramework>
    <EnableDefaultCompileItems>false</EnableDefaultCompileItems>
    <DefineConstants>UNITY_EDITOR;UNITY_INCLUDE_TESTS;ENABLE_INPUT_SYSTEM</DefineConstants>
    <NoWarn>CS0168;CS0219;CS0414;CS0618;CS0649;CS1701;CS1702</NoWarn>
  </PropertyGroup>
  <ItemGroup>
$refXml
  </ItemGroup>
  <ItemGroup>
    <Compile Include="$ProjectRoot\Assets\src\HappyShoot.Domain\**\*.cs" />
    <Compile Include="$ProjectRoot\Assets\src\HappyShoot.View\**\*.cs" />
    <Compile Include="$ProjectRoot\Assets\tests\HappyShoot.Domain.Tests\**\*.cs" />
    <Compile Include="$ProjectRoot\Assets\tests\HappyShoot.View.Tests\**\*.cs" />
  </ItemGroup>
</Project>
"@
        $csprojPath = Join-Path $tmpDir "HappyShoot.AllAssemblies.CompileCheck.csproj"
        Set-Content -Path $csprojPath -Value $csproj -Encoding UTF8

        & $dotnetExe build $csprojPath --nologo -v minimal | Out-Host
        $buildExit = $LASTEXITCODE
        if ($buildExit -ne 0) {
            Write-Host "[FAIL] Offline 4-Assembly Integrated Compile Check FAILED (exit $buildExit)." -ForegroundColor Red
            return [int]$buildExit
        }

        Write-Host "[PASS] Offline 4-Assembly Integrated Compile Check PASSED (0 errors: Domain + View + Domain.Tests + View.Tests)." -ForegroundColor Green
        Write-Host "[INFO] To execute View runtime tests: run 'Window > General > Test Runner > EditMode' inside Unity, or close Unity Editor and re-run scripts/ci_run_view_tests.ps1." -ForegroundColor Cyan
        return 0
    }
    finally {
        if (Test-Path $tmpDir) { Remove-Item -Recurse -Force $tmpDir -ErrorAction SilentlyContinue }
    }
}

Write-Host "=== [Unity EditMode CI] HappyShoot Domain + View Test Suite ===" -ForegroundColor Cyan

if (Test-UnityProjectLocked -ProjectPath $RepoRoot) {
    Write-Host "[WARN] Unity Editor is currently open (Temp/UnityLockfile active). Skipping Batchmode EditMode runner to avoid lock conflict." -ForegroundColor Yellow
    if ($RequireUnityRunner) {
        Write-Host "[FAIL] -RequireUnityRunner was specified. Please close Unity Editor and re-run." -ForegroundColor Red
        exit 2
    }

    $compileExit = Invoke-OfflineFourAssemblyCompileCheck -ProjectRoot $RepoRoot -EditorRoot $UnityEditorRoot
    exit $compileExit
}

$unityExe = Join-Path $UnityEditorRoot "Unity.exe"
if (-not (Test-Path $unityExe)) {
    Write-Host "[FAIL] Unity Editor executable not found: $unityExe" -ForegroundColor Red
    exit 1
}

$tmpWork = Join-Path ([System.IO.Path]::GetTempPath()) ("hs_unity_editmode_" + [Guid]::NewGuid().ToString("N"))
New-Item -ItemType Directory -Path $tmpWork -Force | Out-Null

$keepXml = -not [string]::IsNullOrWhiteSpace($ResultsPath)
$xmlPath = if ($keepXml) { $ResultsPath } else { Join-Path $tmpWork "editmode-results.xml" }
$logPath = Join-Path $tmpWork "unity-editmode.log"

$unityArgs = @(
    "-batchmode",
    "-nographics",
    "-projectPath", $RepoRoot,
    "-runTests",
    "-testPlatform", "EditMode",
    "-testResults", $xmlPath,
    "-logFile", $logPath
)
if (-not [string]::IsNullOrWhiteSpace($TestFilter)) {
    $unityArgs += @("-testFilter", $TestFilter)
}

try {
    Write-Host "Running Unity 6 Batchmode EditMode tests..." -ForegroundColor Cyan
    $proc = Start-Process -FilePath $unityExe -ArgumentList $unityArgs -NoNewWindow -Wait -PassThru
    $unityExit = $proc.ExitCode

    $compileErrors = @()
    if (Test-Path $logPath) {
        $compileErrors = @(Select-String -Path $logPath -Pattern "error CS\d+:" -ErrorAction SilentlyContinue)
    }
    if ($compileErrors.Count -gt 0) {
        Write-Host "[FAIL] Unity C# compile error(s) detected in batchmode log:" -ForegroundColor Red
        $compileErrors | Select-Object -First 20 | ForEach-Object { Write-Host "  $($_.Line.Trim())" -ForegroundColor Red }
        exit 1
    }

    if (-not (Test-Path $xmlPath)) {
        Write-Host "[FAIL] Unity EditMode test results XML was not generated (exit code: $unityExit)." -ForegroundColor Red
        if (Test-Path $logPath) {
            Write-Host "--- Tail of Unity log ---" -ForegroundColor Yellow
            Get-Content $logPath -Tail 40
        }
        exit 1
    }

    [xml]$doc = Get-Content -Path $xmlPath -Raw
    $run = $doc.'test-run'
    $total = [int]$run.total
    $passed = [int]$run.passed
    $failed = [int]$run.failed
    $skipped = [int]$run.skipped
    $duration = $run.duration

    Write-Host ""
    Write-Host "[Unity EditMode] Total: $total | Passed: $passed | Failed: $failed | Skipped: $skipped | Duration: ${duration}s" -ForegroundColor $(if ($failed -eq 0 -and $total -gt 0) { "Green" } else { "Red" })

    $assemblies = $doc.SelectNodes("//test-suite[@type='Assembly']")
    foreach ($asm in $assemblies) {
        Write-Host "  - $($asm.name): Total=$($asm.total), Passed=$($asm.passed), Failed=$($asm.failed), Skipped=$($asm.skipped)"
    }

    $failedCases = $doc.SelectNodes("//test-case[@result='Failed']")
    if ($failedCases.Count -gt 0) {
        Write-Host "`n[FAIL] Failed test cases:" -ForegroundColor Red
        foreach ($fc in $failedCases) {
            $msg = $fc.failure.message.'#cdata-section'
            if (-not $msg) { $msg = $fc.failure.message.InnerText }
            Write-Host "  [FAIL] $($fc.fullname): $msg" -ForegroundColor Red
        }
    }

    if ($unityExit -ne 0 -or $failed -gt 0 -or $total -le 0) {
        Write-Host "[FAIL] Unity EditMode suite failed (UnityExit=$unityExit, Failed=$failed, Total=$total)." -ForegroundColor Red
        exit 1
    }

    Write-Host "=== [Unity EditMode CI] ALL TESTS PASSED ===" -ForegroundColor Green
    exit 0
}
finally {
    if (Test-Path $tmpWork) { Remove-Item -Recurse -Force $tmpWork -ErrorAction SilentlyContinue }
}
