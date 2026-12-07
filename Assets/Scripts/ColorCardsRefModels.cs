using System;
using System.Collections.Generic;

namespace PocketArcade
{
    // Saved Color Cards table (save key "colorcards.v2.<tier>"). Codex's
    // "cards.color.v1.<difficulty>" ColorCardsBoard save is left untouched.
    [Serializable]
    public sealed class ColorCardsRefSave
    {
        public int version = 2;
        public int tier;
        public uint rng;
        public int state;
        public int direction;
        public int current;
        public int dealer;
        public int wildSuit;
        public int pending;
        public int vulnerable;
        public int vulnerableWindow;
        public int winner;
        public int turns;
        public int nameSeed;
        public int[] draw, discard, hand0, hand1, hand2, hand3, discardedCounts;
    }

    // Static evidence for these rules (UIReview/apk-ui-analysis-20261126/102_CARDPARTY.md):
    // [D] suits Red/Yellow/Green/Blue/Wild and ranks 0-9, Skip, DrawTwo,
    //     Reverse, Wild, DrawFour (CpSuit / CpRank metadata enums);
    // [D] four players, the user at the bottom and three CPUs left/top/right
    //     (four CardPartyPlayerFrame objects, GameInfo isFourPlayer=1);
    // [D] 8 cards each, play by colour/number/symbol, draw one card instead
    //     (also allowed when a card is playable), Wild = choose a colour,
    //     "+1" card (CpRank.DrawTwo, card text "+1") = next draws 1 and is
    //     skipped, Reverse, Skip, "+4" = next draws 4 and is skipped, first
    //     empty hand wins (tutorial pages 1-9);
    // [D] states SelectWildInitialDiscard / DiscardOrDraw / DiscardOrKeep /
    //     SelectWild / GameOver; Drew(canDiscard) -> Keep or Play; last-card
    //     declaration with a "vulnerable" player and challenges; discards
    //     reclaimed into the draw pile (CpGameState / CpEventKind metadata).
    // [I] deck composition (one 0, two of 1-9 and of each action per colour,
    //     4 Wild + 4 Draw Four = 108), the challenge penalty (2 cards), when the
    //     vulnerability window closes, dealer selection and the CPU heuristics
    //     are independently designed. No original code was used.
    public enum ColorCardsState { SelectDealer = 0, DealerSelected = 1, SelectWildInitialDiscard = 2, DiscardOrDraw = 3, DiscardOrKeep = 4, SelectWild = 5, GameOver = 6 }

    public enum ColorCardsEventKind { TurnStarted, Skipped, Reversed, DrewX, Drew, Kept, Discarded, SelectedSuit, DeclaredLastCard, LostLastCardChallenge, DiscardsReclaimed, WonGame }

    public sealed class ColorCardsEvent
    {
        public ColorCardsEventKind Kind;
        public int Player = -1, Other = -1, Card = -1, Count, Suit = -1;
        public bool CanDiscard;
        public int[] Cards;
        public override string ToString() { return Kind + " p=" + Player + " card=" + ColorCardsRefGame.Label(Card) + " n=" + Count; }
    }

    public sealed class ColorCardsRefGame
    {
        public const int Players = 4, User = 0, InitialCards = 8, CardsForDrawTwo = 1, CardsForDrawFour = 4, ChallengePenalty = 2, DeckSize = 108;
        public const int Red = 0, Yellow = 1, Green = 2, Blue = 3, WildSuit = 4;
        public const int Skip = 10, DrawTwo = 11, Reverse = 12, Wild = 13, DrawFour = 14;
        public const int Tiers = 3;
        // [I] CpDistributedBiasAi weights: chance that a CPU decision favours the
        // user (EASY "AlwaysFavorUser" config name) versus playing for the CPUs.
        public static readonly double[] TierUserFavor = { 1.0, .45, 0 };
        // [D field name] CpBiasedAi._minPlayerDiscardsBeforeDiscardLastCard; [I] values.
        public static readonly int[] TierMinUserDiscards = { 6, 2, 0 };
        public static readonly string[] SuitNames = { "Red", "Yellow", "Green", "Blue", "Wild" };

        private static int[] _suits, _ranks;
        private uint _rng;

        public int Tier;
        public ColorCardsState State;
        public int Direction = 1;
        public int Current, Dealer, Winner = -1, Turns;
        // Picks the three CPU names (UI only).
        public int NameSeed;
        public int CurrentWild = -1;
        public int Pending = -1;
        public int Vulnerable = -1;
        // Number of further actions by other players before the vulnerable
        // player is safe (closes after the next player has acted). [I]
        public int VulnerableWindow;
        public List<int>[] Hands = new List<int>[Players];
        public int[] DiscardedCounts = new int[Players];
        public List<int> DrawPile = new List<int>(), DiscardPile = new List<int>();
        public readonly List<ColorCardsEvent> Events = new List<ColorCardsEvent>();

        private static void EnsureDeck()
        {
            if (_suits != null) return;
            var suits = new List<int>(); var ranks = new List<int>();
            for (int s = 0; s < 4; s++)
            {
                suits.Add(s); ranks.Add(0);
                for (int r = 1; r <= 12; r++) { suits.Add(s); ranks.Add(r); suits.Add(s); ranks.Add(r); }
            }
            for (int k = 0; k < 4; k++) { suits.Add(WildSuit); ranks.Add(Wild); }
            for (int k = 0; k < 4; k++) { suits.Add(WildSuit); ranks.Add(DrawFour); }
            _suits = suits.ToArray(); _ranks = ranks.ToArray();
        }

        public static int SuitOf(int card) { EnsureDeck(); return card < 0 || card >= DeckSize ? -1 : _suits[card]; }
        public static int RankOf(int card) { EnsureDeck(); return card < 0 || card >= DeckSize ? -1 : _ranks[card]; }
        public static bool IsWild(int card) { int r = RankOf(card); return r == Wild || r == DrawFour; }
        public static bool IsAction(int card) { return RankOf(card) >= Skip; }
        // Original CardPartyCardSettings rank texts: 0-9, "S" (Skip), "W" (Wild);
        // Draw Two / Draw Four show "+1" / "+4"; Reverse is an icon.
        public static string Label(int card)
        {
            if (card < 0) return "-";
            int r = RankOf(card);
            string rank = r <= 9 ? r.ToString() : r == Skip ? "S" : r == DrawTwo ? "+1" : r == Reverse ? "R" : r == Wild ? "W" : "+4";
            return SuitNames[SuitOf(card)].Substring(0, 1) + rank;
        }

        private ColorCardsRefGame() { for (int p = 0; p < Players; p++) Hands[p] = new List<int>(); }

        public ColorCardsRefGame(int seed, int tier) : this()
        {
            EnsureDeck();
            Tier = Math.Max(0, Math.Min(Tiers - 1, tier)); NameSeed = seed;
            _rng = (uint)seed * 2654435761u + 0x9E3779B9u; if (_rng == 0) _rng = 1;
            for (int i = 0; i < DeckSize; i++) DrawPile.Add(i);
            Shuffle(DrawPile);
            // SelectDealer [D state]; [I] a random dealer, play starts on the left.
            Dealer = NextInt(Players);
            for (int round = 0; round < InitialCards; round++)
                for (int k = 1; k <= Players; k++) Hands[(Dealer + k) % Players].Add(TakeTop());
            // [I] a Draw Four is never the first discard; it is buried instead.
            while (RankOf(DrawPile[DrawPile.Count - 1]) == DrawFour) { int c = TakeTop(); DrawPile.Insert(NextInt(DrawPile.Count), c); }
            DiscardPile.Add(TakeTop());
            Current = (Dealer + 1) % Players;
            State = RankOf(Top) == Wild ? ColorCardsState.SelectWildInitialDiscard : ColorCardsState.DiscardOrDraw;
            Events.Clear();
        }

        // ---- random numbers (xorshift32, saved with the game) ----
        private uint NextRaw() { uint x = _rng; x ^= x << 13; x ^= x >> 17; x ^= x << 5; _rng = x == 0 ? 1u : x; return _rng; }
        public int NextInt(int max) { return max <= 1 ? 0 : (int)(NextRaw() % (uint)max); }
        public double NextDouble() { return (NextRaw() & 0xFFFFFF) / (double)0x1000000; }
        private void Shuffle(List<int> list) { for (int i = list.Count - 1; i > 0; i--) { int j = NextInt(i + 1); int t = list[i]; list[i] = list[j]; list[j] = t; } }

        public int Top { get { return DiscardPile.Count == 0 ? -1 : DiscardPile[DiscardPile.Count - 1]; } }
        public int CurrentSuit { get { int top = Top; return IsWild(top) ? CurrentWild : SuitOf(top); } }
        public bool IsOver { get { return State == ColorCardsState.GameOver; } }
        public bool UserTurn { get { return !IsOver && Current == User; } }
        public int NextFrom(int from, int direction) { return ((from + direction) % Players + Players) % Players; }
        public int NextPlayer { get { return NextFrom(Current, Direction); } }

        public bool CanDiscard(int card)
        {
            if (card < 0 || IsOver) return false;
            if (IsWild(card)) return true;
            int top = Top; if (top < 0) return true;
            if (SuitOf(card) == CurrentSuit) return true;
            return !IsWild(top) && RankOf(card) == RankOf(top);
        }

        public bool HasAnyDiscards(int player)
        {
            foreach (int c in Hands[player]) if (CanDiscard(c)) return true;
            return false;
        }

        // Cards the given player may tap now (hand highlighting).
        public bool IsPlayable(int player, int card)
        {
            if (IsOver || player != Current) return false;
            if (State == ColorCardsState.DiscardOrDraw) return Hands[player].Contains(card) && CanDiscard(card);
            if (State == ColorCardsState.DiscardOrKeep) return card == Pending;
            return false;
        }

        private ColorCardsEvent Add(ColorCardsEventKind kind, int player)
        {
            var ev = new ColorCardsEvent(); ev.Kind = kind; ev.Player = player; Events.Add(ev); return ev;
        }

        private int TakeTop()
        {
            if (DrawPile.Count == 0) Reclaim();
            if (DrawPile.Count == 0) return -1;
            int c = DrawPile[DrawPile.Count - 1]; DrawPile.RemoveAt(DrawPile.Count - 1); return c;
        }

        private void Reclaim()
        {
            if (DiscardPile.Count <= 1) return;
            int top = Top; var reclaimed = DiscardPile.GetRange(0, DiscardPile.Count - 1);
            DiscardPile.Clear(); DiscardPile.Add(top);
            Shuffle(reclaimed); DrawPile.AddRange(reclaimed);
            var ev = Add(ColorCardsEventKind.DiscardsReclaimed, -1); ev.Count = reclaimed.Count;
        }

        private void PlayerDrawX(int player, int count, int instigator)
        {
            var cards = new List<int>();
            for (int i = 0; i < count; i++) { int c = TakeTop(); if (c < 0) break; Hands[player].Add(c); cards.Add(c); }
            var ev = Add(ColorCardsEventKind.DrewX, player); ev.Other = instigator; ev.Count = cards.Count; ev.Cards = cards.ToArray();
            if (Vulnerable == player && Hands[player].Count > 1) Vulnerable = -1;
        }

        // Another player's action shortens the last-card window. [I]
        private void ActionTaken(int actor)
        {
            if (Vulnerable >= 0 && actor != Vulnerable) { VulnerableWindow--; if (VulnerableWindow <= 0) Vulnerable = -1; }
        }

        private void StartNextTurn(bool skipNext)
        {
            if (IsOver) return;
            int previous = Current, next = NextFrom(Current, Direction);
            if (skipNext)
            {
                var ev = Add(ColorCardsEventKind.Skipped, next); ev.Other = Current;
                next = NextFrom(next, Direction);
            }
            Current = next; Turns++; Pending = -1;
            State = ColorCardsState.DiscardOrDraw;
            var turn = Add(ColorCardsEventKind.TurnStarted, Current); turn.Other = previous; turn.CanDiscard = HasAnyDiscards(Current);
        }

        // User or CPU discards a card from the current player's hand.
        public bool Discard(int card)
        {
            if (IsOver) return false;
            int player = Current;
            if (State == ColorCardsState.DiscardOrKeep) { if (card != Pending) return false; }
            else if (State != ColorCardsState.DiscardOrDraw) return false;
            if (!Hands[player].Contains(card) || !CanDiscard(card)) return false;
            Hands[player].Remove(card); DiscardPile.Add(card); DiscardedCounts[player]++;
            CurrentWild = -1; Pending = -1;
            var ev = Add(ColorCardsEventKind.Discarded, player); ev.Card = card;
            ActionTaken(player);
            if (Hands[player].Count == 0)
            {
                Winner = player; State = ColorCardsState.GameOver; Vulnerable = -1;
                Add(ColorCardsEventKind.WonGame, player);
                return true;
            }
            if (Hands[player].Count == 1) { Vulnerable = player; VulnerableWindow = 1; }
            else if (Vulnerable == player) Vulnerable = -1;
            int rank = RankOf(card);
            if (rank == Wild || rank == DrawFour) { State = ColorCardsState.SelectWild; return true; }
            if (rank == Skip) { StartNextTurn(true); return true; }
            if (rank == Reverse)
            {
                Direction = -Direction;
                var rev = Add(ColorCardsEventKind.Reversed, player); rev.Count = Direction;
                StartNextTurn(false); return true;
            }
            if (rank == DrawTwo) { PlayerDrawX(NextPlayer, CardsForDrawTwo, player); StartNextTurn(true); return true; }
            StartNextTurn(false); return true;
        }

        public bool SelectSuit(int suit)
        {
            if (suit < 0 || suit > 3) return false;
            if (State != ColorCardsState.SelectWild && State != ColorCardsState.SelectWildInitialDiscard) return false;
            bool initial = State == ColorCardsState.SelectWildInitialDiscard;
            CurrentWild = suit;
            var ev = Add(ColorCardsEventKind.SelectedSuit, Current); ev.Suit = suit;
            if (initial) { State = ColorCardsState.DiscardOrDraw; return true; }
            if (RankOf(Top) == DrawFour) { PlayerDrawX(NextPlayer, CardsForDrawFour, Current); StartNextTurn(true); return true; }
            StartNextTurn(false); return true;
        }

        // Draw one card; a playable card can then be played or kept.
        public bool Draw()
        {
            if (IsOver || State != ColorCardsState.DiscardOrDraw) return false;
            int player = Current, card = TakeTop();
            ActionTaken(player);
            if (card < 0) { StartNextTurn(false); return true; }
            Hands[player].Add(card);
            if (Vulnerable == player) Vulnerable = -1;
            bool can = CanDiscard(card);
            var ev = Add(ColorCardsEventKind.Drew, player); ev.Card = card; ev.CanDiscard = can;
            if (can) { Pending = card; State = ColorCardsState.DiscardOrKeep; }
            else StartNextTurn(false);
            return true;
        }

        public bool Keep()
        {
            if (IsOver || State != ColorCardsState.DiscardOrKeep) return false;
            var ev = Add(ColorCardsEventKind.Kept, Current); ev.Card = Pending;
            StartNextTurn(false); return true;
        }

        public bool DeclareLastCard(int player)
        {
            if (IsOver || Vulnerable != player) return false;
            Vulnerable = -1; Add(ColorCardsEventKind.DeclaredLastCard, player); return true;
        }

        public bool ChallengeLastCard(int challenger)
        {
            if (IsOver || Vulnerable < 0 || Vulnerable == challenger) return false;
            int loser = Vulnerable; Vulnerable = -1;
            var ev = Add(ColorCardsEventKind.LostLastCardChallenge, loser); ev.Other = challenger;
            PlayerDrawX(loser, ChallengePenalty, challenger);
            return true;
        }

        // ---- CPU (independent heuristics; CpBiasedAi decisions [D names]) ----
        private bool FavorUser() { return NextDouble() < TierUserFavor[Tier]; }

        public bool CpuShouldChallenge(int cpu)
        {
            if (Vulnerable != User || cpu == User) return false;
            return !FavorUser() && NextDouble() < .85;
        }

        public bool CpuShouldDeclare(int cpu) { return Vulnerable == cpu && (!FavorUser() || NextDouble() < .5); }

        private int ScoreForStrong(int card, int nextCards)
        {
            int r = RankOf(card), score = 10;
            if (r == DrawFour) score = nextCards <= 3 ? 90 : 5;
            else if (r == Wild) score = 4;
            else if (r == DrawTwo || r == Skip) score = nextCards <= 3 ? 80 : 40;
            else if (r == Reverse) score = 30;
            else score = 20 + r;
            int same = 0; foreach (int c in Hands[Current]) if (SuitOf(c) == SuitOf(card) && c != card) same++;
            return score + same * 3;
        }

        // Picks the CPU's card, or -1 to draw.
        public int CpuChooseDiscard()
        {
            var playable = new List<int>();
            foreach (int c in Hands[Current]) if (CanDiscard(c)) playable.Add(c);
            if (playable.Count == 0) return -1;
            bool favorUser = FavorUser();
            int nextCards = Hands[NextPlayer].Count;
            if (favorUser)
            {
                // Hold the last card until the user has discarded enough cards.
                if (Hands[Current].Count == 1 && DiscardedCounts[User] < TierMinUserDiscards[Tier]) return -1;
                if (NextDouble() < .2) return -1;
                // Avoid attacking the user; waste wild cards.
                var mild = new List<int>();
                foreach (int c in playable)
                {
                    int r = RankOf(c);
                    bool hurtsUser = NextPlayer == User && (r == Skip || r == DrawTwo || r == DrawFour);
                    if (!hurtsUser) mild.Add(c);
                }
                if (mild.Count == 0) return NextDouble() < .6 ? -1 : playable[NextInt(playable.Count)];
                return mild[NextInt(mild.Count)];
            }
            int best = playable[0], bestScore = int.MinValue;
            foreach (int c in playable) { int s = ScoreForStrong(c, nextCards); if (s > bestScore) { bestScore = s; best = c; } }
            return best;
        }

        public bool CpuShouldKeep(int card)
        {
            if (FavorUser()) return NextDouble() < .5;
            return IsWild(card) && Hands[Current].Count > 4;
        }

        public int CpuPickSuit()
        {
            if (FavorUser()) return NextInt(4);
            var counts = new int[4];
            foreach (int c in Hands[Current]) { int s = SuitOf(c); if (s >= 0 && s < 4) counts[s]++; }
            int best = NextInt(4);
            for (int s = 0; s < 4; s++) if (counts[s] > counts[best]) best = s;
            return best;
        }

        // One CPU decision step for the current (CPU) player. Returns false when
        // nothing was done (user's turn or game over).
        public bool CpuStep()
        {
            if (IsOver || Current == User) return false;
            switch (State)
            {
                case ColorCardsState.SelectWild:
                case ColorCardsState.SelectWildInitialDiscard:
                    return SelectSuit(CpuPickSuit());
                case ColorCardsState.DiscardOrKeep:
                    if (CpuShouldKeep(Pending)) return Keep();
                    return Discard(Pending);
                case ColorCardsState.DiscardOrDraw:
                    int choice = CpuChooseDiscard();
                    return choice >= 0 ? Discard(choice) : Draw();
            }
            return false;
        }

        // Test helper: the user's deterministic legal move (first playable card,
        // first colour for a wild, otherwise draw / keep).
        public bool UserAutoMove()
        {
            if (IsOver || Current != User) return false;
            if (State == ColorCardsState.SelectWild || State == ColorCardsState.SelectWildInitialDiscard) return SelectSuit(Red);
            if (State == ColorCardsState.DiscardOrKeep) return Discard(Pending);
            foreach (int c in Hands[User]) if (CanDiscard(c)) return Discard(c);
            return Draw();
        }

        public int TotalCards()
        {
            int n = DrawPile.Count + DiscardPile.Count;
            for (int p = 0; p < Players; p++) n += Hands[p].Count;
            return n;
        }

        // ---- saves ----
        public ColorCardsRefSave Save()
        {
            var s = new ColorCardsRefSave();
            s.tier = Tier; s.rng = _rng; s.state = (int)State; s.direction = Direction; s.current = Current; s.dealer = Dealer;
            s.wildSuit = CurrentWild; s.pending = Pending; s.vulnerable = Vulnerable; s.vulnerableWindow = VulnerableWindow;
            s.winner = Winner; s.turns = Turns; s.nameSeed = NameSeed;
            s.draw = DrawPile.ToArray(); s.discard = DiscardPile.ToArray();
            s.hand0 = Hands[0].ToArray(); s.hand1 = Hands[1].ToArray(); s.hand2 = Hands[2].ToArray(); s.hand3 = Hands[3].ToArray();
            s.discardedCounts = (int[])DiscardedCounts.Clone();
            return s;
        }

        public static ColorCardsRefGame FromSave(ColorCardsRefSave s)
        {
            EnsureDeck();
            if (s == null || s.version != 2) throw new ArgumentException("Unsupported Color Cards save.");
            if (s.tier < 0 || s.tier >= Tiers || s.state < 2 || s.state > 6 || (s.direction != 1 && s.direction != -1)) throw new ArgumentException("Bad Color Cards state.");
            if (s.current < 0 || s.current >= Players || s.dealer < 0 || s.dealer >= Players || s.rng == 0) throw new ArgumentException("Bad Color Cards player.");
            if (s.draw == null || s.discard == null || s.hand0 == null || s.hand1 == null || s.hand2 == null || s.hand3 == null || s.discardedCounts == null || s.discardedCounts.Length != Players)
                throw new ArgumentException("Missing Color Cards piles.");
            if (s.discard.Length == 0 || s.wildSuit < -1 || s.wildSuit > 3 || s.vulnerable < -1 || s.vulnerable >= Players || s.winner < -1 || s.winner >= Players || s.turns < 0)
                throw new ArgumentException("Bad Color Cards values.");
            var seen = new bool[DeckSize]; int total = 0;
            foreach (var pile in new[] { s.draw, s.discard, s.hand0, s.hand1, s.hand2, s.hand3 })
                foreach (int c in pile)
                {
                    if (c < 0 || c >= DeckSize || seen[c]) throw new ArgumentException("Bad Color Cards card.");
                    seen[c] = true; total++;
                }
            if (total != DeckSize) throw new ArgumentException("Color Cards deck incomplete.");
            var g = new ColorCardsRefGame();
            g.Tier = s.tier; g._rng = s.rng; g.State = (ColorCardsState)s.state; g.Direction = s.direction; g.Current = s.current; g.Dealer = s.dealer;
            g.CurrentWild = s.wildSuit; g.Pending = s.pending; g.Vulnerable = s.vulnerable; g.VulnerableWindow = s.vulnerableWindow;
            g.Winner = s.winner; g.Turns = s.turns; g.NameSeed = s.nameSeed;
            g.DrawPile.AddRange(s.draw); g.DiscardPile.AddRange(s.discard);
            g.Hands[0].AddRange(s.hand0); g.Hands[1].AddRange(s.hand1); g.Hands[2].AddRange(s.hand2); g.Hands[3].AddRange(s.hand3);
            for (int p = 0; p < Players; p++) { if (s.discardedCounts[p] < 0) throw new ArgumentException("Bad discard count."); g.DiscardedCounts[p] = s.discardedCounts[p]; }
            if (g.State == ColorCardsState.DiscardOrKeep && (g.Pending < 0 || !g.Hands[g.Current].Contains(g.Pending))) throw new ArgumentException("Bad pending card.");
            if (g.State != ColorCardsState.DiscardOrKeep && g.Pending != -1) throw new ArgumentException("Unexpected pending card.");
            if (IsWild(g.Top) && g.CurrentWild < 0 && g.State != ColorCardsState.SelectWild && g.State != ColorCardsState.SelectWildInitialDiscard && g.State != ColorCardsState.GameOver) throw new ArgumentException("Wild without a colour.");
            if ((g.State == ColorCardsState.GameOver) != (g.Winner >= 0)) throw new ArgumentException("Winner mismatch.");
            if (g.Winner >= 0 && g.Hands[g.Winner].Count != 0) throw new ArgumentException("Winner still holds cards.");
            return g;
        }
    }
}
