$ErrorActionPreference = 'Stop'
# Compiles the reference Guess The Person model with Windows PowerShell's
# C# 5 compiler and checks the board (30 distinct characters, 24 questions
# in 7 categories as in the APK), choosing secrets, one question per turn,
# flipping (never the last card) with undo, pass, right / wrong guesses,
# the three bot tiers (APK AvoidBestChoices 2 / 1 / 0, MaxEliminations
# 12 / 13 / 15), friend games and save validation.
$projectRoot = Split-Path $PSScriptRoot -Parent
$source = Get-Content -Raw -LiteralPath (Join-Path $projectRoot 'Assets\Scripts\GuessPersonRefModels.cs')
$checks = @'
namespace PocketArcade.Tests
{
    using System;
    using System.Collections.Generic;
    public static class GuessPersonRefChecks
    {
        public static int Assertions, Games;
        public static double[] BotTurns = new double[3];
        public static int[] BotWins = new int[3];
        static void Check(bool value, string message) { Assertions++; if (!value) throw new Exception(message); }

        // A careful human: best splitting question, flips every inconsistent card, guesses at one.
        static bool HumanTurn(GuessPersonRefGame g, Random rng)
        {
            int p = g.Current;
            var cands = g.Candidates(p);
            if (cands.Count == 1) { g.Guess(cands[0]); return true; }
            int best = -1, bestSplit = -1;
            for (int q = 0; q < GuessPersonRefGame.QuestionCount; q++)
            {
                int yes = 0; foreach (int c in cands) if (GuessPersonRefGame.Matches(c, q)) yes++;
                int split = Math.Min(yes, cands.Count - yes);
                if (split > bestSplit) { bestSplit = split; best = q; }
            }
            bool answer;
            Check(g.Ask(best, out answer), "ask");
            Check(answer == GuessPersonRefGame.Matches(g.Secret(1 - p), best), "truthful answer");
            bool again; Check(!g.Ask(best, out again), "only one question per turn");
            foreach (int c in g.Inconsistent(p)) Check(g.Flip(c), "flip inconsistent card");
            if (g.Candidates(p).Count == 1) { g.Guess(g.Candidates(p)[0]); return true; }
            Check(g.Pass(), "pass");
            return false;
        }

        static void BotTurn(GuessPersonRefGame g, Random rng)
        {
            int guess = g.BotGuess(rng);
            if (guess >= 0) { g.Guess(guess); return; }
            bool answer; Check(g.Ask(g.BotQuestion(rng), out answer), "bot asks");
            var flips = g.BotFlips(rng);
            Check(flips.Count <= GuessPersonRefGame.MaxEliminationsPerQuestion[g.Tier], "bot flip cap");
            var truth = g.Secret(0);
            foreach (int c in flips) { Check(c != truth, "bot never flips the true answer"); Check(g.Flip(c), "bot flip"); }
            if (g.OpenCount(1) == 1) { for (int c = 0; c < 30; c++) if (g.IsOpen(1, c)) g.Guess(c); return; }
            Check(g.Pass(), "bot pass");
        }

        public static int Run()
        {
            var people = GuessPersonRefGame.People;
            Check(people.Length == 30 && GuessPersonRefGame.Columns * GuessPersonRefGame.Rows == 30, "30 cards, 5 x 6");
            Check(GuessPersonRefGame.QuestionCount == 24 && GuessPersonRefGame.QuestionText.Length == 24 && GuessPersonRefGame.OptionLabel.Length == 24, "24 questions");
            var keys = new HashSet<string>(); var names = new HashSet<string>(); int women = 0;
            foreach (var p in people)
            {
                Check(keys.Add(p.Gender + "," + p.Skin + "," + p.Eyes + "," + p.HairLength + "," + p.HairColor + "," + p.Accessories + "," + p.FacialHair), "distinct traits " + p.Name);
                Check(names.Add(p.Name), "distinct names");
                Check((p.HairLength == 0) == (p.HairColor < 0), "bald people have no hair colour");
                Check(p.Gender == 0 || p.FacialHair == 0, "facial hair only on men");
                Check(p.Accessories >= 0 && p.Accessories <= 7 && p.Skin >= 0 && p.Skin <= 2 && p.Eyes >= 0 && p.Eyes <= 3 && p.HairColor <= 4 && p.FacialHair <= 2, "trait ranges");
                if (p.Gender == 1) women++;
            }
            Check(women == 15, "15 women and 15 men");
            // every question splits the board
            for (int q = 0; q < 24; q++) { int yes = 0; for (int c = 0; c < 30; c++) if (GuessPersonRefGame.Matches(c, q)) yes++; Check(yes > 0 && yes < 30, "question " + q + " splits the board"); }
            // any two characters are told apart by some question
            for (int a = 0; a < 30; a++) for (int b = a + 1; b < 30; b++)
            {
                bool apart = false; for (int q = 0; q < 24 && !apart; q++) apart = GuessPersonRefGame.Matches(a, q) != GuessPersonRefGame.Matches(b, q);
                Check(apart, "questions separate " + a + " and " + b);
            }

            var rng = new Random(145);
            // rules of a turn
            {
                var g = new GuessPersonRefGame(1, true, 0, rng);
                Check(g.Phase == GuessPersonRefGame.Choose && g.Chooser == 0 && g.Secret(1) >= 0, "bot chose already");
                Check(!g.ChooseSecret(1, 3), "only the chooser picks");
                Check(g.ChooseSecret(0, 4) && g.Phase == GuessPersonRefGame.Play && g.Current == 0, "play starts");
                Check(!g.Flip(2), "no flipping before a question");
                Check(!g.Pass(), "no pass before a question");
                bool answer; Check(g.Ask(0, out answer), "ask");
                Check(g.Flip(2) && !g.IsOpen(0, 2) && g.CanUndo, "flip");
                Check(g.Undo() == 2 && g.IsOpen(0, 2), "undo flip");
                for (int c = 0; c < 29; c++) Check(g.Flip(c), "flip many");
                Check(!g.Flip(29) && g.OpenCount(0) == 1, "the last card stays");
                Check(g.Pass() && g.Current == 1 && !g.CanUndo, "pass");
                var save = new GuessPersonRefSave(); g.WriteTo(save);
                var copy = GuessPersonRefGame.FromSave(save);
                Check(copy.Current == 1 && copy.OpenCount(0) == 1 && copy.Secret(1) == g.Secret(1), "save round trip");
            }
            // right and wrong guesses
            {
                var g = new GuessPersonRefGame(0, true, 0, rng); g.ChooseSecret(0, 0);
                int other = (g.Secret(1) + 1) % 30;
                Check(g.Guess(other) && g.IsOver && g.Winner == 1, "wrong guess loses");
                var h = new GuessPersonRefGame(0, true, 0, rng); h.ChooseSecret(0, 0);
                Check(h.Guess(h.Secret(1)) && h.Winner == 0, "right guess wins");
                var s = new GuessPersonRefSave(); h.WriteTo(s); Check(GuessPersonRefGame.FromSave(s).Winner == 0, "finished save");
            }
            // full games vs every tier
            for (int tier = 0; tier < 3; tier++)
            {
                int games = 400; long turns = 0;
                for (int n = 0; n < games; n++)
                {
                    var g = new GuessPersonRefGame(tier, true, n % 2, rng);
                    g.ChooseSecret(0, rng.Next(30));
                    Check(g.Current == n % 2, "starter");
                    int guard = 0, botTurns = 0;
                    while (!g.IsOver && guard++ < 80)
                    {
                        if (g.IsBotTurn) { BotTurn(g, rng); botTurns++; }
                        else HumanTurn(g, rng);
                    }
                    Check(g.IsOver, "game ends");
                    if (g.Winner == 1) BotWins[tier]++;
                    turns += botTurns; Games++;
                }
                BotTurns[tier] = turns / (double)games;
            }
            Check(BotWins[2] >= BotWins[0], "hard bot wins at least as often as easy");
            // friend game: RED then BLUE choose
            {
                var g = new GuessPersonRefGame(0, false, 1, rng);
                Check(g.Chooser == 0 && g.ChooseSecret(0, 5) && g.Chooser == 1 && g.ChooseSecret(1, 6), "both choose");
                Check(g.Phase == GuessPersonRefGame.Play && g.Current == 1 && !g.IsBotTurn, "friend play, BLUE starts");
            }
            // invalid saves
            var live = new GuessPersonRefGame(2, true, 0, rng); live.ChooseSecret(0, 9); bool ans; live.Ask(3, out ans); live.Flip(1);
            string[] bad = { "version", "tier", "secret", "open all down", "flip on open card", "question", "history", "result" };
            for (int k = 0; k < bad.Length; k++)
            {
                var s = new GuessPersonRefSave(); live.WriteTo(s);
                if (k == 0) s.version = 2;
                if (k == 1) s.tier = 3;
                if (k == 2) s.secret[0] = 40;
                if (k == 3) for (int c = 0; c < 30; c++) s.open[c] = false;
                if (k == 4) s.flipsThisTurn = new[] { 2 };
                if (k == 5) s.lastQuestion = 30;
                if (k == 6) s.askedHistory = new[] { 250 };
                if (k == 7) { s.phase = 2; s.guessed = s.secret[1]; s.winner = 1; }
                bool rejected = false;
                try { GuessPersonRefGame.FromSave(s); } catch (ArgumentException) { rejected = true; }
                Check(rejected, "Invalid save accepted: " + bad[k]);
            }
            return Assertions;
        }
    }
}
'@
Add-Type -TypeDefinition ($source + "`n" + $checks)
$watch = [Diagnostics.Stopwatch]::StartNew()
$count = [PocketArcade.Tests.GuessPersonRefChecks]::Run()
$wins = [PocketArcade.Tests.GuessPersonRefChecks]::BotWins
$turns = [PocketArcade.Tests.GuessPersonRefChecks]::BotTurns
Write-Output ("Guess The Person: {0} games vs a careful player; bot wins easy {1}/400, medium {2}/400, hard {3}/400; bot turns {4:N1} / {5:N1} / {6:N1}." -f [PocketArcade.Tests.GuessPersonRefChecks]::Games, $wins[0], $wins[1], $wins[2], $turns[0], $turns[1], $turns[2])
Write-Output ("PASS: {0} guess the person model assertions in {1:N2} seconds. Independent characters and rules, not original-app parity." -f $count, $watch.Elapsed.TotalSeconds)
