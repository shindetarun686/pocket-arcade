using System;
using System.Collections.Generic;
using System.Linq;

namespace PocketArcade
{
    // Independent deterministic reconstructions. REA proves the original module
    // structure, but not native method bodies or tuning constants.
    [Serializable] public sealed class SeaBattleSave { public int version=1,difficulty,turn,hits,cpuHits,shots; public int[] fleet,cpuFleet; public bool[] fired,cpuFired; }
    public sealed class SeaBattleBoard
    {
        public const int Size=6; public int Difficulty,Turn,Hits,CpuHits,Shots; public int[] Fleet=new int[36],CpuFleet=new int[36]; public bool[] Fired=new bool[36],CpuFired=new bool[36];
        public bool Complete { get { return Hits>=7||CpuHits>=7; } }
        public SeaBattleBoard(int d){Difficulty=Math.Max(0,Math.Min(4,d));Place(Fleet,0);Place(CpuFleet,1+d);}
        static void Place(int[] a,int seed){int[][] ships={new[]{0,1,2},new[]{12,18},new[]{27,28}};for(int s=0;s<ships.Length;s++)foreach(int q in ships[s])a[(q+seed*7)%36]=s+1;}
        public bool Fire(int cell){if(Complete||Turn!=0||cell<0||cell>=36||Fired[cell])return false;Fired[cell]=true;Shots++;if(CpuFleet[cell]>0)Hits++;Turn=1;CpuFire();return true;}
        void CpuFire(){for(int k=0;k<36;k++){int q=(Shots*11+Difficulty*7+k)%36;if(!CpuFired[q]){CpuFired[q]=true;if(Fleet[q]>0)CpuHits++;break;}}Turn=0;}
        public SeaBattleSave Save(){return new SeaBattleSave{difficulty=Difficulty,turn=Turn,hits=Hits,cpuHits=CpuHits,shots=Shots,fleet=(int[])Fleet.Clone(),cpuFleet=(int[])CpuFleet.Clone(),fired=(bool[])Fired.Clone(),cpuFired=(bool[])CpuFired.Clone()};}
        public static SeaBattleBoard FromSave(SeaBattleSave s){if(s==null||s.version!=1||s.fleet==null||s.fleet.Length!=36||s.cpuFleet==null||s.cpuFleet.Length!=36||s.fired==null||s.fired.Length!=36||s.cpuFired==null||s.cpuFired.Length!=36)throw new ArgumentException();var b=new SeaBattleBoard(s.difficulty);b.Turn=s.turn;b.Hits=s.hits;b.CpuHits=s.cpuHits;b.Shots=s.shots;b.Fleet=(int[])s.fleet.Clone();b.CpuFleet=(int[])s.cpuFleet.Clone();b.Fired=(bool[])s.fired.Clone();b.CpuFired=(bool[])s.cpuFired.Clone();return b;}
    }

    [Serializable] public sealed class SandFallSave { public int version=1,difficulty,score,moves; public int[] cells; public bool over; }
    public sealed class SandFallBoard
    {
        public const int W=8,H=10; public int Difficulty,Score,Moves; public int[] Cells=new int[W*H]; public bool Over;
        public SandFallBoard(int d){Difficulty=Math.Max(0,Math.Min(4,d));}
        public int Next {get{return 1+(Moves*5+Difficulty*3)%4;}}
        public bool Drop(int col){if(Over||col<0||col>=W||Cells[col]!=0)return false;Cells[col]=Next;Moves++;Settle();Clear();Over=Enumerable.Range(0,W).All(c=>Cells[c]!=0);return true;}
        void Settle(){bool moved=true;while(moved){moved=false;for(int r=H-2;r>=0;r--)for(int c=0;c<W;c++){int i=r*W+c;if(Cells[i]==0)continue;int below=i+W;if(Cells[below]==0){Cells[below]=Cells[i];Cells[i]=0;moved=true;}else{int dir=((i+Moves)%2==0)?-1:1;int nc=c+dir;if(nc>=0&&nc<W&&Cells[below+dir]==0){Cells[below+dir]=Cells[i];Cells[i]=0;moved=true;}}}}}
        void Clear(){for(int r=0;r<H;r++){int v=Cells[r*W];if(v==0)continue;bool same=true;for(int c=1;c<W;c++)if(Cells[r*W+c]!=v)same=false;if(same){for(int c=0;c<W;c++)Cells[r*W+c]=0;Score+=100*(Difficulty+1);}}Settle();}
        public SandFallSave Save(){return new SandFallSave{difficulty=Difficulty,score=Score,moves=Moves,cells=(int[])Cells.Clone(),over=Over};}
        public static SandFallBoard FromSave(SandFallSave s){if(s==null||s.version!=1||s.cells==null||s.cells.Length!=W*H)throw new ArgumentException();var b=new SandFallBoard(s.difficulty);b.Score=s.score;b.Moves=s.moves;b.Cells=(int[])s.cells.Clone();b.Over=s.over;return b;}
    }

    [Serializable] public sealed class AnimalStackSave { public int version=1,difficulty,turn,score,cpuScore,x,rotation; public int[] xs,rots,owners; public bool over; }
    public sealed class AnimalStackBoard
    {
        public int Difficulty,Turn,Score,CpuScore,X=50,Rotation; public List<int> Xs=new List<int>(),Rots=new List<int>(),Owners=new List<int>(); public bool Over;
        public AnimalStackBoard(int d){Difficulty=Math.Max(0,Math.Min(4,d));}
        public void Move(int dx){if(!Over)X=Math.Max(5,Math.Min(95,X+dx));} public void Rotate(){if(!Over)Rotation=(Rotation+1)%4;}
        public bool Drop(){if(Over)return false;Add(X,Rotation,0);if(!Over){int cx=15+((Xs.Count*29+Difficulty*11)%71);Add(cx,(Xs.Count+Difficulty)%4,1);}return true;}
        void Add(int x,int rot,int owner){int center=Xs.Count==0?50:(int)Math.Round(Xs.Average());int tolerance=Math.Max(10,28-Difficulty*3-Xs.Count/3);Xs.Add(x);Rots.Add(rot);Owners.Add(owner);if(Math.Abs(x-center)>tolerance){Over=true;Turn=owner;}else if(owner==0)Score++;else CpuScore++;}
        public AnimalStackSave Save(){return new AnimalStackSave{difficulty=Difficulty,turn=Turn,score=Score,cpuScore=CpuScore,x=X,rotation=Rotation,xs=Xs.ToArray(),rots=Rots.ToArray(),owners=Owners.ToArray(),over=Over};}
        public static AnimalStackBoard FromSave(AnimalStackSave s){if(s==null||s.version!=1||s.xs==null||s.rots==null||s.owners==null||s.xs.Length!=s.rots.Length||s.xs.Length!=s.owners.Length)throw new ArgumentException();var b=new AnimalStackBoard(s.difficulty);b.Turn=s.turn;b.Score=s.score;b.CpuScore=s.cpuScore;b.X=s.x;b.Rotation=s.rotation;b.Xs.AddRange(s.xs);b.Rots.AddRange(s.rots);b.Owners.AddRange(s.owners);b.Over=s.over;return b;}
    }

    [Serializable] public sealed class SnakesArenaSave { public int version=1,difficulty,score,steps,dir,food; public int[] body; public bool over; }
    public sealed class SnakesArenaBoard
    {
        public const int W=12,H=12; public int Difficulty,Score,Steps,Dir=1,Food=77; public List<int> Body=new List<int>{65,64,63}; public bool Over;
        public SnakesArenaBoard(int d){Difficulty=Math.Max(0,Math.Min(4,d));Food=(17+d*19)%144;if(Body.Contains(Food))Food=10;}
        public void Turn(int d){if(Over||d<0||d>3||(d+2)%4==Dir)return;Dir=d;}
        public bool Step(){if(Over)return false;int h=Body[0],r=h/W,c=h%W,n=(Dir==0?(r-1)*W+c:Dir==1?r*W+c+1:Dir==2?(r+1)*W+c:r*W+c-1);Steps++;if(n<0||n>=W*H||(Dir==1&&c==W-1)||(Dir==3&&c==0)||Body.Contains(n)){Over=true;return true;}Body.Insert(0,n);if(n==Food){Score++;Food=(Food+37+Steps*11+Difficulty*5)%144;if(Body.Contains(Food))Food=(Food+23)%144;}else Body.RemoveAt(Body.Count-1);return true;}
        public SnakesArenaSave Save(){return new SnakesArenaSave{difficulty=Difficulty,score=Score,steps=Steps,dir=Dir,food=Food,body=Body.ToArray(),over=Over};}
        public static SnakesArenaBoard FromSave(SnakesArenaSave s){if(s==null||s.version!=1||s.body==null||s.body.Length<1)throw new ArgumentException();var b=new SnakesArenaBoard(s.difficulty);b.Score=s.score;b.Steps=s.steps;b.Dir=s.dir;b.Food=s.food;b.Body=new List<int>(s.body);b.Over=s.over;return b;}
    }

    [Serializable] public sealed class GuessPersonSave { public int version=1,difficulty,target,turns; public bool[] active; public bool over,won; }
    public sealed class GuessPersonBoard
    {
        public static readonly string[] Names={"Ari","Bea","Cal","Dee","Eli","Fay","Gus","Hope","Ian","Joy","Kai","Luz"};
        public static readonly string[] Traits={"GLASSES","HAT","LONG HAIR","DARK HAIR","SMILE","BEARD"};
        public int Difficulty,Target,Turns; public bool[] Active=Enumerable.Repeat(true,12).ToArray(); public bool Over,Won;
        public GuessPersonBoard(int d){Difficulty=Math.Max(0,Math.Min(4,d));Target=(d*5+7)%12;}
        public static bool Has(int person,int trait){int[] masks={0xAAA,0x924,0xE38,0xC69,0x5B5,0x18C};return person>=0&&person<12&&trait>=0&&trait<masks.Length&&((masks[trait]>>person)&1)!=0;}
        public bool Ask(int trait){if(Over||trait<0||trait>=Traits.Length)return false;bool answer=Has(Target,trait);for(int i=0;i<Active.Length;i++)if(Active[i]&&Has(i,trait)!=answer)Active[i]=false;Turns++;return true;}
        public bool Guess(int person){if(Over||person<0||person>=12||!Active[person])return false;Turns++;Over=true;Won=person==Target;return true;}
        public GuessPersonSave Save(){return new GuessPersonSave{difficulty=Difficulty,target=Target,turns=Turns,active=(bool[])Active.Clone(),over=Over,won=Won};}
        public static GuessPersonBoard FromSave(GuessPersonSave s){if(s==null||s.version!=1||s.active==null||s.active.Length!=12)throw new ArgumentException();var b=new GuessPersonBoard(s.difficulty);b.Target=s.target;b.Turns=s.turns;b.Active=(bool[])s.active.Clone();b.Over=s.over;b.Won=s.won;return b;}
    }
}
