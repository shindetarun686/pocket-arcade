$ErrorActionPreference = 'Stop'
$source = Get-Content -LiteralPath (Join-Path $PSScriptRoot '..\Assets\Scripts\BatchOneModels.cs') -Raw
$checks = @'
namespace PocketArcade
{
    public static class BatchOneModelChecks
    {
        private static int assertions;
        private static void Check(bool value, string message) { assertions++; if (!value) throw new Exception(message); }
        public static int Run()
        {
            for (int difficulty = 0; difficulty < 5; difficulty++)
            {
                var blocks = new BlockFillBoard(difficulty); int guard = 0;
                while (!blocks.IsSolved && guard++ < 100) { int hint = blocks.Hint(); Check(hint >= 0 && blocks.Place(hint), "Block Fill witness failed."); }
                Check(blocks.IsSolved, "Block Fill did not complete.");
                var restoredBlocks = BlockFillBoard.FromSave(blocks.Save()); Check(restoredBlocks.IsSolved, "Block Fill save lost completion.");

                for (int seed = 0; seed < 20; seed++)
                {
                    var colors = new MultiFillBoard(seed, difficulty); guard = 0;
                    while (!colors.IsSolved && guard++ < 200) { int choice = colors.Hint(); Check(colors.Choose(choice), "Multi-Color Fill hint failed."); }
                    Check(colors.IsSolved, "Multi-Color Fill did not converge.");
                    Check(MultiFillBoard.FromSave(colors.Save()).IsSolved, "Multi-Color Fill save lost completion.");
                }

                var escape = new EscapeBoard(difficulty);
                Check(escape.Move(1, -1), "Escape first blocker failed.");
                Check(escape.Move(2, 1), "Escape second blocker failed.");
                Check(escape.Move(3, -1), "Escape third blocker failed.");
                for (int i = 0; i < 4; i++) Check(escape.Move(0, 1), "Escape target move failed.");
                Check(escape.IsSolved && EscapeBoard.FromSave(escape.Save()).IsSolved, "Escape did not solve or restore.");

                var chess = new ChessPuzzleBoard(difficulty);
                Check(!chess.TryMove(chess.QueenFrom, chess.MateSquare - 1) && chess.Mistakes == 1, "Chess rejected-move state failed.");
                Check(chess.TryMove(chess.QueenFrom, chess.MateSquare) && chess.IsSolved, "Chess mating move failed.");
                Check(ChessPuzzleBoard.FromSave(chess.Save()).IsSolved, "Chess save lost completion.");
            }
            return assertions;
        }
    }
}
'@
Add-Type -TypeDefinition ($source + "`n" + $checks)
$watch = [Diagnostics.Stopwatch]::StartNew()
$count = [PocketArcade.BatchOneModelChecks]::Run()
Write-Output "PASS: $count Batch 1 model assertions in $([Math]::Round($watch.Elapsed.TotalSeconds, 2)) seconds. The four new games are independent prototypes because original runtime rules remain unavailable."
