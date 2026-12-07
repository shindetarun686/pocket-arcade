param(
    [Parameter(Mandatory=$true)][ValidateSet('tap','swipe','back')][string]$Action,
    [ValidateRange(0,4096)][int]$X = 0,
    [ValidateRange(0,4096)][int]$Y = 0,
    [ValidateRange(0,4096)][int]$EndX = 0,
    [ValidateRange(0,4096)][int]$EndY = 0,
    [ValidateRange(100,1500)][int]$Duration = 400,
    [Parameter(Mandatory=$true)][string]$Note
)
$ErrorActionPreference = 'Stop'
$workspaceRoot = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$adb = Join-Path $workspaceRoot 'analysis-input\tools\reference-android\sdk\platform-tools\adb.exe'
$serial = 'emulator-5568'
if ((& $adb -s $serial emu avd name) -notcontains 'PocketArcadeReference') { throw 'Unexpected emulator. No input sent.' }
$focus = @(& $adb -s $serial shell dumpsys window windows | Select-String 'mCurrentFocus|mFocusedApp' | ForEach-Object { $_.Line.Trim() })
if (-not ($focus -match 'com\.JindoBlu\.OfflineGames')) { throw 'Original app is not in the foreground. No input sent.' }
$inputArgs = switch ($Action) {
    'tap' { @('tap',"$X","$Y") }
    'swipe' { @('swipe',"$X","$Y","$EndX","$EndY","$Duration") }
    'back' { @('keyevent','KEYCODE_BACK') }
}
$record = [ordered]@{
    evidenceKind='ordinary-adb-input-action'; utc=[DateTimeOffset]::UtcNow.ToString('O')
    serial=$serial; avd='PocketArcadeReference'; packageId='com.JindoBlu.OfflineGames'
    foregroundBefore=$focus; inputArguments=$inputArgs; observerNote=$Note
}
& $adb -s $serial shell input @inputArgs
$record.exitCode=$LASTEXITCODE
$runtimeRoot=Join-Path $workspaceRoot 'analysis-input\reference\runtime'
New-Item -ItemType Directory -Path $runtimeRoot -Force | Out-Null
[IO.File]::AppendAllText((Join-Path $runtimeRoot 'actions.jsonl'), (($record | ConvertTo-Json -Depth 4 -Compress) + [Environment]::NewLine), (New-Object Text.UTF8Encoding($false)))
if ($record.exitCode -ne 0) { throw 'Reference input failed; see actions.jsonl.' }
Write-Output ("Sent $Action to the isolated original app; action recorded.")
