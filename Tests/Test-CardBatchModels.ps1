$ErrorActionPreference='Stop'
$source=Get-Content -LiteralPath (Join-Path $PSScriptRoot '..\Assets\Scripts\CardBatchModels.cs') -Raw
$checks=@'
namespace PocketArcade
{
    public static class CardBatchModelChecks
    {
        static int assertions;
        static void Check(bool value,string message){assertions++;if(!value)throw new Exception(message);}
        static int Count(CardStackBoard b){return b.Piles.Sum(p=>p.Count)+b.Stock.Count+b.Waste.Count+b.FreeCells.Count(c=>c>=0)+b.Foundations.Sum();}
        public static int Run()
        {
            for(int difficulty=0;difficulty<5;difficulty++)for(int seed=1;seed<=60;seed++)
            {
                for(int variant=0;variant<4;variant++)
                {
                    var board=new CardStackBoard(seed,difficulty,variant);Check(Count(board)==(variant>=2?104:52),"Card deal lost cards.");
                    Check(board.ColumnCount==(variant==3?7:variant==2?10:variant==1?8:7),"Wrong card column count.");
                    if(variant==1){int p=Enumerable.Range(0,board.ColumnCount).First(i=>board.Top(i)>=0);Check(board.MoveToFree(p,0),"FreeCell could not fill a free cell.");}
                    else Check(board.Draw(),"Card stock rejected its initial deal.");
                    var restored=CardStackBoard.FromSave(board.Save());Check(Count(restored)==Count(board)&&restored.Moves==board.Moves,"Card stack save failed.");
                }
                var color=new ColorCardsBoard(seed,difficulty);Check(color.Hand.Count==7&&color.CpuCards==7,"Color Cards deal wrong.");int legal=color.Hand.FindIndex(c=>color.CanPlay(c));Check(legal>=0?color.PlayCard(legal):color.Draw(),"Color Cards turn failed.");var color2=ColorCardsBoard.FromSave(color.Save());Check(color2.Hand.SequenceEqual(color.Hand)&&color2.Discard==color.Discard,"Color Cards save failed.");
                for(int game=0;game<2;game++)
                {
                    var trick=new TrickGameBoard(seed,difficulty,game);int index=Enumerable.Range(0,trick.Hands[0].Count).First(i=>trick.Legal(0,i));Check(trick.PlayUser(index),"Trick turn failed.");Check(trick.Tricks==1&&trick.Hands.All(h=>h.Count==12),"Trick did not consume four cards.");var trick2=TrickGameBoard.FromSave(trick.Save());Check(trick2.Tricks==1&&trick2.Hands[0].SequenceEqual(trick.Hands[0]),"Trick save failed.");
                }
            }
            return assertions;
        }
    }
}
'@
Add-Type -TypeDefinition ($source+"`n"+$checks)
$count=[PocketArcade.CardBatchModelChecks]::Run()
Write-Output "PASS: $count card-batch model assertions. REA-informed independent implementations; original deals, AI, scoring and visual parity remain unverified."
