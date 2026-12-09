using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace PocketArcade
{
    // Number Merge (115_NUMBERDROP) following the original APK prefab
    // (UIReview/apk-ui-analysis-20261125/115_NUMBERDROP.md) and the decoded
    // poster: charcoal page #2D2F37, frame #232529 around five alternating
    // columns #303437 / #35393E, the serialized 24-colour block palette with
    // white outlined numbers, Undo power button top-left (no label), the
    // upcoming block top-right at 0.7 scale, a ghost block (alpha 0.5) and a
    // tinted light lane in the chosen column, 0.13 s drop, 0.14 s land bounce,
    // "Combo xN!" (#FFB178), the red top warning and the red "can't move"
    // frame (#902F30) before the score Game Over card. Rules:
    // NumberDropRefBoard (numberdrop.v2; old numberdrop.v1 untouched).
    public sealed partial class PocketArcadeApp
    {
        private NumberDropRefBoard _numberDropRef;

        private static readonly Color DropColumnA = Grape.C(0x2E1D14);    // dark wood lanes
        private static readonly Color DropColumnB = Grape.C(0x3A261A);
        private static readonly Color DropFrame = Grape.C(0x8A5A32);      // wooden frame
        private static readonly Color DropFrameFail = new Color32(144, 47, 48, 255); // cantMoveFrameColor #902F30
        private static readonly Color DropLaneLine = Grape.C(0xB8892E);   // gold lane separators
        private static readonly Color DropComboValue = new Color32(255, 177, 120, 255); // ComboInfo/Value #FFB178

        // Paper block palette, 2 ... 2^24: cream, gold, amber, green, blue, rose, burgundy, then more colours.
        private static readonly Color32[] DropTypeColors =
        {
            new Color32(242, 230, 201, 255), new Color32(230, 200, 119, 255), new Color32(201, 138, 61, 255), new Color32(78, 155, 115, 255),
            new Color32(74, 125, 181, 255), new Color32(196, 73, 95, 255), new Color32(122, 31, 61, 255), new Color32(63, 143, 149, 255),
            new Color32(126, 95, 168, 255), new Color32(224, 122, 95, 255), new Color32(138, 154, 63, 255), new Color32(86, 112, 140, 255),
            new Color32(216, 107, 154, 255), new Color32(138, 90, 58, 255), new Color32(47, 111, 87, 255), new Color32(75, 79, 158, 255),
            new Color32(184, 150, 46, 255), new Color32(46, 125, 154, 255), new Color32(168, 72, 106, 255), new Color32(107, 142, 78, 255),
            new Color32(154, 91, 46, 255), new Color32(91, 95, 151, 255), new Color32(58, 107, 117, 255), new Color32(139, 58, 98, 255)
        };

        private static Color DropTileColor(int power)
        {
            return DropTypeColors[Mathf.Clamp(power - 1, 0, DropTypeColors.Length - 1)];
        }

        // Dark ink on light blocks, white on dark ones.
        private static Color NumGameTileInk(int power)
        {
            return DropTileColor(power).grayscale > .55f ? Grape.C(0x2A1B26) : Color.white;
        }

        private static string NumbersLabel(int power)
        {
            long value = 1L << Mathf.Clamp(power, 0, 40);
            if (value >= 1000000) return (value / 1048576) + "M";
            if (value >= 100000) return (value / 1024) + "K";
            return value.ToString();
        }

        private sealed class DropView
        {
            public RectTransform Page, Area, Fx, FrameRect, Lane, Ghost, Hover, Preview, Warning;
            public Image FrameImage;
            public float Col, Tile;
            public int Rows;
            public readonly Dictionary<int, RectTransform> Tiles = new Dictionary<int, RectTransform>();
            public int FlightToken;
            public Vector2 CellPos(int i) { return new Vector2((i % NumberDropRefBoard.Columns + .5f) * Col, -(i / NumberDropRefBoard.Columns + 1.5f) * Col); }
            public Vector2 HoverPos(int col) { return new Vector2((col + .5f) * Col, -.5f * Col); }
        }

        private void ShowReferenceNumberDrop()
        {
            int session = ++_screenSession;
            const string id = "115_NUMBERDROP";
            const string saveKey = "numberdrop.v2";
            int tier = Mathf.Clamp(ReferenceDifficultyFor(id), 0, 4);
            if (_numberDropRef == null || _numberDropRef.Tier != tier)
            {
                try { _numberDropRef = NumberDropRefBoard.FromSave(SaveStore.Load<NumberDropRefSave>(saveKey)); if (_numberDropRef.Tier != tier) throw new ArgumentException("tier"); }
                catch (ArgumentException) { _numberDropRef = new NumberDropRefBoard(Environment.TickCount, tier); }
            }
            var board = _numberDropRef;
            Action save = () => SaveStore.Write(saveKey, board.Save());
            Action newBoard = () => { _numberDropRef = new NumberDropRefBoard(Environment.TickCount, tier); SaveStore.Write(saveKey, _numberDropRef.Save()); };
            Action fresh = () => { newBoard(); ShowReferenceNumberDrop(); };
            bool busy = false, finished = false, sparkled = false;
            int selectedCol = 2, lastCombo = 0, bestAtStart = Mathf.Max(0, Best(id + ".score"));
            float H = ReviewHeight, k = H / 1931f;

            // ---- Page, shell header ----
            var page = NumGamePage("Reference.NumberDrop");
            _back = () => BackToLobby(id);
            NumGameHeaderButtons(page, "NumberDrop.Back", () => BackToLobby(id), "NumberDrop.Restart",
                () => { if (!busy) Confirm("New game?", "Start a new board? Your best score is kept.", () => { fresh(); AnalyticsRestart(id); }); });
            var pills = NumGameStatPlate(page, PaperT(SortDifficultyNames[tier] + " mode", SortDifficultyNames[tier] + " MODE"), board.Score.ToString(),
                PaperT("All time", "ALL TIME"), Mathf.Max(board.Score, bestAtStart).ToString());

            // ---- Upcoming block (top centre) and Undo (bottom centre, paper tool) ----
            float powerSize = 104;
            float rowCy = Mathf.Max(318 * k, 232);
            float toolTop = H - 190;
            Action undo = null;
            var undoView = NumGameTool(page, "NumberDrop.Undo", "Undo", "Undo", 308, toolTop, () => undo());
            NumGameCountDot(undoView.Button.transform, board.UndosLeft, powerSize, out undoView.Badge, out undoView.BadgeText);

            // ---- Frame and columns ----
            float pad = Mathf.Clamp(24 * k, 14, 24);
            float frameW = Mathf.Min(822 * k, 704);
            // frameW is clamped to 704 so the tray never exceeds the 720 page.
            float col = (frameW - 2 * pad) / NumberDropRefBoard.Columns;
            float topLimit = rowCy + powerSize / 2 + 18, bottomLimit = toolTop - 36;
            float frameH = (board.Rows + 1) * col + 2 * pad;
            if (frameH > bottomLimit - topLimit)
            {
                col = (bottomLimit - topLimit - 2 * pad) / (board.Rows + 1);
                frameW = col * NumberDropRefBoard.Columns + 2 * pad; frameH = bottomLimit - topLimit;
            }
            float frameTop = Mathf.Clamp(H / 2 + 150 * k - frameH / 2, topLimit, bottomLimit - frameH);
            float frameX = (720 - frameW) / 2;
            var v = new DropView { Page = page, Col = col, Tile = col * .92f, Rows = board.Rows };
            var frameShadow = Panel(page, new Color(.14f, .1f, .15f, ReferenceDarkMode ? 0f : .20f)); frameShadow.name = "NumberDrop.FrameShadow";
            Place(frameShadow, frameX, frameTop + 10, frameW, frameH); ReviewPlate(frameShadow, frameShadow.GetComponent<Image>().color, 34);
            frameShadow.GetComponent<Image>().raycastTarget = false;
            var frame = Panel(page, DropFrame); frame.name = "NumberDrop.Frame"; Place(frame, frameX, frameTop, frameW, frameH);
            ReviewPlate(frame, DropFrame, 34); frame.GetComponent<Image>().raycastTarget = false;
            var trim = Panel(page, Grape.C(0x24150C)); trim.name = "NumberDrop.Trim"; trim.GetComponent<Image>().raycastTarget = false;
            Place(trim, frameX + pad - 3, frameTop + pad - 3, col * NumberDropRefBoard.Columns + 6, col * (board.Rows + 1) + 6);
            v.FrameRect = frame; v.FrameImage = frame.GetComponent<Image>();
            float areaW = col * NumberDropRefBoard.Columns, areaH = col * (board.Rows + 1);
            var area = Panel(page, new Color(0, 0, 0, 0)); area.name = "NumberDrop.Board"; Place(area, frameX + pad, frameTop + pad, areaW, areaH);
            v.Area = area;
            for (int c = 0; c < NumberDropRefBoard.Columns; c++)
            {
                var lane = Panel(area, c % 2 == 0 ? DropColumnA : DropColumnB); lane.name = "NumberDrop.ColumnBg." + c;
                lane.GetComponent<Image>().raycastTarget = false; Place(lane, c * col, 0, col, areaH);
                var guide = GrapeImage(lane, "Grape.LaneLine", null, DropLaneLine);
                Place(guide.rectTransform, 0, 0, Mathf.Max(2, 3 * k), areaH);
            }
            // Top warning (TopWarning: red gradient #FF0000 + thin top bar), pulsing when a column is nearly full.
            var warning = new GameObject("NumberDrop.TopWarning", typeof(RectTransform), typeof(CanvasGroup)).GetComponent<RectTransform>();
            warning.SetParent(area, false); Place(warning, 0, 0, areaW, areaH); v.Warning = warning;
            var warnGradient = NumbersImage(warning, Art.ReferenceIcon("GradienteBiancoVerticale1"), new Color(1, 0, 0, 1));
            Place(warnGradient.rectTransform, 0, col, areaW, Mathf.Min(areaH - col, 156.9f * k * 1.2f));
            var warnBar = NumbersImage(warning, null, new Color(1, 0, 0, 1)); Place(warnBar.rectTransform, 0, col, areaW, Mathf.Max(6, 10.9f * k));
            warning.GetComponent<CanvasGroup>().alpha = 0; warning.GetComponent<CanvasGroup>().blocksRaycasts = false;
            // Light lane (tutorial BGPlace: GradienteBiancoVerticale1 tinted with the block colour, flipped) and ghost block.
            var laneImage = NumbersImage(area, Art.ReferenceIcon("GradienteBiancoVerticale1"), Color.white); laneImage.name = "NumberDrop.Lane";
            v.Lane = laneImage.rectTransform; v.Lane.localRotation = Quaternion.Euler(0, 0, 180);
            var tileLayer = new GameObject("NumberDrop.Tiles", typeof(RectTransform)).GetComponent<RectTransform>();
            tileLayer.SetParent(area, false); Place(tileLayer, 0, 0, areaW, areaH);
            var fx = new GameObject("NumberDrop.Fx", typeof(RectTransform)).GetComponent<RectTransform>();
            fx.SetParent(area, false); Place(fx, 0, 0, areaW, areaH); v.Fx = fx;

            // Column buttons for tests and accessibility (pointer input goes to the board's drag handler).
            Action<int> drop = null;
            for (int c = 0; c < NumberDropRefBoard.Columns; c++)
            {
                int column = c;
                var b = ReviewButton(area, "NumberDrop.Column." + c, "", new Color(0, 0, 0, 0), () => drop(column), c * col, 0, col, areaH);
                b.image.raycastTarget = false;
                foreach (var g in b.GetComponentsInChildren<Graphic>()) g.raycastTarget = false;
            }
            area.GetComponent<Image>().raycastTarget = true; area.SetAsLastSibling();

            Func<bool> alive = () => session == _screenSession && page != null;
            Func<int, RectTransform> makeTile = power =>
            {
                var tile = NumbersTile(tileLayer, power, v.Tile, DropTileColor(power), Color.white, true);
                return tile;
            };
            Action<RectTransform, int> placeAt = (tile, cell) => { tile.anchoredPosition = v.CellPos(cell); };

            Action rebuild = () =>
            {
                foreach (var t in v.Tiles.Values) if (t != null) Destroy(t.gameObject);
                v.Tiles.Clear();
                int highest = board.HighestCell;
                for (int i = 0; i < board.Count; i++)
                {
                    if (board.Cells[i] == 0) continue;
                    var tile = makeTile(board.Cells[i]); tile.name = "NumberDrop.Cell." + i; placeAt(tile, i); v.Tiles[i] = tile;
                    if (i == highest && board.Cells[i] >= 7) NumbersCrown(tile, v.Tile); // designed: highest-block marking (MarkAsHighest)
                }
            };

            Action updateGuides = () =>
            {
                // Ghost block where the hovering block would land, lane between them.
                if (v.Ghost != null) { Destroy(v.Ghost.gameObject); v.Ghost = null; }
                bool show = !finished && !busy && v.Hover != null;
                int row = board.LandingRow(selectedCol);
                Color tint = DropTileColor(board.CurrentPower);
                if (show && row >= 0)
                {
                    v.Ghost = NumbersTile(tileLayer, board.CurrentPower, v.Tile, tint, Color.white, true);
                    v.Ghost.name = "NumberDrop.Ghost"; placeAt(v.Ghost, row * NumberDropRefBoard.Columns + selectedCol);
                    var group = v.Ghost.gameObject.AddComponent<CanvasGroup>(); group.alpha = .5f; group.blocksRaycasts = false; // ghostBlockAlpha 0.5
                    v.Ghost.SetAsFirstSibling();
                }
                laneImage.enabled = show;
                if (show)
                {
                    float laneBottom = row >= 0 ? (row + 1) * col : col;
                    float laneTop = col * .5f;
                    laneImage.color = new Color(tint.r, tint.g, tint.b, .42f);
                    PlaceCentered(v.Lane, selectedCol * col + (col - v.Tile) / 2, laneTop, v.Tile, Mathf.Max(col * .5f, laneBottom - laneTop));
                }
                if (v.Hover != null) v.Hover.anchoredPosition = v.HoverPos(selectedCol);
            };

            Action makeHover = () =>
            {
                if (v.Hover != null) Destroy(v.Hover.gameObject);
                v.Hover = makeTile(board.CurrentPower); v.Hover.name = "NumberDrop.Current"; v.Hover.anchoredPosition = v.HoverPos(selectedCol);
            };
            Action makePreview = () =>
            {
                if (v.Preview != null) Destroy(v.Preview.gameObject);
                float size = v.Tile * .7f; // previewBlockScale 0.7
                var p = NumbersTile(page, board.NextPower, v.Tile, DropTileColor(board.NextPower), Color.white, true); p.name = "NumberDrop.Next";
                p.anchorMin = p.anchorMax = new Vector2(0, 1); p.pivot = new Vector2(.5f, .5f);
                p.anchoredPosition = new Vector2(360, -rowCy); p.localScale = Vector3.one * .7f;
                v.Preview = p;
            };

            Action updateWarning = () =>
            {
                var group = warning.GetComponent<CanvasGroup>();
                if (finished) { group.alpha = 1; warnGradient.color = new Color(1, 0, 0, .5f); warnBar.color = new Color(1, 0, 0, .5f); return; }
                warnGradient.color = new Color(1, 0, 0, .1f); warnBar.color = new Color(1, 0, 0, .14f);
                group.alpha = board.Warning ? 1 : 0;
            };

            Action log = () =>
            {
                Debug.Log("ReferenceNumberDrop tier=" + tier + " rows=" + board.Rows + " score=" + board.Score + " best=" + Mathf.Max(0, Best(id + ".score"))
                    + " current=" + NumberDropRefBoard.Value(board.CurrentPower) + " next=" + NumberDropRefBoard.Value(board.NextPower)
                    + " undos=" + board.UndosLeft + " drops=" + board.Drops + " combo=" + lastCombo + " min=" + NumberDropRefBoard.Value(board.MinPower)
                    + " warning=" + board.Warning + " over=" + board.IsOver
                    + " cells=" + string.Join(",", Array.ConvertAll(board.Cells, p => NumberDropRefBoard.Value(p).ToString())));
            };

            Action updateScores = () =>
            {
                if (board.Score > Best(id + ".score")) RecordBest(id + ".score", board.Score, false);
                pills[0].text = board.Score.ToString();
                pills[1].text = Mathf.Max(0, Best(id + ".score")).ToString();
                if (!sparkled && board.Score > bestAtStart && bestAtStart > 0)
                {
                    sparkled = true;
                    if (!MotionInstant) NumbersSparkle(page, 447, 124, PaperAccent);
                }
                NumGameToolActive(undoView, board.CanUndo && !finished);
                if (undoView.BadgeText != null) undoView.BadgeText.text = board.UndosLeft.ToString();
            };

            Action showGameOver = () =>
            {
                finished = true; busy = false;
                updateGuides(); updateWarning();
                if (v.Hover != null) { Destroy(v.Hover.gameObject); v.Hover = null; }
                int score = board.Score, best = Mathf.Max(0, Best(id + ".score"));
                Play(Sfx.Bad);
                if (!MotionInstant)
                {
                    // cantMoveFadeDuration 0.2: the frame turns red; GameOver curtains #935B9726.
                    StartCoroutine(NumbersTween(alive, .2f, t => { if (v.FrameImage != null) v.FrameImage.color = Color.Lerp(DropFrame, DropFrameFail, t); }));
                    var curtain = Panel(area, new Color32(147, 91, 151, 38)); curtain.name = "NumberDrop.Curtain"; curtain.GetComponent<Image>().raycastTarget = false;
                    Place(curtain, 0, 0, areaW, areaH); UiMotion.Fade(curtain, .2f);
                }
                else v.FrameImage.color = DropFrameFail;
                Debug.Log("ReferenceNumberDrop gameover score=" + score + " best=" + best);
                StartCoroutine(ResultAfter(session, MotionInstant ? 0 : 1.1f, () => NumbersGameOver("NumberDrop", tier, score, best, score > 0 && score >= best && score > bestAtStart,
                    () => { fresh(); AnalyticsNextLevel(id); }, () => { newBoard(); BackToLobby(id); })));
            };

            Action afterMove = () =>
            {
                rebuild();
                busy = false;
                updateScores(); save();
                AnalyticsScore(id, board.Score);
                if (board.IsOver) { log(); AnalyticsLoss(id, board.Score); showGameOver(); return; }
                updateWarning();
                // previewToDropPointMoveTime 0.5: the upcoming block travels to the drop point; newPreviewBlockScaleIn 0.3 s after 0.1 s.
                if (MotionInstant) { makeHover(); makePreview(); updateGuides(); log(); return; }
                int token = ++v.FlightToken;
                var flyer = v.Preview; v.Preview = null;
                makePreview(); var newPreview = v.Preview; newPreview.localScale = Vector3.zero;
                StartCoroutine(NumbersTween(alive, .3f, t => { if (newPreview != null) newPreview.localScale = Vector3.one * .7f * NumbersEaseOutBack(t); }, .1f));
                if (flyer != null)
                {
                    flyer.SetParent(tileLayer, true);
                    Vector2 from = flyer.anchoredPosition, to = v.HoverPos(selectedCol);
                    StartCoroutine(NumbersTween(alive, .5f, t =>
                    {
                        if (flyer == null || token != v.FlightToken) return;
                        float e = 1 - (1 - t) * (1 - t) * (1 - t);
                        flyer.anchoredPosition = Vector2.Lerp(from, to, e); flyer.localScale = Vector3.one * Mathf.Lerp(.7f, 1, e);
                    }, 0, () => { if (flyer != null) Destroy(flyer.gameObject); if (token == v.FlightToken) { makeHover(); updateGuides(); } }));
                }
                else { makeHover(); updateGuides(); }
                log();
            };

            drop = c =>
            {
                if (session != _screenSession || busy || finished || _root.Find("ConfirmationOverlay") != null) return;
                if (c < 0 || c >= NumberDropRefBoard.Columns) return;
                if (!board.CanDrop(c)) { Play(Sfx.Bad); if (!MotionInstant) NumbersShakeColumn(v, c); return; }
                selectedCol = c;
                // A drop during the upcoming-block flight finishes the flight at once.
                v.FlightToken++;
                foreach (Transform child in tileLayer) if (child.name == "NumberDrop.Next") Destroy(child.gameObject);
                if (v.Hover == null) makeHover();
                var hover = v.Hover; v.Hover = null;
                hover.anchoredPosition = v.HoverPos(c);
                if (!board.Drop(c)) { v.Hover = hover; return; }
                lastCombo = board.LastCombo;
                var steps = new List<NumberDropRefStep>(board.LastSteps);
                if (MotionInstant) { Destroy(hover.gameObject); Play(steps.Count > 1 ? Sfx.Merge : Sfx.Place); afterMove(); return; }
                busy = true; updateGuides();
                StartCoroutine(NumberDropPlay(v, alive, steps, hover, makeTile, board.LastNewHigh && board.HighPower >= 7, board.HighestCell, afterMove));
            };

            undo = () =>
            {
                if (session != _screenSession || busy || finished || !board.CanUndo) return;
                if (!board.Undo()) return;
                Play(Sfx.Tap); // undoSound Terra_1
                v.FlightToken++;
                rebuild(); makeHover(); makePreview(); updateScores(); updateWarning(); updateGuides(); save(); lastCombo = 0; log();
                AnalyticsScore(id, board.Score);
            };

            // Drag to choose the column, release to drop (tutorial steps 1-2).
            var input = UiMotion.Ensure<NumbersDragInput>(area.gameObject);
            input.Down = p => { if (busy || finished) return; selectedCol = Mathf.Clamp(Mathf.FloorToInt(p.x / col), 0, NumberDropRefBoard.Columns - 1); updateGuides(); };
            input.Move = p =>
            {
                if (busy || finished) return;
                int c = Mathf.Clamp(Mathf.FloorToInt(p.x / col), 0, NumberDropRefBoard.Columns - 1);
                if (c != selectedCol) { selectedCol = c; updateGuides(); }
            };
            input.Up = p => { if (busy || finished) return; drop(selectedCol); };

            rebuild(); makePreview();
            if (!board.IsOver) makeHover();
            updateScores(); updateWarning(); updateGuides();
            if (!MotionInstant) StartCoroutine(NumberDropWarningPulse(v, alive, () => finished));
            save(); log();
            if (board.IsOver) showGameOver();
        }

        // Replays the model steps: drop, land bounce, merges (slide in, pop,
        // combo), falls and eliminations.
        private IEnumerator NumberDropPlay(DropView v, Func<bool> alive, List<NumberDropRefStep> steps, RectTransform hover, Func<int, RectTransform> makeTile,
            bool newHigh, int highestCell, Action done)
        {
            RectTransform moving = hover;
            foreach (var step in steps)
            {
                if (!alive()) yield break;
                if (step.Kind == NumberDropRefStep.Land)
                {
                    Vector2 from = moving.anchoredPosition, to = v.CellPos(step.Target);
                    float rows = Mathf.Abs(to.y - from.y) / v.Col;
                    float duration = .13f + .012f * rows; // dropDuration 0.13
                    yield return NumbersTween(alive, duration, t => { if (moving != null) moving.anchoredPosition = Vector2.Lerp(from, to, t * t); });
                    if (moving == null) yield break;
                    moving.name = "NumberDrop.Cell." + step.Target;
                    v.Tiles[step.Target] = moving;
                    Play(Sfx.Place);
                    NumberDropLandFx(v, to);
                    var landed = moving; moving = null;
                    // landBounceHeight 0.06, landBounceDuration 0.14
                    StartCoroutine(NumbersTween(alive, .14f, t => { if (landed != null) landed.anchoredPosition = to + new Vector2(0, Mathf.Sin(t * Mathf.PI) * .06f * v.Col); }));
                    yield return new WaitForSeconds(.08f);
                }
                else if (step.Kind == NumberDropRefStep.Merge)
                {
                    Vector2 target = v.CellPos(step.Target);
                    var sources = new List<RectTransform>();
                    foreach (int f in step.From) { RectTransform t; if (v.Tiles.TryGetValue(f, out t) && t != null) { sources.Add(t); v.Tiles.Remove(f); } }
                    if (moving != null) { sources.Add(moving); moving = null; }
                    var starts = new List<Vector2>(); foreach (var s in sources) starts.Add(s.anchoredPosition);
                    Play(Sfx.Pop); // preMergeSound
                    yield return NumbersTween(alive, .12f, t =>
                    {
                        float e = t * t;
                        for (int i = 0; i < sources.Count; i++) if (sources[i] != null) { sources[i].anchoredPosition = Vector2.Lerp(starts[i], target, e); sources[i].localScale = Vector3.one * Mathf.Lerp(1, .85f, e); }
                    });
                    foreach (var s in sources) if (s != null) Destroy(s.gameObject);
                    RectTransform result;
                    if (v.Tiles.TryGetValue(step.Target, out result) && result != null) Destroy(result.gameObject);
                    result = makeTile(step.Power); result.name = "NumberDrop.Cell." + step.Target; result.anchoredPosition = target;
                    v.Tiles[step.Target] = result;
                    Play(Sfx.Merge); // mergeSound
                    NumberDropMergeFx(v, target, DropTileColor(step.Power));
                    NumbersFlyText(v.Fx, "+" + step.Points, target + new Vector2(0, v.Col * .35f), Color.white, Mathf.RoundToInt(v.Col * .3f));
                    var popped = result;
                    StartCoroutine(NumbersTween(alive, .2f, t => { if (popped != null) popped.localScale = Vector3.one * (t < .45f ? Mathf.Lerp(.85f, 1.16f, t / .45f) : Mathf.Lerp(1.16f, 1, (t - .45f) / .55f)); }));
                    if (step.Combo >= 2) NumberDropCombo(v, step.Combo);
                    yield return new WaitForSeconds(.12f);
                }
                else if (step.Kind == NumberDropRefStep.Fall)
                {
                    var movers = new List<RectTransform>(); var from = new List<Vector2>(); var to = new List<Vector2>(); var dest = new List<int>();
                    for (int i = 0; i < step.From.Length; i++)
                    {
                        RectTransform t;
                        if (!v.Tiles.TryGetValue(step.From[i], out t) || t == null) continue;
                        movers.Add(t); from.Add(t.anchoredPosition); to.Add(v.CellPos(step.To[i])); dest.Add(step.To[i]);
                    }
                    foreach (int f in step.From) v.Tiles.Remove(f);
                    for (int i = 0; i < movers.Count; i++) { v.Tiles[dest[i]] = movers[i]; movers[i].name = "NumberDrop.Cell." + dest[i]; }
                    yield return NumbersTween(alive, .14f, t =>
                    {
                        float e = t * t;
                        for (int i = 0; i < movers.Count; i++) if (movers[i] != null) movers[i].anchoredPosition = Vector2.Lerp(from[i], to[i], e);
                    });
                    if (movers.Count > 0) Play(Sfx.Place);
                    // softLandBounceHeight 0.04 / softLandBounceDuration 0.10 (APK data); using
                    // it for blocks settling after a merge is our reading of "soft land".
                    for (int i = 0; i < movers.Count; i++)
                    {
                        var settled = movers[i]; var rest = to[i];
                        StartCoroutine(NumbersTween(alive, .1f, t => { if (settled != null) settled.anchoredPosition = rest + new Vector2(0, Mathf.Sin(t * Mathf.PI) * .04f * v.Col); }));
                    }
                }
                else if (step.Kind == NumberDropRefStep.Eliminate)
                {
                    // EliminationEffect (ring, glow, beam, dots) on every removed block; eliminationSound "Win".
                    Play(Sfx.Win);
                    var gone = new List<RectTransform>();
                    foreach (int f in step.From)
                    {
                        RectTransform t;
                        if (v.Tiles.TryGetValue(f, out t) && t != null) { gone.Add(t); NumberDropEliminateFx(v, t.anchoredPosition, DropTileColor(step.Power - 1)); }
                        v.Tiles.Remove(f);
                    }
                    yield return NumbersTween(alive, .3f, t => { foreach (var g in gone) if (g != null) g.localScale = Vector3.one * (1 - t); });
                    foreach (var g in gone) if (g != null) Destroy(g.gameObject);
                }
            }
            if (moving != null) Destroy(moving.gameObject);
            if (newHigh && highestCell >= 0 && alive())
            {
                // NewHighNumberEffect ring + newHighSound "Success".
                Play(Sfx.Good);
                NumbersRing(v.Fx, v.CellPos(highestCell), v.Tile * 1.1f, Color.white);
            }
            yield return new WaitForSeconds(.05f);
            if (alive()) done();
        }

        private IEnumerator NumberDropWarningPulse(DropView v, Func<bool> alive, Func<bool> finished)
        {
            // topWarningFrequencyWhenJustWarning 2.5, bar alpha 0.2-0.5, gradient alpha 0.1-0.3.
            var images = v.Warning.GetComponentsInChildren<Image>();
            float time = 0;
            while (alive())
            {
                time += Time.unscaledDeltaTime;
                if (!finished() && images.Length >= 2)
                {
                    float s = .5f + .5f * Mathf.Sin(time * Mathf.PI * 2.5f); // designed reading of "frequency 2.5"
                    images[0].color = new Color(1, 0, 0, Mathf.Lerp(.1f, .3f, s));
                    images[1].color = new Color(1, 0, 0, Mathf.Lerp(.2f, .5f, s));
                }
                yield return null;
            }
        }

        private void NumberDropLandFx(DropView v, Vector2 at)
        {
            if (MotionInstant) return;
            // Tutorial PlaceEffect: three small white squares (8, 6, 4) under the block.
            float[] sizes = { 8, 6, 4 }; float[] xs = { -.3f, .04f, .33f };
            for (int i = 0; i < 3; i++)
            {
                var sq = NumbersFxSquare(v.Fx, Color.white, at.x + xs[i] * v.Tile, -at.y + v.Tile * .45f, sizes[i] * v.Col / 42f);
                var p = sq.gameObject.AddComponent<NutsFxParticle>();
                p.Velocity = new Vector2(xs[i] * 160, 60 + i * 20); p.Gravity = 260; p.Life = .45f; p.FadeOut = .3f; p.Spin = 90;
            }
        }

        private void NumberDropMergeFx(DropView v, Vector2 at, Color tint)
        {
            if (MotionInstant) return;
            var glow = NutsFxImage(v.Fx, Art.Glow, new Color(1, 1, 1, .8f), at.x, -at.y, v.Tile * 1.5f, v.Tile * 1.5f);
            var g = glow.gameObject.AddComponent<NutsFxParticle>(); g.Life = .35f; g.FadeIn = .04f; g.FadeOut = .25f; g.Grow = .4f;
            // Tutorial SquareMergeEffect x6: white squares bursting out.
            for (int i = 0; i < 6; i++)
            {
                float a = i * Mathf.PI * 2 / 6 + .4f;
                var sq = NumbersFxSquare(v.Fx, i % 2 == 0 ? Color.white : Color.Lerp(tint, Color.white, .5f), at.x + Mathf.Cos(a) * v.Tile * .3f, -at.y - Mathf.Sin(a) * v.Tile * .3f, v.Col * .1f);
                var p = sq.gameObject.AddComponent<NutsFxParticle>();
                p.Velocity = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * v.Col * 2.2f; p.Life = .45f; p.FadeOut = .3f; p.Spin = 200;
            }
        }

        private void NumberDropEliminateFx(DropView v, Vector2 at, Color tint)
        {
            if (MotionInstant) return;
            var beam = NutsFxImage(v.Fx, Art.Glow, new Color(1, 1, 1, .7f), at.x, -at.y, v.Tile * .5f, v.Col * 3);
            var b = beam.gameObject.AddComponent<NutsFxParticle>(); b.Life = .5f; b.FadeOut = .35f;
            NumbersRing(v.Fx, at, v.Tile, Color.Lerp(tint, Color.white, .4f));
            for (int i = 0; i < 6; i++)
            {
                var star = NutsFxStar(v.Fx, Color.white, at.x, -at.y, 10 + i * 2);
                var p = star.gameObject.AddComponent<NutsFxParticle>();
                float a = i * Mathf.PI / 3;
                p.Velocity = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 150; p.Life = .5f; p.FadeOut = .3f; p.Spin = 180;
            }
        }

        // ComboInfo: "Combo" (white, grey outline) + "xN!" (#FFB178); scale-in 0.2 s, value 0.18 s after 0.1 s.
        private void NumberDropCombo(DropView v, int combo)
        {
            var old = v.Page.Find("NumberDrop.Combo"); if (old != null) Destroy(old.gameObject);
            var layer = new GameObject("NumberDrop.Combo", typeof(RectTransform), typeof(CanvasGroup)).GetComponent<RectTransform>();
            layer.SetParent(v.Page, false);
            Vector3 corner = v.Area.TransformPoint(new Vector3(v.Area.rect.width / 2, -v.Area.rect.height * .42f, 0));
            Vector3 local = v.Page.InverseTransformPoint(corner);
            Place(layer, 10, -local.y - 60, 700, 120);
            var word = ReviewText(layer, "Combo", 60, 0, 330, 120, 76, Color.white); word.alignment = TextAnchor.MiddleRight;
            NumbersOutline(word, 3);
            var value = ReviewText(layer, "x" + combo + "!", 400, -6, 260, 130, 104, DropComboValue); value.alignment = TextAnchor.MiddleLeft;
            NumbersOutline(value, 3);
            if (MotionInstant) { Destroy(layer.gameObject, .1f); return; }
            word.transform.localScale = Vector3.zero; value.transform.localScale = Vector3.zero;
            Func<bool> alive = () => layer != null;
            StartCoroutine(NumbersTween(alive, .2f, t => { if (word != null) word.transform.localScale = Vector3.one * NumbersEaseOutBack(t); }));
            StartCoroutine(NumbersTween(alive, .18f, t => { if (value != null) value.transform.localScale = Vector3.one * NumbersEaseOutBack(t); }, .1f));
            for (int i = 0; i < 8; i++)
            {
                float a = i * Mathf.PI / 4;
                var star = NutsFxStar(layer, i % 2 == 0 ? Color.white : DropComboValue, 530 + Mathf.Cos(a) * 30, 60 - Mathf.Sin(a) * 30, 14);
                var p = star.gameObject.AddComponent<NutsFxParticle>(); p.Delay = .1f;
                p.Velocity = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 170; p.Life = .55f; p.FadeOut = .3f; p.Spin = 160;
            }
            StartCoroutine(ShellFadeAway(layer.GetComponent<CanvasGroup>(), .9f, .3f));
        }

        private void NumbersShakeColumn(DropView v, int c)
        {
            if (v.Hover == null) return;
            UiMotion.Shake(v.Hover);
        }

        // ---------------- Shared helpers for Number Merge / NUMBER CONNECT ----------------

        private static Image NumbersImage(Transform parent, Sprite sprite, Color tint)
        {
            var image = new GameObject("Image", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            image.transform.SetParent(parent, false); image.sprite = sprite; image.color = tint; image.raycastTarget = false;
            return image;
        }

        // Rounded number block (pivot centre, anchored top-left of its parent): darker lip, face, soft gloss, value.
        // The ink is chosen from the block colour (dark on light blocks, white on dark ones); the ink argument is kept
        // for the callers but no longer used.
        private RectTransform NumbersTile(Transform parent, int power, float size, Color face, Color ink, bool outline, Color? lip = null)
        {
            ink = NumGameTileInk(power);
            bool lightInk = ink.r > .9f && ink.g > .9f && ink.b > .9f;
            var tile = new GameObject("Tile", typeof(RectTransform)).GetComponent<RectTransform>();
            tile.SetParent(parent, false);
            tile.anchorMin = tile.anchorMax = new Vector2(0, 1); tile.pivot = new Vector2(.5f, .5f); tile.sizeDelta = new Vector2(size, size);
            Color lipColor = lip.HasValue ? lip.Value : NumGameShade(face, .70f);
            var under = Panel(tile, lipColor); under.name = "Lip"; under.GetComponent<Image>().raycastTarget = false;
            Place(under, 0, size * .07f, size, size); ReviewPlate(under, lipColor, size * .2f);
            var plate = Panel(tile, face); plate.name = "Face"; plate.GetComponent<Image>().raycastTarget = false;
            Place(plate, 0, 0, size, size); ReviewPlate(plate, face, size * .2f);
            NumGameGloss(plate, size, size, size * .12f);
            string text = NumbersLabel(power);
            float scale = text.Length <= 2 ? .5f : text.Length == 3 ? .4f : text.Length == 4 ? .31f : .26f;
            var label = ReviewText(plate, text, 0, 0, size, size, Mathf.Max(10, Mathf.RoundToInt(size * scale)), ink);
            label.alignment = TextAnchor.MiddleCenter; label.raycastTarget = false; label.name = "Value";
            if (lightInk) NumbersOutline(label, Mathf.Max(1.5f, size * .022f));
            return tile;
        }

        private static void NumbersOutline(Text label, float distance)
        {
            var o = label.gameObject.AddComponent<Outline>();
            o.effectColor = new Color(.25f, .25f, .29f, .55f); o.effectDistance = new Vector2(distance, -distance);
        }

        private static void NumbersCrown(RectTransform tile, float size)
        {
            var sprite = Art.ReferenceIcon("BackgroundCrown");
            if (sprite == null) return;
            var crown = NumbersImage(tile, sprite, new Color32(255, 214, 72, 255)); crown.name = "Crown"; crown.preserveAspect = true;
            Place(crown.rectTransform, size * .3f, -size * .2f, size * .4f, size * .26f);
        }

        private static RectTransform NumbersFxSquare(Transform parent, Color tint, float x, float y, float size)
        {
            var go = new GameObject("Numbers.Square", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.transform.SetParent(parent, false);
            var image = go.GetComponent<Image>(); image.color = tint; image.raycastTarget = false;
            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = new Vector2(0, 1); rect.pivot = new Vector2(.5f, .5f);
            rect.anchoredPosition = new Vector2(x, -y); rect.sizeDelta = new Vector2(size, size);
            return rect;
        }

        private void NumbersRing(RectTransform parent, Vector2 at, float size, Color tint)
        {
            if (MotionInstant) return;
            var sprite = Art.ReferenceIcon("BordoCircle");
            if (sprite == null) sprite = Art.ReferenceIcon("Ring");
            var ring = NutsFxImage(parent, sprite, tint, at.x, -at.y, size, size);
            var p = ring.gameObject.AddComponent<NutsFxParticle>(); p.Life = .45f; p.FadeIn = .03f; p.FadeOut = .3f; p.Grow = .9f;
        }

        private void NumbersFlyText(RectTransform parent, string text, Vector2 at, Color tint, int size)
        {
            if (MotionInstant) return;
            var label = ReviewText(parent, text, at.x - 120, -at.y - 30, 240, 60, Mathf.Max(18, size), tint);
            label.alignment = TextAnchor.MiddleCenter; label.raycastTarget = false; label.name = "Numbers.Points";
            NumbersOutline(label, 2);
            var p = label.gameObject.AddComponent<NutsFxParticle>(); p.Velocity = new Vector2(0, 120); p.Life = .7f; p.FadeIn = .05f; p.FadeOut = .35f;
        }

        private void NumbersSparkle(RectTransform page, float x, float y, Color tint)
        {
            var glow = NutsFxImage(page, Art.Glow, new Color(1, 1, 1, .8f), x, y, 150, 90);
            var glowFx = glow.gameObject.AddComponent<NutsFxParticle>(); glowFx.Life = .6f; glowFx.FadeIn = .08f; glowFx.FadeOut = .4f; glowFx.Grow = .3f;
            for (int i = 0; i < 10; i++)
            {
                float a = i * Mathf.PI * 2 / 10;
                var star = NutsFxStar(page, i % 2 == 0 ? Color.white : tint, x + Mathf.Cos(a) * 18, y - Mathf.Sin(a) * 12, i % 2 == 0 ? 18 : 12);
                var fx = star.gameObject.AddComponent<NutsFxParticle>();
                fx.Velocity = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 120; fx.Life = .6f; fx.FadeOut = .35f; fx.Spin = 180;
            }
        }

        private static float NumbersEaseOutBack(float t)
        {
            const float c1 = 1.70158f, c3 = c1 + 1;
            return 1 + c3 * Mathf.Pow(t - 1, 3) + c1 * Mathf.Pow(t - 1, 2);
        }

        private IEnumerator NumbersTween(Func<bool> alive, float duration, Action<float> step, float delay = 0, Action done = null)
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
            if (done != null) done();
        }

        // Shared score Game Over card, rebuilt in place from the APK shell panel
        // level1 Game/GameOverWonScore (parity pass 2026-11-26) [D]; no recording
        // shows it. 720 x 1612 positions (scale 2.687 px per unit, centre
        // anchored): #332A3A dim at alpha F2; plum #7D5360 card x 3-717, y
        // 225-1239; "GAME OVER" #FEE6D7 (27.7 u) at y ~314; "Score" #FEAA78
        // (23.6 u) at y ~485 over the score value; cream #FFE6D7 panel x 32-688,
        // y 840-1209 with the cream crown, the difficulty face and "<TIER> Mode"
        // (tier/mode in #F3B52A, from the tutorial's miniature of this panel);
        // three plum rows "Today's best" #FFCE1F / "Week's best" #FF879F /
        // "All-time best" #00FEC6 with tinted trophies; Home + PLAY AGAIN below
        // the card (bar centre y ~1378). The pendulum light beams (#FF9755 at
        // alpha 1B) are omitted. Today's / week's bests are kept per game and
        // tier under new "gameover.*" keys; existing best scores are untouched.
        private void NumbersGameOver(string prefix, int tier, int score, int best, bool newBest, Action playAgain, Action home)
        {
            var existing = _root.Find(prefix + ".GameOver"); if (existing != null) Destroy(existing.gameObject);
            var overlay = Panel(_root, PaperGameDim); overlay.name = prefix + ".GameOver";
            Stretch(overlay); overlay.GetComponent<Image>().raycastTarget = true;
            var layer = new GameObject(prefix + ".GameOver.Layer", typeof(RectTransform), typeof(CanvasGroup)).GetComponent<RectTransform>();
            layer.SetParent(overlay, false); Place(layer, 0, 0, 720, ReviewHeight); layer.localScale = Vector3.one * (ScreenW / 720f);
            float shift = (ReviewHeight - 1612) * .5f;
            // Paper look: surface card, page-coloured stats panel, ink text, burgundy accent.
            Color cream = PaperPage, creamInk = PaperText, plum = PaperSurface;
            Color peach = PaperAccent, gold = PaperAccent;
            tier = Mathf.Clamp(tier, 0, Mathf.Min(4, SortDifficultyNames.Length - 1));

            // Today's / this week's best for this game and tier.
            var now = DateTime.Now;
            int dayKey = now.Year * 10000 + now.Month * 100 + now.Day;
            var monday = now.Date.AddDays(-(((int)now.DayOfWeek + 6) % 7));
            int weekKey = monday.Year * 10000 + monday.Month * 100 + monday.Day;
            string key = "gameover." + prefix + "." + tier;
            int dayBest = SaveStore.GetInt(key + ".day") == dayKey ? SaveStore.GetInt(key + ".dayBest") : 0;
            int weekBest = SaveStore.GetInt(key + ".week") == weekKey ? SaveStore.GetInt(key + ".weekBest") : 0;
            dayBest = Mathf.Max(dayBest, score); weekBest = Mathf.Max(weekBest, score);
            SaveStore.SetInt(key + ".day", dayKey); SaveStore.SetInt(key + ".dayBest", dayBest);
            SaveStore.SetInt(key + ".week", weekKey); SaveStore.SetInt(key + ".weekBest", weekBest);
            int allTime = Mathf.Max(best, score);

            var card = Panel(layer, plum); card.name = prefix + ".GameOver.Card"; Place(card, 3, 225 + shift, 714, 1014); ReviewPlate(card, plum, 44);
            card.GetComponent<Image>().raycastTarget = false;
            var title = ReviewText(layer, Loc.T("Game Over").ToUpperInvariant(), 30, 254 + shift, 660, 120, 74, creamInk); title.alignment = TextAnchor.MiddleCenter;
            title.resizeTextForBestFit = true; title.resizeTextMinSize = 36; title.resizeTextMaxSize = 74;
            var scoreLabel = ReviewText(layer, Loc.T("Score"), 30, 445 + shift, 660, 80, 63, PaperText2); scoreLabel.alignment = TextAnchor.MiddleCenter;
            var scoreValue = ReviewText(layer, score.ToString(), 30, 513 + shift, 660, 120, 96, peach); scoreValue.alignment = TextAnchor.MiddleCenter;
            scoreValue.name = prefix + ".GameOver.Score";
            scoreValue.resizeTextForBestFit = true; scoreValue.resizeTextMinSize = 40; scoreValue.resizeTextMaxSize = 96;

            var panel = Panel(layer, cream); panel.name = prefix + ".GameOver.Panel"; Place(panel, 32, 840 + shift, 656, 369); ReviewPlate(panel, cream, 34);
            panel.GetComponent<Image>().raycastTarget = false;
            var faceBack = Panel(layer, cream); faceBack.GetComponent<Image>().sprite = ReviewDisc(); faceBack.GetComponent<Image>().raycastTarget = false;
            Place(faceBack, 300, 776 + shift, 120, 120);
            var face = new GameObject("DifficultyFace", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image)).GetComponent<Image>();
            face.transform.SetParent(layer, false); face.sprite = Art.ReferenceIcon(new[] { "DifficultyEasy", "DifficultyMedium", "DifficultyHard", "DifficultyExtraHard", "DifficultyUltraHard" }[Mathf.Clamp(tier, 0, 4)]);
            face.raycastTarget = false; Place(face.rectTransform, 300, 776 + shift, 120, 120);
            var mode = ReviewText(layer, Loc.T(SortDifficultyNames[tier]), 37, 849 + shift, 245, 74, 40, gold); mode.alignment = TextAnchor.MiddleRight;
            mode.resizeTextForBestFit = true; mode.resizeTextMinSize = 18; mode.resizeTextMaxSize = 40;
            var modeWord = ReviewText(layer, Loc.T("Mode"), 440, 849 + shift, 245, 74, 40, gold); modeWord.alignment = TextAnchor.MiddleLeft;

            string[] rowLabels = { "Today's best", "Week's best", "All-time best" };
            int[] rowValues = { dayBest, weekBest, allTime };
            Color[] rowInks = { PaperAccent, PaperAccent, PaperAccent };
            var trophy = Art.ReferenceIcon("Trophy");
            var rows = new RectTransform[3];
            for (int i = 0; i < 3; i++)
            {
                float cy = 993 + i * 75 + shift;
                var row = Panel(layer, plum); row.name = prefix + ".GameOver.Best." + i; Place(row, 55, cy - 33, 610, 67); ReviewPlate(row, plum, 33);
                row.GetComponent<Image>().raycastTarget = false; rows[i] = row;
                if (trophy != null) { var cup = NumbersImage(row, trophy, rowInks[i]); cup.preserveAspect = true; Place(cup.rectTransform, 10, 13, 60, 41); }
                var label = ReviewText(row, Loc.T(rowLabels[i]), 115, 0, 330, 67, 41, rowInks[i]); label.alignment = TextAnchor.MiddleLeft;
                label.resizeTextForBestFit = true; label.resizeTextMinSize = 20; label.resizeTextMaxSize = 41;
                var value = ReviewText(row, rowValues[i].ToString(), 434, 0, 176, 67, 41, rowInks[i]); value.alignment = TextAnchor.MiddleCenter;
                value.resizeTextForBestFit = true; value.resizeTextMinSize = 20; value.resizeTextMaxSize = 41;
            }

            Action close = () => { if (overlay != null) { overlay.gameObject.SetActive(false); Destroy(overlay.gameObject); } };
            var homeButton = PaperSecondaryButton(layer, prefix + ".Home", "", 88, 1318 + shift, 121, 121, PaperSurface, () => { close(); home(); }, 32, 24);
            var house = Art.ReferenceIcon("Home");
            if (house != null)
            {
                var img = NumbersImage(homeButton.transform, house, PaperAccent); img.preserveAspect = true; Place(img.rectTransform, 29, 26, 63, 60);
            }
            PaperPrimaryButton(layer, prefix + ".PlayAgain", "PLAY AGAIN", 241, 1318 + shift, 390, 121, () => { close(); playAgain(); }, 44, 24);
            _back = () => { close(); home(); };
            Play(Sfx.Lose); // gameOverSound "Boing"
            if (!MotionInstant)
            {
                // JTransition entries: the panel fades in, its parts pop in turn.
                UiMotion.Fade(layer, .25f);
                UiMotion.Pop(title, .05f, .3f); UiMotion.Pop(scoreLabel, .15f, .3f); UiMotion.Pop(scoreValue, .2f, .3f);
                UiMotion.Pop(face, .3f, .3f); UiMotion.Pop(mode, .3f, .3f); UiMotion.Pop(modeWord, .3f, .3f);
                for (int i = 0; i < 3; i++) UiMotion.Pop(rows[i], .4f + i * .07f, .28f);
                // New record: sparkle on the All-time row (the 2048 header sparkles
                // its ALL TIME value the same way) [I].
                if (newBest) Art.Sparkle(layer, new Vector2(577, 1143 + shift), rowInks[2], 14, 120);
            }
        }

        // Press, drag and release on a board, in board units (x right, y down from the top-left).
        private sealed class NumbersDragInput : MonoBehaviour, IPointerDownHandler, IInitializePotentialDragHandler, IDragHandler, IPointerUpHandler
        {
            public Action<Vector2> Down, Move, Up;
            private int _pointer = int.MinValue;

            private bool Local(PointerEventData data, out Vector2 local)
            {
                Vector2 point;
                var rect = (RectTransform)transform;
                bool ok = RectTransformUtility.ScreenPointToLocalPointInRectangle(rect, data.position, data.pressEventCamera, out point);
                local = new Vector2(point.x + rect.pivot.x * rect.rect.width, -(point.y - (1 - rect.pivot.y) * rect.rect.height));
                return ok;
            }

            public void OnPointerDown(PointerEventData data)
            {
                if (_pointer != int.MinValue) return;
                Vector2 p;
                if (!Local(data, out p)) return;
                _pointer = data.pointerId;
                if (Down != null) Down(p);
            }

            public void OnInitializePotentialDrag(PointerEventData data) { data.useDragThreshold = false; }

            public void OnDrag(PointerEventData data)
            {
                if (data.pointerId != _pointer) return;
                Vector2 p;
                if (Local(data, out p) && Move != null) Move(p);
            }

            public void OnPointerUp(PointerEventData data)
            {
                if (data.pointerId != _pointer) return;
                _pointer = int.MinValue;
                Vector2 p;
                Local(data, out p);
                if (Up != null) Up(p);
            }

            private void OnDisable() { _pointer = int.MinValue; }
        }
    }
}
