$ErrorActionPreference = 'Stop'
# Checks for the gameplay features added on 2026-11-19: guided Cross Sums,
# multi-tile slides, 2048 animation hints, Sudoku/Minesweeper hints, levelled
# colour-sort boards with solver hints, and logic-puzzle hints/editing.
$scripts = Join-Path $PSScriptRoot '..\Assets\Scripts'
$sources = @('GameModels.cs','ClassicGameModels.cs','NumberGameModels.cs','SortGameModels.cs','LogicPuzzleModels.cs') |
    ForEach-Object { Get-Content -LiteralPath (Join-Path $scripts $_) -Raw }
# Each model file has its own usings; strip them and add one shared header.
$body = ($sources | ForEach-Object { [regex]::Replace($_, '(?m)^using [^;]+;\s*$', '') }) -join "`n"
$checks = @'
namespace PocketArcade
{
    public static class ImprovementChecks
    {
        private static int assertions;
        private static void Check(bool condition, string message) { assertions++; if (!condition) throw new Exception(message); }

        public static int Run()
        {
            CrossSums(); Matching(); Sliding(); NumberSlide(); Sudoku(); Mines(); Sort(); Pointers(); Maze(); Pets(); Rectangles();
            return assertions;
        }

        private static void Matching()
        {
            var board = new MatchingNumbersBoard(1);
            var cells = new[] { 1, 2, 3, 4, 5, 6,  0, 4, 0, 0, 6, 0,  7, 8, 9, 1, 2, 3 };
            board.Restore(cells, 0);
            Check(board.TryMatch(7, 10), "Row pair should match.");
            Check(board.RemoveClearedRows() == 1 && board.Cells.Count == 12, "Cleared row was not removed.");
            Check(board.Score >= 10, "Row bonus missing.");
            Check(board.Cells[6] == 7 && board.Cells[11] == 3, "Rows below did not shift up.");
            Check(board.Undo() && board.Cells.Count == 18 && board.Cells[7] == 4 && board.Score == 0, "Undo did not restore the cleared row.");
            Check(board.RemoveClearedRows() == 0, "Non-empty rows removed.");
            var single = new MatchingNumbersBoard(2); single.Restore(new[] { 0, 0, 0, 0, 0, 0 }, 0);
            Check(single.RemoveClearedRows() == 0 && single.Cells.Count == 6, "The last row must stay.");
            Check(board.Remaining == 14, "Remaining count wrong.");
        }

        private static void CrossSums()
        {
            for (int seed = 1; seed <= 60; seed++)
            {
                var p = new NumberSumsPuzzle(seed * 97);
                // Wrong choices never change marks.
                for (int r = 0; r < 5; r++) for (int c = 0; c < 5; c++)
                {
                    var before = p.ExportMarks();
                    var result = p.Choose(r, c, !p.Solution[r, c]);
                    Check(result == NumberSumsPuzzle.ChoiceResult.Wrong || result == NumberSumsPuzzle.ChoiceResult.Ignored, "Wrong choice accepted.");
                    var after = p.ExportMarks(); for (int i = 0; i < 25; i++) Check(before[i] == after[i], "Wrong choice changed marks.");
                }
                int steps = 0;
                for (int r = 0; r < 5 && !p.IsSolved(); r++) for (int c = 0; c < 5 && !p.IsSolved(); c++)
                {
                    var result = p.Choose(r, c, p.Solution[r, c]);
                    if (result == NumberSumsPuzzle.ChoiceResult.Correct) steps++;
                    Check(result != NumberSumsPuzzle.ChoiceResult.Wrong, "Correct choice rejected.");
                }
                Check(p.IsSolved(), "Guided choices did not solve the puzzle.");
                for (int i = 0; i < 5; i++) Check(p.IsRowComplete(i) && p.IsColumnComplete(i), "Solved puzzle has an incomplete line.");
                Check(steps < 25, "Auto-completion never filled a line.");
                for (int i = 0; i < steps; i++) Check(p.Undo(), "Guided step could not be undone.");
                var marks = p.ExportMarks(); for (int i = 0; i < 25; i++) Check(marks[i] == 0, "Undo did not restore the empty board.");
            }
        }

        private static void Sliding()
        {
            var random = new Random(5);
            for (int seed = 0; seed < 80; seed++)
            {
                var board = new SlidingPuzzleBoard(seed);
                for (int step = 0; step < 60; step++)
                {
                    int index = random.Next(16);
                    var reference = (int[])board.Tiles.Clone(); int empty = board.EmptyIndex; int moves = board.Moves;
                    bool line = board.CanSlideLine(index);
                    Check(line == (index != empty && (index / 4 == empty / 4 || index % 4 == empty % 4)), "Line slide eligibility wrong.");
                    int count = board.SlideLine(index);
                    if (!line) { Check(count == 0, "Ineligible slide moved tiles."); continue; }
                    Check(count == Math.Abs(index / 4 - empty / 4) + Math.Abs(index % 4 - empty % 4), "Slide moved wrong tile count.");
                    Check(board.Tiles[index] == 0 && board.Moves == moves + 1, "Slide gap or move counter wrong.");
                    var sorted = (int[])board.Tiles.Clone(); Array.Sort(sorted); for (int i = 0; i < 16; i++) Check(sorted[i] == i, "Slide lost a tile.");
                    if (step % 7 == 0) { Check(board.Undo(), "Slide undo failed."); for (int i = 0; i < 16; i++) Check(board.Tiles[i] == reference[i], "Slide undo mismatch."); }
                }
            }
        }

        private static void NumberSlide()
        {
            for (int seed = 0; seed < 60; seed++)
            {
                var board = new NumberSlideBoard(seed);
                var directions = new[] { SlideDirection.Left, SlideDirection.Up, SlideDirection.Right, SlideDirection.Down };
                for (int step = 0; step < 300 && board.HasMoves; step++)
                {
                    int before = 0; foreach (var v in board.Cells) if (v != 0) before++;
                    if (!board.Move(directions[(step * 7 + seed) % 4])) continue;
                    Check(board.LastSpawn >= 0 && (board.Cells[board.LastSpawn] == 2 || board.Cells[board.LastSpawn] == 4), "Spawn index wrong.");
                    int merges = 0; foreach (var m in board.LastMerged) if (m) merges++;
                    int after = 0; foreach (var v in board.Cells) if (v != 0) after++;
                    Check(after == before - merges + 1, "Merge flags disagree with tile count.");
                }
            }
        }

        private static void Sudoku()
        {
            for (int seed = 0; seed < 12; seed++)
            {
                var board = new SudokuBoard(seed * 13, seed % 3);
                var solution = board.Solution;
                for (int i = 0; i < 81; i++) { Check(solution[i] >= 1 && solution[i] <= 9, "Solution digit range."); if (board.Givens[i] != 0) Check(solution[i] == board.Givens[i], "Solution ignores givens."); }
                int empty = Array.IndexOf(board.Cells, 0);
                int wrong = solution[empty] % 9 + 1;
                // Notes on a peer get cleared by PlaceDigit.
                int peer = -1; for (int i = 0; i < 81; i++) if (i != empty && board.Cells[i] == 0 && SudokuBoard.IsPeer(i, empty)) { peer = i; break; }
                if (peer >= 0) { board.SetCell(peer, wrong, true); Check((board.Notes[peer] & (1 << wrong)) != 0, "Note not set."); }
                Check(board.PlaceDigit(empty, wrong), "PlaceDigit rejected.");
                Check(board.IsWrong(empty), "Wrong digit not detected.");
                if (peer >= 0) Check((board.Notes[peer] & (1 << wrong)) == 0, "Peer note not cleared.");
                Check(board.Undo() && board.Cells[empty] == 0, "PlaceDigit undo failed.");
                board.PlaceDigit(empty, wrong);
                Check(board.RevealHint(empty) == empty && !board.IsWrong(empty), "Hint did not fix the preferred mistake.");
                int guard = 0;
                while (!board.IsSolved && guard++ < 90) Check(board.RevealHint(-1) >= 0, "Hint stalled.");
                Check(board.IsSolved, "Hints did not solve the board.");
                for (int d = 1; d <= 9; d++) Check(board.CountRemaining(d) == 0, "Digit count wrong after solve.");
            }
        }

        private static void Mines()
        {
            for (int seed = 0; seed < 40; seed++)
            {
                var board = new MinesweeperBoard(seed, 9, 9, 10);
                int guard = 0;
                while (!board.Won && !board.Lost && guard++ < 100)
                {
                    int hint = board.FindSafeHint();
                    Check(hint >= 0, "No hint before the board is won.");
                    Check(board.Reveal(hint), "Hint reveal rejected.");
                    Check(!board.Lost, "Hint pointed at a mine.");
                }
                Check(board.Won, "Following hints did not win.");
                Check(board.FindSafeHint() == -1, "Hint offered after win.");
            }
        }

        private static void Sort()
        {
            foreach (var water in new[] { true, false })
            for (int level = 1; level <= 14; level += water ? 2 : 1)
            for (int seed = 0; seed < 3; seed++)
            {
                ColorSortBoard board = water ? (ColorSortBoard)new WaterSortBoard(seed * 101 + level, level) : new NutsAndBoltsBoard(seed * 101 + level, level);
                if (water) Check(board.Colors == ColorSortBoard.ColorsForLevel(level) && board.Height == ColorSortBoard.Capacity && board.Tubes == board.Colors + 3, "Level dimensions wrong.");
                else Check(board.Colors == NutsAndBoltsBoard.ColorsForNutsLevel(level) && board.Height == NutsAndBoltsBoard.HeightForNutsLevel(level) && board.Tubes == board.Colors + 3, "Nuts level dimensions wrong.");
                Check(!board.IsSolved, "Level starts solved.");
                Check(board.IsLocked(board.ExtraTube) && !board.CanMove(0, board.ExtraTube), "Spare tube usable while locked.");
                foreach (var move in board.InitialSolution())
                {
                    // Both games move the whole matching top run that fits.
                    int source = board.Count(move.From), target = board.Count(move.To), color = board.ColorAt(move.From, source - 1), run = 0;
                    while (run < source && board.ColorAt(move.From, source - 1 - run) == color) run++;
                    int expected = Math.Min(run, board.Height - target);
                    Check(board.Move(move.From, move.To), "Level witness has an illegal move.");
                    Check(board.Count(move.From) == source - expected && board.Count(move.To) == target + expected, "Move did not transfer the whole matching run.");
                }
                Check(board.IsSolved, "Level witness does not solve.");
                var replay = water ? (ColorSortBoard)new WaterSortBoard(seed * 101 + level, level) : new NutsAndBoltsBoard(seed * 101 + level, level);
                int guard = 0;
                while (!replay.IsSolved && guard++ < 400)
                {
                    var hint = replay.Hint();
                    Check(hint.HasValue, "Solvable level gave no hint.");
                    Check(replay.Move(hint.Value.From, hint.Value.To), "Hint move illegal.");
                }
                Check(replay.IsSolved, "Following hints did not solve.");
                var fresh = water ? (ColorSortBoard)new WaterSortBoard(seed * 101 + level, level) : new NutsAndBoltsBoard(seed * 101 + level, level);
                Check(fresh.UnlockExtraTube() && !fresh.UnlockExtraTube(), "Spare tube unlock should happen once.");
                var first = fresh.Hint().Value; fresh.Move(first.From, first.To);
                var save = fresh.ExportSave();
                var restored = water ? (ColorSortBoard)new WaterSortBoard(seed * 101 + level, level) : new NutsAndBoltsBoard(seed * 101 + level, level);
                restored.Restore(save);
                Check(restored.ExtraUnlocked && restored.Moves == 1 && restored.CanUndo, "Level save round trip failed.");
                bool rejected = false; save.level = level + 1;
                try { restored.Restore(save); } catch (ArgumentException) { rejected = true; }
                Check(rejected, "Save from another level accepted.");
            }
            // Legacy boards keep their dimensions and have no spare tube.
            var legacy = new WaterSortBoard(7);
            Check(legacy.Tubes == ColorSortBoard.ContainerCount && legacy.Colors == ColorSortBoard.ColorCount && legacy.ExtraTube == -1, "Legacy board changed.");
        }

        private static void Pointers()
        {
            for (int size = 4; size <= 8; size++)
            for (int seed = 0; seed < 10; seed++)
            {
                var board = new PointerBoard(seed, size);
                for (int i = 0; i < size * size; i++) Check((board.Blocker(i) < 0) == board.CanRemove(i), "Blocker disagrees with CanRemove.");
                int guard = 0;
                while (!board.IsSolved && guard++ < 100) { int hint = board.Hint(); Check(hint >= 0 && board.Remove(hint), "Pointer hint failed."); }
                Check(board.IsSolved, "Pointer hints did not solve.");
            }
        }

        private static void Maze()
        {
            for (int seed = 0; seed < 25; seed++)
            {
                var board = new MazePaintBoard(seed);
                int guard = 0;
                while (!board.IsSolved && guard++ < 200)
                {
                    int hint = board.Hint(); Check(hint >= 0, "Maze hint missing on a solvable path.");
                    int from = board.Position; var path = board.PathOf(from, hint);
                    Check(board.Move(hint), "Maze hint move illegal.");
                    Check(path.Length > 0 && path[path.Length - 1] == board.Position, "Maze path does not end at the ball.");
                }
                Check(board.IsSolved && board.Hint() == -1, "Maze hints did not solve.");
            }
        }

        private static void Pets()
        {
            for (int seed = 0; seed < 40; seed++)
            {
                var board = new PetdokuBoard(seed);
                var solution = board.Solution();
                // Auto-cross after a correct pet never crosses another answer.
                int cell = solution[0];
                Check(board.SetMark(cell, 1), "SetMark failed.");
                board.AutoCross(cell);
                for (int row = 1; row < PetdokuBoard.Size; row++) Check(board.Mark(row * PetdokuBoard.Size + solution[row]) != 2, "Auto-cross removed an answer.");
                Check(board.Undo() && board.Mark(cell) == 0, "Pet undo failed.");
                // A wrong pet is removed by the hint first.
                int wrong = (solution[0] + 2) % PetdokuBoard.Size; board.SetMark(wrong, 1);
                Check(board.ApplyHint() == wrong && board.Mark(wrong) == 0, "Hint did not remove the wrong pet.");
                int guard = 0;
                while (!board.IsSolved && guard++ < 20) Check(board.ApplyHint() >= 0, "Pet hint stalled.");
                Check(board.IsSolved, "Pet hints did not solve.");
            }
        }

        private static void Rectangles()
        {
            for (int seed = 0; seed < 40; seed++)
            {
                var board = new ShikakuBoard(seed);
                int first, second, wrong, guard = 0;
                while (!board.IsSolved && guard++ < 40)
                {
                    Check(board.Hint(out first, out second, out wrong), "Rectangle hint missing.");
                    int area, clue; board.Measure(first, second, out area, out clue);
                    Check(area == clue, "Hint rectangle area mismatch.");
                    Check(board.PlaceRectangle(first, second), "Hint rectangle rejected.");
                }
                Check(board.IsSolved, "Rectangle hints did not solve.");
                Check(board.RemoveAt(0) && board.Owner(0) == 0 && !board.IsSolved, "RemoveAt failed.");
                var restored = ShikakuBoard.FromSave(board.Save());
                for (int i = 0; i < 36; i++) Check((restored.Owner(i) == 0) == (board.Owner(i) == 0), "RemoveAt save round trip failed.");
                Check(board.Hint(out first, out second, out wrong) && board.PlaceRectangle(first, second) && board.IsSolved, "Hint after removal failed.");
            }
        }
    }
}
'@
$header = "using System;`nusing System.Collections.Generic;`nusing System.Linq;`n"
Add-Type -TypeDefinition ($header + $body + "`n" + $checks)
$watch = [Diagnostics.Stopwatch]::StartNew()
$count = [PocketArcade.ImprovementChecks]::Run()
Write-Output "PASS: $count improvement-feature assertions in $([Math]::Round($watch.Elapsed.TotalSeconds,2)) seconds. Independent rules only."
