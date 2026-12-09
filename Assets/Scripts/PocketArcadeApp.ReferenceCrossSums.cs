using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace PocketArcade
{
    // Cross Sums presentation following the user's recording
    // "WhatsApp Video 2026-11-24 at 3.24.34 PM (1)" (Medium Level 1; measured
    // spec UIReview/specs-20261124/111_NUMBERSUMS.md) and the APK UI sheet
    // (apk-ui-analysis-20261124/111_NUMBERSUMS.md). Pale blue page, three
    // hearts, light-blue target tiles, flat white cells, Erase/Confirm knob
    // toggle and the pink hint. Rules and saves are the existing
    // NumberSumsPuzzle / "sums.v1" (Confirm = keep). Confirm rings, line
    // completion and hint visuals were not recorded and are independent.
    public sealed partial class PocketArcadeApp
    {
        private bool _crossSumsConfirm;
        private const string CrossSumsHintKey = "sums.ref.hints";
        private static readonly Color SumsFelt = Grape.C(0x3F8567);          // green felt board
        private static readonly Color SumsFeltEdge = Grape.C(0x2A5F49);
        private static readonly Color SumsTarget = Grape.C(0xC99A32);        // gold target tiles
        private static readonly Color SumsTargetDone = Grape.C(0x8F8458);
        private static readonly Color SumsGutter = Grape.C(0x2F6E55);        // behind the cells
        private static readonly Color SumsInk = Grape.C(0x1F1620);
        private static readonly Color SumsInkPressed = new Color32(154, 155, 160, 255);
        private static readonly Color SumsInkDone = Grape.C(0xE9E2C8);
        private static readonly Color SumsCellFace = Grape.C(0xFBF7EC);      // ivory number tile
        private static readonly Color SumsCellKept = Grape.C(0xD9EEDC);      // mint, kept number
        private static readonly Color SumsCellKeptRing = Grape.C(0x2F7A58);
        private static readonly Color SumsCellErased = Grape.C(0x2D6A4D);    // dark hole, erased number
        private static readonly Color SumsMistake = new Color32(253, 132, 121, 255);
        private static readonly Color SumsMistakeEdge = new Color32(244, 104, 94, 255);
        private static Color SumsHeartLost { get { var c = PaperAccent; c.a = .28f; return c; } }
        private static readonly Color SumsTrack = Grape.C(0x1C1444);
        private static readonly Color SumsKnobRing = Grape.C(0xFFC23D);
        private static readonly Color SumsTrackIcon = Grape.C(0x8E7FC0);
        private static readonly Color SumsRing = Grape.C(0x4A2C00);

        private sealed class SumsCellView
        {
            public RectTransform Rect;
            public Image Face;
            public Text Digit;
            public RectTransform Ring;
            public int Version;
        }

        private void ShowReferenceCrossSums()
        {
            int session = ++_screenSession;
            const string id = "111_NUMBERSUMS";
            int tier = Mathf.Clamp(ReferenceDifficultyFor(id), 0, 4);
            int level = Level(id);
            if (_sums == null)
            {
                var saved = SaveStore.Load<SumsSave>("sums.v1");
                bool valid = saved != null && saved.version == 1 && saved.marks != null && saved.marks.Length == 25;
                _sums = new NumberSumsPuzzle(valid ? saved.seed : LevelSeed(id, level) + tier * 101, tier);
                _lives = valid ? Mathf.Clamp(saved.lives, 0, 3) : 3;
                _sumsMistakes = 3 - _lives;
                if (valid) _sums.RestoreMarks(saved.marks);
            }
            var puzzle = _sums;
            // A level left at zero hearts starts over (the failure flow was not finished).
            if (_lives <= 0) { puzzle.RestoreMarks(new int[25]); _lives = 3; _sumsMistakes = 0; }
            int hints = Mathf.Max(0, SaveStore.GetInt(CrossSumsHintKey, 1));
            bool finished = false;
            Action save = () => SaveStore.Write("sums.v1", new SumsSave { seed = puzzle.Seed, lives = _lives, marks = puzzle.ExportMarks() });
            // "You begin in 'erase' mode" (APK tutorial): a fresh or reset level starts in Erase.
            Action resetLevel = () => { puzzle.RestoreMarks(new int[25]); _lives = 3; _sumsMistakes = 0; _crossSumsConfirm = false; save(); };
            Action nextLevel = () =>
            {
                int next = Level(id) + 1; SetLevel(id, next);
                _sums = new NumberSumsPuzzle(LevelSeed(id, next) + tier * 101, tier); _lives = 3; _sumsMistakes = 0; _crossSumsConfirm = false;
                SaveStore.SetInt(CrossSumsHintKey, 1);
                SaveStore.Write("sums.v1", new SumsSave { seed = _sums.Seed, lives = 3, marks = _sums.ExportMarks() });
                ShowReferenceCrossSums();
            };

            // ---- Header (recorded: white circles, grey-mauve pill, mauve "Level N") ----
            var page = NumGamePage("Reference.CrossSums");
            _back = () => BackToLobby(id);
            NumGameHeaderButtons(page, "CrossSums.Back", () => BackToLobby(id), "CrossSums.Restart", () =>
            {
                if (finished) return;
                Confirm("Restart level?", "Bring back every number and all three hearts?", () => { resetLevel(); ShowReferenceCrossSums(); AnalyticsRestart(id); });
            });
            NumGameTitlePlate(page, PaperMeSentence(Loc.T(SortDifficultyNames[tier])), Loc.T("Level " + level));

            // Everything below the header lives in a body that keeps the recorded
            // 720 x 1612 geometry, shrinks on short screens and spreads on tall ones.
            // The paper header is shorter than the original one, so the board and hearts sit 100 units higher.
            float extra = ReviewHeight - 1612f, scale = Mathf.Min(1, ReviewHeight / 1420f);
            float boardShift = Mathf.Max(0, extra) * .45f - 100f, controlShift = Mathf.Max(0, extra) * .85f;
            var body = new GameObject("CrossSums.Body", typeof(RectTransform)).GetComponent<RectTransform>();
            body.SetParent(page, false); Place(body, 360 * (1 - scale), 0, 720, 1612); body.localScale = Vector3.one * scale;

            // ---- Hearts (recorded centres x 306/360/414, y 320) ----
            var hearts = new Graphic[3];
            var heartSprite = Art.ReferenceIcon("Heart");
            for (int k = 0; k < 3; k++)
            {
                hearts[k] = SceHeart(body, heartSprite, "CrossSums.Heart." + k, 306 + k * 54, 320 + boardShift * .6f, 38, 34);
            }
            Action paintHearts = () => { for (int k = 0; k < 3; k++) hearts[k].color = k < _lives ? PaperAccent : SumsHeartLost; };
            paintHearts();

            // ---- Targets and grid (recorded: tiles 96 px at pitch 112.5, cells 104 px) ----
            var columnTiles = new Image[5]; var rowTiles = new Image[5];
            var columnLabels = new Text[5]; var rowLabels = new Text[5];
            SumsFeltBoard(body, 16, 396 + boardShift, 696, 708);
            for (int k = 0; k < 5; k++)
            {
                NumGameLip(body, 143 + k * 112.5f, 417 + boardShift, 96, 95, SumsTarget, 18, 6);
                var top = Panel(body, SumsTarget); top.name = "CrossSums.ColumnTarget." + k;
                Place(top, 143 + k * 112.5f, 417 + boardShift, 96, 95); ReviewPlate(top, SumsTarget, 18);
                top.GetComponent<Image>().raycastTarget = false; columnTiles[k] = top.GetComponent<Image>();
                NumGameGloss(top, 96, 95, 12);
                columnLabels[k] = ReviewText(top, puzzle.ColumnTargets[k].ToString(), 0, -2, 96, 95, 54, Color.white, true);
                SumsLabelEdge(columnLabels[k]);
                columnLabels[k].alignment = TextAnchor.MiddleCenter;
                NumGameLip(body, 30, 529 + k * 112 + boardShift, 96, 94, SumsTarget, 18, 6);
                var side = Panel(body, SumsTarget); side.name = "CrossSums.RowTarget." + k;
                Place(side, 30, 529 + k * 112 + boardShift, 96, 94); ReviewPlate(side, SumsTarget, 18);
                side.GetComponent<Image>().raycastTarget = false; rowTiles[k] = side.GetComponent<Image>();
                NumGameGloss(side, 96, 94, 12);
                rowLabels[k] = ReviewText(side, puzzle.RowTargets[k].ToString(), 0, -2, 96, 94, 54, Color.white, true);
                SumsLabelEdge(rowLabels[k]);
                rowLabels[k].alignment = TextAnchor.MiddleCenter;
            }
            var gutter = Panel(body, SumsGutter); gutter.name = "CrossSums.Grid"; ReviewPlate(gutter, SumsGutter, 14);
            Place(gutter, 135, 522 + boardShift, 561, 558); gutter.GetComponent<Image>().raycastTarget = false;
            var fx = new GameObject("CrossSums.Fx", typeof(RectTransform)).GetComponent<RectTransform>();
            var cells = new SumsCellView[25];
            Action<int> tap = null;
            for (int i = 0; i < 25; i++)
            {
                int r = i / 5, c = i % 5, captured = i;
                var go = new GameObject("CrossSums.Cell." + i, typeof(RectTransform), typeof(Image), typeof(Button));
                go.transform.SetParent(body, false);
                var view = new SumsCellView();
                view.Rect = (RectTransform)go.transform;
                PlaceCentered(view.Rect, 191 + c * 112.5f - 52, 577 + r * 112 + boardShift - 52, 104, 104);
                view.Face = go.GetComponent<Image>(); ReviewPlate(view.Rect, SumsCellFace, 18); GrapeGem(view.Face, 18, 6);
                var button = go.GetComponent<Button>(); button.transition = Selectable.Transition.None; button.targetGraphic = view.Face;
                var navigation = button.navigation; navigation.mode = Navigation.Mode.None; button.navigation = navigation;
                button.onClick.AddListener(() => tap(captured));
                var ringOuter = Panel(view.Rect, SumsCellKeptRing); ringOuter.name = "CrossSums.Ring." + i;
                ringOuter.GetComponent<Image>().sprite = ReviewDisc(); ringOuter.GetComponent<Image>().raycastTarget = false;
                PlaceCentered(ringOuter, 10, 10, 84, 84);
                var ringInner = Panel(ringOuter, SumsCellKept); ringInner.GetComponent<Image>().sprite = ReviewDisc(); ringInner.GetComponent<Image>().raycastTarget = false;
                Place(ringInner, 6, 6, 72, 72);
                view.Ring = ringOuter;
                view.Digit = ReviewText(view.Rect, puzzle.Values[r, c].ToString(), 0, -3, 104, 104, 62, SumsInk, true);
                view.Digit.alignment = TextAnchor.MiddleCenter;
                var press = go.AddComponent<SumsPress>(); press.Label = view.Digit;
                cells[i] = view;
            }
            fx.SetParent(body, false); Place(fx, 0, 0, 720, 1612);

            Action<int> showCell = i =>
            {
                var view = cells[i]; view.Version++;
                int mark = puzzle.Marks[i / 5, i % 5];
                view.Face.color = mark == 1 ? SumsCellKept : mark == 2 ? SumsCellErased : SumsCellFace;
                view.Digit.enabled = mark != 2; view.Digit.color = SumsInk;
                view.Ring.gameObject.SetActive(mark == 1); view.Ring.localScale = Vector3.one;
                foreach (Transform child in view.Rect) if (child.name == "CrossSums.Flash") Destroy(child.gameObject);
            };
            var doneLines = new bool[10];
            Func<int, bool> lineDone = k => k < 5 ? puzzle.IsRowComplete(k) : puzzle.IsColumnComplete(k - 5);
            Action<bool> paintTargets = animate =>
            {
                for (int k = 0; k < 10; k++)
                {
                    bool done = lineDone(k);
                    var tile = k < 5 ? rowTiles[k] : columnTiles[k - 5];
                    var label = k < 5 ? rowLabels[k] : columnLabels[k - 5];
                    tile.color = done ? SumsTargetDone : SumsTarget; label.color = done ? SumsInkDone : Color.white;
                    if (done && !doneLines[k] && animate && !MotionInstant) SumsLineFlash(fx, session, k, boardShift);
                    doneLines[k] = done;
                }
            };
            for (int i = 0; i < 25; i++) showCell(i);
            paintTargets(false);

            // ---- Bottom controls: Erase/Confirm knob toggle and pink hint ----
            float cy = 1265 + controlShift;
            Action log = null;
            var toggle = SumsToggle(body, cy, () => { if (!finished) _crossSumsConfirm = !_crossSumsConfirm; log(); return _crossSumsConfirm; });
            toggle(_crossSumsConfirm, false);
            ShellPowerButton hintView = null;
            Action hint = null;
            Action buildHint = () =>
            {
                if (hintView != null) Destroy(hintView.Button.gameObject);
                hintView = NumGameTool(body, "CrossSums.Hint", "Bulb", "Hint", 429, cy - 52, () => hint());
                if (hints > 0) NumGameCountDot(hintView.Button.transform, hints, 104, out hintView.Badge, out hintView.BadgeText);
                else { NumGameVideoDot(hintView.Button.transform, 104, out hintView.Badge); MarkRewardedButton(hintView.Button.gameObject); }
            };
            buildHint();

            log = () =>
            {
                var marks = new System.Text.StringBuilder(25);
                int open = 0;
                for (int i = 0; i < 25; i++) { int m = puzzle.Marks[i / 5, i % 5]; marks.Append(m); if (m == 0) open++; }
                Debug.Log("ReferenceCrossSums level=" + level + " tier=" + tier + " lives=" + _lives + " mistakes=" + _sumsMistakes + " mode=" + (_crossSumsConfirm ? "confirm" : "erase")
                    + " hints=" + hints + " open=" + open + " solved=" + puzzle.IsSolved() + " marks=" + marks);
            };

            Func<int, Func<bool>> aliveFor = i => { int v = cells[i].Version; return () => session == _screenSession && cells[i].Version == v; };
            // Correct choice: erase collapses a grey disc (recorded 0.33 s), confirm
            // pops a ring (not recorded; independent).
            Action<int, float> resolveCell = (i, delay) =>
            {
                int mark = puzzle.Marks[i / 5, i % 5];
                bool hadDigit = cells[i].Digit.enabled;
                showCell(i);
                if (MotionInstant) return;
                var alive = aliveFor(i);
                if (mark == 2 && hadDigit)
                {
                    var view = cells[i];
                    if (delay > 0) view.Digit.enabled = true;
                    StartCoroutine(SceTween(alive, delay, .33f, t =>
                    {
                        if (t <= 0) return;
                        view.Digit.enabled = false;
                    }, null));
                    Vector2 centre = new Vector2(191 + i % 5 * 112.5f, 577 + i / 5 * 112 + boardShift);
                    var disc = NutsFxImage(fx, ReviewDisc(), new Color32(232, 232, 234, 255), centre.x, centre.y, 100, 100);
                    disc.name = "CrossSums.EraseDisc"; disc.gameObject.SetActive(delay <= 0);
                    var image = disc.GetComponent<Image>();
                    // Recorded (10.507-10.84 s): 99 > 84 > 61 > 49 > 31 > 24 > 11 px,
                    // i.e. fast-then-slow (1-(1-t)^1.6), dark by ~0.13 s.
                    StartCoroutine(SceTween(() => session == _screenSession && disc != null, delay, .32f, t =>
                    {
                        if (disc == null) return;
                        disc.gameObject.SetActive(true);
                        float eased = 1 - Mathf.Pow(1 - t, 1.6f), size = Mathf.Lerp(100, 0, eased);
                        disc.sizeDelta = new Vector2(size, size);
                        image.color = Color.Lerp(new Color32(232, 232, 234, 255), new Color32(62, 68, 78, 255), Mathf.Clamp01(t * 2.5f));
                    }, () => { if (disc != null) Destroy(disc.gameObject); }));
                }
                else if (mark == 1)
                {
                    var ring = cells[i].Ring;
                    ring.localScale = Vector3.zero;
                    StartCoroutine(SceTween(alive, delay, .22f, t =>
                    {
                        if (ring == null) return;
                        float s = t < .65f ? Mathf.Lerp(.55f, 1.1f, t / .65f) : Mathf.Lerp(1.1f, 1, (t - .65f) / .35f);
                        ring.localScale = Vector3.one * s;
                    }, null));
                }
            };

            // Recorded mistake: the cell flashes salmon and fades to white in
            // 0.4 s (digit kept); the rightmost red heart pops, rises and fades.
            Action<int> mistakeFlash = i =>
            {
                if (MotionInstant) return;
                var view = cells[i];
                var flash = Panel(view.Rect, SumsMistakeEdge); flash.name = "CrossSums.Flash"; Stretch(flash);
                flash.GetComponent<Image>().raycastTarget = false;
                var inner = Panel(flash, SumsMistake); Stretch(inner); inner.offsetMin = new Vector2(4, 4); inner.offsetMax = new Vector2(-4, -4);
                inner.GetComponent<Image>().raycastTarget = false;
                flash.SetSiblingIndex(0);
                var group = flash.gameObject.AddComponent<CanvasGroup>();
                view.Digit.color = new Color32(255, 236, 232, 255);
                // Recorded: the salmon square also swells from 109 to 124 px
                // (x1.14) over the first 0.21 s while it fades in 0.4 s.
                StartCoroutine(SceTween(() => session == _screenSession && flash != null, .02f, .4f, t =>
                {
                    if (flash == null) return;
                    group.alpha = 1 - t;
                    float grow = Mathf.Clamp01(t / .52f);
                    flash.localScale = Vector3.one * Mathf.Lerp(1f, 1.14f, 1 - (1 - grow) * (1 - grow));
                    view.Digit.color = Color.Lerp(new Color32(255, 236, 232, 255), SumsInk, t);
                }, () => { if (flash != null) Destroy(flash.gameObject); }));
            };
            Action<int> loseHeart = k =>
            {
                k = Mathf.Clamp(k, 0, 2);
                hearts[k].color = SumsHeartLost;
                if (MotionInstant) return;
                var ghost = SceHeart(body, heartSprite, "CrossSums.HeartLost", 306 + k * 54, 320 + boardShift * .6f, 38, 34);
                ghost.color = PaperAccent;
                var rect = ghost.rectTransform; Vector2 home = rect.anchoredPosition;
                // Recorded (11.339-11.95 s): width 36 > 46 px (x1.28) by 0.16 s,
                // held to ~0.25 s, then shrinks to nothing at 0.6 s while the
                // centre rises 62 px, accelerating (~t^1.6). Colour stays opaque.
                StartCoroutine(SceTween(() => session == _screenSession && ghost != null, 0, .6f, t =>
                {
                    if (ghost == null) return;
                    float time = t * .6f, s;
                    if (time < .16f) { float g = time / .16f; s = Mathf.Lerp(1f, 1.28f, 1 - (1 - g) * (1 - g)); }
                    else if (time < .25f) s = 1.28f;
                    else { float g = (time - .25f) / .35f; s = Mathf.Lerp(1.28f, 0f, g * g * (3 - 2 * g)); }
                    rect.localScale = Vector3.one * s;
                    rect.anchoredPosition = home + new Vector2(0, 62f * Mathf.Pow(t, 1.6f));
                }, () => { if (ghost != null) Destroy(ghost.gameObject); }));
            };

            Action failFlow = null;
            Action checkSolved = () =>
            {
                if (!puzzle.IsSolved()) return;
                finished = true; Play(Sfx.Good);
                AnalyticsWin(id, null, level);
                Action praise = () => ShowResult(true, "Level " + level + " clear!", "Every row and column adds up.",
                    new[] { new Stat("Hearts left", _lives + " / 3") }, "NEXT LEVEL", nextLevel);
                // The APK has its own "Level complete!" popup before the
                // shared NextLevel transition (timings not recorded).
                StartCoroutine(ResultAfter(session, MotionInstant ? .1f : .75f, () => SumsLevelComplete(page, session, praise)));
            };

            float blockedUntil = 0f, sumsTapDelay = .75f; // APK tapDelayAfterWrongAction
            bool toldErase = false;
            tap = i =>
            {
                if (session != _screenSession || finished || _lives <= 0) return;
                if (!MotionInstant && Time.unscaledTime < blockedUntil) return;
                int r = i / 5, c = i % 5;
                if (puzzle.Marks[r, c] != 0) return;
                var before = puzzle.ExportMarks();
                var result = puzzle.Choose(r, c, _crossSumsConfirm);
                if (result == NumberSumsPuzzle.ChoiceResult.Ignored) return;
                if (result == NumberSumsPuzzle.ChoiceResult.Wrong)
                {
                    _lives = Mathf.Max(0, _lives - 1); _sumsMistakes++;
                    blockedUntil = Time.unscaledTime + sumsTapDelay;
                    save(); Play(Sfx.Bad);
                    mistakeFlash(i); loseHeart(_lives);
                    log();
                    if (_lives <= 0)
                    {
                        finished = true;
                        StartCoroutine(ResultAfter(session, MotionInstant ? 0 : .54f, failFlow)); // recorded 16.843 > 17.385 s
                    }
                    return;
                }
                save(); Play(_crossSumsConfirm ? Sfx.Place : Sfx.Tap);
                var after = puzzle.ExportMarks();
                resolveCell(i, 0);
                int order = 0;
                for (int k = 0; k < 25; k++)
                    if (k != i && after[k] != before[k]) resolveCell(k, .08f + order++ * .05f);
                paintTargets(true);
                log();
                checkSolved();
                // APK tip, shown once when only leftovers remain (Auto Finish off: our Extra/Ultra Hard).
                if (!finished && !toldErase && !MotionInstant && CrossSumsHintAdvisor.OnlyErasingLeft(puzzle))
                {
                    toldErase = true;
                    ShellToast(page, "To finish the level, erase the remaining numbers!", "erase", 2.2f);
                }
            };

            hint = () =>
            {
                if (session != _screenSession || finished || _lives <= 0) return;
                // Free hints first; at 0 the video badge plays a rewarded ad in
                // AdMob builds (granted directly where there are no ads).
                WithRewardedAd(hints <= 0, () =>
                {
                    if (finished || _lives <= 0) return;
                    var before = puzzle.ExportMarks();
                    // The original explains one logical step with a fixed tip; the
                    // advisor finds the open number such a tip decides and the move
                    // is applied like a player's choice (applying it is inferred).
                    int hr, hc, rule; bool keep, alongRow;
                    if (CrossSumsHintAdvisor.Find(puzzle, out hr, out hc, out keep, out rule, out alongRow))
                    {
                        if (puzzle.Choose(hr, hc, keep) != NumberSumsPuzzle.ChoiceResult.Correct) return;
                        if (!MotionInstant)
                        {
                            ShellToast(page, CrossSumsHintAdvisor.Message(rule, alongRow), null, 2.6f);
                            SumsHintFrame(fx, session, alongRow ? hr : 5 + hc, boardShift, 3.2f);
                        }
                        Debug.Log("ReferenceCrossSums hint rule=" + rule + " line=" + (alongRow ? "row" : "column") + " cell=" + (hr * 5 + hc) + " keep=" + keep);
                    }
                    else if (!puzzle.RevealHint()) return;
                    AnalyticsHint(id);
                    if (hints > 0) { hints--; SaveStore.SetInt(CrossSumsHintKey, hints); buildHint(); }
                    save(); Play(Sfx.Pop);
                    var after = puzzle.ExportMarks();
                    for (int k = 0; k < 25; k++)
                        if (after[k] != before[k])
                        {
                            resolveCell(k, 0);
                            if (!MotionInstant) UiMotion.Pulse(cells[k].Rect, .05f);
                        }
                    paintTargets(true);
                    log();
                    checkSolved();
                });
            };

            failFlow = () =>
            {
                if (session != _screenSession) return;
                ShowLevelFailed(
                    () =>
                    {
                        // SAVE ME: one heart back, keep the board (rewarded ad gated by ShowLevelFailed).
                        _lives = 1; finished = false; save(); paintHearts(); log();
                    },
                    () =>
                    {
                        // Recorded: the modal closes at once with white hearts and the
                        // level resets ~0.29 s later, before the final screen.
                        StartCoroutine(ResultAfter(session, MotionInstant ? 0 : .29f, () =>
                        {
                            resetLevel();
                            for (int k = 0; k < 25; k++) showCell(k);
                            paintTargets(false); paintHearts(); log();
                        }));
                    },
                    () => { resetLevel(); ShowReferenceCrossSums(); },
                    () => BackToLobby(id));
            };

            save(); log();
            if (puzzle.IsSolved()) checkSolved();
        }

        // Knob toggle: white knob with a light-blue ring slides along a light-blue
        // track; the knob carries the active tool, the free end shows the other.
        // Returns a setter (confirmMode, animate).
        private Action<bool, bool> SumsToggle(RectTransform body, float cy, Func<bool> flip)
        {
            // Paper pill: accent ring, surface track; the knob (accent disc) carries the active tool, the free end shows the other.
            const float bx = 187;   // left edge of the track
            var trackShadow = Panel(body, new Color(.14f, .1f, .15f, ReferenceDarkMode ? 0f : .18f)); trackShadow.name = "CrossSums.TrackShadow";
            Place(trackShadow, bx, cy - 49 + 6, 212, 98); ReviewPlate(trackShadow, trackShadow.GetComponent<Image>().color, 49); trackShadow.GetComponent<Image>().raycastTarget = false;
            var trackRing = Panel(body, PaperAccent); trackRing.name = "CrossSums.TrackRing";
            Place(trackRing, bx, cy - 49, 212, 98); ReviewPlate(trackRing, PaperAccent, 49); trackRing.GetComponent<Image>().raycastTarget = false;
            var track = Panel(body, PaperSurface); track.name = "CrossSums.Track";
            Place(track, bx + 3, cy - 46, 206, 92); ReviewPlate(track, PaperSurface, 46); track.GetComponent<Image>().raycastTarget = false;
            var eraseSprite = Art.ReferenceIcon("Erase"); var confirmSprite = Art.ReferenceIcon("PencilCircle");
            var freeIcon = new GameObject("CrossSums.FreeIcon", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            freeIcon.transform.SetParent(body, false); freeIcon.raycastTarget = false; freeIcon.preserveAspect = true; freeIcon.color = PaperText3;
            var knob = new GameObject("CrossSums.Knob", typeof(RectTransform)).GetComponent<RectTransform>();
            knob.SetParent(body, false); PlaceCentered(knob, bx + 53 - 46, cy - 46, 92, 92);
            var ring = Panel(knob, PaperAccent); ring.GetComponent<Image>().sprite = ReviewDisc(); ring.GetComponent<Image>().raycastTarget = false; Stretch(ring);
            var disc = Panel(knob, PaperAccent); disc.GetComponent<Image>().sprite = ReviewDisc(); disc.GetComponent<Image>().raycastTarget = false; Place(disc, 4, 4, 84, 84);
            var knobIcon = new GameObject("CrossSums.KnobIcon", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            knobIcon.transform.SetParent(knob, false); knobIcon.raycastTarget = false; knobIcon.preserveAspect = true; knobIcon.color = PaperOnAccent;
            Place(knobIcon.rectTransform, 22, 22, 48, 48);
            Action<bool, bool> set = null;
            int version = 0, session = _screenSession;
            set = (confirm, animate) =>
            {
                version++;
                int v = version;
                knobIcon.sprite = confirm ? confirmSprite : eraseSprite; knobIcon.enabled = knobIcon.sprite != null;
                freeIcon.sprite = confirm ? eraseSprite : confirmSprite; freeIcon.enabled = freeIcon.sprite != null;
                PlaceCentered(freeIcon.rectTransform, (confirm ? bx + 53 : bx + 159) - 27, cy - 27, 54, 54);
                float from = knob.anchoredPosition.x, to = (confirm ? bx + 158 : bx + 53);
                if (!animate || MotionInstant) { knob.anchoredPosition = new Vector2(to, knob.anchoredPosition.y); return; }
                // APK ToggleController.handleSlideDuration = 0.3 s.
                StartCoroutine(SceTween(() => session == _screenSession && version == v && knob != null, 0, .3f, t =>
                {
                    float e = 1 - (1 - t) * (1 - t);
                    knob.anchoredPosition = new Vector2(Mathf.Lerp(from, to, e), knob.anchoredPosition.y);
                }, null));
            };
            var hit = ReviewButton(body, "CrossSums.Mode", "", new Color(1, 1, 1, 0), () => set(flip(), true), bx - 12, cy - 64, 236, 128);
            hit.transition = Selectable.Transition.None;
            var scale = hit.GetComponent<PressScale>(); if (scale != null) Destroy(scale);
            return set;
        }

        // Green felt board with a darker rim, a soft shadow and a dashed stitch line (decoration only).
        private void SumsFeltBoard(RectTransform body, float x, float y, float w, float h)
        {
            var root = new GameObject("CrossSums.Felt", typeof(RectTransform)).GetComponent<RectTransform>();
            root.SetParent(body, false); Place(root, 0, 0, 720, 1612);
            var shadow = Panel(root, new Color(.14f, .1f, .15f, ReferenceDarkMode ? 0f : .22f)); Place(shadow, x, y + 12, w, h);
            ReviewPlate(shadow, shadow.GetComponent<Image>().color, 56); shadow.GetComponent<Image>().raycastTarget = false;
            var rim = Panel(root, SumsFeltEdge); Place(rim, x, y, w, h); ReviewPlate(rim, SumsFeltEdge, 56); rim.GetComponent<Image>().raycastTarget = false;
            var felt = Panel(root, SumsFelt); Place(felt, x + 4, y + 4, w - 8, h - 8); ReviewPlate(felt, SumsFelt, 52); felt.GetComponent<Image>().raycastTarget = false;
            // Dashed stitching, inset 22 from the edge, straight runs only.
            var stitch = new Color(1, 1, 1, .55f);
            const float inset = 22, dash = 14, gap = 12, thick = 3;
            for (float px = x + inset + 30; px + dash < x + w - inset - 30; px += dash + gap)
            {
                var top = Panel(root, stitch); Place(top, px, y + inset, dash, thick); top.GetComponent<Image>().raycastTarget = false;
                var bottom = Panel(root, stitch); Place(bottom, px, y + h - inset - thick, dash, thick); bottom.GetComponent<Image>().raycastTarget = false;
            }
            for (float py = y + inset + 30; py + dash < y + h - inset - 30; py += dash + gap)
            {
                var left = Panel(root, stitch); Place(left, x + inset, py, thick, dash); left.GetComponent<Image>().raycastTarget = false;
                var right = Panel(root, stitch); Place(right, x + w - inset - thick, py, thick, dash); right.GetComponent<Image>().raycastTarget = false;
            }
        }

        // Soft dark edge so white figures stay readable on the gold target tiles.
        private static void SumsLabelEdge(Text label)
        {
            var outline = UiMotion.Ensure<Outline>(label.gameObject);
            outline.effectColor = new Color(.35f, .22f, .04f, .55f); outline.effectDistance = new Vector2(1.5f, -1.5f);
        }

        // Not recorded: a completed row or column flashes a white frame (the
        // APK declares RowHighlighFrame / ColHighlighFrame objects).
        private void SumsLineFlash(RectTransform fx, int session, int line, float shift)
        {
            bool row = line < 5; int k = row ? line : line - 5;
            float x = row ? 24 : 137 + k * 112.5f, y = row ? 523 + k * 112 + shift : 411 + shift;
            float w = row ? 674 : 108, h = row ? 106 : 670;
            var frame = Panel(fx, Color.white); frame.name = "CrossSums.LineFrame"; Place(frame, x, y, w, h);
            ReviewPlate(frame, new Color(1, 1, 1, 0), 14); frame.GetComponent<Image>().raycastTarget = false;
            var edges = new RectTransform[4];
            for (int e = 0; e < 4; e++)
            {
                edges[e] = Panel(frame, Color.white); edges[e].GetComponent<Image>().raycastTarget = false;
                if (e == 0) Place(edges[e], 0, 0, w, 6); else if (e == 1) Place(edges[e], 0, h - 6, w, 6);
                else if (e == 2) Place(edges[e], 0, 0, 6, h); else Place(edges[e], w - 6, 0, 6, h);
            }
            var group = frame.gameObject.AddComponent<CanvasGroup>();
            StartCoroutine(SceTween(() => session == _screenSession && frame != null, 0, .45f, t =>
            {
                if (frame == null) return;
                group.alpha = t < .3f ? t / .3f : 1 - (t - .3f) / .7f;
            }, () => { if (frame != null) Destroy(frame.gameObject); }));
        }

        // Hint highlight: the APK RowHighlighFrame / ColHighlighFrame (#839FAB)
        // around the explained line, pulsing in from 20 % alpha over 0.5 s
        // (rowColHighlightPulseStartAlpha / PulseTime), held while the tip
        // shows, then faded. Frame geometry is our own.
        private void SumsHintFrame(RectTransform fx, int session, int line, float shift, float hold)
        {
            bool row = line < 5; int k = row ? line : line - 5;
            float x = row ? 24 : 137 + k * 112.5f, y = row ? 523 + k * 112 + shift : 411 + shift;
            float w = row ? 674 : 108, h = row ? 106 : 670;
            var frame = new GameObject("CrossSums.HintFrame", typeof(RectTransform), typeof(CanvasGroup)).GetComponent<RectTransform>();
            frame.SetParent(fx, false); Place(frame, x, y, w, h);
            Color edge = new Color32(131, 159, 171, 255);
            for (int e = 0; e < 4; e++)
            {
                var bar = Panel(frame, edge); bar.GetComponent<Image>().raycastTarget = false;
                if (e == 0) Place(bar, 0, 0, w, 7); else if (e == 1) Place(bar, 0, h - 7, w, 7);
                else if (e == 2) Place(bar, 0, 0, 7, h); else Place(bar, w - 7, 0, 7, h);
            }
            var group = frame.GetComponent<CanvasGroup>(); group.blocksRaycasts = false; group.alpha = .2f;
            StartCoroutine(SceTween(() => session == _screenSession && frame != null, 0, hold + .35f, t =>
            {
                if (frame == null) return;
                float time = t * (hold + .35f);
                group.alpha = time < .5f ? Mathf.Lerp(.2f, 1f, time / .5f) : time < hold ? 1f : 1f - (time - hold) / .35f;
            }, () => { if (frame != null) Destroy(frame.gameObject); }));
        }

        // APK Canvas/Popups/LevelComplete: light cover #E1F2F3 at 77 %, two
        // white glows and "Level complete!" in #075887 above the centre; then
        // the shared level-complete transition. Entry/hold times are ours.
        private void SumsLevelComplete(RectTransform page, int session, Action next)
        {
            if (session != _screenSession) return;
            if (MotionInstant) { next(); return; }
            var layer = new GameObject("CrossSums.LevelComplete", typeof(RectTransform), typeof(CanvasGroup)).GetComponent<RectTransform>();
            layer.SetParent(page, false); Place(layer, 0, 0, 720, ReviewHeight); layer.SetAsLastSibling();
            var cover = Panel(layer, new Color(225 / 255f, 242 / 255f, 243 / 255f, .77f)); Place(cover, -40, -120, 800, ReviewHeight + 240);
            cover.GetComponent<Image>().raycastTarget = true;
            float cy = ReviewHeight / 2 - 168;
            var glowSprite = Art.ReferenceIcon("Alone");
            for (int g = 0; g < 2; g++)
            {
                var glow = new GameObject("Glow", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                glow.transform.SetParent(layer, false); glow.raycastTarget = false;
                if (glowSprite != null) glow.sprite = glowSprite; else glow.sprite = ReviewDisc();
                glow.color = new Color(1, 1, 1, .85f);
                PlaceCentered(glow.rectTransform, 360 - (g == 0 ? 520 : 300), cy - (g == 0 ? 160 : 110), g == 0 ? 1040 : 600, g == 0 ? 320 : 220);
            }
            var title = ReviewText(layer, "Level complete!", 40, cy - 110, 640, 220, 96, new Color32(7, 88, 135, 255));
            title.alignment = TextAnchor.MiddleCenter; title.resizeTextForBestFit = true; title.resizeTextMinSize = 40; title.resizeTextMaxSize = 96;
            UiMotion.Fade(layer, .25f); UiMotion.Pop(title, .05f, .35f);
            StartCoroutine(ResultAfter(session, 1.5f, () => { if (layer != null) Destroy(layer.gameObject); next(); }));
        }

        // Heart icon: the APK Heart sprite when bundled, else a drawn heart.
        private static Graphic SceHeart(Transform parent, Sprite sprite, string name, float cx, float cy, float w, float h)
        {
            Graphic heart;
            if (sprite != null)
            {
                var image = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                image.sprite = sprite; image.preserveAspect = true; heart = image;
            }
            else heart = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(PointerHeartGraphic)).GetComponent<PointerHeartGraphic>();
            heart.transform.SetParent(parent, false); heart.raycastTarget = false;
            PlaceCentered(heart.rectTransform, cx - w / 2, cy - h / 2, w, h);
            return heart;
        }

        // Shared tween for the Cross Sums, Chess Puzzles and Escape reference
        // screens: waits `delay`, then calls step(0..1) each frame.
        private IEnumerator SceTween(Func<bool> alive, float delay, float duration, Action<float> step, Action done)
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

        // Recorded touch-down: the digit greys while the finger is down.
        private sealed class SumsPress : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
        {
            public Text Label;
            private bool _down;
            public void OnPointerDown(PointerEventData data)
            {
                if (Label == null || !Label.enabled || Label.color != SumsInk) return;
                _down = true; Label.color = SumsInkPressed;
            }
            public void OnPointerUp(PointerEventData data) { Release(); }
            public void OnPointerExit(PointerEventData data) { Release(); }
            private void Release()
            {
                if (!_down) return;
                _down = false;
                if (Label != null && Label.color == SumsInkPressed) Label.color = SumsInk;
            }
        }
    }
}
