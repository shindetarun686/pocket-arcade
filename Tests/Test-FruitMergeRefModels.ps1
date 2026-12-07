$ErrorActionPreference = 'Stop'
# Compiles the Fruit merge (95_WATERMELON) reference model with Windows
# PowerShell's C# 5 compiler and checks the APK-derived constants, the drop,
# gravity / floor / wall containment, stacking, equal-fruit merging and the
# chain to bigger fruit, scoring, the top line timer and game over, the
# preview queue per tier, undo, sweep, determinism and saves.
$projectRoot = Split-Path $PSScriptRoot -Parent
$source = Get-Content -Raw -LiteralPath (Join-Path $projectRoot 'Assets\Scripts\FruitMergeRefModels.cs')
$checks = @'
namespace PocketArcade.Tests
{
    using System;
    using System.Collections.Generic;
    public static class FruitMergeRefChecks
    {
        public static int Assertions;
        static void Check(bool value, string message) { Assertions++; if (!value) throw new Exception(message); }
        static bool Rejects(Action action) { try { action(); return false; } catch (ArgumentException) { return true; } }

        static void Inside(FruitMergeRefGame g, string label)
        {
            foreach (var f in g.Fruits)
            {
                Check(f.X - f.R > -2 && f.X + f.R < FruitMergeRefGame.Width + 2, label + ": fruit left the box sideways.");
                Check(f.Y - f.R > -2, label + ": fruit fell through the floor.");
                Check(!double.IsNaN(f.X) && !double.IsNaN(f.Y), label + ": NaN position.");
            }
        }

        static FruitMergeRefFruit Put(FruitMergeRefGame g, int kind, double x, double y)
        {
            var save = g.ToSave();
            var kinds = new List<int>(save.kinds); kinds.Add(kind);
            var xs = new List<float>(save.xs); xs.Add((float)x);
            var ys = new List<float>(save.ys); ys.Add((float)y);
            var vx = new List<float>(save.vxs); vx.Add(0);
            var vy = new List<float>(save.vys); vy.Add(0);
            var an = new List<float>(save.angles); an.Add(0);
            var to = new List<bool>(save.touched); to.Add(true);
            save.kinds = kinds.ToArray(); save.xs = xs.ToArray(); save.ys = ys.ToArray(); save.vxs = vx.ToArray(); save.vys = vy.ToArray(); save.angles = an.ToArray(); save.touched = to.ToArray();
            var h = FruitMergeRefGame.FromSave(save);
            g.Fruits.Clear(); g.Fruits.AddRange(h.Fruits);
            return g.Fruits[g.Fruits.Count - 1];
        }

        public static int Run()
        {
            // ---- constants from the APK prefab ----
            Check(FruitMergeRefGame.Kinds == 11 && FruitMergeRefGame.Sizes[0] == 52 && FruitMergeRefGame.Sizes[10] == 424, "Fruit sizes changed.");
            Check(FruitMergeRefGame.Width == 731 && FruitMergeRefGame.Height == 903, "Game area changed.");
            Check(FruitMergeRefGame.PreviewCount[0] == 3 && FruitMergeRefGame.PreviewCount[1] == 2 && FruitMergeRefGame.PreviewCount[2] == 1, "Preview counts changed.");
            Check(FruitMergeRefGame.LineFor(0) > FruitMergeRefGame.LineFor(1) && FruitMergeRefGame.LineFor(1) > FruitMergeRefGame.LineFor(2), "Easy must have the highest top line.");
            Check(FruitMergeRefGame.LineFor(0) < new FruitMergeRefGame(0, 1).BoxTop && FruitMergeRefGame.LineFor(2) > FruitMergeRefGame.Height * .95, "Top line must sit near the top of the arena.");
            for (int k = 1; k < 11; k++) Check(FruitMergeRefGame.Radius(k) > FruitMergeRefGame.Radius(k - 1), "Fruit sizes must grow.");
            Check(FruitMergeRefGame.PointsFor(1) == 3 && FruitMergeRefGame.PointsFor(10) == 66, "Points table changed.");
            Check(Rejects(() => new FruitMergeRefGame(3, 1)), "Tier 3 accepted.");

            // ---- new game ----
            for (int t = 0; t < 3; t++)
            {
                var g0 = new FruitMergeRefGame(t, 7);
                Check(g0.Queue.Count == FruitMergeRefGame.PreviewCount[t], "Preview queue length wrong for tier " + t);
                Check(g0.Current >= 0 && g0.Current <= 4, "Spawn fruit above the initial highest index.");
                Check(g0.Fruits.Count == 0 && g0.Score == 0 && !g0.Over && g0.CanDrop, "New game not empty.");
            }

            // ---- drop and settle on the floor ----
            var g = new FruitMergeRefGame(1, 11);
            g.SetAim(-500); Check(g.Aim == FruitMergeRefGame.Radius(g.Current), "Aim not clamped to the left wall.");
            g.SetAim(5000); Check(g.Aim == FruitMergeRefGame.Width - FruitMergeRefGame.Radius(g.Current), "Aim not clamped to the right wall.");
            g.SetAim(200);
            int firstKind = g.Current, nextKind = g.Queue[0];
            var dropped = g.Drop();
            Check(dropped != null && dropped.Kind == firstKind && Math.Abs(dropped.X - 200) < 1e-6, "Drop did not release the fruit in hand.");
            Check(g.Current == nextKind && g.Queue.Count == 2, "Preview did not advance.");
            Check(!g.CanDrop && g.Drop() == null, "Drop cooldown ignored.");
            Check(dropped.VY < 0 && dropped.Y > g.Line, "Fruit must start above the line moving down.");
            g.Settle(6);
            Check(Math.Abs(dropped.Y - dropped.R) < 3, "Fruit did not rest on the floor: y=" + dropped.Y);
            Check(Math.Abs(dropped.VX) < 5 && Math.Abs(dropped.VY) < 5, "Fruit still moving after settling.");
            Check(g.CanDrop, "Cooldown never ended.");
            Inside(g, "single");

            // ---- free fall follows the APK gravity ----
            var fall = new FruitMergeRefGame(0, 3);
            var ff = fall.Drop(); double y0 = ff.Y, v0 = ff.VY;
            fall.Advance(.2);
            double expected = y0 + v0 * .2 - .5 * FruitMergeRefGame.Gravity * .04;
            Check(Math.Abs(ff.Y - expected) < 25, "Free fall does not follow gravity: " + ff.Y + " vs " + expected);

            // ---- two equal fruit merge into the next kind ----
            var m = new FruitMergeRefGame(2, 5);
            Put(m, 2, 200, FruitMergeRefGame.Radius(2));
            Put(m, 2, 200 + FruitMergeRefGame.Radius(2) * 2 - 2, FruitMergeRefGame.Radius(2));
            m.Advance(.04);
            Check(m.Fruits.Count == 1 && m.Fruits[0].Kind == 3, "Touching equal fruit did not merge.");
            Check(m.Score == FruitMergeRefGame.PointsFor(3) && m.Events.Count == 1 && m.Events[0].Kind == 3, "Merge score/event wrong.");
            Check(m.Highest == 3, "Highest fruit not tracked.");
            m.Settle(4); Inside(m, "merge");

            // ---- unequal fruit stack instead ----
            var s = new FruitMergeRefGame(0, 9);
            Put(s, 4, 365, FruitMergeRefGame.Radius(4));
            Put(s, 1, 365, FruitMergeRefGame.Radius(4) * 2 + FruitMergeRefGame.Radius(1) + 30);
            s.Settle(8);
            Check(s.Fruits.Count == 2 && s.Score == 0, "Unequal fruit merged.");
            Inside(s, "stack");
            var top = s.Fruits[0].Kind == 1 ? s.Fruits[0] : s.Fruits[1];
            Check(top.Y > FruitMergeRefGame.Radius(1) + 1 || Math.Abs(top.X - 365) > 40, "Small fruit sank into the big one.");

            // ---- chain: merge result meets another equal fruit ----
            var c = new FruitMergeRefGame(0, 2);
            double r1 = FruitMergeRefGame.Radius(1), r2 = FruitMergeRefGame.Radius(2);
            Put(c, 2, 200, r2);
            Put(c, 1, 200 - r1 + 1, 2 * r2 + r1 + 20);
            Put(c, 1, 200 + r1 - 1, 2 * r2 + r1 + 20);
            c.Settle(5);
            Check(c.Fruits.Count == 1 && c.Fruits[0].Kind == 3, "Chain merge did not happen: " + c.Fruits.Count);
            Check(c.Events.Count == 2 && c.Score == FruitMergeRefGame.PointsFor(2) + FruitMergeRefGame.PointsFor(3), "Chain score wrong.");

            // ---- two watermelons vanish ----
            var w = new FruitMergeRefGame(0, 4);
            double rw = FruitMergeRefGame.Radius(10);
            Put(w, 10, rw, rw); Put(w, 10, FruitMergeRefGame.Width - rw, rw + 3);
            w.Fruits[1].VX = -900;
            w.Settle(3);
            Check(w.Fruits.Count == 0 && w.Watermelons == 1 && w.Events.Count == 1 && w.Events[0].Kind == 11, "Watermelon pair did not vanish.");

            // ---- many drops stay contained and deterministic ----
            var a1 = new FruitMergeRefGame(1, 42); var a2 = new FruitMergeRefGame(1, 42);
            double[] aims = { 120, 600, 365, 250, 480, 365, 90, 640, 300, 420, 200, 520 };
            for (int i = 0; i < aims.Length; i++)
            {
                a1.SetAim(aims[i]); a2.SetAim(aims[i]);
                a1.Drop(); a2.Drop(); a1.Advance(.9); a2.Advance(.9);
                Inside(a1, "drops " + i);
            }
            Check(a1.Score == a2.Score && a1.Fruits.Count == a2.Fruits.Count, "Simulation not deterministic.");
            for (int i = 0; i < a1.Fruits.Count; i++) Check(a1.Fruits[i].X == a2.Fruits[i].X && a1.Fruits[i].Y == a2.Fruits[i].Y, "Positions not deterministic.");
            Check(a1.Score > 0, "No merge happened in twelve drops.");

            // ---- top line timer and game over ----
            var o = new FruitMergeRefGame(2, 8);
            // a balanced column of big fruit reaching above the line
            double cx = FruitMergeRefGame.Width / 2, r10 = FruitMergeRefGame.Radius(10), r9 = FruitMergeRefGame.Radius(9), r8 = FruitMergeRefGame.Radius(8);
            Put(o, 10, cx, r10); Put(o, 9, cx, 2 * r10 + r9); Put(o, 8, cx, 2 * r10 + 2 * r9 + r8);
            o.Advance(1.0);
            Check(!o.Over && o.Warning > .3, "Top line warning missing or game over too early: " + o.Warning);
            o.Advance(1.5);
            Check(o.Over, "Fruit above the line for 2.5 s did not end the game.");
            Check(!o.CanDrop && o.Drop() == null, "Drop allowed after game over.");
            var calm = new FruitMergeRefGame(0, 8);
            Put(calm, 3, 300, FruitMergeRefGame.Radius(3));
            calm.Advance(3);
            Check(!calm.Over && calm.Warning == 0, "Low fruit triggered the top line.");

            // ---- undo ----
            var u = new FruitMergeRefGame(0, 21);
            u.SetAim(300); int kindBefore = u.Current; u.Drop(); u.Advance(1);
            Check(u.CanUndo && u.UndosLeft == 3, "Undo not offered.");
            Check(u.Undo(), "Undo failed.");
            Check(u.Fruits.Count == 0 && u.Current == kindBefore && u.UndosLeft == 2 && u.Drops == 0, "Undo did not restore the board.");
            Check(!u.CanUndo, "Undo without history.");

            // ---- sweep ----
            var sw = new FruitMergeRefGame(0, 33);
            Put(sw, 0, 100, 30); Put(sw, 1, 300, 40); Put(sw, 9, 600, FruitMergeRefGame.Radius(9));
            Check(sw.CanSweep, "Sweep not offered.");
            var gone = sw.Sweep();
            Check(gone.Count == 2 && sw.Fruits.Count == 1 && sw.Fruits[0].Kind == 9 && sw.SweepsLeft == 0 && !sw.CanSweep, "Sweep removed the wrong fruit.");
            Check(sw.Undo() && sw.Fruits.Count == 3 && sw.SweepsLeft == 0, "Undo must not refund the sweep.");

            // ---- saves ----
            var sv = FruitMergeRefGame.FromSave(a1.ToSave());
            Check(sv.Score == a1.Score && sv.Fruits.Count == a1.Fruits.Count && sv.Current == a1.Current && sv.Queue.Count == a1.Queue.Count, "Save round trip lost state.");
            for (int i = 0; i < sv.Fruits.Count; i++) Check(Math.Abs(sv.Fruits[i].X - a1.Fruits[i].X) < 1e-3 && sv.Fruits[i].Kind == a1.Fruits[i].Kind, "Save lost a fruit.");
            sv.SetAim(365); a1.SetAim(365);
            Check(sv.Drop().Kind == a1.Drop().Kind && sv.Current == a1.Current, "Random stream not restored.");
            Check(Rejects(() => FruitMergeRefGame.FromSave(null)), "Null save accepted.");
            var bad = a1.ToSave(); bad.version = 2; Check(Rejects(() => FruitMergeRefGame.FromSave(bad)), "Wrong version accepted.");
            var badTier = a1.ToSave(); badTier.tier = 4; Check(Rejects(() => FruitMergeRefGame.FromSave(badTier)), "Bad tier accepted.");
            var badKind = a1.ToSave(); if (badKind.kinds.Length > 0) { badKind.kinds[0] = 11; Check(Rejects(() => FruitMergeRefGame.FromSave(badKind)), "Bad kind accepted."); }
            var badLen = a1.ToSave(); badLen.xs = new float[0]; if (badLen.kinds.Length > 0) Check(Rejects(() => FruitMergeRefGame.FromSave(badLen)), "Short list accepted.");
            var badQueue = a1.ToSave(); badQueue.queue = new int[5]; Check(Rejects(() => FruitMergeRefGame.FromSave(badQueue)), "Wrong queue length accepted.");
            var badNan = a1.ToSave(); if (badNan.kinds.Length > 0) { badNan.ys[0] = float.NaN; Check(Rejects(() => FruitMergeRefGame.FromSave(badNan)), "NaN accepted."); }
            return Assertions;
        }
    }
}
'@
Add-Type -TypeDefinition ($source + "`n" + $checks)
$watch = [Diagnostics.Stopwatch]::StartNew()
$count = [PocketArcade.Tests.FruitMergeRefChecks]::Run()
Write-Output ("PASS: {0} Fruit merge reference model assertions in {1:N2} seconds. Independent rules and physics only, not original-app parity." -f $count, $watch.Elapsed.TotalSeconds)
