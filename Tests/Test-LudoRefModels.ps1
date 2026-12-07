$ErrorActionPreference = 'Stop'
# Compiles the reference Ludo model with Windows PowerShell's C# 5 compiler and
# checks the APK-derived rules (6 to leave the base, extra roll on 6, third six
# ends the turn, captures, safe start squares, exact roll home, one / four to
# win, 2-4 players, re-roll offer, 0.33 six chance), full bot games on every
# tier and player count, friend games and save validation.
$projectRoot = Split-Path $PSScriptRoot -Parent
$source = Get-Content -Raw -LiteralPath (Join-Path $projectRoot 'Assets\Scripts\LudoRefModels.cs')
$checks = @'
namespace PocketArcade.Tests
{
    using System;
    using System.Collections.Generic;
    public static class LudoRefChecks
    {
        public static int Assertions, Games, Turns, Captures;
        public static int[] Wins = new int[4];
        static void Check(bool value, string message) { Assertions++; if (!value) throw new Exception(message); }

        static LudoRefGame Board(int players, int current, int[] pieces, bool four)
        {
            var s = new LudoRefSave(); s.version = 1; s.players = players; s.vsBot = true; s.tier = 1; s.fourToWin = four;
            s.pieces = pieces; s.current = current; s.starter = 0; s.strength = .5f; s.winner = -1;
            return LudoRefGame.FromSave(s);
        }

        static int PlayOut(LudoRefGame g, Random rng, bool allBots)
        {
            int guard = 0;
            while (!g.IsOver && guard++ < 20000)
            {
                int r = g.Roll(g.RollValue(rng)); Turns++;
                if (r == 1 && g.Phase == LudoRefGame.PhaseNoMove) { if (g.CanReRoll && rng.Next(2) == 0) { r = g.ReRoll(g.RollValue(rng)); if (r == 1 && g.Phase == LudoRefGame.PhaseNoMove) g.Pass(); } else g.Pass(); }
                if (r != 0) continue;
                int piece = (allBots || g.IsBot(g.Current)) ? g.ChooseBotPiece(rng) : g.LegalPieces()[rng.Next(g.LegalPieces().Count)];
                var m = g.Play(piece);
                Captures += m.CapturedPieces.Count;
                Check(m.To >= 0 && m.To <= LudoRefGame.Home, "Progress stays on the board.");
            }
            Check(g.IsOver, "Game must finish.");
            return g.Winner;
        }

        public static int Run()
        {
            var rng = new Random(70);
            var g = new LudoRefGame(2, true, 1, false, 0, rng);
            Check(g.Players == 2 && g.ColorOf(0) == 0 && g.ColorOf(1) == 2, "Two players sit opposite: red / blue.");
            for (int s = 0; s < 2; s++) for (int k = 0; k < 4; k++) Check(g.Progress(s, k) == LudoRefGame.Base, "All pieces start in the base.");
            Check(g.Phase == LudoRefGame.PhaseRoll, "Starts waiting for a roll.");
            // No 6 with everything locked: no move.
            Check(g.Roll(3) == 1 && g.Phase == LudoRefGame.PhaseNoMove && g.CanReRoll, "Locked pieces need a 6; a re-roll is offered.");
            Check(g.ReRoll(5) == 1 && !g.CanReRoll, "Only one re-roll per turn.");
            g.Pass();
            Check(g.Current == 1, "Turn passes after declining.");
            Check(g.Roll(6) == 0 && g.LegalPieces().Count == 4, "A 6 frees any piece.");
            var m = g.Play(2);
            Check(m.LeftBase && m.To == 0 && m.ExtraRoll && g.Current == 1 && g.Phase == LudoRefGame.PhaseRoll, "Leaving the base lands on the start square and a 6 rolls again.");
            Check(g.Roll(4) == 0 && g.LegalPieces().Count == 1, "Only the freed piece can move a 4.");
            m = g.Play(2);
            Check(m.To == 4 && !m.ExtraRoll && g.Current == 0, "Moves 4 and the turn passes.");

            // Third six ends the turn unplayed.
            g = new LudoRefGame(2, true, 0, false, 0, rng);
            g.Roll(6); g.Play(0); g.Roll(6); g.Play(0);
            Check(g.Roll(6) == 2 && g.Current == 1 && g.Progress(0, 0) == 6, "Third six in a row passes the turn without moving.");

            // Capture and safe squares (2 players: red ring 0.., blue ring starts at 26).
            Check(LudoRefGame.IsSafeSquare(0) && LudoRefGame.IsSafeSquare(13) && LudoRefGame.IsSafeSquare(26) && LudoRefGame.IsSafeSquare(39) && !LudoRefGame.IsSafeSquare(5), "Four start squares are safe.");
            // Red piece at progress 28 (square 28); blue piece at progress 0 (square 26) rolls 2.
            g = Board(2, 1, new[] { 28, -1, -1, -1, 0, -1, -1, -1 }, false);
            Check(g.Square(0, 28) == 28 && g.Square(1, 2) == 28, "Ring squares line up.");
            g.Roll(2); m = g.Play(0);
            Check(m.CapturedPieces.Count == 1 && g.Progress(0, 0) == LudoRefGame.Base, "Landing on an opponent sends it home.");
            // Blue on its own start square (safe) is not captured.
            g = Board(2, 0, new[] { 23, -1, -1, -1, 0, -1, -1, -1 }, false);
            g.Roll(3); m = g.Play(0);
            Check(m.CapturedPieces.Count == 0 && g.Progress(1, 0) == 0, "No capture on a safe square.");

            // Exact roll home; win with one piece by default.
            g = Board(2, 0, new[] { 53, -1, -1, -1, -1, -1, -1, -1 }, false);
            Check(g.Roll(5) == 1 && g.Phase == LudoRefGame.PhaseNoMove, "Overshooting the home triangle is not allowed.");
            g.Pass(); g.Roll(1); g.Pass();
            g.Roll(3); m = g.Play(0);
            Check(m.Finished && m.GameOver && g.Winner == 0, "First piece home wins (default rule).");
            // Four-to-win keeps playing.
            g = Board(2, 0, new[] { 53, -1, -1, -1, -1, -1, -1, -1 }, true);
            g.Roll(3); m = g.Play(0);
            Check(m.Finished && !m.GameOver && !g.IsOver, "With 'all four' the game goes on.");

            // 0.33 six chance with all pieces locked.
            g = new LudoRefGame(4, true, 2, false, 0, rng);
            int six = 0; for (int i = 0; i < 6000; i++) if (g.RollValue(rng) == 6) six++;
            Check(six > 1800 && six < 2160, "All-locked six chance ~0.33 (got " + six + ").");
            Check(g.Players == 4 && g.ColorOf(3) == 3 && g.IsBot(3) && !g.IsBot(0), "Four players: you + three bots.");
            Check(new LudoRefGame(4, false, 0, false, 0, rng).Players == 2, "Friend mode is two players.");
            var three = new LudoRefGame(3, true, 0, false, 0, rng);
            Check(three.ColorOf(0) == 0 && three.ColorOf(1) == 2 && three.ColorOf(2) == 3, "Three players: red, blue, green (yellow left empty, APK 3P layout).");
            Check(three.Square(1, 0) == 26 && three.Square(2, 0) == 39, "Three players start on the blue and green start squares.");

            // Full games: every tier and player count.
            for (int players = 2; players <= 4; players++)
                for (int tier = 0; tier < 3; tier++)
                    for (int n = 0; n < 8; n++)
                    {
                        var game = new LudoRefGame(players, true, tier, n % 2 == 0, n % players, rng);
                        int w = PlayOut(game, rng, false); Wins[w]++; Games++;
                    }
            for (int n = 0; n < 6; n++) { PlayOut(new LudoRefGame(2, false, 0, true, 0, rng), rng, true); Games++; }
            // Bot strength: hard bot vs a random mover.
            int botWins = 0;
            for (int n = 0; n < 60; n++)
            {
                var game = new LudoRefGame(2, true, 2, true, n % 2, rng);
                if (PlayOut(game, rng, false) == 1) botWins++;
            }
            Check(botWins >= 33, "Hard bot should beat random moves most of the time (" + botWins + "/60).");

            // Save round trip and validation.
            var live = new LudoRefGame(3, true, 2, true, 1, rng);
            live.Roll(6); live.Play(1);
            var save = new LudoRefSave(); live.WriteTo(save);
            var back = LudoRefGame.FromSave(save);
            Check(back.Players == 3 && back.Current == live.Current && back.Progress(1, 1) == 0 && back.FourToWin && back.Moves == 1, "Save round trip.");
            string[] names = { "version", "players", "pieces", "progress", "tier", "seat", "phase", "winner", "friend4" };
            for (int k = 0; k < names.Length; k++)
            {
                var bad = new LudoRefSave(); live.WriteTo(bad);
                if (k == 0) bad.version = 2;
                if (k == 1) bad.players = 5;
                if (k == 2) bad.pieces = new int[4];
                if (k == 3) bad.pieces[0] = 57;
                if (k == 4) bad.tier = 3;
                if (k == 5) bad.current = 3;
                if (k == 6) bad.phase = 3;
                if (k == 7) bad.winner = 1;
                if (k == 8) bad.vsBot = false;
                bool rejected = false;
                try { LudoRefGame.FromSave(bad); } catch (ArgumentException) { rejected = true; }
                Check(rejected, "Invalid save accepted: " + names[k]);
            }
            return Assertions;
        }
    }
}
'@
Add-Type -TypeDefinition ($source + "`n" + $checks)
$watch = [Diagnostics.Stopwatch]::StartNew()
$count = [PocketArcade.Tests.LudoRefChecks]::Run()
$w = [PocketArcade.Tests.LudoRefChecks]::Wins
Write-Output ("Ludo: {0} games, {1} rolls, {2} captures; winners by seat {3}/{4}/{5}/{6}." -f [PocketArcade.Tests.LudoRefChecks]::Games, [PocketArcade.Tests.LudoRefChecks]::Turns, [PocketArcade.Tests.LudoRefChecks]::Captures, $w[0], $w[1], $w[2], $w[3])
Write-Output ("PASS: {0} ludo model assertions in {1:N2} seconds. Independent rules only, not original-app parity." -f $count, $watch.Elapsed.TotalSeconds)
