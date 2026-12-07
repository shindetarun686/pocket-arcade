using System;
using System.Collections.Generic;

namespace PocketArcade
{
    // Ball Run (132_SLOPE) rules, independently implemented from the original
    // APK prefab data (UIReview/apk-ui-analysis-20261125/132_SLOPE.md). The
    // course lives in a slope frame: S runs down the 15-degree slope, X is
    // lateral and H is the height above the slope plane. Platform shapes,
    // composition order, obstacle positions and the per-difficulty arrays
    // (forward speed factor, speed increase, boost, obstacle hit-box size)
    // are serialized values; the base speed, gravity, hold speed and bank
    // drift are our own design. Written for C# 5 (model test compiler).
    [Serializable]
    public sealed class BallRunRefSave
    {
        public int version = 2;
        public int[] best = new int[5];
        public int runs;
    }

    public sealed class BallRunObstacle
    {
        public float X, S, Size, Length, MoveAmp, MovePeriod;
        public int Stack = 1;          // cubes stacked on top of each other
        public bool Wall;              // fake-tunnel side wall (long block)
        public float Height { get { return Size * Stack; } }
    }

    public sealed class BallRunPiece
    {
        public const int Floor = 0, Tunnel = 1, Curve = 2;
        public int Id, Kind;
        public string Name = "";
        public float S0, Length, H, X, FloorShift, Width, Roll, CurveAmp;
        public bool Ramp;
        public float RampWidth;
        public float SpeedS0, SpeedS1, Boost;   // boost zone (track S), 0 = none, 0.5 half, 1 full
        public float RoofS0, RoofS1;            // fake-tunnel roof (visual only)
        public readonly List<BallRunObstacle> Obstacles = new List<BallRunObstacle>();
        public float S1 { get { return S0 + Length; } }
        public float End { get { return S1 + (Ramp ? BallRunRefRun.RampLength : 0); } }

        // Centre line of the floor at track position s.
        public float CenterAt(float s)
        {
            float c = X + FloorShift;
            if (Kind == Curve && Length > 0)
            {
                float u = Math.Max(0, Math.Min(Length, s - S0));
                c += CurveAmp * (float)Math.Sin(Math.PI * (u - Length / 2) / (Length / 2));
            }
            return c;
        }
    }

    public sealed class BallRunRefRun
    {
        public const float SlopeDegrees = 15f;          // All_Pivot pitch
        public const float BallRadius = .405f;          // Player 0.75 x 0.5 x SphereCollider 1.08
        public const float RampLength = 2.7f;           // Ramp floor scale z 1.35 x 2
        public const float RampDegrees = 30f;           // rampAngles {30,30,30,30}
        public const float MaxSpeed = 80f;              // maximumForwardSpeed
        public const float SideSpeed = 42f;             // sphereSideSpeed
        public const float SpeedUpDuration = 1f;        // speedUpDuration
        public const float ScoreInterval = .5f;         // scoreTimeInterval
        public const int TunnelEvery = 2;               // spawnTunnelEvery
        public const int BeginningCount = 2;            // beginningPlatformSpawnAmount
        public const float BaseSpeed = 20f;             // designed: world units per second at factor 1
        public const float HoldSpeed = 12f;             // designed: hold-to-steer lateral speed
        public const float BankDrift = 14f;             // designed: sideways drift speed on banked platforms (x sin roll)
        public const float FallLimit = 12f;             // designed: below the last floor = fell
        public const float TunnelHalf = 3.4f;           // designed: half-pipe keeps the ball inside

        private static readonly float[] ForwardFactor = { .9f, 1f, 1.1f, 1.1f };        // ballForwardSpeed
        private static readonly float[] IncreaseRatio = { .02f, .03f, .05f, .05f };     // ballForwardSpeedIncreaseRatio
        private static readonly float[] PermanentAfterBoost = { .02f, .04f, .06f, .02f }; // permanentSpeedIncreaseAfterSpeedBoost
        private static readonly float[] BoostMultiplier = { .5f, .5f, .5f, .5f };        // boostSpeedMultplier
        private static readonly float[] HitBoxScale = { .7f, .8f, 1f, 1f };              // boxColliderSizeMultipliers

        public readonly int Tier;
        public readonly List<BallRunPiece> Pieces = new List<BallRunPiece>();
        public float S, X, H, VH, VX, Speed, BoostTimer, BoostScale, Time, PendingX, LastTop, Roll;
        public int HoldDir, Score, LandCount, LaunchCount, BoostCount, Compositions;
        public bool Started, Alive = true, Grounded = true;
        public string DeathCause = "";
        public int SupportId = -1;

        private int _rng, _nextId, _compsSinceTunnel, _beginningLeft;
        private float _nextS, _nextH, _originX, _scoreClock, _highestScored = float.MinValue;
        private bool _firstPlaced;

        public BallRunRefRun(int seed, int tier)
        {
            if (tier < 0 || tier > 4) throw new ArgumentException("Tier must be 0-4.");
            Tier = tier;
            _rng = seed == 0 ? 1 : seed;
            Speed = BaseSpeed * ForwardFactor[Index];
            _beginningLeft = BeginningCount;
            SpawnStartingTunnel();
            EnsureAhead();
            S = 1.5f; X = 0; H = 0; LastTop = 0; Grounded = true;
        }

        private int Index { get { return Math.Min(Tier, 3); } }
        public float HitScale { get { return HitBoxScale[Index]; } }
        public float BaseForTier { get { return BaseSpeed * ForwardFactor[Index]; } }
        public float EffectiveSpeed { get { return BoostTimer > 0 ? Math.Min(MaxSpeed, Speed * (1 + BoostMultiplier[Index] * BoostScale)) : Speed; } }
        public float Gravity { get { return 20f + EffectiveSpeed; } }   // designed: stronger with speed (IncExtraGravityWithSpeed)
        public float Distance { get { return Math.Max(0, S); } }

        public void Start() { if (Alive) Started = true; }

        public void Drag(float units) { if (Alive) PendingX += units; }

        public BallRunPiece PieceById(int id)
        {
            for (int i = 0; i < Pieces.Count; i++) if (Pieces[i].Id == id) return Pieces[i];
            return null;
        }

        // ---------------- Course generation ----------------
        private int Next(int n)
        {
            _rng = unchecked(_rng * 1103515245 + 12345);
            return ((_rng >> 16) & 0x7fff) % n;
        }

        private BallRunPiece Add(int kind, string name, float length, float width, float xOffset)
        {
            var p = new BallRunPiece();
            p.Id = _nextId++; p.Kind = kind; p.Name = name; p.S0 = _nextS; p.Length = length; p.Width = width;
            p.H = _nextH; p.X = _originX + xOffset;
            Pieces.Add(p);
            return p;
        }

        private void Advance(BallRunPiece p, float gap, float drop)
        {
            _nextS = p.S1 + gap; _nextH = p.H - drop;
        }

        private static BallRunObstacle Cube(float x, float s, float size, int stack)
        {
            var o = new BallRunObstacle(); o.X = x; o.S = s; o.Size = size; o.Length = size; o.Stack = stack;
            return o;
        }

        private void SpawnStartingTunnel()
        {
            // StartingTunnel: 40-unit floor inside the tunnel, half-speed panel, ramp, EndPoint 15 ahead / 4.74 lower.
            var p = Add(BallRunPiece.Tunnel, "StartingTunnel", 40, 8, 0);
            p.Ramp = true; p.RampWidth = 8; p.Boost = .5f; p.SpeedS0 = p.S0 + 4.4f; p.SpeedS1 = p.S0 + 34.4f;
            Advance(p, 15, 4.74f);
        }

        private void Platform(string type, float xOffset, float param)
        {
            BallRunPiece p;
            switch (type)
            {
                case "Basic":
                    p = Add(BallRunPiece.Floor, "Basic", 60, 8, xOffset); Advance(p, 5, 4); break;
                case "Angled":
                    p = Add(BallRunPiece.Floor, "Angled", 80, 7.97f, xOffset); p.Roll = param; Advance(p, 5, 4); break;
                case "AngledStart":
                    p = Add(BallRunPiece.Floor, "Angled", 60, 7.97f, xOffset); p.Roll = param; Advance(p, 5, 4); break;
                case "X":
                    p = Add(BallRunPiece.Floor, "X", 100, 8, xOffset);
                    p.Obstacles.Add(Cube(p.X, p.S0 + 64.7f, 2.5f, 1));
                    p.Obstacles.Add(Cube(p.X + 3, p.S0 + 45.7f, 1.25f, 1)); p.Obstacles.Add(Cube(p.X - 3, p.S0 + 45.7f, 1.25f, 1));
                    p.Obstacles.Add(Cube(p.X + 3, p.S0 + 90f, 1.25f, 1)); p.Obstacles.Add(Cube(p.X - 3, p.S0 + 90f, 1.25f, 1));
                    Advance(p, 5, 4); break;
                case "SideToSide":
                    p = Add(BallRunPiece.Floor, "SideToSide", 90, 8, xOffset);
                    var mover = Cube(p.X, p.S0 + 68.9f, 2.5f, 1); mover.MoveAmp = 3; mover.MovePeriod = 2.5f; p.Obstacles.Add(mover);
                    Advance(p, 5, 4); break;
                case "Thin":
                    p = Add(BallRunPiece.Floor, "Thin", 90, 2.67f, xOffset); p.FloorShift = param;
                    p.Ramp = true; p.RampWidth = 2.67f; Advance(p, 10, 4); break;
                case "V":
                case "MovingV":
                    p = Add(BallRunPiece.Floor, type, 100, 8, xOffset);
                    var tip = Cube(p.X, p.S0 + 60f, 2.5f, 1);
                    if (type == "MovingV") { tip.MoveAmp = 3; tip.MovePeriod = 2.5f; }
                    p.Obstacles.Add(tip);
                    p.Obstacles.Add(Cube(p.X + 2.65f, p.S0 + 90f, 2.5f, 1)); p.Obstacles.Add(Cube(p.X - 2.65f, p.S0 + 90f, 2.5f, 1));
                    Advance(p, 5, 4); break;
                case "Single":
                    p = Add(BallRunPiece.Floor, "Single", 50, 8, xOffset);
                    int code = (int)param;   // 0: centre, 1: +2.65, -1: -2.65, 2: centre and -2.5, -2: centre and +2.5
                    if (code == 1) p.Obstacles.Add(Cube(p.X + 2.65f, p.S0 + 40.2f, 2.5f, 2));
                    else if (code == -1) p.Obstacles.Add(Cube(p.X - 2.65f, p.S0 + 40.2f, 2.5f, 2));
                    else p.Obstacles.Add(Cube(p.X, p.S0 + 40.2f, 2.5f, 2));
                    if (code == 2) p.Obstacles.Add(Cube(p.X - 2.5f, p.S0 + 40.2f, 2.5f, 2));
                    if (code == -2) p.Obstacles.Add(Cube(p.X + 2.5f, p.S0 + 40.2f, 2.5f, 2));
                    Advance(p, 5, 4); break;
                case "Fake":
                    p = Add(BallRunPiece.Floor, "FakeTunnel", 120, 8, xOffset);
                    for (int side = -1; side <= 1; side += 2)
                    {
                        var wall = Cube(p.X + side * 2.7f, p.S0 + 108.75f, 2.5f, 1); wall.Length = 22.5f; wall.Wall = true; p.Obstacles.Add(wall);
                    }
                    p.RoofS0 = p.S0 + 100; p.RoofS1 = p.S0 + 120;
                    p.Ramp = true; p.RampWidth = 3; Advance(p, 10, 4); break;
                case "Dual":
                    p = Add(BallRunPiece.Floor, "Dual", 140, 8, xOffset);
                    p.Obstacles.Add(Cube(p.X, p.S0 + 55f, 2.5f, 1)); p.Obstacles.Add(Cube(p.X, p.S0 + 116f, 2.5f, 1));
                    Advance(p, 5, 4); break;
                case "Curve":
                    p = Add(BallRunPiece.Curve, "Curve", 256, 8.8f, xOffset); p.CurveAmp = 7.7f * param; Advance(p, 5, 4.3f); break;
                default:
                    throw new ArgumentException("Unknown platform " + type);
            }
        }

        // Compositions 1-20 (normal pool), Starting 1-3 and the beginning pool {5,6,7,8}.
        private void Composition(int number)
        {
            float origin = _originX;
            switch (number)
            {
                case 1: Platform("X", 0, 0); Platform("X", 0, 0); Platform("X", 0, 0); break;
                case 2: Platform("Thin", 0, 0); Platform("Thin", 0, 3); Platform("Thin", 0, -3); break;
                case 3: Platform("Thin", 0, 0); Platform("Thin", 0, 3); Platform("Thin", 0, -3); break;
                case 4: Platform("SideToSide", 0, 0); Platform("SideToSide", 0, 0); Platform("SideToSide", 0, 0); break;
                case 5: Platform("Angled", 0, 30); Platform("Angled", -5, -30); Platform("Angled", 0, 30); break;
                case 6: Platform("Angled", 0, -30); Platform("Angled", 5, 30); Platform("Angled", 0, -30); break;
                case 7: Platform("Single", 0, 0); Platform("Single", 0, 1); Platform("Single", 0, 2); break;
                case 8: Platform("Single", 0, 0); Platform("Single", 0, -1); Platform("Single", 0, -2); break;
                case 9: Platform("Curve", 0, 1); break;
                case 10: Platform("Curve", 0, -1); break;
                case 11: Platform("V", 0, 0); Platform("V", 0, 0); Platform("V", 0, 0); break;
                case 12: Platform("Fake", 0, 0); Platform("Fake", -4, 0); Platform("Fake", 0, 0); break;
                case 13: Platform("Fake", 0, 0); Platform("Fake", 4, 0); Platform("Fake", 0, 0); break;
                case 14:
                case 15: Platform("Dual", 0, 0); Platform("Dual", 0, 0); break;
                case 16: Platform("X", 0, 0); Platform("SideToSide", 0, 0); Platform("X", 0, 0); break;
                case 17: Platform("Thin", 0, 0); Platform("SideToSide", 0, 0); Platform("SideToSide", 0, 0); break;
                case 18: Platform("Angled", 0, 30); Platform("Dual", -5, 0); break;
                case 19: Platform("Angled", 0, -30); Platform("Dual", 5, 0); break;
                case 20: Platform("MovingV", 0, 0); Platform("MovingV", 0, 0); Platform("MovingV", 0, 0); break;
                case 101: Platform("AngledStart", 0, 20); Platform("Single", 0, 2); break;          // Starting 1
                case 102: Platform("AngledStart", 0, -24.8f); Platform("Single", 0, -2); break;     // Starting 2
                case 103: Platform("Basic", 0, 0); Platform("Single", 0, 0); break;                 // Starting 3
                default: throw new ArgumentException("Unknown composition " + number);
            }
            // The next composition starts at the last platform's end point.
            _originX = Pieces[Pieces.Count - 1].X;
            if (Math.Abs(_originX) > 30) _originX = origin;   // designed: keep the course near the middle
            Compositions++;
        }

        private void SpawnTunnel()
        {
            // Tunnel prefab: 60-unit lead-in floor, 36.5-unit tunnel with a full speed panel and a ramp.
            var lead = Add(BallRunPiece.Floor, "TunnelLeadIn", 60, 8, 0); Advance(lead, 2.5f, 2f);
            var t = Add(BallRunPiece.Tunnel, "Tunnel", 36.5f, 8, 0);
            t.Ramp = true; t.RampWidth = 8; t.Boost = 1; t.SpeedS0 = t.S0 + 3; t.SpeedS1 = t.S0 + 33;
            Advance(t, 8.6f, 4.74f);
        }

        public void EnsureAhead()
        {
            while (_nextS < S + 420)
            {
                if (!_firstPlaced) { _firstPlaced = true; Composition(101 + Next(3)); continue; }
                if (_beginningLeft > 0) { _beginningLeft--; Composition(5 + Next(4)); _compsSinceTunnel++; continue; }
                if (_compsSinceTunnel >= TunnelEvery) { _compsSinceTunnel = 0; SpawnTunnel(); continue; }
                Composition(1 + Next(20)); _compsSinceTunnel++;
            }
            // Forget pieces far behind the ball.
            while (Pieces.Count > 0 && Pieces[0].End < S - 80) Pieces.RemoveAt(0);
        }

        // ---------------- Physics ----------------
        public float ObstacleX(BallRunObstacle o, float time)
        {
            if (o.MoveAmp == 0 || o.MovePeriod <= 0) return o.X;
            return o.X + o.MoveAmp * (float)Math.Sin(2 * Math.PI * time / o.MovePeriod);
        }

        // Floor (or ramp) under the point, with its surface height.
        public BallRunPiece SupportAt(float s, float x, out float top)
        {
            top = 0;
            for (int i = 0; i < Pieces.Count; i++)
            {
                var p = Pieces[i];
                if (s < p.S0 || s > p.End) continue;
                float c = p.CenterAt(Math.Min(s, p.S1));
                bool onRamp = p.Ramp && s > p.S1;
                float half = (onRamp ? p.RampWidth : p.Width) / 2 * (float)Math.Cos(p.Roll * Math.PI / 180);
                if (Math.Abs(x - c) > half) continue;
                top = p.H + (float)Math.Tan(p.Roll * Math.PI / 180) * (x - c);
                if (onRamp) top = p.H + (s - p.S1) * (float)Math.Tan(RampDegrees * Math.PI / 180);
                return p;
            }
            return null;
        }

        private BallRunPiece PieceAt(float s)
        {
            for (int i = 0; i < Pieces.Count; i++) if (s >= Pieces[i].S0 && s <= Pieces[i].End) return Pieces[i];
            return null;
        }

        public void Step(float dt)
        {
            if (!Started || !Alive || dt <= 0) return;
            int steps = (int)Math.Ceiling(dt / (1f / 120f));
            float h = dt / steps;
            for (int i = 0; i < steps && Alive; i++) Tick(h);
        }

        private void Die(string cause)
        {
            Alive = false; DeathCause = cause; PendingX = 0; HoldDir = 0;
        }

        private void Tick(float dt)
        {
            Time += dt;
            Speed = Math.Min(MaxSpeed, Speed + BaseForTier * IncreaseRatio[Index] * dt);
            if (BoostTimer > 0)
            {
                BoostTimer -= dt;
                if (BoostTimer <= 0) { BoostTimer = 0; Speed = Math.Min(MaxSpeed, Speed + BaseForTier * PermanentAfterBoost[Index]); }
            }
            float v = EffectiveSpeed;

            // Lateral: drag displacement limited by the side speed, hold, bank drift.
            float limit = SideSpeed * dt;
            float move = Math.Max(-limit, Math.Min(limit, PendingX));
            X += move; PendingX -= move;
            X += HoldDir * HoldSpeed * dt;
            var under = Grounded ? PieceById(SupportId) : null;
            Roll = under != null ? under.Roll : 0;
            // Banked platforms push the ball towards their low side (constant drift the player counters).
            float drift = under != null && under.Roll != 0 ? -Math.Sign(under.Roll) * (float)Math.Sin(Math.Abs(under.Roll) * Math.PI / 180) * BankDrift : 0;
            VX += (drift - VX) * Math.Min(1, 3 * dt);
            X += VX * dt;
            var inside = PieceAt(S);
            if (inside != null && inside.Kind == BallRunPiece.Tunnel && S <= inside.S1 && H <= inside.H + 1)
            {
                float c = inside.CenterAt(S);
                X = Math.Max(c - TunnelHalf, Math.Min(c + TunnelHalf, X));
                X += (c - X) * Math.Min(1, 1.5f * dt);
                VX = 0;
            }

            float prevS = S, prevH = H;
            S += v * dt;

            float top;
            var support = SupportAt(S, X, out top);
            if (Grounded)
            {
                var last = PieceById(SupportId);
                if (last != null && last.Ramp && prevS <= last.End && S > last.End)
                {
                    // Off the end of a ramp: launch.
                    Grounded = false; H = last.H + RampLength * (float)Math.Tan(RampDegrees * Math.PI / 180);
                    VH = v * (float)Math.Sin(RampDegrees * Math.PI / 180); LaunchCount++;
                }
                else if (support != null && top <= H + .6f && top >= H - .6f || support != null && support.Id == SupportId)
                {
                    H = top; SupportId = support.Id; LastTop = Math.Max(top, support.H);
                }
                else { Grounded = false; VH = 0; }
            }
            if (!Grounded)
            {
                VH -= Gravity * dt; H += VH * dt;
                if (support != null && VH <= 0 && H <= top && prevH >= top - .9f)
                {
                    H = top; VH = 0; Grounded = true; SupportId = support.Id; LastTop = support.H; LandCount++;
                }
                else if (H < LastTop - FallLimit) { Die("fall"); return; }
            }

            // Speed panels.
            for (int i = 0; i < Pieces.Count; i++)
            {
                var p = Pieces[i];
                if (p.Boost > 0 && prevS < p.SpeedS0 && S >= p.SpeedS0)
                {
                    BoostTimer = SpeedUpDuration; BoostScale = p.Boost; BoostCount++;
                }
            }

            // Obstacles (box colliders scaled per difficulty).
            float r = BallRadius;
            for (int i = 0; i < Pieces.Count; i++)
            {
                var p = Pieces[i];
                if (p.End < S - 20 || p.S0 > S + 20) continue;
                for (int k = 0; k < p.Obstacles.Count; k++)
                {
                    var o = p.Obstacles[k];
                    float halfL = o.Length / 2 * HitScale, halfW = o.Size / 2 * HitScale;
                    if (Math.Abs(S - o.S) > halfL + r) continue;
                    if (Math.Abs(X - ObstacleX(o, Time)) > halfW + r) continue;
                    float topH = p.H + o.Height;
                    if (H - r < topH && H + r > p.H - 1) { Die("crash"); return; }
                }
            }

            // Score: one point per interval while the ball keeps going forward.
            _scoreClock += dt;
            while (_scoreClock >= ScoreInterval)
            {
                _scoreClock -= ScoreInterval;
                if (S > _highestScored + .01f) { Score++; _highestScored = S; }
            }
            EnsureAhead();
        }

        // ---------------- Autopilot (tests and demos) ----------------
        // Picks a lateral target that avoids the obstacles ahead and stays over
        // the floor the ball will be on; returns the drag applied.
        public float AutoSteer()
        {
            if (!Alive) return 0;
            float v = Math.Max(1, EffectiveSpeed);
            float look = v * .9f + 10;
            var current = Grounded ? PieceById(SupportId) : null;
            BallRunPiece target;
            float probeS, lo, hi, nextLo = 0, nextHi = 0;
            bool lineUp = false;
            if (current != null)
            {
                target = current; probeS = Math.Min(S + v * .15f, current.S1);
                Range(current, probeS, out lo, out hi);
                // Near the end of a platform without a ramp, line up with the next one as well.
                if (!current.Ramp && current.End - S < v * .5f + 3)
                {
                    var next = NextAfter(current);
                    if (next != null) { Range(next, next.S0 + 1, out nextLo, out nextHi); lineUp = true; }
                }
            }
            else
            {
                float landS;
                target = PredictLanding(out landS);
                if (target == null) target = NextAfter(PieceAt(S));
                if (target == null) return 0;
                probeS = Math.Min(Math.Max(landS, target.S0), target.S1);
                Range(target, probeS, out lo, out hi);
            }
            float c0 = target.CenterAt(probeS);
            float best = Math.Max(lo, Math.Min(hi, c0)), bestCost = float.MaxValue;
            for (float x = lo; x <= hi + .001f; x += .1f)
            {
                float cost = Math.Abs(x - X) * .05f + Math.Abs(x - c0) * .02f;
                if (lineUp) cost += 40 * (Math.Max(0, nextLo - x) + Math.Max(0, x - nextHi));
                float moveTime = Math.Abs(x - X) / SideSpeed;
                for (int i = 0; i < Pieces.Count; i++)
                {
                    var p = Pieces[i];
                    if (p.End < S - 5 || p.S0 > S + look) continue;
                    for (int k = 0; k < p.Obstacles.Count; k++)
                    {
                        var o = p.Obstacles[k];
                        float halfL = o.Length / 2 * HitScale + BallRadius;
                        float ahead = o.S - S;
                        if (ahead < -halfL - .5f || ahead > look) continue;
                        float when = Time + Math.Max(0, ahead - halfL) / v;
                        float hard = o.Size / 2 * HitScale + BallRadius + .12f + (o.MoveAmp > 0 ? .5f : 0);
                        float ox = ObstacleX(o, when);
                        float weight = (float)Math.Exp(-Math.Max(0, ahead - halfL) / (v * .12f + 2));
                        float d = Math.Abs(x - ox);
                        if (d < hard) cost += 1000 * weight;
                        else if (d < hard + .5f) cost += 30 * (hard + .5f - d) / .5f * weight;
                        // Sliding sideways into a block before the move is finished.
                        bool entering = (X <= ox - hard && x > ox - hard) || (X >= ox + hard && x < ox + hard);
                        if (entering && ahead - halfL < v * moveTime) cost += 800 * weight;
                    }
                }
                if (cost < bestCost) { bestCost = cost; best = x; }
            }
            float drag = best - X - PendingX;
            Drag(drag);
            return drag;
        }

        // Lateral range the ball centre can use on a piece (with a safety margin).
        private void Range(BallRunPiece p, float s, out float lo, out float hi)
        {
            float c = p.CenterAt(Math.Min(s, p.S1));
            float width = p.Ramp && s > p.S1 - 20 ? Math.Min(p.Width, p.RampWidth) : p.Width;
            float half = width / 2 * (float)Math.Cos(p.Roll * Math.PI / 180) - (p.Roll != 0 ? .9f : .55f);
            if (p.Kind == BallRunPiece.Tunnel) half = Math.Min(half, TunnelHalf - .3f);
            half = Math.Max(.05f, half);
            lo = c - half; hi = c + half;
        }

        private BallRunPiece NextAfter(BallRunPiece p)
        {
            BallRunPiece next = null;
            float from = p != null ? p.S1 : S;
            for (int i = 0; i < Pieces.Count; i++)
                if (Pieces[i].S0 > from && (next == null || Pieces[i].S0 < next.S0)) next = Pieces[i];
            return next;
        }

        // Where the current flight meets a floor (ballistic, no steering).
        public BallRunPiece PredictLanding(out float landS)
        {
            float v = EffectiveSpeed, g = Gravity, s = S, h = H, vh = VH;
            for (int i = 0; i < 400; i++)
            {
                float ph = h;
                s += v * .01f; vh -= g * .01f; h += vh * .01f;
                for (int k = 0; k < Pieces.Count; k++)
                {
                    var p = Pieces[k];
                    if (s < p.S0 || s > p.End) continue;
                    if (vh <= 0 && h <= p.H && ph >= p.H - .9f && s <= p.End - 1.5f) { landS = s; return p; }
                }
                if (h < LastTop - FallLimit) break;
            }
            landS = s;
            return null;
        }

        // ---------------- Records ----------------
        public static BallRunRefSave NewSave() { return new BallRunRefSave(); }

        public static BallRunRefSave Validate(BallRunRefSave s)
        {
            if (s == null || s.version != 2 || s.best == null || s.best.Length != 5 || s.runs < 0) throw new ArgumentException("Bad Ball Run save.");
            for (int i = 0; i < 5; i++) if (s.best[i] < 0) throw new ArgumentException("Bad Ball Run best score.");
            return s;
        }

        public static int BestFor(BallRunRefSave s, int tier)
        {
            if (s == null || s.best == null || tier < 0 || tier >= s.best.Length) return 0;
            return s.best[tier];
        }

        // Stores a finished run; true when it beats the tier's best.
        public static bool RecordRun(BallRunRefSave s, int tier, int score)
        {
            if (s == null || tier < 0 || tier > 4) throw new ArgumentException("Bad record.");
            s.runs++;
            if (score > s.best[tier]) { s.best[tier] = score; return true; }
            return false;
        }
    }
}
