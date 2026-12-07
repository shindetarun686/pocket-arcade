using System;
using System.Collections.Generic;

namespace PocketArcade
{
    // Number Merge (115_NUMBERDROP) rules, independently implemented from the
    // original APK evidence (UIReview/apk-ui-analysis-20261125/115_NUMBERDROP.md):
    // 5 columns, a block hovers above the board, drag/tap chooses the column and
    // release drops it; a landed block merges with every equal neighbour (left,
    // right, below, above) into one block doubled once per neighbour; merges
    // chain (combo) after gravity; one upcoming block is previewed; when the
    // highest block climbs far enough the smallest number is eliminated from the
    // board and from spawning. Spawn weights, score and elimination thresholds
    // are our own design. Written for C# 5 (model test compiler). Cells hold a
    // power of two (value = 2^power), 0 = empty; index = row * Columns + col,
    // row 0 at the top.
    [Serializable]
    public sealed class NumberDropRefSave
    {
        public int version = 2;
        public int tier;
        public int columns;
        public int rows;
        public int score;
        public int minPower;
        public int highPower;
        public int currentPower;
        public int nextPower;
        public int undos;
        public int drops;
        public int rng;
        public int[] cells;
    }

    public sealed class NumberDropRefStep
    {
        public const int Land = 0, Merge = 1, Fall = 2, Eliminate = 3;
        public int Kind;
        public int Target = -1;     // landing / merge target cell
        public int Power;           // power at Target after the step
        public int Combo;           // merge sequence number (1, 2, ...)
        public int Points;          // score added by this step
        public int[] From = new int[0];
        public int[] To = new int[0];
    }

    public sealed class NumberDropRefBoard
    {
        public const int Columns = 5;
        public const int UndosPerGame = 3;
        private static readonly int[] StartRange = { 3, 4, 5, 6, 6 };      // spawn width in powers per tier (designed)
        private static readonly int[] EliminateGap = { 9, 9, 9, 9, 8 };    // highest - minimum gap that triggers an elimination (designed)
        private static readonly int[] RowsForTier = { 7, 7, 6, 6, 6 };     // designed: prefab frames suggest 6-7 rows

        public readonly int Tier, Rows;
        public int[] Cells;
        public int Score, MinPower, HighPower, CurrentPower, NextPower, UndosLeft, Drops;
        public int LastCombo, LastPoints;
        public bool LastNewHigh, LastEliminated;
        public readonly List<NumberDropRefStep> LastSteps = new List<NumberDropRefStep>();
        private uint _rng;
        private readonly List<int[]> _history = new List<int[]>();

        public NumberDropRefBoard(int seed, int tier)
        {
            if (tier < 0 || tier > 4) throw new ArgumentException("Bad tier.");
            Tier = tier; Rows = RowsForTier[tier];
            Cells = new int[Columns * Rows];
            _rng = (uint)seed; if (_rng == 0) _rng = 0x9E3779B9u;
            MinPower = 1; HighPower = 1; UndosLeft = UndosPerGame;
            CurrentPower = Spawn(); NextPower = Spawn();
        }

        public int Count { get { return Cells.Length; } }
        public bool CanUndo { get { return _history.Count > 0 && UndosLeft > 0; } }
        public int HistoryDepth { get { return _history.Count; } }
        public static int Value(int power) { return power <= 0 ? 0 : 1 << power; }
        public int At(int col, int row) { return Cells[row * Columns + col]; }

        public int FreeCells(int col)
        {
            int free = 0;
            for (int r = 0; r < Rows; r++) if (Cells[r * Columns + col] == 0) free++;
            return free;
        }

        // Row where a block dropped into this column lands; -1 when full.
        public int LandingRow(int col)
        {
            if (col < 0 || col >= Columns) return -1;
            for (int r = Rows - 1; r >= 0; r--) if (Cells[r * Columns + col] == 0) return r;
            return -1;
        }

        public bool CanDrop(int col)
        {
            if (col < 0 || col >= Columns) return false;
            if (LandingRow(col) >= 0) return true;
            return Cells[col] == CurrentPower; // full column: only a merge with its top block
        }

        public bool IsOver
        {
            get { for (int c = 0; c < Columns; c++) if (CanDrop(c)) return false; return true; }
        }

        public bool Warning
        {
            get { for (int c = 0; c < Columns; c++) if (FreeCells(c) <= 1) return true; return false; }
        }

        public int HighestCell
        {
            get
            {
                int best = -1;
                for (int i = 0; i < Cells.Length; i++) if (Cells[i] > 0 && (best < 0 || Cells[i] > Cells[best])) best = i;
                return best;
            }
        }

        private uint Next()
        {
            uint x = _rng; x ^= x << 13; x ^= x >> 17; x ^= x << 5; _rng = x == 0 ? 0x9E3779B9u : x; return _rng;
        }

        private int Spawn()
        {
            int range = StartRange[Tier];
            int top = MinPower + range - 1;
            if (HighPower > MinPower + 1) top = Math.Min(top, Math.Max(MinPower + 1, HighPower - 1));
            int span = Math.Max(1, top - MinPower + 1), total = 0;
            for (int k = 0; k < span; k++) total += span - k;
            int roll = (int)(Next() % (uint)total);
            for (int k = 0; k < span; k++) { roll -= span - k; if (roll < 0) return MinPower + k; }
            return MinPower;
        }

        private int[] Snapshot()
        {
            var s = new int[Cells.Length + 7];
            s[0] = Score; s[1] = MinPower; s[2] = HighPower; s[3] = CurrentPower; s[4] = NextPower; s[5] = (int)_rng; s[6] = Drops;
            Array.Copy(Cells, 0, s, 7, Cells.Length);
            return s;
        }

        private void Restore(int[] s)
        {
            Score = s[0]; MinPower = s[1]; HighPower = s[2]; CurrentPower = s[3]; NextPower = s[4]; _rng = (uint)s[5]; Drops = s[6];
            Array.Copy(s, 7, Cells, 0, Cells.Length);
        }

        public bool Drop(int col)
        {
            LastSteps.Clear(); LastCombo = 0; LastPoints = 0; LastNewHigh = false; LastEliminated = false;
            if (!CanDrop(col)) return false;
            _history.Add(Snapshot()); if (_history.Count > 30) _history.RemoveAt(0);
            int power = CurrentPower, row = LandingRow(col), combo = 0, oldHigh = HighPower;
            var active = new List<int>();
            if (row >= 0)
            {
                int cell = row * Columns + col;
                Cells[cell] = power;
                LastSteps.Add(new NumberDropRefStep { Kind = NumberDropRefStep.Land, Target = cell, Power = power });
                active.Add(cell);
            }
            else
            {
                // Full column whose top block matches: the block merges straight into it.
                combo = 1; Cells[col] = power + 1;
                int points = Value(power + 1);
                Score += points; LastPoints += points;
                LastSteps.Add(new NumberDropRefStep { Kind = NumberDropRefStep.Merge, Target = col, Power = power + 1, Combo = 1, Points = points, From = new int[0] });
                active.Add(col);
            }
            HighPower = Math.Max(HighPower, MaxPower());
            Resolve(active, ref combo);
            // New highest block far above the smallest: eliminate the smallest number.
            while (HighPower - MinPower >= EliminateGap[Tier])
            {
                MinPower++;
                var gone = new List<int>();
                for (int i = 0; i < Cells.Length; i++) if (Cells[i] > 0 && Cells[i] < MinPower) { gone.Add(i); Cells[i] = 0; }
                LastEliminated = true;
                LastSteps.Add(new NumberDropRefStep { Kind = NumberDropRefStep.Eliminate, Power = MinPower, From = gone.ToArray() });
                var moved = Gravity();
                Resolve(moved, ref combo);
            }
            LastNewHigh = HighPower > oldHigh;
            LastCombo = combo; Drops++;
            CurrentPower = NextPower < MinPower ? MinPower : NextPower;
            NextPower = Spawn();
            return true;
        }

        private int MaxPower()
        {
            int m = 0;
            foreach (int p in Cells) if (p > m) m = p;
            return m;
        }

        private void Resolve(List<int> active, ref int combo)
        {
            int guard = 0;
            while (active.Count > 0 && guard++ < 200)
            {
                bool merged = false;
                // Lowest (largest row) active blocks first, then left to right.
                active.Sort(delegate(int a, int b) { int ra = a / Columns, rb = b / Columns; return ra != rb ? rb.CompareTo(ra) : a.CompareTo(b); });
                for (int k = 0; k < active.Count && !merged; k++)
                {
                    int a = active[k];
                    if (Cells[a] == 0) continue;
                    var same = new List<int>();
                    int c = a % Columns, r = a / Columns, p = Cells[a];
                    if (c > 0 && Cells[a - 1] == p) same.Add(a - 1);
                    if (c < Columns - 1 && Cells[a + 1] == p) same.Add(a + 1);
                    if (r < Rows - 1 && Cells[a + Columns] == p) same.Add(a + Columns);
                    if (r > 0 && Cells[a - Columns] == p) same.Add(a - Columns);
                    if (same.Count == 0) continue;
                    combo++;
                    int np = p + same.Count;
                    foreach (int s in same) Cells[s] = 0;
                    Cells[a] = np;
                    int points = Value(np) * combo;
                    Score += points; LastPoints += points;
                    HighPower = Math.Max(HighPower, np);
                    LastSteps.Add(new NumberDropRefStep { Kind = NumberDropRefStep.Merge, Target = a, Power = np, Combo = combo, Points = points, From = same.ToArray() });
                    int before = LastSteps.Count;
                    var moved = Gravity();
                    NumberDropRefStep fall = LastSteps.Count > before ? LastSteps[LastSteps.Count - 1] : null;
                    // Carry every active block through the fall; add all moved blocks.
                    var next = new List<int>();
                    var carry = new List<int>(); carry.Add(a);
                    for (int j = 0; j < active.Count; j++) if (j != k) carry.Add(active[j]);
                    foreach (int old in carry)
                    {
                        int now = old;
                        if (fall != null) for (int m = 0; m < fall.From.Length; m++) if (fall.From[m] == old) now = fall.To[m];
                        if (Cells[now] != 0 && !next.Contains(now)) next.Add(now);
                    }
                    foreach (int m in moved) if (!next.Contains(m)) next.Add(m);
                    active = next; merged = true;
                }
                if (!merged) break;
            }
        }

        // Compacts every column downward; returns destination cells of moved
        // blocks and records one Fall step (From/To pairs).
        private List<int> Gravity()
        {
            var from = new List<int>(); var to = new List<int>();
            for (int c = 0; c < Columns; c++)
            {
                int write = Rows - 1;
                for (int r = Rows - 1; r >= 0; r--)
                {
                    int i = r * Columns + c;
                    if (Cells[i] == 0) continue;
                    if (r != write)
                    {
                        int j = write * Columns + c;
                        Cells[j] = Cells[i]; Cells[i] = 0; from.Add(i); to.Add(j);
                    }
                    write--;
                }
            }
            if (from.Count > 0) LastSteps.Add(new NumberDropRefStep { Kind = NumberDropRefStep.Fall, From = from.ToArray(), To = to.ToArray() });
            return to;
        }

        public bool Undo()
        {
            if (!CanUndo) return false;
            Restore(_history[_history.Count - 1]);
            _history.RemoveAt(_history.Count - 1);
            UndosLeft--;
            LastSteps.Clear(); LastCombo = 0; LastPoints = 0;
            return true;
        }

        public NumberDropRefSave Save()
        {
            return new NumberDropRefSave
            {
                tier = Tier, columns = Columns, rows = Rows, score = Score, minPower = MinPower, highPower = HighPower,
                currentPower = CurrentPower, nextPower = NextPower, undos = UndosLeft, drops = Drops, rng = (int)_rng, cells = (int[])Cells.Clone()
            };
        }

        public static NumberDropRefBoard FromSave(NumberDropRefSave s)
        {
            if (s == null || s.version != 2) throw new ArgumentException("Unsupported Number Merge save.");
            if (s.tier < 0 || s.tier > 4) throw new ArgumentException("Bad tier.");
            var b = new NumberDropRefBoard(s.rng == 0 ? 1 : s.rng, s.tier);
            if (s.columns != Columns || s.rows != b.Rows || s.cells == null || s.cells.Length != b.Cells.Length) throw new ArgumentException("Board size changed.");
            if (s.minPower < 1 || s.highPower < s.minPower || s.currentPower < 1 || s.nextPower < 1 || s.undos < 0 || s.undos > UndosPerGame || s.score < 0)
                throw new ArgumentException("Bad Number Merge state.");
            for (int i = 0; i < s.cells.Length; i++) if (s.cells[i] < 0 || s.cells[i] > 30) throw new ArgumentException("Bad cell.");
            // Blocks must rest on the floor or on another block.
            for (int c = 0; c < Columns; c++)
                for (int r = 0; r < b.Rows - 1; r++)
                    if (s.cells[r * Columns + c] != 0 && s.cells[(r + 1) * Columns + c] == 0) throw new ArgumentException("Floating block.");
            b.Cells = (int[])s.cells.Clone();
            b.Score = s.score; b.MinPower = s.minPower; b.HighPower = s.highPower; b.CurrentPower = s.currentPower; b.NextPower = s.nextPower;
            b.UndosLeft = s.undos; b.Drops = s.drops; b._rng = (uint)s.rng; if (b._rng == 0) b._rng = 0x9E3779B9u;
            return b;
        }

        // Test helper: place a board state (powers, rows top to bottom).
        public void SetForTest(int[] cells, int current, int next)
        {
            if (cells == null || cells.Length != Cells.Length) throw new ArgumentException("Bad test board.");
            Cells = (int[])cells.Clone(); CurrentPower = current; NextPower = next;
            HighPower = Math.Max(HighPower, MaxPower());
        }
    }
}
