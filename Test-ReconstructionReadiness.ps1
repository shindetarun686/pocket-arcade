param(
    [string]$ManifestPath = (Join-Path $PSScriptRoot 'reconstruction-progress.json'),
    [switch]$RequireDemoReady,
    [switch]$RequireComplete
)
$ErrorActionPreference = 'Stop'
$manifest = Get-Content -LiteralPath $ManifestPath -Raw | ConvertFrom-Json
if ($manifest.schemaVersion -ne 1) { throw 'Unsupported reconstruction progress schema.' }
$expectedIds = @(
    'SoccerStars','SlidingPuzzle','Pool','Freecell','FlappyDunk','TapMatch',
    'BlockPuzzle','Sudoku','Solitaire','Memory','Hearts','Backgammon','Yazy',
    'LudoClassic','Mancala','DotsBoxes','GuessThePerson','AnimalTower',
    'SpiderSolitaire','CardParty','Z048','Shikaku','Queens','MatchingNumbers',
    'Arrows','Snakes','Spades','Amaze','SandFall','RingSort','BlockBlast',
    'NumberDrop','NumberSums','UnblockMe','Fill','Domino','WaterSort','Z248'
)
$games = @($manifest.games)
$ids = @($games | ForEach-Object { $_.id })
if (@($ids | Select-Object -Unique).Count -ne $ids.Count) { throw 'Duplicate game IDs in reconstruction manifest.' }
foreach ($id in $expectedIds) {
    if ($id -notin $ids) { throw "Missing original metadata candidate: $id" }
}
$catalogPath = Join-Path $PSScriptRoot $manifest.target.resourceCatalogPath
if ((Get-FileHash -LiteralPath $catalogPath -Algorithm SHA256).Hash -ine $manifest.target.resourceCatalogSha256) {
    throw 'The resource catalog changed; review and reconcile its declarations before updating progress.'
}
$resourceCatalog = Get-Content -LiteralPath $catalogPath -Raw | ConvertFrom-Json
foreach ($candidate in $resourceCatalog.candidates) {
    $mappedGames = @($games | Where-Object {
        @($_.catalogDeclarations | Where-Object name -CEQ $candidate.declared_asset_name).Count -gt 0
    })
    if ($mappedGames.Count -ne 1) { throw "Resource candidate must have exactly one tracked owner: $($candidate.declared_asset_name)" }
}
$blockers = New-Object 'System.Collections.Generic.List[string]'
if ($manifest.reference.versionConfirmed -ne $true -or
    $manifest.reference.launcherInventoryConfirmed -ne $true -or
    $manifest.reference.catalogReconciledAtRuntime -ne $true -or
    @($manifest.reference.evidence).Count -eq 0) {
    $blockers.Add('Original version and complete reachable-game inventory are not confirmed by runtime evidence.')
}
$verifiedGames = 0
foreach ($game in $games) {
    if ($game.runtimePresence -notin @('unknown','confirmed','not-present')) { throw "Invalid runtime presence for $($game.id)" }
    if ($game.implementation -notin @('not-started','prototype','complete')) { throw "Invalid implementation status for $($game.id)" }
    if ($game.runtimePresence -eq 'not-present') {
        if (@($game.evidence).Count -eq 0 -or [string]::IsNullOrWhiteSpace($game.exclusionReason)) {
            $blockers.Add("$($game.id): exclusion needs scoped runtime evidence and a reason.")
        }
        continue
    }
    if ($game.runtimePresence -ne 'confirmed' -or $game.implementation -ne 'complete' -or
        $game.uiVerified -ne $true -or $game.rulesVerified -ne $true -or
        $game.functionsVerified -ne $true -or @($game.evidence).Count -eq 0) {
        $blockers.Add("$($game.id): original presence, implementation, rules, functions and UI comparison are not all verified.")
    } else { $verifiedGames++ }
}
foreach ($flowId in @('launcher','settings','instructions','navigation','persistence','mode-selection')) {
    $flow = @($manifest.sharedFlows | Where-Object id -eq $flowId)
    if ($flow.Count -ne 1 -or $flow[0].verified -ne $true -or @($flow[0].evidence).Count -eq 0) {
        $blockers.Add("Shared flow not verified: $flowId")
    }
}
$demoBlockers = @($blockers.ToArray())
if ($manifest.delivery.fullDemoApproved -ne $true) { $blockers.Add('The user has not approved a full-application demo.') }
if ($manifest.delivery.apkReleaseApproved -ne $true) { $blockers.Add('APK generation is deferred until the later testing/build stage is approved.') }
$report = [pscustomobject]@{
    ReadyForFullDemo = $demoBlockers.Count -eq 0
    ReadyForApk = $blockers.Count -eq 0
    CandidateCount = $games.Count
    ResourceCatalogDeclarations = @($resourceCatalog.candidates).Count
    PrototypeCount = @($games | Where-Object implementation -eq 'prototype').Count
    NotStartedCount = @($games | Where-Object implementation -eq 'not-started').Count
    OriginalVerifiedGames = $verifiedGames
    BlockerCount = $blockers.Count
    Blockers = @($blockers.ToArray())
}
if ($RequireDemoReady -and -not $report.ReadyForFullDemo) {
    throw "Full-application demo is not ready: $($demoBlockers.Count) original-app reconstruction gates remain."
}
if ($RequireComplete -and -not $report.ReadyForApk) {
    throw "APK build is on hold: $($report.BlockerCount) reconstruction/review gates remain. Run Test-ReconstructionReadiness.ps1 for details."
}
$report
