using System;
using UnityEngine;
using UnityEngine.UI;

namespace PocketArcade
{
    public sealed partial class PocketArcadeApp
    {
        private NumberDropBoard _numberDrop; private NumberConnectBoard _numberConnect; private WoodBlocksBoard _woodBlocks; private ColorBlocksBoard _colorBlocks; private TapMatchBoard _tapMatch;
        private static readonly Color[] BatchTwoColors = { new Color32(255,107,117,255),new Color32(255,209,102,255),new Color32(54,214,180,255),new Color32(98,168,255,255),new Color32(181,140,255,255),new Color32(255,159,85,255) };
        private Color NumberColor(int value){int power=0;while(value>2){value/=2;power++;}return BatchTwoColors[Mathf.Clamp(power,0,BatchTwoColors.Length-1)];}

        private void ShowNumberDrop()
        {
            if (Art.HasReferenceArtwork || VideoReviewEnabled) { ShowReferenceNumberDrop(); return; }
            int session=++_screenSession;const string id="115_NUMBERDROP";int difficulty=ReferenceDifficultyFor(id);
            if(_numberDrop==null||_numberDrop.Difficulty!=difficulty){try{_numberDrop=NumberDropBoard.FromSave(SaveStore.Load<NumberDropSave>("numberdrop.v1"));if(_numberDrop.Difficulty!=difficulty)throw new ArgumentException();}catch{_numberDrop=new NumberDropBoard(LevelSeed(id,Level(id)),difficulty);}}
            var board=_numberDrop;Action fresh=()=>{_numberDrop=new NumberDropBoard(LevelSeed(id,Level(id)),difficulty);SaveStore.Delete("numberdrop.v1");ShowNumberDrop();};Action render=null;
            render=()=>{if(session!=_screenSession)return;GameplayScreen("Number Merge",id,SortDifficultyNames[difficulty]+"  Drop matching blocks",()=>Confirm("Restart game?","Clear every number block?",fresh));SaveStore.Write("numberdrop.v1",board.Save());Hud("Score",board.Score.ToString(),"Next",board.Next.ToString());
                float side;var area=BoardArea(ContentTop+25,2,900,new Color32(35,29,65,255),out side);float gap=6,cell=Mathf.Min((side-gap*(board.Cols+1))/board.Cols,(side-gap*(board.Rows+1))/board.Rows);
                for(int r=0;r<board.Rows;r++)for(int c=0;c<board.Cols;c++){int col=c,v=board.Cells[r*board.Cols+c];var b=Button(area,v==0?"":v.ToString(),v==0?new Color(1,1,1,.07f):NumberColor(v),()=>{if(board.Drop(col)){Play(Sfx.Merge);render();}else Play(Sfx.Bad);});b.name="NumberDrop.Cell."+r+"."+c;Place(b.GetComponent<RectTransform>(),gap+c*(cell+gap),gap+r*(cell+gap),cell,cell);RoundSurface(b.GetComponent<RectTransform>(),b.image.color);}
                ActionRow(BottomRow(0),new Act("NumberDrop.Undo","UNDO","undo",1,()=>{if(board.Undo())render();},board.CanUndo),new Act("NumberDrop.New","NEW","restart",0,()=>Confirm("New game?","Clear the board?",fresh)));
                if(board.IsOver)Toast("No more drops â€” start a new game");};render();
        }

        private void ShowNumberConnect()
        {
            if (Art.HasReferenceArtwork || VideoReviewEnabled) { ShowReferenceNumberConnect(); return; }
            int session=++_screenSession;const string id="83_2248";int difficulty=ReferenceDifficultyFor(id);
            if(_numberConnect==null||_numberConnect.Difficulty!=difficulty){try{_numberConnect=NumberConnectBoard.FromSave(SaveStore.Load<NumberConnectSave>("numberconnect.v1"));if(_numberConnect.Difficulty!=difficulty)throw new ArgumentException();}catch{_numberConnect=new NumberConnectBoard(LevelSeed(id,Level(id)),difficulty);}}
            var board=_numberConnect;Action fresh=()=>{_numberConnect=new NumberConnectBoard(LevelSeed(id,Level(id)),difficulty);SaveStore.Delete("numberconnect.v1");ShowNumberConnect();};Action render=null;
            render=()=>{if(session!=_screenSession)return;GameplayScreen("NUMBER CONNECT",id,SortDifficultyNames[difficulty]+"  Link equal neighbours",()=>Confirm("Restart game?","Generate a new number grid?",fresh));SaveStore.Write("numberconnect.v1",board.Save());Hud("Score",board.Score.ToString(),"Linked",board.Selected.Count.ToString());float side;var area=BoardArea(ContentTop+28,2,900,new Color32(17,49,61,255),out side);float gap=8,cell=(side-gap*(board.Size+1))/board.Size;
                for(int i=0;i<board.Cells.Length;i++){int index=i,v=board.Cells[i];bool selected=board.Selected.Contains(i);var b=Button(area,v.ToString(),selected?Color.white:NumberColor(v),()=>{if(board.Select(index)){Play(Sfx.Tap);render();}else Play(Sfx.Bad);});b.name="NumberConnect.Cell."+i;Place(b.GetComponent<RectTransform>(),gap+i%board.Size*(cell+gap),gap+i/board.Size*(cell+gap),cell,cell);BoardTile(b,selected?Color.white:NumberColor(v),selected?Ink:Color.white);}
                ActionRow(BottomRow(0),new Act("NumberConnect.Undo","UNDO","undo",1,()=>{if(board.Undo())render();},board.CanUndo),new Act("NumberConnect.Cancel","CANCEL","close",0,()=>{board.Cancel();render();},board.Selected.Count>0),new Act("NumberConnect.Merge","MERGE","check",2,()=>{if(board.Merge()){Play(Sfx.Merge);render();}},board.Selected.Count>1));};render();
        }

        private void ShowWoodenBlocks()
        {
            if (Art.HasReferenceArtwork || VideoReviewEnabled) { ShowReferenceWoodenBlocks(); return; }
            int session=++_screenSession;const string id="62_BLOCKPUZZLE";int difficulty=ReferenceDifficultyFor(id);
            if(_woodBlocks==null||_woodBlocks.Difficulty!=difficulty){try{_woodBlocks=WoodBlocksBoard.FromSave(SaveStore.Load<WoodBlocksSave>("woodblocks.v1"));if(_woodBlocks.Difficulty!=difficulty)throw new ArgumentException();}catch{_woodBlocks=new WoodBlocksBoard(difficulty);}}
            var board=_woodBlocks;Action fresh=()=>{_woodBlocks=new WoodBlocksBoard(difficulty);SaveStore.Delete("woodblocks.v1");ShowWoodenBlocks();};Action render=null;
            render=()=>{if(session!=_screenSession)return;GameplayScreen("Wooden Blocks",id,SortDifficultyNames[difficulty]+"  Fill rows and columns",()=>Confirm("Restart game?","Clear every wooden block?",fresh));SaveStore.Write("woodblocks.v1",board.Save());Hud("Score",board.Score.ToString(),"Piece",board.PieceLength+" blocks");float side;var area=BoardArea(ContentTop+30,2,900,new Color32(74,43,27,255),out side);float gap=5,cell=(side-gap*9)/8;
                for(int i=0;i<64;i++){int index=i;var color=board.Cells[i]?new Color32(216,139,67,255):new Color32(102,65,42,255);var b=Button(area,"",color,()=>{if(board.Place(index)){Play(Sfx.Place);render();}else{Play(Sfx.Bad);Toast("The whole piece must fit");}});b.name="WoodBlocks.Cell."+i;Place(b.GetComponent<RectTransform>(),gap+i%8*(cell+gap),gap+i/8*(cell+gap),cell,cell);RoundSurface(b.GetComponent<RectTransform>(),color);}
                ActionRow(BottomRow(0),new Act("WoodBlocks.Undo","UNDO","undo",1,()=>{if(board.Undo())render();},board.CanUndo),new Act("WoodBlocks.New","NEW","restart",0,()=>Confirm("New game?","Clear the board?",fresh)));};render();
        }

        private void ShowColorBlocks()
        {
            if (Art.HasReferenceArtwork || VideoReviewEnabled) { ShowReferenceColorBlocks(); return; }
            int session=++_screenSession;const string id="116_BLOCKBLAST";int difficulty=ReferenceDifficultyFor(id);bool hammer=false;
            if(_colorBlocks==null||_colorBlocks.Difficulty!=difficulty){try{_colorBlocks=ColorBlocksBoard.FromSave(SaveStore.Load<ColorBlocksSave>("colorblocks.v1"));if(_colorBlocks.Difficulty!=difficulty)throw new ArgumentException();}catch{_colorBlocks=new ColorBlocksBoard(LevelSeed(id,Level(id)),difficulty);}}
            var board=_colorBlocks;Action fresh=()=>{_colorBlocks=new ColorBlocksBoard(LevelSeed(id,Level(id)),difficulty);SaveStore.Delete("colorblocks.v1");ShowColorBlocks();};Action render=null;
            render=()=>{if(session!=_screenSession)return;GameplayScreen("Color Blocks",id,hammer?"Hammer: remove one block":"Clear connected colour groups",()=>Confirm("Restart game?","Restore a fresh colour board?",fresh));SaveStore.Write("colorblocks.v1",board.Save());Hud("Score",board.Score.ToString(),"Hammers",board.Hammers.ToString());float side;var area=BoardArea(ContentTop+28,2,900,new Color32(36,29,70,255),out side);float gap=4,cell=(side-gap*(board.Size+1))/board.Size;
                for(int i=0;i<board.Cells.Length;i++){int index=i,v=board.Cells[i];var color=v==0?new Color(1,1,1,.05f):BatchTwoColors[(v-1)%BatchTwoColors.Length];var b=Button(area,"",color,()=>{if(board.Clear(index,hammer)){hammer=false;Play(Sfx.Merge);render();}else Play(Sfx.Bad);});b.name="ColorBlocks.Cell."+i;Place(b.GetComponent<RectTransform>(),gap+i%board.Size*(cell+gap),gap+i/board.Size*(cell+gap),cell,cell);RoundSurface(b.GetComponent<RectTransform>(),color);}
                ActionRow(BottomRow(0),new Act("ColorBlocks.Undo","UNDO","undo",1,()=>{if(board.Undo())render();},board.CanUndo),new Act("ColorBlocks.Hammer","HAMMER","hammer",2,()=>{hammer=!hammer;render();},board.Hammers>0),new Act("ColorBlocks.New","NEW","restart",0,()=>Confirm("New game?","Replace this board?",fresh)));};render();
        }

        private void ShowTapMatch()
        {
            if (Art.HasReferenceArtwork || VideoReviewEnabled) { ShowReferenceTapMatch(); return; }
            int session=++_screenSession;const string id="64_TAPMATCH";int difficulty=ReferenceDifficultyFor(id);bool reported=false;
            if(_tapMatch==null||_tapMatch.Difficulty!=difficulty){try{_tapMatch=TapMatchBoard.FromSave(SaveStore.Load<TapMatchSave>("tapmatch.v1"));if(_tapMatch.Difficulty!=difficulty)throw new ArgumentException();}catch{_tapMatch=new TapMatchBoard(LevelSeed(id,Level(id)),difficulty);}}
            var board=_tapMatch;Action fresh=()=>{_tapMatch=new TapMatchBoard(LevelSeed(id,Level(id)),difficulty);SaveStore.Delete("tapmatch.v1");ShowTapMatch();};Action render=null;
            render=()=>{if(session!=_screenSession)return;GameplayScreen("Tap Match",id,board.IsLost?"Tray full":board.IsSolved?"Board cleared":"Collect matching sets of three",()=>Confirm("Restart game?","Shuffle a new tile board?",fresh));SaveStore.Write("tapmatch.v1",board.Save());Hud("Score",board.Score.ToString(),"Tray",board.Tray.Count+" / 7");float side;var area=BoardArea(ContentTop+25,2,820,new Color32(20,59,54,255),out side);int cols=6;float gap=7,cell=(side-gap*(cols+1))/cols;
                for(int i=0;i<board.Tiles.Count;i++){int index=i,v=board.Tiles[i];var b=Button(area,(v+1).ToString(),BatchTwoColors[v%BatchTwoColors.Length],()=>{if(board.Tap(index)){Play(Sfx.Place);render();}});b.name="TapMatch.Tile."+i;Place(b.GetComponent<RectTransform>(),gap+i%cols*(cell+gap),gap+i/cols*(cell+gap),cell,cell);RoundSurface(b.GetComponent<RectTransform>(),b.image.color);}
                float trayW=(ScreenW-80-6*8)/7f;for(int i=0;i<7;i++){int v=i<board.Tray.Count?board.Tray[i]:-1;var p=Panel(_root,v<0?new Color(1,1,1,.08f):BatchTwoColors[v%BatchTwoColors.Length]);Place(p,40+i*(trayW+8),BottomRow(1),trayW,RowHeight*.75f);RoundSurface(p,p.GetComponent<Image>().color);if(v>=0){var t=Text(p,(v+1).ToString(),30,FontStyle.Bold,Color.white);Stretch(t.GetComponent<RectTransform>());}}
                ActionRow(BottomRow(0),new Act("TapMatch.Undo","UNDO","undo",1,()=>{if(board.Undo())render();},board.CanUndo),new Act("TapMatch.New",board.IsLost||board.IsSolved?"PLAY AGAIN":"SHUFFLE","restart",0,()=>Confirm("New game?","Shuffle all tiles?",fresh)));
                if(board.IsSolved&&!reported){reported=true;StartCoroutine(ResultAfter(session,.35f,()=>ShowResult(true,"Triple match!","Every tile was cleared.",new[]{new Stat("Score",board.Score.ToString())},"PLAY AGAIN",fresh)));}else if(board.IsLost)Toast("Tray full â€” undo or play again");};render();
        }
    }
}
