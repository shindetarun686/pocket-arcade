$ErrorActionPreference = 'Stop'
# Compiles the reference SEA BATTLE model with Windows PowerShell's C# 5
# compiler and checks the APK board (9 x 7) and fleet (2, 3, 3, 4, 5),
# placement rules (inside the board, no overlap, touching allowed, rotate,
# random placement), hit = another shot / miss = turn passes, sinking,
# victory, the three bot tiers (difficulty intervals 0-0.1 / 0-0.25 / 0-0.5
# with +-20 % variation), friend games and save validation.
$projectRoot = Split-Path $PSScriptRoot -Parent
$source = Get-Content -Raw -LiteralPath (Join-Path $projectRoot 'Assets\Scripts\SeaBattleRefModels.cs')
$checks = @'
namespace PocketArcade.Tests
{
    using System;
    using System.Collections.Generic;
    public static class SeaBattleRefChecks
    {
        public static int Assertions, Games;
        public static double[] AverageBotShots = new double[3];
        static void Check(bool value, string message) { Assertions++; if (!value) throw new Exception(message); }

        static int RandomShooter(SeaBattleRefGame g, Random rng)
        {
            var open = new List<int>();
            for (int c = 0; c < SeaBattleRefGame.Cells; c++) if (g.CanFire(c)) open.Add(c);
            return open[rng.Next(open.Count)];
        }

        static void CheckFleet(SeaBattleRefGame g, int p)
        {
            int cells = 0; var used = new bool[SeaBattleRefGame.Cells];
            for (int s = 0; s < SeaBattleRefGame.Ships; s++)
            {
                Check(g.ShipPlaced(p, s), "ship placed");
                for (int k = 0; k < SeaBattleRefGame.ShipSizes[s]; k++)
                {
                    int c = g.ShipCell(p, s, k);
                    Check(c >= 0 && c < SeaBattleRefGame.Cells && !used[c], "ship cell inside and unique");
                    int x = g.ShipX(p, s) + (g.ShipVertical(p, s) ? 0 : k), y = g.ShipY(p, s) + (g.ShipVertical(p, s) ? k : 0);
                    Check(x < SeaBattleRefGame.Width && y < SeaBattleRefGame.Height, "ship does not wrap");
                    used[c] = true; cells++;
                }
            }
            Check(cells == 17, "fleet covers 17 cells");
        }

        public static int Run()
        {
            Check(SeaBattleRefGame.Width == 9 && SeaBattleRefGame.Height == 7, "board 9 x 7");
            Check(string.Join(",", Array.ConvertAll(SeaBattleRefGame.ShipSizes, x => x.ToString())) == "2,3,3,4,5", "fleet sizes");
            var rng = new Random(84);

            // skill draws stay inside the interval +-20 %
            for (int t = 0; t < 3; t++)
                for (int i = 0; i < 500; i++)
                {
                    float v = SeaBattleRefGame.DrawSkill(t, rng);
                    Check(v >= 0 && v <= SeaBattleRefGame.TierMax[t] * 1.2f + 1e-5f, "skill range");
                }

            // placement rules
            {
                var g = new SeaBattleRefGame(0, true, 0, rng);
                Check(g.IsReady(1) && g.AllPlaced(1), "bot fleet placed at once");
                CheckFleet(g, 1);
                Check(!g.CanPlace(0, 4, 5, 0, false), "carrier past the right edge");
                Check(!g.CanPlace(0, 4, 0, 3, true), "carrier past the bottom edge");
                Check(g.Place(0, 4, 4, 0, false), "carrier fits along the top");
                Check(g.Place(0, 3, 0, 1, false), "touching ships are allowed");
                Check(!g.Place(0, 0, 4, 0, true), "no overlap");
                Check(g.Place(0, 0, 0, 5, false), "destroyer");
                Check(!g.Confirm(0), "cannot save an incomplete fleet");
                Check(g.Rotate(0, 0) && g.ShipVertical(0, 0) && g.ShipY(0, 0) + 2 <= 7, "rotate shifts back inside");
                Check(g.Rotate(0, 0) && !g.ShipVertical(0, 0), "rotate back");
                g.RandomPlace(0, rng, false);
                Check(g.AllPlaced(0) && g.ShipX(0, 4) == 4 && g.ShipY(0, 4) == 0, "random fills only the remaining ships");
                CheckFleet(g, 0);
                g.RandomPlace(0, rng);
                CheckFleet(g, 0);
                Check(g.Confirm(0) && g.Phase == SeaBattleRefGame.Battle && g.Current == 0, "battle starts with the starter");
                Check(!g.Place(0, 0, 0, 0, false), "no placement during battle");
            }

            // full games against each bot tier
            for (int tier = 0; tier < 3; tier++)
            {
                long botShots = 0; int games = 40, botWins = 0;
                for (int n = 0; n < games; n++)
                {
                    var g = new SeaBattleRefGame(tier, true, n % 2, rng);
                    g.RandomPlace(0, rng); Check(g.Confirm(0), "confirm");
                    Check(g.Current == n % 2, "starter");
                    int guard = 0, bot = 0;
                    while (!g.IsOver && guard++ < 400)
                    {
                        int player = g.Current;
                        int cell = g.IsBotTurn ? g.BotTarget(rng) : RandomShooter(g, rng);
                        Check(g.CanFire(cell), "bot picks an open cell");
                        if (player == 1) bot++;
                        var shot = g.Fire(cell);
                        Check(g.ShotAt(1 - player, cell) == (shot.Result == SeaBattleRefGame.Miss ? SeaBattleRefGame.Miss : SeaBattleRefGame.Hit), "shot recorded");
                        if (shot.Result == SeaBattleRefGame.Miss) Check(shot.TurnPasses && g.Current == 1 - player, "miss passes the turn");
                        else if (!shot.GameOver) Check(!shot.TurnPasses && g.Current == player, "hit shoots again");
                        if (shot.Result == SeaBattleRefGame.Sunk) Check(g.IsSunk(1 - player, shot.Ship), "sunk ship");
                        if (n == 3 && guard == 9)
                        {
                            var save = new SeaBattleRefSave(); g.WriteTo(save);
                            var copy = SeaBattleRefGame.FromSave(save);
                            Check(copy.Current == g.Current && copy.ShipsLeft(0) == g.ShipsLeft(0) && copy.ShipsLeft(1) == g.ShipsLeft(1), "save mid battle");
                        }
                    }
                    Check(g.IsOver && (g.ShipsLeft(0) == 0 || g.ShipsLeft(1) == 0), "game ends with a sunk fleet");
                    Check(g.ShipsLeft(1 - g.Winner) == 0, "winner sank the other fleet");
                    if (g.Winner == 1) { botWins++; }
                    botShots += bot; Games++;
                    var end = new SeaBattleRefSave(); g.WriteTo(end);
                    Check(SeaBattleRefGame.FromSave(end).Winner == g.Winner, "finished save");
                }
                AverageBotShots[tier] = botShots / (double)games;
                Check(botWins > games / 2, "bot tier " + tier + " beats random shooting (" + botWins + ")");
            }
            Check(AverageBotShots[2] <= AverageBotShots[0] + 3, "hard bot is not slower than easy");

            // bot efficiency: shots needed to sink a fleet alone
            for (int tier = 0; tier < 3; tier++)
            {
                double total = 0;
                for (int n = 0; n < 60; n++)
                {
                    var g = new SeaBattleRefGame(tier, true, 1, rng);
                    g.RandomPlace(0, rng); g.Confirm(0);
                    int shots = 0;
                    while (!g.IsOver)
                    {
                        if (g.Current == 1) { g.Fire(g.BotTarget(rng)); shots++; }
                        else
                        {
                            // the player only shoots water so the bot keeps the turn coming
                            int water = -1;
                            for (int c = 0; c < SeaBattleRefGame.Cells && water < 0; c++) if (g.CanFire(c) && g.ShipAt(1, c) < 0) water = c;
                            if (water < 0) break;
                            g.Fire(water);
                        }
                    }
                    if (g.Winner == 1) total += shots;
                }
                AverageBotShots[tier] = total / 60;
            }
            Check(AverageBotShots[0] < 63 && AverageBotShots[2] < AverageBotShots[0], "harder bots need fewer shots");

            // friend game: both fleets placed by hand
            {
                var g = new SeaBattleRefGame(1, false, 0, rng);
                Check(!g.IsReady(1) && !g.AllPlaced(1), "friend fleet starts empty");
                g.RandomPlace(0, rng); g.Confirm(0);
                Check(g.Phase == SeaBattleRefGame.Placement, "waits for the second fleet");
                g.RandomPlace(1, rng); g.Confirm(1);
                Check(g.Phase == SeaBattleRefGame.Battle && !g.IsBotTurn, "friend battle");
            }

            // invalid saves
            var live = new SeaBattleRefGame(1, true, 0, rng); live.RandomPlace(0, rng); live.Confirm(0); live.Fire(0);
            string[] names = { "version", "tier", "phase", "ships length", "overlap", "shot value", "hit on water", "ready without fleet", "skill", "winner" };
            for (int k = 0; k < names.Length; k++)
            {
                var bad = new SeaBattleRefSave(); live.WriteTo(bad);
                if (k == 0) bad.version = 2;
                if (k == 1) bad.tier = 3;
                if (k == 2) bad.phase = 4;
                if (k == 3) bad.ships = new int[3];
                if (k == 4) { bad.ships[4] = bad.ships[0]; bad.ships[5] = bad.ships[1]; bad.ships[6] = bad.ships[2]; }
                if (k == 5) bad.shots[5] = 7;
                if (k == 6) { int water = -1; for (int c = 0; c < 63 && water < 0; c++) if (live.ShipAt(1, c) < 0) water = c; bad.shots[63 + water] = 2; }
                if (k == 7) { bad.ships[3] = 0; }
                if (k == 8) bad.skill = 2;
                if (k == 9) { bad.phase = 2; bad.winner = 0; }
                bool rejected = false;
                try { SeaBattleRefGame.FromSave(bad); } catch (ArgumentException) { rejected = true; }
                Check(rejected, "Invalid save accepted: " + names[k]);
            }
            return Assertions;
        }
    }
}
'@
Add-Type -TypeDefinition ($source + "`n" + $checks)
$watch = [Diagnostics.Stopwatch]::StartNew()
$count = [PocketArcade.Tests.SeaBattleRefChecks]::Run()
$avg = [PocketArcade.Tests.SeaBattleRefChecks]::AverageBotShots
Write-Output ("SEA BATTLE: {0} games; bot shots to sink a fleet easy {1:N1}, medium {2:N1}, hard {3:N1}." -f [PocketArcade.Tests.SeaBattleRefChecks]::Games, $avg[0], $avg[1], $avg[2])
Write-Output ("PASS: {0} sea battle model assertions in {1:N2} seconds. Independent rules only, not original-app parity." -f $count, $watch.Elapsed.TotalSeconds)
