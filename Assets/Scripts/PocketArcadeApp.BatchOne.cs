using System;
using UnityEngine;
using UnityEngine.UI;

namespace PocketArcade
{
    public sealed partial class PocketArcadeApp
    {
        private BlockFillBoard _blockFill;
        private MultiFillBoard _multiFill;
        private EscapeBoard _escape;
        private ChessPuzzleBoard _chessPuzzle;
        private static readonly Color[] BatchColors = {
            new Color32(244, 82, 92, 255), new Color32(255, 190, 48, 255), new Color32(65, 197, 112, 255),
            new Color32(64, 139, 246, 255), new Color32(161, 91, 222, 255), new Color32(242, 117, 53, 255)
        };

        private void ShowBlockFill()
        {
            if (Art.HasReferenceArtwork || VideoReviewEnabled) { ShowReferenceBlockFill(); return; }
            int session = ++_screenSession; const string id = "108_FILL"; int difficulty = ReferenceDifficultyFor(id);
            if (_blockFill == null || _blockFill.Difficulty != difficulty)
            {
                try { _blockFill = BlockFillBoard.FromSave(SaveStore.Load<BlockFillSave>("blockfill.v1")); if (_blockFill.Difficulty != difficulty) throw new ArgumentException(); }
                catch { _blockFill = new BlockFillBoard(difficulty); }
            }
            var board = _blockFill; bool reported = board.IsSolved; int hint = -1;
            Action fresh = () => { _blockFill = new BlockFillBoard(difficulty); SaveStore.Delete("blockfill.v1"); ShowBlockFill(); };
            Action next = () => { SetLevel(id, Level(id) + 1); _blockFill = new BlockFillBoard(difficulty); SaveStore.Delete("blockfill.v1"); ShowBlockFill(); };
            Action render = null;
            render = () =>
            {
                if (session != _screenSession) return;
                GameplayScreen("Block Fill", id, SortDifficultyNames[difficulty] + "  Level " + Level(id), () => Confirm("Restart level?", "Remove every placed block?", fresh));
                SaveStore.Write("blockfill.v1", board.Save());
                Hud("Left", board.Remaining.ToString(), "Piece", board.PieceLength == 1 ? "1 block" : "2 blocks");
                float side; var area = BoardArea(ContentTop + 30, 2, 900, new Color32(26, 33, 45, 255), out side); float gap = 8, cell = (side - gap * (board.Size + 1)) / board.Size;
                for (int i = 0; i < board.Filled.Length; i++)
                {
                    int captured = i; bool marked = i == hint;
                    var button = Button(area, "", board.Filled[i] ? BatchColors[(i / board.Size) % BatchColors.Length] : marked ? Ui.Gold : Ui.SurfaceHi, () =>
                    {
                        if (!board.Place(captured)) { Play(Sfx.Bad); Toast("Place the whole piece in empty squares"); return; }
                        hint = -1; Play(Sfx.Place); render();
                    });
                    button.name = "BlockFill.Cell." + i; Place(button.GetComponent<RectTransform>(), gap + i % board.Size * (cell + gap), gap + i / board.Size * (cell + gap), cell, cell); RoundSurface(button.GetComponent<RectTransform>(), button.image.color);
                }
                ActionRow(BottomRow(0),
                    new Act("BlockFill.Undo", "UNDO", "undo", 1, () => { if (board.Undo()) { hint = -1; render(); } }, board.CanUndo),
                    new Act("BlockFill.Hint", "HINT", "bulb", 2, () => { hint = board.Hint(); Play(Sfx.Pop); render(); }, !board.IsSolved),
                    new Act("BlockFill.Reset", "RESET", "restart", 0, () => Confirm("Restart level?", "Remove every block?", fresh), !board.IsSolved));
                if (board.IsSolved && !reported) { reported = true; StartCoroutine(ResultAfter(session, .35f, () => ShowResult(true, "Perfect fit!", "Every block is in place.", null, "NEXT LEVEL", next))); }
            };
            render();
        }

        private void ShowMultiColorFill()
        {
            if (Art.HasReferenceArtwork || VideoReviewEnabled) { ShowReferenceMultiFill(); return; }
            int session = ++_screenSession; const string id = "108_FILL2"; int difficulty = ReferenceDifficultyFor(id);
            if (_multiFill == null || _multiFill.Difficulty != difficulty)
            {
                try { _multiFill = MultiFillBoard.FromSave(SaveStore.Load<MultiFillSave>("multifill.v1")); if (_multiFill.Difficulty != difficulty) throw new ArgumentException(); }
                catch { _multiFill = new MultiFillBoard(LevelSeed(id, Level(id)), difficulty); }
            }
            var board = _multiFill; bool reported = board.IsSolved; int suggested = -1;
            Action fresh = () => { _multiFill = new MultiFillBoard(LevelSeed(id, Level(id)), difficulty); SaveStore.Delete("multifill.v1"); ShowMultiColorFill(); };
            Action next = () => { SetLevel(id, Level(id) + 1); _multiFill = new MultiFillBoard(LevelSeed(id, Level(id)), difficulty); SaveStore.Delete("multifill.v1"); ShowMultiColorFill(); };
            Action render = null;
            render = () =>
            {
                if (session != _screenSession) return;
                GameplayScreen("Multi-Color Fill", id, SortDifficultyNames[difficulty] + "  Level " + Level(id), () => Confirm("Restart level?", "Restore the original colours?", fresh));
                SaveStore.Write("multifill.v1", board.Save()); Hud("Moves", board.Moves + " / " + board.MoveLimit, "Colors", board.ColorCount.ToString());
                float side; var area = BoardArea(ContentTop + 24, 2, 900, Color.clear, out side); float gap = 3, cell = (side - gap * (board.Size - 1)) / board.Size;
                for (int i = 0; i < board.Cells.Length; i++)
                {
                    var tile = Panel(area, BatchColors[board.Cells[i]]); tile.name = "MultiFill.Cell." + i; tile.GetComponent<Image>().raycastTarget = false;
                    Place(tile, i % board.Size * (cell + gap), i / board.Size * (cell + gap), cell, cell); RoundSurface(tile, BatchColors[board.Cells[i]]);
                }
                float width = (ScreenW - 80 - (board.ColorCount - 1) * 16) / board.ColorCount;
                for (int color = 0; color < board.ColorCount; color++)
                {
                    int chosen = color; var pick = Button(_root, suggested == color ? "!" : "", BatchColors[color], () => { if (board.Choose(chosen)) { suggested = -1; Play(Sfx.Merge); render(); } });
                    pick.name = "MultiFill.Color." + color; Place(pick.GetComponent<RectTransform>(), 40 + color * (width + 16), BottomRow(1), width, RowHeight); RoundSurface(pick.GetComponent<RectTransform>(), BatchColors[color]);
                }
                ActionRow(BottomRow(0),
                    new Act("MultiFill.Undo", "UNDO", "undo", 1, () => { if (board.Undo()) render(); }, board.CanUndo),
                    new Act("MultiFill.Hint", "HINT", "bulb", 2, () => { suggested = board.Hint(); Play(Sfx.Pop); render(); }, !board.IsSolved),
                    new Act("MultiFill.Reset", "RESET", "restart", 0, () => Confirm("Restart level?", "Restore the original colours?", fresh), !board.IsSolved));
                if (board.IsSolved && !reported) { reported = true; StartCoroutine(ResultAfter(session, .35f, () => ShowResult(true, "One colour!", "You flooded the entire board.", new[] { new Stat("Moves", board.Moves.ToString()) }, "NEXT LEVEL", next))); }
                else if (board.Moves >= board.MoveLimit && !board.IsSolved) Toast("Move target reached — you can still finish");
            };
            render();
        }

        private void ShowEscape()
        {
            if (Art.HasReferenceArtwork || VideoReviewEnabled) { ShowReferenceEscape(); return; }
            int session = ++_screenSession; const string id = "110_UNBLOCKME"; int difficulty = ReferenceDifficultyFor(id);
            if (_escape == null || _escape.Difficulty != difficulty)
            {
                try { _escape = EscapeBoard.FromSave(SaveStore.Load<EscapeSave>("escape.v1")); if (_escape.Difficulty != difficulty) throw new ArgumentException(); }
                catch { _escape = new EscapeBoard(difficulty); }
            }
            var board = _escape; bool reported = board.IsSolved; int selected = 0;
            Action fresh = () => { _escape = new EscapeBoard(difficulty); SaveStore.Delete("escape.v1"); ShowEscape(); };
            Action next = () => { SetLevel(id, Level(id) + 1); _escape = new EscapeBoard(difficulty); SaveStore.Delete("escape.v1"); ShowEscape(); };
            Action render = null;
            render = () =>
            {
                if (session != _screenSession) return;
                GameplayScreen("Escape", id, SortDifficultyNames[difficulty] + "  Level " + Level(id), () => Confirm("Restart level?", "Put every block back?", fresh)); SaveStore.Write("escape.v1", board.Save());
                Hud("Moves", board.Moves.ToString(), "Goal", "Free red"); float side; var area = BoardArea(ContentTop + 34, 2, 900, new Color32(221, 208, 178, 255), out side); float cell = side / 6f;
                for (int i = 0; i <= 6; i++) { var h = Panel(area, new Color(0, 0, 0, .12f)); h.GetComponent<Image>().raycastTarget = false; Place(h, 0, i * cell - 2, side, 4); var v = Panel(area, new Color(0, 0, 0, .12f)); v.GetComponent<Image>().raycastTarget = false; Place(v, i * cell - 2, 0, 4, side); }
                for (int i = 0; i < board.Blocks.Length; i++)
                {
                    int captured = i; var b = board.Blocks[i]; Color color = b.Target ? BatchColors[0] : i == selected ? Ui.Gold : BatchColors[(i + 2) % BatchColors.Length];
                    var block = Button(area, b.Target ? "EXIT" : (i + 1).ToString(), color, () => { selected = captured; Play(Sfx.Tap); render(); }); block.name = "Escape.Block." + i;
                    Place(block.GetComponent<RectTransform>(), b.X * cell + 7, b.Y * cell + 7, (b.Horizontal ? b.Length : 1) * cell - 14, (b.Horizontal ? 1 : b.Length) * cell - 14); RoundSurface(block.GetComponent<RectTransform>(), color, true);
                }
                ActionRow(BottomRow(0),
                    new Act("Escape.Backward", "MOVE -", "chevron0", 1, () => { if (board.Move(selected, -1)) { Play(Sfx.Place); render(); } else Play(Sfx.Bad); }),
                    new Act("Escape.Forward", "MOVE +", "chevron", 0, () => { if (board.Move(selected, 1)) { Play(Sfx.Place); render(); } else Play(Sfx.Bad); }),
                    new Act("Escape.Undo", "UNDO", "undo", 2, () => { if (board.Undo()) render(); }, board.CanUndo));
                if (board.IsSolved && !reported) { reported = true; StartCoroutine(ResultAfter(session, .35f, () => ShowResult(true, "Escaped!", "The red block reached the exit.", new[] { new Stat("Moves", board.Moves.ToString()) }, "NEXT LEVEL", next))); }
            };
            render();
        }

        private void ShowChessPuzzles()
        {
            if (Art.HasReferenceArtwork || VideoReviewEnabled) { ShowReferenceChess(); return; }
            int session = ++_screenSession; const string id = "81_CHESSPUZZLE"; int difficulty = ReferenceDifficultyFor(id);
            if (_chessPuzzle == null || _chessPuzzle.Difficulty != difficulty)
            {
                try { _chessPuzzle = ChessPuzzleBoard.FromSave(SaveStore.Load<ChessPuzzleSave>("chesspuzzle.v1")); if (_chessPuzzle.Difficulty != difficulty) throw new ArgumentException(); }
                catch { _chessPuzzle = new ChessPuzzleBoard(difficulty); }
            }
            var board = _chessPuzzle; bool reported = board.IsSolved; int selected = -1; int hinted = -1;
            Action fresh = () => { _chessPuzzle = new ChessPuzzleBoard(difficulty); SaveStore.Delete("chesspuzzle.v1"); ShowChessPuzzles(); };
            Action next = () => { SetLevel(id, Level(id) + 1); _chessPuzzle = new ChessPuzzleBoard(difficulty); SaveStore.Delete("chesspuzzle.v1"); ShowChessPuzzles(); };
            Action render = null;
            render = () =>
            {
                if (session != _screenSession) return;
                GameplayScreen("Chess Puzzles", id, SortDifficultyNames[difficulty] + "  Mate in 1", () => Confirm("Restart puzzle?", "Reset the position?", fresh)); SaveStore.Write("chesspuzzle.v1", board.Save());
                Hud("Goal", "Checkmate", "Mistakes", board.Mistakes.ToString()); float side; var area = BoardArea(ContentTop + 25, 2, 900, Color.clear, out side); float cell = side / 8f;
                for (int i = 0; i < 64; i++)
                {
                    int captured = i; string piece = i == board.QueenFrom && !board.IsSolved ? "Q" : i == board.MateSquare && board.IsSolved ? "Q" : i == 45 ? "K" : i == 63 ? "k" : "";
                    Color baseColor = ((i % 8 + i / 8) & 1) == 0 ? new Color32(238, 220, 188, 255) : new Color32(117, 149, 91, 255); if (i == selected || i == hinted) baseColor = Ui.Gold;
                    var square = Button(area, piece, baseColor, () =>
                    {
                        if (captured == board.QueenFrom && !board.IsSolved) { selected = captured; render(); return; }
                        if (selected < 0) { Play(Sfx.Bad); return; }
                        bool mate = board.TryMove(selected, captured); selected = -1; hinted = -1; Play(mate ? Sfx.Good : Sfx.Bad); render();
                    }); square.name = "ChessPuzzle.Cell." + i; Place(square.GetComponent<RectTransform>(), i % 8 * cell, i / 8 * cell, cell, cell); BoardTile(square, baseColor, piece == "k" ? Color.black : new Color32(245, 245, 245, 255)); square.GetComponentInChildren<Text>().fontSize = 56;
                }
                ActionRow(BottomRow(0),
                    new Act("ChessPuzzle.Hint", "HINT", "bulb", 2, () => { hinted = board.MateSquare; selected = board.QueenFrom; Play(Sfx.Pop); render(); }, !board.IsSolved),
                    new Act("ChessPuzzle.Reset", "RESET", "restart", 0, () => Confirm("Restart puzzle?", "Reset the position?", fresh), !board.IsSolved));
                if (board.IsSolved && !reported) { reported = true; StartCoroutine(ResultAfter(session, .4f, () => ShowResult(true, "Checkmate!", "You found the winning move.", new[] { new Stat("Mistakes", board.Mistakes.ToString()) }, "NEXT PUZZLE", next))); }
            };
            render();
        }
    }
}
