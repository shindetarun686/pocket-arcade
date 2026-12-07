using System;
using System.Collections.Generic;

namespace PocketArcade
{
    // Animal Stack (128_ANIMALTOWER) reference model. Independent C# 5 code:
    // a small 2D rigid-body solver (convex polygons, SAT contacts, sequential
    // impulses with friction) plus the turn rules. Numbers from the APK
    // AnimalTowerSettings asset (UIReview/apk-ui-analysis-20261130/
    // 128_ANIMALTOWER.md) [D]: animalGravityScale 0.38 (Physics2D -9.81),
    // spawnOffset 1, initialMass 0.01 -> massAfterStable 1, drag 0 / 0.05 ->
    // 0.5 / 0.5 after the first collision, stableLinear 0.2, stableAngular 3,
    // stableDurationToConsiderStackStable 0.4 s, maxWaitTimeToAnimalStabilize
    // 20 s, stabilization curve 0 until 8 s rising to 1 at 15 s,
    // rotationAmountOnTouch 30, heightToScore 10, camera width 6.5, bot
    // raycasts 61 over 5.9 units, deviation coefficients 1 / 0.2 / -0.006 /
    // 0.075, contactCountPercentage 0.8, delayForBotPlay 2, bot speed 1.5,
    // botRotationIntervalTime 0.21, per-tier bot drag / rotation / position
    // noise, per-tier animal class weights and scoreToRemoveBigAnimals
    // 40 / 50 / 60, three tiers (difficulty intervals Easy / Medium / Hard).
    // [I] the animals' outlines (our own convex shapes), platform size,
    // friction, solver iterations and how the deviation terms combine.
    [Serializable]
    public sealed class AnimalStackRefSave
    {
        public int version = 1;
        public int tier;
        public bool vsBot = true;
        public uint rng;
        public int turn;
        public int first;
        public int current;
        public int last = -1;
        public int[] kinds;
        public int[] owners;
        public float[] xs;
        public float[] ys;
        public float[] angles;
        public int[] wins;
        public int drops;
        public int best;
    }

    public sealed class AnimalStackRefBody
    {
        public int Id, Kind = -1, Owner = -1;
        public double X, Y, A, VX, VY, W;
        public double InvMass, InvI, Mass, Inertia, Area, UnitInertia;
        public double[] LX, LY;          // local convex outline (CCW, centroid at 0)
        public double[] WX, WY;          // world outline cache
        public int[] PS, PL;             // convex part slices (start, length) inside LX/LY
        public double LinDrag, AngDrag;
        public bool Static, Touched;
        public double Bottom, Top, HalfW;   // local extents

        public void SetMass(double m)
        {
            if (Static) { InvMass = 0; InvI = 0; Mass = 0; return; }
            Mass = m; InvMass = 1 / m; Inertia = m * UnitInertia; InvI = 1 / Inertia;
        }

        public void Update()
        {
            double c = Math.Cos(A), s = Math.Sin(A);
            for (int i = 0; i < LX.Length; i++) { WX[i] = X + c * LX[i] - s * LY[i]; WY[i] = Y + s * LX[i] + c * LY[i]; }
        }

        public double MinY() { double m = double.MaxValue; for (int i = 0; i < WY.Length; i++) m = Math.Min(m, WY[i]); return m; }
        public double MaxY() { double m = double.MinValue; for (int i = 0; i < WY.Length; i++) m = Math.Max(m, WY[i]); return m; }
    }

    public sealed class AnimalStackRefAnimal
    {
        public string Name;
        public int Class;          // 0 easy, 1 medium, 2 hard (AnimalTowerAnimalData.difficulty [D])
        public double[] X, Y;      // all convex parts, concatenated, centred on the combined area centroid
        public int[] PS, PL, Tone; // part slices and colour tone per part (0 main, 1 light, 2 dark)
        public double EyeX, EyeY;
        public AnimalStackRefAnimal(string name, int cls, double eyeX, double eyeY, int[] tones, params double[][] parts)
        {
            Name = name; Class = cls; Tone = tones;
            var xs = new List<double>(); var ys = new List<double>();
            PS = new int[parts.Length]; PL = new int[parts.Length];
            double area = 0, cx = 0, cy = 0;
            for (int k = 0; k < parts.Length; k++)
            {
                double[] hx, hy; AnimalStackRefWorld.Hull(parts[k], false, out hx, out hy);
                PS[k] = xs.Count; PL[k] = hx.Length;
                xs.AddRange(hx); ys.AddRange(hy);
                for (int i = 0; i < hx.Length; i++)
                {
                    double x0 = hx[i], y0 = hy[i], x1 = hx[(i + 1) % hx.Length], y1 = hy[(i + 1) % hx.Length];
                    double cr = x0 * y1 - x1 * y0; area += cr; cx += (x0 + x1) * cr; cy += (y0 + y1) * cr;
                }
            }
            area /= 2; cx /= 6 * area; cy /= 6 * area;
            X = new double[xs.Count]; Y = new double[ys.Count];
            for (int i = 0; i < X.Length; i++) { X[i] = xs[i] - cx; Y[i] = ys[i] - cy; }
            EyeX = eyeX - cx; EyeY = eyeY - cy;
        }
    }

    public sealed class AnimalStackRefWorld
    {
        public const double Gravity = -9.81 * .38;          // [D] animalGravityScale 0.38
        public const double Friction = .7;                  // [I]
        public const int Iterations = 14, SubSteps = 2;     // [I]
        public const double Slop = .005, Baumgarte = .2;    // [I] (Physics2D BaumgarteScale 0.2 [D])
        public readonly List<AnimalStackRefBody> Bodies = new List<AnimalStackRefBody>();
        public double HelpDamping;                          // extra damping while the stack is helped to settle
        private int _nextId = 1;

        // Convex hull (CCW) of a flat x,y list, recentred on its area centroid.
        public static void Hull(double[] pts, out double[] hx, out double[] hy) { Hull(pts, true, out hx, out hy); }

        public static void Hull(double[] pts, bool recentre, out double[] hx, out double[] hy)
        {
            int n = pts.Length / 2;
            var idx = new List<int>();
            for (int i = 0; i < n; i++) idx.Add(i);
            idx.Sort((a, b) => pts[2 * a] != pts[2 * b] ? pts[2 * a].CompareTo(pts[2 * b]) : pts[2 * a + 1].CompareTo(pts[2 * b + 1]));
            var hull = new List<int>();
            for (int pass = 0; pass < 2; pass++)
            {
                int start = hull.Count;
                for (int k = 0; k < n; k++)
                {
                    int i = pass == 0 ? idx[k] : idx[n - 1 - k];
                    while (hull.Count >= start + 2)
                    {
                        int a = hull[hull.Count - 2], b = hull[hull.Count - 1];
                        double cr = (pts[2 * b] - pts[2 * a]) * (pts[2 * i + 1] - pts[2 * a + 1]) - (pts[2 * b + 1] - pts[2 * a + 1]) * (pts[2 * i] - pts[2 * a]);
                        if (cr > 1e-9) break;
                        hull.RemoveAt(hull.Count - 1);
                    }
                    hull.Add(i);
                }
                hull.RemoveAt(hull.Count - 1);
            }
            int m = hull.Count;
            hx = new double[m]; hy = new double[m];
            double area = 0, cx = 0, cy = 0;
            for (int i = 0; i < m; i++)
            {
                double x0 = pts[2 * hull[i]], y0 = pts[2 * hull[i] + 1], x1 = pts[2 * hull[(i + 1) % m]], y1 = pts[2 * hull[(i + 1) % m] + 1];
                double cr = x0 * y1 - x1 * y0; area += cr; cx += (x0 + x1) * cr; cy += (y0 + y1) * cr;
            }
            area /= 2; cx /= 6 * area; cy /= 6 * area;
            if (!recentre) { cx = 0; cy = 0; }
            for (int i = 0; i < m; i++) { hx[i] = pts[2 * hull[i]] - cx; hy[i] = pts[2 * hull[i] + 1] - cy; }
        }

        public AnimalStackRefBody Add(double[] lx, double[] ly, double x, double y, double angle, bool isStatic, double mass)
        {
            return Add(lx, ly, new[] { 0 }, new[] { lx.Length }, x, y, angle, isStatic, mass);
        }

        public AnimalStackRefBody Add(double[] lx, double[] ly, int[] ps, int[] pl, double x, double y, double angle, bool isStatic, double mass)
        {
            var b = new AnimalStackRefBody();
            b.Id = _nextId++; b.LX = (double[])lx.Clone(); b.LY = (double[])ly.Clone(); b.WX = new double[lx.Length]; b.WY = new double[lx.Length];
            b.PS = (int[])ps.Clone(); b.PL = (int[])pl.Clone();
            b.X = x; b.Y = y; b.A = angle; b.Static = isStatic;
            double area = 0, inertia = 0;
            for (int k = 0; k < ps.Length; k++)
            {
                int s0 = ps[k], n = pl[k];
                for (int i = 0; i < n; i++)
                {
                    double x0 = lx[s0 + i], y0 = ly[s0 + i], x1 = lx[s0 + (i + 1) % n], y1 = ly[s0 + (i + 1) % n];
                    double cr = x0 * y1 - x1 * y0;
                    area += cr / 2;
                    inertia += cr * (x0 * x0 + x0 * x1 + x1 * x1 + y0 * y0 + y0 * y1 + y1 * y1) / 12;
                }
            }
            b.Area = Math.Abs(area); b.UnitInertia = Math.Abs(inertia) / b.Area;
            b.SetMass(mass);
            double minY = 0, maxY = 0, maxX = 0;
            for (int i = 0; i < lx.Length; i++) { minY = Math.Min(minY, ly[i]); maxY = Math.Max(maxY, ly[i]); maxX = Math.Max(maxX, Math.Abs(lx[i])); }
            b.Bottom = minY; b.Top = maxY; b.HalfW = maxX;
            b.Update();
            Bodies.Add(b);
            return b;
        }

        public AnimalStackRefBody AddAnimal(AnimalStackRefAnimal an, double x, double y, double angle, double mass)
        {
            return Add(an.X, an.Y, an.PS, an.PL, x, y, angle, false, mass);
        }

        private struct Contact
        {
            public AnimalStackRefBody A, B;
            public double Nx, Ny, Rax, Ray, Rbx, Rby, Depth, Mn, Mt, Pn, Pt, Bias;
        }

        private readonly List<Contact> _contacts = new List<Contact>();

        public void Step(double dt, ICollection<AnimalStackRefBody> active)
        {
            double h = dt / SubSteps;
            for (int s = 0; s < SubSteps; s++) SubStep(h, active);
        }

        private void SubStep(double h, ICollection<AnimalStackRefBody> active)
        {
            foreach (var b in Bodies)
            {
                if (b.Static || !active.Contains(b)) continue;
                b.VY += Gravity * h;
                double ld = 1 / (1 + b.LinDrag * h), ad = 1 / (1 + b.AngDrag * h);
                b.VX *= ld; b.VY *= ld; b.W *= ad;
                if (HelpDamping > 0) { double k = 1 - HelpDamping * h * 4; b.VX *= k; b.VY *= k; b.W *= k; }
            }
            _contacts.Clear();
            for (int i = 0; i < Bodies.Count; i++)
            {
                var a = Bodies[i];
                for (int j = i + 1; j < Bodies.Count; j++)
                {
                    var b = Bodies[j];
                    bool aa = !a.Static && active.Contains(a), ba = !b.Static && active.Contains(b);
                    if (!aa && !ba) continue;
                    Collide(a, b, aa, ba, h);
                }
            }
            for (int it = 0; it < Iterations; it++)
            {
                for (int c = 0; c < _contacts.Count; c++)
                {
                    var k = _contacts[c];
                    var A = k.A; var B = k.B;
                    double dvx = (B.VX - B.W * k.Rby) - (A.VX - A.W * k.Ray);
                    double dvy = (B.VY + B.W * k.Rbx) - (A.VY + A.W * k.Rax);
                    double vn = dvx * k.Nx + dvy * k.Ny;
                    double dPn = k.Mn * (-vn + k.Bias);
                    double pn0 = k.Pn; k.Pn = Math.Max(pn0 + dPn, 0); dPn = k.Pn - pn0;
                    Apply(A, B, k, k.Nx * dPn, k.Ny * dPn);
                    dvx = (B.VX - B.W * k.Rby) - (A.VX - A.W * k.Ray);
                    dvy = (B.VY + B.W * k.Rbx) - (A.VY + A.W * k.Rax);
                    double tx = -k.Ny, ty = k.Nx;
                    double vt = dvx * tx + dvy * ty;
                    double dPt = k.Mt * (-vt);
                    double maxPt = Friction * k.Pn;
                    double pt0 = k.Pt; k.Pt = Math.Max(-maxPt, Math.Min(maxPt, pt0 + dPt)); dPt = k.Pt - pt0;
                    Apply(A, B, k, tx * dPt, ty * dPt);
                    _contacts[c] = k;
                }
            }
            foreach (var b in Bodies)
            {
                if (b.Static || !active.Contains(b)) continue;
                b.X += b.VX * h; b.Y += b.VY * h; b.A += b.W * h;
                b.Update();
            }
        }

        private static void Apply(AnimalStackRefBody A, AnimalStackRefBody B, Contact k, double px, double py)
        {
            A.VX -= px * A.InvMass; A.VY -= py * A.InvMass; A.W -= A.InvI * (k.Rax * py - k.Ray * px);
            B.VX += px * B.InvMass; B.VY += py * B.InvMass; B.W += B.InvI * (k.Rbx * py - k.Rby * px);
        }

        private static void Normal(AnimalStackRefBody p, int s0, int n, int i, out double nx, out double ny)
        {
            int a = s0 + i, b = s0 + (i + 1) % n;
            double ex = p.WX[b] - p.WX[a], ey = p.WY[b] - p.WY[a], len = Math.Sqrt(ex * ex + ey * ey);
            nx = ey / len; ny = -ex / len;   // outward for CCW
        }

        private static double MaxSeparation(AnimalStackRefBody a, int sa, int na, AnimalStackRefBody b, int sb, int nb, out int edge)
        {
            double best = double.MinValue; edge = 0;
            for (int i = 0; i < na; i++)
            {
                double nx, ny; Normal(a, sa, na, i, out nx, out ny);
                double min = double.MaxValue;
                for (int j = 0; j < nb; j++) min = Math.Min(min, (b.WX[sb + j] - a.WX[sa + i]) * nx + (b.WY[sb + j] - a.WY[sa + i]) * ny);
                if (min > best) { best = min; edge = i; }
            }
            return best;
        }

        private static void Box(AnimalStackRefBody b, int s0, int n, out double x0, out double y0, out double x1, out double y1)
        {
            x0 = y0 = double.MaxValue; x1 = y1 = double.MinValue;
            for (int i = s0; i < s0 + n; i++) { x0 = Math.Min(x0, b.WX[i]); x1 = Math.Max(x1, b.WX[i]); y0 = Math.Min(y0, b.WY[i]); y1 = Math.Max(y1, b.WY[i]); }
        }

        // Every convex part of a against every part of b.
        private void Collide(AnimalStackRefBody a, AnimalStackRefBody b, bool aActive, bool bActive, double h)
        {
            if (Math.Abs(a.X - b.X) > a.HalfW + b.HalfW + Math.Max(a.Top - a.Bottom, b.Top - b.Bottom) + .2 && !a.Static && !b.Static) return;
            for (int pa = 0; pa < a.PS.Length; pa++)
            {
                double ax0, ay0, ax1, ay1; Box(a, a.PS[pa], a.PL[pa], out ax0, out ay0, out ax1, out ay1);
                for (int pb = 0; pb < b.PS.Length; pb++)
                {
                    double bx0, by0, bx1, by1; Box(b, b.PS[pb], b.PL[pb], out bx0, out by0, out bx1, out by1);
                    if (ax0 > bx1 + .02 || bx0 > ax1 + .02 || ay0 > by1 + .02 || by0 > ay1 + .02) continue;
                    CollideParts(a, a.PS[pa], a.PL[pa], b, b.PS[pb], b.PL[pb], h);
                }
            }
        }

        // Polygon contact manifold (reference face / incident face clipping).
        private void CollideParts(AnimalStackRefBody a, int sa, int na, AnimalStackRefBody b, int sb, int nb, double h)
        {
            int ea, eb;
            double sepA = MaxSeparation(a, sa, na, b, sb, nb, out ea); if (sepA > .01) return;
            double sepB = MaxSeparation(b, sb, nb, a, sa, na, out eb); if (sepB > .01) return;
            AnimalStackRefBody rf, ic; int edge, rs, rn, cs, cn; bool flip;
            if (sepB > sepA + .001) { rf = b; rs = sb; rn = nb; ic = a; cs = sa; cn = na; edge = eb; flip = true; }
            else { rf = a; rs = sa; rn = na; ic = b; cs = sb; cn = nb; edge = ea; flip = false; }
            double nx, ny; Normal(rf, rs, rn, edge, out nx, out ny);
            double v1x = rf.WX[rs + edge], v1y = rf.WY[rs + edge], v2x = rf.WX[rs + (edge + 1) % rn], v2y = rf.WY[rs + (edge + 1) % rn];
            int inc = 0; double minDot = double.MaxValue;
            for (int i = 0; i < cn; i++) { double mx, my; Normal(ic, cs, cn, i, out mx, out my); double d = mx * nx + my * ny; if (d < minDot) { minDot = d; inc = i; } }
            double p1x = ic.WX[cs + inc], p1y = ic.WY[cs + inc], p2x = ic.WX[cs + (inc + 1) % cn], p2y = ic.WY[cs + (inc + 1) % cn];
            double tx = v2x - v1x, ty = v2y - v1y, tl = Math.Sqrt(tx * tx + ty * ty); tx /= tl; ty /= tl;
            double lo = v1x * tx + v1y * ty, hi = v2x * tx + v2y * ty;
            if (!Clip(ref p1x, ref p1y, ref p2x, ref p2y, tx, ty, lo, true)) return;
            if (!Clip(ref p1x, ref p1y, ref p2x, ref p2y, tx, ty, hi, false)) return;
            double cnx = flip ? -nx : nx, cny = flip ? -ny : ny;   // from a to b
            AddPoint(a, b, p1x, p1y, (p1x - v1x) * nx + (p1y - v1y) * ny, cnx, cny, h);
            AddPoint(a, b, p2x, p2y, (p2x - v1x) * nx + (p2y - v1y) * ny, cnx, cny, h);
        }

        private static bool Clip(ref double p1x, ref double p1y, ref double p2x, ref double p2y, double tx, double ty, double limit, bool keepAbove)
        {
            double d1 = (p1x * tx + p1y * ty) - limit, d2 = (p2x * tx + p2y * ty) - limit;
            if (!keepAbove) { d1 = -d1; d2 = -d2; }
            if (d1 < 0 && d2 < 0) return false;
            if (d1 < 0 || d2 < 0)
            {
                double t = d1 / (d1 - d2);
                double qx = p1x + (p2x - p1x) * t, qy = p1y + (p2y - p1y) * t;
                if (d1 < 0) { p1x = qx; p1y = qy; } else { p2x = qx; p2y = qy; }
            }
            return true;
        }

        private void AddPoint(AnimalStackRefBody a, AnimalStackRefBody b, double px, double py, double sep, double nx, double ny, double h)
        {
            if (sep > .01) return;
            var k = new Contact();
            k.A = a; k.B = b; k.Nx = nx; k.Ny = ny; k.Depth = -sep;
            k.Rax = px - a.X; k.Ray = py - a.Y; k.Rbx = px - b.X; k.Rby = py - b.Y;
            double rna = k.Rax * ny - k.Ray * nx, rnb = k.Rbx * ny - k.Rby * nx;
            k.Mn = 1 / (a.InvMass + b.InvMass + a.InvI * rna * rna + b.InvI * rnb * rnb);
            double tx = -ny, ty = nx;
            double rta = k.Rax * ty - k.Ray * tx, rtb = k.Rbx * ty - k.Rby * tx;
            k.Mt = 1 / (a.InvMass + b.InvMass + a.InvI * rta * rta + b.InvI * rtb * rtb);
            k.Bias = Math.Min(1.5, Baumgarte / h * Math.Max(0, k.Depth - Slop));
            a.Touched = true; b.Touched = true;
            _contacts.Add(k);
        }

        // Highest point of the bodies (and platform) under a vertical line, or NaN.
        public double SurfaceAt(double x, AnimalStackRefBody skip)
        {
            double best = double.NaN;
            foreach (var b in Bodies)
            {
                if (b == skip) continue;
                double top = EdgeY(b.WX, b.WY, b.PS, b.PL, x, true);
                if (!double.IsNaN(top) && (double.IsNaN(best) || top > best)) best = top;
            }
            return best;
        }

        // Max (or min) y over every part crossed by a vertical line, NaN if all miss.
        public static double EdgeY(double[] px, double[] py, int[] ps, int[] pl, double x, bool max)
        {
            double r = double.NaN;
            for (int k = 0; k < ps.Length; k++)
            {
                double y = EdgeY(px, py, ps[k], pl[k], x, max);
                if (!double.IsNaN(y) && (double.IsNaN(r) || (max ? y > r : y < r))) r = y;
            }
            return r;
        }

        public static double EdgeY(double[] px, double[] py, double x, bool max) { return EdgeY(px, py, 0, px.Length, x, max); }

        // Max (or min) y where a vertical line crosses one convex outline, NaN if it misses.
        public static double EdgeY(double[] px, double[] py, int s0, int n, double x, bool max)
        {
            double r = double.NaN;
            for (int i = 0; i < n; i++)
            {
                double x0 = px[s0 + i], y0 = py[s0 + i], x1 = px[s0 + (i + 1) % n], y1 = py[s0 + (i + 1) % n];
                if ((x < Math.Min(x0, x1)) || (x > Math.Max(x0, x1))) continue;
                double y = Math.Abs(x1 - x0) < 1e-9 ? (max ? Math.Max(y0, y1) : Math.Min(y0, y1)) : y0 + (y1 - y0) * (x - x0) / (x1 - x0);
                if (double.IsNaN(r) || (max ? y > r : y < r)) r = y;
            }
            return r;
        }
    }

    public sealed class AnimalStackRefMatch
    {
        public const int Aiming = 0, Falling = 1, Over = 2;
        public const double PlatformHalf = 2.99, PlatformDepth = .42;   // [D] Outline&Collider 5.98 x 0.42 units (reference render), top at y 0
        public const double ViewHalf = 3.25;                            // [D] CameraTargetWidth 6.5
        public const double SpawnOffset = 1.0;                          // [D]
        public const double StepTime = .02;                             // [D] fixed timestep
        public const double StableLinear = .2, StableAngular = 3 * Math.PI / 180, StableTime = .4, MaxWait = 20;   // [D] (angular read as deg/s)
        public const double InitialMass = .01, StableMass = 1;          // [D]
        public const double RotateStep = 30;                            // [D] rotationAmountOnTouch
        public const double HeightToScore = 10;                         // [D]
        public static readonly double[,] BotSettings = { { 0, .05, 1, .3 }, { 0, .5, 0, .1 }, { 2.5, 1, 0, 0 } };   // [D] linearDrag, angularDrag, rotationIndexRange, positionOffsetRange
        public static readonly double[,] ClassWeights = { { 5, 3, 1 }, { 3, 5, 2 }, { 2, 3, 4 } };                   // [D] easy/medium/hardWeights.defaultWeight
        public static readonly int[] RemoveBigAt = { 40, 50, 60 };                                                    // [D] scoreToRemoveBigAnimals
        public const int Rays = 61; public const double RayWidth = 5.9;                                              // [D]
        public const double CoefDeviation = 1, CoefFloor = .2, CoefSize = -.006, CoefPosition = .075, ContactShare = .8; // [D]

        // Our own animal outlines, built from a few convex parts at the original
        // animals' sizes (1-2.3 units wide) and difficulty classes [D sizes/classes, I shapes].
        public static readonly AnimalStackRefAnimal[] Animals =
        {
            Custom("Seal", 0, -.38, .4, new[] { 0, 0, 2 },
                new double[] { -.5, 0, .5, 0, .52, .1, .2, .2, -.3, .2 },
                new double[] { -.52, .1, -.28, .1, -.26, .42, -.36, .52, -.5, .48, -.56, .3 },
                new double[] { .4, 0, .64, 0, .62, .13, .46, .12 }),
            Quad("Wolf", 0, .78, .34, .3, .14, .34, .28, .2, 55, .32, false, 0, true, false),
            Custom("Koala", 0, .2, .8, new[] { 0, 0, 0, 0 },
                Oct(0, .3, .62, .6, .2), Oct(.06, .78, .58, .46, .16), Oct(-.2, .98, .2, .2, .07), Oct(.32, .98, .2, .2, .07)),
            Custom("Turtle", 0, .64, .34, new[] { 0, 1, 1, 1 },
                new double[] { -.52, .12, .48, .12, .38, .42, .1, .56, -.2, .54, -.44, .38 },
                Rect(.18, 0, .38, .16), Rect(-.46, 0, -.26, .16),
                new double[] { .42, .16, .72, .22, .78, .36, .62, .44, .46, .34 }),
            Quad("Capybara", 0, .82, .42, .14, .16, .36, .3, 0, 0, 0, false, 0, true, false),
            Quad("Horse", 1, .9, .4, .5, .13, .42, .22, .42, 62, .36, false, 0, true, false),
            Custom("Dolphin", 1, -.08, 1.42, new[] { 2, 0, 0, 2 },
                new double[] { -.05, 0, .25, 0, .18, .35, .04, .38 },
                new double[] { 0, .3, .28, .3, .38, .85, .22, 1.15, -.02, .95 },
                new double[] { -.05, .9, .24, 1.1, .18, 1.5, -.02, 1.62, -.3, 1.52, -.2, 1.2 },
                new double[] { .3, .7, .5, .62, .36, .86 }),
            Custom("Orca", 1, .5, .36, new[] { 0, 0, 0 },
                new double[] { -.72, .08, .55, 0, .74, .28, .5, .56, -.3, .52, -.68, .32 },
                new double[] { -.08, .48, .14, .52, .04, .98 },
                new double[] { -.82, .2, -.62, .12, -.6, .36 }),
            Custom("Ostrich", 1, .4, 1.65, new[] { 0, 1, 1, 1, 1 },
                new double[] { -.62, .78, .2, .72, .3, .95, 0, 1.12, -.5, 1.08, -.7, .95 },
                Rect(-.24, 0, -.14, .8), Rect(-.02, 0, .08, .78),
                new double[] { .12, .92, .24, .92, .42, 1.58, .32, 1.6 },
                new double[] { .26, 1.54, .48, 1.54, .58, 1.62, .44, 1.72, .3, 1.7 }),
            Quad("Ounce", 1, 1.08, .34, .34, .14, .32, .28, .18, 40, .52, false, 0, true, false),
            Quad("Giraffe", 2, .92, .42, .7, .12, .32, .2, .95, 58, .25, false, 0, true, false),
            Quad("Elephant", 2, 1.08, .68, .36, .24, .5, .5, 0, 0, .18, true, 0, false, false),
            Quad("Cow", 2, 1.22, .52, .44, .16, .36, .3, .14, 25, .3, false, 0, true, false),
            Quad("Camel", 2, .92, .42, .62, .13, .3, .2, .5, 72, .22, false, 2, true, false),
            Quad("Panda", 2, 1.2, .52, .26, .22, .48, .42, 0, 0, 0, false, 0, true, true)
        };

        private static double[] Rect(double x0, double y0, double x1, double y1) { return new[] { x0, y0, x1, y0, x1, y1, x0, y1 }; }

        private static double[] Oct(double cx, double cy, double w, double h, double c)
        {
            double x0 = cx - w / 2, x1 = cx + w / 2, y0 = cy - h / 2, y1 = cy + h / 2;
            return new[] { x0 + c, y0, x1 - c, y0, x1, y0 + c, x1, y1 - c, x1 - c, y1, x0 + c, y1, x0, y1 - c, x0, y0 + c };
        }

        private static AnimalStackRefAnimal Custom(string name, int cls, double ex, double ey, int[] tones, params double[][] parts)
        {
            return new AnimalStackRefAnimal(name, cls, ex, ey, tones, parts);
        }

        // Four-legged animal facing right: torso, back and front leg blocks, optional
        // neck, head, tail, trunk, humps and an ear.
        private static AnimalStackRefAnimal Quad(string name, int cls, double bw, double bh, double legH, double legW, double headW, double headH,
            double neckLen, double neckDeg, double tail, bool trunk, int humps, bool ear, bool darkLegs)
        {
            var parts = new List<double[]>(); var tones = new List<int>();
            double top = legH + bh;
            parts.Add(Oct(0, legH + bh / 2, bw, bh, Math.Min(bw, bh) * .3)); tones.Add(0);
            parts.Add(Rect(-bw / 2 + .03, 0, -bw / 2 + .03 + legW, legH + .08)); tones.Add(darkLegs ? 2 : 0);
            parts.Add(Rect(bw / 2 - .03 - legW, 0, bw / 2 - .03, legH + .08)); tones.Add(darkLegs ? 2 : 0);
            double hx, hy;
            if (neckLen > 0)
            {
                double a = neckDeg * Math.PI / 180, bx = bw / 2 - headH * .35, by = legH + bh * .75, nw = Math.Max(.1, headH * .55);
                double tx = bx + Math.Cos(a) * neckLen, ty = by + Math.Sin(a) * neckLen, px = -Math.Sin(a) * nw / 2, py = Math.Cos(a) * nw / 2;
                parts.Add(new[] { bx + px, by + py, bx - px, by - py, tx - px * .8, ty - py * .8, tx + px * .8, ty + py * .8 }); tones.Add(0);
                hx = tx + headW * .25; hy = ty + headH * .15;
            }
            else { hx = bw / 2 + headW * .2; hy = legH + bh * .72; }
            parts.Add(Oct(hx, hy, headW, headH, Math.Min(headW, headH) * .35)); tones.Add(0);
            if (ear) { double ex = hx - headW * .15, ey = hy + headH / 2; parts.Add(new[] { ex - .06, ey - .03, ex + .06, ey - .03, ex - .02, ey + .12 }); tones.Add(darkLegs ? 2 : 0); }
            if (tail > 0)
            {
                double tx0 = -bw / 2 + .04, ty0 = top - .08, tx1 = -bw / 2 - tail * .8, ty1 = top - .1 - tail * .55;
                parts.Add(new[] { tx0, ty0, tx0, ty0 - .09, tx1, ty1 - .03, tx1 - .02, ty1 + .04 }); tones.Add(2);
            }
            if (trunk) { parts.Add(new[] { hx + headW * .22, hy - .05, hx + headW * .46, hy - .05, hx + headW * .5, hy - headH * 1.05, hx + headW * .34, hy - headH * 1.05 }); tones.Add(0); }
            for (int i = 0; i < humps; i++)
            {
                double cx = -bw * .22 + i * bw * .3;
                parts.Add(new[] { cx - .17, top - .04, cx + .17, top - .04, cx + .09, top + .2, cx - .09, top + .2 }); tones.Add(0);
            }
            return new AnimalStackRefAnimal(name, cls, hx + headW * .2, hy + headH * .12, tones.ToArray(), parts.ToArray());
        }

        public readonly int Tier;
        public readonly bool VsBot;
        public readonly AnimalStackRefWorld World = new AnimalStackRefWorld();
        public AnimalStackRefBody Platform, Current;
        public int State, Turn, First, Loser = -1, Drops, Best;
        public int[] Wins = new int[2];
        public double TargetAngle;      // controlled animal angle in degrees
        public double FallTime, StableClock;
        public int LastKind = -1;
        public int LastTrials;
        private uint _rng;
        private readonly HashSet<AnimalStackRefBody> _active = new HashSet<AnimalStackRefBody>();

        public bool BotTurn { get { return VsBot && Turn == 1; } }
        public bool BigRemoved { get { return Score >= RemoveBigAt[Tier]; } }

        public AnimalStackRefMatch(int tier, bool vsBot, int first, int seed)
        {
            if (tier < 0 || tier > 2) throw new ArgumentException("tier");
            if (first < 0 || first > 1) throw new ArgumentException("first");
            Tier = tier; VsBot = vsBot; First = first; Turn = first;
            _rng = (uint)seed * 1103515245u + 12345u; if (_rng == 0) _rng = 99;
            Platform = World.Add(new[] { -PlatformHalf, PlatformHalf, PlatformHalf, -PlatformHalf }, new[] { -PlatformDepth, -PlatformDepth, 0.0, 0.0 }, 0, 0, 0, true, 0);
            Platform.Y = 0; Platform.Update();
            Spawn(ChooseAnimal());
        }

        private uint NextRaw() { _rng ^= _rng << 13; _rng ^= _rng >> 17; _rng ^= _rng << 5; return _rng; }
        private double NextDouble() { return (NextRaw() & 0xFFFFFF) / 16777216.0; }

        public int ChooseAnimal()
        {
            double[] w = { ClassWeights[Tier, 0], ClassWeights[Tier, 1], BigRemoved ? 0 : ClassWeights[Tier, 2] };
            double roll = NextDouble() * (w[0] + w[1] + w[2]);
            int cls = roll < w[0] ? 0 : roll < w[0] + w[1] ? 1 : 2;
            var pool = new List<int>();
            for (int i = 0; i < Animals.Length; i++) if (Animals[i].Class == cls && i != LastKind) pool.Add(i);
            int kind = pool[(int)(NextRaw() % (uint)pool.Count)];
            LastKind = kind;
            return kind;
        }

        public double StackTop()
        {
            double top = 0;
            foreach (var b in World.Bodies) if (b != Current && !b.Static) top = Math.Max(top, b.MaxY());
            return top;
        }

        public int Score { get { return (int)Math.Round(StackTop() * HeightToScore); } }

        private void Spawn(int kind)
        {
            var an = Animals[kind];
            TargetAngle = 0;
            double y = StackTop() + SpawnOffset - MinLocalY(an, 0);
            Current = World.AddAnimal(an, 0, y, 0, InitialMass);
            Current.Kind = kind; Current.Owner = Turn;
            State = Aiming; FallTime = 0; StableClock = 0;
        }

        private static double MinLocalY(AnimalStackRefAnimal an, double degrees)
        {
            double a = degrees * Math.PI / 180, c = Math.Cos(a), s = Math.Sin(a), m = 0;
            for (int i = 0; i < an.X.Length; i++) m = Math.Min(m, s * an.X[i] + c * an.Y[i]);
            return m;
        }

        public double MaxX()
        {
            if (Current == null) return ViewHalf;
            double hw = 0;
            foreach (double x in Current.WX) hw = Math.Max(hw, Math.Abs(x - Current.X));
            return ViewHalf - hw;
        }

        // DefineScreenBounds: the animal stays fully on screen.
        public void MoveTo(double x)
        {
            if (State != Aiming || Current == null) return;
            double lim = MaxX();
            Current.X = Math.Max(-lim, Math.Min(lim, x));
            Current.Update();
        }

        public void Rotate()
        {
            if (State != Aiming || Current == null) return;
            SetAngle(TargetAngle + RotateStep);
        }

        public void SetAngle(double degrees)
        {
            if (State != Aiming || Current == null) return;
            TargetAngle = ((degrees % 360) + 360) % 360;
            Current.A = TargetAngle * Math.PI / 180;
            Current.Y = StackTop() + SpawnOffset - MinLocalY(Animals[Current.Kind], TargetAngle);
            Current.Update();
            MoveTo(Current.X);
        }

        public bool Drop()
        {
            if (State != Aiming || Current == null) return false;
            State = Falling; FallTime = 0; StableClock = 0; Drops++;
            Current.VX = 0; Current.VY = 0; Current.W = 0; Current.Touched = false;
            Current.SetMass(InitialMass);
            if (BotTurn) { Current.LinDrag = BotSettings[Tier, 0]; Current.AngDrag = BotSettings[Tier, 1]; }
            else { Current.LinDrag = 0; Current.AngDrag = .05; }
            _active.Clear();
            foreach (var b in World.Bodies) if (!b.Static) { _active.Add(b); b.VX = b.VY = b.W = 0; }
            return true;
        }

        public void Step()
        {
            if (State != Falling) return;
            FallTime += StepTime;
            // stabilizationCurve: no help for 8 s, full help at 15 s.
            World.HelpDamping = FallTime <= 8 ? 0 : Math.Min(1, (FallTime - 8) / 7);
            World.Step(StepTime, _active);
            if (Current.Touched && Current.LinDrag < .5 && !BotTurn) { Current.LinDrag = .5; Current.AngDrag = .5; }   // after first collision [D]
            foreach (var b in World.Bodies)
            {
                if (b.Static) continue;
                if (b.Y < -2.5 || Math.Abs(b.X) > 6) { Loser = Turn; State = Over; Wins[1 - Turn]++; return; }   // fell off the platform
            }
            bool still = Current.Touched;
            foreach (var b in _active)
                if (Math.Sqrt(b.VX * b.VX + b.VY * b.VY) > StableLinear || Math.Abs(b.W) > StableAngular) { still = false; break; }
            StableClock = still ? StableClock + StepTime : 0;
            if (StableClock >= StableTime || FallTime >= MaxWait) Settled();
        }

        private void Settled()
        {
            foreach (var b in _active) { b.SetMass(StableMass); b.VX = b.VY = b.W = 0; b.LinDrag = .5; b.AngDrag = .5; }
            Current = null;
            Best = Math.Max(Best, Score);
            Turn = 1 - Turn;
            Spawn(ChooseAnimal());
        }

        // Runs the current drop until it settles or someone loses.
        public void Settle(double maxSeconds)
        {
            double t = 0;
            while (State == Falling && t < maxSeconds) { Step(); t += StepTime; }
        }

        // ---------------- bot (AnimalTowerDeviationCalculator, own formula) ----------------

        public double[] Surface()
        {
            var s = new double[Rays];
            for (int i = 0; i < Rays; i++) s[i] = World.SurfaceAt(-RayWidth / 2 + i * RayWidth / (Rays - 1), Current);
            return s;
        }

        // Best (x, angle) for the current animal; noise per tier when noisy.
        public void PlanBot(bool noisy, out double bestX, out double bestAngle)
        {
            var an = Animals[Current.Kind];
            var surface = Surface();
            double step = RayWidth / (Rays - 1);
            double bestScore = double.MaxValue, looseScore = double.MaxValue; bestX = 0; bestAngle = 0;
            double looseX = 0, looseAngle = 0;
            var cands = new List<double[]>();   // score, x, angle
            var loose = new List<double[]>();   // candidates without the support margin (tried last)
            for (int r = 0; r < 12; r++)
            {
                double deg = r * RotateStep, a = deg * Math.PI / 180, c = Math.Cos(a), sn = Math.Sin(a);
                int n = an.X.Length;
                var px = new double[n]; var py = new double[n];
                double minX = 0, maxX = 0;
                for (int i = 0; i < n; i++) { px[i] = c * an.X[i] - sn * an.Y[i]; py[i] = sn * an.X[i] + c * an.Y[i]; minX = Math.Min(minX, px[i]); maxX = Math.Max(maxX, px[i]); }
                int lo = (int)Math.Ceiling(minX / step), hi = (int)Math.Floor(maxX / step);
                int width = hi - lo + 1;
                if (width < 2) continue;
                var bottom = new double[width];
                double topMean = 0, topVar = 0;
                var topProfile = new double[width];
                for (int j = 0; j < width; j++)
                {
                    double b = AnimalStackRefWorld.EdgeY(px, py, an.PS, an.PL, (lo + j) * step, false); bottom[j] = double.IsNaN(b) ? 0 : b;
                    double tp = AnimalStackRefWorld.EdgeY(px, py, an.PS, an.PL, (lo + j) * step, true); topProfile[j] = double.IsNaN(tp) ? 0 : tp; topMean += topProfile[j];
                }
                topMean /= width;
                for (int j = 0; j < width; j++) topVar += (topProfile[j] - topMean) * (topProfile[j] - topMean);
                double topRough = Math.Sqrt(topVar / width), halfFoot = (maxX - minX) / 2;
                for (int ci = 0; ci < Rays; ci++)
                {
                    double cx = -RayWidth / 2 + ci * step;
                    if (Math.Abs(cx) + maxX > ViewHalf && Math.Abs(cx) - minX > ViewHalf) continue;
                    if (cx + minX < -ViewHalf || cx + maxX > ViewHalf) continue;
                    int supported = 0; double rest = double.MinValue;
                    for (int j = 0; j < width; j++)
                    {
                        int k = ci + lo + j;
                        if (k < 0 || k >= Rays || double.IsNaN(surface[k])) continue;
                        supported++; rest = Math.Max(rest, surface[k] - bottom[j]);
                    }
                    if (supported < ContactShare * width) continue;
                    double gapSum = 0, sMean = 0, sVar = 0; int touch = 0; double tMin = double.MaxValue, tMax = double.MinValue;
                    for (int j = 0; j < width; j++)
                    {
                        int k = ci + lo + j;
                        if (k < 0 || k >= Rays || double.IsNaN(surface[k])) continue;
                        double g = rest + bottom[j] - surface[k]; gapSum += g; sMean += surface[k];
                        if (g < .06) { touch++; double tx = (lo + j) * step; tMin = Math.Min(tMin, tx); tMax = Math.Max(tMax, tx); }
                    }
                    sMean /= supported;
                    for (int j = 0; j < width; j++) { int k = ci + lo + j; if (k >= 0 && k < Rays && !double.IsNaN(surface[k])) sVar += (surface[k] - sMean) * (surface[k] - sMean); }
                    if (touch == 0) continue;
                    // [I] lower resting height is preferred (tall animals lie down)
                    double score = CoefDeviation * gapSum / supported + CoefFloor * Math.Sqrt(sVar / supported) + CoefSize * width + CoefPosition * Math.Abs(cx)
                        + .6 * (rest - StackTop()) + .6 * topRough + (Math.Abs(cx) + halfFoot > PlatformHalf ? .4 : 0);   // [I] extra terms
                    if (score < looseScore) { looseScore = score; looseX = cx; looseAngle = deg; }
                    loose.Add(new[] { score + 1, cx, deg });
                    // [I] the centre of mass must sit over the touching footprint with a margin
                    double margin = Math.Max(.12, halfFoot * .3);
                    if (tMin > -margin || tMax < margin) continue;
                    cands.Add(new[] { score, cx, deg });
                    if (score < bestScore) { bestScore = score; bestX = cx; bestAngle = deg; }
                }
            }
            if (bestScore == double.MaxValue) { bestX = looseX; bestAngle = looseAngle; }
            {
                // [I] the best few fits are tried in a copy of the world; the first
                // one that keeps every animal up (and moves the stack least) wins.
                cands.Sort((p, q) => p[0].CompareTo(q[0]));
                loose.Sort((p, q) => p[0].CompareTo(q[0]));
                cands.AddRange(loose);
                double bestTrial = double.MaxValue; int tried = 0;
                var used = new List<double[]>();
                foreach (var c in cands)
                {
                    bool near = false;
                    foreach (var u in used) if (u[2] == c[2] && Math.Abs(u[1] - c[1]) < .2) near = true;
                    if (near) continue;
                    used.Add(c);
                    double disturbance;
                    if (Trial(c[1], c[2], out disturbance))
                    {
                        double total = c[0] + .5 * disturbance;
                        if (total < bestTrial) { bestTrial = total; bestX = c[1]; bestAngle = c[2]; }
                    }
                    ++tried;
                    if ((tried >= 6 && bestTrial < double.MaxValue) || tried >= 16) break;
                    LastTrials = tried;
                }
            }
            if (noisy)
            {
                int range = (int)BotSettings[Tier, 2];
                if (range > 0 && NextDouble() < .5) bestAngle += RotateStep * ((int)(NextRaw() % (uint)(2 * range + 1)) - range);   // [I] half the time
                double off = BotSettings[Tier, 3];
                bestX += (NextDouble() * 2 - 1) * off;
            }
            bestAngle = ((bestAngle % 360) + 360) % 360;
        }

        // Drops the current animal at (x, angle) in a copy of the world.
        public bool Trial(double x, double degrees, out double disturbance)
        {
            var w = new AnimalStackRefWorld();
            var act = new HashSet<AnimalStackRefBody>();
            var pairs = new List<AnimalStackRefBody[]>();
            AnimalStackRefBody cur = null;
            foreach (var b in World.Bodies)
            {
                var c = w.Add(b.LX, b.LY, b.PS, b.PL, b.X, b.Y, b.A, b.Static, b.Static ? 0 : b == Current ? InitialMass : b.Mass);
                c.LinDrag = b.LinDrag; c.AngDrag = b.AngDrag; c.Kind = b.Kind;
                if (!b.Static) act.Add(c);
                if (b == Current) cur = c; else if (!b.Static) pairs.Add(new[] { b, c });
            }
            disturbance = 0;
            if (cur == null) return false;
            cur.A = degrees * Math.PI / 180; cur.X = x; cur.Y = StackTop() + SpawnOffset - MinLocalY(Animals[Current.Kind], degrees); cur.Update();
            bool bot = BotTurn;
            cur.LinDrag = bot ? BotSettings[Tier, 0] : 0; cur.AngDrag = bot ? BotSettings[Tier, 1] : .05;
            double t = 0, still = 0;
            while (true)
            {
                if (t >= 8) return false;   // still moving after 8 s: too risky
                w.HelpDamping = 0;
                w.Step(StepTime, act); t += StepTime;
                if (!bot && cur.Touched && cur.LinDrag < .5) { cur.LinDrag = .5; cur.AngDrag = .5; }
                foreach (var b in act) if (b.Y < -2.5 || Math.Abs(b.X) > 6) return false;
                bool calm = cur.Touched;
                foreach (var b in act) if (Math.Sqrt(b.VX * b.VX + b.VY * b.VY) > StableLinear || Math.Abs(b.W) > StableAngular) { calm = false; break; }
                still = calm ? still + StepTime : 0;
                if (still >= StableTime) break;
            }
            foreach (var p in pairs) disturbance += Math.Abs(p[0].X - p[1].X) + Math.Abs(p[0].Y - p[1].Y) + Math.Abs(p[0].A - p[1].A);
            return true;
        }

        public AnimalStackRefMatch Rematch()
        {
            var m = new AnimalStackRefMatch(Tier, VsBot, 1 - First, (int)NextRaw());
            m.Wins[0] = Wins[0]; m.Wins[1] = Wins[1]; m.Best = Best;
            return m;
        }

        // ---------------- saves (taken while a player aims) ----------------

        public AnimalStackRefSave ToSave()
        {
            var s = new AnimalStackRefSave();
            s.tier = Tier; s.vsBot = VsBot; s.rng = _rng; s.turn = Turn; s.first = First; s.last = LastKind; s.drops = Drops; s.best = Best;
            s.current = Current != null ? Current.Kind : -1;
            var list = new List<AnimalStackRefBody>();
            foreach (var b in World.Bodies) if (!b.Static && b != Current) list.Add(b);
            int n = list.Count;
            s.kinds = new int[n]; s.owners = new int[n]; s.xs = new float[n]; s.ys = new float[n]; s.angles = new float[n];
            for (int i = 0; i < n; i++) { s.kinds[i] = list[i].Kind; s.owners[i] = list[i].Owner; s.xs[i] = (float)list[i].X; s.ys[i] = (float)list[i].Y; s.angles[i] = (float)list[i].A; }
            s.wins = new[] { Wins[0], Wins[1] };
            return s;
        }

        public static AnimalStackRefMatch FromSave(AnimalStackRefSave s)
        {
            if (s == null) throw new ArgumentException("save");
            if (s.version != 1) throw new ArgumentException("version");
            if (s.tier < 0 || s.tier > 2) throw new ArgumentException("tier");
            if (s.turn < 0 || s.turn > 1 || s.first < 0 || s.first > 1) throw new ArgumentException("turn");
            if (s.current < 0 || s.current >= Animals.Length) throw new ArgumentException("current");
            if (s.kinds == null || s.owners == null || s.xs == null || s.ys == null || s.angles == null || s.wins == null || s.wins.Length != 2) throw new ArgumentException("lists");
            int n = s.kinds.Length;
            if (s.owners.Length != n || s.xs.Length != n || s.ys.Length != n || s.angles.Length != n || n > 300) throw new ArgumentException("lengths");
            for (int i = 0; i < n; i++)
            {
                if (s.kinds[i] < 0 || s.kinds[i] >= Animals.Length || s.owners[i] < 0 || s.owners[i] > 1) throw new ArgumentException("body");
                if (float.IsNaN(s.xs[i]) || float.IsNaN(s.ys[i]) || float.IsNaN(s.angles[i]) || Math.Abs(s.xs[i]) > 6 || s.ys[i] < -2.5 || s.ys[i] > 500) throw new ArgumentException("pose");
            }
            if (s.wins[0] < 0 || s.wins[1] < 0 || s.drops < 0) throw new ArgumentException("counters");
            var m = new AnimalStackRefMatch(s.tier, s.vsBot, s.first, 1);
            m.World.Bodies.Remove(m.Current);
            for (int i = 0; i < n; i++)
            {
                var an = Animals[s.kinds[i]];
                var b = m.World.AddAnimal(an, s.xs[i], s.ys[i], s.angles[i], StableMass);
                b.Kind = s.kinds[i]; b.Owner = s.owners[i]; b.LinDrag = .5; b.AngDrag = .5;
            }
            m._rng = s.rng == 0 ? 99 : s.rng; m.Turn = s.turn; m.LastKind = s.last; m.Drops = s.drops; m.Best = s.best;
            m.Wins[0] = s.wins[0]; m.Wins[1] = s.wins[1];
            m.Spawn(s.current);
            m.LastKind = s.current;
            return m;
        }
    }
}
