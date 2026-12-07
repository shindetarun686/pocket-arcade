$ErrorActionPreference = 'Stop'
# Compiles the Animal Stack (128_ANIMALTOWER) reference model with Windows
# PowerShell's C# 5 compiler and checks the convex outlines, the rigid-body
# solver (resting on the platform, stacking, toppling off the edge), the
# turn flow and stability rule, the APK-derived settings, animal class
# weights per tier, the deviation bot and its tier noise, determinism and
# saves.
$projectRoot = Split-Path $PSScriptRoot -Parent
$source = Get-Content -Raw -LiteralPath (Join-Path $projectRoot 'Assets\Scripts\AnimalStackRefModels.cs')
$checks = @'
namespace PocketArcade.Tests
{
    using System;
    using System.Collections.Generic;
    public static class AnimalStackRefChecks
    {
        public static int Assertions;
        static void Check(bool value, string message) { Assertions++; if (!value) throw new Exception(message); }
        static bool Rejects(Action action) { try { action(); return false; } catch (ArgumentException) { return true; } }

        static void BotMove(AnimalStackRefMatch m, bool noisy)
        {
            double x, a; m.PlanBot(noisy, out x, out a);
            m.SetAngle(a); m.MoveTo(x); m.Drop(); m.Settle(25);
        }

        public static int Run()
        {
            // ---- outlines ----
            foreach (var an in AnimalStackRefMatch.Animals)
            {
                double area = 0, cx = 0, cy = 0, w0 = 1e9, w1 = -1e9;
                Check(an.PS.Length >= 1 && an.PS.Length == an.PL.Length && an.Tone.Length == an.PS.Length, an.Name + " part tables wrong.");
                for (int p = 0; p < an.PS.Length; p++)
                {
                    int s0 = an.PS[p], n = an.PL[p];
                    Check(n >= 3, an.Name + " part too small.");
                    for (int i = 0; i < n; i++)
                    {
                        int a = s0 + i, j = s0 + (i + 1) % n, k = s0 + (i + 2) % n;
                        double cr = (an.X[j] - an.X[a]) * (an.Y[k] - an.Y[j]) - (an.Y[j] - an.Y[a]) * (an.X[k] - an.X[j]);
                        Check(cr > 0, an.Name + " part not convex CCW.");
                        double c2 = an.X[a] * an.Y[j] - an.X[j] * an.Y[a]; area += c2; cx += (an.X[a] + an.X[j]) * c2; cy += (an.Y[a] + an.Y[j]) * c2;
                        w0 = Math.Min(w0, an.X[a]); w1 = Math.Max(w1, an.X[a]);
                    }
                }
                Check(area > 0 && Math.Abs(cx / (3 * area)) < 1e-6 && Math.Abs(cy / (3 * area)) < 1e-6, an.Name + " not centred on its centroid.");
                Check(w1 - w0 > .7 && w1 - w0 < 2.4, an.Name + " width outside the original 0.8-2.3 unit range: " + (w1 - w0));
            }
            int[] perClass = new int[3]; foreach (var an in AnimalStackRefMatch.Animals) perClass[an.Class]++;
            Check(perClass[0] >= 3 && perClass[1] >= 3 && perClass[2] >= 3, "Every animal class needs several animals.");
            Check(Rejects(() => new AnimalStackRefMatch(3, true, 0, 1)), "Tier 3 accepted.");

            // ---- APK settings ----
            Check(Math.Abs(AnimalStackRefWorld.Gravity + 9.81 * .38) < 1e-9, "Gravity scale changed.");
            Check(AnimalStackRefMatch.BotSettings[0, 3] == .3 && AnimalStackRefMatch.BotSettings[2, 0] == 2.5, "Bot settings changed.");
            Check(AnimalStackRefMatch.RemoveBigAt[1] == 50 && AnimalStackRefMatch.Rays == 61, "Settings changed.");

            // ---- aiming ----
            var m = new AnimalStackRefMatch(1, true, 0, 5);
            Check(m.State == AnimalStackRefMatch.Aiming && m.Turn == 0 && m.Current != null && !m.BotTurn, "Match does not start with the player aiming.");
            Check(Math.Abs(m.Current.MinY() - AnimalStackRefMatch.SpawnOffset) < 1e-6, "Animal not spawned one unit above the platform.");
            m.MoveTo(50); Check(m.Current.X <= AnimalStackRefMatch.ViewHalf && m.Current.WX[0] <= AnimalStackRefMatch.ViewHalf + 1e-9, "Animal left the screen.");
            double maxRight = 0; foreach (double x in m.Current.WX) maxRight = Math.Max(maxRight, x);
            Check(Math.Abs(maxRight - AnimalStackRefMatch.ViewHalf) < 1e-6, "Animal not stopped at the screen edge.");
            m.MoveTo(0);
            m.Rotate(); Check(m.TargetAngle == 30 && Math.Abs(m.Current.MinY() - AnimalStackRefMatch.SpawnOffset) < 1e-6, "Rotation did not turn 30 degrees above the stack.");
            for (int i = 0; i < 11; i++) m.Rotate();
            Check(m.TargetAngle == 0, "Twelve taps do not return to upright.");
            m.Step(); Check(m.State == AnimalStackRefMatch.Aiming && m.Current.Y > .9, "Animal fell before the drop.");

            // ---- drop onto the platform and hand over the turn ----
            int kind = m.Current.Kind;
            Check(m.Drop() && m.State == AnimalStackRefMatch.Falling, "Drop failed.");
            Check(m.Current.Mass == AnimalStackRefMatch.InitialMass, "Dropped animal not light.");
            var dropped = m.Current;
            m.Settle(25);
            Check(m.State == AnimalStackRefMatch.Aiming && m.Turn == 1 && m.BotTurn, "Turn not handed to the bot after a stable drop.");
            Check(Math.Abs(dropped.MinY()) < .05 && Math.Abs(dropped.X) < .3, "Animal did not rest on the platform: " + dropped.MinY() + " x " + dropped.X);
            Check(dropped.Mass == AnimalStackRefMatch.StableMass, "Mass not raised after settling.");
            Check(m.Score == (int)Math.Round(dropped.MaxY() * 10) && m.Score > 0, "Score is not height x 10.");
            Check(m.Current.Kind >= 0 && m.Current.MinY() > dropped.MaxY() + .9, "Next animal not spawned above the stack.");

            // ---- off the edge: the dropper loses ----
            var e = new AnimalStackRefMatch(0, false, 0, 3);
            e.Current.X = AnimalStackRefMatch.PlatformHalf + .6; e.Current.Update(); e.Drop(); e.Settle(25);
            Check(e.State == AnimalStackRefMatch.Over && e.Loser == 0 && e.Wins[1] == 1, "Animal off the platform did not lose the round.");
            var r = e.Rematch();
            Check(r.Turn == 1 && r.Wins[1] == 1 && r.State == AnimalStackRefMatch.Aiming && r.World.Bodies.Count == 2, "Rematch wrong.");

            // ---- a hanging drop on the very edge topples ----
            var edge = new AnimalStackRefMatch(0, false, 0, 11);
            edge.Current.X = AnimalStackRefMatch.PlatformHalf + edge.Current.HalfW * .7; edge.Current.Update(); edge.Drop(); edge.Settle(25);
            Check(edge.State == AnimalStackRefMatch.Over, "Animal mostly beyond the edge stayed up.");

            // ---- bot stacking stays up for several turns on every tier ----
            for (int t = 0; t < 3; t++)
            {
                var s = new AnimalStackRefMatch(t, true, 0, 40 + t);
                int turns = 0;
                for (; turns < 7 && s.State != AnimalStackRefMatch.Over; turns++) BotMove(s, false);
                Check(s.State != AnimalStackRefMatch.Over, "Ideal bot toppled the stack on tier " + t + " after " + turns + " drops (loser " + s.Loser + ").");
                Check(s.Drops == 7 && s.Score > 8, "Stack did not grow: " + s.Score);
                double top = s.StackTop();
                for (int i = 0; i < 100; i++) s.Step();
                Check(s.State == AnimalStackRefMatch.Aiming && s.StackTop() == top, "Stack not frozen while aiming.");
            }

            // ---- bot plan: centred on an empty platform, flat side down ----
            var bp = new AnimalStackRefMatch(2, true, 1, 8);
            double bx, ba; bp.PlanBot(false, out bx, out ba);
            Check(Math.Abs(bx) < 1.0, "Bot plan far from the centre on an empty platform: " + bx);
            double nx, na; bp.PlanBot(true, out nx, out na);
            Check(nx == bx && na == ba, "Hard bot has noise.");
            var easy = new AnimalStackRefMatch(0, true, 1, 8);
            bool varied = false; double ex0, ea0; easy.PlanBot(false, out ex0, out ea0);
            for (int i = 0; i < 20; i++) { double ex, ea; easy.PlanBot(true, out ex, out ea); if (Math.Abs(ex - ex0) > 1e-6 || ea != ea0) varied = true; Check(Math.Abs(ex - ex0) <= .3 + 1e-9, "Easy bot position noise above 0.3."); }
            Check(varied, "Easy bot never varies its move.");

            // ---- animal class weights per tier ----
            for (int t = 0; t < 3; t++)
            {
                var w = new AnimalStackRefMatch(t, true, 0, 123);
                int[] counts = new int[3]; int last = -1; bool repeat = false;
                for (int i = 0; i < 3000; i++) { int k = w.ChooseAnimal(); counts[AnimalStackRefMatch.Animals[k].Class]++; if (k == last) repeat = true; last = k; }
                double total = AnimalStackRefMatch.ClassWeights[t, 0] + AnimalStackRefMatch.ClassWeights[t, 1] + AnimalStackRefMatch.ClassWeights[t, 2];
                for (int c = 0; c < 3; c++) Check(Math.Abs(counts[c] / 3000.0 - AnimalStackRefMatch.ClassWeights[t, c] / total) < .04, "Class share off on tier " + t + " class " + c);
                Check(!repeat, "Same animal chosen twice in a row.");
            }

            // ---- determinism ----
            var d1 = new AnimalStackRefMatch(1, true, 0, 77); var d2 = new AnimalStackRefMatch(1, true, 0, 77);
            for (int i = 0; i < 4; i++) { BotMove(d1, true); BotMove(d2, true); }
            Check(d1.State == d2.State && d1.Score == d2.Score && d1.World.Bodies.Count == d2.World.Bodies.Count, "Not deterministic.");
            for (int i = 0; i < d1.World.Bodies.Count; i++) Check(d1.World.Bodies[i].X == d2.World.Bodies[i].X && d1.World.Bodies[i].A == d2.World.Bodies[i].A, "Bodies differ.");

            // ---- saves ----
            if (d1.State == AnimalStackRefMatch.Aiming)
            {
                var sv = AnimalStackRefMatch.FromSave(d1.ToSave());
                Check(sv.Turn == d1.Turn && sv.Current.Kind == d1.Current.Kind && sv.World.Bodies.Count == d1.World.Bodies.Count && sv.Wins[0] == d1.Wins[0], "Save round trip lost state.");
                Check(Math.Abs(sv.StackTop() - d1.StackTop()) < 1e-4, "Save moved the stack.");
                BotMove(sv, false);
                Check(sv.State != AnimalStackRefMatch.Over, "Restored stack fell over.");
            }
            var good = new AnimalStackRefMatch(0, false, 1, 2).ToSave();
            var fr = AnimalStackRefMatch.FromSave(good);
            Check(!fr.VsBot && fr.Turn == 1, "Friend match not restored.");
            Check(Rejects(() => AnimalStackRefMatch.FromSave(null)), "Null save accepted.");
            var bad = d1.ToSave(); bad.version = 5; Check(Rejects(() => AnimalStackRefMatch.FromSave(bad)), "Wrong version accepted.");
            var badKind = d1.ToSave(); badKind.current = 99; Check(Rejects(() => AnimalStackRefMatch.FromSave(badKind)), "Bad animal accepted.");
            var badLen = d1.ToSave(); badLen.xs = new float[0]; if (badLen.kinds.Length > 0) Check(Rejects(() => AnimalStackRefMatch.FromSave(badLen)), "Short list accepted.");
            var badPose = d1.ToSave(); if (badPose.kinds.Length > 0) { badPose.ys[0] = float.NaN; Check(Rejects(() => AnimalStackRefMatch.FromSave(badPose)), "NaN accepted."); }
            return Assertions;
        }
    }
}
'@
Add-Type -TypeDefinition ($source + "`n" + $checks)
$watch = [Diagnostics.Stopwatch]::StartNew()
$count = [PocketArcade.Tests.AnimalStackRefChecks]::Run()
Write-Output ("PASS: {0} Animal Stack reference model assertions in {1:N2} seconds. Independent rules and rigid-body physics only, not original-app parity." -f $count, $watch.Elapsed.TotalSeconds)
