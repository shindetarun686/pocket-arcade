$ErrorActionPreference='Stop'
$source=Get-Content -LiteralPath (Join-Path $PSScriptRoot '..\Assets\Scripts\LogicPuzzleModels.cs') -Raw
$checks=@'
namespace PocketArcade
{
    public static class LogicModelChecks
    {
        private static int assertions;
        private static void Check(bool condition,string message){assertions++;if(!condition)throw new Exception(message);}
        private static bool Equal(int[] a,int[] b){if(a.Length!=b.Length)return false;for(int i=0;i<a.Length;i++)if(a[i]!=b[i])return false;return true;}
        private static void Reject(Action action,string message){bool rejected=false;try{action();}catch(ArgumentException){rejected=true;}Check(rejected,message);}
        private static bool SolvePets(PetdokuBoard board,int row,int columns,int colors,int previous,int[] solution)
        {
            if(row==PetdokuBoard.Size)return true;
            for(int c=0;c<PetdokuBoard.Size;c++)
            {
                int region=board.Region(row*PetdokuBoard.Size+c);
                if((columns&(1<<c))!=0||(colors&(1<<region))!=0||(row>0&&Math.Abs(c-previous)<=1))continue;
                solution[row]=c;
                if(SolvePets(board,row+1,columns|(1<<c),colors|(1<<region),c,solution))return true;
            }
            return false;
        }
        private static bool SolveRectangles(ShikakuBoard board)
        {
            if(board.IsSolved)return true;
            int clue=-1;for(int i=0;i<36;i++)if(board.Clue(i)>0&&board.Owner(i)==0){clue=i;break;}
            if(clue<0)return false;
            int area=board.Clue(clue);
            for(int height=1;height<=6;height++)if(area%height==0&&area/height<=6)
            {
                int width=area/height;
                for(int row=0;row+height<=6;row++)for(int col=0;col+width<=6;col++)
                {
                    if(clue/6<row||clue/6>=row+height||clue%6<col||clue%6>=col+width)continue;
                    if(board.PlaceRectangle(row*6+col,(row+height-1)*6+col+width-1))
                    {if(SolveRectangles(board))return true;board.Undo();}
                }
            }
            return false;
        }
        public static int Run()
        {
            for(int size=4;size<=8;size++)for(int seed=0;seed<60;seed++)
            {
                var board=new PointerBoard(seed,size);Check(board.Remaining==size*size,"Pointer inventory wrong.");
                Check(!board.Remove(-1)&&!board.Remove(size*size),"Invalid pointer removed.");
                int[] witness=board.InitialSolution();Check(witness.Length==size*size,"Pointer witness incomplete.");
                foreach(int move in witness)
                {
                    Check(board.CanRemove(move)&&board.Remove(move),"Pointer witness blocked.");
                    Check(!board.Remove(move),"Pointer removed twice.");
                    Check(board.Undo()&&!board.IsRemoved(move)&&board.Remove(move),"Pointer undo/replay failed.");
                    var copy=PointerBoard.FromSave(board.Save());
                    Check(Equal(copy.Save().removed,board.Save().removed)&&copy.Remaining==board.Remaining,"Pointer save lost state.");
                }
                Check(board.IsSolved,"Pointer witness did not win.");
                var bad=board.Save();bad.removed[1]=bad.removed[0];Reject(()=>PointerBoard.FromSave(bad),"Duplicate pointer transcript accepted.");
            }
            for(int seed=0;seed<80;seed++)
            {
                var board=new MazePaintBoard(seed);Check(board.FloorCount==17&&board.PaintedCount==1,"Maze topology wrong.");
                Check(board.AllFloorReachableBySlides(),"Unreachable maze floor.");
                Check(!board.Move(-1)&&!board.Move(4),"Invalid maze direction accepted.");
                foreach(int direction in board.InitialSolution())
                {
                    int previousPosition=board.Position,previousCount=board.PaintedCount;
                    Check(board.Move(direction),"Maze witness contains no-op or post-win move.");
                    Check(board.PaintedCount>=previousCount,"Maze lost paint.");
                    var copy=MazePaintBoard.FromSave(board.Save());
                    Check(copy.Position==board.Position&&copy.PaintedCount==board.PaintedCount,"Maze save failed.");
                    Check(board.Undo()&&board.Position==previousPosition&&board.PaintedCount==previousCount&&board.Move(direction),"Maze undo/replay failed.");
                }
                Check(board.IsSolved&&board.PaintedCount==board.FloorCount,"Maze witness did not cover every floor.");
                Check(!board.Move(0),"Completed maze accepts moves.");
                var bad=board.Save();bad.version=7;Reject(()=>MazePaintBoard.FromSave(bad),"Unknown maze save accepted.");
                var pets=new PetdokuBoard(seed);Check(pets.CountSolutions(2)==1,"Petdoku not unique.");
                var petSolution=new int[5];Check(SolvePets(pets,0,0,0,-2,petSolution),"Independent pet solver found no solution.");
                Check(!pets.Cycle(-1)&&!pets.Cycle(25),"Invalid pet square accepted.");
                for(int row=0;row<5;row++)Check(pets.Cycle(row*5+petSolution[row]),"Pet placement failed.");
                Check(pets.IsSolved&&!pets.Cycle(0),"Petdoku completion lock failed.");
                var restored=PetdokuBoard.FromSave(pets.Save());Check(restored.IsSolved,"Pet save lost solution.");
                Check(pets.Undo()&&!pets.IsSolved,"Pet undo failed.");
                var petBad=pets.Save();petBad.marks[0]=3;Reject(()=>PetdokuBoard.FromSave(petBad),"Invalid pet mark accepted.");
                var shikaku=new ShikakuBoard(seed);Check(shikaku.CountSolutions(2)==1,"Shikaku not unique.");
                int sum=0;for(int i=0;i<36;i++)sum+=shikaku.Clue(i);Check(sum==36,"Shikaku clue area not conserved.");
                Check(!shikaku.PlaceRectangle(-1,0)&&!shikaku.PlaceRectangle(0,36),"Invalid rectangle accepted.");
                Check(SolveRectangles(shikaku)&&shikaku.IsSolved,"Independent rectangle search cannot complete board.");
                var owners=new HashSet<int>();for(int i=0;i<36;i++)owners.Add(shikaku.Owner(i));
                foreach(int owner in owners)
                {
                    Check(owner>0,"Solved Shikaku has uncovered cell.");
                    int minRow=6,maxRow=-1,minCol=6,maxCol=-1,count=0,clueCount=0,area=0;
                    for(int i=0;i<36;i++)if(shikaku.Owner(i)==owner)
                    {minRow=Math.Min(minRow,i/6);maxRow=Math.Max(maxRow,i/6);minCol=Math.Min(minCol,i%6);maxCol=Math.Max(maxCol,i%6);count++;if(shikaku.Clue(i)>0){clueCount++;area=shikaku.Clue(i);}}
                    Check(count==(maxRow-minRow+1)*(maxCol-minCol+1)&&clueCount==1&&area==count,"Solved region violates rectangle rules.");
                }
                var restoredRect=ShikakuBoard.FromSave(shikaku.Save());Check(restoredRect.IsSolved,"Rectangle save lost completion.");
                Check(shikaku.Undo()&&!shikaku.IsSolved,"Rectangle undo failed.");
            }
            return assertions;
        }
    }
}
'@
Add-Type -TypeDefinition ($source+"`n"+$checks)
$watch=[Diagnostics.Stopwatch]::StartNew()
$count=[PocketArcade.LogicModelChecks]::Run()
Write-Output "PASS: $count logic-puzzle model assertions in $([Math]::Round($watch.Elapsed.TotalSeconds,2)) seconds. Independent rules, not original-app parity."
