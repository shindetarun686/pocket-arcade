param([switch]$VerifyExisting)
$ErrorActionPreference = 'Stop'
$outputRoot = Join-Path $PSScriptRoot 'Builds\WindowsPreview'
$directory = Join-Path $outputRoot 'PocketArcadeOfflinePreview'
$archivePath = Join-Path $outputRoot 'PocketArcadeOfflinePreview.zip'
if (Get-Process -Name PocketArcadeOfflinePreview -ErrorAction SilentlyContinue) { throw 'Close the preview before packaging its runtime files.' }
if ((Test-Path -LiteralPath $archivePath) -and -not $VerifyExisting) { throw 'A previous archive exists; use -VerifyExisting to validate it without overwriting.' }
if ($VerifyExisting -and -not (Test-Path -LiteralPath $archivePath)) { throw 'No archive exists to verify.' }
$summary = Get-Content -LiteralPath (Join-Path $directory 'build-summary.json') -Raw | ConvertFrom-Json
if ($summary.result -ne 'Succeeded' -or $summary.developmentPreview -ne $true -or $summary.originalParityVerified -ne $false) { throw 'Expected development-preview build summary missing.' }
Add-Type -AssemblyName System.IO.Compression.FileSystem
if (-not $VerifyExisting) { [IO.Compression.ZipFile]::CreateFromDirectory($directory, $archivePath, [IO.Compression.CompressionLevel]::Optimal, $true) }
$files = @(Get-ChildItem -LiteralPath $directory -Recurse -File)
$zip = [IO.Compression.ZipFile]::OpenRead($archivePath)
$verified = 0
try {
    foreach ($file in $files) {
        $name = $file.FullName.Substring($outputRoot.Length + 1).Replace('\','/')
        $entry = $zip.GetEntry($name)
        # Windows PowerShell's older .NET compatibility profile can store ZIP
        # paths with backslashes. Validate either representation explicitly.
        if ($null -eq $entry) { $entry = $zip.GetEntry($name.Replace('/','\')) }
        if ($null -eq $entry -or $entry.Length -ne $file.Length) { throw "Incomplete ZIP entry: $name" }
        $stream = $entry.Open(); $hashAlgorithm = [Security.Cryptography.SHA256]::Create()
        try { $archivedHash = [BitConverter]::ToString($hashAlgorithm.ComputeHash($stream)).Replace('-','').ToLowerInvariant() }
        finally { $hashAlgorithm.Dispose(); $stream.Dispose() }
        if ($archivedHash -ine (Get-FileHash -LiteralPath $file.FullName -Algorithm SHA256).Hash) { throw "ZIP bytes differ: $name" }
        $verified++
    }
    if (@($zip.Entries | Where-Object { -not $_.FullName.Replace('\','/').EndsWith('/') }).Count -ne $files.Count) { throw 'ZIP/source file count differs.' }
} finally { $zip.Dispose() }
$record = [pscustomobject]@{
    kind='twenty-game-development-preview'; originalParityVerified=$false
    archive='PocketArcadeOfflinePreview.zip'; bytes=(Get-Item -LiteralPath $archivePath).Length
    sha256=(Get-FileHash -LiteralPath $archivePath -Algorithm SHA256).Hash.ToLowerInvariant()
    everyArchivedFileHashVerified=$true; verifiedFileCount=$verified
    finishedUtc=[DateTimeOffset]::UtcNow.ToString('O')
}
[IO.File]::WriteAllText((Join-Path $outputRoot 'package-verification.json'), ($record | ConvertTo-Json -Depth 4), (New-Object Text.UTF8Encoding($false)))
$record
