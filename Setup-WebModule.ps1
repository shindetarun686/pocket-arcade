param([switch]$Install)
$ErrorActionPreference = 'Stop'
$cachePath = Join-Path ([IO.Path]::GetTempPath()) 'PocketArcadeSetup'
New-Item -ItemType Directory -Path $cachePath -Force | Out-Null
$installer = Join-Path $cachePath 'UnitySetup-WebGL-Support-for-Editor-6000.3.28f1.exe'
$url = 'https://download.unity3d.com/download_unity/8f082d2fe476/TargetSupportInstaller/UnitySetup-WebGL-Support-for-Editor-6000.3.28f1.exe'
$expectedBytes = 930380304
if (-not (Test-Path -LiteralPath $installer) -or (Get-Item -LiteralPath $installer).Length -ne $expectedBytes) {
    for ($attempt = 1; $attempt -le 4; $attempt++) {
        Write-Output "Downloading/resuming official Unity Web module (attempt $attempt)."
        & curl.exe --fail --location --silent --show-error --continue-at - --connect-timeout 30 --max-time 1800 --speed-time 60 --speed-limit 1024 --output $installer $url
        if ($LASTEXITCODE -eq 0) { break }
    }
    if ($LASTEXITCODE -ne 0) { throw 'Official Web module download failed; the partial file is retained for resuming.' }
}
if ((Get-Item -LiteralPath $installer).Length -ne $expectedBytes) { throw 'Unexpected installer size.' }
$hex = (Get-FileHash -LiteralPath $installer -Algorithm MD5).Hash
$bytes = for ($i=0; $i -lt $hex.Length; $i+=2) { [Convert]::ToByte($hex.Substring($i,2),16) }
if ([Convert]::ToBase64String([byte[]]$bytes) -cne 'q4hhgkMZ7JxpBsmzceanBg==') { throw 'Official module integrity check failed.' }
Write-Output 'Official Unity Web Build Support installer verified.'
if ($Install) {
    Write-Output 'Requesting Windows administrator approval for the matching Unity Web module.'
    $process = Start-Process -FilePath $installer -ArgumentList '/S /D=C:\Program Files\Unity\Hub\Editor\6000.3.28f1' -Verb RunAs -WindowStyle Hidden -PassThru
    while (-not $process.WaitForExit(30000)) { Write-Output 'Web Build Support installation is running.' }
    if ($process.ExitCode -ne 0) { throw "Web installer exited with $($process.ExitCode)." }
    $module = 'C:\Program Files\Unity\Hub\Editor\6000.3.28f1\Editor\Data\PlaybackEngines\WebGLSupport'
    if (-not (Test-Path -LiteralPath $module)) { throw 'Installer returned without installing the required module.' }
    Write-Output "Web Build Support installed: $module"
}
