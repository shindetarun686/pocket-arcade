$ErrorActionPreference = 'Stop'
# Compiles the Archery (112_ARCHERY2) reference model with Windows
# PowerShell's C# 5 compiler and checks ring scoring, the board and misses,
# the sway ramp, wind drift, per-tier distances and wind, the 3 x 3 arrow
# turn order, the result, bot tiers, determinism and saves.
$projectRoot = Split-Path $PSScriptRoot -Parent
$source = Get-Content -Raw -LiteralPath (Join-Path $projectRoot 'Assets\Scripts\ArcheryRefModels.cs')
$checks = @'
namespace PocketArcade.Tests
{
    using System;
    using System.Collections.Generic;
    public static class ArcheryRefChecks
    {
        public static int Assertions;
        static void Check(bool value, string message) { Assertions++; if (!value) throw new Exception(message); }
        static bool Near(double a, double b, double eps) { return Math.Abs(a - b) < eps; }
        static bool Rejects(Action action) { try { action(); return false; } catch (ArgumentException) { return true; } }

        // Aim that lands exactly on (x, y) for the current shot after `hold`.
        static void AimFor(ArcheryRefMatch m, double x, double y, double hold, out double ax, out double ay)
        {
            double sx, sy, dx, dy;
            m.SwayAt(hold, out sx, out sy);
            ArcheryRefRules.Drift(m.WindAngle, m.WindSpeed, m.Distance, out dx, out dy);
            ax = x - sx - dx; ay = y - sy - dy;
        }

        public static int Run()
        {
            // ---- scoring rings ----
            Check(ArcheryRefRules.PointsAt(0, 0) == 10 && ArcheryRefRules.PointsAt(.15, 0) == 10, "Bullseye.");
            Check(ArcheryRefRules.PointsAt(.16, 0) == 9 && ArcheryRefRules.PointsAt(0, -.29) == 9, "Ring 9.");
            Check(ArcheryRefRules.PointsAt(1, 0) == 4 && ArcheryRefRules.PointsAt(.6, .8) == 4, "Ring 4 at radius 1.");
            Check(ArcheryRefRules.PointsAt(1.52, 0) == 1 && ArcheryRefRules.PointsAt(1.53, 0) == 0, "Outer ring edge.");
            for (int k = 1; k < 10; k++) Check(ArcheryRefRules.RingRadius[k] < ArcheryRefRules.RingRadius[k - 1], "Rings shrink inward.");
            Check(ArcheryRefRules.KindAt(1.7, 1.7) == ArcheryRefHit.Board && ArcheryRefRules.KindAt(1.9, 0) == ArcheryRefHit.Miss && ArcheryRefRules.KindAt(.5, 0) == ArcheryRefHit.Ring, "Board and miss.");

            // ---- sway ----
            double sx, sy;
            ArcheryRefRules.Sway(.1, 30, 0, 1.2, out sx, out sy);
            Check(Near(sy, 0, 1e-12) && Math.Abs(sx) <= .1 * .45 + 1e-9, "Sway starts damped to 10 %.");
            double maxEarly = 0, maxLate = 0;
            for (double t = 0; t < .3; t += .01) { ArcheryRefRules.Sway(.1, 30, t, 0, out sx, out sy); maxEarly = Math.Max(maxEarly, Math.Sqrt(sx * sx + sy * sy)); }
            for (double t = 1; t < 5; t += .01) { ArcheryRefRules.Sway(.1, 30, t, 0, out sx, out sy); maxLate = Math.Max(maxLate, Math.Sqrt(sx * sx + sy * sy)); Check(Math.Abs(sx) <= .45 + 1e-9 && Math.Abs(sy) <= .45 + 1e-9, "Sway above 0.015 x distance."); }
            Check(maxLate > .4 && maxEarly < maxLate * .5, "Sway ramps up over the first second.");
            double s15x, s15y, s45x, s45y;
            ArcheryRefRules.Sway(.1, 15, 2.3, 0, out s15x, out s15y); ArcheryRefRules.Sway(.1, 45, 2.3, 0, out s45x, out s45y);
            Check(Near(s45x, 3 * s15x, 1e-9) && Near(s45y, 3 * s15y, 1e-9), "Sway grows with distance.");

            // ---- wind ----
            double dx, dy;
            ArcheryRefRules.Drift(0, 1, 50, out dx, out dy);
            Check(Near(dx, 1.35, 1e-9) && Near(dy, 0, 1e-9), "Full wind over one second of flight drifts 1.35.");
            ArcheryRefRules.Drift(90, .5, 25, out dx, out dy);
            Check(Near(dx, 0, 1e-9) && Near(dy, .3375, 1e-9), "Wind direction and scale.");
            Check(ArcheryRefRules.WindDisplay(.66) == 3.3 && ArcheryRefRules.WindStrength(.1) == 0 && ArcheryRefRules.WindStrength(.5) == 1 && ArcheryRefRules.WindStrength(.9) == 2, "Wind display 0-5 and three strengths.");

            // ---- per tier settings ----
            for (int tier = 0; tier < 3; tier++)
            {
                for (int seed = 0; seed < 40; seed++)
                {
                    var t = ArcheryRefMatch.New(tier, true, 0, seed);
                    Check(t.WindSpeed >= 0 && t.WindSpeed <= ArcheryRefRules.WindMax[tier] + 1e-9, "Wind above the tier maximum.");
                    Check(Math.Abs(t.WindAngle % 45) < 1e-9, "Wind is one of eight directions.");
                    float lo = ArcheryRefRules.TierLow[tier] * .8f, hi = ArcheryRefRules.TierHigh[tier] * 1.2f;
                    Check(t.Difficulty >= lo - 1e-6 && t.Difficulty <= Math.Min(1, hi) + 1e-6, "Bot difficulty outside the tier interval.");
                    double ix, iy; t.InitialAim(out ix, out iy);
                    double ir = Math.Sqrt(ix * ix + iy * iy);
                    Check(ir >= 1 - 1e-9 && ir <= 3 + 1e-9, "Initial aim offset 1-3.");
                }
            }
            Check(ArcheryRefMatch.New(0, true, 0, 1).Distance == 15 && ArcheryRefMatch.New(2, true, 0, 1).Distance == 30 && ArcheryRefMatch.New(1, false, 0, 1).Distance == 28, "Round 1 distances.");
            Check(ArcheryRefMatch.New(1, false, 0, 1).AimSpeed == .1 && ArcheryRefMatch.New(2, true, 0, 1).AimSpeed == .12, "Aim speeds.");

            // ---- a full match: 3 rounds x 3 arrows each, turn order and totals ----
            var m = ArcheryRefMatch.New(1, true, 0, 77);
            var order = new List<int>();
            var dist = new List<double>();
            int[] expected = new int[2];
            int shot = 0;
            while (!m.Over)
            {
                order.Add(m.Current); dist.Add(m.Distance);
                double target = shot % 5 == 0 ? 0 : .5 + .1 * (shot % 7);
                double ax, ay; AimFor(m, target, 0, 1.5, out ax, out ay);
                var hit = m.Shoot(ax, ay, 1.5);
                Check(Near(hit.X, target, 1e-9) && Near(hit.Y, 0, 1e-9), "Hit point = aim + sway + drift.");
                Check(hit.Points == ArcheryRefRules.PointsAt(target, 0), "Hit scored by ring.");
                Check(Near(hit.Flight, hit.Distance / 50, 1e-12), "Flight time = distance / 50.");
                expected[hit.Player] += hit.Points;
                shot++;
                Check(shot <= 18, "Match runs past 18 arrows.");
            }
            Check(shot == 18 && m.Arrows.Count == 18, "Each player shoots 9 arrows.");
            string seq = string.Join("", order.ConvertAll(x => x.ToString()).ToArray());
            Check(seq == "000111000111000111", "Sets of three, same opener every round: " + seq);
            Check(dist[0] == 30 && dist[6] == 35 && dist[12] == 40 && dist[5] == 30, "Target moves back each round.");
            Check(m.Score[0] == expected[0] && m.Score[1] == expected[1], "Totals.");
            Check(m.Winner == (expected[0] > expected[1] ? 0 : expected[1] > expected[0] ? 1 : 2), "Winner by total.");
            bool threw = false; try { m.Shoot(0, 0, 1); } catch (InvalidOperationException) { threw = true; }
            Check(threw, "Shot accepted after the match.");
            Check(Rejects(() => ArcheryRefMatch.New(0, true, 0, 1).Shoot(double.NaN, 0, 1)), "NaN aim accepted.");

            // ---- draw, auto release cap, aim clamp ----
            var dr = ArcheryRefMatch.New(0, true, 1, 5);
            while (!dr.Over) { double ax, ay; AimFor(dr, 0, 0, 2, out ax, out ay); dr.Shoot(ax, ay, 2); }
            Check(dr.Winner == 2 && dr.Score[0] == 90 && dr.Score[1] == 90 && dr.Wins[0] == 0 && dr.Wins[1] == 0, "Equal totals draw.");
            Check(dr.Arrows[0].Player == 1, "Player 1 opened when first = 1.");
            var cap = ArcheryRefMatch.New(0, true, 0, 6);
            double c1x, c1y, c2x, c2y;
            cap.Predict(0, 0, 5, out c1x, out c1y); cap.Predict(0, 0, 9, out c2x, out c2y);
            Check(c1x == c2x && c1y == c2y, "Hold beyond 5 s counts as the 5 s auto release.");
            var far = cap.Shoot(10, 0, 1);
            Check(Near(far.AimX, 3.8, 1e-9) && far.Kind == ArcheryRefHit.Miss && far.Points == 0, "Aim clamped to 3.8 and a wide arrow misses.");

            // ---- bot tiers ----
            double[] avg = new double[3];
            for (int tier = 0; tier < 3; tier++)
            {
                double total = 0; int n = 0;
                for (int seed = 0; seed < 60; seed++)
                {
                    var b = ArcheryRefMatch.New(tier, true, 1, 1000 + seed);
                    for (int k = 0; k < 3; k++)
                    {
                        double ax, ay, hold; b.PlanBot(out ax, out ay, out hold);
                        Check(hold >= .3 && hold <= ArcheryRefRules.MaxAimTime, "Bot hold time out of range.");
                        Check(Math.Sqrt(ax * ax + ay * ay) <= 3.8 + 1e-9, "Bot aim outside the aim radius.");
                        var h = b.Shoot(ax, ay, hold);
                        total += h.Points; n++;
                    }
                }
                avg[tier] = total / n;
            }
            Check(avg[0] < avg[1] && avg[1] < avg[2], "Bot gets better with the tier: " + avg[0] + " / " + avg[1] + " / " + avg[2]);
            Check(avg[0] > 1 && avg[2] < 9.5, "Bot averages stay plausible: " + avg[0] + " / " + avg[2]);
            var ex = ArcheryRefMatch.New(0, true, 0, 9); ex.Score[0] = 12; ex.Score[1] = 6;
            Check(ex.BotSkill == 1, "Extreme difficulty when the human leads by 5.");
            ex.Score[0] = 10; Check(ex.BotSkill == ex.Difficulty, "Normal difficulty otherwise.");

            // ---- determinism ----
            var a1 = ArcheryRefMatch.New(1, true, 0, 42); var a2 = ArcheryRefMatch.New(1, true, 0, 42);
            for (int i = 0; i < 7; i++)
            {
                var h1 = a1.Shoot(.3 * i - 1, .2, .5 + .3 * i); var h2 = a2.Shoot(.3 * i - 1, .2, .5 + .3 * i);
                Check(h1.X == h2.X && h1.Y == h2.Y && h1.Points == h2.Points && a1.WindAngle == a2.WindAngle && a1.WindSpeed == a2.WindSpeed, "Shots are not deterministic.");
            }

            // ---- saves ----
            var sv = ArcheryRefMatch.FromSave(a1.ToSave());
            Check(sv.Arrows.Count == 7 && sv.Score[0] == a1.Score[0] && sv.Score[1] == a1.Score[1] && sv.Current == a1.Current && sv.Round == a1.Round && sv.ShotInSet == a1.ShotInSet, "Save round trip lost state.");
            Check(Near(sv.WindSpeed, a1.WindSpeed, 1e-6) && Near(sv.WindAngle, a1.WindAngle, 1e-6) && sv.Tier == 1 && sv.Shots == 7, "Save round trip lost the wind.");
            Check(Near(sv.Arrows[3].X, a1.Arrows[3].X, 1e-5) && sv.Arrows[3].Points == a1.Arrows[3].Points, "Save round trip moved an arrow.");
            var done = ArcheryRefMatch.FromSave(dr.ToSave());
            Check(done.Over && done.Winner == 2 && done.Arrows.Count == 18, "Finished match not restored.");
            Check(Rejects(() => ArcheryRefMatch.FromSave(null)), "Null save accepted.");
            var bad = a1.ToSave(); bad.version = 2; Check(Rejects(() => ArcheryRefMatch.FromSave(bad)), "Wrong version accepted.");
            var badTier = a1.ToSave(); badTier.tier = 3; Check(Rejects(() => ArcheryRefMatch.FromSave(badTier)), "Tier 3 accepted.");
            var badScore = a1.ToSave(); badScore.score[0] += 5; Check(Rejects(() => ArcheryRefMatch.FromSave(badScore)), "Score not matching the arrows accepted.");
            var badArrow = a1.ToSave(); badArrow.arrowPoints[0] = 11; Check(Rejects(() => ArcheryRefMatch.FromSave(badArrow)), "11-point arrow accepted.");
            var badLen = a1.ToSave(); badLen.arrowX = new float[2]; Check(Rejects(() => ArcheryRefMatch.FromSave(badLen)), "Mismatched arrow lists accepted.");
            var badWind = a1.ToSave(); badWind.windSpeed = float.NaN; Check(Rejects(() => ArcheryRefMatch.FromSave(badWind)), "NaN wind accepted.");
            var badShot = a1.ToSave(); badShot.shotInSet = 3; Check(Rejects(() => ArcheryRefMatch.FromSave(badShot)), "Shot 4 of a set accepted.");
            var friend = ArcheryRefMatch.FromSave(ArcheryRefMatch.New(0, false, 1, 9).ToSave());
            Check(!friend.VsBot && friend.Current == 1 && friend.Distance == 28, "Friend match not restored.");
            Check(Rejects(() => ArcheryRefMatch.New(3, true, 0, 1)), "Tier 3 match created.");
            var re = dr.Rematch();
            Check(!re.Over && re.Arrows.Count == 0 && re.First == 0 && re.Current == 0, "Rematch swaps the opener.");
            return Assertions;
        }
    }
}
'@
Add-Type -TypeDefinition ($source + "`n" + $checks)
$watch = [Diagnostics.Stopwatch]::StartNew()
$count = [PocketArcade.Tests.ArcheryRefChecks]::Run()
Write-Output ("PASS: {0} Archery reference model assertions in {1:N2} seconds. Independent rules only, not original-app parity." -f $count, $watch.Elapsed.TotalSeconds)
