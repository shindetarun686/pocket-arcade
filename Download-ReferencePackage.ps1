param(
    [Parameter(Mandatory=$true)]
    [ValidateSet('emulator','system-image')]
    [string]$Package,
    [switch]$Expand
)
$ErrorActionPreference = 'Stop'
$workspaceRoot = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$referenceRoot = Join-Path $workspaceRoot 'analysis-input\tools\reference-android'
$referenceSdk = Join-Path $referenceRoot 'sdk'
$downloadRoot = Join-Path $referenceRoot 'downloads'
New-Item -ItemType Directory -Path $downloadRoot -Force | Out-Null
# Pin identities observed in Google's official repository manifests on 17 Nov 2026.
# SHA-1 verifies downloaded bytes against those HTTPS declarations, not authorship.
if ($Package -eq 'emulator') {
    $downloadUrl = 'https://dl.google.com/android/repository/emulator-windows_x64-16740729.zip'
    $expectedSize = 455344678L
    $expectedSha1 = '4d7268aa7787c640ad892844e6c9a5f159e91ad3'
    $destination = $referenceSdk
} else {
    $downloadUrl = 'https://dl.google.com/android/repository/sys-img/google_apis/x86_64-30_r16.zip'
    $expectedSize = 1438186618L
    $expectedSha1 = '6ae21030eaadc041078444d3798e4b399f3e787d'
    $destination = Join-Path $referenceSdk 'system-images\android-30\google_apis'
}
$downloadPath = Join-Path $downloadRoot ([IO.Path]::GetFileName(([uri]$downloadUrl).LocalPath))
function Test-ReferenceDownload {
    if (-not (Test-Path -LiteralPath $downloadPath -PathType Leaf)) { return $false }
    if ((Get-Item -LiteralPath $downloadPath).Length -ne $expectedSize) { return $false }
    return (Get-FileHash -LiteralPath $downloadPath -Algorithm SHA1).Hash -ieq $expectedSha1
}
if (-not (Test-ReferenceDownload)) {
    $curlArguments = @('--fail','--location','--progress-bar','--connect-timeout','30','--max-time','7200','--speed-time','90','--speed-limit','1024','--retry','2')
    if ((Test-Path -LiteralPath $downloadPath) -and (Get-Item -LiteralPath $downloadPath).Length -lt $expectedSize) {
        $curlArguments += @('--continue-at','-')
    }
    $curlArguments += @('--output',$downloadPath,$downloadUrl)
    & curl.exe @curlArguments
    if ($LASTEXITCODE -ne 0) { throw "Reference download failed: $Package" }
    if (-not (Test-ReferenceDownload)) { throw "Reference archive integrity mismatch: $Package" }
}
Write-Output ("Verified $Package archive: $expectedSize bytes, SHA1 $expectedSha1")
if ($Expand) {
    Expand-Archive -LiteralPath $downloadPath -DestinationPath $destination -Force
    Write-Output ("Expanded $Package into $destination")
}
