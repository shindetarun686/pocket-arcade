using System;
using UnityEngine;
using UnityEngine.UI;

namespace PocketArcade
{
    public sealed partial class PocketArcadeApp
    {
        private SoccerPoolBoard _soccerPool; private int _soccerPiece;
        private ArcheryBoard _archery; private WordFinderBoard _wordFinder;
        private FruitMergeBoard _fruitMerge; private FlappyJumpBoard _flappyJump;

        private void ShowSoccerPool()
        {
            int session=++_screenSession;const string id="82_SOCCERSTARS";int d=ReferenceDifficultyFor(id);string key="soccerpool.v1."+d;
            if(_soccerPool==null||_soccerPool.Difficulty!=d){try{_soccerPool=SoccerPoolBoard.FromSave(SaveStore.Load<SoccerPoolSave>(key));}catch{_soccerPool=new SoccerPoolBoard(d);}}
            var game=_soccerPool;Action fresh=()=>{_soccerPool=null;SaveStore.Delete(key);ShowSoccerPool();};Action render=null;
            render=()=>{if(session!=_screenSession)return;GameplayScreen("Soccer Pool",id,SortDifficultyNames[d]+"  First to 3 goals",()=>Confirm("Restart match?","Reset the score?",fresh));SaveStore.Write(key,game.Save());Hud("YOU",game.You.ToString(),"CPU",game.Cpu.ToString(),"SHOT",(game.Shots+1).ToString());
                float side;var area=BoardArea(ContentTop+25,1,820,new Color32(31,138,79,255),out side,1.18f);float h=side*1.18f;
                var mid=Panel(area,new Color(1,1,1,.42f));Place(mid,side/2-2,18,4,h-36);mid.GetComponent<Image>().raycastTarget=false;
                for(int g=0;g<2;g++){var goal=Panel(area,new Color(1,1,1,.75f));Place(goal,side*.35f,g==0?4:h-24,side*.3f,20);goal.GetComponent<Image>().raycastTarget=false;}
                for(int i=0;i<6;i++){float s=i==_soccerPiece&&i<3?62:52;var p=Panel(area,i<3?new Color32(255,194,60,255):new Color32(242,78,96,255));p.name="SoccerPool.Player."+i;p.GetComponent<Image>().sprite=Art.Sphere;Place(p,game.PX[i]*side/1000f-s/2,game.PY[i]*h/1000f-s/2,s,s);}
                var ball=Panel(area,Color.white);ball.name="SoccerPool.Ball";ball.GetComponent<Image>().sprite=Art.Sphere;Place(ball,game.BallX*side/1000f-22,game.BallY*h/1000f-22,44,44);
                Action kick=( )=>{int tx=game.BallX,ty=game.BallY;if(game.Shoot(_soccerPiece,tx,ty)){Play(Sfx.Place);render();}};
                ActionRow(BottomRow(1),new Act("SoccerPool.Prev","PREV","chevron0",1,()=>{_soccerPiece=(_soccerPiece+2)%3;render();},!game.Complete),new Act("SoccerPool.Kick","KICK TO BALL","play",2,kick,!game.Complete),new Act("SoccerPool.Next","NEXT","chevron1",1,()=>{_soccerPiece=(_soccerPiece+1)%3;render();},!game.Complete));
                ActionRow(BottomRow(0),new Act("SoccerPool.Left","LEFT SHOT","chevron0",1,()=>{if(game.Shoot(_soccerPiece,250,100)){Play(Sfx.Place);render();}},!game.Complete),new Act("SoccerPool.Goal","GOAL SHOT","play",2,()=>{if(game.Shoot(_soccerPiece,500,0)){Play(Sfx.Place);render();}},!game.Complete),new Act("SoccerPool.Right","RIGHT SHOT","chevron1",1,()=>{if(game.Shoot(_soccerPiece,750,100)){Play(Sfx.Place);render();}},!game.Complete));
                if(game.Complete)Toast(game.You>game.Cpu?"You won the match!":"CPU won the match",game.You>game.Cpu?Ui.Success:Ui.Danger);};render();
        }

        private void ShowArchery()
        {
            int session=++_screenSession;const string id="112_ARCHERY2";int d=ReferenceDifficultyFor(id);string key="archery.v1."+d;if(_archery==null||_archery.Difficulty!=d){try{_archery=ArcheryBoard.FromSave(SaveStore.Load<ArcherySave>(key));}catch{_archery=new ArcheryBoard(d);}}
            var game=_archery;Action fresh=()=>{_archery=null;SaveStore.Delete(key);ShowArchery();};Action render=null;render=()=>{if(session!=_screenSession)return;GameplayScreen("Archery",id,SortDifficultyNames[d]+"  Three rounds",()=>Confirm("Restart match?","Clear every arrow?",fresh));SaveStore.Write(key,game.Save());Hud("YOU",game.You.ToString(),"CPU",game.Cpu.ToString(),"ROUND",Math.Min(3,game.Round)+" / 3");
                float side;var area=BoardArea(ContentTop+35,1,760,new Color32(102,166,199,255),out side);float c=side/2;Color[] cs={new Color32(245,202,55,255),new Color32(231,63,70,255),new Color32(76,139,199,255),Color.white,new Color32(35,38,48,255)};float[] sz={.18f,.34f,.52f,.72f,.92f};for(int i=4;i>=0;i--){float s=side*sz[i];var ring=Panel(area,cs[i]);ring.GetComponent<Image>().sprite=Art.Sphere;ring.GetComponent<Image>().raycastTarget=false;Place(ring,c-s/2,c-s/2,s,s);}float ax=c+game.AimX*side/240f,ay=c+game.AimY*side/240f;var aim=Text(area,"+",54,FontStyle.Bold,new Color32(78,45,45,255));aim.alignment=TextAnchor.MiddleCenter;Place(aim.rectTransform,ax-35,ay-35,70,70);var wind=Text(area,"WIND  "+(game.Wind<0?"< ":"> ")+Math.Abs(game.Wind),25,FontStyle.Bold,Color.white);wind.alignment=TextAnchor.MiddleCenter;Place(wind.rectTransform,100,side-58,side-200,50);
                int step=18;ActionRow(BottomRow(1),new Act("Archery.Left","LEFT","chevron0",1,()=>{game.Aim(-step,0);render();},!game.Complete),new Act("Archery.Up","UP","chevron0",1,()=>{game.Aim(0,-step);render();},!game.Complete),new Act("Archery.Down","DOWN","chevron1",1,()=>{game.Aim(0,step);render();},!game.Complete),new Act("Archery.Right","RIGHT","chevron1",1,()=>{game.Aim(step,0);render();},!game.Complete));ActionRow(BottomRow(0),new Act("Archery.Shoot","RELEASE ARROW","play",2,()=>{if(game.Shoot()){Play(game.Last>=6?Sfx.Good:Sfx.Place);render();}},!game.Complete),new Act("Archery.New",game.Complete?"PLAY AGAIN":"RESTART","restart",0,()=>Confirm("New match?","Reset all scores?",fresh)));
                if(game.Complete)Toast(game.You>=game.Cpu?"You won the archery match!":"CPU won the archery match",game.You>=game.Cpu?Ui.Success:Ui.Danger);};render();
        }

        private void ShowWordFinder()
        {
            int session=++_screenSession;const string id="75_WORDFINDER";int d=ReferenceDifficultyFor(id);string key="wordfinder.v1."+d;if(_wordFinder==null||_wordFinder.Difficulty!=d){try{_wordFinder=WordFinderBoard.FromSave(SaveStore.Load<WordFinderSave>(key));}catch{_wordFinder=new WordFinderBoard(d,0);}}
            var game=_wordFinder;Action fresh=()=>{_wordFinder=null;SaveStore.Delete(key);ShowWordFinder();};Action render=null;render=()=>{if(session!=_screenSession)return;GameplayScreen("Word Finder",id,"Level "+(game.Level+1)+"  Find every word",()=>Confirm("Restart level?","Forget the found words?",fresh));SaveStore.Write(key,game.Save());Hud("FOUND",game.Found.Count.ToString(),"WORDS",game.Words.Length.ToString(),"LEVEL",(game.Level+1).ToString());
                float side;var area=BoardArea(ContentTop+35,1,790,new Color32(246,238,215,255),out side,.92f);float h=side*.92f;var current=Text(area,game.Current.Length==0?"TAP LETTERS":game.Current,42,FontStyle.Bold,new Color32(61,72,82,255));current.alignment=TextAnchor.MiddleCenter;Place(current.rectTransform,30,25,side-60,80);
                for(int i=0;i<game.Words.Length;i++){bool found=game.Found.Contains(game.Words[i]);var t=Text(area,found?game.Words[i]:new string('_',game.Words[i].Length),30,FontStyle.Bold,found?new Color32(39,158,107,255):new Color32(107,113,119,255));t.alignment=TextAnchor.MiddleCenter;Place(t.rectTransform,30,125+i*58,side-60,48);}
                string letters=game.Letters;float pitch=Math.Min(108,(side-40)/letters.Length);for(int i=0;i<letters.Length;i++){char ch=letters[i];CardControl(area,"WordFinder.Letter."+ch,ch.ToString(),20+i*pitch,h-145,pitch-10,105,new Color32(244,178,47,255),()=>{if(game.Add(ch)){Play(Sfx.Tap);render();}},true);}
                ActionRow(BottomRow(0),new Act("WordFinder.Clear","CLEAR","restart",1,()=>{game.Clear();render();},game.Current.Length>0),new Act("WordFinder.Submit","SUBMIT","play",2,()=>{bool ok=game.Submit();Play(ok?Sfx.Good:Sfx.Bad);render();},game.Current.Length>0&&!game.Complete),new Act("WordFinder.Next",game.Complete?"NEXT LEVEL":"RESTART","chevron1",1,()=>{if(game.Complete){game.Next();SaveStore.Write(key,game.Save());ShowWordFinder();}else Confirm("Restart?","Clear this level?",fresh);},true));if(game.Complete)Toast("Crossword complete!",Ui.Success);};render();
        }

        private void ShowFruitMerge()
        {
            int session=++_screenSession;const string id="95_WATERMELON";int d=ReferenceDifficultyFor(id);string key="fruitmerge.v1."+d;if(_fruitMerge==null||_fruitMerge.Difficulty!=d){try{_fruitMerge=FruitMergeBoard.FromSave(SaveStore.Load<FruitMergeSave>(key));}catch{_fruitMerge=new FruitMergeBoard(d);}}
            var game=_fruitMerge;Action fresh=()=>{_fruitMerge=null;SaveStore.Delete(key);ShowFruitMerge();};Action render=null;render=()=>{if(session!=_screenSession)return;GameplayScreen("Fruit merge",id,SortDifficultyNames[d]+"  Merge matching fruit",()=>Confirm("Restart game?","Clear the fruit box?",fresh));SaveStore.Write(key,game.Save());Hud("SCORE",game.Score.ToString(),"NEXT",game.Next.ToString(),"MOVES",game.Moves.ToString());
                float side;var area=BoardArea(ContentTop+30,1,870,new Color32(255,236,187,255),out side,1.12f);float h=side*1.12f,pitch=side/FruitMergeBoard.W,cell=Math.Min(pitch-8,h/FruitMergeBoard.H-8);Color[] colors={Color.clear,new Color32(246,92,96,255),new Color32(255,157,55,255),new Color32(246,204,64,255),new Color32(105,187,92,255),new Color32(76,158,200,255),new Color32(151,94,183,255)};for(int r=0;r<FruitMergeBoard.H;r++)for(int c=0;c<FruitMergeBoard.W;c++){int v=game.Cells[r*FruitMergeBoard.W+c];if(v==0)continue;var f=Panel(area,colors[Math.Min(v,colors.Length-1)]);f.name="FruitMerge.Fruit."+r+"."+c;f.GetComponent<Image>().sprite=Art.Sphere;Place(f,c*pitch+(pitch-cell)/2,r*(h/FruitMergeBoard.H)+4,cell,cell);var n=Text(f,v.ToString(),Mathf.RoundToInt(cell*.42f),FontStyle.Bold,Color.white);n.alignment=TextAnchor.MiddleCenter;Place(n.rectTransform,0,0,cell,cell);}
                var acts=new Act[FruitMergeBoard.W];for(int c=0;c<FruitMergeBoard.W;c++){int col=c;acts[c]=new Act("FruitMerge.Drop."+c,(c+1).ToString(),"play",1,()=>{if(game.Drop(col)){Play(Sfx.Place);render();}},!game.Complete&&game.Cells[c]==0);}ActionRow(BottomRow(0),acts);if(game.Complete)Toast("The fruit reached the top!",Ui.Danger);};render();
        }

        private void ShowFlappyJump()
        {
            int session=++_screenSession;const string id="72_FLAPPYDUNK";int d=ReferenceDifficultyFor(id);string key="flappyjump.v1."+d;if(_flappyJump==null||_flappyJump.Difficulty!=d){try{_flappyJump=FlappyJumpBoard.FromSave(SaveStore.Load<FlappyJumpSave>(key));}catch{_flappyJump=new FlappyJumpBoard(d);}}
            var game=_flappyJump;Action fresh=()=>{_flappyJump=null;SaveStore.Delete(key);ShowFlappyJump();};Action render=null;render=()=>{if(session!=_screenSession)return;GameplayScreen("Flappy jump",id,SortDifficultyNames[d]+"  Jump through every hoop",()=>Confirm("Restart run?","Reset the current score?",fresh));SaveStore.Write(key,game.Save());Hud("SCORE",game.Score.ToString(),"BEST",game.Best.ToString(),"SPEED",(34+d*3).ToString());
                float side;var area=BoardArea(ContentTop+30,1,850,new Color32(98,191,221,255),out side,1.08f);float h=side*1.08f;for(int i=0;i<5;i++){var cloud=Panel(area,new Color(1,1,1,.18f));cloud.GetComponent<Image>().sprite=Art.Sphere;cloud.GetComponent<Image>().raycastTarget=false;Place(cloud,(i*173+game.Steps*3)%Mathf.RoundToInt(side)-55,90+i*135,110,55);}float bx=side*.18f,by=game.Y*h/1000f;var ball=Panel(area,new Color32(247,184,48,255));ball.name="FlappyJump.Ball";ball.GetComponent<Image>().sprite=Art.Sphere;Place(ball,bx-34,by-34,68,68);float hx=game.HoopX*side/1000f,hy=game.GapY*h/1000f;var hoop=Panel(area,new Color32(238,74,88,255));hoop.name="FlappyJump.Hoop";Place(hoop,hx-12,hy-115,24,230);var rim=Panel(area,new Color32(238,74,88,255));Place(rim,hx-80,hy+100,160,18);
                Action tick=()=>{if(game.Step()){Play(game.Over?Sfx.Bad:Sfx.Tap);render();}};ActionRow(BottomRow(0),new Act("FlappyJump.Tap","JUMP","play",2,()=>{game.Tap();game.Step();Play(Sfx.Place);render();},!game.Over),new Act("FlappyJump.Step","GLIDE","chevron1",1,tick,!game.Over),new Act("FlappyJump.New",game.Over?"TRY AGAIN":"RESTART","restart",0,()=>Confirm("New run?","Reset this run?",fresh)));if(game.Over)Toast("Run over — try again!",Ui.Danger);};render();
        }
    }
}
