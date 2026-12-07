using System;
using System.Collections.Generic;
using System.Linq;

namespace PocketArcade
{
    public sealed class SlidingPuzzleBoard
    {
        public const int Size = 4;
        public readonly int[] Tiles = new int[Size * Size];
        public int Moves { get; private set; }
        public int ScrambleSteps { get; private set; }
        private readonly Stack<int[]> _history = new Stack<int[]>();
        public bool CanUndo { get { return _history.Count > 0; } }
        public int EmptyIndex { get { return Array.IndexOf(Tiles, 0); } }
        public bool IsSolved { get { return Tiles.Take(Tiles.Length - 1).Select((value, index) => value == index + 1).All(value => value) && Tiles[Tiles.Length - 1] == 0; } }

        public SlidingPuzzleBoard(int seed) : this(seed, 180) { }

        public SlidingPuzzleBoard(int seed, int scrambleSteps)
        {
            if (scrambleSteps < 1 || scrambleSteps > 10000) throw new ArgumentOutOfRangeException("scrambleSteps");
            ScrambleSteps = scrambleSteps;
            for (var index = 0; index < Tiles.Length - 1; index++) Tiles[index] = index + 1;
            var random = new Random(seed);
            var previousEmpty = -1;
            for (var step = 0; step < scrambleSteps; step++)
            {
                var empty = EmptyIndex;
                var neighbors = Enumerable.Range(0, Tiles.Length).Where(index => CanMove(index) && index != previousEmpty).ToArray();
                var chosen = neighbors[random.Next(neighbors.Length)];
                Tiles[empty] = Tiles[chosen];
                Tiles[chosen] = 0;
                previousEmpty = empty;
            }
            if (IsSolved)
            {
                Tiles[Tiles.Length - 1] = Tiles[Tiles.Length - 2];
                Tiles[Tiles.Length - 2] = 0;
            }
        }

        public bool CanMove(int index)
        {
            if (index < 0 || index >= Tiles.Length || Tiles[index] == 0) return false;
            var empty = EmptyIndex;
            return Math.Abs(index / Size - empty / Size) + Math.Abs(index % Size - empty % Size) == 1;
        }

        public bool Move(int index)
        {
            if (!CanMove(index)) return false;
            _history.Push((int[])Tiles.Clone());
            var empty = EmptyIndex;
            Tiles[empty] = Tiles[index];
            Tiles[index] = 0;
            Moves++;
            return true;
        }

        // Slides every tile between `index` and the gap (same row or column)
        // one step toward the gap as a single move and a single undo step.
        public bool CanSlideLine(int index)
        {
            if (index < 0 || index >= Tiles.Length || Tiles[index] == 0) return false;
            var empty = EmptyIndex;
            return index / Size == empty / Size || index % Size == empty % Size;
        }

        public int SlideLine(int index)
        {
            if (!CanSlideLine(index)) return 0;
            _history.Push((int[])Tiles.Clone());
            var empty = EmptyIndex;
            int step = index / Size == empty / Size ? (index > empty ? 1 : -1) : (index > empty ? Size : -Size);
            int count = 0;
            while (empty != index) { Tiles[empty] = Tiles[empty + step]; empty += step; count++; }
            Tiles[index] = 0;
            Moves++;
            return count;
        }

        public bool Undo()
        {
            if (!CanUndo) return false;
            _history.Pop().CopyTo(Tiles, 0);
            Moves--;
            return true;
        }

        public void Restore(int[] tiles, int moves)
        {
            if (tiles == null || tiles.Length != Tiles.Length || !tiles.OrderBy(value => value).SequenceEqual(Enumerable.Range(0, Tiles.Length)))
                throw new ArgumentException("Invalid sliding puzzle tiles.");
            var inversions = 0;
            for (var first = 0; first < tiles.Length; first++)
            for (var second = first + 1; second < tiles.Length; second++)
                if (tiles[first] != 0 && tiles[second] != 0 && tiles[first] > tiles[second]) inversions++;
            var rowFromBottom = Size - Array.IndexOf(tiles, 0) / Size;
            if ((inversions + rowFromBottom) % 2 != 1) throw new ArgumentException("Unsolvable sliding puzzle state.");
            tiles.CopyTo(Tiles, 0);
            Moves = Math.Max(0, moves);
            _history.Clear();
        }
    }

    public sealed class MemoryBoard
    {
        public readonly int[] Cards;
        public readonly bool[] Matched;
        public int PairCount { get { return Cards.Length / 2; } }
        public int First { get; private set; }
        public int Second { get; private set; }
        public int Turns { get; private set; }
        public bool PendingMismatch { get { return Second >= 0; } }
        public bool IsSolved { get { return Matched.All(value => value); } }
        public int Pairs { get { return Matched.Count(value => value) / 2; } }

        public MemoryBoard(int seed) : this(seed, 8) { }

        public MemoryBoard(int seed, int pairCount)
        {
            if (pairCount < 1 || pairCount > 24) throw new ArgumentOutOfRangeException("pairCount");
            Cards = new int[pairCount * 2];
            Matched = new bool[Cards.Length];
            First = Second = -1;
            for (var index = 0; index < Cards.Length; index++) Cards[index] = index / 2 + 1;
            var random = new Random(seed);
            for (var index = Cards.Length - 1; index > 0; index--)
            {
                var other = random.Next(index + 1);
                var temporary = Cards[index];
                Cards[index] = Cards[other];
                Cards[other] = temporary;
            }
        }

        public bool IsVisible(int index) { return Matched[index] || First == index || Second == index; }

        public bool Reveal(int index)
        {
            if (index < 0 || index >= Cards.Length || Matched[index] || First == index || PendingMismatch) return false;
            if (First < 0) { First = index; return true; }
            Turns++;
            if (Cards[First] == Cards[index])
            {
                Matched[First] = Matched[index] = true;
                First = -1;
            }
            else Second = index;
            return true;
        }

        public void ResolveMismatch() { if (PendingMismatch) First = Second = -1; }

        public void Restore(int[] cards, bool[] matched, int turns)
        {
            if (cards == null || cards.Length != Cards.Length || matched == null || matched.Length != Cards.Length ||
                !cards.OrderBy(value => value).SequenceEqual(Enumerable.Range(0, Cards.Length).Select(value => value / 2 + 1)))
                throw new ArgumentException("Invalid memory board.");
            for (var value = 1; value <= PairCount; value++)
                if (cards.Select((card,index) => card == value && matched[index] ? 1 : 0).Sum() % 2 != 0)
                    throw new ArgumentException("Matched cards are not complete pairs.");
            cards.CopyTo(Cards,0);
            matched.CopyTo(Matched,0);
            Turns = Math.Max(0,turns);
            First = Second = -1;
        }
    }
}
