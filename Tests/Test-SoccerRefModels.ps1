$ErrorActionPreference = 'Stop'
# Compiles the Soccer Pool (82_SOCCERSTARS) reference model with Windows
# PowerShell's C# 5 compiler and checks the formations, drag/stop physics,
# mass-weighted disc/ball collisions, wall and post bounces, containment,
# goals and own goals, turn order, kick-off resets, the first-to-3 win,
# bot tiers and aiming, determinism and saves.
$projectRoot = Split-Path $PSScriptRoot -Parent
$source = Get-Content -Raw -LiteralPath (Join-Path $projectRoot 'Assets\Scripts\SoccerRefModels.cs')
$checks = @'
namespace PocketArcade.Tests
{
    using System;
    using System.Collections.Generic;
    public static class SoccerRefChecks
    {
        public static int Assertions;
        static void Check(bool value, string message) { Assertions++; if (!value) throw new Exception(message); }
        static bool Near(double a, double b, double eps) { return Math.Abs(a - b) < eps; }
        static bool Rejects(Action action) { try { action(); return false; } catch (ArgumentException) { return true; } }

        // Park every disc except the listed ones far up the side lines.
        static void Clear(SoccerRefMatch m, params int[] keep)
        {
            var kept = new HashSet<int>(keep);
            int slot = 0;
            for (int i = 0; i < 10; i++)
            {
                if (kept.Contains(i)) continue;
                var d = m.Discs[i];
                d.X = (slot % 2 == 0 ? -1 : 1) * 8.1; d.Y = -6 + 3 * (slot / 2); slot++;
            }
        }

        static bool AllInField(SoccerRefMatch m)
        {
            foreach (var d in m.Discs) if (!SoccerRefField.InField(d.X, d.Y, d.R - .02)) return false;
            return true;
        }

        public static int Run()
        {
            // ---- setup ----
            var m = SoccerRefMatch.New(0, true, 0, 11);
            Check(m.Discs.Length == 11 && m.Ball.IsBall && !m.Discs[0].IsBall, "Eleven bodies with the ball last.");
            Check(Near(m.Discs[0].R, 1.01, 1e-9) && Near(m.Ball.R, .512, 1e-9), "Disc radii.");
            Check(Near(m.Discs[4].Y, -14.77, 1e-9) && Near(m.Discs[9].Y, 14.77, 1e-9), "Keepers on the goal lines.");
            Check(m.Ball.X == 0 && m.Ball.Y == 0, "Ball on the centre spot.");
            Check(m.Current == 0 && m.CanKick(0) && !m.CanKick(5) && !m.CanKick(10), "Team 0 kicks off with its own discs only.");
            Check(Rejects(() => m.Begin(6, 90, .5)), "Rival disc accepted.");
            Check(Rejects(() => m.Begin(1, 90, 0)), "Zero power accepted.");
            for (int f = 0; f < SoccerRefField.Formations; f++)
                for (int t = 0; t < 2; t++)
                {
                    double[] xs, ys; SoccerRefField.Place(t, f, out xs, out ys);
                    for (int i = 0; i < 5; i++)
                    {
                        Check(SoccerRefField.InField(xs[i], ys[i], SoccerRefField.PlayerR), "Formation spot off the pitch.");
                        Check(t == 0 ? ys[i] < 0 : ys[i] > 0, "Formation spot in the wrong half.");
                        for (int k = i + 1; k < 5; k++)
                        {
                            double dx = xs[i] - xs[k], dy = ys[i] - ys[k];
                            Check(dx * dx + dy * dy >= 4 * SoccerRefField.PlayerR * SoccerRefField.PlayerR - 1e-6, "Formation discs overlap.");
                        }
                    }
                }
            Check(Near(SoccerRefField.SpeedForDrag(4), 25, 1e-9) && SoccerRefField.SpeedForDrag(9) == 25 && SoccerRefField.SpeedForDrag(.2) == 0, "Drag to speed mapping.");

            // ---- free slide: drag then the slow squeeze stops it ----
            var s1 = SoccerRefMatch.New(1, true, 0, 3); Clear(s1, 0);
            s1.Discs[0].X = -2; s1.Discs[0].Y = -12; s1.Ball.X = 8; s1.Ball.Y = 12;
            var sim = s1.Begin(0, 90, .4);
            Check(Near(s1.Discs[0].VY, 10, 1e-9), "Launch speed = power x 25.");
            sim.Step();
            Check(s1.Discs[0].VY < 10 && s1.Discs[0].VY > 9.7, "Linear drag 1 per step.");
            int steps = 1; while (sim.Step()) steps++;
            Check(s1.Discs[0].VX == 0 && s1.Discs[0].VY == 0, "Disc did not stop.");
            double travelled = s1.Discs[0].Y + 12;
            Check(travelled > 7 && travelled < 10.5, "Slide distance about speed / drag: " + travelled);
            Check(steps < 400, "Stopping took too long: " + steps);
            s1.Resolve(sim);
            Check(s1.Current == 1 && s1.LastEvent == SoccerRefMatch.EventShot && s1.Shots == 1, "Turn passes after a kick.");

            // ---- disc hits ball head on: ball leaves faster than the disc arrived ----
            var s2 = SoccerRefMatch.New(1, true, 0, 4); Clear(s2, 0);
            s2.Discs[0].X = 0; s2.Discs[0].Y = -6; s2.Ball.X = 0; s2.Ball.Y = -3.2;
            var sim2 = s2.Begin(0, 90, .3);
            double before = 0, after = 0;
            for (int i = 0; i < 200 && sim2.Step(); i++)
            {
                if (sim2.Shot.BallHits == 0) before = s2.Discs[0].VY;
                else if (after == 0) { after = s2.Ball.VY; break; }
            }
            Check(sim2.Shot.BallTouched, "Kicker touch not recorded.");
            Check(after > before * 1.2 && after < before * 1.5, "Ball speed after a head-on hit ~1.37 x: " + before + " -> " + after);
            Check(s2.Discs[0].VY > 0 && s2.Discs[0].VY < before * .7, "Disc keeps about 59 % of its speed (3 vs 0.9 mass).");

            // ---- wall bounce keeps 88 % ----
            var s3 = SoccerRefMatch.New(1, true, 0, 5); Clear(s3);
            for (int i = 0; i < 10; i++) { s3.Discs[i].X = (i < 5 ? -1 : 1) * (1 + i % 5 * 2.2); s3.Discs[i].Y = (i < 5 ? -1 : 1) * 13; }
            s3.Discs[1].X = 6; s3.Discs[1].Y = 0; s3.Ball.X = -5; s3.Ball.Y = 9;
            var sim3 = s3.Begin(1, 0, .5);
            double vin = 0, vout = 0;
            for (int i = 0; i < 200 && sim3.Step(); i++)
            {
                if (sim3.Shot.WallHits == 0) vin = s3.Discs[1].VX;
                else { vout = s3.Discs[1].VX; break; }
            }
            Check(vin > 0 && vout < 0 && Near(-vout / vin, .88, .08), "Wall restitution 0.88: " + vin + " -> " + vout);

            // ---- goal for the kicker's team (bottom team scores in the top net) ----
            var g = SoccerRefMatch.New(2, true, 0, 6); Clear(g, 2, 9);
            g.Discs[9].X = 8; g.Discs[9].Y = 14; // keeper out of the way
            g.Discs[2].X = 0; g.Discs[2].Y = 8; g.Ball.X = 0; g.Ball.Y = 10;
            int formBefore0 = g.FormationOf[0];
            var gs = g.Kick(2, 90, .8);
            Check(gs.Shot.Goal == 0, "Straight kick into the top net should score for team 0.");
            Check(g.Score[0] == 1 && g.Score[1] == 0 && g.LastEvent == SoccerRefMatch.EventGoal, "Goal counted.");
            Check(g.Current == 1, "Conceding team kicks off.");
            Check(g.Ball.X == 0 && g.Ball.Y == 0 && g.FormationOf[0] != formBefore0, "Reset with a new formation.");
            Check(AllInField(g), "Reset left a disc off the pitch.");

            // ---- own goal ----
            var o = SoccerRefMatch.New(0, true, 0, 7); Clear(o, 1);
            o.Discs[4].X = -8; o.Discs[4].Y = -13;
            o.Discs[1].X = 0; o.Discs[1].Y = -8; o.Ball.X = 0; o.Ball.Y = -10;
            o.Kick(1, 270, .8);
            Check(o.Score[1] == 1 && o.LastEvent == SoccerRefMatch.EventOwnGoal && o.Current == 0, "Own goal scores for the rival.");

            // ---- posts deflect: a ball rolling at a post does not score ----
            var p = SoccerRefMatch.New(0, true, 0, 8); Clear(p);
            for (int i = 0; i < 10; i++) { p.Discs[i].X = -8 + (i % 5) * 2.2; p.Discs[i].Y = (i < 5 ? -1 : 1) * 4; }
            p.Ball.X = 3.51; p.Ball.Y = 12;
            var ps = new SoccerRefSim(p.Discs); ps.Shot.Kicker = 0; p.Ball.VY = 20;
            ps.RunToEnd(20000);
            Check(ps.Shot.Goal < 0 && ps.Shot.WallHits > 0, "Ball straight onto the post went in.");
            Check(AllInField(p), "Post bounce left the ball off the pitch.");

            // ---- many random kicks never leave the pitch ----
            var r = SoccerRefMatch.New(1, false, 0, 99); var rng = new Random(5);
            for (int k = 0; k < 120 && !r.Over; k++)
            {
                int disc = r.Current * 5 + rng.Next(5);
                r.Kick(disc, rng.NextDouble() * 360, .3 + rng.NextDouble() * .7);
                Check(AllInField(r), "Random kick " + k + " left a body off the pitch.");
            }
            Check(r.Shots > 10, "Random play stalled.");

            // ---- win at three ----
            var w = SoccerRefMatch.New(0, true, 0, 12);
            w.Score[0] = 2;
            Clear(w, 2, 9); w.Discs[9].X = 8; w.Discs[9].Y = 14;
            w.Discs[2].X = 0; w.Discs[2].Y = 8; w.Ball.X = 0; w.Ball.Y = 10;
            w.Kick(2, 90, .8);
            Check(w.Over && w.Winner == 0 && w.Wins[0] == 1 && w.LastEvent == SoccerRefMatch.EventWin, "Third goal wins.");
            bool threw = false; try { w.Begin(2, 90, .5); } catch (InvalidOperationException) { threw = true; }
            Check(threw, "Kick accepted after the match ended.");
            var re = w.Rematch();
            Check(!re.Over && re.Score[0] == 0 && re.Wins[0] == 1 && re.Current == 1, "Rematch keeps wins and swaps the kick-off.");

            // ---- bot ----
            var b = SoccerRefMatch.New(2, true, 1, 21); Clear(b, 6);
            b.Discs[4].X = -8; b.Discs[4].Y = -14;
            b.Discs[6].X = 0; b.Discs[6].Y = -2; b.Ball.X = 0; b.Ball.Y = -5;
            SoccerRefKick ideal;
            var kick = b.PlanBot(out ideal);
            Check(kick.Disc == 6 && SoccerRefMatch.TeamOf(kick.Disc) == 1, "Bot uses its own free disc.");
            Check(Near(kick.Angle, ideal.Angle, 1e-9), "Hard bot has no angle error.");
            Check(Math.Abs(((kick.Angle - 270) % 360 + 540) % 360 - 180) < 25, "Bot shoots down toward the bottom goal: " + kick.Angle);
            b.Kick(kick.Disc, kick.Angle, kick.Power);
            Check(b.Score[1] == 1, "Hard bot misses an open goal.");
            int goalsHard = 0, goalsEasy = 0;
            for (int seed = 0; seed < 30; seed++)
            {
                for (int tier = 0; tier < 3; tier += 2)
                {
                    var t = SoccerRefMatch.New(tier, true, 1, 500 + seed); Clear(t, 7);
                    t.Discs[4].X = -8; t.Discs[4].Y = -14;
                    t.Discs[7].X = -3 + seed % 7; t.Discs[7].Y = -1; t.Ball.X = -1.5 + (seed % 4); t.Ball.Y = -6;
                    SoccerRefKick id; var k2 = t.PlanBot(out id);
                    if (tier == 0) Check(Math.Abs(k2.Angle - id.Angle) <= 8 + 1e-9, "Easy error above 8 degrees.");
                    t.Kick(k2.Disc, k2.Angle, k2.Power);
                    if (t.Score[1] > 0) { if (tier == 2) goalsHard++; else goalsEasy++; }
                }
            }
            Check(goalsHard >= 24, "Hard bot should score most open chances: " + goalsHard);
            Check(goalsHard > goalsEasy, "Easy bot should miss more than hard: " + goalsEasy + " vs " + goalsHard);
            // Fallback: nothing on goal (ball behind the bot's own discs) still gives a legal kick.
            var f2 = SoccerRefMatch.New(1, true, 1, 31);
            f2.Ball.X = 0; f2.Ball.Y = 13.5;
            SoccerRefKick fid; var fk = f2.PlanBot(out fid);
            Check(f2.CanKick(fk.Disc) && fk.Power > 0 && fk.Power <= 1, "Fallback kick is legal.");

            // ---- determinism ----
            var a1 = SoccerRefMatch.New(1, true, 0, 42); var a2 = SoccerRefMatch.New(1, true, 0, 42);
            a1.Kick(1, 77.5, .9); a2.Kick(1, 77.5, .9);
            for (int i = 0; i < 11; i++) Check(a1.Discs[i].X == a2.Discs[i].X && a1.Discs[i].Y == a2.Discs[i].Y, "Kicks are not deterministic.");

            // ---- saves ----
            var sv = SoccerRefMatch.FromSave(a1.ToSave());
            for (int i = 0; i < 11; i++) Check(Near(sv.Discs[i].X, a1.Discs[i].X, 1e-5) && Near(sv.Discs[i].Y, a1.Discs[i].Y, 1e-5), "Save round trip moved a disc.");
            Check(sv.Current == a1.Current && sv.Tier == 1 && sv.Shots == 1 && sv.LastEvent == a1.LastEvent && sv.Score[0] == a1.Score[0], "Save round trip lost state.");
            var gsv = SoccerRefMatch.FromSave(g.ToSave());
            Check(gsv.Score[0] == 1 && gsv.FormationOf[0] == g.FormationOf[0] && gsv.Current == 1, "Goal state not restored.");
            Check(Rejects(() => SoccerRefMatch.FromSave(null)), "Null save accepted.");
            var bad = a1.ToSave(); bad.version = 2; Check(Rejects(() => SoccerRefMatch.FromSave(bad)), "Wrong version accepted.");
            var badTier = a1.ToSave(); badTier.tier = 3; Check(Rejects(() => SoccerRefMatch.FromSave(badTier)), "Tier 3 accepted.");
            var badLen = a1.ToSave(); badLen.x = new float[3]; Check(Rejects(() => SoccerRefMatch.FromSave(badLen)), "Short disc list accepted.");
            var badPos = a1.ToSave(); badPos.y[3] = float.NaN; Check(Rejects(() => SoccerRefMatch.FromSave(badPos)), "NaN position accepted.");
            var offPos = a1.ToSave(); offPos.x[3] = 40; Check(Rejects(() => SoccerRefMatch.FromSave(offPos)), "Off-pitch position accepted.");
            var badScore = a1.ToSave(); badScore.score = new[] { 5, 0 }; Check(Rejects(() => SoccerRefMatch.FromSave(badScore)), "Score above 3 accepted.");
            var badForm = a1.ToSave(); badForm.formation = new[] { 6, 0 }; Check(Rejects(() => SoccerRefMatch.FromSave(badForm)), "Formation 6 accepted.");
            var friend = SoccerRefMatch.FromSave(SoccerRefMatch.New(0, false, 1, 9).ToSave());
            Check(!friend.VsBot && friend.Current == 1, "Friend match not restored.");
            Check(Rejects(() => SoccerRefMatch.New(3, true, 0, 1)), "Tier 3 match created.");
            return Assertions;
        }
    }
}
'@
Add-Type -TypeDefinition ($source + "`n" + $checks)
$watch = [Diagnostics.Stopwatch]::StartNew()
$count = [PocketArcade.Tests.SoccerRefChecks]::Run()
Write-Output ("PASS: {0} Soccer Pool reference model assertions in {1:N2} seconds. Independent rules and physics only, not original-app parity." -f $count, $watch.Elapsed.TotalSeconds)
