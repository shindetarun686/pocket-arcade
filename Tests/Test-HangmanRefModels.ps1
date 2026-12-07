$ErrorActionPreference = 'Stop'
# Compiles the recorded-rules Hangman model with Windows PowerShell's C# 5
# compiler (same as the other model suites) and checks words, the mistake
# budget (APK settings: EASY start stage 0 + 3 free, MEDIUM 1 + 2 (recorded:
# lost on the 11th wrong letter), HARD 2 + 0), the EASY start letter, the hint
# pool rules, the offline Save Me, saves and the migration of older saves.
$projectRoot = Split-Path $PSScriptRoot -Parent
$source = Get-Content -Raw -LiteralPath (Join-Path $projectRoot 'Assets\Scripts\HangmanRefModels.cs')
$checks = @'
namespace PocketArcade.Tests
{
    using System;
    public static class HangmanRefChecks
    {
        public static int Assertions;
        static void Check(bool value, string message) { Assertions++; if (!value) throw new Exception(message); }

        static char Wrong(HangmanRefGame game)
        {
            for (char c = 'A'; c <= 'Z'; c++) if (!game.InWord(c) && !game.HasGuessed(c)) return c;
            return '\0';
        }

        public static int Run()
        {
            // Word list: A-Z only, lengths 4-9, enough words per tier.
            foreach (var word in HangmanRefGame.Words)
            {
                Check(word.Length >= 4 && word.Length <= 9, "Word length out of range: " + word);
                foreach (char c in word) Check(c >= 'A' && c <= 'Z', "Word has a non A-Z letter: " + word);
            }
            for (int tier = 0; tier < HangmanRefGame.Tiers; tier++)
                Check(HangmanRefGame.Candidates(tier).Count >= 20, "Too few words for tier " + tier);

            // Generation: deterministic, tier length bounds.
            for (int tier = 0; tier < HangmanRefGame.Tiers; tier++)
            for (int seed = 0; seed < 60; seed++)
            {
                var game = new HangmanRefGame(seed * 7919 + tier, tier);
                Check(game.Word == new HangmanRefGame(seed * 7919 + tier, tier).Word, "Word choice is not deterministic.");
                Check(game.Word.Length >= HangmanRefGame.TierMinLength[tier] && game.Word.Length <= HangmanRefGame.TierMaxLength[tier], "Word length outside tier.");
                Check(!game.IsOver && game.Mistakes == 0 && game.HintsUsed == 0, "Fresh word state wrong.");
                int shown = 0; foreach (char c in game.Word) if (game.HasGuessed(c)) shown++;
                Check(game.Guessed.Length == HangmanRefGame.TierStartLetters[tier] && (shown > 0) == (tier == 0), "EASY shows one correct letter at the start, other tiers none.");
                Check(game.StagesShown == HangmanRefGame.TierStartStage[tier], "Start stage wrong for tier " + tier);
                Check(HangmanRefGame.TierMistakes[tier] == HangmanRefGame.TierFreeWrong[tier] + HangmanRefGame.Stages - HangmanRefGame.TierStartStage[tier], "Budget must be free + remaining stages.");
            }
            Check(HangmanRefGame.TierMistakes[1] == 11, "MEDIUM must lose on the 11th wrong letter (recording).");
            Check(HangmanRefGame.TierMistakes[0] == 13 && HangmanRefGame.TierMistakes[2] == 8, "EASY 13 / HARD 8 (APK startStage + numWrongLettersToGiveAtStartOfEachLevel).");
            Check(HangmanRefGame.StartHints[0] == 2 && HangmanRefGame.StartHints[1] == 1 && HangmanRefGame.StartHints[2] == 1, "APK startNumHints 2 / 1 / 1.");
            Check(HangmanRefGame.ExtraHintEvery[0] == 5 && HangmanRefGame.ExtraHintEvery[1] == 6 && HangmanRefGame.ExtraHintEvery[2] == 7, "APK extraHintEvery 5 / 6 / 7.");
            for (int solved = 0; solved <= 30; solved++)
                Check(HangmanRefGame.EarnsHint(1, solved) == (solved > 0 && solved % 6 == 0), "MEDIUM earns a hint every 6 solved words.");

            // MEDIUM budget: post present, two free wrong letters, then one stage per wrong letter, lost on the 11th.
            var medium = new HangmanRefGame(12345, 1);
            Check(medium.StagesShown == 1, "MEDIUM starts with base and post only.");
            int[] expectedStages = { 1, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10 };
            for (int i = 0; i < 11; i++)
            {
                char w = Wrong(medium);
                Check(medium.Guess(w) == HangmanRefResult.Wrong, "Wrong letter not reported.");
                Check(medium.StagesShown == expectedStages[i], "Stages after wrong " + (i + 1) + " = " + medium.StagesShown);
                Check(medium.IsLost == (i == 10), "Loss must happen exactly on the 11th wrong letter.");
            }
            Check(medium.Guess(medium.Word[0]) == HangmanRefResult.Rejected, "No guesses after a loss.");
            Check(medium.UseHint() == '\0', "No hint after a loss.");

            // EASY: nothing but the base at first, three free wrong letters, then the post.
            var easy = new HangmanRefGame(2024, 0);
            Check(easy.StagesShown == 0, "EASY starts with the base only.");
            for (int i = 0; i < 4; i++) easy.Guess(Wrong(easy));
            Check(easy.StagesShown == 1 && !easy.IsLost, "EASY draws the post on the fourth wrong letter.");
            // HARD: post and beam at first, every wrong letter draws.
            var hard = new HangmanRefGame(2025, 2);
            Check(hard.StagesShown == 2, "HARD starts with post and beam.");
            hard.Guess(Wrong(hard));
            Check(hard.StagesShown == 3, "HARD draws on the first wrong letter.");

            // Save Me: one more wrong letter allowed, last stage removed.
            Check(medium.SaveMe() && !medium.IsLost && medium.StagesShown == 9 && medium.MistakeLimit == 12, "Save Me must remove the last stage.");
            Check(!medium.SaveMe(), "Save Me only applies to a lost word.");
            Check(medium.Guess(Wrong(medium)) == HangmanRefResult.Wrong && medium.IsLost && medium.StagesShown == 10, "Next wrong letter loses again.");

            // Correct letters reveal every occurrence; repeated letters rejected.
            var win = new HangmanRefGame(777, 2);
            char first = win.Word[0];
            Check(win.Guess(first) == HangmanRefResult.Correct, "Correct letter not reported.");
            for (int i = 0; i < win.Word.Length; i++) Check(win.IsRevealed(i) == (win.Word[i] == first), "Reveal must cover every occurrence.");
            Check(win.Guess(first) == HangmanRefResult.Rejected && win.Guess('1') == HangmanRefResult.Rejected, "Repeat/invalid letters must be rejected.");
            Check(win.Guess(char.ToLowerInvariant(win.Word[win.Word.Length - 1])) != HangmanRefResult.Wrong, "Lower case letters are accepted.");

            // Hint fills the first hidden slot; the pool (not the word) limits it,
            // so a second hint in the same word works (offline video grant at 0).
            char hinted = win.HintLetter();
            Check(hinted != '\0' && !win.HasGuessed(hinted), "Hint letter must be hidden.");
            Check(win.UseHint() == hinted && win.HasGuessed(hinted) && win.HintsUsed == 1, "Hint must reveal and count.");
            char second = win.HintLetter();
            if (second != '\0') Check(win.UseHint() == second && win.HintsUsed == 2, "A second hint in the same word must work.");
            foreach (char c in win.Word) win.Guess(c);
            Check(win.IsWon && win.IsOver && !win.IsLost && win.Mistakes == 0, "Word must be solved.");
            Check(win.MarkResolved() && win.Resolved, "Solved word can be resolved.");
            Check(!new HangmanRefGame(1, 0).MarkResolved(), "Unfinished word cannot be resolved.");

            // Tier budgets: parts start where the allowance demands.
            for (int tier = 0; tier < HangmanRefGame.Tiers; tier++)
            {
                var g = new HangmanRefGame(99 + tier, tier);
                int wrong = 0;
                while (!g.IsLost) { g.Guess(Wrong(g)); wrong++; }
                Check(wrong == HangmanRefGame.TierMistakes[tier] && g.StagesShown == HangmanRefGame.Stages, "Tier " + tier + " loss count wrong.");
            }

            // Saves round-trip.
            var saved = new HangmanRefGame(4242, 3);
            saved.Guess(saved.Word[1]); saved.Guess(Wrong(saved)); saved.UseHint();
            var copy = HangmanRefGame.FromSave(saved.Save());
            Check(copy.Word == saved.Word && copy.Guessed == saved.Guessed && copy.HintsUsed == saved.HintsUsed && copy.Mistakes == saved.Mistakes && copy.Tier == 3, "Save round trip.");
            var lost = new HangmanRefGame(5, 1); while (!lost.IsLost) lost.Guess(Wrong(lost)); lost.SaveMe();
            var lostCopy = HangmanRefGame.FromSave(lost.Save());
            Check(lostCopy.ExtraLives == 1 && lostCopy.MistakeLimit == 12 && !lostCopy.IsLost, "Extra life must persist.");
            var easySaved = new HangmanRefGame(77, 0); easySaved.Guess(Wrong(easySaved));
            var easyCopy = HangmanRefGame.FromSave(easySaved.Save());
            Check(easyCopy.Guessed == easySaved.Guessed && easyCopy.Mistakes == 1, "EASY start letter must not be applied twice on load.");

            // Saves written before this pass (rules 0) keep the wrong letters they had left.
            var oldHard = new HangmanRefGame(808, 2);
            string nine = ""; for (char c = 'A'; c <= 'Z' && nine.Length < 9; c++) if (!oldHard.InWord(c)) nine += c;
            var oldSave = oldHard.Save(); oldSave.rules = 0; oldSave.extraLives = 0; oldSave.guessed = nine;
            var migrated = HangmanRefGame.FromSave(oldSave);
            Check(!migrated.IsLost && migrated.MistakeLimit == 10 && migrated.Mistakes == 9 && migrated.ExtraLives == 2, "Old HARD save (limit 10) must keep one wrong letter left.");
            migrated.Guess(Wrong(migrated));
            Check(migrated.IsLost && migrated.StagesShown == 10, "Old HARD save loses on its old 10th wrong letter.");
            var remigrated = HangmanRefGame.FromSave(migrated.Save());
            Check(remigrated.IsLost && remigrated.ExtraLives == 2, "A migrated save round-trips.");
            var oldMedium = new HangmanRefGame(809, 1).Save(); oldMedium.rules = 0;
            Check(HangmanRefGame.FromSave(oldMedium).ExtraLives == 0, "MEDIUM budget did not change.");

            // Invalid saves are rejected.
            string[] names = { "version", "tier", "letters", "duplicate", "hints", "extra", "too many mistakes", "resolved early", "null", "hints over 26", "old extra" };
            for (int k = 0; k < names.Length; k++)
            {
                var bad = new HangmanRefGame(31, 1).Save();
                if (k == 0) bad.version = 1;
                if (k == 1) bad.tier = 5;
                if (k == 2) bad.guessed = "a1";
                if (k == 3) bad.guessed = "AA";
                if (k == 4) bad.hintsUsed = -1;
                if (k == 5) bad.extraLives = -1;
                if (k == 6) { var g = new HangmanRefGame(31, 1); string s = ""; for (char c = 'A'; c <= 'Z'; c++) if (!g.InWord(c)) s += c; bad.guessed = s; }
                if (k == 7) bad.resolved = true;
                if (k == 8) bad = null;
                if (k == 9) bad.hintsUsed = 27;
                if (k == 10) { bad.rules = 0; bad.extraLives = 21; }
                bool rejected = false;
                try { HangmanRefGame.FromSave(bad); } catch (ArgumentException) { rejected = true; }
                Check(rejected, "Invalid save accepted: " + names[k]);
            }
            return Assertions;
        }
    }
}
'@
Add-Type -TypeDefinition ($source + "`n" + $checks)
$count = [PocketArcade.Tests.HangmanRefChecks]::Run()
Write-Output ("PASS: {0} hangman model assertions. APK settings + recordings; words and Save Me independent." -f $count)
