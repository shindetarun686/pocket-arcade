using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketArcade
{
    // Matching Numbers presentation following the user's recording
    // Screen_Recording_20261124_152006 (Medium, Stage 1; measured spec in
    // UIReview/specs-20261124/152_MATCHINGNUMBERS.md): white page, two grey
    // score pills (mode score, all-time best with a crown), "Stage N", a
    // 9-column ruled-paper board with black digits and grey ghosts, yellow
    // Hint/Add circles, the "Continue your previous game?" dialog, the blue
    // match squares that shrink into a connector with sparkles, the "+1"
    // pill that flies to the score, the orange hint pair and the "Well
    // Spotted!" banner. Everything is drawn by this code.
    public sealed partial class PocketArcadeApp
    {
        private MatchingRefBoard _matchingRef;
        private const string MatchingRefKey = "matching.v2";
        private const string MatchingRefBestKey = "matching.best";
        private const float MatchCell = 73, MatchLine = 3, MatchBoardX = 30, MatchBoardTop = 298;
        private static Color MatchBorder { get { return ReferenceDarkMode ? Grape.C(0x6E5E8A) : Grape.C(0xA99CC8); } }
        private static Color MatchGridLine { get { return ReferenceDarkMode ? Grape.C(0x3D2F5C) : Grape.C(0xE4DFF0); } }
        private static Color MatchDigit { get { return ReferenceDarkMode ? Grape.C(0xF3EEFC) : Grape.C(0x221535); } }
        private static Color MatchGhost { get { return ReferenceDarkMode ? Grape.C(0x4A3D66) : Grape.C(0xE6E1F0); } }
        private static Color MatchStageInk { get { return ReferenceDarkMode ? Grape.C(0xBCAED6) : Grape.C(0x6E5E8A); } }
        private static readonly Color MatchPill = Grape.C(0x4B3478);
        private static readonly Color MatchTeal = Grape.C(0x7DF5D4);
        private static readonly Color MatchIcon = Grape.C(0x6B2FB3);
        private static Color MatchSelect { get { return ReferenceDarkMode ? Grape.C(0x5A3E96) : Grape.C(0xD6C6F7); } }
        private static Color MatchBlue { get { return ReferenceDarkMode ? Grape.C(0x8FC4FF) : Grape.C(0x3A74C4); } }
        private static readonly Color MatchPlusFill = Grape.C(0x3A74C4);
        private static readonly Color MatchSparkle = Grape.C(0xE3D4FF);
        private static readonly Color MatchSparkleDeep = Grape.C(0x9A63F0);
        private static Color MatchHintFill { get { return ReferenceDarkMode ? Grape.C(0x8A5A00) : Grape.C(0xFFD47A); } }
        private static readonly Color MatchBannerInk = Grape.C(0x4B21A0);
        private static readonly Color MatchBannerEdge = Grape.C(0xEEEAF8);
        private static readonly Color MatchBadgeInk = Grape.C(0x3D2F5C);
        private static readonly Color MatchVideoGreen = Grape.C(0x1D8A60);

        // Entry from the lobby: always reloads the save (it is written after
        // every change), so tier switches and old in-memory boards cannot leak.
        private void ShowReferenceMatching()
        {
            const string id = "152_MATCHINGNUMBERS";
            int difficulty = Mathf.Clamp(ReferenceDifficultyFor(id), 0, MatchingRefBoard.Tiers - 1);
            MatchingRefBoard loaded = null;
            var saved = SaveStore.Load<MatchingRefSave>(MatchingRefKey);
            if (saved != null)
            {
                try { loaded = MatchingRefBoard.FromSave(saved); if (loaded.Difficulty != difficulty) loaded = null; }
                catch (ArgumentException error) { Debug.LogWarning("Ignoring invalid Matching Numbers save: " + error.Message); loaded = null; }
            }
            if (loaded != null) loaded.RemoveClearedRows();
            _matchingRef = loaded != null ? loaded : new MatchingRefBoard(Environment.TickCount, difficulty, Level(id), 0);
            RenderReferenceMatching(loaded != null && loaded.HasProgress);
        }

        private void RenderReferenceMatching(bool askContinue)
        {
            int session = ++_screenSession;
            const string id = "152_MATCHINGNUMBERS";
            var board = _matchingRef;
            int difficulty = board.Difficulty;
            SaveStore.Write(MatchingRefKey, board.Save());
            int best = Mathf.Max(SaveStore.GetInt(MatchingRefBestKey, 0), board.Score);
            int bestAtStart = SaveStore.GetInt(MatchingRefBestKey, 0);
            int shownScore = board.Score;
            int selected = -1, hintA = -1, hintB = -1;
            bool finished = false, bannerActive = false;

            Action restartStage = () =>
            {
                _matchingRef = new MatchingRefBoard(Environment.TickCount, difficulty, board.Stage, board.StartScore);
                RenderReferenceMatching(false);
            };

            var page = ReviewPage((ReferenceDarkMode ? Grape.C(0x150E22) : Grape.C(0xFFFFFF)), "Reference.Matching");
            _back = () => BackToLobby(id);

            // ---- Header (recorded: pink chevron/restart without circles, two grey pills, crown, "Stage N").
            var back = ReviewCircle(page, "Matching.Back", "chevron0", null, 6, 99, 120, Color.white, MatchIcon, () => { if (_back != null) _back(); });
            foreach (var glyph in back.GetComponentsInChildren<GameplayGlyph>()) glyph.Weight = 10;
            var reset = ReviewCircle(page, "Matching.Reset", "restart", null, 603, 113, 92, Color.white, MatchIcon, () =>
            {
                if (finished) return;
                Confirm("Restart stage?", "Start Stage " + board.Stage + " again with new numbers?", () => { restartStage(); AnalyticsRestart(id); });
            });
            foreach (var glyph in reset.GetComponentsInChildren<GameplayGlyph>()) glyph.Weight = 8;

            var modePill = Panel(page, MatchPill); Place(modePill, 161, 124, 183, 79); ReviewPlate(modePill, MatchPill, 12); GrapeGem(modePill, 18, 7);
            modePill.GetComponent<Image>().raycastTarget = false; modePill.name = "Matching.ModePill";
            var modeLabel = ReviewText(modePill, SortDifficultyNames[difficulty] + " MODE", 7, 5, 169, 30, 22, Color.white);
            modeLabel.alignment = TextAnchor.MiddleCenter; modeLabel.resizeTextForBestFit = true; modeLabel.resizeTextMinSize = 12; modeLabel.resizeTextMaxSize = 22;
            var scoreText = ReviewText(modePill, shownScore.ToString(), 0, 31, 183, 44, 40, Color.white);
            scoreText.alignment = TextAnchor.MiddleCenter; scoreText.name = "Matching.Score";

            var crown = new GameObject("Matching.Crown", typeof(RectTransform), typeof(CanvasRenderer), typeof(MatchingShapeGraphic)).GetComponent<MatchingShapeGraphic>();
            crown.transform.SetParent(page, false); crown.raycastTarget = false; crown.color = MatchPill; crown.Shape = MatchingShapeGraphic.Crown;
            Place(crown.rectTransform, 443, 93, 48, 33);
            foreach (float barX in new[] { 392f, 498f })
            {
                var bar = Panel(page, MatchPill); Place(bar, barX, 111, 43, 8); ReviewPlate(bar, MatchPill, 4); bar.GetComponent<Image>().raycastTarget = false;
            }
            var bestPill = Panel(page, MatchPill); Place(bestPill, 376, 124, 183, 79); ReviewPlate(bestPill, MatchPill, 12); GrapeGem(bestPill, 18, 7);
            bestPill.GetComponent<Image>().raycastTarget = false; bestPill.name = "Matching.BestPill";
            var bestLabel = ReviewText(bestPill, "ALL TIME", 0, 5, 183, 30, 25, MatchTeal); bestLabel.alignment = TextAnchor.MiddleCenter;
            var bestText = ReviewText(bestPill, best.ToString(), 0, 31, 183, 44, 42, MatchTeal);
            bestText.alignment = TextAnchor.MiddleCenter; bestText.name = "Matching.Best";

            var stageText = ReviewText(page, "Stage " + board.Stage, 210, 250, 300, 44, 31, MatchStageInk);
            stageText.alignment = TextAnchor.MiddleCenter; stageText.name = "Matching.Stage";

            // ---- Ruled-paper board (73-unit cells, 3-unit lines) in a vertical scroll view.
            float actionsCentre = ReviewHeight - 218;
            float boardBottom = Mathf.Max(MatchBoardTop + MatchCell * 5 + 40, actionsCentre - 104);
            float viewH = boardBottom - MatchBoardTop, boardW = MatchCell * MatchingRefBoard.Columns + MatchLine;
            GrapeTray(page, MatchBoardX, MatchBoardTop, boardW, viewH, ReferenceDarkMode ? Grape.C(0x150E22) : Grape.C(0xFFFFFF), Grape.C(0x8A5FD0), 12, 26);
            var viewport = Panel(page, (ReferenceDarkMode ? Grape.C(0x150E22) : Grape.C(0xFFFFFF))); viewport.name = "Matching.Board";
            Place(viewport, MatchBoardX, MatchBoardTop, boardW, viewH);
            viewport.gameObject.AddComponent<RectMask2D>();
            var scroll = viewport.gameObject.AddComponent<ScrollRect>();
            var content = new GameObject("Matching.Paper", typeof(RectTransform)).GetComponent<RectTransform>();
            content.SetParent(viewport, false);
            scroll.viewport = viewport; scroll.content = content; scroll.horizontal = false; scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped; scroll.scrollSensitivity = 60; scroll.inertia = true;
            var grid = new GameObject("Matching.Grid", typeof(RectTransform), typeof(CanvasRenderer), typeof(MatchingGridGraphic)).GetComponent<MatchingGridGraphic>();
            grid.transform.SetParent(content, false); grid.raycastTarget = false; grid.color = MatchGridLine;
            var cellsLayer = new GameObject("Matching.Cells", typeof(RectTransform)).GetComponent<RectTransform>();
            cellsLayer.SetParent(content, false); TopLeft(cellsLayer, boardW, viewH);
            var boardFx = new GameObject("Matching.BoardFx", typeof(RectTransform)).GetComponent<RectTransform>();
            boardFx.SetParent(content, false); TopLeft(boardFx, boardW, viewH);

            // Fixed outer border (left, right, top) and the soft strip where the paper ends.
            foreach (var edge in new[] { new Rect(MatchBoardX, MatchBoardTop, MatchLine, viewH), new Rect(MatchBoardX + boardW - MatchLine, MatchBoardTop, MatchLine, viewH), new Rect(MatchBoardX, MatchBoardTop, boardW, MatchLine) })
            {
                var line = Panel(page, MatchBorder); Place(line, edge.x, edge.y, edge.width, edge.height); line.GetComponent<Image>().raycastTarget = false;
            }
            for (int band = 0; band < 10; band++)
            {
                float k = band / 9f;
                var edge = (ReferenceDarkMode ? Grape.C(0x251A3A) : Grape.C(0xEBE7F5)); edge.a = Mathf.Lerp(.55f, .9f, k);
                var strip = Panel(page, edge);
                Place(strip, MatchBoardX + MatchLine, boardBottom - 40 + band * 4, boardW - MatchLine * 2, 4); strip.GetComponent<Image>().raycastTarget = false;
            }

            var cellButtons = new List<Button>();
            var cellTexts = new List<Text>();
            Action refreshCells = () =>
            {
                for (int i = 0; i < cellButtons.Count && i < board.Count; i++)
                {
                    bool live = board.IsLive(i);
                    cellButtons[i].image.color = !live ? Color.clear : i == selected ? MatchSelect : (i == hintA || i == hintB) ? MatchHintFill : Color.clear;
                    cellTexts[i].color = live ? MatchDigit : MatchGhost;
                }
            };
            Func<int, Vector2> cellCentre = i => new Vector2((i % MatchingRefBoard.Columns) * MatchCell + MatchLine + 35, (i / MatchingRefBoard.Columns) * MatchCell + MatchLine + 35);
            Func<Vector2, Vector2> toPage = c => new Vector2(MatchBoardX + c.x, MatchBoardTop + c.y - content.anchoredPosition.y);
            Action<int, int> ensureRowsVisible = (firstRow, lastRow) =>
            {
                float y = content.anchoredPosition.y, max = Mathf.Max(0, content.sizeDelta.y - viewH);
                float top = firstRow * MatchCell, bottom = (lastRow + 1) * MatchCell + MatchLine;
                if (bottom > y + viewH - 40) y = bottom - viewH + 40;
                if (top < y) y = top;
                scroll.StopMovement();
                content.anchoredPosition = new Vector2(0, Mathf.Clamp(y, 0, max));
            };

            Action<int> tap = null;
            Action buildCells = () =>
            {
                for (int c = cellsLayer.childCount - 1; c >= 0; c--) { var old = cellsLayer.GetChild(c).gameObject; old.SetActive(false); Destroy(old); }
                cellButtons.Clear(); cellTexts.Clear();
                float contentH = Mathf.Max(viewH, (board.Rows + 2) * MatchCell + MatchLine);
                float keep = content.anchoredPosition.y;
                TopLeft(content, boardW, contentH);
                content.anchoredPosition = new Vector2(0, Mathf.Clamp(keep, 0, Mathf.Max(0, contentH - viewH)));
                TopLeft(grid.rectTransform, boardW, contentH);
                grid.Rows = Mathf.CeilToInt(contentH / MatchCell); grid.SetVerticesDirty();
                for (int i = 0; i < board.Count; i++)
                {
                    int captured = i;
                    var button = ReviewButton(cellsLayer, "Matching.Cell." + i, "", Color.clear, () => tap(captured),
                        (i % MatchingRefBoard.Columns) * MatchCell + MatchLine, (i / MatchingRefBoard.Columns) * MatchCell + MatchLine, MatchCell - MatchLine, MatchCell - MatchLine);
                    button.transition = Selectable.Transition.None;
                    var label = button.GetComponentInChildren<Text>();
                    label.text = board.Value(i).ToString(); label.font = _font; label.fontStyle = FontStyle.Normal; label.fontSize = 64;
                    label.alignment = TextAnchor.MiddleCenter; label.horizontalOverflow = HorizontalWrapMode.Overflow; label.verticalOverflow = VerticalWrapMode.Overflow;
                    Stretch(label.rectTransform); label.rectTransform.anchoredPosition = new Vector2(0, 1);
                    cellButtons.Add(button); cellTexts.Add(label);
                }
                refreshCells();
            };

            // ---- Bottom controls (recorded: Hint and Add only, right-aligned, yellow with badges).
            float actionsY = actionsCentre - 55;
            Button hintButton = null, addButton = null;
            RectTransform hintBadge = null, addBadge = null;
            Action updateBadges = () =>
            {
                if (hintBadge != null) { hintBadge.gameObject.SetActive(false); Destroy(hintBadge.gameObject); }
                if (addBadge != null) { addBadge.gameObject.SetActive(false); Destroy(addBadge.gameObject); }
                hintBadge = MatchingBadge(hintButton.transform, board.HintsLeft);
                // The video badge greys out while no rewarded ad is loaded (AdMob builds).
                var hintWatcher = hintButton.GetComponent<RewardedAdAvailability>();
                if (board.HintsLeft <= 0) MarkRewardedButton(hintButton.gameObject);
                else if (hintWatcher != null)
                {
                    Destroy(hintWatcher);
                    var hintGroup = hintButton.GetComponent<CanvasGroup>(); if (hintGroup != null) hintGroup.alpha = 1f;
                }
                // Add is limited to 5 uses (APK MaxAddNumbersCount; tutorial
                // "up to 5 times"), so at zero there is no video badge: the
                // button greys out (its exact used-up look is not recorded).
                addBadge = board.AddsLeft > 0 ? MatchingBadge(addButton.transform, board.AddsLeft) : null;
                var addGroup = UiMotion.Ensure<CanvasGroup>(addButton.gameObject);
                addGroup.alpha = board.AddsLeft > 0 ? 1f : .4f;
            };

            var pageFx = new GameObject("Matching.Fx", typeof(RectTransform)).GetComponent<RectTransform>();
            pageFx.SetParent(page, false); TopLeft(pageFx, 720, ReviewHeight);
            Text scoreRef = scoreText, bestRef = bestText;
            Action landed = () =>
            {
                shownScore = Mathf.Min(shownScore + 1, board.Score);
                if (scoreRef != null) scoreRef.text = shownScore.ToString();
                if (shownScore > best) { best = shownScore; if (bestRef != null) bestRef.text = best.ToString(); }
            };
            Action showScoreNow = () =>
            {
                shownScore = board.Score; best = Mathf.Max(best, shownScore);
                scoreText.text = shownScore.ToString(); bestText.text = best.ToString();
            };

            Action removeRows = () =>
            {
                if (session != _screenSession || board.IsStageClear) return;
                var removed = board.RemoveClearedRows();
                if (removed.Length == 0) return;
                SaveStore.Write(MatchingRefKey, board.Save());
                selected = MatchingRefBoard.RemapAfterRemoval(selected, removed);
                hintA = MatchingRefBoard.RemapAfterRemoval(hintA, removed);
                hintB = MatchingRefBoard.RemapAfterRemoval(hintB, removed);
                if (hintA < 0 || hintB < 0) hintA = hintB = -1;
                buildCells();
                if (MotionInstant) return;
                // Rows below a removed row slide up into place.
                for (int i = 0; i < cellButtons.Count; i++)
                {
                    int row = i / MatchingRefBoard.Columns, original = row;
                    foreach (int r in removed) if (r <= original) original++;
                    if (original > row) UiMotion.Slide(cellButtons[i], new Vector2(0, -(original - row) * MatchCell), .24f);
                }
            };

            Action stageClear = () =>
            {
                if (session != _screenSession) return;
                int stage = board.Stage, score = board.Score;
                AnalyticsWin(id, score, stage);
                if (score > SaveStore.GetInt(MatchingRefBestKey, 0)) SaveStore.SetInt(MatchingRefBestKey, score);
                SetLevel(id, stage + 1);
                _matchingRef = new MatchingRefBoard(Environment.TickCount, difficulty, stage + 1, score);
                SaveStore.Write(MatchingRefKey, _matchingRef.Save());
                Debug.Log("ReferenceMatching stage clear stage=" + stage + " score=" + score);
                ShowResult(true, "Stage " + stage + " clear!", "Every number found its partner.",
                    new[] { new Stat("Score", score.ToString()) }, "NEXT LEVEL", () => RenderReferenceMatching(false));
            };
            // Game over (APK GameCompletePromptView): "No more matches!" in
            // #0046FF on a white box centred on the grid pops 0.78 -> 1.08 ->
            // 1 (0.18 + 0.08 s), holds 2.2 s and fades in 0.18 s; then the
            // shared score Game Over card (score game, PLAY AGAIN forced).
            Action outOfMoves = () =>
            {
                if (session != _screenSession) return;
                int score = board.Score, bestNow = Mathf.Max(SaveStore.GetInt(MatchingRefBestKey, 0), score);
                AnalyticsLoss(id, score, board.Stage);
                bool newBest = score > 0 && score > bestAtStart;
                if (score > SaveStore.GetInt(MatchingRefBestKey, 0)) SaveStore.SetInt(MatchingRefBestKey, score);
                Debug.Log("ReferenceMatching game over stage=" + board.Stage + " score=" + score + " best=" + bestNow);
                Action gameOver = () => NumbersGameOver("Matching", difficulty, score, bestNow, newBest, () =>
                {
                    SetLevel(id, 1);
                    _matchingRef = new MatchingRefBoard(Environment.TickCount, difficulty, 1, 0);
                    RenderReferenceMatching(false);
                    AnalyticsNextLevel(id);
                }, () => BackToLobby(id));
                if (MotionInstant) { gameOver(); return; }
                StartCoroutine(MatchingNoMoreMatches(pageFx, MatchBoardTop + viewH / 2, session, gameOver));
            };
            tap = index =>
            {
                if (session != _screenSession || finished || !board.IsLive(index)) return;
                if (selected == index) { selected = -1; refreshCells(); return; }
                if (selected < 0 || !board.CanMatch(selected, index)) { selected = index; refreshCells(); return; }

                int a = selected, b = index;
                int kind = board.Match(a, b);
                selected = -1;
                if (hintA == a || hintA == b || hintB == a || hintB == b) hintA = hintB = -1;
                SaveStore.Write(MatchingRefKey, board.Save());
                if (board.Score > SaveStore.GetInt(MatchingRefBestKey, 0)) SaveStore.SetInt(MatchingRefBestKey, board.Score);
                AnalyticsScore(id, board.Score);
                Play(Sfx.Merge);
                refreshCells();
                bool clear = board.IsStageClear;
                if (clear) finished = true;
                bool rows = false;
                for (int r = 0; r < board.Rows; r++) if (board.IsRowCleared(r)) { rows = true; break; }

                if (MotionInstant)
                {
                    showScoreNow();
                    if (clear) { stageClear(); return; }
                    if (rows) removeRows();
                    if (board.IsStuck) { finished = true; outOfMoves(); }
                    return;
                }
                Vector2 ca = cellCentre(a), cb = cellCentre(b);
                int upper = Mathf.Min(a, b);
                StartCoroutine(MatchingPairFx(boardFx, pageFx, ca, cb, cellCentre(upper), toPage, session, landed));
                if (kind != MatchingRefBoard.KindNeighbour && !bannerActive)
                {
                    bannerActive = true;
                    float lastRowBottom = MatchBoardTop + board.Rows * MatchCell + MatchLine - content.anchoredPosition.y;
                    StartCoroutine(MatchingWellSpotted(pageFx, lastRowBottom, boardBottom, session, () => bannerActive = false));
                }
                if (clear) { StartCoroutine(ResultAfter(session, 1.4f, stageClear)); return; }
                if (rows) StartCoroutine(ResultAfter(session, .45f, removeRows));
                if (board.IsStuck) { finished = true; StartCoroutine(ResultAfter(session, 1.4f, outOfMoves)); }
                else if (!board.HasMoves) StartCoroutine(ResultAfter(session, 1.3f, () => { if (addButton != null) UiMotion.Pulse(addButton); }));
            };

            hintButton = ReviewCircle(page, "Matching.Hint", "bulb", "Hint", 410, actionsY, 110, ReviewGold, Color.white, () =>
            {
                if (session != _screenSession || finished) return;
                var pair = board.FindHint();
                if (pair == null) { Play(Sfx.Bad); UiMotion.Pulse(addButton); return; }
                // Free hints first; then a rewarded ad (AdMob builds) or, without ads, free.
                WithRewardedAd(board.HintsLeft <= 0, () =>
                {
                    if (finished) return;
                    pair = board.FindHint();
                    if (pair == null) return;
                    board.TakeFreeHint();
                    AnalyticsHint(id);
                    SaveStore.Write(MatchingRefKey, board.Save());
                    Play(Sfx.Pop);
                    hintA = pair[0]; hintB = pair[1];
                    updateBadges();
                    ensureRowsVisible(pair[0] / MatchingRefBoard.Columns, pair[1] / MatchingRefBoard.Columns);
                    // Recorded: both cells turn orange in one frame about 0.15 s after the tap.
                    if (MotionInstant) refreshCells();
                    else StartCoroutine(ResultAfter(session, .15f, refreshCells));
                });
            });
            addButton = ReviewCircle(page, "Matching.Add", "plus", "Add", 577, actionsY, 110, ReviewGold, Color.white, () =>
            {
                if (session != _screenSession || finished) return;
                int first = board.AddNumbers();
                if (first < 0) { Play(Sfx.Bad); if (!MotionInstant) UiMotion.Shake(addButton); return; }
                SaveStore.Write(MatchingRefKey, board.Save());
                Play(Sfx.Pop);
                updateBadges();
                buildCells();
                ensureRowsVisible(first / MatchingRefBoard.Columns, Mathf.Min(board.Rows - 1, first / MatchingRefBoard.Columns + 2));
                if (!MotionInstant)
                    for (int i = first; i < cellButtons.Count; i++) UiMotion.Pop(cellTexts[i], Mathf.Min(.6f, (i - first) * .012f), .2f);
                if (board.IsStuck) { finished = true; outOfMoves(); }
            });
            foreach (var circle in new[] { hintButton, addButton })
            {
                foreach (var glyph in circle.GetComponentsInChildren<GameplayGlyph>()) if (glyph.Kind == "plus") glyph.Weight = 14;
                foreach (var caption in circle.GetComponentsInChildren<Text>())
                    if (caption.text == "Hint" || caption.text == "Add") { caption.fontSize = 31; caption.rectTransform.sizeDelta = new Vector2(caption.rectTransform.sizeDelta.x, 42); }
            }
            updateBadges();
            pageFx.SetAsLastSibling();

            buildCells();
            if (board.IsStuck) finished = true;

            Debug.Log("ReferenceMatching stage=" + board.Stage + " tier=" + difficulty + " cells=" + board.Count + " remaining=" + board.Remaining
                + " score=" + board.Score + " best=" + best + " hints=" + board.HintsLeft + " adds=" + board.AddsLeft
                + " pairs=" + board.PairCount() + " continueDialog=" + askContinue + " visibleRows=" + Mathf.FloorToInt(viewH / MatchCell));

            if (askContinue) MatchingContinueDialog(page, session, () => { restartStage(); AnalyticsRestart(id); });
            else if (finished) StartCoroutine(ResultAfter(session, .2f, outOfMoves));
        }

        // White count disc with a grey ring, or the green video badge once the
        // free uses are gone (then a rewarded ad in AdMob builds; granted
        // directly where there are no ads).
        private RectTransform MatchingBadge(Transform button, int count)
        {
            var holder = new GameObject("Matching.Badge", typeof(RectTransform)).GetComponent<RectTransform>();
            holder.SetParent(button, false); TopLeft(holder, 110, 110);
            if (count > 0)
            {
                var ring = NutsFxImage(holder, ReviewDisc(), new Color32(150, 152, 158, 255), 89, 21, 40, 40);
                var disc = NutsFxImage(holder, ReviewDisc(), Color.white, 89, 21, 35, 35);
                var label = ReviewText(holder, count.ToString(), 71, 3, 36, 36, 27, MatchBadgeInk);
                label.alignment = TextAnchor.MiddleCenter; label.name = "Matching.BadgeCount";
                ring.name = disc.name = "Matching.BadgeDisc";
            }
            else
            {
                NutsFxImage(holder, ReviewDisc(), Color.white, 91, 99, 46, 46);
                NutsFxImage(holder, ReviewDisc(), MatchVideoGreen, 91, 99, 40, 40);
                var body = NutsFxImage(holder, null, Color.white, 91, 101, 22, 15);
                var top = NutsFxImage(holder, null, Color.white, 91, 91, 22, 4);
                top.localRotation = Quaternion.Euler(0, 0, 8);
                var play = new GameObject("Matching.VideoPlay", typeof(RectTransform), typeof(CanvasRenderer), typeof(MatchingShapeGraphic)).GetComponent<MatchingShapeGraphic>();
                play.transform.SetParent(holder, false); play.raycastTarget = false; play.color = MatchVideoGreen; play.Shape = MatchingShapeGraphic.Play;
                play.rectTransform.anchorMin = play.rectTransform.anchorMax = new Vector2(0, 1); play.rectTransform.pivot = new Vector2(.5f, .5f);
                play.rectTransform.anchoredPosition = new Vector2(92, -101); play.rectTransform.sizeDelta = new Vector2(9, 10);
                body.name = "Matching.VideoBadge";
            }
            return holder;
        }

        // Recorded at 3.708 s: an instant, nearly opaque purple overlay over
        // the saved board. RESTART reacts (+2 %) and the fresh board cuts in
        // about 0.25 s later; CONTINUE was not taken in the recording.
        private void MatchingContinueDialog(RectTransform page, int session, Action restart)
        {
            var overlay = Panel(page, Grape.C(0x251A3A, 242)); overlay.name = "Matching.ContinueDialog";
            Place(overlay, 0, 0, 720, ReviewHeight);
            var title = ReviewText(overlay, "Continue your\nprevious game?", 0, 330, 720, 220, 84, Grape.NightReward);
            title.alignment = TextAnchor.MiddleCenter; title.lineSpacing = .9f;
            float y = ReviewHeight * 1066f / 1612f;
            Action close = () => { if (overlay != null) Destroy(overlay.gameObject); };
            MatchingDialogButton(overlay, "Matching.Restart", "RESTART", 64, y, Grape.DangerMid, Grape.DangerLip, session, () => { close(); restart(); });
            MatchingDialogButton(overlay, "Matching.Continue", "CONTINUE", 376, y, Grape.PrimaryMid, Grape.PrimaryLip, session, close);
        }

        private void MatchingDialogButton(RectTransform parent, string name, string label, float x, float y, Color face, Color lip, int session, Action action)
        {
            Button button = null;
            bool pressed = false;
            button = ReviewButton(parent, name, "", lip, () =>
            {
                if (pressed || session != _screenSession) return;
                pressed = true;
                if (MotionInstant) { action(); return; }
                button.transform.localScale = Vector3.one * 1.02f;
                StartCoroutine(ResultAfter(session, .25f, action));
            }, x, y, 279, 119);
            ReviewPlate(button.GetComponent<RectTransform>(), lip, 18);
            button.transition = Selectable.Transition.None;
            var rect = button.GetComponent<RectTransform>(); rect.pivot = new Vector2(.5f, .5f); rect.anchoredPosition += new Vector2(139.5f, -59.5f);
            var top = Panel(button.transform, face); Place(top, 0, 0, 279, 111); ReviewPlate(top, face, 18); top.GetComponent<Image>().raycastTarget = false;
            var text = ReviewText(button.transform, label, 0, 4, 279, 103, 46, Color.white); text.alignment = TextAnchor.MiddleCenter;
        }

        // Pair match (recording 10.9-12.3 s and 19.3-20.6 s): solid blue squares
        // joined by a connector shrink into a thin line (0-0.25 s); sparkles
        // appear at both ends and a "+1" pill pops (peak about 1.3x), settles,
        // holds, then flies to the mode score, which counts up when it lands.
        private IEnumerator MatchingPairFx(RectTransform boardFx, RectTransform pageFx, Vector2 a, Vector2 b, Vector2 upper,
            Func<Vector2, Vector2> toPage, int session, Action landed)
        {
            var squareA = NutsFxImage(boardFx, null, MatchBlue, a.x, a.y, 66, 66);
            var squareB = NutsFxImage(boardFx, null, MatchBlue, b.x, b.y, 66, 66);
            Vector2 mid = (a + b) / 2, delta = b - a;
            float length = delta.magnitude;
            var connector = NutsFxImage(boardFx, null, MatchBlue, mid.x, mid.y, length, 26);
            connector.localRotation = Quaternion.Euler(0, 0, -Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);
            var connectorImage = connector.GetComponent<Image>();
            squareA.SetAsLastSibling(); squareB.SetAsLastSibling();
            float time = 0; bool sparkled = false;
            while (time < .42f)
            {
                if (session != _screenSession || connector == null) yield break;
                time += Time.unscaledDeltaTime;
                float k = Mathf.Clamp01(time / .24f), ease = k * k;
                float side = Mathf.Lerp(66, 14, ease);
                bool squaresOn = time < .25f;
                if (squareA != null) { squareA.gameObject.SetActive(squaresOn); squareA.sizeDelta = new Vector2(side, side); }
                if (squareB != null) { squareB.gameObject.SetActive(squaresOn); squareB.sizeDelta = new Vector2(side, side); }
                connector.sizeDelta = new Vector2(length, time < .24f ? Mathf.Lerp(26, 7, k) : 5);
                var tint = MatchBlue; tint.a = time < .3f ? 1 : Mathf.Clamp01(1 - (time - .3f) / .1f); connectorImage.color = tint;
                if (!sparkled && time >= .26f)
                {
                    sparkled = true;
                    foreach (var end in new[] { a, b })
                    {
                        var outer = NutsFxStar(boardFx, MatchSparkleDeep, end.x, end.y, 40);
                        var inner = NutsFxStar(boardFx, MatchSparkle, end.x, end.y, 22);
                        foreach (var star in new[] { outer, inner })
                        {
                            var fx = star.gameObject.AddComponent<NutsFxParticle>();
                            fx.Life = .38f; fx.FadeIn = .04f; fx.FadeOut = .22f; fx.Grow = .25f; fx.Spin = 40;
                        }
                    }
                    StartCoroutine(MatchingPlusOne(pageFx, toPage(mid), toPage(upper) + new Vector2(0, -36), session, landed));
                }
                yield return null;
            }
            if (squareA != null) Destroy(squareA.gameObject);
            if (squareB != null) Destroy(squareB.gameObject);
            if (connector != null) Destroy(connector.gameObject);
        }

        private IEnumerator MatchingPlusOne(RectTransform pageFx, Vector2 start, Vector2 rest, int session, Action landed)
        {
            rest.y = Mathf.Max(rest.y, MatchBoardTop + 24);
            Vector2 target = new Vector2(252, 177);
            var pill = NutsFxImage(pageFx, null, MatchPlusFill, start.x, start.y, 85, 42);
            pill.name = "Matching.PlusOne";
            var text = Text(pill, "+1", 30, FontStyle.Bold, Color.white);
            text.font = _font; text.fontStyle = FontStyle.Bold; text.color = Color.white; text.alignment = TextAnchor.MiddleCenter;
            Stretch(text.rectTransform);
            float time = 0;
            while (time < .97f)
            {
                if (session != _screenSession || pill == null) yield break;
                time += Time.unscaledDeltaTime;
                Vector2 position; float scale;
                if (time < .11f)
                {
                    float k = time / .11f, e = 1 - (1 - k) * (1 - k);
                    position = Vector2.Lerp(start, rest, e); scale = Mathf.Lerp(.35f, 1.3f, e);
                }
                else if (time < .33f) { position = rest; scale = Mathf.Lerp(1.3f, 1f, Mathf.SmoothStep(0, 1, (time - .11f) / .22f)); }
                else if (time < .70f) { position = rest; scale = 1; }
                else
                {
                    float k = Mathf.Clamp01((time - .70f) / .22f), e = UiMotion.EaseInOut(k);
                    position = Vector2.Lerp(rest, target, e); scale = Mathf.Lerp(1f, .45f, e);
                    if (time >= .92f) pill.gameObject.SetActive(false);
                }
                pill.anchoredPosition = new Vector2(position.x, -position.y);
                pill.localScale = new Vector3(scale, scale, 1);
                yield return null;
            }
            if (pill != null) Destroy(pill.gameObject);
            if (session == _screenSession) landed();
        }

        private IEnumerator MatchingNoMoreMatches(RectTransform pageFx, float centreY, int session, Action done)
        {
            var prompt = new GameObject("Matching.NoMoreMatches", typeof(RectTransform), typeof(CanvasGroup)).GetComponent<RectTransform>();
            prompt.SetParent(pageFx, false);
            prompt.anchorMin = prompt.anchorMax = new Vector2(0, 1); prompt.pivot = new Vector2(.5f, .5f);
            prompt.sizeDelta = new Vector2(500, 123); prompt.anchoredPosition = new Vector2(360, -centreY);
            var shadow = Panel(prompt, new Color(0, 0, 0, .22f)); Place(shadow, -5, -5, 510, 133); shadow.GetComponent<Image>().raycastTarget = false;
            var box = Panel(prompt, new Color(1, 1, 1, .96f)); Place(box, 0, 0, 500, 123); box.GetComponent<Image>().raycastTarget = false;
            var words = Text(box, "No more matches!", 54, FontStyle.Bold, MatchBannerInk);
            words.font = _font; words.fontStyle = FontStyle.Bold; words.color = MatchBannerInk; words.alignment = TextAnchor.MiddleCenter;
            words.horizontalOverflow = HorizontalWrapMode.Overflow; Stretch(words.rectTransform);
            var group = prompt.GetComponent<CanvasGroup>(); group.blocksRaycasts = false;
            Play(Sfx.Bad);
            float time = 0, total = .18f + .08f + 2.2f + .18f;
            while (time < total)
            {
                if (session != _screenSession || prompt == null) yield break;
                time += Time.unscaledDeltaTime;
                float scale = time < .18f ? Mathf.Lerp(.78f, 1.08f, 1 - (1 - time / .18f) * (1 - time / .18f))
                    : time < .26f ? Mathf.Lerp(1.08f, 1f, (time - .18f) / .08f) : 1f;
                prompt.localScale = new Vector3(scale, scale, 1);
                group.alpha = time > total - .18f ? Mathf.Clamp01((total - time) / .18f) : 1f;
                yield return null;
            }
            if (prompt != null) Destroy(prompt.gameObject);
            if (session == _screenSession) done();
        }

        // "Well Spotted!" (recording 20.0-22.0 s): emoji above a bordered white
        // box just below the last number row; pop 0.75 -> 1.13 -> 1.0 in 0.25 s,
        // a wink, then a swell-and-shrink exit, 2.0 s in total.
        private static readonly float[] WellSpottedTimes = { 0, .052f, .083f, .132f, .165f, .215f, .245f, 1.76f, 1.795f, 1.825f, 1.865f, 1.915f, 1.955f, 1.995f };
        private static readonly float[] WellSpottedScales = { .75f, 1.06f, 1.13f, 1.12f, 1.10f, 1.03f, 1f, 1f, 1.02f, 1.06f, 1.09f, 1.02f, .67f, 0f };

        private IEnumerator MatchingWellSpotted(RectTransform pageFx, float lastRowBottom, float boardBottom, int session, Action done)
        {
            float wait = 0;
            while (wait < .66f) { if (session != _screenSession) yield break; wait += Time.unscaledDeltaTime; yield return null; }
            float top = Mathf.Clamp(lastRowBottom - 20, MatchBoardTop + 20, boardBottom - 230);
            var banner = new GameObject("Matching.WellSpotted", typeof(RectTransform)).GetComponent<RectTransform>();
            banner.SetParent(pageFx, false);
            banner.anchorMin = banner.anchorMax = new Vector2(0, 1); banner.pivot = new Vector2(.5f, .5f);
            banner.sizeDelta = new Vector2(494, 210); banner.anchoredPosition = new Vector2(360, -(top + 105));
            var edge = Panel(banner, MatchBannerEdge); Place(edge, 0, 93, 494, 118); edge.GetComponent<Image>().raycastTarget = false;
            var fill = Panel(edge, Color.white); Place(fill, 5, 5, 484, 108); fill.GetComponent<Image>().raycastTarget = false;
            var words = Text(fill, "Well Spotted!", 56, FontStyle.Bold, MatchBannerInk);
            words.font = _font; words.fontStyle = FontStyle.Bold; words.color = MatchBannerInk; words.alignment = TextAnchor.MiddleCenter;
            words.horizontalOverflow = HorizontalWrapMode.Overflow; Stretch(words.rectTransform);
            var face = new GameObject("Matching.Emoji", typeof(RectTransform), typeof(CanvasRenderer), typeof(MatchingEmojiGraphic)).GetComponent<MatchingEmojiGraphic>();
            face.transform.SetParent(banner, false); face.raycastTarget = false; face.color = Color.white;
            Place(face.rectTransform, 188, 0, 117, 115);
            float time = 0;
            while (time < 2f)
            {
                if (session != _screenSession || banner == null) yield break;
                time += Time.unscaledDeltaTime;
                float scale = 0;
                for (int i = 1; i < WellSpottedTimes.Length; i++)
                    if (time <= WellSpottedTimes[i] || i == WellSpottedTimes.Length - 1)
                    {
                        float k = Mathf.Clamp01((time - WellSpottedTimes[i - 1]) / (WellSpottedTimes[i] - WellSpottedTimes[i - 1]));
                        scale = Mathf.Lerp(WellSpottedScales[i - 1], WellSpottedScales[i], k);
                        break;
                    }
                banner.localScale = new Vector3(scale, scale, 1);
                bool wink = time > .665f && time < 1.205f;
                if (face.Wink != wink) { face.Wink = wink; face.SetVerticesDirty(); }
                yield return null;
            }
            if (banner != null) Destroy(banner.gameObject);
            if (session == _screenSession) done();
        }
    }

    // Ruled-paper lines of the Matching Numbers board: 8 interior column lines
    // and a line under every 73-unit row (3 units thick).
    public sealed class MatchingGridGraphic : MaskableGraphic
    {
        public int Rows = 13, Columns = 9;
        public float Cell = 73, Line = 3;

        private void Quad(VertexHelper vh, float x0, float y0, float x1, float y1)
        {
            var r = rectTransform.rect;
            int at = vh.currentVertCount;
            vh.AddVert(new Vector3(r.xMin + x0, r.yMax - y1), color, Vector2.zero);
            vh.AddVert(new Vector3(r.xMin + x0, r.yMax - y0), color, Vector2.zero);
            vh.AddVert(new Vector3(r.xMin + x1, r.yMax - y0), color, Vector2.zero);
            vh.AddVert(new Vector3(r.xMin + x1, r.yMax - y1), color, Vector2.zero);
            vh.AddTriangle(at, at + 1, at + 2); vh.AddTriangle(at, at + 2, at + 3);
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            float height = rectTransform.rect.height, width = Columns * Cell + Line;
            for (int c = 1; c < Columns; c++) Quad(vh, c * Cell, 0, c * Cell + Line, height);
            for (int r = 0; r <= Rows; r++) Quad(vh, 0, r * Cell, width, r * Cell + Line);
        }
    }

    // Small flat shapes: the grey crown above the all-time pill and the play
    // mark on the video badge.
    public sealed class MatchingShapeGraphic : MaskableGraphic
    {
        public const int Crown = 0, Play = 1;
        public int Shape;

        private void Tri(VertexHelper vh, Vector2 a, Vector2 b, Vector2 c)
        {
            var r = rectTransform.rect;
            int at = vh.currentVertCount;
            foreach (var p in new[] { a, b, c }) vh.AddVert(new Vector3(r.xMin + p.x * r.width, r.yMax - p.y * r.height), color, Vector2.zero);
            vh.AddTriangle(at, at + 1, at + 2);
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (Shape == Play) { Tri(vh, new Vector2(0, 0), new Vector2(1, .5f), new Vector2(0, 1)); return; }
            // Crown: band plus three spikes, the middle one tallest (u right, v down).
            Tri(vh, new Vector2(0, .62f), new Vector2(1, .62f), new Vector2(1, 1));
            Tri(vh, new Vector2(0, .62f), new Vector2(1, 1), new Vector2(0, 1));
            Tri(vh, new Vector2(0, .64f), new Vector2(.04f, .2f), new Vector2(.34f, .64f));
            Tri(vh, new Vector2(.24f, .64f), new Vector2(.5f, 0), new Vector2(.76f, .64f));
            Tri(vh, new Vector2(.66f, .64f), new Vector2(.96f, .2f), new Vector2(1, .64f));
        }
    }

    // Independently drawn smiling face for the "Well Spotted!" banner, with
    // raised brows and a wink (recording 20.67-21.21 s).
    public sealed class MatchingEmojiGraphic : MaskableGraphic
    {
        public bool Wink;
        private static readonly Color Rim = new Color32(232, 150, 24, 255);
        private static readonly Color Outer = new Color32(250, 186, 38, 255);
        private static readonly Color Inner = new Color32(255, 226, 96, 255);
        private static readonly Color Feature = new Color32(94, 58, 26, 255);

        private void Ellipse(VertexHelper vh, Vector2 c, float rx, float ry, Color centre, Color edge)
        {
            int at = vh.currentVertCount;
            vh.AddVert(c, centre, Vector2.zero);
            const int segments = 40;
            for (int i = 0; i < segments; i++)
            {
                float a = i * Mathf.PI * 2 / segments;
                vh.AddVert(c + new Vector2(Mathf.Cos(a) * rx, Mathf.Sin(a) * ry), edge, Vector2.zero);
            }
            for (int i = 0; i < segments; i++) vh.AddTriangle(at, at + 1 + i, at + 1 + (i + 1) % segments);
        }

        private void Arc(VertexHelper vh, Vector2 c, float rx, float ry, float from, float to, float thickness, Color tint)
        {
            const int segments = 18;
            int at = vh.currentVertCount;
            for (int i = 0; i <= segments; i++)
            {
                float a = Mathf.Lerp(from, to, i / (float)segments) * Mathf.Deg2Rad;
                var dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                vh.AddVert(c + new Vector2(dir.x * (rx - thickness / 2), dir.y * (ry - thickness / 2)), tint, Vector2.zero);
                vh.AddVert(c + new Vector2(dir.x * (rx + thickness / 2), dir.y * (ry + thickness / 2)), tint, Vector2.zero);
                if (i > 0) { int p = at + (i - 1) * 2; vh.AddTriangle(p, p + 1, p + 3); vh.AddTriangle(p, p + 3, p + 2); }
            }
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            var r = rectTransform.rect; var c = r.center;
            float radius = Mathf.Min(r.width, r.height) / 2;
            Ellipse(vh, c, radius, radius, Rim, Rim);
            Ellipse(vh, c + new Vector2(0, radius * .03f), radius * .95f, radius * .95f, Inner, Outer);
            float eyeX = radius * .3f, eyeY = radius * .12f;
            Ellipse(vh, c + new Vector2(-eyeX, eyeY), radius * .1f, radius * .16f, Feature, Feature);
            if (Wink) Arc(vh, c + new Vector2(eyeX, eyeY - radius * .02f), radius * .13f, radius * .08f, 20, 160, radius * .06f, Feature);
            else Ellipse(vh, c + new Vector2(eyeX, eyeY), radius * .1f, radius * .16f, Feature, Feature);
            Arc(vh, c + new Vector2(-eyeX, eyeY + radius * .2f), radius * .16f, radius * .1f, 30, 150, radius * .05f, Feature);
            Arc(vh, c + new Vector2(eyeX, eyeY + radius * .2f), radius * .16f, radius * .1f, 30, 150, radius * .05f, Feature);
            Arc(vh, c + new Vector2(0, -radius * .12f), radius * .46f, radius * .36f, 205, 335, radius * .1f, Feature);
        }
    }
}
