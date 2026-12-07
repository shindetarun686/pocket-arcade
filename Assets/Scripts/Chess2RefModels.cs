using System;
using System.Collections.Generic;
using System.Text;

namespace PocketArcade
{
    // Chess (66_CHESS2) rules and bot for the versus reference screen.
    // Evidence: UIReview/apk-ui-analysis-20261127/66_CHESS2.md.
    // [D] ControllerChess2 serialized data: 16 pieces per side
    //   (numeroPezziRossi/Blu), minimumCPUThinkTimeMs 1000, difficulty
    //   intervals Easy 0.25-0.75, Medium 0.75-1, Hard 1-1, random variation
    //   0.2; Difficulty enum Easy/Medium/Hard/Online/ExtraHard (Extra Hard is
    //   an AB-gated fourth tier, "enabling Chess Extra Hard" log string); for
    //   Extra Hard the controller draws the search depth from a weighted table
    //   {1: 0.125, 2: 0.125, 3: 0.75} at the default AB value; draw-offer
    //   threshold table {25, 15, 17, ...} (15 at AB value 0, 25 as fallback);
    //   an undo is granted again after 75 moves; tutorial pages describe the
    //   standard moves, castling, check, checkmate, stalemate and en passant.
    // [I] Independent move generator (copy-make on a 64-square mailbox),
    //   automatic draws (stalemate, threefold repetition, 50-move rule,
    //   insufficient material), how a strength value drives our own
    //   alpha-beta search (depth and blunder chance), the +1 depth offset for
    //   Extra Hard, opening variety, and the bot's answer to a draw offer.
    //   Independent code, not recovered original implementation. C# 5 only.
    [Serializable]
    public sealed class Chess2RefSave
    {
        public int version = 1;
        public int tier;
        public bool vsBot = true;
        public bool playerWhite = true;
        public int[] moves;
        public bool drawAgreed;
        public int undosLeft = 1;
        public int pliesSinceUndo;
        public bool counted;
        public int games;
        public int youWins, botWins, draws;
        public int redWins, blueWins;
    }

    public sealed class Chess2RefMoveInfo
    {
        public int Move, From, To;
        public char Piece, Captured;
        public int CapturedSquare = -1;
        public int RookFrom = -1, RookTo = -1;
        public char Promotion;
        public bool Check, EnPassant;
    }

    // One position. Square 0 = a8 (top left from White's side), 63 = h1.
    // Pieces: PNBRQK white, pnbrqk black, '.' empty.
    public sealed class Chess2RefPos
    {
        public const char Empty = '.';
        public char[] B = new char[64];
        public bool WhiteToMove = true;
        public int Castle;      // 1 = K, 2 = Q, 4 = k, 8 = q
        public int Ep = -1;     // en-passant target square
        public int Half;        // plies since a capture or pawn move
        public int Full = 1;

        public const string StartFen = "rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1";

        public Chess2RefPos Clone()
        {
            var p = new Chess2RefPos();
            Array.Copy(B, p.B, 64);
            p.WhiteToMove = WhiteToMove; p.Castle = Castle; p.Ep = Ep; p.Half = Half; p.Full = Full;
            return p;
        }

        public static Chess2RefPos FromFen(string fen)
        {
            if (fen == null) throw new ArgumentException("FEN missing.");
            string[] parts = fen.Trim().Split(' ');
            if (parts.Length < 2) throw new ArgumentException("FEN needs board and side.");
            var p = new Chess2RefPos();
            for (int i = 0; i < 64; i++) p.B[i] = Empty;
            int sq = 0;
            foreach (char c in parts[0])
            {
                if (c == '/') { if (sq % 8 != 0) throw new ArgumentException("Bad FEN rank."); continue; }
                if (c >= '1' && c <= '8') { sq += c - '0'; continue; }
                if ("pnbrqkPNBRQK".IndexOf(c) < 0 || sq >= 64) throw new ArgumentException("Bad FEN piece.");
                p.B[sq++] = c;
            }
            if (sq != 64) throw new ArgumentException("FEN board size.");
            p.WhiteToMove = parts[1] == "w";
            p.Castle = 0;
            if (parts.Length > 2)
                foreach (char c in parts[2])
                    p.Castle |= c == 'K' ? 1 : c == 'Q' ? 2 : c == 'k' ? 4 : c == 'q' ? 8 : 0;
            p.Ep = parts.Length > 3 && parts[3] != "-" ? Chess2RefGame.ParseSquare(parts[3]) : -1;
            int half, full;
            p.Half = parts.Length > 4 && int.TryParse(parts[4], out half) ? half : 0;
            p.Full = parts.Length > 5 && int.TryParse(parts[5], out full) ? full : 1;
            return p;
        }

        public static bool IsWhite(char c) { return c >= 'A' && c <= 'Z'; }
        public static bool IsBlack(char c) { return c >= 'a' && c <= 'z'; }
        public static char Kind(char c) { return char.ToLowerInvariant(c); }
        private bool Own(char c) { return WhiteToMove ? IsWhite(c) : IsBlack(c); }
        private bool Enemy(char c) { return WhiteToMove ? IsBlack(c) : IsWhite(c); }

        private static readonly int[] KnightDr = { -2, -2, -1, -1, 1, 1, 2, 2 };
        private static readonly int[] KnightDc = { -1, 1, -2, 2, -2, 2, -1, 1 };
        private static readonly int[] KingDr = { -1, -1, -1, 0, 0, 1, 1, 1 };
        private static readonly int[] KingDc = { -1, 0, 1, -1, 1, -1, 0, 1 };

        public int King(bool white)
        {
            char k = white ? 'K' : 'k';
            for (int i = 0; i < 64; i++) if (B[i] == k) return i;
            return -1;
        }

        private char At(int r, int c) { return r < 0 || r > 7 || c < 0 || c > 7 ? '\0' : B[r * 8 + c]; }

        public bool Attacked(int sq, bool byWhite)
        {
            int r = sq / 8, c = sq % 8;
            if (byWhite) { if (At(r + 1, c - 1) == 'P' || At(r + 1, c + 1) == 'P') return true; }
            else if (At(r - 1, c - 1) == 'p' || At(r - 1, c + 1) == 'p') return true;
            char n = byWhite ? 'N' : 'n', k = byWhite ? 'K' : 'k';
            for (int i = 0; i < 8; i++)
            {
                if (At(r + KnightDr[i], c + KnightDc[i]) == n) return true;
                if (At(r + KingDr[i], c + KingDc[i]) == k) return true;
            }
            char rook = byWhite ? 'R' : 'r', bishop = byWhite ? 'B' : 'b', queen = byWhite ? 'Q' : 'q';
            for (int d = 0; d < 8; d++)
            {
                int dr = KingDr[d], dc = KingDc[d];
                bool diagonal = dr != 0 && dc != 0;
                int rr = r + dr, cc = c + dc;
                while (rr >= 0 && rr < 8 && cc >= 0 && cc < 8)
                {
                    char x = B[rr * 8 + cc];
                    if (x != Empty)
                    {
                        if (x == queen || (diagonal ? x == bishop : x == rook)) return true;
                        break;
                    }
                    rr += dr; cc += dc;
                }
            }
            return false;
        }

        public bool InCheck(bool white)
        {
            int k = King(white);
            return k >= 0 && Attacked(k, !white);
        }

        // Move = from | to << 6 | promotion << 12 (1 knight, 2 bishop, 3 rook, 4 queen).
        public static int Encode(int from, int to, int promo) { return from | (to << 6) | (promo << 12); }
        public static int From(int m) { return m & 63; }
        public static int To(int m) { return (m >> 6) & 63; }
        public static int Promo(int m) { return (m >> 12) & 7; }
        public static char PromoKind(int promo) { return promo == 1 ? 'n' : promo == 2 ? 'b' : promo == 3 ? 'r' : promo == 4 ? 'q' : '\0'; }
        public static int PromoCode(char kind) { kind = char.ToLowerInvariant(kind); return kind == 'n' ? 1 : kind == 'b' ? 2 : kind == 'r' ? 3 : kind == 'q' ? 4 : 0; }

        private void AddPawn(List<int> list, int from, int to)
        {
            int row = to / 8;
            if (row == 0 || row == 7) { for (int p = 4; p >= 1; p--) list.Add(Encode(from, to, p)); }
            else list.Add(Encode(from, to, 0));
        }

        public void Pseudo(List<int> list, bool capturesOnly)
        {
            for (int sq = 0; sq < 64; sq++)
            {
                char piece = B[sq];
                if (piece == Empty || !Own(piece)) continue;
                int r = sq / 8, c = sq % 8;
                char kind = Kind(piece);
                if (kind == 'p')
                {
                    int dir = WhiteToMove ? -1 : 1, startRow = WhiteToMove ? 6 : 1, lastRow = WhiteToMove ? 0 : 7;
                    int one = r + dir;
                    if (one >= 0 && one < 8)
                    {
                        if (B[one * 8 + c] == Empty && (!capturesOnly || one == lastRow))
                        {
                            AddPawn(list, sq, one * 8 + c);
                            int two = r + 2 * dir;
                            if (!capturesOnly && r == startRow && B[two * 8 + c] == Empty) list.Add(Encode(sq, two * 8 + c, 0));
                        }
                        for (int dc = -1; dc <= 1; dc += 2)
                        {
                            int cc = c + dc; if (cc < 0 || cc > 7) continue;
                            int to = one * 8 + cc;
                            if (Enemy(B[to]) || to == Ep) AddPawn(list, sq, to);
                        }
                    }
                }
                else if (kind == 'n' || kind == 'k')
                {
                    int[] drs = kind == 'n' ? KnightDr : KingDr, dcs = kind == 'n' ? KnightDc : KingDc;
                    for (int i = 0; i < 8; i++)
                    {
                        int rr = r + drs[i], cc = c + dcs[i];
                        if (rr < 0 || rr > 7 || cc < 0 || cc > 7) continue;
                        char x = B[rr * 8 + cc];
                        if (x == Empty ? !capturesOnly : Enemy(x)) list.Add(Encode(sq, rr * 8 + cc, 0));
                    }
                    if (kind == 'k' && !capturesOnly) AddCastling(list, sq);
                }
                else
                {
                    for (int d = 0; d < 8; d++)
                    {
                        int dr = KingDr[d], dc = KingDc[d];
                        bool diagonal = dr != 0 && dc != 0;
                        if (kind == 'r' && diagonal) continue;
                        if (kind == 'b' && !diagonal) continue;
                        int rr = r + dr, cc = c + dc;
                        while (rr >= 0 && rr < 8 && cc >= 0 && cc < 8)
                        {
                            char x = B[rr * 8 + cc];
                            if (x == Empty) { if (!capturesOnly) list.Add(Encode(sq, rr * 8 + cc, 0)); }
                            else { if (Enemy(x)) list.Add(Encode(sq, rr * 8 + cc, 0)); break; }
                            rr += dr; cc += dc;
                        }
                    }
                }
            }
        }

        private void AddCastling(List<int> list, int sq)
        {
            bool w = WhiteToMove;
            int home = w ? 60 : 4;
            if (sq != home) return;
            char rook = w ? 'R' : 'r';
            int kingSide = w ? 1 : 4, queenSide = w ? 2 : 8;
            if ((Castle & kingSide) != 0 && B[home + 3] == rook && B[home + 1] == Empty && B[home + 2] == Empty
                && !Attacked(home, !w) && !Attacked(home + 1, !w) && !Attacked(home + 2, !w))
                list.Add(Encode(home, home + 2, 0));
            if ((Castle & queenSide) != 0 && B[home - 4] == rook && B[home - 1] == Empty && B[home - 2] == Empty && B[home - 3] == Empty
                && !Attacked(home, !w) && !Attacked(home - 1, !w) && !Attacked(home - 2, !w))
                list.Add(Encode(home, home - 2, 0));
        }

        public Chess2RefPos Apply(int move)
        {
            var p = Clone();
            p.ApplyInPlace(move, null);
            return p;
        }

        public void ApplyInPlace(int move, Chess2RefMoveInfo info)
        {
            int from = From(move), to = To(move), promo = Promo(move);
            char piece = B[from], captured = B[to];
            char kind = Kind(piece);
            bool white = IsWhite(piece);
            int capturedSquare = captured != Empty ? to : -1;
            bool enPassant = false;
            if (kind == 'p' && to == Ep && captured == Empty && from % 8 != to % 8)
            {
                capturedSquare = (from / 8) * 8 + to % 8;
                captured = B[capturedSquare]; B[capturedSquare] = Empty; enPassant = true;
            }
            B[to] = piece; B[from] = Empty;
            int rookFrom = -1, rookTo = -1;
            if (kind == 'k' && Math.Abs(to - from) == 2)
            {
                rookFrom = to > from ? from + 3 : from - 4; rookTo = to > from ? from + 1 : from - 1;
                B[rookTo] = B[rookFrom]; B[rookFrom] = Empty;
            }
            char promotion = '\0';
            if (kind == 'p' && (to / 8 == 0 || to / 8 == 7))
            {
                promotion = PromoKind(promo == 0 ? 4 : promo);
                B[to] = white ? char.ToUpperInvariant(promotion) : promotion;
            }
            if (kind == 'k') Castle &= white ? ~3 : ~12;
            if (from == 63 || to == 63) Castle &= ~1;
            if (from == 56 || to == 56) Castle &= ~2;
            if (from == 7 || to == 7) Castle &= ~4;
            if (from == 0 || to == 0) Castle &= ~8;
            Ep = kind == 'p' && Math.Abs(to - from) == 16 ? (from + to) / 2 : -1;
            Half = kind == 'p' || captured != Empty ? 0 : Half + 1;
            if (!WhiteToMove) Full++;
            WhiteToMove = !WhiteToMove;
            if (info != null)
            {
                info.Move = move; info.From = from; info.To = to; info.Piece = piece; info.Captured = captured;
                info.CapturedSquare = capturedSquare; info.RookFrom = rookFrom; info.RookTo = rookTo;
                info.Promotion = promotion; info.EnPassant = enPassant;
                info.Check = InCheck(WhiteToMove);
            }
        }

        public List<int> Legal()
        {
            var pseudo = new List<int>(48);
            Pseudo(pseudo, false);
            var legal = new List<int>(pseudo.Count);
            bool w = WhiteToMove;
            foreach (int m in pseudo)
            {
                var next = Apply(m);
                if (!next.InCheck(w)) legal.Add(m);
            }
            return legal;
        }

        public bool HasLegal()
        {
            var pseudo = new List<int>(48);
            Pseudo(pseudo, false);
            bool w = WhiteToMove;
            foreach (int m in pseudo) if (!Apply(m).InCheck(w)) return true;
            return false;
        }

        // Repetition key: placement, side, castling, and the en-passant square
        // only when a capture there is actually possible.
        public string Key()
        {
            var sb = new StringBuilder(72);
            sb.Append(B); sb.Append(WhiteToMove ? 'w' : 'b'); sb.Append((char)('a' + Castle));
            if (Ep >= 0)
            {
                char pawn = WhiteToMove ? 'P' : 'p';
                int row = WhiteToMove ? Ep / 8 + 1 : Ep / 8 - 1, col = Ep % 8;
                bool capturable = false;
                for (int dc = -1; dc <= 1; dc += 2)
                {
                    int cc = col + dc;
                    if (cc >= 0 && cc < 8 && row >= 0 && row < 8 && B[row * 8 + cc] == pawn)
                    {
                        int m = Encode(row * 8 + cc, Ep, 0);
                        if (!Apply(m).InCheck(WhiteToMove)) capturable = true;
                    }
                }
                if (capturable) sb.Append(Ep);
            }
            return sb.ToString();
        }

        public bool InsufficientMaterial()
        {
            int minorsW = 0, minorsB = 0, bishopColour = -1; bool mixed = false, knights = false;
            for (int i = 0; i < 64; i++)
            {
                char x = B[i];
                if (x == Empty || Kind(x) == 'k') continue;
                char k = Kind(x);
                if (k == 'p' || k == 'r' || k == 'q') return false;
                if (IsWhite(x)) minorsW++; else minorsB++;
                if (k == 'n') knights = true;
                else
                {
                    int colour = (i / 8 + i % 8) % 2;
                    if (bishopColour < 0) bishopColour = colour; else if (bishopColour != colour) mixed = true;
                }
            }
            if (minorsW + minorsB <= 1) return true;            // K v K, K+minor v K
            if (!knights && !mixed) return true;                 // only bishops, all on one colour
            return false;
        }
    }

    public sealed class Chess2RefGame
    {
        public const int Playing = 0, WhiteWins = 1, BlackWins = 2, Draw = 3;
        public const int ReasonNone = 0, ReasonCheckmate = 1, ReasonStalemate = 2, ReasonRepetition = 3, ReasonFifty = 4, ReasonMaterial = 5, ReasonAgreed = 6;
        public const int TierCount = 4;                 // Easy, Medium, Hard, Extra Hard [D enum + AB gate]
        public const int DrawOfferPlies = 15;           // [D] table value at AB 0; unit (plies) [I]
        public const int UndoGrantPlies = 75;           // [D] ConsiderGrantingUndo fallback
        public const int MinimumBotThinkMs = 1000;      // [D] minimumCPUThinkTimeMs
        public static readonly float[] IntervalMin = { .25f, .75f, 1f };   // [D] difficultyInvervalEasy/Medium/Hard
        public static readonly float[] IntervalMax = { .75f, 1f, 1f };
        public const float RandomVariation = .2f;        // [D] difficultyRandomVariationPercentage
        public static readonly float[] ExtraHardDepthWeights = { .125f, .125f, .75f };   // depth 1, 2, 3 [D]

        private Chess2RefPos _pos;
        private readonly List<int> _moves = new List<int>();
        private readonly List<string> _keys = new List<string>();
        private readonly List<Chess2RefPos> _history = new List<Chess2RefPos>();

        public int Tier { get; private set; }
        public bool VsBot { get; private set; }
        public bool PlayerWhite { get; private set; }
        public int Result { get; private set; }
        public int Reason { get; private set; }
        public int UndosLeft { get; private set; }
        public int PliesSinceUndo { get; private set; }
        public int LastNodes { get; private set; }
        public int LastDepth { get; private set; }
        // Wall-clock cap for one bot search in milliseconds (0 = node cap only).
        // The WebGL player searches on the main thread, so the screen sets a
        // cap to keep the frame short; tests leave it at 0 for repeatable moves [I].
        public int TimeBudgetMs { get; set; }

        public static int ClampTier(int tier) { return tier < 0 ? 0 : tier >= TierCount ? TierCount - 1 : tier; }

        public Chess2RefGame(int tier, bool vsBot, bool playerWhite) : this(tier, vsBot, playerWhite, Chess2RefPos.StartFen) { }

        public Chess2RefGame(int tier, bool vsBot, bool playerWhite, string fen)
        {
            Tier = ClampTier(tier); VsBot = vsBot; PlayerWhite = playerWhite; UndosLeft = 1;
            _pos = Chess2RefPos.FromFen(fen);
            _history.Add(_pos.Clone()); _keys.Add(_pos.Key());
            UpdateResult();
        }

        public bool WhiteToMove { get { return _pos.WhiteToMove; } }
        public bool IsOver { get { return Result != Playing; } }
        public int Plies { get { return _moves.Count; } }
        public int HalfmoveClock { get { return _pos.Half; } }
        public char PieceAt(int sq) { return _pos.B[sq]; }
        public int LastMove { get { return _moves.Count == 0 ? -1 : _moves[_moves.Count - 1]; } }
        public bool IsPlayerTurn { get { return !IsOver && (!VsBot || _pos.WhiteToMove == PlayerWhite); } }
        public bool IsBotTurn { get { return !IsOver && VsBot && _pos.WhiteToMove != PlayerWhite; } }
        public bool InCheck { get { return _pos.InCheck(_pos.WhiteToMove); } }
        public int KingSquare(bool white) { return _pos.King(white); }
        public Chess2RefPos PositionCopy() { return _pos.Clone(); }
        public int[] MovesCopy() { return _moves.ToArray(); }
        public List<int> LegalMoves() { return IsOver ? new List<int>() : _pos.Legal(); }

        public int PieceCount(bool white)
        {
            int n = 0;
            for (int i = 0; i < 64; i++) { char x = _pos.B[i]; if (x != Chess2RefPos.Empty && Chess2RefPos.IsWhite(x) == white) n++; }
            return n;
        }

        public List<int> LegalFrom(int sq)
        {
            var result = new List<int>();
            foreach (int m in LegalMoves()) if (Chess2RefPos.From(m) == sq) result.Add(m);
            return result;
        }

        // Legal move from -> to (promotion code chosen separately); -1 if none.
        public int FindMove(int from, int to, int promo)
        {
            foreach (int m in LegalMoves())
                if (Chess2RefPos.From(m) == from && Chess2RefPos.To(m) == to && (Chess2RefPos.Promo(m) == promo || (promo == 0 && Chess2RefPos.Promo(m) == 4)))
                    return m;
            return -1;
        }

        public bool NeedsPromotion(int from, int to)
        {
            foreach (int m in LegalMoves()) if (Chess2RefPos.From(m) == from && Chess2RefPos.To(m) == to && Chess2RefPos.Promo(m) != 0) return true;
            return false;
        }

        public int FirstLegalMove()
        {
            var moves = LegalMoves();
            return moves.Count == 0 ? -1 : moves[0];
        }

        public Chess2RefMoveInfo Play(int move)
        {
            if (IsOver) throw new InvalidOperationException("Game over.");
            if (!_pos.Legal().Contains(move)) throw new ArgumentException("Illegal move " + MoveName(move));
            var info = new Chess2RefMoveInfo();
            _pos.ApplyInPlace(move, info);
            _moves.Add(move); _history.Add(_pos.Clone()); _keys.Add(_pos.Key());
            PliesSinceUndo++;
            if (VsBot && UndosLeft == 0 && PliesSinceUndo >= UndoGrantPlies) { UndosLeft = 1; PliesSinceUndo = 0; }
            UpdateResult();
            return info;
        }

        private void UpdateResult()
        {
            Result = Playing; Reason = ReasonNone;
            bool w = _pos.WhiteToMove;
            if (!_pos.HasLegal())
            {
                if (_pos.InCheck(w)) { Result = w ? BlackWins : WhiteWins; Reason = ReasonCheckmate; }
                else { Result = Draw; Reason = ReasonStalemate; }
                return;
            }
            if (_pos.InsufficientMaterial()) { Result = Draw; Reason = ReasonMaterial; return; }
            if (_pos.Half >= 100) { Result = Draw; Reason = ReasonFifty; return; }
            string key = _keys[_keys.Count - 1]; int seen = 0;
            foreach (string k in _keys) if (k == key) seen++;
            if (seen >= 3) { Result = Draw; Reason = ReasonRepetition; }
        }

        public bool DrawOfferAvailable { get { return !IsOver && _pos.Half >= DrawOfferPlies; } }

        public void AgreeDraw()
        {
            if (IsOver) throw new InvalidOperationException("Game over.");
            Result = Draw; Reason = ReasonAgreed;
        }

        // [I] The bot accepts unless it judges itself clearly better (> 1.5 pawns).
        public bool BotAcceptsDraw()
        {
            int eval = Evaluate(_pos);   // white's view
            int botView = PlayerWhite ? -eval : eval;
            return botView <= 150;
        }

        public bool CanUndo { get { return VsBot && !IsOver && UndosLeft > 0 && IsPlayerTurn && PlayerMovesPlayed() > 0; } }

        private int PlayerMovesPlayed()
        {
            int n = 0;
            for (int i = 0; i < _moves.Count; i++) { bool whiteMoved = _history[i].WhiteToMove; if (whiteMoved == PlayerWhite) n++; }
            return n;
        }

        // vs Bot: take back the bot's reply and the player's last move.
        public bool Undo()
        {
            if (!CanUndo) return false;
            int target = _moves.Count;
            do { target--; } while (target > 0 && _history[target].WhiteToMove != PlayerWhite);
            if (_history[target].WhiteToMove != PlayerWhite) return false;
            _moves.RemoveRange(target, _moves.Count - target);
            _history.RemoveRange(target + 1, _history.Count - target - 1);
            _keys.RemoveRange(target + 1, _keys.Count - target - 1);
            _pos = _history[target].Clone();
            UndosLeft--; PliesSinceUndo = 0;
            UpdateResult();
            return true;
        }

        // ---- Save ----
        public void WriteTo(Chess2RefSave save)
        {
            save.version = 1; save.tier = Tier; save.vsBot = VsBot; save.playerWhite = PlayerWhite;
            save.moves = _moves.ToArray(); save.drawAgreed = Reason == ReasonAgreed;
            save.undosLeft = UndosLeft; save.pliesSinceUndo = PliesSinceUndo;
        }

        public static Chess2RefGame FromSave(Chess2RefSave save)
        {
            if (save == null || save.version != 1) throw new ArgumentException("Unsupported chess save.");
            if (save.tier < 0 || save.tier >= TierCount) throw new ArgumentException("Bad tier.");
            if (save.moves == null) throw new ArgumentException("Missing moves.");
            if (save.undosLeft < 0 || save.undosLeft > 1 || save.pliesSinceUndo < 0) throw new ArgumentException("Bad undo state.");
            var game = new Chess2RefGame(save.tier, save.vsBot, save.playerWhite);
            foreach (int m in save.moves)
            {
                if (game.IsOver) throw new ArgumentException("Moves after the end.");
                if (!game._pos.Legal().Contains(m)) throw new ArgumentException("Illegal saved move.");
                game.Play(m);
            }
            if (save.drawAgreed) { if (game.IsOver) throw new ArgumentException("Draw after end."); game.AgreeDraw(); }
            game.UndosLeft = save.undosLeft; game.PliesSinceUndo = save.pliesSinceUndo;
            return game;
        }

        // ---- Notation helpers ----
        public static string SquareName(int sq) { return ((char)('a' + sq % 8)).ToString() + (8 - sq / 8); }
        public static int ParseSquare(string text)
        {
            if (text == null || text.Length != 2 || text[0] < 'a' || text[0] > 'h' || text[1] < '1' || text[1] > '8') throw new ArgumentException("Bad square " + text);
            return (8 - (text[1] - '0')) * 8 + (text[0] - 'a');
        }
        public static string MoveName(int m)
        {
            string s = SquareName(Chess2RefPos.From(m)) + SquareName(Chess2RefPos.To(m));
            char p = Chess2RefPos.PromoKind(Chess2RefPos.Promo(m));
            return p == '\0' ? s : s + p;
        }
        public static int ParseMove(string text)
        {
            int promo = text.Length > 4 ? Chess2RefPos.PromoCode(text[4]) : 0;
            return Chess2RefPos.Encode(ParseSquare(text.Substring(0, 2)), ParseSquare(text.Substring(2, 2)), promo);
        }

        public static long Perft(Chess2RefPos pos, int depth)
        {
            if (depth == 0) return 1;
            var moves = pos.Legal();
            if (depth == 1) return moves.Count;
            long n = 0;
            foreach (int m in moves) n += Perft(pos.Apply(m), depth - 1);
            return n;
        }

        // ---- Evaluation (white's view, centipawns; independent formulas) ----
        private static int Value(char kind)
        {
            switch (kind) { case 'p': return 100; case 'n': return 320; case 'b': return 330; case 'r': return 500; case 'q': return 900; default: return 0; }
        }

        public static int Evaluate(Chess2RefPos p)
        {
            int score = 0, phase = 0;
            for (int i = 0; i < 64; i++)
            {
                char x = p.B[i]; if (x == Chess2RefPos.Empty) continue;
                char k = Chess2RefPos.Kind(x);
                if (k == 'n' || k == 'b') phase += 1; else if (k == 'r') phase += 2; else if (k == 'q') phase += 4;
            }
            bool endgame = phase <= 6;
            for (int i = 0; i < 64; i++)
            {
                char x = p.B[i]; if (x == Chess2RefPos.Empty) continue;
                bool white = Chess2RefPos.IsWhite(x);
                char k = Chess2RefPos.Kind(x);
                int r = i / 8, c = i % 8;
                int advance = white ? 6 - r : r - 1;               // pawn steps from its start row
                int rank = white ? 7 - r : r;                      // 0 = own back rank
                int centre = 6 - (Math.Abs(2 * c - 7) + Math.Abs(2 * r - 7)) / 2;   // 0 edge .. 6 centre
                int v = Value(k);
                switch (k)
                {
                    case 'p': v += advance * (endgame ? 14 : 6) + (c >= 2 && c <= 5 ? advance * 3 : 0); break;
                    case 'n': v += centre * 6 - (rank == 0 ? 10 : 0); break;
                    case 'b': v += centre * 4 - (rank == 0 ? 8 : 0); break;
                    case 'r': v += rank == 6 ? 18 : 0; break;
                    case 'q': v += centre * 2; break;
                    case 'k': v += endgame ? centre * 8 : (rank == 0 ? 12 : -rank * 10) + (c <= 2 || c >= 6 ? 10 : 0); break;
                }
                score += white ? v : -v;
            }
            return score;
        }

        // ---- Bot ----
        private const int Mate = 100000;
        private int _nodes, _nodeBudget;
        private bool _aborted;
        private System.Diagnostics.Stopwatch _clock;

        private bool OutOfBudget()
        {
            if (++_nodes > _nodeBudget) return true;
            return TimeBudgetMs > 0 && (_nodes & 1023) == 0 && _clock != null && _clock.ElapsedMilliseconds > TimeBudgetMs;
        }

        // Strength for Easy..Hard: drawn in the tier interval with +-20 % variation [D values; use I].
        public static float DrawStrength(int tier, Random rng)
        {
            tier = Math.Min(2, Math.Max(0, tier));
            float s = IntervalMin[tier] + (float)rng.NextDouble() * (IntervalMax[tier] - IntervalMin[tier]);
            s *= 1 + ((float)rng.NextDouble() * 2 - 1) * RandomVariation;
            return s < 0 ? 0 : s > 1 ? 1 : s;
        }

        public static int ExtraHardDepth(Random rng)
        {
            double roll = rng.NextDouble(), acc = 0;
            for (int i = 0; i < ExtraHardDepthWeights.Length; i++) { acc += ExtraHardDepthWeights[i]; if (roll < acc) return i + 1; }
            return ExtraHardDepthWeights.Length;
        }

        public int ChooseMove(Random rng)
        {
            var legal = LegalMoves();
            if (legal.Count == 0) return -1;
            if (legal.Count == 1) return legal[0];
            int depth; double blunder; int budget;
            if (Tier >= 3) { depth = ExtraHardDepth(rng) + 1; blunder = 0; budget = 90000; }   // node caps keep a WebGL frame short [I]
            else
            {
                float s = DrawStrength(Tier, rng);
                depth = s >= .9f ? 3 : s >= .6f ? 2 : 1;
                blunder = Tier >= 2 ? 0 : (1 - s) * .7;
                budget = 40000;
            }
            if (rng.NextDouble() < blunder) { LastDepth = 0; LastNodes = 0; return legal[rng.Next(legal.Count)]; }
            int margin = _moves.Count < 8 ? 25 : 0;
            return Search(legal, depth, budget, margin, rng);
        }

        public int Search(List<int> legal, int maxDepth, int budget, int margin, Random rng)
        {
            _nodes = 0; _nodeBudget = budget; _aborted = false;
            _clock = TimeBudgetMs > 0 ? System.Diagnostics.Stopwatch.StartNew() : null;
            int best = legal[0]; LastDepth = 0;
            var order = new List<int>(legal);
            for (int depth = 1; depth <= maxDepth; depth++)
            {
                var scored = new List<KeyValuePair<int, int>>();
                int alpha = -Mate - 1, bestScore = -Mate - 1;
                foreach (int m in order)
                {
                    var next = _pos.Apply(m);
                    int window = bestScore <= -Mate ? -Mate - 1 : bestScore - margin - 1;
                    int score = -Negamax(next, depth - 1, -Mate - 1, -window, 1);
                    if (_aborted) break;
                    scored.Add(new KeyValuePair<int, int>(m, score));
                    if (score > bestScore) { bestScore = score; }
                    if (score > alpha) alpha = score;
                }
                if (_aborted) break;
                scored.Sort((a, b) => b.Value.CompareTo(a.Value));
                order.Clear(); foreach (var kv in scored) order.Add(kv.Key);
                var near = new List<int>();
                foreach (var kv in scored) if (kv.Value >= scored[0].Value - margin) near.Add(kv.Key);
                best = near.Count > 1 && rng != null ? near[rng.Next(near.Count)] : scored[0].Key;
                LastDepth = depth;
                if (scored[0].Value >= Mate - 100) break;
            }
            LastNodes = _nodes;
            return best;
        }

        private int Negamax(Chess2RefPos p, int depth, int alpha, int beta, int ply)
        {
            if (OutOfBudget()) { _aborted = true; return 0; }
            if (p.Half >= 100) return 0;
            if (depth <= 0) return Quiesce(p, alpha, beta, 0);
            var pseudo = new List<int>(48);
            p.Pseudo(pseudo, false);
            Order(p, pseudo);
            bool any = false, w = p.WhiteToMove;
            foreach (int m in pseudo)
            {
                var next = p.Apply(m);
                if (next.InCheck(w)) continue;
                any = true;
                int score = -Negamax(next, depth - 1, -beta, -alpha, ply + 1);
                if (_aborted) return 0;
                if (score >= beta) return score;
                if (score > alpha) alpha = score;
            }
            if (!any) return p.InCheck(w) ? -(Mate - ply) : 0;
            return alpha;
        }

        private int Quiesce(Chess2RefPos p, int alpha, int beta, int qply)
        {
            if (OutOfBudget()) { _aborted = true; return 0; }
            int stand = Evaluate(p); if (!p.WhiteToMove) stand = -stand;
            if (stand >= beta || qply >= 6) return stand;
            if (stand > alpha) alpha = stand;
            var caps = new List<int>(16);
            p.Pseudo(caps, true);
            Order(p, caps);
            bool w = p.WhiteToMove;
            foreach (int m in caps)
            {
                var next = p.Apply(m);
                if (next.InCheck(w)) continue;
                int score = -Quiesce(next, -beta, -alpha, qply + 1);
                if (_aborted) return 0;
                if (score >= beta) return score;
                if (score > alpha) alpha = score;
            }
            return alpha;
        }

        // Captures first (most valuable victim, least valuable attacker), then promotions.
        private static void Order(Chess2RefPos p, List<int> moves)
        {
            var keys = new int[moves.Count];
            for (int i = 0; i < moves.Count; i++)
            {
                int m = moves[i];
                char victim = p.B[Chess2RefPos.To(m)], attacker = p.B[Chess2RefPos.From(m)];
                int k = 0;
                if (victim != Chess2RefPos.Empty) k = 10 * Value(Chess2RefPos.Kind(victim)) - Value(Chess2RefPos.Kind(attacker)) / 10 + 10000;
                if (Chess2RefPos.Promo(m) == 4) k += 8000;
                keys[i] = -k;
            }
            var arr = moves.ToArray();
            Array.Sort(keys, arr);
            moves.Clear(); moves.AddRange(arr);
        }
    }
}
