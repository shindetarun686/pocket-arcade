using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketArcade
{
    // Minesweeper following UIReview/specs-20261124/80_MINESWEEPER.md and the
    // APK sheet 80_MINESWEEPER.md: slate page, CURRENT STREAK / ALL TIME pills,
    // Restart, full-width white tiles with a grey lip (original Tile* sprites),
    // flood reveal ring by ring with crumbling tiles, mine explosion with shards
    // and smoke, "Level Failed" / Save Me then the mine cascade, mine counter,
    // shovel/flag toggle and hint bulb. Rules stay the existing logic-solvable
    // MinesweeperBoard. Audit 2026-11-25 (UIReview/audit-20261125/80_MINESWEEPER.md):
    // board sizes are the APK Minesweeper easy/medium/hard/extraHard settings,
    // hints carry over between boards (startNumHints 1, a gift every
    // extraHintEveryInitial 4 .. extraHintEveryMax 5 solved boards), a hint
    // plays the logical next move, and the APK toasts for digging a flag, a
    // first-move hint and wrong flags are shown.
    public sealed partial class PocketArcadeApp
    {
        // Columns, rows, mines per tier: APK Minesweeper easySettings 8 x 8 / 8,
        // mediumSettings 9 x 10 / 15 (also recorded), hardSettings 9 x 14 / 27,
        // extraHardSettings 10 x 15 / 35. The fifth row is independent (the
        // setup shows three tiers).
        private static readonly int[,] MinesTiers = { { 8, 8, 8 }, { 9, 10, 15 }, { 9, 14, 27 }, { 10, 15, 35 }, { 11, 16, 42 } };
        private const string MinesSolvedSinceGiftKey = "minesweeper.giftcount", MinesGiftEveryKey = "minesweeper.giftevery";
        private static Color MinesCounter { get { return ReferenceDarkMode ? Grape.C(0x4A3F52) : Grape.C(0x2B2230); } }
        private static Color MinesDigSelected { get { return PaperAccent; } }
        private static Color MinesModeIdle { get { return PaperSurface; } }
        private static readonly Color MinesGrass = new Color32(0x72, 0xB0, 0x78, 255);
        private static readonly Color MinesSand = new Color32(0xEE, 0xDE, 0xB8, 255);
        private static readonly Color MinesSandLip = new Color32(0xC4, 0xAE, 0x82, 255);
        private static readonly Color MinesHint = new Color32(253, 192, 50, 255);        // #FDC032
        private static readonly Color MinesExploded = new Color(1f, .004f, 0f, 1f);      // TileMine tinted to ~#FD0100
        // Digits 4-8 are not in the recordings or the APK sprites; independent colours.
        private static readonly Color[] MinesDigitColors = {
            new Color32(0x24, 0x40, 0x7A, 255), new Color32(0x8A, 0x25, 0x40, 255), new Color32(0x2F, 0x83, 0x7F, 255),
            new Color32(0x2A, 0x1E, 0x2E, 255), new Color32(0x6F, 0x63, 0x72, 255) };

        private MinesweeperBoard MinesNewBoard(int tier)
        {
            tier = Mathf.Clamp(tier, 0, MinesTiers.GetLength(0) - 1);
            // Hints are kept between boards (APK StateForDiff.numHintsRemaining);
            // a first board starts with startNumHints = 1.
            if (SaveStore.GetInt("minesweeper.hints", -1) < 0) SaveStore.SetInt("minesweeper.hints", 1);
            SaveStore.SetInt("minesweeper.resolved", 0);
            return new MinesweeperBoard(Environment.TickCount, MinesTiers[tier, 0], MinesTiers[tier, 1], MinesTiers[tier, 2]);
        }

        private void ShowReferenceMinesweeper()
        {
            int session = ++_screenSession;
            const string id = "80_MINESWEEPER";
            int tier = ReferenceDifficultyFor(id);
            if (_minesweeper == null)
            {
                var saved = SaveStore.Load<MinesweeperSave>("minesweeper.v1");
                if (saved != null)
                    try { _minesweeper = new MinesweeperBoard(saved.seed, saved.width, saved.height, saved.mineCount); _minesweeper.Restore(saved); }
                    catch (ArgumentException error) { Debug.LogWarning("Ignoring invalid Minesweeper save: " + error.Message); _minesweeper = null; }
            }
            if (_minesweeper == null || _minesweeper.Won || (_minesweeper.Lost && SaveStore.GetInt("minesweeper.resolved", 0) != 0))
                _minesweeper = MinesNewBoard(tier);
            var board = _minesweeper;
            Action save = () => { SaveStore.Write("minesweeper.v1", board.Save()); SaveStore.Flush(); };
            save();
            Action newBoard = () => { _minesweeper = MinesNewBoard(tier); SaveStore.Write("minesweeper.v1", _minesweeper.Save()); ShowReferenceMinesweeper(); };

            var page = ReviewPage(PaperPage, "Reference.Minesweeper");
            PzClearBackdrop(page);
            _back = () => BackToLobby(id);
            PzHeaderBack(page, "Minesweeper.Back", () => BackToLobby(id));
            PzHeaderRestart(page, "Minesweeper.Restart", () =>
            {
                // Shared restart strings of the original streak games: a restart mid-board counts as a loss.
                if (board.Started && !board.Lost && !board.Won)
                    Confirm("Restart game?", Streak(id) > 0 ? "If you restart now, it will count as a loss and end your current win streak!" : "If you restart now, it will count as a loss!",
                        () => { Streak(id, false); newBoard(); AnalyticsRestart(id); });
                else { newBoard(); if (board.Lost || board.Won) AnalyticsNextLevel(id); else AnalyticsRestart(id); }
            });
            var modeText = ReviewText(page, PzTitleCase(SortDifficultyNames[Mathf.Clamp(tier, 0, SortDifficultyNames.Length - 1)]), 160, 36, 400, 30, 24, PaperText2, false);
            modeText.alignment = TextAnchor.MiddleCenter; modeText.raycastTarget = false;
            var gameTitle = ReviewText(page, "Minesweeper", 130, 62, 460, 64, 46, PaperText);
            gameTitle.alignment = TextAnchor.MiddleCenter; gameTitle.raycastTarget = false;
            int streak = Streak(id), best = Mathf.Max(streak, Mathf.Max(0, Best(id + ".streak")));
            var pills = PzFigures(page, PaperT("Current streak", "CURRENT STREAK"), streak.ToString(), PaperT("All time", "ALL TIME"), best.ToString(), 138);

            // Board: full width (x 3-717 at 9 columns, pitch 80.3, 7 px gaps).
            float shift = ReviewHeight - 1612, top = 290, bottom = 1347 + shift;
            int width = board.Width, height = board.Height, count = width * height;
            float pitch = Mathf.Min(650f / width, (bottom - top + 7) / height), gap = pitch * .091f, tile = pitch - gap;
            float boardW = pitch * width - gap, boardH = pitch * height - gap;
            float areaX = (720 - boardW) / 2, areaY = top + Mathf.Max(0, bottom - top - boardH) / 2;
            PzFrame(page, areaX - 22, areaY - 22, boardW + 44, boardH + 44, new Color32(0x8A, 0x60, 0x38, 255), new Color32(0x62, 0x42, 0x28, 255), new Color32(0x3A, 0x2A, 0x22, 255), 38, 17);
            var area = new GameObject("Minesweeper.Board", typeof(RectTransform)).GetComponent<RectTransform>();
            area.SetParent(page, false); Place(area, areaX, areaY, boardW, boardH);
            // Sand under every square: it shows once a cover is gone.
            for (int i = 0; i < count; i++)
            {
                float sx = i % width * pitch, sy = i / width * pitch;
                var lip = Panel(area, MinesSandLip); Place(lip, sx, sy + 3, tile, tile); ReviewPlate(lip, MinesSandLip, tile * .16f); lip.GetComponent<Image>().raycastTarget = false;
                var sand = Panel(area, MinesSand); Place(sand, sx, sy, tile, tile - 3); ReviewPlate(sand, MinesSand, tile * .16f); sand.GetComponent<Image>().raycastTarget = false;
            }

            var covers = new Image[count]; var faces = new GameObject[count]; var cells = new Button[count];
            bool flagMode = false, busy = false, showMines = board.Lost && SaveStore.GetInt("minesweeper.resolved", 0) != 0;
            Func<int, Vector2> centre = i => new Vector2(i % width * pitch + tile / 2, i / width * pitch + tile / 2);
            Action<int> paint = i =>
            {
                var cover = covers[i];
                bool revealed = board.Revealed[i], mine = board.Mines[i];
                if (revealed && !mine)
                {
                    cover.enabled = false; MinesFlagMark(cover.transform, false, tile);
                    if (faces[i] == null) faces[i] = MinesDigit(cells[i].transform, board.AdjacentMines(i), tile);
                    return;
                }
                cover.enabled = true; cover.color = Color.white;
                if (revealed) { cover.sprite = Art.ReferenceIcon("TileMine"); cover.color = MinesExploded; MinesFlagMark(cover.transform, false, tile); }
                else if (board.Flags[i])
                {
                    cover.sprite = Art.ReferenceIcon("TileUnknown"); cover.color = MinesGrass; MinesFlagMark(cover.transform, true, tile);
                    if (showMines && !mine && cover.transform.Find("WrongFlag") == null)
                    {
                        var cross = new GameObject("WrongFlag", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                        cross.transform.SetParent(cover.transform, false); cross.sprite = Art.ReferenceIcon("Xcross"); cross.color = new Color32(41, 43, 46, 220);
                        cross.raycastTarget = false; cross.preserveAspect = true; Place(cross.rectTransform, tile * .2f, tile * .18f, tile * .6f, tile * .6f);
                    }
                }
                else
                {
                    cover.sprite = Art.ReferenceIcon(showMines && mine ? "TileMine" : "TileUnknown"); cover.color = showMines && mine ? Color.white : MinesGrass;
                    MinesFlagMark(cover.transform, false, tile);
                }
            };

            // Bottom row: mine counter, dig / flag switch, hint.
            float rowY = ReviewHeight - 176;
            var counter = HangPlate(page, MinesCounter, 36, rowY, 168, 112, 30); counter.name = "Minesweeper.MineCounter";
            MinesMineIcon(counter, 44, 56, 50, Color.white, MinesCounter);
            var countText = ReviewText(counter, "", 76, 0, 84, 112, 56, Color.white); countText.alignment = TextAnchor.MiddleCenter;
            Action updateCounter = () => { countText.text = (board.MineCount - board.FlagCount).ToString(); };
            updateCounter();
            HangPlate(page, PaperHair2, 252, rowY - 4, 272, 120, 40);
            Image digFill = null, flagFill = null, digIcon = null, flagIcon = null;
            Action paintMode = () =>
            {
                digFill.color = flagMode ? MinesModeIdle : MinesDigSelected; flagFill.color = flagMode ? MinesDigSelected : MinesModeIdle;
                if (digIcon != null) digIcon.color = flagMode ? PaperText : PaperOnAccent;
                if (flagIcon != null) flagIcon.color = flagMode ? PaperOnAccent : PaperText;
            };
            var dig = ReviewButton(page, "Minesweeper.Reveal", "", MinesDigSelected, () => { flagMode = false; paintMode(); }, 262, rowY + 6, 120, 100);
            var flag = ReviewButton(page, "Minesweeper.Mode", "", MinesModeIdle, () => { flagMode = true; paintMode(); }, 394, rowY + 6, 120, 100);
            digFill = dig.image; flagFill = flag.image;
            ReviewPlate(dig.GetComponent<RectTransform>(), MinesDigSelected, 30); ReviewPlate(flag.GetComponent<RectTransform>(), MinesModeIdle, 30);
            dig.transition = Selectable.Transition.None; flag.transition = Selectable.Transition.None;
            var digLabel = dig.GetComponentInChildren<Text>(); if (digLabel != null) Destroy(digLabel.gameObject);
            var flagLabel = flag.GetComponentInChildren<Text>(); if (flagLabel != null) Destroy(flagLabel.gameObject);
            digIcon = PzSpriteIcon(dig.transform, PzLineSprite("shovel"), 34, 24, 52, PaperOnAccent);
            flagIcon = PzSpriteIcon(flag.transform, PzLineSprite("flag"), 34, 24, 52, PaperText);
            paintMode();

            Action log = () =>
            {
                int open = 0; foreach (var r in board.Revealed) if (r) open++;
                Debug.Log("ReferenceMinesweeper tier=" + tier + " size=" + width + "x" + height + " mines=" + board.MineCount + " flags=" + board.FlagCount
                    + " revealed=" + open + " started=" + board.Started + " lost=" + board.Lost + " won=" + board.Won + " mode=" + (flagMode ? "flag" : "dig")
                    + " hints=" + SaveStore.GetInt("minesweeper.hints", 1) + " streak=" + Streak(id));
            };

            Action win = () =>
            {
                busy = true; SaveStore.SetInt("minesweeper.resolved", 1);
                AnalyticsWin(id);
                int now = Streak(id, true); RecordBest(id + ".streak", now, false);
                MinesCountSolvedForHintGift();
                int shownBest = Mathf.Max(now, Mathf.Max(0, Best(id + ".streak")));
                // Remaining mines are flagged (independent finish; the win is not recorded).
                for (int i = 0; i < count; i++)
                    if (board.Mines[i] && !board.Flags[i]) { covers[i].sprite = Art.ReferenceIcon("TileUnknown"); covers[i].color = MinesGrass; MinesFlagMark(covers[i].transform, true, tile); if (!MotionInstant) UiMotion.Pop(covers[i], i % 7 * .03f, .22f); }
                countText.text = "0";
                Play(Sfx.Good);
                if (MotionInstant) { pills[0].text = now.ToString(); pills[1].text = shownBest.ToString(); RefStreakWinOverlay(id, () => { newBoard(); AnalyticsNextLevel(id); }); return; }
                StartCoroutine(MinesWinSequence(pills, now, shownBest, shownBest > best, session, () => RefStreakWinOverlay(id, () => { newBoard(); AnalyticsNextLevel(id); })));
            };
            Action offerSaveMe = () =>
            {
                if (session != _screenSession) return;
                ShowLevelFailed(() =>
                {
                    // Offline Save Me: the mine that went off becomes a flag and play continues.
                    if (session != _screenSession || !board.Lost) return;
                    var state = board.Save(); int exploded = -1;
                    for (int i = 0; i < count; i++) if (state.revealed[i] && state.mines[i]) { state.revealed[i] = false; state.flags[i] = true; exploded = i; }
                    state.lost = false;
                    try { board.Restore(state); } catch (ArgumentException) { return; }
                    save(); busy = false;
                    if (exploded >= 0) { paint(exploded); if (!MotionInstant) UiMotion.Pop(covers[exploded], 0, .25f); }
                    updateCounter(); log();
                }, () =>
                {
                    if (session != _screenSession) return;
                    AnalyticsLoss(id);
                    SaveStore.SetInt("minesweeper.resolved", 1); SaveStore.Flush(); Streak(id, false);
                    showMines = true;
                    StartCoroutine(MinesCascade(board, covers, area, centre, tile, paint, pills, session));
                }, newBoard, ShowLauncher, MinesFinalDelay(board));
            };

            // APK needToUnflagToast: every hidden square carries a flag but the
            // board is not cleared, so some flags must be wrong.
            Action checkFlags = () =>
            {
                if (board.Lost || board.Won || !board.Started) return;
                int hidden = 0, unflagged = 0;
                for (int i = 0; i < count; i++) if (!board.Revealed[i]) { hidden++; if (!board.Flags[i]) unflagged++; }
                int left = hidden - board.MineCount;
                if (unflagged != 0 || left <= 0) return;
                MinesToast(page, left == 1
                    ? "There is still one tile remaining to be cleared, so one of your flags must be on a tile that isn't a mine!\nTry to work out which flag is wrong and remove it (e.g. by long-pressing it)!"
                    : "There are still " + left + " tiles remaining to be cleared, so some of your flags must be on tiles without mines!\nTry to work out which flags are wrong and remove them (e.g. by long-pressing on them)!");
            };

            Action<int, bool> open = null;
            open = (index, viaHint) =>
            {
                if (session != _screenSession || busy || board.Lost || board.Won || _root.Find("Shell.LevelFailed") != null) return;
                var before = (bool[])board.Revealed.Clone();
                bool changed;
                try
                {
                    if (!viaHint && flagMode && !board.Revealed[index])
                    {
                        if (!board.ToggleFlag(index)) return;
                        save(); Play(Sfx.Flip); paint(index); updateCounter();
                        if (!MotionInstant) UiMotion.Pop(covers[index], 0, .2f);
                        checkFlags(); log(); return;
                    }
                    if (!viaHint && !board.Revealed[index] && board.Flags[index])
                    {
                        // APK cantTapFlagToast.
                        MinesToast(page, "You can't dig a flagged square!\nTo remove the flag, hold your finger on the square, or tap the flag button to switch to flagging.");
                        return;
                    }
                    changed = board.Revealed[index] ? board.Chord(index) : !board.Flags[index] && board.Reveal(index);
                }
                catch (InvalidOperationException error) { ShellToast(page, error.Message, null, 2.5f); return; }
                if (!changed) return;
                save();
                var opened = new List<int>(); int exploded = -1;
                for (int i = 0; i < count; i++)
                {
                    if (!board.Revealed[i] || before[i]) continue;
                    if (board.Mines[i]) exploded = i; else opened.Add(i);
                }
                int ox = index % width, oy = index / width;
                opened.Sort((a, b) => Mathf.Max(Mathf.Abs(a % width - ox), Mathf.Abs(a / width - oy)).CompareTo(Mathf.Max(Mathf.Abs(b % width - ox), Mathf.Abs(b / width - oy))));
                if (MotionInstant) foreach (int i in opened) paint(i);
                else StartCoroutine(MinesWave(opened, ox, oy, width, area, centre, tile, paint, session));
                if (opened.Count > 0 && exploded < 0) Play(Sfx.Pop);
                if (exploded >= 0)
                {
                    busy = true; paint(exploded); Play(Sfx.Bad); Haptic(60);
                    if (!MotionInstant) MinesExplosion(area, centre(exploded), tile, 5, 1f);
                    StartCoroutine(ResultAfter(session, MotionInstant ? 0 : .6f, offerSaveMe));
                }
                else if (board.Won) win();
                else checkFlags();
                log();
            };

            for (int i = 0; i < count; i++)
            {
                int index = i;
                LongPress hold = null;
                var cell = ReviewButton(area, "Minesweeper.Cell." + i, "", new Color(1, 1, 1, 0), () => { if (hold == null || !hold.TakeConsumed()) open(index, false); },
                    i % width * pitch, i / width * pitch, tile, tile);
                cell.transition = Selectable.Transition.None;
                hold = cell.gameObject.AddComponent<LongPress>();
                hold.OnHold = () =>
                {
                    if (session != _screenSession || busy || board.Lost || board.Won || board.Revealed[index] || !board.ToggleFlag(index)) return;
                    save(); Play(Sfx.Flip); Haptic(25); paint(index); updateCounter();
                    if (!MotionInstant) UiMotion.Pop(covers[index], 0, .2f);
                    checkFlags();
                };
                var cover = new GameObject("Tile", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                cover.transform.SetParent(cell.transform, false); cover.raycastTarget = false; Stretch(cover.rectTransform);
                covers[i] = cover; cells[i] = cell;
                paint(i);
            }

            // Hint: the count carries over between boards; at 0 the original
            // offers a rewarded video: free hints first, then a rewarded ad in
            // AdMob builds (granted directly where there are no ads).
            ShellPowerButton hint = null;
            int hintsLeft = Mathf.Max(0, SaveStore.GetInt("minesweeper.hints", 1));
            hint = PzTool(page, "Minesweeper.Hint", "Bulb", null, 556, rowY + 4, () =>
            {
                int left = Mathf.Max(0, SaveStore.GetInt("minesweeper.hints", 1));
                if (session != _screenSession || busy || board.Lost || board.Won) return;
                if (!board.Started)
                {
                    // APK firstMoveHintToast; no hint is spent.
                    MinesToast(page, "You don't need a hint for the first move - just tap any square on the board to start!");
                    return;
                }
                bool isMine;
                int cell = board.FindLogicalHint(out isMine);
                if (cell < 0) { cell = board.FindSafeHint(); isMine = false; }
                if (cell < 0) return;
                WithRewardedAd(left <= 0, () =>
                {
                    if (busy || board.Lost || board.Won) return;
                    AnalyticsHint(id);
                    if (left > 0)
                    {
                        SaveStore.SetInt("minesweeper.hints", left - 1);
                        if (hint.BadgeText != null) hint.BadgeText.text = (left - 1).ToString();
                        if (left - 1 <= 0) { AuditVideoBadge(hint, 100, "Minesweeper.Hint"); MarkRewardedButton(hint.Button.gameObject); }
                    }
                    Debug.Log("ReferenceMinesweeper hint cell=" + cell + " move=" + (isMine ? "flag" : "dig") + " left=" + Mathf.Max(0, left - 1));
                    if (isMine)
                    {
                        if (!board.Flags[cell] && board.ToggleFlag(cell)) { save(); Play(Sfx.Flip); paint(cell); updateCounter(); checkFlags(); log(); }
                    }
                    else
                    {
                        if (board.Flags[cell]) { board.ToggleFlag(cell); paint(cell); updateCounter(); }
                        open(cell, true);
                    }
                    if (!MotionInstant && cells[cell] != null) UiMotion.Pulse(cells[cell]);
                });
            }, ShellBadge.Count, hintsLeft);
            if (hintsLeft <= 0) { AuditVideoBadge(hint, 100, "Minesweeper.Hint"); MarkRewardedButton(hint.Button.gameObject); }
            if (board.Lost) hint.SetActive(false);

            log();
            if (board.Lost && !showMines) { busy = true; StartCoroutine(ResultAfter(session, MotionInstant ? 0 : .3f, offerSaveMe)); }
        }

        // One APK in-game tip at a time (shared toast box with the bulb badge).
        private void MinesToast(RectTransform page, string text)
        {
            var old = page.Find("Shell.Toast"); if (old != null) Destroy(old.gameObject);
            ShellToast(page, text, null, 3f);
            Debug.Log("ReferenceMinesweeper toast=" + text.Split('\n')[0]);
        }

        // APK extraHintEveryInitial 4 / extraHintEveryMax 5 with the state
        // field numSolvedSinceLastHintGift: a hint is gifted after 4 solved
        // boards, then the interval grows to 5 (inferred from the names).
        private void MinesCountSolvedForHintGift()
        {
            int every = Mathf.Clamp(SaveStore.GetInt(MinesGiftEveryKey, 4), 4, 5);
            int solved = SaveStore.GetInt(MinesSolvedSinceGiftKey, 0) + 1;
            if (solved >= every)
            {
                solved = 0;
                SaveStore.SetInt("minesweeper.hints", Mathf.Max(0, SaveStore.GetInt("minesweeper.hints", 1)) + 1);
                SaveStore.SetInt(MinesGiftEveryKey, Mathf.Min(5, every + 1));
                Debug.Log("ReferenceMinesweeper hint gift hints=" + SaveStore.GetInt("minesweeper.hints", 1));
            }
            SaveStore.SetInt(MinesSolvedSinceGiftKey, solved);
        }

        private GameObject MinesDigit(Transform cell, int value, float tile)
        {
            if (value <= 0) return new GameObject("Empty", typeof(RectTransform));
            Color tint = value == 1 ? (Color)new Color32(0x2F, 0x6E, 0xA8, 255) : value == 2 ? (Color)new Color32(0x2B, 0x7A, 0x55, 255) :
                value == 3 ? (Color)new Color32(0xC0, 0x40, 0x5A, 255) : MinesDigitColors[Mathf.Clamp(value - 4, 0, MinesDigitColors.Length - 1)];
            var text = ReviewText(cell, value.ToString(), 0, -tile * .04f, tile, tile, Mathf.RoundToInt(tile * .66f), tint);
            text.alignment = TextAnchor.MiddleCenter;
            return text.gameObject;
        }

        // Flag drawn over a grass cover (decoration only; the cover itself keeps its sprite and input).
        private static void MinesFlagMark(Transform cover, bool on, float tile)
        {
            var mark = cover.Find("FlagMark");
            if (mark == null)
            {
                if (!on) return;
                var sprite = Art.ReferenceIcon("Flag"); if (sprite == null) return;
                var image = new GameObject("FlagMark", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                image.transform.SetParent(cover, false); image.sprite = sprite; image.preserveAspect = true; image.raycastTarget = false;
                Place(image.rectTransform, tile * .2f, tile * .14f, tile * .6f, tile * .66f);
                return;
            }
            mark.gameObject.SetActive(on);
        }

        private static RectTransform MinesIcon(Transform parent, string icon, float cx, float cy, float w, float h)
        {
            var sprite = Art.ReferenceIcon(icon); if (sprite == null) return null;
            var image = new GameObject("Icon." + icon, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            image.transform.SetParent(parent, false); image.sprite = sprite; image.preserveAspect = true; image.raycastTarget = false;
            PlaceCentered(image.rectTransform, cx - w / 2, cy - h / 2, w, h);
            return image.rectTransform;
        }

        // Dark spiked mine for the counter pill (drawn; the APK has it only inside TileMine).
        private static void MinesMineIcon(Transform parent, float cx, float cy, float size, Color color, Color? shineColor = null)
        {
            var root = new GameObject("MineIcon", typeof(RectTransform)).GetComponent<RectTransform>();
            root.SetParent(parent, false); PlaceCentered(root, cx - size / 2, cy - size / 2, size, size);
            for (int i = 0; i < 4; i++)
            {
                var spike = Panel(root, color); spike.GetComponent<Image>().raycastTarget = false;
                PlaceCentered(spike, size / 2 - size * .07f, 0, size * .14f, size); spike.localRotation = Quaternion.Euler(0, 0, i * 45);
            }
            var body = Panel(root, color); body.GetComponent<Image>().sprite = ReviewDisc(); body.GetComponent<Image>().raycastTarget = false;
            PlaceCentered(body, size * .14f, size * .14f, size * .72f, size * .72f);
            var shine = Panel(root, shineColor ?? new Color(1, 1, 1, .85f)); shine.GetComponent<Image>().sprite = ReviewDisc(); shine.GetComponent<Image>().raycastTarget = false;
            PlaceCentered(shine, size * .3f, size * .3f, size * .13f, size * .13f);
        }

        // Ring-by-ring opening (0.04 s per ring); each tile crumbles into white
        // bits that drop and fade over about 0.45 s. Numbers show at once.
        private IEnumerator MinesWave(List<int> opened, int ox, int oy, int width, RectTransform area, Func<int, Vector2> centre, float tile, Action<int> paint, int session)
        {
            var random = new System.Random(opened.Count * 131 + ox * 7 + oy);
            float time = 0; int done = 0;
            while (done < opened.Count)
            {
                if (session != _screenSession) yield break;
                while (done < opened.Count)
                {
                    int i = opened[done];
                    int ring = Mathf.Max(Mathf.Abs(i % width - ox), Mathf.Abs(i / width - oy));
                    if (ring * .04f > time) break; // APK floodDelayStep 0.04 (recorded 0.04-0.05 per ring)
                    paint(i); done++;
                    Vector2 c = centre(i);
                    int bits = opened.Count > 40 ? 4 : 7;
                    for (int b = 0; b < bits; b++)
                    {
                        float size = tile * (.06f + (float)random.NextDouble() * .07f);
                        var bit = NutsFxImage(area, null, Color.white, c.x + ((float)random.NextDouble() - .5f) * tile * .8f, c.y + ((float)random.NextDouble() - .5f) * tile * .8f, size, size);
                        bit.localRotation = Quaternion.Euler(0, 0, (float)random.NextDouble() * 90);
                        var fx = bit.gameObject.AddComponent<NutsFxParticle>();
                        fx.Velocity = new Vector2(((float)random.NextDouble() - .5f) * 90, 30 + (float)random.NextDouble() * 90);
                        fx.Gravity = 700; fx.Spin = ((float)random.NextDouble() - .5f) * 400; fx.Life = .4f + (float)random.NextDouble() * .1f; fx.FadeIn = .01f; fx.FadeOut = .3f;
                    }
                }
                time += Time.unscaledDeltaTime;
                yield return null;
            }
        }

        // Black triangular shards burst out to about 80 px and fade (0.22 s); a
        // grey smoke puff stays to about 0.6 s.
        private void MinesExplosion(RectTransform area, Vector2 c, float tile, int shards, float strength)
        {
            var random = new System.Random((int)(c.x * 13 + c.y * 7));
            var shard = Art.ReferenceIcon("Impatto");
            float k = tile / 73f * strength;
            for (int s = 0; s < shards; s++)
            {
                float angle = (s + (float)random.NextDouble() * .5f) * Mathf.PI * 2 / shards;
                var dir = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                var piece = NutsFxImage(area, shard, new Color32(20, 20, 22, 255), c.x + dir.x * 14 * k, c.y - dir.y * 14 * k, 16 * k, 34 * k);
                // Impatto points down; turn its wide end outward (tip toward the mine).
                piece.localRotation = Quaternion.Euler(0, 0, angle * Mathf.Rad2Deg - 90);
                var fx = piece.gameObject.AddComponent<NutsFxParticle>();
                fx.Velocity = dir * 300 * k; fx.Life = .24f; fx.FadeIn = .01f; fx.FadeOut = .2f;
            }
            for (int s = 0; s < 3; s++)
            {
                float size = (50 + (float)random.NextDouble() * 24) * k;
                var puff = NutsFxImage(area, ReviewDisc(), new Color(.62f, .62f, .64f, 1), c.x + ((float)random.NextDouble() - .5f) * 30 * k, c.y + ((float)random.NextDouble() - .5f) * 30 * k, size, size);
                var fx = puff.gameObject.AddComponent<NutsFxParticle>();
                fx.StartAlpha = .45f; fx.Grow = .7f; fx.Life = .6f; fx.Delay = .05f; fx.FadeIn = .06f; fx.FadeOut = .4f;
            }
        }

        // After NO THANKS every remaining mine appears one by one (pale pink with a
        // small burst). Re-measured 2026-11-27: exploded mine flashes at +0.24 s,
        // first new mine at +0.405 s, then one every ~0.05-0.13 s in random order
        // (15 mines over ~1.9 s), and LEVEL FAILED fades in ~1.0 s after the
        // last one (+3.28 s). The cascade used to be squeezed into 0.8 s because
        // the final screen came at the default 1.2 s; MinesFinalDelay now waits.
        private IEnumerator MinesCascade(MinesweeperBoard board, Image[] covers, RectTransform area, Func<int, Vector2> centre, float tile, Action<int> paint, Text[] pills, int session)
        {
            var hidden = new List<int>();
            for (int i = 0; i < board.Mines.Length; i++) if (board.Mines[i] && !board.Revealed[i] && !board.Flags[i]) hidden.Add(i);
            var random = new System.Random(board.Seed);
            for (int i = hidden.Count - 1; i > 0; i--) { int j = random.Next(i + 1); int t = hidden[i]; hidden[i] = hidden[j]; hidden[j] = t; }
            if (MotionInstant)
            {
                for (int i = 0; i < covers.Length; i++) paint(i);
                pills[0].text = "0";
                yield break;
            }
            yield return Wait(.24f);
            for (int i = 0; i < covers.Length; i++) if (board.Revealed[i] && board.Mines[i]) UiMotion.Pulse(covers[i]);
            yield return Wait(.165f);
            var steps = MinesCascadeSteps(board.Seed, hidden.Count);
            for (int k = 0; k < hidden.Count; k++)
            {
                if (session != _screenSession) yield break;
                int i = hidden[k];
                paint(i); MinesExplosion(area, centre(i), tile, 3, .6f);
                if (k < steps.Length) yield return Wait(steps[k]);
            }
            if (session != _screenSession) yield break;
            for (int i = 0; i < covers.Length; i++) if (board.Flags[i]) paint(i);
            pills[0].text = "0";
        }

        // Gaps between cascade reveals (recorded 0.05-0.13 s), deterministic per board.
        private static float[] MinesCascadeSteps(int seed, int mines)
        {
            var random = new System.Random(seed * 31 + 7);
            var steps = new float[Mathf.Max(0, mines - 1)];
            for (int k = 0; k < steps.Length; k++) steps[k] = .06f + (float)random.NextDouble() * .08f;
            return steps;
        }

        // NO THANKS -> LEVEL FAILED: flash 0.24 + first mine 0.165 + gaps + 1.0 s hold.
        private static float MinesFinalDelay(MinesweeperBoard board)
        {
            int hidden = 0;
            for (int i = 0; i < board.Mines.Length; i++) if (board.Mines[i] && !board.Revealed[i] && !board.Flags[i]) hidden++;
            float total = .405f + 1f;
            foreach (float step in MinesCascadeSteps(board.Seed, hidden)) total += step;
            return total;
        }

        private IEnumerator MinesWinSequence(Text[] pills, int streak, int best, bool record, int session, Action overlay)
        {
            yield return Wait(1.18f);
            if (session != _screenSession) yield break;
            pills[0].text = streak.ToString(); pills[1].text = best.ToString();
            if (record) UiMotion.Pulse(pills[1].transform.parent);
            yield return Wait(1.02f);
            if (session == _screenSession) overlay();
        }
    }
}
