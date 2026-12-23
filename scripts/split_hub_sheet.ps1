param(
    [Parameter(Mandatory=$true)][string]$InputPath,
    [Parameter(Mandatory=$true)][string]$TopLeftOut,
    [Parameter(Mandatory=$true)][string]$TopRightOut,
    [Parameter(Mandatory=$true)][string]$BottomLeftOut,
    [Parameter(Mandatory=$true)][string]$BottomRightOut,
    [int]$MaxSize = 320,
    [int]$ChromaTolerance = 92
)

$ErrorActionPreference = "Stop"
Add-Type -AssemblyName System.Drawing

$tmpDir = Join-Path $env:TEMP ("hs_hub_split_" + [Guid]::NewGuid().ToString("N"))
New-Item -ItemType Directory -Path $tmpDir -Force | Out-Null

try {
    $src = [System.Drawing.Bitmap]::new($InputPath)
    $hw = [int]($src.Width / 2)
    $hh = [int]($src.Height / 2)

    $quads = @(
        @{ Rect = [System.Drawing.Rectangle]::new(0, 0, $hw, $hh); Out = $TopLeftOut; Name = "tl.png" },
        @{ Rect = [System.Drawing.Rectangle]::new($hw, 0, $src.Width - $hw, $hh); Out = $TopRightOut; Name = "tr.png" },
        @{ Rect = [System.Drawing.Rectangle]::new(0, $hh, $hw, $src.Height - $hh); Out = $BottomLeftOut; Name = "bl.png" },
        @{ Rect = [System.Drawing.Rectangle]::new($hw, $hh, $src.Width - $hw, $src.Height - $hh); Out = $BottomRightOut; Name = "br.png" }
    )

    foreach ($q in $quads) {
        $qBmp = $src.Clone($q.Rect, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
        $qTmp = Join-Path $tmpDir $q.Name
        $qBmp.Save($qTmp, [System.Drawing.Imaging.ImageFormat]::Png)
        $qBmp.Dispose()

        & "$PSScriptRoot\process_hub_sprites.ps1" -InputPath $qTmp -OutputPath $q.Out -MaxWidth $MaxSize -MaxHeight $MaxSize -ChromaTolerance $ChromaTolerance -CleanInteriorHoles -Padding 4
    }
    $src.Dispose()
}
finally {
    if (Test-Path $tmpDir) { Remove-Item $tmpDir -Recurse -Force -ErrorAction SilentlyContinue }
}
