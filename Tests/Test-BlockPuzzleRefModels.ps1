$ErrorActionPreference = 'Stop'
# Compiles the Wooden Blocks / Color Blocks placement model (BlockPuzzleRefModels.cs)
# with Windows PowerShell's C# 5 compiler and checks the APK piece tables, board
# sizes, placement, row/column/3x3 clears, scoring, streak/combo rules, tray
# refill, game over, undo, shuffle, hint, revive, tiers and saves.
$projectRoot = Split-Path $PSScriptRoot -Parent
$source = Get-Content -Raw -LiteralPath (Join-Path $projectRoot 'Assets\Scripts\BlockPuzzleRefModels.cs')
$checks = @'
namespace PocketArcade.Tests
{
    using System;
    using System.Collections.Generic;
    public static class BlockRefChecks
    {
        public static int Assertions;
        public static string Report = "";
        static void Check(bool value, string message) { Assertions++; if (!value) throw new Exception(message); }
        static bool Rejects(BlockRefSave save)
        {
            try { BlockRefBoard.FromSave(save); return false; } catch (ArgumentException) { return true; }
        }
        static int FindShape(BlockRefShape[] shapes, int count, int w, int h)
        {
            for (int i = 0; i < shapes.Length; i++) if (shapes[i].Count == count && shapes[i].Width == w && shapes[i].Height == h) return i;
            return -1;
        }
        static void Clear(BlockRefBoard b)
        {
            for (int i = 0; i < b.Cells.Length; i++) if (b.Cells[i] > 0) b.Cells[i] = 0;
        }
        public static int Run()
        {
            // APK tables.
            var wooden = BlockRefRules.WoodenShapes; var color = BlockRefRules.ColorShapes;
            Check(wooden.Length == 25 && color.Length == 41, "Piece table sizes wrong.");
            int[] wGroups = new int[3]; foreach (var s in wooden) wGroups[s.Group]++;
            Check(wGroups[0] == 5 && wGroups[1] == 9 && wGroups[2] == 11, "Wooden difficulty tags wrong.");
            int[] cGroups = new int[3]; int early = 0; foreach (var s in color) { cGroups[s.Group]++; if (s.Early) early++; }
            Check(cGroups[0] == 12 && cGroups[1] == 20 && cGroups[2] == 9 && early == 10, "Colour block groups wrong.");
            Check(color[40].Count == 9 && color[40].Width == 3 && color[40].Height == 3, "3x3 block missing.");
            Check(wooden[17].Width == 5 && wooden[18].Height == 5 && wooden[3].Count == 2 && wooden[3].Width == 2, "Wooden line/diagonal pieces wrong.");
            foreach (var s in wooden) { bool top = false, left = false; for (int k = 0; k < s.Count; k++) { if (s.Ys[k] == 0) top = true; if (s.Xs[k] == 0) left = true; } Check(top && left, "Shape not normalised."); }

            // Rules per tier.
            var r0 = BlockRefRules.For(0, 0); var r2 = BlockRefRules.For(0, 2); var c0 = BlockRefRules.For(1, 0);
            Check(r0.Size == 9 && r0.Squares && r0.Blocked.Length == 0, "Wooden Easy rules wrong.");
            Check(r2.Blocked.Length == 9 && r2.Blocked[0] == 30 && r2.Blocked[8] == 50, "Hard centre block wrong.");
            Check(c0.Size == 8 && !c0.Squares && c0.GroupWeights[2] == 0, "Colour Easy rules wrong.");

            // Wooden placement and 3x3 square clear.
            var b = BlockRefBoard.Create(0, 0, 7);
            Check(b.Size == 9 && b.Cells.Length == 81 && b.TrayLeft == 3 && !b.IsOver && !b.CanUndo, "New wooden board wrong.");
            Clear(b);
            int square = FindShape(wooden, 4, 2, 2);
            int bar3h = FindShape(wooden, 3, 3, 1);
            Check(square >= 0 && bar3h >= 0, "Wooden pieces not found.");
            // Fill the top-left 3x3 square except the top row, then place a 1x3 bar.
            for (int r = 1; r < 3; r++) for (int c = 0; c < 3; c++) b.Cells[r * 9 + c] = 1;
            b.Tray[0] = bar3h; b.Tray[1] = square; b.Tray[2] = 0;
            Check(!b.CanPlaceAt(0, 9 * 1), "Overlap accepted.");
            Check(!b.CanPlaceAt(0, 7), "Out of bounds accepted.");
            var clear = b.WouldClear(0, 0);
            Check(clear.Count == 9, "Square preview wrong (" + clear.Count + ").");
            int before = b.Score;
            var m = b.Place(0, 0);
            Check(m != null && m.Squares.Count == 1 && m.Rows.Count == 0 && m.Units == 1 && m.ClearedCells.Count == 9, "Square clear failed.");
            Check(b.FilledCount == 0 && m.BoardCleared && b.Streak == 1, "Board after square clear wrong.");
            Check(b.Score - before == 3 + 18 + BlockRefBoard.BoardClearBonus, "Wooden score wrong (" + (b.Score - before) + ").");
            Check(b.Tray[0] == -1 && b.TrayLeft == 2 && b.CanUndo, "Tray slot not used.");
            Check(b.Place(0, 0) == null, "Used slot placed again.");
            Check(b.Undo() && b.Tray[0] == bar3h && b.Score == before && b.FilledCount == 6, "Undo failed.");
            Check(b.Undos == BlockRefBoard.StartPowers - 1, "Undo count not used.");

            // Row + column combo and streak.
            var w = BlockRefBoard.Create(0, 0, 11); Clear(w);
            int single = 0;
            w.Cells[70] = 1; // stray block so no move empties the board
            for (int c = 0; c < 9; c++) if (c != 4) w.Cells[4 * 9 + c] = 1;
            for (int r = 0; r < 9; r++) if (r != 4) w.Cells[r * 9 + 4] = 1;
            w.Tray[0] = single; w.Tray[1] = single; w.Tray[2] = single;
            var combo = w.Place(0, 4 * 9 + 4);
            Check(combo.Rows.Count == 1 && combo.Cols.Count == 1 && combo.Units >= 2 && combo.ClearedCells.Count == 17, "Row+column clear wrong (" + combo.ClearedCells.Count + ").");
            Check(combo.ClearPoints == 18 * combo.Units * combo.Units, "Combo score wrong.");
            for (int c = 0; c < 8; c++) w.Cells[c] = 1;
            var second = w.Place(1, 8);
            Check(second.Units == 1 && w.Streak == 2 && second.ClearPoints == 18 * 2, "Streak multiplier wrong.");
            var third = w.Place(2, 80);
            Check(third.Units == 0 && w.Streak == 0 && third.Points == 1 && third.Refilled && w.TrayLeft == 3, "Streak reset/refill wrong.");

            // Hard: blocked centre counts as filled, never clears, cannot be covered.
            var h = BlockRefBoard.Create(0, 2, 5); Clear(h);
            Check(h.Cells[40] == BlockRefBoard.Blocked && h.Cells[30] == BlockRefBoard.Blocked, "Blocked centre missing.");
            for (int c = 0; c < 9; c++) if (c < 3 || c > 5) h.Cells[4 * 9 + c] = 1;
            h.Cells[4 * 9 + 8] = 0;
            h.Tray[0] = 0;
            Check(!h.CanPlaceAt(0, 40), "Blocked cell accepted.");
            var hm = h.Place(0, 4 * 9 + 8);
            Check(hm.Rows.Count == 1 && hm.ClearedCells.Count == 6 && h.Cells[40] == BlockRefBoard.Blocked, "Row through blocked centre wrong.");

            // Game over.
            var o = BlockRefBoard.Create(0, 1, 3);
            for (int i = 0; i < 81; i++) o.Cells[i] = (i % 9 + i / 9) % 2 == 0 ? 1 : 0;
            int big = FindShape(wooden, 4, 2, 2);
            o.Tray[0] = big; o.Tray[1] = big; o.Tray[2] = -1;
            Check(o.IsOver, "Checkerboard should be over.");
            Check(o.Revive() && !o.IsOver && o.Revived && !o.Revive(), "Revive failed.");

            // Color Blocks: 8x8 lines, colours, combo kept within 3 drops.
            var cb = BlockRefBoard.Create(1, 1, 99);
            Check(cb.Size == 8 && cb.TrayLeft == 3, "Colour board wrong.");
            for (int k = 0; k < 3; k++) Check(color[cb.Tray[k]].Early, "First tray not from early blocks.");
            Check(cb.TrayColors[0] != cb.TrayColors[1] && cb.TrayColors[1] != cb.TrayColors[2] && cb.TrayColors[0] != cb.TrayColors[2], "Tray colours repeat.");
            Clear(cb);
            int bar4 = FindShape(color, 4, 4, 1);
            for (int c = 0; c < 4; c++) cb.Cells[c] = 3;
            cb.Tray[0] = bar4; cb.Tray[1] = 0; cb.Tray[2] = 0; cb.TrayColors[0] = 5;
            var cm = cb.Place(0, 4);
            Check(cm.Rows.Count == 1 && cm.ClearedCells.Count == 8 && cm.ClearedColors.Contains(6) && cm.ClearedColors.Contains(3), "Colour row clear wrong.");
            Check(cb.Combo == 1 && cb.ComboActive && cm.ClearPoints == 10 + BlockRefBoard.BoardClearBonus, "Colour combo start wrong.");
            cb.Place(1, 63);
            Check(cb.ComboActive && cb.DropsSinceClear == 1, "Combo dropped too early.");
            cb.Tray[0] = 0; cb.Tray[2] = 0;
            cb.Place(0, 62);
            Check(cb.ComboActive && cb.DropsSinceClear == 2, "Combo dropped after 2 drops.");
            for (int c = 1; c < 8; c++) cb.Cells[8 + c] = 1;
            var keep = cb.Place(2, 8);
            Check(keep.Units == 1 && cb.Combo == 2 && keep.ClearPoints == 20, "Combo not kept within 3 drops.");
            var cc = BlockRefBoard.Create(1, 0, 4); Clear(cc);
            cc.Tray[0] = 0; cc.Tray[1] = 0; cc.Tray[2] = 0;
            cc.Place(0, 0); cc.Place(1, 1); cc.Place(2, 2);
            Check(!cc.ComboActive && cc.Combo == 0, "Combo should reset (no clears).");
            Check(cc.Cells[0] > 0 && cc.Cells[0] <= BlockRefRules.ColorCount, "Colour value not stored.");

            // Hint / shuffle.
            var hb = BlockRefBoard.Create(1, 2, 21); Clear(hb);
            for (int c = 0; c < 7; c++) hb.Cells[7 * 8 + c] = 2;
            hb.Tray[0] = 0; hb.Tray[1] = FindShape(color, 4, 2, 2); hb.Tray[2] = -1;
            var hint = hb.Hint();
            Check(hint != null && hint[0] == 0 && hint[1] == 63, "Hint did not pick the clearing move.");
            Check(hb.UseHint() && hb.Hints == BlockRefBoard.StartPowers - 1, "Hint count wrong.");
            int shuffles = hb.Shuffles;
            Check(hb.Shuffle() && hb.Shuffles == shuffles - 1 && hb.TrayLeft == 3 && !hb.CanUndo, "Shuffle failed.");
            hb.Shuffles = 0; Check(!hb.Shuffle(), "Shuffle without uses accepted.");

            // Determinism and generation per tier.
            for (int game = 0; game < 2; game++)
                for (int tier = 0; tier <= 4; tier++)
                {
                    var a = BlockRefBoard.Create(game, tier, 1234 + tier);
                    var a2 = BlockRefBoard.Create(game, tier, 1234 + tier);
                    Check(a.Describe() == a2.Describe(), "Generation not deterministic.");
                    int moves = 0, guard = 0;
                    var random = new Random(tier * 7 + game);
                    while (!a.IsOver && guard++ < 400)
                    {
                        var move = a.Hint();
                        Check(move != null, "No hint while not over.");
                        var mv = a.Place(move[0], move[1]);
                        Check(mv != null, "Hint move illegal.");
                        moves++;
                        if (random.Next(5) == 0)
                        {
                            var copy = BlockRefBoard.FromSave(a.Save());
                            Check(copy.Describe() == a.Describe() && copy.Score == a.Score && copy.FilledCount == a.FilledCount, "Save round trip lost state.");
                        }
                    }
                    Check(moves > 5, "Game " + game + " tier " + tier + " ended too fast (" + moves + ").");
                    Report += " g" + game + "t" + tier + "=" + moves + "mv/" + a.Score + "pts";
                }

            // Color Blocks game-over bonus: 10 per remaining block, once, only when over.
            var eb = BlockRefBoard.Create(1, 1, 77);
            Check(eb.ApplyEndBonus().Count == 0 && !eb.EndBonusApplied, "Bonus applied while playable.");
            int ebCells = 0;
            for (int i = 0; i < eb.Cells.Length; i++) if (eb.Cells[i] >= 0) { eb.Cells[i] = 1 + i % 8; ebCells++; }
            Check(eb.IsOver, "Full colour board not over.");
            int ebBefore = eb.Score;
            var ebScored = eb.ApplyEndBonus();
            Check(ebScored.Count == ebCells && eb.Score == ebBefore + ebCells * BlockRefBoard.EndBonusPerBlock, "End bonus total wrong.");
            Check(BlockRefBoard.EndBonusPerBlock == 10, "End bonus per block is not the APK label value 10.");
            for (int i = 1; i < ebScored.Count; i++) Check(ebScored[i] > ebScored[i - 1], "Bonus cells not in board order.");
            Check(eb.ApplyEndBonus().Count == 0 && eb.Score == ebBefore + ebCells * 10, "End bonus applied twice.");
            Check(!eb.Revive() && !eb.CanUndo, "Revive/undo allowed after the end bonus.");
            var ebCopy = BlockRefBoard.FromSave(eb.Save());
            Check(ebCopy.EndBonusApplied && ebCopy.Score == eb.Score && ebCopy.ApplyEndBonus().Count == 0, "End bonus state lost in save.");
            var ebOld = BlockRefBoard.Create(1, 1, 78).Save(); ebOld.endBonusApplied = false;
            Check(!BlockRefBoard.FromSave(ebOld).EndBonusApplied, "Old saves must load without the bonus flag.");
            var wb = BlockRefBoard.Create(0, 0, 79);
            for (int i = 0; i < wb.Cells.Length; i++) if (wb.Cells[i] >= 0) wb.Cells[i] = 1;
            int wbBefore = wb.Score;
            Check(wb.IsOver && wb.ApplyEndBonus().Count == 0 && wb.Score == wbBefore, "Wooden Blocks must not get the colour bonus.");
            var rb = BlockRefBoard.Create(1, 0, 80);
            for (int i = 0; i < rb.Cells.Length; i++) if (rb.Cells[i] >= 0) rb.Cells[i] = 2;
            for (int i = 0; i < 9; i++) rb.Cells[i] = 0;
            Check(rb.Revive() && rb.ApplyEndBonus().Count == 0, "Bonus must wait while a revive tray fits.");

            // Bad saves.
            var bad = BlockRefBoard.Create(0, 0, 1).Save(); bad.version = 1; Check(Rejects(bad), "Old version accepted.");
            bad = BlockRefBoard.Create(0, 0, 1).Save(); bad.cells = new int[64]; Check(Rejects(bad), "Wrong size accepted.");
            bad = BlockRefBoard.Create(0, 2, 1).Save(); bad.cells[40] = 0; Check(Rejects(bad), "Unblocked centre accepted.");
            bad = BlockRefBoard.Create(1, 0, 1).Save(); bad.tray[1] = 41; Check(Rejects(bad), "Bad piece accepted.");
            bad = BlockRefBoard.Create(1, 0, 1).Save(); bad.cells[3] = 9; Check(Rejects(bad), "Bad colour accepted.");
            Check(Rejects(null), "Null save accepted.");
            var empty = BlockRefBoard.Create(1, 0, 1).Save(); empty.tray = new[] { -1, -1, -1 };
            Check(BlockRefBoard.FromSave(empty).TrayLeft == 3, "Empty tray not refilled on load.");
            return Assertions;
        }
    }
}
'@
Add-Type -TypeDefinition ($source + "`n" + $checks)
$watch = [Diagnostics.Stopwatch]::StartNew()
$count = [PocketArcade.Tests.BlockRefChecks]::Run()
Write-Output ("PASS: {0} block puzzle model assertions in {1:N2} seconds.{2} APK piece tables and clear rules; scores, tier mapping and power-ups independently designed." -f $count, $watch.Elapsed.TotalSeconds, [PocketArcade.Tests.BlockRefChecks]::Report)
