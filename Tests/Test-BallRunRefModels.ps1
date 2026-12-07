$ErrorActionPreference = 'Stop'
# Compiles the Ball Run (132_SLOPE) reference model with Windows PowerShell's
# C# 5 compiler and checks course generation, speeds per difficulty, boosts,
# ramps, landings, falls, obstacle crashes, banked drift, scoring, records and
# that every tier is survivable with the autopilot.
$projectRoot = Split-Path $PSScriptRoot -Parent
$source = Get-Content -Raw -LiteralPath (Join-Path $projectRoot 'Assets\Scripts\BallRunRefModels.cs')
$checks = @'
namespace PocketArcade.Tests
{
    using System;
    using System.Collections.Generic;
    public static class BallRunRefChecks
    {
        public static int Assertions;
        public static string Report = "";
        static void Check(bool value, string message) { Assertions++; if (!value) throw new Exception(message); }
        static bool Rejects(Action action) { try { action(); return false; } catch (ArgumentException) { return true; } }

        static void Course(BallRunRefRun run)
        {
            for (int i = 1; i < run.Pieces.Count; i++)
            {
                var a = run.Pieces[i - 1]; var b = run.Pieces[i];
                Check(b.S0 > a.S1, "Pieces overlap at " + b.S0);
                Check(b.S0 - a.End <= 16f, "Gap too long after " + a.Name);
                Check(b.H < a.H && a.H - b.H <= 4.8f, "Bad drop after " + a.Name);
                Check(b.Id > a.Id && b.Width > 1 && b.Length > 0, "Bad piece " + b.Name);
                foreach (var o in b.Obstacles) Check(o.S >= b.S0 && o.S <= b.S1 + .01f && o.Size > 0, "Obstacle outside " + b.Name);
            }
        }

        static void Flat(BallRunPiece p) { p.Kind = BallRunPiece.Floor; p.Roll = 0; p.FloorShift = 0; p.CurveAmp = 0; p.Width = 8; p.Obstacles.Clear(); if (p.Length < 60) p.Length = 60; }

        // Free-run helper: optional autopilot, returns seconds survived.
        static float Survive(BallRunRefRun run, float seconds, bool auto)
        {
            run.Start();
            float t = 0;
            while (run.Alive && t < seconds) { if (auto) run.AutoSteer(); run.Step(1f / 30f); t += 1f / 30f; }
            return t;
        }

        public static int Run()
        {
            // Tiers and fresh state.
            for (int t = 0; t < 5; t++)
            {
                var r = new BallRunRefRun(7 + t, t);
                Check(r.Alive && !r.Started && r.Score == 0 && r.Grounded, "Fresh state wrong for tier " + t);
                Check(r.Pieces.Count > 4 && r.Pieces[0].Name == "StartingTunnel" && r.Pieces[0].Boost == .5f, "Starting tunnel missing.");
                Course(r);
            }
            Check(Rejects(() => new BallRunRefRun(1, 5)) && Rejects(() => new BallRunRefRun(1, -1)), "Bad tier accepted.");

            // Forward speed factors {0.9, 1.0, 1.1, 1.1} x base.
            Check(Math.Abs(new BallRunRefRun(1, 0).Speed - 18f) < .01f && Math.Abs(new BallRunRefRun(1, 1).Speed - 20f) < .01f, "Base speed wrong.");
            Check(Math.Abs(new BallRunRefRun(1, 2).Speed - 22f) < .01f && Math.Abs(new BallRunRefRun(1, 4).Speed - 22f) < .01f, "Hard speed wrong.");
            Check(Math.Abs(new BallRunRefRun(1, 0).HitScale - .7f) < .001f && Math.Abs(new BallRunRefRun(1, 1).HitScale - .8f) < .001f && new BallRunRefRun(1, 3).HitScale == 1f, "Hit box scale wrong.");

            // Nothing moves before the first touch.
            var idle = new BallRunRefRun(3, 1); float s0 = idle.S;
            idle.Step(1); Check(idle.S == s0 && idle.Score == 0, "Ball moved before start.");

            // Starting tunnel: half boost, then the permanent increase.
            var b = new BallRunRefRun(3, 1); b.Start(); b.Step(.25f);
            Check(b.BoostCount == 1 && b.BoostTimer > 0 && Math.Abs(b.BoostScale - .5f) < .001f, "Start panel did not boost.");
            Check(Math.Abs(b.EffectiveSpeed - b.Speed * 1.25f) < .01f, "Half boost is not x1.25.");
            float before = b.Speed; b.Step(1.1f);
            Check(b.BoostTimer == 0 && b.Speed > before + 20f * .04f - .01f, "Permanent increase after boost missing.");

            // Speed increase per second (linear on the tier base) and the cap.
            var g = new BallRunRefRun(3, 2); g.Start(); g.Pieces[0].Boost = 0;
            float v0 = g.Speed; g.Step(.5f);
            Check(Math.Abs(g.Speed - (v0 + 22f * .05f * .5f)) < .05f, "Speed increase ratio wrong.");
            g.Speed = 79.99f; g.Step(.2f); Check(g.Speed <= BallRunRefRun.MaxSpeed + .001f, "Speed above the cap.");

            // Ramp launch and landing on the next platform.
            var ramp = new BallRunRefRun(5, 1); ramp.Start();
            float t1 = 0; while (ramp.LaunchCount == 0 && t1 < 5) { ramp.Step(1f / 60f); t1 += 1f / 60f; }
            Check(ramp.LaunchCount == 1 && !ramp.Grounded && ramp.VH > 0, "Ramp did not launch the ball.");
            while (!ramp.Grounded && ramp.Alive && t1 < 8) { ramp.Step(1f / 60f); t1 += 1f / 60f; }
            Check(ramp.Alive && ramp.Grounded && ramp.LandCount == 1 && ramp.SupportId == ramp.Pieces[1].Id, "Did not land after the start ramp.");

            // Steering off the side ends the run with a fall.
            var fall = new BallRunRefRun(5, 1); fall.Start(); float tl = 0; while (fall.LandCount == 0 && tl < 6) { fall.Step(1f / 60f); tl += 1f / 60f; } fall.Step(.1f);
            Check(fall.Alive && fall.Grounded, "Ball should be on the first platform.");
            fall.HoldDir = 1; float tf = 0;
            while (fall.Alive && tf < 4) { fall.Step(1f / 30f); tf += 1f / 30f; }
            Check(!fall.Alive && fall.DeathCause == "fall", "Leaving the platform did not end the run.");
            int frozen = fall.Score; float fs = fall.S; fall.Step(1); fall.Drag(3);
            Check(fall.Score == frozen && fall.S == fs, "Dead run kept moving.");

            // Obstacle crash, and the smaller hit box on Easy.
            for (int t = 0; t < 4; t++)
            {
                var c = new BallRunRefRun(11, t); c.Start();
                var p = c.Pieces[3]; Flat(p);
                var o = new BallRunObstacle(); o.X = p.X + 1.6f; o.S = p.S0 + 20; o.Size = 2.5f; o.Length = 2.5f; p.Obstacles.Add(o);
                c.S = p.S0 + 2; c.X = p.X; c.H = p.H; c.Grounded = true; c.SupportId = p.Id; c.LastTop = p.H; c.BoostTimer = 0;
                float tc = 0; while (c.Alive && c.S < p.S0 + 30 && tc < 3) { c.Step(1f / 60f); tc += 1f / 60f; }
                // reach: 1.25 * scale + 0.405 against an offset of 1.6
                bool shouldHit = 1.25f * c.HitScale + BallRunRefRun.BallRadius > 1.6f;
                Check(c.Alive == !shouldHit, "Hit box scale not applied on tier " + t);
                if (shouldHit) Check(c.DeathCause == "crash", "Crash cause missing.");
            }
            var head = new BallRunRefRun(11, 0); head.Start();
            var hp = head.Pieces[3]; Flat(hp);
            var cube = new BallRunObstacle(); cube.X = hp.X; cube.S = hp.S0 + 20; cube.Size = 2.5f; cube.Length = 2.5f; cube.Stack = 2; hp.Obstacles.Add(cube);
            head.S = hp.S0 + 2; head.X = hp.X; head.H = hp.H; head.SupportId = hp.Id; head.LastTop = hp.H;
            float th = 0; while (head.Alive && th < 3) { head.Step(1f / 60f); th += 1f / 60f; }
            Check(!head.Alive && head.DeathCause == "crash", "Head-on block did not end the run.");

            // Moving blocks follow the serialized 3-unit sweep.
            var m = new BallRunObstacle(); m.X = 1; m.MoveAmp = 3; m.MovePeriod = 2.5f;
            Check(Math.Abs(head.ObstacleX(m, 0) - 1) < .001f && Math.Abs(head.ObstacleX(m, .625f) - 4) < .001f && Math.Abs(head.ObstacleX(m, 1.875f) + 2) < .001f, "Moving block sweep wrong.");

            // Banked platforms drift towards their low side.
            var bank = new BallRunRefRun(2, 1); bank.Start();
            var bp = bank.Pieces[3]; Flat(bp); bp.Roll = 30;
            bank.S = bp.S0 + 2; bank.X = bp.CenterAt(bank.S); bank.H = bp.H; bank.SupportId = bp.Id; bank.LastTop = bp.H; bank.BoostTimer = 0;
            float x0 = bank.X; bank.Step(.6f);
            Check(bank.Alive && bank.X < x0 - .5f, "Positive roll should drift the ball to -X.");

            // Drag moves at most the side speed per second.
            var d = new BallRunRefRun(2, 1); d.Start(); d.Step(.1f);
            float dx0 = d.X; d.Drag(10); d.Step(.1f);
            Check(d.X - dx0 <= BallRunRefRun.SideSpeed * .1f + .3f && d.X - dx0 > 2.5f, "Drag speed limit wrong.");

            // Score: one point per 0.5 s of forward progress.
            var sc = new BallRunRefRun(9, 0); sc.Start(); sc.Step(2.01f);
            Check(sc.Score == 4, "Expected 4 points after 2 s, got " + sc.Score);

            // Course rules: tunnels every two compositions, curves and compositions appear.
            var course = new BallRunRefRun(123, 1); course.Start();
            var names = new HashSet<string>(); int tunnels = 0, ids = -1;
            float tt = 0; int frame = 0;
            while (tt < 240)
            {
                course.AutoSteer(); course.Step(1f / 30f); tt += 1f / 30f; frame++;
                if (!course.Alive) break;
                foreach (var p in course.Pieces)
                {
                    if (p.Id <= ids) continue;
                    ids = p.Id; names.Add(p.Name);
                    if (p.Name == "Tunnel") { tunnels++; Check(p.Boost == 1 && p.Ramp, "Tunnel without boost/ramp."); }
                }
                if (frame % 150 == 0) Course(course);
            }
            Check(course.Alive, "Autopilot died on the long course run.");
            Check(tunnels >= 3, "Tunnels are missing (" + tunnels + ").");
            Check(names.Contains("Thin") || names.Contains("X") || names.Contains("Dual"), "Normal compositions missing.");

            // Autopilot survives on every tier (the course is passable).
            for (int t = 0; t < 5; t++)
                for (int seed = 1; seed <= 6; seed++)
                {
                    var run = new BallRunRefRun(seed * 977 + t, t);
                    float lived = Survive(run, 90, true);
                    Report += "tier" + t + "/seed" + seed + ":" + (run.Alive ? "ok" : run.DeathCause + "@" + lived.ToString("0.0") + "s " + PieceName(run)) + " speed=" + run.Speed.ToString("0") + " score=" + run.Score + "; ";
                    Check(run.Alive, "Autopilot died on tier " + t + " seed " + seed + " (" + run.DeathCause + " after " + lived + " s on " + PieceName(run) + ")");
                    Check(run.Score >= 170, "Score did not grow with time.");
                    Check(run.Speed <= BallRunRefRun.MaxSpeed, "Speed cap ignored.");
                }

            // Without steering a run ends sooner or later.
            var blind = new BallRunRefRun(4, 2); Survive(blind, 120, false);
            Check(!blind.Alive, "Unsteered run survived two minutes.");

            // Records.
            var save = BallRunRefRun.NewSave();
            Check(BallRunRefRun.Validate(save) == save && BallRunRefRun.BestFor(save, 1) == 0, "Fresh save wrong.");
            Check(BallRunRefRun.RecordRun(save, 1, 12) && !BallRunRefRun.RecordRun(save, 1, 10) && BallRunRefRun.RecordRun(save, 1, 13), "Best tracking wrong.");
            Check(BallRunRefRun.BestFor(save, 1) == 13 && BallRunRefRun.BestFor(save, 0) == 0 && save.runs == 3, "Per-tier best wrong.");
            Check(Rejects(() => BallRunRefRun.Validate(null)), "Null save accepted.");
            var bad = BallRunRefRun.NewSave(); bad.version = 1; Check(Rejects(() => BallRunRefRun.Validate(bad)), "Old version accepted.");
            var bad2 = BallRunRefRun.NewSave(); bad2.best = new int[3]; Check(Rejects(() => BallRunRefRun.Validate(bad2)), "Short best array accepted.");
            var bad3 = BallRunRefRun.NewSave(); bad3.best[2] = -4; Check(Rejects(() => BallRunRefRun.Validate(bad3)), "Negative best accepted.");
            Check(Rejects(() => BallRunRefRun.RecordRun(save, 7, 1)), "Bad tier record accepted.");
            return Assertions;
        }

        static string PieceName(BallRunRefRun run)
        {
            float top;
            foreach (var p in run.Pieces) if (run.S >= p.S0 - 20 && run.S <= p.End + 20) return p.Name + "(s" + (run.S - p.S0).ToString("0") + ",x" + (run.X - p.CenterAt(Math.Min(run.S, p.S1))).ToString("0.0") + ")";
            return "?" + run.SupportAt(run.S, run.X, out top);
        }
    }
}
'@
Add-Type -TypeDefinition ($source + "`n" + $checks)
$watch = [Diagnostics.Stopwatch]::StartNew()
try { $count = [PocketArcade.Tests.BallRunRefChecks]::Run() }
catch { Write-Output ([PocketArcade.Tests.BallRunRefChecks]::Report); throw }
Write-Output ("PASS: {0} Ball Run reference model assertions in {1:N2} seconds. Independent rules only, not original-app parity." -f $count, $watch.Elapsed.TotalSeconds)
