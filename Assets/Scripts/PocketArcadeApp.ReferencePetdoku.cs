using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace PocketArcade
{
    // Petdoku presentation following the user's recording
    // Screen_Recording_20261124_151829 (Medium Level 1; measured spec in
    // UIReview/specs-20261124/154_QUEENS.md). Light page with floating header
    // buttons, a pet counter and hearts, three rule cards with mini diagrams,
    // separate flat region tiles that enter in a diagonal wave, a two-stroke X
    // with a tile flash, and the dimmed hint modal with APPLY. The cat, X,
    // hearts and every effect are independently drawn; no original art is used.
    // Audit 2026-11-25 (UIReview/audit-20261125/154_QUEENS.md): single tap
    // crosses/uncrosses, double-tap places a cat (APK strings), out of hearts
    // uses the shared Level Failed flow, level complete waits 1.0 s (APK).
    public sealed partial class PocketArcadeApp
    {
        private PetdokuRefBoard _petdokuRef;
        private const string PetdokuSaveKey = "petdoku.v2";
        private static Color PetPage { get { return PaperPage; } }
        private static Color PetHeart { get { return PaperAccent; } }
        private static readonly Color PetHeartLost = new Color(0, 0, 0, 0);
        private static Color PetRuleText { get { return PaperText2; } }
        private static Color PetModalText { get { return PaperText; } }
        private static readonly Color PetHighlight = Grape.C(0xE98A9B);
        private static Color PetApply { get { return PaperAccent; } }
        private static Color PetApplyLip { get { var c = PaperAccent; return new Color(c.r * .7f, c.g * .7f, c.b * .7f, 1f); } }
        // Cat ink (outline, eyes, whiskers) and X ink stay the same in dark mode: the tiles keep their colours.
        private static readonly Color32 PetInk = new Color32(43, 27, 46, 255);
        // Region colours (muted-bright paper palette); index = the game's region number.
        private static readonly Color[] PetRegionColors = {
            Grape.C(0x8FC9A4), Grape.C(0xE98A9B), Grape.C(0x8DB4DC), Grape.C(0xF2CB62), Grape.C(0xB9A6D8),
            Grape.C(0xEBA46A), Grape.C(0x6DC1B4), Grape.C(0xEBD9B4), Grape.C(0xC5D86D), Grape.C(0xCF9FBF)
        };

        private PetdokuRefBoard CreatePetdokuRef(int level, int tier)
        {
            return PetdokuRefBoard.Create(tier, level, LevelSeed("154_QUEENS", level) + tier * 101);
        }

        private void ShowReferencePetdoku()
        {
            int session = ++_screenSession;
            const string id = "154_QUEENS";
            int tier = Mathf.Clamp(ReferenceDifficultyFor(id), 0, 4);
            int level = Level(id);
            if (_petdokuRef == null || _petdokuRef.Tier != tier || _petdokuRef.Level != level)
            {
                _petdokuRef = null;
                var saved = SaveStore.Load<PetdokuRefSave>(PetdokuSaveKey);
                if (saved != null)
                {
                    try { var restored = PetdokuRefBoard.FromSave(saved); if (restored.Tier == tier && restored.Level == level) _petdokuRef = restored; }
                    catch (ArgumentException) { }
                }
                if (_petdokuRef == null) _petdokuRef = CreatePetdokuRef(level, tier);
            }
            var board = _petdokuRef;
            int n = board.Size, cells = board.Cells;
            bool finished = false, modalOpen = false;
            Action save = () => SaveStore.Write(PetdokuSaveKey, board.Save());
            Action retry = () => { board.Restart(); save(); ShowReferencePetdoku(); };
            Action nextLevel = () =>
            {
                int next = Level(id) + 1; SetLevel(id, next);
                _petdokuRef = CreatePetdokuRef(next, tier); SaveStore.Write(PetdokuSaveKey, _petdokuRef.Save());
                ShowReferencePetdoku();
            };

            // ---- Header: paper page, back and restart line icons, tier over "Level N" ----
            var page = NumGamePage("Reference.Petdoku");
            _back = () => BackToLobby(id);
            NumGameHeaderButtons(page, "Petdoku.Back", () => BackToLobby(id), "Petdoku.Restart",
                () => { if (!finished && !modalOpen) Confirm("Restart level?", "Clear your cats and X marks? Given cats stay.", () => { retry(); AnalyticsRestart(id); }); });
            var tierText = ReviewText(page, SortDifficultyNames[tier], 160, 70, 400, 34, 28, PaperText2, false);
            tierText.alignment = TextAnchor.MiddleCenter; tierText.raycastTarget = false;
            var levelText = ReviewText(page, "Level " + level, 160, 100, 400, 62, 54, PaperText);
            levelText.alignment = TextAnchor.MiddleCenter; levelText.raycastTarget = false;

            // ---- Counters: cat counter and hearts on paper plates ----
            PaperGameStatPlate(page, 165, 175, 176, 62);
            PetdokuCat(page, 207, 206, 56, 50);
            var countText = ReviewText(page, "", 238, 175, 100, 62, 44, PaperText);
            countText.alignment = TextAnchor.MiddleCenter; countText.supportRichText = true; countText.name = "Petdoku.Count";
            countText.raycastTarget = false;
            int lifeSlots = PetdokuRefBoard.MaxLives;
            float heartPlateW = 46f * lifeSlots + 46f;
            PaperGameStatPlate(page, 463 - heartPlateW / 2, 175, heartPlateW, 62);
            var hearts = new PointerHeartGraphic[lifeSlots];
            var heartLines = new Image[lifeSlots];
            for (int k = 0; k < hearts.Length; k++)
            {
                float hx = 463 + (k - (lifeSlots - 1) / 2f) * 46f;
                heartLines[k] = PaperIcon(page, "PaperHeart", hx - 18, 206 - 18, 36, PaperAccent);
                var heart = new GameObject("Petdoku.Heart." + k, typeof(RectTransform), typeof(CanvasRenderer), typeof(PointerHeartGraphic)).GetComponent<PointerHeartGraphic>();
                heart.transform.SetParent(page, false); heart.raycastTarget = false;
                PlaceCentered(heart.rectTransform, hx - 18, 206 - 18, 36, 36);
                hearts[k] = heart;
            }

            // ---- Rule legend: three paper cards with 3 x 3 mini diagrams ----
            string[] patterns = { "XX.XC....", ".X.XCX.X.", "XXXXCXXXX" };
            string[] rules = { "1 Cat per\ncolor", "1 Cat per\ncolumn\nand row", "Cats\ncannot\ntouch" };
            float[] cardX = { 33, 258, 481 };
            Color miniOn = PetRegionColors[1], miniOff = ReferenceDarkMode ? Grape.C(0x4A4048) : Grape.C(0xE8DDDF);
            for (int k = 0; k < 3; k++)
            {
                var card = PaperCard(page, cardX[k], 258, 206, 113, 18); card.name = "Petdoku.Rule." + k;
                card.GetComponent<Image>().raycastTarget = false;
                for (int m = 0; m < 9; m++)
                {
                    char kind = patterns[k][m];
                    Color miniColor = kind == 'X' ? miniOn : (kind == 'C' ? PaperSurface : miniOff);
                    var mini = Panel(card, miniColor);
                    Place(mini, 15 + m % 3 * 19.5f, 28 + m / 3 * 19.5f, 17, 17); ReviewPlate(mini, miniColor, 4);
                    mini.GetComponent<Image>().raycastTarget = false;
                    if (kind == 'C')
                    {
                        PaperDisc(mini, 3, 3, 11, PaperText);
                        PaperDisc(mini, 5.5f, 5.5f, 6, PaperSurface);
                    }
                }
                var label = ReviewText(card, rules[k], 82, 0, 120, 113, 21, PetRuleText, false);
                label.alignment = TextAnchor.MiddleLeft; label.lineSpacing = .92f; label.horizontalOverflow = HorizontalWrapMode.Overflow;
                label.raycastTarget = false;
            }

            // ---- Board geometry: tiles of one size with an even gap (pitch drives drawing and hit-testing) ----
            float toolY = ReviewHeight - 200;
            float controlsY = ReviewHeight - 274;
            const float cardPad = 14;
            float cardTop = 392, cardBottom = toolY - 22;
            float boardW = Mathf.Clamp(cardBottom - cardTop - cardPad * 2, 220, 626);
            float boardX = (720 - boardW) / 2, boardY = cardTop + cardPad;
            const float gapRatio = 4f / 45f;
            float tile = boardW / (n + (n - 1) * gapRatio), gap = tile * gapRatio, pitch = tile + gap;
            PaperCard(page, boardX - cardPad, boardY - cardPad, boardW + cardPad * 2, boardW + cardPad * 2, 28).GetComponent<Image>().raycastTarget = false;
            var area = Panel(page, new Color(1, 1, 1, 0)); area.name = "Petdoku.Board";
            Place(area, boardX, boardY, boardW, boardW);
            area.GetComponent<Image>().raycastTarget = true;

            var tiles = new RectTransform[cells];
            var crosses = new PetdokuCrossGraphic[cells];
            var cats = new PetdokuCatGraphic[cells];
            var busy = new bool[cells];
            var version = new int[cells];
            Action<int> tap = null;
            float lipH = Mathf.Max(2f, tile * .06f), tileRadius = tile * 8f / 45f;
            for (int i = 0; i < cells; i++)
            {
                int r = i / n, c = i % n, captured = i;
                var go = new GameObject("Petdoku.Cell." + i, typeof(RectTransform), typeof(Image), typeof(Button));
                go.transform.SetParent(area, false);
                var rect = (RectTransform)go.transform;
                PlaceCentered(rect, c * pitch, r * pitch, tile, tile);
                Color face = PetRegionColors[board.Region(i) % PetRegionColors.Length];
                Color lip = new Color(face.r * .80f, face.g * .80f, face.b * .80f, 1f);
                ReviewPlate(rect, lip, tileRadius);
                var top = Panel(rect, face); Place(top, 0, 0, tile, tile - lipH); ReviewPlate(top, face, tileRadius);
                top.GetComponent<Image>().raycastTarget = false;
                var shine = Panel(top, new Color(1, 1, 1, .20f)); Place(shine, tile * .08f, tile * .05f, tile * .84f, (tile - lipH) * .30f);
                ReviewPlate(shine, new Color(1, 1, 1, .20f), tileRadius * .7f); shine.GetComponent<Image>().raycastTarget = false;
                var button = go.GetComponent<Button>();
                button.targetGraphic = go.GetComponent<Image>(); button.transition = Selectable.Transition.None;
                var navigation = button.navigation; navigation.mode = Navigation.Mode.None; button.navigation = navigation;
                button.onClick.AddListener(() => tap(captured));
                tiles[i] = rect;
                var cross = PetdokuCross(rect); cross.name = "Petdoku.X." + i;
                cross.Span = .5f; cross.Thickness = .085f;
                cross.color = Color.Lerp(face, (Color)PetInk, .55f);
                crosses[i] = cross;
            }
            var catLayer = new GameObject("Petdoku.Cats", typeof(RectTransform)).GetComponent<RectTransform>();
            catLayer.SetParent(area, false); Place(catLayer, 0, 0, boardW, boardW);
            float catW = tile * 1.07f, catH = tile * .92f;
            Func<int, PetdokuCatGraphic> ensureCat = i =>
            {
                if (cats[i] != null) return cats[i];
                var cat = PetdokuCat(catLayer, i % n * pitch + tile / 2, i / n * pitch + tile / 2, catW, catH);
                cat.name = "Petdoku.Cat." + i; cats[i] = cat;
                return cat;
            };
            Action<int> showInstant = i =>
            {
                version[i]++;
                int mark = board.Mark(i);
                crosses[i].P1 = crosses[i].P2 = mark == PetdokuRefBoard.Cross ? 1 : 0;
                crosses[i].transform.localScale = Vector3.one; crosses[i].SetVerticesDirty();
                if (mark == PetdokuRefBoard.Cat) { var cat = ensureCat(i); cat.gameObject.SetActive(true); cat.transform.localScale = Vector3.one; cat.color = Color.white; }
                else if (cats[i] != null) cats[i].gameObject.SetActive(false);
            };
            for (int i = 0; i < cells; i++) showInstant(i);

            // ---- Bottom tools: bold paper Undo / Hint with the hint count dot ----
            Action undo = null; Action openHint = null;
            var undoView = NumGameTool(page, "Petdoku.Undo", "Undo", "Undo", 220, toolY, () => undo());
            var hintView = NumGameTool(page, "Petdoku.Hint", "Bulb", "Hint", 396, toolY, () => openHint());
            RectTransform freeBadge, moreBadge; Text freeCount;
            NumGameCountDot(hintView.Button.transform, 1, 104, out freeBadge, out freeCount); freeBadge.name = "Petdoku.HintBadge";
            NumGameVideoDot(hintView.Button.transform, 104, out moreBadge); moreBadge.name = "Petdoku.HintMore";

            Action updateHud = () =>
            {
                countText.text = board.CatsPlaced + "/" + n;
                for (int k = 0; k < hearts.Length; k++) { hearts[k].color = k < board.Lives ? PetHeart : PetHeartLost; heartLines[k].gameObject.SetActive(k >= board.Lives); }
                freeCount.text = board.Hints.ToString();
                freeBadge.gameObject.SetActive(board.Hints > 0);
                moreBadge.gameObject.SetActive(board.Hints <= 0);
            };
            Action log = () =>
            {
                var marks = new System.Text.StringBuilder(cells);
                for (int i = 0; i < cells; i++) marks.Append(board.Mark(i));
                var solution = new System.Text.StringBuilder();
                for (int row = 0; row < n; row++) { if (row > 0) solution.Append(','); solution.Append(row * n + board.SolutionColumn(row)); }
                Debug.Log("ReferencePetdoku level=" + level + " tier=" + tier + " size=" + n + " cats=" + board.CatsPlaced + "/" + n + " lives=" + board.Lives
                    + " hints=" + board.Hints + " solved=" + board.IsSolved + " marks=" + marks + " solution=" + solution
                    + " board=" + Mathf.RoundToInt(boardX) + "," + Mathf.RoundToInt(boardY) + "," + Mathf.RoundToInt(boardW) + " pitch=" + pitch.ToString("0.0"));
            };
            updateHud();

            Func<int, int, Func<bool>> aliveFor = (i, v) => () => session == _screenSession && version[i] == v;
            Action<int> drawCross = i =>
            {
                showInstant(i);
                if (MotionInstant) return;
                int v = version[i];
                StartCoroutine(PetdokuDrawCross(aliveFor(i, v), crosses[i], tiles[i], tile));
            };
            Action<int> popCat = i =>
            {
                showInstant(i);
                crosses[i].P1 = crosses[i].P2 = 0; crosses[i].SetVerticesDirty();
                if (MotionInstant) return;
                var cat = cats[i].transform; cat.localScale = Vector3.zero;
                StartCoroutine(PetdokuTween(aliveFor(i, version[i]), 0, .26f, t =>
                {
                    float s = t < .6f ? Mathf.Lerp(0, 1.12f, 1 - (1 - t / .6f) * (1 - t / .6f)) : Mathf.Lerp(1.12f, 1, (t - .6f) / .4f);
                    if (cat != null) cat.localScale = Vector3.one * s;
                }));
            };
            Action checkEnd = () =>
            {
                if (finished) return;
                if (board.IsSolved)
                {
                    finished = true; Play(Sfx.Good);
                    AnalyticsWin(id);
                    if (!MotionInstant)
                        for (int row = 0; row < n; row++)
                        {
                            int cell = row * n + board.SolutionColumn(row);
                            if (cats[cell] != null) UiMotion.Pulse(cats[cell], .15f + row * .07f);
                        }
                    // APK QueensController.levelCompleteDelaySeconds = 1.0.
                    StartCoroutine(ResultAfter(session, MotionInstant ? .2f : 1f, () => ShowResult(true, "Level " + level + " clear!", "Every cat found its place.",
                        new[] { new Stat("Hearts left", board.Lives + " / " + PetdokuRefBoard.MaxLives) }, "NEXT LEVEL", nextLevel)));
                }
                else if (board.IsFailed)
                {
                    // Out of hearts: the shared recorded failure flow (Level
                    // Failed -> SAVE ME / NO THANKS -> LEVEL FAILED), as for the
                    // other heart games of the original shell.
                    finished = true;
                    StartCoroutine(ResultAfter(session, MotionInstant ? 0 : .55f, () => ShowLevelFailed(
                        () =>
                        {
                            // SAVE ME (offline: no ad): one heart back, board kept.
                            if (session != _screenSession) return;
                            board.Revive(); save(); finished = false; updateHud(); log();
                        },
                        () =>
                        {
                            // NO THANKS: the level resets behind the final screen.
                            StartCoroutine(ResultAfter(session, MotionInstant ? 0 : .29f, () =>
                            {
                                board.Restart(); save();
                                for (int i = 0; i < cells; i++) if (!busy[i]) showInstant(i);
                                updateHud(); log();
                            }));
                        },
                        () => { board.Restart(); save(); ShowReferencePetdoku(); },
                        () => BackToLobby(id))));
                }
            };

            // Original input (APK QueensLocalization2 / settings "Placement
            // Mode: Double tap"): a single tap crosses a square out or clears
            // it, a double-tap places a cat. Two taps on the same square within
            // the window count as a double-tap.
            const float doubleTapWindow = .35f;
            int lastTapCell = -1; float lastTapTime = -10f; bool toldDoubleTap = false;
            tap = i =>
            {
                if (session != _screenSession || finished || modalOpen || busy[i]) return;
                float now = Time.unscaledTime;
                bool doubleTap = i == lastTapCell && now - lastTapTime <= doubleTapWindow;
                lastTapCell = doubleTap ? -1 : i; lastTapTime = now;
                int result = doubleTap ? board.PlaceCat(i) : board.ToggleCross(i);
                if (result == PetdokuRefBoard.TapNone) return; // the given cat is inert (recorded)
                save();
                if (result == PetdokuRefBoard.TapUncrossed)
                {
                    // Uncross: the X shrinks away (same as the recorded hint
                    // removal, ~0.09 s). Unrecorded for a tap.
                    Play(Sfx.Tap);
                    var cross = crosses[i];
                    version[i]++;
                    int v = version[i];
                    if (MotionInstant) showInstant(i);
                    else StartCoroutine(PetdokuTween(aliveFor(i, v), 0, .09f, t => { if (cross != null) cross.transform.localScale = Vector3.one * (1 - t); },
                        () => showInstant(i)));
                    // APK text WrongInputDoubleTap; shown once per visit when a
                    // crossed square is tapped again (trigger inferred).
                    if (!toldDoubleTap && !MotionInstant)
                    {
                        int captured = i;
                        StartCoroutine(ResultAfter(session, doubleTapWindow + .05f, () =>
                        {
                            if (toldDoubleTap || finished || modalOpen || board.Mark(captured) != PetdokuRefBoard.Empty) return;
                            toldDoubleTap = true;
                            ShellToast(page, "Double-tap a square to place a cat.", "Double-tap", 1.6f);
                        }));
                    }
                }
                else if (result == PetdokuRefBoard.TapCrossed) { Play(Sfx.Tap); drawCross(i); }
                else if (result == PetdokuRefBoard.TapCatPlaced) { Play(Sfx.Place); popCat(i); }
                else if (result == PetdokuRefBoard.TapCleared)
                {
                    Play(Sfx.Tap);
                    var leaving = cats[i];
                    showInstant(i);
                    if (!MotionInstant && leaving != null)
                    {
                        leaving.gameObject.SetActive(true);
                        StartCoroutine(PetdokuTween(aliveFor(i, version[i]), 0, .12f, t => { if (leaving != null) leaving.transform.localScale = Vector3.one * (1 - t); },
                            () => { if (leaving != null && board.Mark(i) != PetdokuRefBoard.Cat) leaving.gameObject.SetActive(false); }));
                    }
                }
                else if (result == PetdokuRefBoard.TapWrongCat)
                {
                    // Not observed in the recording: the cat appears, the tile
                    // shakes, a heart drops and the square keeps its X.
                    Play(Sfx.Bad);
                    showInstant(i);
                    int lost = Mathf.Clamp(board.Lives, 0, hearts.Length - 1);
                    if (MotionInstant) { updateHud(); checkEnd(); log(); return; }
                    busy[i] = true;
                    var ghost = PetdokuCat(catLayer, i % n * pitch + tile / 2, i / n * pitch + tile / 2, catW, catH);
                    ghost.name = "Petdoku.WrongCat";
                    StartCoroutine(PetdokuWrongCat(session, ghost, tiles[i], () =>
                    {
                        if (hearts[lost] != null) { UiMotion.Pop(hearts[lost], 0, .35f); }
                        updateHud();
                    }, () => { busy[i] = false; checkEnd(); }));
                    log();
                    return;
                }
                updateHud(); checkEnd(); log();
            };

            // Drag across empty tiles marks each one (one undo step per drag).
            int stroke = 0, lastDrag = -1; bool dragged = false;
            Func<Vector2, int> cellAt = local =>
            {
                int c = Mathf.FloorToInt(local.x / pitch), r = Mathf.FloorToInt(-local.y / pitch);
                return c < 0 || r < 0 || c >= n || r >= n ? -1 : r * n + c;
            };
            Action<Vector2> dragTo = local =>
            {
                int i = cellAt(local);
                if (i < 0 || i == lastDrag || session != _screenSession || finished || modalOpen) return;
                lastDrag = i;
                if (busy[i] || !board.DragCross(i, stroke)) return;
                dragged = true; Play(Sfx.Tap); drawCross(i); updateHud();
            };
            var drag = area.gameObject.AddComponent<PetdokuDragInput>();
            drag.Began = (press, now) => { stroke++; lastDrag = -1; dragged = false; dragTo(press); dragTo(now); };
            drag.Moved = dragTo;
            drag.Ended = () => { if (dragged) { save(); log(); } dragged = false; };

            undo = () =>
            {
                if (session != _screenSession || finished || modalOpen) return;
                if (!board.Undo()) return;
                Play(Sfx.Tap); save();
                for (int i = 0; i < cells; i++) if (!busy[i]) showInstant(i);
                updateHud(); log();
            };

            openHint = () =>
            {
                if (session != _screenSession || finished || modalOpen) return;
                int kind; int cell = board.FindHint(out kind);
                if (cell < 0) return;
                AnalyticsHint(id);
                Play(Sfx.Pop); modalOpen = true;
                var previousBack = _back;
                RectTransform modal = null;
                Action close = () =>
                {
                    if (modal != null) Destroy(modal.gameObject);
                    modal = null; modalOpen = false; _back = previousBack;
                };
                Action apply = () =>
                {
                    if (!modalOpen) return;
                    close();
                    int applied; int target = board.ApplyHint(out applied);
                    if (target < 0) return;
                    Play(Sfx.Pop); save();
                    if (applied == PetdokuRefBoard.HintWrongCross)
                    {
                        // Recorded: the modal vanishes at once; the X shrinks away in ~.09 s.
                        var cross = crosses[target];
                        version[target]++;
                        int v = version[target];
                        if (MotionInstant) showInstant(target);
                        else StartCoroutine(PetdokuTween(aliveFor(target, v), 0, .09f, t => { if (cross != null) cross.transform.localScale = Vector3.one * (1 - t); },
                            () => showInstant(target)));
                    }
                    else popCat(target);
                    updateHud(); checkEnd(); log();
                };
                _back = close;
                modal = PetdokuHintModal(page, session, kind, boardX + cell % n * pitch, boardY + cell / n * pitch, tile, controlsY, apply, close);
            };

            // ---- Board entry: diagonal wave from bottom-left to top-right ----
            if (!MotionInstant)
            {
                float step = .62f / Mathf.Max(1, 2 * n - 2);
                for (int i = 0; i < cells; i++)
                {
                    int r = i / n, c = i % n;
                    float delay = (n - 1 - r + c) * step;
                    var parts = new List<Transform> { tiles[i] };
                    if (cats[i] != null && cats[i].gameObject.activeSelf) parts.Add(cats[i].transform);
                    var groups = new List<CanvasGroup>();
                    foreach (var part in parts) { var g = UiMotion.Ensure<CanvasGroup>(part.gameObject); g.alpha = 0; groups.Add(g); part.localScale = Vector3.one * .3f; }
                    StartCoroutine(PetdokuTween(() => session == _screenSession, delay, .2f, t =>
                    {
                        float eased = 1 - (1 - t) * (1 - t);
                        for (int k = 0; k < parts.Count; k++)
                        {
                            if (parts[k] == null) continue;
                            parts[k].localScale = Vector3.one * Mathf.Lerp(.3f, 1, eased);
                            groups[k].alpha = Mathf.Clamp01(t * 1.6f);
                        }
                    }));
                }
            }

            save(); log();
            if (board.IsSolved || board.IsFailed) checkEnd();
        }

        // Recorded X (cell r4c2, 4.67-5.05 s): stroke 1 top-left to
        // bottom-right in ~.10 s, a translucent white rounded square flashes
        // over the tile for ~.08 s, then stroke 2 top-right to bottom-left in
        // ~.12 s; ease-out draw, no tile bounce.
        private IEnumerator PetdokuDrawCross(Func<bool> alive, PetdokuCrossGraphic cross, RectTransform tile, float size)
        {
            cross.P1 = cross.P2 = 0; cross.SetVerticesDirty();
            float time = 0;
            while (time < .1f)
            {
                yield return null;
                if (!alive() || cross == null) yield break;
                time += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(time / .1f); cross.P1 = 1 - (1 - t) * (1 - t); cross.SetVerticesDirty();
            }
            cross.P1 = 1; cross.SetVerticesDirty();
            var flash = new GameObject("Petdoku.Flash", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            flash.transform.SetParent(tile, false); flash.raycastTarget = false;
            PlaceCentered(flash.rectTransform, 0, 0, size, size); ReviewPlate(flash.rectTransform, new Color(1, 1, 1, 0), size * .12f);
            try
            {
                time = 0;
                while (time < .08f)
                {
                    float t = Mathf.Clamp01(time / .08f);
                    flash.rectTransform.localScale = Vector3.one * Mathf.Lerp(.55f, 1.02f, 1 - (1 - t) * (1 - t));
                    flash.color = new Color(1, 1, 1, .36f * Mathf.Sin(Mathf.PI * Mathf.Min(1, t * 1.15f)));
                    yield return null;
                    if (!alive() || cross == null) yield break;
                    time += Time.unscaledDeltaTime;
                }
            }
            finally { if (flash != null) Destroy(flash.gameObject); }
            time = 0;
            while (time < .12f)
            {
                yield return null;
                if (!alive() || cross == null) yield break;
                time += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(time / .12f); cross.P2 = 1 - (1 - t) * (1 - t); cross.SetVerticesDirty();
            }
            cross.P2 = 1; cross.SetVerticesDirty();
        }

        // Unrecorded wrong-cat feedback: pop in, red tint and tile shake while
        // a heart drops, then the cat shrinks away leaving the X.
        private IEnumerator PetdokuWrongCat(int session, PetdokuCatGraphic ghost, RectTransform tile, Action heartLost, Action done)
        {
            try
            {
                float time = 0;
                ghost.transform.localScale = Vector3.zero;
                while (time < .2f)
                {
                    yield return null;
                    if (session != _screenSession || ghost == null) yield break;
                    time += Time.unscaledDeltaTime;
                    float t = Mathf.Clamp01(time / .2f); ghost.transform.localScale = Vector3.one * (1 - (1 - t) * (1 - t));
                }
                ghost.color = new Color(1, .55f, .55f, 1);
                if (tile != null) UiMotion.Shake(tile);
                heartLost();
                time = 0;
                while (time < .35f) { yield return null; if (session != _screenSession || ghost == null) yield break; time += Time.unscaledDeltaTime; }
                time = 0;
                while (time < .15f)
                {
                    yield return null;
                    if (session != _screenSession || ghost == null) yield break;
                    time += Time.unscaledDeltaTime;
                    ghost.transform.localScale = Vector3.one * (1 - Mathf.Clamp01(time / .15f));
                }
            }
            finally
            {
                if (ghost != null) Destroy(ghost.gameObject);
                if (session == _screenSession) done();
            }
        }

        private IEnumerator PetdokuTween(Func<bool> alive, float delay, float duration, Action<float> step, Action done = null)
        {
            float time = 0;
            while (time < delay) { yield return null; if (!alive()) yield break; time += Time.unscaledDeltaTime; }
            time = 0;
            while (true)
            {
                if (!alive()) yield break;
                float t = duration <= 0 ? 1 : Mathf.Clamp01(time / duration);
                step(t);
                if (t >= 1) break;
                yield return null;
                time += Time.unscaledDeltaTime;
            }
            if (done != null && alive()) done();
        }

        // Recorded hint (18.80-21.01 s): dim fades to ~65% black in .21 s, a
        // translucent white panel with the message and a close circle appears
        // at once, the flagged tile pops above the dim in pink with a white
        // border ~.33 s later, and a green APPLY button replaces the controls.
        private RectTransform PetdokuHintModal(RectTransform page, int session, int kind, float tileX, float tileY, float tile, float controlsY, Action apply, Action close)
        {
            var layer = new GameObject("Petdoku.HintModal", typeof(RectTransform)).GetComponent<RectTransform>();
            layer.SetParent(page, false); Place(layer, 0, 0, 720, ReviewHeight); layer.SetAsLastSibling();
            var dim = Panel(layer, new Color(0, 0, 0, MotionInstant ? .65f : 0)); Place(dim, -40, -120, 800, ReviewHeight + 240);
            dim.name = "Petdoku.HintDim"; dim.GetComponent<Image>().raycastTarget = true;
            var dimImage = dim.GetComponent<Image>();
            Func<bool> alive = () => session == _screenSession && layer != null;
            if (!MotionInstant) StartCoroutine(PetdokuTween(alive, 0, .21f, t => { if (dimImage != null) dimImage.color = new Color(0, 0, 0, .65f * t); }));

            Color panelColor = PaperSurface; panelColor.a = .96f;
            var panel = Panel(layer, panelColor); Place(panel, 43, 211, 634, 294); ReviewPlate(panel, panelColor, 30);
            panel.GetComponent<Image>().raycastTarget = false; panel.name = "Petdoku.HintPanel";
            string message = kind == PetdokuRefBoard.HintWrongCross
                ? "You've incorrectly marked\nthis square.\nThe highlighted X should\nbe removed."
                : "This deduction identifies\nthe highlighted move.\nPlace a cat in the\nhighlighted square."; // APK HintDefaultReason + HintActionPlace
            var text = ReviewText(layer, message, 60, 236, 600, 236, 38, PetModalText);
            text.alignment = TextAnchor.MiddleCenter; text.lineSpacing = .95f; text.horizontalOverflow = HorizontalWrapMode.Overflow;
            ReviewCircle(layer, "Petdoku.HintClose", "cross", null, 631, 175, 70, PaperSurface, PaperAccent, close);

            var holder = new GameObject("Petdoku.HintTile", typeof(RectTransform), typeof(CanvasGroup)).GetComponent<RectTransform>();
            holder.SetParent(layer, false); PlaceCentered(holder, tileX, tileY, tile, tile);
            var border = Panel(holder, Color.white); Place(border, -4, -4, tile + 8, tile + 8); ReviewPlate(border, Color.white, tile * .08f + 4);
            border.GetComponent<Image>().raycastTarget = false;
            var face = Panel(holder, PetHighlight); Place(face, 0, 0, tile, tile); ReviewPlate(face, PetHighlight, tile * .08f);
            face.GetComponent<Image>().raycastTarget = false;
            if (kind == PetdokuRefBoard.HintWrongCross)
            {
                var x = PetdokuCross(face); x.Outline = true; x.FillColor = PetHighlight;
            }
            else PetdokuCat(face, tile / 2, tile / 2, tile * 1.07f, tile * .92f);
            if (!MotionInstant)
            {
                var group = holder.GetComponent<CanvasGroup>(); group.alpha = 0; holder.localScale = Vector3.one * .5f;
                StartCoroutine(PetdokuTween(alive, .33f, .13f, t =>
                {
                    if (holder == null) return;
                    group.alpha = Mathf.Clamp01(t * 2); holder.localScale = Vector3.one * Mathf.Lerp(.5f, 1, 1 - (1 - t) * (1 - t));
                }));
            }

            var lip = Panel(layer, PetApplyLip); Place(lip, 92, controlsY + 7, 536, 133); ReviewPlate(lip, PetApplyLip, 20);
            lip.GetComponent<Image>().raycastTarget = false;
            var go = new GameObject("Petdoku.HintApply", typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(layer, false);
            var applyRect = (RectTransform)go.transform; Place(applyRect, 92, controlsY, 536, 133); ReviewPlate(applyRect, PetApply, 20);
            var applyButton = go.GetComponent<Button>(); applyButton.targetGraphic = go.GetComponent<Image>();
            var states = applyButton.colors; states.pressedColor = new Color(.86f, .86f, .86f, 1); applyButton.colors = states;
            applyButton.onClick.AddListener(() => { Play(Sfx.Tap); apply(); });
            go.AddComponent<PressScale>();
            var label = ReviewText(applyRect, "APPLY", 0, 0, 536, 133, 48, Color.white); label.alignment = TextAnchor.MiddleCenter;
            return layer;
        }

        private static PetdokuCrossGraphic PetdokuCross(RectTransform parent)
        {
            var cross = new GameObject("Petdoku.X", typeof(RectTransform), typeof(CanvasRenderer), typeof(PetdokuCrossGraphic)).GetComponent<PetdokuCrossGraphic>();
            cross.transform.SetParent(parent, false); Stretch(cross.rectTransform);
            cross.raycastTarget = false; cross.color = Color.white;
            return cross;
        }

        // Cat head centred at (cx, cy) in the parent's top-left units.
        private static PetdokuCatGraphic PetdokuCat(Transform parent, float cx, float cy, float w, float h)
        {
            var cat = new GameObject("Petdoku.CatIcon", typeof(RectTransform), typeof(CanvasRenderer), typeof(PetdokuCatGraphic)).GetComponent<PetdokuCatGraphic>();
            cat.transform.SetParent(parent, false); cat.raycastTarget = false; cat.color = Color.white;
            PlaceCentered(cat.rectTransform, cx - w / 2, cy - h / 2, w, h);
            return cat;
        }

        // White round-capped X; P1/P2 draw the two strokes. Outline mode is the
        // hint highlight (white outline, pink fill).
        private sealed class PetdokuCrossGraphic : MaskableGraphic
        {
            public float P1 = 1, P2 = 1, Span = .46f, Thickness = .13f, OutlineWidth = .035f;
            public bool Outline;
            public Color FillColor = Color.white;
            protected override void OnPopulateMesh(VertexHelper vh)
            {
                vh.Clear();
                var r = rectTransform.rect; float s = Mathf.Min(r.width, r.height), h = s * Span / 2; Vector2 c = r.center;
                Vector2 a1 = c + new Vector2(-h, h), b1 = c + new Vector2(h, -h), a2 = c + new Vector2(h, h), b2 = c + new Vector2(-h, -h);
                if (Outline)
                {
                    Strokes(vh, a1, b1, a2, b2, s * (Thickness / 2 + OutlineWidth), color);
                    Strokes(vh, a1, b1, a2, b2, s * Thickness / 2 * .82f, FillColor * color);
                }
                else Strokes(vh, a1, b1, a2, b2, s * Thickness / 2, color);
            }
            private void Strokes(VertexHelper vh, Vector2 a1, Vector2 b1, Vector2 a2, Vector2 b2, float radius, Color tint)
            {
                if (P1 > 0) PetdokuMesh.Capsule(vh, a1, Vector2.Lerp(a1, b1, Mathf.Clamp01(P1)), radius, tint);
                if (P2 > 0) PetdokuMesh.Capsule(vh, a2, Vector2.Lerp(a2, b2, Mathf.Clamp01(P2)), radius, tint);
            }
        }

        private sealed class PetdokuPlayGraphic : MaskableGraphic
        {
            protected override void OnPopulateMesh(VertexHelper vh)
            {
                vh.Clear(); var r = rectTransform.rect;
                PetdokuMesh.Fan(vh, new[] { new Vector2(r.xMin + r.width * .2f, r.yMin), new Vector2(r.xMin + r.width * .2f, r.yMax), new Vector2(r.xMax, r.center.y) }, color, color);
            }
        }

        // Independently drawn cream cat face with an ink outline: pink inner ears,
        // orange forehead stripes, small ink eyes, pink nose, ink mouth and whiskers.
        private sealed class PetdokuCatGraphic : MaskableGraphic
        {
            private Rect _r;
            private Vector2 P(float u, float v) { return new Vector2(_r.xMin + u * _r.width, _r.yMin + v * _r.height); }
            private Color T(Color32 c, float alpha = 1) { Color k = c; k.a *= alpha; return k * color; }
            protected override void OnPopulateMesh(VertexHelper vh)
            {
                vh.Clear(); _r = rectTransform.rect;
                float w = _r.width;
                Color32 ink = PetInk;
                Color32 creamTop = new Color32(255, 249, 236, 255), creamBottom = new Color32(244, 230, 208, 255);
                Color32 pink = new Color32(241, 160, 178, 255), stripe = new Color32(224, 140, 58, 255);
                // Ears: ink outline, cream, pink inner.
                foreach (int side in new[] { -1, 1 })
                {
                    PetdokuMesh.Fan(vh, new[] { P(.5f + side * .465f, .44f), P(.5f + side * .405f, .99f), P(.5f + side * .04f, .76f) }, T(ink), T(ink));
                    PetdokuMesh.Fan(vh, new[] { P(.5f + side * .425f, .49f), P(.5f + side * .38f, .93f), P(.5f + side * .09f, .765f) }, T(creamTop), T(creamBottom));
                    PetdokuMesh.Fan(vh, new[] { P(.5f + side * .385f, .575f), P(.5f + side * .355f, .86f), P(.5f + side * .17f, .75f) }, T(pink), T(pink));
                }
                // Head: ink ring, cream face.
                Ellipse(vh, .5f, .42f, .465f, .41f, T(ink), T(ink), 1f);
                Ellipse(vh, .5f, .42f, .425f, .37f, T(creamTop), T(creamBottom), 1f);
                // Forehead stripes.
                float sw = w * .016f;
                PetdokuMesh.Capsule(vh, P(.5f, .79f), P(.5f, .66f), sw, T(stripe));
                foreach (int side in new[] { -1, 1 })
                    PetdokuMesh.Capsule(vh, P(.5f + side * .085f, .775f), P(.5f + side * .085f, .69f), sw, T(stripe));
                // Eyes.
                foreach (int side in new[] { -1, 1 })
                {
                    float ex = .5f + side * .165f;
                    Ellipse(vh, ex, .48f, .047f, .062f, T(ink), T(ink), 1f);
                    Ellipse(vh, ex + .012f, .505f, .016f, .02f, T(new Color32(255, 255, 255, 255)), T(new Color32(255, 255, 255, 255)), 1f);
                }
                // Nose and mouth.
                PetdokuMesh.Fan(vh, new[] { P(.465f, .375f), P(.535f, .375f), P(.5f, .335f) }, T(pink), T(pink));
                float mw = w * .011f;
                Color mouth = T(ink);
                PetdokuMesh.Capsule(vh, P(.5f, .335f), P(.5f, .305f), mw, mouth);
                float ww = w * .0085f;
                foreach (int side in new[] { -1, 1 })
                {
                    PetdokuMesh.Capsule(vh, P(.5f, .305f), P(.5f + side * .05f, .275f), mw, mouth);
                    PetdokuMesh.Capsule(vh, P(.5f + side * .05f, .275f), P(.5f + side * .09f, .298f), mw, mouth);
                    // Whiskers reach past the cheeks onto the tile.
                    Color whisker = T(ink);
                    PetdokuMesh.Capsule(vh, P(.5f + side * .24f, .345f), P(.5f + side * .52f, .385f), ww, whisker);
                    PetdokuMesh.Capsule(vh, P(.5f + side * .25f, .305f), P(.5f + side * .53f, .30f), ww, whisker);
                    PetdokuMesh.Capsule(vh, P(.5f + side * .24f, .265f), P(.5f + side * .50f, .22f), ww, whisker);
                }
            }
            private void Ellipse(VertexHelper vh, float cx, float cy, float rx, float ry, Color top, Color bottom, float lowerWiden)
            {
                const int sides = 40;
                var points = new Vector2[sides];
                for (int i = 0; i < sides; i++)
                {
                    float a = i * Mathf.PI * 2 / sides, sin = Mathf.Sin(a);
                    points[i] = P(cx + Mathf.Cos(a) * rx * (sin < 0 ? lowerWiden : 1), cy + sin * ry);
                }
                float y0 = P(0, cy - ry).y, y1 = P(0, cy + ry).y;
                int start = vh.currentVertCount;
                vh.AddVert(P(cx, cy), Color.Lerp(bottom, top, .5f), Vector2.zero);
                foreach (var p in points) vh.AddVert(p, Color.Lerp(bottom, top, Mathf.InverseLerp(y0, y1, p.y)), Vector2.zero);
                for (int i = 0; i < sides; i++) vh.AddTriangle(start, start + 1 + i, start + 1 + (i + 1) % sides);
            }
        }

        private static class PetdokuMesh
        {
            // Convex fan; colours blend from the first point (a) towards the rest (b).
            public static void Fan(VertexHelper vh, Vector2[] points, Color a, Color b)
            {
                int start = vh.currentVertCount;
                Vector2 centre = Vector2.zero; foreach (var p in points) centre += p; centre /= points.Length;
                vh.AddVert(centre, Color.Lerp(a, b, .5f), Vector2.zero);
                for (int i = 0; i < points.Length; i++) vh.AddVert(points[i], i == 0 ? a : b, Vector2.zero);
                for (int i = 0; i < points.Length; i++) vh.AddTriangle(start, start + 1 + i, start + 1 + (i + 1) % points.Length);
            }

            // Round-capped segment as one convex polygon.
            public static void Capsule(VertexHelper vh, Vector2 a, Vector2 b, float radius, Color tint)
            {
                Vector2 d = b - a; float length = d.magnitude;
                Vector2 dir = length > .001f ? d / length : new Vector2(.7071f, -.7071f), normal = new Vector2(-dir.y, dir.x);
                const int arc = 10;
                int start = vh.currentVertCount;
                vh.AddVert((a + b) / 2, tint, Vector2.zero);
                for (int i = 0; i <= arc; i++)
                {
                    float t = i * Mathf.PI / arc;
                    vh.AddVert(b + (normal * Mathf.Cos(t) + dir * Mathf.Sin(t)) * radius, tint, Vector2.zero);
                }
                for (int i = 0; i <= arc; i++)
                {
                    float t = i * Mathf.PI / arc;
                    vh.AddVert(a - (normal * Mathf.Cos(t) + dir * Mathf.Sin(t)) * radius, tint, Vector2.zero);
                }
                int count = (arc + 1) * 2;
                for (int i = 0; i < count; i++) vh.AddTriangle(start, start + 1 + i, start + 1 + (i + 1) % count);
            }
        }

        // Reports drags over the board in its local units (top-left origin,
        // y negative downward). Taps still reach the cell buttons.
        private sealed class PetdokuDragInput : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
        {
            public Action<Vector2, Vector2> Began;
            public Action<Vector2> Moved;
            public Action Ended;
            private bool Local(Vector2 screen, PointerEventData data, out Vector2 local)
            {
                return RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)transform, screen, data.pressEventCamera, out local);
            }
            public void OnBeginDrag(PointerEventData data)
            {
                Vector2 press, now;
                if (Began != null && Local(data.pressPosition, data, out press) && Local(data.position, data, out now)) Began(press, now);
            }
            public void OnDrag(PointerEventData data) { Vector2 now; if (Moved != null && Local(data.position, data, out now)) Moved(now); }
            public void OnEndDrag(PointerEventData data) { if (Ended != null) Ended(); }
        }
    }
}
