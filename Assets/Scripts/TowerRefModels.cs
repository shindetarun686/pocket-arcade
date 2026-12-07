using System;
using System.Collections.Generic;

namespace PocketArcade
{
    // Tower (139_TOWER) rules, independently implemented from the original APK
    // evidence (UIReview/apk-ui-analysis-20261125/139_TOWER.md). A slab slides
    // back and forth above the tower along one horizontal axis (X and Z
    // alternate); a tap stops it, the overhanging part is cut off and falls,
    // the overlapping part becomes the new top. A close placement counts as
    // perfect (snapped, no cut); a perfect streak scores bonus points and,
    // from a streak length on, grows the slab back towards its full size. A
    // complete miss ends the game; one revive restores a full-size top.
    // Serialized values used: DefaultScale 6.4, maxDistance 8, baseSpeed 8.1,
    // incrementSpeed 0.8, four colour palettes. Perfect window, growth step,
    // streak length, speed curve and tier factors are our own design (the
    // original keeps them in A/B settings whose defaults are not in the data).
    // Written for C# 5 (model test compiler). Units are world units; slab
    // index 0 is the still base slab, slab k sits at height k.
    [Serializable]
    public sealed class TowerRefSave
    {
        public int version = 2;
        public int tier;
        public int score;
        public int perfect;
        public int bestPerfect;
        public int palette;
        public bool moveOnX;
        public float position;
        public int direction;
        public bool over;
        public bool revived;
        public float[] x;
        public float[] z;
        public float[] w;
        public float[] d;
    }

    public sealed class TowerRefSlab
    {
        public float X, Z, W, D;
        public TowerRefSlab(float x, float z, float w, float d) { X = x; Z = z; W = w; D = d; }
        public TowerRefSlab Copy() { return new TowerRefSlab(X, Z, W, D); }
    }

    public sealed class TowerRefResult
    {
        public const int Perfect = 1, Slice = 2, Miss = 3;
        public int Kind;
        public bool OnX;          // axis the slab moved on
        public float Offset;      // signed distance from the top's centre along the axis
        public int Points;        // score added
        public int Streak;        // perfect streak after this placement
        public bool Grew;         // the new top is larger than the previous top
        public TowerRefSlab Placed;   // new top slab (null on a miss)
        public TowerRefSlab Lost;     // falling piece (null on a perfect)
    }

    public sealed class TowerRefBoard
    {
        public const int Tiers = 3;                  // setup screen shows Easy / Medium / Hard
        public const float DefaultSize = 6.4f;       // ControllerTower.DefaultScale [D]
        public const float SlabHeight = 1f;          // StackStill scale y 1.0 [D]
        public const float MaxDistance = 8f;         // StackMovement.maxDistance [D]
        public const float BaseSpeed = 8.1f;         // ControllerTower.baseSpeed [D]
        public const float IncrementSpeed = .8f;     // ControllerTower.incrementSpeed [D]
        public const int StacksPerSpeedLevel = 10;   // designed (clicksPerTransition is 10 [D])
        public const int MaxSpeedLevel = 8;          // designed
        public const int GrowAfter = 3;              // designed: streak length from which perfects grow the slab
        public const float GrowStep = .5f;           // designed: size added per growing perfect
        public const float MinOverlap = .02f;        // designed: thinner overlaps count as a miss
        public const int Palettes = 4;               // ControllerTower.usableColors [D]
        private static readonly float[] SpeedFactor = { .85f, 1f, 1.15f };      // designed per tier
        private static readonly float[] PerfectWindows = { .3f, .2f, .13f };    // designed per tier

        public readonly int Tier;
        public readonly List<TowerRefSlab> Stacks = new List<TowerRefSlab>();
        public int Score, PerfectStreak, BestStreak, Palette, Direction;
        public bool MoveOnX, IsOver, Revived;
        public float Position;

        public TowerRefBoard(int tier, int palette)
        {
            if (tier < 0 || tier >= Tiers) throw new ArgumentException("tier");
            Tier = tier;
            Palette = ((palette % Palettes) + Palettes) % Palettes;
            Stacks.Add(new TowerRefSlab(0, 0, DefaultSize, DefaultSize));
            MoveOnX = true;
            ResetSlider();
        }

        public int Height { get { return Stacks.Count - 1; } }
        public TowerRefSlab Top { get { return Stacks[Stacks.Count - 1]; } }
        public bool CanRevive { get { return IsOver && !Revived; } }
        public float PerfectWindow { get { return PerfectWindows[Tier]; } }
        public int SpeedLevel { get { return Math.Min(MaxSpeedLevel, Height / StacksPerSpeedLevel); } }
        public float Speed { get { return (BaseSpeed + IncrementSpeed * SpeedLevel) * SpeedFactor[Tier]; } }

        // The sliding slab: the top's footprint shifted by Position on the active axis.
        public TowerRefSlab Moving
        {
            get
            {
                var t = Top;
                return MoveOnX ? new TowerRefSlab(t.X + Position, t.Z, t.W, t.D) : new TowerRefSlab(t.X, t.Z + Position, t.W, t.D);
            }
        }

        // X slabs come in from -8, Z slabs from +8 (both from the far side of the view).
        private void ResetSlider()
        {
            Position = MoveOnX ? -MaxDistance : MaxDistance;
            Direction = MoveOnX ? 1 : -1;
        }

        // Moves the slab back and forth between -MaxDistance and +MaxDistance.
        public void Advance(float seconds)
        {
            if (IsOver || seconds <= 0) return;
            float p = Position + Direction * Speed * seconds;
            int guard = 0;
            while ((p > MaxDistance || p < -MaxDistance) && guard++ < 16)
            {
                if (p > MaxDistance) { p = 2 * MaxDistance - p; Direction = -1; }
                else { p = -2 * MaxDistance - p; Direction = 1; }
            }
            Position = Math.Max(-MaxDistance, Math.Min(MaxDistance, p));
        }

        // Deterministic placement for tests and replays.
        public void SetPosition(float position)
        {
            Position = Math.Max(-MaxDistance, Math.Min(MaxDistance, position));
        }

        public TowerRefResult Place()
        {
            if (IsOver) return null;
            var top = Top;
            var moving = Moving;
            float size = MoveOnX ? top.W : top.D;
            float offset = Position;
            var r = new TowerRefResult { OnX = MoveOnX, Offset = offset };
            float abs = Math.Abs(offset);
            if (abs <= PerfectWindow)
            {
                PerfectStreak++;
                BestStreak = Math.Max(BestStreak, PerfectStreak);
                var placed = top.Copy();
                if (PerfectStreak >= GrowAfter)
                {
                    float grown = Math.Min(DefaultSize, size + GrowStep);
                    if (grown > size + 1e-4f)
                    {
                        if (MoveOnX) placed.W = grown; else placed.D = grown;
                        r.Grew = true;
                    }
                }
                r.Kind = TowerRefResult.Perfect;
                r.Placed = placed;
                r.Points = PerfectStreak >= 2 ? 2 : 1;
            }
            else if (size - abs < MinOverlap)
            {
                IsOver = true;
                PerfectStreak = 0;
                r.Kind = TowerRefResult.Miss;
                r.Lost = moving;
                r.Points = 0;
                r.Streak = 0;
                return r;
            }
            else
            {
                PerfectStreak = 0;
                float keep = size - abs, sign = offset > 0 ? 1 : -1;
                float keepCentre = offset / 2;                       // along the axis, relative to the top's centre
                float lostCentre = sign * (size / 2 + abs / 2);
                var placed = top.Copy();
                var lost = moving.Copy();
                if (MoveOnX)
                {
                    placed.X = top.X + keepCentre; placed.W = keep;
                    lost.X = top.X + lostCentre; lost.W = abs;
                }
                else
                {
                    placed.Z = top.Z + keepCentre; placed.D = keep;
                    lost.Z = top.Z + lostCentre; lost.D = abs;
                }
                r.Kind = TowerRefResult.Slice;
                r.Placed = placed;
                r.Lost = lost;
                r.Points = 1;
            }
            Stacks.Add(r.Placed);
            Score += r.Points;
            r.Streak = PerfectStreak;
            MoveOnX = !MoveOnX;
            ResetSlider();
            return r;
        }

        // Offline "Save me": once per game, the top is restored to full size
        // (A/B name ReviveSizeReset [M]) and the same axis slides again.
        public bool Revive()
        {
            if (!CanRevive) return false;
            Revived = true;
            IsOver = false;
            PerfectStreak = 0;
            var top = Top;
            top.W = DefaultSize; top.D = DefaultSize;
            ResetSlider();
            return true;
        }

        // Colour key of slab i: 0..4 cycles StackStart -> StackEnd -> AltStart -> AltEnd -> StackStart, 10 slabs per step (designed).
        public static float ColorPhase(int index)
        {
            if (index < 0) index = 0;
            return (index % 40) / 10f;
        }

        // Sky gradient pair for a height: 0 = Sky, 1 = SkyAlt, switching every 10 slabs (clicksPerTransition 10 [D]).
        public static int SkyIndex(int height)
        {
            return (Math.Max(0, height) / 10) % 2;
        }

        public TowerRefSave Save()
        {
            int n = Stacks.Count;
            var s = new TowerRefSave
            {
                tier = Tier, score = Score, perfect = PerfectStreak, bestPerfect = BestStreak, palette = Palette,
                moveOnX = MoveOnX, position = Position, direction = Direction, over = IsOver, revived = Revived,
                x = new float[n], z = new float[n], w = new float[n], d = new float[n]
            };
            for (int i = 0; i < n; i++) { s.x[i] = Stacks[i].X; s.z[i] = Stacks[i].Z; s.w[i] = Stacks[i].W; s.d[i] = Stacks[i].D; }
            return s;
        }

        public static TowerRefBoard FromSave(TowerRefSave s)
        {
            if (s == null || s.version != 2) throw new ArgumentException("save");
            if (s.x == null || s.z == null || s.w == null || s.d == null) throw new ArgumentException("save");
            int n = s.x.Length;
            if (n < 1 || s.z.Length != n || s.w.Length != n || s.d.Length != n) throw new ArgumentException("save");
            if (s.palette < 0 || s.palette >= Palettes || s.score < 0 || s.perfect < 0) throw new ArgumentException("save");
            if (s.direction != 1 && s.direction != -1) throw new ArgumentException("save");
            if (float.IsNaN(s.position) || s.position < -MaxDistance - 1e-3f || s.position > MaxDistance + 1e-3f) throw new ArgumentException("save");
            var b = new TowerRefBoard(s.tier, s.palette);
            b.Stacks.Clear();
            for (int i = 0; i < n; i++)
            {
                if (float.IsNaN(s.w[i]) || float.IsNaN(s.d[i]) || float.IsNaN(s.x[i]) || float.IsNaN(s.z[i])) throw new ArgumentException("save");
                if (s.w[i] <= 0 || s.d[i] <= 0 || s.w[i] > DefaultSize + 1e-3f || s.d[i] > DefaultSize + 1e-3f) throw new ArgumentException("save");
                b.Stacks.Add(new TowerRefSlab(s.x[i], s.z[i], s.w[i], s.d[i]));
            }
            b.Score = s.score; b.PerfectStreak = s.perfect; b.BestStreak = Math.Max(s.bestPerfect, s.perfect);
            b.MoveOnX = s.moveOnX; b.Position = s.position; b.Direction = s.direction;
            b.IsOver = s.over; b.Revived = s.revived;
            return b;
        }
    }
}
