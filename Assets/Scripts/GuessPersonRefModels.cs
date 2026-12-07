using System;
using System.Collections.Generic;

namespace PocketArcade
{
    // Guess The Person (145_GUESS_THE_PERSON) rules, reimplemented
    // independently from the APK's serialized data
    // (UIReview/apk-ui-analysis-20261130/145_GUESS_THE_PERSON.md). C# 5 only.
    //   [D] a board of 30 character cards (5 x 6) per player; traits gender
    //       (2), skin tone (3), eye colour (4), hair length (bald / short /
    //       long), hair colour (5), accessories as flags (glasses 1,
    //       headwear 2, jewellery 4; "none" asked as an inverted question),
    //       facial hair (none / moustache / beard); 24 yes/no questions in
    //       seven category buttons; each player first picks a secret
    //       character; one question per turn, then the player flips cards
    //       down (the last card cannot be flipped), an undo button, then
    //       pass or guess; the first to guess the other's character wins;
    //       three bot tiers with AvoidBestChoices 2 / 1 / 0,
    //       MaxEliminationsPerQuestion 12 / 13 / 15 and selectCurrentTier
    //       probabilities (base 0.15-0.30 / 0.18-0.35 / 0.25-0.40, increment
    //       0.12 / 0.14 / 0.18); bot delays question 2.0 s, first flip 1.5 s,
    //       0.5 s per flip, pass 2.0 s.
    //   [I] our own 30 characters, names and question wording; a wrong guess
    //       loses at once; how AvoidBestChoices / MaxEliminations / the
    //       probabilities drive the bot (below, read as question focus);
    //       min/maxProbabilityDistance are unused [?]; passing needs a question.
    public sealed class GuessPersonRefPerson
    {
        public readonly string Name;
        public readonly int Gender, Skin, Eyes, HairLength, HairColor, Accessories, FacialHair;
        public GuessPersonRefPerson(string name, int gender, int skin, int eyes, int hairLength, int hairColor, int accessories, int facialHair)
        {
            Name = name; Gender = gender; Skin = skin; Eyes = eyes; HairLength = hairLength; HairColor = hairColor; Accessories = accessories; FacialHair = facialHair;
        }
    }

    [Serializable]
    public sealed class GuessPersonRefSave
    {
        public int version;
        public int tier;
        public bool vsBot = true;
        public int phase;            // 0 choose, 1 play, 2 over
        public int[] secret;         // per player, -1 = not chosen
        public bool[] open;          // 2 x 30: card still standing on that player's board
        public int current;
        public int starter;
        public bool asked;
        public int lastQuestion = -1;
        public bool lastAnswer;
        public int[] flipsThisTurn;
        public int winner = -1;
        public int guessed = -1;
        public int[] askedHistory;   // per question asked: player * 100 + question
        public float botFocus;
        public int turns;
        public bool counted;
        public int nextStarter;
        public int youWins, botWins, redWins, blueWins;
    }

    public sealed class GuessPersonRefGame
    {
        public const int Cards = 30, Columns = 5, Rows = 6, Tiers = 3;
        public const int Choose = 0, Play = 1, Over = 2;
        public const int Gender = 0, Skin = 1, Eyes = 2, HairLength = 3, HairColor = 4, Accessories = 5, FacialHair = 6;
        public static readonly string[] CategoryNames = { "Gender", "Skin", "Eyes", "Hair", "Hair colour", "Accessories", "Facial hair" };

        // Our own characters (names and trait combinations independent of the APK).
        public static readonly GuessPersonRefPerson[] People =
        {
            new GuessPersonRefPerson("Ada", 1, 1, 1, 2, 4, 4, 0),
            new GuessPersonRefPerson("Bea", 1, 1, 0, 2, 0, 5, 0),
            new GuessPersonRefPerson("Cleo", 1, 1, 3, 1, 0, 0, 0),
            new GuessPersonRefPerson("Dina", 1, 2, 2, 1, 3, 1, 0),
            new GuessPersonRefPerson("Eva", 1, 0, 0, 1, 2, 3, 0),
            new GuessPersonRefPerson("Fay", 1, 2, 3, 1, 4, 1, 0),
            new GuessPersonRefPerson("Gina", 1, 2, 3, 2, 4, 2, 0),
            new GuessPersonRefPerson("Hana", 1, 0, 1, 2, 0, 0, 0),
            new GuessPersonRefPerson("Iris", 1, 1, 1, 1, 3, 0, 0),
            new GuessPersonRefPerson("June", 1, 0, 0, 2, 1, 4, 0),
            new GuessPersonRefPerson("Kira", 1, 2, 0, 1, 0, 1, 0),
            new GuessPersonRefPerson("Lena", 1, 0, 2, 2, 1, 0, 0),
            new GuessPersonRefPerson("Maya", 1, 2, 1, 2, 2, 2, 0),
            new GuessPersonRefPerson("Nell", 1, 0, 3, 2, 2, 6, 0),
            new GuessPersonRefPerson("Opal", 1, 1, 2, 1, 1, 4, 0),
            new GuessPersonRefPerson("Abe", 0, 1, 2, 1, 3, 0, 0),
            new GuessPersonRefPerson("Bram", 0, 2, 3, 0, -1, 1, 0),
            new GuessPersonRefPerson("Carl", 0, 2, 3, 2, 2, 2, 2),
            new GuessPersonRefPerson("Dev", 0, 1, 1, 1, 4, 3, 2),
            new GuessPersonRefPerson("Eli", 0, 1, 1, 0, -1, 1, 0),
            new GuessPersonRefPerson("Finn", 0, 1, 3, 1, 1, 2, 2),
            new GuessPersonRefPerson("Gus", 0, 1, 1, 1, 3, 0, 2),
            new GuessPersonRefPerson("Hugo", 0, 0, 3, 1, 4, 5, 0),
            new GuessPersonRefPerson("Ivan", 0, 0, 2, 2, 3, 2, 1),
            new GuessPersonRefPerson("Joel", 0, 2, 0, 0, -1, 1, 1),
            new GuessPersonRefPerson("Kai", 0, 2, 0, 1, 2, 0, 0),
            new GuessPersonRefPerson("Leo", 0, 0, 0, 2, 0, 0, 2),
            new GuessPersonRefPerson("Max", 0, 2, 2, 1, 4, 0, 0),
            new GuessPersonRefPerson("Ned", 0, 0, 1, 1, 1, 4, 1),
            new GuessPersonRefPerson("Omar", 0, 0, 2, 0, -1, 0, 1),
        };

        // 24 questions: {category, option}; wording is ours.
        public static readonly int[,] Questions =
        {
            { Gender, 0 }, { Gender, 1 },
            { Skin, 1 }, { Skin, 0 }, { Skin, 2 },
            { Eyes, 0 }, { Eyes, 1 }, { Eyes, 2 }, { Eyes, 3 },
            { HairLength, 0 }, { HairLength, 1 }, { HairLength, 2 },
            { HairColor, 0 }, { HairColor, 1 }, { HairColor, 2 }, { HairColor, 3 }, { HairColor, 4 },
            { Accessories, 0 }, { Accessories, 1 }, { Accessories, 2 }, { Accessories, 4 },
            { FacialHair, 0 }, { FacialHair, 1 }, { FacialHair, 2 },
        };
        public static readonly string[] QuestionText =
        {
            "Is your person a man?", "Is your person a woman?",
            "Does your person have light skin?", "Does your person have tan skin?", "Does your person have dark brown skin?",
            "Are their eyes blue?", "Are their eyes green?", "Are their eyes brown?", "Are their eyes black?",
            "Is your person bald?", "Is their hair short?", "Is their hair long?",
            "Is their hair brown?", "Is their hair black?", "Is their hair blond?", "Is their hair white?", "Is their hair red?",
            "Do they wear any accessories?", "Do they wear glasses?", "Do they wear a hat?", "Do they wear jewellery?",
            "Are they clean-shaven?", "Do they have a moustache?", "Do they have a beard?",
        };
        public static readonly string[] OptionLabel =
        {
            "Man", "Woman", "Light", "Tan", "Dark", "Blue", "Green", "Brown", "Black", "Bald", "Short", "Long",
            "Brown", "Black", "Blond", "White", "Red", "Any", "Glasses", "Hat", "Jewellery", "None", "Moustache", "Beard",
        };
        public static int QuestionCount { get { return Questions.GetLength(0); } }

        // [D] bot settings per tier.
        public static readonly int[] AvoidBestChoices = { 2, 1, 0 };
        public static readonly int[] MaxEliminationsPerQuestion = { 12, 13, 15 };
        public static readonly float[] FocusBaseMin = { .15f, .18f, .25f }, FocusBaseMax = { .3f, .35f, .4f }, FocusIncrement = { .12f, .14f, .18f };
        public const float BotQuestionDelay = 2f, BotFirstFlipDelay = 1.5f, BotFlipDelay = .5f, BotPassDelay = 2f;   // [D]

        private readonly int[] _secret = { -1, -1 };
        private readonly bool[][] _open = { new bool[Cards], new bool[Cards] };
        private readonly List<int> _flips = new List<int>();
        private readonly List<int> _history = new List<int>();
        private int _tier, _phase, _current, _starter, _lastQuestion = -1, _winner = -1, _guessed = -1, _turns;
        private bool _vsBot, _asked, _lastAnswer;
        private float _botFocus;

        public int Tier { get { return _tier; } }
        public bool VsBot { get { return _vsBot; } }
        public int Phase { get { return _phase; } }
        public int Current { get { return _current; } }
        public int Starter { get { return _starter; } }
        public bool Asked { get { return _asked; } }
        public int LastQuestion { get { return _lastQuestion; } }
        public bool LastAnswer { get { return _lastAnswer; } }
        public int Winner { get { return _winner; } }
        public int Guessed { get { return _guessed; } }
        public int Turns { get { return _turns; } }
        public bool IsOver { get { return _phase == Over; } }
        public bool IsBotTurn { get { return _vsBot && _phase == Play && _current == 1; } }
        public int Secret(int player) { return _secret[player]; }
        public bool IsOpen(int player, int card) { return _open[player][card]; }
        public int OpenCount(int player) { int n = 0; foreach (bool b in _open[player]) if (b) n++; return n; }
        public bool CanUndo { get { return _phase == Play && _flips.Count > 0; } }
        public int FlipsThisTurn { get { return _flips.Count; } }

        public static int ClampTier(int tier) { return Math.Max(0, Math.Min(Tiers - 1, tier)); }

        public GuessPersonRefGame(int tier, bool vsBot, int starter, Random random)
        {
            _tier = ClampTier(tier); _vsBot = vsBot; _starter = starter == 1 ? 1 : 0; _current = _starter;
            for (int p = 0; p < 2; p++) for (int c = 0; c < Cards; c++) _open[p][c] = true;
            _botFocus = FocusBaseMin[_tier] + (float)random.NextDouble() * (FocusBaseMax[_tier] - FocusBaseMin[_tier]);
            if (_vsBot) _secret[1] = random.Next(Cards);
            // RED (the player vs the bot) chooses first; BLUE chooses next in friend games.
            _current = 0;
        }

        private GuessPersonRefGame() { }

        // ---- traits ----

        public static bool Matches(int card, int question)
        {
            var p = People[card];
            int category = Questions[question, 0], option = Questions[question, 1];
            switch (category)
            {
                case Gender: return p.Gender == option;
                case Skin: return p.Skin == option;
                case Eyes: return p.Eyes == option;
                case HairLength: return p.HairLength == option;
                case HairColor: return p.HairColor == option;
                case Accessories: return option == 0 ? p.Accessories != 0 : (p.Accessories & option) != 0;
                default: return p.FacialHair == option;
            }
        }

        // ---- choosing ----

        // The player who still needs a secret (friend: RED then BLUE), or -1.
        public int Chooser { get { if (_phase != Choose) return -1; if (_secret[0] < 0) return 0; if (_secret[1] < 0) return 1; return -1; } }

        public bool ChooseSecret(int player, int card)
        {
            if (_phase != Choose || player != Chooser || card < 0 || card >= Cards) return false;
            _secret[player] = card;
            if (_secret[0] >= 0 && _secret[1] >= 0) { _phase = Play; _current = _starter; _turns = 1; }
            return true;
        }

        // ---- a turn ----

        public bool Ask(int question, out bool answer)
        {
            answer = false;
            if (_phase != Play || _asked || question < 0 || question >= QuestionCount) return false;
            answer = Matches(_secret[1 - _current], question);
            _asked = true; _lastQuestion = question; _lastAnswer = answer;
            _history.Add(_current * 100 + question);
            return true;
        }

        public bool CanFlip(int card)
        {
            return _phase == Play && _asked && card >= 0 && card < Cards && _open[_current][card] && OpenCount(_current) > 1;
        }

        public bool Flip(int card)
        {
            if (!CanFlip(card)) return false;
            _open[_current][card] = false; _flips.Add(card);
            return true;
        }

        public int Undo()
        {
            if (!CanUndo) return -1;
            int card = _flips[_flips.Count - 1]; _flips.RemoveAt(_flips.Count - 1);
            _open[_current][card] = true;
            return card;
        }

        public bool CanPass { get { return _phase == Play && _asked; } }

        public bool Pass()
        {
            if (!CanPass) return false;
            _current = 1 - _current; _asked = false; _flips.Clear(); _turns++;
            return true;
        }

        // Guess at any point of the own turn; a wrong guess loses [I].
        public bool Guess(int card)
        {
            if (_phase != Play || card < 0 || card >= Cards) return false;
            _guessed = card;
            _winner = card == _secret[1 - _current] ? _current : 1 - _current;
            _phase = Over;
            return true;
        }

        // Cards on the current player's board that disagree with an answer received so far.
        public List<int> Inconsistent(int player)
        {
            var result = new List<int>();
            for (int c = 0; c < Cards; c++)
            {
                if (!_open[player][c]) continue;
                foreach (int h in _history)
                {
                    if (h / 100 != player) continue;
                    int q = h % 100;
                    if (Matches(c, q) != Matches(_secret[1 - player], q)) { result.Add(c); break; }
                }
            }
            return result;
        }

        // Cards that still agree with every answer (the true candidates).
        public List<int> Candidates(int player)
        {
            var bad = Inconsistent(player); var list = new List<int>();
            for (int c = 0; c < Cards; c++) if (_open[player][c] && !bad.Contains(c)) list.Add(c);
            return list;
        }

        // ---- bot ----

        // [I] Questions ranked by how evenly they split the bot's candidates.
        // With the tier's focus chance (APK selectCurrentTier* base min..max,
        // growing by the increment after every question) the bot asks its best
        // allowed question, skipping its AvoidBestChoices best ones while more
        // remain; otherwise it asks a weaker useful question.
        public int BotQuestion(Random random)
        {
            // The bot reasons from the cards still standing on its board, so
            // cards it has not flipped yet (MaxEliminationsPerQuestion) still count.
            var candidates = new List<int>();
            for (int c = 0; c < Cards; c++) if (_open[1][c]) candidates.Add(c);
            var scored = new List<KeyValuePair<int, int>>();
            for (int q = 0; q < QuestionCount; q++)
            {
                bool askedBefore = false;
                foreach (int h in _history) if (h == 100 + q) askedBefore = true;
                if (askedBefore) continue;
                int yes = 0; foreach (int c in candidates) if (Matches(c, q)) yes++;
                int split = Math.Min(yes, candidates.Count - yes);
                if (split == 0) continue;
                scored.Add(new KeyValuePair<int, int>(q, split * 1000 + random.Next(1000)));
            }
            if (scored.Count == 0)
            {
                for (int q = 0; q < QuestionCount; q++) { bool seen = false; foreach (int h in _history) if (h == 100 + q) seen = true; if (!seen) return q; }
                return random.Next(QuestionCount);
            }
            scored.Sort((a, b) => b.Value.CompareTo(a.Value));
            int skip = Math.Min(AvoidBestChoices[_tier], scored.Count - 1);
            bool focused = random.NextDouble() < _botFocus;
            _botFocus = Math.Min(1, _botFocus + FocusIncrement[_tier]);
            if (focused || scored.Count - skip <= 1) return scored[skip].Key;
            return scored[skip + 1 + random.Next(scored.Count - skip - 1)].Key;
        }

        // [I] Flips after an answer: inconsistent cards, capped per question.
        public List<int> BotFlips(Random random)
        {
            var bad = Inconsistent(1);
            for (int i = bad.Count - 1; i > 0; i--) { int j = random.Next(i + 1); int t = bad[i]; bad[i] = bad[j]; bad[j] = t; }
            int cap = Math.Min(MaxEliminationsPerQuestion[_tier], Math.Max(0, OpenCount(1) - 1));
            if (bad.Count > cap) bad.RemoveRange(cap, bad.Count - cap);
            bad.Sort();
            return bad;
        }

        // [I] Guess when one candidate is left; with two left it gambles
        // only when the other player is close to finishing too.
        public int BotGuess(Random random)
        {
            var candidates = new List<int>();
            for (int c = 0; c < Cards; c++) if (_open[1][c]) candidates.Add(c);
            if (candidates.Count == 0) return -1;
            if (candidates.Count == 1) return candidates[0];
            if (candidates.Count == 2 && Candidates(0).Count <= 2) return candidates[random.Next(2)];
            return -1;
        }

        public float BotFocus { get { return _botFocus; } }

        // ---- save ----

        public void WriteTo(GuessPersonRefSave save)
        {
            save.version = 1; save.tier = _tier; save.vsBot = _vsBot; save.phase = _phase;
            save.secret = (int[])_secret.Clone();
            save.open = new bool[2 * Cards];
            for (int p = 0; p < 2; p++) Array.Copy(_open[p], 0, save.open, p * Cards, Cards);
            save.current = _current; save.starter = _starter; save.asked = _asked; save.lastQuestion = _lastQuestion; save.lastAnswer = _lastAnswer;
            save.flipsThisTurn = _flips.ToArray(); save.winner = _winner; save.guessed = _guessed;
            save.askedHistory = _history.ToArray(); save.botFocus = _botFocus; save.turns = _turns;
        }

        public static GuessPersonRefGame FromSave(GuessPersonRefSave save)
        {
            if (save == null || save.version != 1) throw new ArgumentException("Unsupported Guess The Person save.");
            if (save.tier < 0 || save.tier >= Tiers || save.phase < 0 || save.phase > 2 || save.current < 0 || save.current > 1 || save.starter < 0 || save.starter > 1)
                throw new ArgumentException("Invalid Guess The Person state.");
            if (save.secret == null || save.secret.Length != 2 || save.open == null || save.open.Length != 2 * Cards || save.flipsThisTurn == null || save.askedHistory == null)
                throw new ArgumentException("Invalid Guess The Person arrays.");
            var g = new GuessPersonRefGame();
            g._tier = save.tier; g._vsBot = save.vsBot; g._phase = save.phase; g._current = save.current; g._starter = save.starter;
            g._asked = save.asked; g._lastQuestion = save.lastQuestion; g._lastAnswer = save.lastAnswer; g._turns = Math.Max(0, save.turns);
            g._botFocus = Math.Max(0, Math.Min(1, save.botFocus));
            for (int p = 0; p < 2; p++)
            {
                if (save.secret[p] < -1 || save.secret[p] >= Cards) throw new ArgumentException("Invalid secret.");
                if (save.phase != Choose && save.secret[p] < 0) throw new ArgumentException("Secret missing.");
                g._secret[p] = save.secret[p];
                int open = 0;
                for (int c = 0; c < Cards; c++) { g._open[p][c] = save.open[p * Cards + c]; if (g._open[p][c]) open++; }
                if (open == 0) throw new ArgumentException("Every card flipped.");
                if (save.phase == Choose && open != Cards) throw new ArgumentException("Flips before play.");
            }
            if (save.lastQuestion < -1 || save.lastQuestion >= QuestionCount || (save.asked && save.lastQuestion < 0)) throw new ArgumentException("Invalid question.");
            foreach (int h in save.askedHistory) { if (h < 0 || h / 100 > 1 || h % 100 >= QuestionCount) throw new ArgumentException("Invalid question history."); g._history.Add(h); }
            foreach (int f in save.flipsThisTurn) { if (f < 0 || f >= Cards || g._open[save.current][f]) throw new ArgumentException("Invalid flip."); g._flips.Add(f); }
            if (save.flipsThisTurn.Length > 0 && !save.asked) throw new ArgumentException("Flips without a question.");
            if (save.phase == Over)
            {
                if (save.winner < 0 || save.winner > 1 || save.guessed < 0 || save.guessed >= Cards) throw new ArgumentException("Invalid result.");
                bool right = save.guessed == g._secret[1 - save.current];
                if ((save.winner == save.current) != right) throw new ArgumentException("Result does not match the guess.");
                g._winner = save.winner; g._guessed = save.guessed;
            }
            return g;
        }
    }
}
