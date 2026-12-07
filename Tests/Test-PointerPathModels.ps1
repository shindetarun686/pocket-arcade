$ErrorActionPreference = 'Stop'
# Compiles the model with Windows PowerShell's C# 5 compiler (same as the
# other model suites) and checks generation, solvability, blocking and saves.
$projectRoot = Split-Path $PSScriptRoot -Parent
$source = Get-Content -Raw -LiteralPath (Join-Path $projectRoot 'Assets\Scripts\PointerPathModels.cs')
$checks = @'
namespace PocketArcade.Tests
{
    using System;
    public static class PointerPathChecks
    {
        public static int Assertions;
        static void Check(bool value, string message) { Assertions++; if (!value) throw new Exception(message); }
        public static int Run()
        {
            int[][] sizes = { new[] { 15, 13 }, new[] { 25, 21 }, new[] { 25, 27 }, new[] { 25, 31 }, new[] { 25, 35 } };
            for (int s = 0; s < sizes.Length; s++)
            for (int seed = 0; seed < 25; seed++)
            {
                var board = new PointerPathBoard(seed * 7919 + s, sizes[s][0], sizes[s][1], 78);
                Check(board.Count > 3 && !board.IsSolved, "Board too small or solved.");
                int covered = 0;
                for (int id = 0; id < board.Count; id++)
                {
                    var path = board.Path(id); covered += path.Length;
                    Check(path.Length >= 2, "Pointer shorter than two cells.");
                    for (int i = 1; i < path.Length; i++)
                    {
                        int dx = Math.Abs(path[i] % board.Columns - path[i - 1] % board.Columns), dy = Math.Abs(path[i] / board.Columns - path[i - 1] / board.Columns);
                        Check(dx + dy == 1, "Path is not orthogonally connected.");
                    }
                    foreach (int cell in path) Check(board.PointerAt(cell) == id, "Cell ownership wrong.");
                }
                Check(covered >= board.Columns * board.Rows * 55 / 100, "Board coverage too low: " + covered);
                // Witness solves; every step is legal.
                var copy = new PointerPathBoard(board.Seed, board.Columns, board.Rows, board.Coverage);
                foreach (int id in copy.InitialSolution()) Check(copy.Remove(id), "Witness move illegal.");
                Check(copy.IsSolved, "Witness did not solve.");
                // Hints always solve.
                var hinted = new PointerPathBoard(board.Seed, board.Columns, board.Rows, board.Coverage);
                int guard = 0;
                while (!hinted.IsSolved && guard++ < 5000) { int h = hinted.Hint(); Check(h >= 0 && hinted.Remove(h), "Hint failed."); }
                Check(hinted.IsSolved, "Hints did not solve.");
                // Blocked pointers cannot leave, report a blocker, and get marked.
                var play = new PointerPathBoard(board.Seed, board.Columns, board.Rows, board.Coverage);
                for (int id = 0; id < play.Count; id++)
                {
                    int distance = play.BlockDistance(id);
                    Check((distance < 0) == play.CanRemove(id), "CanRemove disagrees with BlockDistance.");
                    if (distance >= 0)
                    {
                        int blocker = play.Blocker(id);
                        Check(blocker >= 0 && blocker != id && !play.IsRemoved(blocker), "Blocker missing.");
                        Check(!play.Remove(id), "Blocked pointer left.");
                        Check(play.Mark(id) && play.IsMarked(id), "Blocked pointer not marked.");
                    }
                    else Check(play.ExitDistance(id) >= 1, "Exit distance wrong.");
                }
                // Save round trip mid-game.
                var mid = new PointerPathBoard(board.Seed, board.Columns, board.Rows, board.Coverage);
                var order = mid.InitialSolution();
                for (int i = 0; i < order.Length / 2; i++) mid.Remove(order[i]);
                for (int id = 0; id < mid.Count; id++) if (!mid.IsRemoved(id) && !mid.CanRemove(id)) { mid.Mark(id); break; }
                var restored = PointerPathBoard.FromSave(mid.Save());
                Check(restored.Remaining == mid.Remaining, "Save lost removals.");
                for (int id = 0; id < mid.Count; id++) Check(restored.IsMarked(id) == mid.IsMarked(id) && restored.IsRemoved(id) == mid.IsRemoved(id), "Save lost marks.");
                bool rejected = false; var bad = mid.Save(); bad.removed = new[] { order[order.Length - 1], order[0] };
                if (order.Length > 1 && !new PointerPathBoard(board.Seed, board.Columns, board.Rows, board.Coverage).CanRemove(order[order.Length - 1]))
                { try { PointerPathBoard.FromSave(bad); } catch (ArgumentException) { rejected = true; } Check(rejected, "Illegal transcript accepted."); }
                // Determinism.
                var again = new PointerPathBoard(board.Seed, board.Columns, board.Rows, board.Coverage);
                Check(again.Count == board.Count, "Generation is not deterministic.");
            }
            return Assertions;
        }
    }
}
'@
Add-Type -TypeDefinition ($source + "`n" + $checks)
$watch = [Diagnostics.Stopwatch]::StartNew()
$count = [PocketArcade.Tests.PointerPathChecks]::Run()
Write-Output ("PASS: {0} pointer-path model assertions in {1:N2} seconds. Independent rules only, not original-app parity." -f $count, $watch.Elapsed.TotalSeconds)
