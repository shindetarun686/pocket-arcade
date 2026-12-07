$ErrorActionPreference = 'Stop'
# Compiles the Snake (79_SNAKE2) reference model with Windows PowerShell's
# C# 5 compiler and checks tier settings, start state, turning and the turn
# queue, taps, movement, eating and growth, food placement, wall and body
# crashes, the moving-tail exception and saves.
$projectRoot = Split-Path $PSScriptRoot -Parent
$source = Get-Content -Raw -LiteralPath (Join-Path $projectRoot 'Assets\Scripts\SnakeRefModels.cs')
$checks = @'
namespace PocketArcade.Tests
{
    using System;
    using System.Collections.Generic;
    public static class SnakeRefChecks
    {
        public static int Assertions;
        static void Check(bool value, string message) { Assertions++; if (!value) throw new Exception(message); }
        static bool Rejects(Action action) { try { action(); return false; } catch (ArgumentException) { return true; } }

        static void Invariants(SnakeRefBoard b)
        {
            var seen = new HashSet<int>();
            foreach (int c in b.Body) Check(c >= 0 && c < b.Width * b.Height && seen.Add(c), "Body cell invalid or repeated.");
            for (int i = 1; i < b.Body.Count; i++)
            {
                int a = b.Body[i - 1], c = b.Body[i];
                Check(Math.Abs(a % b.Width - c % b.Width) + Math.Abs(a / b.Width - c / b.Width) == 1, "Body has a gap.");
            }
            foreach (int f in b.Food) Check(f >= 0 && f < b.Width * b.Height && !seen.Contains(f), "Food on the snake.");
            Check(new HashSet<int>(b.Food).Count == b.Food.Count, "Food repeated.");
        }

        public static int Run()
        {
            // Tier settings (serialized SnakeGame values) and start state.
            float[] speeds = { 5f, 7.5f, 10f }; int[] foods = { 3, 2, 2 }; int[] cols = { 14, 17, 17 }; int[] rows = { 21, 25, 25 };
            for (int t = 0; t < 3; t++)
            {
                var b = new SnakeRefBoard(t, 99);
                Check(b.MovesPerSecond == speeds[t] && Math.Abs(b.StepSeconds - 1f / speeds[t]) < 1e-6, "Speed wrong for tier " + t);
                Check(b.Food.Count == foods[t], "Food count wrong for tier " + t);
                Check(b.Width == cols[t] && b.Height == rows[t], "Grid size wrong for tier " + t);
                Check(b.Length == SnakeRefBoard.InitialSize && b.Direction == SnakeRefBoard.Right, "Start snake wrong.");
                Check(!b.Started && !b.Over && b.Score == 0, "Fresh state wrong.");
                Check(b.Head == (b.Height / 2) * b.Width + b.Width / 2 && b.Body[3] == b.Head - 3, "Start position wrong.");
                Invariants(b);
                Check(b.Step() == SnakeRefBoard.StepResult.Idle && b.Head == (b.Height / 2) * b.Width + b.Width / 2, "Moved before the first input.");
            }
            Check(Rejects(() => new SnakeRefBoard(3, 1)) && Rejects(() => new SnakeRefBoard(-1, 1)), "Bad tier accepted.");

            // Turn queue: reverse and same direction ignored, at most three queued.
            var q = new SnakeRefBoard(1, 5);
            Check(!q.QueueTurn(SnakeRefBoard.Left) && q.Started, "Reverse accepted or swipe did not start the run.");
            Check(!q.QueueTurn(SnakeRefBoard.Right), "Same direction queued.");
            Check(q.QueueTurn(SnakeRefBoard.Up) && q.QueueTurn(SnakeRefBoard.Left) && q.QueueTurn(SnakeRefBoard.Down), "Legal turns refused.");
            Check(!q.QueueTurn(SnakeRefBoard.Right) && q.QueuedCount == 3, "Queue limit not applied.");
            Check(!q.QueueTurn(-1) && !q.QueueTurn(4), "Bad direction accepted.");
            int head = q.Head;
            q.Food.Clear();
            Check(q.Step() == SnakeRefBoard.StepResult.Moved && q.Head == head - q.Width && q.Direction == SnakeRefBoard.Up && q.LastTurn == SnakeRefBoard.Up, "Queued up-turn not applied.");
            Check(q.Step() == SnakeRefBoard.StepResult.Moved && q.Head == head - q.Width - 1, "Second queued turn not applied.");
            Check(q.Step() == SnakeRefBoard.StepResult.Moved && q.Head == head - 1 && q.QueuedCount == 0, "Third queued turn not applied.");
            Check(q.Length == SnakeRefBoard.InitialSize, "Length changed without food.");
            Invariants(q);

            // Taps turn at right angles toward the tap side.
            var tp = new SnakeRefBoard(0, 3);
            Check(tp.TapTurn(2, -3) && tp.PlannedDirection == SnakeRefBoard.Up, "Tap above did not turn up.");
            Check(tp.TapTurn(-1, 4) && tp.PlannedDirection == SnakeRefBoard.Left, "Tap left did not turn left.");
            var tp2 = new SnakeRefBoard(0, 3);
            Check(tp2.TapTurn(-5, 2) && tp2.PlannedDirection == SnakeRefBoard.Down, "Tap below did not turn down.");

            // Eating: +1 point, grows by two over the next steps, food refilled.
            var e = new SnakeRefBoard(1, 11); int W = e.Width;
            int h0 = 10 * W + 5;
            e.SetForTest(new[] { h0, h0 - 1, h0 - 2, h0 - 3 }, new[] { h0 + 1, 2 }, SnakeRefBoard.Right);
            Check(e.Step() == SnakeRefBoard.StepResult.Ate && e.Score == 1 && e.Eaten == 1 && e.LastEatenCell == h0 + 1, "Eating failed.");
            Check(e.Food.Count == SnakeRefBoard.TierFood[1] && !e.Food.Contains(h0 + 1), "Food not refilled.");
            Check(e.Length == 4 && e.PendingGrowth == 2, "Growth not pending.");
            e.Food.Clear(); e.Food.Add(0); e.Food.Add(1);
            e.Step(); Check(e.Length == 5 && e.Body[4] == h0 - 2, "First growth step wrong (tail must stay).");
            e.Step(); Check(e.Length == 6 && e.PendingGrowth == 0, "Second growth step wrong.");
            e.Step(); Check(e.Length == 6, "Snake grew too much.");
            Check(e.PreviousBody.Length == 6 && e.PreviousBody[0] == e.Body[1], "Previous body not kept for interpolation.");
            Invariants(e);

            // Wall crash.
            var w = new SnakeRefBoard(2, 7); int ww = w.Width;
            w.SetForTest(new[] { ww - 1, ww - 2, ww - 3, ww - 4 }, new[] { 5 * ww }, SnakeRefBoard.Right);
            Check(w.Step() == SnakeRefBoard.StepResult.Crashed && w.Over && w.LastCrashWall && w.LastCrashCell == ww - 1, "Wall crash missing.");
            Check(w.Step() == SnakeRefBoard.StepResult.Idle && !w.QueueTurn(SnakeRefBoard.Up), "Moves after crash.");
            var top = new SnakeRefBoard(0, 7);
            top.SetForTest(new[] { 3, 3 + top.Width, 3 + 2 * top.Width, 3 + 3 * top.Width }, new[] { 40 }, SnakeRefBoard.Up);
            Check(top.Step() == SnakeRefBoard.StepResult.Crashed && top.LastCrashWall, "Top wall crash missing.");

            // Body crash, and the moving tail cell is not a crash.
            var s = new SnakeRefBoard(1, 9); int sw = s.Width; int c = 8 * sw + 8;
            // Square loop: head at c, body c+1, c+1+W, c+W, c+W-1 ... turning down into own body.
            s.SetForTest(new[] { c, c + 1, c + 1 + sw, c + sw, c + sw - 1 }, new[] { 0 }, SnakeRefBoard.Left);
            Check(s.QueueTurn(SnakeRefBoard.Down), "Turn refused.");
            Check(s.Step() == SnakeRefBoard.StepResult.Crashed && !s.LastCrashWall && s.LastCrashCell == c + sw, "Body crash missing.");
            var t4 = new SnakeRefBoard(1, 9);
            t4.SetForTest(new[] { c, c + 1, c + 1 + sw, c + sw }, new[] { 0 }, SnakeRefBoard.Left);
            Check(t4.QueueTurn(SnakeRefBoard.Down) && t4.Step() == SnakeRefBoard.StepResult.Moved && t4.Head == c + sw, "Following the moving tail was treated as a crash.");
            Invariants(t4);

            // Food avoids edges in Easy most of the time; Hard may use edges.
            int edgeEasy = 0, totalEasy = 0;
            for (int seed = 1; seed <= 200; seed++)
            {
                var f = new SnakeRefBoard(0, (uint)seed);
                foreach (int cell in f.Food) { totalEasy++; if (f.IsEdge(cell)) edgeEasy++; }
            }
            Check(edgeEasy * 100 < totalEasy * 12, "Easy food not avoiding edges (" + edgeEasy + "/" + totalEasy + ").");

            // Saves round-trip; resumed runs wait for input; bad saves rejected.
            var sv = new SnakeRefBoard(1, 21); sv.QueueTurn(SnakeRefBoard.Up); sv.Step(); sv.Step();
            var data = sv.Save(); var back = SnakeRefBoard.FromSave(data);
            Check(back.Tier == 1 && back.Head == sv.Head && back.Length == sv.Length && back.Direction == sv.Direction && back.Score == sv.Score, "Save round-trip lost state.");
            Check(!back.Started && back.Food.Count == sv.Food.Count, "Resumed run should wait for input.");
            Check(Rejects(() => SnakeRefBoard.FromSave(null)), "Null save accepted.");
            var bad = sv.Save(); bad.version = 1; Check(Rejects(() => SnakeRefBoard.FromSave(bad)), "Old version accepted.");
            var gap = sv.Save(); gap.body = new[] { 0, 2 }; Check(Rejects(() => SnakeRefBoard.FromSave(gap)), "Body gap accepted.");
            var size = sv.Save(); size.width = 9; Check(Rejects(() => SnakeRefBoard.FromSave(size)), "Wrong size accepted.");

            // Random play keeps every invariant until the run ends.
            for (int seed = 1; seed <= 60; seed++)
            {
                var p = new SnakeRefBoard(seed % 3, (uint)(seed * 7919));
                var random = new Random(seed); int guard = 0, last = 0;
                p.Start();
                while (!p.Over && guard++ < 3000)
                {
                    if (random.Next(4) == 0) p.QueueTurn(random.Next(4));
                    var r = p.Step();
                    Check(r != SnakeRefBoard.StepResult.Idle, "Started run idled.");
                    Check(p.Score >= last, "Score went down."); last = p.Score;
                    if (!p.Over) Invariants(p);
                }
                Check(p.Over || guard >= 3000, "Loop ended unexpectedly.");
            }
            return Assertions;
        }
    }
}
'@
Add-Type -TypeDefinition ($source + "`n" + $checks)
$watch = [Diagnostics.Stopwatch]::StartNew()
$count = [PocketArcade.Tests.SnakeRefChecks]::Run()
Write-Output ("PASS: {0} Snake reference model assertions in {1:N2} seconds. Serialized speeds/food/growth; grid size and scoring inferred; not original-app parity." -f $count, $watch.Elapsed.TotalSeconds)
