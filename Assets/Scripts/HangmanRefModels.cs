using System;
using System.Collections.Generic;

namespace PocketArcade
{
    // Saved Hangman word (save key "hangman.v2", one track per difficulty).
    // The legacy "hangman.v1" HangmanGame save is left untouched.
    [Serializable]
    public sealed class HangmanRefSave
    {
        public int version = 2;
        public int tier;
        public int seed;
        public string guessed;
        public int hintsUsed;
        public int extraLives;
        public bool resolved;
        // 0 = saved before the 2026-11-25 APK-settings pass (old budgets).
        public int rules;
    }

    public enum HangmanRefResult { Rejected, Correct, Wrong }

    // Hangman rules following the recordings (UIReview/specs-20261124/
    // 76_HANGMAN.md and 76_HANGMAN-failure.md, MEDIUM) and the APK Hangman
    // settings (76_HANGMAN prefab easy/medium/hardSettings): ten gallows
    // stages (post, beam, brace, rope, head, body, arm, arm, leg, leg) after
    // the base. A tier starts with StartStage stages drawn and lets
    // FreeWrong wrong letters draw nothing; every further wrong letter draws
    // one stage and the word is lost when the tenth is drawn. EASY 0 + 3
    // (13 wrong letters), MEDIUM 1 + 2 (11, recorded), HARD 2 + 0 (8). EASY
    // also shows one correct letter at the start of every word. Hints are a
    // persistent pool (StartHints, +1 every ExtraHintEvery solved words) kept
    // by the screen; a hint fills one correct letter. Tiers 3-4, the word
    // list and the offline "Save Me" (one more wrong letter) are
    // independently designed. Not the original word data or code.
    public sealed class HangmanRefGame
    {
        public const int Stages = 10;
        public const int Tiers = 5;
        public const int MaxExtraLives = 20;
        public const int RulesVersion = 2;
        public static readonly int[] TierStartStage = { 0, 1, 2, 3, 4 };
        public static readonly int[] TierFreeWrong = { 3, 2, 0, 0, 0 };
        public static readonly int[] TierMistakes = { 13, 11, 8, 7, 6 };
        // Budgets before the APK-settings pass, used to migrate old saves.
        public static readonly int[] OldTierMistakes = { 13, 11, 10, 9, 8 };
        public static readonly int[] TierStartLetters = { 1, 0, 0, 0, 0 };
        public static readonly int[] StartHints = { 2, 1, 1, 1, 1 };
        public static readonly int[] ExtraHintEvery = { 5, 6, 7, 7, 7 };
        public static readonly int[] TierMinLength = { 4, 5, 6, 7, 8 };
        public static readonly int[] TierMaxLength = { 6, 8, 9, 9, 9 };

        // Independently authored English vocabulary, 4 to 9 letters.
        public static readonly string[] Words = (
            "BIRD CAKE DOOR FISH GOLD HILL KITE LAMP MILK NEST PARK RAIN ROSE SHIP SNOW STAR TREE WIND WOLF FROG " +
            "DUCK LION BELL BOAT CORN DRUM FARM GIFT HAND JAZZ KING LEAF MOON PEAR QUIZ ROAD SAND TOWN VASE WAVE " +
            "APPLE BEACH BREAD CHAIR CLOUD DANCE EAGLE FLAME GRAPE HONEY HOUSE JUICE KOALA LEMON MAGIC NIGHT OCEAN " +
            "PIANO QUEEN RIVER SMILE TIGER UNCLE VOICE WATER ZEBRA CANDY BRUSH CROWN DREAM FIELD GHOST HEART IGLOO " +
            "LUCKY MOUSE NOVEL OLIVE PLANT ROBIN SHEEP TOAST TRAIN STORM SPOON CHESS " +
            "ANCHOR BASKET CANDLE DONKEY ENGINE FOREST GARDEN HAMMER ISLAND JUNGLE KITTEN LADDER MARKET NAPKIN " +
            "ORANGE PARROT RABBIT SADDLE TICKET VELVET WINDOW YELLOW ZIPPER BRIDGE CASTLE DINNER FLOWER GUITAR " +
            "HELMET JACKET LIZARD MIRROR PEPPER POCKET ROCKET SILVER SPIDER TURTLE WALRUS PLANET MUFFIN COOKIE " +
            "BALLOON BLANKET CAPTAIN CHICKEN DOLPHIN FEATHER GIRAFFE HARVEST KITCHEN LANTERN MONSTER OCTOPUS " +
            "PENGUIN PICTURE PYRAMID RAINBOW SHELTER TEACHER THUNDER TRUMPET VOLCANO WEATHER BICYCLE CABBAGE " +
            "COMPASS CRYSTAL DIAMOND FREEDOM JOURNEY LEOPARD MORNING OSTRICH PANCAKE PRINCESS SUNRISE TORNADO " +
            "ELEPHANT NOTEBOOK MUSHROOM AIRPLANE BACKPACK BIRTHDAY CHAMPION DINOSAUR FIREWORK FOOTBALL HEDGEHOG " +
            "HOSPITAL KANGAROO LANGUAGE MOUNTAIN PAINTING SANDWICH SKELETON SNOWBALL SUNLIGHT TREASURE UMBRELLA " +
            "VACATION ALPHABET BASEBALL BLUEBIRD CARNIVAL EXERCISE FESTIVAL FLAMINGO GOLDFISH HOMEWORK MAGAZINE " +
            "MIDNIGHT QUESTION SCORPION SEASHELL STARFISH SUITCASE TOMORROW TRIANGLE KEYBOARD PENKNIFE " +
            "BUTTERFLY CHOCOLATE PINEAPPLE WATERFALL DRAGONFLY ADVENTURE ASTRONAUT BLUEBERRY CROCODILE DETECTIVE " +
            "FIREPLACE HAMBURGER JELLYFISH MICROWAVE NEWSPAPER PARACHUTE SCARECROW SNOWFLAKE SUNFLOWER TELESCOPE " +
            "VEGETABLE CHAMELEON ORCHESTRA SPAGHETTI SUBMARINE TELEPHONE CARPENTER CLASSROOM HURRICANE LIGHTNING MARMALADE")
            .Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);

        private readonly bool[] _guessed = new bool[26];
        public int Seed { get; private set; }
        public int Tier { get; private set; }
        public string Word { get; private set; }
        public int HintsUsed { get; private set; }
        public int ExtraLives { get; private set; }
        // Presentation bookkeeping: the end of this word has been handled
        // (win celebrated, or loss confirmed with NO THANKS).
        public bool Resolved { get; private set; }

        public HangmanRefGame(int seed, int tier) : this(seed, tier, true) { }

        private HangmanRefGame(int seed, int tier, bool startLetters)
        {
            if (tier < 0 || tier >= Tiers) throw new ArgumentException("Hangman tier must be 0 through 4.");
            Seed = seed; Tier = tier; Word = ChooseWord(seed, tier);
            if (startLetters)
                for (int i = 0; i < TierStartLetters[tier]; i++) { char c = StartLetter(); if (c != '\0') _guessed[c - 'A'] = true; }
        }

        // A hidden letter chosen from the seed, never the last hidden letter.
        private char StartLetter()
        {
            var hidden = new List<char>();
            foreach (char c in Word) if (!HasGuessed(c) && !hidden.Contains(c)) hidden.Add(c);
            if (hidden.Count < 2) return '\0';
            return hidden[new Random(Seed ^ 0x2F6B).Next(hidden.Count)];
        }

        // A solved-word count that earns one more hint (APK extraHintEvery).
        public static bool EarnsHint(int tier, int solvedWords)
        {
            return tier >= 0 && tier < Tiers && solvedWords > 0 && solvedWords % ExtraHintEvery[tier] == 0;
        }

        public static List<string> Candidates(int tier)
        {
            var list = new List<string>();
            foreach (var word in Words)
                if (word.Length >= TierMinLength[tier] && word.Length <= TierMaxLength[tier]) list.Add(word);
            return list;
        }

        public static string ChooseWord(int seed, int tier)
        {
            var list = Candidates(tier);
            return list[new Random(seed).Next(list.Count)];
        }

        public int MistakeLimit { get { return TierMistakes[Tier] + ExtraLives; } }
        public int StartStage { get { return TierStartStage[Tier]; } }

        public bool HasGuessed(char letter)
        {
            letter = char.ToUpperInvariant(letter);
            return letter >= 'A' && letter <= 'Z' && _guessed[letter - 'A'];
        }

        public bool InWord(char letter) { return Word.IndexOf(char.ToUpperInvariant(letter)) >= 0; }
        public bool IsRevealed(int index) { return HasGuessed(Word[index]); }

        public int Mistakes
        {
            get { int n = 0; for (int i = 0; i < 26; i++) if (_guessed[i] && Word.IndexOf((char)('A' + i)) < 0) n++; return n; }
        }

        public bool IsWon
        {
            get { for (int i = 0; i < Word.Length; i++) if (!HasGuessed(Word[i])) return false; return true; }
        }

        public bool IsLost { get { return !IsWon && Mistakes >= MistakeLimit; } }
        public bool IsOver { get { return IsWon || IsLost; } }

        // Gallows stages drawn after the base (0..10; stage 0 is the post).
        // The tenth stage is drawn on the losing letter; wrong letters within
        // the free allowance draw nothing.
        public int StagesShown { get { return Math.Max(StartStage, Math.Min(Stages, Stages - (MistakeLimit - Mistakes))); } }

        public string Guessed
        {
            get { var chars = new List<char>(); for (int i = 0; i < 26; i++) if (_guessed[i]) chars.Add((char)('A' + i)); return new string(chars.ToArray()); }
        }

        public HangmanRefResult Guess(char letter)
        {
            letter = char.ToUpperInvariant(letter);
            if (IsOver || letter < 'A' || letter > 'Z' || _guessed[letter - 'A']) return HangmanRefResult.Rejected;
            _guessed[letter - 'A'] = true;
            return Word.IndexOf(letter) >= 0 ? HangmanRefResult.Correct : HangmanRefResult.Wrong;
        }

        // The letter of the first hidden slot, or '\0'.
        public char HintLetter()
        {
            if (IsOver) return '\0';
            for (int i = 0; i < Word.Length; i++) if (!HasGuessed(Word[i])) return Word[i];
            return '\0';
        }

        // Fills one correct letter (every occurrence). The pool and the
        // offline grant at zero are handled by the screen.
        public char UseHint()
        {
            if (IsOver) return '\0';
            char letter = HintLetter();
            if (letter == '\0') return '\0';
            _guessed[letter - 'A'] = true; HintsUsed++;
            return letter;
        }

        // Offline "Save Me": one more wrong letter is allowed, removing the last part.
        public bool SaveMe()
        {
            if (!IsLost || ExtraLives >= MaxExtraLives) return false;
            ExtraLives++;
            return true;
        }

        public bool MarkResolved()
        {
            if (!IsOver) return false;
            Resolved = true;
            return true;
        }

        public HangmanRefSave Save()
        {
            var save = new HangmanRefSave();
            save.tier = Tier; save.seed = Seed; save.guessed = Guessed; save.hintsUsed = HintsUsed;
            save.extraLives = ExtraLives; save.resolved = Resolved; save.rules = RulesVersion;
            return save;
        }

        public static HangmanRefGame FromSave(HangmanRefSave save)
        {
            if (save == null || save.version != 2) throw new ArgumentException("Invalid Hangman save version.");
            if (save.tier < 0 || save.tier >= Tiers) throw new ArgumentException("Invalid Hangman tier.");
            if (save.hintsUsed < 0 || save.hintsUsed > 26) throw new ArgumentException("Invalid Hangman hints.");
            bool old = save.rules < RulesVersion;
            if (save.extraLives < 0 || save.extraLives > MaxExtraLives + (old ? 0 : 4)) throw new ArgumentException("Invalid Hangman extra lives.");
            var letters = save.guessed ?? "";
            if (letters.Length > 26) throw new ArgumentException("Invalid Hangman letters.");
            // Saved letters already include any start letter.
            var game = new HangmanRefGame(save.seed, save.tier, false);
            foreach (char c in letters)
            {
                if (c < 'A' || c > 'Z' || game._guessed[c - 'A']) throw new ArgumentException("Invalid Hangman letters.");
                game._guessed[c - 'A'] = true;
            }
            // An older save keeps exactly the wrong letters it had left.
            int migrated = old ? Math.Max(0, OldTierMistakes[save.tier] - TierMistakes[save.tier]) : 0;
            game.HintsUsed = save.hintsUsed; game.ExtraLives = save.extraLives + migrated;
            int mistakes = game.Mistakes;
            if (mistakes > game.MistakeLimit || (mistakes == game.MistakeLimit && game.IsWon)) throw new ArgumentException("Invalid Hangman mistake count.");
            if (save.resolved && !game.IsOver) throw new ArgumentException("Unfinished Hangman word cannot be resolved.");
            game.Resolved = save.resolved;
            return game;
        }
    }
}
