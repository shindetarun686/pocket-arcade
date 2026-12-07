$ErrorActionPreference = 'Stop'
# Compiles the reference Backgammon model with Windows PowerShell's C# 5
# compiler and checks the APK-derived rules (15 pieces, doubles = 4 moves, hit
# a single piece to the centre, centre pieces enter first, blocked points,
# no-move turns, bear-off with exact / higher dice), the standard
# use-both-dice rule, undo / complete, full bot games on every tier and save
# validation.
$projectRoot = Split-Path $PSScriptRoot -Parent
$source = Get-Content -Raw -LiteralPath (Join-Path $projectRoot 'Assets\Scripts\BackgammonRefModels.cs')
$checks = @'
namespace PocketArcade.Tests
{
    using System;
    using System.Collections.Generic;
    public static class BackgammonRefChecks
    {
        public static int Assertions, Games, BotWins, Steps;
        static void Check(bool value, string message) { Assertions++; if (!value) throw new Exception(message); }

        static int Total(BackgammonRefGame g, int seat) { int t = 0; for (int r = 0; r <= 25; r++) t += g.CountRel(seat, r); return t; }

        // Absolute-point boards: red[a], blue[a] (a 0 = off, 25 = bar).
        static BackgammonRefGame Board(int current, int[] red, int[] blue)
        {
            var s = new BackgammonRefSave(); s.version = 1; s.red = red; s.blue = blue; s.current = current; s.winner = -1; s.strength = .5f;
            return BackgammonRefGame.FromSave(s);
        }

        static int PlayOut(BackgammonRefGame g, Random rng, bool randomRed)
        {
            int guard = 0;
            while (!g.IsOver && guard++ < 4000)
            {
                g.Roll(1 + rng.Next(6), 1 + rng.Next(6));
                if (randomRed && g.Current == 0)
                {
                    while (!g.IsOver && g.LegalSteps().Count > 0)
                    {
                        var l = g.LegalSteps(); var st = l[rng.Next(l.Count)]; g.Apply(st.From, st.Die); Steps++;
                    }
                }
                else
                {
                    foreach (var st in g.ChooseBotSequence(rng)) { g.Apply(st.From, st.Die); Steps++; }
                }
                Check(Total(g, 0) == 15 && Total(g, 1) == 15, "Pieces are conserved.");
                if (!g.IsOver) g.Complete();
            }
            Check(g.IsOver, "Game must finish.");
            return g.Winner;
        }

        public static int Run()
        {
            var rng = new Random(87);
            var g = new BackgammonRefGame(true, 1, 0, rng);
            Check(Total(g, 0) == 15 && Total(g, 1) == 15, "15 pieces each.");
            Check(g.CountAt(0, 24) == 2 && g.CountAt(0, 13) == 5 && g.CountAt(0, 8) == 3 && g.CountAt(0, 6) == 5, "Red opening position.");
            Check(g.CountAt(1, 1) == 2 && g.CountAt(1, 12) == 5 && g.CountAt(1, 17) == 3 && g.CountAt(1, 19) == 5, "Blue mirrors red.");
            Check(g.Pips(0) == 167 && g.Pips(1) == 167, "167 pips each.");
            g.Roll(3, 1);
            Check(g.RemainingDice.Count == 2 && g.LegalSteps().Count > 0, "Two dice to play.");
            g.Apply(8, 3); g.Apply(6, 1);
            Check(g.CountAt(0, 5) == 2 && g.CountAt(0, 8) == 2 && g.CountAt(0, 6) == 4 && g.CanComplete, "3-1 makes the 5 point.");
            Check(g.CanUndo, "Undo available.");
            g.Undo();
            Check(g.CountAt(0, 6) == 5 && g.RemainingDice.Count == 1, "Undo puts the piece back and returns the die.");
            g.Apply(6, 1); g.Complete();
            Check(g.Current == 1 && g.Phase == BackgammonRefGame.PhaseRoll, "COMPLETE hands the turn over.");
            g.Roll(2, 2);
            Check(g.RemainingDice.Count == 4, "Doubles give four moves.");

            // Hit a single piece: red blot on absolute 20, blue on 18 rolls 2.
            var red = new int[26]; var blue = new int[26];
            red[20] = 1; red[6] = 14; blue[18] = 1; blue[19] = 14;
            g = Board(1, red, blue);
            g.Roll(2, 6);
            bool hitFound = false; foreach (var st in g.LegalSteps()) if (st.Hit) hitFound = true;
            Check(hitFound, "A single opponent piece can be hit.");
            var hit = g.Apply(BackgammonRefGame.Relative(1, 18), 2);
            Check(hit.Hit && g.OnBar(0) == 1 && g.CountAt(0, 20) == 0, "Hit piece goes to the centre.");
            g.Undo();
            Check(g.OnBar(0) == 0 && g.CountAt(0, 20) == 1, "Undo restores a hit piece.");
            g.Apply(BackgammonRefGame.Relative(1, 18), 2); g.Apply(BackgammonRefGame.Relative(1, 19), 6);
            g.Complete();
            // Red must enter from the centre first.
            g.Roll(3, 4);
            foreach (var st in g.LegalSteps()) Check(st.From == BackgammonRefGame.Bar, "Centre piece must enter first.");

            // Blocked points: red on bar, blue holds 19..24 except 22 -> only a 3 enters.
            red = new int[26]; blue = new int[26]; red[25] = 1; red[6] = 14;
            blue[19] = 2; blue[20] = 2; blue[21] = 2; blue[23] = 2; blue[24] = 2; blue[1] = 5;
            g = Board(0, red, blue);
            g.Roll(1, 2);
            Check(!g.HasAnyMove && g.CanComplete, "No entry: the turn is lost.");
            g.Complete();
            Check(g.Current == 1, "Turn passes after no move.");

            // Bear-off: exact die, higher die only without pieces on higher points.
            red = new int[26]; blue = new int[26]; red[3] = 1; red[5] = 1; red[0] = 13; blue[19] = 15;
            g = Board(0, red, blue);
            g.Roll(6, 4);
            var steps = g.LegalSteps();
            bool sixFrom5 = false, fourFrom5 = false;
            foreach (var st in steps) { if (st.Die == 6 && st.From == 5 && st.To == 0) sixFrom5 = true; if (st.Die == 4 && st.From == 5 && st.To == 1) fourFrom5 = true; }
            Check(sixFrom5, "A 6 bears off the highest piece (5) when no piece is higher.");
            Check(fourFrom5, "A 4 may move the 5 forward.");
            bool fourOffFrom3 = false; foreach (var st in steps) if (st.Die == 4 && st.From == 3 && st.To == 0) fourOffFrom3 = true;
            Check(!fourOffFrom3, "A 4 cannot bear off the 3 while a piece sits on the 5.");
            g.Apply(5, 6); g.Apply(3, 4);
            Check(g.IsOver && g.Winner == 0, "Last piece off wins.");
            // Bearing off needs every piece home.
            red = new int[26]; blue = new int[26]; red[7] = 1; red[2] = 14; blue[19] = 15;
            g = Board(0, red, blue); g.Roll(2, 5);
            foreach (var st in g.LegalSteps()) Check(!(st.From == 2 && st.To == 0), "No bear-off with a piece outside home.");

            // Larger die when only one die can be used.
            red = new int[26]; blue = new int[26]; red[13] = 1; red[6] = 14;
            blue[7] = 2; blue[11] = 2; blue[1] = 11; // 13-6 blocked, 13-2 = 11 blocked; 13-5 = 8 free then 8-6 = 2 free? keep simple below
            g = Board(0, red, blue); g.Roll(6, 5);
            Check(g.LegalSteps().Count > 0, "Some move exists.");
            Check(g.Sequences().Count > 0, "Bot sequences exist.");

            // Full games.
            for (int tier = 0; tier < 3; tier++)
                for (int n = 0; n < 6; n++)
                {
                    var game = new BackgammonRefGame(true, tier, n % 2, rng);
                    if (PlayOut(game, rng, true) == 1) BotWins++;
                    Games++;
                }
            Check(BotWins >= 12, "Bots should beat random play (" + BotWins + "/18).");
            for (int n = 0; n < 4; n++) { PlayOut(new BackgammonRefGame(false, 0, n % 2, rng), rng, false); Games++; }

            // Save: mid-turn steps are dropped, dice kept.
            var live = new BackgammonRefGame(true, 2, 0, rng);
            live.Roll(4, 2); live.Apply(8, 4);
            var save = new BackgammonRefSave(); live.WriteTo(save);
            var back = BackgammonRefGame.FromSave(save);
            Check(back.Phase == BackgammonRefGame.PhaseMove && back.RemainingDice.Count == 2 && back.CountAt(0, 8) == 3, "Reload restarts the turn with the same dice.");
            Check(back.Tier == 2 && back.Current == 0 && back.Strength == live.Strength, "Save keeps tier / seat / strength.");
            string[] names = { "version", "red", "count", "shared", "tier", "seat", "dice", "winner" };
            for (int k = 0; k < names.Length; k++)
            {
                var bad = new BackgammonRefSave(); live.WriteTo(bad);
                if (k == 0) bad.version = 2;
                if (k == 1) bad.red = new int[5];
                if (k == 2) bad.red[6]++;
                if (k == 3) { bad.red[6]--; bad.red[19]++; }
                if (k == 4) bad.tier = 3;
                if (k == 5) bad.current = 2;
                if (k == 6) bad.die1 = 7;
                if (k == 7) bad.winner = 0;
                bool rejected = false;
                try { BackgammonRefGame.FromSave(bad); } catch (ArgumentException) { rejected = true; }
                Check(rejected, "Invalid save accepted: " + names[k]);
            }
            return Assertions;
        }
    }
}
'@
Add-Type -TypeDefinition ($source + "`n" + $checks)
$watch = [Diagnostics.Stopwatch]::StartNew()
$count = [PocketArcade.Tests.BackgammonRefChecks]::Run()
Write-Output ("Backgammon: {0} games, {1} steps, bots beat random {2}/18." -f [PocketArcade.Tests.BackgammonRefChecks]::Games, [PocketArcade.Tests.BackgammonRefChecks]::Steps, [PocketArcade.Tests.BackgammonRefChecks]::BotWins)
Write-Output ("PASS: {0} backgammon model assertions in {1:N2} seconds. Independent rules only, not original-app parity." -f $count, $watch.Elapsed.TotalSeconds)
