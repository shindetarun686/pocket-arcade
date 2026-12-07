using System;
using System.Collections.Generic;
using System.Linq;

namespace PocketArcade
{
    // Independently authored, deliberately bounded English vocabulary. Not the
    // original game's word data. Exact original dictionaries remain unknown.
    public static class ArcadeWords
    {
        public static readonly string[] FiveLetters = (
            "APPLE BEACH BERRY BIRDS BLACK BLEND BLOOM BOARD BRAIN BREAD BRICK BRING BROWN BRUSH BUILD CABIN CAMEL CANDY CHAIR CHARM CHASE CHESS CHIEF CHILD CHILL CLAIM CLASS CLEAN CLEAR CLIMB CLOCK CLOUD COAST COLOR CORAL COUNT COURT COVER CRANE CREAM CREEK CROWN DANCE DREAM DRESS DRINK DRIVE EARTH EIGHT ENJOY ENTRY EVERY FIELD FIRST FLAME FLASH FLEET FLOAT FLOOR FLOUR FOCUS FORCE FRAME FRESH FRONT FRUIT GIANT GLASS GLOBE GLORY GRACE GRAIN GRAPE GRASS GREAT GREEN GROUP GUESS GUIDE HAPPY HEART HONEY HORSE HOTEL HOUSE HUMAN IMAGE INDEX INPUT JELLY JOINT JUICE KNIFE KNOCK LABEL LARGE LASER LATER LAUGH LAYER LEARN LEMON LEVEL LIGHT LILAC LIMIT LOCAL LUCKY LUNCH MAGIC MAJOR MAPLE MATCH METAL MIGHT MINOR MODEL MONEY MONTH MOUSE MOUTH MOVIE MUSIC NIGHT NURSE OCEAN OLIVE ONION OPERA ORBIT OTHER PAINT PANEL PAPER PARTY PEACH PEARL PHASE PHONE PIANO PIECE PILOT PITCH PLACE PLAIN PLANE PLANT PLATE POINT POLAR POWER PRESS PRICE PRIDE PRINT PRIZE PROUD PULSE QUEEN QUICK QUIET RADIO RAISE REACH READY RIVER ROBIN ROUND ROUTE ROYAL SCALE SCENE SCORE SCOUT SENSE SEVEN SHADE SHAPE SHARE SHARK SHEEP SHEET SHELF SHINE SHIRT SHORE SHORT SIGHT SINCE SKILL SLICE SMALL SMART SMILE SNAKE SOLAR SOLID SOUND SOUTH SPACE SPARK SPEAK SPEED SPELL SPICE SPOON SPORT SPRAY STACK STAGE STAIR STAMP STAND START STATE STEAM STEEL STICK STONE STORE STORM STORY STRAW STRIP STUDY STYLE SUGAR SUNNY SUPER SWEET SWING TABLE TEACH THANK THEME THICK THING THINK THREE THROW TIGER TIMER TITLE TOAST TODAY TOOTH TOTAL TOUCH TOWER TRACK TRADE TRAIN TREAT TREND TRIAL TRICK TRUNK TRUST TULIP TWICE UNDER UNION UNITY VALUE VIDEO VISIT VOICE WATER WHEEL WHERE WHITE WHOLE WINDS WORLD WRITE WRONG YOUNG ZEBRA")
            .Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
        private static readonly HashSet<string> Dictionary = new HashSet<string>(FiveLetters, StringComparer.Ordinal);
        public static bool Contains(string word) { return word != null && Dictionary.Contains(word.ToUpperInvariant()); }
        public static string Choose(int seed) { return FiveLetters[new Random(seed).Next(FiveLetters.Length)]; }
    }

    public sealed class WordGuessGame
    {
        public const int MaxGuesses = 6;
        public readonly int GuessLimit;
        public readonly int Seed;
        public readonly string Target;
        private readonly List<string> _guesses = new List<string>();
        public string[] Guesses { get { return _guesses.ToArray(); } }
        public bool IsWon { get { return _guesses.Count > 0 && _guesses[_guesses.Count - 1] == Target; } }
        public bool IsOver { get { return IsWon || _guesses.Count >= GuessLimit; } }
        public WordGuessGame(int seed) : this(seed, MaxGuesses) { }
        public WordGuessGame(int seed, int guessLimit)
        {
            if (guessLimit < 3 || guessLimit > 8) throw new ArgumentException("Word attempts must be three through eight.");
            Seed = seed; GuessLimit = guessLimit; Target = ArcadeWords.Choose(seed);
        }
        public bool Submit(string word)
        {
            if (IsOver || !ArcadeWords.Contains(word)) return false;
            _guesses.Add(word.ToUpperInvariant());
            return true;
        }
        // Exact positions are consumed first, then unmatched occurrences. This
        // avoids giving repeated guessed letters more credit than the target has.
        public static int[] Feedback(string target, string guess)
        {
            if (target == null || guess == null || target.Length != 5 || guess.Length != 5 ||
                target.Any(c => c < 'A' || c > 'Z') || guess.Any(c => c < 'A' || c > 'Z'))
                throw new ArgumentException("Feedback requires five uppercase English letters.");
            var result = new int[5];
            var remaining = new int[26];
            for (var i = 0; i < 5; i++)
                if (target[i] == guess[i]) result[i] = 2;
                else remaining[target[i] - 'A']++;
            for (var i = 0; i < 5; i++)
                if (result[i] == 0 && remaining[guess[i] - 'A'] > 0)
                { result[i] = 1; remaining[guess[i] - 'A']--; }
            return result;
        }
        public void Restore(string[] guesses)
        {
            if (guesses == null || guesses.Length > GuessLimit) throw new ArgumentException("Invalid word save.");
            var check = new WordGuessGame(Seed, GuessLimit);
            foreach (var word in guesses) if (!check.Submit(word)) throw new ArgumentException("Invalid word transcript.");
            _guesses.Clear(); _guesses.AddRange(check._guesses);
        }
    }

    public sealed class HangmanGame
    {
        public const int MaxMistakes = 6;
        public readonly int MistakeLimit;
        public readonly int Seed;
        public readonly string Word;
        private readonly HashSet<char> _guessed = new HashSet<char>();
        public string Guessed { get { return new string(_guessed.OrderBy(c => c).ToArray()); } }
        public int Mistakes { get { return _guessed.Count(c => Word.IndexOf(c) < 0); } }
        public bool IsWon { get { return Word.All(c => _guessed.Contains(c)); } }
        public bool IsOver { get { return IsWon || Mistakes >= MistakeLimit; } }
        public string VisibleWord { get { return string.Join(" ", Word.Select(c => _guessed.Contains(c) ? c.ToString() : "_").ToArray()); } }
        public HangmanGame(int seed) : this(seed, MaxMistakes) { }
        public HangmanGame(int seed, int mistakeLimit)
        {
            if (mistakeLimit < 3 || mistakeLimit > 8) throw new ArgumentException("Hangman mistakes must be three through eight.");
            Seed = seed; MistakeLimit = mistakeLimit; Word = ArcadeWords.Choose(seed);
        }
        public bool HasGuessed(char letter) { return _guessed.Contains(char.ToUpperInvariant(letter)); }
        public bool Guess(char letter)
        {
            letter = char.ToUpperInvariant(letter);
            return !IsOver && letter >= 'A' && letter <= 'Z' && _guessed.Add(letter);
        }
        public void Restore(string letters)
        {
            if (letters == null || letters.Length > 26 || letters.Any(c => c < 'A' || c > 'Z') || letters.Distinct().Count() != letters.Length)
                throw new ArgumentException("Invalid hangman save.");
            var restored = new HashSet<char>(letters);
            var mistakes = restored.Count(c => Word.IndexOf(c) < 0);
            if (mistakes > MistakeLimit || (mistakes == MistakeLimit && Word.All(c => restored.Contains(c)))) throw new ArgumentException("Invalid mistake count.");
            _guessed.Clear(); foreach (var c in restored) _guessed.Add(c);
        }
    }

    public enum PatternInput { Rejected, Accepted, NextRound, Incorrect }

    public sealed class SoundMemoryGame
    {
        public readonly int Seed;
        public readonly int InitialLength;
        private readonly List<int> _pattern = new List<int>();
        private Random _random;
        public int[] Pattern { get { return _pattern.ToArray(); } }
        public int InputIndex { get; private set; }
        public int CompletedRounds { get { return _pattern.Count - InitialLength; } }
        public bool IsOver { get; private set; }
        public SoundMemoryGame(int seed) : this(seed, 1) { }
        public SoundMemoryGame(int seed, int initialLength)
        {
            if (initialLength < 1 || initialLength > 5) throw new ArgumentException("Initial pattern length must be one through five.");
            Seed = seed; InitialLength = initialLength; _random = new Random(seed);
            for (var i = 0; i < initialLength; i++) _pattern.Add(_random.Next(4));
        }
        public PatternInput Press(int pad)
        {
            if (IsOver || pad < 0 || pad > 3) return PatternInput.Rejected;
            if (_pattern[InputIndex] != pad) { IsOver = true; return PatternInput.Incorrect; }
            InputIndex++;
            if (InputIndex != _pattern.Count) return PatternInput.Accepted;
            _pattern.Add(_random.Next(4)); InputIndex = 0;
            return PatternInput.NextRound;
        }
        public void RestartRound() { if (!IsOver) InputIndex = 0; }
        public void Restore(int completedRounds, bool over)
        {
            if (completedRounds < 0 || completedRounds > 1000) throw new ArgumentException("Invalid pattern save.");
            // Reconstruct the deterministic sequence without accepting a saved
            // arbitrary pattern or consuming random values differently.
            _pattern.Clear();
            _random = new Random(Seed);
            for (var i = 0; i < InitialLength + completedRounds; i++) _pattern.Add(_random.Next(4));
            InputIndex = 0; IsOver = over;
        }
    }
}
