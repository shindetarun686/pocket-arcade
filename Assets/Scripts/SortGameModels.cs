using System;
using System.Collections.Generic;

namespace PocketArcade
{
    [Serializable]
    public sealed class SortUndoData
    {
        public int moves;
        public int[] cells;
    }

    [Serializable]
    public sealed class SortBoardSave
    {
        public int version = 1;
        public string game;
        public int seed;
        public int moves;
        public int[] cells;
        public SortUndoData[] history;
        public int level;
        public bool extraUnlocked;
    }

    public struct SortMove
    {
        public int From;
        public int To;
        public SortMove(int from, int to) { From = from; To = to; }
    }

    public abstract class ColorSortBoard
    {
        // Water Sort and the classic boards always hold four layers. Levelled
        // Nuts boards (save version 2) size each bolt per level; use Height.
        public const int Capacity = 4;
        // Legacy (level 0) board dimensions.
        public const int ColorCount = 4;
        public const int ContainerCount = 6;
        public const int MaxColors = 7;
        private const int HistoryLimit = 128;
        private const int MoveLimit = 1000000;
        private const int SolverNodeLimit = 60000;
        private int[] _cells;
        private readonly List<SortUndoData> _history = new List<SortUndoData>();
        private readonly bool _bulkPour;
        private readonly SortMove[] _initialSolution;
        public int Seed { get; private set; }
        public int Moves { get; private set; }
        public int Level { get; private set; }
        public int Colors { get; private set; }
        public int Tubes { get; private set; }
        public int Height { get; private set; }
        private int _saveVersion = 1;
        public bool HasExtraTube { get { return Level > 0; } }
        public bool ExtraUnlocked { get; private set; }
        public int ExtraTube { get { return HasExtraTube ? Tubes - 1 : -1; } }
        public bool CanUndo { get { return _history.Count > 0; } }
        public bool IsSolved { get { return Solved(_cells, Tubes, Height); } }
        public string GameId { get { return _bulkPour ? "water" : "nuts"; } }

        public static int ColorsForLevel(int level)
        {
            if (level <= 1) return 3;
            if (level <= 3) return 4;
            if (level <= 6) return 5;
            if (level <= 10) return 6;
            return MaxColors;
        }

        protected ColorSortBoard(int seed, bool bulkPour)
        {
            Seed = seed;
            _bulkPour = bulkPour;
            Colors = ColorCount; Tubes = ContainerCount; Height = Capacity;
            _cells = new int[ContainerCount * Capacity];
            for (int i = 0; i < _cells.Length; i++) _cells[i] = -1;
            var random = new Random(seed);
            int[] colors = { 0, 1, 2, 3 };
            int[] tubes = { 0, 1, 2, 3, 4, 5 };
            Shuffle(colors, random);
            Shuffle(tubes, random);
            for (int tube = 0; tube < 4; tube++)
            for (int slot = 0; slot < Capacity; slot++)
            {
                int color = tube < 2 ? (tube + slot) % 2 : 2 + (tube + slot) % 2;
                _cells[tubes[tube] * Capacity + slot] = colors[color];
            }
            // Independently authored alternating pairs. Every inverse-free move in
            // this witness is legal for both transfer variants, for every seed.
            int[] from = { 0,1,0,1,0,1,0,1, 2,3,2,3,2,3,2,3 };
            int[] to =   { 4,5,5,4,4,5,5,4, 0,1,1,0,0,1,1,0 };
            _initialSolution = new SortMove[from.Length];
            for (int i = 0; i < from.Length; i++) _initialSolution[i] = new SortMove(tubes[from[i]], tubes[to[i]]);
        }

        // Levelled board: ColorsForLevel(level) mixed tubes, two empty tubes and
        // one locked spare tube. Every accepted layout has a solver-found
        // solution that does not need the spare.
        protected ColorSortBoard(int seed, bool bulkPour, int level)
            : this(seed, bulkPour, level, level < 1 ? 0 : ColorsForLevel(level), Capacity, 1) { }

        // General levelled board: colors mixed stacks of the given height.
        // For height four this reproduces the original levelled layouts.
        protected ColorSortBoard(int seed, bool bulkPour, int level, int colors, int height, int saveVersion)
        {
            if (level < 1) throw new ArgumentException("Level boards start at level 1.");
            if (colors < 2 || colors > MaxColors || height < 3 || height > 6) throw new ArgumentException("Unsupported sort level size.");
            Seed = seed; _bulkPour = bulkPour; Level = level; _saveVersion = saveVersion;
            Colors = colors; Tubes = Colors + 3; Height = height;
            int trivialRun = height <= 4 ? 3 : height - 1;
            for (int attempt = 0; attempt < 400; attempt++)
            {
                var random = new Random(unchecked(seed * 31 + attempt * 7919 + level));
                var units = new List<int>();
                for (int color = 0; color < Colors; color++) for (int k = 0; k < height; k++) units.Add(color);
                for (int i = units.Count - 1; i > 0; i--) { int j = random.Next(i + 1); int t = units[i]; units[i] = units[j]; units[j] = t; }
                var cells = new int[Tubes * height];
                for (int i = 0; i < cells.Length; i++) cells[i] = -1;
                for (int i = 0; i < units.Count; i++) cells[i] = units[i];
                bool trivial = false;
                for (int tube = 0; tube < Colors && !trivial; tube++)
                {
                    int same = 1; for (int slot = 1; slot < height; slot++) if (cells[tube * height + slot] == cells[tube * height]) same++;
                    if (same >= trivialRun) trivial = true;
                }
                if (trivial) continue;
                var path = Solve(cells, Tubes - 1, bulkPour, height);
                if (path == null || path.Count < Colors * 2) continue;
                _cells = cells; _initialSolution = path.ToArray();
                return;
            }
            throw new InvalidOperationException("No solvable sort level could be generated.");
        }

        private static void Shuffle(int[] values, Random random)
        {
            for (int i = values.Length - 1; i > 0; i--)
            {
                int other = random.Next(i + 1);
                int item = values[i]; values[i] = values[other]; values[other] = item;
            }
        }

        public bool IsLocked(int container) { return HasExtraTube && !ExtraUnlocked && container == ExtraTube; }
        private int Usable { get { return HasExtraTube && !ExtraUnlocked ? Tubes - 1 : Tubes; } }

        public bool UnlockExtraTube()
        {
            if (!HasExtraTube || ExtraUnlocked || IsSolved) return false;
            ExtraUnlocked = true; return true;
        }

        public int Count(int container)
        {
            if (container < 0 || container >= Tubes) throw new ArgumentOutOfRangeException("container");
            return Count(_cells, container, Height);
        }

        public int ColorAt(int container, int slot)
        {
            if (container < 0 || container >= Tubes || slot < 0 || slot >= Height)
                throw new ArgumentOutOfRangeException("container");
            return _cells[container * Height + slot];
        }

        // True when the tube is full of one color (a finished stack).
        public bool IsComplete(int container)
        {
            if (Count(container) != Height) return false;
            for (int slot = 1; slot < Height; slot++) if (_cells[container * Height + slot] != _cells[container * Height]) return false;
            return true;
        }

        private static int Count(int[] cells, int container, int cap)
        {
            int count = 0;
            while (count < cap && cells[container * cap + count] >= 0) count++;
            return count;
        }

        public bool CanMove(int from, int to)
        {
            if (IsSolved || Moves >= MoveLimit || from >= Usable || to >= Usable) return false;
            return CanTransfer(_cells, from, to, Tubes, Height);
        }

        private static bool CanTransfer(int[] cells, int from, int to, int tubes, int cap)
        {
            if (from < 0 || to < 0 || from >= tubes || to >= tubes || from == to) return false;
            int source = Count(cells, from, cap), target = Count(cells, to, cap);
            return source > 0 && target < cap && (target == 0 || cells[from * cap + source - 1] == cells[to * cap + target - 1]);
        }

        private static int Transfer(int[] cells, int from, int to, bool bulk, int tubes, int cap)
        {
            if (!CanTransfer(cells, from, to, tubes, cap)) return 0;
            int source = Count(cells, from, cap), target = Count(cells, to, cap);
            int color = cells[from * cap + source - 1];
            int amount = 1;
            if (bulk)
                while (amount < source && amount < cap - target && cells[from * cap + source - amount - 1] == color) amount++;
            for (int i = 0; i < amount; i++)
            {
                cells[from * cap + source - i - 1] = -1;
                cells[to * cap + target + i] = color;
            }
            return amount;
        }

        public bool Move(int from, int to)
        {
            if (!CanMove(from, to)) return false;
            _history.Add(new SortUndoData { cells = (int[])_cells.Clone(), moves = Moves });
            if (_history.Count > HistoryLimit) _history.RemoveAt(0);
            Transfer(_cells, from, to, _bulkPour, Tubes, Height);
            Moves++;
            return true;
        }

        public bool Undo()
        {
            if (!CanUndo) return false;
            var snapshot = _history[_history.Count - 1];
            _history.RemoveAt(_history.Count - 1);
            _cells = (int[])snapshot.cells.Clone();
            Moves = snapshot.moves;
            return true;
        }

        public SortMove[] InitialSolution() { return (SortMove[])_initialSolution.Clone(); }

        // First move of a solver-found continuation from the current position,
        // or null when this position cannot be finished (undo is then needed).
        // The plan is reused while the player follows it, so repeated hints
        // always make progress instead of re-planning around a cycle.
        private List<SortMove> _plan;
        private List<int[]> _planStates;

        public SortMove? Hint()
        {
            if (IsSolved) return null;
            if (_planStates != null)
                for (int step = 0; step < _planStates.Count; step++)
                    if (SameCells(_planStates[step], _cells)) return _plan[step];
            var path = Solve((int[])_cells.Clone(), Usable, _bulkPour, Height);
            if (path == null || path.Count == 0) { _plan = null; _planStates = null; return null; }
            _plan = path; _planStates = new List<int[]>();
            var state = (int[])_cells.Clone();
            foreach (var move in path) { _planStates.Add((int[])state.Clone()); Transfer(state, move.From, move.To, _bulkPour, Tubes, Height); }
            return path[0];
        }

        private static bool SameCells(int[] a, int[] b)
        {
            if (a.Length != b.Length) return false;
            for (int i = 0; i < a.Length; i++) if (a[i] != b[i]) return false;
            return true;
        }

        private static string Key(int[] cells, int tubes, int cap)
        {
            var parts = new string[tubes];
            for (int tube = 0; tube < tubes; tube++)
            {
                var chars = new char[cap];
                for (int slot = 0; slot < cap; slot++) chars[slot] = (char)('a' + cells[tube * cap + slot] + 1);
                parts[tube] = new string(chars);
            }
            Array.Sort(parts, StringComparer.Ordinal);
            return string.Join("|", parts);
        }

        private static bool Uniform(int[] cells, int tube, int cap)
        {
            int count = Count(cells, tube, cap);
            for (int slot = 1; slot < count; slot++) if (cells[tube * cap + slot] != cells[tube * cap]) return false;
            return true;
        }

        // Depth-first search with a visited set over canonical (tube-order
        // independent) states. Returns a valid move list or null.
        private static List<SortMove> Solve(int[] start, int tubes, bool bulk, int cap)
        {
            var visited = new HashSet<string>();
            var path = new List<SortMove>();
            int nodes = 0;
            return Search(start, tubes, bulk, cap, visited, path, ref nodes) ? path : null;
        }

        private static bool Search(int[] cells, int tubes, bool bulk, int cap, HashSet<string> visited, List<SortMove> path, ref int nodes)
        {
            if (Solved(cells, tubes, cap)) return true;
            if (++nodes > SolverNodeLimit || !visited.Add(Key(cells, tubes, cap))) return false;
            var moves = new List<KeyValuePair<int, SortMove>>();
            for (int from = 0; from < tubes; from++)
            {
                int source = Count(cells, from, cap);
                if (source == 0 || (source == cap && Uniform(cells, from, cap))) continue;
                bool fromUniform = Uniform(cells, from, cap);
                bool triedEmpty = false;
                for (int to = 0; to < tubes; to++)
                {
                    if (!CanTransfer(cells, from, to, tubes, cap)) continue;
                    int target = Count(cells, to, cap);
                    if (target == 0)
                    {
                        if (fromUniform || triedEmpty) continue; // pointless or symmetric
                        triedEmpty = true;
                    }
                    int score = target > 0 ? (Uniform(cells, to, cap) ? 3 : 2) : 0;
                    moves.Add(new KeyValuePair<int, SortMove>(-score, new SortMove(from, to)));
                }
            }
            moves.Sort((a, b) => a.Key.CompareTo(b.Key));
            foreach (var entry in moves)
            {
                var next = (int[])cells.Clone();
                Transfer(next, entry.Value.From, entry.Value.To, bulk, tubes, cap);
                path.Add(entry.Value);
                if (Search(next, tubes, bulk, cap, visited, path, ref nodes)) return true;
                path.RemoveAt(path.Count - 1);
                if (nodes > SolverNodeLimit) return false;
            }
            return false;
        }

        private static bool Solved(int[] cells, int tubes, int cap)
        {
            for (int tube = 0; tube < tubes; tube++)
            {
                int count = Count(cells, tube, cap);
                if (count == 0) continue;
                if (count != cap) return false;
                for (int slot = 1; slot < count; slot++)
                    if (cells[tube * cap + slot] != cells[tube * cap]) return false;
            }
            return true;
        }

        private void ValidateCells(int[] cells)
        {
            if (cells == null || cells.Length != Tubes * Height) throw new ArgumentException("Invalid sort board size.");
            int[] colors = new int[Colors];
            for (int tube = 0; tube < Tubes; tube++)
            {
                bool gap = false;
                for (int slot = 0; slot < Height; slot++)
                {
                    int value = cells[tube * Height + slot];
                    if (value == -1) { gap = true; continue; }
                    if (gap || value < 0 || value >= Colors) throw new ArgumentException("Invalid sort stack.");
                    colors[value]++;
                }
            }
            for (int i = 0; i < colors.Length; i++)
                if (colors[i] != Height) throw new ArgumentException("Sort color inventory changed.");
        }

        private bool LegalTransition(int[] from, int[] to)
        {
            if (Solved(from, Tubes, Height)) return false;
            for (int source = 0; source < Tubes; source++)
            for (int target = 0; target < Tubes; target++)
            {
                int[] copy = (int[])from.Clone();
                if (Transfer(copy, source, target, _bulkPour, Tubes, Height) == 0) continue;
                bool same = true;
                for (int i = 0; i < copy.Length; i++) if (copy[i] != to[i]) { same = false; break; }
                if (same) return true;
            }
            return false;
        }

        public SortBoardSave ExportSave()
        {
            var history = new SortUndoData[_history.Count];
            for (int i = 0; i < history.Length; i++) history[i] = new SortUndoData { moves = _history[i].moves, cells = (int[])_history[i].cells.Clone() };
            return new SortBoardSave { version = _saveVersion, game = GameId, seed = Seed, moves = Moves, cells = (int[])_cells.Clone(), history = history, level = Level, extraUnlocked = ExtraUnlocked };
        }

        public void Restore(SortBoardSave save)
        {
            if (save == null || save.version != _saveVersion || save.game != GameId || save.seed != Seed || save.level != Level || save.moves < 0 || save.moves > MoveLimit)
                throw new ArgumentException("Invalid sort save header.");
            if (save.extraUnlocked && !HasExtraTube) throw new ArgumentException("Invalid spare tube state.");
            ValidateCells(save.cells);
            var history = save.history ?? new SortUndoData[0];
            if (history.Length > HistoryLimit || history.Length > save.moves) throw new ArgumentException("Invalid sort history length.");
            for (int i = 0; i < history.Length; i++)
            {
                if (history[i] == null || history[i].moves != save.moves - history.Length + i) throw new ArgumentException("Invalid sort history counter.");
                ValidateCells(history[i].cells);
                if (!LegalTransition(history[i].cells, i + 1 < history.Length ? history[i + 1].cells : save.cells))
                    throw new ArgumentException("Invalid sort history transition.");
            }
            if (!save.extraUnlocked && HasExtraTube && Count(save.cells, ExtraTube, Height) != 0) throw new ArgumentException("Locked tube is not empty.");
            _cells = (int[])save.cells.Clone();
            Moves = save.moves;
            ExtraUnlocked = save.extraUnlocked;
            _history.Clear();
            for (int i = 0; i < history.Length; i++) _history.Add(new SortUndoData { moves = history[i].moves, cells = (int[])history[i].cells.Clone() });
        }
    }

    public sealed class WaterSortBoard : ColorSortBoard
    {
        public WaterSortBoard(int seed) : base(seed, true) { }
        public WaterSortBoard(int seed, int level) : base(seed, true, level) { }
    }

    public sealed class NutsAndBoltsBoard : ColorSortBoard
    {
        public NutsAndBoltsBoard(int seed) : base(seed, false) { }
        // Levelled Nuts (save version 2): every matching top nut moves in one
        // turn and bolt height varies by level. Levels 1-3 follow the user's
        // 2026-11-24 gameplay recording (3x3, 2x5, 4 colours on 4-high bolts);
        // later levels are an independent progression.
        public NutsAndBoltsBoard(int seed, int level)
            : base(seed, true, level, ColorsForNutsLevel(level), HeightForNutsLevel(level), 2) { }

        public static int ColorsForNutsLevel(int level)
        {
            if (level == 1) return 3;
            if (level == 2) return 2;
            if (level == 3) return 4;
            return ColorsForLevel(level);
        }

        public static int HeightForNutsLevel(int level)
        {
            if (level == 1) return 3;
            if (level == 2) return 5;
            if (level == 3) return 4;
            return level % 3 == 2 ? 5 : 4;
        }
    }

    [Serializable]
    public sealed class DotsAndBoxesSave
    {
        public int version = 1;
        public int size = 4;
        public bool vsComputer = true;
        public int[] playedEdges;
    }

    public sealed class DotsAndBoxesBoard
    {
        private readonly int[] _edges;
        private readonly int[] _boxes;
        private readonly List<int> _moves = new List<int>();
        public int Size { get; private set; }
        public bool AgainstComputer { get; private set; }
        public int CurrentPlayer { get; private set; }
        public int HorizontalCount { get { return Size * (Size + 1); } }
        public int EdgeCount { get { return 2 * HorizontalCount; } }
        public int Moves { get { return _moves.Count; } }
        public int LastEdge { get { return _moves.Count > 0 ? _moves[_moves.Count - 1] : -1; } }
        public bool CanUndo { get { return Moves > 0; } }
        public bool IsComplete { get { return Moves == EdgeCount; } }
        public int Winner { get { return !IsComplete || Score(1) == Score(2) ? 0 : Score(1) > Score(2) ? 1 : 2; } }

        public DotsAndBoxesBoard(int size, bool againstComputer)
        {
            if (size < 2 || size > 7) throw new ArgumentException("Dots board size must be 2 through 7.");
            Size = size;
            AgainstComputer = againstComputer;
            CurrentPlayer = 1;
            _edges = new int[EdgeCount];
            _boxes = new int[size * size];
        }

        public int EdgeOwner(int edge)
        {
            if (edge < 0 || edge >= EdgeCount) throw new ArgumentOutOfRangeException("edge");
            return _edges[edge];
        }

        public int BoxOwner(int row, int column)
        {
            if (row < 0 || row >= Size || column < 0 || column >= Size) throw new ArgumentOutOfRangeException("row");
            return _boxes[row * Size + column];
        }

        public int Score(int player)
        {
            if (player != 1 && player != 2) throw new ArgumentOutOfRangeException("player");
            int score = 0;
            for (int i = 0; i < _boxes.Length; i++) if (_boxes[i] == player) score++;
            return score;
        }

        public bool CanPlay(int edge) { return edge >= 0 && edge < EdgeCount && _edges[edge] == 0 && !IsComplete; }

        private int Sides(int row, int column)
        {
            return (_edges[row * Size + column] != 0 ? 1 : 0)
                 + (_edges[(row + 1) * Size + column] != 0 ? 1 : 0)
                 + (_edges[HorizontalCount + row * (Size + 1) + column] != 0 ? 1 : 0)
                 + (_edges[HorizontalCount + row * (Size + 1) + column + 1] != 0 ? 1 : 0);
        }

        private bool Touches(int edge, int row, int column)
        {
            return edge == row * Size + column || edge == (row + 1) * Size + column ||
                   edge == HorizontalCount + row * (Size + 1) + column || edge == HorizontalCount + row * (Size + 1) + column + 1;
        }

        public bool Play(int edge)
        {
            if (!CanPlay(edge)) return false;
            _edges[edge] = CurrentPlayer;
            _moves.Add(edge);
            int captures = 0;
            for (int row = 0; row < Size; row++)
            for (int col = 0; col < Size; col++)
                if (_boxes[row * Size + col] == 0 && Sides(row, col) == 4)
                { _boxes[row * Size + col] = CurrentPlayer; captures++; }
            if (captures == 0) CurrentPlayer = 3 - CurrentPlayer;
            return true;
        }

        public bool Undo()
        {
            if (!CanUndo) return false;
            int[] remaining = new int[Moves - 1];
            _moves.CopyTo(0, remaining, 0, remaining.Length);
            Array.Clear(_edges, 0, _edges.Length);
            Array.Clear(_boxes, 0, _boxes.Length);
            _moves.Clear();
            CurrentPlayer = 1;
            for (int i = 0; i < remaining.Length; i++) Play(remaining[i]);
            return true;
        }

        public bool UndoDecision()
        {
            if (!CanUndo) return false;
            Undo();
            if (AgainstComputer) while (CanUndo && CurrentPlayer == 2) Undo();
            return true;
        }

        public int ChooseComputerMove(Random random)
        {
            if (!AgainstComputer || CurrentPlayer != 2 || IsComplete) return -1;
            random = random ?? new Random(31 * Moves + Size);
            int best = -1, bestValue = int.MinValue, ties = 0;
            for (int edge = 0; edge < EdgeCount; edge++)
            {
                if (!CanPlay(edge)) continue;
                int captures = 0, risks = 0;
                for (int row = 0; row < Size; row++)
                for (int col = 0; col < Size; col++)
                {
                    if (!Touches(edge, row, col)) continue;
                    int sides = Sides(row, col);
                    if (sides == 3) captures++;
                    if (sides == 2) risks++;
                }
                int value = captures * 100 - risks;
                if (value > bestValue) { best = edge; bestValue = value; ties = 1; }
                else if (value == bestValue && random.Next(++ties) == 0) best = edge;
            }
            return best;
        }

        public DotsAndBoxesSave ExportSave()
        {
            return new DotsAndBoxesSave { size = Size, vsComputer = AgainstComputer, playedEdges = _moves.ToArray() };
        }

        public static DotsAndBoxesBoard FromSave(DotsAndBoxesSave save)
        {
            if (save == null || save.version != 1 || save.playedEdges == null) throw new ArgumentException("Invalid Dots and Boxes save.");
            var board = new DotsAndBoxesBoard(save.size, save.vsComputer);
            if (save.playedEdges.Length > board.EdgeCount) throw new ArgumentException("Too many saved edges.");
            for (int i = 0; i < save.playedEdges.Length; i++)
                if (!board.Play(save.playedEdges[i])) throw new ArgumentException("Illegal saved edge sequence.");
            return board;
        }
    }
}
