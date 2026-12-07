param([string]$UnityEditor = 'C:\Program Files\Unity\Hub\Editor\6000.3.28f1\Editor\Unity.exe', [switch]$Rebuild)
$ErrorActionPreference = 'Stop'
$projectPath = $PSScriptRoot
$module = Join-Path (Split-Path $UnityEditor) 'Data\PlaybackEngines\WebGLSupport'
if (-not (Test-Path -LiteralPath $module)) { throw 'Install matching Unity Web Build Support first using Setup-WebModule.ps1 -Install.' }
& node (Join-Path $projectPath 'Tests\check-module-inventory.cjs')
if ($LASTEXITCODE -ne 0) { throw 'Module inventory verification failed.' }
if ((@(Select-String -LiteralPath (Join-Path $projectPath 'Assets\Scripts\PocketArcadeApp.Catalog.cs') -Pattern 'new PlayableGame\(')).Count -ne 20) { throw 'Expected exactly twenty modules.' }
$summary = Join-Path $projectPath 'Builds\WebPreview\build-summary.json'
if ((Test-Path -LiteralPath $summary) -and -not $Rebuild) { throw 'An existing browser delivery must be reviewed before replacing it. Use -Rebuild after review.' }
New-Item -ItemType Directory -Path (Join-Path $projectPath 'Logs') -Force | Out-Null
$logPath = Join-Path $projectPath 'Logs\web-preview-build.log'
$arguments = '-batchmode -nographics -quit -buildTarget WebGL -projectPath "' + $projectPath + '" -executeMethod PocketArcade.Editor.BuildPocketArcade.BuildWebPreview -logFile "' + $logPath + '"'
$startedAt = [DateTime]::UtcNow
$build = Start-Process -FilePath $UnityEditor -ArgumentList $arguments -WindowStyle Hidden -PassThru
while (-not $build.WaitForExit(30000)) { Write-Output 'Unity Web preview build is running.' }
if ($build.ExitCode -ne 0 -or -not (Test-Path -LiteralPath $summary)) { throw "Web build failed; inspect $logPath" }
if ((Get-Item -LiteralPath $summary).LastWriteTimeUtc -lt $startedAt) { throw 'No fresh Web build summary was produced.' }
Write-Output 'Web preview built. Start node Serve-WebPreview.cjs, then visit http://127.0.0.1:4174'
