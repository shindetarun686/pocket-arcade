using System;
using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace PocketArcade
{
    // Pointers, Maze Paint, Petdoku and Shikaku.
    public sealed partial class PocketArcadeApp
    {
        private PointerBoard _pointers;
        private MazePaintBoard _mazePaint;
        private PetdokuBoard _petdoku;
        private ShikakuBoard _shikaku;
        private static readonly Color[] RegionColors =
        {
            new Color32(186, 214, 255, 255), new Color32(255, 200, 206, 255), new Color32(196, 236, 186, 255), new Color32(230, 208, 255, 255),
            new Color32(255, 226, 170, 255), new Color32(176, 236, 226, 255), new Color32(214, 214, 250, 255), new Color32(246, 214, 190, 255)
        };

        private static int LevelSeed(string id, int level) { return level * 9973 + id.Length * 131 + 7; }

        // ---------------- Pointers ----------------
        private void ShowPointers()
        {
            // Recording-based bent-path Pointers (PocketArcadeApp.ReferencePointers.cs).
            if (Art.HasReferenceArtwork || VideoReviewEnabled) { ShowReferencePointers(); return; }
            int session = ++_screenSession;
            const string id = "141_ARROWS";
            int difficulty = ReferenceDifficultyFor(id);
            Func<int, int> sizeFor = level => Mathf.Min(8, 4 + difficulty + (level - 1) / 3);
            if (_pointers == null)
            {
                var saved = SaveStore.Load<PointerSave>("pointers.v1");
                try { _pointers = saved == null ? new PointerBoard(LevelSeed(id, Level(id)), sizeFor(Level(id))) : PointerBoard.FromSave(saved); }
                catch (ArgumentException) { _pointers = new PointerBoard(LevelSeed(id, Level(id)), sizeFor(Level(id))); }
            }
            var board = _pointers;
            int removedCell = -1, blockedCell = -1, blocker = -1, hintCell = -1;
            bool reported = board.IsSolved || SaveStore.GetInt("pointers.lives", 3) <= 0;
            Action<PointerBoard> replace = next => { _pointers = next; SaveStore.SetInt("pointers.lives", 3); ShowPointers(); };
            Action retry = () => replace(new PointerBoard(board.Seed, board.Size));
            Action next = () => { int level = Level(id) + 1; SetLevel(id, level); replace(new PointerBoard(LevelSeed(id, level), sizeFor(level))); };
            Action render = null;
            render = () =>
            {
                if (session != _screenSession) return;
                int lives = SaveStore.GetInt("pointers.lives", 3);
                GameplayScreen("Pointers", id, "LEVEL " + Level(id) + "  ·  " + board.Size + " x " + board.Size, () => Confirm("Restart level?", "Put every pointer back?", retry));
                SaveStore.Write("pointers.v1", board.Save());
                var hud = Hud("Lives", lives + " / 3", "Left", board.Remaining.ToString());
                if (blockedCell >= 0) { hud[0].Value.color = Ui.Danger; UiMotion.Shake(hud[0].Rect); }
                float side;
                var area = BoardArea(ContentTop + 10, 1, 1000, Ui.Paper, out side);
                float pad = side * .03f, cell = (side - pad * 2) / board.Size;
                for (var i = 0; i < board.Size * board.Size; i++)
                {
                    var captured = i; var removed = board.IsRemoved(i);
                    if (removed && i != removedCell) continue;
                    bool flagged = i == blockedCell || i == blocker || i == hintCell;
                    Color face = i == blockedCell ? (Color)new Color32(255, 214, 218, 255) : i == blocker ? (Color)new Color32(255, 236, 190, 255) : i == hintCell ? Color.Lerp(Ui.Paper, Ui.Accent, .4f) : (Color)new Color32(236, 240, 247, 255);
                    var tile = Button(area, "", face, () =>
                    {
                        if (board.IsSolved || SaveStore.GetInt("pointers.lives", 3) <= 0) return;
                        hintCell = -1;
                        if (board.Remove(captured)) { removedCell = captured; blockedCell = blocker = -1; Play(Sfx.Pop); render(); }
                        else
                        {
                            blockedCell = captured; blocker = board.Blocker(captured);
                            SaveStore.SetInt("pointers.lives", SaveStore.GetInt("pointers.lives", 3) - 1); Play(Sfx.Bad); render();
                        }
                    });
                    tile.name = "Pointers.Cell." + i; tile.interactable = !removed && lives > 0;
                    PlaceCentered(tile.GetComponent<RectTransform>(), pad + i % board.Size * cell + 4, pad + i / board.Size * cell + 4, cell - 8, cell - 8);
                    BoardTile(tile, face, Color.clear, true);
                    var arrow = Glyph(tile.transform, "arrow" + board.Direction(i), i == blockedCell ? Ui.Danger : Ui.PaperInk, cell * .18f, cell * .18f, cell * .56f, cell * .56f);
                    arrow.Weight = Mathf.Max(5, cell * .07f);
                    if (i == removedCell)
                    {
                        tile.interactable = false;
                        int d = board.Direction(i);
                        var dir = d == 0 ? Vector2.left : d == 1 ? Vector2.right : d == 2 ? Vector2.up : Vector2.down;
                        UiMotion.Exit(tile, dir * side, .32f);
                    }
                    else if (i == blockedCell) UiMotion.Shake(tile);
                    else if (i == hintCell) UiMotion.Wobble(tile);
                    else if (flagged) UiMotion.Pulse(tile);
                }
                removedCell = -1; blockedCell = -1; blocker = -1;
                ActionRow(BottomRow(0),
                    new Act("Pointers.Undo", "UNDO", "undo", 1, () => { board.Undo(); hintCell = -1; render(); }, board.CanUndo && !board.IsSolved),
                    new Act("Pointers.Hint", "HINT", "bulb", 1, () => { hintCell = board.Hint(); Play(Sfx.Pop); render(); }, !board.IsSolved && lives > 0),
                    new Act("Pointers.Skip", "SKIP", "plus", 0, () => Confirm("Skip level?", "Move on to the next level?", next)));
                if (board.IsSolved && !reported)
                {
                    reported = true;
                    StartCoroutine(ResultAfter(session, .4f, () => ShowResult(true, "Level " + Level(id) + " clear!", "Every pointer found its way out.",
                        new[] { new Stat("Lives left", lives + " / 3"), new Stat("Next grid", sizeFor(Level(id) + 1) + " x " + sizeFor(Level(id) + 1)) }, "NEXT LEVEL", next)));
                }
                else if (lives <= 0 && !reported)
                {
                    reported = true;
                    ShowResult(false, "Out of lives", "Three blocked pointers. Give this level another go.", null, "TRY AGAIN", retry, "SKIP LEVEL", next);
                }
            };
            render();
        }

        // ---------------- Maze Paint ----------------
        private void ShowMazePaint()
        {
            var session = ++_screenSession;
            const string id = "125_AMAZE";
            int difficulty = ReferenceDifficultyFor(id);
            if (_mazePaint == null)
            {
                var saved = SaveStore.Load<MazePaintSave>("mazepaint.v1");
                try { _mazePaint = saved == null ? new MazePaintBoard(LevelSeed(id, Level(id)), difficulty) : MazePaintBoard.FromSave(saved); }
                catch (ArgumentException) { _mazePaint = new MazePaintBoard(LevelSeed(id, Level(id)), difficulty); }
            }
            var board = _mazePaint;
            Action<MazePaintBoard> replace = next => { _mazePaint = next; ShowMazePaint(); };
            Action nextLevel = () => { int level = Level(id) + 1; SetLevel(id, level); replace(new MazePaintBoard(LevelSeed(id, level), difficulty)); };
            if (VideoReviewEnabled || Art.HasReferenceArtwork)
            {
                ShowReferenceMazePaint(board, session, difficulty, nextLevel);
                return;
            }
            int from = -1, moved = -1, hintDir = -1; bool reported = board.IsSolved;
            RectTransform boardRect = null;
            Action render = null;
            Action<int> move = direction =>
            {
                if (board.IsSolved || _root.Find("ResultOverlay") != null) return;
                int start = board.Position;
                if (board.Move(direction)) { from = start; moved = direction; hintDir = -1; Play(Sfx.Place); render(); }
            };
            render = () =>
            {
                if (session != _screenSession) return;
                GameplayScreen("Maze Paint", id, "LEVEL " + Level(id), () => Confirm("Restart level?", "Clear the paint and start this maze again?", () => replace(new MazePaintBoard(board.Seed, board.GenerationDifficulty))));
                SaveStore.Write("mazepaint.v1", board.Save());
                Hud("Painted", board.PaintedCount + " / " + board.FloorCount, "Moves", board.MoveCount.ToString());
                float side;
                var area = BoardArea(ContentTop + 10, 2, 1000, new Color32(26, 40, 66, 255), out side); boardRect = area;
                float pad = side * .02f, cell = (side - pad * 2) / MazePaintBoard.Size;
                Color paint = Color.Lerp(GameAccent, Color.white, .25f);
                int[] path = moved >= 0 ? board.PathOf(from, moved) : new int[0];
                for (var i = 0; i < MazePaintBoard.Size * MazePaintBoard.Size; i++)
                {
                    if (!board.IsFloor(i)) continue;
                    var tile = Panel(area, board.IsPainted(i) ? paint : new Color32(238, 242, 248, 255)); tile.name = "MazePaint.Cell." + i;
                    tile.GetComponent<Image>().raycastTarget = false;
                    PlaceCentered(tile, pad + i % MazePaintBoard.Size * cell + 2, pad + i / MazePaintBoard.Size * cell + 2, cell - 4, cell - 4);
                    RoundSurface(tile, tile.GetComponent<Image>().color);
                    int step = Array.IndexOf(path, i);
                    if (step >= 0) UiMotion.Pop(tile, step * .045f, .16f);
                }
                var ball = Panel(area, Ui.PaperInk); ball.name = "MazePaint.Ball";
                ball.GetComponent<Image>().sprite = DuelDisc(); ball.GetComponent<Image>().raycastTarget = false;
                Place(ball, pad + board.Position % MazePaintBoard.Size * cell + cell * .18f, pad + board.Position / MazePaintBoard.Size * cell + cell * .18f, cell * .64f, cell * .64f);
                Glyph(ball, "disc", new Color(1, 1, 1, .5f), cell * .1f, cell * .08f, cell * .22f, cell * .22f);
                if (path.Length > 0)
                    UiMotion.Slide(ball, new Vector2((from % MazePaintBoard.Size - board.Position % MazePaintBoard.Size) * cell, -(from / MazePaintBoard.Size - board.Position / MazePaintBoard.Size) * cell), path.Length * .045f + .04f);
                from = moved = -1;
                string[] names = { "LEFT", "RIGHT", "UP", "DOWN" };
                var pads = ActionRow(BottomRow(1),
                    new Act("MazePaint.Move.0", names[0], "arrow0", hintDir == 0 ? 2 : 1, () => move(0), !board.IsSolved),
                    new Act("MazePaint.Move.2", names[2], "arrow2", hintDir == 2 ? 2 : 1, () => move(2), !board.IsSolved),
                    new Act("MazePaint.Move.3", names[3], "arrow3", hintDir == 3 ? 2 : 1, () => move(3), !board.IsSolved),
                    new Act("MazePaint.Move.1", names[1], "arrow1", hintDir == 1 ? 2 : 1, () => move(1), !board.IsSolved));
                if (hintDir >= 0) foreach (var p in pads) if (p.name == "MazePaint.Move." + hintDir) UiMotion.Pulse(p);
                ActionRow(BottomRow(0),
                    new Act("MazePaint.Undo", "UNDO", "undo", 1, () => { board.Undo(); hintDir = -1; render(); }, board.CanUndo && !board.IsSolved),
                    new Act("MazePaint.Hint", "HINT", "bulb", 1, () =>
                    {
                        hintDir = board.Hint();
                        if (hintDir < 0) { Toast("This path is stuck. Undo a move"); Play(Sfx.Bad); return; }
                        Play(Sfx.Pop); render(); Toast("Try " + names[hintDir].ToLowerInvariant());
                    }, !board.IsSolved),
                    new Act("MazePaint.Skip", "SKIP", "plus", 0, () => Confirm("Skip level?", "Move on to the next maze?", nextLevel)));
                if (board.IsSolved && !reported)
                {
                    reported = true;
                    bool best = RecordBest(id + ".moves." + Level(id), board.MoveCount, true);
                    StartCoroutine(ResultAfter(session, .6f, () => ShowResult(true, "Maze painted!", "Level " + Level(id) + " complete.", new[] { new Stat("Moves", board.MoveCount.ToString(), best) }, "NEXT LEVEL", nextLevel)));
                }
            };
            render();
            StartCoroutine(SwipeInput(session, () => boardRect, move));
        }

        // ---------------- Petdoku ----------------
        private void ShowPetdoku()
        {
            // Recording-based Petdoku (PocketArcadeApp.ReferencePetdoku.cs).
            if (Art.HasReferenceArtwork || VideoReviewEnabled) { ShowReferencePetdoku(); return; }
            int session = ++_screenSession;
            const string id = "154_QUEENS";
            int givenCount = Mathf.Max(0, 3 - ReferenceDifficultyFor(id));
            if (_petdoku == null)
            {
                var saved = SaveStore.Load<PetdokuSave>("petdoku.v1");
                try { _petdoku = saved == null ? new PetdokuBoard(LevelSeed(id, Level(id)), givenCount) : PetdokuBoard.FromSave(saved); }
                catch (ArgumentException) { _petdoku = new PetdokuBoard(LevelSeed(id, Level(id)), givenCount); }
            }
            var board = _petdoku;
            var clock = ClockFor(id);
            int changed = -1; bool reported = board.IsSolved; var autoCrossed = new System.Collections.Generic.HashSet<int>();
            Action<PetdokuBoard> replace = next => { _petdoku = next; SaveStore.SetInt("petdoku.hints", 3); ResetClock(id); ShowPetdoku(); };
            Action nextLevel = () => { int level = Level(id) + 1; SetLevel(id, level); replace(new PetdokuBoard(LevelSeed(id, level), givenCount)); };
            Action render = null;
            render = () =>
            {
                if (session != _screenSession) return;
                bool auto = SaveStore.GetInt("petdoku.autox", 1) != 0; int hints = SaveStore.GetInt("petdoku.hints", 3);
                GameplayScreen("Petdoku", id, "PUZZLE " + Level(id), () => Confirm("Restart puzzle?", "Clear your pets and markers? Given pets stay.", () => replace(new PetdokuBoard(board.Seed, board.GivenCount))));
                SaveStore.Write("petdoku.v1", board.Save());
                int pets = 0; for (int i = 0; i < 25; i++) if (board.Mark(i) == 1) pets++;
                var hud = Hud("Pets", pets + " / 5", "Time", "0:00");
                BindClock(hud[1].Value, clock, !board.IsSolved);
                float side;
                var area = BoardArea(ContentTop + 10, 2, 1000, new Color32(70, 64, 92, 255), out side);
                float pad = side * .02f, cell = (side - pad * 2) / PetdokuBoard.Size;
                for (var i = 0; i < PetdokuBoard.Size * PetdokuBoard.Size; i++)
                {
                    var captured = i; var mark = board.Mark(i); bool conflict = board.IsConflict(i);
                    Color face = RegionColors[board.Region(i) % RegionColors.Length];
                    var tile = Button(area, mark == 1 ? "PET" : mark == 2 ? "X" : "", face, () =>
                    {
                        var marksBefore = new int[25]; for (int k = 0; k < 25; k++) marksBefore[k] = board.Mark(k);
                        if (!board.Cycle(captured)) return;
                        if (board.Mark(captured) == 1 && SaveStore.GetInt("petdoku.autox", 1) != 0) board.AutoCross(captured);
                        autoCrossed.Clear(); for (int k = 0; k < 25; k++) if (k != captured && marksBefore[k] == 0 && board.Mark(k) == 2) autoCrossed.Add(k);
                        changed = captured; Play(board.Mark(captured) == 1 ? Sfx.Place : Sfx.Tap); render();
                    });
                    tile.name = "Petdoku.Cell." + i; tile.interactable = !board.IsSolved && !board.IsGiven(i);
                    Place(tile.GetComponent<RectTransform>(), pad + i % PetdokuBoard.Size * cell, pad + i / PetdokuBoard.Size * cell, cell, cell);
                    BoardTile(tile, face, Color.clear);
                    int region = board.Region(i), size = PetdokuBoard.Size;
                    RegionEdges(tile.transform, cell, i < size || board.Region(i - size) != region,
                        i >= size * (size - 1) || board.Region(i + size) != region,
                        i % size == 0 || board.Region(i - 1) != region,
                        i % size == size - 1 || board.Region(i + 1) != region, new Color32(60, 52, 84, 255));
                    if (mark == 1)
                    {
                        var pet = Glyph(tile.transform, "pet", conflict ? Ui.Danger : new Color32(70, 56, 96, 255), cell * .18f, cell * .16f, cell * .64f, cell * .64f); pet.Weight = 5;
                        if (i == changed) UiMotion.Pop(pet, 0, .24f);
                        if (conflict) UiMotion.Shake(pet);
                        if (board.IsGiven(i)) Glyph(tile.transform, "lock", new Color32(70, 56, 96, 255), cell * .76f, cell * .04f, cell * .18f, cell * .18f).Weight = 2;
                    }
                    else if (mark == 2)
                    {
                        var x = Glyph(tile.transform, "cross", new Color(.25f, .22f, .35f, .45f), cell * .34f, cell * .34f, cell * .32f, cell * .32f); x.Weight = 4;
                        if (autoCrossed.Contains(i) && changed >= 0)
                            UiMotion.Pop(x, (Mathf.Abs(i / 5 - changed / 5) + Mathf.Abs(i % 5 - changed % 5)) * .05f, .18f);
                    }
                }
                changed = -1; autoCrossed.Clear();
                ActionRow(BottomRow(1),
                    new Act("Petdoku.AutoX", auto ? "AUTO X: ON" : "AUTO X: OFF", "cross", auto ? 2 : 1, () => { SaveStore.SetInt("petdoku.autox", auto ? 0 : 1); render(); }),
                    new Act("Petdoku.Hint", "HINT", "bulb", 1, () =>
                    {
                        if (hints <= 0) { Toast("No hints left for this puzzle"); return; }
                        int cell2 = board.ApplyHint(); if (cell2 < 0) return;
                        SaveStore.SetInt("petdoku.hints", hints - 1);
                        if (board.Mark(cell2) == 1 && auto) board.AutoCross(cell2);
                        changed = cell2; Play(Sfx.Pop); render();
                    }, !board.IsSolved, hints.ToString()));
                ActionRow(BottomRow(0),
                    new Act("Petdoku.Undo", "UNDO", "undo", 1, () => { board.Undo(); render(); }, board.CanUndo && !board.IsSolved),
                    new Act("Petdoku.New", "NEW PUZZLE", "plus", 0, () => { if (board.IsSolved) nextLevel(); else Confirm("New puzzle?", "Skip to a new puzzle?", nextLevel); }));
                if (board.IsSolved && !reported)
                {
                    reported = true;
                    int seconds = Mathf.FloorToInt(clock.Seconds); bool best = RecordBest(id + ".time", seconds, true);
                    StartCoroutine(ResultAfter(session, .35f, () => ShowResult(true, "All pets placed!", "Puzzle " + Level(id) + " solved.", new[] { new Stat("Time", FormatTime(seconds), best), new Stat("Best", FormatTime(Best(id + ".time"))) }, "NEXT PUZZLE", nextLevel)));
                }
            };
            render();
        }

        // ---------------- Shikaku ----------------
        private sealed class CellDrag : MonoBehaviour, IPointerDownHandler, IPointerEnterHandler, IPointerUpHandler
        {
            public int Index; public Action<int> Down, Enter; public Action<int> Up;
            public void OnPointerDown(PointerEventData data) { if (Down != null) Down(Index); }
            public void OnPointerEnter(PointerEventData data) { if (Enter != null && data.eligibleForClick) Enter(Index); }
            public void OnPointerUp(PointerEventData data) { if (Up != null) Up(Index); }
        }

        private void ShowShikaku()
        {
            // Recording-based Shikaku (PocketArcadeApp.ReferenceShikaku.cs).
            if (Art.HasReferenceArtwork || VideoReviewEnabled) { ShowReferenceShikaku(); return; }
            int session = ++_screenSession;
            const string id = "158_SHIKAKU";
            int partitionMaxArea = new[] { 3, 6, 9, 12, 15 }[ReferenceDifficultyFor(id)];
            if (_shikaku == null)
            {
                var saved = SaveStore.Load<ShikakuSave>("shikaku.v1");
                try { _shikaku = saved == null ? new ShikakuBoard(LevelSeed(id, Level(id)), partitionMaxArea) : ShikakuBoard.FromSave(saved); }
                catch (ArgumentException) { _shikaku = new ShikakuBoard(LevelSeed(id, Level(id)), partitionMaxArea); }
            }
            var board = _shikaku; var clock = ClockFor(id);
            int selected = -1, dragStart = -1, dragEnd = -1, placed = -1, hintA = -1, hintB = -1; bool reported = board.IsSolved, dragging = false;
            Button[] tiles = new Button[ShikakuBoard.Size * ShikakuBoard.Size];
            HudChip[] hud = null;
            Action<ShikakuBoard> replace = next => { _shikaku = next; ResetClock(id); ShowShikaku(); };
            Action nextLevel = () => { int level = Level(id) + 1; SetLevel(id, level); replace(new ShikakuBoard(LevelSeed(id, level), partitionMaxArea)); };
            Action<string> render = null;

            Func<int, int, bool> inside = (i, corner) =>
            {
                if (dragStart < 0) return false;
                int r = i / ShikakuBoard.Size, c = i % ShikakuBoard.Size;
                return r >= Math.Min(dragStart / ShikakuBoard.Size, corner / ShikakuBoard.Size) && r <= Math.Max(dragStart / ShikakuBoard.Size, corner / ShikakuBoard.Size)
                    && c >= Math.Min(dragStart % ShikakuBoard.Size, corner % ShikakuBoard.Size) && c <= Math.Max(dragStart % ShikakuBoard.Size, corner % ShikakuBoard.Size);
            };
            Action preview = () =>
            {
                int area, clue; board.Measure(dragStart, dragEnd, out area, out clue);
                bool valid = clue == area;
                for (int i = 0; i < tiles.Length; i++)
                {
                    if (tiles[i] == null || board.Owner(i) != 0) continue;
                    tiles[i].image.color = inside(i, dragEnd) ? (valid ? Color.Lerp(Ui.Paper, Ui.Success, .45f) : Color.Lerp(Ui.Paper, Ui.Primary, .45f)) : Ui.Paper;
                }
                if (hud != null) hud[1].Value.text = area + (clue > 0 ? " / " + clue : "");
            };
            Action<int, int> place = (a, b) =>
            {
                if (board.PlaceRectangle(a, b)) { placed = board.Owner(a); Play(board.IsSolved ? Sfx.Good : Sfx.Place); render(null); }
                else { Play(Sfx.Bad); render("Each rectangle needs one number equal to its area"); var boardShake = _root.Find("Board"); if (boardShake != null) UiMotion.Shake(boardShake); }
            };
            render = message =>
            {
                if (session != _screenSession) return;
                GameplayScreen("Shikaku", id, "PUZZLE " + Level(id), () => Confirm("Restart puzzle?", "Remove every rectangle?", () => replace(new ShikakuBoard(board.Seed, board.PartitionMaxArea))));
                SaveStore.Write("shikaku.v1", board.Save());
                hud = Hud("Time", "0:00", "Selection", "-");
                BindClock(hud[0].Value, clock, !board.IsSolved);
                float side;
                var area = BoardArea(ContentTop + 10, 2, 1000, new Color32(60, 70, 90, 255), out side);
                float pad = side * .02f, cell = (side - pad * 2) / ShikakuBoard.Size;
                for (var i = 0; i < ShikakuBoard.Size * ShikakuBoard.Size; i++)
                {
                    var captured = i; var owner = board.Owner(i);
                    Color face = i == selected ? Color.Lerp(Ui.Paper, Ui.Primary, .5f) : owner == 0 ? Ui.Paper : RegionColors[(owner - 1) % RegionColors.Length];
                    if (owner == 0 && (i == hintA || i == hintB)) face = Color.Lerp(Ui.Paper, Ui.Accent, .5f);
                    var tile = Button(area, board.Clue(i) == 0 ? "" : board.Clue(i).ToString(), face, () =>
                    {
                        if (board.IsSolved || dragging) return;
                        if (board.Owner(captured) != 0) { board.RemoveAt(captured); selected = -1; Play(Sfx.Flip); render(null); return; }
                        if (selected < 0) { selected = captured; render("Now tap the opposite corner"); }
                        else { var first = selected; selected = -1; place(first, captured); }
                    });
                    tiles[i] = tile;
                    tile.name = "Shikaku.Cell." + i; tile.interactable = !board.IsSolved;
                    tile.GetComponentInChildren<Text>().fontSize = Mathf.RoundToInt(cell * .42f);
                    Place(tile.GetComponent<RectTransform>(), pad + i % ShikakuBoard.Size * cell, pad + i / ShikakuBoard.Size * cell, cell, cell);
                    BoardTile(tile, face, Ui.PaperInk);
                    if (owner != 0)
                    {
                        int size = ShikakuBoard.Size;
                        RegionEdges(tile.transform, cell, i < size || board.Owner(i - size) != owner,
                            i >= size * (size - 1) || board.Owner(i + size) != owner,
                            i % size == 0 || board.Owner(i - 1) != owner,
                            i % size == size - 1 || board.Owner(i + 1) != owner, new Color32(40, 48, 66, 255));
                        if (owner == placed) UiMotion.Pop(tile, (i % size + i / size) * .02f, .18f);
                    }
                    else
                    {
                        var grid = Glyph(tile.transform, "border", new Color(0, 0, 0, .08f), 0, 0, cell, cell); grid.Weight = 2;
                        var drag = tile.gameObject.AddComponent<CellDrag>(); drag.Index = i;
                        drag.Down = index => { dragStart = dragEnd = index; dragging = false; };
                        drag.Enter = index => { if (dragStart < 0 || index == dragEnd) return; dragEnd = index; dragging = true; preview(); };
                        drag.Up = index =>
                        {
                            if (dragging && dragStart >= 0 && dragEnd >= 0) { int a = dragStart, b = dragEnd; dragStart = dragEnd = -1; selected = -1; StartCoroutine(PlaceNextFrame(session, () => { dragging = false; place(a, b); })); }
                            else { dragStart = dragEnd = -1; }
                        };
                    }
                    if (i == selected) TileBorder(tile.transform, Ui.Primary, 5);
                }
                placed = -1;
                var cancel = ActionRow(BottomRow(1),
                    new Act("Shikaku.CancelSelection", "CLEAR SELECTION", "cross", 1, () => { selected = -1; render(null); }, selected >= 0),
                    new Act("Shikaku.Hint", "HINT", "bulb", 1, () =>
                    {
                        int a, b, wrong;
                        if (board.Hint(out a, out b, out wrong)) { hintA = a; hintB = b; Play(Sfx.Pop); render("Draw from the glowing corner to the other"); }
                        else if (wrong >= 0) { board.RemoveAt(wrong); hintA = hintB = -1; Play(Sfx.Flip); render("A wrong rectangle was removed"); }
                    }, !board.IsSolved));
                cancel[0].interactable = selected >= 0;
                ActionRow(BottomRow(0),
                    new Act("Shikaku.Undo", "UNDO", "undo", 1, () => { selected = -1; board.Undo(); render(null); }, board.CanUndo && !board.IsSolved),
                    new Act("Shikaku.New", "NEW PUZZLE", "plus", 0, () => { if (board.IsSolved) nextLevel(); else Confirm("New puzzle?", "Skip to a new puzzle?", nextLevel); }));
                if (message != null) Toast(message);
                if (board.IsSolved && !reported)
                {
                    reported = true;
                    int seconds = Mathf.FloorToInt(clock.Seconds); bool best = RecordBest(id + ".time", seconds, true);
                    StartCoroutine(ResultAfter(session, .35f, () => ShowResult(true, "Grid divided!", "Puzzle " + Level(id) + " solved.", new[] { new Stat("Time", FormatTime(seconds), best), new Stat("Best", FormatTime(Best(id + ".time"))) }, "NEXT PUZZLE", nextLevel)));
                }
            };
            render(null);
        }

        private IEnumerator PlaceNextFrame(int session, Action act)
        {
            yield return null;
            if (session == _screenSession) act();
        }
    }
}
