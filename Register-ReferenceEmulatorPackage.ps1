$ErrorActionPreference = 'Stop'
$referenceRoot = Join-Path ([IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))) 'analysis-input\tools\reference-android'
$manifestPath = Join-Path $referenceRoot 'downloads\repository2-1.xml'
$archivePath = Join-Path $referenceRoot 'downloads\emulator-windows_x64-16740729.zip'
$emulatorRoot = Join-Path $referenceRoot 'sdk\emulator'
$packagePath = Join-Path $emulatorRoot 'package.xml'
if (Test-Path -LiteralPath $packagePath) { Write-Output 'Emulator package metadata already present.'; return }
if ((Get-Item -LiteralPath $archivePath).Length -ne 455344678L -or
    (Get-FileHash -LiteralPath $archivePath -Algorithm SHA1).Hash -ine '4d7268aa7787c640ad892844e6c9a5f159e91ad3') {
    throw 'The pinned emulator archive has not been verified.'
}
foreach ($required in @('emulator.exe','source.properties','qemu\windows-x86_64\qemu-system-x86_64.exe')) {
    if (-not (Test-Path -LiteralPath (Join-Path $emulatorRoot $required) -PathType Leaf)) { throw "Incomplete emulator installation: $required" }
}
if ((Get-Content -LiteralPath (Join-Path $emulatorRoot 'source.properties')) -notcontains 'Pkg.Revision=37.2.13') { throw 'Unexpected emulator version.' }
[xml]$manifest = Get-Content -LiteralPath $manifestPath -Raw
$remote = @($manifest.SelectNodes('//*[local-name()="remotePackage" and @path="emulator"]') | Where-Object {
    $_.revision.major -eq '37' -and $_.revision.minor -eq '2' -and $_.revision.micro -eq '13'
})
if ($remote.Count -ne 1) { throw 'Pinned emulator version missing or ambiguous in the official manifest.' }
$windowsArchive = @($remote[0].archives.archive | Where-Object { $_.'host-os' -eq 'windows' })
if ($windowsArchive.Count -ne 1 -or $windowsArchive[0].complete.checksum -ne '4d7268aa7787c640ad892844e6c9a5f159e91ad3') { throw 'Official archive declaration does not match installed bytes.' }
# Direct extraction does not create Android's local package index. Retain the
# official type/version/license declarations; omit remote-only download fields.
$localDocument = New-Object System.Xml.XmlDocument
$root = $localDocument.ImportNode($manifest.DocumentElement, $false)
[void]$localDocument.AppendChild($root)
$licenseId = $remote[0].'uses-license'.ref
$license = $manifest.SelectSingleNode('//*[local-name()="license" and @id="' + $licenseId + '"]')
if ($null -eq $license) { throw 'Official package license declaration is missing.' }
[void]$root.AppendChild($localDocument.ImportNode($license,$true))
$local = $localDocument.CreateElement('localPackage')
$local.SetAttribute('path','emulator')
$local.SetAttribute('obsolete','false')
foreach ($field in @('type-details','revision','display-name','uses-license')) {
    [void]$local.AppendChild($localDocument.ImportNode($remote[0].SelectSingleNode($field),$true))
}
[void]$root.AppendChild($local)
$localDocument.Save($packagePath)
Write-Output 'Registered verified Android Emulator 37.2.13 in the workspace SDK.'
