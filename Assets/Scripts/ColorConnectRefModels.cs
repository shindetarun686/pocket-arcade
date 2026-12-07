using System;
using System.Collections.Generic;

namespace PocketArcade
{
    // Color Connect (92_FLOW) as recorded (Screen_Recording_20261124_152114,
    // UIReview/specs-20261124/92_FLOW.md) and described by the APK tutorial and
    // setup text: pairs of same-coloured dots on a square board are joined by
    // orthogonal paths; paths may not overlap; dragging back retracts a path;
    // "Connect all dots to complete the level!" (no full-board fill required).
    // Drawing into another colour's path cuts that path (independent choice;
    // not observed). The generator is our own: dots are the ends of pieces of a
    // random Hamiltonian path, so every level has a solution (the hint
    // witness). Written for C# 5.
    [Serializable]
    public sealed class ColorConnectRefSave
    {
        public int version = 2;
        public int seed;
        public int tier;
        public int level;
        // Per colour: length, then cells from the endpoint it was drawn from.
        public int[] pathData;
    }

    public sealed class ColorConnectRefBoard
    {
        // Medium (tier 1) is the recorded 6 x 6 with six pairs; others are ours.
        public static readonly int[] TierSize = { 5, 6, 7, 8, 9 };
        public static readonly int[] TierPairs = { 5, 6, 7, 8, 9 };
        public const int MinPathLength = 3;

        public readonly int Seed, Tier, Level, Size, Pairs;
        private readonly int[] _endpoint;
        private readonly int[][] _solution;
        private readonly List<int>[] _paths;
        private readonly int[] _owner;

        public int Cells { get { return Size * Size; } }
        public int EndpointColor(int cell) { return cell >= 0 && cell < _endpoint.Length ? _endpoint[cell] : -1; }
        public int Owner(int cell) { return cell >= 0 && cell < _owner.Length ? _owner[cell] : -1; }
        public int[] Path(int color) { return _paths[color].ToArray(); }
        public int PathLength(int color) { return _paths[color].Count; }
        public int[] Solution(int color) { return (int[])_solution[color].Clone(); }
        public int EndA(int color) { return _solution[color][0]; }
        public int EndB(int color) { return _solution[color][_solution[color].Length - 1]; }

        public bool IsConnected(int color)
        {
            var path = _paths[color];
            return path.Count >= 2 && path[0] != path[path.Count - 1]
                && _endpoint[path[0]] == color && _endpoint[path[path.Count - 1]] == color;
        }
        public int ConnectedCount
        {
            get { int count = 0; for (int c = 0; c < Pairs; c++) if (IsConnected(c)) count++; return count; }
        }
        public bool IsSolved { get { return ConnectedCount == Pairs; } }
        public int FilledCount
        {
            get { int count = 0; for (int i = 0; i < _owner.Length; i++) if (_owner[i] >= 0) count++; return count; }
        }
        public bool AnyPath
        {
            get { for (int c = 0; c < Pairs; c++) if (_paths[c].Count > 0) return true; return false; }
        }

        private ColorConnectRefBoard(int seed, int tier, int level, int size, int[][] solution)
        {
            Seed = seed; Tier = tier; Level = level; Size = size; Pairs = solution.Length;
            _solution = solution;
            _endpoint = new int[size * size];
            _owner = new int[size * size];
            for (int i = 0; i < _endpoint.Length; i++) { _endpoint[i] = -1; _owner[i] = -1; }
            _paths = new List<int>[Pairs];
            for (int c = 0; c < Pairs; c++)
            {
                _endpoint[EndA(c)] = c; _endpoint[EndB(c)] = c;
                _paths[c] = new List<int>();
            }
        }

        public static ColorConnectRefBoard Create(int seed, int tier, int level)
        {
            if (tier < 0 || tier >= TierSize.Length) throw new ArgumentException("Color Connect tier must be zero through four.");
            if (level < 1) throw new ArgumentException("Color Connect level must be at least one.");
            int size = TierSize[tier], pairs = TierPairs[tier], cells = size * size;
            var random = new RefRandom(seed ^ 0x92F1 ^ (tier * 7919));
            int[][] best = null;
            for (int attempt = 0; attempt < 60; attempt++)
            {
                int[] path = RefGridPaths.Hamiltonian(random, size, size, cells * 40);
                var lengths = new int[pairs];
                for (int c = 0; c < pairs; c++) lengths[c] = MinPathLength;
                for (int extra = cells - pairs * MinPathLength; extra > 0; extra--) lengths[random.Next(pairs)]++;
                var solution = new int[pairs][];
                int at = 0, touching = 0;
                for (int c = 0; c < pairs; c++)
                {
                    solution[c] = new int[lengths[c]];
                    Array.Copy(path, at, solution[c], 0, lengths[c]);
                    at += lengths[c];
                    int a = solution[c][0], b = solution[c][lengths[c] - 1];
                    // Ends that touch make a trivial pair; avoid where possible.
                    if (Math.Abs(a % size - b % size) + Math.Abs(a / size - b / size) == 1) touching++;
                }
                best = solution;
                if (touching == 0) break;
            }
            // Shuffle which colour each piece gets so colours do not follow the path order.
            for (int c = pairs - 1; c > 0; c--)
            {
                int j = random.Next(c + 1);
                var t = best[c]; best[c] = best[j]; best[j] = t;
            }
            return new ColorConnectRefBoard(seed, tier, level, size, best);
        }

        private bool Adjacent(int a, int b)
        {
            return Math.Abs(a % Size - b % Size) + Math.Abs(a / Size - b / Size) == 1;
        }

        private void Truncate(int color, int keepIndex)
        {
            var path = _paths[color];
            for (int i = path.Count - 1; i > keepIndex; i--) { _owner[path[i]] = -1; path.RemoveAt(i); }
        }

        // Press: a dot restarts its colour's path from that dot; a path cell
        // cuts the path after it so drawing continues there. Returns the colour.
        public int Press(int cell)
        {
            int color = EndpointColor(cell);
            if (color >= 0)
            {
                Truncate(color, -1);
                _paths[color].Add(cell); _owner[cell] = color;
                return color;
            }
            color = Owner(cell);
            if (color < 0) return -1;
            Truncate(color, _paths[color].IndexOf(cell));
            return color;
        }

        public int Tip(int color) { return _paths[color].Count == 0 ? -1 : _paths[color][_paths[color].Count - 1]; }

        public bool CanStep(int color, int cell)
        {
            if (color < 0 || color >= Pairs || cell < 0 || cell >= Cells || _paths[color].Count == 0) return false;
            if (_paths[color].Contains(cell)) return false;
            if (IsConnected(color) || !Adjacent(Tip(color), cell)) return false;
            int endpoint = _endpoint[cell];
            return endpoint < 0 || endpoint == color;
        }

        // One drag step. Returns 1 (added), 2 (added and connected the pair),
        // -1 (pulled back), 0 (not allowed). Entering another path cuts it.
        public int StepTo(int color, int cell)
        {
            if (color < 0 || color >= Pairs || cell < 0 || cell >= Cells || _paths[color].Count == 0) return 0;
            int index = _paths[color].IndexOf(cell);
            if (index >= 0)
            {
                if (index == _paths[color].Count - 1) return 0;
                Truncate(color, index); return -1;
            }
            if (!CanStep(color, cell)) return 0;
            int other = _owner[cell];
            if (other >= 0) Truncate(other, _paths[other].IndexOf(cell) - 1);
            _paths[color].Add(cell); _owner[cell] = color;
            return IsConnected(color) ? 2 : 1;
        }

        public void ClearAll() { for (int c = 0; c < Pairs; c++) Truncate(c, -1); }

        // Hint target: the first colour that is not connected, or -1.
        public int Hint()
        {
            for (int c = 0; c < Pairs; c++) if (!IsConnected(c)) return c;
            return -1;
        }

        // Lays the witness path for one colour (from the end the player began
        // at, if any), cutting other paths in its way.
        public void ApplyHint(int color)
        {
            if (color < 0 || color >= Pairs) return;
            bool reverse = _paths[color].Count > 0 && _paths[color][0] == EndB(color);
            Truncate(color, -1);
            int[] solution = _solution[color];
            for (int i = 0; i < solution.Length; i++)
            {
                int cell = solution[reverse ? solution.Length - 1 - i : i];
                int other = _owner[cell];
                if (other >= 0 && other != color) Truncate(other, _paths[other].IndexOf(cell) - 1);
                _paths[color].Add(cell); _owner[cell] = color;
            }
        }

        public ColorConnectRefSave Save()
        {
            var data = new List<int>();
            for (int c = 0; c < Pairs; c++) { data.Add(_paths[c].Count); data.AddRange(_paths[c]); }
            return new ColorConnectRefSave { seed = Seed, tier = Tier, level = Level, pathData = data.ToArray() };
        }

        public static ColorConnectRefBoard FromSave(ColorConnectRefSave save)
        {
            if (save == null || save.version != 2 || save.pathData == null) throw new ArgumentException("Invalid Color Connect save.");
            var board = Create(save.seed, save.tier, save.level);
            int cursor = 0;
            for (int c = 0; c < board.Pairs; c++)
            {
                if (cursor >= save.pathData.Length) throw new ArgumentException("Truncated Color Connect save.");
                int count = save.pathData[cursor++];
                if (count < 0 || cursor + count > save.pathData.Length) throw new ArgumentException("Invalid Color Connect path length.");
                if (count > 0)
                {
                    int first = save.pathData[cursor];
                    if (board.EndpointColor(first) != c || board._owner[first] >= 0) throw new ArgumentException("Path does not start on its dot.");
                    board._paths[c].Add(first); board._owner[first] = c;
                    for (int i = 1; i < count; i++)
                    {
                        int cell = save.pathData[cursor + i];
                        if (cell < 0 || cell >= board.Cells || board._owner[cell] >= 0) throw new ArgumentException("Overlapping Color Connect paths.");
                        if (board.StepTo(c, cell) <= 0) throw new ArgumentException("Illegal Color Connect path.");
                    }
                }
                cursor += count;
            }
            if (cursor != save.pathData.Length) throw new ArgumentException("Unexpected Color Connect save data.");
            return board;
        }
    }
}
