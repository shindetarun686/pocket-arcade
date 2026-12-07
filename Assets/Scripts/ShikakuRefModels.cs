using System;
using System.Collections.Generic;

namespace PocketArcade
{
    // Shikaku as recorded in Screen_Recording_20261124_151941 (Medium: sparse
    // 4 x 6 board with large clues). A drawn rectangle always stays on the board,
    // valid or not; a new rectangle replaces every rectangle it overlaps. The
    // level is solved when every cell is covered by valid rectangles (exactly
    // one clue whose value equals the area). Rules are reimplemented here and
    // the generator is independent. Written for C# 5 (model test compiler).
    [Serializable]
    public sealed class ShikakuRefSave
    {
        public int version = 2;
        public int seed;
        public int tier;
        public int level;
        // Five integers per drawn rectangle, in order: x0, y0, x1, y1, colour.
        public int[] ops;
    }

    public sealed class ShikakuRefRect
    {
        public readonly int Id, Left, Top, Right, Bottom, Color;
        public ShikakuRefRect(int id, int left, int top, int right, int bottom, int color)
        {
            Id = id; Left = left; Top = top; Right = right; Bottom = bottom; Color = color;
        }
        public int Width { get { return Right - Left + 1; } }
        public int Height { get { return Bottom - Top + 1; } }
        public int Area { get { return Width * Height; } }
        public bool Contains(int column, int row) { return column >= Left && column <= Right && row >= Top && row <= Bottom; }
        public bool Overlaps(int left, int top, int right, int bottom) { return left <= Right && right >= Left && top <= Bottom && bottom >= Top; }
    }

    public sealed class ShikakuRefBoard
    {
        // Columns x rows and rectangle areas per difficulty tier (Easy..Ultra
        // Hard). Medium (tier 1) is the recorded 4 x 6; the others are our own.
        public static readonly int[] TierColumns = { 4, 4, 5, 6, 7 };
        public static readonly int[] TierRows = { 5, 6, 7, 8, 9 };
        public static readonly int[] TierMinArea = { 2, 3, 3, 3, 3 };
        public static readonly int[] TierMaxArea = { 6, 10, 12, 12, 14 };
        public const int Colors = 9;
        public const int MaxOps = 1000;

        public readonly int Seed, Tier, Level, Columns, Rows, MinArea, MaxArea;
        private bool _unique;
        private readonly int[] _clues;
        private readonly List<int[]> _solution = new List<int[]>();
        private readonly List<int[]> _ops = new List<int[]>();
        private readonly List<ShikakuRefRect> _rects = new List<ShikakuRefRect>();
        private readonly int[] _owner;

        public bool Unique { get { return _unique; } }
        public int Cells { get { return Columns * Rows; } }
        public int RectCount { get { return _rects.Count; } }
        public int OpCount { get { return _ops.Count; } }
        public bool CanUndo { get { return _ops.Count > 0; } }
        public int SolutionCount { get { return _solution.Count; } }
        public ShikakuRefRect Rect(int index) { return _rects[index]; }
        public int Clue(int cell) { return cell >= 0 && cell < _clues.Length ? _clues[cell] : 0; }
        public int Clue(int column, int row) { return column < 0 || row < 0 || column >= Columns || row >= Rows ? 0 : _clues[row * Columns + column]; }
        // Index into the current rectangles of the one covering this cell, or -1.
        public int RectAt(int column, int row) { return column < 0 || row < 0 || column >= Columns || row >= Rows ? -1 : _owner[row * Columns + column]; }
        public int[] SolutionRect(int index) { return (int[])_solution[index].Clone(); }

        public bool IsSolved
        {
            get
            {
                for (int i = 0; i < _owner.Length; i++) if (_owner[i] < 0) return false;
                for (int i = 0; i < _rects.Count; i++) if (!IsValid(i)) return false;
                return true;
            }
        }

        public static ShikakuRefBoard Create(int seed, int tier, int level)
        {
            if (tier < 0 || tier >= TierColumns.Length) throw new ArgumentException("Unknown Shikaku tier.");
            if (level < 1) throw new ArgumentException("Invalid Shikaku level.");
            return new ShikakuRefBoard(seed, tier, level);
        }

        private ShikakuRefBoard(int seed, int tier, int level)
        {
            Seed = seed; Tier = tier; Level = level;
            Columns = TierColumns[tier]; Rows = TierRows[tier]; MinArea = TierMinArea[tier]; MaxArea = TierMaxArea[tier];
            if (Columns * Rows > 64) throw new ArgumentException("Shikaku grid too large.");
            _clues = new int[Columns * Rows];
            _owner = new int[Columns * Rows];
            for (int i = 0; i < _owner.Length; i++) _owner[i] = -1;
            if (tier == 1 && level == 1) { Opening(); return; }
            Generate();
        }

        // Medium level 1 uses the clue layout seen in the recording
        // (6, 3, 10, 5 on a 4 x 6 board); its single solution is derived here.
        private void Opening()
        {
            SetClue(0, 0, 6); SetClue(1, 0, 3); SetClue(3, 3, 10); SetClue(1, 5, 5);
            _solution.Add(new[] { 0, 0, 0, 5 });
            _solution.Add(new[] { 1, 0, 3, 0 });
            _solution.Add(new[] { 1, 1, 1, 5 });
            _solution.Add(new[] { 2, 1, 3, 5 });
            _unique = CountSolutions(2) == 1;
        }

        private void SetClue(int column, int row, int value) { _clues[row * Columns + column] = value; }

        private void Generate()
        {
            var random = new Random(Seed);
            List<int[]> fallback = null;
            for (int attempt = 0; attempt < 400; attempt++)
            {
                var parts = Partition(random, attempt < 300);
                if (parts == null || parts.Count < 2) continue;
                // A few clue placements per partition before trying another.
                for (int placement = 0; placement < 6; placement++)
                {
                    Array.Clear(_clues, 0, _clues.Length);
                    foreach (var rect in parts)
                    {
                        int column = rect[0] + random.Next(rect[2] - rect[0] + 1), row = rect[1] + random.Next(rect[3] - rect[1] + 1);
                        _clues[row * Columns + column] = (rect[2] - rect[0] + 1) * (rect[3] - rect[1] + 1);
                    }
                    if (CountSolutions(2) == 1)
                    {
                        _solution.AddRange(parts); _unique = true; return;
                    }
                }
                fallback = parts;
            }
            // Very unlikely: keep a playable (not proven unique) board. Any full
            // cover by valid rectangles still solves it.
            if (fallback == null)
            {
                fallback = new List<int[]>();
                for (int row = 0; row < Rows; row++) fallback.Add(new[] { 0, row, Columns - 1, row });
            }
            Array.Clear(_clues, 0, _clues.Length);
            foreach (var rect in fallback) _clues[rect[1] * Columns + rect[0]] = (rect[2] - rect[0] + 1) * (rect[3] - rect[1] + 1);
            _solution.AddRange(fallback);
            _unique = CountSolutions(2) == 1;
        }

        // Fills the grid in reading order: each first uncovered cell becomes
        // the top-left corner of a random rectangle within the area limits.
        private List<int[]> Partition(Random random, bool strict)
        {
            var covered = new bool[Columns * Rows];
            var parts = new List<int[]>();
            var options = new List<int[]>();
            for (int cell = 0; cell < covered.Length; cell++)
            {
                if (covered[cell]) continue;
                int row = cell / Columns, column = cell % Columns, room = 0;
                while (column + room < Columns && !covered[row * Columns + column + room]) room++;
                options.Clear();
                int smallBest = 0;
                for (int h = 1; row + h <= Rows; h++)
                for (int w = 1; w <= room; w++)
                {
                    int area = w * h;
                    if (area > MaxArea || !Free(covered, column, row, w, h)) continue;
                    if (area >= MinArea) options.Add(new[] { w, h });
                    else smallBest = Math.Max(smallBest, area);
                }
                int[] pick;
                if (options.Count > 0) pick = options[random.Next(options.Count)];
                else
                {
                    if (strict) return null;
                    pick = null;
                    for (int h = 1; row + h <= Rows && pick == null; h++)
                    for (int w = 1; w <= room; w++)
                        if (w * h == smallBest && Free(covered, column, row, w, h)) { pick = new[] { w, h }; break; }
                    if (pick == null) pick = new[] { 1, 1 };
                }
                for (int y = row; y < row + pick[1]; y++)
                for (int x = column; x < column + pick[0]; x++) covered[y * Columns + x] = true;
                parts.Add(new[] { column, row, column + pick[0] - 1, row + pick[1] - 1 });
            }
            return parts;
        }

        private bool Free(bool[] covered, int column, int row, int w, int h)
        {
            for (int y = row; y < row + h; y++)
            for (int x = column; x < column + w; x++) if (covered[y * Columns + x]) return false;
            return true;
        }

        // Rectangles (as cell masks) that a clue could legally cover.
        private List<ulong> Options(int cell)
        {
            var result = new List<ulong>();
            int area = _clues[cell], row = cell / Columns, column = cell % Columns;
            for (int h = 1; h <= Rows; h++)
            {
                if (area % h != 0) continue;
                int w = area / h;
                if (w > Columns) continue;
                for (int top = Math.Max(0, row - h + 1); top <= Math.Min(row, Rows - h); top++)
                for (int left = Math.Max(0, column - w + 1); left <= Math.Min(column, Columns - w); left++)
                {
                    ulong mask = 0; bool ok = true;
                    for (int y = top; y < top + h && ok; y++)
                    for (int x = left; x < left + w; x++)
                    {
                        int i = y * Columns + x;
                        if (i != cell && _clues[i] != 0) { ok = false; break; }
                        mask |= 1UL << i;
                    }
                    if (ok) result.Add(mask);
                }
            }
            return result;
        }

        public int CountSolutions(int limit)
        {
            if (limit < 1 || limit > 100) throw new ArgumentException("Invalid solution limit.");
            var options = new List<List<ulong>>();
            int total = 0;
            for (int i = 0; i < _clues.Length; i++) if (_clues[i] != 0) { options.Add(Options(i)); total += _clues[i]; }
            if (total != _clues.Length) return 0;
            int nodes = 0;
            ulong full = _clues.Length == 64 ? ulong.MaxValue : (1UL << _clues.Length) - 1;
            return Count(options, new bool[options.Count], 0UL, 0, limit, full, ref nodes);
        }

        private static int Count(List<List<ulong>> options, bool[] used, ulong occupied, int depth, int limit, ulong full, ref int nodes)
        {
            if (++nodes > 200000) return limit; // treat an unproved search as not unique
            if (depth == options.Count) return occupied == full ? 1 : 0;
            int chosen = -1, best = int.MaxValue;
            for (int i = 0; i < options.Count; i++)
            {
                if (used[i]) continue;
                int n = 0;
                foreach (ulong mask in options[i]) if ((mask & occupied) == 0) n++;
                if (n < best) { best = n; chosen = i; }
            }
            if (best == 0) return 0;
            int found = 0; used[chosen] = true;
            foreach (ulong mask in options[chosen])
            {
                if ((mask & occupied) != 0) continue;
                found += Count(options, used, occupied | mask, depth + 1, limit - found, full, ref nodes);
                if (found >= limit) break;
            }
            used[chosen] = false;
            return found;
        }

        // Valid: exactly one clue inside and its value equals the area.
        public bool IsValid(int index)
        {
            var r = _rects[index];
            return WouldBeValid(r.Left, r.Top, r.Right, r.Bottom);
        }

        public bool WouldBeValid(int x0, int y0, int x1, int y1)
        {
            int left = Math.Min(x0, x1), right = Math.Max(x0, x1), top = Math.Min(y0, y1), bottom = Math.Max(y0, y1);
            if (left < 0 || top < 0 || right >= Columns || bottom >= Rows) return false;
            int clues = 0, value = 0;
            for (int y = top; y <= bottom; y++)
            for (int x = left; x <= right; x++)
                if (_clues[y * Columns + x] != 0) { clues++; value = _clues[y * Columns + x]; }
            return clues == 1 && value == (right - left + 1) * (bottom - top + 1);
        }

        // Draws a rectangle between two corner cells. Every rectangle it
        // overlaps is removed (their ids are added to removedIds when given).
        public bool Place(int x0, int y0, int x1, int y1, int color, List<int> removedIds)
        {
            if (x0 < 0 || y0 < 0 || x1 < 0 || y1 < 0 || x0 >= Columns || x1 >= Columns || y0 >= Rows || y1 >= Rows) return false;
            if (color < 0 || color >= Colors) return false;
            if (_ops.Count >= MaxOps) Compact();
            _ops.Add(new[] { x0, y0, x1, y1, color });
            Apply(_ops.Count - 1, removedIds);
            return true;
        }

        // Colour value of a transcript entry that removes the rectangle with
        // exactly these bounds (hint "Remove"). Older saves never contain it.
        public const int RemoveMarker = -1;

        // Removes one current rectangle as an undoable step.
        public bool Remove(int index, List<int> removedIds)
        {
            if (index < 0 || index >= _rects.Count) return false;
            var r = _rects[index];
            int[] op = { r.Left, r.Top, r.Right, r.Bottom, RemoveMarker };
            if (_ops.Count >= MaxOps) Compact();
            _ops.Add(op);
            Apply(_ops.Count - 1, removedIds);
            return true;
        }

        // True when the rectangle is one of the stored solution rectangles.
        public bool InSolution(int index)
        {
            if (index < 0 || index >= _rects.Count) return false;
            var r = _rects[index];
            foreach (var s in _solution)
                if (s[0] == r.Left && s[1] == r.Top && s[2] == r.Right && s[3] == r.Bottom) return true;
            return false;
        }

        // Current rectangles that cannot be part of the solution (invalid, or
        // valid but not the solution's rectangle), in drawing order.
        public int[] IncorrectRects()
        {
            var list = new List<int>();
            for (int i = 0; i < _rects.Count; i++) if (!IsValid(i) || (_unique && !InSolution(i))) list.Add(i);
            return list.ToArray();
        }

        public bool Undo()
        {
            if (_ops.Count == 0) return false;
            _ops.RemoveAt(_ops.Count - 1);
            Replay();
            return true;
        }

        // Restart: clears every rectangle and the undo history.
        public void Clear()
        {
            _ops.Clear();
            Replay();
        }

        private void Apply(int opIndex, List<int> removedIds)
        {
            var op = _ops[opIndex];
            int left = Math.Min(op[0], op[2]), right = Math.Max(op[0], op[2]), top = Math.Min(op[1], op[3]), bottom = Math.Max(op[1], op[3]);
            if (op[4] == RemoveMarker)
            {
                for (int i = _rects.Count - 1; i >= 0; i--)
                {
                    var r = _rects[i];
                    if (r.Left != left || r.Top != top || r.Right != right || r.Bottom != bottom) continue;
                    if (removedIds != null) removedIds.Add(r.Id);
                    _rects.RemoveAt(i);
                }
                Reindex();
                return;
            }
            for (int i = _rects.Count - 1; i >= 0; i--)
            {
                if (!_rects[i].Overlaps(left, top, right, bottom)) continue;
                if (removedIds != null) removedIds.Add(_rects[i].Id);
                _rects.RemoveAt(i);
            }
            _rects.Add(new ShikakuRefRect(opIndex, left, top, right, bottom, op[4]));
            Reindex();
        }

        private void Replay()
        {
            _rects.Clear();
            for (int i = 0; i < _ops.Count; i++) Apply(i, null);
            Reindex();
        }

        private void Reindex()
        {
            for (int i = 0; i < _owner.Length; i++) _owner[i] = -1;
            for (int n = 0; n < _rects.Count; n++)
            {
                var r = _rects[n];
                for (int y = r.Top; y <= r.Bottom; y++)
                for (int x = r.Left; x <= r.Right; x++) _owner[y * Columns + x] = n;
            }
        }

        // Keeps saves bounded: the current rectangles become the new history.
        private void Compact()
        {
            var keep = new List<int[]>();
            foreach (var r in _rects) keep.Add(new[] { r.Left, r.Top, r.Right, r.Bottom, r.Color });
            _ops.Clear(); _ops.AddRange(keep);
            Replay();
        }

        // A solution rectangle that is not drawn yet (prefers one whose cells
        // are all still empty).
        public bool Hint(out int x0, out int y0, out int x1, out int y1)
        {
            x0 = y0 = x1 = y1 = -1;
            int fallback = -1;
            for (int s = 0; s < _solution.Count; s++)
            {
                var rect = _solution[s];
                int owner = _owner[rect[1] * Columns + rect[0]];
                if (owner >= 0)
                {
                    var placed = _rects[owner];
                    if (placed.Left == rect[0] && placed.Top == rect[1] && placed.Right == rect[2] && placed.Bottom == rect[3]) continue;
                }
                bool empty = true;
                for (int y = rect[1]; y <= rect[3] && empty; y++)
                for (int x = rect[0]; x <= rect[2]; x++) if (_owner[y * Columns + x] >= 0) { empty = false; break; }
                if (empty) { fallback = s; break; }
                if (fallback < 0) fallback = s;
            }
            if (fallback < 0) return false;
            x0 = _solution[fallback][0]; y0 = _solution[fallback][1]; x1 = _solution[fallback][2]; y1 = _solution[fallback][3];
            return true;
        }

        public ShikakuRefSave Save()
        {
            var packed = new int[_ops.Count * 5];
            for (int i = 0; i < _ops.Count; i++) Array.Copy(_ops[i], 0, packed, i * 5, 5);
            var save = new ShikakuRefSave();
            save.version = 2; save.seed = Seed; save.tier = Tier; save.level = Level; save.ops = packed;
            return save;
        }

        public static ShikakuRefBoard FromSave(ShikakuRefSave save)
        {
            if (save == null || save.version != 2 || save.ops == null || save.ops.Length % 5 != 0 || save.ops.Length > MaxOps * 5)
                throw new ArgumentException("Invalid Shikaku save.");
            var board = Create(save.seed, save.tier, save.level);
            for (int i = 0; i < save.ops.Length; i += 5)
            {
                if (save.ops[i + 4] == RemoveMarker)
                {
                    int x0 = save.ops[i], y0 = save.ops[i + 1], x1 = save.ops[i + 2], y1 = save.ops[i + 3];
                    if (x0 < 0 || y0 < 0 || x1 < 0 || y1 < 0 || x0 >= board.Columns || x1 >= board.Columns || y0 >= board.Rows || y1 >= board.Rows)
                        throw new ArgumentException("Illegal Shikaku transcript.");
                    board._ops.Add(new[] { x0, y0, x1, y1, RemoveMarker });
                    board.Apply(board._ops.Count - 1, null);
                    continue;
                }
                if (!board.Place(save.ops[i], save.ops[i + 1], save.ops[i + 2], save.ops[i + 3], save.ops[i + 4], null))
                    throw new ArgumentException("Illegal Shikaku transcript.");
            }
            return board;
        }
    }
}
