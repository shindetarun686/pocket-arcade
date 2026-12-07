using System;
using System.Collections.Generic;
using System.Linq;

namespace PocketArcade
{
    public sealed class NumberSumsPuzzle
    {
        public const int Size = 5;
        public readonly int[,] Values = new int[Size, Size];
        public readonly bool[,] Solution = new bool[Size, Size];
        public readonly int[,] Marks = new int[Size, Size];
        public readonly int[] RowTargets = new int[Size];
        public readonly int[] ColumnTargets = new int[Size];
        public readonly int Seed;
        public readonly int Difficulty;
        public readonly int MaximumValue;
        public readonly bool AutoCompleteEnabled;
        private readonly Stack<int[]> _history = new Stack<int[]>();
        public bool CanUndo { get { return _history.Count > 0; } }

        public NumberSumsPuzzle(int seed) : this(seed, 2) { }

        public NumberSumsPuzzle(int seed, int difficulty)
        {
            if (difficulty < 0 || difficulty > 4) throw new ArgumentOutOfRangeException("difficulty");
            Difficulty = difficulty;
            MaximumValue = new[] { 4, 6, 9, 15, 20 }[difficulty];
            AutoCompleteEnabled = difficulty < 3;
            Seed = seed;
            var random = new System.Random(seed);
            for (var row = 0; row < Size; row++)
            for (var column = 0; column < Size; column++)
            {
                Values[row, column] = random.Next(1, MaximumValue + 1);
                Solution[row, column] = random.NextDouble() < 0.48;
            }

            for (var row = 0; row < Size; row++)
            {
                if (!Enumerable.Range(0, Size).Any(column => Solution[row, column]))
                    Solution[row, random.Next(Size)] = true;
            }

            for (var column = 0; column < Size; column++)
            {
                if (!Enumerable.Range(0, Size).Any(row => Solution[row, column]))
                    Solution[random.Next(Size), column] = true;
            }

            for (var row = 0; row < Size; row++)
            for (var column = 0; column < Size; column++)
            {
                if (!Solution[row, column]) continue;
                RowTargets[row] += Values[row, column];
                ColumnTargets[column] += Values[row, column];
            }
        }

        public void Cycle(int row, int column)
        {
            _history.Push(ExportMarks());
            Marks[row, column] = (Marks[row, column] + 1) % 3;
        }

        public bool Undo()
        {
            if (!CanUndo) return false;
            RestoreMarks(_history.Pop());
            return true;
        }

        public bool IsSolved()
        {
            for (var index = 0; index < Size; index++)
                if (RowSum(index) != RowTargets[index] || ColumnSum(index) != ColumnTargets[index]) return false;
            return true;
        }

        public bool RevealHint()
        {
            for (var row = 0; row < Size; row++)
            for (var column = 0; column < Size; column++)
            {
                var expected = Solution[row, column] ? 1 : 2;
                if (Marks[row, column] == expected) continue;
                _history.Push(ExportMarks());
                Marks[row, column] = expected;
                return true;
            }
            return false;
        }

        public enum ChoiceResult { Ignored, Correct, Wrong }

        // Guided play: KEEP (true) or ERASE (false) one number. A choice that
        // contradicts the intended solution is rejected without changing marks.
        // A correct choice is applied together with any line auto-completion in
        // a single undo step.
        public ChoiceResult Choose(int row, int column, bool keep)
        {
            if (row < 0 || row >= Size || column < 0 || column >= Size || IsSolved()) return ChoiceResult.Ignored;
            var expected = Solution[row, column] ? 1 : 2;
            if (Marks[row, column] == expected) return ChoiceResult.Ignored;
            if ((keep ? 1 : 2) != expected) return ChoiceResult.Wrong;
            _history.Push(ExportMarks());
            Marks[row, column] = expected;
            if (AutoCompleteEnabled) AutoCompleteLines();
            return ChoiceResult.Correct;
        }

        public bool IsRowComplete(int row) { return Enumerable.Range(0, Size).All(c => Marks[row, c] == (Solution[row, c] ? 1 : 2)); }
        public bool IsColumnComplete(int column) { return Enumerable.Range(0, Size).All(r => Marks[r, column] == (Solution[r, column] ? 1 : 2)); }

        // A line whose kept numbers already reach the target has only leftovers
        // left; a line whose leftovers are all erased has only answers left.
        private void AutoCompleteLines()
        {
            for (var pass = 0; pass < Size * 2; pass++)
            {
                var changed = false;
                for (var line = 0; line < Size; line++)
                {
                    for (var axis = 0; axis < 2; axis++)
                    {
                        var keptAll = true; var erasedAll = true;
                        for (var i = 0; i < Size; i++)
                        {
                            int r = axis == 0 ? line : i, c = axis == 0 ? i : line;
                            if (Solution[r, c] && Marks[r, c] != 1) keptAll = false;
                            if (!Solution[r, c] && Marks[r, c] != 2) erasedAll = false;
                        }
                        if (keptAll == erasedAll) continue;
                        for (var i = 0; i < Size; i++)
                        {
                            int r = axis == 0 ? line : i, c = axis == 0 ? i : line;
                            var expected = Solution[r, c] ? 1 : 2;
                            if (Marks[r, c] != expected) { Marks[r, c] = expected; changed = true; }
                        }
                    }
                }
                if (!changed) break;
            }
        }

        public int RowSum(int row) { return Enumerable.Range(0, Size).Where(c => Marks[row, c] == 1).Sum(c => Values[row, c]); }
        public int ColumnSum(int column) { return Enumerable.Range(0, Size).Where(r => Marks[r, column] == 1).Sum(r => Values[r, column]); }

        public int[] ExportMarks()
        {
            var values = new int[Size * Size];
            for (var row = 0; row < Size; row++)
            for (var column = 0; column < Size; column++) values[row * Size + column] = Marks[row, column];
            return values;
        }

        public void RestoreMarks(int[] values)
        {
            if (values == null || values.Length != Size * Size) return;
            for (var row = 0; row < Size; row++)
            for (var column = 0; column < Size; column++) Marks[row, column] = Math.Max(0, Math.Min(2, values[row * Size + column]));
        }
    }

    public sealed class MatchingNumbersBoard
    {
        public const int Columns = 6;
        public readonly List<int> Cells = new List<int>();
        public int Score { get; private set; }
        private readonly Stack<Tuple<int[], int>> _history = new Stack<Tuple<int[], int>>();
        public bool CanUndo { get { return _history.Count > 0; } }
        public int InitialPairCount { get; private set; }

        public MatchingNumbersBoard(int seed) : this(seed, 18) { }

        public MatchingNumbersBoard(int seed, int initialPairCount)
        {
            if (initialPairCount < 1 || initialPairCount > 120) throw new ArgumentOutOfRangeException("initialPairCount");
            InitialPairCount = initialPairCount;
            var random = new System.Random(seed);
            for (var pair = 0; pair < initialPairCount; pair++)
            {
                var first = random.Next(1, 10);
                var second = random.NextDouble() < 0.5 ? first : 10 - first;
                Cells.Add(first);
                Cells.Add(second == 0 ? first : second);
            }
            Shuffle(random);
            _history.Clear();
        }

        public void Restore(int[] cells, int score)
        {
            if (cells == null || cells.Length == 0 || cells.Length > 240 || cells.Any(value => value < 0 || value > 9))
                throw new ArgumentException("Saved board is invalid.");
            Cells.Clear();
            Cells.AddRange(cells);
            Score = Math.Max(0, score);
            _history.Clear();
        }

        private void Remember() { _history.Push(Tuple.Create(Cells.ToArray(), Score)); }

        public bool Undo()
        {
            if (!CanUndo) return false;
            var state = _history.Pop();
            Cells.Clear();
            Cells.AddRange(state.Item1);
            Score = state.Item2;
            return true;
        }

        public bool CanMatch(int first, int second)
        {
            if (first == second || first < 0 || second < 0 || first >= Cells.Count || second >= Cells.Count) return false;
            if (Cells[first] == 0 || Cells[second] == 0) return false;
            if (!(Cells[first] == Cells[second] || Cells[first] + Cells[second] == 10)) return false;
            var firstRow = first / Columns;
            var secondRow = second / Columns;
            var firstColumn = first % Columns;
            var secondColumn = second % Columns;
            if (firstRow == secondRow)
            {
                for (var index = Math.Min(first, second) + 1; index < Math.Max(first, second); index++)
                    if (Cells[index] != 0) return false;
                return true;
            }
            if (firstColumn == secondColumn)
            {
                for (var row = Math.Min(firstRow, secondRow) + 1; row < Math.Max(firstRow, secondRow); row++)
                    if (Cells[row * Columns + firstColumn] != 0) return false;
                return true;
            }
            return false;
        }

        public bool TryMatch(int first, int second)
        {
            if (!CanMatch(first, second)) return false;
            Remember();
            Cells[first] = 0;
            Cells[second] = 0;
            Score += 20;
            return true;
        }

        public Tuple<int, int> FindHint()
        {
            for (var first = 0; first < Cells.Count; first++)
            for (var second = first + 1; second < Cells.Count; second++)
                if (CanMatch(first, second)) return Tuple.Create(first, second);
            return null;
        }

        // Removes rows that are completely cleared (keeping at least one row)
        // and awards 10 points each. Call right after a successful match so
        // the match's undo snapshot also restores the rows.
        public int RemoveClearedRows()
        {
            var removed = 0;
            for (var row = Cells.Count / Columns - 1; row >= 0; row--)
            {
                if (Cells.Count <= Columns) break;
                if (row * Columns + Columns > Cells.Count) continue;
                var empty = true;
                for (var c = 0; c < Columns; c++) if (Cells[row * Columns + c] != 0) { empty = false; break; }
                if (!empty) continue;
                Cells.RemoveRange(row * Columns, Columns); removed++;
            }
            if (removed > 0) Score = (int)Math.Min(int.MaxValue, (long)Score + removed * 10L);
            return removed;
        }

        public int Remaining { get { return Cells.Count(value => value != 0); } }

        public bool AddRemaining()
        {
            var remaining = Cells.Where(value => value != 0).ToArray();
            if (remaining.Length == 0 || remaining.Length + Cells.Count > 240) return false;
            Remember();
            Cells.AddRange(remaining);
            return true;
        }

        public void Shuffle(System.Random random)
        {
            Remember();
            var live = Cells.Where(value => value != 0).ToArray();
            for (var index = live.Length - 1; index > 0; index--)
            {
                var other = random.Next(index + 1);
                var temporary = live[index];
                live[index] = live[other];
                live[other] = temporary;
            }
            var cursor = 0;
            for (var index = 0; index < Cells.Count; index++)
                if (Cells[index] != 0) Cells[index] = live[cursor++];
        }

        public bool IsCleared { get { return Cells.All(value => value == 0); } }
    }
}
