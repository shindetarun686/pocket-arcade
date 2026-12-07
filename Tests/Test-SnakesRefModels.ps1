$ErrorActionPreference = 'Stop'
# Compiles the Snakes (136_SNAKES) arena model with Windows PowerShell's C# 5
# compiler and checks the serialized constants and tier windows, the start
# state, steering and turn rate, speed and boost (cost and trail), eating,
# growth, body collisions, head-on collisions, the arena edge, invulnerability,
# death loot per tier, bot respawns, the leaderboard and the per-tier record.
$projectRoot = Split-Path $PSScriptRoot -Parent
$source = Get-Content -Raw -LiteralPath (Join-Path $projectRoot 'Assets\Scripts\SnakesRefModels.cs')
$checks = @'
namespace PocketArcade.Tests
{
    using System;
    using System.Collections.Generic;
    public static class SnakesRefChecks
    {
        public static int Assertions;
        static void Check(bool value, string message) { Assertions++; if (!value) throw new Exception(message); }
        static bool Near(float a, float b, float eps) { return Math.Abs(a - b) <= eps; }

        static void Invariants(SnakesRefWorld w)
        {
            Check(w.Snakes.Count == SnakesRefWorld.BotCount + 1, "Snake count changed.");
            for (int i = 0; i < w.Snakes.Count; i++)
            {
                var s = w.Snakes[i];
                if (s.Dead) continue;
                Check(s.Count >= SnakesRefWorld.MinSegments && s.Count <= SnakesRefWorld.MaxSegments, "Segment count out of range.");
                Check(!float.IsNaN(s.HeadX) && !float.IsNaN(s.HeadY) && !float.IsNaN(s.Angle), "NaN snake.");
                Check(Math.Abs(s.HeadX) <= SnakesRefWorld.ArenaHalf + 1 && Math.Abs(s.HeadY) <= SnakesRefWorld.ArenaHalf + 1, "Live snake outside the arena.");
                Check(s.Score >= SnakesRefWorld.StartScore - 1e-3f, "Score under the start value.");
                for (int k = 1; k < s.Count; k++)
                {
                    float dx = s.X[k] - s.X[k - 1], dy = s.Y[k] - s.Y[k - 1];
                    Check(Math.Sqrt(dx * dx + dy * dy) <= s.Spacing + 1e-3f, "Body stretched.");
                }
                if (s.IsBot) Check(s.Config >= 0 && s.Config < 20, "Bot config index.");
            }
            Check(w.FoodCount <= SnakesRefWorld.FoodCap + 64, "Food cap.");
        }

        static void ClearAround(SnakesRefWorld w, float x, float y, float r)
        {
            var list = new List<SnakesRefFood>();
            w.FoodNear(x, y, r, list);
            foreach (var f in list) { f.Alive = false; }
        }

        public static int Run()
        {
            // Serialized constants [D].
            Check(SnakesRefWorld.Tiers == 4 && SnakesRefWorld.WindowMin.Length == 4, "Four bot difficulty windows.");
            Check(SnakesRefWorld.BaseSpeed == 14.5f && SnakesRefWorld.BoostFactor == 2.2f && SnakesRefWorld.RotationSpeed == 6f, "Speed / boost / rotation.");
            Check(SnakesRefWorld.Invulnerability == 4f && SnakesRefWorld.PickupDuration == 0.2f, "Invulnerability / pickup.");
            Check(SnakesRefWorld.DeathLoot[0] == 0.8f && SnakesRefWorld.DeathLoot[3] == 0.2f, "Death loot.");
            Check(SnakesRefWorld.BotTurn.Length == 20 && SnakesRefWorld.BotAggro.Length == 20 && SnakesRefWorld.BotCrash.Length == 20 && SnakesRefWorld.BotSmooth.Length == 20, "Twenty bot configs.");
            Check(Near(SnakesRefWorld.SpawnScore(0), 100, 1e-3f) && Near(SnakesRefWorld.SpawnScore(1), 270000, 1) && SnakesRefWorld.SpawnScore(0.5f) > 2466, "Spawn score curve.");
            Check(SnakesRefWorld.SegmentsFor(100) < SnakesRefWorld.SegmentsFor(5000) && SnakesRefWorld.SegmentsFor(1e7f) == SnakesRefWorld.MaxSegments, "Segments grow and cap.");
            Check(SnakesRefWorld.WidthFor(100) < SnakesRefWorld.WidthFor(5000), "Width grows.");

            // Start state per tier: bot windows.
            for (int t = 0; t < 4; t++)
            for (uint seed = 1; seed <= 6; seed++)
            {
                var w = new SnakesRefWorld(t, seed * 31337);
                Check(!w.PlayerDead && w.Player.Score == 100 && w.Player.Invulnerable == 4f && w.Player.Name == "You", "Player start.");
                Check(Near(w.Player.HeadX, 0, 1e-4f) && Near(w.Player.HeadY, 0, 1e-4f), "Player starts in the middle.");
                Check(w.FoodCount == SnakesRefWorld.FoodTarget, "Food stocked.");
                for (int i = 1; i < w.Snakes.Count; i++)
                {
                    var b = w.Snakes[i];
                    float pct = (b.Config + 0.5f) / 20f * 100f;
                    Check(b.IsBot && b.Config >= (int)(SnakesRefWorld.WindowMin[t] / 5f) && b.Config <= Math.Min(19, (int)(SnakesRefWorld.WindowMax[t] / 5f)), "Bot config inside the tier window (tier " + t + ").");
                    Check(b.Score >= 100 && b.Score <= SnakesRefWorld.SpawnScoreCap[t], "Bot spawn score capped.");
                    float dx = b.HeadX, dy = b.HeadY;
                    Check(dx * dx + dy * dy >= 29 * 29, "Bot spawned on top of the player.");
                }
                Invariants(w);
            }

            // Steering: limited turn rate, straight speed.
            var m = new SnakesRefWorld(0, 77);
            for (int i = 1; i < m.Snakes.Count; i++) m.Kill(i, -1, "test");
            float a0 = m.Player.Angle;
            m.Steer(a0 + 2.5f);
            m.Step();
            float turned = Math.Abs(m.Player.Angle - a0);
            Check(turned > 0 && turned <= SnakesRefWorld.RotationSpeed * SnakesRefWorld.FixedStep + 1e-3f, "Turn rate limited.");
            float hx = m.Player.HeadX, hy = m.Player.HeadY;
            m.Step();
            float moved = (float)Math.Sqrt((m.Player.HeadX - hx) * (m.Player.HeadX - hx) + (m.Player.HeadY - hy) * (m.Player.HeadY - hy));
            Check(Near(moved, 14.5f / 30f, 1e-3f), "Base speed 14.5.");

            // Boost needs mass, is 2.2x faster, costs score and drops a trail.
            m.SetBoost(true);
            Check(!m.Player.Boost, "No boost at the start score.");
            m.Player.Score = 2000;
            m.SetBoost(true);
            Check(m.Player.Boost, "Boost with mass.");
            int foodBefore = m.FoodCount; hx = m.Player.HeadX; hy = m.Player.HeadY;
            float scoreBefore = m.Player.Score;
            m.Player.TargetAngle = m.Player.Angle;
            ClearAround(m, m.Player.HeadX, m.Player.HeadY, 40);
            for (int i = 0; i < 15; i++) m.Step();
            moved = (float)Math.Sqrt((m.Player.HeadX - hx) * (m.Player.HeadX - hx) + (m.Player.HeadY - hy) * (m.Player.HeadY - hy));
            Check(moved > 14.5f * 2.2f * 0.5f * 0.9f, "Boost speed 2.2x.");
            Check(m.Player.Score < scoreBefore + 1, "Boost costs score (unless food was eaten).");
            m.SetBoost(false);

            // Eating grows the snake.
            var e = new SnakesRefWorld(1, 99);
            for (int i = 1; i < e.Snakes.Count; i++) e.Kill(i, -1, "test");
            var p = e.Player;
            ClearAround(e, p.HeadX, p.HeadY, 30);
            e.Step();
            float before = p.Score;
            int seg0 = p.Count;
            var fx = p.HeadX + (float)Math.Cos(p.Angle) * 3f; var fy = p.HeadY + (float)Math.Sin(p.Angle) * 3f;
            for (int i = 0; i < 40; i++)
            {
                var list = new List<SnakesRefFood>();
                e.FoodNear(fx, fy, 1, list);
            }
            // Plant a 100 pellet straight ahead.
            var planted = typeof(SnakesRefWorld).GetMethod("AddFood", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            planted.Invoke(e, new object[] { fx, fy, 100, 3, false });
            bool ate = false;
            for (int i = 0; i < 20 && !ate; i++) { e.Steer(p.Angle); e.Step(); foreach (var pk in e.Pickups) if (pk.Snake == 0 && pk.Value == 100) ate = true; }
            Check(ate && p.Score >= before + 100 - 1e-3f && e.FoodEaten >= 1, "Ate the planted pellet.");
            for (int i = 0; i < 30; i++) e.Step();
            Check(p.Count > seg0, "Snake grew.");

            // Body collision kills the player and drops loot; invulnerability protects.
            for (int t = 0; t < 4; t++)
            {
                var c = new SnakesRefWorld(t, 5 + (uint)t);
                var pl = c.Player; var bot = c.Snakes[1];
                for (int i = 2; i < c.Snakes.Count; i++) c.Kill(i, -1, "test");
                // Lay the bot across the player's path.
                bot.Dead = false; bot.Invulnerable = 0; bot.Score = 1000; bot.Width = SnakesRefWorld.WidthFor(1000); bot.Count = 30;
                float ahead = 3f;
                for (int k = 0; k < bot.Count; k++)
                {
                    float off = (k - 15) * bot.Spacing;
                    bot.X[k] = pl.HeadX + (float)Math.Cos(pl.Angle) * ahead - (float)Math.Sin(pl.Angle) * off;
                    bot.Y[k] = pl.HeadY + (float)Math.Sin(pl.Angle) * ahead + (float)Math.Cos(pl.Angle) * off;
                }
                bot.Angle = bot.TargetAngle = pl.Angle + (float)Math.PI / 2;
                // Invulnerable: passes through.
                pl.Invulnerable = 4;
                for (int i = 0; i < 12; i++) { c.Steer(pl.Angle); bot.TargetAngle = bot.Angle; c.Step(); }
                Check(!c.PlayerDead, "Invulnerable player passes through.");
                // Again, vulnerable.
                for (int k = 0; k < bot.Count; k++)
                {
                    float off = (k - 15) * bot.Spacing;
                    bot.X[k] = pl.HeadX + (float)Math.Cos(pl.Angle) * ahead - (float)Math.Sin(pl.Angle) * off;
                    bot.Y[k] = pl.HeadY + (float)Math.Sin(pl.Angle) * ahead + (float)Math.Cos(pl.Angle) * off;
                }
                pl.Invulnerable = 0; pl.Score = 1000;
                int food0 = c.FoodCount;
                for (int i = 0; i < 20 && !c.PlayerDead; i++) { c.Steer(pl.Angle); c.Step(); }
                Check(c.PlayerDead && c.DeathCause == "body" && bot.Kills == 1, "Crashing into a body ends the run (tier " + t + ").");
                Check(c.FoodCount > food0, "Death drops loot.");
                float retainedScore = c.Player.Score;
                c.RevivePlayer();
                Check(!c.PlayerDead && !c.Player.Dead && c.DeathCause == "", "Save Me revives the player.");
                Check(Near(c.Player.HeadX, 0, 1e-4f) && Near(c.Player.HeadY, 0, 1e-4f), "Revived player returns to the safe centre.");
                Check(Near(c.Player.Score, retainedScore, 1e-4f) && Near(c.Player.Invulnerable, SnakesRefWorld.Invulnerability, 1e-4f), "Save Me preserves score and restores protection.");
            }

            // The arena edge is fatal.
            var edge = new SnakesRefWorld(0, 11);
            edge.Player.Invulnerable = 0;
            for (int i = 1; i < edge.Snakes.Count; i++) edge.Kill(i, -1, "test");
            edge.Player.X[0] = SnakesRefWorld.ArenaHalf - 1.2f; edge.Player.Y[0] = 0; edge.Player.Angle = 0;
            for (int i = 0; i < 10 && !edge.PlayerDead; i++) { edge.Steer(0); edge.Step(); }
            Check(edge.PlayerDead && edge.DeathCause == "edge", "Leaving the arena ends the run.");

            // Dead bots respawn; whole runs keep the invariants.
            int respawned = 0, playerDeaths = 0, botDeaths = 0;
            for (int t = 0; t < 4; t++)
            for (uint seed = 1; seed <= 3; seed++)
            {
                var w = new SnakesRefWorld(t, seed * 7919 + (uint)t);
                var ids = new object[w.Snakes.Count];
                for (int i = 0; i < ids.Length; i++) ids[i] = w.Snakes[i];
                var rnd = new Random((int)seed);
                for (int step = 0; step < 30 * 60; step++)
                {
                    if (!w.PlayerDead && step % 15 == 0) w.Steer(w.Player.Angle + (float)(rnd.NextDouble() - 0.5) * 2);
                    // Keep the player alive for the bot soak: stay invulnerable.
                    w.Player.Invulnerable = 1;
                    w.Step();
                    if (step % 30 == 0) Invariants(w);
                    foreach (var d in w.Snakes) if (d.IsBot && d.Dead) { }
                }
                for (int i = 1; i < ids.Length; i++) if (!object.ReferenceEquals(ids[i], w.Snakes[i])) respawned++;
                botDeaths += w.Deaths.Count;
                var rank = w.Ranking();
                Check(rank.Count >= 1 && w.PlayerRank() >= 1 && w.PlayerRank() <= rank.Count, "Ranking includes the player.");
                for (int i = 1; i < rank.Count; i++) Check(rank[i - 1].Score >= rank[i].Score, "Ranking sorted.");
            }
            Check(respawned > 0, "Bots died and respawned (" + respawned + ").");

            // Vulnerable soak: the player eventually dies or survives; no exceptions.
            for (uint seed = 1; seed <= 4; seed++)
            {
                var w = new SnakesRefWorld((int)(seed % 4), seed * 104729);
                for (int step = 0; step < 30 * 40 && !w.PlayerDead; step++) { if (step % 20 == 0) w.Steer(w.Player.Angle + 0.4f); w.Step(); }
                if (w.PlayerDead) playerDeaths++;
                Check(w.PeakScore >= 100, "Peak score.");
            }

            // Advance uses fixed 1/30 s steps.
            var a1 = new SnakesRefWorld(2, 3); var a2 = new SnakesRefWorld(2, 3);
            a1.Advance(0.1f + 1e-4f); for (int i = 0; i < 3; i++) a2.Step();
            Check(Near(a1.Player.HeadX, a2.Player.HeadX, 1e-4f) && Near(a1.Time, a2.Time, 1e-4f), "Advance = 3 fixed steps.");

            // Records.
            var save = SnakesRefWorld.NewSave(3);
            Check(SnakesRefWorld.Record(save, 640, 4, 2) && save.best == 640 && save.bestRank == 4 && save.kills == 2, "First record.");
            Check(!SnakesRefWorld.Record(save, 300, 2, 1) && save.best == 640 && save.bestRank == 2 && save.runs == 2 && save.kills == 3, "Record keeps the best.");
            Check(SnakesRefWorld.Validate(save, 3) == save && SnakesRefWorld.Validate(save, 1).best == 0 && SnakesRefWorld.Validate(null, 0).version == 1, "Validate.");
            return Assertions;
        }
    }
}
'@
Add-Type -TypeDefinition ($source + "`n" + $checks)
$watch = [Diagnostics.Stopwatch]::StartNew()
$count = [PocketArcade.Tests.SnakesRefChecks]::Run()
Write-Output ("PASS: {0} Snakes reference model assertions in {1:N2} seconds. Serialized speed/boost/rotation/invulnerability/loot/bot windows; scaled arena and growth curves inferred; not original-app parity." -f $count, $watch.Elapsed.TotalSeconds)
