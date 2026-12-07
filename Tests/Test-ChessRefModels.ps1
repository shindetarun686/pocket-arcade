$ErrorActionPreference = 'Stop'
# Compiles the recorded-style Chess Puzzles model with Windows PowerShell's C# 5
# compiler (same as the other model suites) and checks move rules, every
# library puzzle (unique mate in one / unique key for mate in two, stored bot
# defence, final mate) in all four mirror/colour variants, play flow and saves.
$projectRoot = Split-Path $PSScriptRoot -Parent
$source = Get-Content -Raw -LiteralPath (Join-Path $projectRoot 'Assets\Scripts\ChessRefModels.cs')
$checks = @'
namespace PocketArcade.Tests
{
    using System;
    using System.Collections.Generic;
    public static class ChessRefChecks
    {
        public static int Assertions;
        static void Check(bool value, string message) { Assertions++; if (!value) throw new Exception(message); }
        static bool Rejects(ChessRefSave save)
        {
            try { ChessRefGame.FromSave(save); return false; } catch (ArgumentException) { return true; }
        }
        static void CheckPuzzle(ChessRefPuzzle p, string label)
        {
            var b = p.Board; bool w = p.WhiteToMove;
            Check(ChessRef.King(b, true) >= 0 && ChessRef.King(b, false) >= 0, label + ": kings missing.");
            Check(!ChessRef.InCheck(b, !w), label + ": side not to move is in check.");
            Check(p.Line.Length == 1 || p.Line.Length == 3, label + ": unexpected line length.");
            for (int f = 0; f < 8; f++) Check(char.ToLowerInvariant(b[f]) != 'p' && char.ToLowerInvariant(b[56 + f]) != 'p', label + ": pawn on a back rank.");
            if (p.Line.Length == 1)
            {
                var mates = ChessRef.MatesInOne(b, w);
                Check(mates.Count == 1 && mates[0] == p.Line[0], label + ": mate in one is not unique.");
                return;
            }
            Check(!ChessRef.HasMateInOne(b, w), label + ": mate in two has a mate in one.");
            int keys = 0;
            foreach (int move in ChessRef.Legal(b, w)) if (ChessRef.ForcesMateInTwo(b, w, move)) { keys++; Check(move == p.Line[0], label + ": other key move " + ChessRef.MoveName(move)); }
            Check(keys == 1, label + ": key move is not unique.");
            var afterKey = ChessRef.Apply(b, p.Line[0]);
            Check(ChessRef.IsLegalMove(afterKey, !w, p.Line[1]), label + ": stored defence is illegal.");
            var afterReply = ChessRef.Apply(afterKey, p.Line[1]);
            Check(ChessRef.IsLegalMove(afterReply, w, p.Line[2]) && ChessRef.GivesMate(afterReply, w, p.Line[2]), label + ": stored final move does not mate.");
        }
        public static int Run()
        {
            // Basic rules.
            var start = ChessRef.ParseBoard("rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR");
            Check(ChessRef.Legal(start, true).Count == 20 && ChessRef.Legal(start, false).Count == 20, "Opening move count is not 20.");
            Check(ChessRef.BoardText(start) == "rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR", "Board text round trip failed.");
            Check(ChessRef.ParseMove("e2e4") == ChessRef.MakeMove(52, 36) && ChessRef.MoveName(ChessRef.MakeMove(52, 36)) == "e2e4", "Move notation wrong.");
            var scholar = ChessRef.ParseBoard("r1bqkb1r/pppp1ppp/2n2n2/4p2Q/2B1P3/8/PPPP1PPP/RNB1K1NR");
            Check(ChessRef.GivesMate(scholar, true, ChessRef.ParseMove("h5f7")), "Scholar's mate not detected.");
            Check(!ChessRef.GivesMate(scholar, true, ChessRef.ParseMove("h5h7")), "Non-mate reported as mate.");
            var pinned = ChessRef.ParseBoard("4r1k1/8/8/8/8/8/4B3/4K3");
            Check(ChessRef.LegalFrom(pinned, true, ChessRef.ParseSquare("e2")).Count == 0, "Pinned bishop may move.");
            var promote = ChessRef.Apply(ChessRef.ParseBoard("8/4P3/8/8/8/8/8/k1K5"), ChessRef.ParseMove("e7e8"));
            Check(promote[ChessRef.ParseSquare("e8")] == 'Q', "Pawn did not promote to a queen.");
            var stalemate = ChessRef.ParseBoard("k7/2Q5/1K6/8/8/8/8/8");
            Check(!ChessRef.InCheck(stalemate, false) && !ChessRef.HasLegal(stalemate, false) && !ChessRef.IsMated(stalemate, false), "Stalemate handled as mate.");
            Check(ChessRef.TransformSquare(ChessRef.ParseSquare("a1"), true, true) == ChessRef.ParseSquare("h8"), "Transform wrong.");

            // Every library puzzle in every variant.
            var lists = new[] { ChessRefLibrary.MateInOne, ChessRefLibrary.MateInTwo, ChessRefLibrary.MateInTwoLarge };
            for (int l = 0; l < lists.Length; l++)
            {
                Check(lists[l].Length >= 24 && lists[l].Length % 4 != 3, "Library list " + l + " too small or bad length.");
                var seen = new HashSet<string>();
                foreach (var entry in lists[l])
                {
                    var p = ChessRefLibrary.Parse(entry);
                    Check(p.MateIn == (l == 0 ? 1 : 2), "Wrong mate depth: " + entry);
                    Check(seen.Add(ChessRef.BoardText(p.Board)), "Duplicate puzzle: " + entry);
                    for (int v = 0; v < 4; v++)
                    {
                        var t = new ChessRefPuzzle();
                        bool mirror = (v & 1) != 0, swap = (v & 2) != 0;
                        t.Board = ChessRef.TransformBoard(p.Board, mirror, swap); t.WhiteToMove = swap ? !p.WhiteToMove : p.WhiteToMove;
                        t.Line = new int[p.Line.Length];
                        for (int i = 0; i < p.Line.Length; i++) t.Line[i] = ChessRef.TransformMove(p.Line[i], mirror, swap);
                        CheckPuzzle(t, entry + " v" + v);
                    }
                }
            }
            // Serial mapping: tiers draw distinct puzzles for four passes, both colours appear.
            for (int tier = 0; tier <= 4; tier++)
            {
                var keys = new HashSet<string>(); bool white = false, black = false;
                int len = ChessRefLibrary.ListFor(tier).Length;
                for (int s = 0; s < len * 4; s++)
                {
                    var p = ChessRefLibrary.For(tier, s);
                    Check(keys.Add(ChessRef.BoardText(p.Board) + p.WhiteToMove), "Tier " + tier + " repeats a puzzle at serial " + s);
                    if (p.WhiteToMove) white = true; else black = true;
                    Check(p.MateIn == (tier == 0 ? 1 : 2), "Tier " + tier + " has the wrong depth.");
                }
                Check(white && black, "Tier " + tier + " lacks a colour.");
            }

            // Play flow on Medium puzzles.
            for (int s = 0; s < 8; s++)
            {
                var game = new ChessRefGame(1, s);
                bool w = game.PlayerIsWhite;
                Check(game.IsPlayerTurn && game.MovesLeft == 2 && game.HintMove == game.Puzzle.Line[0], "Initial state wrong.");
                int wrong = -1;
                foreach (int m in ChessRef.Legal(game.BoardCopy(), w)) if (m != game.Puzzle.Line[0]) { wrong = m; break; }
                Check(game.TryPlayerMove(wrong) == ChessRefGame.MoveWrong && game.Ply == 0, "Wrong move accepted.");
                int foreign = -1;
                for (int sq = 0; sq < 64 && foreign < 0; sq++)
                    if (ChessRef.Owns(game.PieceAt(sq), !w)) foreach (int m in ChessRef.LegalFrom(game.BoardCopy(), !w, sq)) { foreign = m; break; }
                if (foreign >= 0) Check(game.TryPlayerMove(foreign) == ChessRefGame.MoveIllegal, "Opponent piece moved.");
                Check(game.TryPlayerMove(game.Puzzle.Line[0]) == ChessRefGame.MoveContinue && !game.IsPlayerTurn, "Key move rejected.");
                Check(game.TryPlayerMove(game.Puzzle.Line[2]) == ChessRefGame.MoveIllegal, "Moved twice.");
                var mid = game.Save();
                Check(game.BotReply() == game.Puzzle.Line[1] && game.IsPlayerTurn && game.MovesLeft == 1, "Bot did not defend as stored.");
                var restored = ChessRefGame.FromSave(mid);
                Check(restored.Ply == 1 && !restored.IsPlayerTurn, "Mid-puzzle save lost.");
                // Any mate is accepted on the final move.
                var mates = ChessRef.MatesInOne(game.BoardCopy(), w);
                Check(mates.Contains(game.Puzzle.Line[2]), "Stored mate missing.");
                Check(game.TryPlayerMove(mates[mates.Count - 1]) == ChessRefGame.MoveSolved && game.IsSolved && game.InCheck(!w), "Final mate not solved.");
                Check(game.BotReply() == -1 && game.TryPlayerMove(wrong) == ChessRefGame.MoveIllegal, "Solved game still playable.");
                var saved = game.Save(); saved.usedSolution = true;
                var back = ChessRefGame.FromSave(saved);
                Check(back.IsSolved && back.UsedSolution && back.Ply == 3, "Solved save lost.");
            }
            var easy = new ChessRefGame(0, 3);
            Check(easy.TryPlayerMove(easy.Puzzle.Line[0]) == ChessRefGame.MoveSolved, "Mate in one not solved.");
            var bad = new ChessRefGame(1, 0).Save(); bad.played = new[] { 5 };
            Check(Rejects(bad), "Illegal saved move accepted.");
            bad = new ChessRefGame(1, 0).Save(); bad.version = 1;
            Check(Rejects(bad), "Old save version accepted.");
            Check(Rejects(null), "Null save accepted.");
            return Assertions;
        }
    }
}
'@
Add-Type -TypeDefinition ($source + "`n" + $checks)
$watch = [Diagnostics.Stopwatch]::StartNew()
$count = [PocketArcade.Tests.ChessRefChecks]::Run()
Write-Output ("PASS: {0} recorded-style Chess Puzzles model assertions in {1:N2} seconds. Independent rules and generated puzzles, not original-app parity." -f $count, $watch.Elapsed.TotalSeconds)
