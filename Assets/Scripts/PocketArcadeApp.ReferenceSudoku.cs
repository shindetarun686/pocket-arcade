using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketArcade
{
    // Sudoku presentation following the original app: APK prefab 59_SUDOKU
    // (UIReview/apk-ui-analysis-20261124/59_SUDOKU.md) and the gameplay frame
    // ui-matrix/59_SUDOKU_t154.472s_f03680_gameplay.png (720 x 1612 units).
    // Bright blue page, streak pills, three hearts, a dark-framed 9 x 9 board,
    // the Undo / Erase / Notes (On/Off) / Hint tool row with #A0F0FE labels,
    // a plain 1-9 digit row and the game's own "Ohh, no more lives left."
    // overlay. Rules, generator and saves are the existing SudokuBoard
    // (sudoku.v1, sudoku.mistakes, sudoku.hints). Icons are the original
    // ReferenceUI sprites; everything else is drawn here.
    // Audit 2026-11-25 (UIReview/audit-20261125/59_SUDOKU.md): cell colours are
    // the APK SudokuController.colorSchemes, the tool row and digit pad use the
    // APK SudokuButtons / SudokuNumbers active-inactive schemes, lost hearts
    // use the APK empty-heart tint, completed rows/columns/boxes and digits
    // animate, the win plays a spiral (APK WinAnimation, delay 0.02 s) and
    // the hint offers the video badge (granted offline) once the free hints
    // are used.
    public sealed partial class PocketArcadeApp
    {
        private static readonly Color SudokuPage = Grape.C(0x221858);      // APK camera #1DA4EF
        private static readonly Color SudokuPill = Grape.C(0x43287A);        // recorded #0D3D5E
        private static readonly Color SudokuTeal = Grape.C(0xFFC23D);      // recorded ALL TIME #3FDBB9
        private static readonly Color SudokuFrame = Grape.C(0x6A50C8);       // recorded #414A53
        private static readonly Color SudokuLine = Grape.C(0x4A3490);     // APK board bg #C3D9E7
        private static readonly Color SudokuGivenInk = Grape.C(0x2F1D52);    // APK colorSchemes given #424952
        private static readonly Color SudokuPlayerInk = Grape.C(0x6B2FD0);  // APK player #017EC3
        private static readonly Color SudokuWrongInk = new Color32(229, 53, 44, 255);   // APK wrong #E5352C
        private static readonly Color SudokuHeartRed = Grape.C(0xFF4F78);   // recorded #BB2A27
        private static readonly Color SudokuToolInk = Color.white;  // APK labels #A0F0FE
        // APK SudokuNumbers.colorSchemes (normal / notes mode x available / not).
        // The unavailable pair blended over the page gives the recorded #17B0F5 / #64CDFA.
        private static readonly Color SudokuPadTile = Grape.C(0x4A3490); // #14B5F3D7
        private static readonly Color SudokuPadInk = Grape.C(0xB9A8EA);        // #8FDFFFA8
        private static readonly Color SudokuPadActiveTile = Grape.C(0x7552D0);                      // #0070AE
        private static readonly Color SudokuPadActiveInk = new Color32(254, 254, 254, 255);                     // #FEFEFE
        private static readonly Color SudokuPadNotesTile = new Color32(65, 72, 82, 255);                        // #414852
        private static readonly Color SudokuPadNotesInk = new Color32(160, 240, 254, 255);                      // #A0F0FE
        private static readonly Color SudokuPadNotesIdleTile = new Color(29 / 255f, 164 / 255f, 239 / 255f, .5f); // #1DA4EF80
        private static readonly Color SudokuPadNotesIdleInk = new Color32(23, 181, 243, 255);                   // #17B5F3
        private static readonly Color SudokuNoteInk = new Color32(94, 107, 120, 255);   // independent
        // APK SudokuController.colorSchemes (light mode).
        private static readonly Color SudokuSelected = Grape.C(0xFFC23D); // selected #A5E6FF
        private static readonly Color SudokuPeer = Grape.C(0xDCCFFB);     // highlighted #E3F3FF
        private static readonly Color SudokuSame = Grape.C(0xFFE3A0);     // focused #A5E6FF
        private static readonly Color SudokuWrongSelected = new Color32(255, 197, 194, 255); // #FFC5C2
        private static readonly Color SudokuWrongPeer = new Color32(255, 238, 237, 255);     // #FFEEED
        private static readonly Color SudokuWrongSame = new Color32(255, 220, 218, 255);     // #FFDCDA
        // APK SudokuButtons.lightModeScheme and the Notes "Active" child.
        private static readonly Color SudokuToolActiveDisc = Grape.C(0x9A63F0);             // #0070AE
        private static readonly Color SudokuToolIdleIcon = Grape.C(0xD8CCF8); // #8FDFFFA8
        private static readonly Color SudokuNotesOnDisc = new Color32(66, 73, 82, 255);                 // #424952
        private static readonly Color SudokuNotesOnIcon = new Color32(160, 240, 255, 255);              // #A0F0FF
        private static readonly Color SudokuNotesOnLabel = new Color32(91, 107, 128, 255);              // #5B6B80
        private static readonly Color SudokuHeartEmpty = new Color(1, 1, 1, .22f); // #42495251

        private void ShowReferenceSudoku()
        {
            int session = ++_screenSession;
            const string id = "59_SUDOKU";
            int tier = Mathf.Clamp(ReferenceDifficultyFor(id), 0, 4);
            Action newBoard = () =>
            {
                _sudoku = new SudokuBoard(Environment.TickCount, tier);
                SaveStore.SetInt("sudoku.mistakes", 0); SaveStore.SetInt("sudoku.hints", 3); ResetClock(id);
                SaveStore.Write("sudoku.v1", _sudoku.Save());
            };
            if (_sudoku == null || _sudoku.Difficulty != tier)
            {
                _sudoku = null;
                var saved = SaveStore.Load<SudokuSave>("sudoku.v1");
                if (saved != null && saved.difficulty == tier)
                {
                    try { var restored = new SudokuBoard(saved.seed, tier); restored.Restore(saved); _sudoku = restored; }
                    catch (ArgumentException error) { Debug.LogWarning("Ignoring invalid Sudoku save: " + error.Message); }
                }
                if (_sudoku == null) newBoard();
            }
            // A solved board was already counted when it was finished.
            if (_sudoku.IsSolved) newBoard();
            var board = _sudoku;
            var clock = ClockFor(id);

            int selected = -1, lastPlaced = -1, lostHeart = -1, completedDigit = 0;
            bool notes = false, lastWrong = false, finished = false;
            Button[] cellViews = null, padViews = null;
            List<int> completedCells = null;
            Action render = null, checkEnd = null;
            Action save = () => SaveStore.Write("sudoku.v1", board.Save());
            Action fresh = () => { newBoard(); ShowReferenceSudoku(); };
            Action restart = () =>
            {
                board.Restart(); SaveStore.SetInt("sudoku.mistakes", 0); ResetClock(id);
                selected = lastPlaced = lostHeart = -1; finished = false; save(); render();
            };
            Action<int> place = null;
            // Records the row / column / box and digit completed by a correct
            // entry at `index` so the next render can animate them.
            Action<int> noteCompletion = index =>
            {
                completedCells = null; completedDigit = 0;
                if (index < 0 || board.IsWrong(index) || board.Cells[index] == 0) return;
                int r0 = index / 9, c0 = index % 9, b0 = r0 / 3 * 3 * 9 + c0 / 3 * 3;
                var done = new List<int>();
                for (int unit = 0; unit < 3; unit++)
                {
                    var members = new List<int>();
                    for (int k = 0; k < 9; k++)
                        members.Add(unit == 0 ? r0 * 9 + k : unit == 1 ? k * 9 + c0 : b0 + k / 3 * 9 + k % 3);
                    bool full = true;
                    foreach (int m in members) if (board.Cells[m] == 0 || board.IsWrong(m)) { full = false; break; }
                    if (full) foreach (int m in members) if (!done.Contains(m)) done.Add(m);
                }
                if (done.Count > 0) completedCells = done;
                if (board.CountRemaining(board.Cells[index]) == 0) completedDigit = board.Cells[index];
            };

            render = () =>
            {
                if (session != _screenSession) return;
                int mistakes = Mathf.Clamp(SaveStore.GetInt("sudoku.mistakes", 0), 0, 3), hints = SaveStore.GetInt("sudoku.hints", 3);
                int lives = 3 - mistakes;
                var page = ReviewPage(SudokuPage, "Reference.Sudoku");
                _back = () => BackToLobby(id);

                // ---- Header: Back, streak pills, Restart (recorded boxes) ----
                ReviewCircle(page, "Sudoku.Back", "chevron0", null, 18, 112, 96, Color.white, ReviewPink, () => BackToLobby(id));
                ReviewCircle(page, "Sudoku.Restart", "restart", null, 606, 112, 96, Color.white, ReviewPink,
                    () =>
                    {
                        if (finished) return;
                        // Shared restart strings of the original streak games; restarting counts as a loss.
                        Confirm("Restart game?", Streak(id) > 0 ? "If you restart now, it will count as a loss and end your current win streak!" : "If you restart now, it will count as a loss!",
                            () => { Streak(id, false); restart(); AnalyticsRestart(id); });
                    });
                int streak = Streak(id), best = Mathf.Max(streak, Mathf.Max(0, Best(id + ".streak")));
                var pills = ShellModeHeader(page, "CURRENT STREAK", streak.ToString(), "ALL TIME", best.ToString(), SudokuPill, SudokuTeal);
                foreach (var label in pills[1].transform.parent.GetComponentsInChildren<Text>())
                    if (label.text == "ALL TIME") label.color = SudokuTeal;

                // ---- Hearts (recorded centres x 305 / 360 / 415, y 253-284) ----
                var heartSprite = Art.ReferenceIcon("Heart");
                for (int k = 0; k < 3; k++)
                {
                    Color tint = k < lives ? SudokuHeartRed : SudokuHeartEmpty;
                    var heart = SudokuHeartIcon(page, heartSprite, 305 + k * 55, 268, 42, 38, tint);
                    heart.name = "Sudoku.Heart." + k;
                    if (k == lostHeart && !MotionInstant)
                    {
                        // APK Hearts/Heart/LifeLost particle [D]: one #EB453D particle,
                        // life 0.7 s, size-over-life 0.3 -> 0 (linear, i.e. from heart
                        // size down to nothing), negative gravity (accelerating rise).
                        // Rise distance borrowed from the recorded Cross Sums heart
                        // (62 px, accelerating) [I]; no alpha fade.
                        var ghost = SudokuHeartIcon(page, heartSprite, 305 + k * 55, 268, 42, 38, new Color32(235, 69, 61, 255));
                        var ghostRect = ghost.rectTransform; Vector2 ghostHome = ghostRect.anchoredPosition;
                        StartCoroutine(PetdokuTween(() => ghostRect != null, 0, .7f, t =>
                        {
                            ghostRect.localScale = Vector3.one * Mathf.Max(0, 1 - t);
                            ghostRect.anchoredPosition = ghostHome + new Vector2(0, 62 * t * t);
                        }, () => { if (ghostRect != null) Destroy(ghostRect.gameObject); }));
                    }
                }
                lostHeart = -1;
                // Hidden timer (APK #Time is inactive); it still feeds the launcher best time.
                var timeText = ReviewText(page, "", 0, 0, 10, 10, 10, new Color(0, 0, 0, 0)); timeText.name = "Sudoku.Time";
                BindClock(timeText, clock, !board.IsSolved && lives > 0 && !finished);
                timeText.color = new Color(0, 0, 0, 0);

                // ---- Board: dark frame, light thin lines, dark box lines ----
                float extra = Mathf.Max(0, 1425 - ReviewHeight);
                float side = Mathf.Max(420, 696 - extra);
                float gx = (720 - side) / 2, gy = 330;
                const float thin = 3, thick = 5;
                float cell = (side - 6 * thin - 2 * thick) / 9;
                Func<int, float> off = k => k * cell + (k - k / 3) * thin + (k / 3) * thick;
                var frame = Panel(page, SudokuFrame); frame.name = "Sudoku.Board"; Place(frame, gx - 12, gy - 12, side + 24, side + 24);
                frame.GetComponent<Image>().raycastTarget = false;
                ReviewPlate(frame, SudokuFrame, 22); GrapeGem(frame, 22, 10);
                var trim = Panel(page, Grape.Reward); trim.GetComponent<Image>().raycastTarget = false; Place(trim, gx - 3, gy - 3, side + 6, side + 6);
                for (int b = 0; b < 9; b++)
                {
                    var box = Panel(page, SudokuLine); box.GetComponent<Image>().raycastTarget = false;
                    Place(box, gx + off(b % 3 * 3), gy + off(b / 3 * 3), 3 * cell + 2 * thin, 3 * cell + 2 * thin);
                }
                int focusDigit = selected >= 0 ? board.Cells[selected] : 0;
                cellViews = new Button[81];
                for (int i = 0; i < 81; i++)
                {
                    int index = i, r = i / 9, c = i % 9, value = board.Cells[i];
                    bool given = board.Givens[i] != 0, wrong = !given && board.IsWrong(i);
                    // APK cell states: selected > focused (same digit) > highlighted (row/column/box) > normal;
                    // wrong digits keep the white cell and get the red ink.
                    Color fill = (r / 3 + c / 3) % 2 == 0 ? Grape.C(0xF1ECFC) : Color.white;   // alternate boxes
                    if (i == selected) fill = wrong ? SudokuWrongSelected : SudokuSelected;
                    else if (focusDigit != 0 && value == focusDigit) fill = wrong ? SudokuWrongSame : SudokuSame;
                    else if (selected >= 0 && SudokuBoard.IsPeer(i, selected)) fill = wrong ? SudokuWrongPeer : SudokuPeer;
                    var cellButton = ReviewButton(page, "Sudoku.Cell." + i, "", fill, () =>
                    {
                        if (session != _screenSession || finished) return;
                        selected = index; lastPlaced = -1; Play(Sfx.Tap); render();
                    }, gx + off(c), gy + off(r), cell, cell);
                    cellViews[i] = cellButton;
                    if (i == selected) GrapeGem(cellButton, cell * .14f, 6);
                    else
                    {
                        var cellLip = GrapeImage(cellButton.transform, "Grape.Lip", null, Grape.C(0x2F1D52, 30));
                        Place(cellLip.rectTransform, 2, cell - 7, cell - 4, 5);
                    }
                    if (value != 0)
                    {
                        var digit = ReviewText(cellButton.transform, value.ToString(), 0, 1, cell, cell, Mathf.RoundToInt(cell * .8f),
                            given ? SudokuGivenInk : wrong ? SudokuWrongInk : SudokuPlayerInk, false);
                        digit.alignment = TextAnchor.MiddleCenter;
                    }
                    else if (board.Notes[i] != 0)
                    {
                        float sub = cell / 3;
                        for (int d = 1; d <= 9; d++)
                        {
                            if ((board.Notes[i] & (1 << d)) == 0) continue;
                            var note = ReviewText(cellButton.transform, d.ToString(), (d - 1) % 3 * sub, (d - 1) / 3 * sub, sub, sub, Mathf.RoundToInt(cell * .27f), SudokuNoteInk, false);
                            note.alignment = TextAnchor.MiddleCenter;
                        }
                    }
                    if (i == lastPlaced && !MotionInstant) { if (lastWrong) UiMotion.Shake(cellButton); else UiMotion.Pop(cellButton, 0, .2f); }
                }
                lastWrong = false;
                // Completed row / column / box (APK TryAnimate / AnimateRoutine): the
                // cells pulse layer by layer outward from the placed cell.
                if (completedCells != null && !MotionInstant && lastPlaced >= 0)
                    foreach (int c in completedCells)
                    {
                        int layer = Mathf.Max(Mathf.Abs(c / 9 - lastPlaced / 9), Mathf.Abs(c % 9 - lastPlaced % 9));
                        if (c != lastPlaced) UiMotion.Pulse(cellViews[c], layer * .05f);
                    }
                completedCells = null;

                // ---- Tool row (recorded label centres x 110 / 277 / 443 / 609) ----
                float toolsY = 1135 - extra;
                bool canErase = selected >= 0 && board.Givens[selected] == 0 && (board.Cells[selected] != 0 || board.Notes[selected] != 0);
                bool canHint = selected >= 0 && board.Givens[selected] == 0 && board.Cells[selected] != board.Solution[selected];
                SudokuTool(page, "Sudoku.Undo", "Undo", "Undo", 110, toolsY, board.CanUndo, () =>
                {
                    if (session != _screenSession || finished || !board.CanUndo) return;
                    board.Undo(); lastPlaced = -1; Play(Sfx.Tap); save(); render();
                });
                SudokuTool(page, "Sudoku.Erase", "Erase", "Erase", 277, toolsY, canErase, () =>
                {
                    if (session != _screenSession || finished || selected < 0) return;
                    if (board.SetCell(selected, 0, false)) { lastPlaced = -1; Play(Sfx.Tap); save(); render(); }
                });
                var notesView = SudokuTool(page, "Sudoku.Notes", "Pencil", "Notes", 443, toolsY, false, () =>
                {
                    if (session != _screenSession || finished) return;
                    notes = !notes; Play(Sfx.Tap); render();
                });
                if (notes)
                {
                    // APK PowerButtonNotes/Active: dark #424952 disc, #A0F0FF pencil, #5B6B80 label.
                    notesView.Circle.color = SudokuNotesOnDisc;
                    if (notesView.Icon != null) notesView.Icon.color = SudokuNotesOnIcon;
                    if (notesView.Label != null) notesView.Label.color = SudokuNotesOnLabel;
                }
                // "OFF" / "ON" tag (recorded box x 437-513, y 1067-1108; APK Off #424952, On #9FEFFD).
                var tag = Panel(page, notes ? (Color)new Color32(159, 239, 253, 255) : SudokuNotesOnDisc); tag.name = "Sudoku.Notes.Tag";
                Place(tag, 437, toolsY - 68, 76, 41); ReviewPlate(tag, tag.GetComponent<Image>().color, 20.5f); tag.GetComponent<Image>().raycastTarget = false;
                var tagText = ReviewText(tag, notes ? "ON" : "OFF", 0, -1, 76, 41, 26, notes ? (Color)new Color32(65, 72, 82, 255) : (Color)new Color32(159, 239, 255, 255));
                tagText.alignment = TextAnchor.MiddleCenter;
                var hintView = SudokuTool(page, "Sudoku.Hint", "Hint", "Hint", 609, toolsY, canHint, () =>
                {
                    if (session != _screenSession || finished || board.IsSolved) return;
                    // Free hints first; afterwards the original asks for a rewarded
                    // video (badge): a rewarded ad in AdMob builds, granted
                    // directly where there are no ads.
                    WithRewardedAd(SaveStore.GetInt("sudoku.hints", 3) <= 0, () =>
                    {
                        if (session != _screenSession || finished) return;
                        int left = SaveStore.GetInt("sudoku.hints", 3);
                        int filled = board.RevealHint(selected);
                        if (filled < 0) return;
                        AnalyticsHint(id);
                        if (left > 0) SaveStore.SetInt("sudoku.hints", left - 1);
                        selected = filled; lastPlaced = filled; Play(Sfx.Pop);
                        noteCompletion(filled);
                        save(); render(); checkEnd();
                    });
                });
                if (hints <= 0) { AuditVideoBadge(hintView, 100, "Sudoku.Hint"); MarkRewardedButton(hintView.Button.gameObject); }

                // ---- Plain digit row (recorded tiles y 1265-1375, #17B0F5 / #64CDFA) ----
                // APK SudokuNumbers schemes: a digit is available while an editable
                // square is selected and the digit is not complete (inferred).
                float padY = 1265 - extra;
                bool editable = selected >= 0 && board.Givens[selected] == 0 && (!notes || board.Cells[selected] == 0);
                padViews = new Button[10];
                for (int d = 1; d <= 9; d++)
                {
                    int digitValue = d;
                    bool available = editable && board.CountRemaining(d) > 0;
                    Color tileColor = notes ? (available ? SudokuPadNotesTile : SudokuPadNotesIdleTile) : (available ? SudokuPadActiveTile : SudokuPadTile);
                    Color inkColor = notes ? (available ? SudokuPadNotesInk : SudokuPadNotesIdleInk) : (available ? SudokuPadActiveInk : SudokuPadInk);
                    var key = ReviewButton(page, "Sudoku.Digit." + d, "", tileColor, () => place(digitValue), 5 + (d - 1) * 79.4f, padY, 74, 110);
                    ReviewPlate(key.GetComponent<RectTransform>(), tileColor, 16); GrapeGem(key, 16, 9);
                    var text = ReviewText(key.transform, d.ToString(), 0, -2, 74, 110, 96, inkColor, false);
                    text.alignment = TextAnchor.MiddleCenter;
                    padViews[d] = key;
                }
                // Digit completed (APK SudokuNumbers.PlayCompleteParticle / NumberComplete rings).
                if (completedDigit > 0 && !MotionInstant)
                {
                    var key = padViews[completedDigit];
                    UiMotion.Pop(key, 0, .3f);
                    var keyRect = key.GetComponent<RectTransform>();
                    float kx = keyRect.anchoredPosition.x + 37, ky = -keyRect.anchoredPosition.y + 55;
                    for (int r = 0; r < 2; r++)
                    {
                        var ring = NutsFxImage(page, ReviewDisc(), Color.white, kx, ky, 70, 70);
                        var fx = ring.gameObject.AddComponent<NutsFxParticle>();
                        fx.StartAlpha = .55f; fx.Grow = 1.1f + r * .5f; fx.Life = .5f + r * .1f; fx.Delay = r * .08f; fx.FadeIn = .02f; fx.FadeOut = .4f;
                    }
                }
                completedDigit = 0;

                int filledCount = 0; for (int i = 0; i < 81; i++) if (board.Cells[i] != 0) filledCount++;
                Debug.Log("ReferenceSudoku tier=" + tier + " filled=" + filledCount + "/81 lives=" + lives + " hints=" + hints + " selected=" + selected
                    + " notes=" + (notes ? "on" : "off") + " streak=" + streak + " best=" + best + " solved=" + board.IsSolved + " side=" + Mathf.RoundToInt(side));
            };

            place = digit =>
            {
                if (session != _screenSession || finished) return;
                if (selected < 0) { Toast("Select a square first"); return; }
                if (board.Givens[selected] != 0) return;
                if (notes)
                {
                    if (board.Cells[selected] == 0 && board.SetCell(selected, digit, true)) { Play(Sfx.Tap); save(); render(); }
                    return;
                }
                // Setup gear "Help with notes": on = clear this digit's notes from peers.
                if (!(GameSettingOn(GameSettingSudokuNotesHelp) ? board.PlaceDigit(selected, digit) : board.SetCell(selected, digit, false))) return;
                lastPlaced = selected;
                noteCompletion(selected);
                if (board.IsWrong(selected))
                {
                    int mistakes = Mathf.Min(3, SaveStore.GetInt("sudoku.mistakes", 0) + 1);
                    SaveStore.SetInt("sudoku.mistakes", mistakes);
                    lastWrong = true; lostHeart = 3 - mistakes; Play(Sfx.Bad);
                }
                else Play(board.IsSolved ? Sfx.Good : Sfx.Place);
                save(); render(); checkEnd();
            };

            Action saveMe = () =>
            {
                // Reward of the Save me! offer (a rewarded ad in AdMob builds): one extra life.
                SaveStore.SetInt("sudoku.mistakes", 2); finished = false; render();
            };
            Action home = () =>
            {
                AnalyticsLoss(id);
                Streak(id, false);
                newBoard();
                BackToLobby(id);
            };
            checkEnd = () =>
            {
                if (session != _screenSession || finished) return;
                if (board.IsSolved)
                {
                    finished = true; clock.Running = false;
                    AnalyticsWin(id);
                    int seconds = Mathf.FloorToInt(clock.Seconds);
                    RecordBest(id + ".time." + tier, seconds, true);
                    int streak = Streak(id, true); RecordBest(id + ".streak", streak, false);
                    // APK WinAnimation (Spiral / Snake, delay 0.02 s per cell): the
                    // cells pulse one by one in a spiral from the top-left corner.
                    if (!MotionInstant && cellViews != null)
                    {
                        var order = SudokuSpiralOrder();
                        for (int k = 0; k < order.Count; k++) if (cellViews[order[k]] != null) UiMotion.Pulse(cellViews[order[k]], k * .02f);
                    }
                    StartCoroutine(ResultAfter(session, MotionInstant ? 0 : 2.0f, () => ShowResult(true, "Solved!", SortDifficultyNames[tier] + " puzzle complete.",
                        new[] { new Stat("Time", FormatTime(seconds)), new Stat("Streak", streak.ToString()) }, "NEXT LEVEL", fresh)));
                }
                else if (SaveStore.GetInt("sudoku.mistakes", 0) >= 3)
                {
                    finished = true; clock.Running = false;
                    StartCoroutine(ResultAfter(session, MotionInstant ? 0 : .6f, () => SudokuGameOver(session, saveMe, home)));
                }
            };

            save();
            render();
            if (SaveStore.GetInt("sudoku.mistakes", 0) >= 3) checkEnd();
        }

        // Cells of a 9 x 9 board in clockwise spiral order from the top-left.
        private static List<int> SudokuSpiralOrder()
        {
            var order = new List<int>(81);
            int top = 0, bottom = 8, left = 0, right = 8;
            while (top <= bottom && left <= right)
            {
                for (int c = left; c <= right; c++) order.Add(top * 9 + c);
                for (int r = top + 1; r <= bottom; r++) order.Add(r * 9 + right);
                if (top < bottom) for (int c = right - 1; c >= left; c--) order.Add(bottom * 9 + c);
                if (left < right) for (int r = bottom - 1; r > top; r--) order.Add(r * 9 + left);
                top++; bottom--; left++; right--;
            }
            return order;
        }

        // Replaces a power button's count badge with the original video badge
        // (white disc, green disc, WatchAdIcon). Callers gate the use with
        // WithRewardedAd (granted directly where there are no ads). Shared by
        // the audited Sudoku, Minesweeper and Number Slide.
        private void AuditVideoBadge(ShellPowerButton view, float size, string name)
        {
            if (view == null || view.Button == null) return;
            if (view.Badge != null) { view.Badge.gameObject.SetActive(false); Destroy(view.Badge.gameObject); }
            view.BadgeText = null;
            float d = Mathf.Clamp(size * .4f, 34, 44);
            view.Badge = Panel(view.Button.transform, Color.white); view.Badge.name = name + ".Video";
            view.Badge.GetComponent<Image>().sprite = ReviewDisc(); view.Badge.GetComponent<Image>().raycastTarget = false;
            Place(view.Badge, size * .86f - d / 2, -size * .05f, d, d);
            var green = Panel(view.Badge, new Color32(49, 183, 67, 255)); green.GetComponent<Image>().sprite = ReviewDisc(); green.GetComponent<Image>().raycastTarget = false;
            Place(green, 3, 3, d - 6, d - 6);
            var clap = Art.ReferenceIcon("WatchAdIcon");
            if (clap != null)
            {
                var img = new GameObject("WatchAd", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                img.transform.SetParent(green, false); img.sprite = clap; img.preserveAspect = true; img.raycastTarget = false;
                Place(img.rectTransform, (d - 6) * .2f, (d - 6) * .2f, (d - 6) * .6f, (d - 6) * .6f);
            }
        }

        private Graphic SudokuHeartIcon(RectTransform page, Sprite sprite, float cx, float cy, float w, float h, Color tint)
        {
            if (sprite != null)
            {
                var image = NutsFxImage(page, sprite, tint, cx, cy, w, h).GetComponent<Image>();
                image.preserveAspect = true;
                return image;
            }
            var heart = new GameObject("Sudoku.HeartShape", typeof(RectTransform), typeof(CanvasRenderer), typeof(PointerHeartGraphic)).GetComponent<PointerHeartGraphic>();
            heart.transform.SetParent(page, false); heart.raycastTarget = false; heart.color = tint;
            PlaceCentered(heart.rectTransform, cx - w / 2, cy - h / 2, w, h);
            return heart;
        }

        // One tool of the recorded row with the APK SudokuButtons light scheme:
        // active = white icon on a #0070AE disc, inactive = #8FDFFF (66 %) icon
        // on the page colour (no visible disc, as recorded); labels #A0F0FE.
        private ShellPowerButton SudokuTool(RectTransform page, string name, string icon, string label, float cx, float cy, bool active, Action action)
        {
            var view = ShellPower(page, name, icon, label, cx, cy, 100, ShellBlue, action);
            view.Circle.color = active ? SudokuToolActiveDisc : Grape.C(0x5B3AA8);
            var ring = view.Button.transform.Find("PowerButtonFrame");
            if (ring != null) ring.gameObject.SetActive(false);
            if (view.Icon != null)
            {
                view.Icon.color = active ? Color.white : SudokuToolIdleIcon;
                Place(view.Icon.rectTransform, 6, 6, 88, 88);
            }
            if (view.Label != null)
            {
                view.Label.color = SudokuToolInk; view.Label.fontSize = 30;
                Place(view.Label.rectTransform, -40, 118, 180, 38);
            }
            return view;
        }

        // APK SudokuShared/Canvas/GameOver: dim #252830E0, "Ohh, no more lives
        // left.", Home (left) and Save me! (right). Canvas positions converted
        // at 2/3 (buttons 245 x 136 and 486 x 136 at scale 0.8 -> 164 x 91,
        // 324 x 91, centred 203 units below the middle). Save me! is a rewarded
        // ad in AdMob builds (greyed with none loaded); elsewhere it grants the
        // extra life directly.
        private void SudokuGameOver(int session, Action saveMe, Action home)
        {
            if (session != _screenSession) return;
            var existing = _root.Find("Sudoku.GameOver"); if (existing != null) Destroy(existing.gameObject);
            var overlay = Panel(_root, new Color32(37, 40, 48, 224)); overlay.name = "Sudoku.GameOver";
            Stretch(overlay); overlay.GetComponent<Image>().raycastTarget = true;
            var layer = new GameObject("Sudoku.GameOver.Layer", typeof(RectTransform), typeof(CanvasGroup)).GetComponent<RectTransform>();
            layer.SetParent(overlay, false); Place(layer, 0, 0, 720, ReviewHeight); layer.localScale = Vector3.one * (ScreenW / 720f);
            float mid = ReviewHeight / 2;
            var title = ReviewText(layer, "Ohh, no more lives left.", 30, mid - 210, 660, 150, 52, Color.white);
            title.alignment = TextAnchor.MiddleCenter;
            var previousBack = _back;
            Action close = () => { if (overlay != null) { overlay.gameObject.SetActive(false); Destroy(overlay.gameObject); } _back = previousBack; };
            ShellLipButton(layer, "Sudoku.Home", "Home", ShellCoral, new Color32(211, 106, 89, 255), 93, mid + 157, 164, 92, () => { close(); home(); }, 38);
            var saveButton = ShellLipButton(layer, "Sudoku.SaveMe", "", ShellGreen, new Color32(30, 146, 56, 255), 304, mid + 157, 324, 92,
                () => WithRewardedAd(true, () => { close(); saveMe(); }));
            MarkRewardedButton(saveButton.gameObject);
            var saveText = ReviewText(saveButton.transform, "Save me!", 92, 0, 220, 87, 40, Color.white); saveText.alignment = TextAnchor.MiddleCenter;
            var disc = Panel(saveButton.transform, Color.white); disc.GetComponent<Image>().sprite = ReviewDisc(); disc.GetComponent<Image>().raycastTarget = false;
            Place(disc, 18, 11, 66, 66);
            var heart = Art.ReferenceIcon("HeartPower") != null ? Art.ReferenceIcon("HeartPower") : Art.ReferenceIcon("Heart");
            if (heart != null)
            {
                var img = new GameObject("Heart", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                img.transform.SetParent(disc, false); img.sprite = heart; img.preserveAspect = true; img.color = new Color32(236, 78, 60, 255); img.raycastTarget = false;
                Place(img.rectTransform, 13, 14, 40, 38);
            }
            _back = () => { close(); home(); };
            Play(Sfx.Lose);
            if (!MotionInstant) UiMotion.Fade(layer, .26f);
            Debug.Log("ReferenceSudoku gameover lives=0");
        }
    }
}
