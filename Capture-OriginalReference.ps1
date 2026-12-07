param(
    [Parameter(Mandatory=$true)]
    [ValidatePattern('^[A-Za-z0-9_-]+$')]
    [string]$Name
)
$ErrorActionPreference = 'Stop'
$workspaceRoot = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$adbExecutable = Join-Path $workspaceRoot 'analysis-input\tools\reference-android\sdk\platform-tools\adb.exe'
$serial = 'emulator-5568'
$packageId = 'com.JindoBlu.OfflineGames'
$avdName = & $adbExecutable -s $serial emu avd name
if ($LASTEXITCODE -ne 0 -or $avdName -notcontains 'PocketArcadeReference') {
    throw 'The selected device is not the owned original-app reference emulator.'
}
$windowLines = & $adbExecutable -s $serial shell dumpsys window windows
if ($LASTEXITCODE -ne 0) { throw 'Could not inspect the reference emulator foreground window.' }
$focus = @($windowLines | Select-String 'mCurrentFocus|mFocusedApp' | ForEach-Object { $_.Line.Trim() })
if (-not ($focus -match [regex]::Escape($packageId))) {
    throw 'The original app is not confirmed in the foreground. No screenshot was taken.'
}
$packageLines = & $adbExecutable -s $serial shell dumpsys package $packageId
if ($LASTEXITCODE -ne 0) { throw 'Could not inspect the original package identity.' }
$version = @($packageLines | Select-String '^\s*version(Code|Name)=' | ForEach-Object { $_.Line.Trim() })
if (-not ($version -match '^versionName=3\.16\.1$')) {
    throw 'Installed original version differs from the supplied reference. Reconcile versions before comparing UI.'
}
$capturedUtc = [DateTimeOffset]::UtcNow
$captureFolder = Join-Path $workspaceRoot ('analysis-input\reference\runtime\' + $capturedUtc.ToString('yyyyMMddTHHmmssfffZ') + '-' + $Name)
New-Item -ItemType Directory -Path $captureFolder | Out-Null
$pngPath = Join-Path $captureFolder 'screen.png'
$startInfo = New-Object System.Diagnostics.ProcessStartInfo
$startInfo.FileName = $adbExecutable
$startInfo.Arguments = '-s ' + $serial + ' exec-out screencap -p'
$startInfo.UseShellExecute = $false
$startInfo.CreateNoWindow = $true
$startInfo.RedirectStandardOutput = $true
$startInfo.RedirectStandardError = $true
$captureProcess = New-Object System.Diagnostics.Process
$captureProcess.StartInfo = $startInfo
$captureProcess.Start() | Out-Null
$stderrRead = $captureProcess.StandardError.ReadToEndAsync()
$pngStream = [IO.File]::Open($pngPath, [IO.FileMode]::CreateNew, [IO.FileAccess]::Write)
try { $captureProcess.StandardOutput.BaseStream.CopyTo($pngStream) } finally { $pngStream.Dispose() }
$captureProcess.WaitForExit()
if ($captureProcess.ExitCode -ne 0) { throw ('Screenshot failed: ' + $stderrRead.Result) }
$imageBytes = [IO.File]::ReadAllBytes($pngPath)
if ($imageBytes.Length -lt 24 -or [BitConverter]::ToString($imageBytes,0,8) -ne '89-50-4E-47-0D-0A-1A-0A') {
    throw 'ADB did not return a valid PNG. The failed capture was retained for diagnosis.'
}
$sizeLines = & $adbExecutable -s $serial shell wm size
$densityLines = & $adbExecutable -s $serial shell wm density
$abi = & $adbExecutable -s $serial shell getprop ro.product.cpu.abilist
$record = [pscustomobject]@{
    evidenceKind = 'ordinary-adb-runtime-observation'
    name = $Name
    capturedUtc = $capturedUtc.ToString('O')
    device = $serial
    avd = 'PocketArcadeReference'
    packageId = $packageId
    versionDeclarations = $version
    foregroundDeclarations = $focus
    displaySize = @($sizeLines)
    displayDensity = @($densityLines)
    supportedAbis = @($abi)
    image = 'screen.png'
    imageSha256 = (Get-FileHash -LiteralPath $pngPath -Algorithm SHA256).Hash.ToLowerInvariant()
    actionLog = '../actions.jsonl'
    actionLogSha256AtCapture = $(if (Test-Path -LiteralPath (Join-Path (Split-Path $captureFolder -Parent) 'actions.jsonl')) { (Get-FileHash -LiteralPath (Join-Path (Split-Path $captureFolder -Parent) 'actions.jsonl') -Algorithm SHA256).Hash.ToLowerInvariant() } else { $null })
    limitations = @('Screenshot establishes only this visible state, not unobserved rules or paths.','Capture utility did not tap, swipe, clear data, purchase, or modify the app.','Ordinary ADB output is not REA Evidence; no REA Evidence ID is asserted.')
}
[IO.File]::WriteAllText((Join-Path $captureFolder 'capture.json'), ($record | ConvertTo-Json -Depth 5), (New-Object Text.UTF8Encoding($false)))
Write-Output $pngPath
Write-Output (Join-Path $captureFolder 'capture.json')
