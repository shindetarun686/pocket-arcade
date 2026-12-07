$ErrorActionPreference='Stop'
$source=Get-Content -LiteralPath (Join-Path $PSScriptRoot '..\Assets\Scripts\FlowModels.cs') -Raw
$checks=@'
namespace PocketArcade
{
    public static class FlowModelChecks
    {
        private static int assertions;
        private static void Check(bool value,string message){assertions++;if(!value)throw new Exception(message);}
        private static void Reject(Action action,string message){bool rejected=false;try{action();}catch(ArgumentException){rejected=true;}Check(rejected,message);}
        public static int Run()
        {
            for(int difficulty=0;difficulty<5;difficulty++)for(int seed=0;seed<80;seed++)
            {
                var board=new FlowBoard(seed,difficulty);
                Check(board.Size>=5&&board.Size<=7,"Flow size is outside profile bounds.");
                int cells=0;
                for(int color=0;color<board.ColorCount;color++)
                {
                    int[] solution=board.Solution(color);cells+=solution.Length;
                    Check(solution.Length>=2&&board.EndpointColor(solution[0])==color&&board.EndpointColor(solution[solution.Length-1])==color,"Flow endpoints are invalid.");
                    Check(board.Begin(solution[0]),"Flow endpoint did not start a path.");
                    for(int i=1;i<solution.Length;i++)
                    {
                        Check(board.Hint()==solution[i],"Flow hint left its construction witness.");
                        Check(board.Extend(solution[i]),"Flow construction witness was rejected.");
                    }
                    Check(board.IsConnected(color),"Flow pair did not connect.");
                    var restored=FlowBoard.FromSave(board.Save());
                    Check(restored.IsConnected(color),"Flow save lost a connected pair.");
                }
                Check(cells==board.Size*board.Size&&board.IsSolved,"Flow witness does not fill the board.");
                Check(board.CanUndo&&board.Undo()&&!board.IsSolved,"Flow undo did not reopen the solved board.");
                int active=board.ActiveColor, next=board.Hint();Check(active>=0&&next>=0&&board.Extend(next)&&board.IsSolved,"Flow undo/replay failed.");
                var bad=board.Save();bad.version=9;Reject(()=>FlowBoard.FromSave(bad),"Unknown Flow save version accepted.");
                bad=board.Save();bad.pathData[bad.pathData.Length-1]=board.Size*board.Size;Reject(()=>FlowBoard.FromSave(bad),"Out-of-range Flow cell accepted.");
            }
            return assertions;
        }
    }
}
'@
Add-Type -TypeDefinition ($source+"`n"+$checks)
$watch=[Diagnostics.Stopwatch]::StartNew()
$count=[PocketArcade.FlowModelChecks]::Run()
Write-Output "PASS: $count flow-model assertions in $([Math]::Round($watch.Elapsed.TotalSeconds,2)) seconds. Recorded core rules; generator and profiles are independent pending fuller original evidence."
