using System;
using System.Collections.Generic;
using System.Linq;

namespace PocketArcade
{
    [Serializable] public sealed class BlockFillSave { public int version = 1, difficulty, piece; public bool[] filled; }

    public sealed class BlockFillBoard
    {
        private readonly Stack<bool[]> _undo = new Stack<bool[]>();
        public int Difficulty { get; private set; }
        public int Size { get; private set; }
        public int Piece { get; private set; }
        public bool[] Filled { get; private set; }
        public bool IsSolved { get { return Filled.All(value => value); } }
        public bool CanUndo { get { return _undo.Count > 0; } }
        public int Remaining { get { return Filled.Count(value => !value); } }

        public BlockFillBoard(int difficulty)
        {
            Difficulty = Math.Max(0, Math.Min(4, difficulty));
            Size = 4 + Difficulty;
            Filled = new bool[Size * Size];
        }

        public int PieceLength { get { return Size % 2 == 1 && Piece % ((Size + 1) / 2) == Size / 2 ? 1 : 2; } }

        public bool Place(int cell)
        {
            if (cell < 0 || cell >= Filled.Length || IsSolved) return false;
            int length = PieceLength, x = cell % Size;
            if (x + length > Size) return false;
            for (int i = 0; i < length; i++) if (Filled[cell + i]) return false;
            _undo.Push((bool[])Filled.Clone());
            for (int i = 0; i < length; i++) Filled[cell + i] = true;
            Piece++;
            return true;
        }

        public bool Undo()
        {
            if (_undo.Count == 0) return false;
            Filled = _undo.Pop(); Piece = Math.Max(0, Piece - 1); return true;
        }

        public int Hint()
        {
            for (int row = 0; row < Size; row++)
                for (int col = 0; col < Size; col++)
                {
                    int cell = row * Size + col, length = PieceLength;
                    if (col + length <= Size && Enumerable.Range(0, length).All(i => !Filled[cell + i])) return cell;
                }
            return -1;
        }

        public BlockFillSave Save() { return new BlockFillSave { difficulty = Difficulty, piece = Piece, filled = (bool[])Filled.Clone() }; }
        public static BlockFillBoard FromSave(BlockFillSave save)
        {
            if (save == null || save.version != 1) throw new ArgumentException("Invalid Block Fill save.");
            var board = new BlockFillBoard(save.difficulty);
            if (save.filled == null || save.filled.Length != board.Filled.Length) throw new ArgumentException("Invalid Block Fill cells.");
            board.Filled = (bool[])save.filled.Clone(); board.Piece = Math.Max(0, save.piece); return board;
        }
    }

    [Serializable] public sealed class MultiFillSave { public int version = 1, difficulty, moves; public int[] cells; }

    public sealed class MultiFillBoard
    {
        private readonly Stack<int[]> _undo = new Stack<int[]>();
        public int Difficulty { get; private set; }
        public int Size { get; private set; }
        public int ColorCount { get; private set; }
        public int Moves { get; private set; }
        public int MoveLimit { get; private set; }
        public int[] Cells { get; private set; }
        public bool CanUndo { get { return _undo.Count > 0; } }
        public bool IsSolved { get { return Cells.All(value => value == Cells[0]); } }

        public MultiFillBoard(int seed, int difficulty)
        {
            Difficulty = Math.Max(0, Math.Min(4, difficulty)); Size = 5 + Difficulty; ColorCount = 4 + Difficulty / 2;
            MoveLimit = 13 + Difficulty * 3; Cells = new int[Size * Size];
            var random = new Random(seed);
            for (int i = 0; i < Cells.Length; i++) Cells[i] = random.Next(ColorCount);
            if (IsSolved) Cells[Cells.Length - 1] = (Cells[0] + 1) % ColorCount;
        }

        public bool Choose(int color)
        {
            if (color < 0 || color >= ColorCount || color == Cells[0] || IsSolved) return false;
            _undo.Push((int[])Cells.Clone()); int original = Cells[0]; var queue = new Queue<int>(); var seen = new bool[Cells.Length];
            queue.Enqueue(0); seen[0] = true;
            while (queue.Count > 0)
            {
                int cell = queue.Dequeue(); Cells[cell] = color; int x = cell % Size, y = cell / Size;
                int[] next = { x > 0 ? cell - 1 : -1, x + 1 < Size ? cell + 1 : -1, y > 0 ? cell - Size : -1, y + 1 < Size ? cell + Size : -1 };
                foreach (int n in next) if (n >= 0 && !seen[n] && Cells[n] == original) { seen[n] = true; queue.Enqueue(n); }
            }
            Moves++; return true;
        }

        public bool Undo()
        {
            if (_undo.Count == 0) return false; Cells = _undo.Pop(); Moves = Math.Max(0, Moves - 1); return true;
        }
        public int Hint()
        {
            var counts = new int[ColorCount]; var seen = new bool[Cells.Length]; var queue = new Queue<int>(); int original = Cells[0];
            queue.Enqueue(0); seen[0] = true;
            while (queue.Count > 0)
            {
                int cell = queue.Dequeue(), x = cell % Size, y = cell / Size;
                int[] next = { x > 0 ? cell - 1 : -1, x + 1 < Size ? cell + 1 : -1, y > 0 ? cell - Size : -1, y + 1 < Size ? cell + Size : -1 };
                foreach (int n in next) if (n >= 0 && !seen[n])
                {
                    seen[n] = true;
                    if (Cells[n] == original) queue.Enqueue(n); else counts[Cells[n]]++;
                }
            }
            int best = original == 0 ? 1 : 0;
            for (int i = 0; i < counts.Length; i++) if (i != original && counts[i] > counts[best]) best = i;
            return best;
        }
        public MultiFillSave Save() { return new MultiFillSave { difficulty = Difficulty, moves = Moves, cells = (int[])Cells.Clone() }; }
        public static MultiFillBoard FromSave(MultiFillSave save)
        {
            if (save == null || save.version != 1) throw new ArgumentException("Invalid Multi-Color Fill save.");
            var board = new MultiFillBoard(1, save.difficulty);
            if (save.cells == null || save.cells.Length != board.Cells.Length) throw new ArgumentException("Invalid Multi-Color Fill cells.");
            if (save.cells.Any(v => v < 0 || v >= board.ColorCount)) throw new ArgumentException("Invalid Multi-Color Fill colour.");
            board.Cells = (int[])save.cells.Clone(); board.Moves = Math.Max(0, save.moves); return board;
        }
    }

    [Serializable] public sealed class EscapeSave { public int version = 1, difficulty; public int[] positions; }
    public sealed class EscapeBlock
    {
        public int X, Y, Length; public bool Horizontal, Target;
        public EscapeBlock(int x, int y, int length, bool horizontal, bool target = false) { X = x; Y = y; Length = length; Horizontal = horizontal; Target = target; }
    }

    public sealed class EscapeBoard
    {
        private readonly Stack<int[]> _undo = new Stack<int[]>();
        public int Difficulty { get; private set; }
        public EscapeBlock[] Blocks { get; private set; }
        public int Moves { get; private set; }
        public bool CanUndo { get { return _undo.Count > 0; } }
        public bool IsSolved { get { return Blocks[0].X + Blocks[0].Length >= 6; } }

        public EscapeBoard(int difficulty)
        {
            Difficulty = Math.Max(0, Math.Min(4, difficulty));
            Blocks = new[] {
                new EscapeBlock(0, 2, 2, true, true), new EscapeBlock(2, 1, 2, false),
                new EscapeBlock(3, 2, 2, false), new EscapeBlock(4, 1, 2, false),
                new EscapeBlock(0, 0, 2, true), new EscapeBlock(4, 4, 2, true)
            };
        }

        private int[] Snapshot() { var p = new int[Blocks.Length * 2 + 1]; p[0] = Moves; for (int i = 0; i < Blocks.Length; i++) { p[i * 2 + 1] = Blocks[i].X; p[i * 2 + 2] = Blocks[i].Y; } return p; }
        private void Restore(int[] p) { Moves = p[0]; for (int i = 0; i < Blocks.Length; i++) { Blocks[i].X = p[i * 2 + 1]; Blocks[i].Y = p[i * 2 + 2]; } }
        private bool Occupied(int x, int y, int except)
        {
            for (int i = 0; i < Blocks.Length; i++) if (i != except)
                for (int n = 0; n < Blocks[i].Length; n++) if (Blocks[i].X + (Blocks[i].Horizontal ? n : 0) == x && Blocks[i].Y + (Blocks[i].Horizontal ? 0 : n) == y) return true;
            return false;
        }
        public bool Move(int index, int direction)
        {
            if (index < 0 || index >= Blocks.Length || direction == 0 || IsSolved) return false;
            var b = Blocks[index]; int nx = b.X + (b.Horizontal ? Math.Sign(direction) : 0), ny = b.Y + (b.Horizontal ? 0 : Math.Sign(direction));
            if (nx < 0 || ny < 0 || nx + (b.Horizontal ? b.Length : 1) > 6 || ny + (b.Horizontal ? 1 : b.Length) > 6) return false;
            int edgeX = direction > 0 && b.Horizontal ? nx + b.Length - 1 : nx, edgeY = direction > 0 && !b.Horizontal ? ny + b.Length - 1 : ny;
            if (Occupied(edgeX, edgeY, index)) return false;
            _undo.Push(Snapshot()); b.X = nx; b.Y = ny; Moves++; return true;
        }
        public bool Undo() { if (_undo.Count == 0) return false; Restore(_undo.Pop()); return true; }
        public EscapeSave Save() { var p = Snapshot(); return new EscapeSave { difficulty = Difficulty, positions = p }; }
        public static EscapeBoard FromSave(EscapeSave save)
        {
            if (save == null || save.version != 1) throw new ArgumentException("Invalid Escape save."); var board = new EscapeBoard(save.difficulty);
            if (save.positions == null || save.positions.Length != board.Blocks.Length * 2 + 1) throw new ArgumentException("Invalid Escape positions."); board.Restore(save.positions); return board;
        }
    }

    [Serializable] public sealed class ChessPuzzleSave { public int version = 1, difficulty, mistakes; public bool solved; }
    public sealed class ChessPuzzleBoard
    {
        public int Difficulty { get; private set; }
        public int Mistakes { get; private set; }
        public bool IsSolved { get; private set; }
        public int QueenFrom { get { return 46; } } // g6
        public int MateSquare { get { return 54; } } // g7
        public ChessPuzzleBoard(int difficulty) { Difficulty = Math.Max(0, Math.Min(4, difficulty)); }
        public bool TryMove(int from, int to) { if (IsSolved) return false; if (from == QueenFrom && to == MateSquare) { IsSolved = true; return true; } Mistakes++; return false; }
        public ChessPuzzleSave Save() { return new ChessPuzzleSave { difficulty = Difficulty, mistakes = Mistakes, solved = IsSolved }; }
        public static ChessPuzzleBoard FromSave(ChessPuzzleSave save) { if (save == null || save.version != 1) throw new ArgumentException("Invalid Chess Puzzle save."); var b = new ChessPuzzleBoard(save.difficulty); b.Mistakes = Math.Max(0, save.mistakes); b.IsSolved = save.solved; return b; }
    }
}
