$ErrorActionPreference = 'Stop'
# Keep all model checks portable to Windows PowerShell 5.1's C# compiler.
$checks = @'
using System;
using System.Collections.Generic;
using PocketArcade;

public static class DuelModelChecks
{
    public static int Assertions;
    private static void Check(bool condition, string message)
    { Assertions++; if (!condition) throw new Exception(message); }
    private static bool Equal(int[] a, int[] b)
    { if (a.Length != b.Length) return false; for (int i=0;i<a.Length;i++) if(a[i]!=b[i]) return false; return true; }
    private static void Sequence(DuelBoard board, int[] moves)
    { foreach (int move in moves) Check(board.Move(move), "Legal sequence was rejected."); }
    private static int LineWinner(DuelBoard board, int length)
    {
        int[] dr = {0,1,1,1}, dc = {1,0,1,-1};
        for (int r=0;r<board.Rows;r++) for(int c=0;c<board.Columns;c++)
            for(int d=0;d<4;d++)
            {
                int value=board.Cell(r*board.Columns+c);
                if(value<=0) continue;
                bool line=true;
                for(int n=1;n<length;n++)
                {
                    int nr=r+n*dr[d], nc=c+n*dc[d];
                    if(nr<0||nr>=board.Rows||nc<0||nc>=board.Columns||board.Cell(nr*board.Columns+nc)!=value) {line=false;break;}
                }
                if(line)return value;
            }
        return 0;
    }
    private static DuelBoard NewBoard(int kind)
    {return kind==0?(DuelBoard)new TicTacToeBoard():kind==1?(DuelBoard)new ConnectFourBoard():new ReversiBoard();}

    public static int Run()
    {
        var tic=new TicTacToeBoard();
        Check(!tic.Move(-1)&&!tic.Move(9),"Out-of-range tic move accepted.");
        Sequence(tic,new int[]{0,3,1,4,2});
        Check(tic.Result==1&&tic.WinningCells.Length==3,"Tic row winner missing.");
        Check(!tic.Move(8)&&tic.LegalMoves().Length==0,"Tic accepted move after game over.");
        Check(tic.Undo()&&tic.Result==0&&tic.CurrentPlayer==1,"Tic terminal undo failed.");
        tic.RestoreMoves(new int[]{0,4,1,5});
        Check(tic.ChooseMove(1,new Random(1))==2,"Medium CPU missed instant win.");
        tic.RestoreMoves(new int[]{0,4,1});
        Check(tic.ChooseMove(2,new Random(1))==2,"Hard CPU failed to block line.");
        tic.RestoreMoves(new int[]{0,1,2,4,3,5,7,6,8});
        Check(tic.Result==3,"Full tic draw not detected.");
        int[] before=tic.Cells;
        bool rejected=false;
        try {tic.RestoreMoves(new int[]{0,0});}catch(ArgumentException){rejected=true;}
        Check(rejected&&Equal(before,tic.Cells),"Invalid restore must be atomic.");
        rejected=false;try{tic.RestoreMoves(null);}catch(ArgumentException){rejected=true;}
        Check(rejected,"Null transcript accepted.");
        int[] leaked=tic.Cells;leaked[0]=100;
        Check(tic.Cell(0)!=100,"Cells getter leaks writable state.");
        foreach(int cpu in new int[]{1,2}) CheckUnbeatable(new int[0],cpu);

        var four=new ConnectFourBoard();
        Sequence(four,new int[]{0,1,0,1,0,1,0});
        Check(four.Result==1&&four.WinningCells.Length==4,"Vertical Connect Four win missed.");
        four.Reset();Sequence(four,new int[]{0,0,1,1,2,2,3});
        Check(four.Result==1,"Horizontal Connect Four win missed.");
        four.Reset();Sequence(four,new int[]{0,1,1,2,3,2,2,3,4,3,3});
        Check(four.Result==1,"Diagonal Connect Four win missed.");
        four.Reset();Sequence(four,new int[]{2,2,2,2,2,2});
        Check(!four.Move(2)&&four.LegalMoves().Length==6,"Full column accepted.");
        Check(!four.Move(-1)&&!four.Move(7),"Out-of-range column accepted.");
        four.Reset();Sequence(four,new int[]{0,1,0,1,0,2});
        Check(four.ChooseMove(1,new Random(1))==0,"Medium Connect CPU missed immediate win.");
        four.Reset();Sequence(four,new int[]{0,1,0,1,0});
        Check(four.ChooseMove(2,new Random(1))==0,"Hard Connect CPU missed block.");

        var rev=new ReversiBoard();
        Check(rev.Count(1)==2&&rev.Count(2)==2&&rev.CurrentPlayer==1,"Reversi initial position wrong.");
        Check(Equal(rev.LegalMoves(),new int[]{19,26,37,44}),"Reversi opening legal moves wrong.");
        Check(!rev.Move(0)&&!rev.Move(27),"Non-capturing or occupied Reversi move accepted.");
        Check(rev.Flips(19,1).Length==1&&rev.Move(19),"Opening capture rejected.");
        Check(rev.Count(1)==4&&rev.Count(2)==1&&rev.Cell(27)==1,"Opening capture did not flip.");
        Check(rev.Undo()&&rev.Count(1)==2&&rev.Count(2)==2,"Reversi undo did not restore flipped discs.");

        bool sawPass=false,sawEarlyEnd=false,sawDraw=false,sawMultiDirection=false;
        var random=new Random(57081);
        for(int kind=0;kind<3;kind++) for(int game=0;game<250;game++)
        {
            DuelBoard board=NewBoard(kind);
            var initial=board.Cells;
            while(board.Result==0)
            {
                int[] legal=board.LegalMoves();
                Check(legal.Length>0,"Ongoing board has no legal move.");
                int move=legal[random.Next(legal.Length)];
                int player=board.CurrentPlayer;
                int oldCount=board.Count(1)+board.Count(2);
                int oldTranscript=board.MoveCount;
                int[] oldCells=board.Cells;
                int[] flips=kind==2?((ReversiBoard)board).Flips(move,player):new int[0];
                if(kind==2)
                {
                    var directions=new HashSet<int>();
                    foreach(int flip in flips)
                    { int dr=Math.Sign(flip/8-move/8),dc=Math.Sign(flip%8-move%8); directions.Add((dr+1)*3+dc+1); }
                    if(directions.Count>1)sawMultiDirection=true;
                }
                Check(board.Move(move),"Random legal move rejected.");
                Check(board.MoveCount==oldTranscript+1,"Move transcript count incorrect.");
                Check(board.Count(1)+board.Count(2)==oldCount+1,"Move must fill exactly one square.");
                if(kind==2)
                {
                    foreach(int flip in flips)Check(board.Cell(flip)==player,"A bracketed disc was not flipped.");
                    for(int i=0;i<64;i++) if(i!=move&&Array.IndexOf(flips,i)<0)
                        Check(board.Cell(i)==oldCells[i],"Reversi changed an unbracketed disc.");
                    if(board.Result==0&&board.CurrentPlayer==player)sawPass=true;
                    if(board.Result!=0&&board.Count(1)+board.Count(2)<64)sawEarlyEnd=true;
                }
                else
                {
                    int winner=LineWinner(board,kind==0?3:4);
                    Check(winner==0?(board.Result==0||board.Result==3):board.Result==winner,"Line result disagrees with independent oracle.");
                    if(kind==1)for(int col=0;col<7;col++)for(int row=0;row<5;row++)
                        Check(board.Cell(row*7+col)==0||board.Cell((row+1)*7+col)!=0,"Connect Four gravity gap found.");
                }
                DuelBoard restored=NewBoard(kind);restored.RestoreMoves(board.ExportMoves());
                Check(Equal(board.Cells,restored.Cells)&&board.Result==restored.Result&&board.CurrentPlayer==restored.CurrentPlayer,"Transcript restore lost state.");
                Check(board.Undo()&&Equal(board.Cells,oldCells)&&board.CurrentPlayer==player,"Undo failed to restore exact pre-move position.");
                Check(board.Move(move),"Replay after undo failed.");
            }
            if(board.Result==3)sawDraw=true;
            Check(board.LegalMoves().Length==0,"Ended game still returns legal moves.");
            Check(!board.Move(0),"Ended game accepts moves.");
            if(kind==2)
            {
                int one=board.Count(1),two=board.Count(2);
                Check(board.Result==(one==two?3:one>two?1:2),"Reversi majority result wrong.");
                for(int i=0;i<64;i++)Check(((ReversiBoard)board).Flips(i,1).Length==0&&((ReversiBoard)board).Flips(i,2).Length==0,"Reversi ended while a player could move.");
            }
            while(board.CanUndo)Check(board.Undo(),"Undo chain broke.");
            Check(Equal(initial,board.Cells)&&!board.Undo(),"Undo chain did not reach initial board.");
        }
        Check(sawPass,"Random Reversi tests did not cover automatic pass.");
        Check(sawEarlyEnd,"Random Reversi tests did not cover non-full terminal position.");
        Check(sawMultiDirection,"Reversi tests missed multi-direction flips.");
        Check(sawDraw,"Random tests did not cover draw.");
        for(int kind=0;kind<3;kind++)for(int strength=0;strength<3;strength++)
        {
            DuelBoard board=NewBoard(kind);
            for(int turn=0;turn<8&&board.Result==0;turn++)
            {
                int[] beforeMoves=board.ExportMoves(), beforeCells=board.Cells;
                int choice=board.ChooseMove(strength,new Random(turn));
                Check(Array.IndexOf(board.LegalMoves(),choice)>=0,"CPU chose an illegal move.");
                Check(Equal(board.Cells,beforeCells)&&Equal(board.ExportMoves(),beforeMoves),"CPU search mutated live board.");
                Check(board.Move(choice),"CPU move could not be applied.");
            }
        }
        return Assertions;
    }

    private static void CheckUnbeatable(int[] transcript,int cpu)
    {
        var board=new TicTacToeBoard();board.RestoreMoves(transcript);
        if(board.Result!=0){Check(board.Result==cpu||board.Result==3,"Hard tic CPU can be beaten.");return;}
        int[] choices=board.CurrentPlayer==cpu?new int[]{board.ChooseMove(2,new Random(0))}:board.LegalMoves();
        foreach(int move in choices)
        {var next=new List<int>(transcript);next.Add(move);CheckUnbeatable(next.ToArray(),cpu);}
    }
}
'@
$modelSource = Get-Content (Join-Path $PSScriptRoot '..\Assets\Scripts\DuelGameModels.cs') -Raw
$checks = $checks.Replace('using System;', '').Replace('using System.Collections.Generic;', '').Replace('using PocketArcade;', '')
$combined = $modelSource + "`nnamespace PocketArcade {`n" + $checks + "`n}"
Add-Type -TypeDefinition $combined
$count = [PocketArcade.DuelModelChecks]::Run()
Write-Output "Duel model checks passed: $count assertions."
