using System;
using System.Collections.Generic;

namespace PocketArcade
{
    // Snakes (136_SNAKES) arena rules. C# 5 only (also compiled by Windows
    // PowerShell in Tests/Test-SnakesRefModels.ps1); no UnityEngine.
    // Evidence: UIReview/apk-ui-analysis-20261130/136_SNAKES.md.
    //  [D] SnakesSimulatorConfig: DefaultGlobalSpeed 14.5, DefaultGlobalBoostFactor
    //      220 %, DefaultGlobalRotationSpeed 6, DefaultInvulnerabilityDuration 4,
    //      DeathLootByDifficulty {0.8, 0.5, 0.3, 0.2, 0.2}, four BotDifficultyWindows
    //      (0-40, 35-80, 45-100, 75-100), twenty BotConfigs (CrashAvoidance,
    //      Aggressiveness, rotation Smoothing / MaxSpeed), FoodPacks 10/20/40/100
    //      (weights 10/2/1/0.3), ScoreSpawnCurve 100 .. 270000, CrashAvoidance 98 /
    //      vs player 90, AggressivenessMid 53, ProgressiveDifficulty 600 s / 40,
    //      FoodPickup PickupDuration 0.2. Bot states Relaxed / Chasing / Attacking /
    //      DeathInvestigation (metadata names).
    //  [I] Scaled-down world: 220 x 220 arena (the original is 750 x 750 with 150
    //      bots, i.e. the same bot density with 13 bots), 1400 food pellets,
    //      segment count / width growth curves, boost cost, bot steering details,
    //      leaving the arena is fatal, bot spawn scores capped per tier.
    [Serializable]
    public sealed class SnakesRefSave
    {
        public int version, tier, best, runs, lastScore, bestRank, kills;
    }

    public sealed class SnakesRefFood
    {
        public float X, Y;
        public int Value, Color;
        public bool Debris, Alive;
        public int Cell = -1;
        public float Born;
    }

    public sealed class SnakesRefPickup
    {
        public float X, Y; public int Color, Snake, Value;
    }

    public sealed class SnakesRefSnake
    {
        public int Id, Skin, Config;
        public bool IsBot, Dead, Boost;
        public string Name;
        public float Angle, TargetAngle, AngularVelocity, Score, Invulnerable, BoostDropClock, RespawnClock;
        public float[] X = new float[SnakesRefWorld.MaxSegments + 1], Y = new float[SnakesRefWorld.MaxSegments + 1];
        public int Count;
        public float Width;
        public int Kills;
        // Bot brain.
        public int State, TargetSnake = -1;
        public float StateTimer, TargetX, TargetY, AvoidTimer, BoostTimer;
        public int AvoidSide;
        public float HeadX { get { return X[0]; } }
        public float HeadY { get { return Y[0]; } }
        public float Spacing { get { return Width * 0.42f; } }
    }

    public sealed class SnakesRefWorld
    {
        public const int Tiers = 4, BotCount = 13, MaxSegments = 120, MinSegments = 8;
        public const float ArenaHalf = 110f, BaseSpeed = 14.5f, BoostFactor = 2.2f, RotationSpeed = 6f;
        public const float StartScore = 100f, MinBoostScore = 120f, Invulnerability = 4f, FixedStep = 1f / 30f;
        public const int FoodTarget = 1400, FoodCap = 2600;
        public const float CellSize = 8f, PickupDuration = 0.2f;
        public const int StateRelaxed = 0, StateChasing = 1, StateAttacking = 2, StateDeathInvestigation = 3;
        public static readonly string[] StateNames = { "Relaxed", "Chasing", "Attacking", "DeathInvestigation" };
        public static readonly float[] DeathLoot = { 0.8f, 0.5f, 0.3f, 0.2f, 0.2f };
        public static readonly float[] WindowMin = { 0, 35, 45, 75 }, WindowMax = { 40, 80, 100, 100 };
        public static readonly int[] SpawnScoreCap = { 1500, 2500, 4000, 6000 };
        // BotConfigs [D]: CrashAvoidance, Aggressiveness, Smoothing, MaxSpeed (deg/s [I]).
        public static readonly float[] BotCrash = { .1904f, 1, 1, 1, 1, 1, 1, 1, .2041f, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1 };
        public static readonly float[] BotAggro = { 1.175f, 1.175f, 0, 1.2904f, .6511f, 1.4558f, .8725f, 0, 1.4558f, .478f, 1.2031f, 0, 1.4402f, .4515f, .6979f, .2147f, 1.5082f, 0, 1.246f, 1.1563f };
        public static readonly float[] BotSmooth = { .7509f, .7509f, .7509f, .708f, .6174f, .5602f, .5316f, .4839f, .4505f, .4505f, .4172f, .4172f, .40f, .38f, .36f, .33f, .30f, .28f, .26f, .25f };
        public static readonly float[] BotTurn = { 30, 30, 30, 36.4f, 44.6f, 46.4f, 53.2f, 61.9f, 70.6f, 70.6f, 81.5f, 81.5f, 88, 103.1f, 113.4f, 215.47f, 276.83f, 360.5f, 427.44f, 476.67f };
        // FoodPacks [D].
        public static readonly int[] PackValue = { 10, 20, 40, 100 };
        public static readonly float[] PackWeight = { 10, 2, 1, 0.3f };
        // ScoreSpawnCurve keys [D] (t, score).
        public static readonly float[] SpawnCurve = { 0, 100, .1939f, 1327.81f, .4206f, 2466.38f, .6556f, 3712.75f, .8342f, 5961.61f, .9055f, 11421.7f, .9505f, 19345.8f, .9724f, 143727, 1, 270000 };
        public const int ColorCount = 10;
        private static readonly string[] BotNames = { "Zig", "Mamba", "Noodle", "Pixel", "Comet", "Biscuit", "Twister", "Pepper", "Slinky", "Mango", "Orbit", "Ripple",
            "Velvet", "Sprout", "Rocket", "Domino", "Marble", "Tango", "Juniper", "Waffle", "Echo", "Fable", "Ginger", "Nova" };

        public readonly int Tier;
        public readonly List<SnakesRefSnake> Snakes = new List<SnakesRefSnake>();
        public readonly List<SnakesRefFood> Food = new List<SnakesRefFood>();
        public readonly List<SnakesRefPickup> Pickups = new List<SnakesRefPickup>();
        public readonly List<float> Deaths = new List<float>(); // x, y, time triples (recent)
        public float Time;
        public bool PlayerDead;
        public string DeathCause = "";
        public int PlayerKills, FoodEaten, EdgeDeaths, BodyDeaths, HeadDeaths;
        public float PeakScore = StartScore;
        public int FoodVersion;   // bumps whenever pellets appear or vanish
        private uint _rng;
        private float _accumulator;
        private int _nameCursor;
        private readonly int _cells;
        private readonly List<SnakesRefFood>[] _foodGrid;
        private readonly List<int>[] _segGrid;    // packed snake * 1024 + segment

        public SnakesRefSnake Player { get { return Snakes[0]; } }

        public SnakesRefWorld(int tier, uint seed)
        {
            Tier = Math.Max(0, Math.Min(Tiers - 1, tier));
            _rng = seed == 0 ? 0x2545F491u : seed;
            _cells = (int)Math.Ceiling(ArenaHalf * 2 / CellSize) + 1;
            _foodGrid = new List<SnakesRefFood>[_cells * _cells];
            _segGrid = new List<int>[_cells * _cells];
            for (int i = 0; i < _foodGrid.Length; i++) { _foodGrid[i] = new List<SnakesRefFood>(); _segGrid[i] = new List<int>(); }
            _nameCursor = NextInt(BotNames.Length);
            var p = NewSnake(0, false, "You", 0, 0, NextFloat() * (float)Math.PI * 2, StartScore);
            p.Skin = 0; p.Invulnerable = Invulnerability;
            Snakes.Add(p);
            for (int i = 0; i < BotCount; i++) Snakes.Add(SpawnBot(i + 1, true));
            for (int i = 0; i < FoodTarget; i++) SpawnFood(false);
            RebuildSegGrid();
        }

        // ---- random ----
        private uint NextU() { _rng ^= _rng << 13; _rng ^= _rng >> 17; _rng ^= _rng << 5; return _rng; }
        public float NextFloat() { return (NextU() >> 8) * (1f / 16777216f); }
        private int NextInt(int n) { return (int)(NextU() % (uint)Math.Max(1, n)); }
        private float Range(float a, float b) { return a + (b - a) * NextFloat(); }

        // ---- growth curves [I] ----
        public static int SegmentsFor(float score) { return Math.Max(MinSegments, Math.Min(MaxSegments, MinSegments + (int)(Math.Sqrt(Math.Max(0, score)) * 0.9))); }
        public static float WidthFor(float score) { return 1.4f + 0.9f * (float)Math.Log10(1 + Math.Max(0, score) / 400f); }
        public static float SpawnScore(float t)
        {
            t = Math.Max(0, Math.Min(1, t));
            for (int i = 2; i < SpawnCurve.Length; i += 2)
                if (t <= SpawnCurve[i])
                {
                    float x0 = SpawnCurve[i - 2], y0 = SpawnCurve[i - 1], x1 = SpawnCurve[i], y1 = SpawnCurve[i + 1];
                    return y0 + (y1 - y0) * (t - x0) / Math.Max(1e-6f, x1 - x0);
                }
            return SpawnCurve[SpawnCurve.Length - 1];
        }
        public static float SpeedOf(SnakesRefSnake s) { return BaseSpeed * (s.Boost ? BoostFactor : 1f); }
        public float TurnRate(SnakesRefSnake s)
        {
            if (!s.IsBot) return RotationSpeed / (1 + 0.18f * (s.Width - 1.4f)); // rad/s, bigger snakes turn slower [I]
            return BotTurn[s.Config] * (float)Math.PI / 180f * 3f; // MaxSpeed read as deg/s, x3 for the smaller arena [I]
        }

        private SnakesRefSnake NewSnake(int id, bool bot, string name, float x, float y, float angle, float score)
        {
            var s = new SnakesRefSnake();
            s.Id = id; s.IsBot = bot; s.Name = name; s.Angle = s.TargetAngle = angle; s.Score = score;
            s.Width = WidthFor(score); s.Count = SegmentsFor(score);
            float sp = s.Spacing, dx = (float)Math.Cos(angle), dy = (float)Math.Sin(angle);
            for (int i = 0; i < s.Count; i++) { s.X[i] = x - dx * sp * i; s.Y[i] = y - dy * sp * i; }
            return s;
        }

        private SnakesRefSnake SpawnBot(int id, bool initial)
        {
            float x = 0, y = 0;
            for (int attempt = 0; attempt < 40; attempt++)
            {
                x = Range(-ArenaHalf + 20, ArenaHalf - 20); y = Range(-ArenaHalf + 20, ArenaHalf - 20);
                if (Snakes.Count == 0) break;
                var p = Snakes[0];
                float pdx = x - p.HeadX, pdy = y - p.HeadY;
                if (pdx * pdx + pdy * pdy < (initial ? 30 * 30 : 38 * 38)) continue;
                bool clear = true;
                if (_segGrid != null) { int seg; if (BodyAt(x, y, 8f, id, true, out seg) >= 0) continue; }
                for (int i = 1; i < Snakes.Count && clear; i++)
                {
                    var o = Snakes[i]; if (o.Dead || o.Id == id) continue;
                    float ox = x - o.HeadX, oy = y - o.HeadY;
                    if (ox * ox + oy * oy < 14 * 14) clear = false;
                }
                if (clear) break;
            }
            float t = NextFloat() * 0.9f;
            float score = Math.Min(SpawnScoreCap[Tier], SpawnScore(t));
            float angle = (float)Math.Atan2(-y, -x) + Range(-1.2f, 1.2f); // roughly towards the middle
            var s = NewSnake(id, true, BotNames[(_nameCursor++) % BotNames.Length], x, y, angle, score);
            s.Skin = 1 + NextInt(ColorCount - 1);
            s.Invulnerable = initial ? 0 : 1.5f;
            float progress = Math.Min(1f, Time / 600f) * 40f; // ProgressiveDifficulty 600 s / 40 [D values, I use]
            float lo = Math.Min(100, WindowMin[Tier] + progress * 0.5f), hi = Math.Min(100, WindowMax[Tier] + progress * 0.5f);
            float pct = Range(lo, hi);
            s.Config = Math.Max(0, Math.Min(BotTurn.Length - 1, (int)(pct / 100f * BotTurn.Length)));
            s.State = StateRelaxed; s.StateTimer = Range(0.1f, 0.5f);
            s.TargetX = x + (float)Math.Cos(angle) * 20; s.TargetY = y + (float)Math.Sin(angle) * 20;
            return s;
        }

        // ---- food ----
        private int CellOf(float x, float y)
        {
            int cx = (int)((x + ArenaHalf) / CellSize), cy = (int)((y + ArenaHalf) / CellSize);
            cx = Math.Max(0, Math.Min(_cells - 1, cx)); cy = Math.Max(0, Math.Min(_cells - 1, cy));
            return cy * _cells + cx;
        }

        public int FoodCount { get { int n = 0; for (int i = 0; i < Food.Count; i++) if (Food[i].Alive) n++; return n; } }

        private int PackValueRoll()
        {
            float total = 0; for (int i = 0; i < PackWeight.Length; i++) total += PackWeight[i];
            float r = NextFloat() * total;
            for (int i = 0; i < PackWeight.Length; i++) { if (r < PackWeight[i]) return PackValue[i]; r -= PackWeight[i]; }
            return PackValue[0];
        }

        private SnakesRefFood AddFood(float x, float y, int value, int color, bool debris)
        {
            x = Math.Max(-ArenaHalf + 1, Math.Min(ArenaHalf - 1, x)); y = Math.Max(-ArenaHalf + 1, Math.Min(ArenaHalf - 1, y));
            var f = new SnakesRefFood(); f.X = x; f.Y = y; f.Value = Math.Max(1, value); f.Color = color; f.Debris = debris; f.Alive = true; f.Born = Time;
            f.Cell = CellOf(x, y); _foodGrid[f.Cell].Add(f); Food.Add(f);
            FoodVersion++;
            return f;
        }

        private void SpawnFood(bool nearPlayerOk)
        {
            float x = Range(-ArenaHalf + 2, ArenaHalf - 2), y = Range(-ArenaHalf + 2, ArenaHalf - 2);
            AddFood(x, y, PackValueRoll(), NextInt(ColorCount), false);
        }

        private void RemoveFood(SnakesRefFood f)
        {
            if (!f.Alive) return;
            f.Alive = false; _foodGrid[f.Cell].Remove(f); FoodVersion++;
        }

        public void FoodNear(float x, float y, float radius, List<SnakesRefFood> result)
        {
            result.Clear();
            int c0 = (int)((x - radius + ArenaHalf) / CellSize), c1 = (int)((x + radius + ArenaHalf) / CellSize);
            int r0 = (int)((y - radius + ArenaHalf) / CellSize), r1 = (int)((y + radius + ArenaHalf) / CellSize);
            c0 = Math.Max(0, c0); r0 = Math.Max(0, r0); c1 = Math.Min(_cells - 1, c1); r1 = Math.Min(_cells - 1, r1);
            for (int r = r0; r <= r1; r++)
                for (int c = c0; c <= c1; c++)
                {
                    var list = _foodGrid[r * _cells + c];
                    for (int i = 0; i < list.Count; i++)
                    {
                        var f = list[i]; float dx = f.X - x, dy = f.Y - y;
                        if (dx * dx + dy * dy <= radius * radius) result.Add(f);
                    }
                }
        }

        // ---- segments grid ----
        private void RebuildSegGrid()
        {
            for (int i = 0; i < _segGrid.Length; i++) _segGrid[i].Clear();
            for (int s = 0; s < Snakes.Count; s++)
            {
                var sn = Snakes[s]; if (sn.Dead) continue;
                for (int i = 0; i < sn.Count; i++) _segGrid[CellOf(sn.X[i], sn.Y[i])].Add(s * 1024 + i);
            }
        }

        // Nearest body hit at (x, y) within radius: returns snake index or -1.
        private int BodyAt(float x, float y, float radius, int ignore, bool includeHeads, out int segment)
        {
            segment = -1;
            int c0 = (int)((x - radius - 3 + ArenaHalf) / CellSize), c1 = (int)((x + radius + 3 + ArenaHalf) / CellSize);
            int r0 = (int)((y - radius - 3 + ArenaHalf) / CellSize), r1 = (int)((y + radius + 3 + ArenaHalf) / CellSize);
            c0 = Math.Max(0, c0); r0 = Math.Max(0, r0); c1 = Math.Min(_cells - 1, c1); r1 = Math.Min(_cells - 1, r1);
            for (int r = r0; r <= r1; r++)
                for (int c = c0; c <= c1; c++)
                {
                    var list = _segGrid[r * _cells + c];
                    for (int i = 0; i < list.Count; i++)
                    {
                        int s = list[i] / 1024, k = list[i] % 1024;
                        if (s == ignore || (!includeHeads && k == 0)) continue;
                        var o = Snakes[s]; if (o.Dead || k >= o.Count) continue;
                        float rr = (radius + o.Width * 0.5f) * (k == 0 ? 0.7f : 1f); // heads only collide when they really meet
                        float dx = o.X[k] - x, dy = o.Y[k] - y;
                        if (dx * dx + dy * dy < rr * rr) { segment = k; return s; }
                    }
                }
            return -1;
        }

        public bool OutOfArena(float x, float y, float margin) { return Math.Abs(x) > ArenaHalf - margin || Math.Abs(y) > ArenaHalf - margin; }

        // ---- input ----
        public void Steer(float angle) { if (!PlayerDead) Player.TargetAngle = angle; }
        public void SetBoost(bool on) { if (!PlayerDead) Player.Boost = on && Player.Score > MinBoostScore; }

        // Rewarded "Save Me" in the original keeps the current run and score,
        // respawning the player with the normal protection window. The offline
        // reconstruction grants it directly without an advertisement.
        public void RevivePlayer()
        {
            if (!PlayerDead) return;
            var dead = Player;
            float score = Math.Max(StartScore, dead.Score);
            float angle = NextFloat() * (float)Math.PI * 2;
            var revived = NewSnake(0, false, "You", 0, 0, angle, score);
            revived.Skin = 0; revived.Invulnerable = Invulnerability;
            Snakes[0] = revived;
            PlayerDead = false; DeathCause = "";
            RebuildSegGrid();
        }

        // ---- simulation ----
        public void Advance(float dt)
        {
            _accumulator += Math.Min(dt, 0.2f);
            int guard = 0;
            while (_accumulator >= FixedStep && guard++ < 6) { _accumulator -= FixedStep; Step(); }
        }

        public float Interpolation { get { return _accumulator / FixedStep; } }

        public void Step()
        {
            float dt = FixedStep;
            Time += dt;
            Pickups.Clear();
            for (int i = Deaths.Count - 3; i >= 0; i -= 3) if (Time - Deaths[i + 2] > 6f) Deaths.RemoveRange(i, 3);

            for (int s = 0; s < Snakes.Count; s++)
            {
                var sn = Snakes[s];
                if (sn.Dead)
                {
                    if (sn.IsBot) { sn.RespawnClock -= dt; if (sn.RespawnClock <= 0) Snakes[s] = SpawnBot(sn.Id, false); }
                    continue;
                }
                if (sn.IsBot) Think(s, sn, dt);
                Move(sn, dt);
            }
            RebuildSegGrid();
            for (int s = 0; s < Snakes.Count; s++)
            {
                var sn = Snakes[s]; if (sn.Dead) continue;
                Eat(s, sn);
                Collide(s, sn);
            }
            // Keep the arena stocked.
            int alive = 0, debris = 0;
            for (int i = Food.Count - 1; i >= 0; i--)
            {
                if (!Food[i].Alive) { Food.RemoveAt(i); continue; }
                if (Food[i].Debris) debris++; else alive++;
            }
            for (int i = 0; i < 30 && alive < FoodTarget; i++, alive++) SpawnFood(true);
            if (Food.Count > FoodCap)
                for (int i = 0; i < Food.Count && Food.Count - i > FoodCap; i++) if (Food[i].Debris) RemoveFood(Food[i]);
            if (!PlayerDead) PeakScore = Math.Max(PeakScore, Player.Score);
        }

        private static float Wrap(float a) { while (a > Math.PI) a -= (float)(Math.PI * 2); while (a < -Math.PI) a += (float)(Math.PI * 2); return a; }

        private void Move(SnakesRefSnake s, float dt)
        {
            if (s.Invulnerable > 0) s.Invulnerable = Math.Max(0, s.Invulnerable - dt);
            // Turn towards the target heading.
            float diff = Wrap(s.TargetAngle - s.Angle), rate = TurnRate(s);
            if (s.IsBot)
            {
                float smooth = Math.Max(0.05f, BotSmooth[s.Config] * 0.35f);
                float want = Math.Max(-rate, Math.Min(rate, diff / smooth));
                s.AngularVelocity += (want - s.AngularVelocity) * Math.Min(1f, dt / (smooth * 0.5f));
                s.Angle = Wrap(s.Angle + s.AngularVelocity * dt);
            }
            else
            {
                float stepA = Math.Max(-rate * dt, Math.Min(rate * dt, diff));
                s.Angle = Wrap(s.Angle + stepA);
            }
            // Boost costs mass and drops it behind [I rates].
            if (s.Boost && s.Score <= MinBoostScore) s.Boost = false;
            if (s.Boost)
            {
                float cost = (12f + s.Score * 0.02f) * dt;
                s.Score = Math.Max(StartScore, s.Score - cost);
                s.BoostDropClock += dt;
                if (s.BoostDropClock >= 0.15f)
                {
                    s.BoostDropClock = 0;
                    int tail = Math.Max(0, s.Count - 1);
                    int value = Math.Max(1, (int)Math.Round((12f + s.Score * 0.02f) * 0.15f * 0.7f));
                    AddFood(s.X[tail] + Range(-.4f, .4f), s.Y[tail] + Range(-.4f, .4f), value, s.Skin, true);
                }
            }
            float speed = SpeedOf(s);
            s.X[0] += (float)Math.Cos(s.Angle) * speed * dt;
            s.Y[0] += (float)Math.Sin(s.Angle) * speed * dt;
            if (s.Invulnerable > 0 && OutOfArena(s.HeadX, s.HeadY, s.Width * 0.5f)) ClampInside(s);
            // Size follows the score.
            s.Width += (WidthFor(s.Score) - s.Width) * Math.Min(1f, dt * 2f);
            int want2 = SegmentsFor(s.Score);
            while (s.Count < want2) { s.X[s.Count] = s.X[s.Count - 1]; s.Y[s.Count] = s.Y[s.Count - 1]; s.Count++; }
            if (s.Count > want2) s.Count = Math.Max(want2, s.Count - 1);
            // Follow the leader (segment relaxation).
            float sp = s.Spacing;
            for (int i = 1; i < s.Count; i++)
            {
                float dx = s.X[i - 1] - s.X[i], dy = s.Y[i - 1] - s.Y[i];
                float d = (float)Math.Sqrt(dx * dx + dy * dy);
                if (d > sp && d > 1e-5f) { float k = (d - sp) / d; s.X[i] += dx * k; s.Y[i] += dy * k; }
            }
        }

        private readonly List<SnakesRefFood> _near = new List<SnakesRefFood>();

        private void Eat(int index, SnakesRefSnake s)
        {
            float r = s.Width * 0.5f + 1.2f;
            FoodNear(s.HeadX, s.HeadY, r, _near);
            for (int i = 0; i < _near.Count; i++)
            {
                var f = _near[i];
                if (!f.Alive) continue;
                if (f.Debris && Time - f.Born < 0.35f && f.Color == s.Skin && s.Boost) continue; // own boost trail
                RemoveFood(f);
                s.Score += f.Value;
                if (index == 0) FoodEaten++;
                if (Pickups.Count < 64) { var p = new SnakesRefPickup(); p.X = f.X; p.Y = f.Y; p.Color = f.Color; p.Snake = index; p.Value = f.Value; Pickups.Add(p); }
            }
        }

        private void Collide(int index, SnakesRefSnake s)
        {
            if (s.Invulnerable > 0) return;
            if (OutOfArena(s.HeadX, s.HeadY, s.Width * 0.5f)) { Kill(index, -1, "edge"); return; }
            int seg;
            int other = BodyAt(s.HeadX, s.HeadY, s.Width * 0.5f * 0.8f, index, true, out seg);
            if (other < 0) return;
            var o = Snakes[other];
            if (o.Invulnerable > 0) return;
            if (seg == 0 && o.Score > s.Score) { Kill(index, other, "head"); return; }
            if (seg == 0) { Kill(other, index, "head"); return; }
            Kill(index, other, "body");
        }

        private void ClampInside(SnakesRefSnake s)
        {
            float m = ArenaHalf - s.Width * 0.5f - 0.1f;
            s.X[0] = Math.Max(-m, Math.Min(m, s.X[0])); s.Y[0] = Math.Max(-m, Math.Min(m, s.Y[0]));
            s.TargetAngle = (float)Math.Atan2(-s.Y[0], -s.X[0]);
        }

        public void Kill(int index, int killer, string cause)
        {
            var s = Snakes[index];
            if (s.Dead) return;
            s.Dead = true; s.Boost = false;
            if (cause == "edge") EdgeDeaths++; else if (cause == "body") BodyDeaths++; else if (cause == "head") HeadDeaths++;
            if (killer >= 0) { Snakes[killer].Kills++; if (killer == 0) PlayerKills++; }
            // Loot along the body [D DeathLootByDifficulty].
            float loot = s.Score * DeathLoot[Tier];
            int pellets = Math.Max(1, s.Count);
            int value = Math.Max(1, (int)Math.Round(loot / pellets));
            for (int i = 0; i < s.Count; i++)
                AddFood(s.X[i] + Range(-0.6f, 0.6f) * s.Width, s.Y[i] + Range(-0.6f, 0.6f) * s.Width, value, s.Skin, true);
            Deaths.Add(s.HeadX); Deaths.Add(s.HeadY); Deaths.Add(Time);
            if (index == 0) { PlayerDead = true; DeathCause = cause; }
            else s.RespawnClock = Range(1.2f, 2.5f);
        }

        // ---- bot brain ----
        private static readonly float[] SideAngles = { 0.45f, 0.95f, 1.6f };

        private bool Blocked(SnakesRefSnake s, int index, float angle, float length, out bool byPlayer)
        {
            byPlayer = false;
            float cx = (float)Math.Cos(angle), cy = (float)Math.Sin(angle);
            int samples = Math.Max(3, Math.Min(14, (int)Math.Ceiling(length / Math.Max(1.6f, s.Width * 1.1f))));
            for (int k = 1; k <= samples; k++)
            {
                float d = length * k / samples;
                float x = s.HeadX + cx * d, y = s.HeadY + cy * d;
                if (OutOfArena(x, y, s.Width)) return true;
                int seg; int o = BodyAt(x, y, s.Width * 0.6f, index, true, out seg);
                if (o >= 0) { byPlayer = o == 0; return true; }
            }
            return false;
        }

        private void Think(int index, SnakesRefSnake s, float dt)
        {
            s.StateTimer -= dt; s.AvoidTimer -= dt;
            if (s.BoostTimer > 0) { s.BoostTimer -= dt; s.Boost = s.Score > MinBoostScore * 1.6f; } else s.Boost = false;
            // Crash avoidance (probes ahead).
            float radius = SpeedOf(s) / Math.Max(0.2f, TurnRate(s));
            float probe = Math.Max(5 + s.Width * 2.5f + SpeedOf(s) * 0.3f, 1.4f * radius + s.Width);
            bool byPlayer;
            if (Blocked(s, index, s.Angle, probe, out byPlayer))
            {
                float skill = BotCrash[s.Config] * (byPlayer ? 90f : 98f) / 100f; // CrashAvoidance vs player 90, others 98 [D]
                if (NextFloat() < skill)
                {
                    // Keep turning the same way while avoiding; otherwise pick the
                    // side with more free probes.
                    int side = s.AvoidTimer > 0 ? s.AvoidSide : 0;
                    if (side == 0)
                    {
                        int left = 0, right = 0; bool bp;
                        for (int i = 0; i < SideAngles.Length; i++)
                        {
                            if (!Blocked(s, index, s.Angle + SideAngles[i], probe, out bp)) left++;
                            if (!Blocked(s, index, s.Angle - SideAngles[i], probe, out bp)) right++;
                        }
                        side = left > right ? 1 : right > left ? -1 : (NextInt(2) == 0 ? 1 : -1);
                    }
                    float best = s.Angle + side * 2.6f;
                    for (int i = 0; i < SideAngles.Length; i++)
                    {
                        bool bp; float a = s.Angle + side * SideAngles[i];
                        if (!Blocked(s, index, a, probe, out bp)) { best = a; break; }
                    }
                    s.AvoidSide = side;
                    s.TargetAngle = Wrap(best); s.AvoidTimer = 0.35f; s.Boost = false; s.BoostTimer = 0;
                    if (s.State == StateAttacking) s.State = StateRelaxed;
                    return;
                }
            }
            if (s.AvoidTimer > 0) return;
            if (s.StateTimer <= 0)
            {
                s.StateTimer = Range(0.25f, 0.6f);
                Decide(index, s);
            }
            if (s.State == StateChasing || s.State == StateAttacking)
            {
                var t = s.TargetSnake >= 0 && s.TargetSnake < Snakes.Count ? Snakes[s.TargetSnake] : null;
                if (t == null || t.Dead) { s.State = StateRelaxed; s.TargetSnake = -1; }
                else
                {
                    float lead = s.State == StateAttacking ? 4 + t.Width * 2 : 8;
                    s.TargetX = t.HeadX + (float)Math.Cos(t.Angle) * lead;
                    s.TargetY = t.HeadY + (float)Math.Sin(t.Angle) * lead;
                }
            }
            s.TargetAngle = (float)Math.Atan2(s.TargetY - s.HeadY, s.TargetX - s.HeadX);
        }

        private void Decide(int index, SnakesRefSnake s)
        {
            float aggro = BotAggro[s.Config] * 53f / 100f; // AggressivenessMid 53 [D]
            if (s.State == StateAttacking)
            {
                if (s.BoostTimer <= 0) s.State = StateRelaxed;
                return;
            }
            if (s.State == StateChasing && s.TargetSnake >= 0)
            {
                var t = Snakes[s.TargetSnake];
                float dx = t.HeadX - s.HeadX, dy = t.HeadY - s.HeadY, d2 = dx * dx + dy * dy;
                if (t.Dead || d2 > 30 * 30) { s.State = StateRelaxed; s.TargetSnake = -1; }
                else if (d2 < 10 * 10 && NextFloat() < aggro)
                {
                    s.State = StateAttacking; s.BoostTimer = Range(0.6f, 1.3f);
                }
                return;
            }
            // Loot from a recent death nearby.
            for (int i = 0; i + 2 < Deaths.Count; i += 3)
            {
                float dx = Deaths[i] - s.HeadX, dy = Deaths[i + 1] - s.HeadY;
                if (dx * dx + dy * dy < 32 * 32 && NextFloat() < 0.3f)
                {
                    s.State = StateDeathInvestigation; s.TargetX = Deaths[i]; s.TargetY = Deaths[i + 1];
                    return;
                }
            }
            if (s.State == StateDeathInvestigation)
            {
                float dx = s.TargetX - s.HeadX, dy = s.TargetY - s.HeadY;
                if (dx * dx + dy * dy > 4) return;
                s.State = StateRelaxed;
            }
            // Look for a target to chase.
            if (aggro > 0 && NextFloat() < aggro * 0.35f)
            {
                int pick = -1; float bestD = 22 * 22;
                for (int i = 0; i < Snakes.Count; i++)
                {
                    if (i == index) continue;
                    var o = Snakes[i]; if (o.Dead || o.Invulnerable > 0) continue;
                    float dx = o.HeadX - s.HeadX, dy = o.HeadY - s.HeadY, d2 = dx * dx + dy * dy;
                    if (d2 < bestD) { bestD = d2; pick = i; }
                }
                if (pick >= 0) { s.State = StateChasing; s.TargetSnake = pick; return; }
            }
            // Relaxed: the richest food in reach, else wander.
            FoodNear(s.HeadX, s.HeadY, 20, _near);
            SnakesRefFood food = null; float bestScore = 0;
            for (int i = 0; i < _near.Count; i++)
            {
                var f = _near[i];
                float dx = f.X - s.HeadX, dy = f.Y - s.HeadY;
                float ahead = dx * (float)Math.Cos(s.Angle) + dy * (float)Math.Sin(s.Angle);
                float score = f.Value / (2 + (float)Math.Sqrt(dx * dx + dy * dy)) * (ahead > 0 ? 1.5f : 0.6f);
                if (score > bestScore) { bestScore = score; food = f; }
            }
            if (food != null) { s.TargetX = food.X; s.TargetY = food.Y; }
            else
            {
                float a = s.Angle + Range(-1.2f, 1.2f);
                s.TargetX = Math.Max(-ArenaHalf + 15, Math.Min(ArenaHalf - 15, s.HeadX + (float)Math.Cos(a) * 25));
                s.TargetY = Math.Max(-ArenaHalf + 15, Math.Min(ArenaHalf - 15, s.HeadY + (float)Math.Sin(a) * 25));
            }
        }

        // ---- leaderboard ----
        public List<SnakesRefSnake> Ranking()
        {
            var list = new List<SnakesRefSnake>();
            for (int i = 0; i < Snakes.Count; i++) if (!Snakes[i].Dead || i == 0) list.Add(Snakes[i]);
            list.Sort((a, b) => b.Score != a.Score ? b.Score.CompareTo(a.Score) : a.Id.CompareTo(b.Id));
            return list;
        }

        public int PlayerRank()
        {
            var list = Ranking();
            for (int i = 0; i < list.Count; i++) if (list[i].Id == 0) return i + 1;
            return list.Count;
        }

        // ---- records ----
        public static SnakesRefSave NewSave(int tier)
        {
            var s = new SnakesRefSave(); s.version = 1; s.tier = Math.Max(0, Math.Min(Tiers - 1, tier)); return s;
        }

        public static SnakesRefSave Validate(SnakesRefSave s, int tier)
        {
            if (s == null || s.version != 1 || s.tier != tier || s.best < 0 || s.runs < 0 || s.lastScore < 0 || s.kills < 0) return NewSave(tier);
            return s;
        }

        public static bool Record(SnakesRefSave s, int score, int rank, int kills)
        {
            s.runs++; s.lastScore = Math.Max(0, score); s.kills += Math.Max(0, kills);
            if (rank > 0 && (s.bestRank == 0 || rank < s.bestRank)) s.bestRank = rank;
            if (score > s.best) { s.best = score; return true; }
            return false;
        }
    }
}
