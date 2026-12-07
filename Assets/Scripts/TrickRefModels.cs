using System;
using System.Collections.Generic;

namespace PocketArcade
{
    // Independent trick-taking models for the HEARTS (98_HEARTS) and Spades
    // (134_SPADES) reference screens. Rule numbers come from the original APK
    // (tutorial / localisation texts and serialized fields; evidence sheets
    // UIReview/apk-ui-analysis-20261126/98_HEARTS.md and 134_SPADES.md):
    //   HEARTS  target 100 (HeartsShared._targetScore), hearts 1 point each,
    //           Q of spades 13, shooting the moon = 0 for the shooter and +26
    //           for everyone else, pass 3 cards left / right / across / none.
    //   Spades  2 teams, bids nil..13, 10 points per bid trick + 1 per excess
    //           trick, -10 per bid when set, 6 bags = -50, nil +50 / -50,
    //           points to win 250 (tutorial) or 500 (settings toggle).
    //   Both    Easy / Medium / Hard only; bot strength intervals
    //           0.1-0.4 / 0.5-0.75 / 0.75-1.0 (controller fields).
    // Pass cycle order, first-trick rules, bot heuristics and the nil-trick
    // accounting are independently designed. No original code was used.
    // C# 5 only (compiled by Windows PowerShell in the model tests).
    public static class TrickRefCard
    {
        public const int Clubs = 0, Diamonds = 1, Hearts = 2, Spades = 3;
        public const int QueenOfSpades = 3 * 13 + 11;
        public const int TwoOfClubs = 1;
        static readonly string[] RankNames = { "A", "2", "3", "4", "5", "6", "7", "8", "9", "10", "J", "Q", "K" };
        static readonly string[] SuitNames = { "C", "D", "H", "S" };

        // card = suit * 13 + rank, rank 0 = Ace .. 12 = King (same encoding as PlayingCard).
        public static int Suit(int card) { return card / 13; }
        public static int Rank(int card) { return card % 13; }
        // Trick strength: 2 = 0 .. King = 11, Ace = 12.
        public static int Power(int card) { int r = card % 13; return r == 0 ? 12 : r - 1; }
        public static int FromPower(int suit, int power) { return suit * 13 + (power == 12 ? 0 : power + 1); }
        public static bool Valid(int card) { return card >= 0 && card < 52; }
        public static bool Red(int card) { int s = Suit(card); return s == Diamonds || s == Hearts; }
        public static string Label(int card) { return Valid(card) ? RankNames[Rank(card)] + SuitNames[Suit(card)] : "--"; }
        public static string RankLabel(int card) { return Valid(card) ? RankNames[Rank(card)] : ""; }

        public static List<int> ShuffledDeck(int seed)
        {
            var cards = new List<int>();
            for (int i = 0; i < 52; i++) cards.Add(i);
            var random = new Random(seed);
            for (int i = cards.Count - 1; i > 0; i--) { int j = random.Next(i + 1); int t = cards[i]; cards[i] = cards[j]; cards[j] = t; }
            return cards;
        }

        public static bool Beats(int card, int best, int trump)
        {
            int s = Suit(card), b = Suit(best);
            if (s == b) return Power(card) > Power(best);
            return trump >= 0 && s == trump;
        }

        // Seat holding the winning card of a (possibly partial) trick.
        public static int Winner(int[] trick, int leader, int trump)
        {
            int best = leader;
            for (int k = 1; k < 4; k++)
            {
                int seat = (leader + k) % 4;
                if (trick[seat] < 0) continue;
                if (Beats(trick[seat], trick[best], trump)) best = seat;
            }
            return best;
        }

        // Hand order: suits by the APK sort values (ascending, left to right),
        // then low to high. suitValue[suit] = sort value.
        public static void Sort(List<int> hand, int[] suitValue)
        {
            hand.Sort(delegate (int a, int b)
            {
                int sa = suitValue[Suit(a)], sb = suitValue[Suit(b)];
                if (sa != sb) return sa.CompareTo(sb);
                return Power(a).CompareTo(Power(b));
            });
        }

        public static int Count(List<int> hand, int suit)
        {
            int n = 0;
            foreach (int c in hand) if (Suit(c) == suit) n++;
            return n;
        }

        // APK HeartsPlayerProfiles / SpadesPlayerProfiles npcNames (50 entries, [D]).
        public static readonly string[] BotNames = {
            "Rachel", "Albert", "Isaac", "Niels", "Ada", "Alan", "Marie", "Jane", "Rosa", "Alex",
            "Ava", "Liam", "Emma", "Noah", "Ella", "Jack", "Lucy", "Owen", "Grace", "Luke",
            "Maya", "Evan", "Ruby", "Eric", "Lily", "Sean", "Zoe", "Adam", "Mia", "Max",
            "Anna", "Cole", "Nora", "Ryan", "Abby", "Finn", "Rose", "Leo", "Kate", "Kyle",
            "Lea", "Dean", "Jude", "Paul", "Alex", "Gwen", "Eric", "Iris", "Anna", "Jess" };

        // APK controller difficulty intervals (difficultyInvervalEasy/Medium/Hard, [D]).
        public static readonly float[] SkillLow = { .1f, .5f, .75f };
        public static readonly float[] SkillHigh = { .4f, .75f, 1f };
        public const int Tiers = 3;
    }

    public abstract class TrickRefTable
    {
        public const int Seats = 4, You = 0, Left = 1, Top = 2, Right = 3;
        public List<int>[] Hands = { new List<int>(), new List<int>(), new List<int>(), new List<int>() };
        public int[] Trick = { -1, -1, -1, -1 };
        public int[] LastTrick = { -1, -1, -1, -1 };
        public int Leader, Turn, TrickNumber, LastWinner = -1, LastLeader = -1;
        public int[] TricksTaken = new int[4];
        public bool[] Played = new bool[52];
        public int Difficulty, Seed, Round = 1;
        public float[] Skill = new float[4];
        public int[] NameIndex = new int[4];
        // Set when the last card played broke hearts / spades (one-shot UI notice).
        public bool JustBroke;
        protected Random Rng;

        protected abstract int Trump { get; }
        protected abstract int[] SuitValue { get; }
        public abstract bool IsLegal(int seat, int card);
        public abstract bool Playing { get; }
        protected abstract void OnCardPlayed(int seat, int card);
        protected abstract void OnTrickWon(int winner, int[] cards);
        protected abstract void OnHandComplete();
        protected abstract int SmartPlay(int seat, List<int> legal);

        protected void SetupPlayers(int seed, int difficulty)
        {
            Seed = seed; Difficulty = Math.Max(0, Math.Min(TrickRefCard.Tiers - 1, difficulty));
            var pick = new Random(seed * 31 + 17);
            var used = new List<string>();
            NameIndex[0] = -1; Skill[0] = 1;
            for (int s = 1; s < 4; s++)
            {
                int index;
                do index = pick.Next(TrickRefCard.BotNames.Length); while (used.Contains(TrickRefCard.BotNames[index]));
                used.Add(TrickRefCard.BotNames[index]); NameIndex[s] = index;
                float lo = TrickRefCard.SkillLow[Difficulty], hi = TrickRefCard.SkillHigh[Difficulty];
                Skill[s] = lo + (float)pick.NextDouble() * (hi - lo);
            }
            Reseed();
        }

        protected void Reseed() { Rng = new Random(Seed * 7 + Round * 977 + TrickNumber * 53 + CardsOnTable); }

        public string NameOf(int seat) { return seat == You ? "YOU" : NameIndex[seat] >= 0 && NameIndex[seat] < TrickRefCard.BotNames.Length ? TrickRefCard.BotNames[NameIndex[seat]] : "Bot"; }

        public int CardsOnTable { get { int n = 0; for (int i = 0; i < 4; i++) if (Trick[i] >= 0) n++; return n; } }
        public int LedSuit { get { return Trick[Leader] < 0 ? -1 : TrickRefCard.Suit(Trick[Leader]); } }
        public int CurrentWinner { get { return CardsOnTable == 0 ? -1 : TrickRefCard.Winner(Trick, Leader, Trump); } }

        public List<int> LegalCards(int seat)
        {
            var list = new List<int>();
            foreach (int c in Hands[seat]) if (IsLegal(seat, c)) list.Add(c);
            return list;
        }

        protected void DealHands(int deckSeed)
        {
            var deck = TrickRefCard.ShuffledDeck(deckSeed);
            for (int s = 0; s < 4; s++) { Hands[s].Clear(); for (int i = 0; i < 13; i++) Hands[s].Add(deck[s * 13 + i]); TrickRefCard.Sort(Hands[s], SuitValue); }
            for (int i = 0; i < 4; i++) { Trick[i] = -1; LastTrick[i] = -1; TricksTaken[i] = 0; }
            for (int i = 0; i < 52; i++) Played[i] = false;
            TrickNumber = 0; LastWinner = -1; LastLeader = -1; JustBroke = false;
        }

        // Plays one card; resolves the trick when it is the fourth card.
        // Returns false (and changes nothing) for an illegal play.
        public bool Play(int seat, int card)
        {
            if (!Playing || seat != Turn || !IsLegal(seat, card)) return false;
            JustBroke = false;
            Hands[seat].Remove(card); Trick[seat] = card; Played[card] = true;
            OnCardPlayed(seat, card);
            if (CardsOnTable == 4)
            {
                int w = TrickRefCard.Winner(Trick, Leader, Trump);
                for (int i = 0; i < 4; i++) { LastTrick[i] = Trick[i]; Trick[i] = -1; }
                LastWinner = w; LastLeader = Leader; TricksTaken[w]++;
                OnTrickWon(w, LastTrick);
                Leader = w; Turn = w; TrickNumber++;
                if (TrickNumber == 13) OnHandComplete();
            }
            else Turn = (seat + 1) % 4;
            return true;
        }

        public int ChooseCard(int seat)
        {
            var legal = LegalCards(seat);
            if (legal.Count == 0) return -1;
            if (legal.Count == 1) return legal[0];
            if (Rng == null) Reseed();
            if (Rng.NextDouble() < Skill[seat]) return SmartPlay(seat, legal);
            return legal[Rng.Next(legal.Count)];
        }

        // Plays the current bot's card. Returns the card or -1 when it is not a bot turn.
        public int BotStep()
        {
            if (!Playing || Turn == You) return -1;
            int seat = Turn, card = ChooseCard(seat);
            return Play(seat, card) ? card : -1;
        }

        // Deterministic legal move for the user (tests / auto-play): the lowest legal card.
        public int AutoUserCard()
        {
            if (!Playing || Turn != You) return -1;
            var legal = LegalCards(You);
            if (legal.Count == 0) return -1;
            int best = legal[0];
            foreach (int c in legal) if (TrickRefCard.Power(c) < TrickRefCard.Power(best)) best = c;
            return best;
        }

        public bool PlayUserAuto() { int c = AutoUserCard(); return c >= 0 && Play(You, c); }

        // Highest unplayed card of a suit outside `hand` beaten by `card`?
        protected bool IsMaster(int card, List<int> hand)
        {
            int suit = TrickRefCard.Suit(card), p = TrickRefCard.Power(card);
            for (int q = p + 1; q < 13; q++)
            {
                int other = TrickRefCard.FromPower(suit, q);
                if (!Played[other] && !hand.Contains(other) && Trick[0] != other && Trick[1] != other && Trick[2] != other && Trick[3] != other) return false;
            }
            return true;
        }

        protected static int Lowest(List<int> cards)
        {
            int best = cards[0];
            foreach (int c in cards) if (TrickRefCard.Power(c) < TrickRefCard.Power(best)) best = c;
            return best;
        }

        protected static int Highest(List<int> cards)
        {
            int best = cards[0];
            foreach (int c in cards) if (TrickRefCard.Power(c) > TrickRefCard.Power(best)) best = c;
            return best;
        }

        // ---- save helpers ----
        protected static int[] FlattenHands(List<int>[] hands, int[] counts)
        {
            var flat = new List<int>();
            for (int s = 0; s < 4; s++) { counts[s] = hands[s].Count; flat.AddRange(hands[s]); }
            return flat.ToArray();
        }

        protected void RestoreHands(int[] flat, int[] counts)
        {
            if (flat == null || counts == null || counts.Length != 4) throw new ArgumentException("hands");
            int at = 0;
            for (int s = 0; s < 4; s++)
            {
                if (counts[s] < 0 || counts[s] > 13 || at + counts[s] > flat.Length) throw new ArgumentException("hand count");
                Hands[s].Clear();
                for (int i = 0; i < counts[s]; i++) Hands[s].Add(flat[at++]);
            }
            if (at != flat.Length) throw new ArgumentException("hand length");
        }

        // Every card must be exactly once in a hand, on the table or played.
        protected void ValidateCards()
        {
            var seen = new bool[52];
            for (int s = 0; s < 4; s++)
                foreach (int c in Hands[s])
                {
                    if (!TrickRefCard.Valid(c) || seen[c] || Played[c]) throw new ArgumentException("card");
                    seen[c] = true;
                }
            for (int s = 0; s < 4; s++)
            {
                int c = Trick[s];
                if (c < -1 || c >= 52) throw new ArgumentException("trick");
                if (c >= 0 && !Played[c]) throw new ArgumentException("trick card not marked played");
            }
            int played = 0;
            for (int i = 0; i < 52; i++) { if (Played[i]) played++; if (!Played[i] && !seen[i]) throw new ArgumentException("missing card"); }
            int tricksTotal = 0; for (int s = 0; s < 4; s++) { if (TricksTaken[s] < 0) throw new ArgumentException("tricks"); tricksTotal += TricksTaken[s]; }
            if (tricksTotal != TrickNumber) throw new ArgumentException("trick count");
            if (played != TrickNumber * 4 + CardsOnTable) throw new ArgumentException("played count");
            if (Leader < 0 || Leader > 3 || Turn < 0 || Turn > 3) throw new ArgumentException("seat");
            if (CardsOnTable > 0 && Trick[Leader] < 0) throw new ArgumentException("leader card");
            for (int s = 0; s < 4; s++)
            {
                int expected = 13 - TrickNumber - (Trick[s] >= 0 ? 1 : 0);
                if (Hands[s].Count != expected) throw new ArgumentException("hand size");
            }
        }
    }

    // ---------------------------------------------------------------- HEARTS

    [Serializable]
    public sealed class HeartsRefSave
    {
        public int version = 2, seed, difficulty, round, phase, leader, turn, trickNumber, moonShooter = -1;
        public int[] cards, counts, trick, tricksTaken, scores, previousTotals, roundPoints, heartsTaken, names, received;
        public bool[] played, queenTaken;
        public float[] skill;
        public bool heartsBroken;
        public int gamesPlayed, gamesWon;
    }

    public sealed class HeartsRefGame : TrickRefTable
    {
        public const int TargetScore = 100;
        public const int PhasePass = 0, PhasePlay = 1, PhaseRoundEnd = 2, PhaseGameOver = 3;
        public const int PassLeft = 0, PassRight = 1, PassAcross = 2, PassNone = 3;
        // HeartsUserHand sort values: clubs 0, diamonds 1, spades 2, hearts 3.
        static readonly int[] HeartsSuitValue = { 0, 1, 3, 2 };

        public int Phase;
        public int[] Scores = new int[4], PreviousTotals = new int[4], RoundPoints = new int[4];
        public int[] HeartsTaken = new int[4];
        public bool[] QueenTaken = new bool[4];
        public bool HeartsBroken;
        public int MoonShooter = -1;
        public int[] Received = new int[0];
        public int GamesPlayed, GamesWon;

        protected override int Trump { get { return -1; } }
        protected override int[] SuitValue { get { return HeartsSuitValue; } }
        public override bool Playing { get { return Phase == PhasePlay; } }

        public HeartsRefGame(int seed, int difficulty)
        {
            SetupPlayers(seed, difficulty);
            Round = 1; Deal();
        }

        HeartsRefGame() { }

        public static int PassDirectionFor(int round) { return ((round - 1) % 4 + 4) % 4; }
        public int PassDirection { get { return PassDirectionFor(Round); } }
        public static int PassTarget(int seat, int direction)
        {
            if (direction == PassLeft) return (seat + 1) % 4;
            if (direction == PassRight) return (seat + 3) % 4;
            if (direction == PassAcross) return (seat + 2) % 4;
            return seat;
        }
        public static string PassDescription(int direction)
        {
            if (direction == PassLeft) return "Select 3 cards to pass left";
            if (direction == PassRight) return "Select 3 cards to pass right";
            if (direction == PassAcross) return "Select 3 cards to pass across";
            return "No passing this round!";
        }

        public int PointsThisRound(int seat) { return HeartsTaken[seat] + (QueenTaken[seat] ? 13 : 0); }

        void Deal()
        {
            DealHands(Seed + Round * 7919);
            for (int s = 0; s < 4; s++) { HeartsTaken[s] = 0; QueenTaken[s] = false; RoundPoints[s] = 0; }
            HeartsBroken = false; MoonShooter = -1; Received = new int[0];
            Reseed();
            if (PassDirection == PassNone) StartPlay(); else Phase = PhasePass;
        }

        void StartPlay()
        {
            Leader = 0;
            for (int s = 0; s < 4; s++) if (Hands[s].Contains(TrickRefCard.TwoOfClubs)) Leader = s;
            Turn = Leader; Phase = PhasePlay; Reseed();
        }

        // The user's three cards; bots choose their own. Returns false if invalid.
        public bool SubmitPass(IList<int> userCards)
        {
            if (Phase != PhasePass || userCards == null || userCards.Count != 3) return false;
            for (int i = 0; i < 3; i++)
            {
                if (!Hands[You].Contains(userCards[i])) return false;
                for (int j = 0; j < i; j++) if (userCards[j] == userCards[i]) return false;
            }
            var chosen = new List<int>[4];
            chosen[You] = new List<int>(userCards);
            for (int s = 1; s < 4; s++) chosen[s] = ChoosePass(s);
            int dir = PassDirection;
            for (int s = 0; s < 4; s++) foreach (int c in chosen[s]) Hands[s].Remove(c);
            for (int s = 0; s < 4; s++) Hands[PassTarget(s, dir)].AddRange(chosen[s]);
            for (int s = 0; s < 4; s++) TrickRefCard.Sort(Hands[s], HeartsSuitValue);
            int from = 0; for (int s = 0; s < 4; s++) if (PassTarget(s, dir) == You) from = s;
            Received = chosen[from].ToArray();
            StartPlay();
            return true;
        }

        // Smart pass: queen / ace / king of spades, high hearts, then high cards of short suits.
        public List<int> ChoosePass(int seat)
        {
            var hand = new List<int>(Hands[seat]);
            if (Rng == null) Reseed();
            bool smart = seat == You || Rng.NextDouble() < Skill[seat];
            var picked = new List<int>();
            if (!smart)
            {
                while (picked.Count < 3) { int c = hand[Rng.Next(hand.Count)]; if (!picked.Contains(c)) picked.Add(c); }
                return picked;
            }
            int spades = TrickRefCard.Count(hand, TrickRefCard.Spades);
            while (picked.Count < 3)
            {
                int best = -1, bestScore = int.MinValue;
                foreach (int c in hand)
                {
                    if (picked.Contains(c)) continue;
                    int suit = TrickRefCard.Suit(c), p = TrickRefCard.Power(c), score = p;
                    if (c == TrickRefCard.QueenOfSpades) score += spades >= 5 ? 0 : 40;
                    else if (suit == TrickRefCard.Spades && p >= 11) score += spades >= 5 ? 0 : 25;
                    else if (suit == TrickRefCard.Spades) score -= 6;
                    else if (suit == TrickRefCard.Hearts) score += 4;
                    if (suit != TrickRefCard.Spades && TrickRefCard.Count(hand, suit) <= 2) score += 3;
                    if (score > bestScore) { bestScore = score; best = c; }
                }
                picked.Add(best);
            }
            return picked;
        }

        public override bool IsLegal(int seat, int card)
        {
            if (Phase != PhasePlay || seat < 0 || seat > 3 || !Hands[seat].Contains(card)) return false;
            var hand = Hands[seat];
            int suit = TrickRefCard.Suit(card);
            if (CardsOnTable == 0)
            {
                if (TrickNumber == 0) return card == TrickRefCard.TwoOfClubs || !hand.Contains(TrickRefCard.TwoOfClubs);
                if (suit == TrickRefCard.Hearts && !HeartsBroken && TrickRefCard.Count(hand, TrickRefCard.Hearts) < hand.Count) return false;
                return true;
            }
            int led = LedSuit;
            if (TrickRefCard.Count(hand, led) > 0) return suit == led;
            if (TrickNumber == 0 && (suit == TrickRefCard.Hearts || card == TrickRefCard.QueenOfSpades))
            {
                foreach (int c in hand) if (TrickRefCard.Suit(c) != TrickRefCard.Hearts && c != TrickRefCard.QueenOfSpades) return false;
            }
            return true;
        }

        protected override void OnCardPlayed(int seat, int card)
        {
            if (TrickRefCard.Suit(card) == TrickRefCard.Hearts && !HeartsBroken) { HeartsBroken = true; JustBroke = true; }
        }

        protected override void OnTrickWon(int winner, int[] cards)
        {
            foreach (int c in cards)
            {
                if (TrickRefCard.Suit(c) == TrickRefCard.Hearts) HeartsTaken[winner]++;
                if (c == TrickRefCard.QueenOfSpades) QueenTaken[winner] = true;
            }
        }

        // Round points from hearts / queen taken; returns the moon shooter or -1.
        public static int ScoreRound(int[] heartsTaken, bool[] queenTaken, int[] roundPoints)
        {
            int shooter = -1;
            for (int s = 0; s < 4; s++) if (heartsTaken[s] + (queenTaken[s] ? 13 : 0) == 26) shooter = s;
            for (int s = 0; s < 4; s++)
                roundPoints[s] = shooter < 0 ? heartsTaken[s] + (queenTaken[s] ? 13 : 0) : s == shooter ? 0 : 26;
            return shooter;
        }

        protected override void OnHandComplete()
        {
            MoonShooter = ScoreRound(HeartsTaken, QueenTaken, RoundPoints);
            for (int s = 0; s < 4; s++) { PreviousTotals[s] = Scores[s]; Scores[s] += RoundPoints[s]; }
            bool over = false;
            for (int s = 0; s < 4; s++) if (Scores[s] >= TargetScore) over = true;
            Phase = over ? PhaseGameOver : PhaseRoundEnd;
            if (over) { GamesPlayed++; if (UserWon) GamesWon++; }
        }

        public bool StartNextRound()
        {
            if (Phase != PhaseRoundEnd) return false;
            Round++; Deal();
            return true;
        }

        // 1 = lowest score; ties share a position.
        public int Position(int seat)
        {
            int pos = 1;
            for (int s = 0; s < 4; s++) if (s != seat && Scores[s] < Scores[seat]) pos++;
            return pos;
        }

        public bool UserWon { get { return Position(You) == 1; } }

        protected override int SmartPlay(int seat, List<int> legal)
        {
            var hand = Hands[seat];
            bool queenOut = Played[TrickRefCard.QueenOfSpades];
            if (CardsOnTable == 0)
            {
                // Lead low from the safest suit; keep high spades home while the queen is out.
                int best = legal[0], bestScore = int.MaxValue;
                foreach (int c in legal)
                {
                    int suit = TrickRefCard.Suit(c), p = TrickRefCard.Power(c), score = p * 2;
                    if (suit == TrickRefCard.Spades && !queenOut && p >= 10 && c != TrickRefCard.QueenOfSpades) score += 40;
                    if (c == TrickRefCard.QueenOfSpades) score += 60;
                    if (suit == TrickRefCard.Hearts) score += 6;
                    if (suit == TrickRefCard.Spades && !queenOut && !hand.Contains(TrickRefCard.QueenOfSpades) && p < 10) score -= 4;
                    if (score < bestScore) { bestScore = score; best = c; }
                }
                return best;
            }
            int led = LedSuit;
            int winnerCard = Trick[CurrentWinner];
            bool following = TrickRefCard.Suit(legal[0]) == led && TrickRefCard.Count(hand, led) > 0;
            if (following)
            {
                var under = new List<int>();
                foreach (int c in legal) if (TrickRefCard.Power(c) < TrickRefCard.Power(winnerCard)) under.Add(c);
                if (under.Count > 0) return Highest(under);
                bool points = false;
                for (int s = 0; s < 4; s++) if (Trick[s] >= 0 && (TrickRefCard.Suit(Trick[s]) == TrickRefCard.Hearts || Trick[s] == TrickRefCard.QueenOfSpades)) points = true;
                var safe = new List<int>();
                foreach (int c in legal) if (c != TrickRefCard.QueenOfSpades) safe.Add(c);
                if (safe.Count == 0) return legal[0];
                if (CardsOnTable == 3 && !points) return Highest(safe);
                return Lowest(safe);
            }
            if (legal.Contains(TrickRefCard.QueenOfSpades)) return TrickRefCard.QueenOfSpades;
            if (!queenOut)
            {
                int ace = TrickRefCard.FromPower(TrickRefCard.Spades, 12), king = TrickRefCard.FromPower(TrickRefCard.Spades, 11);
                if (legal.Contains(ace)) return ace;
                if (legal.Contains(king)) return king;
            }
            var hearts = new List<int>();
            foreach (int c in legal) if (TrickRefCard.Suit(c) == TrickRefCard.Hearts) hearts.Add(c);
            if (hearts.Count > 0) return Highest(hearts);
            return Highest(legal);
        }

        public HeartsRefSave Save()
        {
            var s = new HeartsRefSave();
            s.seed = Seed; s.difficulty = Difficulty; s.round = Round; s.phase = Phase; s.leader = Leader; s.turn = Turn; s.trickNumber = TrickNumber;
            s.moonShooter = MoonShooter; s.counts = new int[4]; s.cards = FlattenHands(Hands, s.counts);
            s.trick = (int[])Trick.Clone(); s.tricksTaken = (int[])TricksTaken.Clone(); s.scores = (int[])Scores.Clone();
            s.previousTotals = (int[])PreviousTotals.Clone(); s.roundPoints = (int[])RoundPoints.Clone(); s.heartsTaken = (int[])HeartsTaken.Clone();
            s.names = (int[])NameIndex.Clone(); s.received = (int[])Received.Clone(); s.played = (bool[])Played.Clone();
            s.queenTaken = (bool[])QueenTaken.Clone(); s.skill = (float[])Skill.Clone(); s.heartsBroken = HeartsBroken;
            s.gamesPlayed = GamesPlayed; s.gamesWon = GamesWon;
            return s;
        }

        static bool Len<T>(T[] a, int n) { return a != null && a.Length == n; }

        public static HeartsRefGame FromSave(HeartsRefSave s)
        {
            if (s == null || s.version != 2) throw new ArgumentException("version");
            if (!Len(s.trick, 4) || !Len(s.tricksTaken, 4) || !Len(s.scores, 4) || !Len(s.previousTotals, 4) || !Len(s.roundPoints, 4)
                || !Len(s.heartsTaken, 4) || !Len(s.names, 4) || !Len(s.played, 52) || !Len(s.queenTaken, 4) || !Len(s.skill, 4) || s.received == null)
                throw new ArgumentException("arrays");
            if (s.difficulty < 0 || s.difficulty >= TrickRefCard.Tiers || s.round < 1 || s.phase < PhasePass || s.phase > PhaseGameOver) throw new ArgumentException("header");
            if (s.trickNumber < 0 || s.trickNumber > 13) throw new ArgumentException("trick number");
            var g = new HeartsRefGame();
            g.Seed = s.seed; g.Difficulty = s.difficulty; g.Round = s.round; g.Phase = s.phase; g.Leader = s.leader; g.Turn = s.turn;
            g.TrickNumber = s.trickNumber; g.MoonShooter = s.moonShooter;
            g.RestoreHands(s.cards, s.counts);
            g.Trick = (int[])s.trick.Clone(); g.TricksTaken = (int[])s.tricksTaken.Clone(); g.Scores = (int[])s.scores.Clone();
            g.PreviousTotals = (int[])s.previousTotals.Clone(); g.RoundPoints = (int[])s.roundPoints.Clone(); g.HeartsTaken = (int[])s.heartsTaken.Clone();
            g.NameIndex = (int[])s.names.Clone(); g.Received = (int[])s.received.Clone(); g.Played = (bool[])s.played.Clone();
            g.QueenTaken = (bool[])s.queenTaken.Clone(); g.Skill = (float[])s.skill.Clone(); g.HeartsBroken = s.heartsBroken;
            g.GamesPlayed = Math.Max(0, s.gamesPlayed); g.GamesWon = Math.Max(0, Math.Min(g.GamesPlayed, s.gamesWon));
            for (int i = 1; i < 4; i++) if (g.NameIndex[i] < 0 || g.NameIndex[i] >= TrickRefCard.BotNames.Length) throw new ArgumentException("name");
            if (g.Phase == PhasePass)
            {
                if (g.TrickNumber != 0 || g.PassDirection == PassNone) throw new ArgumentException("pass phase");
                for (int i = 0; i < 4; i++) if (g.Hands[i].Count != 13 || g.Trick[i] != -1) throw new ArgumentException("pass hands");
            }
            g.ValidateCards();
            if (g.Phase == PhasePlay && g.TrickNumber >= 13) throw new ArgumentException("play phase");
            if ((g.Phase == PhaseRoundEnd || g.Phase == PhaseGameOver) && g.TrickNumber != 13) throw new ArgumentException("round end");
            int hearts = 0; bool queen = false;
            for (int i = 0; i < 4; i++) { if (g.HeartsTaken[i] < 0) throw new ArgumentException("hearts"); hearts += g.HeartsTaken[i]; if (g.QueenTaken[i]) { if (queen) throw new ArgumentException("queen"); queen = true; } }
            if (hearts > 13) throw new ArgumentException("hearts total");
            g.Reseed();
            return g;
        }
    }

    // ---------------------------------------------------------------- SPADES

    [Serializable]
    public sealed class SpadesRefSave
    {
        public int version = 2, seed, difficulty, round, phase, dealer, leader, turn, trickNumber, target = 250, hintsLeft = 3;
        public int[] cards, counts, trick, tricksTaken, bids, names, teamScore, teamBags;
        public int[] roundBid, roundTricks, roundBags, roundBidPoints, roundNilPoints, roundBagPoints, roundPoints;
        public bool[] played;
        public float[] skill;
        public bool spadesBroken;
        public int gamesPlayed, gamesWon;
    }

    public sealed class SpadesRefGame : TrickRefTable
    {
        public const int PhaseBid = 0, PhasePlay = 1, PhaseRoundEnd = 2, PhaseGameOver = 3;
        public const int Nil = 0;
        public const int BagsPerPenalty = 6, BagPenalty = 50, NilBonus = 50;
        public static readonly int[] TargetOptions = { 250, 500 };
        // SpadesUserHand sort values: diamonds 0, clubs 1, hearts 2, spades 3.
        static readonly int[] SpadesSuitValue = { 1, 0, 2, 3 };

        public int Phase, Dealer, Target = 250, HintsLeft = 3;
        public int[] Bids = { -1, -1, -1, -1 };
        public int[] TeamScore = new int[2], TeamBags = new int[2];
        // Last finished round, per team (0 = US, 1 = THEM).
        public int[] RoundBid = new int[2], RoundTricks = new int[2], RoundBags = new int[2], RoundBidPoints = new int[2],
            RoundNilPoints = new int[2], RoundBagPoints = new int[2], RoundPoints = new int[2];
        public bool SpadesBroken;
        public int GamesPlayed, GamesWon;

        protected override int Trump { get { return TrickRefCard.Spades; } }
        protected override int[] SuitValue { get { return SpadesSuitValue; } }
        public override bool Playing { get { return Phase == PhasePlay; } }

        public static int Team(int seat) { return seat % 2; }
        public static int Partner(int seat) { return (seat + 2) % 4; }
        public static int ClampTarget(int target) { return target >= 500 ? 500 : 250; }

        public SpadesRefGame(int seed, int difficulty, int target)
        {
            SetupPlayers(seed, difficulty);
            Target = ClampTarget(target);
            Round = 1; Dealer = Right; Deal();
        }

        SpadesRefGame() { }

        void Deal()
        {
            DealHands(Seed + Round * 6007);
            for (int s = 0; s < 4; s++) Bids[s] = -1;
            SpadesBroken = false; Phase = PhaseBid;
            Leader = (Dealer + 1) % 4; Turn = Leader;
            Reseed();
        }

        public int CurrentBidder { get { return Phase == PhaseBid ? Turn : -1; } }

        public bool PlaceBid(int seat, int bid)
        {
            if (Phase != PhaseBid || seat != Turn || bid < 0 || bid > 13 || Bids[seat] >= 0) return false;
            Bids[seat] = bid;
            int next = (seat + 1) % 4;
            if (Bids[next] >= 0) { Phase = PhasePlay; Turn = Leader; Reseed(); }
            else Turn = next;
            return true;
        }

        public int BotBidStep()
        {
            if (Phase != PhaseBid || Turn == You) return -1;
            int seat = Turn, bid = ChooseBid(seat);
            PlaceBid(seat, bid);
            return bid;
        }

        public int TeamBid(int team)
        {
            int total = 0;
            for (int s = team; s < 4; s += 2) if (Bids[s] > 0) total += Bids[s];
            return total;
        }

        public int TeamTricks(int team) { return TricksTaken[team] + TricksTaken[team + 2]; }

        // Estimated tricks of a hand (bot bids and the user's Hint).
        public int Estimate(int seat)
        {
            var hand = Hands[seat];
            double est = 0;
            int spades = TrickRefCard.Count(hand, TrickRefCard.Spades);
            for (int suit = 0; suit < 4; suit++)
            {
                int len = TrickRefCard.Count(hand, suit);
                bool ace = hand.Contains(TrickRefCard.FromPower(suit, 12)), king = hand.Contains(TrickRefCard.FromPower(suit, 11)), queen = hand.Contains(TrickRefCard.FromPower(suit, 10));
                if (suit == TrickRefCard.Spades)
                {
                    if (ace) est += 1;
                    if (king) est += len >= 2 ? 1 : .4;
                    if (queen) est += len >= 3 ? .8 : .2;
                    if (len > 3) est += len - 3;
                }
                else
                {
                    if (ace) est += len <= 5 ? 1 : .7;
                    if (king) est += len >= 2 && len <= 4 ? .8 : .3;
                    if (queen) est += len == 3 ? .4 : 0;
                    if (spades >= 2 && len == 0) est += spades >= 3 ? 1 : .6;
                    else if (spades >= 2 && len == 1) est += .5;
                }
            }
            return (int)Math.Floor(est + .35);
        }

        public bool NilCandidate(int seat)
        {
            var hand = Hands[seat];
            foreach (int c in hand)
            {
                int p = TrickRefCard.Power(c), suit = TrickRefCard.Suit(c);
                if (p >= 11) return false;
                if (suit == TrickRefCard.Spades && p >= 8) return false;
            }
            return TrickRefCard.Count(hand, TrickRefCard.Spades) <= 3;
        }

        public int SuggestBid(int seat)
        {
            int est = Estimate(seat);
            if (est <= 1 && NilCandidate(seat)) return Nil;
            return Math.Max(1, Math.Min(13, est));
        }

        public int ChooseBid(int seat)
        {
            if (Rng == null) Reseed();
            int bid = SuggestBid(seat);
            if (Rng.NextDouble() >= Skill[seat])
            {
                bid = Math.Max(1, Estimate(seat) + Rng.Next(-1, 2));
                if (bid > 13) bid = 13;
            }
            int partner = Bids[Partner(seat)];
            if (partner > 0 && bid + partner > 13) bid = Math.Max(1, 13 - partner);
            return bid;
        }

        public bool UseHint()
        {
            if (HintsLeft <= 0 || Phase != PhaseBid) return false;
            HintsLeft--; return true;
        }

        public override bool IsLegal(int seat, int card)
        {
            if (Phase != PhasePlay || seat < 0 || seat > 3 || !Hands[seat].Contains(card)) return false;
            var hand = Hands[seat];
            int suit = TrickRefCard.Suit(card);
            if (CardsOnTable == 0)
            {
                if (suit == TrickRefCard.Spades && !SpadesBroken && TrickRefCard.Count(hand, TrickRefCard.Spades) < hand.Count) return false;
                return true;
            }
            int led = LedSuit;
            if (TrickRefCard.Count(hand, led) > 0) return suit == led;
            return true;
        }

        protected override void OnCardPlayed(int seat, int card)
        {
            if (TrickRefCard.Suit(card) == TrickRefCard.Spades && !SpadesBroken) { SpadesBroken = true; JustBroke = true; }
        }

        protected override void OnTrickWon(int winner, int[] cards) { }

        // One team's round. bids / tricks: the two partners (bid 0 = nil).
        // Returns {bid, tricks, bags, bidPoints, nilPoints, bagPoints, roundPoints};
        // bagsAfter = the running bag count after any 6-bag penalties.
        public static int[] ScoreTeam(int bidA, int tricksA, int bidB, int tricksB, int bagsBefore, out int bagsAfter)
        {
            int bid = 0, contractTricks = 0, nilPoints = 0, nilTricks = 0;
            int[] bids = { bidA, bidB }, tricks = { tricksA, tricksB };
            for (int i = 0; i < 2; i++)
            {
                if (bids[i] == Nil) { nilPoints += tricks[i] == 0 ? NilBonus : -NilBonus; nilTricks += tricks[i]; }
                else { bid += bids[i]; contractTricks += tricks[i]; }
            }
            // Independent choice: a nil bidder's tricks do not help the partner's
            // contract but count as bags.
            int bidPoints = 0, bags = nilTricks;
            if (bid > 0)
            {
                if (contractTricks >= bid) { bidPoints = 10 * bid; bags += contractTricks - bid; }
                else bidPoints = -10 * bid;
            }
            int total = bagsBefore + bags, bagPoints = 0;
            while (total >= BagsPerPenalty) { total -= BagsPerPenalty; bagPoints -= BagPenalty; }
            bagsAfter = total;
            return new[] { bid, tricksA + tricksB, bags, bidPoints, nilPoints, bagPoints, bidPoints + bags + nilPoints + bagPoints };
        }

        protected override void OnHandComplete()
        {
            for (int team = 0; team < 2; team++)
            {
                int after;
                int[] r = ScoreTeam(Bids[team], TricksTaken[team], Bids[team + 2], TricksTaken[team + 2], TeamBags[team], out after);
                TeamBags[team] = after;
                RoundBid[team] = r[0]; RoundTricks[team] = r[1]; RoundBags[team] = r[2];
                RoundBidPoints[team] = r[3]; RoundNilPoints[team] = r[4]; RoundBagPoints[team] = r[5]; RoundPoints[team] = r[6];
                TeamScore[team] += r[6];
            }
            bool over = (TeamScore[0] >= Target || TeamScore[1] >= Target) && TeamScore[0] != TeamScore[1];
            Phase = over ? PhaseGameOver : PhaseRoundEnd;
            if (over) { GamesPlayed++; if (UserWon) GamesWon++; }
        }

        public bool UserWon { get { return TeamScore[0] > TeamScore[1]; } }

        public bool StartNextRound()
        {
            if (Phase != PhaseRoundEnd) return false;
            Round++; Dealer = (Dealer + 1) % 4; Deal();
            return true;
        }

        protected override int SmartPlay(int seat, List<int> legal)
        {
            var hand = Hands[seat];
            bool nil = Bids[seat] == Nil;
            int team = Team(seat);
            bool teamMade = TeamBid(team) > 0 && TeamTricks(team) >= TeamBid(team) && Bids[Partner(seat)] != Nil;
            if (CardsOnTable == 0)
            {
                if (nil) return Lowest(legal);
                // Lead a master card of a side suit, else low from the longest side suit.
                foreach (int c in legal)
                    if (TrickRefCard.Suit(c) != TrickRefCard.Spades && TrickRefCard.Power(c) >= 10 && IsMaster(c, hand) && !teamMade) return c;
                int bestSuit = -1, bestLen = -1;
                for (int suit = 0; suit < 3; suit++)
                {
                    int len = 0;
                    foreach (int c in legal) if (TrickRefCard.Suit(c) == suit) len++;
                    if (len > bestLen && len > 0) { bestLen = len; bestSuit = suit; }
                }
                if (bestSuit >= 0)
                {
                    var suitCards = new List<int>();
                    foreach (int c in legal) if (TrickRefCard.Suit(c) == bestSuit) suitCards.Add(c);
                    return Lowest(suitCards);
                }
                int high = Highest(legal);
                return IsMaster(high, hand) && !teamMade ? high : Lowest(legal);
            }
            int winnerSeat = CurrentWinner, winnerCard = Trick[winnerSeat];
            var winning = new List<int>(); var losing = new List<int>();
            foreach (int c in legal) if (TrickRefCard.Beats(c, winnerCard, TrickRefCard.Spades)) winning.Add(c); else losing.Add(c);
            if (nil)
            {
                if (losing.Count > 0) return Highest(losing);
                return Highest(legal);
            }
            bool partnerWinning = winnerSeat == Partner(seat) && Bids[Partner(seat)] != Nil;
            bool partnerSafe = partnerWinning && (CardsOnTable == 3 || IsMaster(winnerCard, hand));
            bool partnerNilExposed = Bids[Partner(seat)] == Nil && winnerSeat == Partner(seat);
            if (partnerNilExposed && winning.Count > 0) return Lowest(winning);
            if (partnerSafe || teamMade || winning.Count == 0)
            {
                // Throw the least useful card: low side-suit cards first.
                var side = new List<int>();
                foreach (int c in losing.Count > 0 ? losing : legal) if (TrickRefCard.Suit(c) != TrickRefCard.Spades) side.Add(c);
                if (side.Count > 0) return Lowest(side);
                return Lowest(losing.Count > 0 ? losing : legal);
            }
            if (CardsOnTable == 3) return Lowest(winning);
            int top = Highest(winning);
            if (TrickRefCard.Suit(top) == LedSuit && IsMaster(top, hand)) return top;
            return Lowest(winning);
        }

        public SpadesRefSave Save()
        {
            var s = new SpadesRefSave();
            s.seed = Seed; s.difficulty = Difficulty; s.round = Round; s.phase = Phase; s.dealer = Dealer; s.leader = Leader; s.turn = Turn;
            s.trickNumber = TrickNumber; s.target = Target; s.hintsLeft = HintsLeft;
            s.counts = new int[4]; s.cards = FlattenHands(Hands, s.counts);
            s.trick = (int[])Trick.Clone(); s.tricksTaken = (int[])TricksTaken.Clone(); s.bids = (int[])Bids.Clone(); s.names = (int[])NameIndex.Clone();
            s.teamScore = (int[])TeamScore.Clone(); s.teamBags = (int[])TeamBags.Clone();
            s.roundBid = (int[])RoundBid.Clone(); s.roundTricks = (int[])RoundTricks.Clone(); s.roundBags = (int[])RoundBags.Clone();
            s.roundBidPoints = (int[])RoundBidPoints.Clone(); s.roundNilPoints = (int[])RoundNilPoints.Clone(); s.roundBagPoints = (int[])RoundBagPoints.Clone();
            s.roundPoints = (int[])RoundPoints.Clone(); s.played = (bool[])Played.Clone(); s.skill = (float[])Skill.Clone(); s.spadesBroken = SpadesBroken;
            s.gamesPlayed = GamesPlayed; s.gamesWon = GamesWon;
            return s;
        }

        static bool Len<T>(T[] a, int n) { return a != null && a.Length == n; }

        public static SpadesRefGame FromSave(SpadesRefSave s)
        {
            if (s == null || s.version != 2) throw new ArgumentException("version");
            if (!Len(s.trick, 4) || !Len(s.tricksTaken, 4) || !Len(s.bids, 4) || !Len(s.names, 4) || !Len(s.teamScore, 2) || !Len(s.teamBags, 2)
                || !Len(s.roundBid, 2) || !Len(s.roundTricks, 2) || !Len(s.roundBags, 2) || !Len(s.roundBidPoints, 2) || !Len(s.roundNilPoints, 2)
                || !Len(s.roundBagPoints, 2) || !Len(s.roundPoints, 2) || !Len(s.played, 52) || !Len(s.skill, 4))
                throw new ArgumentException("arrays");
            if (s.difficulty < 0 || s.difficulty >= TrickRefCard.Tiers || s.round < 1 || s.phase < PhaseBid || s.phase > PhaseGameOver) throw new ArgumentException("header");
            if (s.dealer < 0 || s.dealer > 3 || s.trickNumber < 0 || s.trickNumber > 13 || s.hintsLeft < 0 || s.hintsLeft > 3) throw new ArgumentException("header values");
            var g = new SpadesRefGame();
            g.Seed = s.seed; g.Difficulty = s.difficulty; g.Round = s.round; g.Phase = s.phase; g.Dealer = s.dealer; g.Leader = s.leader; g.Turn = s.turn;
            g.TrickNumber = s.trickNumber; g.Target = ClampTarget(s.target); g.HintsLeft = s.hintsLeft;
            g.RestoreHands(s.cards, s.counts);
            g.Trick = (int[])s.trick.Clone(); g.TricksTaken = (int[])s.tricksTaken.Clone(); g.Bids = (int[])s.bids.Clone(); g.NameIndex = (int[])s.names.Clone();
            g.TeamScore = (int[])s.teamScore.Clone(); g.TeamBags = (int[])s.teamBags.Clone();
            g.RoundBid = (int[])s.roundBid.Clone(); g.RoundTricks = (int[])s.roundTricks.Clone(); g.RoundBags = (int[])s.roundBags.Clone();
            g.RoundBidPoints = (int[])s.roundBidPoints.Clone(); g.RoundNilPoints = (int[])s.roundNilPoints.Clone(); g.RoundBagPoints = (int[])s.roundBagPoints.Clone();
            g.RoundPoints = (int[])s.roundPoints.Clone(); g.Played = (bool[])s.played.Clone(); g.Skill = (float[])s.skill.Clone(); g.SpadesBroken = s.spadesBroken;
            g.GamesPlayed = Math.Max(0, s.gamesPlayed); g.GamesWon = Math.Max(0, Math.Min(g.GamesPlayed, s.gamesWon));
            for (int i = 1; i < 4; i++) if (g.NameIndex[i] < 0 || g.NameIndex[i] >= TrickRefCard.BotNames.Length) throw new ArgumentException("name");
            for (int t = 0; t < 2; t++) if (g.TeamBags[t] < 0 || g.TeamBags[t] >= BagsPerPenalty) throw new ArgumentException("bags");
            for (int i = 0; i < 4; i++) if (g.Bids[i] < -1 || g.Bids[i] > 13) throw new ArgumentException("bid");
            if (g.Leader != (g.Dealer + 1) % 4 && g.TrickNumber == 0 && g.CardsOnTable == 0 && g.Phase != PhaseGameOver && g.Phase != PhaseRoundEnd) throw new ArgumentException("leader");
            if (g.Phase == PhaseBid)
            {
                if (g.TrickNumber != 0) throw new ArgumentException("bid phase");
                for (int i = 0; i < 4; i++) if (g.Trick[i] != -1) throw new ArgumentException("bid trick");
                if (g.Bids[g.Turn] != -1) throw new ArgumentException("bidder");
            }
            else for (int i = 0; i < 4; i++) if (g.Bids[i] < 0) throw new ArgumentException("missing bid");
            g.ValidateCards();
            if (g.Phase == PhasePlay && g.TrickNumber >= 13) throw new ArgumentException("play phase");
            if ((g.Phase == PhaseRoundEnd || g.Phase == PhaseGameOver) && g.TrickNumber != 13) throw new ArgumentException("round end");
            g.Reseed();
            return g;
        }
    }
}
