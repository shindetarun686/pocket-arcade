using System;
using System.Collections.Generic;

namespace PocketArcade
{
    // Recorded-style Chess Puzzles rules (independent implementation, C# 5).
    // Board: 64 chars, square = row * 8 + file, row 0 = rank 8. Upper case is
    // White, lower case Black, '.' empty. Puzzles never need castling or en
    // passant; a pawn reaching the last rank becomes a queen.
    public static class ChessRef
    {
        public const char Empty = '.';
        private static readonly int[] KnightDr = { -2, -2, -1, -1, 1, 1, 2, 2 };
        private static readonly int[] KnightDf = { -1, 1, -2, 2, -2, 2, -1, 1 };
        private static readonly int[] KingDr = { -1, -1, -1, 0, 0, 1, 1, 1 };
        private static readonly int[] KingDf = { -1, 0, 1, -1, 1, -1, 0, 1 };

        public static bool IsWhite(char piece) { return piece >= 'A' && piece <= 'Z'; }
        public static bool IsBlack(char piece) { return piece >= 'a' && piece <= 'z'; }
        public static bool Owns(char piece, bool white) { return white ? IsWhite(piece) : IsBlack(piece); }
        public static char Kind(char piece) { return char.ToLowerInvariant(piece); }
        public static int MakeMove(int from, int to) { return from * 64 + to; }
        public static int From(int move) { return move / 64; }
        public static int To(int move) { return move % 64; }
        public static string SquareName(int square) { return ((char)('a' + square % 8)).ToString() + (8 - square / 8); }
        public static int ParseSquare(string text)
        {
            if (text == null || text.Length != 2) return -1;
            int file = text[0] - 'a', rank = text[1] - '1';
            if (file < 0 || file > 7 || rank < 0 || rank > 7) return -1;
            return (7 - rank) * 8 + file;
        }
        public static string MoveName(int move) { return SquareName(From(move)) + SquareName(To(move)); }
        public static int ParseMove(string text)
        {
            if (text == null || text.Length != 4) return -1;
            int from = ParseSquare(text.Substring(0, 2)), to = ParseSquare(text.Substring(2, 2));
            return from < 0 || to < 0 ? -1 : MakeMove(from, to);
        }

        // FEN piece placement only ("8/8/..."), rank 8 first.
        public static char[] ParseBoard(string placement)
        {
            var board = new char[64];
            for (int i = 0; i < 64; i++) board[i] = Empty;
            if (placement == null) throw new ArgumentException("Missing board.");
            int row = 0, file = 0;
            foreach (char c in placement)
            {
                if (c == '/') { if (file != 8) throw new ArgumentException("Bad rank length."); row++; file = 0; continue; }
                if (c >= '1' && c <= '8') { file += c - '0'; if (file > 8) throw new ArgumentException("Bad rank length."); continue; }
                if ("pnbrqkPNBRQK".IndexOf(c) < 0) throw new ArgumentException("Bad piece " + c);
                if (row > 7 || file > 7) throw new ArgumentException("Board overflow.");
                board[row * 8 + file] = c; file++;
            }
            if (row != 7 || file != 8) throw new ArgumentException("Board must have eight ranks.");
            return board;
        }

        public static string BoardText(char[] board)
        {
            var text = new System.Text.StringBuilder();
            for (int row = 0; row < 8; row++)
            {
                if (row > 0) text.Append('/');
                int empty = 0;
                for (int file = 0; file < 8; file++)
                {
                    char c = board[row * 8 + file];
                    if (c == Empty) { empty++; continue; }
                    if (empty > 0) { text.Append(empty); empty = 0; }
                    text.Append(c);
                }
                if (empty > 0) text.Append(empty);
            }
            return text.ToString();
        }

        public static int King(char[] board, bool white)
        {
            char k = white ? 'K' : 'k';
            for (int i = 0; i < 64; i++) if (board[i] == k) return i;
            return -1;
        }

        // Is `square` attacked by the side `byWhite`?
        public static bool Attacked(char[] board, int square, bool byWhite)
        {
            int row = square / 8, file = square % 8;
            // Pawns: a white pawn on (row + 1, file +- 1) attacks this square.
            int pr = byWhite ? row + 1 : row - 1;
            char pawn = byWhite ? 'P' : 'p';
            if (pr >= 0 && pr < 8)
            {
                if (file > 0 && board[pr * 8 + file - 1] == pawn) return true;
                if (file < 7 && board[pr * 8 + file + 1] == pawn) return true;
            }
            char knight = byWhite ? 'N' : 'n', king = byWhite ? 'K' : 'k';
            for (int i = 0; i < 8; i++)
            {
                int r = row + KnightDr[i], f = file + KnightDf[i];
                if (r >= 0 && r < 8 && f >= 0 && f < 8 && board[r * 8 + f] == knight) return true;
                r = row + KingDr[i]; f = file + KingDf[i];
                if (r >= 0 && r < 8 && f >= 0 && f < 8 && board[r * 8 + f] == king) return true;
            }
            char rook = byWhite ? 'R' : 'r', bishop = byWhite ? 'B' : 'b', queen = byWhite ? 'Q' : 'q';
            for (int d = 0; d < 8; d++)
            {
                int dr = KingDr[d], df = KingDf[d];
                bool diagonal = dr != 0 && df != 0;
                int r = row + dr, f = file + df;
                while (r >= 0 && r < 8 && f >= 0 && f < 8)
                {
                    char c = board[r * 8 + f];
                    if (c != Empty)
                    {
                        if (c == queen || (diagonal ? c == bishop : c == rook)) return true;
                        break;
                    }
                    r += dr; f += df;
                }
            }
            return false;
        }

        public static bool InCheck(char[] board, bool white)
        {
            int king = King(board, white);
            return king >= 0 && Attacked(board, king, !white);
        }

        private static void AddPseudoFrom(char[] board, int square, List<int> moves)
        {
            char piece = board[square];
            if (piece == Empty) return;
            bool white = IsWhite(piece);
            int row = square / 8, file = square % 8;
            char kind = Kind(piece);
            if (kind == 'p')
            {
                int dir = white ? -1 : 1, start = white ? 6 : 1, r = row + dir;
                if (r < 0 || r > 7) return;
                if (board[r * 8 + file] == Empty)
                {
                    moves.Add(MakeMove(square, r * 8 + file));
                    int r2 = row + dir * 2;
                    if (row == start && board[r2 * 8 + file] == Empty) moves.Add(MakeMove(square, r2 * 8 + file));
                }
                for (int df = -1; df <= 1; df += 2)
                {
                    int f = file + df;
                    if (f < 0 || f > 7) continue;
                    char target = board[r * 8 + f];
                    if (target != Empty && IsWhite(target) != white) moves.Add(MakeMove(square, r * 8 + f));
                }
                return;
            }
            if (kind == 'n' || kind == 'k')
            {
                for (int i = 0; i < 8; i++)
                {
                    int r = row + (kind == 'n' ? KnightDr[i] : KingDr[i]), f = file + (kind == 'n' ? KnightDf[i] : KingDf[i]);
                    if (r < 0 || r > 7 || f < 0 || f > 7) continue;
                    char target = board[r * 8 + f];
                    if (target == Empty || IsWhite(target) != white) moves.Add(MakeMove(square, r * 8 + f));
                }
                return;
            }
            for (int d = 0; d < 8; d++)
            {
                int dr = KingDr[d], df = KingDf[d];
                bool diagonal = dr != 0 && df != 0;
                if (kind == 'r' && diagonal) continue;
                if (kind == 'b' && !diagonal) continue;
                int r = row + dr, f = file + df;
                while (r >= 0 && r < 8 && f >= 0 && f < 8)
                {
                    char target = board[r * 8 + f];
                    if (target == Empty) moves.Add(MakeMove(square, r * 8 + f));
                    else { if (IsWhite(target) != white) moves.Add(MakeMove(square, r * 8 + f)); break; }
                    r += dr; f += df;
                }
            }
        }

        public static char[] Apply(char[] board, int move)
        {
            var next = (char[])board.Clone();
            int from = From(move), to = To(move);
            char piece = next[from];
            next[from] = Empty;
            if (piece == 'P' && to / 8 == 0) piece = 'Q';
            if (piece == 'p' && to / 8 == 7) piece = 'q';
            next[to] = piece;
            return next;
        }

        public static List<int> LegalFrom(char[] board, bool white, int square)
        {
            var result = new List<int>();
            if (square < 0 || square > 63 || !Owns(board[square], white)) return result;
            var pseudo = new List<int>();
            AddPseudoFrom(board, square, pseudo);
            foreach (int move in pseudo)
            {
                if (Kind(board[To(move)]) == 'k') continue;
                if (!InCheck(Apply(board, move), white)) result.Add(move);
            }
            return result;
        }

        public static List<int> Legal(char[] board, bool white)
        {
            var result = new List<int>();
            for (int square = 0; square < 64; square++)
                if (Owns(board[square], white)) result.AddRange(LegalFrom(board, white, square));
            return result;
        }

        public static bool HasLegal(char[] board, bool white)
        {
            var pseudo = new List<int>();
            for (int square = 0; square < 64; square++)
            {
                if (!Owns(board[square], white)) continue;
                pseudo.Clear();
                AddPseudoFrom(board, square, pseudo);
                foreach (int move in pseudo)
                    if (Kind(board[To(move)]) != 'k' && !InCheck(Apply(board, move), white)) return true;
            }
            return false;
        }

        // Side `white` to move has been checkmated.
        public static bool IsMated(char[] board, bool white) { return InCheck(board, white) && !HasLegal(board, white); }

        public static bool IsLegalMove(char[] board, bool white, int move)
        {
            return move >= 0 && LegalFrom(board, white, From(move)).Contains(move);
        }

        // `white` plays `move` (assumed legal) and checkmates.
        public static bool GivesMate(char[] board, bool white, int move)
        {
            var next = Apply(board, move);
            return IsMated(next, !white);
        }

        public static List<int> MatesInOne(char[] board, bool white)
        {
            var mates = new List<int>();
            foreach (int move in Legal(board, white)) if (GivesMate(board, white, move)) mates.Add(move);
            return mates;
        }

        public static bool HasMateInOne(char[] board, bool white)
        {
            foreach (int move in Legal(board, white))
            {
                var next = Apply(board, move);
                if (InCheck(next, !white) && !HasLegal(next, !white)) return true;
            }
            return false;
        }

        // After `white` plays `move`, every reply allows a mate in one (and
        // at least one reply exists, so the key move is not mate itself).
        public static bool ForcesMateInTwo(char[] board, bool white, int move)
        {
            var next = Apply(board, move);
            var replies = Legal(next, !white);
            if (replies.Count == 0) return false;
            foreach (int reply in replies)
                if (!HasMateInOne(Apply(next, reply), white)) return false;
            return true;
        }

        // Mirror files (a<->h) and/or swap colours (ranks mirrored, case swapped).
        public static int TransformSquare(int square, bool mirror, bool swap)
        {
            int row = square / 8, file = square % 8;
            if (mirror) file = 7 - file;
            if (swap) row = 7 - row;
            return row * 8 + file;
        }

        public static char[] TransformBoard(char[] board, bool mirror, bool swap)
        {
            var result = new char[64];
            for (int i = 0; i < 64; i++)
            {
                char c = board[i];
                if (swap && c != Empty) c = IsWhite(c) ? char.ToLowerInvariant(c) : char.ToUpperInvariant(c);
                result[TransformSquare(i, mirror, swap)] = c;
            }
            return result;
        }

        public static int TransformMove(int move, bool mirror, bool swap)
        {
            return MakeMove(TransformSquare(From(move), mirror, swap), TransformSquare(To(move), mirror, swap));
        }
    }

    public sealed class ChessRefPuzzle
    {
        public char[] Board;
        public bool WhiteToMove;
        public int[] Line; // player, bot, player ... (the last move mates)
        public int MateIn { get { return (Line.Length + 1) / 2; } }
    }

    // Independently generated and verified positions (see
    // Tests/Test-ChessRefModels.ps1). "placement side;key;reply;mate".
    public static class ChessRefLibrary
    {
        public static readonly string[] MateInOne = {
            "k7/b7/8/5B2/5B2/8/8/2K5 w;f5e4",
            "5k2/2K1pB2/6P1/8/8/4B3/R7/8 w;e3h6",
            "7k/3R4/4R3/2K5/8/6B1/8/8 w;e6e8",
            "1k6/ppp4R/8/8/8/4K3/8/8 w;h7h8",
            "1k5K/p4R2/1p6/5Q2/8/7B/8/8 w;f5c8",
            "3k4/2ppp3/8/8/RK6/8/8/8 w;a4a8",
            "k1r5/p6R/5P2/8/2Q2K2/8/8/R7 w;c4c8",
            "k7/pp6/3R3K/8/8/8/2P5/8 w;d6d8",
            "2r4k/2R3p1/3R4/8/2K5/8/1Q6/8 w;b2g7",
            "k4r2/1p3Q2/p7/N7/R3K3/8/8/8 w;f7b7",
            "4k3/1K1p1p2/3P4/6B1/8/8/2R5/8 w;c2c8",
            "3N3k/5Kpp/P7/8/8/8/4RR2/8 w;e2e8",
            "8/k7/8/1R2K3/4R3/8/8/8 w;e4a4",
            "2kB4/1R1p3Q/8/7P/4b1K1/8/8/8 w;h7d7",
            "k7/p7/8/8/b7/8/6K1/2Q5 w;c1c8",
            "7k/6pp/8/3R1B1K/8/8/P7/3R4 w;d5d8",
            "7k/6pp/2K5/P7/8/6N1/1R6/8 w;b2b8",
            "k1K3Q1/8/8/8/8/3n4/8/8 w;g8a2",
            "8/8/k6K/p1Q5/8/1R6/8/8 w;c5b6",
            "5k2/4pppK/3R3B/2N2P2/5n2/8/8/8 w;d6d8",
            "7k/6pp/2K3B1/8/8/2N2QP1/8/8 w;f3f8",
            "2k5/1ppp4/3r4/8/2B5/8/5Q2/1K6 w;f2f8",
            "7k/7p/6p1/8/8/Q1K1P3/8/8 w;a3f8",
            "k7/7R/p1P5/3R4/1K6/8/8/8 w;d5d8",
            "k7/pp6/6P1/8/1Q6/8/8/1K6 w;b4f8",
            "1k6/ppp5/8/4r3/2K5/3R4/8/8 w;d3d8",
            "1k6/Rpp5/8/2KQ4/5B2/8/8/8 w;d5b7",
            "7k/7p/4R3/K2P4/8/1B6/6R1/8 w;e6e8",
            "1k3K2/pp4B1/8/3Q4/8/8/P7/8 w;d5d8",
            "5k2/2R1ppp1/2R5/3K4/8/B7/8/8 w;c7c8",
            "1Bk5/1p1p4/8/8/n7/5Q2/2K5/8 w;f3f8",
            "7k/7p/6pK/4b3/8/P1N2R2/8/8 w;f3f8"
        };
        public static readonly string[] MateInTwo = {
            "1N1k4/2p4K/3pr3/8/4Q3/8/8/8 w;e4e6;c7c6;e6d7",
            "5K1k/7p/4B3/8/P7/8/8/4R3 w;e1h1;h7h6;h1h6",
            "8/2k5/Q2p4/8/5R2/4P3/8/2K5 w;f4f7;c7b8;a6b7",
            "1k6/pp1B4/1Q2n3/8/8/K7/6R1/8 w;g2g8;e6d8;g8d8",
            "7k/6p1/7p/6P1/1Q6/8/2K5/5B2 w;g5g6;h8g8;b4b8",
            "7k/8/4K1Q1/P5b1/8/8/8/8 w;e6f7;g5h6;g6g8",
            "6k1/5p1p/8/8/8/1R3R2/8/2K1Q3 w;f3g3;g8f8;b3b8",
            "k7/1p6/p7/1P3K2/8/8/6R1/8 w;b5b6;a8b8;g2g8",
            "6R1/8/7k/3B3p/8/2R5/8/4K3 w;c3h3;h6h7;h3h5",
            "1k6/8/2KP4/8/4Q1n1/8/8/8 w;c6b6;b8c8;e4e8",
            "k4n1R/p6B/8/8/8/3R3K/8/8 w;d3d7;a8b8;h8f8",
            "1k6/pB6/8/3K4/3N4/8/1Q2P3/8 w;d5d6;a7a6;d4c6",
            "2R2Nk1/n7/R5p1/8/2K5/8/8/8 w;a6a7;g8h8;f8h7",
            "k2K4/1p6/6B1/8/2Q3N1/8/8/8 w;d8c7;b7b5;c4a2",
            "7k/8/1BQ5/8/8/3n4/4R2P/5K2 w;e2e7;h8g8;c6a8",
            "6k1/4K3/7p/8/6P1/3R4/8/1B6 w;e7f6;g8f8;d3d8",
            "7k/B7/1Q6/8/8/1b6/8/6K1 w;b6g6;b3a4;a7d4",
            "2k4K/8/4R3/1B6/n7/3R4/8/8 w;d3d7;c8b8;e6e8",
            "4k3/3p4/8/8/8/2Q5/1P6/3B1K2 w;c3f6;d7d6;d1a4",
            "6k1/3B1p2/7p/8/7Q/5K2/8/8 w;h4h6;f7f6;d7e6",
            "1k6/2p5/3B4/4Q3/8/3R4/2K5/8 w;d3b3;b8c8;e5e8",
            "k7/pp1b4/8/8/8/1K4R1/B7/8 w;g3g8;d7c8;g8c8",
            "6k1/3Q1p1p/8/8/5K2/8/8/4R3 w;e1g1;g8f8;d7d8",
            "b6k/2B5/6p1/8/8/1Q2K3/8/8 w;b3f7;a8b7;c7e5",
            "1k3K1n/pp6/6Q1/8/5P2/8/1R6/8 w;g6d6;b8a8;d6d8",
            "6Bk/7p/3b4/3K4/8/8/8/5Q2 w;f1f7;h7h6;f7h7",
            "1k6/8/5B2/P1K5/3R4/8/8/8 w;c5b6;b8a8;d4d8",
            "k1K5/1p6/2P1Q3/2nN4/8/8/8/8 w;c6b7;c5b7;e6a6",
            "6k1/6p1/5Q2/1K6/8/R6n/8/8 w;f6e6;g8f8;a3a8",
            "4n2k/2BK4/8/3Q2N1/8/8/3P4/8 w;c7e5;e8g7;d5a8",
            "8/5K1k/7p/8/3R4/8/8/8 w;d4h4;h7h8;h4h6",
            "1k6/8/8/8/8/2K5/B7/6Q1 w;g1b6;b8a8;a2d5"
        };
        public static readonly string[] MateInTwoLarge = {
            "4k3/p2pnp2/2p3P1/5Q2/1K2N2P/3PN3/8/8 w;e4d6;e8d8;f5a5",
            "K6k/5B1p/3p3P/1p4b1/8/5PQ1/8/8 w;g3g5;b5b4;g5f6",
            "3N2kr/5p1p/3pP3/n7/8/P1R5/8/1KB5 w;c1h6;f7f6;c3g3",
            "k7/p1pp4/1R6/5PP1/2P1pQ2/r1P4K/8/8 w;f4e4;c7c6;e4e8",
            "k7/pp2q3/pP6/1r6/7R/P2K2P1/8/5Q2 w;h4h8;e7d8;h8d8",
            "k2N4/8/P6K/8/8/1rp3P1/Q7/8 w;a2b3;a8a7;b3b7",
            "7k/BR1n1ppp/2p3P1/5P1q/8/2K5/8/1R6 w;b7b8;d7b8;b1b8",
            "1k1K4/p5r1/1Pp5/2P5/8/3Rp3/1Q6/8 w;b6a7;b8a8;b2b8",
            "k3B3/p6b/2K1pP2/2P4Q/R7/2P3pn/5P2/8 w;h5h7;a8b8;h7b7",
            "7b/1k3p2/pp6/7K/Q7/p1p1P3/P4R2/8 w;f2f7;b7a8;a4e8",
            "1k5K/1p2n3/1PpP4/7p/2R5/2P5/3Q4/5B2 w;d6e7;b8a8;e7e8",
            "k7/ppK5/p7/1P3P2/1PR1P3/2n5/2Q5/8 w;c2c3;b7b6;c3h8",
            "k5b1/1p6/1p2p3/8/4KQ1B/1q1P4/8/2R2B2 w;c1a1;b3a4;a1a4",
            "3k2N1/1pppp3/3P4/P2Q4/2P5/7b/P4K2/8 w;d6e7;d8c8;e7e8",
            "k7/p3r3/3BRQ2/8/4p1Pp/1K2R2P/2P1P3/8 w;e6e7;a7a6;f6f8",
            "4K3/k2n2R1/Pp4P1/2P5/Q7/3np3/8/7R w;a4d7;a7b8;d7d8",
            "k7/p3K3/3n4/2N3p1/4P3/PB6/5R2/8 w;f2f8;d6c8;f8c8",
            "K1nk4/nppp4/1RP3Q1/1B6/8/5b2/4PP1P/8 w;g6f6;c8e7;f6f8",
            "1k6/pp6/2P5/8/r1R5/4Q2p/6BK/8 w;c6c7;b8a8;c7c8",
            "1k6/rp6/4QpN1/2P4n/1K2P3/8/4P3/8 w;e6d6;b8c8;g6e7",
            "7k/B2q2pp/1Q3P2/5n2/6P1/p6K/8/8 w;b6b8;d7c8;b8c8",
            "4N2k/2K4p/p3Q1p1/1p2NP1n/P2P4/2P2R2/8/8 w;e6f7;h7h6;e5g6",
            "4Q1B1/6k1/5npp/3P1p2/2p1pbR1/r7/3R4/7K w;e8g6;g7f8;g6f7",
            "7k/p4qp1/8/rQ3PN1/p1BP4/8/1N6/6K1 w;b5b8;f7e8;b8e8",
            "7k/1N1N4/1rp1pPK1/8/8/8/1P6/8 w;f6f7;b6b7;f7f8",
            "7k/n7/p5pP/2P2P2/5p1P/2p5/Q7/2K1N3 w;a2f7;a7c8;f7g7",
            "kN6/pp6/7P/KN2p2b/5R2/8/8/7B w;b8a6;e5e4;b5c7",
            "1n6/6nk/1p3Q1p/6p1/P2pR3/1p4K1/2P1P3/R4B2 w;e4e7;b8d7;f6g7",
            "K7/4p3/2P4k/2R4p/3p3Q/bP4p1/8/3B4 w;c5g5;e7e6;h4h5",
            "1k6/p2rp3/2P1Q3/2K5/8/3p4/6P1/6B1 w;e6d7;a7a6;d7b7",
            "1K5k/1b3p1p/1P1R2p1/1P1Q4/8/8/5P2/8 w;d5f7;b7c6;f7f8",
            "6k1/2B3pp/4r2Q/7p/8/p3P3/6K1/8 w;h6e6;g8f8;c7d6"
        };

        public static ChessRefPuzzle Parse(string entry)
        {
            if (entry == null) throw new ArgumentException("Missing puzzle.");
            var parts = entry.Split(';');
            var head = parts[0].Split(' ');
            if (head.Length != 2 || (head[1] != "w" && head[1] != "b")) throw new ArgumentException("Bad puzzle side.");
            var puzzle = new ChessRefPuzzle();
            puzzle.Board = ChessRef.ParseBoard(head[0]);
            puzzle.WhiteToMove = head[1] == "w";
            puzzle.Line = new int[parts.Length - 1];
            for (int i = 1; i < parts.Length; i++)
            {
                puzzle.Line[i - 1] = ChessRef.ParseMove(parts[i]);
                if (puzzle.Line[i - 1] < 0) throw new ArgumentException("Bad puzzle move " + parts[i]);
            }
            if (puzzle.Line.Length % 2 == 0) throw new ArgumentException("A puzzle line must end with the player's move.");
            return puzzle;
        }

        public static string[] ListFor(int tier)
        {
            if (tier <= 0) return MateInOne;
            if (tier == 1) return MateInTwo;
            return MateInTwoLarge;
        }

        // Puzzle `serial` of a tier: walk the list, then reuse it mirrored and
        // with colours swapped (the side to move then changes).
        public static ChessRefPuzzle For(int tier, int serial)
        {
            tier = Math.Max(0, Math.Min(4, tier));
            var list = ListFor(tier);
            if (list.Length == 0) throw new InvalidOperationException("Empty puzzle list.");
            int offset = tier == 3 ? list.Length / 3 : tier == 4 ? list.Length * 2 / 3 : 0;
            serial = Math.Max(0, serial);
            int index = (serial + offset) % list.Length;
            // Consecutive puzzles alternate mirror / colour variants; a
            // position returns in the same form only after 4 passes.
            int variant = (serial + serial / list.Length + (tier >= 3 ? tier - 2 : 0)) % 4;
            var source = Parse(list[index]);
            bool mirror = (variant & 1) != 0, swap = (variant & 2) != 0;
            var puzzle = new ChessRefPuzzle();
            puzzle.Board = ChessRef.TransformBoard(source.Board, mirror, swap);
            puzzle.WhiteToMove = swap ? !source.WhiteToMove : source.WhiteToMove;
            puzzle.Line = new int[source.Line.Length];
            for (int i = 0; i < source.Line.Length; i++) puzzle.Line[i] = ChessRef.TransformMove(source.Line[i], mirror, swap);
            return puzzle;
        }
    }

    [Serializable] public sealed class ChessRefSave
    {
        public int version = 2, tier, serial;
        public int[] played;
        public bool usedSolution, hintUsed;
    }

    // One puzzle in play: the player moves the side to move; the bot replies
    // with the stored defence. Only the stored key moves are accepted, except
    // that any mate is accepted on the final move.
    public sealed class ChessRefGame
    {
        public const int MoveIllegal = 0, MoveWrong = 1, MoveContinue = 2, MoveSolved = 3;
        private readonly List<int> _played = new List<int>();
        private char[] _board;
        private bool _whiteToMove;

        public int Tier { get; private set; }
        public int Serial { get; private set; }
        public ChessRefPuzzle Puzzle { get; private set; }
        public bool PlayerIsWhite { get { return Puzzle.WhiteToMove; } }
        public bool WhiteToMove { get { return _whiteToMove; } }
        public bool IsPlayerTurn { get { return !IsSolved && _whiteToMove == Puzzle.WhiteToMove; } }
        public bool IsSolved { get; private set; }
        public bool UsedSolution { get; set; }
        public bool HintUsed { get; set; }
        public int Ply { get { return _played.Count; } }
        public int MateIn { get { return Puzzle.MateIn; } }
        public int MovesLeft { get { return (Puzzle.Line.Length - _played.Count + 1) / 2; } }
        public int LastMove { get { return _played.Count == 0 ? -1 : _played[_played.Count - 1]; } }

        public ChessRefGame(int tier, int serial)
        {
            Tier = Math.Max(0, Math.Min(4, tier)); Serial = Math.Max(0, serial);
            Puzzle = ChessRefLibrary.For(Tier, Serial);
            _board = (char[])Puzzle.Board.Clone(); _whiteToMove = Puzzle.WhiteToMove;
        }

        public char PieceAt(int square) { return square >= 0 && square < 64 ? _board[square] : ChessRef.Empty; }
        public char[] BoardCopy() { return (char[])_board.Clone(); }
        public char[] InitialBoard() { return (char[])Puzzle.Board.Clone(); }
        public bool InCheck(bool white) { return ChessRef.InCheck(_board, white); }
        public List<int> MovesFrom(int square) { return ChessRef.LegalFrom(_board, _whiteToMove, square); }

        // The stored move expected next (player or bot), or -1.
        public int ExpectedMove { get { return IsSolved || _played.Count >= Puzzle.Line.Length ? -1 : Puzzle.Line[_played.Count]; } }

        public int TryPlayerMove(int move)
        {
            if (!IsPlayerTurn || !ChessRef.IsLegalMove(_board, _whiteToMove, move)) return MoveIllegal;
            bool final = _played.Count == Puzzle.Line.Length - 1;
            bool accepted = move == Puzzle.Line[_played.Count] || (final && ChessRef.GivesMate(_board, _whiteToMove, move));
            if (!accepted) return MoveWrong;
            Play(move);
            if (final) { IsSolved = true; return MoveSolved; }
            return MoveContinue;
        }

        // Bot defence; returns the move played or -1.
        public int BotReply()
        {
            if (IsSolved || IsPlayerTurn) return -1;
            int move = ExpectedMove;
            if (move < 0 || !ChessRef.IsLegalMove(_board, _whiteToMove, move))
            {
                var legal = ChessRef.Legal(_board, _whiteToMove);
                if (legal.Count == 0) return -1;
                move = legal[0];
            }
            Play(move);
            return move;
        }

        private void Play(int move)
        {
            _board = ChessRef.Apply(_board, move);
            _whiteToMove = !_whiteToMove;
            _played.Add(move);
        }

        public int HintMove { get { return IsPlayerTurn ? ExpectedMove : -1; } }

        public ChessRefSave Save()
        {
            var save = new ChessRefSave();
            save.tier = Tier; save.serial = Serial; save.played = _played.ToArray();
            save.usedSolution = UsedSolution; save.hintUsed = HintUsed;
            return save;
        }

        public static ChessRefGame FromSave(ChessRefSave save)
        {
            if (save == null || save.version != 2) throw new ArgumentException("Invalid chess save.");
            var game = new ChessRefGame(save.tier, save.serial);
            if (save.played != null)
                foreach (int move in save.played)
                {
                    if (game.IsSolved) throw new ArgumentException("Moves after the solve.");
                    if (game.IsPlayerTurn) { if (game.TryPlayerMove(move) < MoveContinue) throw new ArgumentException("Invalid saved move."); }
                    else if (game.BotReply() != move) throw new ArgumentException("Invalid saved reply.");
                }
            game.UsedSolution = save.usedSolution; game.HintUsed = save.hintUsed;
            return game;
        }
    }
}
