using System;
using System.Collections.Generic;

namespace PocketArcade
{
    // Flappy jump (72_FLAPPYDUNK) reference rules. C# 5 only (also compiled by
    // Windows PowerShell in Tests/Test-FlappyDunkRefModels.ps1); no UnityEngine.
    // Evidence: UIReview/apk-ui-analysis-20261130/72_FLAPPYDUNK.md.
    //  [D] FlappyDunkController.ballConfigs: Size 0.9, Speed (2.5, 6.8) on all
    //      three difficulty configs, AllowScoreFromBelow 1; hoopGameOverOffset 1;
    //      showGameOverDelay 0.91; three difficultyConfigs (Easy/Medium/Hard)
    //      with StartInGroups and the per-hoop curves copied below as numbers.
    //  [D] Ball Rigidbody2D gravityScale 1.8 (Physics2D gravity -9.81),
    //      CircleCollider radius 0.292; hoop rim colliders at x +-0.782,
    //      radius 0.48 x scale 0.367; ScoreArea 0.5 x 0.1; floor/roof boxes at
    //      y -+4.2 (height 1, FloorMat bounciness 0.5); camera ortho size 5,
    //      target offset x +1.5; fixed timestep 0.02; invincibleTime 2.
    //  [I] Curve x axis = hoops spawned (0..100); curves read piecewise-linear;
    //      swish scoring 1 + streak; inverted hoops must be entered from below;
    //      touching a closing wall is fatal; a shield absorbs one fatal event.
    [Serializable]
    public sealed class FlappyDunkRefSave
    {
        public int version, tier, best, runs, lastScore, bestStreak;
    }

    public sealed class FlappyDunkRefHoop
    {
        public int Index;
        public float BaseX, BaseY, X, Y, Angle, Scale;
        public bool Tilted, Moving, Horizontal, Shield, Hazard, Inverted, Fire;
        public float MoveDist, MoveSpeed, MoveClock;
        public bool Scored, Passed, Touched;
        public int Points;
        public float LocalX, LocalY;
        public bool HasLocal;
    }

    public sealed class FlappyDunkRefRun
    {
        public const int Tiers = 3;
        public const float Gravity = 9.81f * 1.8f, JumpVelocity = 6.8f, Speed = 2.5f;
        public const float BallRadius = 0.292f * 0.9f, BallSize = 0.9f;
        public const float WallY = 3.7f, FloorBounce = 0.5f, BounceThreshold = 1f;
        public const float FixedStep = 0.02f, HoopDistance = 4.2f, MissOffset = 1f;
        public const float RimOffset = 0.782f, RimRadius = 0.48f * 0.367f, RimDrop = 0.021f;
        public const float InvincibleTime = 2f, GameOverDelay = 0.91f, CameraLead = 1.5f;
        public const float ShrinkStartDelay = 3f, ShrinkTime = 2f;
        public const int MaxStreakForPoints = 9;

        // Events since the last TakeEvents().
        public const int EvJump = 1, EvScore = 2, EvSwish = 4, EvRim = 8, EvShieldGain = 16, EvShieldLost = 32,
            EvDeath = 64, EvBounce = 128, EvWallsClose = 256, EvWallsOpen = 512;

        // ---- per-tier data [D] (curve pairs: x, value) ----
        private sealed class Settings
        {
            public int[][] Groups; // Tilted, Moving, Shield, Hazard, Inverted, Shrinking
            public float[] MinY, MaxY, Scale, TiltChance, RotMin, RotMax, MoveChance, HorizontalChance,
                ShieldChance, HazardChance, HazardScale, ShrinkChance, ShrinkStay, InvertedChance, InvRotMin, InvRotMax;
            public float MinWallDist, MoveDistMin, MoveDistMax, MoveSpeedMin, MoveSpeedMax, ShrinkAmount;
            public int ShieldCooldown, HazardCooldown, ShrinkCooldown;
        }

        private static float[] C(params float[] pairs) { return pairs; }

        private static Settings[] _settings;
        private static Settings For(int tier)
        {
            if (_settings == null)
            {
                var easy = new Settings();
                easy.Groups = new[] { new[] { 5, 10, 5, 120, 40, 30 }, new[] { 10, 5, 5, 120, 30, 40 }, new[] { 10, 30, 5, 110, 50, 40 }, new[] { 20, 15, 5, 140, 30, 10 }, new[] { 15, 25, 5, 135, 10, 50 } };
                easy.MinY = C(0, -1, 68.383f, -1.8f); easy.MaxY = C(0, 1, 68.383f, 1.8f); easy.Scale = C(0, 0.85f);
                easy.MinWallDist = 1.7f; easy.TiltChance = C(0, 15, 1, 25); easy.RotMin = C(0, 10, 90, 45); easy.RotMax = C(0, -5, 90, -12);
                easy.MoveChance = C(0, 10, 95.214f, 25); easy.HorizontalChance = C(0, 5, 94.612f, 15);
                easy.MoveDistMin = 0.8f; easy.MoveDistMax = 1.8f; easy.MoveSpeedMin = 0.3f; easy.MoveSpeedMax = 0.5f;
                easy.ShieldChance = C(0, 10); easy.ShieldCooldown = 5; easy.HazardChance = C(0, 5, 94.612f, 10); easy.HazardCooldown = 10; easy.HazardScale = C(0, 1.1f);
                easy.ShrinkChance = C(0, 5, 94.612f, 15); easy.ShrinkAmount = 1.75f; easy.ShrinkStay = C(0, 8, 94.612f, 20); easy.ShrinkCooldown = 20;
                easy.InvertedChance = C(0, 5, 100, 10); easy.InvRotMin = C(0, 0); easy.InvRotMax = C(0, -10, 90, -20);

                var medium = new Settings();
                medium.Groups = new[] { new[] { 5, 10, 5, 20, 40, 30 }, new[] { 10, 5, 5, 20, 30, 40 }, new[] { 10, 30, 5, 10, 50, 40 }, new[] { 20, 15, 5, 40, 30, 10 }, new[] { 15, 25, 5, 35, 10, 50 } };
                medium.MinY = C(0, -1, 68.383f, -2); medium.MaxY = C(0, 1, 68.383f, 2);
                medium.Scale = C(0, .75f, 10.122f, .75f, 10.676f, .8f, 19.03f, .8f, 19.429f, .75f, 28.831f, .75f, 29.287f, .8f, 30.965f, .8f, 31.242f, .75f,
                    49.335f, .75f, 49.563f, .7f, 54.635f, .7f, 54.975f, .75f, 76.928f, .75f, 77.269f, .8f, 78.741f, .8f, 79.532f, .75f, 90.806f, .75f,
                    90.987f, .68f, 95.511f, .68f, 95.686f, .7f, 100, .7f);
                medium.MinWallDist = 1.55f; medium.TiltChance = C(0, 50.005f, 59.994f, 25.668f, 100.152f, 45.106f);
                medium.RotMin = C(0, 10, 90, 70); medium.RotMax = C(0, -10, 90, -20);
                medium.MoveChance = C(0, 10, 95.214f, 35); medium.HorizontalChance = C(0, 15, 94.612f, 25);
                medium.MoveDistMin = 0.8f; medium.MoveDistMax = 2f; medium.MoveSpeedMin = 0.4f; medium.MoveSpeedMax = 0.6f;
                medium.ShieldChance = C(0, 10); medium.ShieldCooldown = 5; medium.HazardChance = C(0, 5, 94.612f, 15); medium.HazardCooldown = 5; medium.HazardScale = C(0, .95f);
                medium.ShrinkChance = C(0, 5, 94.612f, 15); medium.ShrinkAmount = 2f; medium.ShrinkStay = C(0, 8, 94.612f, 20); medium.ShrinkCooldown = 20;
                medium.InvertedChance = C(0, 20.101f, 59.796f, 18.233f, 95.458f, 30.091f); medium.InvRotMin = C(0, 0, 90, 10); medium.InvRotMax = C(0, -10, 90, -20);

                var hard = new Settings();
                hard.Groups = new[] { new[] { 1, 10, 10, 20, 40, 30 }, new[] { 1, 2, 10, 20, 30, 40 }, new[] { 1, 30, 2, 2, 50, 40 }, new[] { 1, 15, 2, 40, 30, 2 }, new[] { 1, 25, 2, 35, 2, 50 } };
                hard.MinY = C(0, -2.1f); hard.MaxY = C(0, 2.1f);
                hard.Scale = C(0, .75f, 28.831f, .75f, 29.287f, .7f, 30.965f, .7f, 31.242f, .75f, 49.335f, .75f, 49.563f, .7f, 54.635f, .7f, 54.975f, .75f,
                    76.928f, .75f, 77.269f, .7f, 78.741f, .7f, 79.532f, .75f, 90.806f, .75f, 90.987f, .68f, 95.511f, .68f, 95.686f, .7f, 100, .7f);
                hard.MinWallDist = 1.5f; hard.TiltChance = C(0, 84.11f, 59.994f, 49.778f, 100.152f, 60.618f);
                hard.RotMin = C(0, 50.126f, 90, 70); hard.RotMax = C(0, -20, 90, -25);
                hard.MoveChance = C(0, 50, 95.214f, 35); hard.HorizontalChance = C(0, 36.041f, 94.612f, 50);
                hard.MoveDistMin = 0.8f; hard.MoveDistMax = 2.2f; hard.MoveSpeedMin = 0.5f; hard.MoveSpeedMax = 0.7f;
                hard.ShieldChance = C(0, 5); hard.ShieldCooldown = 10; hard.HazardChance = C(0, 6.987f, 94.612f, 15); hard.HazardCooldown = 5;
                hard.HazardScale = C(0, .799f, 30.402f, .799f, 30.858f, .749f, 32.537f, .749f, 32.813f, .799f, 50.907f, .799f, 51.134f, .749f, 56.206f, .749f,
                    56.546f, .799f, 78.499f, .799f, 78.84f, .749f, 80.312f, .749f, 81.103f, .799f, 92.377f, .799f, 92.558f, .729f, 97.083f, .729f, 97.258f, .75f, 100, .75f);
                hard.ShrinkChance = C(0, 10.008f, 94.612f, 15); hard.ShrinkAmount = 2.1f; hard.ShrinkStay = C(0, 12.732f, 94.612f, 20); hard.ShrinkCooldown = 20;
                hard.InvertedChance = C(0, 50, 59.796f, 18.233f, 95.458f, 30.091f); hard.InvRotMin = C(0, 5, 90, 10); hard.InvRotMax = C(0, -10, 90.9f, -25.377f);
                _settings = new[] { easy, medium, hard };
            }
            return _settings[Math.Max(0, Math.Min(Tiers - 1, tier))];
        }

        // Piecewise-linear read of a serialized curve (tangents ignored) [I].
        public static float Curve(float[] pairs, float x)
        {
            if (pairs == null || pairs.Length < 2) return 0;
            if (x <= pairs[0] || pairs.Length == 2) return pairs[1];
            for (int i = 2; i < pairs.Length; i += 2)
            {
                if (x <= pairs[i])
                {
                    float x0 = pairs[i - 2], y0 = pairs[i - 1], x1 = pairs[i], y1 = pairs[i + 1];
                    float t = x1 - x0 <= 1e-6f ? 1 : (x - x0) / (x1 - x0);
                    return y0 + (y1 - y0) * t;
                }
            }
            return pairs[pairs.Length - 1];
        }

        public static float HoopScaleAt(int tier, float hoop) { return Curve(For(tier).Scale, hoop); }
        public static float HoopRangeAt(int tier, float hoop) { return Curve(For(tier).MaxY, hoop); }
        public static float ShrinkAmountFor(int tier) { return For(tier).ShrinkAmount; }

        // ---- state ----
        public readonly int Tier;
        private readonly Settings _s;
        private uint _rng;
        private readonly int[] _group;
        public readonly List<FlappyDunkRefHoop> Hoops = new List<FlappyDunkRefHoop>();
        public bool Started, Over;
        public float Time, BallX, BallY, VX, VY, Invincible, OverClock;
        public int Score, Streak, BestStreak, Swishes, HoopsScored, SpawnCount;
        public bool HasShield;
        public string DeathCause = "";
        public int LastPoints, LastHoop = -1;
        private int _events;
        private float _nextHoopX, _accumulator;
        private int _shieldCooldown, _hazardCooldown, _shrinkCooldown;
        private bool _lastMoving;
        // Shrinking walls: phase 0 idle, 1 waiting, 2 closing, 3 holding, 4 opening.
        public int WallPhase;
        public float WallOffset, WallClock, WallTarget, WallStay;

        public FlappyDunkRefRun(int tier, uint seed)
        {
            Tier = Math.Max(0, Math.Min(Tiers - 1, tier));
            _s = For(Tier);
            _rng = seed == 0 ? 0x9E3779B9u : seed;
            _group = _s.Groups[NextInt(_s.Groups.Length)];
            BallX = 0; BallY = 0.4f; VX = Speed; VY = 0;
            _nextHoopX = HoopDistance;
            SpawnAhead();
        }

        public int StartOf(int feature) { return _group[feature]; }

        // ---- random ----
        private uint NextU() { _rng ^= _rng << 13; _rng ^= _rng >> 17; _rng ^= _rng << 5; return _rng; }
        private float NextFloat() { return (NextU() >> 8) * (1f / 16777216f); }
        private int NextInt(int n) { return (int)(NextU() % (uint)Math.Max(1, n)); }
        private float Range(float a, float b) { return a + (b - a) * NextFloat(); }
        private bool Chance(float percent) { return NextFloat() * 100f < percent; }

        public int TakeEvents() { int e = _events; _events = 0; return e; }
        public float CameraX { get { return BallX + CameraLead; } }
        public float FloorY { get { return -WallY + WallOffset; } }
        public float RoofY { get { return WallY - WallOffset; } }
        public bool WallsDeadly { get { return WallPhase >= 2; } }
        public int ComboLevel { get { return Streak >= 4 ? 2 : Streak >= 2 ? 1 : 0; } }

        public void Start()
        {
            if (Started || Over) return;
            Started = true;
        }

        public void Jump()
        {
            if (Over) return;
            if (!Started) Start();
            VY = JumpVelocity;
            _events |= EvJump;
        }

        // Real-time driver: fixed 0.02 s steps.
        public void Advance(float dt)
        {
            if (dt <= 0) return;
            _accumulator += Math.Min(dt, 0.25f);
            int guard = 0;
            while (_accumulator >= FixedStep && guard++ < 20) { _accumulator -= FixedStep; Step(); }
        }

        public float Interpolation { get { return _accumulator / FixedStep; } }

        public void Step()
        {
            float dt = FixedStep;
            if (!Started) { Time += dt; return; }
            Time += dt;
            if (Over) OverClock += dt;
            if (Invincible > 0) Invincible = Math.Max(0, Invincible - dt);

            // Walls.
            UpdateWalls(dt);

            // Ball.
            VY -= Gravity * dt;
            VX += (Speed - VX) * Math.Min(1f, 8f * dt);
            if (Over) VX *= 0.97f;
            BallX += VX * dt; BallY += VY * dt;
            float floor = FloorY, roof = RoofY;
            if (BallY - BallRadius < floor)
            {
                BallY = floor + BallRadius;
                if (!Over && WallsDeadly) Fatal("wall");
                if (VY < 0) { VY = -VY * FloorBounce; if (VY < BounceThreshold) VY = 0; else _events |= EvBounce; }
            }
            if (BallY + BallRadius > roof)
            {
                BallY = roof - BallRadius;
                if (!Over && WallsDeadly) Fatal("wall");
                if (VY > 0) { VY = -VY * FloorBounce; if (VY > -BounceThreshold) VY = 0; else _events |= EvBounce; }
            }

            // Hoops.
            for (int i = 0; i < Hoops.Count; i++)
            {
                var h = Hoops[i];
                if (h.Moving)
                {
                    h.MoveClock += dt * h.MoveSpeed;
                    float leg = h.MoveClock % 2f; float tri = leg <= 1 ? leg : 2 - leg;
                    float ease = (1 - (float)Math.Cos(tri * Math.PI)) * 0.5f;
                    if (h.Horizontal) { h.X = h.BaseX + h.MoveDist * ease; h.Y = h.BaseY; }
                    else { h.X = h.BaseX; h.Y = h.BaseY + h.MoveDist * (ease - 0.5f); }
                }
                if (Math.Abs(h.X - BallX) < 2.2f) Collide(h);
                Track(h);
            }
            while (Hoops.Count > 0 && Hoops[0].X < BallX - 4f) Hoops.RemoveAt(0);
            SpawnAhead();
        }

        private void UpdateWalls(float dt)
        {
            if (WallPhase == 0) return;
            WallClock += dt;
            if (WallPhase == 1 && WallClock >= ShrinkStartDelay) { WallPhase = 2; WallClock = 0; _events |= EvWallsClose; }
            if (WallPhase == 2)
            {
                WallOffset = WallTarget * Math.Min(1f, WallClock / ShrinkTime);
                if (WallClock >= ShrinkTime) { WallPhase = 3; WallClock = 0; }
            }
            else if (WallPhase == 3)
            {
                WallOffset = WallTarget;
                if (WallClock >= WallStay) { WallPhase = 4; WallClock = 0; _events |= EvWallsOpen; }
            }
            else if (WallPhase == 4)
            {
                WallOffset = WallTarget * Math.Max(0f, 1 - WallClock / ShrinkTime);
                if (WallClock >= ShrinkTime) { WallPhase = 0; WallClock = 0; WallOffset = 0; }
            }
        }

        // Rim ends: two circles at +-0.782 (scaled) in the hoop frame.
        public void RimEnd(FlappyDunkRefHoop h, int side, out float x, out float y)
        {
            double a = (h.Angle) * Math.PI / 180.0;
            float lx = side * RimOffset * h.Scale, ly = -RimDrop * h.Scale;
            x = h.X + (float)(lx * Math.Cos(a) - ly * Math.Sin(a));
            y = h.Y + (float)(lx * Math.Sin(a) + ly * Math.Cos(a));
        }

        private void Collide(FlappyDunkRefHoop h)
        {
            float rr = RimRadius * h.Scale;
            for (int side = -1; side <= 1; side += 2)
            {
                float cx, cy; RimEnd(h, side, out cx, out cy);
                float dx = BallX - cx, dy = BallY - cy;
                float d2 = dx * dx + dy * dy, min = BallRadius + rr;
                if (d2 >= min * min) continue;
                float d = (float)Math.Sqrt(Math.Max(d2, 1e-8f));
                float nx = d > 1e-4f ? dx / d : 0, ny = d > 1e-4f ? dy / d : 1;
                if (!Over && h.Hazard && Invincible <= 0) { Fatal("hazard"); if (Over) return; }
                BallX = cx + nx * min; BallY = cy + ny * min;
                float vn = VX * nx + VY * ny;
                if (vn < 0) { VX -= vn * nx; VY -= vn * ny; } // default material: no bounce [D bounciness 0]
                if (!h.Touched && !Over) { h.Touched = true; _events |= EvRim; }
            }
        }

        // Ball in the hoop frame; scoring when it crosses the score area.
        private void Track(FlappyDunkRefHoop h)
        {
            double a = -h.Angle * Math.PI / 180.0;
            float dx = BallX - h.X, dy = BallY - h.Y;
            float lx = (float)(dx * Math.Cos(a) - dy * Math.Sin(a)), ly = (float)(dx * Math.Sin(a) + dy * Math.Cos(a));
            float inner = (RimOffset - RimRadius) * h.Scale;
            if (h.HasLocal && !h.Scored && !h.Passed && !Over && Math.Abs(lx) < inner)
            {
                bool down = h.LocalY > 0 && ly <= 0, up = h.LocalY < 0 && ly >= 0;
                if (down || up)
                {
                    // Hoop frame "down" = entering from the rim's open side. An inverted
                    // hoop is rotated ~180 deg, so that is from below in the world.
                    bool valid = down || (!h.Inverted && AllowScoreFromBelow);
                    if (valid) Scored(h);
                    else { h.Passed = true; Fatal("wrongway"); }
                }
            }
            h.LocalX = lx; h.LocalY = ly; h.HasLocal = true;
            if (!h.Scored && !h.Passed && !Over && BallX > h.X + MissOffset)
            {
                h.Passed = true;
                Fatal("miss");
            }
        }

        public const bool AllowScoreFromBelow = true; // [D] ballConfigs.AllowScoreFromBelow 1

        private void Scored(FlappyDunkRefHoop h)
        {
            h.Scored = true; HoopsScored++;
            bool swish = !h.Touched;
            if (swish) { Streak++; Swishes++; BestStreak = Math.Max(BestStreak, Streak); }
            else Streak = 0;
            int points = swish ? 1 + Math.Min(Streak, MaxStreakForPoints) : 1;
            h.Points = points; Score += points; LastPoints = points; LastHoop = h.Index;
            _events |= EvScore | (swish ? EvSwish : 0);
            if (h.Shield && !HasShield) { HasShield = true; _events |= EvShieldGain; }
            // Fire hoops from a 3-swish streak (EnableFireHoops) [I threshold].
            if (Streak >= 3) for (int i = 0; i < Hoops.Count; i++) if (!Hoops[i].Scored) Hoops[i].Fire = true;
            if (Streak == 0) for (int i = 0; i < Hoops.Count; i++) Hoops[i].Fire = false;
        }

        private void Fatal(string cause)
        {
            if (Over) return;
            if (Invincible > 0 && cause != "miss" && cause != "wrongway") return;
            if (Invincible > 0) { Streak = 0; return; }
            if (HasShield)
            {
                HasShield = false; Invincible = InvincibleTime; Streak = 0;
                _events |= EvShieldLost;
                return;
            }
            Over = true; DeathCause = cause; Streak = 0;
            _events |= EvDeath;
        }

        private void SpawnAhead()
        {
            while (_nextHoopX < BallX + 9f) { Spawn(_nextHoopX); _nextHoopX += HoopDistance; }
        }

        private bool Eligible(int feature) { return SpawnCount >= _group[feature]; }

        private void Spawn(float x)
        {
            int k = SpawnCount;
            var h = new FlappyDunkRefHoop();
            h.Index = k; h.BaseX = h.X = x;
            float minY = Curve(_s.MinY, k), maxY = Curve(_s.MaxY, k);
            h.BaseY = Range(minY, maxY);
            h.Scale = Curve(_s.Scale, k);
            if (k > 0)
            {
                h.Inverted = Eligible(4) && Chance(Curve(_s.InvertedChance, k));
                if (h.Inverted) h.Angle = 180 + Range(Curve(_s.InvRotMax, k), Curve(_s.InvRotMin, k)) * (NextInt(2) == 0 ? 1 : -1);
                else if (Eligible(0) && Chance(Curve(_s.TiltChance, k)))
                {
                    h.Tilted = true;
                    h.Angle = Range(Curve(_s.RotMax, k), Curve(_s.RotMin, k)) * (NextInt(2) == 0 ? 1 : -1);
                }
                if (Eligible(1) && !_lastMoving && WallPhase == 0 && Chance(Curve(_s.MoveChance, k)))
                {
                    h.Moving = true;
                    h.Horizontal = Chance(Curve(_s.HorizontalChance, k));
                    h.MoveDist = Range(_s.MoveDistMin, _s.MoveDistMax);
                    h.MoveSpeed = Range(_s.MoveSpeedMin, _s.MoveSpeedMax);
                    h.MoveClock = h.Horizontal ? 0 : 0.5f;
                }
                if (_shieldCooldown > 0) _shieldCooldown--;
                if (_hazardCooldown > 0) _hazardCooldown--;
                if (_shrinkCooldown > 0) _shrinkCooldown--;
                if (Eligible(2) && _shieldCooldown <= 0 && !HasShield && Chance(Curve(_s.ShieldChance, k))) { h.Shield = true; _shieldCooldown = _s.ShieldCooldown; }
                else if (Eligible(3) && _hazardCooldown <= 0 && Chance(Curve(_s.HazardChance, k)))
                {
                    h.Hazard = true; _hazardCooldown = _s.HazardCooldown; h.Scale = Curve(_s.HazardScale, k);
                }
                if (Eligible(5) && WallPhase == 0 && _shrinkCooldown <= 0 && Chance(Curve(_s.ShrinkChance, k)))
                {
                    WallPhase = 1; WallClock = 0; WallTarget = _s.ShrinkAmount; WallStay = Curve(_s.ShrinkStay, k);
                    _shrinkCooldown = _s.ShrinkCooldown;
                }
            }
            _lastMoving = h.Moving;
            h.Y = h.BaseY;
            Hoops.Add(h);
            SpawnCount++;
            if (WallPhase != 0) ClampForWalls();
        }

        // Keep hoops ahead clear of closing walls (HoopMinWallDist).
        private void ClampForWalls()
        {
            float limit = Math.Max(0f, WallY - WallTarget - _s.MinWallDist);
            for (int i = 0; i < Hoops.Count; i++)
            {
                var h = Hoops[i];
                if (h.X < BallX + 1) continue;
                h.BaseY = Math.Max(-limit, Math.Min(limit, h.BaseY));
                if (h.Moving && !h.Horizontal) h.Moving = false;
                h.Y = h.BaseY;
                if (h.Moving) h.X = h.BaseX;
            }
        }

        public FlappyDunkRefHoop NextHoop()
        {
            for (int i = 0; i < Hoops.Count; i++)
            {
                var h = Hoops[i];
                if (!h.Scored && !h.Passed && h.X + MissOffset > BallX) return h;
            }
            return null;
        }

        // Simple autopilot (tests and the idle demo): fall through each hoop from
        // above; climb through inverted hoops from below.
        public bool AutoWantsJump()
        {
            if (Over) return false;
            if (!Started) return true;
            var h = NextHoop();
            if (h == null) return BallY < 0 && VY <= 0;
            float w = (RimOffset - RimRadius) * h.Scale * 0.55f;
            float vx = Math.Max(0.5f, VX);
            if (h.Inverted)
            {
                // Rising crossing of the hoop line if we jump now.
                float drop = BallY - h.Y;
                float disc = JumpVelocity * JumpVelocity + 2 * Gravity * drop;
                if (drop < 0 && disc >= 0)
                {
                    float t = (JumpVelocity - (float)Math.Sqrt(disc)) / Gravity;
                    float cross = BallX + vx * t;
                    if (cross >= h.X - w && cross <= h.X + w * 0.6f) return true;
                }
                return BallY < h.Y - 1.25f && VY <= 0 && h.X - BallX > 1.2f;
            }
            if (BallY > RoofY - 1.45f) return false;
            float dx = h.X - BallX;
            if (dx > 2.4f) return VY < 0 && BallY < h.Y + 0.35f && !UnderRim();
            // Falling crossing of the hoop line if we jump now.
            float disc0 = JumpVelocity * JumpVelocity + 2 * Gravity * (BallY - h.Y);
            if (disc0 >= 0)
            {
                float t0 = (JumpVelocity + (float)Math.Sqrt(disc0)) / Gravity;
                float x0 = BallX + vx * t0;
                if (x0 >= h.X - w && x0 <= h.X + w) return true;
            }
            // Too low to come down through it: climb (scores from below or recovers).
            return VY < 0 && BallY < h.Y - 0.9f;
        }

        // Ball just under a hoop it already passed: jumping would only hit the rim.
        private bool UnderRim()
        {
            if (BallY < FloorY + BallRadius + 0.35f) return false;
            for (int i = 0; i < Hoops.Count; i++)
            {
                var h = Hoops[i];
                if (Math.Abs(h.X - BallX) < 1.0f && BallY < h.Y && h.Y - BallY < 1.3f) return true;
            }
            return false;
        }

        public void AutoStep(float seconds)
        {
            int steps = (int)Math.Round(seconds / FixedStep);
            for (int i = 0; i < steps && !Over; i++)
            {
                if (AutoWantsJump()) Jump();
                Step();
            }
        }

        // ---- per-tier records ----
        public static FlappyDunkRefSave NewSave(int tier)
        {
            var s = new FlappyDunkRefSave(); s.version = 1; s.tier = Math.Max(0, Math.Min(Tiers - 1, tier)); return s;
        }

        public static FlappyDunkRefSave Validate(FlappyDunkRefSave s, int tier)
        {
            if (s == null || s.version != 1 || s.tier != tier || s.best < 0 || s.runs < 0 || s.lastScore < 0) return NewSave(tier);
            return s;
        }

        // Returns true for a new best.
        public static bool Record(FlappyDunkRefSave s, int score, int streak)
        {
            s.runs++; s.lastScore = Math.Max(0, score); s.bestStreak = Math.Max(s.bestStreak, streak);
            if (score > s.best) { s.best = score; return true; }
            return false;
        }
    }
}
