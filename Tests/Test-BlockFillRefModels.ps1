$ErrorActionPreference = 'Stop'
# Compiles the recording-based Block Fill / Multi-Color Fill model with Windows
# PowerShell's C# 5 compiler and checks generation (solvable by construction),
# the recorded Medium sizes, drawing, pull-back, start-tile clearing, no
# crossing, hints and saves.
$projectRoot = Split-Path $PSScriptRoot -Parent
$source = Get-Content -Raw -LiteralPath (Join-Path $projectRoot 'Assets\Scripts\BlockFillRefModels.cs')
$checks = @'
namespace PocketArcade.Tests
{
    using System;
    using System.Collections.Generic;
    public static class FillRefChecks
    {
        public static int Assertions;
        static void Check(bool value, string message) { Assertions++; if (!value) throw new Exception(message); }
        static bool Rejects(Action action) { try { action(); return false; } catch (ArgumentException) { return true; } }
        static bool Adjacent(FillRefBoard b, int x, int y) { return Math.Abs(x % b.Columns - y % b.Columns) + Math.Abs(x / b.Columns - y / b.Columns) == 1; }

        static void DrawWitness(FillRefBoard board, int line)
        {
            int[] s = board.Solution(line);
            Check(board.Press(s[0]) == line, "Press on start did not pick its line.");
            for (int i = 1; i < s.Length; i++) Check(board.StepTo(line, s[i]) == 1, "Witness step refused.");
        }

        public static int Run()
        {
            // Recorded Medium sizes.
            var b3 = FillRefBoard.Create(1001, 1, 3, false);
            Check(b3.TileCount == 12 && b3.Lines == 1 && b3.Columns <= 4 && b3.Rows <= 5, "Block Fill Medium level 3 is not 12 tiles in 4 x 5.");
            var b4 = FillRefBoard.Create(1002, 1, 4, false);
            Check(b4.TileCount == 22 && b4.Columns <= 5 && b4.Rows <= 7, "Block Fill Medium level 4 is not 22 tiles in 5 x 7.");
            var m3 = FillRefBoard.Create(1003, 1, 3, true);
            Check(m3.TileCount == 19 && m3.Lines == 2 && m3.Columns <= 5 && m3.Rows <= 6, "Multi Fill Medium level 3 is not 19 tiles, two lines.");
            var m4 = FillRefBoard.Create(1004, 1, 4, true);
            Check(m4.TileCount == 24 && m4.Lines == 3 && m4.Columns <= 6 && m4.Rows <= 6, "Multi Fill Medium level 4 is not 24 tiles, three lines.");

            int boards = 0;
            foreach (bool multi in new[] { false, true })
            for (int tier = 0; tier < FillRefBoard.Tiers; tier++)
            for (int level = 1; level <= 30; level++)
            {
                int seed = level * 9973 + 8 * 131 + 7 + tier * 101;
                var board = FillRefBoard.Create(seed, tier, level, multi);
                boards++;
                int cols, rows, tiles, lines;
                FillRefBoard.Plan(multi, tier, level, out cols, out rows, out tiles, out lines);
                Check(board.Columns <= cols && board.Rows <= rows && board.Columns >= 2 && board.Rows >= 2, "Board box wrong.");
                Check(board.TileCount == tiles && board.Lines == lines, "Tile or line count wrong.");
                Check(!board.IsSolved && !board.AnyLineDrawn && board.FilledCount == lines, "New board not fresh.");
                // Witness lines cover every tile exactly once, orthogonally connected.
                var cover = new int[board.Cells];
                for (int l = 0; l < board.Lines; l++)
                {
                    int[] s = board.Solution(l);
                    Check(s.Length >= FillRefBoard.MinLineLength && board.StartLine(s[0]) == l && board.Start(l) == s[0], "Line start wrong.");
                    for (int i = 0; i < s.Length; i++)
                    {
                        Check(board.IsTile(s[i]), "Witness leaves the board.");
                        cover[s[i]]++;
                        if (i > 0) Check(Adjacent(board, s[i - 1], s[i]), "Witness not orthogonal.");
                    }
                }
                int tileCells = 0;
                for (int c = 0; c < board.Cells; c++) { if (board.IsTile(c)) { tileCells++; Check(cover[c] == 1, "Tile not covered exactly once."); } else Check(cover[c] == 0, "Hole covered."); }
                Check(tileCells == tiles, "Tile map count wrong.");
                // Every row and column of the box holds a tile (box is tight).
                for (int x = 0; x < board.Columns; x++) { bool any = false; for (int y = 0; y < board.Rows; y++) any |= board.IsTile(y * board.Columns + x); Check(any, "Empty column."); }
                for (int y = 0; y < board.Rows; y++) { bool any = false; for (int x = 0; x < board.Columns; x++) any |= board.IsTile(y * board.Columns + x); Check(any, "Empty row."); }
                // Witness solves.
                var solve = FillRefBoard.Create(seed, tier, level, multi);
                for (int l = 0; l < solve.Lines; l++) DrawWitness(solve, l);
                Check(solve.IsSolved && solve.AnyLineDrawn, "Witness did not solve.");
                int line, keep;
                Check(!solve.Hint(out line, out keep), "Hint offered on a solved board.");
                // Determinism and save round trip.
                var again = FillRefBoard.Create(seed, tier, level, multi);
                for (int l = 0; l < board.Lines; l++)
                {
                    int[] a = board.Solution(l), b = again.Solution(l);
                    Check(a.Length == b.Length, "Generation not deterministic.");
                    for (int i = 0; i < a.Length; i++) Check(a[i] == b[i], "Generation not deterministic.");
                }
                var restored = FillRefBoard.FromSave(solve.Save());
                Check(restored.IsSolved && restored.FilledCount == solve.FilledCount, "Save lost lines.");
                // Hints finish a messy board: draw the first line wrongly then follow hints.
                var hinted = FillRefBoard.Create(seed, tier, level, multi);
                int[] first = hinted.Solution(0);
                hinted.Press(first[0]);
                for (int guardStep = 0; guardStep < 6; guardStep++)
                {
                    bool moved = false;
                    for (int c = 0; c < hinted.Cells && !moved; c++) if (hinted.CanAppend(0, c) && c != first[Math.Min(hinted.PathLength(0), first.Length - 1)]) { hinted.StepTo(0, c); moved = true; }
                    if (!moved) break;
                }
                int guard = 0;
                while (!hinted.IsSolved && guard++ < 400)
                {
                    Check(hinted.Hint(out line, out keep), "Hint missing on an unsolved board.");
                    int[] stretch = hinted.ApplyHint(line, keep, 3);
                    Check(stretch.Length >= 2 && stretch[0] == hinted.Tip(line), "Hint stretch does not start at the line tip.");
                    for (int i = 1; i < stretch.Length; i++) Check(hinted.StepTo(line, stretch[i]) == 1, "Hinted step refused.");
                }
                Check(hinted.IsSolved, "Hints did not solve.");
            }
            Check(boards == 2 * FillRefBoard.Tiers * 30, "Board count.");

            // Drawing rules on the Multi Medium level 4 board.
            var m = FillRefBoard.Create(4242, 1, 4, true);
            int[] s0 = m.Solution(0), s1 = m.Solution(1);
            Check(m.Press(s0[0]) == 0 && m.StepTo(0, s0[1]) == 1 && m.StepTo(0, s0[2]) == 1, "Drawing refused.");
            Check(m.Owner(s0[2]) == 0 && m.PathLength(0) == 3 && m.Tip(0) == s0[2], "Drawn tile not owned.");
            Check(m.StepTo(0, s0[2]) == 0, "Re-entering the tip accepted.");
            Check(m.StepTo(0, s0[1]) == -1 && m.PathLength(0) == 2 && m.Owner(s0[2]) == -1, "Pull-back did not retract.");
            Check(m.AnyLineDrawn, "Drawn line not reported.");
            // Not adjacent, a hole, or a start tile of another line are refused.
            int far = -1;
            for (int c = 0; c < m.Cells; c++) if (m.IsTile(c) && m.Owner(c) < 0 && !Adjacent(m, m.Tip(0), c)) { far = c; break; }
            Check(far >= 0 && m.StepTo(0, far) == 0, "Non-adjacent step accepted.");
            for (int c = 0; c < m.Cells; c++) if (!m.IsTile(c)) { Check(m.StepTo(0, c) == 0 && !m.CanAppend(0, c), "Hole accepted."); break; }
            Check(m.StepTo(0, s1[0]) == 0, "Entered another line's start tile.");
            // No crossing: line 1 may not enter line 0's tiles.
            m.ClearAll(); DrawWitness(m, 0);
            m.Press(s1[0]);
            int blocked = 0;
            for (int i = 0; i < s1.Length; i++)
            {
                foreach (int c in s0) if (Adjacent(m, m.Tip(1), c)) { Check(m.StepTo(1, c) == 0 && m.Owner(c) == 0, "Line crossed another line."); blocked++; }
                if (i + 1 < s1.Length) m.StepTo(1, s1[i + 1]);
            }
            Check(blocked > 0, "Crossing case not exercised.");
            // Pressing a middle tile cuts the line after it; pressing the start clears it.
            Check(m.Press(s0[2]) == 0 && m.PathLength(0) == 3, "Middle press did not cut the line.");
            Check(m.Press(s0[0]) == 0 && m.PathLength(0) == 1 && m.Owner(s0[1]) == -1, "Start press did not clear the line.");
            Check(m.Press(s0[0]) == 0 && m.PathLength(0) == 1, "Second start press changed the line.");
            int hole = -1;
            for (int c = 0; c < m.Cells; c++) if (m.IsTile(c) && m.Owner(c) < 0) { hole = c; break; }
            Check(hole >= 0 && m.Press(hole) == -1, "Pressing an empty tile picked a line.");
            m.ClearAll();
            Check(!m.AnyLineDrawn && m.FilledCount == m.Lines, "Clear left lines.");

            // Hint repairs a line that left the witness and frees blocked tiles.
            var h = FillRefBoard.Create(5151, 2, 3, true);
            int[] h0 = h.Solution(0);
            DrawWitness(h, 1);
            h.Press(h0[0]);
            int hl, hk;
            Check(h.Hint(out hl, out hk) && hl == 0 && hk == 1, "Hint did not pick the open line.");
            int[] st = h.ApplyHint(hl, hk, 3);
            Check(st[0] == h0[0] && st.Length == Math.Min(4, h0.Length) && st[1] == h0[1], "Hint stretch wrong.");

            // Saves: round trip mid-game, and bad data rejected.
            var p = FillRefBoard.Create(777, 3, 5, true);
            int[] p0 = p.Solution(0);
            p.Press(p0[0]); for (int i = 1; i < 4; i++) p.StepTo(0, p0[i]);
            var copy = FillRefBoard.FromSave(p.Save());
            Check(copy.PathLength(0) == 4 && copy.Tip(0) == p0[3] && copy.Multi && copy.Tier == 3 && copy.Level == 5, "Save round trip failed.");
            var bad = p.Save(); bad.version = 1;
            Check(Rejects(() => FillRefBoard.FromSave(bad)), "Old save version accepted.");
            bad = p.Save(); bad.pathData[1] = p.Solution(1)[0];
            Check(Rejects(() => FillRefBoard.FromSave(bad)), "Line not on its start accepted.");
            bad = p.Save(); bad.pathData[3] = bad.pathData[1];
            Check(Rejects(() => FillRefBoard.FromSave(bad)), "Illegal line accepted.");
            bad = p.Save(); var longer = new List<int>(bad.pathData); longer.Add(1); bad.pathData = longer.ToArray();
            Check(Rejects(() => FillRefBoard.FromSave(bad)), "Trailing data accepted.");
            Check(Rejects(() => FillRefBoard.FromSave(null)), "Null save accepted.");
            Check(Rejects(() => FillRefBoard.Create(1, 5, 1, false)) && Rejects(() => FillRefBoard.Create(1, 0, 0, true)) && Rejects(() => FillRefBoard.Create(1, -1, 1, true)), "Bad tier or level accepted.");
            return Assertions;
        }
    }
}
'@
Add-Type -TypeDefinition ($source + "`n" + $checks)
$watch = [Diagnostics.Stopwatch]::StartNew()
$count = [PocketArcade.Tests.FillRefChecks]::Run()
Write-Output ("PASS: {0} recording-based Block Fill / Multi-Color Fill model assertions in {1:N2} seconds. Independent generator, not original-app parity." -f $count, $watch.Elapsed.TotalSeconds)
