using System;
using System.Collections.Generic;

namespace PocketArcade
{
    // Block Fill (108_FILL) and Multi-Color Fill (108_FILL2) rules as recorded
    // on 2026-11-24 (UIReview/specs-20261124/108_FILL.md, 108_FILL2.md) and the
    // APK tutorial text: irregular boards of separate tiles; each line starts on
    // its coloured start tile and is dragged orthogonally tile by tile; a line
    // may not enter another line's tiles; dragging back along a line pulls it
    // back; pressing a start tile clears that line; the level is complete when
    // every tile is covered. Lines may end anywhere. The generator is our own:
    // each board is a random self-avoiding walk cut into the lines, so every
    // level has at least one solution (kept as the hint witness). C# 5 only.
    [Serializable]
    public sealed class FillRefSave
    {
        public int version = 2;
        public int multi;
        public int seed;
        public int tier;
        public int level;
        // Per line: length, then the cells from the start tile onward.
        public int[] pathData;
    }

    // Small deterministic generator so boards are identical in every runtime.
    public sealed class RefRandom
    {
        private uint _state;
        public RefRandom(int seed)
        {
            _state = unchecked((uint)seed * 2654435761u + 0x9E3779B9u);
            if (_state == 0) _state = 1;
            Next(2); Next(2);
        }
        public int Next(int max)
        {
            if (max <= 1) return 0;
            _state ^= _state << 13; _state ^= _state >> 17; _state ^= _state << 5;
            return (int)(_state % (uint)max);
        }
    }

    public static class RefGridPaths
    {
        // Random Hamiltonian path of a columns x rows grid: a serpentine start
        // reshaped by random "backbite" moves (each keeps it a valid path).
        public static int[] Hamiltonian(RefRandom random, int columns, int rows, int moves)
        {
            int n = columns * rows, k = 0;
            var path = new int[n];
            var pos = new int[n];
            for (int y = 0; y < rows; y++)
                for (int i = 0; i < columns; i++)
                {
                    int x = (y & 1) == 0 ? i : columns - 1 - i;
                    path[k] = y * columns + x; pos[path[k]] = k; k++;
                }
            if (n < 3) return path;
            var neighbours = new int[4];
            for (int m = 0; m < moves; m++)
            {
                bool front = random.Next(2) == 0;
                int end = front ? path[0] : path[n - 1];
                int count = Neighbours(end, columns, rows, neighbours);
                int index = pos[neighbours[random.Next(count)]];
                if (front) { if (index > 1) Reverse(path, pos, 0, index - 1); }
                else if (index < n - 2) Reverse(path, pos, index + 1, n - 1);
            }
            return path;
        }

        public static int Neighbours(int cell, int columns, int rows, int[] into)
        {
            int x = cell % columns, y = cell / columns, count = 0;
            if (x > 0) into[count++] = cell - 1;
            if (x < columns - 1) into[count++] = cell + 1;
            if (y > 0) into[count++] = cell - columns;
            if (y < rows - 1) into[count++] = cell + columns;
            return count;
        }

        private static void Reverse(int[] path, int[] pos, int from, int to)
        {
            while (from < to)
            {
                int t = path[from]; path[from] = path[to]; path[to] = t;
                pos[path[from]] = from; pos[path[to]] = to;
                from++; to--;
            }
        }
    }

    public sealed class FillRefBoard
    {
        public const int Tiers = 5;
        // Per tier: groups of (columns, rows, tiles) for levels 1, 2, 3...; the
        // last group repeats. Medium levels 3 and 4 match the recording (4 x 5
        // with 12 tiles, 5 x 7 with 22); every other size is our own choice.
        private static readonly int[][] BlockPlan = {
            new[] { 3, 3, 6, 3, 4, 8, 4, 4, 10, 4, 5, 12, 4, 5, 14, 5, 5, 16, 5, 6, 18, 5, 6, 20 },
            new[] { 3, 4, 8, 4, 4, 10, 4, 5, 12, 5, 7, 22, 5, 7, 24, 5, 7, 26, 6, 7, 28, 6, 8, 30 },
            new[] { 5, 6, 20, 5, 7, 24, 6, 7, 28, 6, 8, 32, 6, 8, 34 },
            new[] { 6, 8, 32, 6, 8, 36, 7, 8, 40, 7, 9, 44 },
            new[] { 7, 9, 44, 7, 9, 48, 8, 10, 56 }
        };
        // Per tier: groups of (columns, rows, tiles, lines). Medium levels 3 and
        // 4 match the recording (5 x 6, 19 tiles, two lines; 6 x 6, 24 tiles,
        // three lines).
        private static readonly int[][] MultiPlan = {
            new[] { 3, 4, 9, 2, 4, 4, 11, 2, 4, 5, 14, 2, 5, 5, 17, 2, 5, 6, 20, 3 },
            new[] { 4, 4, 11, 2, 4, 5, 14, 2, 5, 6, 19, 2, 6, 6, 24, 3, 6, 6, 26, 3, 6, 7, 28, 3, 6, 8, 32, 4 },
            new[] { 5, 6, 20, 3, 6, 6, 24, 3, 6, 7, 28, 3, 6, 8, 32, 4, 7, 8, 38, 4 },
            new[] { 6, 7, 28, 4, 6, 8, 33, 4, 7, 8, 38, 5, 7, 9, 44, 5 },
            new[] { 7, 8, 38, 5, 7, 9, 44, 5, 8, 10, 54, 6 }
        };
        public const int MinLineLength = 3;

        public readonly int Seed, Tier, Level, Columns, Rows, Lines;
        public readonly bool Multi;
        private readonly bool[] _tile;
        private readonly int[] _startLine;
        private readonly int[][] _solution;
        private readonly List<int>[] _paths;
        private readonly int[] _owner;
        private readonly int _tileCount;

        public int Cells { get { return Columns * Rows; } }
        public int TileCount { get { return _tileCount; } }
        public bool IsTile(int cell) { return cell >= 0 && cell < _tile.Length && _tile[cell]; }
        public int StartLine(int cell) { return cell >= 0 && cell < _startLine.Length ? _startLine[cell] : -1; }
        public int Start(int line) { return _solution[line][0]; }
        public int Owner(int cell) { return cell >= 0 && cell < _owner.Length ? _owner[cell] : -1; }
        public int[] Path(int line) { return _paths[line].ToArray(); }
        public int PathLength(int line) { return _paths[line].Count; }
        public int Tip(int line) { return _paths[line][_paths[line].Count - 1]; }
        public int IndexInPath(int line, int cell) { return _paths[line].IndexOf(cell); }
        public int[] Solution(int line) { return (int[])_solution[line].Clone(); }

        public int FilledCount
        {
            get { int count = 0; for (int i = 0; i < _owner.Length; i++) if (_owner[i] >= 0) count++; return count; }
        }
        public bool IsSolved { get { return FilledCount == _tileCount; } }
        public bool AnyLineDrawn
        {
            get { for (int l = 0; l < Lines; l++) if (_paths[l].Count > 1) return true; return false; }
        }

        public static void Plan(bool multi, int tier, int level, out int columns, out int rows, out int tiles, out int lines)
        {
            if (tier < 0 || tier >= Tiers) throw new ArgumentException("Fill tier must be zero through four.");
            if (level < 1) throw new ArgumentException("Fill level must be at least one.");
            int[] plan = multi ? MultiPlan[tier] : BlockPlan[tier];
            int width = multi ? 4 : 3, groups = plan.Length / width, group = Math.Min(level, groups) - 1;
            columns = plan[group * width]; rows = plan[group * width + 1]; tiles = plan[group * width + 2];
            lines = multi ? plan[group * width + 3] : 1;
            // Past the table: same box, the tile count cycles a little.
            if (level > groups) tiles = Math.Min(columns * rows - 2, tiles + (level - groups) % 3);
        }

        private FillRefBoard(int seed, int tier, int level, bool multi, int columns, int rows, int[][] solution)
        {
            Seed = seed; Tier = tier; Level = level; Multi = multi; Columns = columns; Rows = rows; Lines = solution.Length;
            _solution = solution;
            _tile = new bool[columns * rows];
            _startLine = new int[columns * rows];
            _owner = new int[columns * rows];
            for (int i = 0; i < _startLine.Length; i++) { _startLine[i] = -1; _owner[i] = -1; }
            _paths = new List<int>[Lines];
            for (int l = 0; l < Lines; l++)
            {
                foreach (int cell in solution[l]) { _tile[cell] = true; _tileCount++; }
                _startLine[solution[l][0]] = l;
                _paths[l] = new List<int>();
                _paths[l].Add(solution[l][0]);
                _owner[solution[l][0]] = l;
            }
        }

        public static FillRefBoard Create(int seed, int tier, int level, bool multi)
        {
            int columns, rows, tiles, lines;
            Plan(multi, tier, level, out columns, out rows, out tiles, out lines);
            var random = new RefRandom(seed ^ (multi ? 0x5F11 : 0x0B10C) ^ (tier * 7919));
            // A random self-avoiding walk gives the recorded look: an irregular
            // board with holes that nearly fills its box. Keep the walk whose
            // box is largest (ideally the whole planned box).
            int[] walk = null;
            int bestArea = -1;
            for (int attempt = 0; attempt < 60; attempt++)
            {
                int[] candidate = RandomWalk(random, columns, rows, tiles, 6000);
                if (candidate == null) continue;
                int area = BoxArea(candidate, columns);
                if (area > bestArea) { bestArea = area; walk = candidate; }
                if (area == columns * rows) break;
            }
            // Fallback (never expected): a piece of a Hamiltonian path.
            if (walk == null)
            {
                int[] full = RefGridPaths.Hamiltonian(random, columns, rows, columns * rows * 20);
                walk = new int[tiles];
                Array.Copy(full, 0, walk, 0, tiles);
            }
            int minX = columns, maxX = -1, minY = rows, maxY = -1;
            foreach (int c in walk)
            {
                minX = Math.Min(minX, c % columns); maxX = Math.Max(maxX, c % columns);
                minY = Math.Min(minY, c / columns); maxY = Math.Max(maxY, c / columns);
            }
            int w = maxX - minX + 1, h = maxY - minY + 1;
            var segment = new int[tiles];
            var isTile = new bool[w * h];
            for (int i = 0; i < tiles; i++)
            {
                segment[i] = (walk[i] / columns - minY) * w + (walk[i] % columns - minX);
                isTile[segment[i]] = true;
            }
            // Split into lines of at least MinLineLength tiles.
            var lengths = new int[lines];
            for (int l = 0; l < lines; l++) lengths[l] = MinLineLength;
            for (int extra = tiles - lines * MinLineLength; extra > 0; extra--) lengths[random.Next(lines)]++;
            var solution = new int[lines][];
            int at = 0;
            var into = new int[4];
            for (int l = 0; l < lines; l++)
            {
                solution[l] = new int[lengths[l]];
                // Start on the end with more neighbouring tiles (a dead-end start
                // makes the first moves obvious); ties are random.
                int first = segment[at], last = segment[at + lengths[l] - 1];
                int firstDegree = TileDegree(first, w, h, isTile, into), lastDegree = TileDegree(last, w, h, isTile, into);
                bool reverse = lastDegree > firstDegree || (lastDegree == firstDegree && random.Next(2) == 0);
                for (int i = 0; i < lengths[l]; i++) solution[l][i] = segment[at + (reverse ? lengths[l] - 1 - i : i)];
                at += lengths[l];
            }
            return new FillRefBoard(seed, tier, level, multi, w, h, solution);
        }

        private static int TileDegree(int cell, int columns, int rows, bool[] isTile, int[] into)
        {
            int count = RefGridPaths.Neighbours(cell, columns, rows, into), degree = 0;
            for (int i = 0; i < count; i++) if (isTile[into[i]]) degree++;
            return degree;
        }

        private static int BoxArea(int[] cells, int columns)
        {
            int minX = int.MaxValue, maxX = -1, minY = int.MaxValue, maxY = -1;
            foreach (int c in cells)
            {
                minX = Math.Min(minX, c % columns); maxX = Math.Max(maxX, c % columns);
                minY = Math.Min(minY, c / columns); maxY = Math.Max(maxY, c / columns);
            }
            return (maxX - minX + 1) * (maxY - minY + 1);
        }

        // Randomised depth-first self-avoiding walk of exactly `length` cells,
        // or null when the step budget runs out.
        private static int[] RandomWalk(RefRandom random, int columns, int rows, int length, int budget)
        {
            int n = columns * rows;
            var used = new bool[n];
            var path = new int[length];
            var options = new int[length][];
            var next = new int[length];
            var buffer = new int[4];
            path[0] = random.Next(n); used[path[0]] = true;
            options[0] = Shuffled(random, buffer, RefGridPaths.Neighbours(path[0], columns, rows, buffer));
            int depth = 1;
            while (depth < length && budget-- > 0)
            {
                int d = depth - 1;
                if (next[d] >= options[d].Length)
                {
                    used[path[d]] = false; depth--;
                    if (depth == 0) return null;
                    continue;
                }
                int cell = options[d][next[d]++];
                if (used[cell]) continue;
                path[depth] = cell; used[cell] = true;
                options[depth] = Shuffled(random, buffer, RefGridPaths.Neighbours(cell, columns, rows, buffer));
                next[depth] = 0;
                depth++;
            }
            return depth == length ? path : null;
        }

        private static int[] Shuffled(RefRandom random, int[] buffer, int count)
        {
            var result = new int[count];
            Array.Copy(buffer, result, count);
            for (int i = count - 1; i > 0; i--) { int j = random.Next(i + 1); int t = result[i]; result[i] = result[j]; result[j] = t; }
            return result;
        }

        private bool Adjacent(int a, int b)
        {
            return Math.Abs(a % Columns - b % Columns) + Math.Abs(a / Columns - b / Columns) == 1;
        }

        // Press on a tile: a start tile clears its line (tutorial: "tap the
        // starting square to clear"); a tile of a drawn line cuts the line
        // after it so drawing continues from there. Returns the line or -1.
        public int Press(int cell)
        {
            int line = StartLine(cell);
            if (line >= 0) { Truncate(line, 0); return line; }
            line = Owner(cell);
            if (line < 0) return -1;
            Truncate(line, _paths[line].IndexOf(cell));
            return line;
        }

        public bool CanAppend(int line, int cell)
        {
            if (line < 0 || line >= Lines || !IsTile(cell) || _owner[cell] >= 0) return false;
            return Adjacent(Tip(line), cell);
        }

        // One drag step. Returns 1 when the tile was added, -1 when the line was
        // pulled back to it, 0 when the step is not allowed.
        public int StepTo(int line, int cell)
        {
            if (line < 0 || line >= Lines || !IsTile(cell)) return 0;
            int index = _paths[line].IndexOf(cell);
            if (index >= 0)
            {
                if (index == _paths[line].Count - 1) return 0;
                Truncate(line, index); return -1;
            }
            if (!CanAppend(line, cell)) return 0;
            _paths[line].Add(cell); _owner[cell] = line;
            return 1;
        }

        private void Truncate(int line, int keepIndex)
        {
            var path = _paths[line];
            for (int i = path.Count - 1; i > keepIndex; i--) { _owner[path[i]] = -1; path.RemoveAt(i); }
        }

        public void ClearLine(int line) { if (line >= 0 && line < Lines) Truncate(line, 0); }
        public void ClearAll() { for (int l = 0; l < Lines; l++) Truncate(l, 0); }

        // Hint: the first line that has left the witness (else the first
        // unfinished one) and how many of its tiles still follow the witness.
        public bool Hint(out int line, out int keep)
        {
            line = -1; keep = 0;
            int firstOpen = -1, openKeep = 0;
            for (int l = 0; l < Lines; l++)
            {
                int k = 0;
                while (k < _paths[l].Count && k < _solution[l].Length && _paths[l][k] == _solution[l][k]) k++;
                if (k < _paths[l].Count) { line = l; keep = k; return true; }
                if (k < _solution[l].Length && firstOpen < 0) { firstOpen = l; openKeep = k; }
            }
            if (firstOpen < 0) return false;
            line = firstOpen; keep = openKeep; return true;
        }

        // Pulls the hinted line back to its correct part and frees the next
        // witness tiles from other lines. Returns the suggested stretch: the
        // last correct tile followed by up to `steps` witness tiles.
        public int[] ApplyHint(int line, int keep, int steps)
        {
            if (line < 0 || line >= Lines || keep < 1) return new int[0];
            Truncate(line, keep - 1);
            int end = Math.Min(_solution[line].Length, keep + steps);
            for (int i = keep; i < end; i++)
            {
                int other = _owner[_solution[line][i]];
                if (other >= 0 && other != line) Truncate(other, _paths[other].IndexOf(_solution[line][i]) - 1);
            }
            var stretch = new int[end - keep + 1];
            for (int i = keep - 1; i < end; i++) stretch[i - keep + 1] = _solution[line][i];
            return stretch;
        }

        public FillRefSave Save()
        {
            var data = new List<int>();
            for (int l = 0; l < Lines; l++) { data.Add(_paths[l].Count); data.AddRange(_paths[l]); }
            return new FillRefSave { multi = Multi ? 1 : 0, seed = Seed, tier = Tier, level = Level, pathData = data.ToArray() };
        }

        public static FillRefBoard FromSave(FillRefSave save)
        {
            if (save == null || save.version != 2 || save.pathData == null) throw new ArgumentException("Invalid fill save.");
            var board = Create(save.seed, save.tier, save.level, save.multi != 0);
            int cursor = 0;
            for (int l = 0; l < board.Lines; l++)
            {
                if (cursor >= save.pathData.Length) throw new ArgumentException("Truncated fill save.");
                int count = save.pathData[cursor++];
                if (count < 1 || cursor + count > save.pathData.Length) throw new ArgumentException("Invalid fill line length.");
                if (save.pathData[cursor] != board.Start(l)) throw new ArgumentException("Fill line does not begin on its start tile.");
                for (int i = 1; i < count; i++)
                    if (board.StepTo(l, save.pathData[cursor + i]) != 1) throw new ArgumentException("Illegal fill line.");
                cursor += count;
            }
            if (cursor != save.pathData.Length) throw new ArgumentException("Unexpected fill save data.");
            return board;
        }
    }
}
