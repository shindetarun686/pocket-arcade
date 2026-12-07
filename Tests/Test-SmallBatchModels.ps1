$ErrorActionPreference='Stop'
$source=Get-Content -LiteralPath (Join-Path $PSScriptRoot '..\Assets\Scripts\SmallBatchModels.cs') -Raw
$checks=@'
namespace PocketArcade
{
    public static class SmallBatchModelChecks
    {
        static int assertions;
        static void Check(bool value,string message){assertions++;if(!value)throw new Exception(message);}
        public static int Run()
        {
            for(int difficulty=0;difficulty<5;difficulty++)for(int seed=1;seed<=100;seed++)
            {
                var ping=new PingPongBoard(difficulty);Check(ping.MovePlayer(seed%2==0?1:-1),"Ping Pong rejected paddle input.");Check(ping.Step()&&!ping.Serving,"Ping Pong did not serve.");
                for(int n=0;n<12;n++)ping.Step();var ping2=PingPongBoard.FromSave(ping.Save());Check(ping2.BallX==ping.BallX&&ping2.BallY==ping.BallY&&ping2.PlayerScore==ping.PlayerScore,"Ping Pong save failed.");

                var mancala=new MancalaBoard(difficulty);int guard=0;
                while(!mancala.Complete&&guard++<120){var legal=Enumerable.Range(0,6).Where(i=>mancala.Legal(i)).ToArray();Check(legal.Length>0,"Mancala user had no legal pit before completion.");Check(mancala.PlayUser(legal[(seed+guard)%legal.Length]),"Mancala rejected a legal pit.");Check(mancala.Holes.Sum()==48,"Mancala lost stones.");}
                Check(mancala.Complete&&mancala.Holes[6]+mancala.Holes[13]==48,"Mancala did not settle the board.");var mancala2=MancalaBoard.FromSave(mancala.Save());Check(mancala2.Holes.SequenceEqual(mancala.Holes)&&mancala2.Winner==mancala.Winner,"Mancala save failed.");

                var darts=new DartsBoard(difficulty);Check(darts.Aim(0,-50),"Darts rejected aim input.");Check(darts.Throw(),"Darts rejected a throw.");Check(darts.PlayerRemaining<301,"Darts did not score a target hit.");var darts2=DartsBoard.FromSave(darts.Save());Check(darts2.PlayerRemaining==darts.PlayerRemaining&&darts2.Darts==darts.Darts,"Darts save failed.");
            }
            Check(DartsBoard.ScoreAt(0,0)==50,"Darts bullseye score is wrong.");
            Check(DartsBoard.ScoreAt(0,-50)==60,"Darts triple twenty score is wrong.");
            Check(DartsBoard.ScoreAt(0,-90)==40,"Darts double twenty score is wrong.");
            Check(DartsBoard.ScoreAt(120,0)==0,"Darts miss score is wrong.");
            var capture=new MancalaBoard(0);capture.Holes=new[]{0,0,1,0,0,0,0,0,0,4,0,0,0,43};capture.CurrentPlayer=0;Check(capture.Sow(2),"Mancala capture move rejected.");Check(capture.Holes[6]==5,"Mancala opposite capture missing.");
            return assertions;
        }
    }
}
'@
Add-Type -TypeDefinition ($source+"`n"+$checks)
$count=[PocketArcade.SmallBatchModelChecks]::Run()
Write-Output "PASS: $count small-batch model assertions. REA-informed independent prototypes; original runtime physics, AI and tuning remain unverified."
