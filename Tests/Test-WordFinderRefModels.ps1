$ErrorActionPreference = 'Stop'
# Compiles the reference Word Finder model with Windows PowerShell's C# 5
# compiler and checks the level builder (every word spelled from the circle
# letters, crossword cells consistent, words cross and never touch side by
# side, grid at most 8 x 8, word counts per tier), the APK hint economy
# (3 / 2 / 1 start hints, +1 every 4 levels, 3 / 2 / 0 placed letters),
# submitting / repeating words, shuffle, completion and save validation.
$projectRoot = Split-Path $PSScriptRoot -Parent
$source = Get-Content -Raw -LiteralPath (Join-Path $projectRoot 'Assets\Scripts\WordFinderRefModels.cs')
$checks = @'
namespace PocketArcade.Tests
{
    using System;
    using System.Collections.Generic;
    public static class WordFinderRefChecks
    {
        public static int Assertions, Levels, MaxW, MaxH;
        static void Check(bool value, string message) { Assertions++; if (!value) throw new Exception(message); }

        static void CheckLevel(WordFinderRefLevel level, int tier, int number)
        {
            string tag = "tier " + tier + " level " + number + ": ";
            Check(level.Width >= 1 && level.Width <= WordFinderRefGame.MaxGrid && level.Height >= 1 && level.Height <= WordFinderRefGame.MaxGrid, tag + "grid size");
            MaxW = Math.Max(MaxW, level.Width); MaxH = Math.Max(MaxH, level.Height);
            Check(level.Letters.Length == WordFinderRefGame.LettersFor(tier, number), tag + "circle size");
            int[] min = { 3, 4, 5 }, max = { 5, 6, 8 };
            Check(level.Words.Count >= min[tier] && level.Words.Count <= max[tier], tag + "word count " + level.Words.Count);
            var dict = new HashSet<string>(WordFinderRefGame.Dictionary);
            var counts = new int[26]; foreach (char c in level.Letters) counts[c - 'A']++;
            var owner = new int[level.Cells.Length];
            var seen = new HashSet<string>();
            for (int i = 0; i < level.Words.Count; i++)
            {
                var w = level.Words[i];
                Check(seen.Add(w.Text), tag + "duplicate word");
                Check(dict.Contains(w.Text), tag + "word not in list " + w.Text);
                Check(w.Text.Length >= 3, tag + "short word");
                var left = (int[])counts.Clone(); foreach (char c in w.Text) Check(--left[c - 'A'] >= 0, tag + "word not spelled from the circle " + w.Text);
                int ex = w.Down ? w.X : w.X + w.Text.Length - 1, ey = w.Down ? w.Y + w.Text.Length - 1 : w.Y;
                Check(w.X >= 0 && w.Y >= 0 && ex < level.Width && ey < level.Height, tag + "word outside the grid");
                for (int k = 0; k < w.Text.Length; k++) { int c = w.Cell(k, level.Width); Check(level.Cells[c] == w.Text[k], tag + "cell letter"); owner[c]++; }
                // the cells just before and after the word are empty
                int bx = w.Down ? w.X : w.X - 1, by = w.Down ? w.Y - 1 : w.Y, ax = w.Down ? w.X : ex + 1, ay = w.Down ? ey + 1 : w.Y;
                if (bx >= 0 && by >= 0) Check(level.Cells[by * level.Width + bx] == '\0', tag + "word extended before");
                if (ax < level.Width && ay < level.Height) Check(level.Cells[ay * level.Width + ax] == '\0', tag + "word extended after");
                if (i > 0) { bool crosses = false; for (int k = 0; k < w.Text.Length; k++) crosses |= owner[w.Cell(k, level.Width)] > 1; }
            }
            int tiles = 0; for (int c = 0; c < level.Cells.Length; c++) { if (level.Cells[c] != '\0') { tiles++; Check(owner[c] >= 1, tag + "orphan tile"); } }
            Check(tiles == level.TileCount, tag + "tile count");
            // every word shares a tile with another (connected crossword)
            for (int i = 0; i < level.Words.Count && level.Words.Count > 1; i++)
            {
                var w = level.Words[i]; bool shares = false;
                for (int k = 0; k < w.Text.Length; k++) shares |= owner[w.Cell(k, level.Width)] > 1;
                Check(shares, tag + "isolated word " + w.Text);
            }
            // no two parallel words touch side by side: every 2x2 block has at most 3 tiles
            for (int y = 0; y + 1 < level.Height; y++)
                for (int x = 0; x + 1 < level.Width; x++)
                {
                    int n = 0;
                    if (level.Cells[y * level.Width + x] != '\0') n++; if (level.Cells[y * level.Width + x + 1] != '\0') n++;
                    if (level.Cells[(y + 1) * level.Width + x] != '\0') n++; if (level.Cells[(y + 1) * level.Width + x + 1] != '\0') n++;
                    Check(n < 4, tag + "2x2 block of tiles");
                }
        }

        public static int Run()
        {
            for (int tier = 0; tier < 3; tier++)
                for (int level = 1; level <= 90; level++)
                {
                    var built = WordFinderRefGame.BuildLevel(tier, level);
                    CheckLevel(built, tier, level); Levels++;
                    Check(ReferenceEquals(built, WordFinderRefGame.BuildLevel(tier, level)), "level cache");
                }
            // consecutive levels differ
            for (int tier = 0; tier < 3; tier++)
                Check(WordFinderRefGame.BuildLevel(tier, 1).Letters != WordFinderRefGame.BuildLevel(tier, 2).Letters, "levels repeat");

            var rng = new Random(75);
            for (int tier = 0; tier < 3; tier++)
            {
                int hints = WordFinderRefGame.StartHints[tier];
                Check(hints == new[] { 3, 2, 1 }[tier], "start hints");
                for (int level = 1; level <= 12; level++)
                {
                    var g = new WordFinderRefGame(tier, level, hints);
                    int revealed = 0; for (int c = 0; c < g.Board.Cells.Length; c++) if (g.IsRevealed(c)) revealed++;
                    Check(revealed <= WordFinderRefGame.StartPlacedHints[tier] + 0 || g.FoundCount > 0, "placed letters at level start");
                    if (tier == 2) Check(revealed == 0, "hard places no letters");
                    else Check(revealed == WordFinderRefGame.StartPlacedHints[tier], "placed letters " + revealed);
                    Check(g.Hints == hints, "placed letters do not spend hints");
                    int idx;
                    Check(g.Submit("ZZ", out idx) == WordFinderRefGame.TooShort, "short word");
                    Check(g.Submit("QQQQ", out idx) == WordFinderRefGame.Invalid, "unknown word");
                    // wheel letters are a permutation of the base word
                    var letters = new char[g.Board.Letters.Length]; for (int s = 0; s < letters.Length; s++) letters[s] = g.WheelLetter(s);
                    Array.Sort(letters); var baseSorted = g.Board.Letters.ToCharArray(); Array.Sort(baseSorted);
                    Check(new string(letters) == new string(baseSorted), "wheel letters");
                    var wheelBefore = g.Wheel; g.Shuffle(rng);
                    bool changed = false; var after = g.Wheel; for (int s = 0; s < after.Length; s++) changed |= after[s] != wheelBefore[s];
                    Check(changed, "shuffle changes the order");
                    // one hint
                    if (g.Hints > 0)
                    {
                        int cell; List<int> done; int before = g.Hints;
                        Check(g.UseHint(out cell, out done) && g.Hints == before - 1 && g.IsRevealed(cell), "hint reveals a tile");
                    }
                    // save round trip mid-level
                    var save = new WordFinderRefSave(); g.WriteTo(save);
                    var copy = WordFinderRefGame.FromSave(save);
                    Check(copy.Level == g.Level && copy.Hints == g.Hints && copy.FoundCount == g.FoundCount, "save round trip");
                    string word; int guard = 0;
                    while ((word = g.FirstMissingWord()) != null && guard++ < 20)
                    {
                        int[] slots = g.SlotsFor(word);
                        Check(slots != null && g.Spell(slots) == word, "word spelled from slots");
                        Check(g.Submit(g.Spell(slots), out idx) == WordFinderRefGame.NewWord && g.IsFound(idx), "word found");
                        Check(g.Submit(word, out idx) == WordFinderRefGame.Repeated, "repeat flagged");
                    }
                    Check(g.IsComplete, "level complete");
                    for (int c = 0; c < g.Board.Cells.Length; c++) if (g.Board.Cells[c] != '\0') Check(g.IsRevealed(c), "all tiles shown");
                    int next = g.HintsForNextLevel();
                    Check(next == g.Hints + (level % 4 == 0 ? 1 : 0), "extra hint every 4 levels");
                    copy.WriteTo(save);
                    hints = next;
                }
            }

            // a word revealed entirely by hints counts as found
            {
                var g = new WordFinderRefGame(2, 3, 200); int cell; List<int> done; int guard = 0; int auto = 0;
                while (!g.IsComplete && guard++ < 200) { Check(g.UseHint(out cell, out done), "hint available"); auto += done.Count; }
                Check(g.IsComplete && auto == g.Board.Words.Count, "hints alone complete the level");
                Check(!g.UseHint(out cell, out done), "no hint after completion");
            }

            // invalid saves
            var live = new WordFinderRefGame(1, 5, 2); var good = new WordFinderRefSave(); live.WriteTo(good);
            string[] names = { "version", "tier", "level", "hints", "found length", "revealed length", "wheel duplicate", "wheel length", "found hidden" };
            for (int k = 0; k < names.Length; k++)
            {
                var bad = new WordFinderRefSave(); live.WriteTo(bad);
                if (k == 0) bad.version = 2;
                if (k == 1) bad.tier = 3;
                if (k == 2) bad.level = 0;
                if (k == 3) bad.hints = -1;
                if (k == 4) bad.found = new bool[1];
                if (k == 5) bad.revealed = new bool[1];
                if (k == 6) bad.wheel[0] = bad.wheel[1];
                if (k == 7) bad.wheel = new int[1];
                if (k == 8) { for (int i = 0; i < bad.revealed.Length; i++) bad.revealed[i] = false; bad.found[0] = true; }
                bool rejected = false;
                try { WordFinderRefGame.FromSave(bad); } catch (ArgumentException) { rejected = true; }
                Check(rejected, "Invalid save accepted: " + names[k]);
            }
            return Assertions;
        }
    }
}
'@
Add-Type -TypeDefinition ($source + "`n" + $checks)
$watch = [Diagnostics.Stopwatch]::StartNew()
$count = [PocketArcade.Tests.WordFinderRefChecks]::Run()
Write-Output ("Word Finder: {0} levels checked, largest grid {1} x {2}, {3} words in the list." -f [PocketArcade.Tests.WordFinderRefChecks]::Levels, [PocketArcade.Tests.WordFinderRefChecks]::MaxW, [PocketArcade.Tests.WordFinderRefChecks]::MaxH, [PocketArcade.WordFinderRefGame]::Dictionary.Length)
Write-Output ("PASS: {0} word finder model assertions in {1:N2} seconds. Independent rules and word list, not original-app parity." -f $count, $watch.Elapsed.TotalSeconds)
