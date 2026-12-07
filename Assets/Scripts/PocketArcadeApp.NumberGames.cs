using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketArcade
{
    // Sudoku, Minesweeper and Number Slide screens.
    public sealed partial class PocketArcadeApp
    {
        private SudokuBoard _sudoku;
        private MinesweeperBoard _minesweeper;
        private NumberSlideBoard _numberSlide;
        private static readonly string[] DifficultyNames = { "Easy", "Medium", "Hard", "Extra Hard", "Ultra Hard" };

        private void ChooseDifficulty(string title, string prefix, Action<int> start)
        {
            RectTransform overlay;
            var card = OverlayCard(prefix + ".DifficultyOverlay", 760, out overlay);
            float width = ScreenW - 140;
            var heading = Text(card, title, 46, FontStyle.Bold, Ui.Text); heading.color = Ui.Text;
            heading.alignment = TextAnchor.MiddleCenter; Place(heading.rectTransform, 40, 40, width - 80, 70);
            var previousBack = _back;
            Action close = () => { CloseOverlay(overlay); _back = previousBack; };
            _back = close;
            for (int d = 0; d < DifficultyNames.Length; d++)
            {
                int choice = d;
                var option = Button(card, DifficultyNames[d].ToUpperInvariant(), d == 0 ? Mint : d == 1 ? Purple : Coral, () => { close(); start(choice); });
                option.name = prefix + ".New." + d;
                Place(option.GetComponent<RectTransform>(), 60, 140 + d * 124, width - 120, 104);
            }
            var cancel = Button(card, "CANCEL", Ink, close); cancel.name = prefix + ".New.Cancel";
            Place(cancel.GetComponent<RectTransform>(), 60, 644, width - 120, 90);
        }

        // ---------------- Sudoku ----------------
        private void ShowSudoku()
        {
            if (Art.HasReferenceArtwork || VideoReviewEnabled) { ShowReferenceSudoku(); return; }
            int session = ++_screenSession;
            const string id = "59_SUDOKU";
            if (_sudoku == null)
            {
                _sudoku = new SudokuBoard(Environment.TickCount, ReferenceDifficultyFor(id));
                var save = SaveStore.Load<SudokuSave>("sudoku.v1");
                if (save != null)
                    try { if (save.difficulty != ReferenceDifficultyFor(id)) throw new ArgumentException("Difficulty does not match this profile."); _sudoku.Restore(save); }
                    catch (ArgumentException error) { Debug.LogWarning("Ignoring invalid Sudoku save: " + error.Message); }
            }
            var clock = ClockFor(id);
            int selected = -1; bool notes = false; int lastPlaced = -1; bool lastWrong = false;
            bool reported = _sudoku.IsSolved;
            Action render = null;
            Action<int> start = difficulty =>
            {
                SetReferenceDifficulty(id, difficulty);
                _sudoku = new SudokuBoard(Environment.TickCount, difficulty); selected = -1;
                SaveStore.SetInt("sudoku.mistakes", 0); SaveStore.SetInt("sudoku.hints", 3); ResetClock(id); ShowSudoku();
            };
            render = () =>
            {
                if (session != _screenSession) return;
                var board = _sudoku;
                int mistakes = SaveStore.GetInt("sudoku.mistakes", 0), hints = SaveStore.GetInt("sudoku.hints", 3);
                GameplayScreen("Sudoku", id, DifficultyNames[board.Difficulty].ToUpperInvariant(),
                    () => Confirm("Restart puzzle?", "Clear every number you have entered?", () =>
                    { board.Restart(); SaveStore.SetInt("sudoku.mistakes", 0); ResetClock(id); selected = -1; reported = false; render(); }));
                SaveStore.Write("sudoku.v1", board.Save());
                bool over = mistakes >= 3 && !board.IsSolved;
                var hud = Hud("Mistakes", mistakes + " / 3", "Time", "0:00", "Best", Best(id + ".time." + board.Difficulty) < 0 ? "-" : FormatTime(Best(id + ".time." + board.Difficulty)));
                BindClock(hud[1].Value, clock, !board.IsSolved && !over);
                if (lastWrong) { hud[0].Value.color = Ui.Danger; UiMotion.Shake(hud[0].Rect); }

                float side;
                var area = BoardArea(ContentTop + 6, 3, 1000, Ui.PaperInk, out side);
                float pad = side * .012f, cell = (side - pad * 2 - 4 * 2) / 9f;
                int focusDigit = selected >= 0 ? board.Cells[selected] : 0;
                // Row, column or box just completed correctly: sweep it outward from the placed digit.
                var sweep = new System.Collections.Generic.HashSet<int>();
                if (lastPlaced >= 0 && !lastWrong)
                {
                    var solution = board.Solution;
                    for (int unit = 0; unit < 3; unit++)
                    {
                        var cells = new System.Collections.Generic.List<int>();
                        for (int k = 0; k < 9; k++)
                            cells.Add(unit == 0 ? lastPlaced / 9 * 9 + k : unit == 1 ? k * 9 + lastPlaced % 9 : (lastPlaced / 27 * 3 + k / 3) * 9 + lastPlaced % 9 / 3 * 3 + k % 3);
                        if (cells.TrueForAll(c => board.Cells[c] == solution[c])) foreach (var c in cells) sweep.Add(c);
                    }
                    if (sweep.Count > 0) Play(Sfx.Good);
                }
                for (var i = 0; i < 81; i++)
                {
                    int index = i, value = board.Cells[i];
                    bool given = board.Givens[i] != 0, wrong = !given && board.IsWrong(i);
                    Color color = given ? new Color32(234, 238, 245, 255) : Ui.Paper;
                    if (selected >= 0 && (SudokuBoard.IsPeer(i, selected))) color = new Color32(219, 230, 252, 255);
                    if (focusDigit != 0 && value == focusDigit) color = new Color32(196, 214, 255, 255);
                    if (wrong) color = new Color32(255, 220, 224, 255);
                    if (selected == i) color = Color.Lerp(Ui.Paper, Ui.Primary, .55f);
                    var tile = Button(area, value == 0 ? NumberNotes(board.Notes[i]) : value.ToString(), color, () => { selected = index; lastPlaced = -1; render(); });
                    tile.name = "Sudoku.Cell." + i;
                    var text = tile.GetComponentInChildren<Text>();
                    BoardTile(tile, color, given ? Ui.PaperInk : wrong ? (Color)new Color32(214, 40, 64, 255) : (Color)new Color32(52, 92, 214, 255));
                    text.fontSize = value == 0 ? Mathf.RoundToInt(cell * .2f) : Mathf.RoundToInt(cell * .52f);
                    if (value == 0) { text.color = new Color(.3f, .35f, .45f, 1); text.lineSpacing = .9f; }
                    Place(tile.GetComponent<RectTransform>(), pad + i % 9 * cell + i % 9 / 3 * 4 + 1, pad + i / 9 * cell + i / 27 * 4 + 1, cell - 2, cell - 2);
                    if (i == lastPlaced) { if (lastWrong) UiMotion.Shake(tile); else UiMotion.Pop(tile); }
                    else if (sweep.Contains(i)) UiMotion.Pulse(tile, (Mathf.Abs(i / 9 - lastPlaced / 9) + Mathf.Abs(i % 9 - lastPlaced % 9)) * .045f);
                }
                lastWrong = false;
                // Digit pad with remaining counts.
                float digitY = BottomRow(2), gap = 10, w = (ScreenW - 96 - gap * 8) / 9;
                for (var digit = 1; digit <= 9; digit++)
                {
                    int value = digit, left = board.CountRemaining(digit);
                    var key = Button(_root, digit.ToString(), Purple, () =>
                    {
                        if (selected < 0 || board.Givens[selected] != 0 || over) { Toast(selected < 0 ? "Select a square first" : "That square is fixed"); return; }
                        if (notes) { board.SetCell(selected, value, true); Play(Sfx.Tap); render(); return; }
                        if (!board.PlaceDigit(selected, value)) return;
                        lastPlaced = selected;
                        if (board.IsWrong(selected)) { lastWrong = true; SaveStore.SetInt("sudoku.mistakes", SaveStore.GetInt("sudoku.mistakes", 0) + 1); Play(Sfx.Bad); }
                        else Play(board.IsSolved ? Sfx.Good : Sfx.Place);
                        render();
                    });
                    key.name = "Sudoku.Digit." + digit;
                    RoundSurface(key.GetComponent<RectTransform>(), left == 0 ? new Color(1, 1, 1, .08f) : Ui.Paper);
                    var label = key.GetComponentInChildren<Text>(); label.fontSize = 46; label.color = left == 0 ? new Color(1, 1, 1, .3f) : (Color)new Color32(52, 92, 214, 255);
                    label.rectTransform.offsetMax = new Vector2(0, -6);
                    var count = Text(key.transform, left.ToString(), 20, FontStyle.Bold, Ui.Muted); count.color = left == 0 ? Color.clear : new Color(.35f, .4f, .5f, 1);
                    count.alignment = TextAnchor.LowerCenter; Stretch(count.rectTransform); count.rectTransform.offsetMin = new Vector2(0, 6);
                    Place(key.GetComponent<RectTransform>(), 48 + (digit - 1) * (w + gap), digitY, w, 104);
                    key.interactable = !board.IsSolved && !over;
                }
                ActionRow(BottomRow(1),
                    new Act("Sudoku.Undo", "UNDO", "undo", 1, () => { board.Undo(); lastPlaced = -1; render(); }, board.CanUndo && !board.IsSolved),
                    new Act("Sudoku.Erase", "ERASE", "cross", 1, () => { if (selected >= 0) { board.SetCell(selected, 0, false); render(); } }, !board.IsSolved),
                    new Act("Sudoku.Notes", notes ? "NOTES ON" : "NOTES", "plus", notes ? 2 : 1, () => { notes = !notes; render(); }, !board.IsSolved),
                    new Act("Sudoku.Hint", "HINT", "bulb", 1, () =>
                    {
                        if (hints <= 0) { Toast("No hints left for this puzzle"); return; }
                        int filled = board.RevealHint(selected);
                        if (filled >= 0) { SaveStore.SetInt("sudoku.hints", hints - 1); selected = filled; lastPlaced = filled; Play(Sfx.Pop); render(); }
                    }, !board.IsSolved && !over, hints.ToString()));
                ActionRow(BottomRow(0), new Act("Sudoku.NewGame", "NEW GAME", "plus", 0, () => ChooseDifficulty("New Sudoku", "Sudoku", start)));

                if (board.IsSolved && !reported)
                {
                    reported = true;
                    int seconds = Mathf.FloorToInt(clock.Seconds); bool best = RecordBest(id + ".time." + board.Difficulty, seconds, true);
                    ShowResult(true, "Solved!", DifficultyNames[board.Difficulty] + " puzzle complete.", new[] { new Stat("Time", FormatTime(seconds), best), new Stat("Mistakes", mistakes.ToString()), new Stat("Best", FormatTime(Best(id + ".time." + board.Difficulty))) },
                        "NEW GAME", () => ChooseDifficulty("New Sudoku", "Sudoku", start));
                }
                else if (over && !reported)
                {
                    reported = true;
                    ShowResult(false, "Three mistakes", "Take another chance on this puzzle, or start fresh.", null,
                        "KEEP PLAYING", () => { SaveStore.SetInt("sudoku.mistakes", 0); reported = false; render(); },
                        "NEW GAME", () => ChooseDifficulty("New Sudoku", "Sudoku", start));
                }
            };
            render();
        }

        private static string NumberNotes(int mask)
        {
            if (mask == 0) return "";
            var result = "";
            for (var digit = 1; digit <= 9; digit++)
            {
                result += (mask & (1 << digit)) != 0 ? digit.ToString() : " ";
                result += digit % 3 == 0 && digit != 9 ? "\n" : " ";
            }
            return result;
        }

        // ---------------- Minesweeper ----------------
        private void ShowMinesweeper()
        {
            if (Art.HasReferenceArtwork || VideoReviewEnabled) { ShowReferenceMinesweeper(); return; }
            int session = ++_screenSession;
            const string id = "80_MINESWEEPER";
            if (_minesweeper == null)
            {
                int tier = ReferenceDifficultyFor(id), size = new[] { 9, 12, 16, 20, 24 }[tier];
                int mines = new[] { 10, 22, 40, 70, 110 }[tier];
                var save = SaveStore.Load<MinesweeperSave>("minesweeper.v1");
                try
                {
                    _minesweeper = save == null ? new MinesweeperBoard(Environment.TickCount, size, size, mines) :
                        new MinesweeperBoard(save.seed, save.width, save.height, save.mineCount);
                    if (save != null) _minesweeper.Restore(save);
                }
                catch (ArgumentException error)
                {
                    Debug.LogWarning("Ignoring invalid Minesweeper save: " + error.Message);
                    _minesweeper = new MinesweeperBoard(Environment.TickCount, size, size, mines);
                }
            }
            var clock = ClockFor(id);
            bool flagMode = false; int origin = -1; bool[] wasRevealed = null; bool reported = _minesweeper.Lost || _minesweeper.Won;
            Action render = null;
            Action<int> start = difficulty =>
            {
                SetReferenceDifficulty(id, difficulty);
                int size = new[] { 9, 12, 16, 20, 24 }[difficulty];
                _minesweeper = new MinesweeperBoard(Environment.TickCount, size, size, new[] { 10, 22, 40, 70, 110 }[difficulty]);
                ResetClock(id); ShowMinesweeper();
            };
            Func<int> difficultyOf = () => ReferenceDifficultyFor(id);
            int lastFlag = -1;
            render = () =>
            {
                if (session != _screenSession) return;
                var board = _minesweeper; int difficulty = difficultyOf();
                GameplayScreen("Minesweeper", id, DifficultyNames[difficulty].ToUpperInvariant(), () => Confirm("New board?", "Start a fresh " + DifficultyNames[difficulty].ToLowerInvariant() + " board?", () => start(difficulty)));
                SaveStore.Write("minesweeper.v1", board.Save());
                int best = Best(id + ".time." + difficulty);
                var hud = Hud("Mines", (board.MineCount - board.FlagCount).ToString(), "Time", "0:00", "Best", best < 0 ? "-" : FormatTime(best));
                BindClock(hud[1].Value, clock, board.Started && !board.Lost && !board.Won);
                float side;
                var area = BoardArea(ContentTop + 6, 2, 1000, Color.Lerp(Ui.Bg, GameAccent, .5f), out side);
                float pad = side * .015f, cell = (side - pad * 2) / board.Width;
                Action<int> act = index =>
                {
                    if (board.Lost || board.Won) return;
                    wasRevealed = (bool[])board.Revealed.Clone(); origin = index;
                    try
                    {
                        if (flagMode && !board.Revealed[index]) { if (board.ToggleFlag(index)) { Play(Sfx.Flip); lastFlag = board.Flags[index] ? index : -1; } }
                        else if (board.Revealed[index]) { if (board.Chord(index)) Play(Sfx.Pop); }
                        else if (board.Reveal(index)) Play(board.Lost ? Sfx.Bad : Sfx.Pop);
                    }
                    catch (InvalidOperationException error) { Toast(error.Message); }
                    if (board.Started && !board.Lost && !board.Won) clock.Running = true;
                    render();
                };
                for (var i = 0; i < board.Mines.Length; i++)
                {
                    int index = i;
                    bool revealed = board.Revealed[i], end = board.Lost || board.Won;
                    bool mine = board.Mines[i] && end;
                    int adjacent = revealed && !board.Mines[i] ? board.AdjacentMines(i) : 0;
                    Color color = mine ? (revealed ? Ui.Danger : (Color)new Color32(255, 196, 160, 255)) : revealed ? (Color)new Color32(236, 240, 246, 255) : Color.Lerp(Ui.Paper, GameAccent, .45f);
                    var tile = Button(area, revealed && adjacent > 0 ? adjacent.ToString() : "", color, () => act(index));
                    tile.name = "Minesweeper.Cell." + i;
                    var label = tile.GetComponentInChildren<Text>(); label.fontSize = Mathf.RoundToInt(cell * .5f);
                    BoardTile(tile, color, Ui.PaperInk, !revealed);
                    if (revealed && adjacent > 0) label.color = adjacent == 1 ? new Color32(52, 104, 230, 255) : adjacent == 2 ? new Color32(38, 150, 82, 255) : adjacent == 3 ? new Color32(220, 52, 64, 255) : new Color32(120, 60, 180, 255);
                    Place(tile.GetComponent<RectTransform>(), pad + i % board.Width * cell + 1.5f, pad + i / board.Width * cell + 1.5f, cell - 3, cell - 3);
                    if (mine)
                    {
                        var bomb = Glyph(tile.transform, "mine", Ui.PaperInk, cell * .14f, cell * .14f, cell * .72f, cell * .72f); bomb.Weight = Mathf.Max(3, cell * .05f);
                        // On a loss, mines appear one after another outward from the fatal square.
                        if (board.Lost && wasRevealed != null && origin >= 0)
                        {
                            float distance = Mathf.Abs(i % board.Width - origin % board.Width) + Mathf.Abs(i / board.Width - origin / board.Width);
                            UiMotion.Pop(bomb, distance * .05f, .22f);
                        }
                    }
                    else if (board.Flags[i])
                    {
                        var flag = Glyph(tile.transform, "flag", Ui.Danger, cell * .14f, cell * .14f, cell * .72f, cell * .72f); flag.Weight = Mathf.Max(3, cell * .05f);
                        if (i == lastFlag) UiMotion.Bounce(flag, new Vector2(0, cell * .6f), .3f);
                        if (end && board.IsWrongFlag(i)) Glyph(tile.transform, "cross", Ui.PaperInk, cell * .1f, cell * .1f, cell * .8f, cell * .8f).Weight = 4;
                    }
                    tile.interactable = !end;
                    if (!revealed && !end)
                    {
                        var hold = tile.gameObject.AddComponent<LongPress>();
                        hold.OnHold = () => { if (board.ToggleFlag(index)) { Play(Sfx.Flip); Haptic(25); lastFlag = board.Flags[index] ? index : -1; render(); } };
                    }
                    if (wasRevealed != null && revealed && !wasRevealed[i] && origin >= 0)
                    {
                        float distance = Mathf.Abs(i % board.Width - origin % board.Width) + Mathf.Abs(i / board.Width - origin / board.Width);
                        UiMotion.Pop(tile, Mathf.Min(.5f, distance * .025f), .18f);
                    }
                }
                if (board.Lost && wasRevealed != null) UiMotion.Shake(area);
                wasRevealed = null; origin = -1; lastFlag = -1;
                ActionRow(BottomRow(1),
                    new Act("Minesweeper.Reveal", "DIG", "plus", flagMode ? 1 : 2, () => { flagMode = false; render(); }, !board.Lost && !board.Won),
                    new Act("Minesweeper.Mode", "FLAG", "flag", flagMode ? 2 : 1, () => { flagMode = true; render(); }, !board.Lost && !board.Won),
                    new Act("Minesweeper.Hint", "HINT", "bulb", 1, () =>
                    {
                        int hint = board.FindSafeHint(); if (hint < 0) return;
                        bool first = !board.Started; wasRevealed = (bool[])board.Revealed.Clone(); origin = hint;
                        board.Reveal(hint); if (first) clock.Running = true; Play(Sfx.Pop); render(); Toast("Safe square opened");
                    }, !board.Lost && !board.Won));
                ActionRow(BottomRow(0), new Act("Minesweeper.NewGame", "NEW GAME", "plus", 0, () => ChooseDifficulty("New Minesweeper", "Minesweeper", start)));
                if (board.Won && !reported)
                {
                    reported = true; clock.Running = false;
                    int seconds = Mathf.FloorToInt(clock.Seconds); bool newBest = RecordBest(id + ".time." + difficulty, seconds, true);
                    ShowResult(true, "Board cleared!", "Every safe square found.", new[] { new Stat("Time", FormatTime(seconds), newBest), new Stat("Best", FormatTime(Best(id + ".time." + difficulty))) },
                        "PLAY AGAIN", () => start(difficulty), "CHANGE DIFFICULTY", () => ChooseDifficulty("New Minesweeper", "Minesweeper", start));
                }
                else if (board.Lost && !reported)
                {
                    reported = true; clock.Running = false;
                    StartCoroutine(ResultAfter(session, .9f, () => ShowResult(false, "Boom!", "That square hid a mine.", null, "TRY AGAIN", () => start(difficulty), "CHANGE DIFFICULTY", () => ChooseDifficulty("New Minesweeper", "Minesweeper", start))));
                }
            };
            render();
        }

        private IEnumerator ResultAfter(int session, float delay, Action show)
        {
            yield return new WaitForSeconds(delay);
            if (session == _screenSession) show();
        }

        // ---------------- Number Slide ----------------
        private void ShowNumberSlide()
        {
            if (Art.HasReferenceArtwork || VideoReviewEnabled) { ShowReferenceNumberSlide(); return; }
            int session = ++_screenSession;
            const string id = "73_2048";
            if (_numberSlide == null)
            {
                _numberSlide = new NumberSlideBoard(Environment.TickCount, new[] { 128, 512, 2048, 4096, 8192 }[ReferenceDifficultyFor(id)]);
                var save = SaveStore.Load<NumberSlideSave>("numberslide.v1");
                if (save != null)
                    try { _numberSlide.Restore(save); }
                    catch (ArgumentException error) { Debug.LogWarning("Ignoring invalid Number Slide save: " + error.Message); }
            }
            RectTransform boardRect = null; bool animate = false; int gained = 0; float tileStep = 0;
            bool reportedOver = !_numberSlide.HasMoves;
            Action render = null;
            Action fresh = () => { _numberSlide = new NumberSlideBoard(Environment.TickCount, new[] { 128, 512, 2048, 4096, 8192 }[ReferenceDifficultyFor(id)]); SaveStore.SetInt("numberslide.wonshown", 0); reportedOver = false; render(); };
            Action<SlideDirection> move = direction =>
            {
                if (_root.Find("ResultOverlay") != null || _animating) return;
                int before = _numberSlide.Score; var cellsBefore = (int[])_numberSlide.Cells.Clone();
                if (!_numberSlide.Move(direction)) { if (boardRect != null) UiMotion.Shake(boardRect); return; }
                gained = _numberSlide.Score - before; animate = true;
                // Tiles glide to their destinations first; merges and the new tile pop after.
                var destination = SlideDestinations(cellsBefore, direction);
                Sequence(SlideTiles(boardRect, destination, tileStep), () => { Play(gained > 0 ? Sfx.Merge : Sfx.Place); render(); });
            };
            render = () =>
            {
                if (session != _screenSession) return;
                var board = _numberSlide;
                GameplayScreen("Number Slide", id, DifficultyNames[ReferenceDifficultyFor(id)].ToUpperInvariant() + " / GOAL " + board.Goal, () => Confirm("New game?", "Replace this board? Your best score is kept.", fresh));
                SaveStore.Write("numberslide.v1", board.Save());
                if (board.Score > Best(id + ".score")) RecordBest(id + ".score", board.Score, false);
                var hud = Hud("Score", board.Score.ToString(), "Best", Mathf.Max(0, Best(id + ".score")).ToString());
                if (animate && gained > 0) { UiMotion.Pulse(hud[0].Rect); FloatText(hud[0].Rect, "+" + gained, hud[0].Rect.sizeDelta.x / 2, 20, Ui.Primary, 38); }
                float side;
                var surface = BoardArea(ContentTop + 20, 1, 1000, Color.Lerp(Ui.Bg, GameAccent, .45f), out side);
                surface.name = "NumberSlide.Board"; boardRect = surface;
                float pad = side * .025f, cell = (side - pad * 2) / 4; tileStep = cell;
                for (var i = 0; i < 16; i++)
                {
                    var slot = Panel(surface, new Color(1, 1, 1, .08f)); slot.GetComponent<Image>().raycastTarget = false;
                    Place(slot, pad + i % 4 * cell + 8, pad + i / 4 * cell + 8, cell - 16, cell - 16); RoundSurface(slot, new Color(1, 1, 1, .08f));
                }
                for (var i = 0; i < 16; i++)
                {
                    int value = board.Cells[i]; if (value == 0) continue;
                    var color = SlideTileColor(value);
                    var tile = Panel(surface, color); tile.name = "NumberSlide.Tile." + i;
                    tile.GetComponent<Image>().raycastTarget = false;
                    PlaceCentered(tile, pad + i % 4 * cell + 8, pad + i / 4 * cell + 8, cell - 16, cell - 16);
                    RoundSurface(tile, color, true);
                    var label = Text(tile, value.ToString(), value < 128 ? Mathf.RoundToInt(cell * .42f) : value < 1024 ? Mathf.RoundToInt(cell * .36f) : value < 100000 ? Mathf.RoundToInt(cell * .28f) : Mathf.RoundToInt(cell * .18f), FontStyle.Bold, ReadableOn(color));
                    label.color = ReadableOn(color); label.alignment = TextAnchor.MiddleCenter; Stretch(label.rectTransform);
                    if (animate && i == board.LastSpawn) UiMotion.Pop(tile, .08f, .2f);
                    else if (animate && board.LastMerged[i]) { UiMotion.Pulse(tile); if (value >= 128) SparkleAt(tile, color, value >= 1024 ? 28 : 14, value >= 1024 ? 260 : 160); }
                }
                animate = false; gained = 0;
                ActionRow(BottomRow(0),
                    new Act("NumberSlide.Undo", "UNDO", "undo", 1, () => { if (_numberSlide.Undo()) { reportedOver = false; render(); } }, board.CanUndo),
                    new Act("NumberSlide.New", "NEW GAME", "plus", 0, () => Confirm("New game?", "Replace this board? Your best score is kept.", fresh)));
                if (board.Won && SaveStore.GetInt("numberslide.wonshown", 0) == 0)
                {
                    SaveStore.SetInt("numberslide.wonshown", 1);
                    ShowResult(true, board.Goal + "!", "You reached this difficulty's target. Keep going for a higher score?", new[] { new Stat("Score", board.Score.ToString()) }, "KEEP GOING", () => render(), "NEW GAME", fresh);
                }
                else if (!board.HasMoves && !reportedOver)
                {
                    reportedOver = true;
                    bool newBest = board.Score >= Best(id + ".score");
                    ShowResult(false, "No moves left", "The board is full.", new[] { new Stat("Score", board.Score.ToString(), newBest && board.Score > 0), new Stat("Best", Mathf.Max(0, Best(id + ".score")).ToString()) },
                        "NEW GAME", fresh, board.CanUndo ? "UNDO LAST MOVE" : null, () => { _numberSlide.Undo(); reportedOver = false; render(); });
                }
            };
            render();
            StartCoroutine(SwipeInput(session, () => boardRect, d => move(d == 0 ? SlideDirection.Left : d == 1 ? SlideDirection.Right : d == 2 ? SlideDirection.Up : SlideDirection.Down)));
        }

        // Where each tile of `before` ends up after sliding (same rules as the model).
        private static int[] SlideDestinations(int[] before, SlideDirection direction)
        {
            var destination = new int[16]; for (int i = 0; i < 16; i++) destination[i] = -1;
            Func<int, int, int> index = (line, position) =>
                direction == SlideDirection.Left ? line * 4 + position : direction == SlideDirection.Right ? line * 4 + 3 - position :
                direction == SlideDirection.Up ? position * 4 + line : (3 - position) * 4 + line;
            for (int line = 0; line < 4; line++)
            {
                int write = 0, pending = -1;
                for (int position = 0; position < 4; position++)
                {
                    int i = index(line, position); if (before[i] == 0) continue;
                    if (pending >= 0 && before[pending] == before[i]) { destination[i] = destination[pending]; pending = -1; continue; }
                    destination[i] = index(line, write++); pending = i;
                }
            }
            return destination;
        }

        private IEnumerator SlideTiles(RectTransform board, int[] destination, float step)
        {
            if (board == null) yield break;
            var tiles = new System.Collections.Generic.List<RectTransform>(); var targets = new System.Collections.Generic.List<Vector2>(); var starts = new System.Collections.Generic.List<Vector2>();
            for (int i = 0; i < 16; i++)
            {
                if (destination[i] < 0) continue;
                var tile = board.Find("NumberSlide.Tile." + i) as RectTransform; if (tile == null) continue;
                tiles.Add(tile); starts.Add(tile.anchoredPosition);
                targets.Add(tile.anchoredPosition + new Vector2((destination[i] % 4 - i % 4) * step, -(destination[i] / 4 - i / 4) * step));
                if (destination[i] != i) tile.SetAsLastSibling();
            }
            float time = 0, duration = .11f;
            while (time < duration)
            {
                time += Time.unscaledDeltaTime; float t = Mathf.Clamp01(time / duration), e = 1 - (1 - t) * (1 - t);
                for (int k = 0; k < tiles.Count; k++) if (tiles[k] != null) tiles[k].anchoredPosition = Vector2.Lerp(starts[k], targets[k], e);
                yield return null;
            }
        }

        // Shared swipe + arrow-key input. Directions: 0 left, 1 right, 2 up, 3 down.
        private IEnumerator SwipeInput(int session, Func<RectTransform> area, Action<int> move)
        {
            bool tracking = false; Vector2 start = Vector2.zero;
            while (_screenSession == session)
            {
                bool modal = false;
                foreach (var name in new[] { "ConfirmationOverlay", "ResultOverlay", "HelpOverlay" })
                { var overlay = _root.Find(name); if (overlay != null && overlay.gameObject.activeSelf) modal = true; }
                if (modal) tracking = false;
                else
                {
                    if (Input.GetKeyDown(KeyCode.LeftArrow)) move(0);
                    else if (Input.GetKeyDown(KeyCode.RightArrow)) move(1);
                    else if (Input.GetKeyDown(KeyCode.UpArrow)) move(2);
                    else if (Input.GetKeyDown(KeyCode.DownArrow)) move(3);
                    if (Input.GetMouseButtonDown(0))
                    {
                        var rect = area();
                        tracking = rect != null && RectTransformUtility.RectangleContainsScreenPoint(rect, Input.mousePosition, null);
                        start = Input.mousePosition;
                    }
                    if (tracking && Input.GetMouseButtonUp(0))
                    {
                        tracking = false; Vector2 delta = (Vector2)Input.mousePosition - start;
                        float threshold = Screen.dpi > 0 ? Screen.dpi * .18f : 40;
                        if (delta.magnitude >= threshold)
                            move(Mathf.Abs(delta.x) > Mathf.Abs(delta.y) ? (delta.x > 0 ? 1 : 0) : (delta.y > 0 ? 2 : 3));
                    }
                }
                yield return null;
            }
        }

        private static Color SlideTileColor(int value)
        {
            switch (value)
            {
                case 2: return new Color32(238, 241, 247, 255);
                case 4: return new Color32(214, 226, 250, 255);
                case 8: return new Color32(255, 196, 120, 255);
                case 16: return new Color32(255, 160, 96, 255);
                case 32: return new Color32(255, 120, 110, 255);
                case 64: return new Color32(240, 84, 108, 255);
                case 128: return new Color32(130, 210, 160, 255);
                case 256: return new Color32(80, 196, 150, 255);
                case 512: return new Color32(76, 168, 230, 255);
                case 1024: return new Color32(120, 120, 240, 255);
                case 2048: return new Color32(255, 204, 64, 255);
                default: return new Color32(170, 90, 220, 255);
            }
        }
    }
}
