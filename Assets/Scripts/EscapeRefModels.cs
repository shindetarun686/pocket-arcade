using System;
using System.Collections.Generic;

namespace PocketArcade
{
    // Recorded-style Escape (Traffic) rules, independent implementation (C# 5).
    // The board size changes per level (recorded: 5 x 6 at Medium level 4, 5 x 5
    // at level 5); vehicles are 2 or 3 cells long, bushes are fixed 1-cell
    // obstacles. Vehicle 0 is the red target; the exit is on the right edge of
    // its row. A slide may cover several cells and counts as one move.
    public sealed class EscapeRefVehicle
    {
        public int X, Y, Length, Kind, Style;
        public bool Horizontal;
        public EscapeRefVehicle Clone()
        {
            var v = new EscapeRefVehicle();
            v.X = X; v.Y = Y; v.Length = Length; v.Kind = Kind; v.Style = Style; v.Horizontal = Horizontal;
            return v;
        }
        public bool Covers(int x, int y)
        {
            return Horizontal ? y == Y && x >= X && x < X + Length : x == X && y >= Y && y < Y + Length;
        }
    }

    [Serializable] public sealed class EscapeRefSave
    {
        public int version = 2, tier, level, width, height, moves, hints;
        public int[] vehicles; // x, y, length, horizontal, kind, style per vehicle
        public int[] start;    // x, y per vehicle at level start
        public bool escaped;
    }

    public sealed class EscapeRefBoard
    {
        public const int KindTarget = 0, KindCar = 1, KindTruck = 2, KindLong = 3, KindBush = 4;
        public const int FreeHints = 1;
        private readonly List<EscapeRefVehicle> _vehicles = new List<EscapeRefVehicle>();
        private readonly Stack<int[]> _undo = new Stack<int[]>();
        private int[] _start;

        public int Width { get; private set; }
        public int Height { get; private set; }
        public int Tier { get; private set; }
        public int Level { get; private set; }
        public int Moves { get; private set; }
        public int Hints { get; set; }
        public bool IsSolved { get; private set; }
        public bool CanUndo { get { return _undo.Count > 0 && !IsSolved; } }
        public int Count { get { return _vehicles.Count; } }
        public int ExitRow { get { return _vehicles[0].Y; } }
        public EscapeRefVehicle Vehicle(int index) { return _vehicles[index]; }

        private EscapeRefBoard(int width, int height, int tier, int level)
        {
            Width = width; Height = height; Tier = tier; Level = level; Hints = FreeHints;
        }

        public static EscapeRefVehicle MakeVehicle(int x, int y, int length, bool horizontal, int kind, int style)
        {
            var v = new EscapeRefVehicle();
            v.X = x; v.Y = y; v.Length = length; v.Horizontal = horizontal; v.Kind = kind; v.Style = style;
            return v;
        }

        public int OccupantAt(int x, int y)
        {
            for (int i = 0; i < _vehicles.Count; i++) if (_vehicles[i].Covers(x, y)) return i;
            return -1;
        }

        // Free cells in direction dir (-1 left/up, +1 right/down).
        public int Reach(int index, int dir)
        {
            if (index < 0 || index >= _vehicles.Count || IsSolved) return 0;
            var v = _vehicles[index];
            if (v.Kind == KindBush) return 0;
            int count = 0;
            while (true)
            {
                int step = count + 1;
                int x = v.Horizontal ? (dir > 0 ? v.X + v.Length - 1 + step : v.X - step) : v.X;
                int y = v.Horizontal ? v.Y : (dir > 0 ? v.Y + v.Length - 1 + step : v.Y - step);
                if (x < 0 || y < 0 || x >= Width || y >= Height || OccupantAt(x, y) >= 0) break;
                count++;
            }
            return count;
        }

        public bool Move(int index, int delta)
        {
            if (delta == 0 || index < 0 || index >= _vehicles.Count || IsSolved) return false;
            if (Math.Abs(delta) > Reach(index, Math.Sign(delta))) return false;
            _undo.Push(Positions());
            var v = _vehicles[index];
            if (v.Horizontal) v.X += delta; else v.Y += delta;
            Moves++;
            if (index == 0 && v.X + v.Length == Width) IsSolved = true;
            return true;
        }

        public bool Undo()
        {
            if (!CanUndo) return false;
            ApplyPositions(_undo.Pop());
            Moves = Math.Max(0, Moves - 1);
            return true;
        }

        public void Restart()
        {
            ApplyPositions(_start); _undo.Clear(); Moves = 0; IsSolved = false;
        }

        public bool AtStart
        {
            get { var p = Positions(); for (int i = 0; i < p.Length; i++) if (p[i] != _start[i]) return false; return true; }
        }

        private int[] Positions()
        {
            var p = new int[_vehicles.Count * 2];
            for (int i = 0; i < _vehicles.Count; i++) { p[i * 2] = _vehicles[i].X; p[i * 2 + 1] = _vehicles[i].Y; }
            return p;
        }

        private void ApplyPositions(int[] p)
        {
            for (int i = 0; i < _vehicles.Count; i++) { _vehicles[i].X = p[i * 2]; _vehicles[i].Y = p[i * 2 + 1]; }
        }

        // ---------------- Solver (multi-cell slides; exit counts as a move) ----------------
        private sealed class Space
        {
            public int Width, Height;
            public List<EscapeRefVehicle> Vehicles;
            public int[] Movable; // vehicle indexes that can move
            public bool[] Fixed;  // cells blocked by bushes

            public Space(int width, int height, List<EscapeRefVehicle> vehicles)
            {
                Width = width; Height = height; Vehicles = vehicles;
                var movable = new List<int>(); Fixed = new bool[width * height];
                for (int i = 0; i < vehicles.Count; i++)
                {
                    if (vehicles[i].Kind == KindBush) { Fixed[vehicles[i].Y * width + vehicles[i].X] = true; continue; }
                    movable.Add(i);
                }
                Movable = movable.ToArray();
            }

            public long Encode(int[] coords)
            {
                long key = 0;
                for (int i = 0; i < coords.Length; i++) key |= (long)coords[i] << (3 * i);
                return key;
            }

            public int[] Decode(long key)
            {
                var coords = new int[Movable.Length];
                for (int i = 0; i < coords.Length; i++) coords[i] = (int)((key >> (3 * i)) & 7);
                return coords;
            }

            public int[] Current()
            {
                var coords = new int[Movable.Length];
                for (int i = 0; i < Movable.Length; i++) { var v = Vehicles[Movable[i]]; coords[i] = v.Horizontal ? v.X : v.Y; }
                return coords;
            }

            public bool[] Grid(int[] coords)
            {
                var grid = (bool[])Fixed.Clone();
                for (int i = 0; i < Movable.Length; i++)
                {
                    var v = Vehicles[Movable[i]];
                    for (int n = 0; n < v.Length; n++)
                    {
                        int x = v.Horizontal ? coords[i] + n : v.X, y = v.Horizontal ? v.Y : coords[i] + n;
                        grid[y * Width + x] = true;
                    }
                }
                return grid;
            }

            // Target (movable slot 0) can drive straight out.
            public bool Free(int[] coords, bool[] grid)
            {
                var t = Vehicles[Movable[0]];
                for (int x = coords[0] + t.Length; x < Width; x++) if (grid[t.Y * Width + x]) return false;
                return true;
            }

            public void Neighbours(int[] coords, List<long> output, List<int> slot, List<int> delta)
            {
                output.Clear(); if (slot != null) { slot.Clear(); delta.Clear(); }
                var grid = Grid(coords);
                for (int i = 0; i < Movable.Length; i++)
                {
                    var v = Vehicles[Movable[i]];
                    int size = v.Horizontal ? Width : Height;
                    for (int dir = -1; dir <= 1; dir += 2)
                    {
                        for (int d = 1; d < size; d++)
                        {
                            int lead = dir > 0 ? coords[i] + v.Length - 1 + d : coords[i] - d;
                            if (lead < 0 || lead >= size) break;
                            int x = v.Horizontal ? lead : v.X, y = v.Horizontal ? v.Y : lead;
                            if (grid[y * Width + x]) break;
                            int old = coords[i]; coords[i] = old + dir * d;
                            output.Add(Encode(coords));
                            coords[i] = old;
                            if (slot != null) { slot.Add(i); delta.Add(dir * d); }
                        }
                    }
                }
            }
        }

        // Moves left including the final exit (0 when solved, -1 unsolvable).
        public int SolutionLength(int cap)
        {
            if (IsSolved) return 0;
            int[] first; return Search(cap, out first);
        }

        // Next move of a shortest solution: {vehicle, delta}, or null.
        public int[] Hint(int cap)
        {
            if (IsSolved) return null;
            int[] first; int length = Search(cap, out first);
            return length < 0 ? null : first;
        }

        private int Search(int cap, out int[] first)
        {
            first = null;
            var space = new Space(Width, Height, _vehicles);
            var start = space.Current();
            var startGrid = space.Grid(start);
            var target = _vehicles[space.Movable[0]];
            if (space.Free(start, startGrid)) { first = new[] { space.Movable[0], Width - target.Length - start[0] }; return 1; }
            var startKey = space.Encode(start);
            var parent = new Dictionary<long, long>(); var firstMove = new Dictionary<long, int[]>();
            parent[startKey] = startKey;
            var queue = new Queue<long>(); queue.Enqueue(startKey);
            var depth = new Dictionary<long, int>(); depth[startKey] = 0;
            var next = new List<long>(); var slots = new List<int>(); var deltas = new List<int>();
            while (queue.Count > 0)
            {
                long key = queue.Dequeue();
                var coords = space.Decode(key);
                space.Neighbours(coords, next, slots, deltas);
                for (int n = 0; n < next.Count; n++)
                {
                    long k = next[n];
                    if (parent.ContainsKey(k)) continue;
                    parent[k] = key; depth[k] = depth[key] + 1;
                    firstMove[k] = key == startKey ? new[] { space.Movable[slots[n]], deltas[n] } : firstMove[key];
                    var c = space.Decode(k);
                    if (space.Free(c, space.Grid(c))) { first = firstMove[k]; return depth[k] + 1; }
                    if (parent.Count > cap) return -1;
                    queue.Enqueue(k);
                }
            }
            return -1;
        }

        // ---------------- Generation ----------------
        private static readonly int[] TierWidth = { 5, 5, 6, 6, 6 };
        private static readonly int[] TierMinVehicles = { 4, 5, 6, 7, 8 };
        private static readonly int[] TierMaxVehicles = { 5, 7, 8, 9, 10 };
        private static readonly int[] TierMinMoves = { 3, 5, 7, 9, 10 };
        public const int StyleCount = 6;

        public static int HeightFor(int tier, int level)
        {
            tier = Math.Max(0, Math.Min(4, tier));
            if (tier == 0) return 5;
            if (tier == 1) return level % 2 == 0 ? 6 : 5;
            if (tier == 4) return level % 2 == 0 ? 7 : 6;
            return 6;
        }

        public static EscapeRefBoard Create(int tier, int level, int seed)
        {
            tier = Math.Max(0, Math.Min(4, tier)); level = Math.Max(1, level);
            if (tier == 1 && (level == 4 || level == 5)) return Recorded(level);
            int width = TierWidth[tier], height = HeightFor(tier, level), row = (height - 1) / 2;
            var random = new Random(seed);
            List<EscapeRefVehicle> best = null; int bestMoves = -1;
            for (int attempt = 0; attempt < 24; attempt++)
            {
                var layout = RandomLayout(random, tier, width, height, row);
                if (layout == null) continue;
                int moves;
                var hardest = Hardest(width, height, layout, 4500, out moves);
                if (hardest == null || moves <= bestMoves) continue;
                best = hardest; bestMoves = moves;
                if (bestMoves >= TierMinMoves[tier]) break;
            }
            if (best == null) best = Fallback(width, height, row);
            var board = new EscapeRefBoard(width, height, tier, level);
            board._vehicles.AddRange(best);
            board._start = board.Positions();
            return board;
        }

        // Recorded Medium levels (Screen recording 2026-11-24 3.24.34 PM).
        public static EscapeRefBoard Recorded(int level)
        {
            var board = new EscapeRefBoard(5, level == 4 ? 6 : 5, 1, level);
            if (level == 4)
            {
                board._vehicles.Add(MakeVehicle(0, 2, 2, true, KindTarget, 0));
                board._vehicles.Add(MakeVehicle(2, 1, 2, false, KindCar, 0));
                board._vehicles.Add(MakeVehicle(4, 2, 3, false, KindLong, 2));
                board._vehicles.Add(MakeVehicle(2, 4, 2, false, KindCar, 0));
                board._vehicles.Add(MakeVehicle(3, 5, 2, true, KindCar, 0));
            }
            else
            {
                board._vehicles.Add(MakeVehicle(1, 2, 2, true, KindTarget, 0));
                board._vehicles.Add(MakeVehicle(2, 0, 2, false, KindCar, 1));
                board._vehicles.Add(MakeVehicle(3, 0, 2, true, KindTruck, 3));
                board._vehicles.Add(MakeVehicle(3, 1, 2, false, KindCar, 1));
                board._vehicles.Add(MakeVehicle(3, 3, 2, false, KindCar, 0));
                board._vehicles.Add(MakeVehicle(2, 4, 1, true, KindBush, 0));
            }
            board._start = board.Positions();
            return board;
        }

        private static List<EscapeRefVehicle> Fallback(int width, int height, int row)
        {
            var list = new List<EscapeRefVehicle>();
            list.Add(MakeVehicle(0, row, 2, true, KindTarget, 0));
            list.Add(MakeVehicle(width - 2, row - 1, 2, false, KindCar, 0));
            list.Add(MakeVehicle(width - 3, row + 1, 2, false, KindCar, 1));
            list.Add(MakeVehicle(width - 2, row + 1, 2, true, KindCar, 2));
            return list;
        }

        private static List<EscapeRefVehicle> RandomLayout(Random random, int tier, int width, int height, int row)
        {
            var list = new List<EscapeRefVehicle>();
            var grid = new bool[width * height];
            int tx = random.Next(0, Math.Max(1, width - 3));
            list.Add(MakeVehicle(tx, row, 2, true, KindTarget, 0));
            grid[row * width + tx] = grid[row * width + tx + 1] = true;
            int wanted = random.Next(TierMinVehicles[tier], TierMaxVehicles[tier] + 1);
            bool bushPlaced = false;
            for (int tries = 0; tries < 200 && list.Count - 1 < wanted; tries++)
            {
                int kind, length;
                int roll = random.Next(100);
                if (tier >= 1 && !bushPlaced && roll < 10) { kind = KindBush; length = 1; }
                else if (roll < 34) { kind = KindLong; length = 3; }
                else if (roll < 52) { kind = KindTruck; length = 2; }
                else { kind = KindCar; length = 2; }
                bool horizontal = kind != KindBush && random.Next(2) == 0;
                int maxX = horizontal ? width - length : width - 1, maxY = horizontal ? height - 1 : height - length;
                if (maxX < 0 || maxY < 0) continue;
                int x = random.Next(0, maxX + 1), y = random.Next(0, maxY + 1);
                if (horizontal && y == row) continue;           // nothing else may run along the exit row
                if (kind == KindBush && y == row && x > tx) continue; // a bush in the exit lane is unsolvable
                bool clear = true;
                for (int n = 0; n < length && clear; n++)
                {
                    int cx = horizontal ? x + n : x, cy = horizontal ? y : y + n;
                    if (grid[cy * width + cx]) clear = false;
                }
                if (!clear) continue;
                for (int n = 0; n < length; n++) grid[(horizontal ? y : y + n) * width + (horizontal ? x + n : x)] = true;
                list.Add(MakeVehicle(x, y, length, horizontal, kind, random.Next(StyleCount)));
                if (kind == KindBush) bushPlaced = true;
            }
            return list.Count >= 3 ? list : null;
        }

        // Explores every reachable state and returns the one farthest from an
        // escape (moves including the final exit), or null if none escapes.
        private static List<EscapeRefVehicle> Hardest(int width, int height, List<EscapeRefVehicle> layout, int cap, out int moves)
        {
            moves = -1;
            var space = new Space(width, height, layout);
            var states = new List<long>(); var index = new Dictionary<long, int>();
            long startKey = space.Encode(space.Current());
            states.Add(startKey); index[startKey] = 0;
            var next = new List<long>();
            for (int i = 0; i < states.Count; i++)
            {
                space.Neighbours(space.Decode(states[i]), next, null, null);
                foreach (long k in next)
                {
                    if (index.ContainsKey(k)) continue;
                    index[k] = states.Count; states.Add(k);
                    if (states.Count > cap) return null;
                }
            }
            var distance = new int[states.Count];
            var queue = new Queue<int>();
            for (int i = 0; i < states.Count; i++)
            {
                var c = space.Decode(states[i]);
                if (space.Free(c, space.Grid(c))) { distance[i] = 1; queue.Enqueue(i); } else distance[i] = 0;
            }
            if (queue.Count == 0) return null;
            int far = queue.Peek();
            while (queue.Count > 0)
            {
                int i = queue.Dequeue();
                if (distance[i] > distance[far]) far = i;
                space.Neighbours(space.Decode(states[i]), next, null, null);
                foreach (long k in next)
                {
                    int j = index[k];
                    if (distance[j] != 0) continue;
                    distance[j] = distance[i] + 1; queue.Enqueue(j);
                }
            }
            moves = distance[far];
            if (moves < 2) return null;
            var coords = space.Decode(states[far]);
            var result = new List<EscapeRefVehicle>();
            foreach (var v in layout) result.Add(v.Clone());
            for (int i = 0; i < space.Movable.Length; i++)
            {
                var v = result[space.Movable[i]];
                if (v.Horizontal) v.X = coords[i]; else v.Y = coords[i];
            }
            return result;
        }

        // ---------------- Saves ----------------
        public EscapeRefSave Save()
        {
            var save = new EscapeRefSave();
            save.tier = Tier; save.level = Level; save.width = Width; save.height = Height; save.moves = Moves; save.hints = Hints;
            save.escaped = IsSolved;
            save.vehicles = new int[_vehicles.Count * 6];
            for (int i = 0; i < _vehicles.Count; i++)
            {
                var v = _vehicles[i];
                save.vehicles[i * 6] = v.X; save.vehicles[i * 6 + 1] = v.Y; save.vehicles[i * 6 + 2] = v.Length;
                save.vehicles[i * 6 + 3] = v.Horizontal ? 1 : 0; save.vehicles[i * 6 + 4] = v.Kind; save.vehicles[i * 6 + 5] = v.Style;
            }
            save.start = (int[])_start.Clone();
            return save;
        }

        public static EscapeRefBoard FromSave(EscapeRefSave save)
        {
            if (save == null || save.version != 2) throw new ArgumentException("Invalid Escape save.");
            if (save.width < 4 || save.width > 7 || save.height < 4 || save.height > 7) throw new ArgumentException("Invalid Escape size.");
            if (save.vehicles == null || save.vehicles.Length < 12 || save.vehicles.Length % 6 != 0) throw new ArgumentException("Invalid Escape vehicles.");
            int count = save.vehicles.Length / 6;
            if (save.start == null || save.start.Length != count * 2) throw new ArgumentException("Invalid Escape start.");
            var board = new EscapeRefBoard(save.width, save.height, Math.Max(0, Math.Min(4, save.tier)), Math.Max(1, save.level));
            for (int i = 0; i < count; i++)
            {
                int length = save.vehicles[i * 6 + 2], kind = save.vehicles[i * 6 + 4];
                if (length < 1 || length > 3 || kind < 0 || kind > KindBush || (i == 0) != (kind == KindTarget)) throw new ArgumentException("Invalid Escape vehicle.");
                board._vehicles.Add(MakeVehicle(save.vehicles[i * 6], save.vehicles[i * 6 + 1], length, save.vehicles[i * 6 + 3] != 0, kind, save.vehicles[i * 6 + 5]));
            }
            if (!board._vehicles[0].Horizontal) throw new ArgumentException("Target must be horizontal.");
            board._start = (int[])save.start.Clone();
            if (!board.Consistent()) throw new ArgumentException("Overlapping Escape vehicles.");
            var current = board.Positions();
            board.ApplyPositions(board._start);
            bool startOk = board.Consistent();
            board.ApplyPositions(current);
            if (!startOk) throw new ArgumentException("Overlapping Escape start.");
            board.Moves = Math.Max(0, save.moves); board.Hints = Math.Max(0, save.hints);
            board.IsSolved = save.escaped && board._vehicles[0].X + board._vehicles[0].Length == board.Width;
            return board;
        }

        private bool Consistent()
        {
            var grid = new bool[Width * Height];
            foreach (var v in _vehicles)
                for (int n = 0; n < v.Length; n++)
                {
                    int x = v.Horizontal ? v.X + n : v.X, y = v.Horizontal ? v.Y : v.Y + n;
                    if (x < 0 || y < 0 || x >= Width || y >= Height || grid[y * Width + x]) return false;
                    grid[y * Width + x] = true;
                }
            return true;
        }
    }
}
