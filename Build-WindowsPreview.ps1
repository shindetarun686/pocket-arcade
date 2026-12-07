param([string]$UnityEditor = 'C:\Program Files\Unity\Hub\Editor\6000.3.28f1\Editor\Unity.exe')
$ErrorActionPreference = 'Stop'
$projectPath = $PSScriptRoot
if (-not (Test-Path -LiteralPath $UnityEditor -PathType Leaf)) { throw 'Supported Unity Editor not found.' }
& node (Join-Path $projectPath 'Tests\check-module-inventory.cjs')
if ($LASTEXITCODE -ne 0) { throw 'Playable-module inventory verification failed.' }
$moduleLines = @(Select-String -LiteralPath (Join-Path $projectPath 'Assets\Scripts\PocketArcadeApp.Catalog.cs') -Pattern 'new PlayableGame\(')
if ($moduleLines.Count -ne 20) { throw 'This preview was requested for twenty modules. Review changed coverage before packaging.' }
$logPath = Join-Path $projectPath 'Logs\windows-preview-build.log'
$outputDirectory = Join-Path $projectPath 'Builds\WindowsPreview\PocketArcadeOfflinePreview'
$playerPath = Join-Path $outputDirectory 'PocketArcadeOfflinePreview.exe'
New-Item -ItemType Directory -Path (Join-Path $projectPath 'Logs') -Force | Out-Null
if (Test-Path -LiteralPath $playerPath) { throw 'A preview executable already exists. Inspect it before replacing a previous delivery.' }
Write-Output 'Building the explicitly requested partial development preview. Full-demo and APK readiness are unchanged.'
$arguments = '-batchmode -nographics -quit -buildTarget Win64 -projectPath "' + $projectPath + '" -executeMethod PocketArcade.Editor.BuildPocketArcade.BuildWindowsPreview -logFile "' + $logPath + '"'
$startedAt = [DateTime]::UtcNow
$buildProcess = Start-Process -FilePath $UnityEditor -ArgumentList $arguments -WindowStyle Hidden -PassThru
while (-not $buildProcess.WaitForExit(30000)) { Write-Output 'Windows development-preview build is still running.' }
if ($buildProcess.ExitCode -ne 0) { throw "Windows preview build failed (exit $($buildProcess.ExitCode)). See $logPath" }
$player = Get-Item -LiteralPath $playerPath
if ($player.LastWriteTimeUtc -lt $startedAt) { throw 'No fresh preview executable was produced.' }
foreach ($required in @('UnityPlayer.dll','PocketArcadeOfflinePreview_Data','MonoBleedingEdge','build-summary.json')) {
    if (-not (Test-Path -LiteralPath (Join-Path $outputDirectory $required))) { throw "Preview runtime output is incomplete: $required" }
}
Copy-Item -LiteralPath (Join-Path $projectPath 'Windows-preview-README.txt') -Destination (Join-Path $outputDirectory 'READ-ME-FIRST.txt')
Write-Output ('Development preview: ' + $playerPath)
Write-Output ('Executable SHA256: ' + (Get-FileHash -LiteralPath $playerPath -Algorithm SHA256).Hash.ToLowerInvariant())
Write-Output 'Keep the entire output directory together. This is not the completed clone or an APK.'
