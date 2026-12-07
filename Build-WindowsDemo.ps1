param([string]$UnityEditor = 'C:\Program Files\Unity\Hub\Editor\6000.3.28f1\Editor\Unity.exe')
$ErrorActionPreference = 'Stop'
$projectPath = $PSScriptRoot
& (Join-Path $projectPath 'Test-ReconstructionReadiness.ps1') -RequireDemoReady | Out-Host
if (-not (Test-Path -LiteralPath $UnityEditor)) { throw "Unity Editor not found: $UnityEditor" }
$logPath = Join-Path $projectPath 'Logs\windows-demo-build.log'
$playerPath = Join-Path $projectPath 'Builds\Windows\PocketArcadeOffline\PocketArcadeOffline.exe'
New-Item -ItemType Directory -Path (Join-Path $projectPath 'Logs') -Force | Out-Null
$arguments = '-batchmode -nographics -quit -buildTarget Win64 -projectPath "' + $projectPath + '" -executeMethod PocketArcade.Editor.BuildPocketArcade.BuildWindowsDemo -logFile "' + $logPath + '"'
$startedAt = [DateTime]::UtcNow
$buildProcess = Start-Process -FilePath $UnityEditor -ArgumentList $arguments -WindowStyle Hidden -Wait -PassThru
if ($buildProcess.ExitCode -ne 0) { throw "Windows demo build failed (exit $($buildProcess.ExitCode)). Log: $logPath" }
$playerFile = Get-Item -LiteralPath $playerPath -ErrorAction Stop
if ($playerFile.LastWriteTimeUtc -lt $startedAt) { throw 'No fresh Windows demo was produced.' }
Write-Output "Full-application Windows demo: $playerPath"
Write-Output 'Distribute the entire generated player directory, not the executable alone.'
