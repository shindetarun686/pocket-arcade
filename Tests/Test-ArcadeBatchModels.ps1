$ErrorActionPreference='Stop'
$source=Get-Content -LiteralPath (Join-Path $PSScriptRoot '..\Assets\Scripts\ArcadeBatchModels.cs') -Raw
$checks=@'
namespace PocketArcade
{
    public static class ArcadeBatchModelChecks
    {
        static int assertions;
        static void Check(bool value,string message){assertions++;if(!value)throw new Exception(message);}
        public static int Run()
        {
            for(int difficulty=0;difficulty<5;difficulty++)for(int seed=1;seed<=100;seed++)
            {
                var snake=new SnakeArcadeBoard(difficulty);int before=snake.Body[0];Check(snake.Move(1),"Snake rejected a legal move.");Check(snake.Body[0]!=before&&snake.Body.Count==3,"Snake movement changed the wrong state.");var snake2=SnakeArcadeBoard.FromSave(snake.Save());Check(snake2.Body.SequenceEqual(snake.Body)&&snake2.Food==snake.Food,"Snake save failed.");
                var run=new BallRunBoard(seed,difficulty);Check(run.Step(seed%3-1),"Ball Run rejected a legal step.");Check(run.Distance==1,"Ball Run distance did not advance.");var run2=BallRunBoard.FromSave(run.Save());Check(run2.Lane==run.Lane&&run2.Distance==run.Distance&&run2.Alive==run.Alive,"Ball Run save failed.");
                var tower=new TowerArcadeBoard(difficulty);Check(tower.Nudge(1),"Tower nudge failed.");Check(tower.Drop(),"Tower drop failed.");Check(tower.Score>0&&tower.Centers.Count==2,"Tower did not retain an overlapping block.");var tower2=TowerArcadeBoard.FromSave(tower.Save());Check(tower2.Score==tower.Score&&tower2.Widths.SequenceEqual(tower.Widths),"Tower save failed.");
            }
            var crashSnake=new SnakeArcadeBoard(0);for(int i=0;i<20&&crashSnake.Alive;i++)crashSnake.Move(0);Check(!crashSnake.Alive,"Snake wall collision missing.");
            var miss=new TowerArcadeBoard(4);for(int i=0;i<20&&miss.Alive;i++){miss.Nudge(1);miss.Drop();}Check(!miss.Alive||miss.CurrentWidth>0,"Tower invalid width.");
            return assertions;
        }
    }
}
'@
Add-Type -TypeDefinition ($source+"`n"+$checks)
$count=[PocketArcade.ArcadeBatchModelChecks]::Run()
Write-Output "PASS: $count arcade-batch model assertions. REA-informed independent prototypes; original runtime physics and tuning remain unverified."
