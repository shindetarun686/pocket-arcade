$ErrorActionPreference = 'Stop'
foreach ($name in @('GameModels', 'ClassicGameModels', 'NumberGameModels')) {
    Add-Type -Path (Join-Path $PSScriptRoot ('..\Assets\Scripts\' + $name + '.cs'))
}
$script:assertions = 0
function Assert-Tier($condition, $message) {
    $script:assertions++
    if (-not $condition) { throw $message }
}
$sumHashes = @(); $memoryCounts = @(); $matchingCounts = @(); $slideHashes = @(); $sudokuClues = @()
foreach ($tier in 0..4) {
    $sum = [PocketArcade.NumberSumsPuzzle]::new(1789, $tier)
    Assert-Tier ($sum.MaximumValue -eq @(4,6,9,15,20)[$tier]) 'Cross Sums range does not follow tier'
    Assert-Tier ($sum.AutoCompleteEnabled -eq ($tier -lt 3)) 'Cross Sums assist setting does not follow tier'
    $sumHashes += ($sum.Values -join ',')
    foreach ($value in $sum.Values) { Assert-Tier ($value -ge 1 -and $value -le $sum.MaximumValue) 'Cross Sums generated out-of-profile value' }
    while ($sum.RevealHint()) { }
    Assert-Tier $sum.IsSolved() 'Cross Sums tier cannot be completed'
    $memory = [PocketArcade.MemoryBoard]::new(1789, @(4,6,8,10,12)[$tier]); $memoryCounts += $memory.Cards.Length
    Assert-Tier ($memory.PairCount -eq @(4,6,8,10,12)[$tier]) 'Memory pair count does not follow tier'
    foreach ($value in 1..$memory.PairCount) {
        $indices = @(0..($memory.Cards.Length-1) | Where-Object {$memory.Cards[$_] -eq $value})
        Assert-Tier ($indices.Count -eq 2) 'Memory tier has a missing or extra card'
        $memory.Reveal($indices[0]) | Out-Null; $memory.Reveal($indices[1]) | Out-Null
    }
    Assert-Tier $memory.IsSolved 'Memory tier cannot be completed'
    $restoredMemory = [PocketArcade.MemoryBoard]::new(0, $memory.PairCount)
    $restoredMemory.Restore($memory.Cards, $memory.Matched, $memory.Turns)
    Assert-Tier $restoredMemory.IsSolved 'Memory dynamic save restore lost progress'
    $matching = [PocketArcade.MatchingNumbersBoard]::new(1789, @(9,18,24,30,36)[$tier]); $matchingCounts += $matching.Cells.Count
    Assert-Tier ($matching.Cells.Count -eq @(18,36,48,60,72)[$tier]) 'Matching Numbers tier has wrong initial population'
    $matching.Restore($matching.Cells.ToArray(), 40)
    Assert-Tier ($matching.Score -eq 40) 'Matching tier save restore failed'
    $sliding = [PocketArcade.SlidingPuzzleBoard]::new(1789, @(12,48,180,360,720)[$tier]); $slideHashes += ($sliding.Tiles -join ',')
    Assert-Tier (-not $sliding.IsSolved) 'Sliding tier starts solved'
    Assert-Tier ($sliding.ScrambleSteps -eq @(12,48,180,360,720)[$tier]) 'Sliding tier scramble configuration wrong'
    $sliding.Restore($sliding.Tiles, 7)
    Assert-Tier ($sliding.Moves -eq 7) 'Sliding tier is not a legal, restorable permutation'
    $sudoku = [PocketArcade.SudokuBoard]::new(1789, $tier)
    Assert-Tier ([PocketArcade.SudokuBoard]::CountSolutions($sudoku.Givens, 2) -eq 1) 'Sudoku tier not unique'
    $sudokuClues += @($sudoku.Givens | Where-Object {$_ -ne 0}).Count
    Assert-Tier ($sudokuClues[-1] -ge @(42,34,28,24,22)[$tier]) 'Sudoku clue removal passed target'
    $sudoku.Restore($sudoku.Save())
    Assert-Tier ($sudoku.Difficulty -eq $tier) 'Sudoku tier save restore lost difficulty'
    $empty = @(0..80 | Where-Object {$sudoku.Givens[$_] -eq 0})
    $sudoku.SetCell($empty[0], $sudoku.Solution[$empty[0]], $false) | Out-Null
    $sudoku.SetCell($empty[1], 3, $true) | Out-Null
    $sudoku.Restore($sudoku.Save())
    Assert-Tier (-not $sudoku.CanUndo) 'Restored Sudoku unexpectedly has undo history'
    $beforeRestart = $sudoku.Givens -join ','
    $sudoku.Restart()
    Assert-Tier (($sudoku.Cells -join ',') -eq $beforeRestart) 'Restart did not clear resumed entries or changed givens'
    Assert-Tier (@($sudoku.Notes | Where-Object {$_ -ne 0}).Count -eq 0 -and -not $sudoku.CanUndo) 'Restart retained notes or stale undo'
    $size = @(9,12,16,20,24)[$tier]; $mineCount = @(10,22,40,70,110)[$tier]
    $mines = [PocketArcade.MinesweeperBoard]::new(1789, $size, $size, $mineCount)
    Assert-Tier ($mines.Mines.Length -eq $size*$size) 'Mines grid does not follow tier'
    $mines.Reveal(0) | Out-Null
    Assert-Tier (-not $mines.Lost -and $mines.AdjacentMines(0) -eq 0) 'Mines tier does not retain safe first reveal'
    Assert-Tier ($mines.IsLogicSolvable(0)) 'Mines tier layout was not logically verified'
    Assert-Tier (@($mines.Mines | Where-Object {$_}).Count -eq $mineCount) 'Mines count does not follow tier'
    $goal = @(128,512,2048,4096,8192)[$tier]; $slide = [PocketArcade.NumberSlideBoard]::new(1789,$goal)
    Assert-Tier ($slide.Goal -eq $goal -and -not $slide.Won) 'Number Slide goal does not follow tier'
    $state = $slide.Save(); $state.cells = [int[]]::new(16); $state.cells[0] = [int]($goal/2); $slide.Restore($state)
    Assert-Tier (-not $slide.Won) 'Number Slide won below selected goal'
    $state.cells[0] = $goal; $slide.Restore($state)
    Assert-Tier $slide.Won 'Number Slide failed to win at selected goal'
}
Assert-Tier (@($sumHashes | Select-Object -Unique).Count -eq 5) 'Cross Sums tiers generated identical fixtures'
Assert-Tier (@($memoryCounts | Select-Object -Unique).Count -eq 5) 'Memory tiers are not distinct'
Assert-Tier (@($matchingCounts | Select-Object -Unique).Count -eq 5) 'Matching tiers are not distinct'
Assert-Tier (@($slideHashes | Select-Object -Unique).Count -eq 5) 'Sliding tiers generated identical fixtures'
Assert-Tier ($sudokuClues[0] -ge $sudokuClues[1] -and $sudokuClues[1] -ge $sudokuClues[2] -and $sudokuClues[2] -ge $sudokuClues[3] -and $sudokuClues[3] -ge $sudokuClues[4] -and $sudokuClues[0] -gt $sudokuClues[4]) 'Sudoku fixture does not demonstrate the five progressively harder targets'
Assert-Tier (([PocketArcade.NumberSumsPuzzle]::new(42).Values -join ',') -eq ([PocketArcade.NumberSumsPuzzle]::new(42,2).Values -join ',')) 'Legacy Cross Sums default changed'
Assert-Tier ([PocketArcade.MatchingNumbersBoard]::new(42).Cells.Count -eq 36) 'Legacy Matching default changed'
Assert-Tier ([PocketArcade.MemoryBoard]::new(42).Cards.Length -eq 16) 'Legacy Memory default changed'
Assert-Tier ([PocketArcade.SlidingPuzzleBoard]::new(42).ScrambleSteps -eq 180) 'Legacy Sliding default changed'
Assert-Tier ([PocketArcade.NumberSlideBoard]::new(42).Goal -eq 2048) 'Legacy Number Slide default changed'
Write-Output ('PASS: ' + $script:assertions + ' reference difficulty model assertions. Sudoku clues: ' + ($sudokuClues -join '/'))
