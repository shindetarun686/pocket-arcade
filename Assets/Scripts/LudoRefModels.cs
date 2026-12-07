using System;
using System.Collections.Generic;

namespace PocketArcade
{
    // Ludo (70_LUDO) rules, reimplemented independently from the APK's
    // gameplay data (UIReview/apk-ui-analysis-20261127/70_LUDO.md). C# 5 only:
    // the PowerShell model test compiles this file with the C# 5 compiler.
    //   [D] 4 pieces per colour; a 6 is needed to leave the base; a 6 gives
    //       another roll; the third 6 in a row ends the turn unplayed; landing on
    //       an opponent sends it home; the four coloured start squares are the
    //       safe squares (Slot.isSafePlace x4); an exact roll is needed to reach
    //       the home triangle; win with one piece home (GameInfo description)
    //       or all four (settings "Need all 4 pieces"); 2-4 players (settings
    //       1-3 bots, prefab playersCount 2); chanceOf6WithAllLocked 0.33;
    //       bot difficulty intervals Easy 0.1-0.4, Medium 0.5-0.75, Hard
    //       0.75-1.0 with 20 % random variation.
    //   [I] 52-square track with a 5-square home column; a capture takes every
    //       opponent piece on that square; a 6 with no legal move still rolls
    //       again; the bot evaluation (capture / escape / safety / progress) and
    //       the use of the interval value as the chance of the best move.
    [Serializable]
    public sealed class LudoRefSave
    {
        public int version;
        public int players = 2;
        public bool vsBot = true;
        public int tier;
        public bool fourToWin;
        public int[] pieces;
        public int current;
        public int sixes;
        public int phase;
        public int die;
        public bool reRollUsed;
        public int winner = -1;
        public int starter;
        public int moves;
        public float strength;
        public bool counted;
        public int nextStarter;
        public int youWins, botWins, redWins, blueWins;
    }

    public sealed class LudoRefMove
    {
        public int Seat, Piece, Die, From, To;
        public bool LeftBase, Finished, ExtraRoll, GameOver;
        public List<int> CapturedSeats = new List<int>();
        public List<int> CapturedPieces = new List<int>();
    }

    public sealed class LudoRefGame
    {
        public const int TrackLength = 52;      // shared ring
        public const int LastTrackStep = 50;    // progress 0..50 on the ring
        public const int Home = 56;             // 51..55 home column, 56 home triangle
        public const int Base = -1;
        public const int PhaseRoll = 0, PhaseMove = 1, PhaseNoMove = 2;
        public static readonly float[] TierLow = { .1f, .5f, .75f };
        public static readonly float[] TierHigh = { .4f, .75f, 1f };
        public const float VariationPercentage = .2f;
        public const float ChanceOf6WithAllLocked = .33f;

        private readonly int[] _pieces;
        private int _players, _tier, _current, _sixes, _phase, _die, _winner, _starter, _moves;
        private bool _vsBot, _fourToWin, _reRollUsed;
        private float _strength;

        public LudoRefGame(int players, bool vsBot, int tier, bool fourToWin, int starter, Random rng)
        {
            _players = ClampPlayers(players);
            if (!vsBot) _players = 2;
            _vsBot = vsBot; _tier = ClampTier(tier); _fourToWin = fourToWin;
            _pieces = new int[_players * 4];
            for (int i = 0; i < _pieces.Length; i++) _pieces[i] = Base;
            _starter = starter >= 0 && starter < _players ? starter : 0;
            _current = _starter; _winner = -1; _phase = PhaseRoll;
            _strength = TierLow[_tier] + (float)rng.NextDouble() * (TierHigh[_tier] - TierLow[_tier]);
        }

        private LudoRefGame(int players) { _players = players; _pieces = new int[players * 4]; }

        public static int ClampTier(int tier) { return tier < 0 ? 0 : tier > 2 ? 2 : tier; }
        public static int ClampPlayers(int players) { return players < 2 ? 2 : players > 4 ? 4 : players; }

        public int Players { get { return _players; } }
        public int Tier { get { return _tier; } }
        public bool VsBot { get { return _vsBot; } }
        public bool FourToWin { get { return _fourToWin; } }
        public int Current { get { return _current; } }
        public int Phase { get { return _phase; } }
        public int Die { get { return _die; } }
        public int Sixes { get { return _sixes; } }
        public int Winner { get { return _winner; } }
        public bool IsOver { get { return _winner >= 0; } }
        public int Starter { get { return _starter; } }
        public int Moves { get { return _moves; } }
        public float Strength { get { return _strength; } }
        public bool ReRollUsed { get { return _reRollUsed; } }

        // Colour of a seat: 0 red (bottom-left), 1 yellow (top-left), 2 blue
        // (top-right), 3 green (bottom-right), clockwise along the ring as in
        // the APK board (redStart .. yellowStart .. blueStart .. greenStart).
        // Two players sit opposite (red / blue); three are red, blue, green
        // (APK objectsToHideIn3P covers yellow).
        public int ColorOf(int seat)
        {
            if (_players == 2) return seat == 0 ? 0 : 2;
            if (_players == 3) return seat == 0 ? 0 : seat == 1 ? 2 : 3;
            return seat;
        }
        public bool IsBot(int seat) { return _vsBot && seat != 0; }
        public int Progress(int seat, int piece) { return _pieces[seat * 4 + piece]; }
        public int Finished(int seat)
        {
            int n = 0; for (int k = 0; k < 4; k++) if (_pieces[seat * 4 + k] == Home) n++;
            return n;
        }
        public int Best(int seat)
        {
            int best = -1; for (int k = 0; k < 4; k++) best = Math.Max(best, _pieces[seat * 4 + k]);
            return best;
        }

        // Ring square (0..51) of a piece on the track, or -1 off the ring.
        public int Square(int seat, int progress)
        {
            if (progress < 0 || progress > LastTrackStep) return -1;
            return (ColorOf(seat) * 13 + progress) % TrackLength;
        }
        public static bool IsSafeSquare(int square) { return square >= 0 && square % 13 == 0; }

        public bool AllLockedOrFinished(int seat)
        {
            for (int k = 0; k < 4; k++) { int p = _pieces[seat * 4 + k]; if (p != Base && p != Home) return false; }
            return true;
        }

        // Die for the current player: with every piece in the base (or home) a 6
        // shows with probability 0.33 (APK chanceOf6WithAllLocked).
        public int RollValue(Random rng)
        {
            if (AllLockedOrFinished(_current))
                return rng.NextDouble() < ChanceOf6WithAllLocked ? 6 : 1 + rng.Next(5);
            return 1 + rng.Next(6);
        }

        public bool CanMove(int seat, int piece, int die)
        {
            int p = _pieces[seat * 4 + piece];
            if (p == Home) return false;
            if (p == Base) return die == 6;
            return p + die <= Home;
        }

        public List<int> LegalPieces()
        {
            var list = new List<int>();
            if (_phase != PhaseMove || IsOver) return list;
            for (int k = 0; k < 4; k++) if (CanMove(_current, k, _die)) list.Add(k);
            return list;
        }

        // Rolls: returns 0 = choose a piece, 1 = no legal move (after a 6 the
        // player rolls again; otherwise PhaseNoMove: re-roll once or pass),
        // 2 = third six (turn passes unplayed).
        public int Roll(int value)
        {
            if (IsOver || _phase != PhaseRoll) throw new InvalidOperationException("Not waiting for a roll.");
            if (value < 1 || value > 6) throw new ArgumentException("Die 1..6.");
            _die = value;
            if (value == 6)
            {
                _sixes++;
                if (_sixes >= 3) { NextTurn(); return 2; }
            }
            _phase = PhaseMove;
            if (LegalPieces().Count > 0) return 0;
            if (value == 6) { _phase = PhaseRoll; return 1; }   // a 6 rolls again even without a move [I]
            _phase = PhaseNoMove;
            return 1;
        }

        // Free re-roll (settings "Offer re-rolls"), once per turn, for a roll with no move.
        public bool CanReRoll { get { return !IsOver && _phase == PhaseNoMove && !_reRollUsed; } }

        public int ReRoll(int value)
        {
            if (!CanReRoll) throw new InvalidOperationException("No re-roll available.");
            _reRollUsed = true; _phase = PhaseRoll;
            return Roll(value);
        }

        public void Pass()
        {
            if (_phase != PhaseNoMove) throw new InvalidOperationException("Nothing to pass.");
            NextTurn();
        }

        private void NextTurn()
        {
            _current = (_current + 1) % _players; _sixes = 0; _phase = PhaseRoll; _die = 0; _reRollUsed = false;
        }

        public LudoRefMove Play(int piece)
        {
            if (IsOver || _phase != PhaseMove) throw new InvalidOperationException("Not waiting for a move.");
            if (piece < 0 || piece > 3 || !CanMove(_current, piece, _die)) throw new ArgumentException("Illegal piece.");
            var move = new LudoRefMove();
            int seat = _current, index = seat * 4 + piece, from = _pieces[index];
            int to = from == Base ? 0 : from + _die;
            move.Seat = seat; move.Piece = piece; move.Die = _die; move.From = from; move.To = to; move.LeftBase = from == Base;
            _pieces[index] = to; _moves++;
            int square = Square(seat, to);
            if (square >= 0 && !IsSafeSquare(square))
            {
                for (int s = 0; s < _players; s++)
                {
                    if (s == seat) continue;
                    for (int k = 0; k < 4; k++)
                        if (Square(s, _pieces[s * 4 + k]) == square) { _pieces[s * 4 + k] = Base; move.CapturedSeats.Add(s); move.CapturedPieces.Add(k); }
                }
            }
            move.Finished = to == Home;
            if (move.Finished && (!_fourToWin || Finished(seat) == 4)) { _winner = seat; move.GameOver = true; }
            if (move.GameOver) { _phase = PhaseRoll; _die = 0; return move; }
            move.ExtraRoll = _die == 6;
            if (move.ExtraRoll) { _phase = PhaseRoll; _die = 0; }
            else NextTurn();
            return move;
        }

        // ---- bot ----

        public int FirstLegalPiece() { var l = LegalPieces(); return l.Count > 0 ? l[0] : -1; }

        public int ChooseBotPiece(Random rng)
        {
            var legal = LegalPieces();
            if (legal.Count == 0) return -1;
            if (legal.Count == 1) return legal[0];
            float strength = _strength * (1 + VariationPercentage * (float)(rng.NextDouble() * 2 - 1));
            int best = legal[0]; double bestValue = double.MinValue;
            foreach (int k in legal)
            {
                double v = MoveValue(_current, k, _die) + rng.NextDouble() * .01;
                if (v > bestValue) { bestValue = v; best = k; }
            }
            if (rng.NextDouble() < strength) return best;
            return legal[rng.Next(legal.Count)];
        }

        // Threats on a ring square from opponents 1..6 squares behind it.
        public int Threats(int seat, int square)
        {
            if (square < 0 || IsSafeSquare(square)) return 0;
            int n = 0;
            for (int s = 0; s < _players; s++)
            {
                if (s == seat) continue;
                for (int k = 0; k < 4; k++)
                {
                    int p = _pieces[s * 4 + k], sq = Square(s, p);
                    if (sq < 0) continue;
                    int distance = (square - sq + TrackLength) % TrackLength;
                    if (distance >= 1 && distance <= 6 && p + distance <= LastTrackStep) n++;
                }
            }
            return n;
        }

        public double MoveValue(int seat, int piece, int die)
        {
            int from = _pieces[seat * 4 + piece];
            int to = from == Base ? 0 : from + die;
            double v = 0;
            int square = Square(seat, to);
            if (square >= 0 && !IsSafeSquare(square))
                for (int s = 0; s < _players; s++)
                {
                    if (s == seat) continue;
                    for (int k = 0; k < 4; k++)
                    {
                        int p = _pieces[s * 4 + k];
                        if (Square(s, p) == square) v += 60 + p;
                    }
                }
            if (to == Home) v += 45;
            if (from == Base) v += 32;
            if (from <= LastTrackStep && to > LastTrackStep) v += 18;
            if (IsSafeSquare(square)) v += 10;
            int before = from >= 0 ? Threats(seat, Square(seat, from)) : 0;
            int after = Threats(seat, square);
            v += before * 14 - after * 16;
            v += to * .15;
            return v;
        }

        // ---- save ----

        public void WriteTo(LudoRefSave save)
        {
            save.version = 1; save.players = _players; save.vsBot = _vsBot; save.tier = _tier; save.fourToWin = _fourToWin;
            save.pieces = (int[])_pieces.Clone(); save.current = _current; save.sixes = _sixes; save.phase = _phase;
            save.die = _phase != PhaseRoll ? _die : 0; save.reRollUsed = _reRollUsed; save.winner = _winner;
            save.starter = _starter; save.moves = _moves; save.strength = _strength;
        }

        public static LudoRefGame FromSave(LudoRefSave save)
        {
            if (save == null || save.version != 1) throw new ArgumentException("Save version.");
            if (save.players < 2 || save.players > 4 || (!save.vsBot && save.players != 2)) throw new ArgumentException("Players.");
            if (save.pieces == null || save.pieces.Length != save.players * 4) throw new ArgumentException("Pieces.");
            if (save.tier < 0 || save.tier > 2) throw new ArgumentException("Tier.");
            if (save.current < 0 || save.current >= save.players || save.starter < 0 || save.starter >= save.players) throw new ArgumentException("Seat.");
            if (save.sixes < 0 || save.sixes > 2 || save.phase < 0 || save.phase > 2) throw new ArgumentException("Turn.");
            if (save.strength < 0 || save.strength > 1) throw new ArgumentException("Strength.");
            if (save.moves < 0) throw new ArgumentException("Moves.");
            var g = new LudoRefGame(save.players);
            for (int i = 0; i < g._pieces.Length; i++)
            {
                int p = save.pieces[i];
                if (p < Base || p > Home) throw new ArgumentException("Progress.");
                g._pieces[i] = p;
            }
            g._vsBot = save.vsBot; g._tier = save.tier; g._fourToWin = save.fourToWin; g._current = save.current;
            g._sixes = save.sixes; g._phase = save.phase; g._die = save.phase != PhaseRoll ? save.die : 0;
            if (g._phase != PhaseRoll && (g._die < 1 || g._die > 6)) throw new ArgumentException("Die.");
            g._reRollUsed = save.reRollUsed; g._starter = save.starter; g._moves = save.moves; g._strength = save.strength;
            g._winner = -1;
            for (int s = 0; s < g._players; s++)
                if (g.Finished(s) == 4 || (!g._fourToWin && g.Finished(s) > 0)) { if (g._winner >= 0) throw new ArgumentException("Two winners."); g._winner = s; }
            if (save.winner != g._winner) throw new ArgumentException("Winner.");
            if (g._phase == PhaseMove && g.LegalPieces().Count == 0) g._phase = g._die == 6 ? PhaseRoll : PhaseNoMove;
            if (g._phase == PhaseRoll) g._die = 0;
            return g;
        }
    }
}
