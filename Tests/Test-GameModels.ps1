$ErrorActionPreference = 'Stop'
$modelPath = Join-Path $PSScriptRoot '..\Assets\Scripts\GameModels.cs'
Add-Type -Path $modelPath
Add-Type -Path (Join-Path $PSScriptRoot '..\Assets\Scripts\ClassicGameModels.cs')
$script:assertions = 0
function Assert-Game($condition, $message) {
    $script:assertions++
    if (-not $condition) { throw $message }
}

foreach ($seed in 1..100) {
    $puzzle = [PocketArcade.NumberSumsPuzzle]::new($seed)
    $same = [PocketArcade.NumberSumsPuzzle]::new($seed)
    Assert-Game (-not $puzzle.IsSolved()) "Empty puzzle accepted for seed $seed"
    for ($row = 0; $row -lt 5; $row++) {
        Assert-Game ($puzzle.RowTargets[$row] -gt 0) 'Zero row target'
        Assert-Game ($puzzle.ColumnTargets[$row] -gt 0) 'Zero column target'
        for ($column = 0; $column -lt 5; $column++) {
            Assert-Game ($puzzle.Values[$row,$column] -eq $same.Values[$row,$column]) 'Seed is not deterministic'
            if ($puzzle.Solution[$row,$column]) { $puzzle.Marks[$row,$column] = 1 }
        }
    }
    Assert-Game ($puzzle.IsSolved()) 'Generated solution does not satisfy the targets'
    $saved = $puzzle.ExportMarks()
    $same.RestoreMarks($saved)
    Assert-Game ($same.IsSolved()) 'Save restore lost solved state'
    $same.Cycle(0,0)
    $same.Cycle(0,0)
    $same.Cycle(0,0)
    Assert-Game ($same.Marks[0,0] -eq $saved[0]) 'Three taps should cycle back'
}

$board = [PocketArcade.MatchingNumbersBoard]::new(42)
$board.Restore([int[]]@(1,9,0,0,4,4,1,0,0,0,0,9),0)
Assert-Game ($board.CanMatch(0,1)) 'Adjacent sum-to-ten pair rejected'
Assert-Game ($board.CanMatch(4,5)) 'Equal adjacent pair rejected'
Assert-Game ($board.CanMatch(0,6)) 'Vertical pair rejected'
Assert-Game (-not $board.CanMatch(0,0)) 'A cell paired with itself'
Assert-Game (-not $board.CanMatch(0,5)) 'Blocked row accepted'
Assert-Game (-not $board.CanMatch(0,11)) 'Diagonal pair accepted'
Assert-Game (-not $board.CanMatch(-1,0)) 'Invalid cell accepted'
Assert-Game ($board.TryMatch(0,1)) 'Valid match failed'
Assert-Game ($board.Score -eq 20 -and $board.Cells[0] -eq 0) 'Score or clearing failed'
Assert-Game ($board.Undo()) 'Undo did not restore match'
Assert-Game ($board.Score -eq 0 -and $board.Cells[0] -eq 1) 'Undo restored incorrect state'
$beforeShuffle = @($board.Cells.ToArray() | Sort-Object) -join ','
$board.Shuffle([Random]::new(3))
Assert-Game ((@($board.Cells.ToArray() | Sort-Object) -join ',') -eq $beforeShuffle) 'Shuffle changed the number inventory'
Assert-Game ($board.Undo()) 'Shuffle cannot be undone'
Assert-Game ($board.AddRemaining()) 'Add numbers failed'
Assert-Game ($board.Cells.Count -eq 18) 'Add should append exactly six live numbers'
Assert-Game ($board.Undo() -and $board.Cells.Count -eq 12) 'Add undo failed'
$board.Restore([int[]]@(0,0,5,0,0,5),0)
Assert-Game ($board.CanMatch(2,5)) 'Clear horizontal path rejected'
Assert-Game ($null -ne $board.FindHint()) 'Hint failed to find a visible pair'
$board.TryMatch(2,5) | Out-Null
Assert-Game ($board.IsCleared) 'Board clear was not detected'
Assert-Game (-not $board.AddRemaining()) 'Empty board can add numbers'
$board.Restore([int[]](1..240 | ForEach-Object { 1 }),0)
Assert-Game (-not $board.AddRemaining()) 'Add exceeds board limit'

$puzzle = [PocketArcade.NumberSumsPuzzle]::new(1000)
$initial = $puzzle.ExportMarks() -join ','
Assert-Game (-not $puzzle.CanUndo) 'New puzzle has stale undo history'
$puzzle.Cycle(0,0)
Assert-Game ($puzzle.CanUndo -and $puzzle.Undo()) 'NumberSums move undo failed'
Assert-Game (($puzzle.ExportMarks() -join ',') -eq $initial) 'NumberSums undo changed another cell'
Assert-Game ($puzzle.RevealHint() -and $puzzle.CanUndo) 'Hint does not create undo history'
$puzzle.Undo() | Out-Null
Assert-Game (($puzzle.ExportMarks() -join ',') -eq $initial) 'Hint undo failed'

# A solution satisfying the displayed sums must be accepted even when it differs
# from the hidden generation mask. This 2x2 block has two equivalent diagonals.
for ($r=0; $r -lt 5; $r++) {
    $puzzle.RowTargets[$r]=0
    $puzzle.ColumnTargets[$r]=0
    for ($c=0; $c -lt 5; $c++) { $puzzle.Marks[$r,$c]=0 }
}
$puzzle.Values[0,0]=1; $puzzle.Values[0,1]=1
$puzzle.Values[1,0]=1; $puzzle.Values[1,1]=1
$puzzle.RowTargets[0]=1; $puzzle.RowTargets[1]=1
$puzzle.ColumnTargets[0]=1; $puzzle.ColumnTargets[1]=1
$puzzle.Marks[0,0]=1; $puzzle.Marks[1,1]=1
Assert-Game ($puzzle.IsSolved()) 'First valid diagonal is rejected'
$puzzle.Marks[0,0]=0; $puzzle.Marks[1,1]=0
$puzzle.Marks[0,1]=1; $puzzle.Marks[1,0]=1
Assert-Game ($puzzle.IsSolved()) 'Alternative valid solution is rejected'
foreach ($seed in 1..100) {
    $sliding = [PocketArcade.SlidingPuzzleBoard]::new($seed)
    Assert-Game (-not $sliding.IsSolved) 'Generated Sliding Puzzle is already solved'
    Assert-Game (($sliding.Tiles | Sort-Object -Unique).Count -eq 16) 'Sliding Puzzle lost tiles'
    $copy = [PocketArcade.SlidingPuzzleBoard]::new(0)
    $copy.Restore($sliding.Tiles,0)
    Assert-Game (($copy.Tiles -join ',') -eq ($sliding.Tiles -join ',')) 'Solvable puzzle did not restore'
}
$sliding.Restore([int[]](@(1..15)+@(0)),0)
Assert-Game ($sliding.IsSolved) 'Ordered tiles are not solved'
Assert-Game (-not $sliding.Move(0)) 'Distant tile moved'
Assert-Game ($sliding.Move(14)) 'Neighboring tile cannot move'
Assert-Game (-not $sliding.IsSolved -and $sliding.Moves -eq 1) 'Move did not update state'
Assert-Game ($sliding.Undo() -and $sliding.IsSolved -and $sliding.Moves -eq 0) 'Sliding undo failed'
$invalidTiles=[int[]](@(2,1)+@(3..15)+@(0))
$rejected=$false
try { $sliding.Restore($invalidTiles,0) } catch { $rejected=$true }
Assert-Game ($rejected) 'Unsolvable permutation was accepted'

$memory = [PocketArcade.MemoryBoard]::new(42)
Assert-Game ($memory.Pairs -eq 0 -and -not $memory.IsSolved) 'Memory initial state is wrong'
$first=0
$different=0..15 | Where-Object {$memory.Cards[$_] -ne $memory.Cards[$first]} | Select-Object -First 1
Assert-Game ($memory.Reveal($first)) 'First card did not reveal'
Assert-Game (-not $memory.Reveal($first)) 'Same card selected twice'
Assert-Game ($memory.Reveal($different) -and $memory.PendingMismatch) 'Mismatch did not stay visible'
Assert-Game (-not $memory.Reveal(15)) 'A third card revealed during a mismatch'
$memory.ResolveMismatch()
Assert-Game (-not $memory.IsVisible($first) -and -not $memory.PendingMismatch) 'Mismatch did not hide'
foreach ($value in 1..8) {
    $indices=@(0..15 | Where-Object {$memory.Cards[$_] -eq $value})
    Assert-Game ($indices.Count -eq 2) 'Card pair inventory is wrong'
    $memory.Reveal($indices[0]) | Out-Null
    $memory.Reveal($indices[1]) | Out-Null
    Assert-Game ($memory.Matched[$indices[0]] -and $memory.Matched[$indices[1]]) 'Matching pair was not retained'
}
Assert-Game ($memory.IsSolved -and $memory.Pairs -eq 8 -and $memory.Turns -eq 9) 'Memory completion state is wrong'
Assert-Game (-not $memory.Reveal(0)) 'Matched card can be selected'
$restoredMemory = [PocketArcade.MemoryBoard]::new(0)
$restoredMemory.Restore($memory.Cards,$memory.Matched,$memory.Turns)
Assert-Game ($restoredMemory.IsSolved -and $restoredMemory.Turns -eq 9) 'Memory save restore failed'
Write-Output "PASS: $script:assertions gameplay assertions across four games, including 100 generated NumberSums and 100 generated Sliding Puzzle boards."
