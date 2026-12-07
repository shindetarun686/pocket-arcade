$ErrorActionPreference = 'Stop'
# Compiles the recording-based Color Connect model (with the shared RefRandom /
# RefGridPaths helpers from BlockFillRefModels.cs) using Windows PowerShell's
# C# 5 compiler and checks generation, drawing, pull-back, cutting, hints and saves.
$projectRoot = Split-Path $PSScriptRoot -Parent
$helpers = Get-Content -Raw -LiteralPath (Join-Path $projectRoot 'Assets\Scripts\BlockFillRefModels.cs')
$source = (Get-Content -Raw -LiteralPath (Join-Path $projectRoot 'Assets\Scripts\ColorConnectRefModels.cs')) -replace '(?m)^using [^;]+;\s*$', ''
$checks = @'
namespace PocketArcade.Tests
{
    using System;
    using System.Collections.Generic;
    public static class ColorConnectRefChecks
    {
        public static int Assertions;
        static void Check(bool value, string message) { Assertions++; if (!value) throw new Exception(message); }
        static bool Rejects(Action action) { try { action(); return false; } catch (ArgumentException) { return true; } }
        static bool Adjacent(ColorConnectRefBoard b, int x, int y) { return Math.Abs(x % b.Size - y % b.Size) + Math.Abs(x / b.Size - y / b.Size) == 1; }

        static void DrawWitness(ColorConnectRefBoard board, int color)
        {
            int[] s = board.Solution(color);
            Check(board.Press(s[0]) == color, "Press on a dot did not pick its colour.");
            for (int i = 1; i < s.Length; i++) Check(board.StepTo(color, s[i]) == (i == s.Length - 1 ? 2 : 1), "Witness step refused.");
        }

        public static int Run()
        {
            var medium = ColorConnectRefBoard.Create(5000, 1, 1);
            Check(medium.Size == 6 && medium.Pairs == 6, "Medium is not 6 x 6 with six pairs.");
            int touchingBoards = 0, boards = 0;
            for (int tier = 0; tier < ColorConnectRefBoard.TierSize.Length; tier++)
            for (int level = 1; level <= 30; level++)
            {
                int seed = level * 9973 + 7 * 131 + 7 + tier * 101;
                var board = ColorConnectRefBoard.Create(seed, tier, level);
                boards++;
                Check(board.Size == ColorConnectRefBoard.TierSize[tier] && board.Pairs == ColorConnectRefBoard.TierPairs[tier], "Tier size wrong.");
                Check(!board.IsSolved && !board.AnyPath && board.ConnectedCount == 0, "New board not fresh.");
                var cover = new int[board.Cells];
                int dots = 0;
                bool touching = false;
                for (int c = 0; c < board.Pairs; c++)
                {
                    int[] s = board.Solution(c);
                    Check(s.Length >= ColorConnectRefBoard.MinPathLength, "Witness too short.");
                    Check(board.EndpointColor(s[0]) == c && board.EndpointColor(s[s.Length - 1]) == c && board.EndA(c) == s[0] && board.EndB(c) == s[s.Length - 1], "Dots are not the witness ends.");
                    for (int i = 0; i < s.Length; i++) { cover[s[i]]++; if (i > 0) Check(Adjacent(board, s[i - 1], s[i]), "Witness not orthogonal."); }
                    if (Adjacent(board, s[0], s[s.Length - 1])) touching = true;
                }
                for (int i = 0; i < board.Cells; i++) { Check(cover[i] == 1, "Witness does not cover the board once."); if (board.EndpointColor(i) >= 0) dots++; }
                Check(dots == board.Pairs * 2, "Dot count wrong.");
                if (touching) touchingBoards++;
                var solve = ColorConnectRefBoard.Create(seed, tier, level);
                for (int c = 0; c < solve.Pairs; c++) DrawWitness(solve, c);
                Check(solve.IsSolved && solve.FilledCount == solve.Cells && solve.Hint() < 0, "Witness did not solve.");
                var restored = ColorConnectRefBoard.FromSave(solve.Save());
                Check(restored.IsSolved, "Save lost paths.");
                var again = ColorConnectRefBoard.Create(seed, tier, level);
                for (int i = 0; i < board.Cells; i++) Check(again.EndpointColor(i) == board.EndpointColor(i), "Generation not deterministic.");
                // Hints solve from a messy state (first colour drawn wrongly from its far end).
                var hinted = ColorConnectRefBoard.Create(seed, tier, level);
                hinted.Press(hinted.EndB(0));
                for (int step = 0; step < 5; step++)
                    for (int cell = 0; cell < hinted.Cells; cell++) if (hinted.CanStep(0, cell) && hinted.EndpointColor(cell) < 0) { hinted.StepTo(0, cell); break; }
                int guard = 0;
                while (!hinted.IsSolved && guard++ < 50)
                {
                    int color = hinted.Hint();
                    Check(color >= 0, "Hint missing on an unsolved board.");
                    hinted.ApplyHint(color);
                    Check(hinted.IsConnected(color), "Hint did not connect its colour.");
                }
                Check(hinted.IsSolved, "Hints did not solve.");
            }
            Check(touchingBoards * 4 < boards, "Too many boards with a trivial touching pair: " + touchingBoards + "/" + boards);

            // Drawing rules.
            var b = ColorConnectRefBoard.Create(6060, 1, 2);
            int[] s0 = b.Solution(0);
            Check(b.Press(s0[0]) == 0 && b.StepTo(0, s0[1]) == 1 && b.StepTo(0, s0[2]) == 1, "Drawing refused.");
            Check(b.Owner(s0[2]) == 0 && b.PathLength(0) == 3 && b.Tip(0) == s0[2], "Drawn cell not owned.");
            Check(b.StepTo(0, s0[1]) == -1 && b.PathLength(0) == 2 && b.Owner(s0[2]) == -1, "Pull-back did not retract.");
            int far = -1;
            for (int i = 0; i < b.Cells; i++) if (b.Owner(i) < 0 && !Adjacent(b, b.Tip(0), i)) { far = i; break; }
            Check(b.StepTo(0, far) == 0, "Non-adjacent step accepted.");
            // Another colour's dot is never entered.
            for (int i = 0; i < b.Cells; i++)
                if (b.EndpointColor(i) > 0 && Adjacent(b, b.Tip(0), i)) Check(b.StepTo(0, i) == 0, "Entered another colour's dot.");
            // A connected path does not extend; a dot press restarts it.
            b.ClearAll(); DrawWitness(b, 0);
            Check(b.IsConnected(0) && b.ConnectedCount == 1, "Witness not connected.");
            for (int i = 0; i < b.Cells; i++) if (Adjacent(b, b.Tip(0), i) && b.Owner(i) < 0) Check(b.StepTo(0, i) == 0, "Connected path extended.");
            Check(b.Press(b.EndB(0)) == 0 && b.PathLength(0) == 1 && !b.IsConnected(0), "Dot press did not restart the path.");
            // Pressing a path cell cuts after it.
            b.ClearAll(); DrawWitness(b, 0);
            Check(b.Press(s0[1]) == 0 && b.PathLength(0) == 2 && !b.IsConnected(0), "Middle press did not cut.");
            // Entering another path cuts it there.
            int cutColor = -1, cutCell = -1;
            var cut = ColorConnectRefBoard.Create(6061, 2, 3);
            for (int c = 0; c < cut.Pairs && cutColor < 0; c++) DrawWitness(cut, c);
            for (int c = 0; c < cut.Pairs && cutColor < 0; c++)
            {
                int dot = cut.EndA(c);
                for (int i = 0; i < cut.Cells; i++)
                    if (Adjacent(cut, dot, i) && cut.EndpointColor(i) < 0 && cut.Owner(i) >= 0 && cut.Owner(i) != c) { cutColor = c; cutCell = i; break; }
            }
            Check(cutColor >= 0, "No cut case found.");
            int victim = cut.Owner(cutCell), victimIndex = new List<int>(cut.Path(victim)).IndexOf(cutCell);
            Check(cut.Press(cut.EndA(cutColor)) == cutColor && cut.StepTo(cutColor, cutCell) == 1, "Step into another path refused.");
            Check(cut.Owner(cutCell) == cutColor && cut.PathLength(victim) == victimIndex && !cut.IsConnected(victim), "Other path was not cut.");
            cut.ClearAll();
            Check(!cut.AnyPath && cut.FilledCount == 0, "Clear left paths.");

            // Saves.
            var p = ColorConnectRefBoard.Create(4321, 3, 7);
            int[] p0 = p.Solution(0);
            p.Press(p0[p0.Length - 1]); p.StepTo(0, p0[p0.Length - 2]);
            var copy = ColorConnectRefBoard.FromSave(p.Save());
            Check(copy.PathLength(0) == 2 && copy.Tip(0) == p0[p0.Length - 2] && copy.Tier == 3 && copy.Level == 7, "Save round trip failed.");
            var bad = p.Save(); bad.version = 1;
            Check(Rejects(() => ColorConnectRefBoard.FromSave(bad)), "Old version accepted.");
            bad = p.Save(); bad.pathData[1] = p0[1];
            Check(Rejects(() => ColorConnectRefBoard.FromSave(bad)), "Path not on its dot accepted.");
            bad = p.Save(); bad.pathData[2] = bad.pathData[1];
            Check(Rejects(() => ColorConnectRefBoard.FromSave(bad)), "Illegal path accepted.");
            bad = p.Save(); bad.pathData = new[] { 1 };
            Check(Rejects(() => ColorConnectRefBoard.FromSave(bad)), "Truncated save accepted.");
            Check(Rejects(() => ColorConnectRefBoard.Create(1, 5, 1)) && Rejects(() => ColorConnectRefBoard.Create(1, 0, 0)), "Bad tier or level accepted.");
            return Assertions;
        }
    }
}
'@
Add-Type -TypeDefinition ($helpers + "`n" + $source + "`n" + $checks)
$watch = [Diagnostics.Stopwatch]::StartNew()
$count = [PocketArcade.Tests.ColorConnectRefChecks]::Run()
Write-Output ("PASS: {0} recording-based Color Connect model assertions in {1:N2} seconds. Independent generator, not original-app parity." -f $count, $watch.Elapsed.TotalSeconds)
