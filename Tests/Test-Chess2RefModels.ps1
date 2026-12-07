$ErrorActionPreference = 'Stop'
# Compiles the Chess (66_CHESS2) reference model with Windows PowerShell's
# C# 5 compiler (same as the other model suites) and checks the move
# generator (perft against published node counts), special rules (castling,
# en passant, promotion), game ends (checkmate, stalemate, repetition,
# 50-move rule, insufficient material, agreed draw), undo, saves, the
# APK-declared tier values and that every bot tier plays legal moves.
$projectRoot = Split-Path $PSScriptRoot -Parent
$source = Get-Content -Raw -LiteralPath (Join-Path $projectRoot 'Assets\Scripts\Chess2RefModels.cs')
$checks = @'
namespace PocketArcade.Tests
{
    using System;
    using System.Collections.Generic;
    public static class Chess2RefChecks
    {
        public static int Assertions, BotGames, BotWins, RandomWins, Draws;
        static void Check(bool value, string message) { Assertions++; if (!value) throw new Exception(message); }
        static int M(string s) { return Chess2RefGame.ParseMove(s); }
        static void PlayAll(Chess2RefGame g, string line) { foreach (var s in line.Split(' ')) { int m = g.FindMove(Chess2RefPos.From(M(s)), Chess2RefPos.To(M(s)), Chess2RefPos.Promo(M(s))); if (m < 0) throw new Exception("Move not legal in test line: " + s + " (" + line + ")"); g.Play(m); } }

        public static int Run()
        {
            // Perft (published counts).
            Check(Chess2RefGame.Perft(Chess2RefPos.FromFen(Chess2RefPos.StartFen), 1) == 20, "perft start 1");
            Check(Chess2RefGame.Perft(Chess2RefPos.FromFen(Chess2RefPos.StartFen), 2) == 400, "perft start 2");
            Check(Chess2RefGame.Perft(Chess2RefPos.FromFen(Chess2RefPos.StartFen), 3) == 8902, "perft start 3");
            string kiwi = "r3k2r/p1ppqpb1/bn2pnp1/3PN3/1p2P3/2N2Q1p/PPPBBPPP/R3K2R w KQkq - 0 1";
            Check(Chess2RefGame.Perft(Chess2RefPos.FromFen(kiwi), 1) == 48, "perft kiwipete 1");
            Check(Chess2RefGame.Perft(Chess2RefPos.FromFen(kiwi), 2) == 2039, "perft kiwipete 2");
            Check(Chess2RefGame.Perft(Chess2RefPos.FromFen(kiwi), 3) == 97862, "perft kiwipete 3");
            Check(Chess2RefGame.Perft(Chess2RefPos.FromFen("8/2p5/3p4/KP5r/1R3p1k/8/4P1P1/8 w - - 0 1"), 4) == 43238, "perft position 3 depth 4");
            Check(Chess2RefGame.Perft(Chess2RefPos.FromFen("r3k2r/Pppp1ppp/1b3nbN/nP6/BBP1P3/q4N2/Pp1P2PP/R2Q1RK1 w kq - 0 1"), 3) == 9467, "perft position 4 depth 3");
            Check(Chess2RefGame.Perft(Chess2RefPos.FromFen("rnbq1k1r/pp1Pbppp/2p5/8/2B5/8/PPP1NnPP/RNBQK2R w KQ - 1 8"), 3) == 62379, "perft position 5 depth 3");

            // Start: 16 pieces each [D numeroPezzi], White moves first.
            var g = new Chess2RefGame(0, true, true);
            Check(g.PieceCount(true) == 16 && g.PieceCount(false) == 16 && g.WhiteToMove && g.IsPlayerTurn, "Start position.");
            Check(g.LegalFrom(Chess2RefGame.ParseSquare("e2")).Count == 2 && g.LegalFrom(Chess2RefGame.ParseSquare("g1")).Count == 2, "Pawn double step and knight jumps.");
            Check(g.FindMove(Chess2RefGame.ParseSquare("e2"), Chess2RefGame.ParseSquare("e5"), 0) < 0, "Pawn cannot move three squares.");

            // Fool's mate.
            g = new Chess2RefGame(0, false, true);
            PlayAll(g, "f2f3 e7e5 g2g4 d8h4");
            Check(g.IsOver && g.Result == Chess2RefGame.BlackWins && g.Reason == Chess2RefGame.ReasonCheckmate, "Fool's mate is checkmate for Black.");

            // Check flag and king square.
            g = new Chess2RefGame(0, false, true);
            PlayAll(g, "e2e4 f7f6 d1h5");
            Check(g.InCheck && !g.IsOver && g.KingSquare(false) == Chess2RefGame.ParseSquare("e8"), "Queen h5 gives check.");
            Check(g.LegalMoves().Count == 1, "Only g7-g6 answers the check.");

            // Castling both ways, not through check, rights lost after the king moves.
            g = new Chess2RefGame(0, false, true, "r3k2r/8/8/8/8/8/8/R3K2R w KQkq - 0 1");
            Check(g.FindMove(60, 62, 0) >= 0 && g.FindMove(60, 58, 0) >= 0, "White may castle both sides.");
            var info = g.Play(g.FindMove(60, 62, 0));
            Check(info.RookFrom == 63 && info.RookTo == 61 && g.PieceAt(61) == 'R' && g.PieceAt(62) == 'K', "Kingside castling moves the rook.");
            g = new Chess2RefGame(0, false, true, "r3k2r/8/8/8/8/8/5r2/R3K2R w KQkq - 0 1");
            Check(g.FindMove(60, 62, 0) < 0 && g.FindMove(60, 58, 0) >= 0, "No castling through an attacked square.");
            g = new Chess2RefGame(0, false, true, "r3k2r/8/8/8/4r3/8/8/R3K2R w KQkq - 0 1");
            Check(g.FindMove(60, 62, 0) < 0 && g.FindMove(60, 58, 0) < 0, "No castling out of check.");
            g = new Chess2RefGame(0, false, true, "r3k2r/8/8/8/8/8/8/R3K2R w KQkq - 0 1");
            PlayAll(g, "e1e2 e8e7 e2e1 e7e8");
            Check(g.FindMove(60, 62, 0) < 0, "Castling right lost after the king moved.");
            g = new Chess2RefGame(0, false, true, "r3k2r/8/8/8/8/8/8/R3K1NR w KQkq - 0 1");
            Check(g.FindMove(60, 62, 0) < 0 && g.FindMove(60, 58, 0) >= 0, "Kingside blocked by the knight.");

            // En passant (only immediately).
            g = new Chess2RefGame(0, false, true);
            PlayAll(g, "e2e4 a7a6 e4e5 d7d5");
            int ep = g.FindMove(Chess2RefGame.ParseSquare("e5"), Chess2RefGame.ParseSquare("d6"), 0);
            Check(ep >= 0, "En passant available right after the double step.");
            info = g.Play(ep);
            Check(info.EnPassant && info.CapturedSquare == Chess2RefGame.ParseSquare("d5") && g.PieceAt(Chess2RefGame.ParseSquare("d5")) == '.', "En passant removes the passed pawn.");
            g = new Chess2RefGame(0, false, true);
            PlayAll(g, "e2e4 a7a6 e4e5 d7d5 h2h3 h7h6");
            Check(g.FindMove(Chess2RefGame.ParseSquare("e5"), Chess2RefGame.ParseSquare("d6"), 0) < 0, "En passant expires.");

            // Promotion with a choice.
            g = new Chess2RefGame(0, false, true, "8/P6k/8/8/8/8/8/K7 w - - 0 1");
            Check(g.NeedsPromotion(8, 0) && g.LegalFrom(8).Count == 4, "Four promotion choices.");
            info = g.Play(g.FindMove(8, 0, Chess2RefPos.PromoCode('n')));
            Check(info.Promotion == 'n' && g.PieceAt(0) == 'N', "Under-promotion to a knight.");
            g = new Chess2RefGame(0, false, true, "8/P6k/8/8/8/8/8/K7 w - - 0 1");
            g.Play(g.FindMove(8, 0, 0));
            Check(g.PieceAt(0) == 'Q', "Default promotion is a queen.");

            // Stalemate.
            g = new Chess2RefGame(0, false, true, "7k/5Q2/6K1/8/8/8/8/8 w - - 0 1");
            g.Play(g.FindMove(Chess2RefGame.ParseSquare("f7"), Chess2RefGame.ParseSquare("e7"), 0));
            Check(!g.IsOver, "Not yet stalemate.");
            g = new Chess2RefGame(0, false, true, "7k/8/6K1/8/8/8/8/5Q2 w - - 0 1");
            g.Play(g.FindMove(Chess2RefGame.ParseSquare("f1"), Chess2RefGame.ParseSquare("f7"), 0));
            Check(g.IsOver && g.Result == Chess2RefGame.Draw && g.Reason == Chess2RefGame.ReasonStalemate, "Stalemate is a draw.");

            // Threefold repetition.
            g = new Chess2RefGame(0, false, true);
            PlayAll(g, "g1f3 g8f6 f3g1 f6g8 g1f3 g8f6 f3g1");
            Check(!g.IsOver, "Two repetitions are not a draw.");
            PlayAll(g, "f6g8");
            Check(g.IsOver && g.Reason == Chess2RefGame.ReasonRepetition, "Third repetition is a draw.");

            // Fifty-move rule (100 plies).
            g = new Chess2RefGame(0, false, true, "k7/8/8/8/8/8/R7/K7 w - - 99 80");
            g.Play(g.FindMove(Chess2RefGame.ParseSquare("a2"), Chess2RefGame.ParseSquare("b2"), 0));
            Check(g.IsOver && g.Reason == Chess2RefGame.ReasonFifty, "Fifty-move rule.");

            // Insufficient material.
            g = new Chess2RefGame(0, false, true, "k7/8/8/8/8/8/1r6/KB6 w - - 0 1");
            g.Play(g.FindMove(56, 49, 0));
            Check(g.IsOver && g.Reason == Chess2RefGame.ReasonMaterial, "K+B v K is a draw.");
            Check(!Chess2RefPos.FromFen("k7/8/8/8/8/8/8/KNN5 w - - 0 1").InsufficientMaterial() && !Chess2RefPos.FromFen("k7/8/8/8/8/8/8/KR6 w - - 0 1").InsufficientMaterial(), "K+R and K+N+N keep material.");
            Check(Chess2RefPos.FromFen("kb6/8/8/8/8/8/8/K1B5 w - - 0 1").InsufficientMaterial() && !Chess2RefPos.FromFen("k1b5/8/8/8/8/8/8/K1B5 w - - 0 1").InsufficientMaterial(), "Bishops on one colour only.");

            // Draw offer: after 15 quiet plies [D table, unit I]; agreed draw.
            g = new Chess2RefGame(0, true, true);
            Check(!g.DrawOfferAvailable, "No draw offer at the start.");
            PlayAll(g, "g1f3 g8f6 b1c3 b8c6 f3g5 f6g4 c3b5 c6b4 g5f3 g4f6 b5c3 b4c6 c3b5 c6b4 a1b1");
            Check(g.DrawOfferAvailable && g.HalfmoveClock == 15, "Draw offer after 15 quiet plies.");
            g.AgreeDraw();
            Check(g.IsOver && g.Result == Chess2RefGame.Draw && g.Reason == Chess2RefGame.ReasonAgreed, "Agreed draw ends the game.");
            Check(new Chess2RefGame(0, true, true).BotAcceptsDraw(), "Bot accepts a level draw.");
            Check(!new Chess2RefGame(0, true, true, "q6k/8/8/8/8/8/8/7K w - - 0 1").BotAcceptsDraw(), "Bot (Black, queen up) declines.");

            // Undo (vs Bot): one undo, takes back the bot reply and the player's move; re-granted after 75 plies.
            g = new Chess2RefGame(0, true, true);
            Check(!g.CanUndo, "Nothing to undo at the start.");
            PlayAll(g, "e2e4 e7e5");
            Check(g.CanUndo && g.Undo() && g.Plies == 0 && g.UndosLeft == 0 && !g.CanUndo, "Undo returns to the start and uses the undo.");
            g = new Chess2RefGame(0, true, false);
            PlayAll(g, "e2e4 e7e5 d2d4");
            Check(g.Undo() && g.Plies == 1 && !g.WhiteToMove, "Undo as Black keeps the bot's opening move.");
            g = new Chess2RefGame(0, true, true);
            PlayAll(g, "e2e4 e7e5"); g.Undo();
            var rng0 = new Random(5);
            for (int i = 0; i < 75 && !g.IsOver; i++) { var lm = g.LegalMoves(); g.Play(lm[rng0.Next(lm.Count)]); }
            Check(g.IsOver || g.UndosLeft == 1, "Undo re-granted after 75 plies [D].");

            // Tier values [D].
            Check(Chess2RefGame.TierCount == 4 && Chess2RefGame.ClampTier(4) == 3 && Chess2RefGame.ClampTier(-1) == 0, "Four tiers.");
            Check(Chess2RefGame.IntervalMin[0] == .25f && Chess2RefGame.IntervalMax[0] == .75f && Chess2RefGame.IntervalMin[1] == .75f && Chess2RefGame.IntervalMin[2] == 1f, "Difficulty intervals.");
            Check(Chess2RefGame.MinimumBotThinkMs == 1000 && Chess2RefGame.UndoGrantPlies == 75 && Chess2RefGame.DrawOfferPlies == 15, "APK constants.");
            var rng = new Random(66);
            int[] depthCount = new int[4];
            for (int i = 0; i < 4000; i++) depthCount[Chess2RefGame.ExtraHardDepth(rng)]++;
            Check(depthCount[3] > 2800 && depthCount[3] < 3200 && depthCount[1] > 380 && depthCount[1] < 640, "Extra Hard depth weights 12.5/12.5/75 %.");
            for (int i = 0; i < 500; i++) { float s = Chess2RefGame.DrawStrength(0, rng); Check(s >= .2f && s <= .9f, "Easy strength range."); }

            // Bots find mate in one on Hard and Extra Hard.
            for (int tier = 2; tier <= 3; tier++)
            {
                var mg = new Chess2RefGame(tier, true, false, "6k1/5ppp/8/8/8/8/5PPP/3R2K1 w - - 0 1");
                int bm = mg.ChooseMove(rng);
                Check(Chess2RefGame.MoveName(bm) == "d1d8", "Tier " + tier + " finds the back-rank mate.");
            }
            // Hard takes a hanging queen.
            var hq = new Chess2RefGame(2, true, false, "4k3/8/8/3q4/8/8/8/3RK3 w - - 0 1");
            Check(Chess2RefGame.MoveName(hq.ChooseMove(rng)) == "d1d5", "Hard captures the free queen.");
            // WebGL time cap: a capped Extra Hard search still returns a legal move quickly.
            var capped = new Chess2RefGame(3, true, false, "r1bq1rk1/pp2bppp/2n1pn2/3p4/2PP4/2N1PN2/PP3PPP/R2QKB1R w KQ - 0 8");
            capped.TimeBudgetMs = 1;
            var capWatch = System.Diagnostics.Stopwatch.StartNew();
            int capMove = capped.ChooseMove(rng);
            Check(capped.LegalMoves().Contains(capMove) && capWatch.ElapsedMilliseconds < 400, "Time-capped search returns a legal move.");

            // Bot games: every tier vs a random mover, legal play to the end or 160 plies.
            var watch = System.Diagnostics.Stopwatch.StartNew();
            for (int tier = 0; tier < 4; tier++)
            {
                var bg = new Chess2RefGame(tier, true, tier % 2 == 0);
                int plies = 0;
                while (!bg.IsOver && plies < 160)
                {
                    int move = bg.IsBotTurn ? bg.ChooseMove(rng) : bg.LegalMoves()[rng.Next(bg.LegalMoves().Count)];
                    Check(bg.LegalMoves().Contains(move), "Bot move must be legal.");
                    bg.Play(move); plies++;
                }
                BotGames++;
                if (bg.IsOver)
                {
                    if (bg.Result == Chess2RefGame.Draw) Draws++;
                    else if ((bg.Result == Chess2RefGame.WhiteWins) == bg.PlayerWhite) RandomWins++; else BotWins++;
                }
            }
            Check(BotWins >= 2, "Bots beat a random mover.");
            Check(watch.Elapsed.TotalSeconds < 240, "Bot search fast enough.");

            // Saves.
            var live = new Chess2RefGame(1, true, false);
            PlayAll(live, "e2e4 c7c5 g1f3");
            var save = new Chess2RefSave(); save.youWins = 2; live.WriteTo(save);
            var back = Chess2RefGame.FromSave(save);
            Check(back.Plies == 3 && back.Tier == 1 && !back.PlayerWhite && !back.WhiteToMove && back.PieceAt(Chess2RefGame.ParseSquare("f3")) == 'N' && save.youWins == 2, "Save round trip.");
            string[] names = { "version", "tier", "null moves", "illegal", "undo", "after end" };
            for (int k = 0; k < names.Length; k++)
            {
                var bad = new Chess2RefSave(); live.WriteTo(bad);
                if (k == 0) bad.version = 2;
                if (k == 1) bad.tier = 4;
                if (k == 2) bad.moves = null;
                if (k == 3) bad.moves = new[] { M("e2e5") };
                if (k == 4) bad.undosLeft = 3;
                if (k == 5) { var mate = new Chess2RefGame(0, false, true); PlayAll(mate, "f2f3 e7e5 g2g4 d8h4"); mate.WriteTo(bad); var list = new List<int>(bad.moves); list.Add(M("a2a3")); bad.moves = list.ToArray(); }
                bool rejected = false;
                try { Chess2RefGame.FromSave(bad); } catch (ArgumentException) { rejected = true; }
                Check(rejected, "Invalid save accepted: " + names[k]);
            }
            var agreed = new Chess2RefGame(0, true, true); agreed.AgreeDraw(); var sa = new Chess2RefSave(); agreed.WriteTo(sa);
            Check(Chess2RefGame.FromSave(sa).Reason == Chess2RefGame.ReasonAgreed, "Agreed draw survives a save.");
            return Assertions;
        }
    }
}
'@
Add-Type -TypeDefinition ($source + "`n" + $checks)
$watch = [Diagnostics.Stopwatch]::StartNew()
$count = [PocketArcade.Tests.Chess2RefChecks]::Run()
Write-Output ("Bot vs random: {0} games, bot {1}, random {2}, draws {3} (others hit the 160-ply cap)." -f [PocketArcade.Tests.Chess2RefChecks]::BotGames, [PocketArcade.Tests.Chess2RefChecks]::BotWins, [PocketArcade.Tests.Chess2RefChecks]::RandomWins, [PocketArcade.Tests.Chess2RefChecks]::Draws)
Write-Output ("PASS: {0} chess model assertions in {1:N2} seconds. Independent rules only, not original-app parity." -f $count, $watch.Elapsed.TotalSeconds)
