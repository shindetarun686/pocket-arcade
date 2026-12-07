$ErrorActionPreference = 'Stop'
# Compiles the recorded-style Escape (Traffic) model with Windows PowerShell's
# C# 5 compiler and checks the recorded Medium levels, generation per tier
# (solvable, deterministic, size, difficulty, speed), slides, exit, undo,
# restart, hints and saves.
$projectRoot = Split-Path $PSScriptRoot -Parent
$source = Get-Content -Raw -LiteralPath (Join-Path $projectRoot 'Assets\Scripts\EscapeRefModels.cs')
$checks = @'
namespace PocketArcade.Tests
{
    using System;
    using System.Collections.Generic;
    public static class EscapeRefChecks
    {
        public static int Assertions;
        public static string Report = "";
        static void Check(bool value, string message) { Assertions++; if (!value) throw new Exception(message); }
        static bool Rejects(EscapeRefSave save)
        {
            try { EscapeRefBoard.FromSave(save); return false; } catch (ArgumentException) { return true; }
        }
        static int SolveWithHints(EscapeRefBoard board)
        {
            int guard = 0;
            while (!board.IsSolved && guard++ < 200)
            {
                var hint = board.Hint(200000);
                Check(hint != null, "No hint on an unsolved board.");
                Check(board.Move(hint[0], hint[1]), "Hint move was illegal.");
            }
            return guard;
        }
        public static int Run()
        {
            // Recorded Medium level 4: 5 x 6, red truck row 2, 9 drags + exit.
            var l4 = EscapeRefBoard.Create(1, 4, 1);
            Check(l4.Width == 5 && l4.Height == 6 && l4.Count == 5 && l4.ExitRow == 2, "Recorded level 4 layout wrong.");
            Check(l4.Vehicle(2).Length == 3 && !l4.Vehicle(2).Horizontal && l4.Vehicle(2).Kind == EscapeRefBoard.KindLong, "Recorded beige truck wrong.");
            Check(!l4.CanUndo, "Undo active before the first move.");
            int l4Length = l4.SolutionLength(200000);
            Check(l4Length > 0 && l4Length <= 10, "Recorded level 4 not solvable within the recorded 10 moves (" + l4Length + ").");
            // The recorded sequence: car A up 1, truck up 2, car B up 1, car C left 3, car B down 1, truck down 1, truck down 2... then exit.
            Check(l4.Move(1, -1) && l4.CanUndo, "Recorded move 1 failed.");
            Check(l4.Move(2, -2), "Recorded move 2 failed.");
            Check(!l4.Move(4, 1), "Blocked slide accepted.");
            Check(l4.Reach(0, -1) == 0 && l4.Reach(0, 1) == 2, "Target reach wrong.");
            Check(l4.Undo() && l4.Vehicle(2).Y == 2 && l4.Moves == 1, "Undo failed.");
            l4.Restart();
            Check(l4.AtStart && l4.Moves == 0 && !l4.CanUndo, "Restart failed.");
            var l5 = EscapeRefBoard.Create(1, 5, 1);
            Check(l5.Width == 5 && l5.Height == 5 && l5.Count == 6 && l5.Vehicle(5).Kind == EscapeRefBoard.KindBush, "Recorded level 5 layout wrong.");
            Check(l5.Reach(5, 1) == 0 && l5.Reach(5, -1) == 0, "Bush moved.");
            Check(SolveWithHints(l5) > 0 && l5.IsSolved, "Level 5 not solved by hints.");
            Check(l5.Vehicle(0).X + l5.Vehicle(0).Length == 5 && !l5.CanUndo && !l5.Move(1, 1), "Solved board still playable.");

            // Generated levels.
            var watch = new System.Diagnostics.Stopwatch();
            for (int tier = 0; tier <= 4; tier++)
            {
                int min = 999, max = 0; long slowest = 0;
                for (int level = 1; level <= 12; level++)
                {
                    int seed = level * 9973 + 14 * 131 + 7 + tier * 101;
                    watch.Restart();
                    var board = EscapeRefBoard.Create(tier, level, seed);
                    watch.Stop();
                    slowest = Math.Max(slowest, watch.ElapsedMilliseconds);
                    Check(board.Height == EscapeRefBoard.HeightFor(tier, level), "Height rule broken.");
                    Check(board.Vehicle(0).Kind == EscapeRefBoard.KindTarget && board.Vehicle(0).Horizontal, "Target missing.");
                    for (int i = 1; i < board.Count; i++)
                        Check(!(board.Vehicle(i).Horizontal && board.Vehicle(i).Y == board.ExitRow && board.Vehicle(i).Kind != EscapeRefBoard.KindBush), "Horizontal vehicle on the exit row.");
                    int length = board.SolutionLength(200000);
                    Check(length >= 2, "Generated level too easy or unsolvable: tier " + tier + " level " + level + " = " + length);
                    min = Math.Min(min, length); max = Math.Max(max, length);
                    var again = EscapeRefBoard.Create(tier, level, seed);
                    for (int i = 0; i < board.Count; i++)
                        Check(again.Vehicle(i).X == board.Vehicle(i).X && again.Vehicle(i).Y == board.Vehicle(i).Y && again.Vehicle(i).Length == board.Vehicle(i).Length, "Generation not deterministic.");
                    // Save round trip mid-level, then solve with hints.
                    var hint = board.Hint(200000);
                    board.Move(hint[0], hint[1]); board.Hints = 0;
                    var restored = EscapeRefBoard.FromSave(board.Save());
                    Check(restored.Moves == 1 && restored.Hints == 0 && restored.Vehicle(hint[0]).X == board.Vehicle(hint[0]).X && restored.Vehicle(hint[0]).Y == board.Vehicle(hint[0]).Y, "Save lost state.");
                    restored.Restart();
                    Check(restored.AtStart, "Restored start lost.");
                    SolveWithHints(board);
                    Check(board.IsSolved, "Hints did not solve.");
                    var done = EscapeRefBoard.FromSave(board.Save());
                    Check(done.IsSolved, "Escaped flag lost.");
                }
                Report += " tier" + tier + "=" + min + "-" + max + "moves/" + slowest + "ms";
                Check(slowest < 1500, "Generation too slow on tier " + tier + ": " + slowest + " ms");
            }

            // Bad saves.
            var bad = EscapeRefBoard.Create(1, 4, 1).Save(); bad.version = 1; Check(Rejects(bad), "Old version accepted.");
            bad = EscapeRefBoard.Create(1, 4, 1).Save(); bad.vehicles[6] = 0; bad.vehicles[7] = 2; Check(Rejects(bad), "Overlap accepted.");
            bad = EscapeRefBoard.Create(1, 4, 1).Save(); bad.start = new int[2]; Check(Rejects(bad), "Short start accepted.");
            Check(Rejects(null), "Null save accepted.");
            return Assertions;
        }
    }
}
'@
Add-Type -TypeDefinition ($source + "`n" + $checks)
$watch = [Diagnostics.Stopwatch]::StartNew()
$count = [PocketArcade.Tests.EscapeRefChecks]::Run()
Write-Output ("PASS: {0} recorded-style Escape model assertions in {1:N2} seconds.{2} Independent rules only, not original-app parity." -f $count, $watch.Elapsed.TotalSeconds, [PocketArcade.Tests.EscapeRefChecks]::Report)
