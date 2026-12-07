using System;
using System.Collections.Generic;
using System.Linq;

namespace PocketArcade
{
    [Serializable] public sealed class NumberDropSave { public int version = 1, difficulty, score, next; public int[] cells; }
    public sealed class NumberDropBoard
    {
        readonly Stack<int[]> undo = new Stack<int[]>(); readonly Random random; public int Difficulty, Rows, Cols, Score, Next; public int[] Cells;
        public bool CanUndo { get { return undo.Count > 0; } } public bool IsOver { get { for (int c=0;c<Cols;c++) if (Cells[c]==0) return false; return true; } }
        public NumberDropBoard(int seed,int difficulty){Difficulty=Math.Max(0,Math.Min(4,difficulty));Rows=7+Difficulty;Cols=5;Cells=new int[Rows*Cols];random=new Random(seed);Next=2;}
        int[] Snapshot(){var s=new int[Cells.Length+2];s[0]=Score;s[1]=Next;Array.Copy(Cells,0,s,2,Cells.Length);return s;}
        void Restore(int[] s){Score=s[0];Next=s[1];Array.Copy(s,2,Cells,0,Cells.Length);}
        public bool Drop(int col){if(col<0||col>=Cols||IsOver)return false;int row=Rows-1;while(row>=0&&Cells[row*Cols+col]!=0)row--;if(row<0)return false;undo.Push(Snapshot());Cells[row*Cols+col]=Next;Score+=Next;while(row<Rows-1&&Cells[(row+1)*Cols+col]==Cells[row*Cols+col]){Cells[(row+1)*Cols+col]*=2;Score+=Cells[(row+1)*Cols+col];Cells[row*Cols+col]=0;row++;}Next=random.Next(100)<72?2:4;return true;}
        public bool Undo(){if(!CanUndo)return false;Restore(undo.Pop());return true;}
        public NumberDropSave Save(){return new NumberDropSave{difficulty=Difficulty,score=Score,next=Next,cells=(int[])Cells.Clone()};}
        public static NumberDropBoard FromSave(NumberDropSave s){if(s==null||s.version!=1)throw new ArgumentException();var b=new NumberDropBoard(1,s.difficulty);if(s.cells==null||s.cells.Length!=b.Cells.Length)throw new ArgumentException();b.Cells=(int[])s.cells.Clone();b.Score=s.score;b.Next=s.next;return b;}
    }

    [Serializable] public sealed class NumberConnectSave { public int version=1,difficulty,score; public int[] cells; }
    public sealed class NumberConnectBoard
    {
        readonly Stack<int[]> undo=new Stack<int[]>();readonly Random random;public int Difficulty,Size,Score;public int[] Cells;public List<int> Selected=new List<int>();public bool CanUndo{get{return undo.Count>0;}}
        public NumberConnectBoard(int seed,int difficulty){Difficulty=Math.Max(0,Math.Min(4,difficulty));Size=5+Difficulty/2;random=new Random(seed);Cells=new int[Size*Size];for(int i=0;i<Cells.Length;i++)Cells[i]=random.Next(100)<65?2:random.Next(100)<75?4:8;}
        bool Adjacent(int a,int b){return Math.Abs(a%Size-b%Size)+Math.Abs(a/Size-b/Size)==1;}
        public bool Select(int i){if(i<0||i>=Cells.Length)return false;if(Selected.Count==0){Selected.Add(i);return true;}if(Selected.Contains(i)){Selected.RemoveRange(Selected.IndexOf(i)+1,Selected.Count-Selected.IndexOf(i)-1);return true;}if(!Adjacent(Selected[Selected.Count-1],i)||Cells[i]!=Cells[Selected[0]])return false;Selected.Add(i);return true;}
        public bool Merge(){if(Selected.Count<2)return false;var snap=new int[Cells.Length+1];snap[0]=Score;Array.Copy(Cells,0,snap,1,Cells.Length);undo.Push(snap);int value=Cells[Selected[0]];for(int n=1;n<Selected.Count;n++)value*=2;for(int n=0;n<Selected.Count;n++)Cells[Selected[n]]=random.Next(100)<75?2:4;Cells[Selected[Selected.Count-1]]=value;Score+=value;Selected.Clear();return true;}
        public void Cancel(){Selected.Clear();}public bool Undo(){if(!CanUndo)return false;var s=undo.Pop();Score=s[0];Array.Copy(s,1,Cells,0,Cells.Length);Selected.Clear();return true;}
        public NumberConnectSave Save(){return new NumberConnectSave{difficulty=Difficulty,score=Score,cells=(int[])Cells.Clone()};}
        public static NumberConnectBoard FromSave(NumberConnectSave s){if(s==null||s.version!=1)throw new ArgumentException();var b=new NumberConnectBoard(1,s.difficulty);if(s.cells==null||s.cells.Length!=b.Cells.Length)throw new ArgumentException();b.Cells=(int[])s.cells.Clone();b.Score=s.score;return b;}
    }

    [Serializable] public sealed class WoodBlocksSave { public int version=1,difficulty,score,piece; public bool[] cells; }
    public sealed class WoodBlocksBoard
    {
        readonly Stack<bool[]> undo=new Stack<bool[]>();public int Difficulty,Size=8,Score,Piece;public bool[] Cells=new bool[64];public bool CanUndo{get{return undo.Count>0;}}public int PieceLength{get{return 1+(Piece%3);}}
        public WoodBlocksBoard(int difficulty){Difficulty=Math.Max(0,Math.Min(4,difficulty));}
        public bool Place(int cell){int x=cell%Size;if(cell<0||cell>=Cells.Length||x+PieceLength>Size)return false;for(int n=0;n<PieceLength;n++)if(Cells[cell+n])return false;var s=new bool[Cells.Length+2];s[0]=Score>0;s[1]=Piece>0;Array.Copy(Cells,0,s,2,Cells.Length);undo.Push(s);for(int n=0;n<PieceLength;n++)Cells[cell+n]=true;Score+=PieceLength;Piece++;for(int r=0;r<Size;r++)if(Enumerable.Range(0,Size).All(c=>Cells[r*Size+c])){for(int c=0;c<Size;c++)Cells[r*Size+c]=false;Score+=10;}for(int c=0;c<Size;c++)if(Enumerable.Range(0,Size).All(r=>Cells[r*Size+c])){for(int r=0;r<Size;r++)Cells[r*Size+c]=false;Score+=10;}return true;}
        public bool Undo(){if(!CanUndo)return false;var s=undo.Pop();Array.Copy(s,2,Cells,0,Cells.Length);Score=Math.Max(0,Score-PieceLength);Piece=Math.Max(0,Piece-1);return true;}
        public WoodBlocksSave Save(){return new WoodBlocksSave{difficulty=Difficulty,score=Score,piece=Piece,cells=(bool[])Cells.Clone()};}
        public static WoodBlocksBoard FromSave(WoodBlocksSave s){if(s==null||s.cells==null||s.cells.Length!=64)throw new ArgumentException();var b=new WoodBlocksBoard(s.difficulty);b.Cells=(bool[])s.cells.Clone();b.Score=s.score;b.Piece=s.piece;return b;}
    }

    [Serializable] public sealed class ColorBlocksSave { public int version=1,difficulty,score,hammers=2; public int[] cells; }
    public sealed class ColorBlocksBoard
    {
        readonly Stack<int[]> undo=new Stack<int[]>();public int Difficulty,Size,Score,Hammers=2;public int[] Cells;public bool CanUndo{get{return undo.Count>0;}}
        public ColorBlocksBoard(int seed,int difficulty){Difficulty=Math.Max(0,Math.Min(4,difficulty));Size=7+Difficulty/2;Cells=new int[Size*Size];var r=new Random(seed);for(int i=0;i<Cells.Length;i++)Cells[i]=1+r.Next(5);}
        List<int> Group(int start){var list=new List<int>();if(start<0||start>=Cells.Length||Cells[start]==0)return list;int color=Cells[start];var q=new Queue<int>();q.Enqueue(start);list.Add(start);while(q.Count>0){int i=q.Dequeue(),x=i%Size,y=i/Size;int[] ns={x>0?i-1:-1,x<Size-1?i+1:-1,y>0?i-Size:-1,y<Size-1?i+Size:-1};foreach(int n in ns)if(n>=0&&Cells[n]==color&&!list.Contains(n)){list.Add(n);q.Enqueue(n);}}return list;}
        public bool Clear(int cell,bool hammer){var g=hammer?new List<int>(new[]{cell}):Group(cell);if((!hammer&&g.Count<2)||cell<0||cell>=Cells.Length||Cells[cell]==0||hammer&&Hammers<=0)return false;var s=new int[Cells.Length+2];s[0]=Score;s[1]=Hammers;Array.Copy(Cells,0,s,2,Cells.Length);undo.Push(s);foreach(int i in g)Cells[i]=0;if(hammer)Hammers--;Score+=g.Count*g.Count;for(int c=0;c<Size;c++){var vals=new List<int>();for(int r=Size-1;r>=0;r--)if(Cells[r*Size+c]>0)vals.Add(Cells[r*Size+c]);for(int r=Size-1,k=0;r>=0;r--,k++)Cells[r*Size+c]=k<vals.Count?vals[k]:0;}return true;}
        public bool Undo(){if(!CanUndo)return false;var s=undo.Pop();Score=s[0];Hammers=s[1];Array.Copy(s,2,Cells,0,Cells.Length);return true;}
        public ColorBlocksSave Save(){return new ColorBlocksSave{difficulty=Difficulty,score=Score,hammers=Hammers,cells=(int[])Cells.Clone()};}
        public static ColorBlocksBoard FromSave(ColorBlocksSave s){if(s==null||s.cells==null)throw new ArgumentException();var b=new ColorBlocksBoard(1,s.difficulty);if(s.cells.Length!=b.Cells.Length)throw new ArgumentException();b.Cells=(int[])s.cells.Clone();b.Score=s.score;b.Hammers=s.hammers;return b;}
    }

    [Serializable] public sealed class TapMatchSave { public int version=1,difficulty,score;public int[] tiles,tray; }
    public sealed class TapMatchBoard
    {
        readonly Stack<int[]> undo=new Stack<int[]>();public int Difficulty,Score;public List<int> Tiles=new List<int>(),Tray=new List<int>();public bool CanUndo{get{return undo.Count>0;}}public bool IsLost{get{return Tray.Count>=7;}}public bool IsSolved{get{return Tiles.Count==0&&Tray.Count==0;}}
        public TapMatchBoard(int seed,int difficulty){Difficulty=Math.Max(0,Math.Min(4,difficulty));var r=new Random(seed);int kinds=6+Difficulty;for(int k=0;k<kinds;k++)for(int n=0;n<3;n++)Tiles.Insert(r.Next(Tiles.Count+1),k);}
        int[] Snap(){var a=new int[3+Tiles.Count+Tray.Count];a[0]=Score;a[1]=Tiles.Count;a[2]=Tray.Count;Tiles.CopyTo(a,3);Tray.CopyTo(a,3+Tiles.Count);return a;}
        void Restore(int[] a){Score=a[0];Tiles=a.Skip(3).Take(a[1]).ToList();Tray=a.Skip(3+a[1]).Take(a[2]).ToList();}
        public bool Tap(int index){if(index<0||index>=Tiles.Count||IsLost||IsSolved)return false;undo.Push(Snap());int kind=Tiles[index];Tiles.RemoveAt(index);Tray.Add(kind);if(Tray.Count(v=>v==kind)==3){Tray.RemoveAll(v=>v==kind);Score+=30;}return true;}
        public bool Undo(){if(!CanUndo)return false;Restore(undo.Pop());return true;}
        public TapMatchSave Save(){return new TapMatchSave{difficulty=Difficulty,score=Score,tiles=Tiles.ToArray(),tray=Tray.ToArray()};}
        public static TapMatchBoard FromSave(TapMatchSave s){if(s==null||s.tiles==null||s.tray==null)throw new ArgumentException();var b=new TapMatchBoard(1,s.difficulty);b.Tiles=s.tiles.ToList();b.Tray=s.tray.ToList();b.Score=s.score;return b;}
    }
}
