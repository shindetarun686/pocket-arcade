using System;
using System.Collections.Generic;

namespace PocketArcade
{
    // Soccer Pool (82_SOCCERSTARS) rules and 2D disc physics, independently
    // implemented. The original APK is a gameplay guide only (evidence sheet
    // UIReview/apk-ui-analysis-20261130/82_SOCCERSTARS.md). World units,
    // x right, y up; team 0 (you / red) defends the bottom goal, team 1
    // (bot / blue) the top goal. No original code is used.
    // [D] serialized values used: side walls x +-9.72 (0.8 thick -> faces
    //   +-9.32), end-line capsules centred y +-16.3 (0.8 thick -> faces +-15.9)
    //   from x +-3.25 to +-9.99, goal posts x +-3.51 r 0.2, goal side walls
    //   x +-3.58 (0.4 thick), goal back wall face y +-18.48, goal trigger
    //   6.58 x 0.85 centred y +-17.71, player discs r 1.01 (0.5 x 2.02) mass 3
    //   drag 1 bounciness 0.56, ball r 0.512 mass 0.9 drag 1.3 bounciness 0.78,
    //   wall bounciness 0.88, maxDragDistance 4, maxFrontLength 6,
    //   slowSpeedLimit 2 / slowSpeedReduction 0.95, delayBetweenGoalAndReset 2,
    //   movePlayerDuration 0.5, goalsToWin 3, delayBetweenLastGoalAndVictory-
    //   Screen 1.5, six formations (Formations/Formation 0..5), bot goal
    //   targets x -2 / 0 / 2 on y 15.91, bank-shot wall lines x +-9.22,
    //   minimumScore 0.3, easy/medium/hard angle ranges 8 / 4 / 0 degrees,
    //   physics step 0.02 s.
    // [D] rules from the tutorial pages (paraphrased): first to 3 goals wins,
    //   5 pieces each, players alternate a kick each, the ball returns to the
    //   centre after a goal.
    // [I] our own design: launch speed 25 units/s at full drag, restitution
    //   combined as the larger value, the slow-speed reduction applied per
    //   step below 2 units/s, stop at 0.05 units/s, corner rounding r 0.8,
    //   goal = ball centre past y +-16.78 inside the posts, the conceding team
    //   kicks off, a fresh formation per team after each goal, the bot's shot
    //   search (direct + one-cushion bank shots ranked by cut angle, distance
    //   and clear paths) and its fallback clearing kick.
    // Written for C# 5 (model test compiler). Deterministic: fixed steps and
    // one seeded System.Random.
    [Serializable]
    public sealed class SoccerRefSave
    {
        public int version = 1;
        public int tier;
        public bool vsBot = true;
        public int current;
        public int first;
        public int[] score;
        public float[] x;
        public float[] y;
        public int[] formation;
        public int winner = -1;
        public int seed;
        public float difficulty;
        public int shots;
        public int[] wins;
        public string lastEvent;
    }

    public sealed class SoccerRefDisc
    {
        public int Team;                 // 0 bottom, 1 top, -1 ball
        public bool IsBall { get { return Team < 0; } }
        public double X, Y, VX, VY, R, Mass, Drag, Bounce;
        public double Speed { get { return Math.Sqrt(VX * VX + VY * VY); } }
        public SoccerRefDisc Copy()
        {
            var d = new SoccerRefDisc();
            d.Team = Team; d.X = X; d.Y = Y; d.VX = VX; d.VY = VY; d.R = R; d.Mass = Mass; d.Drag = Drag; d.Bounce = Bounce;
            return d;
        }
    }

    // Capsule obstacle: segment A-B inflated by Radius.
    public struct SoccerRefWall
    {
        public double AX, AY, BX, BY, Radius;
        public SoccerRefWall(double ax, double ay, double bx, double by, double radius) { AX = ax; AY = ay; BX = bx; BY = by; Radius = radius; }
    }

    public static class SoccerRefField
    {
        public const double HalfW = 9.32, HalfH = 15.9;
        public const double MouthX = 3.25;                       // end lines stop here
        public const double PostX = 3.51, PostR = .2, PostY0 = 16.37, PostY1 = 16.96;
        public const double GoalHalf = 3.38, GoalBack = 18.48;   // inner faces of the net box
        public const double GoalLine = 16.78;                    // ball centre past this inside the posts = goal [I]
        public const double CornerR = .8;
        public const double PlayerR = 1.01, BallR = .512;
        public const double PlayerMass = 3, BallMass = .9, PlayerDrag = 1, BallDrag = 1.3;
        public const double PlayerBounce = .56, BallBounce = .78, WallBounce = .88;
        public const double Step = .02;
        public const int SubSteps = 4;
        public const double SlowLimit = 2, SlowFactor = .95, StopSpeed = .05, BounceThreshold = 1;
        public const double MaxDrag = 4, MinDrag = .35, MaxSpeed = 25, FrontLength = 6;
        public const double GoalDelay = 2, MoveDuration = .5, VictoryDelay = 1.5, MaxShotTime = 25;
        public const int GoalsToWin = 3, PlayersPerTeam = 5, Formations = 6, Ball = 10;
        public const double GoalTargetY = 15.91, BankWallX = 9.22, MinimumScore = .3;
        public static readonly double[] GoalTargetX = { -2, 0, 2 };
        public static readonly double[] AngleRange = { 8, 4, 0 };

        // Bottom-team formations: discs 0..3 then the keeper (x, y pairs).
        public static readonly double[][] Formation =
        {
            new double[] { -5.03, -11.32, -1.82, -8.21, 1.82, -8.21, 5.03, -11.32, 0, -14.77 },
            new double[] { -7.5, -8.2, -1.82, -8.21, 1.82, -8.21, 7.5, -8.2, 0, -14.77 },
            new double[] { -4.8, -3.6, -2.36, -13.2, 2.36, -13.2, 4.8, -3.6, 0, -14.77 },
            new double[] { 0, -3.25, -2.65, -5.15, 2.76, -5.37, 1.6, -14.77, -1.6, -14.78 },
            new double[] { 0, -5.21, -4.7, -7.11, 4.7, -7.33, 0, -10.67, 0, -14.7 },
            new double[] { 0, -3.62, -2.65, -2.2, 2.76, -2.2, 0, -11.02, 0, -14.7 }
        };

        private static SoccerRefWall[] _walls;
        public static SoccerRefWall[] Walls
        {
            get
            {
                if (_walls != null) return _walls;
                var list = new List<SoccerRefWall>();
                for (int sy = -1; sy <= 1; sy += 2)
                {
                    for (int sx = -1; sx <= 1; sx += 2)
                    {
                        // End-line capsule (axis y +-16.3, r 0.4) from the corner to the mouth.
                        list.Add(new SoccerRefWall(sx * (MouthX + .4), sy * 16.3, sx * 9.99, sy * 16.3, .4));
                        // Post and net side wall.
                        list.Add(new SoccerRefWall(sx * PostX, sy * PostY0, sx * PostX, sy * PostY1, PostR));
                        list.Add(new SoccerRefWall(sx * 3.58, sy * 17.12, sx * 3.58, sy * 18.86, .2));
                        // Rounded corner.
                        list.Add(new SoccerRefWall(sx * HalfW, sy * HalfH, sx * HalfW, sy * HalfH, CornerR));
                    }
                    // Net back wall (face y +-18.48).
                    list.Add(new SoccerRefWall(-3.6, sy * 18.67, 3.6, sy * 18.67, .19));
                }
                _walls = list.ToArray();
                return _walls;
            }
        }

        // Positions of the five discs of `team` in formation f (top team point-mirrored).
        public static void Place(int team, int f, out double[] xs, out double[] ys)
        {
            var src = Formation[f];
            xs = new double[PlayersPerTeam]; ys = new double[PlayersPerTeam];
            for (int i = 0; i < PlayersPerTeam; i++)
            {
                double x = src[2 * i], y = src[2 * i + 1];
                xs[i] = team == 0 ? x : -x; ys[i] = team == 0 ? y : -y;
            }
        }

        public static bool InField(double x, double y, double r)
        {
            if (Math.Abs(x) > HalfW - r + 1e-6) return false;
            if (Math.Abs(y) <= HalfH - r + 1e-6) return true;
            return Math.Abs(x) <= GoalHalf - r + 1e-6 && Math.Abs(y) <= GoalBack - r + 1e-6;
        }

        public static double SpeedForDrag(double units)
        {
            if (units < MinDrag) return 0;
            return Math.Min(units, MaxDrag) / MaxDrag * MaxSpeed;
        }
    }

    // Outcome of one kick (filled while the discs slide).
    public sealed class SoccerRefShot
    {
        public int Kicker = -1;          // disc index
        public int Goal = -1;            // team that scored, -1 none
        public double GoalTime = -1;
        public bool BallTouched;
        public int DiscHits, BallHits, WallHits;
        public double Time;
    }

    public sealed class SoccerRefSim
    {
        public SoccerRefDisc[] Discs;
        public SoccerRefShot Shot = new SoccerRefShot();

        public SoccerRefSim(SoccerRefDisc[] discs) { Discs = discs; }

        public bool Moving
        {
            get { foreach (var d in Discs) if (d.VX != 0 || d.VY != 0) return true; return false; }
        }

        public bool Done
        {
            get
            {
                if (Shot.Goal >= 0 && Shot.Time - Shot.GoalTime >= SoccerRefField.GoalDelay) return true;
                return !Moving || Shot.Time >= SoccerRefField.MaxShotTime;
            }
        }

        // One 0.02 s step. Returns false once the kick is finished.
        public bool Step()
        {
            if (Done) return false;
            double h = SoccerRefField.Step / SoccerRefField.SubSteps;
            for (int s = 0; s < SoccerRefField.SubSteps; s++)
            {
                foreach (var d in Discs) { d.X += d.VX * h; d.Y += d.VY * h; }
                for (int i = 0; i < Discs.Length; i++)
                    for (int k = i + 1; k < Discs.Length; k++) Collide(Discs[i], Discs[k]);
                foreach (var d in Discs)
                {
                    foreach (var w in SoccerRefField.Walls) Bounce(d, w);
                    Contain(d);
                }
                CheckGoal();
            }
            foreach (var d in Discs)
            {
                // Rigidbody2D linear drag, then the controller's slow-speed squeeze.
                double damp = 1 / (1 + SoccerRefField.Step * d.Drag);
                d.VX *= damp; d.VY *= damp;
                if (d.Speed < SoccerRefField.SlowLimit) { d.VX *= SoccerRefField.SlowFactor; d.VY *= SoccerRefField.SlowFactor; }
            }
            Shot.Time += SoccerRefField.Step;
            bool any = false;
            foreach (var d in Discs) if (d.Speed >= SoccerRefField.StopSpeed) any = true;
            if (!any) foreach (var d in Discs) { d.VX = 0; d.VY = 0; }
            return !Done;
        }

        public void RunToEnd(int maxSteps)
        {
            for (int i = 0; i < maxSteps && Step(); i++) { }
            foreach (var d in Discs) { d.VX = 0; d.VY = 0; }
        }

        private void CheckGoal()
        {
            if (Shot.Goal >= 0) return;
            var b = Discs[SoccerRefField.Ball];
            if (Math.Abs(b.X) < SoccerRefField.GoalHalf && Math.Abs(b.Y) > SoccerRefField.GoalLine)
            {
                Shot.Goal = b.Y < 0 ? 1 : 0;          // bottom net = team 1 scored
                Shot.GoalTime = Shot.Time;
            }
        }

        private void Collide(SoccerRefDisc a, SoccerRefDisc b)
        {
            double dx = b.X - a.X, dy = b.Y - a.Y, min = a.R + b.R;
            double d2 = dx * dx + dy * dy;
            if (d2 >= min * min) return;
            double d = Math.Sqrt(d2), nx, ny;
            if (d < 1e-9) { nx = 1; ny = 0; d = 0; } else { nx = dx / d; ny = dy / d; }
            double total = a.Mass + b.Mass, overlap = min - d;
            a.X -= nx * overlap * b.Mass / total; a.Y -= ny * overlap * b.Mass / total;
            b.X += nx * overlap * a.Mass / total; b.Y += ny * overlap * a.Mass / total;
            double rel = (a.VX - b.VX) * nx + (a.VY - b.VY) * ny;
            if (rel <= 0) return;
            double e = rel < SoccerRefField.BounceThreshold ? 0 : Math.Max(a.Bounce, b.Bounce);
            double j = (1 + e) * rel / (1 / a.Mass + 1 / b.Mass);
            a.VX -= j / a.Mass * nx; a.VY -= j / a.Mass * ny;
            b.VX += j / b.Mass * nx; b.VY += j / b.Mass * ny;
            if (a.IsBall || b.IsBall)
            {
                Shot.BallHits++;
                int kicker = Shot.Kicker;
                if (kicker >= 0 && (Discs[kicker] == a || Discs[kicker] == b)) Shot.BallTouched = true;
            }
            else Shot.DiscHits++;
        }

        private void Bounce(SoccerRefDisc b, SoccerRefWall w)
        {
            double ex = w.BX - w.AX, ey = w.BY - w.AY, len2 = ex * ex + ey * ey;
            double t = len2 > 0 ? ((b.X - w.AX) * ex + (b.Y - w.AY) * ey) / len2 : 0;
            if (t < 0) t = 0; else if (t > 1) t = 1;
            double px = w.AX + ex * t, py = w.AY + ey * t;
            double dx = b.X - px, dy = b.Y - py, min = b.R + w.Radius;
            double d2 = dx * dx + dy * dy;
            if (d2 >= min * min) return;
            double d = Math.Sqrt(d2), nx, ny;
            if (d < 1e-9) { nx = -Math.Sign(px); ny = -Math.Sign(py); double l = Math.Sqrt(nx * nx + ny * ny); if (l < 1e-9) { nx = 0; ny = 1; l = 1; } nx /= l; ny /= l; }
            else { nx = dx / d; ny = dy / d; }
            b.X = px + nx * min; b.Y = py + ny * min;
            Reflect(b, nx, ny);
        }

        private void Reflect(SoccerRefDisc b, double nx, double ny)
        {
            double vn = b.VX * nx + b.VY * ny;
            if (vn >= 0) return;
            double e = -vn < SoccerRefField.BounceThreshold ? 0 : Math.Max(SoccerRefField.WallBounce, b.Bounce);
            b.VX -= (1 + e) * vn * nx; b.VY -= (1 + e) * vn * ny;
            Shot.WallHits++;
        }

        // Side walls as half planes, plus a safety net for anything that slips past a capsule.
        private void Contain(SoccerRefDisc b)
        {
            double lim = SoccerRefField.HalfW - b.R;
            if (b.X > lim) { b.X = lim; Reflect(b, -1, 0); }
            else if (b.X < -lim) { b.X = -lim; Reflect(b, 1, 0); }
            double back = SoccerRefField.GoalBack - b.R;
            if (b.Y > back) { b.Y = back; Reflect(b, 0, -1); }
            else if (b.Y < -back) { b.Y = -back; Reflect(b, 0, 1); }
            if (Math.Abs(b.Y) > SoccerRefField.HalfH && Math.Abs(b.X) > SoccerRefField.GoalHalf + .2)
            {
                // Outside the field behind an end line: put it back on the pitch.
                double sy = Math.Sign(b.Y);
                b.Y = sy * (SoccerRefField.HalfH - b.R);
                Reflect(b, 0, -sy);
            }
            else if (Math.Abs(b.Y) > 17.2 && Math.Abs(b.X) > SoccerRefField.GoalHalf)
            {
                // Tunnelled through a net side wall: put it back inside the net.
                double sx = Math.Sign(b.X);
                b.X = sx * (SoccerRefField.GoalHalf - b.R);
                Reflect(b, -sx, 0);
            }
        }
    }

    // A kick: disc index, direction in degrees (0 = +x, 90 = +y) and power 0..1.
    public struct SoccerRefKick
    {
        public int Disc;
        public double Angle, Power;
        public SoccerRefKick(int disc, double angle, double power) { Disc = disc; Angle = angle; Power = power; }
    }

    public sealed class SoccerRefMatch
    {
        public const int Tiers = 3;
        public const string EventNone = "", EventShot = "shot", EventGoal = "goal", EventOwnGoal = "own-goal", EventWin = "win";

        public int Tier;
        public bool VsBot;
        public int Current;                  // team to kick
        public int First;                    // who kicked off the match
        public int[] Score = new int[2];
        public int[] FormationOf = new int[2];
        public int Winner = -1;
        public int Seed;
        public float Difficulty;
        public int Shots;
        public int[] Wins = new int[2];
        public string LastEvent = EventNone;
        public SoccerRefDisc[] Discs;
        private Random _random;

        public bool Over { get { return Winner >= 0; } }
        public SoccerRefDisc Ball { get { return Discs[SoccerRefField.Ball]; } }
        public static int TeamOf(int disc) { return disc < 5 ? 0 : disc < 10 ? 1 : -1; }

        public static SoccerRefMatch New(int tier, bool vsBot, int first, int seed)
        {
            if (tier < 0 || tier >= Tiers) throw new ArgumentException("tier");
            var m = new SoccerRefMatch();
            m.Tier = tier; m.VsBot = vsBot; m.First = first & 1; m.Current = m.First; m.Seed = seed;
            m._random = new Random(seed);
            m.Difficulty = (float)(1 - SoccerRefField.AngleRange[tier] / 8.0);
            m.Discs = new SoccerRefDisc[11];
            for (int i = 0; i < 11; i++)
            {
                var d = new SoccerRefDisc();
                d.Team = TeamOf(i);
                if (d.IsBall) { d.R = SoccerRefField.BallR; d.Mass = SoccerRefField.BallMass; d.Drag = SoccerRefField.BallDrag; d.Bounce = SoccerRefField.BallBounce; }
                else { d.R = SoccerRefField.PlayerR; d.Mass = SoccerRefField.PlayerMass; d.Drag = SoccerRefField.PlayerDrag; d.Bounce = SoccerRefField.PlayerBounce; }
                m.Discs[i] = d;
            }
            m.FormationOf[0] = 0; m.FormationOf[1] = 0;
            m.ResetPositions();
            return m;
        }

        public SoccerRefMatch Rematch()
        {
            var m = New(Tier, VsBot, 1 - First, Seed * 31 + 17 + Shots);
            m.Wins = new[] { Wins[0], Wins[1] };
            return m;
        }

        // Formation spots + the ball on the centre spot.
        public void ResetPositions()
        {
            for (int team = 0; team < 2; team++)
            {
                double[] xs, ys;
                SoccerRefField.Place(team, FormationOf[team], out xs, out ys);
                for (int i = 0; i < 5; i++)
                {
                    var d = Discs[team * 5 + i];
                    d.X = xs[i]; d.Y = ys[i]; d.VX = 0; d.VY = 0;
                }
            }
            Ball.X = 0; Ball.Y = 0; Ball.VX = 0; Ball.VY = 0;
        }

        public SoccerRefDisc[] CopyDiscs()
        {
            var copy = new SoccerRefDisc[Discs.Length];
            for (int i = 0; i < Discs.Length; i++) copy[i] = Discs[i].Copy();
            return copy;
        }

        public bool CanKick(int disc)
        {
            return !Over && disc >= 0 && disc < 10 && TeamOf(disc) == Current;
        }

        // Starts a kick on the live discs: step the returned simulation until
        // Step() is false, then call Resolve(sim).
        public SoccerRefSim Begin(int disc, double angleDegrees, double power)
        {
            if (Over) throw new InvalidOperationException("over");
            if (!CanKick(disc)) throw new ArgumentException("disc");
            if (double.IsNaN(power) || double.IsNaN(angleDegrees) || power <= 0) throw new ArgumentException("power");
            power = Math.Min(1, power);
            double a = angleDegrees * Math.PI / 180, speed = power * SoccerRefField.MaxSpeed;
            var d = Discs[disc];
            d.VX = Math.Cos(a) * speed; d.VY = Math.Sin(a) * speed;
            var sim = new SoccerRefSim(Discs);
            sim.Shot.Kicker = disc;
            return sim;
        }

        // Applies the outcome of a finished kick. Returns true when a goal was scored.
        public bool Resolve(SoccerRefSim sim)
        {
            foreach (var d in Discs) { d.VX = 0; d.VY = 0; }
            Shots++;
            int kickerTeam = TeamOf(sim.Shot.Kicker);
            if (sim.Shot.Goal < 0)
            {
                LastEvent = EventShot;
                Current = 1 - Current;
                return false;
            }
            int scorer = sim.Shot.Goal;
            Score[scorer]++;
            LastEvent = scorer == kickerTeam ? EventGoal : EventOwnGoal;
            if (Score[scorer] >= SoccerRefField.GoalsToWin)
            {
                Winner = scorer; Wins[scorer]++;
                LastEvent = EventWin;
                return true;
            }
            // New formation for each team (never the same twice in a row), the conceding team kicks off.
            for (int team = 0; team < 2; team++)
            {
                int f = _random.Next(SoccerRefField.Formations - 1);
                if (f >= FormationOf[team]) f++;
                FormationOf[team] = f;
            }
            Current = 1 - scorer;
            ResetPositions();
            return true;
        }

        // Convenience for tests: kick and run to the end at once.
        public SoccerRefSim Kick(int disc, double angle, double power)
        {
            var sim = Begin(disc, angle, power);
            sim.RunToEnd(20000);
            Resolve(sim);
            return sim;
        }

        // ---- bot ----

        private static double Clearance(double ax, double ay, double bx, double by, double px, double py)
        {
            double ex = bx - ax, ey = by - ay, len2 = ex * ex + ey * ey;
            double t = len2 > 0 ? ((px - ax) * ex + (py - ay) * ey) / len2 : 0;
            if (t < 0) t = 0; else if (t > 1) t = 1;
            double dx = px - (ax + ex * t), dy = py - (ay + ey * t);
            return Math.Sqrt(dx * dx + dy * dy);
        }

        private bool PathClear(double ax, double ay, double bx, double by, double r, int skipA, int skipB)
        {
            for (int i = 0; i < Discs.Length; i++)
            {
                if (i == skipA || i == skipB) continue;
                var d = Discs[i];
                if (Clearance(ax, ay, bx, by, d.X, d.Y) < d.R + r - .05) return false;
            }
            return true;
        }

        // Best kick for the current team without aim error; score in `quality` (0..1).
        public SoccerRefKick IdealKick(out double quality)
        {
            int team = Current;
            double gy = team == 1 ? -SoccerRefField.GoalTargetY : SoccerRefField.GoalTargetY;
            var ball = Ball;
            double best = -1; SoccerRefKick pick = new SoccerRefKick(team * 5, team == 1 ? 270 : 90, .6);
            for (int i = team * 5; i < team * 5 + 5; i++)
            {
                var disc = Discs[i];
                foreach (double tx in SoccerRefField.GoalTargetX)
                {
                    for (int bank = -1; bank <= 1; bank++)
                    {
                        // Aim point: the goal target, or its mirror image in a side wall line.
                        double ax = bank == 0 ? tx : 2 * bank * SoccerRefField.BankWallX - tx, ay = gy;
                        double bdx = ax - ball.X, bdy = ay - ball.Y, bl = Math.Sqrt(bdx * bdx + bdy * bdy);
                        if (bl < 1e-6) continue;
                        bdx /= bl; bdy /= bl;
                        double cx = ball.X - bdx * (ball.R + disc.R), cy = ball.Y - bdy * (ball.R + disc.R);
                        if (!SoccerRefField.InField(cx, cy, disc.R * .9)) continue;
                        double ddx = cx - disc.X, ddy = cy - disc.Y, dl = Math.Sqrt(ddx * ddx + ddy * ddy);
                        if (dl < 1e-6) continue;
                        double cut = (ddx * bdx + ddy * bdy) / dl;
                        if (cut < .35) continue;
                        if (!PathClear(disc.X, disc.Y, cx, cy, disc.R, i, SoccerRefField.Ball)) continue;
                        double pathLen = bl;
                        if (bank == 0)
                        {
                            if (!PathClear(ball.X, ball.Y, tx, gy, ball.R, i, SoccerRefField.Ball)) continue;
                        }
                        else
                        {
                            // Where the ball meets the wall line on its way to the mirror point.
                            double wx = bank * SoccerRefField.BankWallX;
                            double t = (wx - ball.X) / (ax - ball.X);
                            if (t <= 0 || t >= 1) continue;
                            double wy = ball.Y + (ay - ball.Y) * t;
                            if (Math.Abs(wy) > SoccerRefField.HalfH - 1.5) continue;
                            if (!PathClear(ball.X, ball.Y, wx, wy, ball.R, i, SoccerRefField.Ball)) continue;
                            if (!PathClear(wx, wy, tx, gy, ball.R, i, SoccerRefField.Ball)) continue;
                        }
                        double q = cut * cut / (1 + dl / 25) / (1 + pathLen / 60) * (bank == 0 ? 1 : .72);
                        if (q <= best) continue;
                        best = q;
                        // Speed: enough for the ball to reach the goal line with some to spare.
                        double ballSpeed = (pathLen + 3) * SoccerRefField.BallDrag + 4;
                        double transfer = (1 + SoccerRefField.BallBounce) * SoccerRefField.PlayerMass / (SoccerRefField.PlayerMass + SoccerRefField.BallMass) * cut;
                        double discSpeed = ballSpeed / transfer + dl * SoccerRefField.PlayerDrag;
                        double power = Math.Max(.3, Math.Min(1, discSpeed / SoccerRefField.MaxSpeed));
                        pick = new SoccerRefKick(i, Math.Atan2(ddy, ddx) * 180 / Math.PI, power);
                    }
                }
            }
            if (best < SoccerRefField.MinimumScore)
            {
                // No good shot: the disc nearest the ball with a free path knocks it away up the field.
                double bestD = double.MaxValue; int disc = -1;
                for (int i = team * 5; i < team * 5 + 5; i++)
                {
                    var d = Discs[i];
                    double dx = ball.X - d.X, dy = ball.Y - d.Y, dist = dx * dx + dy * dy;
                    bool forward = team == 1 ? d.Y > ball.Y - .5 : d.Y < ball.Y + .5;
                    if (!forward) dist += 400;
                    if (!PathClear(d.X, d.Y, ball.X, ball.Y, d.R, i, SoccerRefField.Ball)) dist += 900;
                    if (dist < bestD) { bestD = dist; disc = i; }
                }
                if (disc >= 0 && best < 0)
                {
                    var d = Discs[disc];
                    double dx = ball.X - d.X, dy = ball.Y - d.Y;
                    pick = new SoccerRefKick(disc, Math.Atan2(dy, dx) * 180 / Math.PI, .75);
                }
            }
            quality = Math.Max(0, best);
            return pick;
        }

        // Bot kick: the ideal kick with this tier's angle error ([D] 8 / 4 / 0 degrees).
        public SoccerRefKick PlanBot(out SoccerRefKick ideal)
        {
            double quality;
            ideal = IdealKick(out quality);
            double range = SoccerRefField.AngleRange[Tier];
            double error = range <= 0 ? 0 : (_random.NextDouble() * 2 - 1) * range;
            double power = Math.Max(.2, Math.Min(1, ideal.Power * (1 + (_random.NextDouble() * 2 - 1) * .04 * range / 8)));
            return new SoccerRefKick(ideal.Disc, ideal.Angle + error, power);
        }

        // ---- saves ----

        public SoccerRefSave ToSave()
        {
            var s = new SoccerRefSave();
            s.tier = Tier; s.vsBot = VsBot; s.current = Current; s.first = First;
            s.score = new[] { Score[0], Score[1] };
            s.x = new float[Discs.Length]; s.y = new float[Discs.Length];
            for (int i = 0; i < Discs.Length; i++) { s.x[i] = (float)Discs[i].X; s.y[i] = (float)Discs[i].Y; }
            s.formation = new[] { FormationOf[0], FormationOf[1] };
            s.winner = Winner; s.seed = Seed; s.difficulty = Difficulty; s.shots = Shots;
            s.wins = new[] { Wins[0], Wins[1] };
            s.lastEvent = LastEvent;
            return s;
        }

        public static SoccerRefMatch FromSave(SoccerRefSave s)
        {
            if (s == null || s.version != 1) throw new ArgumentException("save");
            if (s.tier < 0 || s.tier >= Tiers) throw new ArgumentException("tier");
            if (s.x == null || s.y == null || s.x.Length != 11 || s.y.Length != 11) throw new ArgumentException("discs");
            if (s.score == null || s.score.Length != 2 || s.score[0] < 0 || s.score[1] < 0 || s.score[0] > SoccerRefField.GoalsToWin || s.score[1] > SoccerRefField.GoalsToWin) throw new ArgumentException("score");
            if (s.formation == null || s.formation.Length != 2) throw new ArgumentException("formation");
            if (s.winner < -1 || s.winner > 1 || s.shots < 0) throw new ArgumentException("state");
            var m = New(s.tier, s.vsBot, s.first, s.seed);
            for (int t = 0; t < 2; t++)
            {
                if (s.formation[t] < 0 || s.formation[t] >= SoccerRefField.Formations) throw new ArgumentException("formation");
                m.FormationOf[t] = s.formation[t];
            }
            for (int i = 0; i < 11; i++)
            {
                double x = s.x[i], y = s.y[i];
                if (double.IsNaN(x) || double.IsNaN(y) || double.IsInfinity(x) || double.IsInfinity(y)) throw new ArgumentException("position");
                if (!SoccerRefField.InField(x, y, m.Discs[i].R * .5)) throw new ArgumentException("position");
                m.Discs[i].X = x; m.Discs[i].Y = y;
            }
            m.Current = s.current & 1;
            m.Score = new[] { s.score[0], s.score[1] };
            m.Winner = s.winner; m.Shots = s.shots;
            if (s.difficulty >= 0 && s.difficulty <= 1) m.Difficulty = s.difficulty;
            m.Wins = s.wins != null && s.wins.Length == 2 ? new[] { Math.Max(0, s.wins[0]), Math.Max(0, s.wins[1]) } : new int[2];
            m.LastEvent = s.lastEvent ?? EventNone;
            m._random = new Random(s.seed ^ (s.shots * 7919 + s.score[0] * 31 + s.score[1] * 131));
            return m;
        }
    }
}
