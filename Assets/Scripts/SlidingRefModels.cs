using System;
using System.Collections.Generic;

namespace PocketArcade
{
    // Sliding Puzzle with the original app's per-difficulty board sizes. The
    // APK tutorial (60_SLIDINGPUZZLE_TUTORIAL, TextStep01) states "Easy (8
    // tiles), Medium (15 tiles), or Hard (24 tiles)", so Easy is 3 x 3,
    // Medium 4 x 4 (recorded) and Hard 5 x 5. The two extra approved tiers use
    // independently chosen 6 x 6 and 7 x 7 boards. Solved order is 1..n*n-1
    // with the gap at the bottom right (TextStep04). Tapping a tile in the
    // gap's row or column slides the tiles between them as one move.
    // Kept to C# 5 (compiled by Windows PowerShell in the model tests).
    [Serializable]
    public sealed class SlidingRefSave
    {
        public int version = 2;
        public int tier;
        public int size;
        public int seed;
        public int moves;
        public int[] tiles;
    }

    public sealed class SlidingRefBoard
    {
        public static readonly int[] TierSizes = { 3, 4, 5, 6, 7 };
        private int[] _tiles;
        private readonly Stack<int[]> _history = new Stack<int[]>();
        private int _size, _tier, _seed, _moves;

        public int Size { get { return _size; } }
        public int Tier { get { return _tier; } }
        public int Seed { get { return _seed; } }
        public int Moves { get { return _moves; } }
        public int Count { get { return _size * _size; } }
        public bool CanUndo { get { return _history.Count > 0; } }
        public int EmptyIndex { get { return Array.IndexOf(_tiles, 0); } }
        public int Tile(int index) { return _tiles[index]; }
        public int[] Tiles { get { return (int[])_tiles.Clone(); } }

        public bool IsSolved
        {
            get
            {
                for (int i = 0; i < _tiles.Length - 1; i++) if (_tiles[i] != i + 1) return false;
                return _tiles[_tiles.Length - 1] == 0;
            }
        }

        private SlidingRefBoard() { }

        public static SlidingRefBoard Create(int seed, int tier)
        {
            if (tier < 0 || tier >= TierSizes.Length) throw new ArgumentException("Unknown sliding tier.");
            var board = new SlidingRefBoard();
            board._tier = tier; board._size = TierSizes[tier]; board._seed = seed;
            int n = board._size;
            board._tiles = new int[n * n];
            for (int i = 0; i < n * n - 1; i++) board._tiles[i] = i + 1;
            // Random walk of the gap (never straight back), long enough to mix
            // the board; the result is always solvable.
            var random = new Random(seed);
            int empty = n * n - 1, previous = -1, steps = n * n * 40 + random.Next(n * n);
            var options = new List<int>(4);
            for (int step = 0; step < steps; step++)
            {
                options.Clear();
                int r = empty / n, c = empty % n;
                if (r > 0) options.Add(empty - n);
                if (r < n - 1) options.Add(empty + n);
                if (c > 0) options.Add(empty - 1);
                if (c < n - 1) options.Add(empty + 1);
                options.Remove(previous);
                int chosen = options[random.Next(options.Count)];
                board._tiles[empty] = board._tiles[chosen]; board._tiles[chosen] = 0;
                previous = empty; empty = chosen;
            }
            if (board.IsSolved)
            {
                // Never hand out a solved board: move the last tile into the gap.
                board._tiles[n * n - 1] = board._tiles[n * n - 2]; board._tiles[n * n - 2] = 0;
            }
            return board;
        }

        public bool CanSlide(int index)
        {
            if (index < 0 || index >= _tiles.Length || _tiles[index] == 0) return false;
            int empty = EmptyIndex;
            return index / _size == empty / _size || index % _size == empty % _size;
        }

        // Slides every tile between `index` and the gap one step toward the
        // gap. Returns the number of tiles moved (0 when not allowed).
        public int Slide(int index)
        {
            if (!CanSlide(index)) return 0;
            _history.Push((int[])_tiles.Clone());
            int empty = EmptyIndex;
            int step = index / _size == empty / _size ? (index > empty ? 1 : -1) : (index > empty ? _size : -_size);
            int count = 0;
            while (empty != index) { _tiles[empty] = _tiles[empty + step]; empty += step; count++; }
            _tiles[index] = 0;
            _moves++;
            return count;
        }

        public bool Undo()
        {
            if (_history.Count == 0) return false;
            _tiles = _history.Pop();
            _moves = Math.Max(0, _moves - 1);
            return true;
        }

        public static bool IsSolvable(int[] tiles, int size)
        {
            if (tiles == null || size < 2 || tiles.Length != size * size) return false;
            var seen = new bool[tiles.Length];
            foreach (int value in tiles)
            {
                if (value < 0 || value >= tiles.Length || seen[value]) return false;
                seen[value] = true;
            }
            int inversions = 0;
            for (int a = 0; a < tiles.Length; a++)
                for (int b = a + 1; b < tiles.Length; b++)
                    if (tiles[a] != 0 && tiles[b] != 0 && tiles[a] > tiles[b]) inversions++;
            if (size % 2 == 1) return inversions % 2 == 0;
            int rowFromBottom = size - Array.IndexOf(tiles, 0) / size;
            return (inversions + rowFromBottom) % 2 == 1;
        }

        public SlidingRefSave Save()
        {
            var save = new SlidingRefSave();
            save.tier = _tier; save.size = _size; save.seed = _seed; save.moves = _moves; save.tiles = (int[])_tiles.Clone();
            return save;
        }

        public static SlidingRefBoard FromSave(SlidingRefSave save)
        {
            if (save == null || save.version != 2 || save.tier < 0 || save.tier >= TierSizes.Length || save.size != TierSizes[save.tier])
                throw new ArgumentException("Invalid sliding save.");
            if (!IsSolvable(save.tiles, save.size)) throw new ArgumentException("Unsolvable or malformed sliding tiles.");
            var board = new SlidingRefBoard();
            board._tier = save.tier; board._size = save.size; board._seed = save.seed;
            board._moves = Math.Max(0, save.moves); board._tiles = (int[])save.tiles.Clone();
            return board;
        }
    }
}
