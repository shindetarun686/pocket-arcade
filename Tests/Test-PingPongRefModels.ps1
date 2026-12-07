$ErrorActionPreference = 'Stop'
# Compiles the Ping Pong (1_PINGPONG) reference model with Windows
# PowerShell's C# 5 compiler and checks the serve, flight curve, legal and
# out landings, rebounds, racket contact, swipe power/spin, CPU tracking per
# tier, the extreme-difficulty rule, scoring to 7, serve order, friend mode,
# determinism and saves.
$projectRoot = Split-Path $PSScriptRoot -Parent
$source = Get-Content -Raw -LiteralPath (Join-Path $projectRoot 'Assets\Scripts\PingPongRefModels.cs')
$checks = @'
namespace PocketArcade.Tests
{
    using System;
    public static class PingPongRefChecks
    {
        public static int Assertions;
        static void Check(bool value, string message) { Assertions++; if (!value) throw new Exception(message); }
        static bool Near(float a, float b, float eps) { return Math.Abs(a - b) < eps; }
        static bool Rejects(Action action) { try { action(); return false; } catch (ArgumentException) { return true; } }

        // Plays one point with an assisted (never missing) south player.
        static void PerfectPoint(PingPongRefBoard b)
        {
            int points = b.PointsPlayed;
            for (int guard = 0; guard < 40000 && b.PointsPlayed == points && b.Phase != PingPongRefBoard.Over; guard++)
            {
                if (b.Assist(0)) b.AdvanceUntilHit(0, 400);
                else b.Tick();
            }
            b.AdvanceToNextPoint(200);
        }

        public static int Run()
        {
            // Fresh boards: serve from the south serve position, difficulty inside the tier interval.
            float[] lo = { .3f, .4f, .85f }, hi = { .5f, .6f, 1f };
            for (int t = 0; t < PingPongRefBoard.Tiers; t++)
                for (int s = 0; s < 20; s++)
                {
                    var f = new PingPongRefBoard(t, true, s * 7 + t);
                    Check(f.Phase == PingPongRefBoard.Serve && f.Server == 0 && f.Red == 0 && f.Blue == 0 && f.Winner == -1, "Fresh state wrong.");
                    Check(f.Difficulty >= lo[t] - 1e-4f && f.Difficulty <= hi[t] + 1e-4f, "Difficulty outside the tier interval: " + f.Difficulty);
                    Check(Near(f.Ball.X, 0, 1e-4f) && Near(f.Ball.H, 2, 1e-4f) && Near(f.Ball.Z, -8, 1e-4f), "Serve position wrong.");
                    Check(Near(f.RacketZ[0], -12, 1e-4f) && Near(f.RacketZ[1], 12, 1e-4f), "Rackets not at z -12 / +12.");
                }
            Check(PingPongRefBoard.Tiers == 3 && PingPongRefBoard.ScoreToWin == 7, "Tier count / score to win changed.");
            Check(Rejects(() => new PingPongRefBoard(-1, true, 0)) && Rejects(() => new PingPongRefBoard(3, true, 0)), "Bad tier accepted.");

            // Animation curve: Hermite 0 -> 1, monotonic, fast start.
            Check(PingPongRefBall.Ease(0) == 0 && PingPongRefBall.Ease(1) == 1, "Curve ends wrong.");
            Check(Near(PingPongRefBall.Ease(.5f), .6282f, 1e-3f), "Curve midpoint wrong: " + PingPongRefBall.Ease(.5f));
            float prev = 0;
            for (int i = 1; i <= 100; i++) { float v = PingPongRefBall.Ease(i / 100f); Check(v >= prev - 1e-5f, "Curve not monotonic."); prev = v; }

            // Ball: legal landing on the far half, out landing, rebound and floor.
            var ball = new PingPongRefBall(); ball.Hold(0, 2, -8); ball.Launch(1, 6, .9f, 0, 1);
            int ev = 0, ticks = 0; float maxH = 0;
            while (ev == 0 && ticks < 200) { ev = ball.Advance(PingPongRefBoard.Dt); ticks++; maxH = Math.Max(maxH, ball.H); }
            Check(ev == PingPongRefBall.Landed && ball.Bounced && Near(ball.X, 1, 1e-3f) && Near(ball.Z, 6, 1e-3f), "Legal landing not detected.");
            Check(ticks >= 53 && ticks <= 56, "Flight did not take 0.9 s: " + ticks);
            Check(maxH > 2.5f && maxH < 4.5f, "Arc height off: " + maxH);
            Check(ball.VZ > 0 && ball.VH > 0, "No rebound after the bounce.");
            int floor = 0; for (int i = 0; i < 400 && floor == 0; i++) { int e = ball.Advance(PingPongRefBoard.Dt); if (e == PingPongRefBall.Floor) floor = 1; }
            Check(floor == 1 && ball.Mode == PingPongRefBall.Resting && ball.Z > PingPongRefBoard.TableHalfLength, "Rebounding ball did not fall past the table end.");
            var wide = new PingPongRefBall(); wide.Hold(0, 2, -8); wide.Launch(8, 6, .9f, 0, 1);
            ev = 0; for (int i = 0; i < 200 && ev == 0; i++) ev = wide.Advance(PingPongRefBoard.Dt);
            Check(ev == PingPongRefBall.LandedOut && !wide.Bounced && wide.VH < 0, "Out landing not detected.");
            var spun = new PingPongRefBall(); spun.Hold(0, 2, -8); spun.Launch(0, 6, .9f, 1, 1);
            float maxX = 0; ev = 0; for (int i = 0; i < 200 && ev == 0; i++) { ev = spun.Advance(PingPongRefBoard.Dt); maxX = Math.Max(maxX, spun.X); }
            Check(maxX > 1 && Near(spun.X, 0, 1e-3f), "Spin must curve the flight but land on the target.");

            // Targets are clamped to the screen width and the player's half.
            var c = new PingPongRefBoard(1, true, 5);
            c.SetTarget(0, 50, 50); Check(Near(c.TargetX[0], 9.242f, 1e-3f) && Near(c.TargetZ[0], -6, 1e-3f), "South target not clamped.");
            c.SetTarget(0, -50, -50); Check(Near(c.TargetX[0], -9.242f, 1e-3f) && Near(c.TargetZ[0], -17, 1e-3f), "South target not clamped low.");
            c.SetTarget(1, 0, -3); Check(Near(c.TargetZ[1], 6, 1e-3f), "North target may not cross the net.");
            Check(Rejects(() => c.SetTarget(2, 0, 0)), "Bad player accepted.");

            // An idle player never serves; the racket at -12 cannot reach the ball at -8.
            var idle = new PingPongRefBoard(0, true, 9);
            idle.Advance(300);
            Check(idle.Phase == PingPongRefBoard.Serve && idle.Hits == 0, "Ball served without a racket contact.");

            // Assisted serve: one contact, flight north, legal bounce on the bot's half.
            var b = new PingPongRefBoard(1, true, 11);
            Check(b.Assist(0) && b.AdvanceUntilHit(0, 5), "Assisted serve failed.");
            Check(b.Phase == PingPongRefBoard.Flight && b.Hitter == 0 && b.Ball.Toward == 1 && b.Rally == 1 && b.Hits == 1, "Serve state wrong.");
            Check(Math.Abs(b.Ball.X1) <= PingPongRefBoard.TableHalfWidth && b.Ball.Z1 >= 4 && b.Ball.Z1 <= 7, "Assisted serve must land legally.");
            Check(!b.Assist(0), "Assist offered while the ball flies away.");
            for (int i = 0; i < 100 && b.Phase == PingPongRefBoard.Flight; i++) b.Tick();
            Check(b.Phase == PingPongRefBoard.Rebound && b.TableBounces == 1, "Serve did not bounce on the far half.");

            // Swipe: a forward swipe hits harder than a still racket; a sideways swipe adds spin.
            var still = new PingPongRefBoard(1, true, 12); still.Assist(0); still.AdvanceUntilHit(0, 5);
            var swing = new PingPongRefBoard(1, true, 12);
            swing.SetTarget(0, 0, -16); swing.Advance(20); swing.SetTarget(0, 0, -6);
            Check(swing.AdvanceUntilHit(0, 30), "Forward swipe did not reach the ball.");
            Check(swing.LastPower > still.LastPower + .2f && swing.Ball.Dur < still.Ball.Dur, "Forward swipe not stronger: " + swing.LastPower);
            var side = new PingPongRefBoard(1, true, 12);
            side.SetTarget(0, -4, -14); side.Advance(20); side.SetTarget(0, 3, -6);
            Check(side.AdvanceUntilHit(0, 30), "Diagonal swipe missed.");
            Check(side.LastSpin > .2f && side.LastDirection > 0, "Rightward swipe must spin and aim right.");

            // The bot returns a slow ball on every tier at least sometimes; with an assisted
            // (never missing) player every match is won and Hard gives longer rallies.
            double[] rally = new double[3];
            for (int t = 0; t < 3; t++)
            {
                int matches = 6, exchanges = 0, pointsTotal = 0;
                for (int m = 0; m < matches; m++)
                {
                    var g = new PingPongRefBoard(t, true, 100 + m * 13 + t);
                    int lastHits = 0;
                    for (int guard = 0; guard < 200 && g.Phase != PingPongRefBoard.Over; guard++)
                    {
                        lastHits = g.Hits;
                        PerfectPoint(g);
                        pointsTotal++;
                    }
                    Check(g.Phase == PingPongRefBoard.Over && g.Winner == 0 && g.Red == 7 && g.Blue == 0, "Assisted player lost a point on tier " + t + ": " + g.Red + "-" + g.Blue);
                    exchanges += g.Hits;
                }
                rally[t] = exchanges / (double)pointsTotal;
            }
            Check(rally[0] >= 1 && rally[2] > rally[0] && rally[2] > rally[1], "Rally length not ordered by tier: " + rally[0] + " / " + rally[1] + " / " + rally[2]);

            // A player who serves and then stands still loses every point; the loser serves.
            var lose = new PingPongRefBoard(2, true, 77);
            for (int guard = 0; guard < 40 && lose.Phase != PingPongRefBoard.Over; guard++)
            {
                Check(lose.Phase == PingPongRefBoard.Serve && lose.Server == 0, "Point loser must serve next.");
                lose.Assist(0); lose.AdvanceUntilHit(0, 5);
                lose.SetTarget(0, -9, -17);
                lose.AdvanceToNextPoint(600);
            }
            Check(lose.Phase == PingPongRefBoard.Over && lose.Blue == 7 && lose.Red == 0 && lose.Winner == 1, "Idle player did not lose 0-7.");
            lose.Advance(100); Check(lose.Blue == 7, "Score changed after the match.");

            // Bot serves after losing a point: it moves to the ball after the delay and serves.
            var bs = new PingPongRefBoard(0, true, 21);
            PerfectPoint(bs);
            Check(bs.Red == 1 && bs.Phase == PingPongRefBoard.Serve && bs.Server == 1 && Near(bs.Ball.Z, 8, 1e-3f), "Bot should serve from +8 after losing.");
            bs.Advance(30); Check(bs.Phase == PingPongRefBoard.Serve, "Bot served before its delay.");
            Check(bs.AdvanceUntilHit(1, 200) && bs.Ball.Toward == -1, "Bot did not serve.");

            // Extreme difficulty when the player leads by 3.
            var ex = new PingPongRefBoard(0, true, 31);
            ex.Red = 3; ex.Assist(0); ex.AdvanceUntilHit(0, 5);
            Check(Near(ex.ShotDifficulty, .75f, 1e-4f) && Near(PingPongRefBoard.ExtremeDifficulty(2), 1, 1e-4f), "Lead of 3 must switch the bot to extreme.");
            var nx = new PingPongRefBoard(0, true, 31);
            nx.Red = 2; nx.Assist(0); nx.AdvanceUntilHit(0, 5);
            Check(nx.ShotDifficulty < .7f, "Bot extreme without a lead of 3.");

            // Friend mode: both rackets human, the north racket only moves when told.
            var fr = new PingPongRefBoard(1, false, 41);
            Check(fr.IsHuman(1) && !fr.Assist(1), "Friend mode: blue is human but has nothing to hit yet.");
            fr.Assist(0); fr.AdvanceUntilHit(0, 5);
            fr.Advance(20);
            Check(Near(fr.RacketX[1], 0, 1e-4f) && Near(fr.RacketZ[1], 12, 1e-4f), "Friend racket moved by itself.");
            Check(fr.Assist(1) && fr.AdvanceUntilHit(1, 300) && fr.Ball.Toward == -1, "Blue could not return the ball.");

            // Determinism: same seed and inputs, same match.
            var d1 = new PingPongRefBoard(1, true, 555); var d2 = new PingPongRefBoard(1, true, 555);
            for (int i = 0; i < 5; i++) { PerfectPoint(d1); PerfectPoint(d2); }
            Check(d1.Red == d2.Red && d1.Blue == d2.Blue && d1.Hits == d2.Hits && d1.Difficulty == d2.Difficulty, "Same seed played differently.");

            // Saves: score, server, mode, tier and difficulty survive; the next point starts at the serve.
            var sv = new PingPongRefBoard(2, true, 66);
            PerfectPoint(sv); PerfectPoint(sv);
            var data = sv.Save();
            Check(data.version == 2 && data.tier == 2 && data.vsBot && data.red == sv.Red && data.blue == sv.Blue && !data.over, "Save fields wrong.");
            var back = PingPongRefBoard.FromSave(data);
            Check(back.Tier == 2 && back.VsBot && back.Red == sv.Red && back.Blue == sv.Blue && back.Server == sv.Server && back.Difficulty == sv.Difficulty, "Restore lost state.");
            Check(back.Phase == PingPongRefBoard.Serve && back.Seed == sv.Seed && back.Save().seed == data.seed, "Restore must start at the serve with the same seed.");
            data.over = true; data.red = 7;
            var done = PingPongRefBoard.FromSave(data);
            Check(done.Phase == PingPongRefBoard.Over && done.Winner == 0, "Finished match not restored as over.");
            var bad = sv.Save(); bad.version = 1; Check(Rejects(() => PingPongRefBoard.FromSave(bad)), "v1 save accepted.");
            Check(Rejects(() => PingPongRefBoard.FromSave(null)), "Null save accepted.");
            var neg = sv.Save(); neg.red = -1; Check(Rejects(() => PingPongRefBoard.FromSave(neg)), "Negative score accepted.");
            var tierBad = sv.Save(); tierBad.tier = 3; Check(Rejects(() => PingPongRefBoard.FromSave(tierBad)), "Bad tier save accepted.");
            var friendSave = new PingPongRefBoard(0, false, 3).Save(); Check(!PingPongRefBoard.FromSave(friendSave).VsBot, "Friend mode not restored.");
            return Assertions;
        }
    }
}
'@
Add-Type -TypeDefinition ($source + "`n" + $checks)
$watch = [Diagnostics.Stopwatch]::StartNew()
$count = [PocketArcade.Tests.PingPongRefChecks]::Run()
Write-Output ("PASS: {0} Ping Pong reference model assertions in {1:N2} seconds. Independent rules only, not original-app parity." -f $count, $watch.Elapsed.TotalSeconds)
