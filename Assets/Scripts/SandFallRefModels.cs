using System;
using System.Collections.Generic;

namespace PocketArcade
{
    // SAND FALL (121_SANDFALL) reference model. Independent C# 5 code built
    // from the APK evidence (UIReview/apk-ui-analysis-20261130/121_SANDFALL.md):
    // [D] SandFallController / SandFallSimulator / SandFallPreviewer member
    // names: falling pieces Cross, Square, Line, L, Z (SandPieceTypes 0-4) of at
    // most 4 tiles (MAX_PIECE_TILES), drag / tap-to-rotate / swipe-down
    // controls, pieces that merge into a falling-sand grid, same-colour
    // clusters connected from the left wall to the right wall are removed
    // (CheckForCompletions / CheckCluster / RemoveCompletedCluster), a limit
    // bar near the top (IsMergePieceGameOver), colour tones Default /
    // Alternate1 / Alternate2 / Border with colorAltChance 0.25, Rainbow,
    // Clear (clearStagePercentage 0.2), colour Erase and Undo power-ups, and
    // the per-tier AutoFall settings: start/max colours 3-4 / 4-5 / 5-6,
    // linesToIncreaseColors 5, fall speed 0.2 / 0.3 / 0.4 rising 0.009 /
    // 0.011 / 0.013 per line to 0.67 / 0.75 / 0.78.
    // [I] grid 80 x 192 grains (stage 560 x 1344 at stageScale 7; tutorial
    // stage 80 x 160), 8 grains per tile, fall speed read as grains per 0.02 s
    // step, 4-neighbour connectivity, the score table and power stock.
    [Serializable]
    public sealed class SandFallRefSave
    {
        public int version = 1;
        public int tier;
        public uint rng;
        public string grid;
        public int score;
        public int lines;
        public int pieces;
        public int type;
        public int color;
        public int rot;
        public int x;
        public float y;
        public int nextType;
        public int nextColor;
        public bool rainbow;
        public int rainbows;
        public int sweeps;
        public int erases;
        public int undos;
        public bool over;
    }

    public sealed class SandFallRefClear
    {
        public int Color;          // 1..7 (8 = rainbow only)
        public int Grains;
        public int Points;
        public int Combo;
        public int MinY, MaxY;
        public bool BoardCleared;
        public int[] Cells;        // grid indices that were removed
        public byte[] Values;      // their grain values (for the exit effect)
    }

    public sealed class SandFallRefGame
    {
        public const int W = 80, H = 192, Tile = 8;
        public const int LimitRow = 31;                 // [D] limit bar 218 of 1344 units from the top
        public const int Rainbow = 8;
        public const int Colors = 7;                    // [D] SandFallStageWritter.Colors
        public const int PieceTypes = 5;                // [D] Cross, Square, Line, L, Z
        public const double AltChance = .25;            // [D] colorAltChance
        public const double ClearPercent = .2;          // [D] clearStagePercentage
        public const double FastSpeed = 5;              // [I] grains per step after a swipe down
        public const int StartStock = 3;                // [I] offline stock (tutorial badges show 3)
        public static readonly int[] StartColors = { 3, 4, 5 }, MaxColors = { 4, 5, 6 };          // [D] AutoFall settings
        public static readonly int LinesPerColor = 5;                                               // [D]
        public static readonly double[] SpeedStart = { .2, .3, .4 }, SpeedStep = { .009, .011, .013 }, SpeedMax = { .67, .75, .78 }; // [D]
        public static readonly string[] TypeNames = { "Cross", "Square", "Line", "L", "Z" };

        public readonly int Tier;
        public readonly byte[] Grid = new byte[W * H];
        public int Score, Lines, Pieces, Combo;
        public int Type, Color, Rot, NextType, NextColor;
        public bool IsRainbow;
        public int X;                 // left grain column of the piece box
        public double Y;              // top grain row of the piece box
        public bool Fast;
        public bool Over;
        public int RainbowsLeft, SweepsLeft, ErasesLeft, UndosLeft;
        public int MovedLast;         // grains moved in the last step
        public int StepCount;
        public readonly List<SandFallRefClear> Clears = new List<SandFallRefClear>();
        public int Landings;          // pieces merged (view: landing sound / effect)
        private uint _rng;
        private int _sinceLand = 1000;
        private SandFallRefSave _undo;
        private bool _dirty, _hold;
        private readonly int[] _queue = new int[W * H];
        private readonly int[] _mark = new int[W * H];
        private int _markId;

        public int NumColors { get { return Math.Min(MaxColors[Tier], StartColors[Tier] + Lines / LinesPerColor); } }
        public double FallSpeed { get { return Math.Min(SpeedMax[Tier], SpeedStart[Tier] + SpeedStep[Tier] * Lines); } }
        public bool CanUndo { get { return !Over && UndosLeft > 0 && _undo != null; } }
        public bool CanRainbow { get { return !Over && RainbowsLeft > 0 && !IsRainbow; } }
        public bool CanSweep { get { return !Over && SweepsLeft > 0 && GrainCount() > 0; } }
        public bool CanErase { get { return !Over && ErasesLeft > 0 && GrainCount() > 0; } }

        public SandFallRefGame(int tier, int seed)
        {
            if (tier < 0 || tier > 2) throw new ArgumentException("tier");
            Tier = tier;
            _rng = (uint)seed * 2246822519u + 374761393u; if (_rng == 0) _rng = 7;
            RainbowsLeft = SweepsLeft = ErasesLeft = UndosLeft = StartStock;
            NextType = RandomType(); NextColor = RandomColor();
            SpawnNext();
        }

        private uint Next() { _rng ^= _rng << 13; _rng ^= _rng >> 17; _rng ^= _rng << 5; return _rng; }
        private double NextDouble() { return (Next() & 0xFFFFFF) / 16777216.0; }
        private int RandomType() { return (int)(Next() % PieceTypes); }
        private int RandomColor() { return 1 + (int)(Next() % (uint)NumColors); }

        public static int BaseColor(byte v) { return v & 15; }
        public static int Tone(byte v) { return (v >> 4) & 3; }
        public int Cell(int x, int y) { return Grid[y * W + x]; }

        // ---------------- pieces ----------------

        // Tile layout of a piece type at a rotation (tile coordinates, y down).
        public static int[] Tiles(int type, int rot)
        {
            int[] t;
            switch (type)
            {
                case 0: t = new[] { 1, 0, 0, 1, 1, 1, 2, 1, 1, 2 }; break;       // Cross (plus)
                case 1: t = new[] { 0, 0, 1, 0, 0, 1, 1, 1 }; break;             // Square
                case 2: t = new[] { 0, 0, 1, 0, 2, 0, 3, 0 }; break;             // Line
                case 3: t = new[] { 0, 0, 0, 1, 0, 2, 1, 2 }; break;             // L
                default: t = new[] { 0, 0, 1, 0, 1, 1, 2, 1 }; break;            // Z
            }
            for (int r = 0; r < (rot & 3); r++)
            {
                int maxY = 0;
                for (int i = 1; i < t.Length; i += 2) maxY = Math.Max(maxY, t[i]);
                var n = new int[t.Length];
                for (int i = 0; i < t.Length; i += 2) { n[i] = maxY - t[i + 1]; n[i + 1] = t[i]; }   // 90 degrees clockwise
                t = n;
            }
            return t;
        }

        public static void TileSize(int type, int rot, out int tw, out int th)
        {
            var t = Tiles(type, rot); tw = 0; th = 0;
            for (int i = 0; i < t.Length; i += 2) { tw = Math.Max(tw, t[i] + 1); th = Math.Max(th, t[i + 1] + 1); }
        }

        public int PieceW { get { int tw, th; TileSize(Type, Rot, out tw, out th); return tw * Tile; } }
        public int PieceH { get { int tw, th; TileSize(Type, Rot, out tw, out th); return th * Tile; } }

        // Grain value of the piece at (px, py) inside its box, 0 when empty.
        // Tones: a border ring per tile plus a seeded speckle of the two
        // alternates (colorAltChance) so the sand keeps a grainy texture.
        public byte PieceGrain(int px, int py)
        {
            var t = Tiles(Type, Rot);
            int tx = px / Tile, ty = py / Tile;
            for (int i = 0; i < t.Length; i += 2)
            {
                if (t[i] != tx || t[i + 1] != ty) continue;
                int color = IsRainbow ? Rainbow : Color;
                int lx = px % Tile, ly = py % Tile;
                int tone;
                if (lx == 0 || ly == 0 || lx == Tile - 1 || ly == Tile - 1) tone = 3;
                else
                {
                    uint h = (uint)(px * 73856093) ^ (uint)(py * 19349663) ^ (uint)(Pieces * 83492791);
                    h ^= h >> 13; h *= 0x5bd1e995; h ^= h >> 15;
                    double roll = (h & 0xFFFF) / 65536.0;
                    tone = roll < AltChance / 2 ? 1 : roll < AltChance ? 2 : 0;
                }
                return (byte)(color | (tone << 4));
            }
            return 0;
        }

        private void SpawnNext()
        {
            Type = NextType; Color = NextColor; Rot = 0; IsRainbow = false;
            NextType = RandomType(); NextColor = RandomColor();
            X = Math.Max(0, Math.Min(W - PieceW, (W - PieceW) / 2));   // StartInMiddle [D setting, I default]
            Y = 0; Fast = false;
        }

        private bool Collides(int x, int y, int rot)
        {
            int keep = Rot; Rot = rot;
            int pw = PieceW, ph = PieceH;
            bool hit = false;
            if (x < 0 || x + pw > W || y + ph > H) hit = true;
            for (int py = 0; py < ph && !hit; py++)
            {
                int gy = y + py; if (gy < 0) continue;
                for (int px = 0; px < pw; px++)
                {
                    if (Grid[gy * W + x + px] == 0) continue;
                    if (PieceGrain(px, py) != 0) { hit = true; break; }
                }
            }
            Rot = keep;
            return hit;
        }

        // Moves the piece toward a target column, stopping at sand or walls.
        public void MoveTo(int targetX)
        {
            if (Over) return;
            targetX = Math.Max(0, Math.Min(W - PieceW, targetX));
            int y = (int)Math.Floor(Y);
            while (X != targetX)
            {
                int nx = X + Math.Sign(targetX - X);
                if (Collides(nx, y, Rot)) break;
                X = nx;
            }
        }

        public bool Rotate()
        {
            if (Over) return false;
            int nr = (Rot + 1) & 3;
            int keep = Rot; Rot = nr; int pw = PieceW; Rot = keep;
            int y = (int)Math.Floor(Y);
            int[] shifts = { 0, -Tile / 2, Tile / 2, -Tile, Tile, -2 * Tile, 2 * Tile };
            foreach (int sh in shifts)
            {
                int nx = Math.Max(0, Math.Min(W - pw, X + sh));
                if (!Collides(nx, y, nr)) { Rot = nr; X = nx; return true; }
            }
            return false;
        }

        public void FastDrop() { if (!Over) Fast = true; }

        // ---------------- simulation ----------------

        public void Step()
        {
            if (Over) return;
            StepCount++;
            // falling piece (held while DropAndSettle lets the sand settle)
            double speed = _hold ? 0 : Fast ? FastSpeed : FallSpeed;
            double target = Y + speed;
            int from = (int)Math.Floor(Y), to = (int)Math.Floor(target);
            bool landed = false;
            for (int y = from + 1; y <= to; y++)
            {
                if (Collides(X, y, Rot)) { landed = true; Y = y - 1; break; }
            }
            if (!landed) { Y = target; if (Collides(X, (int)Math.Floor(Y) + 1, Rot)) { Y = Math.Floor(Y); landed = true; } }
            if (landed) Merge();
            // sand: two settling passes per step
            MovedLast = 0;
            for (int pass = 0; pass < 2; pass++) MovedLast += SettlePass(pass);
            if (MovedLast > 0) _dirty = true;
            _sinceLand++;
            if (_dirty && StepCount % 3 == 0) { _dirty = MovedLast > 0; CheckCompletions(); }
        }

        private void Merge()
        {
            _undo = ToSave();
            int y0 = (int)Math.Floor(Y), pw = PieceW, ph = PieceH;
            bool aboveLimit = false;
            for (int py = 0; py < ph; py++)
                for (int px = 0; px < pw; px++)
                {
                    byte g = PieceGrain(px, py);
                    if (g == 0) continue;
                    int gy = y0 + py, gx = X + px;
                    if (gy < 0 || gy >= H || gx < 0 || gx >= W) continue;
                    if (gy < LimitRow) aboveLimit = true;
                    Grid[gy * W + gx] = g;
                }
            Pieces++; Landings++; Combo = 0; _sinceLand = 0; _dirty = true;
            if (aboveLimit) { Over = true; return; }   // IsMergePieceGameOver [D]
            SpawnNext();
        }

        private int SettlePass(int pass)
        {
            int moved = 0;
            bool leftFirst = ((StepCount + pass) & 1) == 0;
            for (int y = H - 2; y >= 0; y--)
            {
                int row = y * W, below = row + W;
                bool ltr = ((y + StepCount + pass) & 1) == 0;
                for (int i = 0; i < W; i++)
                {
                    int x = ltr ? i : W - 1 - i;
                    byte g = Grid[row + x];
                    if (g == 0) continue;
                    if (Grid[below + x] == 0) { Grid[below + x] = g; Grid[row + x] = 0; moved++; continue; }
                    int d1 = leftFirst ? -1 : 1;
                    if ((Next() & 1) == 0) d1 = -d1;
                    int nx = x + d1;
                    if (nx >= 0 && nx < W && Grid[below + nx] == 0 && Grid[row + nx] == 0) { Grid[below + nx] = g; Grid[row + x] = 0; moved++; continue; }
                    nx = x - d1;
                    if (nx >= 0 && nx < W && Grid[below + nx] == 0 && Grid[row + nx] == 0) { Grid[below + nx] = g; Grid[row + x] = 0; moved++; }
                }
            }
            return moved;
        }

        // Removes every same-colour cluster that touches both side walls.
        public int CheckCompletions()
        {
            int removed = 0;
            for (int y = H - 1; y >= 0; y--)
            {
                byte g = Grid[y * W];
                if (g == 0) continue;
                int c = BaseColor(g);
                if (_mark[y * W] == _markId + 1) continue;
                var cluster = Flood(0, y, c);
                if (cluster == null) continue;
                RemoveCluster(cluster, c);
                removed++;
            }
            _markId += 2;
            return removed;
        }

        private List<int> Flood(int sx, int sy, int color)
        {
            int id = _markId + 1;
            int head = 0, tail = 0;
            _queue[tail++] = sy * W + sx; _mark[sy * W + sx] = id;
            bool right = false;
            while (head < tail)
            {
                int p = _queue[head++];
                int x = p % W, y = p / W;
                if (x == W - 1) right = true;
                if (x > 0) Visit(p - 1, color, id, ref tail);
                if (x < W - 1) Visit(p + 1, color, id, ref tail);
                if (y > 0) Visit(p - W, color, id, ref tail);
                if (y < H - 1) Visit(p + W, color, id, ref tail);
            }
            if (!right) return null;
            var list = new List<int>(tail);
            for (int i = 0; i < tail; i++) list.Add(_queue[i]);
            return list;
        }

        private void Visit(int p, int color, int id, ref int tail)
        {
            if (_mark[p] == id) return;
            byte g = Grid[p];
            if (g == 0) return;
            int c = BaseColor(g);
            if (c != color && c != Rainbow && color != Rainbow) return;
            _mark[p] = id; _queue[tail++] = p;
        }

        private void RemoveCluster(List<int> cells, int color)
        {
            var clear = new SandFallRefClear();
            clear.Color = color; clear.Grains = cells.Count; clear.Cells = cells.ToArray(); clear.Values = new byte[cells.Count];
            clear.MinY = H; clear.MaxY = 0;
            for (int i = 0; i < cells.Count; i++)
            {
                int p = cells[i]; clear.Values[i] = Grid[p]; Grid[p] = 0;
                int y = p / W; if (y < clear.MinY) clear.MinY = y; if (y > clear.MaxY) clear.MaxY = y;
            }
            Combo++;
            clear.Combo = Combo;
            clear.BoardCleared = GrainCount() == 0;
            clear.Points = PointsFor(cells.Count, Combo, clear.BoardCleared);
            Score += clear.Points; Lines++;
            Clears.Add(clear);
            _dirty = true;
        }

        // [I] one point per 8 grains, x combo, +500 for an empty board.
        public static int PointsFor(int grains, int combo, bool boardCleared)
        {
            return Math.Max(1, grains / 8) * Math.Max(1, combo) + (boardCleared ? 500 : 0);
        }

        public int GrainCount()
        {
            int n = 0;
            for (int i = 0; i < Grid.Length; i++) if (Grid[i] != 0) n++;
            return n;
        }

        public int HighestRow()
        {
            for (int i = 0; i < Grid.Length; i++) if (Grid[i] != 0) return i / W;
            return H;
        }

        public bool Settled { get { return MovedLast == 0; } }

        // Drops the current piece straight down and lets the sand settle (tests / instant motion).
        public void DropAndSettle(int maxSteps)
        {
            int start = Pieces;
            Fast = true;
            int n = 0;
            while (!Over && Pieces == start && n < maxSteps) { Step(); n++; }
            int calm = 0;
            _hold = true;
            while (!Over && n < maxSteps && calm < 3) { Step(); n++; calm = MovedLast == 0 ? calm + 1 : 0; }
            _hold = false;
            CheckCompletions();
        }

        // ---------------- power-ups ----------------

        public bool UseRainbow()
        {
            if (!CanRainbow) return false;
            IsRainbow = true; RainbowsLeft--; return true;
        }

        // Clear: removes the bottom 20 % of the stage.
        public int UseSweep()
        {
            if (!CanSweep) return 0;
            _undo = null;
            int rows = (int)Math.Round(H * ClearPercent), n = 0;
            for (int y = H - rows; y < H; y++) for (int x = 0; x < W; x++) { if (Grid[y * W + x] != 0) n++; Grid[y * W + x] = 0; }
            SweepsLeft--; _dirty = true;
            return n;
        }

        public int UseErase(int color)
        {
            if (!CanErase || color < 1 || color > Rainbow) return 0;
            _undo = null;
            int n = 0;
            for (int i = 0; i < Grid.Length; i++) if (Grid[i] != 0 && BaseColor(Grid[i]) == color) { Grid[i] = 0; n++; }
            if (n == 0) return 0;
            ErasesLeft--; _dirty = true;
            return n;
        }

        public List<int> ColorsOnBoard()
        {
            var seen = new bool[Rainbow + 1];
            for (int i = 0; i < Grid.Length; i++) if (Grid[i] != 0) seen[BaseColor(Grid[i])] = true;
            var list = new List<int>();
            for (int c = 1; c <= Rainbow; c++) if (seen[c]) list.Add(c);
            return list;
        }

        public bool Undo()
        {
            if (!CanUndo) return false;
            int undos = UndosLeft - 1, rainbows = RainbowsLeft, sweeps = SweepsLeft, erases = ErasesLeft;
            Load(_undo);
            _undo = null;
            UndosLeft = undos; RainbowsLeft = Math.Min(RainbowsLeft, rainbows); SweepsLeft = sweeps; ErasesLeft = erases;
            Clears.Clear();
            return true;
        }

        // ---------------- saves ----------------

        public SandFallRefSave ToSave()
        {
            var s = new SandFallRefSave();
            s.tier = Tier; s.rng = _rng; s.grid = Convert.ToBase64String(Grid); s.score = Score; s.lines = Lines; s.pieces = Pieces;
            s.type = Type; s.color = Color; s.rot = Rot; s.x = X; s.y = (float)Y; s.nextType = NextType; s.nextColor = NextColor;
            s.rainbow = IsRainbow; s.rainbows = RainbowsLeft; s.sweeps = SweepsLeft; s.erases = ErasesLeft; s.undos = UndosLeft; s.over = Over;
            return s;
        }

        private void Load(SandFallRefSave s)
        {
            var g = Convert.FromBase64String(s.grid);
            Array.Copy(g, Grid, Grid.Length);
            _rng = s.rng == 0 ? 7 : s.rng; Score = s.score; Lines = s.lines; Pieces = s.pieces;
            Type = s.type; Color = s.color; Rot = s.rot & 3; X = s.x; Y = s.y; NextType = s.nextType; NextColor = s.nextColor;
            IsRainbow = s.rainbow; RainbowsLeft = s.rainbows; SweepsLeft = s.sweeps; ErasesLeft = s.erases; UndosLeft = s.undos; Over = s.over;
            Fast = false; _dirty = true;
        }

        public static SandFallRefGame FromSave(SandFallRefSave s)
        {
            if (s == null) throw new ArgumentException("save");
            if (s.version != 1) throw new ArgumentException("version");
            if (s.tier < 0 || s.tier > 2) throw new ArgumentException("tier");
            if (s.grid == null) throw new ArgumentException("grid");
            byte[] g;
            try { g = Convert.FromBase64String(s.grid); } catch (FormatException) { throw new ArgumentException("grid encoding"); }
            if (g.Length != W * H) throw new ArgumentException("grid size");
            foreach (byte b in g) { if (b != 0 && (BaseColor(b) < 1 || BaseColor(b) > Rainbow)) throw new ArgumentException("grain"); }
            if (s.type < 0 || s.type >= PieceTypes || s.nextType < 0 || s.nextType >= PieceTypes) throw new ArgumentException("type");
            if (s.color < 1 || s.color > Colors || s.nextColor < 1 || s.nextColor > Colors) throw new ArgumentException("color");
            if (float.IsNaN(s.y) || s.y < 0 || s.y > H) throw new ArgumentException("y");
            if (s.score < 0 || s.lines < 0 || s.rainbows < 0 || s.sweeps < 0 || s.erases < 0 || s.undos < 0
                || s.rainbows > StartStock || s.sweeps > StartStock || s.erases > StartStock || s.undos > StartStock) throw new ArgumentException("counters");
            var game = new SandFallRefGame(s.tier, 1);
            game.Load(s);
            int tw, th; TileSize(game.Type, game.Rot, out tw, out th);
            if (game.X < 0 || game.X + tw * Tile > W) throw new ArgumentException("x");
            return game;
        }
    }
}
