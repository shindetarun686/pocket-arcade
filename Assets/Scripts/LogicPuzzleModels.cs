using System;
using System.Collections.Generic;

namespace PocketArcade
{
    [Serializable] public sealed class PointerSave { public int version = 1; public int seed; public int size = 5; public int[] removed; }
    public sealed class PointerBoard
    {
        public readonly int Seed, Size;
        private readonly int[] _directions;
        private readonly bool[] _removed;
        private readonly List<int> _moves = new List<int>();
        private readonly int[] _witness;
        private static readonly int[] Dx = { -1, 1, 0, 0 }, Dy = { 0, 0, -1, 1 };
        public int Remaining { get { return Size * Size - _moves.Count; } }
        public bool IsSolved { get { return Remaining == 0; } }
        public bool CanUndo { get { return _moves.Count > 0; } }
        public PointerBoard(int seed, int size)
        {
            if (size < 4 || size > 8) throw new ArgumentException("Pointer size must be four through eight.");
            Seed = seed; Size = size; _directions = new int[size * size]; _removed = new bool[size * size];
            var order = new List<int>(); for (var i = 0; i < size * size; i++) order.Add(i);
            var random = new Random(seed);
            // Insert from the interior outward. An outward-facing clear ray
            // always exists; inverse insertion order is a removal witness.
            for (var i = order.Count - 1; i > 0; i--) { var j = random.Next(i + 1); var t = order[i]; order[i] = order[j]; order[j] = t; }
            order.Sort((a, b) => Depth(b).CompareTo(Depth(a)));
            var present = new bool[size * size];
            foreach (var cell in order)
            {
                var choices = new List<int>();
                for (var direction = 0; direction < 4; direction++) if (ClearRay(cell, direction, present)) choices.Add(direction);
                if (choices.Count == 0) throw new InvalidOperationException("Pointer construction invariant failed.");
                _directions[cell] = choices[random.Next(choices.Count)]; present[cell] = true;
            }
            order.Reverse(); _witness = order.ToArray();
        }
        private int Depth(int cell) { return Math.Min(Math.Min(cell / Size, Size - 1 - cell / Size), Math.Min(cell % Size, Size - 1 - cell % Size)); }
        private bool ClearRay(int cell, int direction, bool[] present)
        {
            var x = cell % Size + Dx[direction]; var y = cell / Size + Dy[direction];
            while (x >= 0 && x < Size && y >= 0 && y < Size) { if (present[y * Size + x]) return false; x += Dx[direction]; y += Dy[direction]; }
            return true;
        }
        public int Direction(int cell) { if (cell < 0 || cell >= _directions.Length) throw new ArgumentOutOfRangeException("cell"); return _directions[cell]; }
        public bool IsRemoved(int cell) { return cell >= 0 && cell < _removed.Length && _removed[cell]; }
        public bool CanRemove(int cell)
        {
            if (cell < 0 || cell >= _removed.Length || _removed[cell]) return false;
            var present = new bool[_removed.Length]; for (var i = 0; i < present.Length; i++) present[i] = !_removed[i];
            return ClearRay(cell, _directions[cell], present);
        }
        public bool Remove(int cell) { if (!CanRemove(cell)) return false; _removed[cell] = true; _moves.Add(cell); return true; }
        public bool Undo() { if (!CanUndo) return false; var i = _moves[_moves.Count - 1]; _moves.RemoveAt(_moves.Count - 1); _removed[i] = false; return true; }
        public int[] InitialSolution() { return (int[])_witness.Clone(); }
        // The nearest remaining pointer in this pointer's exit path, or -1.
        public int Blocker(int cell)
        {
            if (cell < 0 || cell >= _removed.Length || _removed[cell]) return -1;
            var x = cell % Size + Dx[_directions[cell]]; var y = cell / Size + Dy[_directions[cell]];
            while (x >= 0 && x < Size && y >= 0 && y < Size) { var i = y * Size + x; if (!_removed[i]) return i; x += Dx[_directions[cell]]; y += Dy[_directions[cell]]; }
            return -1;
        }
        // Removing pointers only clears paths, so any removable pointer keeps
        // the board solvable.
        public int Hint() { for (var i = 0; i < _removed.Length; i++) if (CanRemove(i)) return i; return -1; }
        public PointerSave Save() { return new PointerSave { seed = Seed, size = Size, removed = _moves.ToArray() }; }
        public static PointerBoard FromSave(PointerSave save)
        {
            if (save == null || save.version != 1 || save.removed == null) throw new ArgumentException("Invalid pointer save.");
            var board = new PointerBoard(save.seed, save.size);
            if (save.removed.Length > save.size * save.size) throw new ArgumentException("Too many removed pointers.");
            foreach (var i in save.removed) if (!board.Remove(i)) throw new ArgumentException("Illegal pointer transcript.");
            return board;
        }
    }

    [Serializable] public sealed class MazePaintSave { public int version = 1; public int seed; public int[] moves; public int difficulty; }
    public sealed class MazePaintBoard
    {
        public const int Size = 7;
        public readonly int Seed;
        public readonly int GenerationDifficulty;
        private readonly bool[] _floor = new bool[Size * Size];
        private bool[] _painted = new bool[Size * Size];
        private readonly List<int> _moves = new List<int>();
        public int Position { get; private set; }
        private int[] _witness;
        public int MoveCount { get { return _moves.Count; } }
        public bool CanUndo { get { return _moves.Count > 0; } }
        public bool IsSolved { get { for (var i = 0; i < _floor.Length; i++) if (_floor[i] && !_painted[i]) return false; return true; } }
        public int PaintedCount { get { var n = 0; foreach (var b in _painted) if (b) n++; return n; } }
        public int FloorCount { get { var n = 0; foreach (var b in _floor) if (b) n++; return n; } }
        private static readonly int[] Dx = { -1, 1, 0, 0 }, Dy = { 0, 0, -1, 1 };
        public MazePaintBoard(int seed) : this(seed, -1) { }
        public MazePaintBoard(int seed, int difficulty)
        {
            if (difficulty < -1 || difficulty > 4) throw new ArgumentException("Invalid maze difficulty.");
            Seed = seed; GenerationDifficulty = difficulty;
            if (difficulty == 0)
            {
                // A short, fully paintable turning corridor teaches slide-to-wall.
                for (var x = 1; x <= 5; x++) _floor[Size + x] = true;
                _floor[2 * Size + 5] = _floor[3 * Size + 5] = true;
                _floor[3 * Size + 4] = _floor[3 * Size + 3] = true;
                _witness = FindSolution(); Position = Size + 1; _painted[Position] = true; return;
            }
            var random = new Random(seed); var accepted = false;
            for (var attempt = 0; attempt < (difficulty < 0 ? 64 : 128) && !accepted; attempt++)
            {
                Array.Clear(_floor, 0, _floor.Length); Carve(1, 1, random); _witness = FindSolution();
                accepted = difficulty < 0 ? _witness.Length > 0 : _witness.Length == (difficulty == 4 ? 7 : difficulty + 4);
            }
            if (!accepted)
            {
                if (difficulty >= 1)
                {
                    // Bounded deterministic fallbacks retain the selected, proved
                    // 5/6/7-slide solution bands instead of hanging generation.
                    var fallback = new MazePaintBoard(new[] { 0, 1, 8, 3, 3 }[difficulty]);
                    Array.Copy(fallback._floor, _floor, _floor.Length); _witness = fallback.InitialSolution();
                }
                else
                {
                    Array.Clear(_floor, 0, _floor.Length);
                    for (var y = 1; y < Size - 1; y += 2) for (var x = 1; x < Size - 1; x++) _floor[y * Size + x] = true;
                    _floor[2 * Size + 5] = true; _floor[4 * Size + 1] = true;
                    _witness = FindSolution();
                    if (_witness.Length == 0) throw new InvalidOperationException("Maze fallback invariant failed.");
                }
            }
            Position = Size + 1; _painted[Position] = true;
        }
        private void Carve(int x, int y, Random random)
        {
            _floor[y * Size + x] = true; var directions = new[] { 0, 1, 2, 3 };
            for (var i = 3; i > 0; i--) { var j = random.Next(i + 1); var t = directions[i]; directions[i] = directions[j]; directions[j] = t; }
            foreach (var d in directions)
            {
                var nx = x + 2 * Dx[d]; var ny = y + 2 * Dy[d];
                if (nx <= 0 || nx >= Size - 1 || ny <= 0 || ny >= Size - 1 || _floor[ny * Size + nx]) continue;
                _floor[(y + Dy[d]) * Size + x + Dx[d]] = true; Carve(nx, ny, random);
            }
        }
        private int Slide(int start, int direction, bool[] painted)
        {
            var x = start % Size; var y = start / Size;
            while (true)
            {
                var nx = x + Dx[direction]; var ny = y + Dy[direction];
                if (nx < 0 || ny < 0 || nx >= Size || ny >= Size || !_floor[ny * Size + nx]) break;
                x = nx; y = ny; if (painted != null) painted[y * Size + x] = true;
            }
            return y * Size + x;
        }
        private struct SearchStep { public ulong Previous; public int Direction; }
        private int[] FindSolution() { return FindSolution(Size + 1, null); }
        private int[] FindSolution(int startPosition, bool[] paintedNow)
        {
            // A reachable-floor union alone is not a proof that one playthrough
            // can paint every floor. Search full (position, painted-set) states.
            const int bits = Size * Size;
            const ulong mask = (1UL << bits) - 1;
            ulong goal = 0; for (var i = 0; i < bits; i++) if (_floor[i]) goal |= 1UL << i;
            ulong startPaint = 1UL << startPosition;
            if (paintedNow != null) for (var i = 0; i < bits; i++) if (paintedNow[i]) startPaint |= 1UL << i;
            ulong start = startPaint | ((ulong)startPosition << bits);
            if (startPaint == goal) return new int[0];
            var previous = new Dictionary<ulong, SearchStep>(); var queue = new Queue<ulong>();
            previous.Add(start, new SearchStep()); queue.Enqueue(start);
            while (queue.Count > 0 && previous.Count < 20000)
            {
                var state = queue.Dequeue(); var position = (int)(state >> bits);
                for (var direction = 0; direction < 4; direction++)
                {
                    var painted = new bool[bits]; for (var i = 0; i < bits; i++) painted[i] = ((state & mask) & (1UL << i)) != 0;
                    var end = Slide(position, direction, painted); if (end == position) continue;
                    ulong covered = 0; for (var i = 0; i < bits; i++) if (painted[i]) covered |= 1UL << i;
                    var next = covered | ((ulong)end << bits); if (previous.ContainsKey(next)) continue;
                    previous.Add(next, new SearchStep { Previous = state, Direction = direction });
                    if (covered == goal)
                    {
                        var result = new List<int>(); var key = next;
                        while (key != start) { var step = previous[key]; result.Add(step.Direction); key = step.Previous; }
                        result.Reverse(); return result.ToArray();
                    }
                    queue.Enqueue(next);
                }
            }
            return new int[0];
        }
        public int[] InitialSolution() { return (int[])_witness.Clone(); }
        // First direction of a shortest finishing sequence from the current
        // state, or -1 when the maze cannot be completed from here.
        public int Hint()
        {
            if (IsSolved) return -1;
            var path = FindSolution(Position, _painted);
            return path.Length > 0 ? path[0] : -1;
        }
        // Cells crossed when sliding from `from` in `direction` (for animation).
        public int[] PathOf(int from, int direction)
        {
            var cells = new List<int>(); int x = from % Size, y = from / Size;
            int dx = direction == 0 ? -1 : direction == 1 ? 1 : 0, dy = direction == 2 ? -1 : direction == 3 ? 1 : 0;
            while (true)
            {
                int nx = x + dx, ny = y + dy;
                if (nx < 0 || ny < 0 || nx >= Size || ny >= Size || !_floor[ny * Size + nx]) break;
                x = nx; y = ny; cells.Add(y * Size + x);
            }
            return cells.ToArray();
        }
        public bool AllFloorReachableBySlides()
        {
            var visited = new bool[_floor.Length]; var covered = new bool[_floor.Length]; var queue = new Queue<int>();
            queue.Enqueue(Size + 1); visited[Size + 1] = true; covered[Size + 1] = true;
            while (queue.Count > 0)
            {
                var at = queue.Dequeue();
                for (var d = 0; d < 4; d++) { var end = Slide(at, d, covered); if (!visited[end]) { visited[end] = true; queue.Enqueue(end); } }
            }
            for (var i = 0; i < _floor.Length; i++) if (_floor[i] && !covered[i]) return false;
            return true;
        }
        public bool IsFloor(int i) { return i >= 0 && i < _floor.Length && _floor[i]; }
        public bool IsPainted(int i) { return i >= 0 && i < _painted.Length && _painted[i]; }
        public bool Move(int direction)
        {
            if (direction < 0 || direction > 3 || IsSolved || _moves.Count >= 10000) return false;
            var end = Slide(Position, direction, null); if (end == Position) return false;
            Position = Slide(Position, direction, _painted); _moves.Add(direction); return true;
        }
        public bool Undo()
        {
            if (!CanUndo) return false;
            _moves.RemoveAt(_moves.Count - 1); var transcript = _moves.ToArray(); _moves.Clear();
            _painted = new bool[_floor.Length]; Position = Size + 1; _painted[Position] = true;
            foreach (var d in transcript) Move(d); return true;
        }
        public MazePaintSave Save() { return new MazePaintSave { version = GenerationDifficulty < 0 ? 1 : 2, seed = Seed, moves = _moves.ToArray(), difficulty = GenerationDifficulty }; }
        public static MazePaintBoard FromSave(MazePaintSave save)
        {
            if (save == null || (save.version != 1 && save.version != 2) || save.moves == null || save.moves.Length > 10000) throw new ArgumentException("Invalid maze save.");
            if (save.version == 2 && (save.difficulty < 0 || save.difficulty > 4)) throw new ArgumentException("Invalid saved maze difficulty.");
            var board = save.version == 1 ? new MazePaintBoard(save.seed) : new MazePaintBoard(save.seed, save.difficulty);
            foreach (var d in save.moves) if (!board.Move(d)) throw new ArgumentException("Illegal maze transcript."); return board;
        }
    }

    [Serializable] public sealed class PetdokuSave { public int version = 1; public int seed; public int[] marks; public int givenCount; }
    public sealed class PetdokuBoard
    {
        public const int Size = 5;
        public readonly int Seed;
        public readonly int GivenCount;
        private readonly bool[] _givens = new bool[Size * Size];
        private int[] _regions = new int[Size * Size];
        private int[] _marks = new int[Size * Size];
        private readonly Stack<int[]> _history = new Stack<int[]>();
        public bool CanUndo { get { return _history.Count > 0; } }
        public int Region(int i) { return _regions[i]; }
        public int Mark(int i) { return _marks[i]; }
        public bool IsGiven(int i) { return i >= 0 && i < _givens.Length && _givens[i]; }
        public PetdokuBoard(int seed) : this(seed, 0) { }
        public PetdokuBoard(int seed, int givenCount)
        {
            if (givenCount < 0 || givenCount > 3) throw new ArgumentException("Invalid given-pet count.");
            Seed = seed; GivenCount = givenCount; var random = new Random(seed); var permutations = new List<int[]>(); BuildPermutations(new int[Size], 0, 0, permutations);
            var accepted = false;
            for (var attempt = 0; attempt < 256 && !accepted; attempt++)
            {
                for (var i = 0; i < _regions.Length; i++) _regions[i] = -1;
                var solution = permutations[random.Next(permutations.Count)];
                for (var row = 0; row < Size; row++) _regions[row * Size + solution[row]] = row;
                for (var step = 0; step < Size * Size - Size; step++)
                {
                    var frontier = new List<int>();
                    for (var i = 0; i < _regions.Length; i++) if (_regions[i] < 0 && Neighbors(i).Count > 0) frontier.Add(i);
                    var next = frontier[random.Next(frontier.Count)]; var neighbors = Neighbors(next); _regions[next] = neighbors[random.Next(neighbors.Count)];
                }
                accepted = CountSolutions(2) == 1;
            }
            if (!accepted)
                _regions = new[] { 1,1,1,0,0, 1,1,1,0,0, 1,1,2,0,3, 1,4,4,3,3, 4,4,4,4,3 };
            var answer = Solution();
            for (var n = 0; n < givenCount; n++)
            {
                int row = Size - 1 - n, cell = row * Size + answer[row];
                _givens[cell] = true; _marks[cell] = 1;
            }
        }
        private List<int> Neighbors(int i)
        {
            var values = new List<int>();
            var neighbors = new[] { i % Size > 0 ? i - 1 : -1, i % Size < Size - 1 ? i + 1 : -1, i >= Size ? i - Size : -1, i < Size * (Size - 1) ? i + Size : -1 };
            foreach (var j in neighbors) if (j >= 0 && _regions[j] >= 0 && !values.Contains(_regions[j])) values.Add(_regions[j]);
            return values;
        }
        private static void BuildPermutations(int[] values, int row, int columns, List<int[]> found)
        {
            if (row == Size) { found.Add((int[])values.Clone()); return; }
            for (var c = 0; c < Size; c++) if ((columns & (1 << c)) == 0 && (row == 0 || Math.Abs(values[row - 1] - c) > 1))
            { values[row] = c; BuildPermutations(values, row + 1, columns | (1 << c), found); }
        }
        private int Solve(int row, int columns, int regions, int previous, int[] solution, int limit)
        {
            if (row == Size) return 1;
            var total = 0;
            for (var c = 0; c < Size; c++)
            {
                var region = _regions[row * Size + c];
                if ((columns & (1 << c)) != 0 || (regions & (1 << region)) != 0 || (row > 0 && Math.Abs(previous - c) <= 1)) continue;
                solution[row] = c; total += Solve(row + 1, columns | (1 << c), regions | (1 << region), c, solution, limit - total);
                if (total >= limit) return total;
            }
            return total;
        }
        public int CountSolutions(int limit) { if (limit < 1 || limit > 100) throw new ArgumentException("Invalid solution limit."); return Solve(0, 0, 0, -2, new int[Size], limit); }
        public bool IsConflict(int cell)
        {
            if (_marks[cell] != 1) return false;
            for (var i = 0; i < _marks.Length; i++)
                if (i != cell && _marks[i] == 1 && (i / Size == cell / Size || i % Size == cell % Size || _regions[i] == _regions[cell] || (Math.Abs(i / Size - cell / Size) <= 1 && Math.Abs(i % Size - cell % Size) <= 1))) return true;
            return false;
        }
        public bool IsSolved
        {
            get { var count = 0; for (var i = 0; i < _marks.Length; i++) if (_marks[i] == 1) { count++; if (IsConflict(i)) return false; } return count == Size; }
        }
        public bool Cycle(int i)
        {
            if (i < 0 || i >= _marks.Length || IsSolved || _givens[i]) return false;
            _history.Push((int[])_marks.Clone()); _marks[i] = (_marks[i] + 1) % 3; return true;
        }
        public bool Undo() { if (!CanUndo) return false; _marks = _history.Pop(); return true; }
        // Sets a mark directly (0 empty, 1 pet, 2 cross) as one undo step.
        public bool SetMark(int i, int mark)
        {
            if (i < 0 || i >= _marks.Length || mark < 0 || mark > 2 || IsSolved || _marks[i] == mark || _givens[i]) return false;
            _history.Push((int[])_marks.Clone()); _marks[i] = mark; return true;
        }
        private static bool Attacks(int a, int b, int[] regions)
        {
            return a != b && (a / Size == b / Size || a % Size == b % Size || regions[a] == regions[b] || (Math.Abs(a / Size - b / Size) <= 1 && Math.Abs(a % Size - b % Size) <= 1));
        }
        // Crosses every empty square that a pet at `i` rules out, inside the
        // same undo step as the placement that preceded it.
        public int AutoCross(int i)
        {
            if (i < 0 || i >= _marks.Length || _marks[i] != 1) return 0;
            var count = 0;
            for (var j = 0; j < _marks.Length; j++) if (_marks[j] == 0 && Attacks(i, j, _regions)) { _marks[j] = 2; count++; }
            return count;
        }
        // Column of the pet in each row of the unique solution.
        public int[] Solution()
        {
            var solution = new int[Size];
            if (!SolveFirst(0, 0, 0, -2, solution)) throw new InvalidOperationException("Petdoku has no solution.");
            return solution;
        }
        private bool SolveFirst(int row, int columns, int regions, int previous, int[] solution)
        {
            if (row == Size) return true;
            for (var c = 0; c < Size; c++)
            {
                var region = _regions[row * Size + c];
                if ((columns & (1 << c)) != 0 || (regions & (1 << region)) != 0 || (row > 0 && Math.Abs(previous - c) <= 1)) continue;
                solution[row] = c;
                if (SolveFirst(row + 1, columns | (1 << c), regions | (1 << region), c, solution)) return true;
            }
            return false;
        }
        // Removes a misplaced pet, or places one correct pet. Returns the cell.
        public int ApplyHint()
        {
            if (IsSolved) return -1;
            var solution = Solution();
            for (var i = 0; i < _marks.Length; i++)
                if (_marks[i] == 1 && solution[i / Size] != i % Size) { _history.Push((int[])_marks.Clone()); _marks[i] = 0; return i; }
            for (var row = 0; row < Size; row++)
            {
                var i = row * Size + solution[row];
                if (_marks[i] != 1) { _history.Push((int[])_marks.Clone()); _marks[i] = 1; return i; }
            }
            return -1;
        }
        public PetdokuSave Save() { return new PetdokuSave { version = GivenCount == 0 ? 1 : 2, seed = Seed, marks = (int[])_marks.Clone(), givenCount = GivenCount }; }
        public static PetdokuBoard FromSave(PetdokuSave save)
        {
            if (save == null || (save.version != 1 && save.version != 2) || save.marks == null || save.marks.Length != Size * Size) throw new ArgumentException("Invalid Petdoku save.");
            foreach (var mark in save.marks) if (mark < 0 || mark > 2) throw new ArgumentException("Invalid pet mark.");
            var board = new PetdokuBoard(save.seed, save.version == 1 ? 0 : save.givenCount);
            for (var i = 0; i < save.marks.Length; i++) if (board.IsGiven(i) && save.marks[i] != 1) throw new ArgumentException("A given pet was modified.");
            board._marks = (int[])save.marks.Clone(); return board;
        }
    }

    [Serializable] public sealed class ShikakuSave { public int version = 1; public int seed; public int[] rectangles; public int maxArea; }
    public sealed class ShikakuBoard
    {
        public const int Size = 6;
        public readonly int Seed;
        public readonly int PartitionMaxArea;
        private readonly int[] _clues = new int[Size * Size];
        private readonly int[] _owners = new int[Size * Size];
        private readonly List<int[]> _rectangles = new List<int[]>();
        public bool CanUndo { get { return _rectangles.Count > 0; } }
        public bool IsSolved { get { foreach (var i in _owners) if (i == 0) return false; return true; } }
        public int Clue(int i) { return i >= 0 && i < _clues.Length ? _clues[i] : 0; }
        public int Owner(int i) { return i >= 0 && i < _owners.Length ? _owners[i] : 0; }
        public ShikakuBoard(int seed) : this(seed, 8) { }
        public ShikakuBoard(int seed, int partitionMaxArea)
        {
            if (partitionMaxArea < 2 || partitionMaxArea > 18) throw new ArgumentException("Invalid rectangle size limit.");
            Seed = seed; PartitionMaxArea = partitionMaxArea; var random = new Random(seed); var accepted = false;
            for (var attempt = 0; attempt < 96 && !accepted; attempt++)
            { Array.Clear(_clues, 0, _clues.Length); Partition(0, 0, Size, Size, random); accepted = CountSolutions(2) == 1; }
            if (!accepted)
            {
                Array.Clear(_clues, 0, _clues.Length);
                for (var r = 0; r < Size; r++) for (var c = 0; c < Size; c += Math.Min(Size, PartitionMaxArea))
                    _clues[r * Size + c] = Math.Min(Size - c, PartitionMaxArea);
            }
        }
        private void Partition(int row, int column, int height, int width, Random random)
        {
            if ((height * width <= PartitionMaxArea && random.Next(3) != 0) || height * width == 1)
            { _clues[(row + random.Next(height)) * Size + column + random.Next(width)] = height * width; return; }
            if (height > 1 && (width == 1 || random.Next(2) == 0))
            { var split = random.Next(1, height); Partition(row, column, split, width, random); Partition(row + split, column, height - split, width, random); }
            else { var split = random.Next(1, width); Partition(row, column, height, split, random); Partition(row, column + split, height, width - split, random); }
        }
        private List<ulong> Options(int cell)
        {
            var options = new List<ulong>(); var area = _clues[cell];
            for (var height = 1; height <= Size; height++)
            {
                if (area % height != 0 || area / height > Size) continue; var width = area / height;
                for (var top = Math.Max(0, cell / Size - height + 1); top <= Math.Min(cell / Size, Size - height); top++)
                for (var left = Math.Max(0, cell % Size - width + 1); left <= Math.Min(cell % Size, Size - width); left++)
                {
                    ulong mask = 0; var valid = true;
                    for (var r = top; r < top + height; r++) for (var c = left; c < left + width; c++)
                    { var i = r * Size + c; if (i != cell && _clues[i] != 0) valid = false; mask |= 1UL << i; }
                    if (valid) options.Add(mask);
                }
            }
            return options;
        }
        public int CountSolutions(int limit)
        {
            if (limit < 1 || limit > 100) throw new ArgumentException("Invalid solution limit.");
            var options = new List<List<ulong>>(); for (var i = 0; i < _clues.Length; i++) if (_clues[i] != 0) options.Add(Options(i));
            var used = new bool[options.Count]; var nodes = 0;
            return Count(options, used, 0UL, 0, limit, ref nodes);
        }
        private static int Count(List<List<ulong>> options, bool[] used, ulong occupied, int depth, int limit, ref int nodes)
        {
            if (++nodes > 200000) return limit; // Reject an unproved generation candidate.
            if (depth == options.Count) return occupied == (1UL << (Size * Size)) - 1 ? 1 : 0;
            var chosen = -1; var count = int.MaxValue;
            for (var i = 0; i < options.Count; i++) if (!used[i])
            { var n = 0; foreach (var mask in options[i]) if ((mask & occupied) == 0) n++; if (n < count) { count = n; chosen = i; } }
            if (count == 0) return 0; var total = 0; used[chosen] = true;
            foreach (var mask in options[chosen]) if ((mask & occupied) == 0)
            { total += Count(options, used, occupied | mask, depth + 1, limit - total, ref nodes); if (total >= limit) break; }
            used[chosen] = false; return total;
        }
        public bool PlaceRectangle(int first, int second)
        {
            if (first < 0 || second < 0 || first >= _clues.Length || second >= _clues.Length || IsSolved) return false;
            var top = Math.Min(first / Size, second / Size); var bottom = Math.Max(first / Size, second / Size);
            var left = Math.Min(first % Size, second % Size); var right = Math.Max(first % Size, second % Size);
            var area = (bottom - top + 1) * (right - left + 1); var clueCount = 0; var value = 0;
            for (var r = top; r <= bottom; r++) for (var c = left; c <= right; c++)
            { var i = r * Size + c; if (_owners[i] != 0) return false; if (_clues[i] != 0) { clueCount++; value = _clues[i]; } }
            if (clueCount != 1 || value != area) return false;
            _rectangles.Add(new[] { first, second });
            for (var r = top; r <= bottom; r++) for (var c = left; c <= right; c++) _owners[r * Size + c] = _rectangles.Count;
            return true;
        }
        public bool Undo()
        {
            if (!CanUndo) return false; for (var i = 0; i < _owners.Length; i++) if (_owners[i] == _rectangles.Count) _owners[i] = 0;
            _rectangles.RemoveAt(_rectangles.Count - 1); return true;
        }
        // Removes the rectangle covering `cell`. Later rectangles keep their
        // order, so the save transcript stays a valid placement sequence.
        public bool RemoveAt(int cell)
        {
            var owner = Owner(cell); if (owner == 0) return false;
            _rectangles.RemoveAt(owner - 1);
            Array.Clear(_owners, 0, _owners.Length);
            for (var n = 0; n < _rectangles.Count; n++)
            {
                int a = _rectangles[n][0], b = _rectangles[n][1];
                for (var r = Math.Min(a / Size, b / Size); r <= Math.Max(a / Size, b / Size); r++)
                for (var c = Math.Min(a % Size, b % Size); c <= Math.Max(a % Size, b % Size); c++) _owners[r * Size + c] = n + 1;
            }
            return true;
        }
        // Area of the rectangle spanned by two corners, and its clue when it
        // holds exactly one clue (otherwise 0).
        public void Measure(int first, int second, out int area, out int clue)
        {
            area = (Math.Abs(first / Size - second / Size) + 1) * (Math.Abs(first % Size - second % Size) + 1); clue = 0; var clues = 0;
            for (var r = Math.Min(first / Size, second / Size); r <= Math.Max(first / Size, second / Size); r++)
            for (var c = Math.Min(first % Size, second % Size); c <= Math.Max(first % Size, second % Size); c++)
                if (_clues[r * Size + c] != 0) { clues++; clue = _clues[r * Size + c]; }
            if (clues != 1) clue = 0;
        }
        // Corners of one not-yet-placed rectangle from the unique solution.
        // Returns false with wrongCell set when a placed rectangle is wrong.
        public bool Hint(out int first, out int second, out int wrongCell)
        {
            first = second = wrongCell = -1;
            var solution = SolutionRectangles();
            if (solution == null) return false;
            foreach (var placed in _rectangles)
            {
                var match = false;
                foreach (var rect in solution) if (SameRect(rect, placed)) { match = true; break; }
                if (!match) { wrongCell = placed[0]; return false; }
            }
            foreach (var rect in solution)
            {
                var done = false;
                foreach (var placed in _rectangles) if (SameRect(rect, placed)) { done = true; break; }
                if (!done) { first = rect[0]; second = rect[1]; return true; }
            }
            return false;
        }
        private static bool SameRect(int[] a, int[] b)
        {
            return Math.Min(a[0] / Size, a[1] / Size) == Math.Min(b[0] / Size, b[1] / Size) && Math.Max(a[0] / Size, a[1] / Size) == Math.Max(b[0] / Size, b[1] / Size)
                && Math.Min(a[0] % Size, a[1] % Size) == Math.Min(b[0] % Size, b[1] % Size) && Math.Max(a[0] % Size, a[1] % Size) == Math.Max(b[0] % Size, b[1] % Size);
        }
        private List<int[]> SolutionRectangles()
        {
            var options = new List<List<ulong>>();
            for (var i = 0; i < _clues.Length; i++) if (_clues[i] != 0) options.Add(Options(i));
            var chosen = new ulong[options.Count];
            if (!FindFirst(options, chosen, new bool[options.Count], 0UL, 0)) return null;
            var result = new List<int[]>();
            foreach (var mask in chosen)
            {
                int top = Size, left = Size, bottom = -1, right = -1;
                for (var i = 0; i < Size * Size; i++) if ((mask & (1UL << i)) != 0) { top = Math.Min(top, i / Size); bottom = Math.Max(bottom, i / Size); left = Math.Min(left, i % Size); right = Math.Max(right, i % Size); }
                result.Add(new[] { top * Size + left, bottom * Size + right });
            }
            return result;
        }
        private static bool FindFirst(List<List<ulong>> options, ulong[] chosen, bool[] used, ulong occupied, int depth)
        {
            if (depth == options.Count) return occupied == (1UL << (Size * Size)) - 1;
            var pick = -1; var count = int.MaxValue;
            for (var i = 0; i < options.Count; i++) if (!used[i])
            { var n = 0; foreach (var mask in options[i]) if ((mask & occupied) == 0) n++; if (n < count) { count = n; pick = i; } }
            if (count == 0) return false; used[pick] = true;
            foreach (var mask in options[pick]) if ((mask & occupied) == 0)
            { chosen[pick] = mask; if (FindFirst(options, chosen, used, occupied | mask, depth + 1)) return true; }
            used[pick] = false; return false;
        }
        public ShikakuSave Save()
        {
            var packed = new int[_rectangles.Count * 2]; for (var i = 0; i < _rectangles.Count; i++) { packed[i * 2] = _rectangles[i][0]; packed[i * 2 + 1] = _rectangles[i][1]; }
            return new ShikakuSave { version = PartitionMaxArea == 8 ? 1 : 2, seed = Seed, rectangles = packed, maxArea = PartitionMaxArea };
        }
        public static ShikakuBoard FromSave(ShikakuSave save)
        {
            if (save == null || (save.version != 1 && save.version != 2) || save.rectangles == null || save.rectangles.Length > Size * Size * 2 || save.rectangles.Length % 2 != 0) throw new ArgumentException("Invalid rectangle save.");
            var board = new ShikakuBoard(save.seed, save.version == 1 ? 8 : save.maxArea);
            for (var i = 0; i < save.rectangles.Length; i += 2) if (!board.PlaceRectangle(save.rectangles[i], save.rectangles[i + 1])) throw new ArgumentException("Illegal rectangle transcript."); return board;
        }
    }
}
