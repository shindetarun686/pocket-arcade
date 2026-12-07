using System;
using System.Collections.Generic;

namespace PocketArcade
{
    // Matching Numbers as shown in the user's recording
    // Screen_Recording_20261124_152006 (UIReview/specs-20261124/152_MATCHINGNUMBERS.md):
    // a 9-column ruled board filled row by row with digits 1-9. Two live
    // numbers match when they are equal or add up to 10 and are neighbours
    // horizontally, vertically or diagonally, or are separated only by
    // cleared cells along that line. Reading order also wraps: the last
    // number of a row and the first of the next are neighbours. Cleared
    // numbers stay as ghosts; a row made only of ghosts is removed. "Add"
    // appends every remaining number to the end, at most 5 times per stage
    // (APK MaxAddNumbersCount). Each pair scores 1.
    // Rules are reimplemented here; the generator is independent.
    // C# 5 only (compiled by Windows PowerShell in Tests/Test-MatchingRefModels.ps1).
    [Serializable]
    public sealed class MatchingRefSave
    {
        public int version = 2;
        public int difficulty;
        public int stage = 1;
        public int score;
        public int startScore;
        public int hintsLeft;
        public int addsLeft;
        public int addsUsed;
        public int matches;
        // 1..9 live number, 11..19 cleared ghost of (value - 10).
        public int[] cells;
    }

    public sealed class MatchingRefBoard
    {
        public const int Columns = 9;
        public const int MaxCells = 450;
        public const int Tiers = 5;
        // APK MatchingNumbersController configs (easy / medium / hard /
        // impossible): GridWidth 9, StartingPairCount 21 (28 for impossible),
        // MaxAddNumbersCount 5, initial available matches 7-10 / 4-6 / 1-3 /
        // 1-2 and initial same-number matches 2-8 / 2-6 / 0 / 0. Tier 4 (our
        // extra fifth tier) reuses the impossible config. Medium's 42 numbers,
        // Hint badge 1 and Add badge 5 are also seen in the recording.
        public static readonly int[] TierCounts = { 42, 42, 42, 56, 56 };
        public static readonly int[] TierHints = { 1, 1, 1, 1, 1 };
        public static readonly int[] TierAdds = { 5, 5, 5, 5, 5 };
        public static readonly int[] TierMinPairs = { 7, 4, 1, 1, 1 };
        public static readonly int[] TierMaxPairs = { 10, 6, 3, 2, 2 };
        public static readonly int[] TierMinSame = { 2, 2, 0, 0, 0 };
        public static readonly int[] TierMaxSame = { 8, 6, 0, 0, 0 };

        // Match shapes (used by the presentation for the "Well Spotted!" banner).
        public const int KindNone = 0, KindNeighbour = 1, KindDiagonal = 2, KindAcrossGap = 3, KindRowWrap = 4;

        private readonly List<int> _cells = new List<int>();
        private int _difficulty, _stage, _score, _startScore, _hintsLeft, _addsLeft, _addsUsed, _matches;

        public int Difficulty { get { return _difficulty; } }
        public int Stage { get { return _stage; } }
        public int Score { get { return _score; } }
        public int StartScore { get { return _startScore; } }
        public int HintsLeft { get { return _hintsLeft; } }
        public int AddsLeft { get { return _addsLeft; } }
        public int AddsUsed { get { return _addsUsed; } }
        public int Matches { get { return _matches; } }
        public int Count { get { return _cells.Count; } }
        public int Rows { get { return (_cells.Count + Columns - 1) / Columns; } }

        private MatchingRefBoard() { }

        public MatchingRefBoard(int seed, int difficulty, int stage, int score)
        {
            if (difficulty < 0 || difficulty >= Tiers) throw new ArgumentOutOfRangeException("difficulty");
            _difficulty = difficulty;
            _stage = Math.Max(1, stage);
            _score = _startScore = Math.Max(0, score);
            _hintsLeft = TierHints[difficulty];
            _addsLeft = TierAdds[difficulty];
            var random = new Random(seed);
            Generate(random, TierCounts[difficulty] / 2);
        }

        // Builds the start as matching pairs (two equal numbers or two that
        // add up to 10), shuffles them and then swaps numbers until the
        // tier's ranges of available and same-number matches are met (the
        // closest board is kept if the ranges cannot be reached).
        private void Generate(Random random, int pairs)
        {
            _cells.Clear();
            var pool = new List<int>();
            for (int p = 0; p < pairs; p++)
            {
                int a = random.Next(1, 10);
                int b = random.Next(2) == 0 ? a : 10 - a;
                pool.Add(a); pool.Add(b);
            }
            // pairOf[cell] = the pair a number belongs to; pairCells[2p], [2p+1]
            // = where pair p's two numbers are. Shuffle the layout.
            int n = pool.Count;
            var pairOf = new int[n]; var pairCells = new int[n];
            for (int k = 0; k < n; k++) { pairOf[k] = k / 2; pairCells[k] = k; }
            _cells.AddRange(pool);
            for (int i = n - 1; i > 0; i--) SwapCells(i, random.Next(i + 1), pairOf, pairCells);
            // A random layout has far more matches than any tier allows, so
            // anneal: swap two numbers, or re-roll one pair's values (still
            // equal or adding up to 10), counting only the matches around the
            // touched cells, until the available and same-number match counts
            // fall inside the tier's ranges (the closest layout is kept).
            int same;
            int matches = PairCount(out same);
            int distance = RangeDistance(matches, same), bestDistance = distance;
            var best = _cells.ToArray();
            const int steps = 40000;
            for (int step = 0; step < steps && distance > 0; step++)
            {
                int i, j;
                bool reroll = random.Next(4) == 0;
                int oldI = 0, oldJ = 0;
                if (reroll)
                {
                    int pair = random.Next(n / 2);
                    i = pairCells[2 * pair]; j = pairCells[2 * pair + 1];
                    oldI = _cells[i]; oldJ = _cells[j];
                }
                else
                {
                    i = random.Next(n); j = random.Next(n);
                    // Too many matches: prefer moving a number that is in one.
                    bool surplus = matches > TierMaxPairs[_difficulty] || same > TierMaxSame[_difficulty];
                    for (int tries = 0; surplus && tries < 12; tries++)
                    {
                        int pm = 0, ps = 0; MatchesAround(i, -1, ref pm, ref ps);
                        if (same > TierMaxSame[_difficulty] ? ps > 0 : pm > 0) break;
                        i = random.Next(n);
                    }
                    if (i == j || _cells[i] == _cells[j]) continue;
                }
                int p0 = 0, s0 = 0, p1 = 0, s1 = 0;
                MatchesAround(i, -1, ref p0, ref s0); MatchesAround(j, i, ref p0, ref s0);
                if (reroll)
                {
                    int v = random.Next(1, 10);
                    _cells[i] = v; _cells[j] = random.Next(2) == 0 ? v : 10 - v;
                }
                else SwapCells(i, j, pairOf, pairCells);
                MatchesAround(i, -1, ref p1, ref s1); MatchesAround(j, i, ref p1, ref s1);
                int nextMatches = matches + p1 - p0, nextSame = same + s1 - s0;
                int next = RangeDistance(nextMatches, nextSame);
                double temperature = 1.2 * (1 - step / (double)steps) + .02;
                if (next <= distance || random.NextDouble() < Math.Exp((distance - next) / temperature))
                {
                    matches = nextMatches; same = nextSame; distance = next;
                    if (distance < bestDistance) { bestDistance = distance; best = _cells.ToArray(); }
                }
                else if (reroll) { _cells[i] = oldI; _cells[j] = oldJ; }
                else SwapCells(i, j, pairOf, pairCells);
            }
            if (distance > bestDistance) { _cells.Clear(); _cells.AddRange(best); }
        }

        private void SwapCells(int i, int j, int[] pairOf, int[] pairCells)
        {
            if (i == j) return;
            int t = _cells[i]; _cells[i] = _cells[j]; _cells[j] = t;
            int pi = pairOf[i], pj = pairOf[j];
            if (pi == pj) return; // both numbers of one pair: same two cells
            for (int k = 2 * pi; k < 2 * pi + 2; k++) if (pairCells[k] == i) pairCells[k] = j;
            for (int k = 2 * pj; k < 2 * pj + 2; k++) if (pairCells[k] == j) pairCells[k] = i;
            pairOf[i] = pj; pairOf[j] = pi;
        }

        private int RangeDistance(int matches, int same)
        {
            int d = 0;
            if (matches < TierMinPairs[_difficulty]) d += TierMinPairs[_difficulty] - matches;
            if (matches > TierMaxPairs[_difficulty]) d += matches - TierMaxPairs[_difficulty];
            if (same < TierMinSame[_difficulty]) d += TierMinSame[_difficulty] - same;
            if (same > TierMaxSame[_difficulty]) d += same - TierMaxSame[_difficulty];
            return d;
        }

        // Matches between `pos` and its neighbours on a board with no cleared
        // numbers (reading order both ways, vertical and both diagonals),
        // skipping the cell `skip`.
        private void MatchesAround(int pos, int skip, ref int matches, ref int same)
        {
            int column = pos % Columns, count = _cells.Count, v = _cells[pos];
            int[] near = {
                pos - 1, pos + 1, pos - Columns, pos + Columns,
                column > 0 ? pos - Columns - 1 : -1, column < Columns - 1 ? pos - Columns + 1 : -1,
                column > 0 ? pos + Columns - 1 : -1, column < Columns - 1 ? pos + Columns + 1 : -1 };
            foreach (int q in near)
            {
                if (q < 0 || q >= count || q == skip) continue;
                int w = _cells[q];
                if (w == v) { matches++; same++; }
                else if (w + v == 10) matches++;
            }
        }

        public static MatchingRefBoard FromCells(int[] cells, int difficulty, int stage, int score)
        {
            var save = new MatchingRefSave();
            save.difficulty = difficulty; save.stage = stage; save.score = score; save.startScore = score;
            save.hintsLeft = TierHints[Math.Max(0, Math.Min(Tiers - 1, difficulty))];
            save.addsLeft = TierAdds[Math.Max(0, Math.Min(Tiers - 1, difficulty))];
            save.cells = cells;
            return FromSave(save);
        }

        public int Value(int index) { int v = _cells[index]; return v > 10 ? v - 10 : v; }
        public bool IsLive(int index) { return index >= 0 && index < _cells.Count && _cells[index] < 10; }
        public bool IsCleared(int index) { return index >= 0 && index < _cells.Count && _cells[index] > 10; }

        public int Remaining
        {
            get { int n = 0; for (int i = 0; i < _cells.Count; i++) if (_cells[i] < 10) n++; return n; }
        }

        public bool IsStageClear { get { return Remaining == 0; } }
        public bool HasProgress { get { return _score > _startScore || _addsUsed > 0 || _matches > 0; } }

        private bool ClearedBetween(int from, int to, int step)
        {
            for (int i = from + step; i != to; i += step)
            {
                if (i < 0 || i >= _cells.Count) return false;
                if (_cells[i] < 10) return false;
            }
            return true;
        }

        // KindNone when the two cells cannot be matched.
        public int MatchKind(int first, int second)
        {
            if (first == second || !IsLive(first) || !IsLive(second)) return KindNone;
            int a = Math.Min(first, second), b = Math.Max(first, second);
            int va = _cells[a], vb = _cells[b];
            if (va != vb && va + vb != 10) return KindNone;
            int ra = a / Columns, ca = a % Columns, rb = b / Columns, cb = b % Columns;
            // Reading order (same row, or wrapping from a row end to the next row).
            if (ClearedBetween(a, b, 1))
                return ra != rb ? KindRowWrap : b - a == 1 ? KindNeighbour : KindAcrossGap;
            if (ca == cb && ClearedBetween(a, b, Columns))
                return rb - ra == 1 ? KindNeighbour : KindAcrossGap;
            int dr = rb - ra, dc = cb - ca;
            if (dr > 0 && (dc == dr || dc == -dr))
            {
                int step = dc > 0 ? Columns + 1 : Columns - 1;
                if (ClearedBetween(a, b, step)) return dr == 1 ? KindDiagonal : KindAcrossGap;
            }
            return KindNone;
        }

        public bool CanMatch(int first, int second) { return MatchKind(first, second) != KindNone; }

        // Clears both numbers and scores one point. Returns the match kind.
        public int Match(int first, int second)
        {
            int kind = MatchKind(first, second);
            if (kind == KindNone) return KindNone;
            _cells[first] += 10;
            _cells[second] += 10;
            _score++; _matches++;
            return kind;
        }

        public int PairCount()
        {
            int same;
            return PairCount(out same);
        }

        // Available matches; `same` counts those made of two equal numbers.
        // Linear scan: from each live number only the first live number in
        // each forward line (reading order, down, down-right, down-left) can
        // be its partner; MatchKind confirms it and duplicates are skipped.
        public int PairCount(out int same) { return PairCount(out same, null, null); }

        private int PairCount(out int same, List<int> cellsInMatches, List<int> cellsInSameMatches)
        {
            int n = 0; same = 0;
            int count = _cells.Count;
            int[] steps = { 1, Columns, Columns + 1, Columns - 1 };
            var seen = new int[4];
            for (int a = 0; a < count; a++)
            {
                if (_cells[a] > 10) continue;
                int found = 0;
                foreach (int step in steps)
                {
                    int b = a + step;
                    while (b < count && _cells[b] > 10) b += step;
                    if (b >= count) continue;
                    bool dup = false;
                    for (int k = 0; k < found; k++) if (seen[k] == b) dup = true;
                    if (dup || MatchKind(a, b) == KindNone) continue;
                    seen[found++] = b;
                    n++;
                    if (cellsInMatches != null) { cellsInMatches.Add(a); cellsInMatches.Add(b); }
                    if (_cells[a] == _cells[b]) { same++; if (cellsInSameMatches != null) { cellsInSameMatches.Add(a); cellsInSameMatches.Add(b); } }
                }
            }
            return n;
        }

        // First pair in reading order, or null when no pair is available.
        public int[] FindHint()
        {
            for (int a = 0; a < _cells.Count; a++)
            {
                if (_cells[a] > 10) continue;
                for (int b = a + 1; b < _cells.Count; b++)
                    if (CanMatch(a, b)) return new[] { a, b };
            }
            return null;
        }

        public bool HasMoves { get { return FindHint() != null; } }

        // Takes one free hint if any remain. Paid (video) hints are granted
        // offline, so a hint is always available while a pair exists.
        public bool TakeFreeHint()
        {
            if (_hintsLeft <= 0) return false;
            _hintsLeft--;
            return true;
        }

        public bool CanAdd
        {
            // The original allows Add at most MaxAddNumbersCount (5) times
            // (tutorial: "add more numbers to the board, up to 5 times").
            get { int live = Remaining; return _addsLeft > 0 && live > 0 && _cells.Count + live <= MaxCells; }
        }

        // Appends the remaining numbers (reading order) after the last cell.
        // Returns the index of the first new cell, or -1 when nothing was added.
        public int AddNumbers()
        {
            if (!CanAdd) return -1;
            int first = _cells.Count;
            for (int i = 0; i < first; i++) if (_cells[i] < 10) _cells.Add(_cells[i]);
            _addsLeft--;
            _addsUsed++;
            return first;
        }

        public bool IsStuck { get { return !IsStageClear && !HasMoves && !CanAdd; } }

        public bool IsRowCleared(int row)
        {
            int start = row * Columns;
            if (row < 0 || start >= _cells.Count) return false;
            for (int i = start; i < Math.Min(_cells.Count, start + Columns); i++) if (_cells[i] < 10) return false;
            return true;
        }

        // Removes rows made only of cleared numbers (the board must keep at
        // least one live number). Returns the removed row numbers, ascending,
        // as they were numbered before the removal.
        public int[] RemoveClearedRows()
        {
            var removed = new List<int>();
            if (Remaining == 0) return removed.ToArray();
            for (int row = 0; row < Rows; row++) if (IsRowCleared(row)) removed.Add(row);
            for (int k = removed.Count - 1; k >= 0; k--)
            {
                int start = removed[k] * Columns;
                _cells.RemoveRange(start, Math.Min(Columns, _cells.Count - start));
            }
            return removed.ToArray();
        }

        // Where a cell index moves after RemoveClearedRows (-1 when removed).
        public static int RemapAfterRemoval(int index, int[] removedRows)
        {
            if (index < 0 || removedRows == null) return index;
            int row = index / Columns, shift = 0;
            foreach (int r in removedRows)
            {
                if (r == row) return -1;
                if (r < row) shift++;
            }
            return index - shift * Columns;
        }

        public MatchingRefSave Save()
        {
            var save = new MatchingRefSave();
            save.difficulty = _difficulty; save.stage = _stage; save.score = _score; save.startScore = _startScore;
            save.hintsLeft = _hintsLeft; save.addsLeft = _addsLeft; save.addsUsed = _addsUsed; save.matches = _matches;
            save.cells = _cells.ToArray();
            return save;
        }

        public static MatchingRefBoard FromSave(MatchingRefSave save)
        {
            if (save == null || save.version != 2) throw new ArgumentException("Unsupported Matching Numbers save.");
            if (save.cells == null || save.cells.Length == 0 || save.cells.Length > MaxCells) throw new ArgumentException("Saved board size is invalid.");
            if (save.difficulty < 0 || save.difficulty >= Tiers) throw new ArgumentException("Saved difficulty is invalid.");
            if (save.stage < 1 || save.score < 0 || save.startScore < 0 || save.startScore > save.score) throw new ArgumentException("Saved progress is invalid.");
            // Older builds allowed 6 free adds on Easy: clamp instead of rejecting.
            if (save.hintsLeft < 0 || save.hintsLeft > TierHints[save.difficulty] || save.addsLeft < 0
                || save.addsUsed < 0 || save.matches < 0) throw new ArgumentException("Saved counters are invalid.");
            bool live = false;
            foreach (int v in save.cells)
            {
                if (!((v >= 1 && v <= 9) || (v >= 11 && v <= 19))) throw new ArgumentException("Saved number is invalid.");
                if (v < 10) live = true;
            }
            if (!live) throw new ArgumentException("Saved board has no numbers left.");
            var board = new MatchingRefBoard();
            board._cells.AddRange(save.cells);
            board._difficulty = save.difficulty; board._stage = save.stage; board._score = save.score; board._startScore = save.startScore;
            board._hintsLeft = save.hintsLeft; board._addsLeft = Math.Min(save.addsLeft, TierAdds[save.difficulty]); board._addsUsed = save.addsUsed; board._matches = save.matches;
            return board;
        }
    }
}
