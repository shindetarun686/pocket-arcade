$ErrorActionPreference = 'Stop'
$modelSource = Get-Content -LiteralPath (Join-Path $PSScriptRoot '..\Assets\Scripts\SortGameModels.cs') -Raw
$checks = @'
namespace PocketArcade
{
    public static class SortModelChecks
    {
        private static int assertions;
        private static void Check(bool condition, string message) { assertions++; if (!condition) throw new Exception(message); }
        private static bool Equal(int[] a, int[] b)
        { if(a.Length!=b.Length)return false; for(int i=0;i<a.Length;i++)if(a[i]!=b[i])return false; return true; }
        private static void Reject(Action action,string message)
        { bool rejected=false;try{action();}catch(ArgumentException){rejected=true;}Check(rejected,message); }
        public static int Run()
        {
            for(int kind=0;kind<2;kind++)for(int seed=0;seed<200;seed++)
            {
                ColorSortBoard board=kind==0?(ColorSortBoard)new WaterSortBoard(seed):new NutsAndBoltsBoard(seed);
                Check(!board.IsSolved&&!board.CanUndo&&board.Moves==0,"Initial sort state invalid.");
                Check(!board.Move(-1,0)&&!board.Move(0,0)&&!board.Move(0,6),"Invalid transfer accepted.");
                SortMove[] solution=board.InitialSolution();
                foreach(SortMove move in solution)
                {
                    SortBoardSave before=board.ExportSave();
                    Check(board.Move(move.From,move.To),"Known solution contains an illegal transfer.");
                    SortBoardSave after=board.ExportSave();
                    Check(board.Undo()&&Equal(before.cells,board.ExportSave().cells)&&board.Moves==before.moves,"Sort undo failed.");
                    Check(board.Move(move.From,move.To)&&Equal(after.cells,board.ExportSave().cells),"Sort replay diverged.");
                    ColorSortBoard copy=kind==0?(ColorSortBoard)new WaterSortBoard(seed):new NutsAndBoltsBoard(seed);
                    copy.Restore(after);
                    Check(Equal(copy.ExportSave().cells,after.cells)&&copy.Moves==board.Moves&&copy.CanUndo,"Sort restore failed.");
                    after.cells[0]=99;
                    Check(copy.ExportSave().cells[0]!=99,"Save aliases live state.");
                }
                Check(board.IsSolved,"Witness did not solve board.");
                for(int a=0;a<6;a++)for(int b=0;b<6;b++)Check(!board.Move(a,b),"Solved board accepts moves.");
                SortBoardSave invalid=board.ExportSave();invalid.version=99;
                int[] unchanged=board.ExportSave().cells;
                Reject(()=>board.Restore(invalid),"Unknown sort save version accepted.");
                Check(Equal(board.ExportSave().cells,unchanged),"Rejected restore mutated board.");
                invalid=board.ExportSave();invalid.cells[0]=99;
                Reject(()=>board.Restore(invalid),"Corrupt color accepted.");
                invalid=board.ExportSave();invalid.history[0].cells[0]=99;
                Reject(()=>board.Restore(invalid),"Corrupt history accepted.");
            }
            foreach(bool bulk in new[]{true,false})
            {
                ColorSortBoard board=bulk?(ColorSortBoard)new WaterSortBoard(1):new NutsAndBoltsBoard(1);
                SortBoardSave save=board.ExportSave();save.history=new SortUndoData[0];
                save.cells=new[]{0,0,1,1, 1,1,0,0, 2,2,3,3, 3,3,2,2, -1,-1,-1,-1, -1,-1,-1,-1};
                board.Restore(save);Check(board.Move(0,4),"Empty destination refused.");
                Check(board.Count(0)==(bulk?2:3)&&board.Count(4)==(bulk?2:1),"Transfer granularity incorrect.");
                Check(!board.Move(1,4),"Mismatched destination accepted.");
            }
            var doubleBox=new DotsAndBoxesBoard(2,false);
            foreach(int edge in new[]{0,1,2,3,6,8})Check(doubleBox.Play(edge),"Double capture setup failed.");
            int player=doubleBox.CurrentPlayer;
            Check(doubleBox.Play(7)&&doubleBox.Score(player)==2&&doubleBox.CurrentPlayer==player,"Double capture or extra turn failed.");
            Check(doubleBox.Undo()&&doubleBox.Score(player)==0&&doubleBox.CurrentPlayer==player,"Double capture undo failed.");
            for(int size=2;size<=5;size++)for(int seed=0;seed<60;seed++)
            {
                var random=new Random(seed);var board=new DotsAndBoxesBoard(size,seed%2==0);
                Check(!board.Play(-1)&&!board.Play(board.EdgeCount),"Invalid edge accepted.");
                while(!board.IsComplete)
                {
                    int edge;
                    if(board.AgainstComputer&&board.CurrentPlayer==2)edge=board.ChooseComputerMove(random);
                    else { var legal=new List<int>();for(int i=0;i<board.EdgeCount;i++)if(board.CanPlay(i))legal.Add(i);edge=legal[random.Next(legal.Count)]; }
                    Check(board.CanPlay(edge),"CPU or random policy chose illegal edge.");
                    int previousPlayer=board.CurrentPlayer,beforeScore=board.Score(previousPlayer);
                    DotsAndBoxesSave before=board.ExportSave();
                    Check(board.Play(edge)&&!board.Play(edge),"Edge validation failed.");
                    Check(board.CurrentPlayer==(board.Score(previousPlayer)>beforeScore?previousPlayer:3-previousPlayer),"Turn retention incorrect.");
                    DotsAndBoxesSave after=board.ExportSave();
                    var copy=DotsAndBoxesBoard.FromSave(after);
                    Check(copy.CurrentPlayer==board.CurrentPlayer&&copy.Score(1)==board.Score(1)&&copy.Score(2)==board.Score(2),"Dots restore diverged.");
                    Check(board.Undo()&&Equal(board.ExportSave().playedEdges,before.playedEdges)&&board.Play(edge),"Dots undo/replay failed.");
                }
                Check(board.Score(1)+board.Score(2)==size*size,"Completed board has unowned boxes.");
                Check(board.Winner==(board.Score(1)==board.Score(2)?0:board.Score(1)>board.Score(2)?1:2),"Winner incorrect.");
                Check(!board.Play(0)&&board.ChooseComputerMove(random)==-1,"Terminal input accepted.");
                DotsAndBoxesSave bad=board.ExportSave();bad.playedEdges[1]=bad.playedEdges[0];
                Reject(()=>DotsAndBoxesBoard.FromSave(bad),"Duplicate saved edge accepted.");
            }
            return assertions;
        }
    }
}
'@
Add-Type -TypeDefinition ($modelSource + "`n" + $checks)
$count=[PocketArcade.SortModelChecks]::Run()
Write-Output "PASS: $count sort/dots model assertions. Independent rules only, not original-app parity."
