using System;

namespace PocketArcade
{
    // Ping Pong (1_PINGPONG) rules, independently implemented from the original
    // APK evidence (UIReview/apk-ui-analysis-20261126/1_PINGPONG.md). Top-down
    // table in world units: X across the table, Z along it (south = red = you,
    // north = blue = bot or friend), H = height above the table surface.
    // Serialized values used [D]: scoreToWin 7, table 10.97 x 20.76, rackets
    // at Z -12 / +12 and height 2, capsule reach 1.67 (centre 0.66 towards
    // the table), ball radius 0.4, serve positions (0, 2, -8/+8), floor -6,
    // shot time 0.9 s with the AnimationCurve (Hermite slopes 1.3627 /
    // 0.3368), Bezier handle heights 3.99 / 2.86, spin modifier 0.3, racket
    // lerp 0.5, swipe sampled over 0.2 s, gesture limit 15 degrees, CPU
    // difficulty intervals Easy 0.3-0.5 / Medium 0.4-0.6 / Hard 0.85-1.0 with
    // 20 % per-shot variation, CPU lerp 0.15-0.2 and an "extreme" difficulty
    // when the player leads by 3. Everything else (shot mapping, bounce
    // speed, CPU error/speed/fault model, serve order, pauses) is our own
    // design. Written for C# 5 (model test compiler); fixed 60 Hz steps, all
    // randomness from one seeded System.Random so tests are deterministic.
    [Serializable]
    public sealed class PingPongRefSave
    {
        public int version = 2;
        public int tier;
        public bool vsBot = true;
        public int red;
        public int blue;
        public int server;
        public int seed;
        public float difficulty;
        public bool over;
    }

    // The ball: held (serve), in flight (Bezier arc to a landing point) or free
    // (ballistic after a table contact). Pure kinematics, no rules.
    public sealed class PingPongRefBall
    {
        public const int Held = 0, Flying = 1, Free = 2, Resting = 3;
        public const int None = 0, Landed = 1, LandedOut = 2, SecondBounce = 3, Floor = 4;
        public int Mode;
        public float X, Z, H;
        public float X0, Z0, H0, X1, Z1, Dur, Time, Spin;
        public float VX, VZ, VH;
        public int Toward;           // +1 flying north, -1 south
        public bool Bounced;         // landed legally on the receiver's half

        public PingPongRefBall Copy()
        {
            var b = new PingPongRefBall();
            b.Mode = Mode; b.X = X; b.Z = Z; b.H = H; b.X0 = X0; b.Z0 = Z0; b.H0 = H0; b.X1 = X1; b.Z1 = Z1;
            b.Dur = Dur; b.Time = Time; b.Spin = Spin; b.VX = VX; b.VZ = VZ; b.VH = VH; b.Toward = Toward; b.Bounced = Bounced;
            return b;
        }

        public void Hold(float x, float h, float z)
        {
            Mode = Held; X = x; H = h; Z = z; VX = VZ = VH = 0; Bounced = false; Toward = 0;
        }

        public void Launch(float x1, float z1, float duration, float spin, int toward)
        {
            Mode = Flying; X0 = X; Z0 = Z; H0 = H; X1 = x1; Z1 = z1; Dur = Math.Max(.2f, duration); Time = 0; Spin = spin;
            Toward = toward; Bounced = false; VX = VZ = VH = 0;
        }

        // ControllerPingPong curvaAnimazione: Hermite keys (0,0, slope 1.3627) and (1,1, slope 0.3368).
        public static float Ease(float t)
        {
            if (t <= 0) return 0;
            if (t >= 1) return 1;
            float t2 = t * t, t3 = t2 * t;
            return (t3 - 2 * t2 + t) * 1.3627f + (-2 * t3 + 3 * t2) + (t3 - t2) * .3368f;
        }

        private void PlaceAt(float u)
        {
            float dist = Math.Abs(Z1 - Z0);
            X = X0 + (X1 - X0) * u + Spin * PingPongRefBoard.SpinModifier * dist * u * (1 - u);
            Z = Z0 + (Z1 - Z0) * u;
            float a = 1 - u, p0 = H0, p1 = Math.Max(0, H0) + PingPongRefBoard.HandleStart, p2 = PingPongRefBoard.HandleEnd;
            H = a * a * a * p0 + 3 * a * a * u * p1 + 3 * a * u * u * p2;
        }

        public bool OverTable()
        {
            return Math.Abs(X) <= PingPongRefBoard.TableHalfWidth + PingPongRefBoard.BallRadius * .5f
                && Math.Abs(Z) <= PingPongRefBoard.TableHalfLength + PingPongRefBoard.BallRadius * .5f;
        }

        public int Advance(float dt)
        {
            if (Mode == Flying)
            {
                Time += dt;
                float t = Math.Min(1, Time / Dur);
                PlaceAt(Ease(t));
                if (t < 1) return None;
                // Leave the table with a share of the shot's average speed (designed;
                // the eased arc itself ends slowly, curve slope 0.3368 at t = 1).
                float rate = .3368f / Dur, keep = PingPongRefBoard.ReboundKeep / Dur;
                VX = (X1 - X0) * keep + Spin * PingPongRefBoard.SpinKick;
                VZ = (Z1 - Z0) * keep;
                X = X1; Z = Z1; H = 0;
                Mode = Free;
                bool legal = OverTable() && Math.Sign(Z1) == Toward;
                if (legal) { Bounced = true; VH = PingPongRefBoard.BounceSpeed; return Landed; }
                VH = -3 * PingPongRefBoard.HandleEnd * rate;
                H = -.01f;
                return LandedOut;
            }
            if (Mode == Free)
            {
                X += VX * dt; Z += VZ * dt;
                VH -= PingPongRefBoard.Gravity * dt;
                float before = H;
                H += VH * dt;
                if (before >= 0 && H <= 0 && VH < 0 && OverTable())
                {
                    H = 0; VH = PingPongRefBoard.BounceSpeed * .6f;
                    return SecondBounce;
                }
                if (H <= PingPongRefBoard.FloorHeight || Math.Abs(Z) > 30 || Math.Abs(X) > 30)
                {
                    H = Math.Max(H, PingPongRefBoard.FloorHeight); VX = VZ = VH = 0; Mode = Resting;
                    return Floor;
                }
            }
            return None;
        }
    }

    public sealed class PingPongRefBoard
    {
        public const int Tiers = 3;                     // difficultyInvervalEasy/Medium/Hard [D]
        public const int ScoreToWin = 7;                // ControllerPingPong.scoreToWin [D]
        public const int ExtremeLead = 3;               // differenceOfScoreForExtremeDifficulty [D]
        public const float Dt = 1f / 60f;               // SbloccaFPS maxFPS 60 [D]
        public const float BallRadius = .4f;            // Pallina.raggioPallina [D]
        public const float RacketLine = 12f;            // RacchettaROSSA z -12 / BLU z +12 [D]
        public const float RacketHeight = 2f;           // altezzaRacchetta [D]
        public const float Reach = 1.67f;               // CapsuleCollider radius [D]
        public const float ReachOffset = .66f;          // capsule centre +-0.66 towards the table [D]
        public const float ContactLow = -3f, ContactHigh = 7f;  // capsule height 10 about y 2 [D]
        public const float ServeZ = 8f, ServeHeight = 2f;       // PosizioneServizio (0, 2, -+8) [D]
        public const float TableHalfWidth = 5.484f;     // Campo_Fill 10.969 [D]
        public const float TableHalfLength = 10.378f;   // Campo_Fill 20.756 [D]
        public const float ScreenHalfWidth = 9.242f;    // Vincoli DX/SX anchored to the screen edges [D]
        public const float ShotTime = .9f;              // tempoAnimazione [D]
        public const float HandleStart = 3.99f, HandleEnd = 2.86f;  // CurvaTraiettoria handle heights [D]
        public const float SpinModifier = .3f;          // modificatoreSpin [D]
        public const float FloorHeight = -6f;           // coordinataPavimento [D]
        public const float Gravity = 30f;               // coefficienteRimbalzo 30 [D value; use as gravity I]
        public const float BounceSpeed = 15f;           // designed: rebound peaks ~3.75 above the table
        public const float SpinKick = 2f;               // designed: sideways kick of a spun ball at the bounce
        public const float ReboundKeep = .75f;          // designed: rebound keeps 75 % of the shot's average speed
        public const float RacketLerp = .5f;            // lerpVelocitaRacchetta [D]
        public const float SampleSeconds = .2f;         // secondiSuCuiFareIlSampling [D]
        public const float GestureMaxAngle = 15f;       // angoloMassimoConsentitoGesture [D]
        public const float DirectionReach = 4.8f;       // designed (modificatoreDirezione 8 is [D], its scale is not)
        public const float RacketNearZ = 6f, RacketFarZ = 17f;  // designed racket depth range (|z|)
        public const float CpuServeDelay = .8f;         // designed
        public const float PointPause = .9f;            // designed
        public const float RallyPressure = .08f;        // designed: the bot's aim error grows with the rally length
        public const float DifficultyVariation = .2f;   // difficultyRandomVariationPercentage [D]
        public const float CpuLerpMin = .15f, CpuLerpMax = .2f;  // RacchettaBLU intervalloVelocitaCPU [D]
        private static readonly float[] DifficultyMin = { .3f, .4f, .85f };   // [D]
        private static readonly float[] DifficultyMax = { .5f, .6f, 1f };     // [D]
        private const int HistoryLength = 13;           // 0.2 s at 60 Hz

        public const int Serve = 0, Flight = 1, Rebound = 2, Dead = 3, Over = 4;

        public readonly int Tier;
        public readonly bool VsBot;
        public readonly int Seed;
        public readonly float Difficulty;               // CPU base difficulty drawn at match start
        public readonly PingPongRefBall Ball = new PingPongRefBall();
        public readonly float[] RacketX = new float[2], RacketZ = new float[2], TargetX = new float[2], TargetZ = new float[2];
        public int Red, Blue, Server, Phase, Winner = -1, Hitter = -1, Rally, Hits, TableBounces, PointsPlayed, LastPointWinner = -1, LastPointKind;
        public float ShotDifficulty, LastPower, LastDirection, LastSpin, CpuAimX;
        public bool LastPointFault;
        private readonly float[,] _histX = new float[2, HistoryLength], _histZ = new float[2, HistoryLength];
        private readonly int[] _histCount = new int[2];
        private readonly float[] _prevX = new float[2], _prevZ = new float[2];
        private readonly Random _random;
        private float _clock, _cpuDelay;
        private bool _cpuTracking;

        public PingPongRefBoard(int tier, bool vsBot, int seed) : this(tier, vsBot, seed, -1f, seed) { }

        private PingPongRefBoard(int tier, bool vsBot, int seed, float difficulty, int randomSeed)
        {
            if (tier < 0 || tier >= Tiers) throw new ArgumentException("tier");
            Tier = tier; VsBot = vsBot; Seed = seed;
            _random = new Random(randomSeed);
            Difficulty = difficulty >= 0 ? Clamp(difficulty, DifficultyMin[tier], DifficultyMax[tier])
                : DifficultyMin[tier] + (DifficultyMax[tier] - DifficultyMin[tier]) * (float)_random.NextDouble();
            ShotDifficulty = Difficulty;
            for (int p = 0; p < 2; p++) Home(p);
            StartServe();
        }

        public static PingPongRefBoard FromSave(PingPongRefSave save)
        {
            if (save == null || save.version != 2) throw new ArgumentException("save");
            if (save.red < 0 || save.blue < 0 || save.red > ScoreToWin || save.blue > ScoreToWin || (save.server != 0 && save.server != 1))
                throw new ArgumentException("score");
            var board = new PingPongRefBoard(save.tier, save.vsBot, save.seed, save.difficulty, save.seed + 31 * save.red + 17 * save.blue);
            board.Red = save.red; board.Blue = save.blue; board.Server = save.server;
            if (save.over || board.Red >= ScoreToWin || board.Blue >= ScoreToWin)
            {
                board.Phase = Over; board.Winner = board.Red > board.Blue ? 0 : 1;
            }
            else board.StartServe();
            return board;
        }

        public PingPongRefSave Save()
        {
            var s = new PingPongRefSave();
            s.tier = Tier; s.vsBot = VsBot; s.red = Red; s.blue = Blue; s.server = Server; s.seed = Seed; s.difficulty = Difficulty; s.over = Phase == Over;
            return s;
        }

        public bool IsHuman(int player) { return player == 0 || !VsBot; }
        public static int TowardOf(int player) { return player == 0 ? 1 : -1; }   // direction a player's shots travel
        public int Receiver { get { return Hitter < 0 ? -1 : 1 - Hitter; } }
        public float ContactLineZ(int player) { return -TowardOf(player) * (RacketLine - ReachOffset); }
        public int Score(int player) { return player == 0 ? Red : Blue; }

        private static float Clamp(float v, float lo, float hi) { return v < lo ? lo : v > hi ? hi : v; }
        private static float Clamp01(float v) { return Clamp(v, 0, 1); }
        private float Rand() { return (float)_random.NextDouble(); }
        private float RandSigned() { return (float)_random.NextDouble() * 2 - 1; }

        private void Home(int p)
        {
            RacketX[p] = TargetX[p] = 0;
            RacketZ[p] = TargetZ[p] = -TowardOf(p) * RacketLine;
            ResetHistory(p);
        }

        private void ResetHistory(int p)
        {
            _histCount[p] = 0;
            _prevX[p] = RacketX[p]; _prevZ[p] = RacketZ[p];
            Record(p);
        }

        private void Record(int p)
        {
            int n = Math.Min(_histCount[p], HistoryLength - 1);
            for (int i = n; i > 0; i--) { _histX[p, i] = _histX[p, i - 1]; _histZ[p, i] = _histZ[p, i - 1]; }
            _histX[p, 0] = RacketX[p]; _histZ[p, 0] = RacketZ[p];
            if (_histCount[p] < HistoryLength) _histCount[p]++;
        }

        // Average racket velocity over the last 0.2 s (secondiSuCuiFareIlSampling).
        public void SwipeVelocity(int p, out float vx, out float vz)
        {
            int n = _histCount[p] - 1;
            if (n <= 0) { vx = vz = 0; return; }
            float span = n * Dt;
            vx = (_histX[p, 0] - _histX[p, n]) / span;
            vz = (_histZ[p, 0] - _histZ[p, n]) / span;
        }

        // Finger / keyboard target for a human racket, clamped to the screen
        // width and the player's own half.
        public void SetTarget(int player, float x, float z)
        {
            if (player < 0 || player > 1) throw new ArgumentException("player");
            TargetX[player] = Clamp(x, -ScreenHalfWidth, ScreenHalfWidth);
            float depth = Clamp(-TowardOf(player) * z, RacketNearZ, RacketFarZ);
            TargetZ[player] = -TowardOf(player) * depth;
        }

        private void StartServe()
        {
            Phase = Serve; _clock = 0; Hitter = -1; Rally = 0; _cpuTracking = false;
            Ball.Hold(0, ServeHeight, -TowardOf(Server) * ServeZ);
            if (VsBot) { TargetX[1] = 0; TargetZ[1] = RacketLine; }
        }

        public void Advance(int ticks)
        {
            for (int i = 0; i < ticks && Phase != Over; i++) Tick();
        }

        public void Tick()
        {
            if (Phase == Over) return;
            _clock += Dt;
            if (VsBot) Cpu();
            for (int p = 0; p < 2; p++)
            {
                _prevX[p] = RacketX[p]; _prevZ[p] = RacketZ[p];
                if (IsHuman(p))
                {
                    RacketX[p] += (TargetX[p] - RacketX[p]) * RacketLerp;
                    RacketZ[p] += (TargetZ[p] - RacketZ[p]) * RacketLerp;
                }
                else
                {
                    float d = ShotDifficulty, lerp = CpuLerpMin + (CpuLerpMax - CpuLerpMin) * d, max = (4 + 8 * d) * Dt;
                    RacketX[p] += Clamp((TargetX[p] - RacketX[p]) * lerp, -max, max);
                    RacketZ[p] += Clamp((TargetZ[p] - RacketZ[p]) * lerp, -max, max);
                }
                Record(p);
            }
            int ev = Ball.Advance(Dt);
            switch (Phase)
            {
                case Serve:
                    if (Touches(Server)) Hit(Server);
                    break;
                case Flight:
                    if (ev == PingPongRefBall.Landed) { TableBounces++; Phase = Rebound; }
                    else if (ev == PingPongRefBall.LandedOut) Point(Receiver, 2);        // missed the table / own half
                    break;
                case Rebound:
                    if (Touches(Receiver)) { Hit(Receiver); break; }
                    if (ev == PingPongRefBall.SecondBounce) { TableBounces++; Point(Hitter, 3); }
                    else if (ev == PingPongRefBall.Floor) Point(Hitter, 1);              // the receiver did not hit it
                    break;
                case Dead:
                    if (ev == PingPongRefBall.SecondBounce) TableBounces++;
                    if (_clock >= PointPause) NextPoint();
                    break;
            }
        }

        // Ball inside the racket capsule, tested along the racket's movement this tick.
        private bool Touches(int p)
        {
            if (p < 0) return false;
            if (Ball.H < ContactLow || Ball.H > ContactHigh) return false;
            float off = TowardOf(p) * ReachOffset;
            float ax = _prevX[p], az = _prevZ[p] + off, bx = RacketX[p], bz = RacketZ[p] + off;
            float dx = bx - ax, dz = bz - az, len = dx * dx + dz * dz, t = 0;
            if (len > 1e-6f) t = Clamp01(((Ball.X - ax) * dx + (Ball.Z - az) * dz) / len);
            float cx = ax + dx * t - Ball.X, cz = az + dz * t - Ball.Z;
            float r = Reach + BallRadius;
            return cx * cx + cz * cz <= r * r;
        }

        private void Hit(int p)
        {
            int toward = TowardOf(p);
            float dir, power, spin;
            if (IsHuman(p))
            {
                float vx, vz; SwipeVelocity(p, out vx, out vz);
                float forward = vz * toward;
                power = Clamp01((forward - 2) / 28f);
                float angle = (float)(Math.Atan2(vx, Math.Max(forward, 6)) * 180 / Math.PI);
                float swipe = Clamp(angle, -GestureMaxAngle, GestureMaxAngle) / GestureMaxAngle;
                float offset = Clamp((Ball.X - RacketX[p]) / (Reach + BallRadius), -1, 1);
                dir = Clamp(swipe * .6f + offset * .6f, -1.2f, 1.2f);
                spin = Clamp(vx / 30f, -1, 1);
            }
            else
            {
                float d = ShotDifficulty;
                power = Clamp01(.15f + .7f * d * Rand());
                spin = RandSigned() * .6f * d;
                if (Rand() < (1 - d) * .25f) dir = (Rand() < .5f ? -1 : 1) * 1.6f;          // occasional wide error
                else dir = RandSigned() * (.25f + .6f * d);
            }
            float x1 = Ball.X * .35f + dir * DirectionReach;
            if (!IsHuman(p) && Math.Abs(dir) <= 1) x1 = Clamp(x1, -4.6f, 4.6f);
            float z1 = toward * (4 + 3 * power);
            Ball.Launch(x1, z1, ShotTime * (1 - .4f * power), spin, toward);
            LastPower = power; LastDirection = dir; LastSpin = spin;
            Hitter = p; Phase = Flight; Hits++;
            Rally++;
            if (VsBot && p == 0) PlanCpu(power);
            if (VsBot && p == 1) { _cpuTracking = false; TargetX[1] = 0; TargetZ[1] = RacketLine; }
        }

        // Where the ball will cross a player's contact line (false: it will not get there legally).
        public bool PredictCrossing(int player, out float x)
        {
            x = 0;
            if (Phase != Flight && Phase != Rebound) return false;
            if (Hitter != 1 - player) return false;
            var b = Ball.Copy();
            float line = ContactLineZ(player);
            for (int i = 0; i < 900; i++)
            {
                if (b.Bounced && (b.Toward > 0 ? b.Z >= line : b.Z <= line)) { x = b.X; return b.H >= ContactLow; }
                int ev = b.Advance(Dt);
                if (ev == PingPongRefBall.LandedOut || ev == PingPongRefBall.SecondBounce || ev == PingPongRefBall.Floor) return false;
            }
            return false;
        }

        private void PlanCpu(float power)
        {
            float d = Clamp01(Difficulty * (1 + RandSigned() * DifficultyVariation));
            if (Red - Blue >= ExtremeLead) d = ExtremeDifficulty(Tier); // "extreme" difficulty when the player runs away
            ShotDifficulty = d;
            float predicted;
            if (!PredictCrossing(1, out predicted)) predicted = 0;
            CpuAimX = predicted + RandSigned() * ((1 - d) * 5.5f + power * 2.4f + Rally * RallyPressure);
            _cpuDelay = (1 - d) * .45f;
            _cpuTracking = true; _clock = 0;
        }

        // Designed: the lead rule lifts the bot above its tier's interval.
        public static float ExtremeDifficulty(int tier) { return Math.Min(1f, DifficultyMax[tier] + .25f); }

        private void Cpu()
        {
            if (Phase == Serve && Server == 1)
            {
                if (_clock >= CpuServeDelay) { TargetX[1] = Ball.X + .3f; TargetZ[1] = Ball.Z + 1.5f; }
                return;
            }
            if (_cpuTracking && (Phase == Flight || Phase == Rebound) && Hitter == 0)
            {
                if (_clock >= _cpuDelay) TargetX[1] = Clamp(CpuAimX, -ScreenHalfWidth, ScreenHalfWidth);
                TargetZ[1] = RacketLine;
                return;
            }
            TargetZ[1] = RacketLine;
        }

        private void Point(int winner, int kind)
        {
            if (winner == 0) Red++; else Blue++;
            LastPointWinner = winner; LastPointKind = kind; LastPointFault = kind == 2;
            PointsPlayed++; Phase = Dead; _clock = 0; _cpuTracking = false;
        }

        private void NextPoint()
        {
            if (Red >= ScoreToWin || Blue >= ScoreToWin)
            {
                Phase = Over; Winner = Red > Blue ? 0 : 1;
                return;
            }
            Server = 1 - LastPointWinner;     // designed: the player who lost the point serves
            StartServe();
        }

        // ---- Deterministic helpers for tests, keyboard play and automation ----

        // Puts a human racket where it will meet the ball: right behind the
        // held ball when serving, or on the predicted crossing of an incoming
        // ball. Returns false when that player has nothing to hit.
        public bool Assist(int player)
        {
            if (player < 0 || player > 1 || !IsHuman(player)) return false;
            int toward = TowardOf(player);
            if (Phase == Serve && Server == player)
            {
                RacketX[player] = TargetX[player] = Ball.X;
                RacketZ[player] = Ball.Z - toward * (ReachOffset + 1.2f);
                TargetZ[player] = RacketZ[player];
                ResetHistory(player);
                return true;
            }
            float x;
            if (!PredictCrossing(player, out x)) return false;
            RacketX[player] = TargetX[player] = Clamp(x, -ScreenHalfWidth, ScreenHalfWidth);
            RacketZ[player] = TargetZ[player] = -toward * RacketLine;
            ResetHistory(player);
            return true;
        }

        // Advances until the given player hits the ball, a point ends or the
        // limit passes. Returns true when the player hit.
        public bool AdvanceUntilHit(int player, int maxTicks)
        {
            int hits = Hits, points = PointsPlayed;
            for (int i = 0; i < maxTicks && Phase != Over; i++)
            {
                Tick();
                if (Hits != hits && Hitter == player) return true;
                if (PointsPlayed != points) return false;
            }
            return false;
        }

        // Advances through the end of the current point and its pause; stops
        // at the next serve (or the end of the match).
        public void AdvanceToNextPoint(int maxTicks)
        {
            int points = PointsPlayed;
            bool ending = Phase == Dead;
            for (int i = 0; i < maxTicks && Phase != Over; i++)
            {
                if (Phase == Serve && (ending || PointsPlayed != points)) return;
                Tick();
            }
        }
    }
}
