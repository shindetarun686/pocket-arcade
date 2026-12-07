param(
    [string]$Version = '6000.3.28f1',
    [string]$EditorRoot = 'C:\Program Files\Unity\Hub\Editor\6000.3.28f1',
    [switch]$DownloadOnly,
    [string]$ToolchainRoot,
    [string[]]$OnlyModules
)
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.IO.Compression.FileSystem
$cacheRoot = Join-Path ([IO.Path]::GetTempPath()) 'PocketArcadeSetup'
New-Item -ItemType Directory -Path $cacheRoot -Force | Out-Null
$release = (Invoke-RestMethod -Uri ('https://services.api.unity.com/unity/editor/release/v1/releases?version=' + [uri]::EscapeDataString($Version) + '&limit=1')).results | Where-Object version -eq $Version | Select-Object -First 1
if (-not $release) { throw "Official release not found: $Version" }
$windowsDownload = $release.downloads | Where-Object { $_.platform -eq 'WINDOWS' -and $_.architecture -eq 'X86_64' } | Select-Object -First 1
$androidModule = $windowsDownload.modules | Where-Object id -eq 'android'
if (-not $androidModule) { throw 'Official Android module manifest is absent.' }
function Get-ModuleTree($module) {
    $module
    foreach ($child in $module.subModules) { Get-ModuleTree $child }
}
$modules = @(Get-ModuleTree $androidModule)
$resolvedRoot = [IO.Path]::GetFullPath($EditorRoot).TrimEnd('\')
$androidRoot = Join-Path $resolvedRoot 'Editor\Data\PlaybackEngines\AndroidPlayer'
if ($ToolchainRoot) { $androidRoot = [IO.Path]::GetFullPath($ToolchainRoot).TrimEnd('\') }
function Resolve-ModulePath($value) {
    $path = $value.Replace('{UNITY_PATH}', $resolvedRoot)
    if ($ToolchainRoot) {
        $embedded = Join-Path $resolvedRoot 'Editor\Data\PlaybackEngines\AndroidPlayer'
        $path = $path.Replace('/', '\')
        if (-not $path.StartsWith($embedded, [StringComparison]::OrdinalIgnoreCase)) { throw 'Unexpected module destination.' }
        $path = $androidRoot + $path.Substring($embedded.Length)
    }
    return $path
}
function Assert-Within($candidate, $root) {
    $resolved = [IO.Path]::GetFullPath($candidate)
    $prefix = [IO.Path]::GetFullPath($root).TrimEnd('\') + '\'
    if ($resolved -ne $prefix.TrimEnd('\') -and -not $resolved.StartsWith($prefix, [StringComparison]::OrdinalIgnoreCase)) {
        throw "Path is outside the approved installation target: $resolved"
    }
    return $resolved
}
function Test-Integrity($file, $expected) {
    $parts = $expected -split '-', 2
    if ($parts.Count -ne 2 -or $parts[0] -notin @('md5','sha256','sha384','sha512')) { throw 'Unsupported release integrity declaration.' }
    $actualHex = (Get-FileHash -LiteralPath $file -Algorithm $parts[0].ToUpperInvariant()).Hash
    $bytes = for ($index=0; $index -lt $actualHex.Length; $index+=2) { [Convert]::ToByte($actualHex.Substring($index,2),16) }
    return [Convert]::ToBase64String([byte[]]$bytes) -ceq $parts[1]
}
function Expand-CheckedZip($archivePath, $destination) {
    $archive = [IO.Compression.ZipFile]::OpenRead($archivePath)
    try {
        foreach ($entry in $archive.Entries) {
            $entryPath = Assert-Within (Join-Path $destination $entry.FullName) $destination
            if ($entry.FullName.EndsWith('/')) { [IO.Directory]::CreateDirectory($entryPath) | Out-Null; continue }
            [IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($entryPath)) | Out-Null
            [IO.Compression.ZipFileExtensions]::ExtractToFile($entry, $entryPath, $true)
        }
    } finally { $archive.Dispose() }
}
foreach ($module in $modules) {
    if ($OnlyModules -and $module.id -notin $OnlyModules) { continue }
    $source = [uri]$module.url
    if ($source.Scheme -ne 'https' -or $source.Host -notin @('download.unity3d.com','dl.google.com')) { throw 'Module URL is outside official Unity/Google download hosts.' }
    $extension = if ($module.type -eq 'EXE') { '.exe' } elseif ($module.type -eq 'ZIP') { '.zip' } else { throw 'Unsupported module archive type.' }
    $cached = Join-Path $cacheRoot ($Version + '-' + $module.id + $extension)
    $verified = (Test-Path -LiteralPath $cached) -and (Test-Integrity $cached $module.integrity)
    if (-not $verified) {
        Write-Output ('Downloading ' + $module.id)
        $downloadArgs = @('--fail','--location','--progress-bar','--connect-timeout','30','--max-time','3600','--speed-time','60','--speed-limit','1024','--retry','2')
        if ((Test-Path -LiteralPath $cached) -and (Get-Item -LiteralPath $cached).Length -lt [long]$module.downloadSize.value) {
            $downloadArgs += @('--continue-at','-')
        }
        $downloadArgs += @('--output',$cached,$module.url)
        & curl.exe @downloadArgs
        if ($LASTEXITCODE -ne 0) { throw "Module download failed: $($module.id)" }
        if (-not (Test-Integrity $cached $module.integrity)) { throw "Release hash mismatch: $($module.id)" }
    }
    Write-Output ('Verified ' + $module.id)
    if ($DownloadOnly) { continue }
    if (-not (Test-Path -LiteralPath (Join-Path $resolvedRoot 'Editor\Unity.exe'))) { throw 'Install the matching Unity Editor before installing its Android modules.' }
    if ($module.id -eq 'android') {
        if ($ToolchainRoot) { Write-Output 'Using existing Android platform support; installing dependencies locally.'; continue }
        $process = Start-Process -FilePath $cached -ArgumentList ('/S /D=' + $resolvedRoot) -WindowStyle Hidden -Wait -PassThru
        if ($process.ExitCode -ne 0) { throw "Android platform installer failed: $($process.ExitCode)" }
        continue
    }
    $destination = Assert-Within (Resolve-ModulePath $module.destination) $androidRoot
    if ($ToolchainRoot -and $module.id -in @('android-sdk-platforms-36', 'android-sdk-command-line-tools-16.0')) {
        # These archives have no conflicting installed directory; extract in place
        # to avoid a second copy and thousands of temporary-file deletions.
        Expand-CheckedZip $cached $destination
        if ($module.extractedPathRename) {
            $from = Assert-Within (Resolve-ModulePath $module.extractedPathRename.from) $androidRoot
            $to = Assert-Within (Resolve-ModulePath $module.extractedPathRename.to) $androidRoot
            if (Test-Path -LiteralPath $to) { throw "Destination already exists; preserve it and review before merging: $to" }
            [IO.Directory]::Move($from, $to)
        }
        Write-Output ('Installed ' + $module.id)
        continue
    }
    $stage = Join-Path $cacheRoot ('extract-' + [Guid]::NewGuid().ToString('N'))
    New-Item -ItemType Directory -Path $stage -Force | Out-Null
    Expand-CheckedZip $cached $stage
    $rename = $module.extractedPathRename
    if ($rename) {
        $from = Assert-Within (Resolve-ModulePath $rename.from) $androidRoot
        $to = Assert-Within (Resolve-ModulePath $rename.to) $androidRoot
        if ($from -eq $destination) {
            $sourceFolder = $stage
            $destination = $to
        } else {
            $relative = $from.Substring($destination.Length).TrimStart('\','/')
            $stagedFrom = Assert-Within (Join-Path $stage $relative) $stage
            if ($to -eq $destination) {
                $sourceFolder = $stagedFrom
            } else {
                $relativeTo = $to.Substring($destination.Length).TrimStart('\','/')
                $stagedTo = Assert-Within (Join-Path $stage $relativeTo) $stage
                New-Item -ItemType Directory -Path ([IO.Path]::GetDirectoryName($stagedTo)) -Force | Out-Null
                Move-Item -LiteralPath $stagedFrom -Destination $stagedTo
                $sourceFolder = $stage
            }
        }
    } else { $sourceFolder = $stage }
    $sourceFolder = Assert-Within $sourceFolder $stage
    $destination = Assert-Within $destination $androidRoot
    New-Item -ItemType Directory -Path $destination -Force | Out-Null
    foreach ($item in Get-ChildItem -LiteralPath $sourceFolder -File -Recurse -Force) {
        $relativeFile = $item.FullName.Substring($sourceFolder.TrimEnd('\').Length).TrimStart('\')
        $target = Assert-Within (Join-Path $destination $relativeFile) $androidRoot
        New-Item -ItemType Directory -Path ([IO.Path]::GetDirectoryName($target)) -Force | Out-Null
        Copy-Item -LiteralPath $item.FullName -Destination $target -Force
    }
    $stageToRemove = Assert-Within $stage $cacheRoot
    if ([IO.Path]::GetFileName($stageToRemove) -notlike 'extract-*') { throw 'Unexpected extraction cleanup path.' }
    Remove-Item -LiteralPath $stageToRemove -Recurse -Force
    Write-Output ('Installed ' + $module.id)
}
if (-not $DownloadOnly) {
    & (Join-Path $androidRoot 'OpenJDK\bin\java.exe') -version
    & (Join-Path $androidRoot 'SDK\platform-tools\adb.exe') version
    Write-Output 'Android toolchain installation completed.'
}
