using System;
using System.Collections.Generic;

namespace PocketArcade
{
    // Independent conventional rules, not recovered implementation code.
    public abstract class DuelBoard
    {
        protected int[] cells;
        private int[] winningCells;
        protected List<int> moves = new List<int>();
        public abstract int Rows { get; }
        public abstract int Columns { get; }
        public int CurrentPlayer { get; protected set; }
        // 0 = ongoing, 1/2 = winning player, 3 = draw.
        public int Result { get; protected set; }
        public int[] WinningCells { get { return (int[])winningCells.Clone(); } protected set { winningCells = value; } }
        public int MoveCount { get { return moves.Count; } }
        public bool CanUndo { get { return moves.Count > 0; } }
        public int[] Cells { get { return (int[])cells.Clone(); } }
        public int Cell(int index) { return index < 0 || index >= cells.Length ? -1 : cells[index]; }
        public int[] ExportMoves() { return moves.ToArray(); }
        public abstract void Reset();
        public abstract int[] LegalMoves();
        public abstract bool Move(int move);
        protected abstract DuelBoard EmptyCopy();
        protected abstract int PositionScore(int player);

        public void RestoreMoves(int[] transcript)
        {
            if (transcript == null || transcript.Length > Rows * Columns) throw new ArgumentException("Invalid move transcript.");
            var check = EmptyCopy();
            foreach (int move in transcript)
                if (!check.Move(move)) throw new ArgumentException("Saved game contains an illegal move.");
            Reset();
            foreach (int move in transcript) Move(move);
        }

        public bool Undo()
        {
            if (!CanUndo) return false;
            int[] transcript = moves.GetRange(0, moves.Count - 1).ToArray();
            Reset();
            foreach (int move in transcript) Move(move);
            return true;
        }

        public int Count(int player)
        {
            int count = 0;
            foreach (int cell in cells) if (cell == player) count++;
            return count;
        }

        protected DuelBoard Copy()
        {
            var copy = EmptyCopy();
            copy.cells = (int[])cells.Clone();
            copy.moves = new List<int>(moves);
            copy.CurrentPlayer = CurrentPlayer;
            copy.Result = Result;
            copy.WinningCells = (int[])WinningCells.Clone();
            return copy;
        }

        public int ChooseMove(int strength, Random random)
        {
            if (random == null) throw new ArgumentNullException("random");
            int[] legal = LegalMoves();
            if (legal.Length == 0) return -1;
            if (strength <= 0) return legal[random.Next(legal.Length)];
            int depth = SearchDepthForStrength(strength);
            int player = CurrentPlayer;
            int bestScore = int.MinValue;
            var best = new List<int>();
            foreach (int move in legal)
            {
                var child = Copy();
                child.Move(move);
                int score = child.Search(depth - 1, player, -2000000, 2000000);
                if (score > bestScore) { bestScore = score; best.Clear(); }
                if (score == bestScore) best.Add(move);
            }
            return best[random.Next(best.Count)];
        }

        // Explicit independent preview profiles, not recovered original AI.
        // Tic Tac Toe already searches the whole game on Hard. Extra Hard
        // therefore removes take-backs rather than claiming a stronger solver.
        public int SearchDepthForStrength(int strength)
        {
            strength = Math.Max(0, Math.Min(4, strength));
            if (strength == 0) return 0;
            if (this is TicTacToeBoard) return strength >= 4 ? 9 : strength == 3 ? 7 : strength == 2 ? 5 : 2;
            if (this is ConnectFourBoard) return strength >= 4 ? 7 : strength == 3 ? 6 : strength == 2 ? 5 : 2;
            return strength >= 4 ? 6 : strength == 3 ? 5 : strength == 2 ? 4 : 2;
        }

        public bool AllowsUndoForStrength(int strength)
        { return !(this is TicTacToeBoard && strength >= 3); }

        private int Search(int depth, int player, int alpha, int beta)
        {
            if (Result != 0) return Result == 3 ? 0 : Result == player ? 1000000 + depth : -1000000 - depth;
            if (depth == 0) return PositionScore(player);
            bool maximize = CurrentPlayer == player;
            int best = maximize ? -2000000 : 2000000;
            foreach (int move in LegalMoves())
            {
                var child = Copy();
                child.Move(move);
                int value = child.Search(depth - 1, player, alpha, beta);
                if (maximize) { best = Math.Max(best, value); alpha = Math.Max(alpha, best); }
                else { best = Math.Min(best, value); beta = Math.Min(beta, best); }
                if (beta <= alpha) break;
            }
            return best;
        }

        protected bool DetectLine(int row, int column, int length)
        {
            int player = cells[row * Columns + column];
            int[] dr = { 0, 1, 1, 1 };
            int[] dc = { 1, 0, 1, -1 };
            for (int direction = 0; direction < 4; direction++)
            {
                var line = new List<int>();
                line.Add(row * Columns + column);
                for (int sign = -1; sign <= 1; sign += 2)
                {
                    int r = row + dr[direction] * sign, c = column + dc[direction] * sign;
                    while (r >= 0 && c >= 0 && r < Rows && c < Columns && cells[r * Columns + c] == player)
                    { line.Add(r * Columns + c); r += dr[direction] * sign; c += dc[direction] * sign; }
                }
                if (line.Count >= length) { WinningCells = line.ToArray(); return true; }
            }
            return false;
        }

        protected int LineScore(int length, int player)
        {
            int score = 0;
            int[] dr = { 0, 1, 1, 1 }, dc = { 1, 0, 1, -1 };
            for (int row = 0; row < Rows; row++) for (int column = 0; column < Columns; column++)
                for (int direction = 0; direction < 4; direction++)
                {
                    int endR = row + dr[direction] * (length - 1), endC = column + dc[direction] * (length - 1);
                    if (endR < 0 || endC < 0 || endR >= Rows || endC >= Columns) continue;
                    int ours = 0, theirs = 0;
                    for (int n = 0; n < length; n++)
                    {
                        int value = cells[(row + n * dr[direction]) * Columns + column + n * dc[direction]];
                        if (value == player) ours++;
                        else if (value != 0) theirs++;
                    }
                    if (theirs == 0) score += ours * ours * ours;
                    if (ours == 0) score -= theirs * theirs * theirs;
                }
            return score;
        }
    }

    public sealed class TicTacToeBoard : DuelBoard
    {
        public override int Rows { get { return 3; } }
        public override int Columns { get { return 3; } }
        public TicTacToeBoard() { Reset(); }
        protected override DuelBoard EmptyCopy() { return new TicTacToeBoard(); }
        public override void Reset()
        { cells = new int[9]; moves.Clear(); CurrentPlayer = 1; Result = 0; WinningCells = new int[0]; }
        public override int[] LegalMoves()
        {
            var legal = new List<int>();
            if (Result == 0) for (int i = 0; i < cells.Length; i++) if (cells[i] == 0) legal.Add(i);
            return legal.ToArray();
        }
        public override bool Move(int move)
        {
            if (Result != 0 || move < 0 || move >= 9 || cells[move] != 0) return false;
            cells[move] = CurrentPlayer; moves.Add(move);
            if (DetectLine(move / 3, move % 3, 3)) Result = CurrentPlayer;
            else if (moves.Count == 9) Result = 3;
            if (Result == 0) CurrentPlayer = 3 - CurrentPlayer;
            return true;
        }
        protected override int PositionScore(int player) { return LineScore(3, player); }
    }

    public sealed class ConnectFourBoard : DuelBoard
    {
        public override int Rows { get { return 6; } }
        public override int Columns { get { return 7; } }
        public ConnectFourBoard() { Reset(); }
        protected override DuelBoard EmptyCopy() { return new ConnectFourBoard(); }
        public override void Reset()
        { cells = new int[42]; moves.Clear(); CurrentPlayer = 1; Result = 0; WinningCells = new int[0]; }
        public override int[] LegalMoves()
        {
            var legal = new List<int>();
            // Center-first order improves pruning without affecting legal-move semantics.
            int[] order = { 3, 2, 4, 1, 5, 0, 6 };
            if (Result == 0) foreach (int column in order) if (cells[column] == 0) legal.Add(column);
            return legal.ToArray();
        }
        public override bool Move(int column)
        {
            if (Result != 0 || column < 0 || column >= 7 || cells[column] != 0) return false;
            int row = 5;
            while (cells[row * 7 + column] != 0) row--;
            cells[row * 7 + column] = CurrentPlayer; moves.Add(column);
            if (DetectLine(row, column, 4)) Result = CurrentPlayer;
            else if (moves.Count == 42) Result = 3;
            if (Result == 0) CurrentPlayer = 3 - CurrentPlayer;
            return true;
        }
        protected override int PositionScore(int player)
        {
            int score = LineScore(4, player);
            for (int row = 0; row < 6; row++)
                score += cells[row * 7 + 3] == player ? 3 : cells[row * 7 + 3] == 0 ? 0 : -3;
            return score;
        }
    }

    public sealed class ReversiBoard : DuelBoard
    {
        public override int Rows { get { return 8; } }
        public override int Columns { get { return 8; } }
        public ReversiBoard() { Reset(); }
        protected override DuelBoard EmptyCopy() { return new ReversiBoard(); }
        public override void Reset()
        {
            cells = new int[64]; moves.Clear(); CurrentPlayer = 1; Result = 0; WinningCells = new int[0];
            cells[27] = cells[36] = 2; cells[28] = cells[35] = 1;
        }
        public int[] Flips(int index, int player)
        {
            var flips = new List<int>();
            if (index < 0 || index >= 64 || cells[index] != 0 || (player != 1 && player != 2)) return flips.ToArray();
            for (int dr = -1; dr <= 1; dr++) for (int dc = -1; dc <= 1; dc++)
            {
                if (dr == 0 && dc == 0) continue;
                int row = index / 8 + dr, column = index % 8 + dc;
                var line = new List<int>();
                while (row >= 0 && row < 8 && column >= 0 && column < 8 && cells[row * 8 + column] == 3 - player)
                { line.Add(row * 8 + column); row += dr; column += dc; }
                if (line.Count > 0 && row >= 0 && row < 8 && column >= 0 && column < 8 && cells[row * 8 + column] == player)
                    flips.AddRange(line);
            }
            return flips.ToArray();
        }
        private int[] LegalFor(int player)
        {
            var legal = new List<int>();
            for (int i = 0; i < 64; i++) if (cells[i] == 0 && Flips(i, player).Length > 0) legal.Add(i);
            return legal.ToArray();
        }
        public override int[] LegalMoves() { return Result == 0 ? LegalFor(CurrentPlayer) : new int[0]; }
        public override bool Move(int move)
        {
            if (Result != 0) return false;
            int[] flips = Flips(move, CurrentPlayer);
            if (flips.Length == 0) return false;
            cells[move] = CurrentPlayer;
            foreach (int flip in flips) cells[flip] = CurrentPlayer;
            moves.Add(move);
            CurrentPlayer = 3 - CurrentPlayer;
            // A player with no legal move passes automatically, including non-full endgames.
            if (LegalFor(CurrentPlayer).Length == 0)
            {
                CurrentPlayer = 3 - CurrentPlayer;
                if (LegalFor(CurrentPlayer).Length == 0)
                { int one = Count(1), two = Count(2); Result = one == two ? 3 : one > two ? 1 : 2; }
            }
            return true;
        }
        protected override int PositionScore(int player)
        {
            int opponent = 3 - player;
            int score = 4 * (LegalFor(player).Length - LegalFor(opponent).Length);
            int occupied = Count(1) + Count(2);
            score += (occupied > 48 ? 8 : 1) * (Count(player) - Count(opponent));
            int[] corners = { 0, 7, 56, 63 };
            foreach (int corner in corners)
            {
                score += cells[corner] == player ? 100 : cells[corner] == opponent ? -100 : 0;
                if (cells[corner] != 0) continue;
                int row = corner / 8, column = corner % 8;
                int nearR = row == 0 ? 1 : 6, nearC = column == 0 ? 1 : 6;
                int[] danger = { nearR * 8 + column, row * 8 + nearC, nearR * 8 + nearC };
                foreach (int index in danger)
                    score += cells[index] == player ? -20 : cells[index] == opponent ? 20 : 0;
            }
            return score;
        }
    }

    [Serializable]
    public sealed class DuelSave
    {
        public int version = 1;
        public int[] moves;
        public bool vsComputer = true;
        public int strength = 1;
        public int humanPlayer = 1;
        public int playerOneWins;
        public int playerTwoWins;
        public int draws;
        public bool gameCounted;
    }
}
