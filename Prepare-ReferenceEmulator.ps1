param(
    [switch]$ListPackages,
    [switch]$InstallEmulator
)
$ErrorActionPreference = 'Stop'
$workspaceRoot = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$referenceRoot = Join-Path $workspaceRoot 'analysis-input\tools\reference-android'
$referenceSdk = Join-Path $referenceRoot 'sdk'
$referenceJava = Join-Path $referenceRoot 'jdk'
$cacheRoot = Join-Path ([IO.Path]::GetTempPath()) 'PocketArcadeSetup'
$jdkArchive = Join-Path $cacheRoot '6000.3.28f1-android-open-jdk-17.0.18+8.zip'
$toolsArchive = Join-Path $cacheRoot '6000.3.28f1-android-sdk-command-line-tools-16.0.zip'

# These archives were downloaded and verified by Setup-AndroidModules.ps1.
# Keep this reference-inspection SDK in the workspace, not in Program Files.
foreach ($archivePath in @($jdkArchive, $toolsArchive)) {
    if (-not (Test-Path -LiteralPath $archivePath -PathType Leaf)) {
        throw "Missing verified tool archive: $archivePath"
    }
}
if (-not (Test-Path (Join-Path $referenceJava 'bin\java.exe'))) {
    Write-Output 'Extracting cached Java for reference inspection.'
    Expand-Archive -LiteralPath $jdkArchive -DestinationPath $referenceJava -Force
}
$sdkToolsDirectory = Join-Path $referenceSdk 'cmdline-tools\16.0'
if (-not (Test-Path (Join-Path $sdkToolsDirectory 'bin\sdkmanager.bat'))) {
    Write-Output 'Extracting cached Android command-line tools.'
    $toolsStage = Join-Path $referenceRoot ('tools-stage-' + [Guid]::NewGuid().ToString('N'))
    Expand-Archive -LiteralPath $toolsArchive -DestinationPath $toolsStage
    New-Item -ItemType Directory -Path (Join-Path $referenceSdk 'cmdline-tools') -Force | Out-Null
    $stagedTools = [IO.Path]::GetFullPath((Join-Path $toolsStage 'cmdline-tools'))
    $installedTools = [IO.Path]::GetFullPath($sdkToolsDirectory)
    $ownedPrefix = [IO.Path]::GetFullPath($referenceRoot).TrimEnd('\') + '\'
    if (-not $stagedTools.StartsWith($ownedPrefix,[StringComparison]::OrdinalIgnoreCase) -or
        -not $installedTools.StartsWith($ownedPrefix,[StringComparison]::OrdinalIgnoreCase)) { throw 'Unexpected tools installation path.' }
    if (Test-Path -LiteralPath $installedTools) { throw 'An incomplete tools installation exists; inspect before replacing it.' }
    Move-Item -LiteralPath $stagedTools -Destination $installedTools
}
New-Item -ItemType Directory -Path $referenceSdk -Force | Out-Null
$env:JAVA_HOME = $referenceJava
$env:ANDROID_SDK_ROOT = $referenceSdk
$javaExecutable = Join-Path $referenceJava 'bin\java.exe'
$sdkClassPath = Join-Path $sdkToolsDirectory 'lib\sdkmanager-classpath.jar'
function Invoke-ReferenceSdkManager {
    & $javaExecutable ('-Dcom.android.sdklib.toolsdir=' + $sdkToolsDirectory) -classpath $sdkClassPath com.android.sdklib.tool.sdkmanager.SdkManagerCli @args
    if ($LASTEXITCODE -ne 0) { throw "Android package manager failed: $LASTEXITCODE" }
}
& (Join-Path $referenceJava 'bin\java.exe') -version
if ($LASTEXITCODE -ne 0) { throw 'Reference Java did not start.' }
Write-Output ('Reference SDK: ' + $referenceSdk)
if ($ListPackages) {
    Invoke-ReferenceSdkManager ('--sdk_root=' + $referenceSdk) --list --channel=0 |
        Select-String '^\s*(emulator|system-images;android-30;google_apis;x86_64)(\s|\||$)'
}
if ($InstallEmulator) {
    # The Java downloader reset its connection before receiving archive bytes.
    # Use pinned, checksum-verified official archives via the working downloader.
    # This installs reference dependencies only, never an app APK.
    if (-not (Test-Path (Join-Path $referenceSdk 'licenses\android-sdk-license'))) {
        1..20 | ForEach-Object { 'y' } |
            & $javaExecutable ('-Dcom.android.sdklib.toolsdir=' + $sdkToolsDirectory) -classpath $sdkClassPath com.android.sdklib.tool.sdkmanager.SdkManagerCli ('--sdk_root=' + $referenceSdk) --licenses
        if ($LASTEXITCODE -ne 0) { throw 'Android package license setup failed.' }
    }
    & (Join-Path $PSScriptRoot 'Download-ReferencePackage.ps1') -Package emulator -Expand
    $repositoryManifest = Join-Path $referenceRoot 'downloads\repository2-1.xml'
    if (-not (Test-Path -LiteralPath $repositoryManifest)) {
        & curl.exe --fail --location --connect-timeout 20 --max-time 60 --output $repositoryManifest 'https://dl.google.com/android/repository/repository2-1.xml'
        if ($LASTEXITCODE -ne 0) { throw 'Official SDK repository manifest download failed.' }
    }
    & (Join-Path $PSScriptRoot 'Register-ReferenceEmulatorPackage.ps1')
    $platformArchive = Join-Path $cacheRoot '6000.3.28f1-android-sdk-platform-tools-37.0.1.zip'
    if (-not (Test-Path (Join-Path $referenceSdk 'platform-tools\adb.exe'))) {
        Expand-Archive -LiteralPath $platformArchive -DestinationPath $referenceSdk -Force
    }
    & (Join-Path $PSScriptRoot 'Download-ReferencePackage.ps1') -Package system-image -Expand
    foreach ($requiredPath in @('emulator\emulator.exe','platform-tools\adb.exe','system-images\android-30\google_apis\x86_64\system.img')) {
        if (-not (Test-Path -LiteralPath (Join-Path $referenceSdk $requiredPath))) {
            throw "SDK manager did not install the required reference package: $requiredPath"
        }
    }
    & (Join-Path $referenceSdk 'emulator\emulator.exe') -accel-check
    if ($LASTEXITCODE -ne 0) { throw 'Emulator packages installed, but VM acceleration is not usable; inspect the output before launching.' }
}
