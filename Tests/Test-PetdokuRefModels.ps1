$ErrorActionPreference = 'Stop'
# Compiles the recorded-style Petdoku model with Windows PowerShell's C# 5
# compiler (same as the other model suites) and checks generation, unique
# solutions, tap/drag/heart rules, hints, undo and saves.
$projectRoot = Split-Path $PSScriptRoot -Parent
$source = Get-Content -Raw -LiteralPath (Join-Path $projectRoot 'Assets\Scripts\PetdokuRefModels.cs')
$checks = @'
namespace PocketArcade.Tests
{
    using System;
    using System.Collections.Generic;
    public static class PetdokuRefChecks
    {
        public static int Assertions;
        static void Check(bool value, string message) { Assertions++; if (!value) throw new Exception(message); }
        static bool Rejects(PetdokuRefSave save)
        {
            try { PetdokuRefBoard.FromSave(save); return false; } catch (ArgumentException) { return true; }
        }
        static int FirstWrongEmpty(PetdokuRefBoard b)
        {
            for (int i = 0; i < b.Cells; i++) if (b.Mark(i) == PetdokuRefBoard.Empty && !b.IsSolutionCell(i)) return i;
            return -1;
        }
        public static int Run()
        {
            // Recorded Medium level 1.
            var rec = PetdokuRefBoard.Create(1, 1, 12345);
            int[] regions = { 0,1,1,0,0,2, 0,0,1,0,0,2, 0,0,0,0,0,0, 3,0,0,0,0,0, 3,0,0,0,4,4, 5,5,0,0,0,0 };
            int[] solution = { 2, 5, 3, 0, 4, 1 };
            Check(rec.Size == 6, "Recorded board is not 6x6.");
            for (int i = 0; i < 36; i++) Check(rec.Region(i) == regions[i], "Recorded region differs at " + i);
            for (int r = 0; r < 6; r++) Check(rec.SolutionColumn(r) == solution[r], "Recorded solution differs.");
            Check(rec.IsGiven(15) && rec.Mark(15) == PetdokuRefBoard.Cat && rec.GivenCount == 1 && rec.CatsPlaced == 1, "Recorded given cat missing.");
            Check(rec.CountSolutions(5) == 1, "Recorded level is not unique.");
            Check(rec.Lives == 3 && rec.Hints == 1, "Recorded hearts/hints wrong.");
            // Recorded wrong X: r1c5 is flagged before r4c4 (reading order).
            rec.Tap(11); rec.Tap(28);
            int kind; int flagged = rec.FindHint(out kind);
            Check(flagged == 11 && kind == PetdokuRefBoard.HintWrongCross, "Hint did not flag the first wrong X.");
            Check(rec.ApplyHint(out kind) == 11 && rec.Mark(11) == PetdokuRefBoard.Empty && rec.Hints == 0, "Hint apply failed.");
            Check(rec.FindHint(out kind) == 28, "Second wrong X not found.");
            Check(rec.Tap(15) == PetdokuRefBoard.TapNone, "Given cat changed.");

            for (int tier = 0; tier < 5; tier++)
            for (int level = 1; level <= 24; level++)
            {
                int seed = level * 9973 + 10 * 131 + 7 + tier * 101;
                var board = PetdokuRefBoard.Create(tier, level, seed);
                int n = board.Size;
                Check(n == PetdokuRefBoard.SizeForTier(tier), "Wrong size for tier.");
                Check(board.CountSolutions(2) == 1, "Puzzle not unique: tier " + tier + " level " + level);
                Check(board.GivenCount < n && !board.IsSolved, "Puzzle starts solved.");
                // Regions: n of them, each connected.
                var sizes = new int[n];
                for (int i = 0; i < n * n; i++) { Check(board.Region(i) >= 0 && board.Region(i) < n, "Region out of range."); sizes[board.Region(i)]++; }
                for (int r = 0; r < n; r++)
                {
                    Check(sizes[r] > 0, "Empty region.");
                    if (r > 0) Check(sizes[r] <= sizes[r - 1], "Regions not ordered by size.");
                    int start = -1; for (int i = 0; i < n * n; i++) if (board.Region(i) == r) { start = i; break; }
                    var seen = new bool[n * n]; var stack = new Stack<int>(); stack.Push(start); seen[start] = true; int reached = 0;
                    while (stack.Count > 0)
                    {
                        int c = stack.Pop(); reached++;
                        int[] around = { c % n > 0 ? c - 1 : -1, c % n < n - 1 ? c + 1 : -1, c >= n ? c - n : -1, c < n * n - n ? c + n : -1 };
                        foreach (int j in around) if (j >= 0 && !seen[j] && board.Region(j) == r) { seen[j] = true; stack.Push(j); }
                    }
                    Check(reached == sizes[r], "Region not connected.");
                }
                // Solution is one per row/column/region, not touching.
                int cols = 0, regs = 0;
                for (int r = 0; r < n; r++)
                {
                    int c = board.SolutionColumn(r);
                    Check((cols & (1 << c)) == 0 && (regs & (1 << board.Region(r * n + c))) == 0, "Solution repeats.");
                    if (r > 0) Check(Math.Abs(board.SolutionColumn(r - 1) - c) > 1, "Solution cats touch.");
                    cols |= 1 << c; regs |= 1 << board.Region(r * n + c);
                }
                // Tap cycle and hearts.
                int wrong = FirstWrongEmpty(board);
                Check(board.Tap(wrong) == PetdokuRefBoard.TapCrossed && board.Mark(wrong) == PetdokuRefBoard.Cross, "Tap did not mark X.");
                Check(board.Tap(wrong) == PetdokuRefBoard.TapWrongCat && board.Lives == 2 && board.Mark(wrong) == PetdokuRefBoard.Cross, "Wrong cat not rejected.");
                Check(board.Undo() && board.Mark(wrong) == PetdokuRefBoard.Empty && board.Lives == 2, "Undo wrong.");
                int right = -1;
                for (int r = 0; r < n && right < 0; r++) { int c = r * n + board.SolutionColumn(r); if (!board.IsGiven(c)) right = c; }
                Check(board.Tap(right) == PetdokuRefBoard.TapCrossed && board.Tap(right) == PetdokuRefBoard.TapCatPlaced && board.Mark(right) == PetdokuRefBoard.Cat, "Correct cat refused.");
                Check(board.Tap(right) == PetdokuRefBoard.TapCleared && board.Mark(right) == PetdokuRefBoard.Empty, "Cat not cleared.");
                // Original input: single tap toggles X, double-tap places a cat.
                board.Restart();
                Check(board.ToggleCross(wrong) == PetdokuRefBoard.TapCrossed && board.Mark(wrong) == PetdokuRefBoard.Cross, "Single tap did not cross.");
                Check(board.ToggleCross(wrong) == PetdokuRefBoard.TapUncrossed && board.Mark(wrong) == PetdokuRefBoard.Empty && board.Lives == 3, "Second single tap must uncross, never place a cat.");
                Check(board.PlaceCat(wrong) == PetdokuRefBoard.TapWrongCat && board.Lives == 2 && board.Mark(wrong) == PetdokuRefBoard.Cross, "Wrong double-tap must cost a heart and leave an X.");
                Check(board.PlaceCat(right) == PetdokuRefBoard.TapCatPlaced && board.Mark(right) == PetdokuRefBoard.Cat, "Double-tap did not place the right cat.");
                Check(board.PlaceCat(right) == PetdokuRefBoard.TapNone, "Double-tap on a cat changed it.");
                Check(board.ToggleCross(right) == PetdokuRefBoard.TapCleared && board.Mark(right) == PetdokuRefBoard.Empty, "Tap did not clear a placed cat.");
                int givenCell = -1; for (int i = 0; i < n * n; i++) if (board.IsGiven(i)) { givenCell = i; break; }
                if (givenCell >= 0) Check(board.ToggleCross(givenCell) == PetdokuRefBoard.TapNone && board.PlaceCat(givenCell) == PetdokuRefBoard.TapNone, "Given cat changed by input.");
                Check(!board.Revive(), "Revive allowed with hearts left.");
                board.PlaceCat(wrong); board.PlaceCat(wrong);
                Check(board.IsFailed && board.PlaceCat(right) == PetdokuRefBoard.TapNone && board.ToggleCross(right) == PetdokuRefBoard.TapNone, "Failed board still playable.");
                Check(board.Revive() && board.Lives == 1 && !board.IsFailed && board.Mark(wrong) == PetdokuRefBoard.Cross, "Save me did not give one heart back with the board kept.");
                // Drag marks only empty squares, one undo step per stroke.
                board.Restart();
                Check(board.Lives == 3 && !board.CanUndo, "Restart did not reset.");
                int a = -1, b2 = -1;
                for (int i = 0; i < n * n; i++) if (!board.IsGiven(i)) { if (a < 0) a = i; else if (b2 < 0) { b2 = i; break; } }
                Check(board.DragCross(a, 1) && board.DragCross(b2, 1) && !board.DragCross(a, 1), "Drag marking wrong.");
                Check(board.Undo() && board.Mark(a) == PetdokuRefBoard.Empty && board.Mark(b2) == PetdokuRefBoard.Empty && !board.CanUndo, "Drag stroke not one undo step.");
                foreach (int i in new[] { a, b2 }) if (!board.IsGiven(i)) board.DragCross(i, 2);
                // Save round trip mid-game.
                var restored = PetdokuRefBoard.FromSave(board.Save());
                for (int i = 0; i < n * n; i++) Check(restored.Mark(i) == board.Mark(i) && restored.Region(i) == board.Region(i) && restored.IsGiven(i) == board.IsGiven(i), "Save lost state.");
                Check(restored.Lives == board.Lives && restored.Hints == board.Hints && restored.Tier == tier && restored.Level == level, "Save lost counters.");
                var bad = board.Save(); bad.marks[wrong] = PetdokuRefBoard.Cat; Check(Rejects(bad), "Wrong saved cat accepted.");
                bad = board.Save(); bad.solution[0] = bad.solution[1]; Check(Rejects(bad), "Bad solution accepted.");
                bad = board.Save(); bad.version = 1; Check(Rejects(bad), "Old version accepted.");
                // Hints alone solve the puzzle.
                int guard = 0;
                while (!board.IsSolved && guard++ < 200) Check(board.ApplyHint(out kind) >= 0, "Hint failed.");
                Check(board.IsSolved && board.CatsPlaced == n, "Hints did not solve.");
                Check(board.Tap(wrong) == PetdokuRefBoard.TapNone && board.FindHint(out kind) < 0, "Solved board still playable.");
                // Three wrong cats fail the level.
                var lose = PetdokuRefBoard.Create(tier, level, seed);
                int w = FirstWrongEmpty(lose); lose.Tap(w);
                for (int k = 0; k < 3; k++) lose.Tap(w);
                Check(lose.IsFailed && lose.Lives == 0 && lose.Tap(w) == PetdokuRefBoard.TapNone, "Hearts did not run out.");
                // Determinism.
                var again = PetdokuRefBoard.Create(tier, level, seed);
                var fresh = PetdokuRefBoard.Create(tier, level, seed);
                for (int i = 0; i < n * n; i++) Check(again.Region(i) == fresh.Region(i) && again.IsGiven(i) == fresh.IsGiven(i), "Generation not deterministic.");
            }
            return Assertions;
        }
    }
}
'@
Add-Type -TypeDefinition ($source + "`n" + $checks)
$watch = [Diagnostics.Stopwatch]::StartNew()
$count = [PocketArcade.Tests.PetdokuRefChecks]::Run()
Write-Output ("PASS: {0} recorded-style Petdoku model assertions in {1:N2} seconds. Independent rules only, not original-app parity." -f $count, $watch.Elapsed.TotalSeconds)
