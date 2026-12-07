$ErrorActionPreference = 'Stop'
# Compiles the Flappy jump (72_FLAPPYDUNK) reference model with Windows
# PowerShell's C# 5 compiler and checks the serialized constants, curve
# reading, hoop spacing and tier ranges, jump/gravity, floor bounce, scoring
# from above and below, swish streak points, misses, wrong-way inverted
# hoops, shields, closing walls, autopilot play and the per-tier record.
$projectRoot = Split-Path $PSScriptRoot -Parent
$source = Get-Content -Raw -LiteralPath (Join-Path $projectRoot 'Assets\Scripts\FlappyDunkRefModels.cs')
$checks = @'
namespace PocketArcade.Tests
{
    using System;
    using System.Collections.Generic;
    public static class FlappyDunkRefChecks
    {
        public static int Assertions;
        static void Check(bool value, string message) { Assertions++; if (!value) throw new Exception(message); }
        static bool Near(float a, float b, float eps) { return Math.Abs(a - b) <= eps; }

        static FlappyDunkRefHoop Place(FlappyDunkRefRun r, float x, float y, bool inverted)
        {
            r.Hoops.Clear();
            var h = new FlappyDunkRefHoop(); h.Index = 0; h.BaseX = h.X = x; h.BaseY = h.Y = y; h.Scale = 0.85f;
            h.Inverted = inverted; h.Angle = inverted ? 180 : 0;
            r.Hoops.Add(h);
            return h;
        }

        public static int Run()
        {
            // Serialized constants [D].
            Check(FlappyDunkRefRun.Tiers == 3, "Three difficulty configs.");
            Check(Near(FlappyDunkRefRun.Gravity, 17.658f, 1e-3f), "Gravity scale 1.8.");
            Check(FlappyDunkRefRun.JumpVelocity == 6.8f && FlappyDunkRefRun.Speed == 2.5f, "Ball speed (2.5, 6.8).");
            Check(Near(FlappyDunkRefRun.BallRadius, 0.2628f, 1e-3f), "Ball radius 0.292 x 0.9.");
            Check(FlappyDunkRefRun.HoopDistance == 4.2f && FlappyDunkRefRun.MissOffset == 1f, "Hoop spacing / miss offset.");

            // Curves.
            Check(Near(FlappyDunkRefRun.HoopScaleAt(0, 0), .85f, 1e-5f) && Near(FlappyDunkRefRun.HoopScaleAt(0, 80), .85f, 1e-5f), "Easy hoop scale.");
            Check(Near(FlappyDunkRefRun.HoopScaleAt(1, 15), .8f, 1e-5f) && Near(FlappyDunkRefRun.HoopScaleAt(1, 200), .7f, 1e-5f), "Medium hoop scale steps.");
            Check(Near(FlappyDunkRefRun.HoopRangeAt(0, 0), 1f, 1e-5f) && Near(FlappyDunkRefRun.HoopRangeAt(0, 68.383f), 1.8f, 1e-4f), "Easy hoop range grows.");
            Check(Near(FlappyDunkRefRun.HoopRangeAt(2, 0), 2.1f, 1e-5f), "Hard hoop range.");
            Check(Near(FlappyDunkRefRun.Curve(new float[] { 0, 0, 10, 10 }, 5), 5, 1e-5f), "Linear curve.");

            // Start state and hoop spawning.
            for (int t = 0; t < 3; t++)
            for (uint seed = 1; seed < 30; seed++)
            {
                var r = new FlappyDunkRefRun(t, seed * 977);
                Check(!r.Started && !r.Over && r.Score == 0, "Fresh run.");
                Check(r.Hoops.Count >= 2, "Hoops spawned ahead.");
                Check(Near(r.Hoops[0].X, 4.2f, 1e-4f), "First hoop at 4.2.");
                for (int i = 1; i < r.Hoops.Count; i++) Check(Near(r.Hoops[i].BaseX - r.Hoops[i - 1].BaseX, 4.2f, 1e-3f), "Hoop spacing.");
                foreach (var h in r.Hoops) Check(Math.Abs(h.BaseY) <= FlappyDunkRefRun.HoopRangeAt(t, h.Index) + 1e-4f, "Hoop within the tier range.");
                float y0 = r.BallY; r.Step(); r.Step();
                Check(r.BallY == y0, "Ball waits for the first tap.");
            }

            // Jump and gravity.
            var j = new FlappyDunkRefRun(0, 7);
            j.Hoops.Clear();
            j.Jump();
            Check(j.Started && j.VY == 6.8f, "Jump sets the upward speed.");
            j.Step();
            Check(Near(j.VY, 6.8f - 17.658f * 0.02f, 1e-4f), "Gravity per fixed step.");
            Check(Near(j.BallX, 0.05f, 1e-4f), "Forward speed 2.5.");

            // Floor bounce (bounciness 0.5), no death outside closing walls.
            var f = new FlappyDunkRefRun(0, 9); f.Start(); f.Hoops.Clear();
            f.BallY = -3.7f + FlappyDunkRefRun.BallRadius + 0.01f; f.VY = -6f; f.Step();
            Check(!f.Over && f.VY > 2.5f && f.VY < 3.2f, "Floor bounce halves the speed.");

            // Score from above; swish streak points.
            var s = new FlappyDunkRefRun(0, 11); s.Start();
            var hoop = Place(s, 1.0f, 0, false);
            s.BallX = 1.0f; s.BallY = 0.2f; s.VX = 0; s.VY = -2f;
            for (int i = 0; i < 12 && !hoop.Scored; i++) { s.VX = 0; s.Step(); s.BallX = 1.0f; }
            Check(hoop.Scored && s.Score == 2 && s.Streak == 1, "Clean pass scores 1 + streak.");
            int ev = s.TakeEvents();
            Check((ev & FlappyDunkRefRun.EvScore) != 0 && (ev & FlappyDunkRefRun.EvSwish) != 0, "Score and swish events.");
            hoop = Place(s, s.BallX, 0, false); s.BallY = 0.2f; s.VY = -2f;
            for (int i = 0; i < 12 && !hoop.Scored; i++) { s.Step(); s.BallX = hoop.X; }
            Check(s.Score == 5 && s.Streak == 2, "Second swish scores 3.");
            hoop = Place(s, s.BallX, 0, false); hoop.Touched = true; s.BallY = 0.2f; s.VY = -2f;
            for (int i = 0; i < 12 && !hoop.Scored; i++) { s.Step(); s.BallX = hoop.X; }
            Check(s.Score == 6 && s.Streak == 0, "Rim touch scores 1 and ends the streak.");

            // From below is allowed on normal hoops [D AllowScoreFromBelow].
            var b = new FlappyDunkRefRun(0, 13); b.Start();
            hoop = Place(b, 1, 0, false); b.BallX = 1; b.BallY = -0.2f; b.VY = 3f;
            for (int i = 0; i < 12 && !hoop.Scored; i++) { b.Step(); b.BallX = 1; }
            Check(hoop.Scored && !b.Over, "Scored from below.");

            // Inverted hoop: from above is the wrong way.
            var w = new FlappyDunkRefRun(0, 15); w.Start();
            hoop = Place(w, 1, 0, true); w.BallX = 1; w.BallY = 0.2f; w.VY = -2f;
            for (int i = 0; i < 12 && !w.Over; i++) { w.Step(); w.BallX = 1; }
            Check(w.Over && w.DeathCause == "wrongway", "Inverted hoop entered from above.");
            var w2 = new FlappyDunkRefRun(0, 15); w2.Start();
            hoop = Place(w2, 1, 0, true); w2.BallX = 1; w2.BallY = -0.2f; w2.VY = 3f;
            for (int i = 0; i < 12 && !hoop.Scored; i++) { w2.Step(); w2.BallX = 1; }
            Check(hoop.Scored && !w2.Over, "Inverted hoop scored from below.");

            // Miss ends the run; a shield absorbs it once.
            var m = new FlappyDunkRefRun(0, 17); m.Start();
            hoop = Place(m, 0.5f, 3f, false); m.BallY = -2f;
            for (int i = 0; i < 80 && !m.Over; i++) { m.Step(); m.BallY = -2f; m.VY = 0; }
            Check(m.Over && m.DeathCause == "miss", "Missing a hoop ends the run.");
            Check((m.TakeEvents() & FlappyDunkRefRun.EvDeath) != 0, "Death event.");
            var sh = new FlappyDunkRefRun(0, 17); sh.Start(); sh.HasShield = true;
            hoop = Place(sh, 0.5f, 3f, false); sh.BallY = -2f;
            for (int i = 0; i < 80; i++) { sh.Step(); sh.BallY = -2f; sh.VY = 0; }
            Check(!sh.Over && !sh.HasShield && hoop.Passed, "Shield absorbs a miss.");
            Check(sh.Invincible > 0 || sh.Time > 2, "Invincible after losing the shield.");

            // Hazard rim is fatal.
            var hz = new FlappyDunkRefRun(0, 19); hz.Start();
            hoop = Place(hz, 1, 0, false); hoop.Hazard = true;
            float rx, ry; hz.RimEnd(hoop, 1, out rx, out ry);
            hz.BallX = rx; hz.BallY = ry + 0.3f; hz.VY = -1f; hz.VX = 0; hz.Step();
            Check(hz.Over && hz.DeathCause == "hazard", "Hazard rim kills.");
            var rim = new FlappyDunkRefRun(0, 19); rim.Start();
            hoop = Place(rim, 1, 0, false);
            rim.RimEnd(hoop, 1, out rx, out ry);
            rim.BallX = rx; rim.BallY = ry + 0.3f; rim.VY = -1f; rim.Step();
            Check(!rim.Over && hoop.Touched && (rim.TakeEvents() & FlappyDunkRefRun.EvRim) != 0, "Plain rim only bounces.");
            float ddx = rim.BallX - rx, ddy = rim.BallY - ry;
            Check(Math.Sqrt(ddx * ddx + ddy * ddy) >= FlappyDunkRefRun.BallRadius + FlappyDunkRefRun.RimRadius * 0.85f - 1e-3f, "Ball pushed out of the rim.");

            // Closing walls are deadly.
            var cw = new FlappyDunkRefRun(0, 21); cw.Start(); cw.Hoops.Clear();
            cw.WallPhase = 1; cw.WallTarget = 1.75f; cw.WallStay = 8;
            for (int i = 0; i < 400 && !cw.Over; i++) { cw.Step(); cw.BallX = 0; cw.VX = 0; foreach (var hh in cw.Hoops) { hh.Scored = true; } }
            Check(cw.Over && cw.DeathCause == "wall", "Touching a closing wall ends the run.");

            // Autopilot keeps every invariant and scores on every tier.
            int totalScored = 0, totalSwish = 0, easyGood = 0;
            for (int t = 0; t < 3; t++)
            for (uint seed = 1; seed <= 40; seed++)
            {
                var r = new FlappyDunkRefRun(t, seed * 7919 + (uint)t);
                int guard = 0, last = 0;
                while (!r.Over && guard++ < 6000)
                {
                    if (r.AutoWantsJump()) r.Jump();
                    r.Step();
                    Check(!float.IsNaN(r.BallX) && !float.IsNaN(r.BallY), "Ball position NaN.");
                    Check(r.BallY >= r.FloorY + FlappyDunkRefRun.BallRadius - 1e-3f && r.BallY <= r.RoofY - FlappyDunkRefRun.BallRadius + 1e-3f, "Ball outside the walls.");
                    Check(r.Score >= last, "Score went down."); last = r.Score;
                    Check(r.Hoops.Count > 0 && r.Hoops.Count < 8, "Hoop pool bounded.");
                }
                totalScored += r.HoopsScored; totalSwish += r.Swishes;
                if (t == 0 && r.HoopsScored >= 3) easyGood++;
            }
            Check(easyGood >= 28, "Autopilot passes 3+ easy hoops on " + easyGood + "/40 seeds.");
            Check(totalScored > 600 && totalSwish > 200, "Autopilot plays " + totalScored + " hoops / " + totalSwish + " swishes.");

            // Real-time accumulator matches fixed steps.
            var a1 = new FlappyDunkRefRun(1, 5); var a2 = new FlappyDunkRefRun(1, 5);
            a1.Jump(); a2.Jump();
            a1.Advance(0.1f); for (int i = 0; i < 5; i++) a2.Step();
            Check(Near(a1.BallY, a2.BallY, 1e-4f) && Near(a1.BallX, a2.BallX, 1e-4f), "Advance = 5 fixed steps.");

            // Records.
            var save = FlappyDunkRefRun.NewSave(2);
            Check(FlappyDunkRefRun.Record(save, 12, 3) && save.best == 12 && save.runs == 1, "First record is a best.");
            Check(!FlappyDunkRefRun.Record(save, 5, 1) && save.best == 12 && save.runs == 2 && save.lastScore == 5 && save.bestStreak == 3, "Lower score kept.");
            Check(FlappyDunkRefRun.Validate(save, 2) == save, "Valid save kept.");
            Check(FlappyDunkRefRun.Validate(save, 1).best == 0, "Other tier rejected.");
            Check(FlappyDunkRefRun.Validate(null, 0).version == 1, "Null save replaced.");
            return Assertions;
        }
    }
}
'@
Add-Type -TypeDefinition ($source + "`n" + $checks)
$watch = [Diagnostics.Stopwatch]::StartNew()
$count = [PocketArcade.Tests.FlappyDunkRefChecks]::Run()
Write-Output ("PASS: {0} Flappy jump reference model assertions in {1:N2} seconds. Serialized ball/hoop/wall constants and tier curves; scoring details inferred; not original-app parity." -f $count, $watch.Elapsed.TotalSeconds)
