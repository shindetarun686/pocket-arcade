using System;
using System.Collections.Generic;

namespace PocketArcade
{
    // Pool (3_POOL) rules and 2D ball physics, independently implemented. The
    // original APK is used only as a gameplay guide (evidence sheet
    // UIReview/apk-ui-analysis-20261127/3_POOL.md). World units, x right, y up
    // (the rack at the top, the cue ball at the bottom).
    // [D] serialized values used: cushion faces x +-8.375 / y +-17.206 with
    //   pocket gaps (side cushions y 1.353..15.754, end cushions x +-6.92),
    //   rounded cushion ends r 0.355, corner pockets at (+-8.897, +-17.728)
    //   r 0.745, middle pockets at (+-9.512, 0) r 0.614, ball radius 0.508
    //   (black 0.533), rack spacing 1.017 x 0.9 from (0, 8.86), cue ball spot
    //   (0, -8.864), Rigidbody2D mass 10 / linear drag 1 / no gravity, ball
    //   bounciness 1 and cushion bounciness 0.775 (PhysicsMaterial2D), physics
    //   step 0.02 s, contact velocity threshold 1.0, stop threshold 0.1
    //   (sogliaFermo), launch power 5 per world unit of drag up to 20
    //   (potenzaLancio / potenzaMassima; ball speed = 2 x power is ours [I]), minimum drag 1, 7 red + 7 blue balls
    //   for two players, 7 to complete, bot difficulty intervals Easy 0.1-0.4 /
    //   Medium 0.5-0.75 / Hard 0.9-1.0 with 20 % variation and the "extreme"
    //   difficulty when the human leads by 5, head zone circle (0, -10) r 5.
    // [D] rules from the tutorial pages (paraphrased): pot all 7 of your
    //   colour, then the black; potting a valid ball gives another shot; your
    //   own colour must be hit first or it is a foul; potting the black early
    //   loses.
    // [I] our own design: rack colour order, break exemption from the
    //   first-hit rule, ball in hand (head zone) only after the cue ball is
    //   potted, the black potted together with a foul loses, jaw geometry,
    //   pocket capture rule (circle overlap), the bot's shot search, aim and
    //   power noise. No spin: the original is flat 2D physics with
    //   frictionless balls [D], so no english is modelled.
    // Written for C# 5 (model test compiler). Deterministic: fixed steps and
    // one seeded System.Random.
    [Serializable]
    public sealed class PoolRefSave
    {
        public int version = 1;
        public int tier;
        public bool vsBot = true;
        public int current;
        public int first;
        public bool broken;
        public bool ballInHand;
        public float[] x;
        public float[] y;
        public bool[] potted;
        public int winner = -1;
        public int seed;
        public float difficulty;
        public int shots;
        public int[] wins;
        public string lastEvent;
    }

    public sealed class PoolRefBall
    {
        public const int Cue = 0, Red = 1, Blue = 2, Black = 3;
        public int Kind;
        public double X, Y, VX, VY, R;
        public bool Potted;
        public int Pocket = -1;
        public bool Moving { get { return VX != 0 || VY != 0; } }
        public PoolRefBall Copy()
        {
            var b = new PoolRefBall();
            b.Kind = Kind; b.X = X; b.Y = Y; b.VX = VX; b.VY = VY; b.R = R; b.Potted = Potted; b.Pocket = Pocket;
            return b;
        }
    }

    // Capsule obstacle: segment A-B inflated by Radius (Radius 0 = plain face).
    public struct PoolRefCushion
    {
        public double AX, AY, BX, BY, Radius;
        public PoolRefCushion(double ax, double ay, double bx, double by, double radius) { AX = ax; AY = ay; BX = bx; BY = by; Radius = radius; }
    }

    public static class PoolRefTable
    {
        public const double FaceX = 8.375, FaceY = 17.206;
        public const double EndX = 6.92, SideNear = 1.353, SideFar = 15.754, Knuckle = .355;
        public const double CornerX = 8.897, CornerY = 17.728, CornerR = .745;
        public const double MiddleX = 9.512, MiddleR = .614;
        public const double BallR = .508, BlackR = .533;
        public const double RailX = 9.78, RailY = 18.58;              // InteriorBorder(1) extent: outer bound of play
        public const double CueSpotX = 0, CueSpotY = -8.864;
        public const double HeadX = 0, HeadY = -10, HeadR = 5;
        public const double Step = .02;                                // TimeManager fixed timestep
        public const int SubSteps = 4;
        public const double Drag = 1.0, BallBounce = 1.0, CushionBounce = .775, BounceThreshold = 1.0, StopSpeed = .1;
        // [D] potenzaLancio 5 per unit of drag, potenzaMassima 20, minimum drag 1.
        // [?] SpeedPerPower 2 (ours): how ShootBilliardWhite turns power into
        //   ball speed is native code (not in serialized data); the max power is
        //   also a remote value (MaxPowerLevel / UpdateMaxPower) whose default
        //   lives in code. With linear drag 1 a ball travels about one unit per
        //   unit of speed, so a 1:1 scale would reach the rack (17.7 units away)
        //   at ~2 units/s - too weak for a break - hence a factor > 1 [I].
        public const double PowerPerUnit = 5, MaxPower = 20, SpeedPerPower = 2, MaxSpeed = MaxPower * SpeedPerPower, MinDrag = 1.0;

        public static readonly double[] PocketX = { -CornerX, CornerX, -MiddleX, MiddleX, -CornerX, CornerX };
        public static readonly double[] PocketY = { CornerY, CornerY, 0, 0, -CornerY, -CornerY };
        public static readonly double[] PocketR = { CornerR, CornerR, MiddleR, MiddleR, CornerR, CornerR };

        // Rack: BilliardPosition1..15 (position 5 = black).
        public static readonly double[] RackX = { 0, .508, -.508, 1.017, 0, -1.017, 1.525, .508, -.508, -1.525, 2.034, 1.017, 0, -1.017, -2.034 };
        public static readonly double[] RackY = { 8.86, 9.77, 9.77, 10.67, 10.67, 10.67, 11.578, 11.578, 11.578, 11.578, 12.476, 12.476, 12.476, 12.476, 12.476 };
        // [I] colour per rack position (7 red, 7 blue, black in the middle of row 3).
        public static readonly int[] RackKind = { 1, 2, 1, 1, 3, 2, 2, 1, 2, 1, 1, 2, 1, 2, 2 };

        private static PoolRefCushion[] _cushions;
        public static PoolRefCushion[] Cushions
        {
            get
            {
                if (_cushions != null) return _cushions;
                var list = new List<PoolRefCushion>();
                double j = .9;                                         // jaw length [I]
                double d = Math.Sqrt(.5);
                for (int sy = -1; sy <= 1; sy += 2)
                {
                    // End cushion (top / bottom) face and its two knuckles + jaws toward the corners.
                    list.Add(new PoolRefCushion(-EndX, sy * FaceY, EndX, sy * FaceY, 0));
                    for (int sx = -1; sx <= 1; sx += 2)
                    {
                        double kx = sx * EndX, ky = sy * (FaceY + Knuckle);
                        list.Add(new PoolRefCushion(kx, ky, kx + sx * j * d, ky + sy * j * d, Knuckle));
                    }
                }
                for (int sx = -1; sx <= 1; sx += 2)
                    for (int sy = -1; sy <= 1; sy += 2)
                    {
                        // Side cushion halves; knuckles at both ends (corner and middle pocket).
                        list.Add(new PoolRefCushion(sx * FaceX, sy * SideNear, sx * FaceX, sy * SideFar, 0));
                        double kx = sx * (FaceX + Knuckle);
                        list.Add(new PoolRefCushion(kx, sy * SideFar, kx + sx * j * d, sy * SideFar + sy * j * d, Knuckle));
                        // Middle pocket jaw: angled outward (about 17.6 degrees off the x axis).
                        double a = 17.6 * Math.PI / 180;
                        list.Add(new PoolRefCushion(kx, sy * SideNear, kx + sx * j * Math.Cos(a), sy * SideNear - sy * j * Math.Sin(a), Knuckle));
                    }
                _cushions = list.ToArray();
                return _cushions;
            }
        }

        public static bool InHeadZone(double x, double y)
        {
            double dx = x - HeadX, dy = y - HeadY;
            return dx * dx + dy * dy <= HeadR * HeadR && Math.Abs(x) <= FaceX - BallR && y >= -FaceY + BallR && y <= FaceY - BallR;
        }
    }

    // Outcome of one shot (filled while the balls roll).
    public sealed class PoolRefShot
    {
        public int FirstHit = -1;          // ball kind of the first ball the cue ball touched, -1 none
        public readonly List<int> Potted = new List<int>();   // ball indices in pocketing order
        public int CushionHits;
        public int BallHits;
        public double Time;
    }

    public sealed class PoolRefSim
    {
        public PoolRefBall[] Balls;
        public PoolRefShot Shot = new PoolRefShot();

        public PoolRefSim(PoolRefBall[] balls) { Balls = balls; }

        public bool Moving
        {
            get { foreach (var b in Balls) if (!b.Potted && b.Moving) return true; return false; }
        }

        // One 0.02 s physics step. Returns true while anything moves.
        public bool Step()
        {
            if (!Moving) return false;
            double h = PoolRefTable.Step / PoolRefTable.SubSteps;
            for (int s = 0; s < PoolRefTable.SubSteps; s++)
            {
                foreach (var b in Balls)
                {
                    if (b.Potted) continue;
                    b.X += b.VX * h; b.Y += b.VY * h;
                }
                for (int i = 0; i < Balls.Length; i++)
                {
                    var a = Balls[i];
                    if (a.Potted) continue;
                    for (int k = i + 1; k < Balls.Length; k++)
                    {
                        var b = Balls[k];
                        if (b.Potted) continue;
                        Collide(a, b);
                    }
                }
                foreach (var b in Balls)
                {
                    if (b.Potted) continue;
                    foreach (var c in PoolRefTable.Cushions) Bounce(b, c);
                    CheckPocket(b);
                }
            }
            // Rigidbody2D linear drag: v *= 1 / (1 + dt * drag).
            double damp = 1 / (1 + PoolRefTable.Step * PoolRefTable.Drag);
            foreach (var b in Balls)
            {
                if (b.Potted) continue;
                b.VX *= damp; b.VY *= damp;
            }
            Shot.Time += PoolRefTable.Step;
            // Everything below the stop threshold together counts as stopped (sogliaFermo).
            bool any = false;
            foreach (var b in Balls) if (!b.Potted && b.VX * b.VX + b.VY * b.VY >= PoolRefTable.StopSpeed * PoolRefTable.StopSpeed) any = true;
            if (!any) foreach (var b in Balls) { b.VX = 0; b.VY = 0; }
            return any;
        }

        public void RunToRest(int maxSteps)
        {
            for (int i = 0; i < maxSteps && Step(); i++) { }
            foreach (var b in Balls) { b.VX = 0; b.VY = 0; }
        }

        private void Collide(PoolRefBall a, PoolRefBall b)
        {
            double dx = b.X - a.X, dy = b.Y - a.Y, min = a.R + b.R;
            double d2 = dx * dx + dy * dy;
            if (d2 >= min * min) return;
            double d = Math.Sqrt(d2);
            double nx, ny;
            if (d < 1e-9) { nx = 1; ny = 0; d = 0; } else { nx = dx / d; ny = dy / d; }
            // Separate (equal masses).
            double push = (min - d) / 2;
            a.X -= nx * push; a.Y -= ny * push; b.X += nx * push; b.Y += ny * push;
            double rel = (a.VX - b.VX) * nx + (a.VY - b.VY) * ny;
            if (rel <= 0) return;
            double e = rel < PoolRefTable.BounceThreshold ? 0 : PoolRefTable.BallBounce;
            double j = (1 + e) * rel / 2;
            a.VX -= j * nx; a.VY -= j * ny; b.VX += j * nx; b.VY += j * ny;
            Shot.BallHits++;
            if (Shot.FirstHit < 0)
            {
                if (a.Kind == PoolRefBall.Cue) Shot.FirstHit = b.Kind;
                else if (b.Kind == PoolRefBall.Cue) Shot.FirstHit = a.Kind;
            }
        }

        private void Bounce(PoolRefBall b, PoolRefCushion c)
        {
            double ex = c.BX - c.AX, ey = c.BY - c.AY, len2 = ex * ex + ey * ey;
            double t = len2 > 0 ? ((b.X - c.AX) * ex + (b.Y - c.AY) * ey) / len2 : 0;
            if (t < 0) t = 0; else if (t > 1) t = 1;
            double px = c.AX + ex * t, py = c.AY + ey * t;
            double dx = b.X - px, dy = b.Y - py, min = b.R + c.Radius;
            double d2 = dx * dx + dy * dy;
            if (d2 >= min * min) return;
            double d = Math.Sqrt(d2);
            double nx, ny;
            if (d < 1e-9)
            {
                // Centre exactly on a face: push toward the table centre.
                nx = -Math.Sign(px); ny = -Math.Sign(py); double l = Math.Sqrt(nx * nx + ny * ny); if (l < 1e-9) { nx = 0; ny = 1; l = 1; } nx /= l; ny /= l;
            }
            else { nx = dx / d; ny = dy / d; }
            b.X = px + nx * min; b.Y = py + ny * min;
            double vn = b.VX * nx + b.VY * ny;
            if (vn >= 0) return;
            double e = -vn < PoolRefTable.BounceThreshold ? 0 : PoolRefTable.CushionBounce;
            b.VX -= (1 + e) * vn * nx; b.VY -= (1 + e) * vn * ny;
            Shot.CushionHits++;
        }

        private void CheckPocket(PoolRefBall b)
        {
            for (int p = 0; p < PoolRefTable.PocketX.Length; p++)
            {
                double dx = b.X - PoolRefTable.PocketX[p], dy = b.Y - PoolRefTable.PocketY[p], r = PoolRefTable.PocketR[p] + b.R;
                if (dx * dx + dy * dy < r * r) { Pot(b, p); return; }
            }
            // Anything that slips past the cushion line into the rail goes to the nearest pocket.
            if (Math.Abs(b.X) > PoolRefTable.RailX || Math.Abs(b.Y) > PoolRefTable.RailY) Pot(b, NearestPocket(b.X, b.Y));
        }

        public static int NearestPocket(double x, double y)
        {
            int best = 0; double bd = double.MaxValue;
            for (int p = 0; p < PoolRefTable.PocketX.Length; p++)
            {
                double dx = x - PoolRefTable.PocketX[p], dy = y - PoolRefTable.PocketY[p], d = dx * dx + dy * dy;
                if (d < bd) { bd = d; best = p; }
            }
            return best;
        }

        private void Pot(PoolRefBall b, int pocket)
        {
            b.Potted = true; b.Pocket = pocket; b.VX = 0; b.VY = 0;
            b.X = PoolRefTable.PocketX[pocket]; b.Y = PoolRefTable.PocketY[pocket];
            Shot.Potted.Add(Array.IndexOf(Balls, b));
        }
    }

    // A planned shot: direction in degrees (0 = +x, 90 = +y) and speed.
    public struct PoolRefAim
    {
        public double Angle, Speed;
        public PoolRefAim(double angle, double speed) { Angle = angle; Speed = speed; }
    }

    public sealed class PoolRefMatch
    {
        public const int Tiers = 3;
        public const int PerGroup = 7;
        public const int ExtremeLead = 5;
        public static readonly float[] TierLow = { .1f, .5f, .9f };
        public static readonly float[] TierHigh = { .4f, .75f, 1f };
        public const float Variation = .2f;

        public const string EventNone = "", EventFoulNoHit = "foul-nohit", EventFoulWrong = "foul-wrong", EventScratch = "foul-scratch",
            EventPotted = "potted", EventMiss = "miss", EventWin = "win", EventBlackEarly = "black-early", EventBlackFoul = "black-foul";

        public int Tier;
        public bool VsBot;
        public int Current;                // 0 = red (you), 1 = blue (bot or friend)
        public int First;                  // who breaks this rack
        public bool Broken;
        public bool BallInHand;
        public int Winner = -1;
        public int Seed;
        public float Difficulty;
        public int Shots;
        public int[] Wins = new int[2];
        public string LastEvent = EventNone;
        public PoolRefBall[] Balls;
        private Random _random;

        public bool Over { get { return Winner >= 0; } }
        public PoolRefBall CueBall { get { return Balls[0]; } }

        public static PoolRefMatch New(int tier, bool vsBot, int first, int seed)
        {
            if (tier < 0 || tier >= Tiers) throw new ArgumentException("tier");
            var m = new PoolRefMatch();
            m.Tier = tier; m.VsBot = vsBot; m.First = first & 1; m.Current = m.First; m.Seed = seed;
            m._random = new Random(seed);
            m.Difficulty = TierLow[tier] + (float)m._random.NextDouble() * (TierHigh[tier] - TierLow[tier]);
            m.Balls = Rack();
            return m;
        }

        public static PoolRefBall[] Rack()
        {
            var balls = new PoolRefBall[16];
            balls[0] = new PoolRefBall(); balls[0].Kind = PoolRefBall.Cue; balls[0].X = PoolRefTable.CueSpotX; balls[0].Y = PoolRefTable.CueSpotY; balls[0].R = PoolRefTable.BallR;
            for (int i = 0; i < 15; i++)
            {
                var b = new PoolRefBall();
                b.Kind = PoolRefTable.RackKind[i]; b.X = PoolRefTable.RackX[i]; b.Y = PoolRefTable.RackY[i];
                b.R = b.Kind == PoolRefBall.Black ? PoolRefTable.BlackR : PoolRefTable.BallR;
                balls[i + 1] = b;
            }
            return balls;
        }

        public static int GroupOf(int player) { return player == 0 ? PoolRefBall.Red : PoolRefBall.Blue; }

        public int Potted(int kind)
        {
            int n = 0;
            foreach (var b in Balls) if (b.Kind == kind && b.Potted) n++;
            return n;
        }

        public int Score(int player) { return Potted(GroupOf(player)); }
        public bool Cleared(int player) { return Score(player) >= PerGroup; }
        public int TargetKind(int player) { return Cleared(player) ? PoolRefBall.Black : GroupOf(player); }

        public PoolRefBall[] CopyBalls()
        {
            var copy = new PoolRefBall[Balls.Length];
            for (int i = 0; i < Balls.Length; i++) copy[i] = Balls[i].Copy();
            return copy;
        }

        // Speed for a drag of `units` world units (power 5 per unit, capped at 20, x2 speed); below the minimum drag: 0.
        public static double SpeedForDrag(double units)
        {
            if (units < PoolRefTable.MinDrag) return 0;
            return Math.Min(PoolRefTable.MaxPower, units * PoolRefTable.PowerPerUnit) * PoolRefTable.SpeedPerPower;
        }

        // Ball in hand: may the cue ball be placed here?
        public bool CanPlaceCue(double x, double y)
        {
            if (!BallInHand || Over) return false;
            if (!PoolRefTable.InHeadZone(x, y)) return false;
            for (int i = 1; i < Balls.Length; i++)
            {
                var b = Balls[i];
                if (b.Potted) continue;
                double dx = b.X - x, dy = b.Y - y, r = b.R + PoolRefTable.BallR + .01;
                if (dx * dx + dy * dy < r * r) return false;
            }
            return true;
        }

        public bool PlaceCue(double x, double y)
        {
            if (!CanPlaceCue(x, y)) return false;
            CueBall.X = x; CueBall.Y = y; CueBall.Potted = false; CueBall.Pocket = -1;
            return true;
        }

        // Starts a shot: returns the simulation to advance (Step) until it stops,
        // then call Resolve(sim). Throws when the match is over.
        public PoolRefSim Begin(double angleDegrees, double speed)
        {
            if (Over) throw new InvalidOperationException("over");
            if (speed <= 0) throw new ArgumentException("speed");
            speed = Math.Min(speed, PoolRefTable.MaxSpeed);
            double a = angleDegrees * Math.PI / 180;
            var cue = CueBall;
            cue.VX = Math.Cos(a) * speed; cue.VY = Math.Sin(a) * speed;
            BallInHand = false;
            return new PoolRefSim(Balls);
        }

        // Applies the rules to a finished shot. Returns true when the shooter plays again.
        public bool Resolve(PoolRefSim sim)
        {
            var shot = sim.Shot;
            int me = Current, other = 1 - me;
            bool wasCleared = Score(me) - CountPotted(shot, GroupOf(me)) >= PerGroup;
            bool breakShot = !Broken;
            Broken = true;
            Shots++;
            bool scratch = CueBall.Potted;
            bool blackDown = false;
            foreach (int i in shot.Potted) if (Balls[i].Kind == PoolRefBall.Black) blackDown = true;
            int target = wasCleared ? PoolRefBall.Black : GroupOf(me);
            bool noHit = shot.FirstHit < 0;
            bool wrongFirst = !noHit && !breakShot && shot.FirstHit != target;
            bool foul = scratch || noHit || wrongFirst;

            if (blackDown)
            {
                if (!wasCleared) { Winner = other; LastEvent = EventBlackEarly; }
                else if (foul) { Winner = other; LastEvent = EventBlackFoul; }
                else { Winner = me; LastEvent = EventWin; }
                Wins[Winner]++;
                if (scratch) RespawnCue();
                return false;
            }
            if (scratch)
            {
                RespawnCue();
                BallInHand = true;
            }
            int mine = CountPotted(shot, GroupOf(me));
            if (foul)
            {
                LastEvent = scratch ? EventScratch : noHit ? EventFoulNoHit : EventFoulWrong;
                Current = other;
                return false;
            }
            if (mine > 0) { LastEvent = EventPotted; return true; }
            LastEvent = EventMiss;
            Current = other;
            return false;
        }

        private int CountPotted(PoolRefShot shot, int kind)
        {
            int n = 0;
            foreach (int i in shot.Potted) if (Balls[i].Kind == kind) n++;
            return n;
        }

        private void RespawnCue()
        {
            var cue = CueBall;
            cue.Potted = false; cue.Pocket = -1; cue.VX = 0; cue.VY = 0;
            // Nearest free spot to the cue ball spot, walking down the head zone.
            for (int k = 0; k < 60; k++)
            {
                double x = PoolRefTable.CueSpotX + ((k % 7) - 3) * 1.1, y = PoolRefTable.CueSpotY - (k / 7) * 1.1;
                bool free = true;
                for (int i = 1; i < Balls.Length; i++)
                {
                    var b = Balls[i];
                    if (b.Potted) continue;
                    double dx = b.X - x, dy = b.Y - y, r = b.R + cue.R + .02;
                    if (dx * dx + dy * dy < r * r) { free = false; break; }
                }
                if (free && PoolRefTable.InHeadZone(x, y)) { cue.X = x; cue.Y = y; return; }
            }
            cue.X = PoolRefTable.CueSpotX; cue.Y = PoolRefTable.CueSpotY;
        }

        // Full shot without animation (tests, bot preview, MotionInstant).
        public bool Shoot(double angleDegrees, double speed)
        {
            var sim = Begin(angleDegrees, speed);
            sim.RunToRest(20000);
            return Resolve(sim);
        }

        public PoolRefMatch Rematch()
        {
            var m = New(Tier, VsBot, 1 - First, Seed + 7919);
            m.Wins = new[] { Wins[0], Wins[1] };
            return m;
        }

        // ---- bot ----

        // Difficulty for this shot: the match value varied by +-20 %, or the
        // extreme difficulty (1.0) while the human leads by 5 or more.
        public float ShotDifficulty()
        {
            if (VsBot && Score(0) - Score(1) >= ExtremeLead) return 1f;
            float v = Difficulty * (1 + Variation * (float)(_random.NextDouble() * 2 - 1));
            return Math.Max(0f, Math.Min(1f, v));
        }

        private static bool PathClear(PoolRefBall[] balls, double ax, double ay, double bx, double by, double radius, int skipA, int skipB)
        {
            double ex = bx - ax, ey = by - ay, len2 = ex * ex + ey * ey;
            for (int i = 0; i < balls.Length; i++)
            {
                if (i == skipA || i == skipB) continue;
                var b = balls[i];
                if (b.Potted) continue;
                double t = len2 > 0 ? ((b.X - ax) * ex + (b.Y - ay) * ey) / len2 : 0;
                if (t < 0) t = 0; else if (t > 1) t = 1;
                double px = ax + ex * t - b.X, py = ay + ey * t - b.Y, r = radius + b.R;
                if (px * px + py * py < r * r) return false;
            }
            return true;
        }

        // Direct pots (ghost-ball aiming) for the player's target, best first.
        public List<PoolRefAim> Candidates(int player)
        {
            var scored = new List<KeyValuePair<double, PoolRefAim>>();
            var cue = CueBall;
            int target = TargetKind(player);
            for (int i = 1; i < Balls.Length; i++)
            {
                var b = Balls[i];
                if (b.Potted || b.Kind != target) continue;
                for (int p = 0; p < PoolRefTable.PocketX.Length; p++)
                {
                    // Aim at the pocket mouth slightly inside the table.
                    double mx = PoolRefTable.PocketX[p] * .93, my = PoolRefTable.PocketY[p] * .975;
                    double tx = mx - b.X, ty = my - b.Y, d2 = Math.Sqrt(tx * tx + ty * ty);
                    if (d2 < 1e-6) continue;
                    tx /= d2; ty /= d2;
                    double gx = b.X - tx * (b.R + cue.R), gy = b.Y - ty * (b.R + cue.R);
                    double cx = gx - cue.X, cy = gy - cue.Y, d1 = Math.Sqrt(cx * cx + cy * cy);
                    if (d1 < 1e-6) continue;
                    double cos = (cx * tx + cy * ty) / d1;
                    if (cos < .2) continue;                            // cut too thin
                    if (!PathClear(Balls, cue.X, cue.Y, gx, gy, cue.R, 0, i)) continue;
                    if (!PathClear(Balls, b.X, b.Y, mx, my, b.R, 0, i)) continue;
                    // Speed: under drag 1 a ball loses 1 unit of speed per unit travelled.
                    double speed = d1 + (d2 + 2.5) / cos + 1.5;
                    if (speed > PoolRefTable.MaxSpeed * .97) continue;  // out of reach
                    speed = Math.Max(4, speed);
                    double value = cos * cos / (1 + .06 * (d1 + d2));
                    scored.Add(new KeyValuePair<double, PoolRefAim>(value, new PoolRefAim(Math.Atan2(cy, cx) * 180 / Math.PI, speed)));
                }
            }
            scored.Sort((a, b) => b.Key.CompareTo(a.Key));
            var result = new List<PoolRefAim>();
            foreach (var kv in scored) result.Add(kv.Value);
            return result;
        }

        // Evaluates a shot for `player` by simulating it on a copy.
        public double Evaluate(PoolRefAim aim, int player)
        {
            var copy = Clone();
            copy._random = new Random(1);
            bool again;
            try { again = copy.Shoot(aim.Angle, aim.Speed); }
            catch (ArgumentException) { return -100; }
            if (copy.Over) return copy.Winner == player ? 100 : -100;
            double v = (copy.Score(player) - Score(player)) * 10 - (copy.Score(1 - player) - Score(1 - player)) * 6;
            if (again) v += 5;
            if (copy.Current != player && copy.BallInHand) v -= 8;
            if (copy.LastEvent == EventFoulNoHit || copy.LastEvent == EventFoulWrong) v -= 6;
            return v;
        }

        public PoolRefMatch Clone()
        {
            var m = new PoolRefMatch();
            m.Tier = Tier; m.VsBot = VsBot; m.Current = Current; m.First = First; m.Broken = Broken; m.BallInHand = BallInHand;
            m.Winner = Winner; m.Seed = Seed; m.Difficulty = Difficulty; m.Shots = Shots; m.Wins = new[] { Wins[0], Wins[1] };
            m.LastEvent = LastEvent; m.Balls = CopyBalls(); m._random = new Random(Seed + Shots);
            return m;
        }

        // The bot's planned shot (before noise) and the noisy shot it plays.
        public PoolRefAim PlanBot(out PoolRefAim ideal)
        {
            int me = Current;
            float d = ShotDifficulty();
            if (!Broken)
            {
                ideal = new PoolRefAim(90 + (_random.NextDouble() - .5) * 2, PoolRefTable.MaxSpeed);
                return Noisy(ideal, d);
            }
            var list = Candidates(me);
            int look = Math.Min(list.Count, 2 + (int)Math.Round(d * 5));
            PoolRefAim best = new PoolRefAim(0, 0); double bestValue = double.MinValue;
            for (int i = 0; i < look; i++)
            {
                double v = Evaluate(list[i], me);
                if (v > bestValue) { bestValue = v; best = list[i]; }
            }
            if (look == 0 || bestValue < 0)
            {
                // Safety: roll straight at the nearest target ball for a legal contact.
                var cue = CueBall; int target = TargetKind(me); double bd = double.MaxValue;
                PoolRefAim safety = new PoolRefAim(90, 8);
                for (int i = 1; i < Balls.Length; i++)
                {
                    var b = Balls[i];
                    if (b.Potted || b.Kind != target) continue;
                    double dx = b.X - cue.X, dy = b.Y - cue.Y, dd = Math.Sqrt(dx * dx + dy * dy);
                    bool clear = PathClear(Balls, cue.X, cue.Y, b.X, b.Y, cue.R, 0, i);
                    double rank = dd + (clear ? 0 : 50);
                    if (rank < bd) { bd = rank; safety = new PoolRefAim(Math.Atan2(dy, dx) * 180 / Math.PI, Math.Min(PoolRefTable.MaxSpeed, dd + 7)); }
                }
                if (look == 0 || Evaluate(safety, me) > bestValue) best = safety;
            }
            ideal = best;
            return Noisy(best, d);
        }

        private PoolRefAim Noisy(PoolRefAim aim, float d)
        {
            double spread = (1 - d) * 4.0 + .15;                      // degrees [I]
            double g = (_random.NextDouble() + _random.NextDouble() + _random.NextDouble() - 1.5) / 1.5;
            double powerErr = (1 - d) * .18 * (_random.NextDouble() * 2 - 1);
            return new PoolRefAim(aim.Angle + g * spread, Math.Max(2, Math.Min(PoolRefTable.MaxSpeed, aim.Speed * (1 + powerErr))));
        }

        // Bot ball in hand: try spots in the head zone and keep the best first candidate.
        public void PlaceCueForBot()
        {
            if (!BallInHand) return;
            double bx = CueBall.X, by = CueBall.Y, best = double.MinValue;
            for (int gx = -4; gx <= 4; gx++)
                for (int gy = -3; gy <= 3; gy++)
                {
                    double x = PoolRefTable.HeadX + gx * 1.1, y = PoolRefTable.HeadY + gy * 1.2;
                    if (!CanPlaceCue(x, y)) continue;
                    CueBall.X = x; CueBall.Y = y;
                    var list = Candidates(Current);
                    double v = list.Count > 0 ? 1 + Evaluate(list[0], Current) : 0;
                    if (v > best) { best = v; bx = x; by = y; }
                }
            CueBall.X = bx; CueBall.Y = by;
        }

        // ---- saves ----

        public PoolRefSave ToSave()
        {
            var s = new PoolRefSave();
            s.tier = Tier; s.vsBot = VsBot; s.current = Current; s.first = First; s.broken = Broken; s.ballInHand = BallInHand;
            s.winner = Winner; s.seed = Seed + Shots * 31; s.difficulty = Difficulty; s.shots = Shots; s.wins = new[] { Wins[0], Wins[1] };
            s.lastEvent = LastEvent;
            s.x = new float[Balls.Length]; s.y = new float[Balls.Length]; s.potted = new bool[Balls.Length];
            for (int i = 0; i < Balls.Length; i++) { s.x[i] = (float)Balls[i].X; s.y[i] = (float)Balls[i].Y; s.potted[i] = Balls[i].Potted; }
            return s;
        }

        public static PoolRefMatch FromSave(PoolRefSave s)
        {
            if (s == null || s.version != 1) throw new ArgumentException("save");
            if (s.tier < 0 || s.tier >= Tiers) throw new ArgumentException("tier");
            if (s.x == null || s.y == null || s.potted == null || s.x.Length != 16 || s.y.Length != 16 || s.potted.Length != 16) throw new ArgumentException("balls");
            if (s.current < 0 || s.current > 1 || s.winner < -1 || s.winner > 1) throw new ArgumentException("turn");
            var m = new PoolRefMatch();
            m.Tier = s.tier; m.VsBot = s.vsBot; m.Current = s.current; m.First = s.first & 1; m.Broken = s.broken; m.BallInHand = s.ballInHand;
            m.Winner = s.winner; m.Seed = s.seed; m.Difficulty = Math.Max(0f, Math.Min(1f, s.difficulty)); m.Shots = Math.Max(0, s.shots);
            m.Wins = s.wins != null && s.wins.Length == 2 ? new[] { Math.Max(0, s.wins[0]), Math.Max(0, s.wins[1]) } : new int[2];
            m.LastEvent = s.lastEvent ?? EventNone;
            m.Balls = Rack();
            for (int i = 0; i < 16; i++)
            {
                if (float.IsNaN(s.x[i]) || float.IsNaN(s.y[i]) || Math.Abs(s.x[i]) > 20 || Math.Abs(s.y[i]) > 30) throw new ArgumentException("position");
                m.Balls[i].X = s.x[i]; m.Balls[i].Y = s.y[i]; m.Balls[i].Potted = s.potted[i];
            }
            if (m.Balls[0].Potted) { m.Balls[0].Potted = false; m.Balls[0].X = PoolRefTable.CueSpotX; m.Balls[0].Y = PoolRefTable.CueSpotY; }
            m._random = new Random(m.Seed);
            return m;
        }
    }
}
