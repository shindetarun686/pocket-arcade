param([string]$UnityEditor = 'C:\Program Files\Unity\Hub\Editor\6000.3.28f1\Editor\Unity.exe')
$ErrorActionPreference = 'Stop'
$projectPath = $PSScriptRoot
& (Join-Path $projectPath 'Test-ReconstructionReadiness.ps1') -RequireComplete | Out-Host
$logPath = Join-Path $projectPath 'Logs\android-build.log'
$apkPath = Join-Path $projectPath 'Builds\Android\PocketArcadeOffline.apk'
if (-not (Test-Path -LiteralPath $UnityEditor)) { throw "Unity Editor not found: $UnityEditor" }
New-Item -ItemType Directory -Path (Join-Path $projectPath 'Logs') -Force | Out-Null
$arguments = '-batchmode -nographics -quit -buildTarget Android -projectPath "' + $projectPath + '" -executeMethod PocketArcade.Editor.BuildPocketArcade.BuildAndroid -logFile "' + $logPath + '"'
$startedAt = [DateTime]::UtcNow
$buildProcess = Start-Process -FilePath $UnityEditor -ArgumentList $arguments -WindowStyle Hidden -Wait -PassThru
if ($buildProcess.ExitCode -eq 198) { throw "Unity needs an activated license. Sign into Unity Hub and activate an eligible license. Log: $logPath" }
if ($buildProcess.ExitCode -ne 0) { throw "Unity build failed (exit $($buildProcess.ExitCode)). Log: $logPath" }
$apkFile = Get-Item -LiteralPath $apkPath -ErrorAction Stop
if ($apkFile.LastWriteTimeUtc -lt $startedAt) { throw 'No fresh APK was produced; an earlier file is not a successful build.' }
Get-FileHash -LiteralPath $apkPath -Algorithm SHA256
Write-Output "APK ready: $apkPath"
Write-Output "Build log: $logPath"
