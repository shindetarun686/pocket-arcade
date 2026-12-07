$ErrorActionPreference = 'Stop'
# Compiles the Checkers (23_DAMA) reference model with Windows PowerShell's
# C# 5 compiler (same as the other model suites) and checks the APK-declared
# layout, the tutorial rules, the compulsory-capture setting (on and off),
# multi-jumps, promotion, the win/draw conditions, undo, the bot tiers and
# save validation.
$projectRoot = Split-Path $PSScriptRoot -Parent
$source = Get-Content -Raw -LiteralPath (Join-Path $projectRoot 'Assets\Scripts\CheckersRefModels.cs')
$checks = @'
namespace PocketArcade.Tests
{
    using System;
    using System.Collections.Generic;
    public static class CheckersRefChecks
    {
        public static int Assertions, Games, BotWins, RandomWins, Draws;
        static void Check(bool value, string message) { Assertions++; if (!value) throw new Exception(message); }
        static int S(int r, int c) { return r * 8 + c; }

        // Board from a picture: rows top (0) to bottom (7); r/R red man/king, b/B blue man/king.
        static CheckersRefGame Board(bool forced, int current, params string[] rows)
        {
            var save = new CheckersRefSave();
            save.cells = new int[64]; save.forced = forced; save.current = current; save.tier = 2;
            for (int r = 0; r < 8; r++) for (int c = 0; c < 8; c++)
            {
                char x = rows[r][c];
                save.cells[S(r, c)] = x == 'r' ? 1 : x == 'R' ? 2 : x == 'b' ? 3 : x == 'B' ? 4 : 0;
            }
            return CheckersRefGame.FromSave(save);
        }

        public static int Run()
        {
            var rng = new Random(23);
            // [D] 12 pieces per side on the dark squares of an 8 x 8 board.
            var g = new CheckersRefGame(0, true, true, CheckersRefGame.Red);
            Check(g.Count(0) == 12 && g.Count(1) == 12, "Twelve pieces each.");
            for (int sq = 0; sq < 64; sq++) if (g.Cell(sq) != 0) Check(CheckersRefGame.Dark(sq), "Pieces only on dark squares.");
            Check(g.Cell(S(7, 0)) == 1 && g.Cell(S(0, 1)) == 3 && g.Cell(S(4, 1)) == 0, "Red at the bottom, Blue at the top.");
            Check(g.LegalSteps().Count == 7 && g.IsPlayerTurn, "Red opens with seven forward moves.");
            foreach (int s in g.LegalSteps()) Check(s % 64 / 8 == 4, "Men move diagonally forwards one square (tutorial).");
            var step = g.Step(S(5, 0), S(4, 1));
            Check(step.TurnEnded && g.Current == 1 && g.IsBotTurn, "Turn passes after a simple move.");

            // Compulsory capture ON (default [D]): only the jump is legal.
            g = Board(true, 0,
                "........", "........", "........", "....b...", "...r....", "........", ".r......", "........");
            var steps = g.LegalSteps();
            Check(steps.Count == 1 && steps[0] == S(4, 3) * 64 + S(2, 5), "Forced capture leaves only the jump.");
            Check(g.MandatoryPieces().Count == 1 && g.MandatoryPieces()[0] == S(4, 3), "Mandatory piece marked.");
            step = g.Step(S(4, 3), S(2, 5));
            Check(step.Captured == S(3, 4) && g.Cell(S(3, 4)) == 0 && g.Count(1) == 0, "Jump removes the captured piece.");
            Check(g.IsOver && g.Result == CheckersRefGame.RedWins && g.Reason == CheckersRefGame.ReasonCaptured, "Capturing every piece wins (tutorial).");

            // Compulsory capture OFF: jump or move freely.
            g = Board(false, 0,
                "........", "........", "........", "....b...", "...r....", "........", ".r......", "B.......");
            Check(g.LegalSteps().Count == 4, "Optional capture: the jump plus three free moves.");
            Check(g.MandatoryPieces().Count == 0, "No mandatory markers when captures are optional.");

            // Men cannot capture backwards; kings can.
            g = Board(true, 0,
                "........", "........", "........", "........", "...r....", "....b...", "........", "B.......");
            Check(g.LegalSteps().Count == 2, "Two forward moves.");
            foreach (int s in g.LegalSteps()) Check(s % 64 < s / 64 && Math.Abs(s % 64 - s / 64) < 10, "A man does not jump backwards.");
            g = Board(true, 0,
                "........", "........", "........", "........", "...R....", "....b...", "........", "B.......");
            Check(g.LegalSteps().Count == 1 && g.LegalSteps()[0] == S(4, 3) * 64 + S(6, 5), "A King captures backwards.");
            g = Board(true, 0,
                "........", "........", "........", "........", "...R....", "........", "........", "B.......");
            Check(g.LegalSteps().Count == 4, "A King moves one square in all four diagonals (no flying King).");

            // Multi-jump with the same piece; forced continuation.
            g = Board(true, 0,
                "........", "........", "........", "....b.b.", "........", "..b.....", ".r......", "B.......");
            step = g.Step(S(6, 1), S(4, 3));
            Check(step.ChainContinues && g.InChain && g.ChainSquare == S(4, 3) && g.Current == 0 && !g.CanFinish, "Chain continues and must continue when forced.");
            Check(g.LegalSteps().Count == 1 && g.LegalSteps()[0] == S(4, 3) * 64 + S(2, 5), "Only the same piece may keep jumping.");
            Check(g.MandatoryPieces().Count == 1 && g.MandatoryPieces()[0] == S(4, 3), "The jumping piece stays marked.");
            step = g.Step(S(4, 3), S(2, 5));
            Check(step.TurnEnded && !step.ChainContinues && g.Current == 1 && g.Count(1) == 2, "Two captures in one turn (tutorial).");

            // Optional continuation: End turn.
            g = Board(false, 0,
                "........", "........", "........", "....b.b.", "........", "..b.....", ".r......", "B.......");
            step = g.Step(S(6, 1), S(4, 3));
            Check(step.ChainContinues && g.CanFinish, "End turn offered when another jump is optional.");
            g.FinishTurn();
            Check(g.Current == 1 && !g.InChain && g.Count(1) == 3, "Ending the turn early keeps the other pieces.");

            // Promotion: reaching the far row makes a King and ends the chain [I].
            g = Board(true, 0,
                "........", "........", "...b....", "....r...", "........", "........", "........", "B.......");
            step = g.Step(S(3, 4), S(1, 2));
            Check(!step.Promoted && step.TurnEnded && g.Current == 1, "Jump short of the last row is not a promotion.");
            g = Board(true, 0,
                "........", "..b.b...", ".r......", "........", "........", "........", "........", "B.......");
            step = g.Step(S(2, 1), S(0, 3));
            Check(step.Promoted && g.Cell(S(0, 3)) == 2 && step.TurnEnded && !step.ChainContinues, "Promotion during a capture ends the turn.");

            // Blocked: no legal move loses (tutorial).
            g = Board(true, 1,
                ".b......", "r.r.....", "...r....", "........", "........", "........", "........", "........");
            Check(g.IsOver && g.Result == CheckersRefGame.RedWins && g.Reason == CheckersRefGame.ReasonBlocked, "No legal move loses.");

            // Draw offer after 15 quiet king plies; automatic draw at 80 [I].
            g = Board(true, 0,
                "........", "........", "...B....", "........", "........", "....R...", "........", "........");
            Check(!g.DrawOfferAvailable, "No draw offer at first.");
            int moves = 0;
            while (!g.IsOver && moves < 200) { var list = g.LegalSteps(); var s = list[rng.Next(list.Count)]; g.Step(s / 64, s % 64); moves++; if (moves == 15) Check(g.DrawOfferAvailable || g.IsOver, "Draw offer after 15 quiet plies."); }
            Check(g.IsOver && (g.Reason == CheckersRefGame.ReasonQuiet || g.Reason == CheckersRefGame.ReasonCaptured), "Kings-only game ends.");
            g = new CheckersRefGame(0, true, true, 0);
            g.Step(S(5, 0), S(4, 1));
            Check(!g.DrawOfferAvailable, "Man moves reset the quiet count.");
            var agree = Board(true, 0, "........", "........", "...B....", "........", "........", "....R...", "........", "........");
            agree.AgreeDraw();
            Check(agree.IsOver && agree.Result == CheckersRefGame.Draw && agree.Reason == CheckersRefGame.ReasonAgreed, "Agreed draw.");

            // Undo (vs Bot).
            g = new CheckersRefGame(1, true, true, 0);
            Check(!g.CanUndo, "Nothing to undo at the start.");
            g.Step(S(5, 2), S(4, 3));
            var bot = g.ChooseSequence(rng); g.PlaySequence(bot);
            Check(g.CanUndo && g.Undo() && g.Current == 0 && g.Cell(S(5, 2)) == 1 && g.Count(1) == 12 && g.UndosLeft == 0, "Undo restores the start of the player's turn.");
            Check(!g.CanUndo, "One undo per game.");

            // Sequences: forced chains only as full paths; optional chains include stops.
            g = Board(true, 0, "........", "........", "........", "....b.b.", "........", "..b.....", ".r......", "B.......");
            var seqs = g.LegalSequences();
            Check(seqs.Count == 1 && seqs[0].Length == 3, "Forced double jump is one full sequence.");
            g = Board(false, 0, "........", "........", "........", "....b.b.", "........", "..b.....", ".r......", "B.......");
            seqs = g.LegalSequences();
            bool hasStop = false, hasFull = false;
            foreach (var q in seqs) { if (q.Length == 2 && q[1] == S(4, 3)) hasStop = true; if (q.Length == 3) hasFull = true; }
            Check(hasStop && hasFull, "Optional chain lists the stop and the full jump.");

            // Tier values [D].
            Check(CheckersRefGame.TierCount == 3 && CheckersRefGame.ClampTier(4) == 2, "Three tiers.");
            Check(CheckersRefGame.CleverChance[0] == 0f && CheckersRefGame.CleverChance[1] == .5f && CheckersRefGame.CleverChance[2] == .925f, "Clever-move chances.");
            // Engine takes a free piece and prefers the double jump.
            g = Board(true, 1, "........", "........", "...b....", "....r...", "........", "......r.", "........", "..r.....");
            var e = g.EngineSequence(4, rng);
            Check(e.Length == 3 && e[0] == S(2, 3) && e[2] == S(6, 7), "Engine takes the double jump.");

            // Bot games on every tier vs a random mover, both rules.
            var watch = System.Diagnostics.Stopwatch.StartNew();
            for (int tier = 0; tier < 3; tier++)
                for (int k = 0; k < 2; k++)
                {
                    var bg = new CheckersRefGame(tier, true, k == 0, k);
                    int turns = 0;
                    while (!bg.IsOver && turns < 300)
                    {
                        var seqList = bg.LegalSequences();
                        int[] seq = bg.IsBotTurn ? bg.ChooseSequence(rng) : seqList[rng.Next(seqList.Count)];
                        bool found = false; foreach (var q in seqList) if (string.Join(",", q) == string.Join(",", seq)) found = true;
                        Check(found, "Bot sequence must be legal.");
                        bg.PlaySequence(seq); turns++;
                    }
                    Games++;
                    Check(bg.IsOver, "Game finishes.");
                    if (bg.Result == CheckersRefGame.Draw) Draws++; else if (bg.Result == CheckersRefGame.BlueWins) BotWins++; else RandomWins++;
                }
            Check(BotWins >= 3, "Bots beat a random mover.");
            // Friend game (no bot) finishes.
            var fg = new CheckersRefGame(0, false, true, 0); int ft = 0;
            while (!fg.IsOver && ft < 400) { var l = fg.LegalSequences(); fg.PlaySequence(l[rng.Next(l.Count)]); ft++; }
            Check(fg.IsOver && !fg.VsBot && !fg.CanUndo, "Friend game finishes; no undo in friend mode.");
            Check(watch.Elapsed.TotalSeconds < 120, "Bot search fast enough.");

            // Saves.
            var live = new CheckersRefGame(2, true, false, 1);
            live.PlaySequence(live.LegalSequences()[0]);
            var save = new CheckersRefSave(); save.youWins = 4; live.WriteTo(save);
            var back = CheckersRefGame.FromSave(save);
            Check(back.Tier == 2 && !back.Forced && back.Current == live.Current && back.Starter == 1 && save.youWins == 4, "Save round trip.");
            for (int i = 0; i < 64; i++) Check(back.Cell(i) == live.Cell(i), "Cells round trip.");
            var chainGame = Board(true, 0, "........", "........", "........", "....b.b.", "........", "..b.....", ".r......", "B.......");
            chainGame.Step(S(6, 1), S(4, 3));
            var cs = new CheckersRefSave(); chainGame.WriteTo(cs);
            Check(CheckersRefGame.FromSave(cs).ChainSquare == S(4, 3), "Chain survives a save.");
            string[] names = { "version", "tier", "cells", "light square", "current", "piece", "too many", "chain", "far row" };
            for (int k = 0; k < names.Length; k++)
            {
                var bad = new CheckersRefSave(); live.WriteTo(bad);
                if (k == 0) bad.version = 2;
                if (k == 1) bad.tier = 3;
                if (k == 2) bad.cells = new int[10];
                if (k == 3) bad.cells[0] = 1;
                if (k == 4) bad.current = 2;
                if (k == 5) bad.cells[1] = 9;
                if (k == 6) { for (int sq = 0; sq < 64; sq++) if (CheckersRefGame.Dark(sq)) bad.cells[sq] = 1; }
                if (k == 7) bad.chain = S(5, 0);
                if (k == 8) { bad.cells[S(0, 1)] = 1; }
                bool rejected = false;
                try { CheckersRefGame.FromSave(bad); } catch (ArgumentException) { rejected = true; }
                Check(rejected, "Invalid save accepted: " + names[k]);
            }
            return Assertions;
        }
    }
}
'@
Add-Type -TypeDefinition ($source + "`n" + $checks)
$watch = [Diagnostics.Stopwatch]::StartNew()
$count = [PocketArcade.Tests.CheckersRefChecks]::Run()
Write-Output ("Bot vs random: {0} games, bot {1}, random {2}, draws {3}." -f [PocketArcade.Tests.CheckersRefChecks]::Games, [PocketArcade.Tests.CheckersRefChecks]::BotWins, [PocketArcade.Tests.CheckersRefChecks]::RandomWins, [PocketArcade.Tests.CheckersRefChecks]::Draws)
Write-Output ("PASS: {0} checkers model assertions in {1:N2} seconds. Independent rules only, not original-app parity." -f $count, $watch.Elapsed.TotalSeconds)
