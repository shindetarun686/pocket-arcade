using System;
using System.Collections.Generic;

namespace PocketArcade
{
    // Petdoku as shown in the user's recording Screen_Recording_20261124_151829
    // (UIReview/specs-20261124/154_QUEENS.md): an N x N board split into N
    // coloured regions; exactly one cat per row, column and region, and cats
    // may not touch (not even diagonally). The screen uses ToggleCross (single
    // tap: empty <-> X) and PlaceCat (double-tap, as the APK strings say);
    // the older Tap cycle (empty -> X -> cat -> empty) is kept for callers
    // and tests. Drags mark X on empty cells, and a cat is checked against the
    // stored unique solution: a wrong cat costs one of three hearts and the
    // square keeps its X. The hint flags the first wrongly marked X (row-major,
    // as recorded) or otherwise shows one cat. Rules are reimplemented and the
    // generator is independent. C# 5 only (compiled by Windows PowerShell).
    [Serializable]
    public sealed class PetdokuRefSave
    {
        public int version = 2;
        public int size;
        public int tier;
        public int level;
        public int seed;
        public int[] regions;
        public int[] solution;
        public int[] givens;
        public int[] marks;
        public int lives = 3;
        public int hints = 1;
    }

    public sealed class PetdokuRefBoard
    {
        public const int Empty = 0, Cross = 1, Cat = 2;
        public const int TapNone = 0, TapCrossed = 1, TapCatPlaced = 2, TapWrongCat = 3, TapCleared = 4, TapUncrossed = 5;
        public const int HintNone = 0, HintWrongCross = 1, HintPlaceCat = 2;
        public const int MaxLives = 3, FreeHints = 1;
        // Medium (6 x 6) was observed; the other sizes are independently chosen.
        private static readonly int[] TierSizes = { 5, 6, 7, 8, 9 };
        private static readonly int[] TierGivens = { 2, 1, 1, 1, 0 };
        // Medium level 1 as recorded. Region ids follow the palette order
        // (green, purple, magenta, blue, plum, red); the given cat is r2c3.
        private static readonly int[] RecordedRegions = {
            0, 1, 1, 0, 0, 2,
            0, 0, 1, 0, 0, 2,
            0, 0, 0, 0, 0, 0,
            3, 0, 0, 0, 0, 0,
            3, 0, 0, 0, 4, 4,
            5, 5, 0, 0, 0, 0
        };
        private static readonly int[] RecordedSolution = { 2, 5, 3, 0, 4, 1 };
        private const int RecordedGivenRow = 2;

        public readonly int Size, Tier, Level, Seed;
        private readonly int[] _regions;
        private readonly int[] _solution;
        private readonly bool[] _givens;
        private int[] _marks;
        private readonly Stack<int[]> _history = new Stack<int[]>();
        private int _stroke = -1;
        private int _lives = MaxLives, _hints = FreeHints;

        private PetdokuRefBoard(int size, int tier, int level, int seed, int[] regions, int[] solution, bool[] givens)
        {
            Size = size; Tier = tier; Level = level; Seed = seed;
            _regions = regions; _solution = solution; _givens = givens;
            _marks = new int[size * size];
            for (int i = 0; i < _marks.Length; i++) if (_givens[i]) _marks[i] = Cat;
        }

        public static int SizeForTier(int tier) { return TierSizes[Math.Max(0, Math.Min(TierSizes.Length - 1, tier))]; }

        public static PetdokuRefBoard Create(int tier, int level, int seed)
        {
            tier = Math.Max(0, Math.Min(TierSizes.Length - 1, tier));
            level = Math.Max(1, level);
            int n = TierSizes[tier];
            if (tier == 1 && level == 1)
            {
                var given = new bool[n * n]; given[RecordedGivenRow * n + RecordedSolution[RecordedGivenRow]] = true;
                return new PetdokuRefBoard(n, tier, level, seed, (int[])RecordedRegions.Clone(), (int[])RecordedSolution.Clone(), given);
            }
            var random = new Random(seed);
            int[] solution = null, regions = null, givenRows = null;
            bool unique = false;
            for (int attempt = 0; attempt < 12 && !unique; attempt++)
            {
                solution = RandomSolution(n, random);
                regions = GrowRegions(n, solution, random);
                givenRows = PickRows(n, TierGivens[tier], random);
                unique = Refine(n, regions, solution, GivenColumns(n, solution, givenRows), random);
                regions = Canonical(regions, n);
            }
            var rows = new List<int>(givenRows);
            if (!unique)
            {
                // Rare fallback: reveal more cats of the stored solution until
                // the remaining puzzle has exactly one answer.
                var order = PickRows(n, n, random);
                foreach (int row in order)
                {
                    if (rows.Contains(row)) continue;
                    rows.Add(row);
                    if (CountSolutions(n, regions, GivenColumns(n, solution, rows.ToArray()), 2) == 1) break;
                }
            }
            var givens = new bool[n * n];
            foreach (int row in rows) givens[row * n + solution[row]] = true;
            return new PetdokuRefBoard(n, tier, level, seed, regions, solution, givens);
        }

        private static int[] PickRows(int n, int count, Random random)
        {
            var rows = new int[n];
            for (int i = 0; i < n; i++) rows[i] = i;
            for (int i = n - 1; i > 0; i--) { int j = random.Next(i + 1); int t = rows[i]; rows[i] = rows[j]; rows[j] = t; }
            var picked = new int[Math.Min(n, count)];
            Array.Copy(rows, picked, picked.Length);
            return picked;
        }

        private static int[] GivenColumns(int n, int[] solution, int[] rows)
        {
            var columns = new int[n];
            for (int i = 0; i < n; i++) columns[i] = -1;
            foreach (int row in rows) columns[row] = solution[row];
            return columns;
        }

        private static int[] RandomSolution(int n, Random random)
        {
            var columns = new int[n];
            if (!PlaceRow(0, n, columns, 0, random)) throw new InvalidOperationException("No non-touching placement.");
            return columns;
        }

        private static bool PlaceRow(int row, int n, int[] columns, int used, Random random)
        {
            if (row == n) return true;
            var order = new int[n];
            for (int i = 0; i < n; i++) order[i] = i;
            for (int i = n - 1; i > 0; i--) { int j = random.Next(i + 1); int t = order[i]; order[i] = order[j]; order[j] = t; }
            foreach (int c in order)
            {
                if ((used & (1 << c)) != 0 || (row > 0 && Math.Abs(columns[row - 1] - c) <= 1)) continue;
                columns[row] = c;
                if (PlaceRow(row + 1, n, columns, used | (1 << c), random)) return true;
            }
            return false;
        }

        // Every region starts at its solution cell and grows into empty
        // orthogonal neighbours; per-region weights vary the region sizes.
        private static int[] GrowRegions(int n, int[] solution, Random random)
        {
            var regions = new int[n * n];
            for (int i = 0; i < regions.Length; i++) regions[i] = -1;
            for (int r = 0; r < n; r++) regions[r * n + solution[r]] = r;
            var weights = new double[n];
            for (int r = 0; r < n; r++) weights[r] = .25 + random.NextDouble() * 1.75;
            int remaining = n * n - n;
            var cells = new List<int>(); var owners = new List<int>(); var shares = new List<double>();
            while (remaining > 0)
            {
                cells.Clear(); owners.Clear(); shares.Clear();
                double total = 0;
                for (int i = 0; i < regions.Length; i++)
                {
                    if (regions[i] >= 0) continue;
                    int row = i / n, col = i % n;
                    int[] around = { col > 0 ? i - 1 : -1, col < n - 1 ? i + 1 : -1, row > 0 ? i - n : -1, row < n - 1 ? i + n : -1 };
                    foreach (int j in around)
                    {
                        if (j < 0 || regions[j] < 0) continue;
                        cells.Add(i); owners.Add(regions[j]); shares.Add(weights[regions[j]]); total += weights[regions[j]];
                    }
                }
                double pick = random.NextDouble() * total;
                int chosen = cells.Count - 1;
                for (int k = 0; k < cells.Count; k++) { pick -= shares[k]; if (pick <= 0) { chosen = k; break; } }
                regions[cells[chosen]] = owners[chosen];
                remaining--;
            }
            return regions;
        }

        // Breaks other answers one by one: a non-solution cat of an
        // alternative answer moves into the neighbouring region of another of
        // its cats (keeping every region connected), so that answer repeats a
        // region. The stored solution is never affected.
        private static bool Refine(int n, int[] regions, int[] solution, int[] givenColumns, Random random)
        {
            var moves = new List<int>(); var targets = new List<int>(); var breaking = new List<bool>();
            for (int step = 0; step < 400; step++)
            {
                var other = new int[n];
                if (!FindOther(0, n, regions, givenColumns, solution, other, 0, 0, -2)) return true;
                var altRegions = new List<int>();
                for (int r = 0; r < n; r++) altRegions.Add(regions[r * n + other[r]]);
                moves.Clear(); targets.Clear(); breaking.Clear();
                for (int r = 0; r < n; r++)
                {
                    if (other[r] == solution[r]) continue;
                    int cell = r * n + other[r], row = r, col = other[r];
                    int[] around = { col > 0 ? cell - 1 : -1, col < n - 1 ? cell + 1 : -1, row > 0 ? cell - n : -1, row < n - 1 ? cell + n : -1 };
                    if (!StaysConnected(n, regions, cell)) continue;
                    foreach (int j in around)
                    {
                        if (j < 0 || regions[j] == regions[cell]) continue;
                        moves.Add(cell); targets.Add(regions[j]); breaking.Add(altRegions.Contains(regions[j]));
                    }
                }
                if (moves.Count == 0) return false;
                var useful = new List<int>();
                for (int k = 0; k < moves.Count; k++) if (breaking[k]) useful.Add(k);
                int pick = useful.Count > 0 ? useful[random.Next(useful.Count)] : random.Next(moves.Count);
                regions[moves[pick]] = targets[pick];
            }
            return false;
        }

        private static bool FindOther(int row, int n, int[] regions, int[] givenColumns, int[] solution, int[] other, int columns, int used, int previous)
        {
            if (row == n)
            {
                for (int r = 0; r < n; r++) if (other[r] != solution[r]) return true;
                return false;
            }
            for (int c = 0; c < n; c++)
            {
                if (givenColumns[row] >= 0 && givenColumns[row] != c) continue;
                int region = regions[row * n + c];
                if ((columns & (1 << c)) != 0 || (used & (1 << region)) != 0 || Math.Abs(previous - c) <= 1) continue;
                other[row] = c;
                if (FindOther(row + 1, n, regions, givenColumns, solution, other, columns | (1 << c), used | (1 << region), c)) return true;
            }
            return false;
        }

        // True when the region of `cell` stays connected without that cell.
        private static bool StaysConnected(int n, int[] regions, int cell)
        {
            int region = regions[cell], total = 0, start = -1;
            for (int i = 0; i < regions.Length; i++) if (i != cell && regions[i] == region) { total++; if (start < 0) start = i; }
            if (total == 0) return false;
            var seen = new bool[regions.Length]; var stack = new Stack<int>();
            stack.Push(start); seen[start] = true; int reached = 0;
            while (stack.Count > 0)
            {
                int c = stack.Pop(); reached++;
                int row = c / n, col = c % n;
                int[] around = { col > 0 ? c - 1 : -1, col < n - 1 ? c + 1 : -1, row > 0 ? c - n : -1, row < n - 1 ? c + n : -1 };
                foreach (int j in around)
                    if (j >= 0 && j != cell && !seen[j] && regions[j] == region) { seen[j] = true; stack.Push(j); }
            }
            return reached == total;
        }

        // Renumbers regions by size (largest first), ties by first cell, so the
        // largest region takes the first palette colour as in the recording.
        private static int[] Canonical(int[] regions, int n)
        {
            var sizes = new int[n]; var first = new int[n];
            for (int r = 0; r < n; r++) first[r] = int.MaxValue;
            for (int i = 0; i < regions.Length; i++) { sizes[regions[i]]++; if (i < first[regions[i]]) first[regions[i]] = i; }
            var order = new List<int>();
            for (int r = 0; r < n; r++) order.Add(r);
            order.Sort(delegate(int a, int b) { return sizes[a] != sizes[b] ? sizes[b].CompareTo(sizes[a]) : first[a].CompareTo(first[b]); });
            var map = new int[n];
            for (int k = 0; k < n; k++) map[order[k]] = k;
            var result = new int[regions.Length];
            for (int i = 0; i < regions.Length; i++) result[i] = map[regions[i]];
            return result;
        }

        private static int CountSolutions(int n, int[] regions, int[] givenColumns, int limit)
        {
            return Count(0, n, regions, givenColumns, 0, 0, -2, limit);
        }

        private static int Count(int row, int n, int[] regions, int[] givenColumns, int columns, int used, int previous, int limit)
        {
            if (row == n) return 1;
            int total = 0;
            for (int c = 0; c < n; c++)
            {
                if (givenColumns[row] >= 0 && givenColumns[row] != c) continue;
                int region = regions[row * n + c];
                if ((columns & (1 << c)) != 0 || (used & (1 << region)) != 0 || Math.Abs(previous - c) <= 1) continue;
                total += Count(row + 1, n, regions, givenColumns, columns | (1 << c), used | (1 << region), c, limit - total);
                if (total >= limit) return total;
            }
            return total;
        }

        public int CountSolutions(int limit)
        {
            if (limit < 1 || limit > 100) throw new ArgumentException("Invalid solution limit.");
            var columns = new int[Size];
            for (int r = 0; r < Size; r++) columns[r] = _givens[r * Size + _solution[r]] ? _solution[r] : -1;
            return CountSolutions(Size, _regions, columns, limit);
        }

        public int Cells { get { return Size * Size; } }
        public int Lives { get { return _lives; } }
        public int Hints { get { return _hints; } }
        public bool CanUndo { get { return _history.Count > 0; } }
        public bool IsFailed { get { return _lives <= 0; } }
        public int Region(int cell) { return _regions[cell]; }
        public int Mark(int cell) { return cell >= 0 && cell < _marks.Length ? _marks[cell] : Empty; }
        public bool IsGiven(int cell) { return cell >= 0 && cell < _givens.Length && _givens[cell]; }
        public int SolutionColumn(int row) { return _solution[row]; }
        public bool IsSolutionCell(int cell) { return cell >= 0 && cell < _marks.Length && _solution[cell / Size] == cell % Size; }
        public int GivenCount { get { int count = 0; foreach (bool g in _givens) if (g) count++; return count; } }
        public int CatsPlaced { get { int count = 0; foreach (int m in _marks) if (m == Cat) count++; return count; } }
        // Only correct cats can stay on the board, so N cats solve it.
        public bool IsSolved { get { return CatsPlaced == Size; } }

        private void Remember() { _history.Push((int[])_marks.Clone()); }

        // Empty -> X -> cat -> empty. A cat on a wrong square costs a heart
        // and the square keeps its X. Given cats never change.
        public int Tap(int cell)
        {
            if (cell < 0 || cell >= _marks.Length || IsSolved || IsFailed || _givens[cell]) return TapNone;
            _stroke = -1;
            int mark = _marks[cell];
            if (mark == Empty) { Remember(); _marks[cell] = Cross; return TapCrossed; }
            if (mark == Cross)
            {
                if (!IsSolutionCell(cell)) { _lives = Math.Max(0, _lives - 1); return TapWrongCat; }
                Remember(); _marks[cell] = Cat; return TapCatPlaced;
            }
            Remember(); _marks[cell] = Empty; return TapCleared;
        }

        // Single tap as in the original (APK QueensLocalization2: "Tap on the
        // squares, or slide across them, to cross out"; "Double-tap a square
        // to place a cat"): empty -> X, X -> empty, a placed cat -> empty.
        // A single tap never places a cat. Given cats never change.
        public int ToggleCross(int cell)
        {
            if (cell < 0 || cell >= _marks.Length || IsSolved || IsFailed || _givens[cell]) return TapNone;
            _stroke = -1;
            int mark = _marks[cell];
            Remember();
            if (mark == Empty) { _marks[cell] = Cross; return TapCrossed; }
            _marks[cell] = Empty;
            return mark == Cross ? TapUncrossed : TapCleared;
        }

        // Double-tap: places a cat. A cat on a wrong square costs a heart and
        // the square keeps (or gets) its X; nothing else changes.
        public int PlaceCat(int cell)
        {
            if (cell < 0 || cell >= _marks.Length || IsSolved || IsFailed || _givens[cell]) return TapNone;
            _stroke = -1;
            if (_marks[cell] == Cat) return TapNone;
            if (!IsSolutionCell(cell))
            {
                _lives = Math.Max(0, _lives - 1);
                if (_marks[cell] != Cross) { Remember(); _marks[cell] = Cross; }
                return TapWrongCat;
            }
            Remember(); _marks[cell] = Cat; return TapCatPlaced;
        }

        // "Save me" on the shared Level Failed offer: one heart back, board kept.
        public bool Revive()
        {
            if (_lives > 0 || IsSolved) return false;
            _lives = 1;
            return true;
        }

        // Drag marking: X on empty squares only; one undo step per stroke.
        public bool DragCross(int cell, int stroke)
        {
            if (cell < 0 || cell >= _marks.Length || IsSolved || IsFailed || _givens[cell] || _marks[cell] != Empty) return false;
            if (stroke != _stroke) { Remember(); _stroke = stroke; }
            _marks[cell] = Cross;
            return true;
        }

        public bool Undo()
        {
            if (!CanUndo || IsSolved || IsFailed) return false;
            _marks = _history.Pop(); _stroke = -1; return true;
        }

        // First wrongly placed X in reading order, otherwise one missing cat.
        public int FindHint(out int kind)
        {
            kind = HintNone;
            if (IsSolved || IsFailed) return -1;
            for (int i = 0; i < _marks.Length; i++)
                if (_marks[i] == Cross && IsSolutionCell(i)) { kind = HintWrongCross; return i; }
            for (int row = 0; row < Size; row++)
            {
                int cell = row * Size + _solution[row];
                if (_marks[cell] != Cat) { kind = HintPlaceCat; return cell; }
            }
            return -1;
        }

        public int ApplyHint(out int kind)
        {
            int cell = FindHint(out kind);
            if (cell < 0) return -1;
            Remember(); _stroke = -1;
            _marks[cell] = kind == HintWrongCross ? Empty : Cat;
            if (_hints > 0) _hints--;
            return cell;
        }

        public void Restart()
        {
            for (int i = 0; i < _marks.Length; i++) _marks[i] = _givens[i] ? Cat : Empty;
            _history.Clear(); _stroke = -1; _lives = MaxLives;
        }

        public PetdokuRefSave Save()
        {
            var givens = new List<int>();
            for (int i = 0; i < _givens.Length; i++) if (_givens[i]) givens.Add(i);
            var save = new PetdokuRefSave();
            save.version = 2; save.size = Size; save.tier = Tier; save.level = Level; save.seed = Seed;
            save.regions = (int[])_regions.Clone(); save.solution = (int[])_solution.Clone(); save.givens = givens.ToArray();
            save.marks = (int[])_marks.Clone(); save.lives = _lives; save.hints = _hints;
            return save;
        }

        public static PetdokuRefBoard FromSave(PetdokuRefSave save)
        {
            if (save == null || save.version != 2) throw new ArgumentException("Invalid Petdoku save.");
            int n = save.size;
            if (n < 4 || n > 10 || save.tier < 0 || save.tier > 4 || save.level < 1) throw new ArgumentException("Invalid Petdoku size.");
            if (save.regions == null || save.regions.Length != n * n || save.solution == null || save.solution.Length != n
                || save.marks == null || save.marks.Length != n * n || save.givens == null) throw new ArgumentException("Invalid Petdoku arrays.");
            var regionSeen = new bool[n];
            foreach (int r in save.regions) { if (r < 0 || r >= n) throw new ArgumentException("Invalid region."); regionSeen[r] = true; }
            foreach (bool seen in regionSeen) if (!seen) throw new ArgumentException("Empty region.");
            int columns = 0, used = 0;
            for (int row = 0; row < n; row++)
            {
                int c = save.solution[row];
                if (c < 0 || c >= n || (columns & (1 << c)) != 0) throw new ArgumentException("Invalid solution column.");
                int region = save.regions[row * n + c];
                if ((used & (1 << region)) != 0) throw new ArgumentException("Solution repeats a region.");
                if (row > 0 && Math.Abs(save.solution[row - 1] - c) <= 1) throw new ArgumentException("Solution cats touch.");
                columns |= 1 << c; used |= 1 << region;
            }
            var givens = new bool[n * n];
            foreach (int g in save.givens)
            {
                if (g < 0 || g >= n * n || save.solution[g / n] != g % n) throw new ArgumentException("Invalid given cat.");
                givens[g] = true;
            }
            var board = new PetdokuRefBoard(n, save.tier, save.level, save.seed, (int[])save.regions.Clone(), (int[])save.solution.Clone(), givens);
            for (int i = 0; i < n * n; i++)
            {
                int mark = save.marks[i];
                if (mark < Empty || mark > Cat) throw new ArgumentException("Invalid mark.");
                if (givens[i] && mark != Cat) throw new ArgumentException("A given cat was modified.");
                if (mark == Cat && !board.IsSolutionCell(i)) throw new ArgumentException("A saved cat is on a wrong square.");
            }
            if (save.lives < 0 || save.lives > MaxLives || save.hints < 0) throw new ArgumentException("Invalid lives or hints.");
            board._marks = (int[])save.marks.Clone();
            board._lives = save.lives; board._hints = save.hints;
            return board;
        }
    }
}
