param([string]$EditorData = 'C:\Program Files\Unity\Hub\Editor\6000.3.28f1\Editor\Data', [switch]$LiveAds)
$ErrorActionPreference = 'Stop'
# Compiles the game scripts as an Android player would with Firebase and AdMob
# enabled (POCKET_ARCADE_FIREBASE + POCKET_ARCADE_ADMOB + UNITY_ANDROID), against
# the official Firebase Unity SDK assemblies that Unity installed from
# Packages/GoogleUnityPackages into Library/PackageCache and the official Google
# Mobile Ads plugin assemblies in Assets/GoogleMobileAds. This is the only
# compile that includes Assets/Scripts/PocketArcadeApp.Firebase.cs and
# PocketArcadeApp.AdMob.cs; the normal compile and the Editor exclude them.
# -LiveAds compiles the live ad-unit branch instead of Google's test units.
# It does not run Unity, Gradle or a device.
$projectRoot = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$outputDir = Join-Path $projectRoot 'Temp\CompileCheckFirebase'
New-Item -ItemType Directory -Path $outputDir -Force | Out-Null
$compiler = Join-Path $EditorData 'DotNetSdkRoslyn\csc.dll'
$runtime = Join-Path $EditorData 'NetCoreRuntime\dotnet.exe'
$framework = Join-Path $EditorData 'MonoBleedingEdge\lib\mono\unityjit-win32'
$engine = Join-Path $EditorData 'Managed\UnityEngine'
$ugui = Join-Path $EditorData 'Resources\PackageManager\BuiltInPackages\com.unity.ugui\Runtime\UGUI'
$firebase = @()
foreach ($package in @('com.google.firebase.app', 'com.google.firebase.analytics')) {
    $folder = Get-ChildItem -LiteralPath (Join-Path $projectRoot 'Library\PackageCache') -Directory -Filter ($package + '@*') | Select-Object -First 1
    if ($null -eq $folder) { throw "$package is not installed in Library/PackageCache. Open the project in Unity first." }
    $firebase += Get-ChildItem -LiteralPath (Join-Path $folder.FullName 'Firebase\Plugins') -Filter '*.dll' -File
}
foreach ($name in @('Firebase.App', 'Firebase.Analytics', 'Firebase.TaskExtension', 'Firebase.Platform')) {
    if (-not ($firebase | Where-Object { $_.BaseName -eq $name })) { throw "Missing Firebase assembly: $name" }
}
$adsFolder = Join-Path $projectRoot 'Assets\GoogleMobileAds'
$admob = @()
foreach ($name in @('GoogleMobileAds', 'GoogleMobileAds.Core', 'GoogleMobileAds.Common', 'GoogleMobileAds.Ump')) {
    $dll = Join-Path $adsFolder ($name + '.dll')
    if (-not (Test-Path -LiteralPath $dll)) { throw "Missing Google Mobile Ads assembly: $name" }
    $admob += Get-Item -LiteralPath $dll
}
$references = @(
    Get-ChildItem -LiteralPath $engine -Filter '*.dll' -File
    foreach ($name in @('mscorlib.dll','System.dll','System.Core.dll')) { Get-Item -LiteralPath (Join-Path $framework $name) }
    Get-Item -LiteralPath (Join-Path $framework 'Facades\netstandard.dll')
)
$baseArgs = @('-nologo','-target:library','-nostdlib+','-langversion:latest')
$baseArgs += $references | ForEach-Object { '-r:"' + $_.FullName + '"' }
$uiOutput = Join-Path $outputDir 'UnityEngine.UI.dll'
$uiArgs = $baseArgs + @('-out:"' + $uiOutput + '"')
$uiArgs += Get-ChildItem -LiteralPath $ugui -Recurse -File -Filter '*.cs' | ForEach-Object { '"' + $_.FullName + '"' }
[IO.File]::WriteAllLines((Join-Path $outputDir 'ugui.rsp'), $uiArgs)
& $runtime $compiler ('@' + (Join-Path $outputDir 'ugui.rsp')) | Out-Null
if ($LASTEXITCODE -ne 0) { throw 'Unity UI reference compilation failed.' }
$output = Join-Path $outputDir 'PocketArcade.Firebase.dll'
$defines = 'POCKET_ARCADE_FIREBASE;POCKET_ARCADE_ADMOB;UNITY_ANDROID'
if ($LiveAds) { $defines += ';POCKET_ARCADE_ADS_LIVE' }
$gameArgs = $baseArgs + @('-define:' + $defines, ('-r:"' + $uiOutput + '"'), ('-out:"' + $output + '"'))
$gameArgs += ($firebase + $admob) | ForEach-Object { '-r:"' + $_.FullName + '"' }
$sources = Get-ChildItem -LiteralPath (Join-Path $projectRoot 'Assets\Scripts') -Filter '*.cs' -File
foreach ($bridge in @('PocketArcadeApp.Firebase.cs', 'PocketArcadeApp.AdMob.cs')) {
    if (-not ($sources | Where-Object { $_.Name -eq $bridge })) { throw "$bridge is missing." }
}
$gameArgs += $sources | ForEach-Object { '"' + $_.FullName + '"' }
[IO.File]::WriteAllLines((Join-Path $outputDir 'game.rsp'), $gameArgs)
$messages = & $runtime $compiler ('@' + (Join-Path $outputDir 'game.rsp'))
$errors = @($messages | Where-Object { $_ -match ': error ' })
if ($LASTEXITCODE -ne 0 -or $errors.Count -gt 0) { $errors | Select-Object -First 20 | Write-Output; throw 'Firebase/AdMob-enabled Android compile failed.' }
$bytes = [IO.File]::ReadAllBytes($output)
$ascii = [Text.Encoding]::ASCII.GetString($bytes)
foreach ($symbol in @('DispatchToFirebase', 'CheckAndFixDependenciesAsync', 'ContinueWithOnMainThread', 'LogEvent',
        'AdMobAdService', 'LoadAndShowConsentFormIfRequired', 'CanRequestAds', 'ShowPrivacyOptionsForm')) {
    if (-not $ascii.Contains($symbol)) { throw "Bridge was not compiled (missing $symbol)." }
}
# String literals are stored as UTF-16 in the assembly's user-string heap.
$utf16 = [Text.Encoding]::Unicode.GetString($bytes)
$expected = if ($LiveAds) { 'ca-app-pub-8036107250917300/' } else { 'ca-app-pub-3940256099942544/' }
$other = if ($LiveAds) { 'ca-app-pub-3940256099942544/' } else { 'ca-app-pub-8036107250917300/' }
if (-not $utf16.Contains($expected) -or $utf16.Contains($other)) { throw "Wrong ad units compiled (expected $expected only)." }
$versions = ($firebase | ForEach-Object { $_.Directory.Parent.Parent.FullName } | Sort-Object -Unique | ForEach-Object {
    $package = Get-Content -Raw -LiteralPath (Join-Path $_ 'package.json') | ConvertFrom-Json
    $package.name + ' ' + $package.version }) -join ', '
$adsManifest = Get-ChildItem -LiteralPath $adsFolder -Filter 'GoogleMobileAds_version-*_manifest.txt' | Select-Object -First 1
$adsVersion = if ($adsManifest) { $adsManifest.Name -replace '^GoogleMobileAds_version-', '' -replace '_manifest\.txt$', '' } else { 'unknown' }
$units = if ($LiveAds) { 'LIVE' } else { 'Google test' }
Write-Output "PASS: game scripts with the Firebase and AdMob bridges compile for Android against the installed Firebase SDK ($versions) and Google Mobile Ads $adsVersion, with $units ad units. No Unity, Gradle or device run."
