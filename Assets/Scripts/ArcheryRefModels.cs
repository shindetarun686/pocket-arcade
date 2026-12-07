using System;
using System.Collections.Generic;

namespace PocketArcade
{
    // Archery (112_ARCHERY2) rules, aim sway, wind and scoring, independently
    // implemented. The original APK is a gameplay guide only (evidence sheet
    // UIReview/apk-ui-analysis-20261130/112_ARCHERY2.md). Target-plane units:
    // x right, y up, the bullseye at (0, 0). No original code is used.
    // [D] serialized values used: 3 rounds x 3 arrows (_numberOfRounds,
    //   _shotsPerRound), per-tier target distances Easy 15/20/25, Medium
    //   30/35/40, Hard 30/38/45 (defaults 28/35/42 for the friend game), wind
    //   speed Easy 0-0.2, Medium 0-0.8, Hard 0-1.0 (default 0-0.8), aim speed
    //   0.08 / 0.11 / 0.12 (default 0.1), arrow speed 50 units/s, max aim time
    //   5 s with the timer circle after 2 s, aim delay 0.3 s, bow pull 0.7 s,
    //   initial move damping 0.9 over 1 s, aim max radius 3.8, initial aim
    //   offset 1-3 units, camera zoom-in 7 units, ten ring sections scoring
    //   1..10 (circle colliders r 5.12 x section scale x 0.3 board scale ->
    //   1.52 ... 0.15 units), the 12 x 12 board (x 0.3 -> 3.6 units, 0 points),
    //   wind display 0-5, bot delayToTouch 1, delayToShoot 4, variance 2,
    //   precision 0.1, bot difficulty intervals Easy 0.01-0.1 / Medium
    //   0.1-0.7 / Hard 0.4-0.9 with 20 % variation, extreme difficulty when
    //   the human leads by 5.
    // [D] rules from the tutorial pages (paraphrased): 9 arrows each, hold to
    //   aim and release to shoot, the timer circle then an automatic shot,
    //   wind pushes the arrow, inner rings score more, 3 sets of 3 arrows
    //   taking turns, highest total wins.
    // [I] our own design: the sway path (a 3:2 Lissajous figure, amplitude
    //   0.015 x distance, phase speed 25 x aim speed rad/s, ramped from 10 %
    //   over the first second), wind drift 1.35 x wind x flight time, eight
    //   wind directions re-rolled every arrow, each player shooting a full set
    //   of three before the turn passes with the same player opening every
    //   round, and how the bot uses its settings (wind compensation, error
    //   radius precision + variance x (1 - d) x |gaussian|, release time).
    // Written for C# 5 (model test compiler). Deterministic: one seeded
    // System.Random.
    [Serializable]
    public sealed class ArcheryRefSave
    {
        public int version = 1;
        public int tier;
        public bool vsBot = true;
        public int first;
        public int current;
        public int round;
        public int shotInSet;
        public int[] score;
        public int[] arrowPlayer;
        public int[] arrowRound;
        public float[] arrowX;
        public float[] arrowY;
        public int[] arrowPoints;
        public float windAngle;
        public float windSpeed;
        public float phase;
        public int winner = -1;
        public int seed;
        public float difficulty;
        public int shots;
        public int[] wins;
    }

    public sealed class ArcheryRefArrow
    {
        public int Player, Round, Points;
        public double X, Y;
    }

    // Result of one release.
    public sealed class ArcheryRefHit
    {
        public const int Ring = 0, Board = 1, Miss = 2;
        public int Player, Points, Kind;
        public double AimX, AimY, SwayX, SwayY, DriftX, DriftY, X, Y, Flight, Distance;
        public bool Bullseye { get { return Points == 10; } }
    }

    public static class ArcheryRefRules
    {
        public const int Rounds = 3, ShotsPerSet = 3, Tiers = 3;
        public const double ArrowSpeed = 50, MaxAimTime = 5, CircleDelay = 2, AimDelay = .3, PullTime = .7;
        public const double InitialDamping = .9, InitialDampingTime = 1, AimMaxRadius = 3.8, InitialOffsetMin = 1, InitialOffsetMax = 3;
        public const double ZoomIn = 7, BoardHalf = 1.8, WindDisplayMax = 5;
        public const double SwayPerDistance = .015, SwayRate = 25, WindDrift = 1.35;
        public const double BotDelayToTouch = 1, BotDelayToShoot = 4, BotVariance = 2, BotPrecision = .1;
        public const int ExtremeLead = 5;
        public const float Variation = .2f;
        public static readonly double[][] Distance = { new double[] { 15, 20, 25 }, new double[] { 30, 35, 40 }, new double[] { 30, 38, 45 } };
        public static readonly double[] FriendDistance = { 28, 35, 42 };
        public static readonly double[] WindMax = { .2, .8, 1.0 };
        public const double FriendWindMax = .8;
        public static readonly double[] AimSpeed = { .08, .11, .12 };
        public const double FriendAimSpeed = .1;
        public static readonly float[] TierLow = { .01f, .1f, .4f };
        public static readonly float[] TierHigh = { .1f, .7f, .9f };
        // Outer radius of the ring scoring k at index k - 1 (5.12 x scale x 0.3).
        public static readonly double[] RingRadius = { 1.5206, 1.3670, 1.2134, 1.0598, .9062, .7526, .5990, .4454, .2918, .1505 };

        public static int PointsAt(double x, double y)
        {
            double r = Math.Sqrt(x * x + y * y);
            for (int k = 10; k >= 1; k--) if (r <= RingRadius[k - 1]) return k;
            return 0;
        }

        public static int KindAt(double x, double y)
        {
            if (PointsAt(x, y) > 0) return ArcheryRefHit.Ring;
            return Math.Abs(x) <= BoardHalf && Math.Abs(y) <= BoardHalf ? ArcheryRefHit.Board : ArcheryRefHit.Miss;
        }

        // Hand sway after `hold` seconds of aiming at `distance`.
        public static void Sway(double aimSpeed, double distance, double hold, double phase, out double sx, out double sy)
        {
            double ramp = hold >= InitialDampingTime ? 1 : 1 - InitialDamping * (1 - Math.Max(0, hold) / InitialDampingTime);
            double amp = SwayPerDistance * distance * ramp, w = aimSpeed * SwayRate;
            sx = amp * Math.Sin(3 * w * hold + phase);
            sy = amp * Math.Sin(2 * w * hold);
        }

        public static void Drift(double windAngle, double windSpeed, double distance, out double dx, out double dy)
        {
            double a = windAngle * Math.PI / 180, push = WindDrift * windSpeed * distance / ArrowSpeed;
            dx = Math.Cos(a) * push; dy = Math.Sin(a) * push;
        }

        public static double WindDisplay(double windSpeed) { return Math.Round(windSpeed * WindDisplayMax, 1); }

        // 0 calm, 1 breeze, 2 strong (three display colours / arrow counts).
        public static int WindStrength(double windSpeed)
        {
            double v = windSpeed * WindDisplayMax;
            return v < 5 / 3.0 ? 0 : v < 10 / 3.0 ? 1 : 2;
        }

        public static void ClampAim(ref double x, ref double y)
        {
            double r = Math.Sqrt(x * x + y * y);
            if (r > AimMaxRadius) { x *= AimMaxRadius / r; y *= AimMaxRadius / r; }
        }
    }

    public sealed class ArcheryRefMatch
    {
        public int Tier;
        public bool VsBot;
        public int First;                // opens every round
        public int Current;
        public int Round;                // 0..2 (3 = finished)
        public int ShotInSet;            // arrows the current player has shot this round
        public int[] Score = new int[2];
        public List<ArcheryRefArrow> Arrows = new List<ArcheryRefArrow>();
        public double WindAngle, WindSpeed, Phase;
        public int Winner = -1;          // 0, 1, 2 = draw
        public int Seed;
        public float Difficulty;
        public int Shots;
        public int[] Wins = new int[2];
        private Random _random;

        public bool Over { get { return Winner >= 0; } }
        public double Distance { get { return VsBot ? ArcheryRefRules.Distance[Tier][Math.Min(Round, 2)] : ArcheryRefRules.FriendDistance[Math.Min(Round, 2)]; } }
        public double AimSpeed { get { return VsBot ? ArcheryRefRules.AimSpeed[Tier] : ArcheryRefRules.FriendAimSpeed; } }
        public double WindMax { get { return VsBot ? ArcheryRefRules.WindMax[Tier] : ArcheryRefRules.FriendWindMax; } }
        public int ArrowsLeft { get { return ArcheryRefRules.ShotsPerSet - ShotInSet; } }

        public static ArcheryRefMatch New(int tier, bool vsBot, int first, int seed)
        {
            if (tier < 0 || tier >= ArcheryRefRules.Tiers) throw new ArgumentException("tier");
            var m = new ArcheryRefMatch();
            m.Tier = tier; m.VsBot = vsBot; m.First = first & 1; m.Current = m.First; m.Seed = seed;
            m._random = new Random(seed);
            float low = ArcheryRefRules.TierLow[tier], high = ArcheryRefRules.TierHigh[tier];
            float d = low + (float)m._random.NextDouble() * (high - low);
            d *= 1 + ((float)m._random.NextDouble() * 2 - 1) * ArcheryRefRules.Variation;
            m.Difficulty = Math.Max(0, Math.Min(1, d));
            m.NewWind();
            return m;
        }

        public ArcheryRefMatch Rematch()
        {
            var m = New(Tier, VsBot, 1 - First, Seed * 31 + 7 + Shots);
            m.Wins = new[] { Wins[0], Wins[1] };
            return m;
        }

        private void NewWind()
        {
            WindAngle = 45 * _random.Next(8);
            WindSpeed = _random.NextDouble() * WindMax;
            Phase = _random.NextDouble() * Math.PI * 2;
        }

        // Where the crosshair starts when the bow is drawn ([D] 1-3 units off centre).
        public void InitialAim(out double x, out double y)
        {
            double a = _random.NextDouble() * Math.PI * 2;
            double r = ArcheryRefRules.InitialOffsetMin + _random.NextDouble() * (ArcheryRefRules.InitialOffsetMax - ArcheryRefRules.InitialOffsetMin);
            x = Math.Cos(a) * r; y = Math.Sin(a) * r;
        }

        public void SwayAt(double hold, out double sx, out double sy)
        {
            ArcheryRefRules.Sway(AimSpeed, Distance, hold, Phase, out sx, out sy);
        }

        // Where an arrow released now would land (sway + wind), without shooting.
        public void Predict(double aimX, double aimY, double hold, out double x, out double y)
        {
            ArcheryRefRules.ClampAim(ref aimX, ref aimY);
            double sx, sy, dx, dy;
            SwayAt(Math.Min(hold, ArcheryRefRules.MaxAimTime), out sx, out sy);
            ArcheryRefRules.Drift(WindAngle, WindSpeed, Distance, out dx, out dy);
            x = aimX + sx + dx; y = aimY + sy + dy;
        }

        // Releases the current player's arrow aimed at (aimX, aimY) after `hold` seconds.
        public ArcheryRefHit Shoot(double aimX, double aimY, double hold)
        {
            if (Over) throw new InvalidOperationException("over");
            if (double.IsNaN(aimX) || double.IsNaN(aimY) || double.IsNaN(hold) || hold < 0) throw new ArgumentException("aim");
            hold = Math.Min(hold, ArcheryRefRules.MaxAimTime);
            ArcheryRefRules.ClampAim(ref aimX, ref aimY);
            var hit = new ArcheryRefHit();
            hit.Player = Current; hit.AimX = aimX; hit.AimY = aimY; hit.Distance = Distance;
            SwayAt(hold, out hit.SwayX, out hit.SwayY);
            ArcheryRefRules.Drift(WindAngle, WindSpeed, Distance, out hit.DriftX, out hit.DriftY);
            hit.X = aimX + hit.SwayX + hit.DriftX; hit.Y = aimY + hit.SwayY + hit.DriftY;
            hit.Points = ArcheryRefRules.PointsAt(hit.X, hit.Y);
            hit.Kind = ArcheryRefRules.KindAt(hit.X, hit.Y);
            hit.Flight = Distance / ArcheryRefRules.ArrowSpeed;
            var arrow = new ArcheryRefArrow();
            arrow.Player = Current; arrow.Round = Round; arrow.X = hit.X; arrow.Y = hit.Y; arrow.Points = hit.Points;
            Arrows.Add(arrow);
            Score[Current] += hit.Points;
            Shots++;
            Advance();
            return hit;
        }

        private void Advance()
        {
            ShotInSet++;
            if (ShotInSet >= ArcheryRefRules.ShotsPerSet)
            {
                ShotInSet = 0;
                if (Current == First) Current = 1 - First;
                else
                {
                    Round++;
                    Current = First;
                    if (Round >= ArcheryRefRules.Rounds)
                    {
                        Winner = Score[0] > Score[1] ? 0 : Score[1] > Score[0] ? 1 : 2;
                        if (Winner < 2) Wins[Winner]++;
                        return;
                    }
                }
            }
            NewWind();
        }

        // True right after a round finished (the next shot is a new round's first).
        public bool RoundJustStarted { get { return !Over && ShotInSet == 0 && Current == First && Shots > 0; } }

        public int RoundArrows(int player, int round)
        {
            int n = 0;
            foreach (var a in Arrows) if (a.Player == player && a.Round == round) n++;
            return n;
        }

        // ---- bot ----

        // Effective skill: the drawn difficulty, or 1 when the human leads by 5 or more ([D] extreme difficulty).
        public double BotSkill { get { return Score[0] - Score[1] >= ArcheryRefRules.ExtremeLead ? 1 : Difficulty; } }

        private double Gaussian()
        {
            double u1 = 1 - _random.NextDouble(), u2 = _random.NextDouble();
            return Math.Sqrt(-2 * Math.Log(u1)) * Math.Cos(2 * Math.PI * u2);
        }

        // Bot release: aim point, hold time and the hit point it is going for.
        public void PlanBot(out double aimX, out double aimY, out double hold)
        {
            double d = BotSkill;
            hold = ArcheryRefRules.AimDelay + ArcheryRefRules.BotDelayToTouch * .5 + _random.NextDouble() * (ArcheryRefRules.BotDelayToShoot - ArcheryRefRules.BotDelayToTouch);
            double error = ArcheryRefRules.BotPrecision + ArcheryRefRules.BotVariance * (1 - d) * Math.Abs(Gaussian());
            double a = _random.NextDouble() * Math.PI * 2;
            double tx = Math.Cos(a) * error, ty = Math.Sin(a) * error;
            double sx, sy, dx, dy;
            SwayAt(hold, out sx, out sy);
            ArcheryRefRules.Drift(WindAngle, WindSpeed, Distance, out dx, out dy);
            // Better bots read more of the wind; everyone steadies the sway.
            double read = .5 + .5 * d;
            aimX = tx - sx - dx * read; aimY = ty - sy - dy * read;
            ArcheryRefRules.ClampAim(ref aimX, ref aimY);
        }

        // ---- saves ----

        public ArcheryRefSave ToSave()
        {
            var s = new ArcheryRefSave();
            s.tier = Tier; s.vsBot = VsBot; s.first = First; s.current = Current; s.round = Round; s.shotInSet = ShotInSet;
            s.score = new[] { Score[0], Score[1] };
            int n = Arrows.Count;
            s.arrowPlayer = new int[n]; s.arrowRound = new int[n]; s.arrowX = new float[n]; s.arrowY = new float[n]; s.arrowPoints = new int[n];
            for (int i = 0; i < n; i++)
            {
                var a = Arrows[i];
                s.arrowPlayer[i] = a.Player; s.arrowRound[i] = a.Round; s.arrowX[i] = (float)a.X; s.arrowY[i] = (float)a.Y; s.arrowPoints[i] = a.Points;
            }
            s.windAngle = (float)WindAngle; s.windSpeed = (float)WindSpeed; s.phase = (float)Phase;
            s.winner = Winner; s.seed = Seed; s.difficulty = Difficulty; s.shots = Shots;
            s.wins = new[] { Wins[0], Wins[1] };
            return s;
        }

        public static ArcheryRefMatch FromSave(ArcheryRefSave s)
        {
            if (s == null || s.version != 1) throw new ArgumentException("save");
            if (s.tier < 0 || s.tier >= ArcheryRefRules.Tiers) throw new ArgumentException("tier");
            if (s.round < 0 || s.round > ArcheryRefRules.Rounds || s.shotInSet < 0 || s.shotInSet >= ArcheryRefRules.ShotsPerSet) throw new ArgumentException("round");
            if (s.score == null || s.score.Length != 2 || s.score[0] < 0 || s.score[1] < 0) throw new ArgumentException("score");
            if (s.winner < -1 || s.winner > 2 || s.shots < 0) throw new ArgumentException("state");
            int n = s.arrowPlayer == null ? 0 : s.arrowPlayer.Length;
            if (s.arrowRound == null || s.arrowX == null || s.arrowY == null || s.arrowPoints == null
                || s.arrowRound.Length != n || s.arrowX.Length != n || s.arrowY.Length != n || s.arrowPoints.Length != n
                || n > ArcheryRefRules.Rounds * ArcheryRefRules.ShotsPerSet * 2) throw new ArgumentException("arrows");
            if (double.IsNaN(s.windAngle) || double.IsNaN(s.windSpeed) || s.windSpeed < 0 || s.windSpeed > 1.0001 || double.IsNaN(s.phase)) throw new ArgumentException("wind");
            var m = New(s.tier, s.vsBot, s.first, s.seed);
            int[] total = new int[2];
            for (int i = 0; i < n; i++)
            {
                if (s.arrowPlayer[i] < 0 || s.arrowPlayer[i] > 1 || s.arrowRound[i] < 0 || s.arrowRound[i] >= ArcheryRefRules.Rounds) throw new ArgumentException("arrow");
                if (double.IsNaN(s.arrowX[i]) || double.IsNaN(s.arrowY[i]) || s.arrowPoints[i] < 0 || s.arrowPoints[i] > 10) throw new ArgumentException("arrow");
                var a = new ArcheryRefArrow();
                a.Player = s.arrowPlayer[i]; a.Round = s.arrowRound[i]; a.X = s.arrowX[i]; a.Y = s.arrowY[i]; a.Points = s.arrowPoints[i];
                total[a.Player] += a.Points;
                m.Arrows.Add(a);
            }
            if (total[0] != s.score[0] || total[1] != s.score[1]) throw new ArgumentException("score");
            m.Current = s.current & 1; m.Round = s.round; m.ShotInSet = s.shotInSet;
            m.Score = new[] { s.score[0], s.score[1] };
            m.WindAngle = s.windAngle; m.WindSpeed = s.windSpeed; m.Phase = s.phase;
            m.Winner = s.winner; m.Shots = s.shots;
            if (s.difficulty >= 0 && s.difficulty <= 1) m.Difficulty = s.difficulty;
            m.Wins = s.wins != null && s.wins.Length == 2 ? new[] { Math.Max(0, s.wins[0]), Math.Max(0, s.wins[1]) } : new int[2];
            m._random = new Random(s.seed ^ (s.shots * 7919 + s.score[0] * 31 + s.score[1] * 131));
            return m;
        }
    }
}
