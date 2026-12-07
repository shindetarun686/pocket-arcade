$ErrorActionPreference = 'Stop'
# Compiles the Sliding Puzzle reference model with Windows PowerShell's C# 5
# compiler (same as the other model suites) and checks the APK tutorial's
# board sizes (Easy 8, Medium 15, Hard 24 tiles), solvable scrambles, line
# slides, undo, solved detection and save validation.
$projectRoot = Split-Path $PSScriptRoot -Parent
$source = Get-Content -Raw -LiteralPath (Join-Path $projectRoot 'Assets\Scripts\SlidingRefModels.cs')
$checks = @'
namespace PocketArcade.Tests
{
    using System;
    public static class SlidingRefChecks
    {
        public static int Assertions;
        static void Check(bool value, string message) { Assertions++; if (!value) throw new Exception(message); }
        static bool Rejects(Action action) { try { action(); return false; } catch (ArgumentException) { return true; } }

        public static int Run()
        {
            int[] tileCounts = { 8, 15, 24, 35, 48 };
            for (int tier = 0; tier < SlidingRefBoard.TierSizes.Length; tier++)
            {
                for (int seed = 1; seed <= 40; seed++)
                {
                    var board = SlidingRefBoard.Create(seed * 7919 + tier, tier);
                    Check(board.Size == SlidingRefBoard.TierSizes[tier] && board.Count - 1 == tileCounts[tier], "Tier size wrong.");
                    Check(SlidingRefBoard.IsSolvable(board.Tiles, board.Size), "Scramble not solvable.");
                    Check(!board.IsSolved && board.Moves == 0 && !board.CanUndo, "New board solved or dirty.");
                }
                var a = SlidingRefBoard.Create(1234, tier); var b = SlidingRefBoard.Create(1234, tier);
                bool same = true; for (int i = 0; i < a.Count; i++) if (a.Tile(i) != b.Tile(i)) same = false;
                Check(same, "Same seed gave different boards.");
            }

            // Medium (recorded 4 x 4): slides, line slides and undo.
            var medium = SlidingRefBoard.Create(42, 1);
            int gap = medium.EmptyIndex, n = medium.Size;
            int neighbour = gap % n > 0 ? gap - 1 : gap + 1;
            int value = medium.Tile(neighbour);
            Check(medium.Slide(neighbour) == 1 && medium.EmptyIndex == neighbour && medium.Tile(gap) == value && medium.Moves == 1, "Adjacent slide failed.");
            Check(medium.Undo() && medium.EmptyIndex == gap && medium.Moves == 0, "Undo failed.");
            int far = gap / n * n + (gap % n == 0 ? n - 1 : 0);
            int moved = medium.Slide(far);
            Check(moved == Math.Abs(far - gap) && medium.EmptyIndex == far && medium.Moves == 1, "Line slide failed.");
            Check(SlidingRefBoard.IsSolvable(medium.Tiles, n), "Slide broke solvability.");
            int diagonal = -1;
            for (int i = 0; i < medium.Count; i++) if (i / n != medium.EmptyIndex / n && i % n != medium.EmptyIndex % n) { diagonal = i; break; }
            Check(medium.Slide(diagonal) == 0 && !medium.CanSlide(medium.EmptyIndex), "Illegal slide accepted.");

            // Solved detection: one move away from solved on every size.
            for (int tier = 0; tier < SlidingRefBoard.TierSizes.Length; tier++)
            {
                int size = SlidingRefBoard.TierSizes[tier];
                var save = new SlidingRefSave(); save.tier = tier; save.size = size; save.tiles = new int[size * size];
                for (int i = 0; i < size * size - 1; i++) save.tiles[i] = i + 1;
                save.tiles[size * size - 1] = save.tiles[size * size - 2]; save.tiles[size * size - 2] = 0;
                var nearly = SlidingRefBoard.FromSave(save);
                Check(!nearly.IsSolved, "Nearly solved board reported solved.");
                Check(nearly.Slide(size * size - 1) == 1 && nearly.IsSolved, "Final slide did not solve.");
                var round = SlidingRefBoard.FromSave(nearly.Save());
                Check(round.IsSolved && round.Moves == 1 && round.Tier == tier, "Save round trip failed.");
            }

            // Save validation.
            var good = SlidingRefBoard.Create(5, 2).Save();
            var swapped = SlidingRefBoard.Create(5, 2).Save();
            int x = swapped.tiles[0] == 0 ? 1 : 0, y = swapped.tiles[2] == 0 ? 3 : 2;
            int t = swapped.tiles[x]; swapped.tiles[x] = swapped.tiles[y]; swapped.tiles[y] = t;
            Check(Rejects(delegate { SlidingRefBoard.FromSave(swapped); }), "Unsolvable save accepted.");
            var wrongSize = SlidingRefBoard.Create(5, 2).Save(); wrongSize.size = 4;
            Check(Rejects(delegate { SlidingRefBoard.FromSave(wrongSize); }), "Wrong size accepted.");
            var oldVersion = SlidingRefBoard.Create(5, 2).Save(); oldVersion.version = 1;
            Check(Rejects(delegate { SlidingRefBoard.FromSave(oldVersion); }), "Old version accepted.");
            var duplicate = SlidingRefBoard.Create(5, 0).Save(); duplicate.tiles[0] = duplicate.tiles[1] == 0 ? duplicate.tiles[2] : duplicate.tiles[1];
            Check(Rejects(delegate { SlidingRefBoard.FromSave(duplicate); }), "Duplicate tiles accepted.");
            Check(SlidingRefBoard.FromSave(good).Tiles.Length == 25, "Valid save rejected.");
            Check(Rejects(delegate { SlidingRefBoard.Create(1, 5); }) && Rejects(delegate { SlidingRefBoard.Create(1, -1); }), "Bad tier accepted.");
            return Assertions;
        }
    }
}
'@
Add-Type -TypeDefinition ($source + "`n" + $checks)
$watch = [Diagnostics.Stopwatch]::StartNew()
$count = [PocketArcade.Tests.SlidingRefChecks]::Run()
Write-Output ("PASS: {0} Sliding Puzzle reference model assertions in {1:N2} seconds. APK tutorial tile counts; independent rules otherwise, not original-app parity." -f $count, $watch.Elapsed.TotalSeconds)
