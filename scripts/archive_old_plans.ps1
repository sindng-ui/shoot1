param(
    [int]$Days = 7,
    [switch]$DryRun
)

$ErrorActionPreference = "Stop"
$RepoRoot = (Resolve-Path (Join-Path $PSScriptRoot "..")).Path
Set-Location $RepoRoot

$docsDir = Join-Path $RepoRoot "docs"
$historyDir = Join-Path $docsDir "history"

if (-not (Test-Path $docsDir)) {
    Write-Host "[FAIL] docs/ directory not found at $docsDir" -ForegroundColor Red
    exit 1
}

$cutoffDate = (Get-Date).Date.AddDays(-$Days)
$candidates = @(
    Get-ChildItem -Path $docsDir -File -Filter "*.md" |
    Where-Object { $_.Name -imatch "plan" } |
    Sort-Object Name
)

$archivable = @()
foreach ($file in $candidates) {
    $docDate = $file.LastWriteTime.Date
    if ($file.Name -match "(\d{4}-\d{2}-\d{2})") {
        try {
            $docDate = [datetime]::ParseExact($Matches[1], "yyyy-MM-dd", [System.Globalization.CultureInfo]::InvariantCulture).Date
        }
        catch {
            $docDate = $file.LastWriteTime.Date
        }
    }

    if ($docDate -le $cutoffDate) {
        $archivable += [PSCustomObject]@{
            File    = $file
            DocDate = $docDate.ToString("yyyy-MM-dd")
            RelSrc  = "docs/$($file.Name)"
            RelDst  = "docs/history/$($file.Name)"
        }
    }
}

Write-Host "=== Plan Archive Check (Days=$Days, Cutoff<=$($cutoffDate.ToString('yyyy-MM-dd')), DryRun=$DryRun) ===" -ForegroundColor Cyan

if ($archivable.Count -eq 0) {
    Write-Host "[PASS] 0 archivable plan files found in docs/ root." -ForegroundColor Green
    exit 0
}

foreach ($item in $archivable) {
    Write-Host "  - [$($item.DocDate)] $($item.RelSrc) -> $($item.RelDst)"
}

if ($DryRun) {
    Write-Host "[INFO] DryRun complete. $($archivable.Count) plan file(s) eligible for archiving." -ForegroundColor Yellow
    exit 0
}

if (-not (Test-Path $historyDir)) {
    New-Item -ItemType Directory -Path $historyDir -Force | Out-Null
}

$gitCmd = Get-Command git -ErrorAction SilentlyContinue
$movedCount = 0
foreach ($item in $archivable) {
    $dstFull = Join-Path $historyDir $item.File.Name
    if (Test-Path $dstFull) {
        Write-Host "[FAIL] Destination already exists: $($item.RelDst)" -ForegroundColor Red
        exit 1
    }

    $usedGitMv = $false
    if ($gitCmd) {
        & $gitCmd.Source ls-files --error-unmatch $item.RelSrc *> $null
        if ($LASTEXITCODE -eq 0) {
            & $gitCmd.Source mv $item.RelSrc $item.RelDst
            if ($LASTEXITCODE -ne 0) {
                Write-Host "[FAIL] git mv failed for $($item.RelSrc)" -ForegroundColor Red
                exit 1
            }
            $usedGitMv = $true
        }
    }

    if (-not $usedGitMv) {
        Move-Item -Path $item.File.FullName -Destination $dstFull
    }
    $movedCount++
}

Write-Host "[PASS] Archived $movedCount plan file(s) to docs/history/." -ForegroundColor Green
Write-Host "[INFO] Remember to update docs/app_map/DOCS_AND_HISTORY_MAP.md links and run scripts/check_app_map.ps1." -ForegroundColor Cyan
exit 0
