$ErrorActionPreference = 'Stop'
# Compiles the Pool (3_POOL) reference model with Windows PowerShell's C# 5
# compiler and checks the rack, drag/stop physics, ball-ball and cushion
# bounces, the contact threshold, pockets, containment, the 8-ball rules
# (pot again, fouls, scratch + ball in hand, black early / legal black),
# bot tiers and aiming, determinism and saves.
$projectRoot = Split-Path $PSScriptRoot -Parent
$source = Get-Content -Raw -LiteralPath (Join-Path $projectRoot 'Assets\Scripts\PoolRefModels.cs')
$checks = @'
namespace PocketArcade.Tests
{
    using System;
    using System.Collections.Generic;
    public static class PoolRefChecks
    {
        public static int Assertions;
        static void Check(bool value, string message) { Assertions++; if (!value) throw new Exception(message); }
        static bool Near(double a, double b, double eps) { return Math.Abs(a - b) < eps; }
        static bool Rejects(Action action) { try { action(); return false; } catch (ArgumentException) { return true; } }

        static PoolRefBall Ball(int kind, double x, double y, double vx, double vy)
        {
            var b = new PoolRefBall(); b.Kind = kind; b.X = x; b.Y = y; b.VX = vx; b.VY = vy;
            b.R = kind == PoolRefBall.Black ? PoolRefTable.BlackR : PoolRefTable.BallR; return b;
        }

        // A match with every object ball potted except the listed ones (kind, x, y).
        static PoolRefMatch Setup(int current, double cx, double cy, params double[] keep)
        {
            var m = PoolRefMatch.New(2, true, current, 5);
            m.Broken = true; m.Current = current;
            for (int i = 1; i < 16; i++) { m.Balls[i].Potted = true; m.Balls[i].X = 30; }
            m.Balls[0].X = cx; m.Balls[0].Y = cy;
            var used = new HashSet<int>();
            for (int k = 0; k + 2 < keep.Length; k += 3)
            {
                int kind = (int)keep[k];
                for (int i = 1; i < 16; i++)
                {
                    if (used.Contains(i) || m.Balls[i].Kind != kind) continue;
                    used.Add(i); m.Balls[i].Potted = false; m.Balls[i].X = keep[k + 1]; m.Balls[i].Y = keep[k + 2]; break;
                }
            }
            return m;
        }

        static double AngleTo(double ax, double ay, double bx, double by) { return Math.Atan2(by - ay, bx - ax) * 180 / Math.PI; }

        // Aim angle that sends object ball (ox, oy) toward (tx, ty) with a cue at (cx, cy).
        static double GhostAngle(double cx, double cy, double ox, double oy, double tx, double ty, double r)
        {
            double dx = tx - ox, dy = ty - oy, d = Math.Sqrt(dx * dx + dy * dy);
            double gx = ox - dx / d * r, gy = oy - dy / d * r;
            return AngleTo(cx, cy, gx, gy);
        }

        public static int Run()
        {
            // ---- rack ----
            var rack = PoolRefMatch.Rack();
            Check(rack.Length == 16 && rack[0].Kind == PoolRefBall.Cue, "Rack size / cue ball wrong.");
            int red = 0, blue = 0, black = 0;
            foreach (var b in rack) { if (b.Kind == 1) red++; if (b.Kind == 2) blue++; if (b.Kind == 3) black++; }
            Check(red == 7 && blue == 7 && black == 1, "Rack must hold 7 red, 7 blue and the black.");
            Check(rack[5].Kind == PoolRefBall.Black && Near(rack[5].X, 0, 1e-9) && Near(rack[5].Y, 10.67, 1e-9), "Black must sit at rack position 5.");
            Check(Near(rack[0].Y, -8.864, 1e-9), "Cue ball spot wrong.");
            Check(rack[11].Kind != rack[15].Kind, "Back corners should differ in colour.");
            for (int i = 0; i < 16; i++)
            {
                Check(Math.Abs(rack[i].X) < PoolRefTable.FaceX - rack[i].R && Math.Abs(rack[i].Y) < PoolRefTable.FaceY - rack[i].R, "Rack ball outside the cushions.");
                for (int k = i + 1; k < 16; k++)
                {
                    double dx = rack[i].X - rack[k].X, dy = rack[i].Y - rack[k].Y;
                    Check(Math.Sqrt(dx * dx + dy * dy) >= rack[i].R + rack[k].R - 1e-6 || (rack[i].Kind == 3 || rack[k].Kind == 3), "Rack balls overlap.");
                }
            }
            Check(PoolRefTable.Cushions.Length == 18, "Cushion capsule count changed.");

            // ---- drag: a free ball loses one unit of speed per unit travelled ----
            var free = new PoolRefSim(new[] { Ball(0, 0, -6, 0, 5) });
            free.RunToRest(5000);
            Check(Near(free.Balls[0].Y - (-6), 5, .15), "A speed-5 ball should roll about 5 units.");
            Check(!free.Moving && free.Balls[0].VX == 0 && free.Balls[0].VY == 0, "Ball did not stop.");
            var stepOnce = new PoolRefSim(new[] { Ball(0, 0, 0, 10, 0) });
            stepOnce.Step();
            Check(Near(stepOnce.Balls[0].VX, 10 / 1.02, 1e-9), "Linear drag per 0.02 s step must be 1/(1+0.02).");
            Check(Near(stepOnce.Shot.Time, .02, 1e-12), "Step time wrong.");
            Check(PoolRefMatch.SpeedForDrag(.5) == 0 && Near(PoolRefMatch.SpeedForDrag(2), 20, 1e-9) && PoolRefMatch.SpeedForDrag(9) == 40, "Drag-to-speed mapping wrong.");

            // ---- cushion: 0.775 restitution ----
            var wall = new PoolRefSim(new[] { Ball(0, 0, -5, 12, 0) });
            double before = 0;
            for (int i = 0; i < 400; i++) { double vx = wall.Balls[0].VX; wall.Step(); if (wall.Balls[0].VX < 0) { before = vx; break; } }
            Check(wall.Balls[0].VX < 0 && wall.Shot.CushionHits == 1, "Ball did not bounce off the right cushion.");
            Check(Near(-wall.Balls[0].VX, before / 1.02 * .775, .35), "Cushion restitution should be about 0.775.");
            Check(wall.Balls[0].X <= PoolRefTable.FaceX - PoolRefTable.BallR + 1e-6, "Ball inside the cushion.");
            var slowWall = new PoolRefSim(new[] { Ball(0, PoolRefTable.FaceX - PoolRefTable.BallR - .05, -5, .8, 0) });
            for (int i = 0; i < 10; i++) slowWall.Step();
            Check(slowWall.Balls[0].VX <= 0 && slowWall.Balls[0].VX > -.01, "Contact below the 1.0 velocity threshold must not bounce.");

            // ---- ball-ball: equal masses exchange velocity ----
            var pair = new PoolRefSim(new[] { Ball(0, 0, -5, 0, 8), Ball(1, 0, -2, 0, 0) });
            for (int i = 0; i < 40 && pair.Shot.BallHits == 0; i++) pair.Step();
            Check(pair.Shot.BallHits == 1 && pair.Shot.FirstHit == 1, "First hit not recorded.");
            Check(Math.Abs(pair.Balls[0].VY) < .05 && pair.Balls[1].VY > 5, "Head-on hit should stop the cue ball.");
            var glance = new PoolRefSim(new[] { Ball(0, 0, -5, 0, 8), Ball(2, .7, -2, 0, 0) });
            for (int i = 0; i < 40 && glance.Shot.BallHits == 0; i++) glance.Step();
            double dot = glance.Balls[0].VX * glance.Balls[1].VX + glance.Balls[0].VY * glance.Balls[1].VY;
            Check(Near(dot, 0, .05) && glance.Balls[1].VX > 0 && glance.Balls[0].VX < 0, "Cut shot: paths should leave at 90 degrees.");
            var soft = new PoolRefSim(new[] { Ball(0, 0, -5, 0, .9), Ball(1, 0, -3.98, 0, 0) });
            for (int i = 0; i < 20 && soft.Shot.BallHits == 0; i++) soft.Step();
            Check(soft.Shot.BallHits == 1 && Near(soft.Balls[0].VY, soft.Balls[1].VY, .02), "Slow contact must be inelastic (threshold 1.0).");

            // ---- pockets ----
            var corner = new PoolRefSim(new[] { Ball(1, 0, 6, 0, 0) });
            // Aim at the pocket mouth (a straight line at the pocket centre clips the jaw).
            double ca = Math.Atan2(16.66 - 6, 7.825);
            corner.Balls[0].VX = Math.Cos(ca) * 20; corner.Balls[0].VY = Math.Sin(ca) * 20;
            corner.RunToRest(5000);
            Check(corner.Balls[0].Potted && corner.Balls[0].Pocket == 1 && corner.Shot.Potted.Count == 1, "Ball aimed at the top-right corner not potted there.");
            var middle = new PoolRefSim(new[] { Ball(2, 0, 0, -15, 0) });
            middle.RunToRest(5000);
            Check(middle.Balls[0].Potted && middle.Balls[0].Pocket == 2, "Ball rolled straight at the left middle pocket not potted.");
            var along = new PoolRefSim(new[] { Ball(1, PoolRefTable.FaceX - PoolRefTable.BallR, -8, 0, 20) });
            along.RunToRest(5000);
            Check(!along.Balls[0].Potted || along.Balls[0].Pocket == 5 || along.Balls[0].Pocket == 3 || along.Balls[0].Pocket == 1, "Rail shot potted in an impossible pocket.");

            // ---- containment over many random shots ----
            var rng = new Random(11);
            int pottedTotal = 0;
            for (int s = 0; s < 60; s++)
            {
                var m = PoolRefMatch.New(s % 3, true, 0, s);
                var sim = m.Begin(rng.NextDouble() * 360, 6 + rng.NextDouble() * 14);
                sim.RunToRest(20000);
                foreach (var b in m.Balls)
                {
                    if (b.Potted) { pottedTotal++; continue; }
                    Check(Math.Abs(b.X) < PoolRefTable.RailX && Math.Abs(b.Y) < PoolRefTable.RailY, "Ball left the table.");
                    Check(Math.Abs(b.X) <= PoolRefTable.FaceX + .2 && Math.Abs(b.Y) <= PoolRefTable.FaceY + .2, "Ball at rest beyond a cushion face.");
                }
                for (int i = 0; i < 16; i++)
                    for (int k = i + 1; k < 16; k++)
                    {
                        var a = m.Balls[i]; var b = m.Balls[k];
                        if (a.Potted || b.Potted) continue;
                        double dx = a.X - b.X, dy = a.Y - b.Y;
                        Check(Math.Sqrt(dx * dx + dy * dy) > a.R + b.R - .03, "Balls at rest overlap.");
                    }
            }
            Check(pottedTotal > 0, "Random breaks never potted a ball.");

            // ---- rules ----
            var brk = PoolRefMatch.New(0, true, 0, 1);
            Check(!brk.Broken && brk.Current == 0 && brk.Score(0) == 0 && brk.Winner == -1, "Fresh match state wrong.");
            Check(brk.Difficulty >= .1f && brk.Difficulty <= .4f, "Easy difficulty outside 0.1-0.4.");
            brk.Shoot(90, 20);
            Check(brk.Broken && brk.Shots == 1, "Break not counted.");
            Check(brk.LastEvent != PoolRefMatch.EventFoulWrong, "Break must not be a wrong-ball foul.");

            // Setup() removes the other balls as potted, so scores start at 6 for a kept colour.
            // Pot own ball: shoot again.
            var pot = Setup(0, 4.4, 13.2, 1, 6.6, 15.4, 2, -5, -5);
            double ang = GhostAngle(4.4, 13.2, 6.6, 15.4, PoolRefTable.CornerX, PoolRefTable.CornerY, 2 * PoolRefTable.BallR);
            bool again = pot.Shoot(ang, 9);
            Check(again && pot.Current == 0 && pot.Score(0) == 7 && pot.LastEvent == PoolRefMatch.EventPotted, "Potting your colour should give another shot (" + again + " " + pot.Current + " " + pot.Score(0) + " " + pot.LastEvent + ").");
            // Miss: turn passes.
            var miss = Setup(0, 0, -5, 1, 0, 0, 2, -5, 10);
            again = miss.Shoot(90, 6);
            Check(!again && miss.Current == 1 && miss.LastEvent == PoolRefMatch.EventMiss, "A legal miss should pass the turn.");
            // Wrong ball first.
            var wrong = Setup(0, 0, -5, 2, 0, 0, 1, -6, 10);
            again = wrong.Shoot(90, 6);
            Check(!again && wrong.Current == 1 && wrong.LastEvent == PoolRefMatch.EventFoulWrong && !wrong.BallInHand, "Hitting the rival colour first is a foul.");
            // Nothing hit.
            var none = Setup(1, 0, -5, 1, 5, 5, 2, -5, 5);
            again = none.Shoot(270, 3);
            Check(!again && none.Current == 0 && none.LastEvent == PoolRefMatch.EventFoulNoHit, "Hitting nothing is a foul.");
            // Scratch: cue ball potted -> rival has ball in hand inside the head zone.
            var scratch = Setup(0, 6.6, 15.4, 1, -5, 0, 2, -6, 10);
            again = scratch.Shoot(AngleTo(6.6, 15.4, PoolRefTable.CornerX, PoolRefTable.CornerY), 8);
            Check(!again && scratch.Current == 1 && scratch.BallInHand && scratch.LastEvent == PoolRefMatch.EventScratch, "Scratch should pass the turn with ball in hand.");
            Check(!scratch.CueBall.Potted && PoolRefTable.InHeadZone(scratch.CueBall.X, scratch.CueBall.Y), "Cue ball not respawned in the head zone.");
            Check(!scratch.CanPlaceCue(0, 5) && scratch.CanPlaceCue(1, -11) && !scratch.CanPlaceCue(-6, 10), "Ball-in-hand zone check wrong.");
            Check(scratch.PlaceCue(1, -11) && Near(scratch.CueBall.X, 1, 1e-9), "Placing the cue ball failed.");
            // Black early loses.
            var early = Setup(0, 4.4, 13.2, 3, 6.6, 15.4, 1, -5, -5, 2, -6, 10);
            early.Shoot(GhostAngle(4.4, 13.2, 6.6, 15.4, PoolRefTable.CornerX, PoolRefTable.CornerY, PoolRefTable.BallR + PoolRefTable.BlackR), 9);
            Check(early.Over && early.Winner == 1 && early.LastEvent == PoolRefMatch.EventBlackEarly && early.Wins[1] == 1, "Black potted early must lose.");
            // Legal black after clearing wins.
            var win = Setup(0, 4.4, 13.2, 3, 6.6, 15.4, 2, -6, 10);
            Check(win.Cleared(0) && win.TargetKind(0) == PoolRefBall.Black, "Cleared group should target the black.");
            win.Shoot(GhostAngle(4.4, 13.2, 6.6, 15.4, PoolRefTable.CornerX, PoolRefTable.CornerY, PoolRefTable.BallR + PoolRefTable.BlackR), 9);
            Check(win.Over && win.Winner == 0 && win.LastEvent == PoolRefMatch.EventWin && win.Wins[0] == 1, "Legal black should win.");
            bool threw = false; try { win.Shoot(90, 5); } catch (InvalidOperationException) { threw = true; }
            Check(threw, "Shooting after the match ended must throw.");
            // After clearing, hitting your old colour... (none left) - hitting the rival first is a foul.
            var clearedWrong = Setup(0, 0, -5, 2, 0, 0, 3, -6, 10);
            clearedWrong.Shoot(90, 6);
            Check(clearedWrong.LastEvent == PoolRefMatch.EventFoulWrong, "With the group cleared the black must be hit first.");
            // Rematch alternates the breaker and keeps wins.
            var re = win.Rematch();
            Check(re.First == 1 && re.Current == 1 && re.Wins[0] == 1 && !re.Over && !re.Broken, "Rematch state wrong.");

            // ---- bot ----
            for (int t = 0; t < PoolRefMatch.Tiers; t++)
                for (int s = 0; s < 10; s++)
                {
                    var m = PoolRefMatch.New(t, true, 0, s * 13 + t);
                    Check(m.Difficulty >= PoolRefMatch.TierLow[t] && m.Difficulty <= PoolRefMatch.TierHigh[t], "Difficulty outside the tier interval.");
                    float d = m.ShotDifficulty();
                    Check(d >= 0 && d <= 1 && Math.Abs(d - m.Difficulty) <= m.Difficulty * .2f + 1e-4, "Shot difficulty variation beyond 20 %.");
                }
            var lead = Setup(1, 0, -5, 2, 0, 0);
            for (int i = 1; i < 16; i++) if (lead.Balls[i].Kind == 2) lead.Balls[i].Potted = false;
            Check(lead.Score(0) == 7 && lead.Score(1) == 0 && lead.ShotDifficulty() == 1f, "Extreme difficulty when the human leads by 5.");
            var cand = Setup(1, 0, -6, 2, 0, 6, 1, 5, 0);
            var list = cand.Candidates(1);
            Check(list.Count > 0, "Straight pot not found by the bot.");
            Check(cand.Evaluate(list[0], 1) > 0, "Best candidate should evaluate positively.");
            int[] success = new int[3];
            for (int t = 0; t < 3; t++)
                for (int s = 0; s < 24; s++)
                {
                    var m = PoolRefMatch.New(t, true, 1, 100 + s);
                    var keep = Setup(1, -1.5 + (s % 5) * .7, -4 - (s % 3), 2, (s % 2 == 0 ? 1 : -1) * (2 + (s % 4) * .8), 6 + (s % 3), 1, 6, -12);
                    m.Balls = keep.Balls; m.Broken = true; m.Current = 1;
                    PoolRefAim ideal;
                    var aim = m.PlanBot(out ideal);
                    Check(aim.Speed > 0 && aim.Speed <= PoolRefTable.MaxSpeed, "Bot speed out of range.");
                    if (m.Shoot(aim.Angle, aim.Speed) && m.Score(1) == 7) success[t]++;
                }
            Check(success[2] >= success[0] && success[2] >= 12, "Hard bot should pot easy balls reliably (" + success[0] + "/" + success[1] + "/" + success[2] + ").");
            var bih = Setup(1, 0, -9, 2, 0, 6, 1, 5, 0);
            bih.BallInHand = true; bih.PlaceCueForBot();
            Check(bih.CanPlaceCue(bih.CueBall.X, bih.CueBall.Y), "Bot placed the cue ball illegally.");
            var opening = PoolRefMatch.New(1, true, 1, 3); PoolRefAim openIdeal;
            var open = opening.PlanBot(out openIdeal);
            Check(Math.Abs(open.Angle - 90) < 6 && open.Speed > 30, "Bot break should be a hard shot up the table.");

            // ---- determinism ----
            var a1 = PoolRefMatch.New(1, true, 0, 42); var a2 = PoolRefMatch.New(1, true, 0, 42);
            a1.Shoot(88.5, 19); a2.Shoot(88.5, 19);
            for (int i = 0; i < 16; i++) Check(a1.Balls[i].X == a2.Balls[i].X && a1.Balls[i].Y == a2.Balls[i].Y && a1.Balls[i].Potted == a2.Balls[i].Potted, "Shots are not deterministic.");

            // ---- saves ----
            var sv = PoolRefMatch.FromSave(a1.ToSave());
            for (int i = 0; i < 16; i++) Check(Near(sv.Balls[i].X, a1.Balls[i].X, 1e-5) && sv.Balls[i].Potted == a1.Balls[i].Potted, "Save round trip lost a ball.");
            Check(sv.Current == a1.Current && sv.Broken && sv.Tier == 1 && sv.Shots == 1 && sv.LastEvent == a1.LastEvent, "Save round trip lost state.");
            Check(Rejects(() => PoolRefMatch.FromSave(null)), "Null save accepted.");
            var bad = a1.ToSave(); bad.version = 2; Check(Rejects(() => PoolRefMatch.FromSave(bad)), "Wrong version accepted.");
            var badTier = a1.ToSave(); badTier.tier = 3; Check(Rejects(() => PoolRefMatch.FromSave(badTier)), "Tier 3 accepted.");
            var badLen = a1.ToSave(); badLen.x = new float[3]; Check(Rejects(() => PoolRefMatch.FromSave(badLen)), "Short ball list accepted.");
            var badPos = a1.ToSave(); badPos.y[3] = float.NaN; Check(Rejects(() => PoolRefMatch.FromSave(badPos)), "NaN position accepted.");
            var friend = PoolRefMatch.FromSave(PoolRefMatch.New(0, false, 1, 9).ToSave());
            Check(!friend.VsBot && friend.Current == 1, "Friend match not restored.");
            Check(Rejects(() => PoolRefMatch.New(3, true, 0, 1)), "Tier 3 match created.");
            return Assertions;
        }
    }
}
'@
Add-Type -TypeDefinition ($source + "`n" + $checks)
$watch = [Diagnostics.Stopwatch]::StartNew()
$count = [PocketArcade.Tests.PoolRefChecks]::Run()
Write-Output ("PASS: {0} Pool reference model assertions in {1:N2} seconds. Independent rules and physics only, not original-app parity." -f $count, $watch.Elapsed.TotalSeconds)
