using System;
using System.Collections.Generic;

namespace PocketArcade
{
    // Fruit merge (95_WATERMELON) reference model. Independent C# 5 code; the
    // numbers come from the serialized WatermelonGame component of the APK
    // prefab (UIReview/apk-ui-analysis-20261130/95_WATERMELON.md):
    // [D] modelGameArea 731 x 903 and modelFruitSizes 52..424 (11 fruits),
    // gravity scale 2 (Physics2D -9.81), initialDropSpeed -6, linearDrag 0.1,
    // angularDrag 0.6, fruit material friction 0.15 / bounce 0.16, wall
    // material 0.4 / 0.1, weightIncreasePower 1.3, extraWeightFirstDrop x1.75
    // +0.2, outOfBoundsBaseTimeLimit 2200 ms, outOfBoundsLeniency 0.17,
    // initialHighestIndex 4, numPreviewFruits 3 / 2 / 1 and outOfBoundsTopY
    // 6.7 / 6.4 / 6.1 for Easy / Medium / Hard, maxSweepsPerGame 1, fixed step
    // 0.02 s, overlapFixAmountPerFrame 0.1.
    // [I] world unit = 731 / 15.64 px (the arena's inner width), floor top at -13.32,
    // circle-only colliders (the prefab offers useOnlyCircleColliders), the
    // scoring table, undo stock and the sweep target are our own design.
    [Serializable]
    public sealed class FruitMergeRefSave
    {
        public int version = 1;
        public int tier;
        public uint rng;
        public int score;
        public int drops;
        public int current;
        public int[] queue;
        public int[] kinds;
        public float[] xs;
        public float[] ys;
        public float[] vxs;
        public float[] vys;
        public float[] angles;
        public bool[] touched;
        public int undos;
        public int sweeps;
        public int watermelons;
        public int highest;
        public float aim;
        public bool over;
    }

    public sealed class FruitMergeRefFruit
    {
        public int Id;
        public int Kind;
        public double X, Y, VX, VY, Angle, Spin;
        public bool Touched;      // has hit a wall or another fruit since it was dropped
        public bool FirstDrop;    // still falling from the drop (extra weight)
        public double OutTime;    // seconds spent above the top line
        public double Age;
        public double R { get { return FruitMergeRefGame.Radius(Kind); } }
        public double Mass { get { return FruitMergeRefGame.MassOf(Kind) * (FirstDrop ? 1.75 : 1) + (FirstDrop ? .2 : 0); } }
        public FruitMergeRefFruit Clone()
        {
            var f = new FruitMergeRefFruit();
            f.Id = Id; f.Kind = Kind; f.X = X; f.Y = Y; f.VX = VX; f.VY = VY; f.Angle = Angle; f.Spin = Spin;
            f.Touched = Touched; f.FirstDrop = FirstDrop; f.OutTime = OutTime; f.Age = Age;
            return f;
        }
    }

    // One merge (or a watermelon pair vanishing) for the view to animate.
    public sealed class FruitMergeRefEvent
    {
        public int Kind;        // kind created (11 = two watermelons vanished)
        public double X, Y;
        public int Points;
        public int NewId;       // id of the created fruit (-1 when none)
        public int GoneA, GoneB;
    }

    public sealed class FruitMergeRefGame
    {
        public const int Kinds = 11;
        public const double Width = 731, Height = 903;          // [D] modelGameArea
        public const double Unit = 731.0 / 15.64;                 // [D] arena inner width 15.64 units (walls at +-8.3, 0.8 thick) = modelGameArea width [I]
        public const double Gravity = 9.81 * 2.0 * Unit;          // [D] Physics2D -9.81 x gravity 2
        public const double DropSpeed = 6 * Unit;                 // [D] initialDropSpeed -6
        public const double LinearDrag = .1, AngularDrag = .6;   // [D]
        public const double FruitFriction = .15, FruitBounce = .16, WallFriction = .4, WallBounce = .1; // [D] PhysicsMaterial2D
        public const double FixedStep = .02;                      // [D] TimeManager
        public const int SubSteps = 4;                            // [I]
        public const double OutLimit = 2.2;                       // [D] outOfBoundsBaseTimeLimit 2200 ms
        public const double OutLeniency = .17;                    // [D]
        public const double DropCooldown = .5;                    // [D] previewToDropPointMoveTime 0.5 (as the re-arm delay [I])
        public const int SpawnHighest = 4;                        // [D] initialHighestIndex
        public const int MaxSweeps = 1;                           // [D] maxSweepsPerGame
        public const int StartUndos = 3;                          // [I] offline stock
        public static readonly double[] Sizes = { 52, 67, 98, 116, 139, 177, 210, 255, 290, 356, 424 }; // [D] modelFruitSizes
        public static readonly double[] TopY = { 6.7, 6.4, 6.1 };      // [D] outOfBoundsTopY per tier
        public static readonly int[] PreviewCount = { 3, 2, 1 };       // [D] numPreviewFruits per tier
        public static readonly string[] Names = { "Blueberry", "Strawberry", "Raspberry", "Peach", "Lemon", "Plum", "Orange", "Apple", "Pineapple", "Melon", "Watermelon" };   // [D] obj1..obj11 sprites (our redraw)

        public static double Radius(int kind) { return Sizes[Math.Max(0, Math.Min(Kinds - 1, kind))] / 2; }
        public static double MassOf(int kind) { return Math.Pow(1.3, kind); }             // [D] baseWeight 1, weightIncreasePower 1.3
        public static int PointsFor(int created) { return (created + 1) * (created + 2) / 2; } // [I] 1, 3, 6, 10 ... 66
        public const double FloorY = -13.32;                      // [D] WallBottom top face (render)
        public const double ArenaTopY = 7.24;                     // [D] Arena / grid top (render)
        public static double LineFor(int tier) { return (TopY[Clamp(tier)] - FloorY) * Unit; }

        public readonly int Tier;
        public readonly List<FruitMergeRefFruit> Fruits = new List<FruitMergeRefFruit>();
        public readonly List<int> Queue = new List<int>();
        public readonly List<FruitMergeRefEvent> Events = new List<FruitMergeRefEvent>();
        public int Current, Score, Drops, UndosLeft, SweepsLeft, Watermelons, Highest;
        public double Aim;
        public bool Over;
        public double Cooldown;
        public double Time;
        private uint _rng;
        private int _nextId = 1;
        private readonly List<FruitMergeRefSave> _history = new List<FruitMergeRefSave>();

        public double Line { get { return LineFor(Tier); } }
        public double SpawnY { get { return Line + Unit; } }   // [D] initialFruitPosYOff 1 (fruit centre one unit over the line [I])
        public double BoxTop { get { return (ArenaTopY - FloorY) * Unit; } }
        public bool CanDrop { get { return !Over && Cooldown <= 0; } }
        public bool CanUndo { get { return !Over && UndosLeft > 0 && _history.Count > 0; } }
        public bool CanSweep { get { return !Over && SweepsLeft > 0 && SweepTargets().Count > 0; } }
        public int HistoryCount { get { return _history.Count; } }

        public double Warning
        {
            get
            {
                double w = 0;
                foreach (var f in Fruits) w = Math.Max(w, f.OutTime / OutLimit);
                return Math.Min(1, w);
            }
        }

        private static int Clamp(int tier) { return tier < 0 ? 0 : tier > 2 ? 2 : tier; }

        public FruitMergeRefGame(int tier, int seed)
        {
            if (tier < 0 || tier > 2) throw new ArgumentException("tier");
            Tier = tier;
            _rng = (uint)seed * 2654435761u + 12345u; if (_rng == 0) _rng = 1;
            UndosLeft = StartUndos; SweepsLeft = MaxSweeps; Highest = 0;
            Current = NextKind();
            for (int i = 0; i < PreviewCount[tier]; i++) Queue.Add(NextKind());
            Aim = Width / 2;
        }

        private uint NextRaw() { _rng ^= _rng << 13; _rng ^= _rng >> 17; _rng ^= _rng << 5; return _rng; }
        private int NextKind() { return (int)(NextRaw() % (uint)(SpawnHighest + 1)); }

        public double ClampAim(double x)
        {
            double r = Radius(Current);
            return Math.Max(r, Math.Min(Width - r, x));
        }

        public void SetAim(double x) { Aim = ClampAim(x); }

        public FruitMergeRefFruit Find(int id)
        {
            foreach (var f in Fruits) if (f.Id == id) return f;
            return null;
        }

        // Releases the fruit in hand at the aim column.
        public FruitMergeRefFruit Drop()
        {
            if (!CanDrop) return null;
            PushHistory();
            var f = new FruitMergeRefFruit();
            f.Id = _nextId++; f.Kind = Current; f.X = ClampAim(Aim); f.Y = SpawnY; f.VY = -DropSpeed; f.FirstDrop = true;
            Fruits.Add(f);
            Drops++;
            Current = Queue.Count > 0 ? Queue[0] : NextKind();
            if (Queue.Count > 0) { Queue.RemoveAt(0); Queue.Add(NextKind()); }
            Aim = ClampAim(Aim);
            Cooldown = DropCooldown;
            return f;
        }

        // Advances the simulation by whole fixed steps.
        public void Advance(double seconds)
        {
            int steps = (int)Math.Round(seconds / FixedStep);
            for (int i = 0; i < steps && !Over; i++) Step();
        }

        // Runs until every fruit is (nearly) at rest or the limit is reached.
        public void Settle(double maxSeconds)
        {
            double t = 0; int calm = 0;
            while (t < maxSeconds && !Over)
            {
                Step(); t += FixedStep;
                calm = Resting() ? calm + 1 : 0;
                if (t > .3 && calm >= 15) break;
            }
        }

        public bool Resting()
        {
            foreach (var f in Fruits) if (Math.Abs(f.VX) > 6 || Math.Abs(f.VY) > 6 || !f.Touched) return false;
            return true;
        }

        public void Step()
        {
            if (Over) return;
            double h = FixedStep / SubSteps;
            for (int s = 0; s < SubSteps; s++)
            {
                foreach (var f in Fruits)
                {
                    f.VY -= Gravity * h;
                    double damp = 1 / (1 + LinearDrag * h);
                    f.VX *= damp; f.VY *= damp;
                    f.Spin *= 1 / (1 + AngularDrag * h);
                    f.X += f.VX * h; f.Y += f.VY * h; f.Angle += f.Spin * h;
                }
                for (int it = 0; it < 4; it++) Collide();
                MergeTouching();
            }
            Time += FixedStep;
            if (Cooldown > 0) Cooldown = Math.Max(0, Cooldown - FixedStep);
            bool lost = false;
            foreach (var f in Fruits)
            {
                f.Age += FixedStep;
                // Counted once the fruit has landed; leniency lets its top poke a little over the line.
                bool above = f.Touched && f.Y + f.R * (1 - 2 * OutLeniency) > Line;
                f.OutTime = above ? f.OutTime + FixedStep : 0;
                if (f.OutTime >= OutLimit) lost = true;
            }
            if (lost) Over = true;
        }

        private void Collide()
        {
            int n = Fruits.Count;
            for (int i = 0; i < n; i++)
            {
                var a = Fruits[i];
                double r = a.R;
                if (a.X - r < 0) Wall(a, 1, 0, r - a.X);
                if (a.X + r > Width) Wall(a, -1, 0, a.X + r - Width);
                if (a.Y - r < 0) Wall(a, 0, 1, r - a.Y);
            }
            for (int i = 0; i < n; i++)
            {
                var a = Fruits[i];
                for (int j = i + 1; j < n; j++)
                {
                    var b = Fruits[j];
                    double dx = b.X - a.X, dy = b.Y - a.Y, rr = a.R + b.R;
                    if (Math.Abs(dx) > rr || Math.Abs(dy) > rr) continue;
                    double d2 = dx * dx + dy * dy;
                    if (d2 >= rr * rr) continue;
                    double d = Math.Sqrt(d2);
                    double nx = d > 1e-9 ? dx / d : 0, ny = d > 1e-9 ? dy / d : 1;
                    Pair(a, b, nx, ny, rr - d);
                }
            }
        }

        // Static contact with a wall or the floor; (nx, ny) points into the box.
        private void Wall(FruitMergeRefFruit a, double nx, double ny, double depth)
        {
            a.X += nx * depth; a.Y += ny * depth;
            if (a.FirstDrop) { a.FirstDrop = false; }
            a.Touched = true;
            double r = a.R, m = a.Mass, inertia = .5 * m * r * r;
            double rx = -nx * r, ry = -ny * r;                       // contact point from the centre
            double cvx = a.VX - a.Spin * ry, cvy = a.VY + a.Spin * rx;
            double vn = cvx * nx + cvy * ny;
            if (vn >= 0) return;
            double e = Math.Abs(vn) < 40 ? 0 : WallBounce;
            double jn = -(1 + e) * vn * m;
            a.VX += jn * nx / m; a.VY += jn * ny / m;
            double tx = -ny, ty = nx;
            cvx = a.VX - a.Spin * ry; cvy = a.VY + a.Spin * rx;
            double vt = cvx * tx + cvy * ty;
            double rt = rx * ty - ry * tx;
            double jt = -vt / (1 / m + rt * rt / inertia);
            double mu = Math.Sqrt(FruitFriction * WallFriction) * 2.2; // [I] combined, rolling-friendly
            double lim = mu * jn;
            if (jt > lim) jt = lim; else if (jt < -lim) jt = -lim;
            a.VX += jt * tx / m; a.VY += jt * ty / m;
            a.Spin += (rx * jt * ty - ry * jt * tx) / inertia;
        }

        private void Pair(FruitMergeRefFruit a, FruitMergeRefFruit b, double nx, double ny, double depth)
        {
            double ma = a.Mass, mb = b.Mass, wa = 1 / ma, wb = 1 / mb, sum = wa + wb;
            // overlapFixAmountPerFrame 0.1: a growing fruit pushes its neighbours away gradually.
            double fix = Math.Min(depth, .1 * Unit / SubSteps * 2);
            if (depth > fix && depth - fix < 1) fix = depth;
            a.X -= nx * fix * wa / sum; a.Y -= ny * fix * wa / sum;
            b.X += nx * fix * wb / sum; b.Y += ny * fix * wb / sum;
            if (a.FirstDrop || b.FirstDrop) { a.FirstDrop = false; b.FirstDrop = false; }
            a.Touched = true; b.Touched = true;
            double ra = a.R, rb = b.R, ia = .5 * ma * ra * ra, ib = .5 * mb * rb * rb;
            double rax = nx * ra, ray = ny * ra, rbx = -nx * rb, rby = -ny * rb;
            double avx = a.VX - a.Spin * ray, avy = a.VY + a.Spin * rax;
            double bvx = b.VX - b.Spin * rby, bvy = b.VY + b.Spin * rbx;
            double vn = (bvx - avx) * nx + (bvy - avy) * ny;
            if (vn >= 0) return;
            double e = Math.Abs(vn) < 40 ? 0 : FruitBounce;
            double jn = -(1 + e) * vn / sum;
            a.VX -= jn * nx * wa; a.VY -= jn * ny * wa;
            b.VX += jn * nx * wb; b.VY += jn * ny * wb;
            double tx = -ny, ty = nx;
            avx = a.VX - a.Spin * ray; avy = a.VY + a.Spin * rax;
            bvx = b.VX - b.Spin * rby; bvy = b.VY + b.Spin * rbx;
            double vt = (bvx - avx) * tx + (bvy - avy) * ty;
            double rta = rax * ty - ray * tx, rtb = rbx * ty - rby * tx;
            double jt = -vt / (sum + rta * rta / ia + rtb * rtb / ib);
            double lim = FruitFriction * 2.2 * jn;   // [I] tuned so piles do not slide like ice
            if (jt > lim) jt = lim; else if (jt < -lim) jt = -lim;
            a.VX -= jt * tx * wa; a.VY -= jt * ty * wa;
            b.VX += jt * tx * wb; b.VY += jt * ty * wb;
            a.Spin -= (rax * jt * ty - ray * jt * tx) / ia;
            b.Spin += (rbx * jt * ty - rby * jt * tx) / ib;
        }

        private void MergeTouching()
        {
            for (int i = 0; i < Fruits.Count; i++)
            {
                var a = Fruits[i];
                for (int j = i + 1; j < Fruits.Count; j++)
                {
                    var b = Fruits[j];
                    if (a.Kind != b.Kind) continue;
                    double dx = b.X - a.X, dy = b.Y - a.Y, rr = a.R + b.R + 1.5;
                    if (dx * dx + dy * dy > rr * rr) continue;
                    MergePair(a, b);
                    i = -1; break;   // list changed: rescan
                }
            }
        }

        private void MergePair(FruitMergeRefFruit a, FruitMergeRefFruit b)
        {
            var ev = new FruitMergeRefEvent();
            ev.X = (a.X + b.X) / 2; ev.Y = (a.Y + b.Y) / 2; ev.GoneA = a.Id; ev.GoneB = b.Id; ev.NewId = -1;
            Fruits.Remove(a); Fruits.Remove(b);
            if (a.Kind >= Kinds - 1)
            {
                // Two watermelons: both vanish with the top bonus (designed).
                ev.Kind = Kinds; ev.Points = PointsFor(Kinds);
                Watermelons++;
            }
            else
            {
                var f = new FruitMergeRefFruit();
                f.Id = _nextId++; f.Kind = a.Kind + 1;
                f.X = ev.X; f.Y = ev.Y;
                f.VX = (a.VX + b.VX) / 2; f.VY = (a.VY + b.VY) / 2;
                f.Touched = true; f.Spin = (a.Spin + b.Spin) / 2;
                // Keep the bigger fruit inside the box at once; neighbours are pushed gradually.
                double r = f.R;
                if (f.X < r) f.X = r; if (f.X > Width - r) f.X = Width - r; if (f.Y < r) f.Y = r;
                Fruits.Add(f);
                ev.Kind = f.Kind; ev.Points = PointsFor(f.Kind); ev.NewId = f.Id;
                if (f.Kind > Highest) Highest = f.Kind;
                if (f.Kind == Kinds - 1) Watermelons++;
            }
            Score += ev.Points;
            Events.Add(ev);
        }

        // Sweep power: removes every fruit of the three smallest kinds on the board (designed target).
        public List<FruitMergeRefFruit> SweepTargets()
        {
            var kinds = new List<int>();
            foreach (var f in Fruits) if (!kinds.Contains(f.Kind)) kinds.Add(f.Kind);
            kinds.Sort();
            var list = new List<FruitMergeRefFruit>();
            int keep = Math.Min(3, kinds.Count);
            foreach (var f in Fruits) { int idx = kinds.IndexOf(f.Kind); if (idx >= 0 && idx < keep && f.Kind <= 4) list.Add(f); }
            list.Sort((p, q) => p.Y.CompareTo(q.Y));
            return list;
        }

        public List<int> Sweep()
        {
            var ids = new List<int>();
            if (!CanSweep) return ids;
            PushHistory();
            foreach (var f in SweepTargets()) { ids.Add(f.Id); Fruits.Remove(f); }
            SweepsLeft--;
            foreach (var f in Fruits) f.OutTime = 0;
            return ids;
        }

        public bool Undo()
        {
            if (!CanUndo) return false;
            var save = _history[_history.Count - 1];
            _history.RemoveAt(_history.Count - 1);
            int undos = UndosLeft - 1, sweeps = SweepsLeft;
            Load(save);
            UndosLeft = undos; SweepsLeft = Math.Min(SweepsLeft, sweeps) ;
            Events.Clear(); Cooldown = 0;
            return true;
        }

        private void PushHistory()
        {
            _history.Add(ToSave());
            if (_history.Count > 3) _history.RemoveAt(0);
        }

        public FruitMergeRefSave ToSave()
        {
            var s = new FruitMergeRefSave();
            s.tier = Tier; s.rng = _rng; s.score = Score; s.drops = Drops; s.current = Current; s.queue = Queue.ToArray();
            int n = Fruits.Count;
            s.kinds = new int[n]; s.xs = new float[n]; s.ys = new float[n]; s.vxs = new float[n]; s.vys = new float[n]; s.angles = new float[n]; s.touched = new bool[n];
            for (int i = 0; i < n; i++)
            {
                var f = Fruits[i];
                s.kinds[i] = f.Kind; s.xs[i] = (float)f.X; s.ys[i] = (float)f.Y; s.vxs[i] = (float)f.VX; s.vys[i] = (float)f.VY;
                s.angles[i] = (float)f.Angle; s.touched[i] = f.Touched;
            }
            s.undos = UndosLeft; s.sweeps = SweepsLeft; s.watermelons = Watermelons; s.highest = Highest; s.aim = (float)Aim; s.over = Over;
            return s;
        }

        private void Load(FruitMergeRefSave s)
        {
            _rng = s.rng == 0 ? 1 : s.rng; Score = s.score; Drops = s.drops; Current = s.current;
            Queue.Clear(); Queue.AddRange(s.queue);
            Fruits.Clear();
            for (int i = 0; i < s.kinds.Length; i++)
            {
                var f = new FruitMergeRefFruit();
                f.Id = _nextId++; f.Kind = s.kinds[i]; f.X = s.xs[i]; f.Y = s.ys[i]; f.VX = s.vxs[i]; f.VY = s.vys[i];
                f.Angle = s.angles[i]; f.Touched = s.touched[i];
                Fruits.Add(f);
            }
            UndosLeft = s.undos; SweepsLeft = s.sweeps; Watermelons = s.watermelons; Highest = s.highest; Aim = s.aim; Over = s.over;
        }

        public static FruitMergeRefGame FromSave(FruitMergeRefSave s)
        {
            if (s == null) throw new ArgumentException("save");
            if (s.version != 1) throw new ArgumentException("version");
            if (s.tier < 0 || s.tier > 2) throw new ArgumentException("tier");
            if (s.queue == null || s.queue.Length != PreviewCount[s.tier]) throw new ArgumentException("queue");
            if (s.kinds == null || s.xs == null || s.ys == null || s.vxs == null || s.vys == null || s.angles == null || s.touched == null) throw new ArgumentException("fruit");
            int n = s.kinds.Length;
            if (s.xs.Length != n || s.ys.Length != n || s.vxs.Length != n || s.vys.Length != n || s.angles.Length != n || s.touched.Length != n || n > 200) throw new ArgumentException("fruit length");
            if (s.current < 0 || s.current > SpawnHighest) throw new ArgumentException("current");
            foreach (int q in s.queue) if (q < 0 || q > SpawnHighest) throw new ArgumentException("queue kind");
            for (int i = 0; i < n; i++)
            {
                if (s.kinds[i] < 0 || s.kinds[i] >= Kinds) throw new ArgumentException("kind");
                if (float.IsNaN(s.xs[i]) || float.IsNaN(s.ys[i]) || float.IsInfinity(s.xs[i]) || float.IsInfinity(s.ys[i])) throw new ArgumentException("position");
                if (s.xs[i] < -50 || s.xs[i] > Width + 50 || s.ys[i] < -50 || s.ys[i] > 3000) throw new ArgumentException("position range");
                if (float.IsNaN(s.vxs[i]) || float.IsNaN(s.vys[i]) || float.IsNaN(s.angles[i])) throw new ArgumentException("velocity");
            }
            if (s.score < 0 || s.drops < 0 || s.undos < 0 || s.undos > StartUndos || s.sweeps < 0 || s.sweeps > MaxSweeps) throw new ArgumentException("counters");
            if (float.IsNaN(s.aim)) throw new ArgumentException("aim");
            var g = new FruitMergeRefGame(s.tier, 1);
            g.Load(s);
            g.Aim = g.ClampAim(g.Aim);
            return g;
        }
    }
}
