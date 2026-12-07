using System;
using System.Collections.Generic;

namespace PocketArcade
{
    // NUMBER CONNECT (83_2248) rules, independently implemented from the original
    // APK evidence (UIReview/apk-ui-analysis-20261125/83_2248.md): 5 columns and
    // 8 / 7 / 6 / 5 rows for Easy / Medium / Hard / Extra Hard (serialized
    // Z248Controller settings; Ultra Hard reuses 5); drag through neighbouring
    // blocks in any of the eight directions, starting with a matching pair and
    // then the same number or its double; releasing merges the chain into its
    // last block. The merged value (sum rounded up to a power of two), spawn
    // weights, scoring and small-number elimination thresholds are our design.
    // Written for C# 5. Cells hold powers of two (value = 2^power); index =
    // row * Columns + col, row 0 at the top.
    [Serializable]
    public sealed class NumberConnectRefSave
    {
        public int version = 2;
        public int tier;
        public int columns;
        public int rows;
        public int score;
        public int minPower;
        public int highPower;
        public int undos;
        public int merges;
        public int rng;
        public int reached2048;
        public int[] cells;
    }

    public sealed class NumberConnectRefResult
    {
        public int[] Path = new int[0];      // chain cells, in order (before gravity)
        public int ResultCell;               // last chain cell (before gravity)
        public int ResultPower;
        public int Points;
        public int[] FallFrom = new int[0], FallTo = new int[0];
        public int[] Spawned = new int[0];   // cells filled with new blocks (after gravity)
        public int[] Eliminated = new int[0];
        public int EliminatedBelowPower;
        public bool NewHigh, Reached2048;
    }

    public sealed class NumberConnectRefBoard
    {
        public const int Columns = 5;
        public const int UndosPerGame = 3;
        public const int WinPower = 11; // serialized winScore 2048
        private static readonly int[] RowsForTier = { 8, 7, 6, 5, 5 };     // [D] easy/medium/hard/extraHard settings
        private static readonly int[] SpawnSpan = { 3, 3, 4, 4, 5 };       // designed
        private static readonly int[] EliminateGap = { 10, 10, 10, 9, 9 }; // designed

        public readonly int Tier, Rows;
        public int[] Cells;
        public int Score, MinPower, HighPower, UndosLeft, Merges;
        public bool Reached2048;
        public readonly List<int> Path = new List<int>();
        private uint _rng;
        private readonly List<int[]> _history = new List<int[]>();

        public NumberConnectRefBoard(int seed, int tier)
        {
            if (tier < 0 || tier > 4) throw new ArgumentException("Bad tier.");
            Tier = tier; Rows = RowsForTier[tier];
            Cells = new int[Columns * Rows];
            _rng = (uint)seed; if (_rng == 0) _rng = 0x2545F491u;
            MinPower = 1; HighPower = 1; UndosLeft = UndosPerGame;
            int guard = 0;
            do { for (int i = 0; i < Cells.Length; i++) Cells[i] = Spawn(); } while (!HasMoves && guard++ < 50);
            HighPower = MaxPower();
        }

        public static int Value(int power) { return power <= 0 ? 0 : 1 << power; }
        public bool CanUndo { get { return _history.Count > 0 && UndosLeft > 0; } }
        public int Last { get { return Path.Count == 0 ? -1 : Path[Path.Count - 1]; } }

        private uint Next()
        {
            uint x = _rng; x ^= x << 13; x ^= x >> 17; x ^= x << 5; _rng = x == 0 ? 0x2545F491u : x; return _rng;
        }

        private int Spawn()
        {
            int span = SpawnSpan[Tier];
            if (HighPower >= MinPower + 7) span++;
            int total = 0;
            for (int k = 0; k < span; k++) total += span - k;
            int roll = (int)(Next() % (uint)total);
            for (int k = 0; k < span; k++) { roll -= span - k; if (roll < 0) return MinPower + k; }
            return MinPower;
        }

        private int MaxPower()
        {
            int m = 0;
            foreach (int p in Cells) if (p > m) m = p;
            return m;
        }

        public bool Adjacent(int a, int b)
        {
            if (a < 0 || b < 0 || a >= Cells.Length || b >= Cells.Length || a == b) return false;
            int dx = Math.Abs(a % Columns - b % Columns), dy = Math.Abs(a / Columns - b / Columns);
            return dx <= 1 && dy <= 1;
        }

        public bool HasMoves
        {
            get
            {
                for (int i = 0; i < Cells.Length; i++)
                    for (int j = i + 1; j < Cells.Length; j++)
                        if (Cells[i] > 0 && Cells[i] == Cells[j] && Adjacent(i, j)) return true;
                return false;
            }
        }

        // Value the chain would merge into: the sum rounded up to a power of two.
        public static int ChainPower(IList<int> powers)
        {
            long sum = 0;
            foreach (int p in powers) sum += 1L << p;
            int r = 0;
            while ((1L << r) < sum) r++;
            return r;
        }

        public int PreviewPower
        {
            get
            {
                if (Path.Count < 2) return 0;
                var powers = new List<int>();
                foreach (int i in Path) powers.Add(Cells[i]);
                return ChainPower(powers);
            }
        }

        public bool CanExtendTo(int cell)
        {
            if (Path.Count == 0 || cell < 0 || cell >= Cells.Length || Path.Contains(cell) || !Adjacent(Last, cell)) return false;
            int last = Cells[Last], value = Cells[cell];
            if (Path.Count == 1) return value == last;
            return value == last || value == last + 1;
        }

        public bool Begin(int cell)
        {
            Path.Clear();
            if (cell < 0 || cell >= Cells.Length || Cells[cell] <= 0) return false;
            Path.Add(cell); return true;
        }

        // Extend the chain, or step back when the previous chain cell is entered.
        public bool Extend(int cell)
        {
            if (Path.Count >= 2 && cell == Path[Path.Count - 2]) { Path.RemoveAt(Path.Count - 1); return true; }
            if (!CanExtendTo(cell)) return false;
            Path.Add(cell); return true;
        }

        public void Cancel() { Path.Clear(); }

        private int[] Snapshot()
        {
            var s = new int[Cells.Length + 6];
            s[0] = Score; s[1] = MinPower; s[2] = HighPower; s[3] = (int)_rng; s[4] = Merges; s[5] = Reached2048 ? 1 : 0;
            Array.Copy(Cells, 0, s, 6, Cells.Length);
            return s;
        }

        public NumberConnectRefResult Commit()
        {
            if (Path.Count < 2) { Path.Clear(); return null; }
            _history.Add(Snapshot()); if (_history.Count > 30) _history.RemoveAt(0);
            var result = new NumberConnectRefResult();
            var powers = new List<int>();
            foreach (int i in Path) powers.Add(Cells[i]);
            int power = ChainPower(powers), end = Last;
            result.Path = Path.ToArray(); result.ResultCell = end; result.ResultPower = power;
            foreach (int i in Path) Cells[i] = 0;
            Cells[end] = power;
            result.Points = Value(power);
            Score += result.Points; Merges++;
            if (power > HighPower) { HighPower = power; result.NewHigh = true; }
            if (!Reached2048 && power >= WinPower) { Reached2048 = true; result.Reached2048 = true; }
            Path.Clear();
            var gone = new List<int>();
            while (HighPower - MinPower >= EliminateGap[Tier])
            {
                MinPower++;
                for (int i = 0; i < Cells.Length; i++) if (Cells[i] > 0 && Cells[i] < MinPower) { gone.Add(i); Cells[i] = 0; }
            }
            result.Eliminated = gone.ToArray(); result.EliminatedBelowPower = MinPower;
            var from = new List<int>(); var to = new List<int>(); var spawned = new List<int>();
            for (int c = 0; c < Columns; c++)
            {
                int write = Rows - 1;
                for (int r = Rows - 1; r >= 0; r--)
                {
                    int i = r * Columns + c;
                    if (Cells[i] == 0) continue;
                    if (r != write) { int j = write * Columns + c; Cells[j] = Cells[i]; Cells[i] = 0; from.Add(i); to.Add(j); }
                    write--;
                }
                for (int r = write; r >= 0; r--) { int i = r * Columns + c; Cells[i] = Spawn(); spawned.Add(i); }
            }
            result.FallFrom = from.ToArray(); result.FallTo = to.ToArray(); result.Spawned = spawned.ToArray();
            return result;
        }

        public bool Undo()
        {
            if (!CanUndo) return false;
            var s = _history[_history.Count - 1]; _history.RemoveAt(_history.Count - 1);
            Score = s[0]; MinPower = s[1]; HighPower = s[2]; _rng = (uint)s[3]; Merges = s[4]; Reached2048 = s[5] != 0;
            Array.Copy(s, 6, Cells, 0, Cells.Length);
            Path.Clear(); UndosLeft--;
            return true;
        }

        public NumberConnectRefSave Save()
        {
            return new NumberConnectRefSave
            {
                tier = Tier, columns = Columns, rows = Rows, score = Score, minPower = MinPower, highPower = HighPower, undos = UndosLeft,
                merges = Merges, rng = (int)_rng, reached2048 = Reached2048 ? 1 : 0, cells = (int[])Cells.Clone()
            };
        }

        public static NumberConnectRefBoard FromSave(NumberConnectRefSave s)
        {
            if (s == null || s.version != 2) throw new ArgumentException("Unsupported NUMBER CONNECT save.");
            if (s.tier < 0 || s.tier > 4) throw new ArgumentException("Bad tier.");
            var b = new NumberConnectRefBoard(s.rng == 0 ? 1 : s.rng, s.tier);
            if (s.columns != Columns || s.rows != b.Rows || s.cells == null || s.cells.Length != b.Cells.Length) throw new ArgumentException("Board size changed.");
            if (s.minPower < 1 || s.highPower < s.minPower || s.undos < 0 || s.undos > UndosPerGame || s.score < 0) throw new ArgumentException("Bad NUMBER CONNECT state.");
            for (int i = 0; i < s.cells.Length; i++) if (s.cells[i] < 1 || s.cells[i] > 30) throw new ArgumentException("Bad cell.");
            b.Cells = (int[])s.cells.Clone();
            b.Score = s.score; b.MinPower = s.minPower; b.HighPower = s.highPower; b.UndosLeft = s.undos; b.Merges = s.merges;
            b.Reached2048 = s.reached2048 != 0; b._rng = (uint)s.rng; if (b._rng == 0) b._rng = 0x2545F491u;
            return b;
        }

        public void SetForTest(int[] cells)
        {
            if (cells == null || cells.Length != Cells.Length) throw new ArgumentException("Bad test board.");
            Cells = (int[])cells.Clone(); HighPower = Math.Max(HighPower, MaxPower()); Path.Clear();
        }
    }
}
