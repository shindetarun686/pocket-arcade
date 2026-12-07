using System;
using System.Collections.Generic;

namespace PocketArcade
{
    // Independently implemented rules. No Unity dependency, original game code or assets.
    [Serializable]
    public sealed class SudokuSave
    {
        public int version = 1;
        public int seed;
        public int difficulty;
        public int[] givens;
        public int[] cells;
        public int[] notes;
    }

    public sealed class SudokuBoard
    {
        private readonly Stack<int[][]> _undo = new Stack<int[][]>();
        public int Seed { get; private set; }
        public int Difficulty { get; private set; }
        public int[] Givens { get; private set; }
        public int[] Cells { get; private set; }
        public int[] Notes { get; private set; }
        public bool CanUndo { get { return _undo.Count != 0; } }

        public SudokuBoard(int seed, int difficulty)
        {
            if (difficulty < 0 || difficulty > 4) throw new ArgumentOutOfRangeException("difficulty");
            Seed = seed;
            Difficulty = difficulty;
            var random = new Random(seed);
            int[] digits = { 1, 2, 3, 4, 5, 6, 7, 8, 9 };
            Shuffle(digits, random);
            var rows = ShuffledGroups(random);
            var columns = ShuffledGroups(random);
            Givens = new int[81];
            for (var row = 0; row < 9; row++)
                for (var column = 0; column < 9; column++)
                    Givens[row * 9 + column] = digits[(rows[row] * 3 + rows[row] / 3 + columns[column]) % 9];
            int[] order = new int[81];
            for (var i = 0; i < 81; i++) order[i] = i;
            Shuffle(order, random);
            int remaining = 81, target = new[] { 42, 34, 28, 24, 22 }[difficulty];
            foreach (var index in order)
            {
                if (remaining <= target) break;
                var previous = Givens[index];
                Givens[index] = 0;
                if (CountSolutions(Givens, 2) == 1) remaining--;
                else Givens[index] = previous;
            }
            Cells = (int[])Givens.Clone();
            Notes = new int[81];
        }

        private static int[] ShuffledGroups(Random random)
        {
            int[] groups = { 0, 1, 2 }, result = new int[9];
            Shuffle(groups, random);
            for (var i = 0; i < 3; i++)
            {
                int[] within = { 0, 1, 2 };
                Shuffle(within, random);
                for (var j = 0; j < 3; j++) result[3 * i + j] = 3 * groups[i] + within[j];
            }
            return result;
        }

        private static void Shuffle(int[] values, Random random)
        {
            for (var i = values.Length - 1; i > 0; i--)
            {
                var j = random.Next(i + 1);
                var value = values[i]; values[i] = values[j]; values[j] = value;
            }
        }

        public static int CountSolutions(int[] puzzle, int limit)
        {
            if (puzzle == null || puzzle.Length != 81 || limit < 1) throw new ArgumentException("Invalid Sudoku puzzle or limit.");
            var copy = (int[])puzzle.Clone();
            for (var i = 0; i < 81; i++)
            {
                if (copy[i] < 0 || copy[i] > 9) return 0;
                if (copy[i] != 0 && HasConflict(copy, i)) return 0;
            }
            return SolveCount(copy, limit);
        }

        private static int SolveCount(int[] cells, int limit)
        {
            int best = -1, choices = 0, smallest = 10;
            for (var i = 0; i < 81; i++)
            {
                if (cells[i] != 0) continue;
                int mask = Candidates(cells, i), count = 0;
                for (var digit = 1; digit <= 9; digit++) if ((mask & (1 << digit)) != 0) count++;
                if (count == 0) return 0;
                if (count < smallest) { best = i; choices = mask; smallest = count; }
                if (count == 1) break;
            }
            if (best < 0) return 1;
            int total = 0;
            for (var digit = 1; digit <= 9; digit++)
            {
                if ((choices & (1 << digit)) == 0) continue;
                cells[best] = digit;
                total += SolveCount(cells, limit - total);
                if (total >= limit) break;
            }
            cells[best] = 0;
            return total;
        }

        private static int Candidates(int[] cells, int index)
        {
            var mask = 1022;
            var row = index / 9; var column = index % 9;
            for (var i = 0; i < 9; i++)
            {
                mask &= ~(1 << cells[row * 9 + i]);
                mask &= ~(1 << cells[i * 9 + column]);
                mask &= ~(1 << cells[(row / 3 * 3 + i / 3) * 9 + column / 3 * 3 + i % 3]);
            }
            return mask;
        }

        private static bool HasConflict(int[] cells, int index)
        {
            var value = cells[index];
            if (value == 0) return false;
            int row = index / 9, column = index % 9;
            for (var i = 0; i < 81; i++)
                if (i != index && cells[i] == value &&
                    (i / 9 == row || i % 9 == column || (i / 27 == row / 3 && i % 9 / 3 == column / 3))) return true;
            return false;
        }

        public bool IsConflict(int index)
        {
            return index >= 0 && index < 81 && HasConflict(Cells, index);
        }

        public bool IsSolved
        {
            get
            {
                for (var i = 0; i < 81; i++) if (Cells[i] == 0 || HasConflict(Cells, i)) return false;
                return true;
            }
        }

        public bool SetCell(int index, int digit, bool note)
        {
            if (index < 0 || index >= 81 || digit < 0 || digit > 9 || Givens[index] != 0 || IsSolved) return false;
            if (note && (digit == 0 || Cells[index] != 0)) return false;
            if (!note && Cells[index] == digit && Notes[index] == 0) return false;
            _undo.Push(new[] { (int[])Cells.Clone(), (int[])Notes.Clone() });
            if (note) Notes[index] ^= 1 << digit;
            else { Cells[index] = digit; Notes[index] = 0; }
            return true;
        }

        public bool Undo()
        {
            if (!CanUndo) return false;
            var state = _undo.Pop(); Cells = state[0]; Notes = state[1]; return true;
        }

        public void Restart()
        {
            Cells = (int[])Givens.Clone();
            Notes = new int[81];
            _undo.Clear();
        }

        private int[] _solution;
        private int[] _solutionFor;

        // The unique completion of the givens (generation and restore both
        // require uniqueness), solved once and cached per puzzle.
        public int[] Solution
        {
            get
            {
                if (_solution != null && _solutionFor == Givens) return _solution;
                var cells = (int[])Givens.Clone();
                if (!SolveFirst(cells)) throw new InvalidOperationException("Sudoku givens have no solution.");
                _solution = cells; _solutionFor = Givens; return _solution;
            }
        }

        private static bool SolveFirst(int[] cells)
        {
            int best = -1, choices = 0, smallest = 10;
            for (var i = 0; i < 81; i++)
            {
                if (cells[i] != 0) continue;
                int mask = Candidates(cells, i), count = 0;
                for (var digit = 1; digit <= 9; digit++) if ((mask & (1 << digit)) != 0) count++;
                if (count == 0) return false;
                if (count < smallest) { best = i; choices = mask; smallest = count; }
            }
            if (best < 0) return true;
            for (var digit = 1; digit <= 9; digit++)
            {
                if ((choices & (1 << digit)) == 0) continue;
                cells[best] = digit;
                if (SolveFirst(cells)) return true;
            }
            cells[best] = 0;
            return false;
        }

        public bool IsWrong(int index) { return index >= 0 && index < 81 && Cells[index] != 0 && Cells[index] != Solution[index]; }

        public static bool IsPeer(int a, int b)
        {
            return a != b && (a / 9 == b / 9 || a % 9 == b % 9 || (a / 27 == b / 27 && a % 9 / 3 == b % 9 / 3));
        }

        // Places a digit and removes that digit's pencil marks from every peer,
        // as one undo step.
        public bool PlaceDigit(int index, int digit)
        {
            if (!SetCell(index, digit, false)) return false;
            if (digit != 0)
                for (var i = 0; i < 81; i++) if (IsPeer(i, index)) Notes[i] &= ~(1 << digit);
            return true;
        }

        // Fills `preferred` when it is empty or wrong, otherwise the empty or
        // wrong cell with the fewest candidates. Returns the filled index or -1.
        public int RevealHint(int preferred)
        {
            if (IsSolved) return -1;
            var solution = Solution;
            int target = -1;
            if (preferred >= 0 && preferred < 81 && Givens[preferred] == 0 && Cells[preferred] != solution[preferred]) target = preferred;
            if (target < 0)
            {
                int fewest = 10;
                for (var i = 0; i < 81; i++)
                {
                    if (Givens[i] != 0 || Cells[i] == solution[i]) continue;
                    var probe = (int[])Cells.Clone(); probe[i] = 0;
                    int mask = Candidates(probe, i), count = 0;
                    for (var digit = 1; digit <= 9; digit++) if ((mask & (1 << digit)) != 0) count++;
                    if (Cells[i] != 0) count = 0; // fix mistakes first
                    if (count < fewest) { fewest = count; target = i; }
                }
            }
            if (target < 0) return -1;
            _undo.Push(new[] { (int[])Cells.Clone(), (int[])Notes.Clone() });
            Cells[target] = solution[target]; Notes[target] = 0;
            for (var i = 0; i < 81; i++) if (IsPeer(i, target)) Notes[i] &= ~(1 << solution[target]);
            return target;
        }

        public int CountRemaining(int digit)
        {
            int placed = 0;
            for (var i = 0; i < 81; i++) if (Cells[i] == digit && !IsConflict(i)) placed++;
            return Math.Max(0, 9 - placed);
        }

        public SudokuSave Save()
        {
            return new SudokuSave { seed = Seed, difficulty = Difficulty, givens = (int[])Givens.Clone(), cells = (int[])Cells.Clone(), notes = (int[])Notes.Clone() };
        }

        public void Restore(SudokuSave save)
        {
            if (save == null || save.version != 1 || save.difficulty < 0 || save.difficulty > 4 ||
                save.givens == null || save.givens.Length != 81 || save.cells == null || save.cells.Length != 81 ||
                save.notes == null || save.notes.Length != 81 || CountSolutions(save.givens, 2) != 1) throw new ArgumentException("Invalid Sudoku save.");
            for (var i = 0; i < 81; i++)
                if (save.cells[i] < 0 || save.cells[i] > 9 || (save.givens[i] != 0 && save.cells[i] != save.givens[i]) ||
                    (save.notes[i] & ~1022) != 0 || (save.cells[i] != 0 && save.notes[i] != 0)) throw new ArgumentException("Invalid Sudoku cell.");
            Seed = save.seed; Difficulty = save.difficulty;
            Givens = (int[])save.givens.Clone(); Cells = (int[])save.cells.Clone(); Notes = (int[])save.notes.Clone(); _undo.Clear();
        }
    }

    [Serializable]
    public sealed class MinesweeperSave
    {
        public int version = 1;
        public int seed;
        public int width;
        public int height;
        public int mineCount;
        public bool started;
        public bool lost;
        public bool[] mines;
        public bool[] revealed;
        public bool[] flags;
    }

    public sealed class MinesweeperBoard
    {
        public int Seed { get; private set; }
        public int Width { get; private set; }
        public int Height { get; private set; }
        public int MineCount { get; private set; }
        public bool Started { get; private set; }
        public bool Lost { get; private set; }
        public bool[] Mines { get; private set; }
        public bool[] Revealed { get; private set; }
        public bool[] Flags { get; private set; }
        public int FlagCount { get { int n = 0; foreach (var flag in Flags) if (flag) n++; return n; } }
        public bool Won
        {
            get { if (!Started || Lost) return false; for (var i = 0; i < Mines.Length; i++) if (!Mines[i] && !Revealed[i]) return false; return true; }
        }

        public MinesweeperBoard(int seed, int width, int height, int mineCount)
        {
            if (width < 3 || height < 3 || width > 30 || height > 30 || mineCount < 1 || mineCount > width * height - 9)
                throw new ArgumentException("Invalid Minesweeper dimensions or mine count.");
            Seed = seed; Width = width; Height = height; MineCount = mineCount;
            Mines = new bool[width * height]; Revealed = new bool[Mines.Length]; Flags = new bool[Mines.Length];
        }

        private bool Adjacent(int a, int b)
        {
            return Math.Abs(a / Width - b / Width) <= 1 && Math.Abs(a % Width - b % Width) <= 1;
        }

        private void Generate(int first)
        {
            var candidates = new List<int>();
            for (var i = 0; i < Mines.Length; i++) if (!Adjacent(i, first)) candidates.Add(i);
            var random = new Random(Seed);
            for (var attempt = 0; attempt < 256; attempt++)
            {
                Array.Clear(Mines, 0, Mines.Length);
                for (var i = 0; i < MineCount; i++)
                {
                    int selected = random.Next(i, candidates.Count);
                    int swap = candidates[i]; candidates[i] = candidates[selected]; candidates[selected] = swap;
                    Mines[candidates[i]] = true;
                }
                if (IsLogicSolvable(first)) { Started = true; return; }
            }
            // Deterministic clustered alternatives remain subject to exactly the same proof.
            // Never silently accept a random layout after the bounded search expires.
            for (var corner = 0; corner < 8; corner++)
            {
                Array.Clear(Mines, 0, Mines.Length);
                int placed = 0;
                for (var step = 0; step < Mines.Length && placed < MineCount; step++)
                {
                    int x = corner < 4 ? step % Width : step / Height;
                    int y = corner < 4 ? step / Width : step % Height;
                    if ((corner & 1) != 0) x = Width - 1 - x;
                    if ((corner & 2) != 0) y = Height - 1 - y;
                    int index = y * Width + x;
                    if (!Adjacent(index, first)) { Mines[index] = true; placed++; }
                }
                if (placed == MineCount && IsLogicSolvable(first)) { Started = true; return; }
            }
            Array.Clear(Mines, 0, Mines.Length);
            throw new InvalidOperationException("No proven logical layout found for this configuration. Start a new board.");
        }

        private sealed class MineConstraint
        {
            public List<int> Cells = new List<int>();
            public int Remaining;
        }

        // A bounded proof using only revealed clues: flood, direct deductions, subset subtraction.
        // It is not the original generator, nor a claim about every possible logical technique.
        public bool IsLogicSolvable(int first)
        {
            if (first < 0 || first >= Mines.Length || Mines[first]) return false;
            var known = new int[Mines.Length]; // 0 unknown, 1 safe/revealed, 2 logically flagged.
            var pending = new Queue<int>(); pending.Enqueue(first);
            for (var pass = 0; pass <= Mines.Length; pass++)
            {
                bool changed = false;
                while (pending.Count > 0)
                {
                    int index = pending.Dequeue();
                    if (known[index] != 0) continue;
                    if (Mines[index]) return false;
                    known[index] = 1; changed = true;
                    if (AdjacentMines(index) == 0)
                        foreach (var neighbor in Neighbors(index)) if (known[neighbor] == 0) pending.Enqueue(neighbor);
                }
                bool solved = true;
                for (var i = 0; i < Mines.Length; i++) if (!Mines[i] && known[i] != 1) { solved = false; break; }
                if (solved) return true;
                var constraints = new List<MineConstraint>();
                for (var i = 0; i < Mines.Length; i++)
                {
                    if (known[i] != 1) continue;
                    var rule = new MineConstraint { Remaining = AdjacentMines(i) };
                    foreach (var neighbor in Neighbors(i))
                    {
                        if (known[neighbor] == 0) rule.Cells.Add(neighbor);
                        else if (known[neighbor] == 2) rule.Remaining--;
                    }
                    if (rule.Cells.Count > 0) constraints.Add(rule);
                }
                foreach (var rule in constraints)
                {
                    if (rule.Remaining == 0) foreach (var index in rule.Cells) pending.Enqueue(index);
                    else if (rule.Remaining == rule.Cells.Count)
                        foreach (var index in rule.Cells) if (known[index] == 0) { known[index] = 2; changed = true; }
                }
                if (pending.Count > 0 || changed) continue; // Rebuild clues before subset deductions.
                for (var a = 0; a < constraints.Count; a++)
                    for (var b = 0; b < constraints.Count; b++)
                    {
                        var small = constraints[a]; var large = constraints[b];
                        if (small.Cells.Count >= large.Cells.Count) continue;
                        bool subset = true;
                        foreach (var index in small.Cells) if (!large.Cells.Contains(index)) { subset = false; break; }
                        if (!subset) continue;
                        int difference = large.Remaining - small.Remaining;
                        int count = large.Cells.Count - small.Cells.Count;
                        if (difference != 0 && difference != count) continue;
                        foreach (var index in large.Cells)
                        {
                            if (small.Cells.Contains(index)) continue;
                            if (difference == 0) pending.Enqueue(index);
                            else if (known[index] == 0) { known[index] = 2; changed = true; }
                        }
                    }
                if (!changed && pending.Count == 0) return false;
            }
            return false;
        }

        public int AdjacentMines(int index)
        {
            if (index < 0 || index >= Mines.Length) throw new ArgumentOutOfRangeException("index");
            int count = 0;
            foreach (var neighbor in Neighbors(index)) if (Mines[neighbor]) count++;
            return count;
        }

        private IEnumerable<int> Neighbors(int index)
        {
            int x = index % Width, y = index / Width;
            for (var dy = -1; dy <= 1; dy++)
                for (var dx = -1; dx <= 1; dx++)
                    if ((dx != 0 || dy != 0) && x + dx >= 0 && x + dx < Width && y + dy >= 0 && y + dy < Height)
                        yield return (y + dy) * Width + x + dx;
        }

        public bool ToggleFlag(int index)
        {
            if (index < 0 || index >= Mines.Length || Revealed[index] || Lost || Won) return false;
            Flags[index] = !Flags[index]; return true;
        }

        public bool Reveal(int index)
        {
            if (index < 0 || index >= Mines.Length || Revealed[index] || Flags[index] || Lost || Won) return false;
            if (!Started) Generate(index);
            if (Mines[index]) { Revealed[index] = true; Lost = true; return true; }
            var queue = new Queue<int>(); queue.Enqueue(index);
            while (queue.Count > 0)
            {
                var next = queue.Dequeue();
                if (Revealed[next] || Flags[next] || Mines[next]) continue;
                Revealed[next] = true;
                if (AdjacentMines(next) == 0) foreach (var neighbor in Neighbors(next)) if (!Revealed[neighbor]) queue.Enqueue(neighbor);
            }
            return true;
        }

        public bool Chord(int index)
        {
            if (index < 0 || index >= Mines.Length || !Revealed[index] || Lost || Won) return false;
            var neighbors = new List<int>(Neighbors(index));
            int flags = 0; foreach (var next in neighbors) if (Flags[next]) flags++;
            if (flags != AdjacentMines(index)) return false;
            bool changed = false;
            foreach (var next in neighbors) { if (Lost || Won) break; if (Reveal(next)) changed = true; }
            return changed;
        }

        // A hidden, unflagged safe square, preferring ones that border the
        // opened area. Before the first reveal the center is suggested.
        public int FindSafeHint()
        {
            if (Lost || Won) return -1;
            if (!Started) return (Height / 2) * Width + Width / 2;
            int fallback = -1;
            for (var i = 0; i < Mines.Length; i++)
            {
                if (Revealed[i] || Flags[i] || Mines[i]) continue;
                foreach (var neighbor in Neighbors(i)) if (Revealed[neighbor]) return i;
                if (fallback < 0) fallback = i;
            }
            return fallback;
        }

        // The next move a player can prove from the numbers currently shown
        // (the APK tutorial: hints "show you the logical next move based on
        // what you can see"). Player flags are ignored because they may be
        // wrong. Returns an unrevealed square that is provably safe (mine =
        // false, preferring unflagged ones), otherwise an unflagged square that
        // is provably a mine (mine = true), otherwise -1. Before the first dig
        // there is nothing to deduce. Same bounded techniques as IsLogicSolvable.
        public int FindLogicalHint(out bool mine)
        {
            mine = false;
            if (!Started || Lost || Won) return -1;
            var known = new int[Mines.Length]; // 0 unknown, 1 safe, 2 mine
            for (var i = 0; i < Mines.Length; i++) if (Revealed[i]) known[i] = 1;
            int flaggedSafe = -1;
            for (var pass = 0; pass <= Mines.Length; pass++)
            {
                var constraints = new List<MineConstraint>();
                for (var i = 0; i < Mines.Length; i++)
                {
                    if (!Revealed[i] || Mines[i]) continue;
                    var rule = new MineConstraint { Remaining = AdjacentMines(i) };
                    foreach (var neighbor in Neighbors(i))
                    {
                        if (known[neighbor] == 0) rule.Cells.Add(neighbor);
                        else if (known[neighbor] == 2) rule.Remaining--;
                    }
                    if (rule.Cells.Count > 0) constraints.Add(rule);
                }
                var safe = new List<int>(); var mines = new List<int>();
                foreach (var rule in constraints)
                {
                    if (rule.Remaining == 0) safe.AddRange(rule.Cells);
                    else if (rule.Remaining == rule.Cells.Count) mines.AddRange(rule.Cells);
                }
                if (safe.Count == 0 && mines.Count == 0)
                    for (var a = 0; a < constraints.Count; a++)
                        for (var b = 0; b < constraints.Count; b++)
                        {
                            var small = constraints[a]; var large = constraints[b];
                            if (small.Cells.Count >= large.Cells.Count) continue;
                            bool subset = true;
                            foreach (var index in small.Cells) if (!large.Cells.Contains(index)) { subset = false; break; }
                            if (!subset) continue;
                            int difference = large.Remaining - small.Remaining, count = large.Cells.Count - small.Cells.Count;
                            if (difference != 0 && difference != count) continue;
                            foreach (var index in large.Cells)
                                if (!small.Cells.Contains(index)) { if (difference == 0) safe.Add(index); else mines.Add(index); }
                        }
                foreach (var index in safe)
                {
                    if (!Flags[index]) { mine = false; return index; }
                    if (flaggedSafe < 0) flaggedSafe = index;
                }
                if (safe.Count == 0 && mines.Count == 0) break;
                foreach (var index in safe) known[index] = 1;
                foreach (var index in mines) known[index] = 2;
            }
            for (var i = 0; i < Mines.Length; i++)
                if (known[i] == 2 && !Flags[i]) { mine = true; return i; }
            mine = false;
            return flaggedSafe;
        }

        // Flags that sit on a safe square (shown when a game ends).
        public bool IsWrongFlag(int index) { return index >= 0 && index < Mines.Length && Flags[index] && !Mines[index]; }

        public MinesweeperSave Save()
        {
            return new MinesweeperSave { seed = Seed, width = Width, height = Height, mineCount = MineCount, started = Started, lost = Lost,
                mines = (bool[])Mines.Clone(), revealed = (bool[])Revealed.Clone(), flags = (bool[])Flags.Clone() };
        }

        public void Restore(MinesweeperSave save)
        {
            if (save == null || save.version != 1 || save.width != Width || save.height != Height || save.mineCount != MineCount ||
                save.mines == null || save.mines.Length != Mines.Length || save.revealed == null || save.revealed.Length != Mines.Length ||
                save.flags == null || save.flags.Length != Mines.Length) throw new ArgumentException("Invalid Minesweeper save.");
            int count = 0; bool exploded = false;
            for (var i = 0; i < Mines.Length; i++)
            {
                if (save.mines[i]) count++;
                if (save.revealed[i] && save.flags[i]) throw new ArgumentException("Revealed cell cannot be flagged.");
                if (save.revealed[i] && save.mines[i]) exploded = true;
                if (!save.started && save.revealed[i]) throw new ArgumentException("Unstarted board has revealed cells.");
            }
            if (count != (save.started ? MineCount : 0) || exploded != save.lost || (!save.started && save.lost)) throw new ArgumentException("Inconsistent mine state.");
            Seed = save.seed; Started = save.started; Lost = save.lost;
            Mines = (bool[])save.mines.Clone(); Revealed = (bool[])save.revealed.Clone(); Flags = (bool[])save.flags.Clone();
        }
    }

    [Serializable]
    public sealed class NumberSlideSave
    {
        public int version = 1;
        public int[] cells;
        public int score;
        public int rngState;
        public int[] undoCells;
        public int undoScore;
        public int undoRngState;
    }

    public enum SlideDirection { Left, Right, Up, Down }

    public sealed class NumberSlideBoard
    {
        private uint _rng;
        private int[] _undo;
        private int _undoScore;
        private uint _undoRng;
        public int[] Cells { get; private set; }
        public int Score { get; private set; }
        public int Goal { get; private set; }
        public bool CanUndo { get { return _undo != null; } }
        // Presentation hints for the last successful move (not saved).
        private int _lastSpawn = -1;
        private bool[] _lastMerged = new bool[16];
        public int LastSpawn { get { return _lastSpawn; } private set { _lastSpawn = value; } }
        public bool[] LastMerged { get { return _lastMerged; } private set { _lastMerged = value; } }
        public bool Won { get { foreach (var value in Cells) if (value >= Goal) return true; return false; } }
        public bool HasMoves
        {
            get
            {
                for (var i = 0; i < 16; i++)
                    if (Cells[i] == 0 || (Cells[i] < 1073741824 && ((i % 4 < 3 && Cells[i] == Cells[i + 1]) || (i / 4 < 3 && Cells[i] == Cells[i + 4])))) return true;
                return false;
            }
        }

        public NumberSlideBoard(int seed) : this(seed, 2048) { }

        public NumberSlideBoard(int seed, int goal)
        {
            if (goal < 16 || goal > 1073741824 || (goal & (goal - 1)) != 0) throw new ArgumentOutOfRangeException("goal");
            Goal = goal;
            _rng = unchecked((uint)seed); Cells = new int[16]; Spawn(); Spawn();
        }

        private uint Next()
        {
            _rng = unchecked(_rng * 1664525u + 1013904223u); return _rng;
        }

        private void Spawn()
        {
            var empty = new List<int>();
            for (var i = 0; i < 16; i++) if (Cells[i] == 0) empty.Add(i);
            if (empty.Count == 0) return;
            int index = empty[(int)((Next() >> 8) % (uint)empty.Count)];
            Cells[index] = (Next() >> 8) % 10 == 0 ? 4 : 2;
            LastSpawn = index;
        }

        private static int Index(SlideDirection direction, int line, int position)
        {
            switch (direction)
            {
                case SlideDirection.Left: return line * 4 + position;
                case SlideDirection.Right: return line * 4 + 3 - position;
                case SlideDirection.Up: return position * 4 + line;
                default: return (3 - position) * 4 + line;
            }
        }

        public bool Move(SlideDirection direction)
        {
            if ((int)direction < 0 || (int)direction > 3) throw new ArgumentOutOfRangeException("direction");
            var next = new int[16]; long gain = 0; var merged = new bool[16];
            for (var line = 0; line < 4; line++)
            {
                var compressed = new List<int>();
                for (var position = 0; position < 4; position++) { var value = Cells[Index(direction, line, position)]; if (value != 0) compressed.Add(value); }
                int write = 0;
                for (var position = 0; position < compressed.Count; position++)
                {
                    int value = compressed[position];
                    if (position + 1 < compressed.Count && compressed[position + 1] == value && value < 1073741824)
                    { value *= 2; gain += value; position++; merged[Index(direction, line, write)] = true; }
                    next[Index(direction, line, write++)] = value;
                }
            }
            bool changed = false; for (var i = 0; i < 16; i++) if (next[i] != Cells[i]) changed = true;
            if (!changed) return false;
            _undo = (int[])Cells.Clone(); _undoScore = Score; _undoRng = _rng;
            Cells = next; Score = (int)Math.Min(int.MaxValue, (long)Score + gain); LastMerged = merged; Spawn(); return true;
        }

        public bool Undo()
        {
            if (_undo == null) return false;
            Cells = _undo; Score = _undoScore; _rng = _undoRng; _undo = null; LastSpawn = -1; LastMerged = new bool[16]; return true;
        }

        private static bool ValidCells(int[] cells)
        {
            if (cells == null || cells.Length != 16) return false;
            foreach (var value in cells) if (value < 0 || value == 1 || (value & (value - 1)) != 0) return false;
            return true;
        }

        public NumberSlideSave Save()
        {
            return new NumberSlideSave { cells = (int[])Cells.Clone(), score = Score, rngState = unchecked((int)_rng),
                undoCells = _undo == null ? null : (int[])_undo.Clone(), undoScore = _undoScore, undoRngState = unchecked((int)_undoRng) };
        }

        public void Restore(NumberSlideSave save)
        {
            if (save == null || save.version != 1 || !ValidCells(save.cells) || save.score < 0 ||
                (save.undoCells != null && (!ValidCells(save.undoCells) || save.undoScore < 0))) throw new ArgumentException("Invalid Number Slide save.");
            Cells = (int[])save.cells.Clone(); Score = save.score; _rng = unchecked((uint)save.rngState);
            _undo = save.undoCells == null ? null : (int[])save.undoCells.Clone(); _undoScore = save.undoScore; _undoRng = unchecked((uint)save.undoRngState);
        }
    }
}
