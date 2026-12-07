using System;
using System.Collections.Generic;
using System.Linq;

namespace PocketArcade
{
    // Independent playable models for the 2026-11-30 five-game batch.
    // REA metadata proves the named controllers/objects exist, but does not
    // expose native method bodies or exact constants. Values below are our
    // deterministic reconstruction, not copied original code.
    [Serializable] public sealed class SoccerPoolSave { public int version=1,difficulty,you,cpu,turn,shots; public int[] px,py; public int bx=500,by=500; }
    public sealed class SoccerPoolBoard
    {
        public int Difficulty, You, Cpu, Turn, Shots, BallX=500, BallY=500; public int[] PX={240,500,760,240,500,760}, PY={760,820,760,240,180,240};
        public bool Complete { get { return You>=3 || Cpu>=3; } }
        public SoccerPoolBoard(int difficulty) { Difficulty=Math.Max(0,Math.Min(4,difficulty)); }
        public bool Shoot(int piece,int targetX,int targetY)
        {
            if(Complete||Turn!=0||piece<0||piece>2) return false; Shots++;
            int dx=targetX-PX[piece],dy=targetY-PY[piece]; double d=Math.Sqrt(dx*dx+dy*dy); if(d<1) return false;
            PX[piece]=Clamp(PX[piece]+dx/3,50,950); PY[piece]=Clamp(PY[piece]+dy/3,80,920);
            int bdx=BallX-PX[piece],bdy=BallY-PY[piece]; if(bdx*bdx+bdy*bdy<125000){ BallX=Clamp(BallX+dx/2,25,975); BallY=Clamp(BallY+dy/2,0,1000); }
            GoalCheck(); if(!Complete){Turn=1; CpuMove();} return true;
        }
        void CpuMove(){ int p=3+(Shots+Difficulty)%3,dx=BallX-PX[p],dy=BallY-PY[p]; PX[p]=Clamp(PX[p]+dx/2,50,950); PY[p]=Clamp(PY[p]+dy/2,80,920); BallX=Clamp(BallX+dx/3,25,975); BallY=Clamp(BallY+dy/3,0,1000); GoalCheck(); Turn=0; }
        void GoalCheck(){ if(BallY<45&&BallX>350&&BallX<650){You++;Reset();} else if(BallY>955&&BallX>350&&BallX<650){Cpu++;Reset();} }
        void Reset(){BallX=BallY=500;PX=new[]{240,500,760,240,500,760};PY=new[]{760,820,760,240,180,240};}
        static int Clamp(int v,int a,int b){return Math.Max(a,Math.Min(b,v));}
        public SoccerPoolSave Save(){return new SoccerPoolSave{difficulty=Difficulty,you=You,cpu=Cpu,turn=Turn,shots=Shots,px=(int[])PX.Clone(),py=(int[])PY.Clone(),bx=BallX,by=BallY};}
        public static SoccerPoolBoard FromSave(SoccerPoolSave s){if(s==null||s.version!=1||s.px==null||s.py==null||s.px.Length!=6||s.py.Length!=6)throw new ArgumentException();var b=new SoccerPoolBoard(s.difficulty);b.You=s.you;b.Cpu=s.cpu;b.Turn=s.turn;b.Shots=s.shots;b.PX=(int[])s.px.Clone();b.PY=(int[])s.py.Clone();b.BallX=s.bx;b.BallY=s.by;return b;}
    }

    [Serializable] public sealed class ArcherySave { public int version=1,difficulty,round,arrow,you,cpu,aimX,aimY,wind,last; }
    public sealed class ArcheryBoard
    {
        public int Difficulty,Round=1,Arrow=1,You,Cpu,AimX,AimY,Wind,Last; public bool Complete {get{return Round>3;}}
        public ArcheryBoard(int d){Difficulty=Math.Max(0,Math.Min(4,d));Wind=WindFor(0);}
        public void Aim(int dx,int dy){if(Complete)return;AimX=Clamp(AimX+dx,-100,100);AimY=Clamp(AimY+dy,-100,100);}
        public bool Shoot(){if(Complete)return false;int x=AimX+Wind,y=AimY;Last=Score(x,y);You+=Last;int spread=Math.Max(5,34-Difficulty*6);int cx=((Round*31+Arrow*17)% (spread*2+1))-spread;int cy=((Round*19+Arrow*23)% (spread*2+1))-spread;Cpu+=Score(cx,cy);Arrow++;AimX=AimY=0;if(Arrow>3){Arrow=1;Round++;}Wind=WindFor(Round*3+Arrow);return true;}
        int WindFor(int n){return ((n*17+Difficulty*9)%31)-15;}
        public static int Score(int x,int y){double r=Math.Sqrt(x*x+y*y);return r<=12?10:r<=25?8:r<=42?6:r<=62?4:r<=85?2:0;}
        static int Clamp(int v,int a,int b){return Math.Max(a,Math.Min(b,v));}
        public ArcherySave Save(){return new ArcherySave{difficulty=Difficulty,round=Round,arrow=Arrow,you=You,cpu=Cpu,aimX=AimX,aimY=AimY,wind=Wind,last=Last};}
        public static ArcheryBoard FromSave(ArcherySave s){if(s==null||s.version!=1)throw new ArgumentException();var b=new ArcheryBoard(s.difficulty);b.Round=s.round;b.Arrow=s.arrow;b.You=s.you;b.Cpu=s.cpu;b.AimX=s.aimX;b.AimY=s.aimY;b.Wind=s.wind;b.Last=s.last;return b;}
    }

    [Serializable] public sealed class WordFinderSave { public int version=1,difficulty,level; public string[] found; public string current; }
    public sealed class WordFinderBoard
    {
        static readonly string[][] Levels={new[]{"CAT","ACT","TAC"},new[]{"STAR","RATS","ART"},new[]{"PLANE","PANEL","LEAN"},new[]{"STONE","NOTES","TONE","ONES"},new[]{"GARDEN","DANGER","RANGE","DEAR"}};
        public int Difficulty,Level; public List<string> Found=new List<string>(); public string Current="";
        public WordFinderBoard(int d,int level){Difficulty=Math.Max(0,Math.Min(4,d));Level=Math.Max(0,level);}
        public string[] Words {get{return Levels[(Level+Difficulty)%Levels.Length];}} public string Letters {get{return new string(Words[0].Distinct().OrderBy(c=>c).ToArray());}}
        public bool Add(char c){if(Current.Length>=8||Letters.IndexOf(c)<0)return false;Current+=c;return true;} public void Clear(){Current="";}
        public bool Submit(){string w=Current;Current="";if(!Words.Contains(w)||Found.Contains(w))return false;Found.Add(w);return true;} public bool Complete{get{return Found.Count==Words.Length;}}
        public void Next(){if(!Complete)return;Level++;Found.Clear();Current="";}
        public WordFinderSave Save(){return new WordFinderSave{difficulty=Difficulty,level=Level,found=Found.ToArray(),current=Current};}
        public static WordFinderBoard FromSave(WordFinderSave s){if(s==null||s.version!=1)throw new ArgumentException();var b=new WordFinderBoard(s.difficulty,s.level);if(s.found!=null)b.Found.AddRange(s.found.Where(x=>b.Words.Contains(x)).Distinct());b.Current=s.current??"";return b;}
    }

    [Serializable] public sealed class FruitMergeSave { public int version=1,difficulty,score,moves; public int[] cells; }
    public sealed class FruitMergeBoard
    {
        public const int W=5,H=7; public int Difficulty,Score,Moves; public int[] Cells=new int[W*H]; public bool Complete{get{return Enumerable.Range(0,W).All(c=>Cells[c]>0);}}
        public FruitMergeBoard(int d){Difficulty=Math.Max(0,Math.Min(4,d));}
        public int Next {get{return 1+(Moves*7+Difficulty*3)%Math.Min(3,1+Difficulty);}}
        public bool Drop(int col){if(Complete||col<0||col>=W)return false;int row=H-1;while(row>=0&&Cells[row*W+col]>0)row--;if(row<0)return false;int at=row*W+col;Cells[at]=Next;Moves++;Merge(at);return true;}
        void Merge(int at){bool again=true;while(again){again=false;int v=Cells[at];int r=at/W,c=at%W;int[] n={r>0?at-W:-1,r<H-1?at+W:-1,c>0?at-1:-1,c<W-1?at+1:-1};foreach(int q in n)if(q>=0&&Cells[q]==v){Cells[q]=0;Cells[at]=v+1;Score+=(v+1)*10;Collapse();at=FindNearest(at,v+1);again=true;break;}}}
        int FindNearest(int old,int v){int best=old,dist=999;for(int i=0;i<Cells.Length;i++)if(Cells[i]==v){int d=Math.Abs(i/W-old/W)+Math.Abs(i%W-old%W);if(d<dist){dist=d;best=i;}}return best;}
        void Collapse(){for(int c=0;c<W;c++){var vals=new List<int>();for(int r=H-1;r>=0;r--)if(Cells[r*W+c]>0)vals.Add(Cells[r*W+c]);for(int r=0;r<H;r++)Cells[r*W+c]=0;for(int i=0;i<vals.Count;i++)Cells[(H-1-i)*W+c]=vals[i];}}
        public FruitMergeSave Save(){return new FruitMergeSave{difficulty=Difficulty,score=Score,moves=Moves,cells=(int[])Cells.Clone()};}
        public static FruitMergeBoard FromSave(FruitMergeSave s){if(s==null||s.version!=1||s.cells==null||s.cells.Length!=W*H)throw new ArgumentException();var b=new FruitMergeBoard(s.difficulty);b.Score=s.score;b.Moves=s.moves;b.Cells=(int[])s.cells.Clone();return b;}
    }

    [Serializable] public sealed class FlappyJumpSave { public int version=1,difficulty,y,velocity,hoopX,gapY,score,best,steps; public bool over; }
    public sealed class FlappyJumpBoard
    {
        public int Difficulty,Y=500,Velocity,HoopX=900,GapY=500,Score,Best,Steps;public bool Over;
        public FlappyJumpBoard(int d){Difficulty=Math.Max(0,Math.Min(4,d));}
        public bool Tap(){if(Over)return false;Velocity=38;return true;}
        public bool Step(){if(Over)return false;Steps++;Velocity-=5+Difficulty;Y+=Velocity;HoopX-=34+Difficulty*3;if(HoopX<170){if(Math.Abs(Y-GapY)<=115){Score++;Best=Math.Max(Best,Score);HoopX=900;GapY=260+((Score*137+Difficulty*53)%480);}else Over=true;}if(Y<40||Y>960)Over=true;return true;}
        public FlappyJumpSave Save(){return new FlappyJumpSave{difficulty=Difficulty,y=Y,velocity=Velocity,hoopX=HoopX,gapY=GapY,score=Score,best=Best,steps=Steps,over=Over};}
        public static FlappyJumpBoard FromSave(FlappyJumpSave s){if(s==null||s.version!=1)throw new ArgumentException();var b=new FlappyJumpBoard(s.difficulty);b.Y=s.y;b.Velocity=s.velocity;b.HoopX=s.hoopX;b.GapY=s.gapY;b.Score=s.score;b.Best=s.best;b.Steps=s.steps;b.Over=s.over;return b;}
    }
}
