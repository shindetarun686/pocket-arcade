$ErrorActionPreference = 'Stop'
$projectRoot = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$wordSource = Get-Content -Raw -LiteralPath (Join-Path $projectRoot 'Assets\Scripts\WordGameModels.cs')
$logicSource = Get-Content -Raw -LiteralPath (Join-Path $projectRoot 'Assets\Scripts\LogicPuzzleModels.cs')
$checks = @'
namespace PocketArcade.Tests
{
    public static class ReferenceWordLogicDifficulties
    {
        private static int _checks;
        private static void Check(bool value, string message) { ++_checks; if (!value) throw new System.Exception(message); }
        private static void Reject(System.Action action, string message)
        {
            bool rejected = false;
            try { action(); } catch (System.ArgumentException) { rejected = true; }
            Check(rejected, message);
        }
        public static int Run()
        {
            int[] attempts = { 8, 6, 5, 4, 3 }, areas = { 3, 6, 9, 12, 15 };
            for (int difficulty = 0; difficulty < 5; difficulty++) for (int seed = 0; seed < 40; seed++)
            {
                var word = new WordGuessGame(seed, attempts[difficulty]);
                string wrong = word.Target == "APPLE" ? "BEACH" : "APPLE";
                for (int n = 0; n < word.GuessLimit; n++) Check(word.Submit(wrong), "A legal word attempt was rejected early.");
                Check(word.IsOver && !word.IsWon && word.Guesses.Length == attempts[difficulty], "Word attempt limit was ignored.");
                Check(!word.Submit(word.Target), "A finished word game accepted another attempt.");
                var restoredWord = new WordGuessGame(seed, attempts[difficulty]); restoredWord.Restore(word.Guesses);
                Check(restoredWord.IsOver && restoredWord.Guesses.Length == word.Guesses.Length, "Word mode restore changed.");
                var hangman = new HangmanGame(seed, attempts[difficulty]);
                for (char letter = 'A'; letter <= 'Z' && !hangman.IsOver; letter++) if (hangman.Word.IndexOf(letter) < 0) Check(hangman.Guess(letter), "Hangman rejected a legal mistake.");
                Check(hangman.IsOver && hangman.Mistakes == attempts[difficulty], "Hangman difficulty was ignored.");
                var restoredHangman = new HangmanGame(seed, attempts[difficulty]); restoredHangman.Restore(hangman.Guessed);
                Check(restoredHangman.IsOver && restoredHangman.Mistakes == hangman.Mistakes, "Hangman mode restore changed.");
                var sound = new SoundMemoryGame(seed, difficulty + 1);
                Check(sound.Pattern.Length == difficulty + 1 && sound.CompletedRounds == 0, "Simon initial length/rounds wrong.");
                for (int round = 0; round < 8; round++)
                {
                    var pattern = sound.Pattern;
                    for (int n = 0; n < pattern.Length; n++) Check(sound.Press(pattern[n]) == (n == pattern.Length - 1 ? PatternInput.NextRound : PatternInput.Accepted), "Simon progression changed.");
                    var restored = new SoundMemoryGame(seed, difficulty + 1); restored.Restore(sound.CompletedRounds, false);
                    Check(System.Linq.Enumerable.SequenceEqual(restored.Pattern, sound.Pattern), "Simon selected length was lost on restore.");
                }
                var pointer = new PointerBoard(seed, 4 + difficulty);
                Check(pointer.Remaining == (4 + difficulty) * (4 + difficulty), "Pointer mode size wrong.");
                foreach (int cell in pointer.InitialSolution()) Check(pointer.Remove(cell), "Pointer selected grid was not solvable.");
                Check(pointer.IsSolved, "Pointer solution failed.");
                var maze = new MazePaintBoard(seed, difficulty);
                Check(maze.InitialSolution().Length == (difficulty == 0 ? 3 : difficulty == 4 ? 7 : difficulty + 4), "Maze selected solution band wrong.");
                Check(maze.FloorCount == (difficulty == 0 ? 9 : 17), "Maze selected density wrong.");
                foreach (int direction in maze.InitialSolution()) Check(maze.Move(direction), "Selected maze solution failed.");
                Check(maze.IsSolved, "Selected maze did not finish.");
                var mazeCopy = MazePaintBoard.FromSave(maze.Save());
                Check(mazeCopy.IsSolved && mazeCopy.GenerationDifficulty == difficulty, "Maze selected mode lost on restore.");
                for (int n = 0; n < 49; n++) Check(maze.IsFloor(n) == mazeCopy.IsFloor(n), "Maze regenerated a different floor.");
                int petGivens = System.Math.Max(0, 3 - difficulty);
                var pets = new PetdokuBoard(seed, petGivens);
                Check(pets.GivenCount == petGivens && pets.CountSolutions(2) == 1, "Pet assistance/uniqueness wrong.");
                int given = -1, count = 0; var solution = pets.Solution();
                for (int n = 0; n < 25; n++) if (pets.IsGiven(n)) { given = n; count++; Check(pets.Mark(n) == 1 && !pets.Cycle(n) && !pets.SetMark(n, 0), "A given pet was mutable."); }
                Check(count == pets.GivenCount, "Wrong given-pet inventory.");
                for (int row = 0; row < 5; row++) if (!pets.IsGiven(row * 5 + solution[row])) Check(pets.SetMark(row * 5 + solution[row], 1), "A correct pet could not be placed.");
                Check(pets.IsSolved, "Selected Petdoku did not solve.");
                var petCopy = PetdokuBoard.FromSave(pets.Save()); Check(petCopy.IsSolved && petCopy.GivenCount == pets.GivenCount, "Pet givens lost on restore.");
                if (given >= 0) { var bad = pets.Save(); bad.marks[given] = 0; Reject(() => PetdokuBoard.FromSave(bad), "Modified given accepted."); }
                var shikaku = new ShikakuBoard(seed, areas[difficulty]);
                Check(shikaku.PartitionMaxArea == areas[difficulty] && shikaku.CountSolutions(2) == 1, "Shikaku mode/uniqueness wrong.");
                for (int n = 0; n < 36; n++) Check(shikaku.Clue(n) <= areas[difficulty], "Shikaku exceeded its selected rectangle size.");
                for (int steps = 0; !shikaku.IsSolved && steps < 36; steps++)
                {
                    int a, b, wrongCell;
                    Check(shikaku.Hint(out a, out b, out wrongCell) && shikaku.PlaceRectangle(a, b), "Selected Shikaku did not have a legal solution step.");
                }
                Check(shikaku.IsSolved, "Selected Shikaku did not solve.");
                var rectCopy = ShikakuBoard.FromSave(shikaku.Save());
                Check(rectCopy.IsSolved && rectCopy.PartitionMaxArea == areas[difficulty], "Shikaku selected generation lost on restore.");
            }
            // Legacy constructors and version-one saves retain the former game.
            Check(new WordGuessGame(1).GuessLimit == 6 && new HangmanGame(1).MistakeLimit == 6, "Legacy word limits changed.");
            Check(new SoundMemoryGame(1).InitialLength == 1, "Legacy Simon start changed.");
            var legacyMaze = new MazePaintBoard(19); var legacyMazeCopy = MazePaintBoard.FromSave(legacyMaze.Save());
            Check(legacyMaze.Save().version == 1 && legacyMazeCopy.GenerationDifficulty == -1, "Legacy maze version changed.");
            for (int n = 0; n < 49; n++) Check(legacyMaze.IsFloor(n) == legacyMazeCopy.IsFloor(n), "Legacy maze topology changed.");
            Check(PetdokuBoard.FromSave(new PetdokuBoard(19).Save()).GivenCount == 0, "Legacy pets gained givens.");
            Check(ShikakuBoard.FromSave(new ShikakuBoard(19).Save()).PartitionMaxArea == 8, "Legacy rectangle generation changed.");
            Reject(() => new WordGuessGame(1, 2), "Invalid word limit accepted.");
            Reject(() => new HangmanGame(1, 9), "Invalid hangman limit accepted.");
            Reject(() => new SoundMemoryGame(1, 0), "Invalid Simon initial pattern accepted.");
            Reject(() => new MazePaintBoard(1, 5), "Invalid maze mode accepted.");
            Reject(() => new PetdokuBoard(1, 4), "Invalid pet given count accepted.");
            Reject(() => new ShikakuBoard(1, 1), "Invalid rectangle limit accepted.");
            return _checks;
        }
    }
}
'@
$source = "using System;`nusing System.Collections.Generic;`nusing System.Linq;`n" +
    ($wordSource -replace '(?m)^using [^;]+;\r?\n', '') + "`n" +
    ($logicSource -replace '(?m)^using [^;]+;\r?\n', '') + "`n" + $checks
Add-Type -TypeDefinition $source -Language CSharp
$count = [PocketArcade.Tests.ReferenceWordLogicDifficulties]::Run()
Write-Output "PASS: $count reference difficulty assertions across seven games and five modes, including legacy saves. Independent implementations, not original-app parity."
