using System;
using System.Collections.Generic;
using System.Text;

namespace PocketArcade
{
    // Independent rules (C# 5) for the two block-placement games of the
    // original app: Wooden Blocks (62_BLOCKPUZZLE, BlockPuzzleController) and
    // Color Blocks (116_BLOCKBLAST, BlockBlastController). Evidence sheets:
    // UIReview/apk-ui-analysis-20261125/62_BLOCKPUZZLE.md and 116_BLOCKBLAST.md.
    //
    // Direct from the APK data: board sizes (9 x 9 with 3 x 3 squares / 8 x 8),
    // the piece tables (25 wooden pieces with difficulty tags 0-2; 41 colour
    // blocks with groups 0-2 and early-game flags), the tray of three, the
    // 8 block colours, the group distributions per difficulty, the centre
    // 3 x 3 "blocked" grid tagged difficulty 2, and the tutorial rules (pieces
    // cannot be rotated; rows/columns/squares clear; streak = clears on
    // consecutive moves; Color Blocks keeps a streak alive with a clear at
    // least once every 3 moves; game over when no tray piece fits).
    // Independently designed: scores, tier mapping beyond Easy/Medium/Hard,
    // safety re-rolls, revive/shuffle/hint behaviour and power-up counts.
    public sealed class BlockRefShape
    {
        public int[] Xs, Ys;
        public int Width, Height, Group;
        public bool Early;
        public int Count { get { return Xs.Length; } }

        // "xy xy ..." with y growing downwards, normalised to the top-left.
        public static BlockRefShape Parse(string text, int group, bool early)
        {
            var parts = text.Split(' ');
            var shape = new BlockRefShape();
            shape.Xs = new int[parts.Length]; shape.Ys = new int[parts.Length];
            for (int i = 0; i < parts.Length; i++)
            {
                shape.Xs[i] = parts[i][0] - '0'; shape.Ys[i] = parts[i][1] - '0';
                shape.Width = Math.Max(shape.Width, shape.Xs[i] + 1); shape.Height = Math.Max(shape.Height, shape.Ys[i] + 1);
            }
            shape.Group = group; shape.Early = early;
            return shape;
        }
    }

    public sealed class BlockRefRules
    {
        public int Game, Tier, Size, SafetyTries, EarlyTrays;
        public bool Squares;
        public BlockRefShape[] Shapes;
        public double[] GroupWeights;
        public int[] Blocked;

        // APK BlockPuzzleController.pieces (shape, difficulty), y flipped to rows.
        private static readonly string[] WoodenTable = {
            "00", "00 01", "00 10", "10 01", "00 01 11", "00 10 20", "00 01 02", "20 11 02", "00 10 20 30", "00 01 02 03",
            "00 10 01 11", "00 01 02 12", "00 01 11 21", "10 01 11 21", "00 01 11 02", "10 01 11 02", "10 20 01 11",
            "00 10 20 30 40", "00 01 02 03 04", "00 10 20 11 12", "00 01 11 21 02", "00 01 02 12 22", "00 10 01 02 12",
            "00 10 20 01 21", "10 01 11 21 12" };
        private static readonly int[] WoodenDifficulty = { 0, 0, 0, 0, 0, 1, 1, 2, 1, 1, 1, 1, 1, 1, 1, 2, 2, 2, 2, 2, 2, 2, 2, 2, 2 };

        // APK BlocksConfig.blocksConfig (main cell + extraPositionsDelta), group, earlyGameBlock.
        private static readonly string[] ColorTable = {
            "00", "00 10", "00 01", "00 11", "10 01", "00 01 11", "10 01 11", "00 10 11", "00 10 01", "00 01 02", "00 10 20",
            "20 11 02", "00 11 22", "00 10 01 11", "00 10 20 30", "00 01 02 03", "10 01 11 21", "00 01 11 02", "10 01 11 12",
            "00 10 20 11", "00 01 11 21", "00 10 01 02", "00 10 20 21", "10 11 02 12", "00 10 20 01", "00 10 11 12",
            "20 01 11 21", "00 01 02 12", "10 01 11 02", "00 10 11 21", "00 01 11 12", "10 20 01 11", "00 10 20 30 40",
            "00 01 02 03 04", "00 10 20 21 22", "20 21 02 12 22", "00 01 02 12 22", "00 10 20 01 02", "00 10 20 01 11 21",
            "00 10 01 11 02 12", "00 10 20 01 11 21 02 12 22" };
        private static readonly int[] ColorGroup = { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 1, 1, 0, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 2, 2, 2, 2, 2, 2, 2, 2, 2 };
        private static readonly int[] ColorEarly = { 0, 0, 0, 0, 0, 0, 0, 0, 0, 1, 1, 0, 0, 1, 1, 1, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 1, 1, 0, 0, 0, 0, 1, 1, 1 };

        // APK BlocksConfig.blockColorsConfig (8 colours).
        public const int ColorCount = 8;

        private static BlockRefShape[] _wooden, _color;
        public static BlockRefShape[] WoodenShapes
        {
            get
            {
                if (_wooden == null)
                {
                    _wooden = new BlockRefShape[WoodenTable.Length];
                    for (int i = 0; i < WoodenTable.Length; i++) _wooden[i] = BlockRefShape.Parse(WoodenTable[i], WoodenDifficulty[i], false);
                }
                return _wooden;
            }
        }
        public static BlockRefShape[] ColorShapes
        {
            get
            {
                if (_color == null)
                {
                    _color = new BlockRefShape[ColorTable.Length];
                    for (int i = 0; i < ColorTable.Length; i++) _color[i] = BlockRefShape.Parse(ColorTable[i], ColorGroup[i], ColorEarly[i] != 0);
                }
                return _color;
            }
        }

        public static BlockRefRules For(int game, int tier)
        {
            tier = Math.Max(0, Math.Min(4, tier));
            var rules = new BlockRefRules();
            rules.Game = game; rules.Tier = tier;
            if (game == BlockRefBoard.Wooden)
            {
                rules.Size = 9; rules.Squares = true; rules.Shapes = WoodenShapes;
                // APK "difficulty" (0.25, 0.4, 0.35) used for Medium [inferred];
                // other tiers independently designed.
                double[][] weights = {
                    new[] { .45, .40, .15 }, new[] { .25, .40, .35 }, new[] { .25, .40, .35 }, new[] { .15, .40, .45 }, new[] { .10, .30, .60 } };
                rules.GroupWeights = weights[tier];
                // APK grids[0]: centre 3 x 3 (3..5, 3..5) tagged difficulty 2 = Hard [inferred blocked cells].
                if (tier >= 2)
                {
                    rules.Blocked = new int[9];
                    for (int k = 0; k < 9; k++) rules.Blocked[k] = (3 + k / 3) * 9 + 3 + k % 3;
                }
                else rules.Blocked = new int[0];
                rules.SafetyTries = tier == 0 ? 20 : tier == 1 ? 6 : 0;
                rules.EarlyTrays = 0;
            }
            else
            {
                rules.Size = 8; rules.Squares = false; rules.Shapes = ColorShapes;
                // APK difficultyGroupDistribution d0 / d1 / d2 for Easy / Medium / Hard [inferred mapping].
                double[][] weights = {
                    new[] { .50, .50, 0 }, new[] { .34, .33, .33 }, new[] { .20, .40, .40 }, new[] { .20, .40, .40 }, new[] { .15, .40, .45 } };
                rules.GroupWeights = weights[tier];
                rules.Blocked = new int[0];
                rules.SafetyTries = tier <= 2 ? 20 : tier == 3 ? 3 : 0; // APK safety = 1 (re-roll count designed)
                rules.EarlyTrays = 1;
            }
            return rules;
        }
    }

    [Serializable] public sealed class BlockRefSave
    {
        public int version = 2, game, tier, size, score, streak, combo, dropsSinceClear, moves, rng, undos, shuffles, hints, traysDealt, lines;
        public bool comboActive, revived, endBonusApplied;
        public int[] cells, tray, trayColors;
    }

    public sealed class BlockRefMove
    {
        public int Slot, Shape, Color, Origin, Placed, Points, ClearPoints, Units, Streak, Combo;
        public bool BoardCleared, Refilled;
        public List<int> PlacedCells = new List<int>();
        public List<int> ClearedCells = new List<int>();
        public List<int> ClearedColors = new List<int>();
        public List<int> Rows = new List<int>(), Cols = new List<int>(), Squares = new List<int>();
    }

    public sealed class BlockRefBoard
    {
        public const int Wooden = 0, ColorBlast = 1;
        public const int Empty = 0, Blocked = -1;
        public const int StartPowers = 3;     // designed: free Undo / Shuffle / Hint uses per game
        public const int BoardClearBonus = 300; // designed
        // Color Blocks game-over bonus per remaining block: APK GridCell FinalScoreLabel text "10"
        // (endGameExtraScoreLabel); adding it to the score is inferred from the field names.
        public const int EndBonusPerBlock = 10;

        public BlockRefRules Rules;
        public int Game, Tier, Size, Score, Streak, Combo, DropsSinceClear, Moves, Undos, Shuffles, Hints, TraysDealt, Lines;
        public bool ComboActive, Revived, EndBonusApplied;
        public int[] Cells;
        public int[] Tray = new int[3];
        public int[] TrayColors = new int[3];
        private int _rng;
        private readonly Stack<BlockRefSave> _undo = new Stack<BlockRefSave>();

        public bool CanUndo { get { return _undo.Count > 0; } }
        public BlockRefShape[] Shapes { get { return Rules.Shapes; } }

        public static BlockRefBoard Create(int game, int tier, int seed)
        {
            var board = new BlockRefBoard();
            board.Setup(game, tier);
            board._rng = seed == 0 ? 0x2545F491 : seed;
            board.Undos = board.Shuffles = board.Hints = StartPowers;
            board.Deal(false);
            return board;
        }

        private void Setup(int game, int tier)
        {
            if (game != Wooden && game != ColorBlast) throw new ArgumentException("Unknown block game.");
            Rules = BlockRefRules.For(game, tier);
            Game = game; Tier = Rules.Tier; Size = Rules.Size;
            Cells = new int[Size * Size];
            foreach (int b in Rules.Blocked) Cells[b] = Blocked;
        }

        // ---------- Random ----------
        private int NextInt(int n)
        {
            unchecked
            {
                uint x = (uint)_rng;
                x ^= x << 13; x ^= x >> 17; x ^= x << 5;
                if (x == 0) x = 0x2545F491;
                _rng = (int)x;
                return (int)(x % (uint)Math.Max(1, n));
            }
        }
        private double NextDouble() { return NextInt(1000000) / 1000000.0; }

        // ---------- Queries ----------
        public BlockRefShape ShapeAt(int slot)
        {
            if (slot < 0 || slot > 2 || Tray[slot] < 0) return null;
            return Shapes[Tray[slot]];
        }

        public bool CanPlace(BlockRefShape shape, int x, int y)
        {
            if (shape == null || x < 0 || y < 0 || x + shape.Width > Size || y + shape.Height > Size) return false;
            for (int k = 0; k < shape.Count; k++) if (Cells[(y + shape.Ys[k]) * Size + x + shape.Xs[k]] != Empty) return false;
            return true;
        }

        public bool CanPlaceAt(int slot, int cell)
        {
            if (cell < 0 || cell >= Cells.Length) return false;
            return CanPlace(ShapeAt(slot), cell % Size, cell / Size);
        }

        public bool Fits(BlockRefShape shape)
        {
            if (shape == null) return false;
            for (int y = 0; y + shape.Height <= Size; y++)
                for (int x = 0; x + shape.Width <= Size; x++)
                    if (CanPlace(shape, x, y)) return true;
            return false;
        }

        public bool Fits(int slot) { return Fits(ShapeAt(slot)); }

        public bool IsOver
        {
            get
            {
                bool any = false;
                for (int s = 0; s < 3; s++) { if (Tray[s] < 0) continue; any = true; if (Fits(s)) return false; }
                return any;
            }
        }

        public int FilledCount
        {
            get { int n = 0; foreach (int v in Cells) if (v > 0) n++; return n; }
        }

        public int TrayLeft
        {
            get { int n = 0; foreach (int v in Tray) if (v >= 0) n++; return n; }
        }

        // Cells (sorted, unique) that would clear if the slot's piece were placed with its top-left at cell.
        public List<int> WouldClear(int slot, int cell)
        {
            var result = new List<int>();
            if (!CanPlaceAt(slot, cell)) return result;
            var shape = ShapeAt(slot);
            int x = cell % Size, y = cell / Size;
            var copy = (int[])Cells.Clone();
            for (int k = 0; k < shape.Count; k++) copy[(y + shape.Ys[k]) * Size + x + shape.Xs[k]] = 1;
            var rows = new List<int>(); var cols = new List<int>(); var squares = new List<int>();
            FindUnits(copy, rows, cols, squares);
            return UnitCells(copy, rows, cols, squares);
        }

        private void FindUnits(int[] grid, List<int> rows, List<int> cols, List<int> squares)
        {
            for (int r = 0; r < Size; r++)
            {
                bool full = true, own = false;
                for (int c = 0; c < Size; c++) { int v = grid[r * Size + c]; if (v == Empty) { full = false; break; } if (v > 0) own = true; }
                if (full && own) rows.Add(r);
            }
            for (int c = 0; c < Size; c++)
            {
                bool full = true, own = false;
                for (int r = 0; r < Size; r++) { int v = grid[r * Size + c]; if (v == Empty) { full = false; break; } if (v > 0) own = true; }
                if (full && own) cols.Add(c);
            }
            if (!Rules.Squares) return;
            for (int s = 0; s < 9; s++)
            {
                bool full = true, own = false;
                int r0 = s / 3 * 3, c0 = s % 3 * 3;
                for (int k = 0; k < 9 && full; k++) { int v = grid[(r0 + k / 3) * Size + c0 + k % 3]; if (v == Empty) full = false; else if (v > 0) own = true; }
                if (full && own) squares.Add(s);
            }
        }

        private List<int> UnitCells(int[] grid, List<int> rows, List<int> cols, List<int> squares)
        {
            var mark = new bool[grid.Length];
            foreach (int r in rows) for (int c = 0; c < Size; c++) mark[r * Size + c] = true;
            foreach (int c in cols) for (int r = 0; r < Size; r++) mark[r * Size + c] = true;
            foreach (int s in squares) for (int k = 0; k < 9; k++) mark[(s / 3 * 3 + k / 3) * Size + s % 3 * 3 + k % 3] = true;
            var result = new List<int>();
            for (int i = 0; i < grid.Length; i++) if (mark[i] && grid[i] > 0) result.Add(i);
            return result;
        }

        // ---------- Moves ----------
        public BlockRefMove Place(int slot, int cell)
        {
            if (!CanPlaceAt(slot, cell)) return null;
            _undo.Push(Save());
            var shape = ShapeAt(slot);
            var move = new BlockRefMove();
            move.Slot = slot; move.Shape = Tray[slot]; move.Color = TrayColors[slot]; move.Origin = cell; move.Placed = shape.Count;
            int x = cell % Size, y = cell / Size, value = Game == Wooden ? 1 : TrayColors[slot] + 1;
            for (int k = 0; k < shape.Count; k++)
            {
                int i = (y + shape.Ys[k]) * Size + x + shape.Xs[k];
                Cells[i] = value; move.PlacedCells.Add(i);
            }
            Tray[slot] = -1;
            FindUnits(Cells, move.Rows, move.Cols, move.Squares);
            move.ClearedCells = UnitCells(Cells, move.Rows, move.Cols, move.Squares);
            foreach (int i in move.ClearedCells) move.ClearedColors.Add(Cells[i]);
            foreach (int i in move.ClearedCells) Cells[i] = Empty;
            move.Units = move.Rows.Count + move.Cols.Count + move.Squares.Count;
            Lines += move.Units;
            int points = shape.Count, clear = 0;
            if (Game == Wooden)
            {
                // Designed: 18 per unit, squared for multi-unit combos, times the streak.
                if (move.Units > 0) { Streak++; clear = 18 * move.Units * move.Units * Math.Max(1, Math.Min(Streak, 6)); }
                else Streak = 0;
                Combo = move.Units;
            }
            else
            {
                // Tutorial: streak continues while a clear happens at least once every 3 moves.
                if (move.Units > 0)
                {
                    if (ComboActive) Combo++; else { ComboActive = true; Combo = 1; }
                    DropsSinceClear = 0;
                    clear = 10 * move.Units * move.Units * Combo; // designed
                }
                else
                {
                    DropsSinceClear++;
                    if (DropsSinceClear >= 3) { ComboActive = false; Combo = 0; }
                }
                Streak = Combo;
            }
            move.BoardCleared = move.Units > 0 && FilledCount == 0;
            if (move.BoardCleared) clear += BoardClearBonus;
            move.ClearPoints = clear; move.Points = points + clear;
            move.Streak = Streak; move.Combo = Combo;
            Score += move.Points; Moves++;
            if (TrayLeft == 0) { Deal(false); move.Refilled = true; }
            return move;
        }

        public bool Undo()
        {
            if (!CanUndo) return false;
            int undos = Undos, shuffles = Shuffles, hints = Hints;
            Restore(_undo.Pop());
            Undos = Math.Max(0, undos - 1); Shuffles = shuffles; Hints = hints;
            return true;
        }

        // New set of three blocks (Color Blocks "Shuffle"); never leaves the player without a fitting block when one exists.
        public bool Shuffle()
        {
            if (Shuffles <= 0) return false;
            Shuffles--;
            _undo.Clear();
            Deal(true);
            return true;
        }

        // Best placement: most cells cleared, then most edge/neighbour contact. Returns {slot, cell} or null.
        public int[] Hint()
        {
            int[] best = null; int bestScore = int.MinValue;
            for (int s = 0; s < 3; s++)
            {
                var shape = ShapeAt(s);
                if (shape == null) continue;
                for (int y = 0; y + shape.Height <= Size; y++)
                    for (int x = 0; x + shape.Width <= Size; x++)
                    {
                        if (!CanPlace(shape, x, y)) continue;
                        int cell = y * Size + x;
                        int value = WouldClear(s, cell).Count * 100 + Contact(shape, x, y) * 3 + shape.Count;
                        if (value > bestScore) { bestScore = value; best = new[] { s, cell }; }
                    }
            }
            return best;
        }

        public bool UseHint()
        {
            if (Hints <= 0) return false;
            Hints--; return true;
        }

        private int Contact(BlockRefShape shape, int x, int y)
        {
            int n = 0;
            for (int k = 0; k < shape.Count; k++)
            {
                int cx = x + shape.Xs[k], cy = y + shape.Ys[k];
                int[] dx = { 1, -1, 0, 0 }, dy = { 0, 0, 1, -1 };
                for (int d = 0; d < 4; d++)
                {
                    int nx = cx + dx[d], ny = cy + dy[d];
                    if (nx < 0 || ny < 0 || nx >= Size || ny >= Size) { n++; continue; }
                    if (Cells[ny * Size + nx] != Empty) n++;
                }
            }
            return n;
        }

        // Color Blocks only: when the game has really ended (no revive taken or after it),
        // every remaining block is worth EndBonusPerBlock. Applied once; returns the cells
        // that scored (board order) or an empty list.
        public List<int> ApplyEndBonus()
        {
            var cells = new List<int>();
            if (Game != ColorBlast || EndBonusApplied || !IsOver) return cells;
            for (int i = 0; i < Cells.Length; i++) if (Cells[i] > 0) cells.Add(i);
            Score += cells.Count * EndBonusPerBlock;
            EndBonusApplied = true;
            _undo.Clear();
            return cells;
        }

        // Offline "Save me": a fresh tray of three blocks that each fit (designed).
        public bool Revive()
        {
            if (Revived || EndBonusApplied) return false;
            var fitting = new List<int>();
            for (int i = 0; i < Shapes.Length; i++) if (Shapes[i].Count <= 4 && Fits(Shapes[i])) fitting.Add(i);
            if (fitting.Count == 0) return false;
            Revived = true;
            _undo.Clear();
            for (int s = 0; s < 3; s++) Tray[s] = fitting[NextInt(fitting.Count)];
            PaintTray();
            return true;
        }

        private void Deal(bool forceFit)
        {
            bool early = TraysDealt < Rules.EarlyTrays;
            int tries = forceFit ? Math.Max(30, Rules.SafetyTries) : Rules.SafetyTries;
            for (int attempt = 0; ; attempt++)
            {
                for (int s = 0; s < 3; s++) Tray[s] = PickShape(early);
                if (attempt >= tries) break;
                bool fits = false;
                for (int s = 0; s < 3 && !fits; s++) fits = Fits(s);
                if (fits) break;
            }
            PaintTray();
            TraysDealt++;
        }

        private void PaintTray()
        {
            if (Game == Wooden) { TrayColors[0] = TrayColors[1] = TrayColors[2] = 0; return; }
            // Distinct colours in one tray (designed; APK has 8 colours).
            int first = NextInt(BlockRefRules.ColorCount), step = 1 + NextInt(BlockRefRules.ColorCount - 1);
            for (int s = 0; s < 3; s++)
            {
                int c = (first + s * step) % BlockRefRules.ColorCount;
                for (int p = 0; p < s; p++) if (TrayColors[p] == c) { c = (c + 1) % BlockRefRules.ColorCount; p = -1; }
                TrayColors[s] = c;
            }
        }

        private int PickShape(bool early)
        {
            if (early)
            {
                var pool = new List<int>();
                for (int i = 0; i < Shapes.Length; i++) if (Shapes[i].Early) pool.Add(i);
                if (pool.Count > 0) return pool[NextInt(pool.Count)];
            }
            var weights = Rules.GroupWeights;
            double total = 0; foreach (double w in weights) total += w;
            double roll = NextDouble() * total;
            int group = 0;
            for (int g = 0; g < weights.Length; g++) { if (roll < weights[g]) { group = g; break; } roll -= weights[g]; group = g; }
            var members = new List<int>();
            for (int i = 0; i < Shapes.Length; i++) if (Shapes[i].Group == group) members.Add(i);
            if (members.Count == 0) for (int i = 0; i < Shapes.Length; i++) members.Add(i);
            return members[NextInt(members.Count)];
        }

        // ---------- Saves ----------
        public BlockRefSave Save()
        {
            var s = new BlockRefSave();
            s.game = Game; s.tier = Tier; s.size = Size; s.score = Score; s.streak = Streak; s.combo = Combo; s.dropsSinceClear = DropsSinceClear;
            s.moves = Moves; s.rng = _rng; s.undos = Undos; s.shuffles = Shuffles; s.hints = Hints; s.traysDealt = TraysDealt; s.lines = Lines;
            s.comboActive = ComboActive; s.revived = Revived; s.endBonusApplied = EndBonusApplied;
            s.cells = (int[])Cells.Clone(); s.tray = (int[])Tray.Clone(); s.trayColors = (int[])TrayColors.Clone();
            return s;
        }

        private void Restore(BlockRefSave s)
        {
            Score = s.score; Streak = s.streak; Combo = s.combo; DropsSinceClear = s.dropsSinceClear; Moves = s.moves; _rng = s.rng;
            Undos = s.undos; Shuffles = s.shuffles; Hints = s.hints; TraysDealt = s.traysDealt; Lines = s.lines;
            ComboActive = s.comboActive; Revived = s.revived; EndBonusApplied = s.endBonusApplied;
            Cells = (int[])s.cells.Clone(); Tray = (int[])s.tray.Clone(); TrayColors = (int[])s.trayColors.Clone();
        }

        public static BlockRefBoard FromSave(BlockRefSave s)
        {
            if (s == null || s.version != 2) throw new ArgumentException("Unsupported block save.");
            if (s.game != Wooden && s.game != ColorBlast) throw new ArgumentException("Unknown block game.");
            if (s.tier < 0 || s.tier > 4) throw new ArgumentException("Bad tier.");
            var board = new BlockRefBoard();
            board.Setup(s.game, s.tier);
            if (s.size != board.Size || s.cells == null || s.cells.Length != board.Cells.Length) throw new ArgumentException("Bad board size.");
            if (s.tray == null || s.tray.Length != 3 || s.trayColors == null || s.trayColors.Length != 3) throw new ArgumentException("Bad tray.");
            var blocked = new bool[board.Cells.Length];
            foreach (int b in board.Rules.Blocked) blocked[b] = true;
            int maxValue = s.game == Wooden ? 1 : BlockRefRules.ColorCount;
            for (int i = 0; i < s.cells.Length; i++)
            {
                int v = s.cells[i];
                if (blocked[i] ? v != Blocked : (v < 0 || v > maxValue)) throw new ArgumentException("Bad cell value.");
            }
            bool any = false;
            for (int k = 0; k < 3; k++)
            {
                if (s.tray[k] < -1 || s.tray[k] >= board.Shapes.Length) throw new ArgumentException("Bad tray piece.");
                if (s.trayColors[k] < 0 || s.trayColors[k] >= BlockRefRules.ColorCount) throw new ArgumentException("Bad tray colour.");
                if (s.tray[k] >= 0) any = true;
            }
            if (s.score < 0 || s.undos < 0 || s.shuffles < 0 || s.hints < 0) throw new ArgumentException("Bad counters.");
            board.Restore(s);
            if (!any) board.Deal(false);
            return board;
        }

        public string Describe()
        {
            var text = new StringBuilder();
            for (int k = 0; k < 3; k++)
            {
                if (k > 0) text.Append(',');
                if (Tray[k] < 0) text.Append('-');
                else { text.Append(Tray[k]); if (Game == ColorBlast) text.Append(':').Append(TrayColors[k]); }
            }
            return text.ToString();
        }
    }
}
