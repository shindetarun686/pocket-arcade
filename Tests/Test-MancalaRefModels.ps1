$ErrorActionPreference = 'Stop'
# Compiles the reference Mancala model with Windows PowerShell's C# 5 compiler
# (same as the other model suites) and checks the APK-declared layout, the
# tutorial rules, the APK MancalaTestData boards, the difficulty curves, full
# games on every tier (bot vs random, bot vs bot, friend) and save validation.
$projectRoot = Split-Path $PSScriptRoot -Parent
$source = Get-Content -Raw -LiteralPath (Join-Path $projectRoot 'Assets\Scripts\MancalaRefModels.cs')
$checks = @'
namespace PocketArcade.Tests
{
    using System;
    using System.Collections.Generic;
    public static class MancalaRefChecks
    {
        public static int Assertions, Games, RandomWins, BotWins, Draws, FriendGames;
        static void Check(bool value, string message) { Assertions++; if (!value) throw new Exception(message); }

        static MancalaRefGame Board(int current, int[] holes)
        {
            var save = new MancalaRefSave();
            save.holes = holes; save.current = current; save.starter = current; save.strength = .5f; save.tier = 1;
            return MancalaRefGame.FromSave(save);
        }

        static int Sum(MancalaRefGame g) { int s = 0; for (int i = 0; i < 14; i++) s += g.Count(i); return s; }

        public static int Run()
        {
            var rng = new Random(67);
            // APK testBoard / MancalaTestBasic4PerHole: 4 per pit, empty Mancalas.
            var g = new MancalaRefGame(0, true, 0, rng);
            for (int i = 0; i < 14; i++) Check(g.Count(i) == (MancalaRefGame.IsStore(i) ? 0 : 4), "Start must be 4 per pit, empty stores.");
            Check(Sum(g) == 48, "48 balls (APK Balls).");
            Check(MancalaRefGame.Opposite(0) == 12 && MancalaRefGame.Opposite(5) == 7 && MancalaRefGame.Opposite(9) == 3, "Opposite = 12 - i (APK oppositeHole).");
            Check(g.LegalPits().Count == 6 && g.FirstLegalPit() == 0, "RED opens with six legal pits.");
            Check(!g.IsLegal(7) && !g.IsLegal(6) && !g.IsLegal(13), "Only the mover's pits are legal.");

            // Counterclockwise sowing incl. own Mancala; pit 2 (4 stones) ends in the Mancala: extra turn.
            var m = g.Play(2);
            Check(m.Drops.Length == 4 && m.Drops[0] == 3 && m.Drops[3] == 6, "Sow one per hole counterclockwise into own Mancala.");
            Check(m.ExtraTurn && g.Current == 0 && g.Store(0) == 1, "Last stone in own Mancala gives another turn (tutorial).");
            // Pit 5 now has 5: 6, 7, 8, 9, 10 -> turn passes.
            m = g.Play(5);
            Check(!m.ExtraTurn && g.Current == 1 && g.Count(10) == 5 && g.Store(0) == 2, "Sowing continues onto the rival side; turn passes.");

            // Opponent Mancala skipped: RED pit 5 with 9 stones.
            g = Board(0, new[] { 0, 0, 0, 0, 0, 9, 0, 4, 4, 4, 4, 4, 4, 15 });
            m = g.Play(5);
            bool skipped = true; foreach (int d in m.Drops) if (d == 13) skipped = false;
            Check(skipped && m.Drops[m.Drops.Length - 1] == 1, "The rival's Mancala is skipped.");
            Check(Sum(g) == 48, "Stones conserved after a skip.");

            // APK MancalaPlayerSteal15: RED pit 4 -> empty pit 5, opposite 7 holds 15.
            g = Board(0, new[] { 0, 0, 1, 0, 1, 0, 0, 15, 0, 11, 0, 0, 0, 20 });
            m = g.Play(4);
            Check(m.Captured && m.CapturePit == 5 && m.OppositePit == 7 && m.CapturedStones == 16, "PlayerSteal15: capture 15 + 1.");
            Check(g.Store(0) == 16 && g.Count(5) == 0 && g.Count(7) == 0 && g.Current == 1, "Captured stones go to RED's Mancala.");
            // APK MancalaBotSteal15: BLUE pit 9 -> empty pit 10, opposite 2 holds 15.
            g = Board(1, new[] { 10, 0, 15, 0, 1, 0, 1, 0, 0, 1, 0, 0, 0, 20 });
            m = g.Play(9);
            Check(m.Captured && m.CapturePit == 10 && m.OppositePit == 2 && g.Store(1) == 36, "BotSteal15: BLUE captures 15 + 1.");
            // Literal tutorial rule: an empty opposite pit still takes the landing stone.
            g = Board(0, new[] { 1, 0, 3, 3, 3, 3, 0, 4, 4, 4, 4, 0, 4, 15 });
            m = g.Play(0);
            Check(m.Captured && m.CapturedStones == 1 && g.Store(0) == 1, "Capture with an empty opposite pit (tutorial wording).");
            // Landing in an empty RIVAL pit never captures.
            g = Board(0, new[] { 1, 0, 0, 0, 0, 2, 0, 0, 4, 4, 4, 4, 4, 25 });
            m = g.Play(5);
            Check(!m.Captured && g.Count(7) == 1 && g.Count(8) == 4 && g.Current == 1, "No capture on the rival side.");

            // APK MancalaPlayerWinFinalMove: emptying RED's side ends the game, BLUE keeps its own stones.
            g = Board(0, new[] { 0, 0, 0, 0, 0, 1, 24, 0, 0, 0, 0, 0, 1, 22 });
            m = g.Play(5);
            Check(m.GameOver && g.Result == 1 && g.Store(0) == 25 && g.Store(1) == 23 && m.Sweep[12] == 1, "PlayerWinFinalMove: 25-23, sweep to owner.");
            Check(!m.ExtraTurn && g.LegalPits().Count == 0 && g.FirstLegalPit() == -1, "No moves after the game ends.");
            // APK MancalaBotWinFinalMove.
            g = Board(1, new[] { 0, 0, 0, 0, 0, 1, 22, 0, 0, 0, 0, 0, 1, 24 });
            m = g.Play(12);
            Check(g.Result == 2 && g.Store(1) == 25 && g.Store(0) == 23, "BotWinFinalMove: BLUE 25-23.");
            g = Board(0, new[] { 0, 0, 0, 0, 0, 1, 23, 0, 0, 0, 0, 0, 1, 23 });
            m = g.Play(5);
            Check(g.Result == 3, "24-24 is a draw.");

            // Curves (APK keys) and tier intervals.
            Check(Math.Abs(MancalaRefGame.EvaluateCurve(0, 0f) - .03f) < 1e-4 && Math.Abs(MancalaRefGame.EvaluateCurve(1, .179f) - .634f) < 1e-3, "Curve keys reproduce.");
            Check(MancalaRefGame.EvaluateCurve(2, .8f) == 1f && MancalaRefGame.EvaluateCurve(0, .25f) < MancalaRefGame.EvaluateCurve(1, .6f), "Hard = 1, Easy below Medium.");
            for (int tier = 0; tier < 3; tier++)
                for (int k = 0; k < 20; k++)
                {
                    var t = new MancalaRefGame(tier, true, 0, rng);
                    Check(t.Strength >= MancalaRefGame.IntervalLow[tier] - 1e-5 && t.Strength <= MancalaRefGame.IntervalHigh[tier] + 1e-5, "Strength drawn in the APK interval.");
                    float c = t.BestMoveChance(rng);
                    Check(c >= 0 && c <= 1, "Chance in 0..1.");
                }
            Check(new MancalaRefGame(9, true, 0, rng).Tier == 2 && new MancalaRefGame(-3, true, 0, rng).Tier == 0, "Tier clamps to 3 tiers.");

            // Best move takes an obvious capture / extra turn.
            g = Board(1, new[] { 4, 4, 4, 4, 4, 4, 0, 0, 0, 0, 1, 0, 0, 23 });
            Check(g.BestPit(7) == 10, "Bot sees the only move.");
            g = Board(1, new[] { 0, 0, 9, 4, 4, 4, 0, 1, 0, 0, 0, 0, 1, 25 });
            Check(g.BestPit(7) == 12 || g.BestPit(7) == 7, "Bot chooses a strong move.");
            g = Board(1, new[] { 0, 0, 9, 0, 0, 0, 13, 0, 0, 1, 0, 0, 0, 25 });
            Check(g.BestPit(1) == 9, "Bot steals the 9.");

            // Full games: hard bot vs random player; tier games; friend games.
            var watch = System.Diagnostics.Stopwatch.StartNew();
            for (int game = 0; game < 60; game++)
            {
                int tier = game % 3;
                var play = new MancalaRefGame(tier, true, game % 2, rng);
                int guard = 0;
                while (!play.IsOver && guard++ < 400)
                {
                    int before = Sum(play);
                    int pit = play.Current == 1 ? play.ChooseBotPit(rng) : play.LegalPits()[rng.Next(play.LegalPits().Count)];
                    Check(play.IsLegal(pit), "Chosen pit must be legal.");
                    var mv = play.Play(pit);
                    Check(mv != null && Sum(play) == before && Sum(play) == 48, "Stones conserved.");
                    Check(mv.Drops.Length == mv.Stones, "One drop per stone.");
                }
                Check(play.IsOver, "Game must end.");
                Check(play.SideStones(0) == 0 && play.SideStones(1) == 0, "Board swept at the end.");
                Games++;
                if (play.Result == 1) RandomWins++; else if (play.Result == 2) BotWins++; else Draws++;
            }
            Check(BotWins > RandomWins, "The bot beats random play overall.");
            for (int game = 0; game < 10; game++)
            {
                var play = new MancalaRefGame(1, false, 0, rng);
                while (!play.IsOver) play.Play(play.FirstLegalPit());
                Check(play.Result >= 1 && play.Result <= 3 && !play.VsBot, "Friend game finishes.");
                FriendGames++;
            }
            Check(watch.Elapsed.TotalSeconds < 60, "Bot search fast enough.");

            // Saves.
            var live = new MancalaRefGame(2, false, 1, rng);
            live.Play(live.FirstLegalPit());
            var s = new MancalaRefSave(); s.youWins = 3; live.WriteTo(s);
            var back = MancalaRefGame.FromSave(s);
            Check(back.Tier == 2 && !back.VsBot && back.Current == live.Current && back.Moves == 1 && back.Strength == live.Strength && s.youWins == 3, "Save round trip keeps state and totals.");
            for (int i = 0; i < 14; i++) Check(back.Count(i) == live.Count(i), "Save holes round trip.");
            string[] names = { "null holes", "short", "negative", "sum", "tier", "current", "result", "unswept", "version", "strength" };
            for (int k = 0; k < names.Length; k++)
            {
                var bad = new MancalaRefSave(); live.WriteTo(bad);
                if (k == 0) bad.holes = null;
                if (k == 1) bad.holes = new int[13];
                if (k == 2) { bad.holes[0] = -1; bad.holes[1] += 1; }
                if (k == 3) bad.holes[0] += 1;
                if (k == 4) bad.tier = 3;
                if (k == 5) bad.current = 2;
                if (k == 6) bad.result = 1;
                if (k == 7) { bad.holes = new[] { 0, 0, 0, 0, 0, 0, 20, 4, 4, 4, 4, 4, 4, 4 }; bad.result = 1; }
                if (k == 8) bad.version = 1;
                if (k == 9) bad.strength = 2;
                bool rejected = false;
                try { MancalaRefGame.FromSave(bad); } catch (ArgumentException) { rejected = true; }
                Check(rejected, "Invalid save accepted: " + names[k]);
            }
            return Assertions;
        }
    }
}
'@
Add-Type -TypeDefinition ($source + "`n" + $checks)
$watch = [Diagnostics.Stopwatch]::StartNew()
$count = [PocketArcade.Tests.MancalaRefChecks]::Run()
Write-Output ("Random player vs bot: {0} games, random {1}, bot {2}, draws {3}; friend games {4}." -f [PocketArcade.Tests.MancalaRefChecks]::Games, [PocketArcade.Tests.MancalaRefChecks]::RandomWins, [PocketArcade.Tests.MancalaRefChecks]::BotWins, [PocketArcade.Tests.MancalaRefChecks]::Draws, [PocketArcade.Tests.MancalaRefChecks]::FriendGames)
Write-Output ("PASS: {0} mancala model assertions in {1:N2} seconds. Independent rules only, not original-app parity." -f $count, $watch.Elapsed.TotalSeconds)
