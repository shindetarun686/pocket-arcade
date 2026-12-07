$ErrorActionPreference = 'Stop'
# Compiles the Darts reference model (DartsRefModels.cs) with Windows
# PowerShell's C# 5 compiler and checks the APK-backed rules
# (UIReview/apk-ui-analysis-20261126/105_DARTS.md): standard 20-sector order,
# ring radii, single/double/treble/bull 25/bullseye 50 scoring, 0 for the
# number ring and the wall, 301 countdown with one dart per turn, a final
# dart that overshoots is not counted, exact zero wins; plus bot accuracy
# ordering per tier, complete bot-vs-bot matches and save validation. The
# bot error model and target choice are independent designs.
$projectRoot = Split-Path $PSScriptRoot -Parent
$source = Get-Content -Raw -LiteralPath (Join-Path $projectRoot 'Assets\Scripts\DartsRefModels.cs')
$checks = @'
namespace PocketArcade.Tests
{
    using System;
    using System.Collections.Generic;
    public static class DartsRefChecks
    {
        public static int Assertions;
        public static double[] MeanPoints = new double[3];
        public static int[] MatchThrows = new int[3];
        static void Check(bool value, string message) { Assertions++; if (!value) throw new Exception(message); }

        static DartsRefHit At(double radius, double degrees)
        {
            double a = degrees * Math.PI / 180.0;
            return DartsRefBoard.Score(radius * Math.Sin(a), radius * Math.Cos(a));
        }

        public static int Run()
        {
            // Sector order clockwise from the top (APK slice hierarchy is the same order counter-clockwise).
            int[] order = { 20, 1, 18, 4, 13, 6, 10, 15, 2, 17, 3, 19, 7, 16, 8, 11, 14, 9, 12, 5 };
            for (int i = 0; i < 20; i++)
            {
                Check(DartsRefBoard.Clockwise[i] == order[i], "Order " + i);
                Check(DartsRefBoard.IndexOf(order[i]) == i, "IndexOf " + order[i]);
                var single = At(0.4, i * 18.0);
                Check(single.Points == order[i] && single.Multiplier == 1 && single.Region == DartsRefBoard.RegionInnerSingle, "Inner single " + order[i]);
                var treble = At(0.59, i * 18.0 + 8.5);
                Check(treble.Points == order[i] * 3 && treble.Region == DartsRefBoard.RegionTreble, "Treble " + order[i]);
                var outer = At(0.76, i * 18.0 - 8.5);
                Check(outer.Points == order[i] && outer.Region == DartsRefBoard.RegionOuterSingle, "Outer single " + order[i]);
                var dbl = At(0.95, i * 18.0);
                Check(dbl.Points == order[i] * 2 && dbl.Region == DartsRefBoard.RegionDouble, "Double " + order[i]);
                var ring = At(1.15, i * 18.0);
                Check(ring.Points == 0 && ring.Region == DartsRefBoard.RegionNumberRing, "Number ring " + i);
                for (int region = 1; region <= 4; region++)
                {
                    double x, y; DartsRefBoard.RegionCentre(region, i, out x, out y);
                    var centre = DartsRefBoard.Score(x, y);
                    Check(centre.Region == region && centre.SectorIndex == i, "Region centre " + region + "/" + i);
                    Check(centre.Points == DartsRefBoard.PointsOf(region, i), "PointsOf " + region + "/" + i);
                }
            }
            // Sector boundaries at +-9 degrees.
            Check(At(0.4, 8.9).Sector == 20 && At(0.4, 9.1).Sector == 1, "20|1 boundary");
            Check(At(0.4, -8.9).Sector == 20 && At(0.4, -9.1).Sector == 5, "5|20 boundary");
            Check(At(0.4, 180).Sector == 3 && At(0.4, 90).Sector == 6 && At(0.4, 270).Sector == 11, "Cardinal sectors");
            // Bulls and frame.
            Check(DartsRefBoard.Score(0, 0).Points == 50 && DartsRefBoard.Score(0, 0).Region == DartsRefBoard.RegionBullseye, "Bullseye");
            Check(DartsRefBoard.Score(0.09, 0).Points == 50, "Bullseye edge");
            Check(DartsRefBoard.Score(0, 0.12).Points == 25 && DartsRefBoard.Score(0, 0.12).Region == DartsRefBoard.RegionBull, "Bull");
            Check(DartsRefBoard.Score(0, 0.16).Points == 20 && DartsRefBoard.Score(0, 0.16).Region == DartsRefBoard.RegionInnerSingle, "Frame scores the inner single");
            Check(DartsRefBoard.Score(0, 1.4).Points == 0 && DartsRefBoard.Score(0, 1.4).Region == DartsRefBoard.RegionWall, "Wall");
            Check(DartsRefBoard.Score(0, 0.6).Points == 60, "T20");
            Check(DartsRefBoard.Score(0, -0.95).Points == 6, "D3");
            Check(DartsRefBoard.Score(0, 0.5).Points == 20 && DartsRefBoard.Score(0, 0.55).Points == 60
                && DartsRefBoard.Score(0, 0.65).Points == 20 && DartsRefBoard.Score(0, 0.9).Points == 40, "Ring radii");

            // Checkout regions.
            var r40 = DartsRefBoard.RegionsScoring(40);
            Check(r40.Count == 1 && r40[0][0] == DartsRefBoard.RegionDouble && DartsRefBoard.Clockwise[r40[0][1]] == 20, "40 = D20 only");
            var r50 = DartsRefBoard.RegionsScoring(50);
            Check(r50.Count == 1 && r50[0][0] == DartsRefBoard.RegionBullseye, "50 = bullseye only");
            var r3 = DartsRefBoard.RegionsScoring(3);
            Check(r3.Count == 3, "3 = inner/outer single 3 + T1");
            var r6 = DartsRefBoard.RegionsScoring(6);
            Check(r6.Count == 4, "6 = S6 x2, D3, T2");
            Check(DartsRefBoard.RegionsScoring(59).Count == 0 && DartsRefBoard.RegionsScoring(0).Count == 0, "No checkout regions");
            Check(DartsRefBoard.RegionsScoring(25).Count == 1, "25 = bull");
            foreach (int total in new[] { 1, 2, 7, 18, 21, 24, 32, 36, 38, 39, 45, 51, 54, 57, 60 })
                foreach (var region in DartsRefBoard.RegionsScoring(total))
                    Check(DartsRefBoard.PointsOf(region[0], region[1]) == total, "Checkout region scores " + total);

            // Match rules: 301, one dart per turn, bust not counted, exact zero wins.
            var m = DartsRefMatch.New(1, true, 0, 42);
            Check(m.Remaining[0] == 301 && m.Remaining[1] == 301 && m.Current == 0 && !m.Over, "New match");
            var h = m.Throw(0, 0.6);
            Check(h.Points == 60 && m.Remaining[0] == 241 && m.Current == 1 && !m.LastBust, "First dart, turn passes");
            m.Throw(0, 1.4);
            Check(m.Remaining[1] == 301 && m.Current == 0 && m.LastPoints == 0, "Miss passes the turn");
            m.Remaining[0] = 10;
            m.Throw(0, 0.6);
            Check(m.Remaining[0] == 10 && m.LastBust && m.Current == 1 && !m.Over, "Bust is not counted");
            m.Throw(0, 0.4);
            m.Remaining[0] = 40;
            m.Throw(0, 0.95);
            Check(m.Remaining[0] == 0 && m.Over && m.Winner == 0 && m.Current == 0, "Exact zero wins");
            bool refused = false; try { m.Throw(0, 0); } catch (InvalidOperationException) { refused = true; }
            Check(refused, "No throws after the match");
            Check(m.CountResult() && !m.CountResult() && m.Wins[0] == 1, "Result counted once");
            var next = m.Rematch();
            Check(next.First == 1 && next.Current == 1 && next.Wins[0] == 1 && next.Remaining[0] == 301 && !next.Over, "Rematch alternates the opener");
            var one = DartsRefMatch.New(0, true, 0, 5);
            one.Remaining[0] = 1;
            one.Throw(0, 0.4);
            Check(one.LastBust && one.Remaining[0] == 1, "20 on 1 is not counted");
            one.Throw(0, 0.4);
            double sx, sy; DartsRefBoard.RegionCentre(DartsRefBoard.RegionOuterSingle, DartsRefBoard.IndexOf(1), out sx, out sy);
            one.Throw(sx, sy);
            Check(one.Over && one.Winner == 0, "Single 1 finishes (no double-out rule)");

            // Bot targets always finish or keep the bot alive.
            for (int remaining = 1; remaining <= 301; remaining++)
            {
                double tx, ty; DartsRefMatch.BotTarget(remaining, out tx, out ty);
                int pts = DartsRefBoard.Score(tx, ty).Points;
                Check(pts > 0 && pts <= remaining, "Bot target valid for " + remaining);
                if (DartsRefBoard.RegionsScoring(remaining).Count > 0) Check(pts == remaining, "Bot goes for the checkout on " + remaining);
            }

            // Bot accuracy by tier: Hard > Medium > Easy average points at T20.
            for (int tier = 0; tier < 3; tier++)
            {
                double low, high; DartsRefMatch.Interval(tier, out low, out high);
                long total = 0; int samples = 0;
                for (int g = 0; g < 40; g++)
                {
                    var bot = DartsRefMatch.New(tier, true, 1, 1000 + g * 31 + tier);
                    Check(bot.BotSkill >= low && bot.BotSkill <= high, "Skill in interval " + tier);
                    for (int k = 0; k < 50; k++)
                    {
                        bot.Remaining[1] = 301; bot.Current = 1;
                        double u, v; bot.BotAim(out u, out v);
                        Check(u >= -1 && u <= 1 && v >= -1 && v <= 1, "Slider range");
                        Check(Math.Abs(u / 0.05 - Math.Round(u / 0.05)) < 1e-6, "Stops on the 0.05 step");
                        total += DartsRefBoard.Score(u * DartsRefBoard.SliderReach, v * DartsRefBoard.SliderReach).Points; samples++;
                    }
                }
                MeanPoints[tier] = total / (double)samples;
            }
            Check(MeanPoints[2] > MeanPoints[1] && MeanPoints[1] > MeanPoints[0], "Harder bots score more");

            // Full bot-vs-bot matches end with an exact zero.
            for (int tier = 0; tier < 3; tier++)
            {
                int throws = 0;
                for (int g = 0; g < 30; g++)
                {
                    var game = DartsRefMatch.New(tier, false, g % 2, 77 + g * 13 + tier);
                    int guard = 0;
                    while (!game.Over && guard++ < 4000)
                    {
                        double u, v; game.BotAim(out u, out v);
                        int before = game.Remaining[game.Current];
                        var hit = game.Throw(u * DartsRefBoard.SliderReach, v * DartsRefBoard.SliderReach);
                        int player = game.LastPlayer;
                        Check(game.Remaining[player] == (game.LastBust ? before : before - hit.Points), "Score bookkeeping");
                    }
                    Check(game.Over && game.Remaining[game.Winner] == 0, "Match finishes, tier " + tier);
                    throws += game.Throws;
                }
                MatchThrows[tier] = throws / 30;
            }

            // Save round trip and validation.
            var live = DartsRefMatch.New(2, true, 1, 9);
            live.Throw(0, 0.6); live.Throw(0.3, -0.2);
            var copy = DartsRefMatch.FromSave(live.ToSave());
            Check(copy.Remaining[0] == live.Remaining[0] && copy.Remaining[1] == live.Remaining[1] && copy.Current == live.Current
                && copy.Throws == 2 && copy.Seed == live.Seed && copy.BotSkill == live.BotSkill && copy.HasLast && copy.LastX == 0.3, "Save round trip");
            double a1, b1, a2, b2; live.BotAim(out a1, out b1); copy.BotAim(out a2, out b2);
            Check(a1 == a2 && b1 == b2, "Restored random stream");
            string[] names = { "null remaining", "short remaining", "negative", "too high", "tier", "current", "winner not zero", "zero no winner", "version", "skill", "wins" };
            for (int k = 0; k < names.Length; k++)
            {
                var bad = live.ToSave();
                if (k == 0) bad.remaining = null;
                if (k == 1) bad.remaining = new[] { 1 };
                if (k == 2) bad.remaining[0] = -1;
                if (k == 3) bad.remaining[1] = 302;
                if (k == 4) bad.tier = 3;
                if (k == 5) bad.current = 2;
                if (k == 6) bad.winner = 0;
                if (k == 7) bad.remaining[1] = 0;
                if (k == 8) bad.version = 1;
                if (k == 9) bad.botSkill = 0.95;
                if (k == 10) bad.wins = new[] { -1, 0 };
                bool rejected = false;
                try { DartsRefMatch.FromSave(bad); } catch (ArgumentException) { rejected = true; }
                Check(rejected, "Invalid save accepted: " + names[k]);
            }
            return Assertions;
        }
    }
}
'@
Add-Type -TypeDefinition ($source + "`n" + $checks)
$watch = [Diagnostics.Stopwatch]::StartNew()
$count = [PocketArcade.Tests.DartsRefChecks]::Run()
$mean = [PocketArcade.Tests.DartsRefChecks]::MeanPoints
$len = [PocketArcade.Tests.DartsRefChecks]::MatchThrows
Write-Output ("Bot mean points aiming T20: easy {0:N1}, medium {1:N1}, hard {2:N1}; average match length {3}/{4}/{5} darts." -f $mean[0], $mean[1], $mean[2], $len[0], $len[1], $len[2])
Write-Output ("PASS: {0} darts model assertions in {1:N2} seconds. Independent rules only, not original-app parity." -f $count, $watch.Elapsed.TotalSeconds)
