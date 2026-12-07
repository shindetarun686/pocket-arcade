$ErrorActionPreference = 'Stop'
$projectRoot = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$logsRoot = Join-Path $projectRoot 'Logs\models'
New-Item -ItemType Directory -Path $logsRoot -Force | Out-Null
$results = @()
foreach ($testName in @('Test-GameModels','Test-DuelModels','Test-NumberModels','Test-SortModels','Test-WordModels','Test-LogicModels','Test-FlowModels','Test-ImprovementModels','Test-PointerPathModels','Test-PetdokuRefModels','Test-ShikakuRefModels','Test-MatchingRefModels','Test-BlockFillRefModels','Test-ColorConnectRefModels','Test-SlidingRefModels','Test-MemoryRefModels','Test-HangmanRefModels','Test-SoundMemoryRefModels','Test-ChessRefModels','Test-EscapeRefModels','Test-BatchTwoModels','Test-NumberDropRefModels','Test-NumberConnectRefModels','Test-TapMatchRefModels','Test-BlockPuzzleRefModels','Test-ArcadeBatchModels','Test-CardBatchModels','Test-SmallBatchModels','Test-Localization','Test-SnakeRefModels','Test-TowerRefModels','Test-BallRunRefModels','Test-CrossSumsRefModels','Test-ColorCardsRefModels','Test-TrickRefModels','Test-PatienceRefModels','Test-MancalaRefModels','Test-PingPongRefModels','Test-DartsRefModels','Test-PoolRefModels','Test-DominoRefModels','Test-BackgammonRefModels','Test-LudoRefModels','Test-YatzyRefModels','Test-Chess2RefModels','Test-CheckersRefModels','Test-SoccerRefModels','Test-ArcheryRefModels','Test-WordFinderRefModels','Test-SeaBattleRefModels','Test-GuessPersonRefModels','Test-FlappyDunkRefModels','Test-SnakesRefModels','Test-FruitMergeRefModels','Test-SandFallRefModels','Test-AnimalStackRefModels','Test-GameAnalytics','Test-GameAds')) {
    $testPath = Join-Path $PSScriptRoot ($testName + '.ps1')
    # Each suite gets a fresh process: Add-Type types from an earlier invocation
    # must not make a changed source file appear tested when it was not compiled.
    $lines = @(& powershell.exe -NoProfile -ExecutionPolicy Bypass -File $testPath 2>&1)
    $exitCode = $LASTEXITCODE
    $output = $lines -join [Environment]::NewLine
    [IO.File]::WriteAllText((Join-Path $logsRoot ($testName + '.log')), $output, (New-Object Text.UTF8Encoding($false)))
    Write-Output $output
    $countMatch = [regex]::Match($output, '(\d+)\s+(?:(?:[A-Za-z/-]+)\s+)*assertions\b')
    if ($exitCode -ne 0 -or -not $countMatch.Success) { throw "$testName failed or did not report assertion coverage." }
    $results += [pscustomobject]@{suite=$testName;passed=$true;assertions=[int]$countMatch.Groups[1].Value;log=($testName+'.log')}
}
# The five-game batch is kept as a separately named suite so older suite order
# remains stable for historical result comparisons.
$testName = 'Test-FiveGameBatchModels'
$testPath = Join-Path $PSScriptRoot ($testName + '.ps1')
$lines = @(& powershell.exe -NoProfile -ExecutionPolicy Bypass -File $testPath 2>&1)
$exitCode = $LASTEXITCODE
$output = $lines -join [Environment]::NewLine
[IO.File]::WriteAllText((Join-Path $logsRoot ($testName + '.log')), $output, (New-Object Text.UTF8Encoding($false)))
Write-Output $output
$countMatch = [regex]::Match($output, '(\d+)\s+(?:(?:[A-Za-z/-]+)\s+)*assertions\b')
if ($exitCode -ne 0 -or -not $countMatch.Success) { throw "$testName failed or did not report assertion coverage." }
$results += [pscustomobject]@{suite=$testName;passed=$true;assertions=[int]$countMatch.Groups[1].Value;log=($testName+'.log')}
$testName = 'Test-FinalFiveModels'
$testPath = Join-Path $PSScriptRoot ($testName + '.ps1')
$lines = @(& powershell.exe -NoProfile -ExecutionPolicy Bypass -File $testPath 2>&1)
$exitCode = $LASTEXITCODE
$output = $lines -join [Environment]::NewLine
[IO.File]::WriteAllText((Join-Path $logsRoot ($testName + '.log')), $output, (New-Object Text.UTF8Encoding($false)))
Write-Output $output
$countMatch = [regex]::Match($output, '(\d+)\s+(?:(?:[A-Za-z/-]+)\s+)*assertions\b')
if ($exitCode -ne 0 -or -not $countMatch.Success) { throw "$testName failed or did not report assertion coverage." }
$results += [pscustomobject]@{suite=$testName;passed=$true;assertions=[int]$countMatch.Groups[1].Value;log=($testName+'.log')}
$hashes = @(Get-ChildItem -LiteralPath (Join-Path $projectRoot 'Assets\Scripts') -Filter '*Models.cs' -File | ForEach-Object {
    [pscustomobject]@{file=$_.Name;sha256=(Get-FileHash -LiteralPath $_.FullName -Algorithm SHA256).Hash.ToLowerInvariant()}
})
$report = [pscustomobject]@{
    kind='independent-model-test-results'; finishedUtc=[DateTimeOffset]::UtcNow.ToString('O')
    passed=$true; totalAssertions=($results | Measure-Object assertions -Sum).Sum
    suites=$results; modelSources=$hashes
    limitations=@('No original-app runtime or visual comparison.','No Unity/player build is established by model tests.','Browser preview is a separate implementation and is not covered here.')
}
[IO.File]::WriteAllText((Join-Path $logsRoot 'results.json'), ($report | ConvertTo-Json -Depth 5), (New-Object Text.UTF8Encoding($false)))
Write-Output ("PASS: all independent model suites; " + $report.totalAssertions + ' assertions.')
