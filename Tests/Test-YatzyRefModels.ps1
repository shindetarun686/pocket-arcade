$ErrorActionPreference = 'Stop'
# Compiles the reference Yatzy model with Windows PowerShell's C# 5 compiler
# and checks the APK-derived scoring (13 combos, 25 / 30 / 40 / 50, sums for
# 3x / 4x / chance, 35 bonus at 63, three rolls, keep dice, each combo once),
# the multiple-Yatzy bonus with joker placement, solo / versus / friend games
# on every tier and save validation.
$projectRoot = Split-Path $PSScriptRoot -Parent
$source = Get-Content -Raw -LiteralPath (Join-Path $projectRoot 'Assets\Scripts\YatzyRefModels.cs')
$checks = @'
namespace PocketArcade.Tests
{
    using System;
    using System.Collections.Generic;
    public static class YatzyRefChecks
    {
        public static int Assertions, Games, BotWins, SoloBest;
        public static long SoloTotal;
        static void Check(bool value, string message) { Assertions++; if (!value) throw new Exception(message); }

        static int PlayOut(YatzyRefGame g, Random rng, bool randomSeat0)
        {
            int guard = 0;
            while (!g.IsOver && guard++ < 200)
            {
                g.Roll(rng);
                if (randomSeat0 && g.Current == 0)
                {
                    if (g.CanRoll && rng.Next(2) == 0) { var keep = new bool[5]; for (int i = 0; i < 5; i++) keep[i] = rng.Next(2) == 0; g.SetHolds(keep); g.Roll(rng); }
                    var open = new List<int>(); for (int c = 0; c < 13; c++) if (g.Allowed(0, c, g.Dice)) open.Add(c);
                    bool b; g.Choose(open[rng.Next(open.Count)], out b);
                    continue;
                }
                while (true)
                {
                    bool[] keep; int combo;
                    if (g.BotPlan(rng, out keep, out combo)) { g.SetHolds(keep); g.Roll(rng); continue; }
                    bool b; g.Choose(combo, out b); break;
                }
            }
            Check(g.IsOver, "Game must finish.");
            for (int p = 0; p < g.Players; p++) for (int c = 0; c < 13; c++) Check(g.Used(p, c), "Every combo filled once.");
            return g.Result;
        }

        public static int Run()
        {
            var rng = new Random(71);
            Func<int[], int, int> raw = (d, c) => YatzyRefGame.RawScore(c, d);
            Check(raw(new[] { 1, 1, 3, 4, 1 }, 0) == 3 && raw(new[] { 6, 6, 6, 2, 6 }, 5) == 24, "Upper boxes sum their face.");
            Check(raw(new[] { 3, 3, 3, 2, 5 }, 6) == 16 && raw(new[] { 3, 3, 2, 2, 5 }, 6) == 0, "3 of a kind = sum of all dice.");
            Check(raw(new[] { 4, 4, 4, 4, 1 }, 7) == 17 && raw(new[] { 4, 4, 4, 1, 1 }, 7) == 0, "4 of a kind = sum of all dice.");
            Check(raw(new[] { 2, 2, 5, 5, 5 }, 8) == 25 && raw(new[] { 5, 5, 5, 5, 5 }, 8) == 0, "Full house 25 (3 + 2).");
            Check(raw(new[] { 1, 2, 3, 4, 6 }, 9) == 30 && raw(new[] { 3, 4, 5, 6, 6 }, 9) == 30 && raw(new[] { 1, 2, 3, 5, 6 }, 9) == 0, "Sequence of 4 = 30.");
            Check(raw(new[] { 2, 3, 4, 5, 6 }, 10) == 40 && raw(new[] { 1, 2, 3, 4, 6 }, 10) == 0, "Large straight 40.");
            Check(raw(new[] { 6, 6, 6, 6, 6 }, 11) == 50 && raw(new[] { 6, 6, 6, 6, 5 }, 11) == 0, "Five of a kind 50.");
            Check(raw(new[] { 6, 6, 1, 2, 5 }, 12) == 20, "Chance = sum.");

            var g = new YatzyRefGame(2, true, 1, true, 0);
            Check(g.CanRoll && !g.CanScore && g.RollsLeft == 3, "Turn starts with three rolls.");
            g.Roll(new[] { 6, 6, 2, 3, 6 });
            g.ToggleHold(0); g.ToggleHold(1); g.ToggleHold(4);
            g.Roll(new[] { 1, 1, 6, 6, 1 });
            Check(g.Die(0) == 6 && g.Die(2) == 6 && g.Die(3) == 6 && g.RollsLeft == 1, "Kept dice stay; others re-roll.");
            g.Roll(new[] { 1, 1, 6, 6, 1 });
            Check(!g.CanRoll, "No fourth roll.");
            bool bonus; int pts = g.Choose(YatzyRefGame.Yatzy, out bonus);
            Check(pts == 50 && !bonus && g.Current == 1, "Yatzy scores 50; turn passes.");
            g.Roll(new[] { 1, 2, 3, 4, 5 }); g.Choose(YatzyRefGame.LargeStraight, out bonus);
            Check(g.Round == 1 && g.Current == 0, "Round advances after both seats.");
            // Extra Yatzy: bonus 100 and joker placement (upper 4s open -> forced there).
            g.Roll(new[] { 4, 4, 4, 4, 4 });
            Check(g.JokerActive(0, g.Dice) && g.Allowed(0, 3, g.Dice) && !g.Allowed(0, YatzyRefGame.FullHouse, g.Dice), "Joker: matching upper box first.");
            pts = g.Choose(3, out bonus);
            Check(bonus && pts == 20 && g.YatzyBonus(0) == 100, "Extra Yatzy gives the 100 bonus.");
            g.Roll(new[] { 1, 1, 2, 2, 3 }); g.Choose(0, out bonus);
            g.Roll(new[] { 4, 4, 4, 4, 4 });
            Check(g.Allowed(0, YatzyRefGame.FullHouse, g.Dice) && g.ScoreFor(0, YatzyRefGame.FullHouse, g.Dice) == 25 && !g.Allowed(0, 1, g.Dice), "Joker: full value in lower boxes once the upper box is used.");
            Check(g.ScoreFor(0, YatzyRefGame.SmallStraight, g.Dice) == 30 && g.ScoreFor(0, YatzyRefGame.LargeStraight, g.Dice) == 40, "Joker straights.");
            // Multiple Yatzies off: a second Yatzy is just dice.
            var off = new YatzyRefGame(1, false, 0, false, 0);
            off.Roll(new[] { 2, 2, 2, 2, 2 }); off.Choose(YatzyRefGame.Yatzy, out bonus);
            off.Roll(new[] { 2, 2, 2, 2, 2 });
            Check(!off.JokerActive(0, off.Dice) && off.ScoreFor(0, YatzyRefGame.FullHouse, off.Dice) == 0, "No joker when multiple Yatzies is off.");
            off.Choose(YatzyRefGame.FullHouse, out bonus);
            Check(!bonus && off.YatzyBonus(0) == 0, "No bonus when multiple Yatzies is off.");
            // Upper bonus.
            var up = new YatzyRefGame(1, false, 0, true, 0);
            int[][] rolls = { new[] { 1, 1, 1, 2, 3 }, new[] { 2, 2, 2, 1, 3 }, new[] { 3, 3, 3, 1, 2 }, new[] { 4, 4, 4, 1, 2 }, new[] { 5, 5, 5, 1, 2 }, new[] { 6, 6, 6, 1, 2 } };
            for (int c = 0; c < 6; c++) { up.Roll(rolls[c]); up.Choose(c, out bonus); }
            Check(up.UpperSum(0) == 63 && up.HasUpperBonus(0) && up.Total(0) == 98, "63 on the upper section earns 35.");
            Check(up.Solo && up.Result == 0 && up.Round == 6, "Solo rounds count one turn each.");

            // Full games.
            for (int tier = 0; tier < 3; tier++)
                for (int n = 0; n < 5; n++)
                {
                    var game = new YatzyRefGame(2, true, tier, n % 2 == 0, n % 2);
                    if (PlayOut(game, rng, true) == 2) BotWins++;
                    Games++;
                }
            Check(BotWins >= 11, "Bots should beat random play (" + BotWins + "/15).");
            for (int n = 0; n < 6; n++)
            {
                var solo = new YatzyRefGame(1, false, 2, true, 0);
                PlayOut(solo, rng, false); Games++;
                SoloTotal += solo.Total(0); SoloBest = Math.Max(SoloBest, solo.Total(0));
            }
            Check(SoloTotal / 6 > 150, "Hard bot plan averages a sensible solo score (" + SoloTotal / 6 + ").");
            PlayOut(new YatzyRefGame(2, false, 0, true, 1), rng, false); Games++;

            // Save round trip and validation.
            var live = new YatzyRefGame(2, true, 2, true, 1);
            live.Roll(new[] { 1, 2, 3, 4, 5 }); live.Choose(YatzyRefGame.LargeStraight, out bonus);
            live.Roll(new[] { 6, 6, 6, 2, 2 }); live.ToggleHold(0);
            var save = new YatzyRefSave(); live.WriteTo(save);
            var back = YatzyRefGame.FromSave(save);
            Check(back.Current == 0 && back.RollsUsed == 1 && back.Held(0) && back.Score(1, YatzyRefGame.LargeStraight) == 40 && back.Tier == 2, "Save round trip.");
            string[] names = { "version", "players", "scores", "score", "turn", "bonus", "filled", "starter" };
            for (int k = 0; k < names.Length; k++)
            {
                var bad = new YatzyRefSave(); live.WriteTo(bad);
                if (k == 0) bad.version = 2;
                if (k == 1) bad.players = 3;
                if (k == 2) bad.scores = new int[3];
                if (k == 3) bad.scores[0] = 99;
                if (k == 4) bad.rollsUsed = 4;
                if (k == 5) bad.bonus[0] = 50;
                if (k == 6) bad.scores[2] = 6;
                if (k == 7) bad.starter = 0;
                bool rejected = false;
                try { YatzyRefGame.FromSave(bad); } catch (ArgumentException) { rejected = true; }
                Check(rejected, "Invalid save accepted: " + names[k]);
            }
            return Assertions;
        }
    }
}
'@
Add-Type -TypeDefinition ($source + "`n" + $checks)
$watch = [Diagnostics.Stopwatch]::StartNew()
$count = [PocketArcade.Tests.YatzyRefChecks]::Run()
Write-Output ("Yatzy: {0} games, bots beat random {1}/15, solo average {2}, best {3}." -f [PocketArcade.Tests.YatzyRefChecks]::Games, [PocketArcade.Tests.YatzyRefChecks]::BotWins, ([PocketArcade.Tests.YatzyRefChecks]::SoloTotal / 6), [PocketArcade.Tests.YatzyRefChecks]::SoloBest)
Write-Output ("PASS: {0} yatzy model assertions in {1:N2} seconds. Independent rules only, not original-app parity." -f $count, $watch.Elapsed.TotalSeconds)
