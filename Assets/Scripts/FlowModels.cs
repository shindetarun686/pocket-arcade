using System;
using System.Collections.Generic;

namespace PocketArcade
{
    [Serializable]
    public sealed class FlowSave
    {
        public int version = 1;
        public int seed;
        public int difficulty;
        public int[] pathData;
    }

    // Independent, deterministic Color Connect model. The original recording
    // establishes orthogonal same-colour paths and full-board completion, but
    // not the original generator. Generated layouts therefore remain labelled
    // independent until runtime evidence covers them.
    public sealed class FlowBoard
    {
        private static readonly int[] Dx = { -1, 1, 0, 0 };
        private static readonly int[] Dy = { 0, 0, -1, 1 };
        public readonly int Seed, Difficulty, Size, ColorCount;
        private readonly int[][] _solutions;
        private readonly List<int>[] _paths;
        private readonly int[] _endpointColor;
        private readonly Stack<int[]> _history = new Stack<int[]>();
        private int _activeColor = -1;
        private bool _activeReverse;

        public int ActiveColor { get { return _activeColor; } }
        public bool CanUndo { get { return _history.Count > 0; } }
        public bool IsSolved
        {
            get
            {
                int occupied = 0;
                for (int c = 0; c < ColorCount; c++)
                {
                    if (!IsConnected(c)) return false;
                    occupied += _paths[c].Count;
                }
                return occupied == Size * Size;
            }
        }

        public FlowBoard(int seed, int difficulty)
        {
            if (difficulty < 0 || difficulty > 4) throw new ArgumentException("Flow difficulty must be zero through four.");
            Seed = seed; Difficulty = difficulty;
            Size = new[] { 5, 6, 6, 7, 7 }[difficulty];
            ColorCount = new[] { 4, 6, 6, 7, 8 }[difficulty];
            _solutions = new int[ColorCount][];
            _paths = new List<int>[ColorCount];
            _endpointColor = new int[Size * Size];
            for (int i = 0; i < _endpointColor.Length; i++) _endpointColor[i] = -1;

            var order = new List<int>();
            for (int row = 0; row < Size; row++)
            {
                if ((row & 1) == 0) for (int col = 0; col < Size; col++) order.Add(Transform(col, row));
                else for (int col = Size - 1; col >= 0; col--) order.Add(Transform(col, row));
            }
            int cursor = 0;
            for (int color = 0; color < ColorCount; color++)
            {
                int remainingCells = order.Count - cursor;
                int remainingColors = ColorCount - color;
                int length = remainingCells / remainingColors;
                _solutions[color] = order.GetRange(cursor, length).ToArray();
                cursor += length;
                _paths[color] = new List<int>();
                _endpointColor[_solutions[color][0]] = color;
                _endpointColor[_solutions[color][_solutions[color].Length - 1]] = color;
            }
        }

        private int Transform(int x, int y)
        {
            int mode = Math.Abs(Seed) % 8, n = Size - 1;
            if ((mode & 1) != 0) x = n - x;
            if ((mode & 2) != 0) y = n - y;
            if ((mode & 4) != 0) { int t = x; x = y; y = t; }
            return y * Size + x;
        }

        public int EndpointColor(int cell) { return cell >= 0 && cell < _endpointColor.Length ? _endpointColor[cell] : -1; }
        public bool IsEndpoint(int cell) { return EndpointColor(cell) >= 0; }
        public int PathColor(int cell)
        {
            for (int c = 0; c < ColorCount; c++) if (_paths[c].Contains(cell)) return c;
            return -1;
        }
        public int[] Path(int color) { return color < 0 || color >= ColorCount ? new int[0] : _paths[color].ToArray(); }
        public int[] Solution(int color) { return color < 0 || color >= ColorCount ? new int[0] : (int[])_solutions[color].Clone(); }
        public bool IsConnected(int color)
        {
            if (color < 0 || color >= ColorCount || _paths[color].Count < 2) return false;
            int[] solution = _solutions[color];
            int first = _paths[color][0], last = _paths[color][_paths[color].Count - 1];
            return (first == solution[0] && last == solution[solution.Length - 1]) ||
                   (last == solution[0] && first == solution[solution.Length - 1]);
        }
        private bool Adjacent(int a, int b) { return Math.Abs(a % Size - b % Size) + Math.Abs(a / Size - b / Size) == 1; }

        public bool Begin(int cell)
        {
            int color = EndpointColor(cell);
            if (color < 0) return false;
            PushHistory();
            _paths[color].Clear(); _paths[color].Add(cell);
            _activeColor = color;
            _activeReverse = cell == _solutions[color][_solutions[color].Length - 1];
            return true;
        }

        public bool Extend(int cell)
        {
            if (_activeColor < 0 || cell < 0 || cell >= Size * Size) return false;
            List<int> path = _paths[_activeColor];
            int existing = path.IndexOf(cell);
            if (existing >= 0)
            {
                if (existing == path.Count - 1) return false;
                PushHistory(); path.RemoveRange(existing + 1, path.Count - existing - 1); return true;
            }
            if (!Adjacent(path[path.Count - 1], cell)) return false;
            int endpoint = EndpointColor(cell);
            if (endpoint >= 0 && endpoint != _activeColor) return false;
            int owner = PathColor(cell);
            if (owner >= 0 && owner != _activeColor) return false;
            if (IsConnected(_activeColor)) return false;
            PushHistory(); path.Add(cell);
            if (IsConnected(_activeColor)) _activeColor = -1;
            return true;
        }

        public int Hint()
        {
            if (_activeColor < 0) return -1;
            int[] solution = _solutions[_activeColor];
            List<int> path = _paths[_activeColor];
            for (int i = 0; i < path.Count; i++)
            {
                int expected = _activeReverse ? solution[solution.Length - 1 - i] : solution[i];
                if (path[i] != expected) return -1;
            }
            int next = path.Count;
            return next >= solution.Length ? -1 : _activeReverse ? solution[solution.Length - 1 - next] : solution[next];
        }

        public bool Undo()
        {
            if (_history.Count == 0) return false;
            RestoreData(_history.Pop(), false); return true;
        }
        private void PushHistory() { _history.Push(Encode()); }
        private int[] Encode()
        {
            var values = new List<int>(); values.Add(_activeColor); values.Add(_activeReverse ? 1 : 0);
            for (int c = 0; c < ColorCount; c++) { values.Add(_paths[c].Count); values.AddRange(_paths[c]); }
            return values.ToArray();
        }
        private void RestoreData(int[] data, bool validate)
        {
            if (data == null || data.Length < 2) throw new ArgumentException("Invalid Flow path data.");
            int cursor = 0, active = data[cursor++], reverse = data[cursor++];
            var rebuilt = new List<int>[ColorCount];
            var occupied = new bool[Size * Size];
            for (int c = 0; c < ColorCount; c++)
            {
                if (cursor >= data.Length) throw new ArgumentException("Truncated Flow path data.");
                int count = data[cursor++];
                if (count < 0 || count > Size * Size || cursor + count > data.Length) throw new ArgumentException("Invalid Flow path length.");
                rebuilt[c] = new List<int>();
                for (int i = 0; i < count; i++)
                {
                    int cell = data[cursor++];
                    if (cell < 0 || cell >= Size * Size || occupied[cell] || (i > 0 && !Adjacent(rebuilt[c][i - 1], cell))) throw new ArgumentException("Illegal Flow path.");
                    if (i == 0 && EndpointColor(cell) != c) throw new ArgumentException("Flow path does not start at its endpoint.");
                    int endpoint = EndpointColor(cell); if (endpoint >= 0 && endpoint != c) throw new ArgumentException("Flow path crosses another endpoint.");
                    occupied[cell] = true; rebuilt[c].Add(cell);
                }
            }
            if (cursor != data.Length || active < -1 || active >= ColorCount || (reverse != 0 && reverse != 1)) throw new ArgumentException("Invalid Flow path trailer.");
            for (int c = 0; c < ColorCount; c++) { _paths[c].Clear(); _paths[c].AddRange(rebuilt[c]); }
            _activeColor = active; _activeReverse = reverse != 0;
            if (validate && active >= 0 && _paths[active].Count == 0) throw new ArgumentException("Active Flow path is empty.");
        }
        public FlowSave Save() { return new FlowSave { seed = Seed, difficulty = Difficulty, pathData = Encode() }; }
        public static FlowBoard FromSave(FlowSave save)
        {
            if (save == null || save.version != 1) throw new ArgumentException("Invalid Flow save.");
            var board = new FlowBoard(save.seed, save.difficulty); board.RestoreData(save.pathData, true); board._history.Clear(); return board;
        }
    }
}
