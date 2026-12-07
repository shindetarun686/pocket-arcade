$ErrorActionPreference = 'Stop'
# Compiles the Number Merge (115_NUMBERDROP) reference model with Windows
# PowerShell's C# 5 compiler and checks landing, multi-neighbour merges,
# chained combos, full-column merges, elimination, game over, undo and saves.
$projectRoot = Split-Path $PSScriptRoot -Parent
$source = Get-Content -Raw -LiteralPath (Join-Path $projectRoot 'Assets\Scripts\NumberDropRefModels.cs')
$checks = @'
namespace PocketArcade.Tests
{
    using System;
    using System.Collections.Generic;
    public static class NumberDropRefChecks
    {
        public static int Assertions;
        static void Check(bool value, string message) { Assertions++; if (!value) throw new Exception(message); }
        static bool Rejects(Action action) { try { action(); return false; } catch (ArgumentException) { return true; } }
        const int C = NumberDropRefBoard.Columns;

        static int[] Empty(NumberDropRefBoard b) { return new int[b.Cells.Length]; }
        static int Cell(NumberDropRefBoard b, int col, int row) { return row * C + col; }

        static void Invariants(NumberDropRefBoard b)
        {
            for (int c = 0; c < C; c++)
                for (int r = 0; r < b.Rows - 1; r++)
                    Check(!(b.Cells[r * C + c] != 0 && b.Cells[(r + 1) * C + c] == 0), "Floating block.");
            for (int i = 0; i < b.Cells.Length; i++)
            {
                if (b.Cells[i] == 0) continue;
                Check(b.Cells[i] >= b.MinPower, "Block below the minimum survived elimination.");
                if (i % C < C - 1) Check(b.Cells[i] != b.Cells[i + 1], "Unmerged horizontal pair.");
                if (i / C < b.Rows - 1) Check(b.Cells[i] != b.Cells[i + C], "Unmerged vertical pair.");
            }
            Check(b.CurrentPower >= b.MinPower && b.NextPower >= b.MinPower, "Spawn below the minimum.");
        }

        public static int Run()
        {
            // Sizes and spawn.
            for (int t = 0; t < 5; t++)
            {
                var fresh = new NumberDropRefBoard(11 + t, t);
                Check(fresh.Rows == (t < 2 ? 7 : 6) && fresh.Cells.Length == C * fresh.Rows, "Board size wrong for tier " + t);
                Check(fresh.CurrentPower >= 1 && fresh.CurrentPower <= 6 && fresh.NextPower >= 1 && fresh.UndosLeft == 3, "Bad first blocks.");
                Check(!fresh.IsOver && !fresh.CanUndo && fresh.Score == 0, "Fresh board state wrong.");
            }
            Check(Rejects(() => new NumberDropRefBoard(1, 5)) && Rejects(() => new NumberDropRefBoard(1, -1)), "Bad tier accepted.");

            // Landing at the bottom of an empty column.
            var b = new NumberDropRefBoard(5, 1); int R = b.Rows;
            b.SetForTest(Empty(b), 2, 1);
            Check(b.LandingRow(3) == R - 1 && b.Drop(3), "Drop refused.");
            Check(b.Cells[Cell(b, 3, R - 1)] == 2 && b.Score == 0 && b.LastCombo == 0, "Block did not land at the bottom.");
            Check(b.LastSteps.Count == 1 && b.LastSteps[0].Kind == NumberDropRefStep.Land, "Land step missing.");
            Check(b.CurrentPower == 1, "Upcoming block not promoted.");
            Check(!b.Drop(-1) && !b.Drop(C), "Out-of-range column accepted.");

            // Same number below: doubles.
            var cells = Empty(b); cells[Cell(b, 0, R - 1)] = 1;
            b.SetForTest(cells, 1, 3); b.Score = 0;
            Check(b.Drop(0) && b.Cells[Cell(b, 0, R - 1)] == 2 && b.Cells[Cell(b, 0, R - 2)] == 0, "Vertical merge wrong.");
            Check(b.Score == 4 && b.LastCombo == 1 && b.LastPoints == 4, "Vertical merge score wrong: " + b.Score);

            // Landing between two equal blocks merges all three: 2 * 2^2 = 8.
            cells = Empty(b); cells[Cell(b, 0, R - 1)] = 1; cells[Cell(b, 2, R - 1)] = 1;
            b.SetForTest(cells, 1, 4); b.Score = 0;
            Check(b.Drop(1) && b.Cells[Cell(b, 1, R - 1)] == 3 && b.Cells[Cell(b, 0, R - 1)] == 0 && b.Cells[Cell(b, 2, R - 1)] == 0, "Three-way merge wrong.");
            Check(b.Score == 8 && b.LastCombo == 1, "Three-way merge score wrong.");

            // Chain: 2 lands on 2 (-> 4) beside a 4 (-> 8): combo 2, points 4*1 + 8*2.
            cells = Empty(b); cells[Cell(b, 0, R - 1)] = 2; cells[Cell(b, 1, R - 1)] = 1;
            b.SetForTest(cells, 1, 4); b.Score = 0;
            Check(b.Drop(1), "Chain drop refused.");
            Check(b.Cells[Cell(b, 1, R - 1)] == 3 && b.Cells[Cell(b, 0, R - 1)] == 0 && b.Cells[Cell(b, 1, R - 2)] == 0, "Chain result wrong.");
            Check(b.LastCombo == 2 && b.Score == 4 + 16, "Combo score wrong: " + b.Score);
            int merges = 0, falls = 0;
            foreach (var s in b.LastSteps) { if (s.Kind == NumberDropRefStep.Merge) merges++; if (s.Kind == NumberDropRefStep.Fall) falls++; }
            Check(merges == 2 && falls >= 1, "Chain steps not recorded.");
            Invariants(b);

            // Full column: only a matching top block accepts the drop.
            cells = Empty(b);
            for (int r = 0; r < R; r++) cells[Cell(b, 2, r)] = r == 0 ? 1 : 3 + r; // top = 1, no equal neighbours
            b.SetForTest(cells, 1, 5); b.Score = 0;
            Check(b.LandingRow(2) < 0 && b.CanDrop(2), "Matching full column refused.");
            Check(b.Drop(2) && b.Cells[Cell(b, 2, 0)] == 2 && b.Score == 4, "Full-column merge wrong.");
            b.SetForTest(cells, 4, 5);
            Check(!b.CanDrop(2) && !b.Drop(2), "Non-matching full column accepted.");

            // Game over when no column accepts the block.
            cells = Empty(b);
            for (int i = 0; i < cells.Length; i++) cells[i] = 3 + ((i % C) + (i / C)) % 2; // checkerboard 8/16
            b.SetForTest(cells, 1, 1);
            Check(b.IsOver && b.Warning, "Full board not over.");
            b.SetForTest(cells, 3, 1);
            Check(!b.IsOver, "Matching top block should keep the game alive.");

            // Elimination: reaching 2^10 with minimum 2 removes all 2s (tier 0 gap 9).
            var e = new NumberDropRefBoard(9, 0); int RE = e.Rows;
            cells = Empty(e); cells[Cell(e, 0, RE - 1)] = 9; cells[Cell(e, 4, RE - 1)] = 1; cells[Cell(e, 4, RE - 2)] = 3; cells[Cell(e, 3, RE - 1)] = 1 + 1;
            e.SetForTest(cells, 9, 1);
            Check(e.Drop(0), "Elimination drop refused.");
            Check(e.Cells[Cell(e, 0, RE - 1)] == 10 && e.MinPower == 2 && e.LastEliminated && e.LastNewHigh, "No elimination after a new high.");
            Check(e.Cells[Cell(e, 4, RE - 1)] == 3 && e.Cells[Cell(e, 4, RE - 2)] == 0, "Eliminated column did not fall.");
            Check(e.CurrentPower >= 2 && e.NextPower >= 2, "Eliminated number still spawns.");
            Invariants(e);

            // Undo: three per game, restores everything.
            var u = new NumberDropRefBoard(21, 2);
            var before = (int[])u.Cells.Clone(); int cur = u.CurrentPower, nxt = u.NextPower;
            Check(u.Drop(0) && u.CanUndo && u.Undo(), "Undo refused.");
            Check(u.UndosLeft == 2 && u.CurrentPower == cur && u.NextPower == nxt && u.Score == 0, "Undo did not restore blocks.");
            for (int i = 0; i < before.Length; i++) Check(u.Cells[i] == before[i], "Undo did not restore cells.");
            Check(u.Drop(1) && u.Drop(2) && u.Drop(3) && u.Drop(4), "Drops refused.");
            Check(u.Undo() && u.Undo() && !u.Undo() && u.UndosLeft == 0 && !u.CanUndo, "Undo allowance wrong.");
            // Undo replays the same upcoming blocks (deterministic random state).
            var d1 = new NumberDropRefBoard(33, 1); d1.Drop(0); int afterNext = d1.NextPower; d1.Undo(); d1.Drop(0);
            Check(d1.NextPower == afterNext, "Undo changed the upcoming block.");

            // Saves.
            var save = u.Save();
            var copy = NumberDropRefBoard.FromSave(save);
            Check(copy.Score == u.Score && copy.CurrentPower == u.CurrentPower && copy.NextPower == u.NextPower && copy.UndosLeft == u.UndosLeft && copy.MinPower == u.MinPower, "Save lost state.");
            for (int i = 0; i < u.Cells.Length; i++) Check(copy.Cells[i] == u.Cells[i], "Save lost cells.");
            copy.Drop(0); u.Drop(0);
            Check(copy.NextPower == u.NextPower, "Save lost the random state.");
            var bad = u.Save(); bad.version = 1;
            Check(Rejects(() => NumberDropRefBoard.FromSave(bad)), "Old save version accepted.");
            bad = u.Save(); bad.rows = 9;
            Check(Rejects(() => NumberDropRefBoard.FromSave(bad)), "Wrong board size accepted.");
            bad = u.Save(); bad.cells = Empty(u); bad.cells[0] = 2;
            Check(Rejects(() => NumberDropRefBoard.FromSave(bad)), "Floating block accepted.");
            bad = u.Save(); bad.undos = 9;
            Check(Rejects(() => NumberDropRefBoard.FromSave(bad)), "Bad undo count accepted.");
            Check(Rejects(() => NumberDropRefBoard.FromSave(null)), "Null save accepted.");

            // Random play keeps every invariant.
            for (int seed = 1; seed <= 40; seed++)
            {
                var p = new NumberDropRefBoard(seed * 7919, seed % 5);
                var random = new Random(seed); int last = 0, guard = 0;
                while (!p.IsOver && guard++ < 400)
                {
                    int col = random.Next(C);
                    if (!p.CanDrop(col)) { Check(!p.Drop(col), "Blocked column accepted."); continue; }
                    Check(p.Drop(col), "Legal drop refused.");
                    Check(p.Score >= last, "Score went down."); last = p.Score;
                    Invariants(p);
                }
            }
            return Assertions;
        }
    }
}
'@
Add-Type -TypeDefinition ($source + "`n" + $checks)
$watch = [Diagnostics.Stopwatch]::StartNew()
$count = [PocketArcade.Tests.NumberDropRefChecks]::Run()
Write-Output ("PASS: {0} Number Merge reference model assertions in {1:N2} seconds. Independent rules only, not original-app parity." -f $count, $watch.Elapsed.TotalSeconds)
