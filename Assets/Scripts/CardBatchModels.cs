using System;
using System.Collections.Generic;
using System.Linq;

namespace PocketArcade
{
    public static class PlayingCard
    {
        static readonly string[] Ranks = { "A", "2", "3", "4", "5", "6", "7", "8", "9", "10", "J", "Q", "K" };
        static readonly string[] Suits = { "C", "D", "H", "S" };
        public static int Rank(int card) { return Math.Abs(card) % 52 % 13; }
        public static int Suit(int card) { return Math.Abs(card) % 52 / 13; }
        public static bool Red(int card) { int s = Suit(card); return s == 1 || s == 2; }
        public static string Label(int card) { return Ranks[Rank(card)] + Suits[Suit(card)]; }
        public static List<int> Deck(int copies, int seed)
        {
            var cards = new List<int>(); for (int copy = 0; copy < copies; copy++) for (int i = 0; i < 52; i++) cards.Add(i + copy * 52);
            var random = new Random(seed); for (int i = cards.Count - 1; i > 0; i--) { int j = random.Next(i + 1); int t = cards[i]; cards[i] = cards[j]; cards[j] = t; }
            return cards;
        }
    }

    [Serializable] public sealed class CardStackSave
    {
        public int version = 1, variant, difficulty, moves, score, completed, selected = -1;
        public int[] cards, starts, counts, stock, waste, foundations, freeCells;
    }

    // Independent, deterministic card-stack engine used by Solitaire, FreeCell,
    // Spider and Spiderette. Static APK metadata informed the visible systems;
    // exact original dealing profiles and tuning remain unverified.
    public sealed class CardStackBoard
    {
        public readonly List<List<int>> Piles = new List<List<int>>();
        public List<int> Stock = new List<int>(), Waste = new List<int>();
        public int[] Foundations = { 0, 0, 0, 0 }, FreeCells = { -1, -1, -1, -1 };
        public int Variant, Difficulty, Moves, Score, Completed, Selected = -1;
        public int ColumnCount { get { return Piles.Count; } }
        public bool Won { get { return Variant >= 2 ? Completed >= 8 : Foundations.Sum() >= 52; } }

        public CardStackBoard(int seed, int difficulty, int variant)
        {
            Difficulty = Math.Max(0, Math.Min(4, difficulty)); Variant = Math.Max(0, Math.Min(3, variant));
            var deck = PlayingCard.Deck(Variant >= 2 ? 2 : 1, seed + variant * 7919 + Difficulty * 101);
            int columns = Variant == 3 ? 7 : Variant == 2 ? 10 : Variant == 1 ? 8 : 7;
            for (int i = 0; i < columns; i++) Piles.Add(new List<int>());
            if (Variant == 0)
            {
                for (int col = 0; col < 7; col++) for (int n = 0; n <= col; n++) Take(deck, Piles[col]);
            }
            else if (Variant == 1)
            {
                int col = 0; while (deck.Count > 0) { Take(deck, Piles[col]); col = (col + 1) % 8; } return;
            }
            else
            {
                int initial = Variant == 2 ? 54 : 28; for (int n = 0; n < initial; n++) Take(deck, Piles[n % columns]);
            }
            Stock = deck;
        }

        static void Take(List<int> deck, List<int> pile) { int i = deck.Count - 1; pile.Add(deck[i]); deck.RemoveAt(i); }
        public int Top(int pile) { return pile >= 0 && pile < Piles.Count && Piles[pile].Count > 0 ? Piles[pile][Piles[pile].Count - 1] : -1; }
        public bool CanStack(int card, int target)
        {
            if (card < 0) return false; if (target < 0) return PlayingCard.Rank(card) == 12;
            if (Variant >= 2) return PlayingCard.Rank(target) == PlayingCard.Rank(card) + 1;
            return PlayingCard.Red(card) != PlayingCard.Red(target) && PlayingCard.Rank(target) == PlayingCard.Rank(card) + 1;
        }
        public bool Move(int from, int to)
        {
            if (from == to || from < 0 || from >= Piles.Count || to < 0 || to >= Piles.Count) return false;
            int card = Top(from), target = Top(to); if (!CanStack(card, target)) return false;
            Piles[from].RemoveAt(Piles[from].Count - 1); Piles[to].Add(card); Moves++; Score += 5; CheckSpider(to); Selected = -1; return true;
        }
        public bool MoveToFoundation(int from)
        {
            int card = Top(from); if (card < 0 || Variant >= 2) return false; int suit = PlayingCard.Suit(card), rank = PlayingCard.Rank(card);
            if (Foundations[suit] != rank) return false; Piles[from].RemoveAt(Piles[from].Count - 1); Foundations[suit]++; Moves++; Score += 10; Selected = -1; return true;
        }
        public bool Draw()
        {
            if (Variant == 1 || Stock.Count == 0) return false;
            if (Variant >= 2)
            {
                if (Piles.Any(p => p.Count == 0)) return false; int count = Math.Min(Piles.Count, Stock.Count);
                for (int i = 0; i < count; i++) Take(Stock, Piles[i]); Moves++; return true;
            }
            Take(Stock, Waste); Moves++; return true;
        }
        public bool MoveWaste(int to)
        {
            if (Waste.Count == 0 || to < 0 || to >= Piles.Count) return false; int card = Waste[Waste.Count - 1];
            if (!CanStack(card, Top(to))) return false; Waste.RemoveAt(Waste.Count - 1); Piles[to].Add(card); Moves++; Score += 5; return true;
        }
        public bool WasteToFoundation()
        {
            if (Waste.Count == 0) return false; int card = Waste[Waste.Count - 1], suit = PlayingCard.Suit(card), rank = PlayingCard.Rank(card);
            if (Foundations[suit] != rank) return false; Waste.RemoveAt(Waste.Count - 1); Foundations[suit]++; Moves++; Score += 10; return true;
        }
        public bool MoveToFree(int from, int free)
        {
            if (Variant != 1 || free < 0 || free >= 4 || FreeCells[free] >= 0 || Top(from) < 0) return false;
            FreeCells[free] = Top(from); Piles[from].RemoveAt(Piles[from].Count - 1); Moves++; Selected = -1; return true;
        }
        public bool MoveFreeToPile(int free, int to)
        {
            if (Variant != 1 || free < 0 || free >= 4 || FreeCells[free] < 0 || to < 0 || to >= Piles.Count) return false;
            int card = FreeCells[free]; if (!CanStack(card, Top(to))) return false; FreeCells[free] = -1; Piles[to].Add(card); Moves++; return true;
        }
        public bool FreeToFoundation(int free)
        {
            if (Variant != 1 || free < 0 || free >= 4 || FreeCells[free] < 0) return false; int card = FreeCells[free], suit = PlayingCard.Suit(card), rank = PlayingCard.Rank(card);
            if (Foundations[suit] != rank) return false; FreeCells[free] = -1; Foundations[suit]++; Moves++; Score += 10; return true;
        }
        void CheckSpider(int pile)
        {
            if (Variant < 2 || Piles[pile].Count < 13) return; int start = Piles[pile].Count - 13, suit = PlayingCard.Suit(Piles[pile][start]);
            for (int n = 0; n < 13; n++) { int c = Piles[pile][start + n]; if (PlayingCard.Suit(c) != suit || PlayingCard.Rank(c) != 12 - n) return; }
            Piles[pile].RemoveRange(start, 13); Completed++; Score += 100;
        }
        public CardStackSave Save()
        {
            var cards = new List<int>(); var starts = new int[Piles.Count]; var counts = new int[Piles.Count];
            for (int i = 0; i < Piles.Count; i++) { starts[i] = cards.Count; counts[i] = Piles[i].Count; cards.AddRange(Piles[i]); }
            return new CardStackSave { variant = Variant, difficulty = Difficulty, moves = Moves, score = Score, completed = Completed, selected = Selected, cards = cards.ToArray(), starts = starts, counts = counts, stock = Stock.ToArray(), waste = Waste.ToArray(), foundations = (int[])Foundations.Clone(), freeCells = (int[])FreeCells.Clone() };
        }
        public static CardStackBoard FromSave(CardStackSave s)
        {
            if (s == null || s.version != 1 || s.starts == null || s.counts == null || s.cards == null || s.starts.Length != s.counts.Length) throw new ArgumentException();
            var b = new CardStackBoard(1, s.difficulty, s.variant); b.Piles.Clear();
            for (int i = 0; i < s.starts.Length; i++) b.Piles.Add(s.cards.Skip(s.starts[i]).Take(s.counts[i]).ToList());
            b.Stock = (s.stock ?? new int[0]).ToList(); b.Waste = (s.waste ?? new int[0]).ToList(); b.Foundations = s.foundations ?? new int[4]; b.FreeCells = s.freeCells ?? new[] { -1, -1, -1, -1 }; b.Moves = s.moves; b.Score = s.score; b.Completed = s.completed; b.Selected = s.selected; return b;
        }
    }

    [Serializable] public sealed class ColorCardsSave { public int version = 1, difficulty, currentSuit, discard, cpuCards, moves; public int[] hand, deck; }
    public sealed class ColorCardsBoard
    {
        public int Difficulty, CurrentSuit, Discard, CpuCards = 7, Moves; public List<int> Hand = new List<int>(), Deck = new List<int>();
        public bool Won { get { return Hand.Count == 0; } } public bool Lost { get { return CpuCards <= 0; } }
        public ColorCardsBoard(int seed, int difficulty)
        {
            Difficulty = Math.Max(0, Math.Min(4, difficulty)); Deck = PlayingCard.Deck(2, seed + Difficulty * 103);
            for (int n = 0; n < 7; n++) Hand.Add(Take()); for (int n = 0; n < 21; n++) Take(); Discard = Take(); CurrentSuit = PlayingCard.Suit(Discard);
        }
        int Take() { int i = Deck.Count - 1, c = Deck[i]; Deck.RemoveAt(i); return c; }
        public bool CanPlay(int card) { return PlayingCard.Rank(card) == 7 || PlayingCard.Rank(card) == PlayingCard.Rank(Discard) || PlayingCard.Suit(card) == CurrentSuit; }
        public bool PlayCard(int index)
        {
            if (Won || Lost || index < 0 || index >= Hand.Count || !CanPlay(Hand[index])) return false; Discard = Hand[index]; Hand.RemoveAt(index); CurrentSuit = PlayingCard.Suit(Discard); Moves++; CpuTurn(); return true;
        }
        public bool Draw()
        {
            if (Won || Lost || Deck.Count == 0) return false; Hand.Add(Take()); Moves++; CpuTurn(); return true;
        }
        void CpuTurn() { if (CpuCards <= 0) return; CpuCards--; if (CpuCards < 1 && Hand.Count > 1) CpuCards += 2; }
        public ColorCardsSave Save() { return new ColorCardsSave { difficulty = Difficulty, currentSuit = CurrentSuit, discard = Discard, cpuCards = CpuCards, moves = Moves, hand = Hand.ToArray(), deck = Deck.ToArray() }; }
        public static ColorCardsBoard FromSave(ColorCardsSave s) { if (s == null || s.version != 1 || s.hand == null || s.deck == null) throw new ArgumentException(); var b = new ColorCardsBoard(1, s.difficulty); b.CurrentSuit = s.currentSuit; b.Discard = s.discard; b.CpuCards = s.cpuCards; b.Moves = s.moves; b.Hand = s.hand.ToList(); b.Deck = s.deck.ToList(); return b; }
    }

    [Serializable] public sealed class TrickGameSave
    {
        public int version = 1, game, difficulty, currentPlayer, tricks, userTricks, partnerTricks, opponentTricks, userPoints, opponentPoints, leadSuit = -1; public int[] cards, starts, counts, table;
    }
    public sealed class TrickGameBoard
    {
        public readonly List<List<int>> Hands = new List<List<int>>(); public List<int> Table = new List<int>();
        public int Game, Difficulty, CurrentPlayer, Tricks, UserTricks, PartnerTricks, OpponentTricks, UserPoints, OpponentPoints, LeadSuit = -1;
        public bool Complete { get { return Tricks >= 13; } } public bool UserWon { get { return Game == 0 ? UserPoints <= OpponentPoints : UserTricks + PartnerTricks >= OpponentTricks; } }
        public TrickGameBoard(int seed, int difficulty, int game)
        {
            Game = Math.Max(0, Math.Min(1, game)); Difficulty = Math.Max(0, Math.Min(4, difficulty)); for (int i = 0; i < 4; i++) Hands.Add(new List<int>());
            var deck = PlayingCard.Deck(1, seed + game * 4099 + Difficulty * 71); for (int n = 0; n < 52; n++) Hands[n % 4].Add(deck[n]); for (int p = 0; p < 4; p++) Hands[p].Sort(); CurrentPlayer = 0;
        }
        public bool Legal(int player, int index)
        {
            if (Complete || player < 0 || player >= 4 || index < 0 || index >= Hands[player].Count) return false; if (LeadSuit < 0) return true;
            int card = Hands[player][index]; if (PlayingCard.Suit(card) == LeadSuit) return true; return !Hands[player].Any(c => PlayingCard.Suit(c) == LeadSuit);
        }
        public bool PlayUser(int index)
        {
            if (CurrentPlayer != 0 || !Legal(0, index)) return false; Play(0, index); while (Table.Count < 4) { int p = CurrentPlayer, choice = ChooseBot(p); Play(p, choice); } FinishTrick(); return true;
        }
        int ChooseBot(int player)
        {
            var legal = Enumerable.Range(0, Hands[player].Count).Where(i => Legal(player, i)).ToList(); if (legal.Count == 0) return 0;
            return Difficulty >= 2 ? legal.OrderByDescending(i => PlayingCard.Rank(Hands[player][i])).First() : legal.OrderBy(i => PlayingCard.Rank(Hands[player][i])).First();
        }
        void Play(int player, int index) { int card = Hands[player][index]; Hands[player].RemoveAt(index); if (LeadSuit < 0) LeadSuit = PlayingCard.Suit(card); Table.Add(card); CurrentPlayer = (player + 1) % 4; }
        void FinishTrick()
        {
            int winner = 0, best = -1; for (int i = 0; i < Table.Count; i++) if (PlayingCard.Suit(Table[i]) == LeadSuit && PlayingCard.Rank(Table[i]) > best) { best = PlayingCard.Rank(Table[i]); winner = i; }
            if (winner == 0) UserTricks++; else if (winner == 2) PartnerTricks++; else OpponentTricks++;
            if (Game == 0) { int points = Table.Sum(c => PlayingCard.Suit(c) == 2 ? 1 : PlayingCard.Suit(c) == 3 && PlayingCard.Rank(c) == 11 ? 13 : 0); if (winner == 0 || winner == 2) UserPoints += points; else OpponentPoints += points; }
            Tricks++; Table.Clear(); LeadSuit = -1; CurrentPlayer = 0;
        }
        public TrickGameSave Save()
        {
            var cards = new List<int>(); var starts = new int[4]; var counts = new int[4]; for (int i = 0; i < 4; i++) { starts[i] = cards.Count; counts[i] = Hands[i].Count; cards.AddRange(Hands[i]); }
            return new TrickGameSave { game = Game, difficulty = Difficulty, currentPlayer = CurrentPlayer, tricks = Tricks, userTricks = UserTricks, partnerTricks = PartnerTricks, opponentTricks = OpponentTricks, userPoints = UserPoints, opponentPoints = OpponentPoints, leadSuit = LeadSuit, cards = cards.ToArray(), starts = starts, counts = counts, table = Table.ToArray() };
        }
        public static TrickGameBoard FromSave(TrickGameSave s)
        {
            if (s == null || s.version != 1 || s.cards == null || s.starts == null || s.counts == null || s.starts.Length != 4 || s.counts.Length != 4) throw new ArgumentException(); var b = new TrickGameBoard(1, s.difficulty, s.game); b.Hands.Clear();
            for (int i = 0; i < 4; i++) b.Hands.Add(s.cards.Skip(s.starts[i]).Take(s.counts[i]).ToList()); b.Table = (s.table ?? new int[0]).ToList(); b.CurrentPlayer = s.currentPlayer; b.Tricks = s.tricks; b.UserTricks = s.userTricks; b.PartnerTricks = s.partnerTricks; b.OpponentTricks = s.opponentTricks; b.UserPoints = s.userPoints; b.OpponentPoints = s.opponentPoints; b.LeadSuit = s.leadSuit; return b;
        }
    }
}
