param([string]$UnityEditor = 'C:\Program Files\Unity\Hub\Editor\6000.3.28f1\Editor\Unity.exe')
$ErrorActionPreference = 'Stop'
$projectPath = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$logPath = Join-Path $projectPath 'Logs\unity-ui-integration.log'
if (-not (Test-Path -LiteralPath $UnityEditor -PathType Leaf)) { throw 'Supported Unity Editor is missing.' }
New-Item -ItemType Directory -Path (Join-Path $projectPath 'Logs') -Force | Out-Null
# The verification method exits Unity itself after asynchronous Play Mode
# checks. Do not add -quit, which would exit before those checks complete.
$arguments = '-batchmode -nographics -buildTarget Win64 -projectPath "' + $projectPath + '" -executeMethod PocketArcade.Editor.VerifyPocketArcade.Run -logFile "' + $logPath + '"'
$started = [DateTime]::UtcNow
$previousPrefix = $env:POCKET_ARCADE_TEST_SAVE_PREFIX
try {
    $env:POCKET_ARCADE_TEST_SAVE_PREFIX = 'test.ui.' + [Guid]::NewGuid().ToString('N') + '.'
    $process = Start-Process -FilePath $UnityEditor -ArgumentList $arguments -WindowStyle Hidden -PassThru
} finally { $env:POCKET_ARCADE_TEST_SAVE_PREFIX = $previousPrefix }
if (-not $process.WaitForExit(360000)) {
    # Stop only this owned test process, never another Editor or the user's IDE.
    Stop-Process -Id $process.Id -ErrorAction SilentlyContinue
    throw "Owned Unity UI test exceeded six minutes. Inspect $logPath"
}
$process.Refresh()
if ($process.ExitCode -ne 0) { throw "Unity UI test failed (exit $($process.ExitCode)). Inspect $logPath" }
$log = Get-Item -LiteralPath $logPath
if ($log.LastWriteTimeUtc -lt $started -or -not (Select-String -LiteralPath $logPath -SimpleMatch 'PASS: Unity runtime launcher,')) { throw 'Fresh Unity test success marker missing.' }
if (Select-String -LiteralPath $logPath -SimpleMatch 'Separate Editor infrastructure issue:') {
    Write-Warning 'Unity Search indexing raised a separately recorded Editor startup exception. This is not an error-free Editor startup; inspect the log.'
}
Write-Output "PASS: Unity Play Mode UI integration. No original-app visual or rules equivalence is asserted. Log: $logPath"
