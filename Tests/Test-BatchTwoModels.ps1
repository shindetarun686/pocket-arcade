$ErrorActionPreference='Stop'
$source=Get-Content -LiteralPath (Join-Path $PSScriptRoot '..\Assets\Scripts\BatchTwoModels.cs') -Raw
$checks=@'
namespace PocketArcade
{
    public static class BatchTwoModelChecks
    {
        static int assertions;
        static void Check(bool value,string message){assertions++;if(!value)throw new Exception(message);}
        public static int Run()
        {
            for(int difficulty=0;difficulty<5;difficulty++)for(int seed=1;seed<=100;seed++)
            {
                var drop=new NumberDropBoard(seed,difficulty);Check(drop.Drop(seed%drop.Cols),"Number drop rejected legal column.");Check(drop.Score>0&&drop.CanUndo,"Number drop score/undo missing.");var drop2=NumberDropBoard.FromSave(drop.Save());Check(drop2.Score==drop.Score&&drop2.Cells.Length==drop.Cells.Length,"Number drop save failed.");Check(drop.Undo(),"Number drop undo failed.");
                var connect=new NumberConnectBoard(seed,difficulty);Check(connect.Select(0),"Number connect start failed.");Check(connect.Selected.Count==1,"Number connect selection missing.");connect.Cancel();Check(connect.Selected.Count==0,"Number connect cancel failed.");var connect2=NumberConnectBoard.FromSave(connect.Save());Check(connect2.Cells.Length==connect.Cells.Length,"Number connect save failed.");
                var wood=new WoodBlocksBoard(difficulty);Check(wood.Place(0),"Wood block placement failed.");Check(wood.Score>0&&wood.CanUndo,"Wood block score/undo missing.");var wood2=WoodBlocksBoard.FromSave(wood.Save());Check(wood2.Cells.Length==64&&wood2.Score==wood.Score,"Wood block save failed.");Check(wood.Undo(),"Wood block undo failed.");
                var colors=new ColorBlocksBoard(seed,difficulty);bool cleared=false;for(int i=0;i<colors.Cells.Length&&!cleared;i++)cleared=colors.Clear(i,false);Check(cleared,"Color board generated no removable group.");Check(colors.Score>=4&&colors.CanUndo,"Color score/undo missing.");var colors2=ColorBlocksBoard.FromSave(colors.Save());Check(colors2.Score==colors.Score,"Color save failed.");Check(colors.Undo(),"Color undo failed.");
                var tap=new TapMatchBoard(seed,difficulty);int before=tap.Tiles.Count;Check(tap.Tap(0)&&tap.Tiles.Count==before-1,"Tap Match move failed.");Check(tap.CanUndo&&tap.Undo()&&tap.Tiles.Count==before,"Tap Match undo failed.");var tap2=TapMatchBoard.FromSave(tap.Save());Check(tap2.Tiles.Count==tap.Tiles.Count&&tap2.Tray.Count==tap.Tray.Count,"Tap Match save failed.");
            }
            return assertions;
        }
    }
}
'@
Add-Type -TypeDefinition ($source+"`n"+$checks)
$count=[PocketArcade.BatchTwoModelChecks]::Run()
Write-Output "PASS: $count Batch 2 model assertions. Independent prototypes informed by static metadata; original runtime parity is unverified."
