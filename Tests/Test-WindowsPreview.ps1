$ErrorActionPreference = 'Stop'
$projectPath = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$outputDirectory = Join-Path $projectPath 'Builds\WindowsPreview\PocketArcadeOfflinePreview'
$playerPath = Join-Path $outputDirectory 'PocketArcadeOfflinePreview.exe'
$logPath = Join-Path $projectPath 'Logs\windows-preview-startup.log'
if (-not (Test-Path -LiteralPath $playerPath -PathType Leaf)) { throw 'Build the Windows development preview first.' }
$previousPrefix = $env:POCKET_ARCADE_TEST_SAVE_PREFIX
$startedAt = [DateTime]::UtcNow
try {
    $env:POCKET_ARCADE_TEST_SAVE_PREFIX = 'test.ui.preview-startup.' + [Guid]::NewGuid().ToString('N') + '.'
    $process = Start-Process -FilePath $playerPath -WorkingDirectory $outputDirectory -ArgumentList ('-batchmode -nographics -logFile "' + $logPath + '"') -WindowStyle Hidden -PassThru
} finally { $env:POCKET_ARCADE_TEST_SAVE_PREFIX = $previousPrefix }
$ready = $false
try {
    for ($attempt = 0; $attempt -lt 30; $attempt++) {
        $process.Refresh()
        if (Test-Path -LiteralPath $logPath) {
            $logFile = Get-Item -LiteralPath $logPath
            if ($logFile.LastWriteTimeUtc -ge $startedAt) {
                $logStream = [IO.File]::Open($logPath, [IO.FileMode]::Open, [IO.FileAccess]::Read, [IO.FileShare]::ReadWrite)
                $logReader = New-Object IO.StreamReader($logStream)
                try { $text = $logReader.ReadToEnd() } finally { $logReader.Dispose() }
                if ($text -match 'NullReferenceException|TypeLoadException|MissingMethodException|Fatal error|Crash!!!') { throw "Standalone player runtime error. See $logPath" }
                if ($text.Contains('PocketArcade development preview ready: 20 playable modules.')) { $ready = $true; break }
            }
        }
        if ($process.HasExited) { throw "Standalone preview exited before its launcher was ready: $($process.ExitCode)" }
        Start-Sleep -Seconds 1
    }
    if (-not $ready) { throw "Standalone preview did not report startup within thirty seconds. See $logPath" }
    Write-Output "PASS: built Windows player launched and initialized its twenty-module launcher. Headless startup only, not a rendered visual or full gameplay test. Log: $logPath"
} finally {
    $process.Refresh()
    if (-not $process.HasExited) { Stop-Process -Id $process.Id }
}
