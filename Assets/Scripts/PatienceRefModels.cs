using System;
using System.Collections.Generic;
using System.Text;

namespace PocketArcade
{
    // Rules for the reference Solitaire (Klondike), Freecell, Spider Solitaire
    // and Spiderette screens. Values marked [D] come from the original APK data
    // (prefab fields, tutorial / toast strings); [I] marks independent design.
    // No original code is used. C# 5 only (also compiled by Windows PowerShell).
    //
    // Cards: id = copy * 52 + suit * 13 + rank; suit 0..3 = clubs, diamonds,
    // hearts, spades; rank 0..12 = A..K (same as PlayingCard / the card kit).
    public static class PatienceCard
    {
        public static int Suit(int card) { return card % 52 / 13; }
        public static int Rank(int card) { return card % 13; }
        public static bool Red(int card) { int s = Suit(card); return s == 1 || s == 2; }
        public static string Label(int card)
        {
            string[] ranks = { "A", "2", "3", "4", "5", "6", "7", "8", "9", "10", "J", "Q", "K" };
            string[] suits = { "C", "D", "H", "S" };
            return ranks[Rank(card)] + suits[Suit(card)];
        }
        public static void Shuffle(List<int> cards, int seed)
        {
            var random = new Random(seed);
            for (int i = cards.Count - 1; i > 0; i--) { int j = random.Next(i + 1); int t = cards[i]; cards[i] = cards[j]; cards[j] = t; }
        }
        public static List<int> Copy(List<int> source) { return new List<int>(source); }
        public static int[] Flatten(List<int>[] piles, out int[] counts)
        {
            var all = new List<int>(); counts = new int[piles.Length];
            for (int i = 0; i < piles.Length; i++) { counts[i] = piles[i].Count; all.AddRange(piles[i]); }
            return all.ToArray();
        }
        public static List<int>[] Unflatten(int[] cards, int[] counts)
        {
            if (cards == null || counts == null) throw new ArgumentException("Missing piles.");
            var piles = new List<int>[counts.Length]; int at = 0;
            for (int i = 0; i < counts.Length; i++)
            {
                if (counts[i] < 0 || at + counts[i] > cards.Length) throw new ArgumentException("Bad pile counts.");
                piles[i] = new List<int>();
                for (int k = 0; k < counts[i]; k++) piles[i].Add(cards[at + k]);
                at += counts[i];
            }
            if (at != cards.Length) throw new ArgumentException("Bad pile counts.");
            return piles;
        }
    }

    // Reasons a move was refused; the screens map them to the original toasts.
    public enum PatienceRefusal
    {
        None, OnlyAces, OnlyKings, AcesToTop, Basic, NotInOrder, PileTooBig, OnlyOneCard, FreeCellsFull, FreeCellLocked, CantMove, Illegal
    }

    // Deal seeds proven winnable by the bounded solvers above (generated
    // offline by the same model code; 60 per tier). The original ships its own
    // rated level lists instead; these are independently produced.
    public static class PatienceRefSeeds
    {
        public static readonly int[][] Solitaire = {
            new[] {
                1000, 1051, 1102, 1119, 1153, 1170, 1187, 1204, 1221, 1340, 1442, 1527,
                1561, 1663, 1697, 1850, 1884, 1901, 2003, 2054, 2071, 2139, 2173, 2275,
                2309, 2326, 2360, 2428, 2445, 2462, 2547, 2581, 2598, 2632, 2649, 2683,
                2734, 2751, 2904, 2955, 2989, 3006, 3023, 3074, 3091, 3210, 3295, 3312,
                3329, 3397, 3414, 3431, 3448, 3499, 3533, 3550, 3584, 3601, 3635, 3686 },
            new[] {
                101017, 101034, 101051, 101068, 101153, 101221, 101255, 101272, 101289, 101425, 101493, 101510,
                101561, 101578, 101646, 101697, 101799, 101867, 101901, 101918, 101986, 102037, 102054, 102071,
                102105, 102122, 102190, 102224, 102258, 102292, 102360, 102462, 102513, 102547, 102564, 102632,
                102666, 102683, 102734, 102751, 102768, 102785, 102836, 102870, 102921, 102955, 102972, 103023,
                103057, 103125, 103227, 103295, 103312, 103363, 103465, 103499, 103533, 103567, 103584, 103635 },
            new[] {
                201000, 201017, 201068, 201153, 201306, 201391, 201442, 201510, 201527, 201544, 201578, 201595,
                201663, 201714, 201799, 201850, 201867, 201901, 201935, 201952, 202054, 202241, 202275, 202394,
                202428, 202479, 202564, 202615, 202700, 202836, 202853, 202870, 202972, 202989, 203006, 203040,
                203074, 203159, 203193, 203210, 203227, 203244, 203312, 203346, 203397, 203414, 203686, 203754,
                203805, 203873, 204094, 204162, 204196, 204315, 204332, 204434, 204468, 204570, 204655, 204672 }
        };
        // Freecell tiers 2 and 3 share the same usable cells (3 + bonus).
        public static readonly int[][] Freecell = {
            new[] {
                5000, 5013, 5026, 5039, 5065, 5078, 5091, 5117, 5143, 5156, 5169, 5182,
                5195, 5208, 5221, 5234, 5247, 5260, 5286, 5299, 5312, 5325, 5338, 5377,
                5390, 5403, 5416, 5429, 5442, 5481, 5494, 5507, 5520, 5533, 5559, 5572,
                5585, 5598, 5611, 5624, 5637, 5650, 5663, 5676, 5689, 5702, 5715, 5741,
                5754, 5767, 5780, 5793, 5806, 5819, 5832, 5845, 5858, 5884, 5897, 5910 },
            new[] {
                105000, 105013, 105026, 105039, 105052, 105078, 105091, 105117, 105130, 105143, 105156, 105169,
                105221, 105234, 105273, 105286, 105364, 105377, 105390, 105403, 105429, 105442, 105455, 105468,
                105481, 105494, 105507, 105533, 105546, 105559, 105598, 105611, 105637, 105650, 105663, 105676,
                105689, 105702, 105715, 105741, 105793, 105806, 105819, 105832, 105845, 105858, 105871, 105897,
                105910, 105923, 105936, 105962, 105975, 105988, 106001, 106027, 106040, 106053, 106066, 106079 },
            new[] {
                205013, 205039, 205091, 205104, 205117, 205130, 205156, 205182, 205195, 205208, 205221, 205247,
                205299, 205351, 205377, 205390, 205429, 205442, 205455, 205468, 205507, 205520, 205533, 205546,
                205559, 205598, 205624, 205637, 205676, 205715, 205728, 205741, 205754, 205767, 205780, 205793,
                205806, 205845, 205858, 205871, 205884, 205897, 205910, 205923, 205962, 205975, 205988, 206001,
                206014, 206118, 206131, 206157, 206170, 206235, 206248, 206300, 206326, 206352, 206378, 206417 },
            new[] {
                205013, 205039, 205091, 205104, 205117, 205130, 205156, 205182, 205195, 205208, 205221, 205247,
                205299, 205351, 205377, 205390, 205429, 205442, 205455, 205468, 205507, 205520, 205533, 205546,
                205559, 205598, 205624, 205637, 205676, 205715, 205728, 205741, 205754, 205767, 205780, 205793,
                205806, 205845, 205858, 205871, 205884, 205897, 205910, 205923, 205962, 205975, 205988, 206001,
                206014, 206118, 206131, 206157, 206170, 206235, 206248, 206300, 206326, 206352, 206378, 206417 }
        };
    }

    // ===================================================================
    // Solitaire (Klondike)
    // [D] 7 game piles, 4 suit-fixed target piles (screen order hearts,
    //     diamonds, spades, clubs), big pile with a 3-card window,
    //     difficulty = cards dealt at a time (EASY 1, MEDIUM 2, HARD 3),
    //     score reachGamePile 5, reachTargetPile 10, revealCard 0,
    //     resetBigPile {-100, -50, 0}, undo power with a remaining count.
    // [I] score per tier mapping, undo count 3, foundation -> tableau -10,
    //     bounded solver used to prefer winnable deals.
    // ===================================================================
    [Serializable]
    public sealed class SolitaireRefSave
    {
        public int version = 2;
        public int tier, seed, score, moves, undosLeft, recycles;
        public bool vetted;
        public int[] tableau, counts, hidden, stock, waste, foundation;
    }

    public sealed class SolitaireRefBoard
    {
        public const int Columns = 7, Waste = 7, Stock = 8, FoundationBase = 10, StartUndos = 3;
        public static readonly int[] FoundationSuits = { 2, 1, 3, 0 };
        public static readonly int[] RecyclePenalty = { -100, -50, 0 };
        public int Tier, Seed, Score, Moves, UndosLeft, Recycles;
        public bool Vetted;
        public List<int>[] Tableau = new List<int>[Columns];
        public int[] Hidden = new int[Columns];
        public List<int> StockCards = new List<int>(), WasteCards = new List<int>();
        public int[] Foundation = new int[4];
        private readonly List<SolitaireRefSave> _history = new List<SolitaireRefSave>();

        public int Draw { get { return Tier + 1; } }
        public bool Won { get { for (int f = 0; f < 4; f++) if (Foundation[f] < 13) return false; return true; } }
        public bool CanUndo { get { return _history.Count > 0; } }
        public static int TierCount { get { return 3; } }

        private SolitaireRefBoard() { for (int i = 0; i < Columns; i++) Tableau[i] = new List<int>(); }

        public static SolitaireRefBoard Create(int tier, int seed) { return Create(tier, seed, 4, 6000); }

        // Deal number n of a tier: the proven seed list first, then fresh
        // seeds checked by the solver at run time.
        public static SolitaireRefBoard ForDeal(int tier, int n)
        {
            tier = Math.Max(0, Math.Min(2, tier)); n = Math.Max(0, n);
            var seeds = PatienceRefSeeds.Solitaire[tier];
            if (n < seeds.Length) { var b = Deal(tier, seeds[n]); b.Vetted = true; return b; }
            return Create(tier, 700000 + tier * 100000 + n * 31);
        }

        // Deals the seed; if the bounded solver cannot prove it winnable, tries
        // the next seeds (the original picks pre-rated levels instead).
        public static SolitaireRefBoard Create(int tier, int seed, int attempts, int budget)
        {
            SolitaireRefBoard first = null;
            for (int a = 0; a < Math.Max(1, attempts); a++)
            {
                var b = Deal(tier, seed + a * 7919);
                if (first == null) first = b;
                if (budget > 0 && SolitaireRefSolver.Solve(b, budget)) { b.Vetted = true; return b; }
            }
            return first;
        }

        public static SolitaireRefBoard Deal(int tier, int seed)
        {
            var b = new SolitaireRefBoard();
            b.Tier = Math.Max(0, Math.Min(2, tier)); b.Seed = seed; b.UndosLeft = StartUndos;
            var deck = new List<int>(); for (int i = 0; i < 52; i++) deck.Add(i);
            PatienceCard.Shuffle(deck, seed);
            int at = 0;
            for (int c = 0; c < Columns; c++) { for (int n = 0; n <= c; n++) b.Tableau[c].Add(deck[at++]); b.Hidden[c] = c; }
            for (int i = deck.Count - 1; i >= at; i--) b.StockCards.Add(deck[i]);
            return b;
        }

        // Fast copy without history (solver / stuck checks).
        public SolitaireRefBoard Clone()
        {
            var b = new SolitaireRefBoard();
            for (int i = 0; i < Columns; i++) b.Tableau[i] = new List<int>(Tableau[i]);
            b.Hidden = (int[])Hidden.Clone(); b.StockCards = new List<int>(StockCards); b.WasteCards = new List<int>(WasteCards); b.Foundation = (int[])Foundation.Clone();
            b.Tier = Tier; b.Seed = Seed; b.Score = Score; b.Moves = Moves; b.UndosLeft = UndosLeft; b.Recycles = Recycles; b.Vetted = Vetted; b.NoHistory = true;
            return b;
        }
        public bool NoHistory;

        public static int FoundationSlot(int suit) { for (int f = 0; f < 4; f++) if (FoundationSuits[f] == suit) return f; return -1; }
        public int FoundationTop(int slot) { return Foundation[slot] == 0 ? -1 : FoundationSuits[slot] * 13 + Foundation[slot] - 1; }
        public int WasteTop { get { return WasteCards.Count > 0 ? WasteCards[WasteCards.Count - 1] : -1; } }

        // Cards that would move from `from` starting at `index` (tableau run,
        // waste top or foundation top).
        public List<int> Picked(int from, int index)
        {
            var list = new List<int>();
            if (from >= 0 && from < Columns)
            {
                var pile = Tableau[from];
                if (index < Hidden[from] || index < 0 || index >= pile.Count) return list;
                for (int i = index; i < pile.Count; i++) list.Add(pile[i]);
            }
            else if (from == Waste) { if (WasteCards.Count > 0) list.Add(WasteTop); }
            else if (from >= FoundationBase && from < FoundationBase + 4) { int top = FoundationTop(from - FoundationBase); if (top >= 0) list.Add(top); }
            return list;
        }

        public PatienceRefusal Check(int from, int index, int to)
        {
            var cards = Picked(from, index);
            if (cards.Count == 0 || from == to) return PatienceRefusal.Illegal;
            int card = cards[0];
            if (to >= FoundationBase && to < FoundationBase + 4)
            {
                int slot = to - FoundationBase;
                if (cards.Count != 1) return PatienceRefusal.Illegal;
                if (Foundation[slot] == 0 && PatienceCard.Rank(card) != 0) return PatienceRefusal.OnlyAces;
                if (PatienceCard.Suit(card) != FoundationSuits[slot] || PatienceCard.Rank(card) != Foundation[slot]) return PatienceRefusal.Basic;
                return PatienceRefusal.None;
            }
            if (to >= 0 && to < Columns)
            {
                var pile = Tableau[to];
                if (pile.Count == 0) return PatienceCard.Rank(card) == 12 ? PatienceRefusal.None : PatienceRefusal.OnlyKings;
                int target = pile[pile.Count - 1];
                if (PatienceCard.Rank(card) == 0) return PatienceRefusal.AcesToTop;
                if (PatienceCard.Red(card) == PatienceCard.Red(target) || PatienceCard.Rank(target) != PatienceCard.Rank(card) + 1) return PatienceRefusal.Basic;
                return PatienceRefusal.None;
            }
            return PatienceRefusal.Illegal;
        }

        public bool Move(int from, int index, int to)
        {
            if (Check(from, index, to) != PatienceRefusal.None) return false;
            Remember();
            var cards = Picked(from, index);
            if (from < Columns) Tableau[from].RemoveRange(index, cards.Count);
            else if (from == Waste) WasteCards.RemoveAt(WasteCards.Count - 1);
            else Foundation[from - FoundationBase]--;
            if (to >= FoundationBase) { Foundation[to - FoundationBase]++; Score += 10; if (from >= FoundationBase) Score -= 10; }
            else
            {
                Tableau[to].AddRange(cards);
                if (from == Waste) Score += 5;
                if (from >= FoundationBase) Score -= 10;
            }
            if (Score < 0) Score = 0;
            if (from < Columns) Reveal(from);
            Moves++;
            return true;
        }

        private void Reveal(int pile) { if (Hidden[pile] > 0 && Hidden[pile] >= Tableau[pile].Count) Hidden[pile] = Tableau[pile].Count - 1; }

        // Big pile tap: deal Draw cards to the waste, or recycle when empty.
        public bool DrawStock()
        {
            if (StockCards.Count == 0 && WasteCards.Count == 0) return false;
            Remember();
            if (StockCards.Count == 0)
            {
                for (int i = WasteCards.Count - 1; i >= 0; i--) StockCards.Add(WasteCards[i]);
                WasteCards.Clear(); Recycles++;
                Score = Math.Max(0, Score + RecyclePenalty[Tier]);
            }
            else
            {
                int n = Math.Min(Draw, StockCards.Count);
                for (int i = 0; i < n; i++) { WasteCards.Add(StockCards[StockCards.Count - 1]); StockCards.RemoveAt(StockCards.Count - 1); }
            }
            Moves++;
            return true;
        }

        // Tap-to-move target: target pile first, then a game pile ([I] order).
        public int AutoTarget(int from, int index)
        {
            var cards = Picked(from, index);
            if (cards.Count == 0) return -1;
            if (cards.Count == 1 && from < FoundationBase)
            {
                int slot = FoundationSlot(PatienceCard.Suit(cards[0]));
                if (Check(from, index, FoundationBase + slot) == PatienceRefusal.None) return FoundationBase + slot;
            }
            int empty = -1;
            for (int t = 0; t < Columns; t++)
            {
                if (t == from || Check(from, index, t) != PatienceRefusal.None) continue;
                if (Tableau[t].Count == 0) { if (empty < 0 && !(from < Columns && index == 0)) empty = t; continue; }
                return t;
            }
            return empty;
        }

        public bool Undo()
        {
            if (_history.Count == 0 || UndosLeft <= 0) return false;
            var s = _history[_history.Count - 1]; _history.RemoveAt(_history.Count - 1);
            int undos = UndosLeft - 1; int moves = Moves;
            Load(s); UndosLeft = undos; Moves = moves;
            return true;
        }

        public void GrantUndo() { UndosLeft++; }

        private void Remember() { if (NoHistory) return; _history.Add(Save()); if (_history.Count > 400) _history.RemoveAt(0); }

        // Every legal move: {from, index, to}; to == Stock means "tap the big pile".
        public List<int[]> AllMoves(bool includeStock)
        {
            var list = new List<int[]>();
            for (int f = 0; f < Columns; f++)
            {
                var p = Tableau[f]; if (p.Count == 0) continue;
                for (int t = 0; t < Columns; t++)
                {
                    if (t == f) continue;
                    var q = Tableau[t];
                    for (int i = Hidden[f]; i < p.Count; i++)
                    {
                        int card = p[i];
                        bool ok = q.Count == 0 ? PatienceCard.Rank(card) == 12 :
                            PatienceCard.Rank(card) != 0 && PatienceCard.Red(card) != PatienceCard.Red(q[q.Count - 1]) && PatienceCard.Rank(q[q.Count - 1]) == PatienceCard.Rank(card) + 1;
                        if (ok) list.Add(new[] { f, i, t });
                    }
                }
                int last = p[p.Count - 1], slot = FoundationSlot(PatienceCard.Suit(last));
                if (Foundation[slot] == PatienceCard.Rank(last)) list.Add(new[] { f, p.Count - 1, FoundationBase + slot });
            }
            if (WasteCards.Count > 0)
            {
                for (int t = 0; t < Columns; t++) if (Check(Waste, 0, t) == PatienceRefusal.None) list.Add(new[] { Waste, 0, t });
                int top = WasteTop, slot = FoundationSlot(PatienceCard.Suit(top));
                if (Foundation[slot] == PatienceCard.Rank(top)) list.Add(new[] { Waste, 0, FoundationBase + slot });
            }
            if (includeStock && (StockCards.Count > 0 || WasteCards.Count > 0)) list.Add(new[] { Stock, 0, Stock });
            return list;
        }

        // No useful move anywhere, even after cycling the whole big pile [I].
        public bool IsStuck()
        {
            if (Won) return false;
            foreach (var m in AllMoves(false)) if (Useful(m)) return false;
            var copy = Clone(); int cycle = copy.StockCards.Count + copy.WasteCards.Count;
            for (int k = 0; k <= cycle + 1 && cycle > 0; k++)
            {
                copy.UndosLeft = 99; copy.DrawStock();
                if (copy.WasteCards.Count > 0)
                {
                    for (int t = 0; t < Columns; t++) if (copy.Check(Waste, 0, t) == PatienceRefusal.None) return false;
                    for (int s = 0; s < 4; s++) if (copy.Check(Waste, 0, FoundationBase + s) == PatienceRefusal.None) return false;
                }
            }
            return true;
        }

        // A tableau move counts as progress if it reaches a target pile,
        // reveals a card or frees a card that can then go to a target pile.
        public bool Useful(int[] m)
        {
            if (m[0] == Stock) return true;
            if (m[2] >= FoundationBase) return m[0] < FoundationBase;
            if (m[0] == Waste) return true;
            if (m[0] >= FoundationBase) return false;
            int f = m[0], i = m[1];
            if (i == 0) return Hidden[f] == 0 ? false : true;
            if (i == Hidden[f]) return true;
            int below = Tableau[f][i - 1];
            int slot = FoundationSlot(PatienceCard.Suit(below));
            return Foundation[slot] == PatienceCard.Rank(below);
        }

        // One deterministic legal move (tests): progress moves first, else the big pile.
        public bool PlayAnyMove()
        {
            foreach (var m in AllMoves(false)) if (Useful(m)) return Move(m[0], m[1], m[2]);
            return DrawStock();
        }

        public string Key()
        {
            var sb = new StringBuilder();
            for (int c = 0; c < Columns; c++) { sb.Append(Hidden[c]).Append(':'); foreach (int x in Tableau[c]) sb.Append((char)(48 + x)); sb.Append('|'); }
            foreach (int x in StockCards) sb.Append((char)(48 + x)); sb.Append('/');
            foreach (int x in WasteCards) sb.Append((char)(48 + x)); sb.Append('/');
            for (int f = 0; f < 4; f++) sb.Append((char)(48 + Foundation[f]));
            return sb.ToString();
        }

        public SolitaireRefSave Save()
        {
            int[] counts; var cards = PatienceCard.Flatten(Tableau, out counts);
            var s = new SolitaireRefSave();
            s.tier = Tier; s.seed = Seed; s.score = Score; s.moves = Moves; s.undosLeft = UndosLeft; s.recycles = Recycles; s.vetted = Vetted;
            s.tableau = cards; s.counts = counts; s.hidden = (int[])Hidden.Clone(); s.stock = StockCards.ToArray(); s.waste = WasteCards.ToArray(); s.foundation = (int[])Foundation.Clone();
            return s;
        }

        private void Load(SolitaireRefSave s)
        {
            var piles = PatienceCard.Unflatten(s.tableau, s.counts);
            for (int i = 0; i < Columns; i++) Tableau[i] = piles[i];
            Hidden = (int[])s.hidden.Clone(); StockCards = new List<int>(s.stock); WasteCards = new List<int>(s.waste); Foundation = (int[])s.foundation.Clone();
            Tier = s.tier; Seed = s.seed; Score = s.score; Moves = s.moves; UndosLeft = s.undosLeft; Recycles = s.recycles; Vetted = s.vetted;
        }

        public static SolitaireRefBoard FromSave(SolitaireRefSave s)
        {
            if (s == null || s.version != 2) throw new ArgumentException("Unsupported Solitaire save.");
            if (s.counts == null || s.counts.Length != Columns || s.hidden == null || s.hidden.Length != Columns || s.foundation == null || s.foundation.Length != 4 || s.stock == null || s.waste == null)
                throw new ArgumentException("Malformed Solitaire save.");
            if (s.tier < 0 || s.tier > 2) throw new ArgumentException("Bad tier.");
            var b = new SolitaireRefBoard(); b.Load(s);
            var seen = new bool[52]; int total = 0;
            Action<int> mark = c => { if (c < 0 || c >= 52 || seen[c]) throw new ArgumentException("Duplicate or bad card."); seen[c] = true; total++; };
            foreach (int c in s.tableau) mark(c); foreach (int c in s.stock) mark(c); foreach (int c in s.waste) mark(c);
            for (int f = 0; f < 4; f++)
            {
                if (s.foundation[f] < 0 || s.foundation[f] > 13) throw new ArgumentException("Bad foundation.");
                for (int r = 0; r < s.foundation[f]; r++) mark(FoundationSuits[f] * 13 + r);
            }
            if (total != 52) throw new ArgumentException("Missing cards.");
            for (int c = 0; c < Columns; c++)
                if (b.Hidden[c] < 0 || (b.Tableau[c].Count > 0 && b.Hidden[c] >= b.Tableau[c].Count) || (b.Tableau[c].Count == 0 && b.Hidden[c] != 0)) throw new ArgumentException("Bad hidden count.");
            return b;
        }
    }

    // Bounded depth-first search over progress moves (independent design).
    public static class SolitaireRefSolver
    {
        public static int LastNodes;
        public static bool Solve(SolitaireRefBoard start, int budget)
        {
            var seen = new HashSet<string>(); int nodes = 0;
            var b = start.Clone(); b.UndosLeft = 0;
            bool ok = Search(b, seen, ref nodes, budget, 0); LastNodes = nodes; return ok;
        }

        private static bool Search(SolitaireRefBoard b, HashSet<string> seen, ref int nodes, int budget, int stockRun)
        {
            if (b.Won) return true;
            if (++nodes > budget) return false;
            if (!seen.Add(b.Key())) return false;
            var moves = b.AllMoves(false);
            // Order: target piles, reveals, waste plays.
            moves.Sort((x, y) => Rank(b, x).CompareTo(Rank(b, y)));
            foreach (var m in moves)
            {
                if (!b.Useful(m)) continue;
                if (m[0] >= SolitaireRefBoard.FoundationBase) continue;
                var c = b.Clone(); c.Move(m[0], m[1], m[2]);
                if (Search(c, seen, ref nodes, budget, 0)) return true;
                if (nodes > budget) return false;
            }
            int cycle = b.StockCards.Count + b.WasteCards.Count;
            if (cycle > 0 && stockRun <= cycle)
            {
                var c = b.Clone(); c.DrawStock();
                if (Search(c, seen, ref nodes, budget, stockRun + 1)) return true;
            }
            return false;
        }

        private static int Rank(SolitaireRefBoard b, int[] m)
        {
            if (m[2] >= SolitaireRefBoard.FoundationBase) return 0;
            if (m[0] < SolitaireRefBoard.Columns && m[1] == b.Hidden[m[0]] && b.Hidden[m[0]] > 0) return 1;
            if (m[0] == SolitaireRefBoard.Waste) return 2;
            return 3;
        }
    }

    // ===================================================================
    // Freecell
    // [D] 8 game piles, 4 suit-fixed target piles, free-pile layouts with
    //     4 / 5 / 6 places, one extra locked bonus free pile unlocked by a
    //     (video) power, unlimited undos, optional "Automatically move cards
    //     to target pile", auto-finish, pile-size rule "only enforced in
    //     extra hard difficulty", toasts for each refusal.
    // [I] tiers 0..3 = EASY 5+1, MEDIUM 4+1, HARD 3+1, EXTRA HARD 3+1 with
    //     the pile-size rule; safe auto-move rule; bounded solver vetting.
    // ===================================================================
    [Serializable]
    public sealed class FreecellRefSave
    {
        public int version = 2;
        public int tier, seed, moves, undos;
        public bool bonusUnlocked, vetted;
        public int[] tableau, counts, free, foundation;
    }

    public sealed class FreecellRefBoard
    {
        public const int Columns = 8, FoundationBase = 10, FreeBase = 20;
        public static readonly int[] FoundationSuits = { 2, 1, 3, 0 };
        public static readonly int[] CellsPerTier = { 5, 4, 3, 3 };
        public int Tier, Seed, Moves, Undos;
        public bool BonusUnlocked, Vetted, ForceRule;
        public List<int>[] Tableau = new List<int>[Columns];
        public int[] Free, Foundation = new int[4];
        private readonly List<FreecellRefSave> _history = new List<FreecellRefSave>();

        public static int TierCount { get { return 4; } }
        public int Slots { get { return CellsPerTier[Tier] + 1; } }
        public int LockedSlot { get { return BonusUnlocked ? -1 : Slots - 1; } }
        public bool PileSizeRule { get { return Tier >= 3 || ForceRule; } }
        public bool Won { get { for (int f = 0; f < 4; f++) if (Foundation[f] < 13) return false; return true; } }
        public bool CanUndo { get { return _history.Count > 0; } }

        private FreecellRefBoard(int tier)
        {
            Tier = Math.Max(0, Math.Min(3, tier));
            for (int i = 0; i < Columns; i++) Tableau[i] = new List<int>();
            Free = new int[Slots]; for (int i = 0; i < Free.Length; i++) Free[i] = -1;
        }

        public static FreecellRefBoard Create(int tier, int seed) { return Create(tier, seed, 4, 8000); }

        public static FreecellRefBoard ForDeal(int tier, int n)
        {
            tier = Math.Max(0, Math.Min(3, tier)); n = Math.Max(0, n);
            var seeds = PatienceRefSeeds.Freecell[tier];
            if (n < seeds.Length) { var b = Deal(tier, seeds[n]); b.Vetted = true; return b; }
            return Create(tier, 700000 + tier * 100000 + n * 31);
        }

        public static FreecellRefBoard Create(int tier, int seed, int attempts, int budget)
        {
            FreecellRefBoard first = null;
            for (int a = 0; a < Math.Max(1, attempts); a++)
            {
                var b = Deal(tier, seed + a * 7919);
                if (first == null) first = b;
                if (budget > 0 && FreecellRefSolver.Solve(b, budget)) { b.Vetted = true; return b; }
            }
            return first;
        }

        public static FreecellRefBoard Deal(int tier, int seed)
        {
            var b = new FreecellRefBoard(tier); b.Seed = seed;
            var deck = new List<int>(); for (int i = 0; i < 52; i++) deck.Add(i);
            PatienceCard.Shuffle(deck, seed);
            for (int i = 0; i < 52; i++) b.Tableau[i % Columns].Add(deck[i]);
            return b;
        }

        // Fast copy without history (solver).
        public FreecellRefBoard Clone()
        {
            var b = new FreecellRefBoard(Tier);
            for (int i = 0; i < Columns; i++) b.Tableau[i] = new List<int>(Tableau[i]);
            b.Free = (int[])Free.Clone(); b.Foundation = (int[])Foundation.Clone();
            b.Seed = Seed; b.Moves = Moves; b.Undos = Undos; b.BonusUnlocked = BonusUnlocked; b.Vetted = Vetted; b.ForceRule = ForceRule; b.NoHistory = true;
            return b;
        }
        public bool NoHistory;
        public static int FoundationSlot(int suit) { for (int f = 0; f < 4; f++) if (FoundationSuits[f] == suit) return f; return -1; }
        public int FoundationTop(int slot) { return Foundation[slot] == 0 ? -1 : FoundationSuits[slot] * 13 + Foundation[slot] - 1; }
        public int EmptyFreeCells { get { int n = 0; for (int i = 0; i < Free.Length; i++) if (Free[i] < 0 && i != LockedSlot) n++; return n; } }
        public int EmptyColumns(int except) { int n = 0; for (int c = 0; c < Columns; c++) if (c != except && Tableau[c].Count == 0) n++; return n; }

        // Cards you may move at once through free cells and empty columns.
        public int Capacity(int to)
        {
            int cols = EmptyColumns(to >= 0 && to < Columns ? to : -1);
            return (EmptyFreeCells + 1) * (1 << Math.Min(cols, 10));
        }

        public bool InOrder(int pile, int index)
        {
            var p = Tableau[pile];
            for (int i = index + 1; i < p.Count; i++)
                if (PatienceCard.Red(p[i]) == PatienceCard.Red(p[i - 1]) || PatienceCard.Rank(p[i - 1]) != PatienceCard.Rank(p[i]) + 1) return false;
            return true;
        }

        public List<int> Picked(int from, int index)
        {
            var list = new List<int>();
            if (from >= 0 && from < Columns) { var p = Tableau[from]; if (index >= 0 && index < p.Count) for (int i = index; i < p.Count; i++) list.Add(p[i]); }
            else if (from >= FreeBase && from < FreeBase + Free.Length) { if (Free[from - FreeBase] >= 0) list.Add(Free[from - FreeBase]); }
            return list;
        }

        public PatienceRefusal Check(int from, int index, int to)
        {
            var cards = Picked(from, index);
            if (cards.Count == 0 || from == to) return PatienceRefusal.Illegal;
            if (from < Columns && !InOrder(from, index)) return PatienceRefusal.NotInOrder;
            int card = cards[0];
            if (to >= FoundationBase && to < FoundationBase + 4)
            {
                int slot = to - FoundationBase;
                if (cards.Count != 1) return PatienceRefusal.OnlyAces;
                if (PatienceCard.Suit(card) != FoundationSuits[slot] || PatienceCard.Rank(card) != Foundation[slot]) return PatienceRefusal.OnlyAces;
                return PatienceRefusal.None;
            }
            if (to >= FreeBase && to < FreeBase + Free.Length)
            {
                int cell = to - FreeBase;
                if (cell == LockedSlot) return PatienceRefusal.FreeCellLocked;
                if (cards.Count != 1) return PatienceRefusal.OnlyOneCard;
                if (Free[cell] >= 0) return EmptyFreeCells == 0 ? PatienceRefusal.FreeCellsFull : PatienceRefusal.OnlyOneCard;
                return PatienceRefusal.None;
            }
            if (to >= 0 && to < Columns)
            {
                var pile = Tableau[to];
                if (pile.Count > 0)
                {
                    int target = pile[pile.Count - 1];
                    if (PatienceCard.Red(card) == PatienceCard.Red(target) || PatienceCard.Rank(target) != PatienceCard.Rank(card) + 1) return PatienceRefusal.Basic;
                }
                if (PileSizeRule && cards.Count > Capacity(to)) return PatienceRefusal.PileTooBig;
                return PatienceRefusal.None;
            }
            return PatienceRefusal.Illegal;
        }

        public bool Move(int from, int index, int to) { return Move(from, index, to, true); }

        private bool Move(int from, int index, int to, bool remember)
        {
            if (Check(from, index, to) != PatienceRefusal.None) return false;
            if (remember) Remember();
            var cards = Picked(from, index);
            if (from < Columns) Tableau[from].RemoveRange(index, cards.Count); else Free[from - FreeBase] = -1;
            if (to >= FoundationBase && to < FoundationBase + 4) Foundation[to - FoundationBase]++;
            else if (to >= FreeBase) Free[to - FreeBase] = cards[0];
            else Tableau[to].AddRange(cards);
            Moves++;
            return true;
        }

        public bool UnlockBonus() { if (BonusUnlocked) return false; BonusUnlocked = true; return true; }

        // Tap-to-move: target pile, then a matching column, then an empty
        // column, then a free cell ([I] order).
        public int AutoTarget(int from, int index)
        {
            var cards = Picked(from, index);
            if (cards.Count == 0) return -1;
            if (cards.Count == 1)
            {
                int slot = FoundationSlot(PatienceCard.Suit(cards[0]));
                if (Check(from, index, FoundationBase + slot) == PatienceRefusal.None) return FoundationBase + slot;
            }
            int empty = -1;
            for (int t = 0; t < Columns; t++)
            {
                if (t == from || Check(from, index, t) != PatienceRefusal.None) continue;
                if (Tableau[t].Count == 0) { if (empty < 0 && !(from < Columns && index == 0)) empty = t; continue; }
                return t;
            }
            if (empty >= 0) return empty;
            if (cards.Count == 1 && from < Columns)
                for (int i = 0; i < Free.Length; i++) if (Check(from, index, FreeBase + i) == PatienceRefusal.None) return FreeBase + i;
            return -1;
        }

        // Safe automatic move to a target pile ([I] classic rule: a card goes
        // up when both opposite-colour piles already hold rank - 1).
        public int[] NextSafeAutoMove()
        {
            for (int src = 0; src < Columns + Free.Length; src++)
            {
                int from = src < Columns ? src : FreeBase + src - Columns;
                int card = from < Columns ? (Tableau[from].Count > 0 ? Tableau[from][Tableau[from].Count - 1] : -1) : Free[from - FreeBase];
                if (card < 0) continue;
                int slot = FoundationSlot(PatienceCard.Suit(card)), rank = PatienceCard.Rank(card);
                if (Foundation[slot] != rank) continue;
                bool safe = rank <= 1;
                if (!safe)
                {
                    safe = true;
                    for (int f = 0; f < 4; f++)
                        if (PatienceCard.Red(FoundationSuits[f] * 13) != PatienceCard.Red(card) && Foundation[f] < rank) safe = false;
                }
                if (safe) return new[] { from, from < Columns ? Tableau[from].Count - 1 : 0, FoundationBase + slot };
            }
            return null;
        }

        // Every column already descending: the rest can be sent home.
        public bool CanAutoFinish()
        {
            if (Won) return false;
            for (int c = 0; c < Columns; c++)
            {
                var p = Tableau[c];
                for (int i = 1; i < p.Count; i++) if (PatienceCard.Rank(p[i - 1]) < PatienceCard.Rank(p[i])) return false;
            }
            return true;
        }

        // One move to a target pile, lowest rank first (auto-finish step).
        public int[] NextFinishMove()
        {
            int[] best = null; int bestRank = 99;
            for (int src = 0; src < Columns + Free.Length; src++)
            {
                int from = src < Columns ? src : FreeBase + src - Columns;
                int card = from < Columns ? (Tableau[from].Count > 0 ? Tableau[from][Tableau[from].Count - 1] : -1) : Free[from - FreeBase];
                if (card < 0) continue;
                int slot = FoundationSlot(PatienceCard.Suit(card));
                if (Foundation[slot] == PatienceCard.Rank(card) && PatienceCard.Rank(card) < bestRank)
                { bestRank = PatienceCard.Rank(card); best = new[] { from, from < Columns ? Tableau[from].Count - 1 : 0, FoundationBase + slot }; }
            }
            return best;
        }

        // Applies an automatic move without a separate undo step.
        public bool ApplyAuto(int[] m) { return m != null && Move(m[0], m[1], m[2], false); }

        public bool Undo()
        {
            if (_history.Count == 0) return false;
            var s = _history[_history.Count - 1]; _history.RemoveAt(_history.Count - 1);
            int undos = Undos + 1; bool bonus = BonusUnlocked; int moves = Moves;
            Load(s); Undos = undos; BonusUnlocked = bonus; Moves = moves;
            return true;
        }

        private void Remember() { if (NoHistory) return; _history.Add(Save()); if (_history.Count > 600) _history.RemoveAt(0); }

        public List<int[]> AllMoves()
        {
            var list = new List<int[]>();
            int cellFree = -1;
            for (int c = 0; c < Free.Length; c++) if (Free[c] < 0 && c != LockedSlot) { cellFree = c; break; }
            for (int f = 0; f < Columns; f++)
            {
                var p = Tableau[f]; if (p.Count == 0) continue;
                int start = p.Count - 1;
                while (start > 0 && PatienceCard.Red(p[start]) != PatienceCard.Red(p[start - 1]) && PatienceCard.Rank(p[start - 1]) == PatienceCard.Rank(p[start]) + 1) start--;
                for (int t = 0; t < Columns; t++)
                {
                    if (t == f) continue;
                    var q = Tableau[t];
                    if (q.Count == 0)
                    {
                        for (int i = start; i < p.Count; i++) if (!PileSizeRule || p.Count - i <= Capacity(t)) list.Add(new[] { f, i, t });
                        continue;
                    }
                    int top = q[q.Count - 1], need = PatienceCard.Rank(top) - 1;
                    for (int i = start; i < p.Count; i++)
                        if (PatienceCard.Rank(p[i]) == need && PatienceCard.Red(p[i]) != PatienceCard.Red(top) && (!PileSizeRule || p.Count - i <= Capacity(t))) list.Add(new[] { f, i, t });
                }
                int last = p[p.Count - 1], slot = FoundationSlot(PatienceCard.Suit(last));
                if (Foundation[slot] == PatienceCard.Rank(last)) list.Add(new[] { f, p.Count - 1, FoundationBase + slot });
                if (cellFree >= 0) list.Add(new[] { f, p.Count - 1, FreeBase + cellFree });
            }
            for (int c = 0; c < Free.Length; c++)
            {
                int card = Free[c]; if (card < 0) continue;
                for (int t = 0; t < Columns; t++)
                {
                    var q = Tableau[t];
                    if (q.Count == 0 || (PatienceCard.Red(q[q.Count - 1]) != PatienceCard.Red(card) && PatienceCard.Rank(q[q.Count - 1]) == PatienceCard.Rank(card) + 1)) list.Add(new[] { FreeBase + c, 0, t });
                }
                int slot = FoundationSlot(PatienceCard.Suit(card));
                if (Foundation[slot] == PatienceCard.Rank(card)) list.Add(new[] { FreeBase + c, 0, FoundationBase + slot });
            }
            return list;
        }

        public bool IsStuck()
        {
            if (Won) return false;
            foreach (var m in AllMoves())
            {
                if (m[2] >= FoundationBase && m[2] < FoundationBase + 4) return false;
                if (m[0] < Columns && m[2] < Columns && !(m[1] == 0 && Tableau[m[2]].Count == 0)) return false;
                if (m[0] >= FreeBase && m[2] < Columns) return false;
                if (m[2] >= FreeBase) return false;
            }
            return true;
        }

        public bool PlayAnyMove()
        {
            var moves = AllMoves();
            foreach (var m in moves) if (m[2] >= FoundationBase && m[2] < FoundationBase + 4) return Move(m[0], m[1], m[2]);
            foreach (var m in moves) if (m[0] < Columns && m[2] < Columns && Tableau[m[2]].Count > 0) return Move(m[0], m[1], m[2]);
            foreach (var m in moves) return Move(m[0], m[1], m[2]);
            return false;
        }

        public string Key()
        {
            var cols = new List<string>();
            for (int c = 0; c < Columns; c++) { var sb = new StringBuilder(); foreach (int x in Tableau[c]) sb.Append((char)(48 + x)); cols.Add(sb.ToString()); }
            cols.Sort(string.CompareOrdinal);
            var free = new List<int>(); foreach (int x in Free) if (x >= 0) free.Add(x); free.Sort();
            var key = new StringBuilder(string.Join("|", cols.ToArray())).Append('/');
            foreach (int x in free) key.Append((char)(48 + x));
            return key.ToString();
        }

        public FreecellRefSave Save()
        {
            int[] counts; var cards = PatienceCard.Flatten(Tableau, out counts);
            var s = new FreecellRefSave();
            s.tier = Tier; s.seed = Seed; s.moves = Moves; s.undos = Undos; s.bonusUnlocked = BonusUnlocked; s.vetted = Vetted;
            s.tableau = cards; s.counts = counts; s.free = (int[])Free.Clone(); s.foundation = (int[])Foundation.Clone();
            return s;
        }

        private void Load(FreecellRefSave s)
        {
            var piles = PatienceCard.Unflatten(s.tableau, s.counts);
            for (int i = 0; i < Columns; i++) Tableau[i] = piles[i];
            Tier = s.tier; Seed = s.seed; Moves = s.moves; Undos = s.undos; BonusUnlocked = s.bonusUnlocked; Vetted = s.vetted;
            Free = (int[])s.free.Clone(); Foundation = (int[])s.foundation.Clone();
        }

        public static FreecellRefBoard FromSave(FreecellRefSave s)
        {
            if (s == null || s.version != 2) throw new ArgumentException("Unsupported Freecell save.");
            if (s.tier < 0 || s.tier > 3 || s.counts == null || s.counts.Length != Columns || s.free == null || s.foundation == null || s.foundation.Length != 4)
                throw new ArgumentException("Malformed Freecell save.");
            var b = new FreecellRefBoard(s.tier);
            if (s.free.Length != b.Slots) throw new ArgumentException("Bad free cells.");
            b.Load(s);
            var seen = new bool[52]; int total = 0;
            Action<int> mark = c => { if (c < 0 || c >= 52 || seen[c]) throw new ArgumentException("Duplicate or bad card."); seen[c] = true; total++; };
            foreach (int c in s.tableau) mark(c);
            foreach (int c in s.free) if (c >= 0) mark(c);
            for (int f = 0; f < 4; f++)
            {
                if (s.foundation[f] < 0 || s.foundation[f] > 13) throw new ArgumentException("Bad foundation.");
                for (int r = 0; r < s.foundation[f]; r++) mark(FoundationSuits[f] * 13 + r);
            }
            if (total != 52) throw new ArgumentException("Missing cards.");
            if (!b.BonusUnlocked && b.Free[b.Slots - 1] >= 0) throw new ArgumentException("Card in a locked cell.");
            return b;
        }
    }

    // Bounded best-first DFS (independent design): safe auto-moves are
    // applied immediately; cards move singly through cells (pile-size rule
    // always applied, so a solution is valid on every tier). The bonus cell
    // is not used.
    public static class FreecellRefSolver
    {
        public static int LastNodes;
        public static bool Solve(FreecellRefBoard start, int budget)
        {
            var b = start.Clone(); b.ForceRule = true; b.BonusUnlocked = false;
            var seen = new HashSet<string>(); int nodes = 0;
            bool ok = Search(b, seen, ref nodes, budget); LastNodes = nodes; return ok;
        }

        private static bool Search(FreecellRefBoard b, HashSet<string> seen, ref int nodes, int budget)
        {
            int[] auto; int guard = 0;
            while ((auto = b.NextSafeAutoMove()) != null && guard++ < 60) b.ApplyAuto(auto);
            if (b.Won || b.CanAutoFinish()) return true;
            if (++nodes > budget) return false;
            if (!seen.Add(b.Key())) return false;
            var moves = b.AllMoves();
            var scored = new List<KeyValuePair<int, int[]>>();
            foreach (var m in moves)
            {
                if (m[0] < FreecellRefBoard.Columns && m[2] < FreecellRefBoard.Columns && m[1] == 0 && b.Tableau[m[2]].Count == 0) continue;
                scored.Add(new KeyValuePair<int, int[]>(Score(b, m), m));
            }
            scored.Sort((x, y) => x.Key.CompareTo(y.Key));
            foreach (var pair in scored)
            {
                var c = b.Clone(); c.ForceRule = true; var m = pair.Value;
                if (!c.ApplyAuto(m)) continue;
                if (Search(c, seen, ref nodes, budget)) return true;
                if (nodes > budget) return false;
            }
            return false;
        }

        private static int Score(FreecellRefBoard b, int[] m)
        {
            if (m[2] >= FreecellRefBoard.FoundationBase && m[2] < FreecellRefBoard.FoundationBase + 4) return 0;
            if (m[0] >= FreecellRefBoard.FreeBase && m[2] < FreecellRefBoard.Columns && b.Tableau[m[2]].Count > 0) return 1;
            if (m[0] < FreecellRefBoard.Columns && m[2] < FreecellRefBoard.Columns && b.Tableau[m[2]].Count > 0) return 2 + (b.Tableau[m[0]].Count - m[1] == b.Tableau[m[0]].Count ? 0 : 1);
            if (m[2] >= FreecellRefBoard.FreeBase) return 5 + Depth(b, m[0]);
            return 9;
        }

        // How deep the lowest needed card is (fewer cards above = better).
        private static int Depth(FreecellRefBoard b, int pile)
        {
            if (pile >= FreecellRefBoard.Columns) return 0;
            var p = b.Tableau[pile]; int best = 13;
            for (int i = 0; i < p.Count; i++)
            {
                int slot = FreecellRefBoard.FoundationSlot(PatienceCard.Suit(p[i]));
                if (b.Foundation[slot] == PatienceCard.Rank(p[i])) best = Math.Min(best, p.Count - 1 - i);
            }
            return best;
        }
    }

    // ===================================================================
    // Spider Solitaire / Spiderette
    // [D] Spider: two decks, 10 columns, unlockable 11th column ("Add
    //     Column", tableau scale 0.9), stockpile at the top right, completed
    //     runs fanned at the top left, unlimited undo and redo, toasts "No
    //     moves to undo!", "No moves to redo! ...", "You've already added the
    //     extra column!"; Spiderette: useSingleDeck, 7 columns + unlockable
    //     8th; EXTRA HARD uses two suits (tutorial).
    // [I] tiers EASY / MEDIUM / HARD one suit with deals picked from
    //     candidate seeds by an openness score; deal counts (Spider 54 + 5 x 10,
    //     Spiderette 28 + 24) follow the common rules; dealing needs every
    //     column filled; deals are not solver-proven.
    // ===================================================================
    [Serializable]
    public sealed class SpiderRefSave
    {
        public int version = 2;
        public int tier, seed, moves, undos;
        public bool single, extraColumn;
        public int[] tableau, counts, hidden, stock, completed;
    }

    public sealed class SpiderRefBoard
    {
        public const int StockCode = 50, FoundationCode = 60;
        public int Tier, Seed, Moves, Undos;
        public bool Single, ExtraColumn;
        public List<int>[] Tableau;
        public int[] Hidden;
        public List<int> Stock = new List<int>(), Completed = new List<int>();
        private readonly List<SpiderRefSave> _undo = new List<SpiderRefSave>(), _redo = new List<SpiderRefSave>();

        public static int TierCount { get { return 4; } }
        public int BaseColumns { get { return Single ? 7 : 10; } }
        public int ActiveColumns { get { return BaseColumns + (ExtraColumn ? 1 : 0); } }
        public int Runs { get { return Single ? 4 : 8; } }
        public int Suits { get { return Tier >= 3 ? 2 : 1; } }
        public bool Won { get { return Completed.Count >= Runs; } }
        public bool CanUndo { get { return _undo.Count > 0; } }
        public bool CanRedo { get { return _redo.Count > 0; } }
        public int DealsLeft { get { return (Stock.Count + BaseColumns - 1) / BaseColumns; } }

        private SpiderRefBoard(bool single, int tier)
        {
            Single = single; Tier = Math.Max(0, Math.Min(3, tier));
            Tableau = new List<int>[BaseColumns + 1]; Hidden = new int[BaseColumns + 1];
            for (int i = 0; i < Tableau.Length; i++) Tableau[i] = new List<int>();
        }

        // EASY/MEDIUM/HARD pick the most open, a middle and the least open of
        // six candidate deals; EXTRA HARD uses two suits.
        public static SpiderRefBoard Create(bool single, int tier, int seed)
        {
            tier = Math.Max(0, Math.Min(3, tier));
            if (tier == 3) return Deal(single, tier, seed);
            var candidates = new List<KeyValuePair<int, SpiderRefBoard>>();
            for (int a = 0; a < 6; a++) { var b = Deal(single, tier, seed + a * 7919); candidates.Add(new KeyValuePair<int, SpiderRefBoard>(b.Openness(), b)); }
            candidates.Sort((x, y) => y.Key != x.Key ? y.Key.CompareTo(x.Key) : x.Value.Seed.CompareTo(y.Value.Seed));
            return candidates[tier == 0 ? 0 : tier == 1 ? 2 : 5].Value;
        }

        public static SpiderRefBoard Deal(bool single, int tier, int seed)
        {
            var b = new SpiderRefBoard(single, tier); b.Seed = seed;
            int decks = single ? 1 : 2;
            var deck = new List<int>();
            int[] suitsFor1 = { 3 }; int[] suitsFor2 = { 3, 2 };
            int[] suits = b.Suits == 1 ? suitsFor1 : suitsFor2;
            int copies = decks * 4 / suits.Length;
            // Unique ids: copy * 52 + suit * 13 + rank.
            var used = new Dictionary<int, int>();
            for (int s = 0; s < suits.Length; s++)
                for (int k = 0; k < copies; k++)
                    for (int r = 0; r < 13; r++)
                    {
                        int baseId = suits[s] * 13 + r, copy; used.TryGetValue(baseId, out copy); used[baseId] = copy + 1;
                        deck.Add(copy * 52 + baseId);
                    }
            PatienceCard.Shuffle(deck, seed);
            int at = 0, columns = b.BaseColumns;
            if (single)
            {
                for (int c = 0; c < columns; c++) { for (int n = 0; n <= c; n++) b.Tableau[c].Add(deck[at++]); b.Hidden[c] = c; }
            }
            else
            {
                for (int n = 0; n < 54; n++) b.Tableau[n % columns].Add(deck[at++]);
                for (int c = 0; c < columns; c++) b.Hidden[c] = b.Tableau[c].Count - 1;
            }
            for (int i = deck.Count - 1; i >= at; i--) b.Stock.Add(deck[i]);
            return b;
        }

        public SpiderRefBoard Clone() { return FromSave(Save()); }

        public int Openness()
        {
            int score = 0;
            for (int a = 0; a < BaseColumns; a++)
            {
                if (Tableau[a].Count == 0) continue;
                int card = Tableau[a][Tableau[a].Count - 1];
                for (int b = 0; b < BaseColumns; b++)
                {
                    if (a == b || Tableau[b].Count == 0) continue;
                    int target = Tableau[b][Tableau[b].Count - 1];
                    if (PatienceCard.Rank(target) == PatienceCard.Rank(card) + 1) score += PatienceCard.Suit(target) == PatienceCard.Suit(card) ? 3 : 2;
                }
            }
            return score;
        }

        public bool IsRun(int pile, int index)
        {
            var p = Tableau[pile];
            if (index < Hidden[pile] || index < 0 || index >= p.Count) return false;
            for (int i = index + 1; i < p.Count; i++)
                if (PatienceCard.Suit(p[i]) != PatienceCard.Suit(p[i - 1]) || PatienceCard.Rank(p[i - 1]) != PatienceCard.Rank(p[i]) + 1) return false;
            return true;
        }

        public PatienceRefusal Check(int from, int index, int to)
        {
            if (from < 0 || from >= ActiveColumns || to < 0 || to >= ActiveColumns || from == to) return PatienceRefusal.Illegal;
            var p = Tableau[from];
            if (index < Hidden[from] || index < 0 || index >= p.Count) return PatienceRefusal.Illegal;
            if (!IsRun(from, index)) return PatienceRefusal.NotInOrder;
            var t = Tableau[to];
            if (t.Count == 0) return PatienceRefusal.None;
            return PatienceCard.Rank(t[t.Count - 1]) == PatienceCard.Rank(p[index]) + 1 ? PatienceRefusal.None : PatienceRefusal.Basic;
        }

        // Returns the completed run's suit (or -1) through `completedSuit`.
        public bool Move(int from, int index, int to)
        {
            if (Check(from, index, to) != PatienceRefusal.None) return false;
            Remember();
            var p = Tableau[from]; int n = p.Count - index;
            Tableau[to].AddRange(p.GetRange(index, n)); p.RemoveRange(index, n);
            Reveal(from); Moves++;
            CollectRuns();
            return true;
        }

        public int LastCompletedPile = -1;

        private void CollectRuns()
        {
            LastCompletedPile = -1;
            for (int c = 0; c < ActiveColumns; c++)
            {
                var p = Tableau[c];
                if (p.Count < 13) continue;
                int start = p.Count - 13;
                if (start < Hidden[c] || PatienceCard.Rank(p[start]) != 12 || !IsRun(c, start)) continue;
                Completed.Add(PatienceCard.Suit(p[start]));
                p.RemoveRange(start, 13); Reveal(c); LastCompletedPile = c;
            }
        }

        private void Reveal(int pile) { if (Hidden[pile] > 0 && Hidden[pile] >= Tableau[pile].Count) Hidden[pile] = Tableau[pile].Count - 1; }

        public bool HasEmptyColumn { get { for (int c = 0; c < ActiveColumns; c++) if (Tableau[c].Count == 0) return true; return false; } }

        // [I] Rows are dealt to the original columns only (the unlocked extra
        // column stays a free work column) and need those columns filled.
        public bool HasEmptyBaseColumn { get { for (int c = 0; c < BaseColumns; c++) if (Tableau[c].Count == 0) return true; return false; } }
        public bool CanDeal { get { return Stock.Count > 0 && !HasEmptyBaseColumn; } }

        public bool DealRow()
        {
            if (!CanDeal) return false;
            Remember();
            int n = Math.Min(BaseColumns, Stock.Count);
            for (int c = 0; c < n; c++) { Tableau[c].Add(Stock[Stock.Count - 1]); Stock.RemoveAt(Stock.Count - 1); }
            Moves++;
            CollectRuns();
            return true;
        }

        public bool AddColumn()
        {
            if (ExtraColumn) return false;
            ExtraColumn = true; Tableau[BaseColumns].Clear(); Hidden[BaseColumns] = 0;
            return true;
        }

        // Tap-to-move (FindBestMove): same-suit target, then any matching
        // target, then an empty column (only when it uncovers something).
        public int AutoTarget(int from, int index)
        {
            if (from < 0 || from >= ActiveColumns || !IsRun(from, index)) return -1;
            int card = Tableau[from][index], any = -1, empty = -1;
            for (int t = 0; t < ActiveColumns; t++)
            {
                if (t == from || Check(from, index, t) != PatienceRefusal.None) continue;
                var p = Tableau[t];
                if (p.Count == 0) { if (empty < 0 && index > 0) empty = t; continue; }
                if (PatienceCard.Suit(p[p.Count - 1]) == PatienceCard.Suit(card)) return t;
                if (any < 0) any = t;
            }
            return any >= 0 ? any : empty;
        }

        public bool Undo()
        {
            if (_undo.Count == 0) return false;
            _redo.Add(Save());
            var s = _undo[_undo.Count - 1]; _undo.RemoveAt(_undo.Count - 1);
            int undos = Undos + 1; bool extra = ExtraColumn; int moves = Moves;
            Load(s); Undos = undos; Moves = moves;
            if (extra && !ExtraColumn) ExtraColumn = true;
            return true;
        }

        public bool Redo()
        {
            if (_redo.Count == 0) return false;
            _undo.Add(Save());
            var s = _redo[_redo.Count - 1]; _redo.RemoveAt(_redo.Count - 1);
            int undos = Undos; bool extra = ExtraColumn; int moves = Moves;
            Load(s); Undos = undos; Moves = moves + 1;
            if (extra && !ExtraColumn) ExtraColumn = true;
            return true;
        }

        private void Remember() { _undo.Add(Save()); _redo.Clear(); if (_undo.Count > 800) _undo.RemoveAt(0); }

        public List<int[]> AllMoves()
        {
            var list = new List<int[]>();
            for (int f = 0; f < ActiveColumns; f++)
                for (int i = Hidden[f]; i < Tableau[f].Count; i++)
                    for (int t = 0; t < ActiveColumns; t++) if (Check(f, i, t) == PatienceRefusal.None) list.Add(new[] { f, i, t });
            return list;
        }

        // A move that changes something meaningful (not a pointless shuffle).
        public bool Useful(int[] m)
        {
            int f = m[0], i = m[1], t = m[2];
            if (Tableau[t].Count == 0) return i > 0;
            if (i == Hidden[f]) return true;
            int below = Tableau[f][i - 1];
            bool belowFits = PatienceCard.Rank(below) == PatienceCard.Rank(Tableau[f][i]) + 1 && PatienceCard.Suit(below) == PatienceCard.Suit(Tableau[f][i]);
            if (belowFits) return false;
            int top = Tableau[t][Tableau[t].Count - 1];
            return PatienceCard.Suit(top) == PatienceCard.Suit(Tableau[f][i]) || PatienceCard.Rank(below) != PatienceCard.Rank(Tableau[f][i]) + 1;
        }

        public bool IsStuck()
        {
            if (Won || Stock.Count > 0) return false;
            foreach (var m in AllMoves()) if (Useful(m)) return false;
            return true;
        }

        public bool PlayAnyMove()
        {
            foreach (var m in AllMoves()) if (Useful(m)) return Move(m[0], m[1], m[2]);
            return DealRow();
        }

        public SpiderRefSave Save()
        {
            int[] counts; var cards = PatienceCard.Flatten(Tableau, out counts);
            var s = new SpiderRefSave();
            s.tier = Tier; s.seed = Seed; s.moves = Moves; s.undos = Undos; s.single = Single; s.extraColumn = ExtraColumn;
            s.tableau = cards; s.counts = counts; s.hidden = (int[])Hidden.Clone(); s.stock = Stock.ToArray(); s.completed = Completed.ToArray();
            return s;
        }

        private void Load(SpiderRefSave s)
        {
            var piles = PatienceCard.Unflatten(s.tableau, s.counts);
            for (int i = 0; i < Tableau.Length; i++) Tableau[i] = piles[i];
            Hidden = (int[])s.hidden.Clone(); Stock = new List<int>(s.stock); Completed = new List<int>(s.completed);
            Tier = s.tier; Seed = s.seed; Moves = s.moves; Undos = s.undos; ExtraColumn = s.extraColumn;
        }

        public static SpiderRefBoard FromSave(SpiderRefSave s)
        {
            if (s == null || s.version != 2) throw new ArgumentException("Unsupported Spider save.");
            if (s.tier < 0 || s.tier > 3) throw new ArgumentException("Bad tier.");
            var b = new SpiderRefBoard(s.single, s.tier);
            if (s.counts == null || s.counts.Length != b.Tableau.Length || s.hidden == null || s.hidden.Length != b.Tableau.Length || s.stock == null || s.completed == null)
                throw new ArgumentException("Malformed Spider save.");
            b.Load(s);
            int total = s.tableau.Length + s.stock.Length + s.completed.Length * 13;
            if (total != (s.single ? 52 : 104)) throw new ArgumentException("Missing cards.");
            var seen = new HashSet<int>();
            foreach (int c in s.tableau) if (c < 0 || c >= 416 || !seen.Add(c)) throw new ArgumentException("Duplicate or bad card.");
            foreach (int c in s.stock) if (c < 0 || c >= 416 || !seen.Add(c)) throw new ArgumentException("Duplicate or bad card.");
            for (int c = 0; c < b.Tableau.Length; c++)
                if (b.Hidden[c] < 0 || (b.Tableau[c].Count > 0 && b.Hidden[c] >= b.Tableau[c].Count) || (b.Tableau[c].Count == 0 && b.Hidden[c] != 0)) throw new ArgumentException("Bad hidden count.");
            if (!b.ExtraColumn && b.Tableau[b.BaseColumns].Count > 0) throw new ArgumentException("Cards in a locked column.");
            return b;
        }
    }
}
