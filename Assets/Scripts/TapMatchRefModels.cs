using System;
using System.Collections.Generic;

namespace PocketArcade
{
    // Tap Match rules after the original APK evidence (independent
    // implementation, C# 5 only; see UIReview/apk-ui-analysis-20261125/64_TAPMATCH.md).
    // Direct evidence: layered cards on a 9 x 11 board, a 7-card stack,
    // sets of 3 clear, the Back (undo) / Solve (complete a set of 3) /
    // Shuffle (remix remaining cards) powers, "Ohh, the stack is full" loss,
    // 13 chapters with their own card sets and 521 packaged layouts.
    // The layouts carry no icons: like the original, icons are dealt at run
    // time. The dealer below is our own: it peels the layout in a random
    // order of uncovered cards and assigns icons along that order so the
    // board is always clearable without ever filling the stack.
    public sealed class TapMatchRefLayout
    {
        public int Icons, Depth, Index;
        public int[] Layer, X2, Y4; // x in half tiles, y in quarter tiles (rows from the top; orientation inferred)
        public int Count { get { return Layer == null ? 0 : Layer.Length; } }
    }

    public static class TapMatchRefLevels
    {
        public const int OriginalCount = 521;
        private static readonly int[] ChapterSizes = { 10, 15, 20, 25, 30, 35, 40, 45, 50, 55, 60, 65, 70 };
        private static List<TapMatchRefLayout> _levels;

        // Card sprite numbers (Tile01..Tile36) per chapter, new cards first.
        private static readonly int[][] FirstLevelSets = {
            new[] { 2, 4, 34 }, new[] { 3, 2, 4, 13 }, new[] { 2, 4, 25, 26, 10 }, new[] { 3, 2, 4, 22, 25, 26 },
            new[] { 2, 22, 24, 25, 13, 26, 34 }, new[] { 3, 2, 4, 25, 13, 26, 10, 34 }, new[] { 3, 2, 4, 22, 24, 25, 13, 26, 34 }
        };
        private static readonly int[][] ChapterSets = {
            new[] { 3, 2, 4, 22, 24, 25, 13, 26, 10, 34 },
            new[] { 7, 16, 21, 3, 2, 4, 22, 24, 25, 13, 26, 10, 34 },
            new[] { 35, 18, 1, 7, 16, 21, 3, 2, 4, 22, 24, 25, 13, 26, 10, 34 },
            new[] { 6, 9, 3, 2, 22, 24, 34, 7, 13, 16, 35, 25, 18, 26, 4, 10, 21, 1 },
            new[] { 29, 14, 6, 9, 35, 18, 1, 7, 16, 21, 3, 2, 4, 22, 13, 26, 10, 24, 25, 34 },
            new[] { 20, 15, 3, 2, 22, 24, 34, 7, 13, 16, 35, 25, 18, 26, 4, 10, 21, 1, 29, 14 },
            new[] { 8, 11, 20, 15, 29, 14, 9, 18, 7, 2, 4, 26, 6, 35, 21, 10, 1, 25, 3, 13 },
            new[] { 12, 23, 21, 18, 1, 7, 16, 3, 34, 25, 2, 4, 26, 24, 13, 10, 8, 11, 22, 35 },
            new[] { 30, 17, 18, 1, 7, 16, 3, 34, 25, 2, 4, 26, 24, 13, 10, 22, 12, 23, 20, 15 },
            new[] { 32, 33, 2, 3, 26, 25, 1, 31, 28, 21, 18, 13, 19, 34, 30, 23, 17, 12, 8, 11 },
            new[] { 5, 19, 32, 33, 2, 4, 3, 26, 25, 1, 28, 21, 18, 20, 13, 24, 12, 30, 17, 8 },
            new[] { 28, 31, 7, 16, 21, 22, 3, 2, 4, 25, 24, 13, 26, 34, 32, 33, 12, 23, 5, 19 },
            new[] { 36, 5, 19, 32, 33, 2, 4, 3, 26, 25, 1, 15, 21, 10, 18, 13, 24, 8, 11, 14 }
        };

        public static int Loaded { get { return _levels == null ? 0 : _levels.Count; } }

        // Text format (Resources/ReferenceUI/B2_TapMatchLevels.txt): one level per
        // line "icons,lowBits:hhhh..." with 4 hex digits per tile.
        public static int Load(string text)
        {
            var list = new List<TapMatchRefLayout>();
            if (!string.IsNullOrEmpty(text))
            {
                foreach (var raw in text.Split('\n'))
                {
                    var line = raw.Trim();
                    if (line.Length == 0 || line[0] == '#') continue;
                    var layout = ParseLine(line);
                    if (layout == null) continue;
                    layout.Index = list.Count;
                    list.Add(layout);
                }
            }
            _levels = list.Count > 0 ? list : null;
            return Loaded;
        }

        public static TapMatchRefLayout ParseLine(string line)
        {
            int colon = line.IndexOf(':'), comma = line.IndexOf(',');
            if (colon < 0 || comma < 0 || comma > colon) return null;
            int icons, low;
            if (!int.TryParse(line.Substring(0, comma), out icons) || !int.TryParse(line.Substring(comma + 1, colon - comma - 1), out low)) return null;
            string hex = line.Substring(colon + 1);
            if (hex.Length == 0 || hex.Length % 4 != 0) return null;
            int n = hex.Length / 4;
            if (n % 3 != 0) return null;
            var layout = new TapMatchRefLayout();
            layout.Icons = Math.Max(1, icons); layout.Depth = (low >> 1) & 3;
            layout.Layer = new int[n]; layout.X2 = new int[n]; layout.Y4 = new int[n];
            for (int i = 0; i < n; i++)
            {
                int v;
                if (!int.TryParse(hex.Substring(i * 4, 4), System.Globalization.NumberStyles.HexNumber, null, out v)) return null;
                int layer = v >> 10, x = (v >> 6) & 15, y = v & 63;
                layout.Layer[i] = layer; layout.X2[i] = x * 2 + (layer % 2 == 1 ? 1 : 0); layout.Y4[i] = y;
            }
            return layout;
        }

        public static int LayoutIndexFor(int level)
        {
            int count = Loaded > 0 ? Loaded : OriginalCount;
            int l = Math.Max(1, level);
            if (l <= count) return l - 1;
            // Designed: past the last packaged level, cycle from level 101.
            int start = Math.Min(100, count - 1);
            return start + (l - count - 1) % (count - start);
        }

        public static TapMatchRefLayout ForLevel(int level)
        {
            if (_levels != null) return _levels[LayoutIndexFor(level)];
            return Generated(level);
        }

        public static int ChapterFor(int level)
        {
            int l = Math.Max(1, level), total = 0;
            for (int c = 0; c < ChapterSizes.Length; c++) { total += ChapterSizes[c]; if (l <= total) return c + 1; }
            return ChapterSizes.Length;
        }

        public static int[] CardSetFor(int level)
        {
            int[] set = level >= 1 && level <= FirstLevelSets.Length ? FirstLevelSets[level - 1] : ChapterSets[ChapterFor(level) - 1];
            var unique = new List<int>();
            foreach (int s in set) if (!unique.Contains(s)) unique.Add(s);
            return unique.ToArray();
        }

        // Designed fallback when the packaged layouts are unavailable: a
        // centred pyramid of 2-5 layers (odd layers half a tile right).
        public static TapMatchRefLayout Generated(int level)
        {
            int l = Math.Max(1, level), layers = Math.Min(5, 2 + l / 8);
            int w = Math.Min(7, 4 + l / 6), h = Math.Min(9, 4 + l / 5);
            var layer = new List<int>(); var xs = new List<int>(); var ys = new List<int>();
            for (int k = 0; k < layers; k++)
            {
                int cw = w - k, ch = h - k;
                if (cw < 1 || ch < 1) break;
                // Each layer sits half a tile right and half a tile lower.
                int x0 = (9 - w) + k, y0 = (11 - h) * 2 + k * 2;
                for (int r = 0; r < ch; r++)
                    for (int c = 0; c < cw; c++) { layer.Add(k); xs.Add(x0 + c * 2); ys.Add(y0 + r * 4); }
            }
            while (layer.Count % 3 != 0) { layer.RemoveAt(layer.Count - 1); xs.RemoveAt(xs.Count - 1); ys.RemoveAt(ys.Count - 1); }
            var g = new TapMatchRefLayout();
            g.Icons = Math.Min(20, 3 + l / 2); g.Depth = l < 12 ? 0 : 2; g.Index = -1;
            g.Layer = layer.ToArray(); g.X2 = xs.ToArray(); g.Y4 = ys.ToArray();
            return g;
        }
    }

    public sealed class TapMatchRefTile
    {
        public int Layer, X2, Y4, Icon, State; // State: 0 board, 1 stack, 2 cleared
    }

    public sealed class TapMatchRefMove
    {
        public int Tile, Slot, ClearedIcon;
        public int[] Cleared;
        public bool Lost, Won;
        public TapMatchRefMove() { ClearedIcon = -1; Cleared = new int[0]; }
    }

    [Serializable] public sealed class TapMatchRefSave
    {
        public int version = 2, tier, level, layoutIndex, moves, backs, solves, shuffles, saves, seed;
        public int[] tiles;   // layer, x2, y4, icon, state per tile
        public int[] start;   // icons at the start of the level
        public int[] stack;   // tile indices in stack order
        public int[] history; // tapped tiles, oldest first
        public bool won, lost;
    }

    public sealed class TapMatchRefBoard
    {
        public const int StackSize = 7;
        private readonly List<TapMatchRefTile> _tiles = new List<TapMatchRefTile>();
        private readonly List<int> _stack = new List<int>();
        private readonly List<int> _history = new List<int>();
        private int[] _start;
        private int[][] _coveredBy;
        private int[] _plan;
        private int _seed;

        public int Tier { get; private set; }
        public int Level { get; private set; }
        public int LayoutIndex { get; private set; }
        public int Moves { get; private set; }
        public int Backs { get; set; }
        public int Solves { get; set; }
        public int Shuffles { get; set; }
        public int SavesUsed { get; private set; }
        public bool IsWon { get; private set; }
        public bool IsLost { get; private set; }
        public int Count { get { return _tiles.Count; } }
        public int StackCount { get { return _stack.Count; } }
        public int[] Plan { get { return _plan == null ? new int[0] : (int[])_plan.Clone(); } }
        public TapMatchRefTile Tile(int index) { return _tiles[index]; }
        public int StackTile(int slot) { return _stack[slot]; }
        public int[] StackTiles() { return _stack.ToArray(); }

        public int Remaining
        {
            get { int n = 0; foreach (var t in _tiles) if (t.State != 2) n++; return n; }
        }
        public int OnBoard
        {
            get { int n = 0; foreach (var t in _tiles) if (t.State == 0) n++; return n; }
        }

        // Designed per tier: powers per level and how many sets the dealer
        // keeps open at once (0 = gentlest).
        public static int PowersFor(int tier) { return tier <= 0 ? 3 : tier <= 2 ? 2 : 1; }
        public static int DepthFor(int tier, int layoutDepth)
        {
            int k = 1 + layoutDepth + (tier <= 0 ? -1 : tier >= 3 ? 1 : 0);
            return Math.Max(1, Math.Min(3, k));
        }

        private TapMatchRefBoard() { }

        public static TapMatchRefBoard Create(int tier, int level, int seed)
        {
            var layout = TapMatchRefLevels.ForLevel(level);
            return Create(tier, level, seed, layout);
        }

        public static TapMatchRefBoard Create(int tier, int level, int seed, TapMatchRefLayout layout)
        {
            if (layout == null || layout.Count == 0 || layout.Count % 3 != 0) throw new ArgumentException("Bad layout.");
            var b = new TapMatchRefBoard();
            b.Tier = Math.Max(0, Math.Min(4, tier)); b.Level = Math.Max(1, level); b.LayoutIndex = layout.Index; b._seed = seed;
            for (int i = 0; i < layout.Count; i++)
            {
                var t = new TapMatchRefTile();
                t.Layer = layout.Layer[i]; t.X2 = layout.X2[i]; t.Y4 = layout.Y4[i];
                b._tiles.Add(t);
            }
            b.BuildCovers();
            var set = TapMatchRefLevels.CardSetFor(b.Level);
            int triples = layout.Count / 3;
            int kinds = Math.Max(1, Math.Min(Math.Min(layout.Icons, set.Length), triples));
            var random = new Random(seed);
            // Every chosen card appears at least once; extra sets spread evenly.
            var tripleIcons = new List<int>();
            for (int t = 0; t < triples; t++) tripleIcons.Add(set[t % kinds]);
            b.Deal(random, DepthFor(b.Tier, layout.Depth), tripleIcons);
            b._start = new int[b._tiles.Count];
            for (int i = 0; i < b._tiles.Count; i++) b._start[i] = b._tiles[i].Icon;
            b.ResetPowers();
            return b;
        }

        private void ResetPowers() { Backs = Solves = Shuffles = PowersFor(Tier); }

        private static bool Overlaps(TapMatchRefTile a, TapMatchRefTile b)
        {
            return Math.Abs(a.X2 - b.X2) < 2 && Math.Abs(a.Y4 - b.Y4) < 4;
        }

        private void BuildCovers()
        {
            _coveredBy = new int[_tiles.Count][];
            for (int i = 0; i < _tiles.Count; i++)
            {
                var above = new List<int>();
                for (int j = 0; j < _tiles.Count; j++)
                    if (j != i && _tiles[j].Layer > _tiles[i].Layer && Overlaps(_tiles[i], _tiles[j])) above.Add(j);
                _coveredBy[i] = above.ToArray();
            }
        }

        public bool IsCovered(int index)
        {
            foreach (int j in _coveredBy[index]) if (_tiles[j].State == 0) return true;
            return false;
        }

        public bool IsAccessible(int index)
        {
            return index >= 0 && index < _tiles.Count && _tiles[index].State == 0 && !IsCovered(index);
        }

        public int[] CoveredBy(int index) { return (int[])_coveredBy[index].Clone(); }

        public int AccessibleCount
        {
            get { int n = 0; for (int i = 0; i < _tiles.Count; i++) if (IsAccessible(i)) n++; return n; }
        }

        // Peels the board tiles in a random uncovering order and gives them
        // icons so that tapping in that order never holds more than
        // 2 x depth cards (depth <= 3, so at most 6 of 7 slots).
        private void Deal(Random random, int depth, List<int> tripleIcons)
        {
            var board = new List<int>();
            for (int i = 0; i < _tiles.Count; i++) if (_tiles[i].State == 0) board.Add(i);
            var blockers = new int[_tiles.Count];
            var covers = new List<int>[_tiles.Count];
            for (int i = 0; i < _tiles.Count; i++) covers[i] = new List<int>();
            foreach (int i in board)
                foreach (int j in _coveredBy[i])
                    if (_tiles[j].State == 0) { blockers[i]++; covers[j].Add(i); }
            var free = new List<int>();
            foreach (int i in board) if (blockers[i] == 0) free.Add(i);
            var order = new List<int>();
            while (free.Count > 0)
            {
                int pick = random.Next(free.Count), tile = free[pick];
                free[pick] = free[free.Count - 1]; free.RemoveAt(free.Count - 1);
                order.Add(tile);
                foreach (int k in covers[tile]) if (--blockers[k] == 0) free.Add(k);
            }
            if (order.Count != board.Count) throw new InvalidOperationException("Layout has a covering cycle.");

            // Sets already started in the stack must be finished first.
            var open = new List<int[]>(); // {icon, still needed}
            var inStack = new Dictionary<int, int>();
            foreach (int s in _stack) { int icon = _tiles[s].Icon; int c; inStack.TryGetValue(icon, out c); inStack[icon] = c + 1; }
            foreach (var pair in inStack) open.Add(new[] { pair.Key, 3 - pair.Value % 3 });
            // Shuffle the queue of sets to open.
            for (int i = tripleIcons.Count - 1; i > 0; i--) { int j = random.Next(i + 1); int tmp = tripleIcons[i]; tripleIcons[i] = tripleIcons[j]; tripleIcons[j] = tmp; }
            int queue = 0;
            foreach (int tile in order)
            {
                while (open.Count < depth && queue < tripleIcons.Count)
                {
                    // Prefer a card not already open so sets do not merge.
                    int choice = queue;
                    for (int q = queue; q < tripleIcons.Count; q++)
                    {
                        bool used = false;
                        foreach (var o in open) if (o[0] == tripleIcons[q]) used = true;
                        if (!used) { choice = q; break; }
                    }
                    int icon = tripleIcons[choice]; tripleIcons[choice] = tripleIcons[queue]; tripleIcons[queue] = icon; queue++;
                    open.Add(new[] { icon, 3 });
                }
                if (open.Count == 0) throw new InvalidOperationException("Deal ran out of sets.");
                int pickOpen = random.Next(open.Count);
                _tiles[tile].Icon = open[pickOpen][0];
                if (--open[pickOpen][1] == 0) open.RemoveAt(pickOpen);
            }
            if (open.Count != 0 || queue != tripleIcons.Count) throw new InvalidOperationException("Deal left sets unfinished.");
            _plan = order.ToArray();
        }

        public TapMatchRefMove Tap(int index)
        {
            if (IsWon || IsLost || !IsAccessible(index) || _stack.Count >= StackSize) return null;
            var move = new TapMatchRefMove();
            move.Tile = index;
            var tile = _tiles[index];
            int slot = _stack.Count;
            for (int s = _stack.Count - 1; s >= 0; s--) if (_tiles[_stack[s]].Icon == tile.Icon) { slot = s + 1; break; }
            _stack.Insert(slot, index); tile.State = 1; move.Slot = slot;
            _history.Add(index); Moves++;
            ClearSets(move);
            Settle(move);
            return move;
        }

        private void ClearSets(TapMatchRefMove move)
        {
            var counts = new Dictionary<int, int>();
            foreach (int s in _stack) { int c; counts.TryGetValue(_tiles[s].Icon, out c); counts[_tiles[s].Icon] = c + 1; }
            foreach (var pair in counts)
            {
                if (pair.Value < 3) continue;
                var cleared = new List<int>();
                for (int s = 0; s < _stack.Count && cleared.Count < 3; s++) if (_tiles[_stack[s]].Icon == pair.Key) cleared.Add(_stack[s]);
                foreach (int c in cleared) { _stack.Remove(c); _tiles[c].State = 2; }
                move.ClearedIcon = pair.Key; move.Cleared = cleared.ToArray();
                break;
            }
        }

        private void Settle(TapMatchRefMove move)
        {
            if (Remaining == 0) { IsWon = true; IsLost = false; }
            else if (_stack.Count >= StackSize) IsLost = true;
            if (move != null) { move.Won = IsWon; move.Lost = IsLost; }
        }

        // Back power: the last tapped card returns if it is still in the stack.
        public bool CanUndo
        {
            get { return !IsWon && !IsLost && _history.Count > 0 && _tiles[_history[_history.Count - 1]].State == 1; }
        }

        public int Undo()
        {
            if (!CanUndo) return -1;
            int tile = _history[_history.Count - 1];
            _history.RemoveAt(_history.Count - 1);
            _stack.Remove(tile); _tiles[tile].State = 0; Moves++;
            return tile;
        }

        // Solve power: completes a set of 3 - the card with most copies in the
        // stack (or an uncovered card when the stack is empty) - pulling the
        // missing copies straight off the board, uncovered ones first.
        public bool CanSolve { get { return !IsWon && !IsLost && Remaining > 0; } }

        public TapMatchRefMove Solve()
        {
            if (!CanSolve) return null;
            int icon = -1, best = 0;
            foreach (int s in _stack)
            {
                int c = 0; foreach (int t in _stack) if (_tiles[t].Icon == _tiles[s].Icon) c++;
                if (c > best) { best = c; icon = _tiles[s].Icon; }
            }
            if (icon < 0)
            {
                int bestFree = -1;
                for (int i = 0; i < _tiles.Count; i++)
                {
                    if (!IsAccessible(i)) continue;
                    int c = 0; for (int j = 0; j < _tiles.Count; j++) if (IsAccessible(j) && _tiles[j].Icon == _tiles[i].Icon) c++;
                    if (c > bestFree) { bestFree = c; icon = _tiles[i].Icon; }
                }
            }
            if (icon < 0) return null;
            var take = new List<int>();
            foreach (int s in _stack) if (_tiles[s].Icon == icon && take.Count < 3) take.Add(s);
            var candidates = new List<int>();
            for (int i = 0; i < _tiles.Count; i++) if (_tiles[i].State == 0 && _tiles[i].Icon == icon) candidates.Add(i);
            candidates.Sort((a, b) =>
            {
                int fa = IsAccessible(a) ? 0 : 1, fb = IsAccessible(b) ? 0 : 1;
                if (fa != fb) return fa.CompareTo(fb);
                if (_tiles[a].Layer != _tiles[b].Layer) return _tiles[b].Layer.CompareTo(_tiles[a].Layer);
                return a.CompareTo(b);
            });
            foreach (int c in candidates) { if (take.Count >= 3) break; take.Add(c); }
            if (take.Count < 3) return null;
            var move = new TapMatchRefMove();
            move.Tile = -1; move.Slot = -1; move.ClearedIcon = icon; move.Cleared = take.ToArray();
            foreach (int t in take) { _stack.Remove(t); _tiles[t].State = 2; }
            Moves++;
            Settle(move);
            return move;
        }

        // Shuffle power: remixes the icons of the cards still on the board
        // (same cards, new places) with a fresh clearable deal that first
        // finishes the sets already started in the stack.
        public bool CanShuffle { get { return !IsWon && !IsLost && OnBoard >= 2; } }

        public bool Shuffle(int seed)
        {
            if (!CanShuffle) return false;
            var inStack = new Dictionary<int, int>();
            foreach (int s in _stack) { int c; inStack.TryGetValue(_tiles[s].Icon, out c); inStack[_tiles[s].Icon] = c + 1; }
            var onBoard = new Dictionary<int, int>();
            foreach (var t in _tiles) if (t.State == 0) { int c; onBoard.TryGetValue(t.Icon, out c); onBoard[t.Icon] = c + 1; }
            var triples = new List<int>();
            foreach (var pair in onBoard)
            {
                int inS; inStack.TryGetValue(pair.Key, out inS);
                int partners = (3 - inS % 3) % 3, rest = pair.Value - partners;
                if (rest < 0 || rest % 3 != 0) return false;
                for (int k = 0; k < rest / 3; k++) triples.Add(pair.Key);
            }
            var backup = new int[_tiles.Count];
            for (int i = 0; i < _tiles.Count; i++) backup[i] = _tiles[i].Icon;
            try { Deal(new Random(seed), Math.Max(DepthFor(Tier, 0), inStack.Count), triples); }
            catch (InvalidOperationException) { for (int i = 0; i < _tiles.Count; i++) _tiles[i].Icon = backup[i]; return false; }
            _history.Clear(); Moves++;
            return true;
        }

        // Offline "Save me!": the last three cards taken go back to the board.
        public int[] SaveMe()
        {
            if (!IsLost) return new int[0];
            var back = new List<int>();
            for (int h = _history.Count - 1; h >= 0 && back.Count < 3; h--)
                if (_tiles[_history[h]].State == 1 && !back.Contains(_history[h])) back.Add(_history[h]);
            for (int s = _stack.Count - 1; s >= 0 && back.Count < 3; s--) if (!back.Contains(_stack[s])) back.Add(_stack[s]);
            foreach (int t in back) { _stack.Remove(t); _tiles[t].State = 0; _history.Remove(t); }
            IsLost = false; SavesUsed++;
            return back.ToArray();
        }

        public void Restart()
        {
            for (int i = 0; i < _tiles.Count; i++) { _tiles[i].Icon = _start[i]; _tiles[i].State = 0; }
            _stack.Clear(); _history.Clear(); Moves = 0; SavesUsed = 0; IsWon = false; IsLost = false;
            ResetPowers();
            // The original deal's plan is still valid for the restored icons.
        }

        public bool AtStart { get { return Moves == 0 && _stack.Count == 0 && Remaining == _tiles.Count; } }

        public TapMatchRefSave Save()
        {
            var s = new TapMatchRefSave();
            s.tier = Tier; s.level = Level; s.layoutIndex = LayoutIndex; s.moves = Moves; s.backs = Backs; s.solves = Solves; s.shuffles = Shuffles;
            s.saves = SavesUsed; s.seed = _seed; s.won = IsWon; s.lost = IsLost;
            s.tiles = new int[_tiles.Count * 5];
            for (int i = 0; i < _tiles.Count; i++)
            {
                var t = _tiles[i];
                s.tiles[i * 5] = t.Layer; s.tiles[i * 5 + 1] = t.X2; s.tiles[i * 5 + 2] = t.Y4; s.tiles[i * 5 + 3] = t.Icon; s.tiles[i * 5 + 4] = t.State;
            }
            s.start = (int[])_start.Clone(); s.stack = _stack.ToArray(); s.history = _history.ToArray();
            return s;
        }

        public static TapMatchRefBoard FromSave(TapMatchRefSave s)
        {
            if (s == null || s.version != 2 || s.tiles == null || s.start == null || s.stack == null || s.history == null) throw new ArgumentException("Missing Tap Match save.");
            int n = s.tiles.Length / 5;
            if (n == 0 || s.tiles.Length % 5 != 0 || n % 3 != 0 || s.start.Length != n) throw new ArgumentException("Bad tile data.");
            if (s.stack.Length > StackSize || (s.stack.Length == StackSize && !s.lost)) throw new ArgumentException("Bad stack.");
            var b = new TapMatchRefBoard();
            b.Tier = Math.Max(0, Math.Min(4, s.tier)); b.Level = Math.Max(1, s.level); b.LayoutIndex = s.layoutIndex; b._seed = s.seed;
            b.Moves = Math.Max(0, s.moves); b.Backs = Math.Max(0, s.backs); b.Solves = Math.Max(0, s.solves); b.Shuffles = Math.Max(0, s.shuffles);
            b.SavesUsed = Math.Max(0, s.saves); b.IsWon = s.won; b.IsLost = s.lost && !s.won;
            var all = new Dictionary<int, int>(); var startCounts = new Dictionary<int, int>();
            for (int i = 0; i < n; i++)
            {
                var t = new TapMatchRefTile();
                t.Layer = s.tiles[i * 5]; t.X2 = s.tiles[i * 5 + 1]; t.Y4 = s.tiles[i * 5 + 2]; t.Icon = s.tiles[i * 5 + 3]; t.State = s.tiles[i * 5 + 4];
                if (t.State < 0 || t.State > 2 || t.Layer < 0 || t.Icon <= 0 || s.start[i] <= 0) throw new ArgumentException("Bad tile.");
                b._tiles.Add(t);
                int c; all.TryGetValue(t.Icon, out c); all[t.Icon] = c + 1;
                startCounts.TryGetValue(s.start[i], out c); startCounts[s.start[i]] = c + 1;
            }
            foreach (var pair in all) if (pair.Value % 3 != 0) throw new ArgumentException("Icon counts are not sets of three.");
            foreach (var pair in startCounts) if (pair.Value % 3 != 0) throw new ArgumentException("Start icons are not sets of three.");
            var seen = new HashSet<int>();
            foreach (int t in s.stack)
            {
                if (t < 0 || t >= n || b._tiles[t].State != 1 || !seen.Add(t)) throw new ArgumentException("Stack does not match the tiles.");
                b._stack.Add(t);
            }
            int stateOne = 0; foreach (var t in b._tiles) if (t.State == 1) stateOne++;
            if (stateOne != b._stack.Count) throw new ArgumentException("Stack count mismatch.");
            foreach (int h in s.history) if (h < 0 || h >= n) throw new ArgumentException("Bad history."); else b._history.Add(h);
            b._start = (int[])s.start.Clone();
            b.BuildCovers();
            if (b.Remaining == 0) { b.IsWon = true; b.IsLost = false; }
            return b;
        }
    }
}
