$ErrorActionPreference = "Stop"
$RepoRoot = (Resolve-Path (Join-Path $PSScriptRoot "..")).Path
Set-Location $RepoRoot

$sw = [System.Diagnostics.Stopwatch]::StartNew()

$HubMaxLines = 120
$HubMaxBytes = 12288 # 12 KB
$SubMaxLines = 150
$SubMaxBytes = 30720 # 30 KB

$errors = New-Object System.Collections.Generic.List[string]
$stats = New-Object System.Collections.Generic.List[object]

$hubRel = "APP_MAP.md"
$hubAbs = Join-Path $RepoRoot $hubRel
$subDirAbs = Join-Path $RepoRoot "docs\app_map"

if (-not (Test-Path $hubAbs)) {
    Write-Host "[FAIL] Root APP_MAP.md not found at $hubAbs" -ForegroundColor Red
    exit 1
}

$subFiles = @()
if (Test-Path $subDirAbs) {
    $subFiles = @(
        Get-ChildItem -Path $subDirAbs -File -Filter "*.md" |
        Sort-Object Name |
        ForEach-Object { "docs/app_map/$($_.Name)" }
    )
}

if ($subFiles.Count -eq 0) {
    $errors.Add("[Structure] No sub-map *.md files found under docs/app_map/.")
}

function Get-RelativeLinks {
    param([string]$Markdown)

    $links = New-Object System.Collections.Generic.List[string]
    $fileUriHits = New-Object System.Collections.Generic.List[string]
    $inFence = $false
    $lineNo = 0

    foreach ($rawLine in ($Markdown -split "`r?`n")) {
        $lineNo++
        if ($rawLine -match '^\s*```') {
            $inFence = -not $inFence
            continue
        }
        if ($inFence) { continue }

        # Strip inline code spans before inspecting markdown links
        $cleanLine = [regex]::Replace($rawLine, '`[^`]*`', '')

        if ($cleanLine -match 'file:///') {
            $fileUriHits.Add("L${lineNo}: $($rawLine.Trim())")
        }

        foreach ($m in [regex]::Matches($cleanLine, '\[[^\]]+\]\(([^)]+)\)')) {
            $rawTarget = $m.Groups[1].Value.Trim()
            if ([string]::IsNullOrWhiteSpace($rawTarget)) { continue }
            if ($rawTarget -match '^(https?://|mailto:|#)') { continue }
            if ($rawTarget -match '^file:///') { continue }

            $targetPath = ($rawTarget -split '#', 2)[0].Trim()
            if (-not [string]::IsNullOrWhiteSpace($targetPath)) {
                $links.Add($targetPath)
            }
        }
    }

    return [PSCustomObject]@{
        Links       = $links
        FileUriHits = $fileUriHits
    }
}

$allMapRels = @($hubRel) + $subFiles
$hubLinkedSubs = New-Object System.Collections.Generic.HashSet[string]([System.StringComparer]::OrdinalIgnoreCase)
$combinedTextBuilder = New-Object System.Text.StringBuilder
$hubNormFull = [System.IO.Path]::GetFullPath($hubAbs)

foreach ($mapRel in $allMapRels) {
    $mapAbs = Join-Path $RepoRoot ($mapRel -replace '/', '\')
    $content = [System.IO.File]::ReadAllText($mapAbs, [System.Text.Encoding]::UTF8)
    [void]$combinedTextBuilder.AppendLine($content)

    $bytes = (Get-Item $mapAbs).Length
    $lines = ($content -split "`r?`n").Count
    if ($content.EndsWith("`n")) { $lines-- }

    $isHub = ($mapRel -eq $hubRel)
    $maxLines = if ($isHub) { $HubMaxLines } else { $SubMaxLines }
    $maxBytes = if ($isHub) { $HubMaxBytes } else { $SubMaxBytes }
    $okSize = ($lines -le $maxLines -and $bytes -le $maxBytes)

    $stats.Add([PSCustomObject]@{
        File   = $mapRel
        Lines  = $lines
        Bytes  = $bytes
        MaxKB  = [math]::Round($maxBytes / 1024.0, 0)
        MaxLn  = $maxLines
        Status = if ($okSize) { "OK" } else { "OVER" }
    })

    if ($bytes -gt $maxBytes) {
        $kbVal = [math]::Round($bytes / 1024.0, 1)
        $maxKbVal = [math]::Round($maxBytes / 1024.0, 0)
        $errors.Add("[Size] ${mapRel}: ${kbVal} KB > ${maxKbVal} KB limit")
    }
    if ($lines -gt $maxLines) {
        $errors.Add("[Lines] ${mapRel}: ${lines} lines > ${maxLines} lines limit")
    }

    $parsed = Get-RelativeLinks -Markdown $content
    foreach ($hit in $parsed.FileUriHits) {
        $errors.Add("[Hardcoded file:///] ${mapRel} (${hit})")
    }

    $mapDir = Split-Path $mapAbs -Parent
    $hasBacklink = $false
    foreach ($target in $parsed.Links) {
        $resolved = [System.IO.Path]::GetFullPath((Join-Path $mapDir ($target -replace '/', '\')))
        if (-not (Test-Path $resolved)) {
            $errors.Add("[Broken Link] ${mapRel} -> ${target}")
            continue
        }

        if ($isHub) {
            $relFromRoot = $resolved.Substring($RepoRoot.Length).TrimStart('\') -replace '\\', '/'
            if ($relFromRoot -like "docs/app_map/*.md") {
                [void]$hubLinkedSubs.Add($relFromRoot)
            }
        }
        else {
            if ([string]::Equals($resolved, $hubNormFull, [System.StringComparison]::OrdinalIgnoreCase)) {
                $hasBacklink = $true
            }
        }
    }

    if (-not $isHub -and -not $hasBacklink) {
        $errors.Add("[Missing Backlink] ${mapRel} must link back to ../../APP_MAP.md")
    }
}

# Orphan sub-map check
foreach ($subRel in $subFiles) {
    if (-not $hubLinkedSubs.Contains($subRel)) {
        $errors.Add("[Orphan Sub-Map] Not linked from APP_MAP.md: ${subRel}")
    }
}

# Infrastructure, tools, shaders, workflows, skills & guardrails coverage check
$combinedMapText = $combinedTextBuilder.ToString()
$coverageTargets = New-Object System.Collections.Generic.List[string]

$scanSpecs = @(
    @{ Dir = "Assets\Editor"; Filter = "*.cs"; Recurse = $true },
    @{ Dir = "scripts"; Filter = "*"; Recurse = $false },
    @{ Dir = "Assets\Resources\Shaders"; Filter = "*.shader"; Recurse = $false },
    @{ Dir = ".github\workflows"; Filter = "*.yml"; Recurse = $false },
    @{ Dir = ".agents\skills"; Filter = "SKILL.md"; Recurse = $true },
    @{ Dir = "important"; Filter = "*.md"; Recurse = $false }
)

foreach ($spec in $scanSpecs) {
    $scanAbs = Join-Path $RepoRoot $spec.Dir
    if (-not (Test-Path $scanAbs)) { continue }
    $items = if ($spec.Recurse) {
        Get-ChildItem -Path $scanAbs -File -Filter $spec.Filter -Recurse
    } else {
        Get-ChildItem -Path $scanAbs -File -Filter $spec.Filter
    }
    foreach ($it in $items) {
        $rel = $it.FullName.Substring($RepoRoot.Length).TrimStart('\') -replace '\\', '/'
        $coverageTargets.Add($rel)
    }
}

foreach ($relPath in $coverageTargets) {
    $fileName = [System.IO.Path]::GetFileName($relPath)
    $found = $combinedMapText.Contains($relPath) -or $combinedMapText.Contains($fileName)
    if (-not $found) {
        $errors.Add("[Missing Coverage] Unregistered infra/tool file: ${relPath}")
    }
}

$sw.Stop()

Write-Host "=== HappyShoot APP_MAP 2-Depth Integrity Check ===" -ForegroundColor Cyan
foreach ($s in $stats) {
    $kbStr = ("{0:F1} KB" -f ($s.Bytes / 1024.0)).PadLeft(8)
    $lnStr = ("{0} lines" -f $s.Lines).PadLeft(10)
    $limStr = "(<= $($s.MaxLn)L / $($s.MaxKB)KB)"
    Write-Host ("  [{0,-4}] {1,-42} {2}  {3}  {4}" -f $s.Status, $s.File, $lnStr, $kbStr, $limStr)
}
Write-Host ("Checked {0} map files & {1} infra/tool targets in {2}ms." -f $stats.Count, $coverageTargets.Count, $sw.ElapsedMilliseconds)

if ($errors.Count -gt 0) {
    Write-Host ("[FAIL] APP_MAP check failed with {0} issue(s):" -f $errors.Count) -ForegroundColor Red
    foreach ($err in $errors) {
        Write-Host "  - $err" -ForegroundColor Red
    }
    exit 1
}

Write-Host "[PASS] APP_MAP 2-Depth integrity verified (budgets, relative links, backlinks, orphans, coverage)." -ForegroundColor Green
exit 0
