$ErrorActionPreference = 'Stop'
# Compiles the NUMBER CONNECT (83_2248) reference model with Windows
# PowerShell's C# 5 compiler and checks sizes, eight-direction chains,
# same-or-double rules, backtracking, merge value, gravity/refill,
# elimination, game over, undo and saves.
$projectRoot = Split-Path $PSScriptRoot -Parent
$source = Get-Content -Raw -LiteralPath (Join-Path $projectRoot 'Assets\Scripts\NumberConnectRefModels.cs')
$checks = @'
namespace PocketArcade.Tests
{
    using System;
    using System.Collections.Generic;
    public static class NumberConnectRefChecks
    {
        public static int Assertions;
        static void Check(bool value, string message) { Assertions++; if (!value) throw new Exception(message); }
        static bool Rejects(Action action) { try { action(); return false; } catch (ArgumentException) { return true; } }
        const int C = NumberConnectRefBoard.Columns;

        // Board where no two neighbours (8 directions) match: rows of 3,4,5,6,7 shifted.
        static int[] NoPairs(NumberConnectRefBoard b)
        {
            var cells = new int[b.Cells.Length];
            for (int i = 0; i < cells.Length; i++) cells[i] = 3 + (i % C + 2 * (i / C)) % 5;
            return cells;
        }

        public static int Run()
        {
            int[] rows = { 8, 7, 6, 5, 5 };
            for (int t = 0; t < 5; t++)
            {
                var fresh = new NumberConnectRefBoard(100 + t, t);
                Check(fresh.Rows == rows[t] && fresh.Cells.Length == C * rows[t], "Wrong size for tier " + t);
                Check(fresh.HasMoves && fresh.UndosLeft == 3 && !fresh.CanUndo && fresh.Score == 0, "Fresh board state wrong.");
                foreach (int p in fresh.Cells) Check(p >= 1 && p <= 6, "Spawn out of range.");
            }
            Check(Rejects(() => new NumberConnectRefBoard(1, 5)), "Bad tier accepted.");

            // Merge value: sum rounded up to a power of two.
            Check(NumberConnectRefBoard.ChainPower(new[] { 1, 1 }) == 2, "2+2 should be 4.");
            Check(NumberConnectRefBoard.ChainPower(new[] { 1, 1, 2 }) == 3, "2+2+4 should be 8.");
            Check(NumberConnectRefBoard.ChainPower(new[] { 1, 1, 1 }) == 3, "2+2+2 should round to 8.");
            Check(NumberConnectRefBoard.ChainPower(new[] { 1, 1, 2, 3, 3 }) == 5, "2-2-4-8-8 should be 32.");

            var b = new NumberConnectRefBoard(7, 1); // 7 x 5
            var cells = NoPairs(b);
            b.SetForTest(cells);
            Check(!b.HasMoves, "Pair-free board reports moves.");
            // Chain 2-2-4-8-8 along a diagonal and row: cells 0,6,12,13,8 (row 0 col 0; row1 col1; row2 col2; row2 col3; row1 col3).
            cells[0] = 1; cells[6] = 1; cells[12] = 2; cells[13] = 3; cells[8] = 3;
            b.SetForTest(cells);
            Check(b.HasMoves, "Diagonal pair not detected.");
            Check(b.Begin(0) && !b.Extend(1) && b.Extend(6), "Diagonal pair refused.");
            Check(b.PreviewPower == 2, "Preview of 2+2 wrong.");
            Check(!b.Extend(0) || b.Path.Count == 1, "Backtrack failed.");
            Check(b.Path.Count == 1 && b.Extend(6), "Backtrack did not shorten the chain.");
            Check(b.Extend(12) && b.Extend(13) && b.Extend(8), "Same-or-double chain refused.");
            Check(!b.Extend(14) && !b.Extend(6), "Illegal extension accepted.");
            Check(b.PreviewPower == 5, "Preview of 2-2-4-8-8 wrong.");
            var res = b.Commit();
            Check(res != null && res.ResultPower == 5 && res.Points == 32 && b.Score == 32 && res.Path.Length == 5, "Commit result wrong.");
            Check(b.Path.Count == 0 && b.Merges == 1, "Chain not cleared.");
            foreach (int p in b.Cells) Check(p >= 1, "Hole left after refill.");
            Check(res.Spawned.Length == 4, "Refill count wrong: " + res.Spawned.Length);
            // Column 3: rows 1 and 2 emptied (8 at row 1 kept as result). Result 32 stays at row 1 col 3 then falls by one.
            Check(b.Cells[2 * C + 3] == 5, "Merged block did not fall into place.");
            Check(res.FallFrom.Length == res.FallTo.Length, "Fall arrays mismatched.");

            // Rules: start needs a matching pair; third may be double but not half/triple.
            cells = NoPairs(b); cells[0] = 2; cells[1] = 2; cells[2] = 1; cells[5] = 4; cells[6] = 3;
            b.SetForTest(cells);
            Check(b.Begin(0) && !b.Extend(5) && b.Extend(1) && !b.Extend(2), "Half value accepted.");
            Check(b.Extend(6), "Double value refused.");
            b.Cancel();
            Check(b.Path.Count == 0 && b.Commit() == null, "Single-block commit accepted.");
            Check(b.Begin(0) && b.Commit() == null && b.Score == 32, "One-block chain merged.");

            // Elimination: reaching 2^11 from minimum 2 removes all 2s (tier 1 gap 10).
            var e = new NumberConnectRefBoard(17, 1);
            cells = NoPairs(e); cells[0] = 10; cells[1] = 10; cells[34] = 1; cells[29] = 1 + 0; // 2s at the bottom-right
            cells[33] = 4;
            e.SetForTest(cells);
            Check(e.Begin(0) && e.Extend(1), "2^10 pair refused.");
            var er = e.Commit();
            Check(er.ResultPower == 11 && er.Reached2048 && e.Reached2048 && er.NewHigh, "2048 not reported.");
            Check(e.MinPower == 2 && er.Eliminated.Length == 2, "Elimination wrong: " + er.Eliminated.Length);
            foreach (int p in e.Cells) Check(p >= 2, "Eliminated number still on board.");

            // Undo: three per game, restores everything.
            var u = new NumberConnectRefBoard(23, 2);
            int guard = 0;
            while (u.Merges < 4 && guard++ < 100)
            {
                bool done = false;
                for (int i = 0; i < u.Cells.Length && !done; i++)
                    for (int j = 0; j < u.Cells.Length && !done; j++)
                        if (u.Cells[i] == u.Cells[j] && u.Adjacent(i, j))
                        {
                            var before = (int[])u.Cells.Clone(); int score = u.Score;
                            Check(u.Begin(i) && u.Extend(j) && u.Commit() != null, "Valid pair refused.");
                            if (u.Merges == 1)
                            {
                                Check(u.Undo() && u.Score == score && u.UndosLeft == 2, "Undo did not restore the score.");
                                for (int k = 0; k < before.Length; k++) Check(u.Cells[k] == before[k], "Undo did not restore cells.");
                                Check(u.Begin(i) && u.Extend(j) && u.Commit() != null, "Replay refused.");
                            }
                            done = true;
                        }
                if (!done) break;
            }
            Check(u.Undo() && u.Undo() && !u.Undo() && u.UndosLeft == 0, "Undo allowance wrong.");

            // Saves.
            var copy = NumberConnectRefBoard.FromSave(u.Save());
            Check(copy.Score == u.Score && copy.MinPower == u.MinPower && copy.UndosLeft == u.UndosLeft && copy.Merges == u.Merges, "Save lost state.");
            for (int k = 0; k < u.Cells.Length; k++) Check(copy.Cells[k] == u.Cells[k], "Save lost cells.");
            var bad = u.Save(); bad.version = 1;
            Check(Rejects(() => NumberConnectRefBoard.FromSave(bad)), "Old save version accepted.");
            bad = u.Save(); bad.rows = 8;
            Check(Rejects(() => NumberConnectRefBoard.FromSave(bad)), "Wrong size accepted.");
            bad = u.Save(); bad.cells[3] = 0;
            Check(Rejects(() => NumberConnectRefBoard.FromSave(bad)), "Empty cell accepted.");
            Check(Rejects(() => NumberConnectRefBoard.FromSave(null)), "Null save accepted.");

            // Random greedy play keeps the board full and the score rising.
            for (int seed = 1; seed <= 30; seed++)
            {
                var p = new NumberConnectRefBoard(seed * 104729, seed % 5);
                var random = new Random(seed); int last = 0, steps = 0;
                while (p.HasMoves && steps++ < 300)
                {
                    int start = random.Next(p.Cells.Length), tries = 0;
                    while (tries++ < p.Cells.Length)
                    {
                        if (p.Begin(start)) { for (int n = 0; n < p.Cells.Length; n++) if (p.CanExtendTo(n)) { p.Extend(n); break; } }
                        if (p.Path.Count >= 2) break;
                        start = (start + 1) % p.Cells.Length;
                    }
                    // Grow the chain greedily.
                    bool grew = true;
                    while (grew) { grew = false; for (int n = 0; n < p.Cells.Length; n++) if (p.CanExtendTo(n)) { p.Extend(n); grew = true; break; } }
                    var r = p.Commit();
                    Check(r != null, "Board with moves produced no chain.");
                    Check(p.Score > last, "Score did not rise."); last = p.Score;
                    foreach (int v in p.Cells) Check(v >= p.MinPower && v <= 30, "Bad cell after commit.");
                }
            }
            return Assertions;
        }
    }
}
'@
Add-Type -TypeDefinition ($source + "`n" + $checks)
$watch = [Diagnostics.Stopwatch]::StartNew()
$count = [PocketArcade.Tests.NumberConnectRefChecks]::Run()
Write-Output ("PASS: {0} NUMBER CONNECT reference model assertions in {1:N2} seconds. Independent rules only, not original-app parity." -f $count, $watch.Elapsed.TotalSeconds)
