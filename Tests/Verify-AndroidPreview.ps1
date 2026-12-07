param([string]$ApkPath = '', [string]$ReportPath = '')
$ErrorActionPreference = 'Stop'
$project = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$tools = [IO.Path]::GetFullPath((Join-Path $project '..\analysis-input\tools\unity-android-build'))
$apk = if ($ApkPath) { [IO.Path]::GetFullPath($ApkPath) } else { Join-Path $project 'Builds\AndroidPreview\PocketArcadeOffline-Preview-universal.apk' }
$verificationPath = if ($ReportPath) { [IO.Path]::GetFullPath($ReportPath) } else { Join-Path (Split-Path $apk -Parent) 'verification.json' }
if (-not (Test-Path -LiteralPath $apk)) { throw 'Build the Android preview first.' }
$env:JAVA_HOME = Join-Path $tools 'OpenJDK'
$buildTools = Join-Path $tools 'SDK\build-tools\36.0.0'
$signature = & (Join-Path $buildTools 'apksigner.bat') verify --verbose --print-certs $apk 2>&1
if ($LASTEXITCODE -ne 0) { throw "APK signature verification failed: $signature" }
$badging = & (Join-Path $buildTools 'aapt.exe') dump badging $apk 2>&1
if ($LASTEXITCODE -ne 0) { throw "APK manifest inspection failed: $badging" }
$manifest = $badging -join "`n"
foreach ($expected in @("package: name='com.ezygamers.offlinegame'", "sdkVersion:'25'", "'armeabi-v7a'", "'arm64-v8a'", "'x86_64'")) {
    if (-not $manifest.Contains($expected)) { throw "Missing expected APK declaration: $expected" }
}
& (Join-Path $buildTools 'zipalign.exe') -c -P 16 -v 4 $apk
if ($LASTEXITCODE -ne 0) { throw 'APK alignment verification failed.' }
Add-Type -AssemblyName System.IO.Compression.FileSystem
$nativeDirectory = Join-Path $project 'Temp\AndroidVerification'
[IO.Directory]::CreateDirectory($nativeDirectory) | Out-Null
$reader = Join-Path $tools 'NDK\toolchains\llvm\prebuilt\windows-x86_64\bin\llvm-readelf.exe'
$nativeResults = @()
$archive = [IO.Compression.ZipFile]::OpenRead($apk)
try {
    foreach ($entry in $archive.Entries | Where-Object { $_.FullName -match '^lib/arm64-v8a/[^/]+\.so$' }) {
        $library = Join-Path $nativeDirectory ([IO.Path]::GetFileName($entry.FullName))
        [IO.Compression.ZipFileExtensions]::ExtractToFile($entry, $library, $true)
        $headers = & $reader -Wl $library 2>&1
        if ($LASTEXITCODE -ne 0) { throw "ELF inspection failed: $($entry.FullName)" }
        $segments = @($headers | Where-Object { "$_" -match '^\s*(LOAD|GNU_RELRO)\s+' } | ForEach-Object {
            $parts = "$_".Trim() -split '\s+'
            [pscustomobject]@{
                type = $parts[0]
                address = [Convert]::ToInt64($parts[2].Substring(2), 16)
                size = [Convert]::ToInt64($parts[5].Substring(2), 16)
                alignment = [Convert]::ToInt64($parts[-1].Substring(2), 16)
            }
        })
        $loads = @($segments | Where-Object type -eq 'LOAD')
        if (-not $loads.Count -or @($loads | Where-Object alignment -lt 16384).Count) { throw "ARM64 library needs 16 KB LOAD alignment: $($entry.FullName)" }
        foreach ($relro in @($segments | Where-Object type -eq 'GNU_RELRO')) {
            $end = $relro.address + $relro.size
            $endsWithLoad = @($loads | Where-Object { $_.address -le $relro.address -and ($_.address + $_.size) -eq $end }).Count -gt 0
            if (($end % 16384) -ne 0 -and -not $endsWithLoad) { throw "ARM64 library needs 16 KB RELRO review: $($entry.FullName)" }
        }
        $nativeResults += [pscustomobject]@{library=$entry.FullName; segments=$segments; loadAndRelro16KbVerified=$true}
    }
} finally { $archive.Dispose() }
if (-not $nativeResults.Count) { throw 'No ARM64 libraries found to verify.' }
$report = [ordered]@{
    apk = (Split-Path $apk -Leaf)
    sha256 = (Get-FileHash -LiteralPath $apk -Algorithm SHA256).Hash.ToLowerInvariant()
    sizeBytes = (Get-Item -LiteralPath $apk).Length
    signatureVerified = $true
    alignmentVerified = $true
    arm64Elf16KbVerified = $true
    nativeLibraries = $nativeResults
    elfCheckReference = 'https://developer.android.com/guide/practices/page-sizes'
    signing = 'Unity default debug key; development preview, not a store release'
    deviceRuntimeTested = $false
    originalParityVerified = $false
    verifiedUtc = [DateTime]::UtcNow.ToString('O')
    manifest = @($badging | ForEach-Object { "$_" })
    signature = @($signature | ForEach-Object { "$_" })
}
$report | ConvertTo-Json -Depth 8 | Set-Content -LiteralPath $verificationPath -Encoding UTF8
$report
