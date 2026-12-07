$ErrorActionPreference = 'Stop'
Add-Type -Path (Join-Path $PSScriptRoot '..\Assets\Scripts\NumberGameModels.cs')
$script:assertions = 0
function Assert-Number($condition, $message) {
    $script:assertions++
    if (-not $condition) { throw $message }
}
function Assert-Rejected([scriptblock]$action, $message) {
    $rejected = $false
    try { & $action } catch { $rejected = $true }
    Assert-Number $rejected $message
}
function New-Slide([int[]]$cells) {
    $board = [PocketArcade.NumberSlideBoard]::new(42)
    $state = [PocketArcade.NumberSlideSave]::new()
    $state.cells = $cells
    $state.rngState = 8765
    $board.Restore($state)
    return $board
}

$watch = [Diagnostics.Stopwatch]::StartNew()
foreach ($difficulty in 0..2) {
    foreach ($seed in 1..15) {
        $sudoku = [PocketArcade.SudokuBoard]::new($seed,$difficulty)
        Assert-Number ([PocketArcade.SudokuBoard]::CountSolutions($sudoku.Givens,2) -eq 1) 'Sudoku generation did not preserve exactly one solution'
        Assert-Number (-not $sudoku.IsSolved) 'Sudoku starts solved'
        $same = [PocketArcade.SudokuBoard]::new($seed,$difficulty)
        Assert-Number (($sudoku.Givens -join ',') -eq ($same.Givens -join ',')) 'Sudoku seed not deterministic'
        $givenCount = @($sudoku.Givens | Where-Object { $_ -ne 0 }).Count
        Assert-Number ($givenCount -ge @(42,34,28)[$difficulty] -and $givenCount -lt 81) 'Sudoku clue removal exceeded its target'
        $editable = -1
        for ($i=0; $i -lt 81; $i++) {
            if ($sudoku.Givens[$i] -ne 0) {
                Assert-Number (-not $sudoku.SetCell($i,0,$false)) 'Sudoku permits changing a given'
            } elseif ($editable -lt 0) { $editable = $i }
        }
        Assert-Number ($sudoku.SetCell($editable,3,$true)) 'Sudoku note failed'
        Assert-Number ($sudoku.Notes[$editable] -eq 8) 'Sudoku note mask wrong'
        Assert-Number ($sudoku.SetCell($editable,3,$true) -and $sudoku.Notes[$editable] -eq 0) 'Sudoku note toggle failed'
        Assert-Number ($sudoku.Undo() -and $sudoku.Notes[$editable] -eq 8) 'Sudoku note undo failed'
        Assert-Number ($sudoku.SetCell($editable,5,$false) -and $sudoku.Notes[$editable] -eq 0) 'Digit failed to clear cell notes'
        Assert-Number ($sudoku.Undo() -and $sudoku.Cells[$editable] -eq 0 -and $sudoku.Notes[$editable] -eq 8) 'Digit undo failed'
        $save = $sudoku.Save()
        $same.Restore($save)
        Assert-Number (($same.Cells -join ',') -eq ($sudoku.Cells -join ',')) 'Sudoku save lost cells'
        Assert-Number (($same.Notes -join ',') -eq ($sudoku.Notes -join ',')) 'Sudoku save lost notes'
        $save.cells[$editable] = 9
        Assert-Number ($same.Cells[$editable] -eq 0) 'Sudoku restore aliases external arrays'
        $bad = $sudoku.Save(); $bad.givens[0] = 11
        Assert-Rejected { $same.Restore($bad) } 'Invalid Sudoku given accepted'
    }
}
# An independent solved grid establishes completion and duplicate checking without reading private solver state.
$solved = [int[]]@(for ($row=0; $row -lt 9; $row++) { for ($column=0; $column -lt 9; $column++) { ($row*3+[Math]::Floor($row/3)+$column)%9+1 } })
$s = [PocketArcade.SudokuBoard]::new(9,0); $state = $s.Save(); $state.givens = $solved.Clone(); $state.cells = $solved.Clone(); $state.notes = [int[]]::new(81); $s.Restore($state)
Assert-Number $s.IsSolved 'Valid completed Sudoku rejected'
$state.givens[0] = 0; $state.cells[0] = 0; $s.Restore($state)
Assert-Number (-not $s.IsSolved) 'Incomplete Sudoku counted solved'
Assert-Number ($s.SetCell(0,2,$false) -and $s.IsConflict(0)) 'Sudoku conflict not detected'
Assert-Number (-not $s.IsSolved) 'Conflicting Sudoku counted solved'
Assert-Number ($s.SetCell(0,1,$false) -and $s.IsSolved) 'Correct last digit did not complete puzzle'
Assert-Number (-not $s.SetCell(0,2,$false)) 'Completed Sudoku accepts edits'
Assert-Number ($s.Undo() -and -not $s.IsSolved) 'Completion cannot be undone'
Assert-Number (-not $s.SetCell(-1,4,$false)) 'Invalid Sudoku index accepted'

foreach ($difficulty in 0..2) {
    $size = @(9,12,16)[$difficulty]; $mines = @(10,22,40)[$difficulty]
    foreach ($seed in 1..15) {
        foreach ($first in @(0,[int]($size*$size/2),($size*$size-1))) {
            $board = [PocketArcade.MinesweeperBoard]::new($seed,$size,$size,$mines)
            Assert-Number ($board.Reveal($first)) 'First Minesweeper reveal failed'
            Assert-Number (-not $board.Lost -and $board.AdjacentMines($first) -eq 0) 'First reveal is not a safe zero'
            Assert-Number ($board.IsLogicSolvable($first)) "Minesweeper seed $seed size $size was not proven solvable by clues"
            Assert-Number (@($board.Mines | Where-Object { $_ }).Count -eq $mines) 'Mine inventory wrong'
            $same = [PocketArcade.MinesweeperBoard]::new($seed,$size,$size,$mines); $same.Reveal($first) | Out-Null
            Assert-Number (($same.Mines -join ',') -eq ($board.Mines -join ',')) 'Minesweeper layout not deterministic'
            $same.Restore($board.Save())
            Assert-Number (($same.Revealed -join ',') -eq ($board.Revealed -join ',')) 'Minesweeper save lost revealed cells'
            for ($i=0; $i -lt $board.Mines.Length; $i++) {
                if (-not $board.Mines[$i]) { $board.Reveal($i) | Out-Null }
            }
            Assert-Number ($board.Won -and -not $board.Lost) 'Revealing all safe cells did not win'
            Assert-Number (-not $board.ToggleFlag(0)) 'Terminal Minesweeper accepts flags'
        }
    }
}
$m = [PocketArcade.MinesweeperBoard]::new(77,9,9,10)
Assert-Number ($m.ToggleFlag(0) -and -not $m.Reveal(0) -and -not $m.Started) 'Flagged first square revealed or generated board'
Assert-Number ($m.ToggleFlag(0) -and $m.Reveal(0)) 'Flag removal or first reveal failed'
$mineIndex = [Array]::IndexOf($m.Mines,$true)
Assert-Number ($m.Reveal($mineIndex) -and $m.Lost -and -not $m.Won) 'Mine did not cause loss'
Assert-Number (-not $m.Reveal(1) -and -not $m.ToggleFlag(1)) 'Losing board accepts input'
$save = $m.Save(); $restored = [PocketArcade.MinesweeperBoard]::new(1,9,9,10); $restored.Restore($save)
Assert-Number $restored.Lost 'Minesweeper loss not restored'
$save.lost = $false
Assert-Rejected { $restored.Restore($save) } 'Inconsistent mine-loss save accepted'
$pre = [PocketArcade.MinesweeperBoard]::new(50,9,9,10); $pre.ToggleFlag(5) | Out-Null
$preSave = $pre.Save(); $restored.Restore($preSave)
Assert-Number (-not $restored.Started -and $restored.Flags[5]) 'Pre-reveal flag did not persist'
# Exact chord examples: one mine adjacent to opened cell; a wrong flag must be dangerous.
$m = [PocketArcade.MinesweeperBoard]::new(1,5,5,1); $save = $m.Save(); $save.started=$true; $save.mines[0]=$true; $save.revealed[6]=$true; $save.flags[0]=$true; $m.Restore($save)
Assert-Number ($m.Chord(6) -and -not $m.Lost) 'Correct chord failed'
$save.flags[0]=$false; $save.flags[1]=$true; $m.Restore($save)
Assert-Number ($m.Chord(6) -and $m.Lost) 'Wrong chord flags did not expose mine'

foreach ($seed in 1..100) {
    $slide = [PocketArcade.NumberSlideBoard]::new($seed); $same = [PocketArcade.NumberSlideBoard]::new($seed)
    Assert-Number (@($slide.Cells | Where-Object { $_ -ne 0 }).Count -eq 2) 'Number Slide must start with two tiles'
    Assert-Number (($slide.Cells -join ',') -eq ($same.Cells -join ',')) 'Number Slide seed not deterministic'
    foreach ($direction in @('Left','Up','Right','Down')) {
        $before=$slide.Save(); $moved=$slide.Move([PocketArcade.SlideDirection]::$direction)
        if ($moved) {
            $after=$slide.Save(); Assert-Number ($slide.Undo()) 'Number Slide undo unavailable after move'
            Assert-Number (($slide.Cells -join ',') -eq ($before.cells -join ',') -and $slide.Score -eq $before.score) 'Undo lost board or score'
            $slide.Move([PocketArcade.SlideDirection]::$direction) | Out-Null
            Assert-Number (($slide.Cells -join ',') -eq ($after.cells -join ',') -and $slide.Score -eq $after.score) 'Undo did not restore deterministic next spawn'
            $same.Restore($slide.Save()); Assert-Number (($same.Cells -join ',') -eq ($slide.Cells -join ',')) 'Number Slide restore lost tiles'
            Assert-Number ($same.Undo() -and ($same.Cells -join ',') -eq ($before.cells -join ',')) 'Number Slide persisted undo failed'
        }
    }
}
$slide=New-Slide ([int[]]@(2,2,2,2, 0,0,0,0, 0,0,0,0, 0,0,0,0)); $slide.Move([PocketArcade.SlideDirection]::Left) | Out-Null
Assert-Number ($slide.Cells[0] -eq 4 -and $slide.Cells[1] -eq 4 -and $slide.Score -eq 8) 'Merge-once rule failed for 2,2,2,2'
$slide=New-Slide ([int[]]@(2,2,4,0, 0,0,0,0, 0,0,0,0, 0,0,0,0)); $slide.Move([PocketArcade.SlideDirection]::Left) | Out-Null
Assert-Number ($slide.Cells[0] -eq 4 -and $slide.Cells[1] -eq 4 -and $slide.Score -eq 4) 'A new merged tile merged again in same move'
$slide=New-Slide ([int[]]@(2,0,0,0, 0,0,0,0, 0,0,0,0, 0,0,0,0)); $before=$slide.Save();
Assert-Number (-not $slide.Move([PocketArcade.SlideDirection]::Left)) 'No-op move counted as successful'
Assert-Number (($slide.Cells -join ',') -eq ($before.cells -join ',') -and -not $slide.CanUndo) 'No-op spawned a tile or changed undo'
$slide=New-Slide ([int[]]@(2,4,2,4, 4,2,4,2, 2,4,2,4, 4,2,4,2))
Assert-Number (-not $slide.HasMoves) 'Full alternating board not terminal'
foreach ($direction in @('Left','Right','Up','Down')) { Assert-Number (-not $slide.Move([PocketArcade.SlideDirection]::$direction)) 'Terminal board accepted move' }
$slide=New-Slide ([int[]]@(1024,1024,2,4, 4,2,4,2, 2,4,2,4, 4,2,4,2)); $slide.Move([PocketArcade.SlideDirection]::Left) | Out-Null
Assert-Number ($slide.Won -and $slide.Cells[0] -eq 2048) '2048 goal not detected'
$bad=$slide.Save(); $bad.cells[1]=3
Assert-Rejected { $slide.Restore($bad) } 'Non-power-of-two tile accepted'
Assert-Rejected { $slide.Move([PocketArcade.SlideDirection]99) } 'Invalid direction accepted'
$watch.Stop()
Write-Output "PASS: $script:assertions number-game model assertions in $([Math]::Round($watch.Elapsed.TotalSeconds,2)) seconds. This tests independent rules, not original-app parity or Unity visuals."
