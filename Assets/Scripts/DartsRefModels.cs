using System;
using System.Collections.Generic;

namespace PocketArcade
{
    // Darts (105_DARTS) rules and board geometry for the original-matching
    // reference screen. Evidence: UIReview/apk-ui-analysis-20261126/105_DARTS.md.
    // [D] APK 105_DARTS prefab: ControllerDarts._targetScore 301,
    //   _dartsPerPlayer 1, _maxDartsOnBoard 1, _slidersSpeed 2.0,
    //   difficulty intervals Easy 0.7-0.9 / Medium 0.3-0.7 / Hard 0.0-0.5,
    //   difficultyRandomVariationPercentage 0.2; DartsBot _delay 1.0,
    //   _variance 0.4, _step 0.05. Board (DartsTarget): twenty DartsTargetSlice
    //   objects (20, 1, 18, 4, 13, 6, 10, 15, 2, 17, 3, 19, 7, 16, 8, 11, 14, 9,
    //   12, 5 clockwise from the top), each with four colliders: inner single
    //   (x1), treble (x3), outer single (x1), double (x2); Bull x25 and
    //   BullsEye x50; the black number ring collider scores 0. Ring radii come
    //   from the DartSlice1-4 sprite rectangles (1586 px = board edge) and the
    //   bull / bull-frame / number-ring circle scales.
    // [D] tutorial: score starts at 301, each dart subtracts its points, first
    //   to zero wins; the final dart must reach exactly zero, otherwise that
    //   throw is not counted.
    // [I] how the interval value drives the bot (Gaussian slider error of
    //   variance * value, +-20 % per throw, stops quantised to the 0.05 step),
    //   the bot's target choice and the alternating first player.
    // Independent code, not recovered original implementation. C# 5 only.
    public struct DartsRefHit
    {
        public int Points;        // points scored by the dart (before bust check)
        public int Multiplier;    // 0 board ring / wall, 1 single, 2 double, 3 treble (bulls: 1)
        public int Region;        // DartsRefBoard.Region* constants
        public int SectorIndex;   // 0-19 clockwise from the top (-1 for bull / outside)
        public int Sector;        // 1-20, 25 for both bulls, 0 for none
    }

    public static class DartsRefBoard
    {
        public static readonly int[] Clockwise = { 20, 1, 18, 4, 13, 6, 10, 15, 2, 17, 3, 19, 7, 16, 8, 11, 14, 9, 12, 5 };

        // Radii in board units (double-ring outer edge = 1). [D] see header.
        public const double BullseyeRadius = 0.0930;   // Cerchio_128 (12.4 ppu) x 0.02
        public const double BullRadius = 0.1384;       // Cerchio_1024 x 0.03
        public const double FrameRadius = 0.1860;      // black bull frame (no collider)
        public const double TrebleInner = 0.542;       // DartSlice2 853-1029 px of 1586
        public const double TrebleOuter = 0.643;
        public const double DoubleInner = 0.880;       // DartSlice4 from 1393 px
        public const double NumberRing = 1.2917;       // Circle (4) black ring, x0 collider
        public const double NumberRadius = 1.171;      // Number text at 1.3 target units
        // Slider knob travel (475 * 0.75 * 0.16 / 2 world units) in board units. [D]/[I]
        public const double SliderReach = 1.027;

        public const int RegionWall = 0, RegionInnerSingle = 1, RegionTreble = 2, RegionOuterSingle = 3,
            RegionDouble = 4, RegionBull = 5, RegionBullseye = 6, RegionNumberRing = 7;

        // Angle in degrees clockwise from the top of the board for a sector index.
        public static double AngleOf(int index) { return index * 18.0; }

        public static int IndexOf(int sector)
        {
            for (int i = 0; i < Clockwise.Length; i++) if (Clockwise[i] == sector) return i;
            return -1;
        }

        public static int SectorIndexAt(double x, double y)
        {
            double a = Math.Atan2(x, y) * 180.0 / Math.PI;
            if (a < 0) a += 360;
            return ((int)Math.Floor((a + 9.0) / 18.0)) % 20;
        }

        // x right, y up, in board units.
        public static DartsRefHit Score(double x, double y)
        {
            var hit = new DartsRefHit();
            hit.SectorIndex = -1;
            double r = Math.Sqrt(x * x + y * y);
            if (r <= BullseyeRadius) { hit.Points = 50; hit.Multiplier = 1; hit.Region = RegionBullseye; hit.Sector = 25; return hit; }
            if (r <= BullRadius) { hit.Points = 25; hit.Multiplier = 1; hit.Region = RegionBull; hit.Sector = 25; return hit; }
            if (r > NumberRing) { hit.Region = RegionWall; return hit; }
            if (r > 1.0) { hit.Region = RegionNumberRing; return hit; }
            int index = SectorIndexAt(x, y);
            int sector = Clockwise[index];
            hit.SectorIndex = index; hit.Sector = sector;
            if (r < TrebleInner) { hit.Region = RegionInnerSingle; hit.Multiplier = 1; }
            else if (r <= TrebleOuter) { hit.Region = RegionTreble; hit.Multiplier = 3; }
            else if (r < DoubleInner) { hit.Region = RegionOuterSingle; hit.Multiplier = 1; }
            else { hit.Region = RegionDouble; hit.Multiplier = 2; }
            hit.Points = sector * hit.Multiplier;
            return hit;
        }

        public static int PointsOf(int region, int sectorIndex)
        {
            switch (region)
            {
                case RegionBullseye: return 50;
                case RegionBull: return 25;
                case RegionInnerSingle: case RegionOuterSingle: return Clockwise[sectorIndex];
                case RegionTreble: return Clockwise[sectorIndex] * 3;
                case RegionDouble: return Clockwise[sectorIndex] * 2;
                default: return 0;
            }
        }

        // Centre of a scoring region (board units).
        public static void RegionCentre(int region, int sectorIndex, out double x, out double y)
        {
            double r;
            switch (region)
            {
                case RegionBullseye: x = 0; y = 0; return;
                case RegionBull: x = 0; y = (BullseyeRadius + BullRadius) / 2; return;
                case RegionInnerSingle: r = (FrameRadius + TrebleInner) / 2; break;
                case RegionTreble: r = (TrebleInner + TrebleOuter) / 2; break;
                case RegionOuterSingle: r = (TrebleOuter + DoubleInner) / 2; break;
                case RegionDouble: r = (DoubleInner + 1.0) / 2; break;
                case RegionNumberRing: r = (1.0 + NumberRing) / 2; break;
                default: x = 0; y = 0; return;
            }
            double a = AngleOf(sectorIndex) * Math.PI / 180.0;
            x = r * Math.Sin(a); y = r * Math.Cos(a);
        }

        // Every region that scores exactly `points` (checkout highlights). Each
        // entry is {region, sectorIndex}; bulls use sectorIndex -1.
        public static List<int[]> RegionsScoring(int points)
        {
            var list = new List<int[]>();
            if (points <= 0) return list;
            if (points == 50) list.Add(new[] { RegionBullseye, -1 });
            if (points == 25) list.Add(new[] { RegionBull, -1 });
            for (int i = 0; i < 20; i++)
            {
                int s = Clockwise[i];
                if (s == points) { list.Add(new[] { RegionInnerSingle, i }); list.Add(new[] { RegionOuterSingle, i }); }
                if (s * 2 == points) list.Add(new[] { RegionDouble, i });
                if (s * 3 == points) list.Add(new[] { RegionTreble, i });
            }
            return list;
        }
    }

    [Serializable]
    public sealed class DartsRefSave
    {
        public int version;
        public int tier;
        public bool vsBot;
        public int[] remaining;
        public int current;
        public int first;
        public int throws;
        public int winner;
        public double botSkill;
        public int seed;
        public bool hasLast;
        public int lastPlayer;
        public double lastX, lastY;
        public int lastPoints;
        public bool lastBust;
        public bool counted;
        public int[] wins;
    }

    public sealed class DartsRefMatch
    {
        public const int SaveVersion = 2;
        public const int TargetScore = 301;          // [D] _targetScore
        public const int DartsPerTurn = 1;           // [D] _dartsPerPlayer
        public const double BotVariance = 0.4;       // [D] DartsBot._variance
        public const double BotStep = 0.05;          // [D] DartsBot._step
        public const double BotVariation = 0.2;      // [D] difficultyRandomVariationPercentage
        public const int Tiers = 3;                  // [D] Easy / Medium / Hard intervals

        public int Tier;
        public bool VsBot;
        public int[] Remaining = { TargetScore, TargetScore };   // 0 = YOU / RED, 1 = BOT / BLUE
        public int Current;
        public int First;
        public int Throws;
        public int Winner = -1;
        public double BotSkill;
        public bool HasLast;
        public int LastPlayer;
        public double LastX, LastY;
        public int LastPoints;
        public bool LastBust;
        public bool Counted;
        public int[] Wins = { 0, 0 };
        private uint _state;

        public bool Over { get { return Winner >= 0; } }
        public bool BotTurn { get { return VsBot && !Over && Current == 1; } }
        public int Seed { get { return unchecked((int)_state); } }

        public static void Interval(int tier, out double low, out double high)
        {
            switch (tier)
            {
                case 0: low = 0.7; high = 0.9; break;
                case 1: low = 0.3; high = 0.7; break;
                default: low = 0.0; high = 0.5; break;
            }
        }

        public static DartsRefMatch New(int tier, bool vsBot, int first, int seed)
        {
            var m = new DartsRefMatch();
            m.Tier = Math.Max(0, Math.Min(Tiers - 1, tier));
            m.VsBot = vsBot;
            m.First = first == 1 ? 1 : 0;
            m.Current = m.First;
            m._state = unchecked((uint)seed) ^ 0x5DEECE66u;
            if (m._state == 0) m._state = 1;
            double low, high; Interval(m.Tier, out low, out high);
            m.BotSkill = low + (high - low) * m.NextDouble();
            return m;
        }

        // Next match: same tier/mode/record, the other player opens. [I]
        public DartsRefMatch Rematch()
        {
            var m = New(Tier, VsBot, 1 - First, unchecked((int)(_state * 2654435761u + 7)));
            m.Wins = new[] { Wins[0], Wins[1] };
            return m;
        }

        public double NextDouble()
        {
            unchecked { _state = _state * 1664525u + 1013904223u; }
            return (_state >> 8) / 16777216.0;
        }

        private double NextGaussian()
        {
            double u1 = 1.0 - NextDouble(), u2 = NextDouble();
            return Math.Sqrt(-2.0 * Math.Log(u1)) * Math.Cos(2.0 * Math.PI * u2);
        }

        // One dart for the current player at board point (x, y).
        public DartsRefHit Throw(double x, double y)
        {
            if (Over) throw new InvalidOperationException("Match is over");
            var hit = DartsRefBoard.Score(x, y);
            int left = Remaining[Current] - hit.Points;
            LastBust = left < 0;
            if (!LastBust) Remaining[Current] = left;
            HasLast = true; LastPlayer = Current; LastX = x; LastY = y; LastPoints = hit.Points;
            Throws++;
            if (!LastBust && left == 0) Winner = Current;
            else Current = 1 - Current;
            return hit;
        }

        // Count a finished match once in the win record.
        public bool CountResult()
        {
            if (!Over || Counted) return false;
            Wins[Winner]++; Counted = true;
            return true;
        }

        // Target the bot aims at for a remaining score (board units). [I]
        public static void BotTarget(int remaining, out double x, out double y)
        {
            int region, index;
            if (remaining > 60) { region = DartsRefBoard.RegionTreble; index = 0; }
            else
            {
                var finishes = DartsRefBoard.RegionsScoring(remaining);
                if (finishes.Count > 0)
                {
                    // Prefer the widest target: outer single, inner single, bull, double, treble.
                    int[] order = { DartsRefBoard.RegionOuterSingle, DartsRefBoard.RegionInnerSingle, DartsRefBoard.RegionBullseye,
                        DartsRefBoard.RegionBull, DartsRefBoard.RegionDouble, DartsRefBoard.RegionTreble };
                    int[] pick = finishes[0];
                    for (int o = 0; o < order.Length; o++)
                    {
                        bool found = false;
                        foreach (var f in finishes) if (f[0] == order[o]) { pick = f; found = true; break; }
                        if (found) break;
                    }
                    region = pick[0]; index = pick[1];
                }
                else
                {
                    // Leave 20 (a single) when possible, otherwise score a safe single.
                    int single = remaining > 40 ? 20 : Math.Max(1, Math.Min(20, remaining - 20));
                    region = DartsRefBoard.RegionOuterSingle; index = DartsRefBoard.IndexOf(single);
                }
            }
            DartsRefBoard.RegionCentre(region, index, out x, out y);
        }

        // Bot slider stops (-1..1) for its target with tier error. [I]
        public void BotAim(out double sliderX, out double sliderY)
        {
            double tx, ty; BotTarget(Remaining[Current], out tx, out ty);
            double skill = BotSkill * (1 + BotVariation * (2 * NextDouble() - 1));
            double sigma = BotVariance * skill;
            sliderX = Quantise(tx / DartsRefBoard.SliderReach + sigma * NextGaussian());
            sliderY = Quantise(ty / DartsRefBoard.SliderReach + sigma * NextGaussian());
        }

        private static double Quantise(double u)
        {
            u = Math.Round(u / BotStep) * BotStep;
            return Math.Max(-1.0, Math.Min(1.0, u));
        }

        public DartsRefSave ToSave()
        {
            var s = new DartsRefSave();
            s.version = SaveVersion; s.tier = Tier; s.vsBot = VsBot;
            s.remaining = new[] { Remaining[0], Remaining[1] };
            s.current = Current; s.first = First; s.throws = Throws; s.winner = Winner; s.botSkill = BotSkill;
            s.seed = unchecked((int)_state); s.hasLast = HasLast; s.lastPlayer = LastPlayer; s.lastX = LastX; s.lastY = LastY;
            s.lastPoints = LastPoints; s.lastBust = LastBust; s.counted = Counted; s.wins = new[] { Wins[0], Wins[1] };
            return s;
        }

        public static DartsRefMatch FromSave(DartsRefSave s)
        {
            if (s == null) throw new ArgumentException("No save");
            if (s.version != SaveVersion) throw new ArgumentException("Wrong save version");
            if (s.tier < 0 || s.tier >= Tiers) throw new ArgumentException("Bad tier");
            if (s.remaining == null || s.remaining.Length != 2) throw new ArgumentException("Bad scores");
            for (int i = 0; i < 2; i++) if (s.remaining[i] < 0 || s.remaining[i] > TargetScore) throw new ArgumentException("Bad score");
            if (s.current < 0 || s.current > 1 || s.first < 0 || s.first > 1) throw new ArgumentException("Bad player");
            if (s.winner < -1 || s.winner > 1) throw new ArgumentException("Bad winner");
            if (s.winner >= 0 && s.remaining[s.winner] != 0) throw new ArgumentException("Winner must be on zero");
            if (s.winner < 0 && (s.remaining[0] == 0 || s.remaining[1] == 0)) throw new ArgumentException("Zero score without winner");
            if (s.throws < 0) throw new ArgumentException("Bad throw count");
            double low, high; Interval(s.tier, out low, out high);
            if (s.botSkill < low - 1e-9 || s.botSkill > high + 1e-9) throw new ArgumentException("Bad bot skill");
            if (s.wins == null || s.wins.Length != 2 || s.wins[0] < 0 || s.wins[1] < 0) throw new ArgumentException("Bad record");
            var m = new DartsRefMatch();
            m.Tier = s.tier; m.VsBot = s.vsBot; m.Remaining = new[] { s.remaining[0], s.remaining[1] };
            m.Current = s.current; m.First = s.first; m.Throws = s.throws; m.Winner = s.winner; m.BotSkill = s.botSkill;
            m._state = unchecked((uint)s.seed); if (m._state == 0) m._state = 1;
            m.HasLast = s.hasLast; m.LastPlayer = s.lastPlayer == 1 ? 1 : 0; m.LastX = s.lastX; m.LastY = s.lastY;
            m.LastPoints = s.lastPoints; m.LastBust = s.lastBust; m.Counted = s.counted; m.Wins = new[] { s.wins[0], s.wins[1] };
            return m;
        }
    }
}
