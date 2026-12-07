param([string]$UnityEditor = 'C:\Program Files\Unity\Hub\Editor\6000.3.28f1\Editor\Unity.exe', [switch]$StartOnly)
$ErrorActionPreference = 'Stop'
$projectPath = $PSScriptRoot
$env:POCKET_ARCADE_ANDROID_TOOLCHAIN = [IO.Path]::GetFullPath((Join-Path $projectPath '..\analysis-input\tools\unity-android-build'))
foreach ($required in @('OpenJDK\bin\java.exe','SDK\build-tools\36.0.0\apksigner.bat','NDK\source.properties','SDK\platforms\android-36\android.jar','SDK\cmdline-tools\16.0\bin\sdkmanager.bat')) {
    if (-not (Test-Path -LiteralPath (Join-Path $env:POCKET_ARCADE_ANDROID_TOOLCHAIN $required))) { throw "Missing Android dependency: $required. Run Setup-AndroidModules.ps1 -ToolchainRoot with the workspace toolchain path first." }
}
& node (Join-Path $projectPath 'Tests\check-module-inventory.cjs')
if ($LASTEXITCODE -ne 0) { throw 'Module inventory verification failed.' }
$logPath = Join-Path $projectPath 'Logs\android-preview-build.log'
New-Item -ItemType Directory -Path (Split-Path $logPath) -Force | Out-Null
$arguments = '-batchmode -nographics -quit -job-worker-count 2 -buildTarget Android -projectPath "' + $projectPath + '" -executeMethod PocketArcade.Editor.BuildPocketArcade.BuildAndroidPreview -logFile "' + $logPath + '"'
$startedAt = [DateTime]::UtcNow
$build = Start-Process -FilePath $UnityEditor -ArgumentList $arguments -WindowStyle Hidden -PassThru
if ($StartOnly) {
    [pscustomobject]@{processId=$build.Id; startedUtc=$startedAt.ToString('O'); log=$logPath} | ConvertTo-Json | Set-Content -LiteralPath (Join-Path $projectPath 'Logs\android-preview-process.json') -Encoding UTF8
    Write-Output ('Android build started: PID ' + $build.Id)
    return
}
while (-not $build.WaitForExit(30000)) { Write-Output 'Unity Android preview build is running.' }
$apk = Join-Path $projectPath 'Builds\AndroidPreview\PocketArcadeOffline-Preview-universal.apk'
if ($build.ExitCode -ne 0 -or -not (Test-Path -LiteralPath $apk)) { throw "Android preview failed; inspect $logPath" }
if ((Get-Item -LiteralPath $apk).LastWriteTimeUtc -lt $startedAt) { throw 'No fresh APK was produced.' }
Get-FileHash -LiteralPath $apk -Algorithm SHA256
