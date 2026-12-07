$ErrorActionPreference = 'Stop'
# Portable model-only checks: PowerShell 5.1 / C# 5, no Unity player required.
$checks = @'
public static class ReferenceDuelDotsChecks
{
    public static int Assertions;
    public static long MaximumAiMilliseconds;
    private static void Check(bool value, string message)
    { Assertions++; if (!value) throw new System.Exception(message); }
    private static bool Equal(int[] a, int[] b)
    {
        if (a.Length != b.Length) return false;
        for (int i = 0; i < a.Length; i++) if (a[i] != b[i]) return false;
        return true;
    }
    private static DuelBoard NewDuel(int kind)
    { return kind == 0 ? (DuelBoard)new TicTacToeBoard() : kind == 1 ? (DuelBoard)new ConnectFourBoard() : new ReversiBoard(); }
    public static int Run()
    {
        int[,] depths = { { 0, 2, 5, 7, 9 }, { 0, 2, 5, 6, 7 }, { 0, 2, 4, 5, 6 } };
        for (int kind = 0; kind < 3; kind++)
        {
            var configurations = new System.Collections.Generic.HashSet<string>();
            for (int tier = 0; tier < 5; tier++)
            {
                DuelBoard board = NewDuel(kind);
                Check(board.SearchDepthForStrength(tier) == depths[kind, tier], "Search profile differs from documented tier.");
                Check(board.AllowsUndoForStrength(tier) == !(kind == 0 && tier >= 3), "Tic top-tier take-back policy missing.");
                configurations.Add(board.SearchDepthForStrength(tier) + ":" + board.AllowsUndoForStrength(tier));
                for (int turn = 0; turn < 3 && board.Result == 0; turn++)
                {
                    int[] cells = board.Cells, moves = board.ExportMoves();
                    int player = board.CurrentPlayer, result = board.Result;
                    var watch = System.Diagnostics.Stopwatch.StartNew();
                    int move = board.ChooseMove(tier, new System.Random(146 + turn));
                    watch.Stop();
                    MaximumAiMilliseconds = System.Math.Max(MaximumAiMilliseconds, watch.ElapsedMilliseconds);
                    Check(System.Array.IndexOf(board.LegalMoves(), move) >= 0, "Tier AI selected an illegal move.");
                    Check(Equal(cells, board.Cells) && Equal(moves, board.ExportMoves()) && player == board.CurrentPlayer && result == board.Result,
                        "Tier AI mutated the live position while searching.");
                    Check(board.Move(move), "Tier AI move could not be played.");
                    DuelBoard restored = NewDuel(kind); restored.RestoreMoves(board.ExportMoves());
                    Check(Equal(restored.Cells, board.Cells) && restored.CurrentPlayer == board.CurrentPlayer && restored.Result == board.Result,
                        "Tier transcript restore changed the board.");
                }
            }
            Check(configurations.Count == 5, "Duel does not have five distinct search/assistance profiles.");
        }
        for (int tier = 1; tier < 5; tier++)
        {
            var tic = new TicTacToeBoard(); tic.RestoreMoves(new int[] { 0, 4, 1, 5 });
            Check(tic.ChooseMove(tier, new System.Random(5)) == 2, "Non-random Tic tier missed immediate win.");
            var four = new ConnectFourBoard(); four.RestoreMoves(new int[] { 0, 1, 0, 1, 0, 2 });
            Check(four.ChooseMove(tier, new System.Random(5)) == 0, "Non-random Connect tier missed immediate win.");
        }
        var sizes = new System.Collections.Generic.HashSet<int>();
        for (int tier = 0; tier < 5; tier++)
        {
            int size = tier + 3; sizes.Add(size);
            var board = new DotsAndBoxesBoard(size, true);
            Check(board.Size == size && board.EdgeCount == 2 * size * (size + 1), "Dots tier dimensions are wrong.");
            var random = new System.Random(923 + tier);
            while (!board.IsComplete)
            {
                int move;
                if (board.CurrentPlayer == 2) move = board.ChooseComputerMove(random);
                else
                {
                    var legal = new System.Collections.Generic.List<int>();
                    for (int edge = 0; edge < board.EdgeCount; edge++) if (board.CanPlay(edge)) legal.Add(edge);
                    move = legal[random.Next(legal.Count)];
                }
                Check(board.CanPlay(move) && board.Play(move), "Dots tier could not apply legal move.");
                DotsAndBoxesBoard restored = DotsAndBoxesBoard.FromSave(board.ExportSave());
                Check(restored.Size == size && restored.Moves == board.Moves && restored.CurrentPlayer == board.CurrentPlayer,
                    "Dots tier restore lost dimensions, turn or history.");
                for (int edge = 0; edge < board.EdgeCount; edge++)
                    Check(restored.EdgeOwner(edge) == board.EdgeOwner(edge), "Dots tier restore lost an edge owner.");
                Check(restored.Score(1) == board.Score(1) && restored.Score(2) == board.Score(2), "Dots tier restore lost captured boxes.");
            }
            Check(board.Score(1) + board.Score(2) == size * size, "Complete Dots tier did not claim every box.");
            Check(board.ChooseComputerMove(random) == -1, "Completed Dots tier still offered a CPU move.");
            Check(board.Undo() && !board.IsComplete, "Dots tier terminal undo failed.");
        }
        Check(sizes.Count == 5, "Dots has fewer than five real board sizes.");
        Check(new DotsAndBoxesBoard(2, false).EdgeCount == 12, "Legacy small Dots model support changed.");
        bool rejected = false;
        try { new DotsAndBoxesBoard(8, false); } catch (System.ArgumentException) { rejected = true; }
        Check(rejected, "Oversized Dots board was not bounded.");
        rejected = false;
        try { DotsAndBoxesBoard.FromSave(new DotsAndBoxesSave { size = 8, playedEdges = new int[0] }); }
        catch (System.ArgumentException) { rejected = true; }
        Check(rejected, "Oversized saved Dots board was not bounded.");
        return Assertions;
    }
}
'@
$sources = @(
    Get-Content -Raw (Join-Path $PSScriptRoot '..\Assets\Scripts\DuelGameModels.cs')
    Get-Content -Raw (Join-Path $PSScriptRoot '..\Assets\Scripts\SortGameModels.cs')
)
# Place model-only types in one C# 5 compilation without duplicate file usings.
$combined = ($sources -join "`n").Replace('using System;', '').Replace('using System.Collections.Generic;', '')
$combined = "using System;`nusing System.Collections.Generic;`n" + $combined + "`nnamespace PocketArcade {`n" + $checks + "`n}"
Add-Type -TypeDefinition $combined
$count = [PocketArcade.ReferenceDuelDotsChecks]::Run()
Write-Output ('PASS: ' + $count + ' reference duel / Dots difficulty assertions. Maximum model AI search: ' + [PocketArcade.ReferenceDuelDotsChecks]::MaximumAiMilliseconds + ' ms.')
