$ErrorActionPreference = 'Stop'
# Compiles the recorded-rules Matching Numbers model with Windows PowerShell's
# C# 5 compiler (same as the other model suites) and checks generation,
# pairing rules, hints, Add, row removal, stage clear and saves.
$projectRoot = Split-Path $PSScriptRoot -Parent
$source = Get-Content -Raw -LiteralPath (Join-Path $projectRoot 'Assets\Scripts\MatchingRefModels.cs')
$checks = @'
namespace PocketArcade.Tests
{
    using System;
    public static class MatchingRefChecks
    {
        public static int Assertions, Cleared, Stuck, InRange, Generated;
        static void Check(bool value, string message) { Assertions++; if (!value) throw new Exception(message); }
        static int[] Row(params int[] v) { return v; }

        public static int Run()
        {
            // Generation per tier: counts, digits, minimum pairs, counters, determinism.
            for (int tier = 0; tier < MatchingRefBoard.Tiers; tier++)
            for (int seed = 0; seed < 40; seed++)
            {
                var board = new MatchingRefBoard(seed * 7919 + tier, tier, 1, 0);
                Check(board.Count == MatchingRefBoard.TierCounts[tier], "Wrong starting count.");
                Check(board.Remaining == board.Count && !board.IsStageClear && !board.HasProgress, "Fresh board state wrong.");
                for (int i = 0; i < board.Count; i++) Check(board.IsLive(i) && board.Value(i) >= 1 && board.Value(i) <= 9, "Digit out of range.");
                int same; int avail = board.PairCount(out same);
                if (avail >= MatchingRefBoard.TierMinPairs[tier] && avail <= MatchingRefBoard.TierMaxPairs[tier]
                    && same >= MatchingRefBoard.TierMinSame[tier] && same <= MatchingRefBoard.TierMaxSame[tier]) InRange++;
                Check(avail >= 1, "A fresh board must offer a match.");
                var digits = new int[10]; for (int i = 0; i < board.Count; i++) digits[board.Value(i)]++;
                Check(digits[5] % 2 == 0 && digits[1] + digits[9] + digits[2] + digits[8] + digits[3] + digits[7] + digits[4] + digits[6] + digits[5] == board.Count, "Start is not built from pairs.");
                Generated++;
                Check(board.HintsLeft == MatchingRefBoard.TierHints[tier] && board.AddsLeft == MatchingRefBoard.TierAdds[tier], "Counters wrong.");
                var again = new MatchingRefBoard(seed * 7919 + tier, tier, 1, 0);
                for (int i = 0; i < board.Count; i++) Check(again.Value(i) == board.Value(i), "Generation is not deterministic.");
            }
            Check(MatchingRefBoard.TierCounts[1] == 42, "Medium must start with 42 numbers (recording).");
            Check(MatchingRefBoard.TierCounts[0] == 42 && MatchingRefBoard.TierCounts[2] == 42 && MatchingRefBoard.TierCounts[3] == 56, "APK StartingPairCount 21/21/21/28.");
            for (int tier = 0; tier < MatchingRefBoard.Tiers; tier++) Check(MatchingRefBoard.TierAdds[tier] == 5, "APK MaxAddNumbersCount is 5 on every tier.");
            Check(InRange * 10 >= Generated * 9, "Too many starts outside the APK match ranges: " + InRange + "/" + Generated);

            // Fast pair count equals the brute-force count, also with ghosts.
            var rnd = new Random(4242);
            for (int k = 0; k < 60; k++)
            {
                var cells = new int[20 + rnd.Next(60)];
                for (int i = 0; i < cells.Length; i++) cells[i] = rnd.Next(1, 10) + (i > 0 && rnd.Next(3) == 0 ? 10 : 0);
                var b = MatchingRefBoard.FromCells(cells, 1, 1, 0);
                int brute = 0, bruteSame = 0;
                for (int x = 0; x < b.Count; x++) for (int y = x + 1; y < b.Count; y++) if (b.CanMatch(x, y)) { brute++; if (b.Value(x) == b.Value(y)) bruteSame++; }
                int fastSame; Check(b.PairCount(out fastSame) == brute && fastSame == bruteSame, "Fast pair count differs from brute force.");
            }

            // The recorded Medium board and its two recorded pairs.
            var rec = MatchingRefBoard.FromCells(new[] {
                2,5,8,9,5,4,7,4,5,
                3,1,6,7,8,9,2,1,2,
                5,2,6,9,6,7,5,4,5,
                3,1,3,7,8,4,5,8,1,
                5,8,5,6,9,3 }, 1, 1, 0);
            Check(rec.Rows == 5, "Recorded board rows.");
            Check(rec.MatchKind(11, 20) == MatchingRefBoard.KindNeighbour, "Pair 1 (6 over 6, vertical) must match.");
            Check(rec.MatchKind(22, 32) == MatchingRefBoard.KindDiagonal, "Pair 2 (6 and 4, diagonal) must match.");
            Check(!rec.CanMatch(0, 2), "2 and 8 two apart with a live 5 between must not match.");
            Check(!rec.CanMatch(0, 1), "2 and 5 neither equal nor 10.");
            Check(rec.CanMatch(8, 9) == (5 + 3 == 10 || 5 == 3), "Row wrap obeys values.");
            Check(rec.Match(11, 20) == MatchingRefBoard.KindNeighbour && rec.Score == 1 && rec.IsCleared(11) && rec.IsCleared(20), "Match clears and scores.");
            Check(rec.Value(11) == 6, "Ghost keeps its digit.");
            Check(rec.Match(11, 20) == MatchingRefBoard.KindNone && rec.Score == 1, "Cleared cells cannot match again.");
            Check(rec.Match(22, 32) == MatchingRefBoard.KindDiagonal && rec.Score == 2 && rec.HasProgress, "Second recorded pair.");

            // Neighbour shapes on a crafted board.
            //  r0: 1 9 . . . . . . 4
            //  r1: 6 2 3 . . . . . .
            var shapes = MatchingRefBoard.FromCells(new[] {
                1,9,5,5,5,5,5,5,4,
                6,2,3,7,7,7,7,7,7 }, 0, 1, 0);
            Check(shapes.MatchKind(0, 1) == MatchingRefBoard.KindNeighbour, "Horizontal 1+9.");
            Check(shapes.MatchKind(8, 9) == MatchingRefBoard.KindRowWrap, "Row wrap 4+6.");
            Check(shapes.MatchKind(1, 9) == MatchingRefBoard.KindNone, "1 and 6: 9+6 not 10.");
            Check(shapes.MatchKind(2, 3) == MatchingRefBoard.KindNeighbour, "Equal neighbours.");
            Check(shapes.MatchKind(3, 11) == MatchingRefBoard.KindNone, "5 and 3 diagonal down-left: not a pair.");
            Check(shapes.MatchKind(4, 12) == MatchingRefBoard.KindNone, "5 and 7 vertical: not a pair.");
            Check(shapes.MatchKind(2, 12) == MatchingRefBoard.KindNone, "Not on a line (knight move).");
            Check(shapes.MatchKind(3, 13) == MatchingRefBoard.KindNone, "5 and 7 diagonal: not a pair.");
            //  crafted diagonals and gaps
            var gaps = MatchingRefBoard.FromCells(new[] {
                3,1,1,1,1,1,1,1,3,
                2,2,2,2,2,2,2,2,2,
                1,1,7,1,1,1,1,1,1 }, 0, 1, 0);
            Check(gaps.MatchKind(0, 20) == MatchingRefBoard.KindNone, "Diagonal blocked by a live number.");
            Check(gaps.MatchKind(0, 8) == MatchingRefBoard.KindNone, "Row gap blocked by live numbers.");
            var g2 = MatchingRefBoard.FromCells(new[] {
                3,1,1,1,1,1,1,9,3,
                2,4,2,2,2,2,2,2,2,
                1,1,7,1,1,1,1,1,1 }, 0, 1, 0);
            Check(g2.Match(1, 2) != 0 && g2.Match(3, 4) != 0 && g2.Match(5, 6) != 0, "Clearing the 1s.");
            Check(g2.MatchKind(0, 7) == MatchingRefBoard.KindNone, "3 and 9 across a gap: not a pair.");
            Check(g2.Match(7, 8) == 0, "9 and 3 are not a pair.");
            Check(g2.MatchKind(10, 20) == MatchingRefBoard.KindNone, "4 and 7 diagonal: not a pair.");
            Check(g2.Match(9, 11) == MatchingRefBoard.KindNone, "2 and 2 with a live 4 between: blocked.");
            Check(g2.Match(11, 12) == MatchingRefBoard.KindNeighbour, "2 and 2 neighbours.");
            Check(g2.MatchKind(10, 2) == MatchingRefBoard.KindNone, "4 and a ghost cannot match.");
            var g3 = MatchingRefBoard.FromCells(new[] {
                3,5,5,8,8,8,8,8,8,
                8,8,8,8,8,8,8,8,8,
                8,8,7,8,8,8,8,8,8 }, 0, 1, 0);
            Check(g3.MatchKind(0, 20) == MatchingRefBoard.KindNone, "Diagonal 3..7 blocked by live 8 at r1c1.");
            Check(g3.Match(10, 11) == MatchingRefBoard.KindNeighbour, "8 and 8.");
            Check(g3.MatchKind(0, 20) == MatchingRefBoard.KindAcrossGap, "Diagonal 3+7 across a cleared cell.");
            Check(g3.MatchKind(1, 2) == MatchingRefBoard.KindNeighbour, "5 and 5.");
            Check(g3.Match(13, 21) == MatchingRefBoard.KindDiagonal, "Down-left diagonal 8 and 8.");
            Check(g3.MatchKind(2, 20) == MatchingRefBoard.KindNone, "5 and 7: not a pair.");
            var col = MatchingRefBoard.FromCells(new[] {
                4,1,1,1,1,1,1,1,1,
                5,1,1,1,1,1,1,1,1,
                6,1,1,1,1,1,1,1,1 }, 0, 1, 0);
            Check(col.MatchKind(0, 18) == MatchingRefBoard.KindNone, "Vertical blocked.");
            Check(col.Match(9, 10) == 0 && col.MatchKind(9, 0) == 0, "5 and 1 / 5 and 4 not pairs.");
            Check(col.Match(1, 2) == MatchingRefBoard.KindNeighbour, "1 and 1.");

            // Row removal keeps alignment; remap of indices.
            var rows = MatchingRefBoard.FromCells(new[] {
                1,1,2,2,3,3,4,4,5,
                5,6,6,7,7,8,8,9,9,
                1,1,2,2,3,3,4,4,5 }, 0, 1, 0);
            Check(rows.Match(0, 1) != 0 && rows.Match(2, 3) != 0 && rows.Match(4, 5) != 0 && rows.Match(6, 7) != 0 && rows.Match(8, 9) != 0, "Clearing row 0.");
            Check(rows.IsRowCleared(0) && !rows.IsRowCleared(1), "Row 0 cleared.");
            var removed = rows.RemoveClearedRows();
            Check(removed.Length == 1 && removed[0] == 0 && rows.Count == 18, "Row 0 removed.");
            Check(rows.IsCleared(0) && rows.Value(1) == 6, "Remaining rows shifted up.");
            Check(MatchingRefBoard.RemapAfterRemoval(20, removed) == 11 && MatchingRefBoard.RemapAfterRemoval(4, removed) == -1, "Index remap.");
            Check(rows.RemoveClearedRows().Length == 0, "Nothing more to remove.");

            // Add appends remaining numbers in reading order.
            var add = MatchingRefBoard.FromCells(new[] { 1, 2, 3, 4, 5, 6, 7, 8, 9, 1, 2 }, 1, 1, 0);
            Check(add.Match(0, 9) == MatchingRefBoard.KindNeighbour, "Vertical 1 and 1.");
            int firstNew = add.AddNumbers();
            Check(firstNew == 11 && add.Count == 11 + 9, "Add appended the 9 remaining numbers.");
            Check(add.Value(11) == 2 && add.Value(19) == 2 && add.AddsLeft == MatchingRefBoard.TierAdds[1] - 1 && add.AddsUsed == 1, "Add order and counters.");
            var capped = MatchingRefBoard.FromCells(new[] { 1, 2 }, 1, 1, 0);
            for (int i = 0; i < 5; i++) Check(capped.AddNumbers() >= 0, "Add failed.");
            Check(capped.AddsLeft == 0 && capped.AddsUsed == 5 && capped.Count == 64 && !capped.CanAdd && capped.AddNumbers() == -1, "Add stops after 5 uses (APK MaxAddNumbersCount).");
            Check(capped.IsStuck == !capped.HasMoves, "With no adds left, no pair must be game over.");
            var stuck = MatchingRefBoard.FromCells(new[] { 1, 2 }, 1, 1, 0); var stuckSave = stuck.Save(); stuckSave.addsLeft = 0;
            Check(MatchingRefBoard.FromSave(stuckSave).IsStuck, "No pair and no adds left must be game over.");
            var big = MatchingRefBoard.FromCells(new[] { 1, 2, 3, 4, 6, 7, 8, 9, 1, 2, 3, 4, 6, 7, 8, 9, 1, 2, 3, 4, 6, 7, 8, 9, 1, 2, 3, 4, 6, 7, 8, 9, 1, 2, 3, 4, 6, 7, 8, 9 }, 1, 1, 0);
            int guard = 0; while (big.CanAdd && guard++ < 100) big.AddNumbers();
            Check(!big.CanAdd && big.Count <= MatchingRefBoard.MaxCells && big.AddNumbers() == -1, "Add respects the cell limit.");
            var easyOld = new MatchingRefBoard(5, 0, 1, 0).Save(); easyOld.addsLeft = 6;
            Check(MatchingRefBoard.FromSave(easyOld).AddsLeft == 5, "Old Easy saves with 6 adds load clamped to 5.");

            // Hints are valid pairs; free hint count.
            var hinted = new MatchingRefBoard(12345, 1, 1, 0);
            Check(hinted.TakeFreeHint() && hinted.HintsLeft == 0 && !hinted.TakeFreeHint(), "One free hint.");
            var none = MatchingRefBoard.FromCells(new[] { 1, 2, 1, 2 }, 1, 1, 0);
            Check(none.FindHint() == null && !none.HasMoves && none.CanAdd && !none.IsStuck, "No pair but Add possible.");

            // Play stages to the end with hints and Add.
            for (int tier = 0; tier < MatchingRefBoard.Tiers; tier++)
            for (int seed = 0; seed < 12; seed++)
            {
                var play = new MatchingRefBoard(seed * 31 + tier * 1000, tier, 3, 10);
                int steps = 0;
                while (!play.IsStageClear && !play.IsStuck && steps++ < 3000)
                {
                    var pair = play.FindHint();
                    if (pair == null) { Check(play.AddNumbers() >= 0, "Add failed while not stuck."); continue; }
                    int before = play.Score, remaining = play.Remaining;
                    Check(pair[0] < pair[1] && play.CanMatch(pair[0], pair[1]), "Hint pair invalid.");
                    Check(play.Match(pair[0], pair[1]) != 0 && play.Score == before + 1 && play.Remaining == remaining - 2, "Hint pair did not match.");
                    int liveBefore = play.Remaining;
                    play.RemoveClearedRows();
                    Check(play.Remaining == liveBefore, "Row removal lost numbers.");
                    if (!play.IsStageClear) for (int r = 0; r < play.Rows; r++) Check(!play.IsRowCleared(r), "A cleared row was left behind.");
                    if (steps % 7 == 0 && !play.IsStageClear)
                    {
                        var copy = MatchingRefBoard.FromSave(play.Save());
                        Check(copy.Count == play.Count && copy.Score == play.Score && copy.AddsLeft == play.AddsLeft && copy.Stage == 3 && copy.StartScore == 10, "Save round trip.");
                        for (int i = 0; i < play.Count; i++) Check(copy.Value(i) == play.Value(i) && copy.IsLive(i) == play.IsLive(i), "Save lost cells.");
                    }
                }
                if (play.IsStageClear) { Cleared++; Check(play.Score > 10 && play.Remaining == 0, "Stage clear state."); }
                else if (play.IsStuck) Stuck++;
                Check(play.Count <= MatchingRefBoard.MaxCells, "Board grew past the limit.");
            }

            Check(Cleared >= 20, "Greedy hint play cleared too few stages: " + Cleared);

            // Invalid saves are rejected.
            var good = new MatchingRefBoard(77, 2, 4, 3).Save();
            Check(MatchingRefBoard.FromSave(good).Stage == 4, "Good save loads.");
            string[] names = { "version", "cell", "empty", "difficulty", "start", "hints", "allcleared", "null" };
            for (int k = 0; k < names.Length; k++)
            {
                var bad = new MatchingRefBoard(77, 2, 4, 3).Save();
                if (k == 0) bad.version = 1;
                if (k == 1) bad.cells[0] = 10;
                if (k == 2) bad.cells = new int[0];
                if (k == 3) bad.difficulty = 5;
                if (k == 4) bad.startScore = bad.score + 1;
                if (k == 5) bad.hintsLeft = 4;
                if (k == 6) for (int i = 0; i < bad.cells.Length; i++) bad.cells[i] += 10;
                if (k == 7) bad = null;
                bool rejected = false;
                try { MatchingRefBoard.FromSave(bad); } catch (ArgumentException) { rejected = true; }
                Check(rejected, "Invalid save accepted: " + names[k]);
            }
            return Assertions;
        }
    }
}
'@
Add-Type -TypeDefinition ($source + "`n" + $checks)
$watch = [Diagnostics.Stopwatch]::StartNew()
$count = [PocketArcade.Tests.MatchingRefChecks]::Run()
Write-Output ("Greedy hint play: {0} of 60 stages cleared, {1} stuck." -f [PocketArcade.Tests.MatchingRefChecks]::Cleared, [PocketArcade.Tests.MatchingRefChecks]::Stuck)
Write-Output ("PASS: {0} matching-numbers model assertions in {1:N2} seconds. Independent rules only, not original-app parity." -f $count, $watch.Elapsed.TotalSeconds)
