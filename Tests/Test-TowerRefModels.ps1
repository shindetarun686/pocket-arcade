$ErrorActionPreference = 'Stop'
# Compiles the Tower (139_TOWER) reference model with Windows PowerShell's
# C# 5 compiler and checks sliding, axis alternation, slicing, perfect
# placement, streak growth, misses, revive, speed curve and saves.
$projectRoot = Split-Path $PSScriptRoot -Parent
$source = Get-Content -Raw -LiteralPath (Join-Path $projectRoot 'Assets\Scripts\TowerRefModels.cs')
$checks = @'
namespace PocketArcade.Tests
{
    using System;
    using System.Collections.Generic;
    public static class TowerRefChecks
    {
        public static int Assertions;
        static void Check(bool value, string message) { Assertions++; if (!value) throw new Exception(message); }
        static bool Near(float a, float b) { return Math.Abs(a - b) < 1e-3f; }
        static bool Rejects(Action action) { try { action(); return false; } catch (ArgumentException) { return true; } }
        const float S = TowerRefBoard.DefaultSize;

        public static int Run()
        {
            // Fresh boards.
            for (int t = 0; t < TowerRefBoard.Tiers; t++)
            {
                var f = new TowerRefBoard(t, t + 1);
                Check(f.Height == 0 && f.Score == 0 && !f.IsOver && !f.Revived && f.PerfectStreak == 0, "Fresh state wrong for tier " + t);
                Check(Near(f.Top.W, S) && Near(f.Top.D, S) && Near(f.Top.X, 0) && Near(f.Top.Z, 0), "Base slab wrong.");
                Check(f.MoveOnX && Near(f.Position, -TowerRefBoard.MaxDistance) && f.Direction == 1, "First slab must come along X from -8.");
                Check(f.Palette == t + 1, "Palette not kept.");
            }
            Check(new TowerRefBoard(0, 7).Palette == 3 && new TowerRefBoard(0, -1).Palette == 3, "Palette not wrapped.");
            Check(Rejects(() => new TowerRefBoard(-1, 0)) && Rejects(() => new TowerRefBoard(3, 0)), "Bad tier accepted.");

            // Speed curve: base 8.1 + 0.8 per 10 slabs, tier factor, capped.
            var sp = new TowerRefBoard(1, 0);
            Check(Near(sp.Speed, 8.1f), "Medium base speed must be 8.1.");
            Check(new TowerRefBoard(0, 0).Speed < sp.Speed && new TowerRefBoard(2, 0).Speed > sp.Speed, "Tier speeds not ordered.");
            Check(new TowerRefBoard(0, 0).PerfectWindow > sp.PerfectWindow && new TowerRefBoard(2, 0).PerfectWindow < sp.PerfectWindow, "Perfect windows not ordered.");

            // Sliding: ping-pong between -8 and +8.
            var m = new TowerRefBoard(1, 0);
            m.Advance(1f);
            Check(Near(m.Position, -8 + 8.1f) && m.Direction == 1, "Advance moved wrongly.");
            m.Advance(1f);
            Check(m.Position <= TowerRefBoard.MaxDistance && m.Direction == -1, "Slab did not bounce at +8.");
            Check(Near(m.Position, 8 - (16.2f - 16)), "Bounce position wrong: " + m.Position);
            m.Advance(100f);
            Check(m.Position >= -8 && m.Position <= 8, "Long advance left the range.");
            m.SetPosition(20); Check(Near(m.Position, 8), "SetPosition not clamped.");
            m.SetPosition(-20); Check(Near(m.Position, -8), "SetPosition not clamped low.");

            // Perfect placement: snapped, no cut, axis switches to Z coming from +8.
            var b = new TowerRefBoard(1, 0);
            b.SetPosition(.1f);
            var r = b.Place();
            Check(r.Kind == TowerRefResult.Perfect && r.Lost == null && r.OnX, "Perfect not detected.");
            Check(Near(b.Top.X, 0) && Near(b.Top.W, S) && b.Height == 1 && b.Score == 1 && b.PerfectStreak == 1, "Perfect top wrong.");
            Check(!b.MoveOnX && Near(b.Position, 8) && b.Direction == -1, "Second slab must slide along Z from +8.");

            // Slice on Z: offset -2 keeps 4.4 centred at -1, the 2-wide piece falls at -4.2.
            b.SetPosition(-2f);
            r = b.Place();
            Check(r.Kind == TowerRefResult.Slice && !r.OnX && b.PerfectStreak == 0, "Slice not detected.");
            Check(Near(b.Top.D, S - 2) && Near(b.Top.Z, -1) && Near(b.Top.W, S) && Near(b.Top.X, 0), "Kept part wrong.");
            Check(Near(r.Lost.D, 2) && Near(r.Lost.Z, -(S / 2 + 1)) && Near(r.Lost.W, S), "Lost piece wrong.");
            Check(Near(r.Placed.D + r.Lost.D, S), "Slice does not add up.");
            Check(b.Score == 2 && b.Height == 2 && b.MoveOnX, "Score/axis after slice wrong.");

            // Slice on X with a positive offset.
            b.SetPosition(1.5f);
            r = b.Place();
            Check(Near(b.Top.W, S - 1.5f) && Near(b.Top.X, .75f) && Near(r.Lost.X, S / 2 + .75f) && Near(r.Lost.W, 1.5f), "Positive X slice wrong.");
            Check(Near(r.Lost.D, S - 2) && Near(r.Lost.Z, -1), "Lost piece must keep the other axis.");

            // Streak: bonus points from the 2nd perfect, growth from the 3rd, capped at full size.
            var g = new TowerRefBoard(1, 0);
            g.SetPosition(-1f); g.Place();                    // X slice: width 5.4
            g.SetPosition(0); g.Place();                      // Z perfect 1
            Check(g.PerfectStreak == 1 && g.Score == 2, "Streak 1 wrong.");
            g.SetPosition(0); r = g.Place();                  // X perfect 2
            Check(r.Points == 2 && g.Score == 4 && !r.Grew && Near(g.Top.W, S - 1), "Streak 2 bonus wrong.");
            g.SetPosition(0); r = g.Place();                  // Z perfect 3: D already full, no growth
            Check(r.Streak == 3 && !r.Grew && Near(g.Top.D, S), "Full-size axis must not grow.");
            g.SetPosition(0); r = g.Place();                  // X perfect 4: W grows 5.4 -> 5.9
            Check(r.Grew && Near(g.Top.W, S - 1 + TowerRefBoard.GrowStep), "Growth missing.");
            g.SetPosition(0); g.Place();
            g.SetPosition(0); r = g.Place();                  // X perfect 6: 5.9 -> 6.4 (cap)
            Check(Near(g.Top.W, S) && r.Grew, "Growth cap wrong.");
            g.SetPosition(0); g.Place();
            g.SetPosition(0); r = g.Place();
            Check(!r.Grew && Near(g.Top.W, S), "Grew past the full size.");
            Check(g.BestStreak == 8, "Best streak not tracked.");
            g.SetPosition(3); g.Place();
            Check(g.PerfectStreak == 0 && g.BestStreak == 8, "Slice must break the streak.");

            // Miss: game over, nothing added, Place refused afterwards.
            var x = new TowerRefBoard(2, 0);
            x.SetPosition(-8);
            r = x.Place();
            Check(r.Kind == TowerRefResult.Miss && x.IsOver && x.Height == 0 && r.Placed == null && Near(r.Lost.X, -8), "Miss not handled.");
            Check(x.Place() == null, "Placed after game over.");
            x.Advance(1); Check(Near(x.Position, -8), "Slab moved after game over.");

            // Revive once: full-size top, same axis again, second miss is final.
            Check(x.CanRevive && x.Revive() && !x.IsOver && x.Revived, "Revive failed.");
            Check(Near(x.Top.W, S) && Near(x.Top.D, S) && x.MoveOnX && Near(x.Position, -8), "Revive state wrong.");
            Check(!x.Revive(), "Revived while playing.");
            x.SetPosition(7); x.Place();
            Check(x.IsOver && !x.CanRevive && !x.Revive(), "Second revive allowed.");

            var y = new TowerRefBoard(1, 0);
            y.SetPosition(-3); y.Place();
            y.SetPosition(4); y.Place();                      // D 6.4 -> 2.4
            y.SetPosition(2.5f); r = y.Place();               // offset larger than width 3.4? no: X width 3.4 -> slice 0.9
            Check(r.Kind == TowerRefResult.Slice && Near(y.Top.W, .9f), "Narrow slice wrong.");
            y.SetPosition(-2.39f); r = y.Place();             // Z width 2.4, overlap .01 -> miss
            Check(r.Kind == TowerRefResult.Miss && y.IsOver, "Hair-thin overlap must miss.");
            Check(y.Revive() && Near(y.Top.W, S) && Near(y.Top.D, S) && !y.MoveOnX, "Revive must keep the Z axis.");

            // Colours and sky.
            Check(Near(TowerRefBoard.ColorPhase(0), 0) && Near(TowerRefBoard.ColorPhase(15), 1.5f) && Near(TowerRefBoard.ColorPhase(40), 0), "Colour phase wrong.");
            Check(TowerRefBoard.SkyIndex(9) == 0 && TowerRefBoard.SkyIndex(10) == 1 && TowerRefBoard.SkyIndex(20) == 0, "Sky index wrong.");
            var lv = new TowerRefBoard(1, 0);
            for (int i = 0; i < 25; i++) { lv.SetPosition(0); lv.Place(); }
            Check(lv.SpeedLevel == 2 && Near(lv.Speed, 8.1f + 1.6f), "Speed level wrong.");

            // Saves.
            var save = g.Save();
            var back = TowerRefBoard.FromSave(save);
            Check(back.Height == g.Height && back.Score == g.Score && back.Tier == g.Tier && back.Palette == g.Palette, "Round trip lost data.");
            Check(back.MoveOnX == g.MoveOnX && Near(back.Position, g.Position) && back.Direction == g.Direction && back.BestStreak == g.BestStreak, "Slider not restored.");
            for (int i = 0; i < g.Stacks.Count; i++)
                Check(Near(back.Stacks[i].X, g.Stacks[i].X) && Near(back.Stacks[i].W, g.Stacks[i].W) && Near(back.Stacks[i].D, g.Stacks[i].D) && Near(back.Stacks[i].Z, g.Stacks[i].Z), "Slab " + i + " not restored.");
            var over = TowerRefBoard.FromSave(x.Save());
            Check(over.IsOver && over.Revived && !over.CanRevive, "Over/revived flags not restored.");
            Check(Rejects(() => TowerRefBoard.FromSave(null)), "Null save accepted.");
            var bad = g.Save(); bad.version = 1; Check(Rejects(() => TowerRefBoard.FromSave(bad)), "Old version accepted.");
            bad = g.Save(); bad.w[1] = 9; Check(Rejects(() => TowerRefBoard.FromSave(bad)), "Oversized slab accepted.");
            bad = g.Save(); bad.d = new float[1]; Check(Rejects(() => TowerRefBoard.FromSave(bad)), "Ragged arrays accepted.");
            bad = g.Save(); bad.tier = 3; Check(Rejects(() => TowerRefBoard.FromSave(bad)), "Bad tier in save accepted.");
            bad = g.Save(); bad.direction = 0; Check(Rejects(() => TowerRefBoard.FromSave(bad)), "Bad direction accepted.");

            // Random play keeps invariants.
            for (int seed = 1; seed <= 60; seed++)
            {
                var p = new TowerRefBoard(seed % 3, seed);
                var random = new Random(seed); int last = 0, guard = 0;
                while (!p.IsOver && guard++ < 300)
                {
                    p.Advance((float)random.NextDouble() * .7f);
                    var prevTop = p.Top.Copy();
                    bool onX = p.MoveOnX;
                    var res = p.Place();
                    Check(res != null, "Place refused while playing.");
                    Check(p.Score >= last, "Score went down."); last = p.Score;
                    if (res.Kind == TowerRefResult.Miss) { Check(p.IsOver, "Miss without game over."); break; }
                    var t = p.Top;
                    Check(t.W > 0 && t.D > 0 && t.W <= S + 1e-3f && t.D <= S + 1e-3f, "Slab size out of range.");
                    if (res.Kind == TowerRefResult.Slice)
                    {
                        float before = onX ? prevTop.W : prevTop.D, after = onX ? t.W : t.D, lost = onX ? res.Lost.W : res.Lost.D;
                        Check(Math.Abs(before - after - lost) < 1e-3f && after < before, "Slice lost size.");
                        float lo = onX ? prevTop.X - prevTop.W / 2 : prevTop.Z - prevTop.D / 2, hi = onX ? prevTop.X + prevTop.W / 2 : prevTop.Z + prevTop.D / 2;
                        float c = onX ? t.X : t.Z, half = after / 2;
                        Check(c - half >= lo - 1e-3f && c + half <= hi + 1e-3f, "Kept part outside the slab below.");
                    }
                    Check(p.Position >= -8 && p.Position <= 8, "Slider out of range.");
                }
            }
            return Assertions;
        }
    }
}
'@
Add-Type -TypeDefinition ($source + "`n" + $checks)
$watch = [Diagnostics.Stopwatch]::StartNew()
$count = [PocketArcade.Tests.TowerRefChecks]::Run()
Write-Output ("PASS: {0} Tower reference model assertions in {1:N2} seconds. Independent rules only, not original-app parity." -f $count, $watch.Elapsed.TotalSeconds)
