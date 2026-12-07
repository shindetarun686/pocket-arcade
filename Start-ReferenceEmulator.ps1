param([switch]$Visible)
$ErrorActionPreference = 'Stop'
$workspaceRoot = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$referenceRoot = Join-Path $workspaceRoot 'analysis-input\tools\reference-android'
$referenceSdk = Join-Path $referenceRoot 'sdk'
$referenceImage = Join-Path $referenceSdk 'system-images\android-30\google_apis\x86_64'
$referenceAvdHome = Join-Path $referenceRoot 'avd'
$referenceAvd = Join-Path $referenceAvdHome 'PocketArcadeReference.avd'
$referenceLogs = Join-Path $referenceRoot 'logs'
$javaExecutable = Join-Path $referenceRoot 'jdk\bin\java.exe'
$toolsDirectory = Join-Path $referenceSdk 'cmdline-tools\16.0'
$emulatorExecutable = Join-Path $referenceSdk 'emulator\emulator.exe'
$adbExecutable = Join-Path $referenceSdk 'platform-tools\adb.exe'
if (-not (Test-Path -LiteralPath $adbExecutable)) {
    $platformArchive = Join-Path ([IO.Path]::GetTempPath()) 'PocketArcadeSetup\6000.3.28f1-android-sdk-platform-tools-37.0.1.zip'
    Expand-Archive -LiteralPath $platformArchive -DestinationPath $referenceSdk -Force
}
$serial = 'emulator-5568'
foreach ($requiredFile in @($emulatorExecutable,$javaExecutable,$adbExecutable,(Join-Path $referenceImage 'system.img'))) {
    if (-not (Test-Path -LiteralPath $requiredFile -PathType Leaf)) { throw "Reference dependency is missing: $requiredFile" }
}
$env:JAVA_HOME = Join-Path $referenceRoot 'jdk'
$env:ANDROID_HOME = $referenceSdk
$env:ANDROID_SDK_ROOT = $referenceSdk
$env:ANDROID_AVD_HOME = $referenceAvdHome
$env:ANDROID_USER_HOME = Join-Path $referenceRoot 'user'
New-Item -ItemType Directory -Path $referenceAvdHome,$referenceLogs,$env:ANDROID_USER_HOME -Force | Out-Null
$attached = & $adbExecutable devices
if ($attached -match ('(?m)^' + [regex]::Escape($serial) + '\s')) {
    $existingName = & $adbExecutable -s $serial emu avd name
    if ($existingName -notcontains 'PocketArcadeReference') { throw 'The selected emulator port belongs to another virtual device; nothing was changed.' }
    Write-Output "Reference emulator already running: $serial"
    return
}
if (-not (Test-Path -LiteralPath (Join-Path $referenceAvd 'config.ini'))) {
    if (Test-Path -LiteralPath $referenceAvd) { throw 'A partial reference AVD already exists. Inspect it before retrying; no files were overwritten.' }
    'no' | & $javaExecutable ('-Dcom.android.sdkmanager.toolsdir=' + $toolsDirectory) -classpath (Join-Path $toolsDirectory 'lib\avdmanager-classpath.jar') com.android.sdklib.tool.AvdManagerCli create avd -n PocketArcadeReference -k 'system-images;android-30;google_apis;x86_64' -d pixel_2 -p $referenceAvd
    if ($LASTEXITCODE -ne 0) { throw 'Reference AVD creation failed. Inspect package discovery before retrying.' }
}
$arguments = '-avd PocketArcadeReference -port 5568 -memory 1536 -cores 2 -no-snapshot -no-boot-anim -gpu software -feature -Vulkan -no-metrics -show-kernel'
if (-not $Visible) { $arguments += ' -no-window -no-audio' }
$windowStyle = if ($Visible) { 'Normal' } else { 'Hidden' }
$emulatorProcess = Start-Process -FilePath $emulatorExecutable -ArgumentList $arguments -WindowStyle $windowStyle -RedirectStandardOutput (Join-Path $referenceLogs 'emulator.stdout.log') -RedirectStandardError (Join-Path $referenceLogs 'emulator.stderr.log') -PassThru
[pscustomobject]@{ProcessId=$emulatorProcess.Id;Serial=$serial;Avd=$referenceAvd;Logs=$referenceLogs;Visible=[bool]$Visible}
