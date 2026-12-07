param(
    [string]$ProjectRoot = (Split-Path $PSScriptRoot -Parent)
)
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing

$evidence = Join-Path $PSScriptRoot 'original-recordings-20261124\new-reference-set'
$captures = Join-Path $ProjectRoot 'Logs\setup-web-playtest'
$output = Join-Path $PSScriptRoot 'phase2-approval'
New-Item -ItemType Directory -Path $output -Force | Out-Null

function Write-Comparison([string]$name, [string]$original, [string]$current, [string]$caption) {
    $left = [System.Drawing.Image]::FromFile($original)
    $right = [System.Drawing.Image]::FromFile($current)
    try {
        $width = 420; $height = 940; $gap = 20; $header = 70
        $bitmap = New-Object System.Drawing.Bitmap ($width * 2 + $gap), ($height + $header)
        $graphics = [System.Drawing.Graphics]::FromImage($bitmap)
        try {
            $graphics.Clear([System.Drawing.Color]::FromArgb(28, 24, 32))
            $graphics.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
            $graphics.DrawImage($left, 0, $header, $width, $height)
            $graphics.DrawImage($right, $width + $gap, $header, $width, $height)
            $font = New-Object System.Drawing.Font 'Segoe UI', 16, ([System.Drawing.FontStyle]::Bold)
            $small = New-Object System.Drawing.Font 'Segoe UI', 10, ([System.Drawing.FontStyle]::Regular)
            $white = [System.Drawing.Brushes]::White
            $muted = New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(190, 181, 198))
            $graphics.DrawString('ORIGINAL VIDEO', $font, $white, 10, 8)
            $graphics.DrawString('TODAY''S WEBGL BUILD', $font, $white, $width + $gap + 10, 8)
            $graphics.DrawString($caption, $small, $muted, 10, 42)
            $font.Dispose(); $small.Dispose(); $muted.Dispose()
            $bitmap.Save((Join-Path $output ($name + '.png')), [System.Drawing.Imaging.ImageFormat]::Png)
        }
        finally { $graphics.Dispose(); $bitmap.Dispose() }
    }
    finally { $left.Dispose(); $right.Dispose() }
}

Write-Comparison 'maze-paint-initial-original-vs-webgl' `
    (Join-Path $evidence 'Screen_Recording_20261124_151914\sampled-frames\frame-000120-0005.034s.jpg') `
    (Join-Path $captures '125_AMAZE-gameplay.png') 'Reference Level 4 Medium / deterministic approval build Level 1 Easy'

Write-Comparison 'water-sort-initial-original-vs-webgl' `
    (Join-Path $evidence 'Screen_Recording_20261124_113945~2\sampled-frames\frame-000240-0010.144s.jpg') `
    (Join-Path $captures '99_WATERSORT-gameplay.png') 'Reference Level 5 Easy / deterministic approval build Level 1 Easy'

Write-Comparison 'water-sort-pour-original-vs-webgl' `
    (Join-Path $evidence 'Screen_Recording_20261124_113945~2\sampled-frames\frame-000318-0013.441s.jpg') `
    (Join-Path $captures 'water-moving.png') 'Original pour phase / tested WebGL pour phase'

Write-Output "Phase 2 comparisons written to $output"
