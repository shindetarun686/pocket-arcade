using System;
using System.Collections.Generic;

namespace PocketArcade
{
    // Pointers with bent paths (user recording Screen_Recording_20261124_151334):
    // every pointer is a chain of grid cells ending in an arrow head. A tapped
    // pointer slides head-first along its own path and leaves through the
    // straight line ahead of its head, so it can leave only when that line is
    // clear of every other remaining pointer. Rules are reimplemented here;
    // the generator is independent.
    [Serializable]
    public sealed class PointerPathSave
    {
        public int version = 2;
        public int seed;
        public int columns;
        public int rows;
        public int coverage;
        public int[] removed;
        public int[] marked;
    }

    public sealed class PointerPathBoard
    {
        public readonly int Seed, Columns, Rows, Coverage;
        // Directions: 0 left, 1 right, 2 up (row - 1), 3 down (row + 1).
        public static readonly int[] Dx = { -1, 1, 0, 0 }, Dy = { 0, 0, -1, 1 };
        private readonly List<int[]> _paths = new List<int[]>();
        private readonly List<int> _directions = new List<int>();
        private readonly int[] _owner;
        private readonly bool[] _removed;
        private readonly bool[] _marked;
        private readonly List<int> _order = new List<int>();
        private readonly int[] _witness;

        public int Count { get { return _paths.Count; } }
        public int Remaining { get { return _paths.Count - _order.Count; } }
        public bool IsSolved { get { return Remaining == 0; } }

        public PointerPathBoard(int seed, int columns, int rows, int coverage)
        {
            if (columns < 6 || columns > 40 || rows < 6 || rows > 60) throw new ArgumentException("Unsupported pointer grid.");
            if (coverage < 30 || coverage > 95) throw new ArgumentException("Unsupported pointer coverage.");
            Seed = seed; Columns = columns; Rows = rows; Coverage = coverage;
            _owner = new int[columns * rows];
            for (int i = 0; i < _owner.Length; i++) _owner[i] = -1;
            var random = new Random(seed);
            int filled = 0, target = _owner.Length * coverage / 100, attempts = _owner.Length * 40;
            var path = new List<int>();
            var blocked = new bool[_owner.Length];
            var directions = new List<int>();
            while (filled < target && attempts-- > 0)
            {
                // Pick a head whose exit line is already clear, then grow the
                // body backwards from it (never across that exit line).
                int head = random.Next(_owner.Length);
                if (_owner[head] >= 0) continue;
                directions.Clear();
                for (int d = 0; d < 4; d++) if (RayClear(head, d)) directions.Add(d);
                if (directions.Count == 0) continue;
                int exit = directions[random.Next(directions.Count)];
                int hx = head % columns, hy = head / columns;
                for (int x = hx + Dx[exit], y = hy + Dy[exit]; x >= 0 && y >= 0 && x < columns && y < rows; x += Dx[exit], y += Dy[exit]) blocked[y * columns + x] = true;
                int bx = hx - Dx[exit], by = hy - Dy[exit];
                path.Clear(); path.Add(head); blocked[head] = true;
                if (bx >= 0 && by >= 0 && bx < columns && by < rows && _owner[by * columns + bx] < 0)
                {
                    path.Add(by * columns + bx); blocked[by * columns + bx] = true;
                    int want = 4 + random.Next(random.Next(3) == 0 ? 30 : 14);
                    // Walking backwards from the head, "direction" points away from it.
                    int direction = Opposite(exit), run = 1, runLength = 2 + random.Next(6);
                    while (path.Count < want)
                    {
                        int cell = path[path.Count - 1], x = cell % columns, y = cell / columns;
                        bool clockwise = random.Next(2) == 0;
                        int turnA = Turn(direction, clockwise), turnB = Turn(direction, !clockwise);
                        // Long straight runs of 2-7 cells, then a left or right turn.
                        int[] options = run >= runLength || random.Next(9) == 0
                            ? new[] { turnA, turnB, direction }
                            : new[] { direction, turnA, turnB };
                        int chosen = -1;
                        for (int k = 0; k < options.Length && chosen < 0; k++)
                        {
                            int nd = options[k], nx = x + Dx[nd], ny = y + Dy[nd];
                            if (nx < 0 || ny < 0 || nx >= columns || ny >= rows) continue;
                            int next = ny * columns + nx;
                            if (_owner[next] >= 0 || blocked[next]) continue;
                            chosen = nd;
                        }
                        if (chosen < 0) break;
                        if (chosen != direction) { run = 0; runLength = 2 + random.Next(6); }
                        direction = chosen; run++;
                        int added = (y + Dy[chosen]) * columns + x + Dx[chosen];
                        path.Add(added); blocked[added] = true;
                    }
                }
                for (int i = 0; i < blocked.Length; i++) blocked[i] = false;
                if (path.Count < 2) continue;
                path.Reverse(); // tail -> head
                int id = _paths.Count;
                _paths.Add(path.ToArray());
                _directions.Add(exit);
                foreach (int c in path) _owner[c] = id;
                filled += path.Count;
            }
            if (_paths.Count == 0) throw new InvalidOperationException("No pointers could be placed.");
            _removed = new bool[_paths.Count];
            _marked = new bool[_paths.Count];
            // Each pointer's exit line was clear of every earlier pointer, so
            // removing in reverse placement order always succeeds.
            _witness = new int[_paths.Count];
            for (int i = 0; i < _witness.Length; i++) _witness[i] = _paths.Count - 1 - i;
        }

        private static int Turn(int direction, bool clockwise)
        {
            // left/right turn into up/down and vice versa.
            if (direction < 2) return clockwise ? 2 + direction : 3 - direction;
            return clockwise ? 3 - direction : direction - 2;
        }

        private static int Opposite(int direction) { return direction ^ 1; }

        private bool RayClear(int head, int d)
        {
            int x = head % Columns + Dx[d], y = head / Columns + Dy[d];
            while (x >= 0 && y >= 0 && x < Columns && y < Rows)
            {
                if (_owner[y * Columns + x] >= 0) return false;
                x += Dx[d]; y += Dy[d];
            }
            return true;
        }

        private void Check(int id) { if (id < 0 || id >= _paths.Count) throw new ArgumentOutOfRangeException("id"); }
        public int[] Path(int id) { Check(id); return (int[])_paths[id].Clone(); }
        public int Direction(int id) { Check(id); return _directions[id]; }
        public bool IsRemoved(int id) { Check(id); return _removed[id]; }
        public bool IsMarked(int id) { Check(id); return _marked[id]; }
        public int Head(int id) { Check(id); return _paths[id][_paths[id].Length - 1]; }

        // Remaining pointer covering this cell, or -1.
        public int PointerAt(int cell)
        {
            if (cell < 0 || cell >= _owner.Length) return -1;
            int id = _owner[cell];
            return id >= 0 && !_removed[id] ? id : -1;
        }

        // Cells the head can advance before meeting another remaining pointer;
        // -1 when the line to the edge is clear.
        public int BlockDistance(int id)
        {
            Check(id);
            int head = Head(id), d = _directions[id], steps = 0;
            int x = head % Columns + Dx[d], y = head / Columns + Dy[d];
            while (x >= 0 && y >= 0 && x < Columns && y < Rows)
            {
                int other = _owner[y * Columns + x];
                if (other >= 0 && other != id && !_removed[other]) return steps;
                steps++; x += Dx[d]; y += Dy[d];
            }
            return -1;
        }

        // Cells from the head to just past the board edge.
        public int ExitDistance(int id)
        {
            Check(id);
            int head = Head(id), d = _directions[id];
            int x = head % Columns, y = head / Columns;
            return d == 0 ? x + 1 : d == 1 ? Columns - x : d == 2 ? y + 1 : Rows - y;
        }

        public int Blocker(int id)
        {
            int steps = BlockDistance(id);
            if (steps < 0) return -1;
            int head = Head(id), d = _directions[id];
            int x = head % Columns + Dx[d] * (steps + 1), y = head / Columns + Dy[d] * (steps + 1);
            return _owner[y * Columns + x];
        }

        public bool CanRemove(int id) { Check(id); return !_removed[id] && BlockDistance(id) < 0; }

        public bool Remove(int id)
        {
            if (IsSolved || !CanRemove(id)) return false;
            _removed[id] = true; _order.Add(id);
            return true;
        }

        // A blocked tap marks the pointer (shown red, as recorded).
        public bool Mark(int id)
        {
            Check(id);
            if (_removed[id] || CanRemove(id)) return false;
            _marked[id] = true; return true;
        }

        public int Hint()
        {
            for (int i = _paths.Count - 1; i >= 0; i--) if (CanRemove(i)) return i;
            return -1;
        }

        public int[] InitialSolution() { return (int[])_witness.Clone(); }

        public PointerPathSave Save()
        {
            var marked = new List<int>();
            for (int i = 0; i < _marked.Length; i++) if (_marked[i] && !_removed[i]) marked.Add(i);
            return new PointerPathSave { seed = Seed, columns = Columns, rows = Rows, coverage = Coverage, removed = _order.ToArray(), marked = marked.ToArray() };
        }

        public static PointerPathBoard FromSave(PointerPathSave save)
        {
            if (save == null || save.version != 2 || save.removed == null) throw new ArgumentException("Invalid pointer save.");
            var board = new PointerPathBoard(save.seed, save.columns, save.rows, save.coverage);
            if (save.removed.Length > board.Count) throw new ArgumentException("Too many removed pointers.");
            foreach (int id in save.removed) if (id < 0 || id >= board.Count || !board.Remove(id)) throw new ArgumentException("Illegal pointer transcript.");
            if (save.marked != null)
                foreach (int id in save.marked) if (id >= 0 && id < board.Count && !board._removed[id]) board._marked[id] = true;
            return board;
        }
    }
}
