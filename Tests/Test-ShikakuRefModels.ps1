$ErrorActionPreference = 'Stop'
# Compiles the recording-based Shikaku model with Windows PowerShell's C# 5
# compiler (same as the other model suites) and checks generation, the
# recorded Medium opening, replace-on-overlap, undo, hints and saves.
$projectRoot = Split-Path $PSScriptRoot -Parent
$source = Get-Content -Raw -LiteralPath (Join-Path $projectRoot 'Assets\Scripts\ShikakuRefModels.cs')
$checks = @'
namespace PocketArcade.Tests
{
    using System;
    using System.Collections.Generic;
    public static class ShikakuRefChecks
    {
        public static int Assertions;
        static void Check(bool value, string message) { Assertions++; if (!value) throw new Exception(message); }
        static bool Rejects(Action action) { try { action(); return false; } catch (ArgumentException) { return true; } }

        static void SolveWithWitness(ShikakuRefBoard board)
        {
            for (int s = 0; s < board.SolutionCount; s++)
            {
                var r = board.SolutionRect(s);
                Check(board.WouldBeValid(r[0], r[1], r[2], r[3]), "Witness rectangle invalid.");
                Check(board.Place(r[2], r[3], r[0], r[1], s % ShikakuRefBoard.Colors, null), "Witness placement refused.");
            }
        }

        public static int Run()
        {
            // Recorded Medium opening: 4 x 6 with 6, 3, 10, 5.
            var opening = ShikakuRefBoard.Create(1234, 1, 1);
            Check(opening.Columns == 4 && opening.Rows == 6, "Medium is not 4 x 6.");
            Check(opening.Clue(0, 0) == 6 && opening.Clue(1, 0) == 3 && opening.Clue(3, 3) == 10 && opening.Clue(1, 5) == 5, "Opening clues wrong.");
            Check(opening.Unique && opening.CountSolutions(2) == 1, "Opening not unique.");
            // Recorded moves: brown 3 down column 1 is valid, then removes the
            // row-2 band it overlaps; 10 dragged left 3 cells is invalid.
            Check(opening.Place(0, 2, 3, 2, 7, null) && !opening.IsValid(0), "Clueless band should be invalid.");
            var removed = new List<int>();
            Check(opening.Place(1, 0, 1, 2, 0, removed) && removed.Count == 1 && removed[0] == 0, "Overlap did not remove the band.");
            Check(opening.RectCount == 1 && opening.IsValid(0) && opening.RectAt(0, 2) < 0, "Band cells not cleared or brown invalid.");
            Check(opening.Place(3, 3, 1, 3, 5, null) && !opening.IsValid(opening.RectAt(2, 3)), "Short 10 rectangle should be invalid.");
            Check(opening.Place(0, 5, 0, 0, 8, null) && opening.IsValid(opening.RectAt(0, 0)), "Column 6 should be valid.");
            removed.Clear();
            Check(opening.Place(2, 0, 2, 5, 7, removed) && removed.Count == 1, "Column 2 should replace the pink rectangle.");
            Check(opening.RectAt(3, 3) < 0 && opening.RectAt(1, 3) < 0, "Replaced rectangle left cells behind.");
            Check(!opening.IsSolved, "Unfinished opening reported solved.");
            int ops = opening.OpCount;
            Check(opening.Undo() && opening.OpCount == ops - 1 && opening.RectAt(3, 3) >= 0, "Undo did not restore the replaced rectangle.");
            var copy = ShikakuRefBoard.FromSave(opening.Save());
            Check(copy.RectCount == opening.RectCount && copy.OpCount == opening.OpCount, "Save lost rectangles.");
            for (int i = 0; i < opening.RectCount; i++)
            {
                var a = opening.Rect(i); var b = copy.Rect(i);
                Check(a.Id == b.Id && a.Left == b.Left && a.Top == b.Top && a.Right == b.Right && a.Bottom == b.Bottom && a.Color == b.Color, "Save changed a rectangle.");
            }
            // Hint "Incorrect Rectangle" -> Remove (undoable, saved).
            var wrongOnes = opening.IncorrectRects();
            Check(wrongOnes.Length >= 1, "Invalid rectangles not reported as incorrect.");
            foreach (int k in wrongOnes) Check(!opening.IsValid(k) || !opening.InSolution(k), "Correct rectangle reported as incorrect.");
            int before = opening.RectCount, opsBefore = opening.OpCount;
            var gone = new List<int>();
            Check(opening.Remove(wrongOnes[0], gone) && gone.Count == 1 && opening.RectCount == before - 1 && opening.OpCount == opsBefore + 1, "Remove failed.");
            var reloaded = ShikakuRefBoard.FromSave(opening.Save());
            Check(reloaded.RectCount == opening.RectCount && reloaded.OpCount == opening.OpCount, "Remove step not saved.");
            Check(opening.Undo() && opening.RectCount == before, "Remove not undoable.");
            Check(!opening.Remove(99, null), "Out-of-range remove accepted.");
            // Hints finish the opening from a wrong state.
            int guard = 0, x0, y0, x1, y1;
            while (!opening.IsSolved && guard++ < 20)
            {
                Check(opening.Hint(out x0, out y0, out x1, out y1), "Hint missing.");
                Check(opening.Place(x0, y0, x1, y1, guard % ShikakuRefBoard.Colors, null), "Hint placement refused.");
            }
            Check(opening.IsSolved && !opening.Hint(out x0, out y0, out x1, out y1), "Hints did not solve the opening.");
            opening.Clear();
            Check(opening.RectCount == 0 && !opening.CanUndo, "Clear left rectangles.");

            int unique = 0, boards = 0;
            for (int tier = 0; tier < ShikakuRefBoard.TierColumns.Length; tier++)
            for (int level = 1; level <= 30; level++)
            {
                int seed = level * 9973 + 11 * 131 + 7 + tier * 101;
                var board = ShikakuRefBoard.Create(seed, tier, level);
                boards++;
                Check(board.Columns == ShikakuRefBoard.TierColumns[tier] && board.Rows == ShikakuRefBoard.TierRows[tier], "Tier size wrong.");
                int sum = 0, clues = 0;
                for (int i = 0; i < board.Cells; i++) if (board.Clue(i) > 0) { sum += board.Clue(i); clues++; Check(board.Clue(i) <= board.MaxArea, "Clue above tier maximum."); }
                Check(sum == board.Cells && clues == board.SolutionCount && clues >= 2, "Clue area not conserved.");
                if (board.Unique) unique++;
                Check(board.Unique == (board.CountSolutions(2) == 1), "Unique flag wrong.");
                Check(!board.IsSolved, "New board solved.");
                // Witness covers every cell exactly once and solves.
                var cover = new int[board.Cells];
                for (int s = 0; s < board.SolutionCount; s++)
                {
                    var r = board.SolutionRect(s);
                    for (int y = r[1]; y <= r[3]; y++) for (int x = r[0]; x <= r[2]; x++) cover[y * board.Columns + x]++;
                }
                foreach (int c in cover) Check(c == 1, "Witness does not tile the board.");
                var witness = ShikakuRefBoard.Create(seed, tier, level);
                SolveWithWitness(witness);
                Check(witness.IsSolved, "Witness did not solve.");
                // Hints solve from a messy start.
                var hinted = ShikakuRefBoard.Create(seed, tier, level);
                hinted.Place(0, 0, board.Columns - 1, 1, 2, null);
                hinted.Place(board.Columns - 1, board.Rows - 1, board.Columns - 2, board.Rows - 3, 3, null);
                guard = 0;
                while (!hinted.IsSolved && guard++ < 200)
                {
                    Check(hinted.Hint(out x0, out y0, out x1, out y1), "Hint missing on unsolved board.");
                    hinted.Place(x0, y0, x1, y1, 1, null);
                }
                Check(hinted.IsSolved, "Hints did not solve.");
                Check(hinted.IncorrectRects().Length == 0, "Solved board reports incorrect rectangles.");
                // Rectangles never overlap; ownership matches rectangles.
                var owned = 0;
                for (int i = 0; i < hinted.RectCount; i++) owned += hinted.Rect(i).Area;
                Check(owned == hinted.Cells, "Rectangles overlap or leave gaps when solved.");
                // Save round trip and determinism.
                var restored = ShikakuRefBoard.FromSave(hinted.Save());
                Check(restored.IsSolved && restored.OpCount == hinted.OpCount, "Save lost progress.");
                var again = ShikakuRefBoard.Create(seed, tier, level);
                for (int i = 0; i < board.Cells; i++) Check(again.Clue(i) == board.Clue(i), "Generation not deterministic.");
            }
            Check(unique == boards, "Some boards are not unique: " + unique + "/" + boards);

            // Undo through a long history; bad input is refused.
            var undo = ShikakuRefBoard.Create(77, 2, 4);
            for (int i = 0; i < 25; i++) undo.Place(i % undo.Columns, i % undo.Rows, (i * 3) % undo.Columns, (i * 5) % undo.Rows, i % ShikakuRefBoard.Colors, null);
            while (undo.CanUndo) undo.Undo();
            Check(undo.RectCount == 0, "Undo did not return to empty.");
            Check(!undo.Place(-1, 0, 0, 0, 0, null) && !undo.Place(0, 0, undo.Columns, 0, 0, null) && !undo.Place(0, 0, 0, 0, ShikakuRefBoard.Colors, null), "Out-of-range placement accepted.");
            Check(Rejects(() => ShikakuRefBoard.Create(1, 5, 1)) && Rejects(() => ShikakuRefBoard.Create(1, 0, 0)), "Bad tier or level accepted.");
            var bad = undo.Save(); bad.ops = new[] { 0, 0, 9, 9, 0 };
            Check(Rejects(() => ShikakuRefBoard.FromSave(bad)), "Illegal transcript accepted.");
            bad.ops = new[] { 0, 0, 1 };
            Check(Rejects(() => ShikakuRefBoard.FromSave(bad)), "Truncated transcript accepted.");
            bad.ops = new int[0]; bad.version = 1;
            Check(Rejects(() => ShikakuRefBoard.FromSave(bad)), "Old save version accepted.");
            return Assertions;
        }
    }
}
'@
Add-Type -TypeDefinition ($source + "`n" + $checks)
$watch = [Diagnostics.Stopwatch]::StartNew()
$count = [PocketArcade.Tests.ShikakuRefChecks]::Run()
Write-Output ("PASS: {0} recording-based Shikaku model assertions in {1:N2} seconds. Independent rules only, not original-app parity." -f $count, $watch.Elapsed.TotalSeconds)
