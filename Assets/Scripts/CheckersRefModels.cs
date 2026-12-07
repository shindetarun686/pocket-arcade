using System;
using System.Collections.Generic;

namespace PocketArcade
{
    // Checkers (23_DAMA) rules and bot for the versus reference screen.
    // Evidence: UIReview/apk-ui-analysis-20261127/23_DAMA.md.
    // [D] ControllerDama: 12 pieces per side (numberOfRedPieces/Blue) on an
    //   8 x 8 board; difficulty intervals Easy 0.5, Medium 0.75, Hard 1;
    //   DamaSettingsModel.TakesForced with default AB boolean true ("Choose the
    //   rule" settings card, one toggle); an "end turn" button offered when a
    //   further jump is possible but not compulsory; a draw offer after N moves
    //   without a capture or a man move (threshold table, 15 at AB 0);
    //   MaybeDoCleverMove: the engine move is used with probability 0 on Easy,
    //   0.5 on Medium and 0.925 on Hard (defaults without AB values);
    //   CheckersEngine.canContinueMoveAfterPromotion exists (value unknown).
    // [D] tutorial: men move one square diagonally forwards onto dark squares;
    //   a piece diagonally in front with an empty square behind it can be
    //   captured; several captures in one turn with the same piece; a man on
    //   the far row becomes a King; Kings move diagonally forwards and
    //   backwards; win by capturing every piece or leaving no legal move.
    // [I] men capture forwards only (tutorial wording), kings move and capture
    //   one square at a time (no flying kings), promotion ends the turn,
    //   longest-capture rule not applied, automatic draw after 80 quiet plies,
    //   our own alpha-beta engine for the "clever" move and a cautious random
    //   move otherwise. Independent code, not recovered original code. C# 5.
    [Serializable]
    public sealed class CheckersRefSave
    {
        public int version = 1;
        public int tier;
        public bool vsBot = true;
        public bool forced = true;
        public int[] cells;
        public int current;
        public int chain = -1;
        public int quiet;
        public int plies;
        public int starter;
        public bool drawAgreed;
        public int undosLeft = 1;
        public bool counted;
        public int nextStarter;
        public int youWins, botWins, draws;
        public int redWins, blueWins;
    }

    public sealed class CheckersRefStep
    {
        public int From, To;
        public int Captured = -1;
        public int CapturedPiece;
        public bool Promoted, ChainContinues, TurnEnded;
    }

    public sealed class CheckersRefGame
    {
        public const int Empty = 0, RedMan = 1, RedKing = 2, BlueMan = 3, BlueKing = 4;
        public const int Red = 0, Blue = 1;       // RED = bottom seat (player), BLUE = top seat (bot)
        public const int Playing = 0, RedWins = 1, BlueWins = 2, Draw = 3;
        public const int ReasonNone = 0, ReasonCaptured = 1, ReasonBlocked = 2, ReasonQuiet = 3, ReasonAgreed = 4;
        public const int TierCount = 3;                 // [D] Easy / Medium / Hard intervals
        public const int PiecesPerSide = 12;            // [D]
        public const int DrawOfferPlies = 15;           // [D] table value, unit [I]
        public const int AutoDrawPlies = 80;            // [I]
        public static readonly float[] CleverChance = { 0f, .5f, .925f };   // [D] MaybeDoCleverMove defaults
        public static readonly int[] EngineDepth = { 2, 4, 6 };              // [I]

        private int[] _cells = new int[64];
        private readonly List<int[]> _undo = new List<int[]>();

        public int Tier { get; private set; }
        public bool VsBot { get; private set; }
        public bool Forced { get; private set; }
        public int Current { get; private set; }
        public int ChainSquare { get; private set; }
        public int QuietPlies { get; private set; }
        public int Plies { get; private set; }
        public int Starter { get; private set; }
        public int Result { get; private set; }
        public int Reason { get; private set; }
        public int UndosLeft { get; private set; }

        public static int ClampTier(int tier) { return tier < 0 ? 0 : tier >= TierCount ? TierCount - 1 : tier; }
        public static bool Dark(int sq) { return (sq / 8 + sq % 8) % 2 == 1; }
        public static int Owner(int piece) { return piece == RedMan || piece == RedKing ? Red : piece == BlueMan || piece == BlueKing ? Blue : -1; }
        public static bool IsKing(int piece) { return piece == RedKing || piece == BlueKing; }

        public CheckersRefGame(int tier, bool vsBot, bool forced, int starter)
        {
            Tier = ClampTier(tier); VsBot = vsBot; Forced = forced; Starter = starter == Blue ? Blue : Red;
            Current = Starter; ChainSquare = -1; UndosLeft = 1;
            for (int sq = 0; sq < 64; sq++)
            {
                int r = sq / 8;
                _cells[sq] = !Dark(sq) ? Empty : r <= 2 ? BlueMan : r >= 5 ? RedMan : Empty;
            }
            UpdateResult();
        }

        private CheckersRefGame() { }

        public CheckersRefGame Clone()
        {
            var g = new CheckersRefGame();
            g._cells = (int[])_cells.Clone();
            g.Tier = Tier; g.VsBot = VsBot; g.Forced = Forced; g.Current = Current; g.ChainSquare = ChainSquare;
            g.QuietPlies = QuietPlies; g.Plies = Plies; g.Starter = Starter; g.Result = Result; g.Reason = Reason; g.UndosLeft = UndosLeft;
            return g;
        }

        public int Cell(int sq) { return _cells[sq]; }
        public bool IsOver { get { return Result != Playing; } }
        public bool IsPlayerTurn { get { return !IsOver && (!VsBot || Current == Red); } }
        public bool IsBotTurn { get { return !IsOver && VsBot && Current == Blue; } }
        public bool InChain { get { return ChainSquare >= 0; } }
        public bool CanFinish { get { return !IsOver && ChainSquare >= 0 && !Forced; } }
        public bool DrawOfferAvailable { get { return !IsOver && ChainSquare < 0 && QuietPlies >= DrawOfferPlies; } }

        public int Count(int side)
        {
            int n = 0;
            for (int i = 0; i < 64; i++) if (Owner(_cells[i]) == side) n++;
            return n;
        }

        private static int Dir(int piece) { return Owner(piece) == Red ? -1 : 1; }

        private void AddJumps(int sq, List<int> list)
        {
            int piece = _cells[sq]; if (piece == Empty) return;
            int side = Owner(piece), r = sq / 8, c = sq % 8;
            for (int dr = -1; dr <= 1; dr += 2)
            {
                if (!IsKing(piece) && dr != Dir(piece)) continue;
                for (int dc = -1; dc <= 1; dc += 2)
                {
                    int mr = r + dr, mc = c + dc, lr = r + 2 * dr, lc = c + 2 * dc;
                    if (lr < 0 || lr > 7 || lc < 0 || lc > 7) continue;
                    int mid = _cells[mr * 8 + mc];
                    if (mid != Empty && Owner(mid) != side && _cells[lr * 8 + lc] == Empty) list.Add(sq * 64 + lr * 8 + lc);
                }
            }
        }

        private void AddSlides(int sq, List<int> list)
        {
            int piece = _cells[sq]; if (piece == Empty) return;
            int r = sq / 8, c = sq % 8;
            for (int dr = -1; dr <= 1; dr += 2)
            {
                if (!IsKing(piece) && dr != Dir(piece)) continue;
                for (int dc = -1; dc <= 1; dc += 2)
                {
                    int nr = r + dr, nc = c + dc;
                    if (nr < 0 || nr > 7 || nc < 0 || nc > 7) continue;
                    if (_cells[nr * 8 + nc] == Empty) list.Add(sq * 64 + nr * 8 + nc);
                }
            }
        }

        public bool HasJump(int side)
        {
            var list = new List<int>();
            for (int sq = 0; sq < 64; sq++) if (Owner(_cells[sq]) == side) { AddJumps(sq, list); if (list.Count > 0) return true; }
            return false;
        }

        // Single steps (from * 64 + to) the current player may make now.
        public List<int> LegalSteps()
        {
            var list = new List<int>();
            if (IsOver) return list;
            if (ChainSquare >= 0) { AddJumps(ChainSquare, list); return list; }
            for (int sq = 0; sq < 64; sq++) if (Owner(_cells[sq]) == Current) AddJumps(sq, list);
            if (list.Count > 0 && Forced) return list;
            for (int sq = 0; sq < 64; sq++) if (Owner(_cells[sq]) == Current) AddSlides(sq, list);
            return list;
        }

        public List<int> StepsFrom(int sq)
        {
            var result = new List<int>();
            foreach (int s in LegalSteps()) if (s / 64 == sq) result.Add(s);
            return result;
        }

        // Pieces that must move (forced captures) - used for the mandatory markers.
        public List<int> MandatoryPieces()
        {
            var result = new List<int>();
            if (IsOver || !Forced) return result;
            if (ChainSquare >= 0) { result.Add(ChainSquare); return result; }
            for (int sq = 0; sq < 64; sq++)
            {
                if (Owner(_cells[sq]) != Current) continue;
                var list = new List<int>(); AddJumps(sq, list);
                if (list.Count > 0) result.Add(sq);
            }
            return result;
        }

        public CheckersRefStep Step(int from, int to)
        {
            if (IsOver) throw new InvalidOperationException("Game over.");
            int code = from * 64 + to;
            if (!LegalSteps().Contains(code)) throw new ArgumentException("Illegal step " + from + "->" + to);
            if (ChainSquare < 0) PushUndo();
            var step = new CheckersRefStep(); step.From = from; step.To = to;
            int piece = _cells[from];
            _cells[to] = piece; _cells[from] = Empty;
            bool jump = Math.Abs(to - from) > 9;
            if (jump)
            {
                int mid = (from + to) / 2;
                step.Captured = mid; step.CapturedPiece = _cells[mid]; _cells[mid] = Empty;
            }
            int row = to / 8;
            if (piece == RedMan && row == 0) { _cells[to] = RedKing; step.Promoted = true; }
            if (piece == BlueMan && row == 7) { _cells[to] = BlueKing; step.Promoted = true; }
            if (ChainSquare < 0)
            {
                Plies++;
                QuietPlies = jump || !IsKing(piece) ? 0 : QuietPlies + 1;
            }
            else QuietPlies = 0;
            if (jump && !step.Promoted)
            {
                var more = new List<int>(); AddJumps(to, more);
                if (more.Count > 0) { ChainSquare = to; step.ChainContinues = true; return step; }
            }
            EndTurn();
            step.TurnEnded = true;
            return step;
        }

        public void FinishTurn()
        {
            if (!CanFinish) throw new InvalidOperationException("Cannot finish now.");
            EndTurn();
        }

        private void EndTurn()
        {
            ChainSquare = -1;
            Current = 1 - Current;
            UpdateResult();
        }

        private void UpdateResult()
        {
            Result = Playing; Reason = ReasonNone;
            if (Count(Current) == 0) { Result = Current == Red ? BlueWins : RedWins; Reason = ReasonCaptured; return; }
            if (LegalSteps().Count == 0) { Result = Current == Red ? BlueWins : RedWins; Reason = ReasonBlocked; return; }
            if (QuietPlies >= AutoDrawPlies) { Result = Draw; Reason = ReasonQuiet; }
        }

        public void AgreeDraw()
        {
            if (IsOver || ChainSquare >= 0) throw new InvalidOperationException("Cannot agree a draw now.");
            Result = Draw; Reason = ReasonAgreed;
        }

        public bool BotAcceptsDraw()
        {
            int view = Evaluate(this, Blue);
            return view <= 120;
        }

        // ---- Undo (vs Bot): back to the start of the player's last turn ----
        private void PushUndo()
        {
            var snap = new int[68];
            Array.Copy(_cells, snap, 64);
            snap[64] = Current; snap[65] = QuietPlies; snap[66] = Plies; snap[67] = 0;
            _undo.Add(snap);
            if (_undo.Count > 200) _undo.RemoveAt(0);
        }

        public bool CanUndo
        {
            get
            {
                if (!VsBot || IsOver || UndosLeft <= 0 || Current != Red || ChainSquare >= 0) return false;
                foreach (var s in _undo) if (s[64] == Red) return true;
                return false;
            }
        }

        public bool Undo()
        {
            if (!CanUndo) return false;
            int index = _undo.Count - 1;
            while (index >= 0 && _undo[index][64] != Red) index--;
            if (index < 0) return false;
            var snap = _undo[index];
            Array.Copy(snap, _cells, 64);
            Current = snap[64]; QuietPlies = snap[65]; Plies = snap[66]; ChainSquare = -1;
            _undo.RemoveRange(index, _undo.Count - index);
            UndosLeft--;
            UpdateResult();
            return true;
        }

        // ---- Full turns (bot and tests) ----
        // Each sequence = from, to1, to2, ... (one single step per entry after the first).
        public List<int[]> LegalSequences()
        {
            var result = new List<int[]>();
            if (IsOver) return result;
            var path = new List<int>();
            if (ChainSquare >= 0) { path.Add(ChainSquare); Extend(this, path, result, true); return result; }
            foreach (int s in LegalSteps())
            {
                var g = Clone();
                var step = g.Step(s / 64, s % 64);
                path.Clear(); path.Add(s / 64); path.Add(s % 64);
                if (step.ChainContinues)
                {
                    if (!g.Forced) result.Add(path.ToArray());
                    Extend(g, path, result, false);
                }
                else result.Add(path.ToArray());
            }
            return result;
        }

        private static void Extend(CheckersRefGame g, List<int> path, List<int[]> result, bool fromChain)
        {
            foreach (int s in g.LegalSteps())
            {
                var next = g.Clone();
                var step = next.Step(s / 64, s % 64);
                path.Add(s % 64);
                if (step.ChainContinues)
                {
                    if (!next.Forced) result.Add(path.ToArray());
                    Extend(next, path, result, false);
                }
                else result.Add(path.ToArray());
                path.RemoveAt(path.Count - 1);
            }
        }

        // Plays a full sequence (finishes the turn when it stops early).
        public void PlaySequence(int[] seq)
        {
            int at = seq[0];
            for (int i = 1; i < seq.Length; i++) { Step(at, seq[i]); at = seq[i]; }
            if (!IsOver && ChainSquare >= 0) FinishTurn();
        }

        // ---- Bot ----
        public static int Evaluate(CheckersRefGame g, int side)
        {
            if (g.Result == RedWins) return side == Red ? 100000 : -100000;
            if (g.Result == BlueWins) return side == Blue ? 100000 : -100000;
            if (g.Result == Draw) return 0;
            int score = 0;
            for (int sq = 0; sq < 64; sq++)
            {
                int p = g._cells[sq]; if (p == Empty) continue;
                int r = sq / 8, c = sq % 8;
                int v = IsKing(p) ? 165 : 100;
                if (!IsKing(p)) v += (Owner(p) == Red ? 7 - r : r) * 4;            // advancement
                if (c == 0 || c == 7) v += 4;                                       // edge safety
                if (!IsKing(p) && (Owner(p) == Red ? r == 7 : r == 0)) v += 6;     // back-row guard
                if (IsKing(p)) v += 6 - (Math.Abs(2 * c - 7) + Math.Abs(2 * r - 7)) / 4;
                score += Owner(p) == side ? v : -v;
            }
            return score;
        }

        private int _nodes;

        private int Negamax(CheckersRefGame g, int depth, int alpha, int beta)
        {
            _nodes++;
            if (g.IsOver || depth <= 0 || _nodes > 40000) return Evaluate(g, g.Current);
            var seqs = g.LegalSequences();
            int best = -1000000;
            foreach (var seq in seqs)
            {
                var next = g.Clone(); next.PlaySequence(seq);
                int score = next.Current == g.Current ? Negamax(next, depth - 1, alpha, beta) : -Negamax(next, depth - 1, -beta, -alpha);
                if (score > best) best = score;
                if (score > alpha) alpha = score;
                if (alpha >= beta) break;
            }
            return best;
        }

        public int[] EngineSequence(int depth, Random rng)
        {
            var seqs = LegalSequences();
            if (seqs.Count == 0) return null;
            _nodes = 0;
            int bestScore = int.MinValue; var best = new List<int[]>();
            foreach (var seq in seqs)
            {
                var next = Clone(); next.PlaySequence(seq);
                int score = -Negamax(next, depth - 1, -1000000, 1000000);
                if (next.IsOver) score = Evaluate(next, Current);
                if (score > bestScore) { bestScore = score; best.Clear(); best.Add(seq); }
                else if (score == bestScore) best.Add(seq);
            }
            return best[rng.Next(best.Count)];
        }

        // [I] Non-engine move: random, but avoids handing over a piece at once when it can.
        public int[] CasualSequence(Random rng)
        {
            var seqs = LegalSequences();
            if (seqs.Count == 0) return null;
            var safe = new List<int[]>();
            foreach (var seq in seqs)
            {
                var next = Clone(); next.PlaySequence(seq);
                if (next.IsOver || !next.HasJump(next.Current)) safe.Add(seq);
            }
            var pool = safe.Count > 0 ? safe : seqs;
            return pool[rng.Next(pool.Count)];
        }

        public int[] ChooseSequence(Random rng)
        {
            bool clever = rng.NextDouble() < CleverChance[Tier];
            return clever ? EngineSequence(EngineDepth[Tier], rng) : CasualSequence(rng);
        }

        // ---- Save ----
        public void WriteTo(CheckersRefSave save)
        {
            save.version = 1; save.tier = Tier; save.vsBot = VsBot; save.forced = Forced;
            save.cells = (int[])_cells.Clone(); save.current = Current; save.chain = ChainSquare;
            save.quiet = QuietPlies; save.plies = Plies; save.starter = Starter;
            save.drawAgreed = Reason == ReasonAgreed; save.undosLeft = UndosLeft;
        }

        public static CheckersRefGame FromSave(CheckersRefSave save)
        {
            if (save == null || save.version != 1) throw new ArgumentException("Unsupported checkers save.");
            if (save.tier < 0 || save.tier >= TierCount) throw new ArgumentException("Bad tier.");
            if (save.cells == null || save.cells.Length != 64) throw new ArgumentException("Bad cells.");
            if (save.current != Red && save.current != Blue) throw new ArgumentException("Bad current.");
            if (save.quiet < 0 || save.plies < 0 || save.undosLeft < 0 || save.undosLeft > 1) throw new ArgumentException("Bad counters.");
            int red = 0, blue = 0;
            for (int sq = 0; sq < 64; sq++)
            {
                int p = save.cells[sq];
                if (p < Empty || p > BlueKing) throw new ArgumentException("Bad piece.");
                if (p != Empty && !Dark(sq)) throw new ArgumentException("Piece on a light square.");
                if (p == RedMan && sq / 8 == 0) throw new ArgumentException("Unpromoted red man on the far row.");
                if (p == BlueMan && sq / 8 == 7) throw new ArgumentException("Unpromoted blue man on the far row.");
                if (Owner(p) == Red) red++; else if (Owner(p) == Blue) blue++;
            }
            if (red > PiecesPerSide || blue > PiecesPerSide) throw new ArgumentException("Too many pieces.");
            var g = new CheckersRefGame();
            g._cells = (int[])save.cells.Clone();
            g.Tier = save.tier; g.VsBot = save.vsBot; g.Forced = save.forced; g.Current = save.current;
            g.QuietPlies = save.quiet; g.Plies = save.plies; g.Starter = save.starter == Blue ? Blue : Red; g.UndosLeft = save.undosLeft;
            g.ChainSquare = -1;
            if (save.chain >= 0)
            {
                if (save.chain > 63 || Owner(save.cells[save.chain]) != save.current) throw new ArgumentException("Bad chain square.");
                var more = new List<int>(); g.AddJumps(save.chain, more);
                if (more.Count == 0) throw new ArgumentException("Chain without a jump.");
                g.ChainSquare = save.chain;
            }
            g.UpdateResult();
            if (save.drawAgreed) { if (g.IsOver || g.ChainSquare >= 0) throw new ArgumentException("Draw state."); g.AgreeDraw(); }
            return g;
        }
    }
}
