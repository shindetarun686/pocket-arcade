$ErrorActionPreference = 'Stop'
# Compiles the original-evidence Tap Match model with Windows PowerShell's C# 5
# compiler and checks: the 521 packaged layouts, covering, the solvable dealer
# (every level x every tier is cleared by its own plan without filling the
# 7-card stack), auto-sorted stack, sets of 3, loss at 7, offline Save me,
# Back / Solve / Shuffle powers, restart, saves and the designed fallback.
$projectRoot = Split-Path $PSScriptRoot -Parent
$source = Get-Content -Raw -LiteralPath (Join-Path $projectRoot 'Assets\Scripts\TapMatchRefModels.cs')
$levelText = Get-Content -Raw -LiteralPath (Join-Path $projectRoot 'Assets\Resources\ReferenceUI\B2_TapMatchLevels.txt')
$checks = @'
namespace PocketArcade.Tests
{
    using System;
    using System.Collections.Generic;
    public static class TapMatchRefChecks
    {
        public static int Assertions;
        public static string Report = "";
        static void Check(bool value, string message) { Assertions++; if (!value) throw new Exception(message); }
        static bool Rejects(TapMatchRefSave save)
        {
            try { TapMatchRefBoard.FromSave(save); return false; } catch (ArgumentException) { return true; }
        }
        static void CheckGrouped(TapMatchRefBoard b, string where)
        {
            var seen = new HashSet<int>(); int last = -1;
            for (int s = 0; s < b.StackCount; s++)
            {
                int icon = b.Tile(b.StackTile(s)).Icon;
                if (icon != last) { Check(seen.Add(icon), "Stack not grouped " + where); last = icon; }
            }
        }
        static int PlayPlan(TapMatchRefBoard b, string where)
        {
            int most = 0;
            foreach (int t in b.Plan)
            {
                Check(b.IsAccessible(t), "Plan tile covered " + where);
                var move = b.Tap(t);
                Check(move != null && !move.Lost, "Plan tap failed " + where);
                CheckGrouped(b, where);
                if (b.StackCount > most) most = b.StackCount;
            }
            Check(b.IsWon && b.Remaining == 0 && b.StackCount == 0, "Plan did not clear " + where);
            return most;
        }
        static Dictionary<int, int> BoardIcons(TapMatchRefBoard b)
        {
            var d = new Dictionary<int, int>();
            for (int i = 0; i < b.Count; i++) if (b.Tile(i).State == 0) { int c; d.TryGetValue(b.Tile(i).Icon, out c); d[b.Tile(i).Icon] = c + 1; }
            return d;
        }
        public static int Run(string levelText)
        {
            Check(TapMatchRefLevels.Load(levelText) == 521, "Expected 521 packaged layouts.");
            int maxTiles = 0, maxLayer = 0;
            for (int l = 1; l <= 521; l++)
            {
                var layout = TapMatchRefLevels.ForLevel(l);
                Check(layout.Count % 3 == 0 && layout.Count >= 18, "Layout " + l + " is not sets of three.");
                for (int i = 0; i < layout.Count; i++)
                {
                    Check(layout.X2[i] >= 0 && layout.X2[i] <= 17 && layout.Y4[i] >= 0 && layout.Y4[i] <= 43, "Layout " + l + " outside the 9 x 11 board.");
                    if (layout.Layer[i] > maxLayer) maxLayer = layout.Layer[i];
                }
                if (layout.Count > maxTiles) maxTiles = layout.Count;
            }
            Check(TapMatchRefLevels.ForLevel(1).Count == 18 && TapMatchRefLevels.ForLevel(1).Icons == 3, "Level 1 layout wrong.");
            Check(TapMatchRefLevels.ForLevel(7).Icons == 9 && TapMatchRefLevels.ForLevel(2).Count == 33, "Early layouts wrong.");
            Check(TapMatchRefLevels.LayoutIndexFor(521) == 520 && TapMatchRefLevels.LayoutIndexFor(522) == 100, "Level cycling wrong.");
            Check(TapMatchRefLevels.ChapterFor(1) == 1 && TapMatchRefLevels.ChapterFor(10) == 1 && TapMatchRefLevels.ChapterFor(11) == 2
                && TapMatchRefLevels.ChapterFor(520) == 13 && TapMatchRefLevels.ChapterFor(900) == 13, "Chapter mapping wrong.");
            Check(TapMatchRefLevels.CardSetFor(1).Length == 3 && TapMatchRefLevels.CardSetFor(7).Length == 9 && TapMatchRefLevels.CardSetFor(50).Length == 18, "Card sets wrong.");

            // Level 1: 4x3 base, 3x2 on top half a tile right: only the 6 top cards are open.
            var one = TapMatchRefBoard.Create(1, 1, 11);
            Check(one.Count == 18 && one.AccessibleCount == 6 && one.StackCount == 0 && one.AtStart, "Level 1 start wrong.");
            var set1 = new List<int>(TapMatchRefLevels.CardSetFor(1));
            for (int i = 0; i < one.Count; i++)
            {
                Check(set1.Contains(one.Tile(i).Icon), "Level 1 uses a card outside its set.");
                Check(one.IsAccessible(i) == (one.Tile(i).Layer == 1), "Level 1 cover wrong at " + i);
            }
            int covered = -1; for (int i = 0; i < one.Count; i++) if (!one.IsAccessible(i)) { covered = i; break; }
            Check(one.Tap(covered) == null, "Covered card was taken.");

            // Every level and tier: deterministic, clearable by its plan, never more than 6 held.
            var watch = new System.Diagnostics.Stopwatch(); watch.Start();
            int boards = 0, peak = 0;
            for (int tier = 0; tier <= 4; tier++)
                for (int l = 1; l <= 521; l++)
                {
                    var b = TapMatchRefBoard.Create(tier, l, l * 7919 + tier);
                    var icons = new Dictionary<int, int>();
                    for (int i = 0; i < b.Count; i++) { int c; icons.TryGetValue(b.Tile(i).Icon, out c); icons[b.Tile(i).Icon] = c + 1; }
                    foreach (var pair in icons) Check(pair.Value % 3 == 0, "Icon count not a set of three on level " + l);
                    Check(icons.Count <= TapMatchRefLevels.CardSetFor(l).Length, "Too many card kinds on level " + l);
                    int most = PlayPlan(b, "level " + l + " tier " + tier);
                    Check(most <= 6, "Plan filled the stack on level " + l);
                    if (most > peak) peak = most;
                    boards++;
                }
            watch.Stop();
            var again = TapMatchRefBoard.Create(2, 40, 123); var twin = TapMatchRefBoard.Create(2, 40, 123);
            for (int i = 0; i < again.Count; i++) Check(again.Tile(i).Icon == twin.Tile(i).Icon, "Deal is not deterministic.");
            Report += " boards=" + boards + " peakHeld=" + peak + " maxTiles=" + maxTiles + " layers=" + (maxLayer + 1) + " dealAndPlay=" + watch.ElapsedMilliseconds + "ms";

            // Sets of three clear; a different card joins its group.
            var b2 = TapMatchRefBoard.Create(1, 30, 5);
            var plan = b2.Plan;
            var m1 = b2.Tap(plan[0]);
            Check(m1 != null && m1.Slot == 0 && b2.StackCount == 1 && b2.Tile(plan[0]).State == 1, "First tap wrong.");
            Check(b2.CanUndo && b2.Undo() == plan[0] && b2.IsAccessible(plan[0]) && b2.StackCount == 0, "Back power failed.");
            int cleared = 0;
            foreach (int t in plan)
            {
                var m = b2.Tap(t);
                if (m.ClearedIcon >= 0)
                {
                    Check(m.Cleared.Length == 3 && b2.Tile(m.Cleared[0]).State == 2, "Set not cleared.");
                    foreach (int c in m.Cleared) Check(b2.Tile(c).Icon == m.ClearedIcon, "Cleared mixed cards.");
                    Check(!b2.CanUndo, "Undo allowed after a clear.");
                    cleared++;
                    if (cleared == 2) break;
                }
            }

            // Fill the stack with mismatched cards: loss at 7, then Save me returns 3.
            var lose = TapMatchRefBoard.Create(4, 300, 77);
            for (int guard = 0; guard < 400 && !lose.IsLost && !lose.IsWon; guard++)
            {
                int pick = -1, bestCount = 99;
                for (int i = 0; i < lose.Count; i++)
                {
                    if (!lose.IsAccessible(i)) continue;
                    int inStack = 0; for (int s = 0; s < lose.StackCount; s++) if (lose.Tile(lose.StackTile(s)).Icon == lose.Tile(i).Icon) inStack++;
                    if (inStack < bestCount) { bestCount = inStack; pick = i; }
                }
                if (pick < 0) break;
                lose.Tap(pick);
            }
            Check(lose.IsLost && lose.StackCount == 7, "Stack never filled.");
            int anyOpen = -1; for (int i = 0; i < lose.Count; i++) if (lose.IsAccessible(i)) { anyOpen = i; break; }
            Check(anyOpen < 0 || lose.Tap(anyOpen) == null, "Tap accepted after loss.");
            Check(!lose.CanUndo && !lose.CanSolve && !lose.CanShuffle, "Powers usable after loss.");
            var lostSave = lose.Save();
            var returned = lose.SaveMe();
            Check(returned.Length == 3 && lose.StackCount == 4 && !lose.IsLost && lose.SavesUsed == 1, "Save me did not return 3 cards.");
            int reopened = 0; foreach (int t in returned) { Check(lose.Tile(t).State == 0, "Returned card not back on the board."); if (lose.IsAccessible(t)) reopened++; }
            Check(reopened >= 1, "No returned card can be taken again.");
            var restoredLost = TapMatchRefBoard.FromSave(lostSave);
            Check(restoredLost.IsLost && restoredLost.StackCount == 7, "Lost state not saved.");

            // Solve power: completes the biggest started set, then clears a level alone.
            var solve = TapMatchRefBoard.Create(0, 20, 9);
            int first = solve.Plan[0];
            solve.Tap(first);
            var sm = solve.Solve();
            Check(sm != null && sm.Cleared.Length == 3 && Array.IndexOf(sm.Cleared, first) >= 0 && solve.StackCount == 0, "Solve did not finish the started set.");
            int solves = 0;
            while (!solve.IsWon && solves < 200) { Check(solve.Solve() != null, "Solve failed mid level."); solves++; }
            Check(solve.IsWon && solve.Remaining == 0 && !solve.CanSolve, "Solve alone did not clear the level.");

            // Shuffle power: same cards, new places, still clearable from the current stack.
            for (int seed = 1; seed <= 40; seed++)
            {
                var sh = TapMatchRefBoard.Create(seed % 5, 60 + seed * 7, seed);
                var p = sh.Plan;
                for (int k = 0; k < 4; k++) sh.Tap(p[k]);
                var before = BoardIcons(sh);
                Check(sh.Shuffle(seed * 31), "Shuffle refused.");
                var after = BoardIcons(sh);
                Check(before.Count == after.Count, "Shuffle changed the card kinds.");
                foreach (var pair in before) Check(after.ContainsKey(pair.Key) && after[pair.Key] == pair.Value, "Shuffle changed the card counts.");
                int most = 0;
                foreach (int t in sh.Plan)
                {
                    var m = sh.Tap(t);
                    Check(m != null && !m.Lost, "Shuffled plan failed.");
                    if (sh.StackCount > most) most = sh.StackCount;
                }
                Check(sh.IsWon && most <= 6, "Shuffled board not clearable.");
            }

            // Save round trip and restart.
            var saved = TapMatchRefBoard.Create(3, 150, 4);
            var sp = saved.Plan;
            for (int k = 0; k < 5; k++) saved.Tap(sp[k]);
            saved.Backs = 0;
            var copy = TapMatchRefBoard.FromSave(saved.Save());
            Check(copy.StackCount == saved.StackCount && copy.Moves == saved.Moves && copy.Backs == 0 && copy.Level == 150 && copy.Tier == 3, "Save lost state.");
            for (int i = 0; i < saved.Count; i++) Check(copy.Tile(i).Icon == saved.Tile(i).Icon && copy.Tile(i).State == saved.Tile(i).State, "Save lost a card.");
            for (int s = 0; s < saved.StackCount; s++) Check(copy.StackTile(s) == saved.StackTile(s), "Save lost the stack order.");
            Check(copy.AccessibleCount == saved.AccessibleCount, "Save lost covering.");
            copy.Restart();
            Check(copy.AtStart && copy.Backs == TapMatchRefBoard.PowersFor(3), "Restart failed.");
            var fresh = TapMatchRefBoard.Create(3, 150, 4);
            for (int i = 0; i < fresh.Count; i++) Check(copy.Tile(i).Icon == fresh.Tile(i).Icon, "Restart changed the deal.");
            PlayPlan(fresh, "restart");

            // Bad saves.
            var bad = TapMatchRefBoard.Create(1, 5, 1).Save(); bad.version = 1; Check(Rejects(bad), "Old version accepted.");
            bad = TapMatchRefBoard.Create(1, 5, 1).Save(); bad.stack = new[] { 0 }; Check(Rejects(bad), "Stack card still on board accepted.");
            bad = TapMatchRefBoard.Create(1, 5, 1).Save(); bad.tiles[3] = bad.tiles[3] == 2 ? 3 : 2; Check(Rejects(bad), "Broken set accepted.");
            bad = TapMatchRefBoard.Create(1, 5, 1).Save(); bad.tiles = new int[10]; Check(Rejects(bad), "Short tiles accepted.");
            Check(Rejects(null), "Null save accepted.");

            // Designed fallback layouts (used only when the packaged data is missing).
            for (int l = 1; l <= 60; l++)
            {
                var g = TapMatchRefLevels.Generated(l);
                Check(g.Count % 3 == 0 && g.Count >= 3, "Fallback layout " + l + " broken.");
                PlayPlan(TapMatchRefBoard.Create(l % 5, l, l, g), "fallback " + l);
            }
            Check(TapMatchRefBoard.PowersFor(0) == 3 && TapMatchRefBoard.PowersFor(4) == 1, "Power counts wrong.");
            return Assertions;
        }
    }
}
'@
Add-Type -TypeDefinition ($source + "`n" + $checks)
$watch = [Diagnostics.Stopwatch]::StartNew()
$count = [PocketArcade.Tests.TapMatchRefChecks]::Run($levelText)
Write-Output ("PASS: {0} Tap Match model assertions in {1:N2} seconds.{2} Layouts and rules from the original APK data; icon dealing is independently designed. Not original-app parity." -f $count, $watch.Elapsed.TotalSeconds, [PocketArcade.Tests.TapMatchRefChecks]::Report)
