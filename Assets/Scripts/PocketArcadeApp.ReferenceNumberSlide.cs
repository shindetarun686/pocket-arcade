using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketArcade
{
    // Number Slide (2048) presentation following the user's recording
    // "WhatsApp Video 2026-11-24 at 3.24.33 PM (2).mp4" (spec
    // UIReview/specs-20261124/73_2048.md, 720 x 1612 units) and the APK prefab
    // 73_2048: flat salmon page, MEDIUM MODE / ALL TIME pills, the 4 x 4 board
    // with tile wells, one centred Undo power button (dark until the first
    // move), the first-play SWIPE toast, 0.13 s slides, merge pop, spawn grow,
    // ripple on the first 4 / 8, ALL TIME sparkle, the APK "2048" success
    // digits and a score game-over screen. Rules and saves are the existing
    // NumberSlideBoard (numberslide.v1, best.73_2048.score).
    // Audit 2026-11-25 (UIReview/audit-20261125/73_2048.md): tile and digit
    // colours are the APK Z048Controller._types table, the goal and the undo
    // allowance per difficulty are the APK easy/medium/hardSettings (winScore
    // 1024 / 2048 / 2048, numUndos 2 / 1 / 0; the video badge at 0 is granted
    // offline) and tapping the inactive Undo shows the APK tips.
    public sealed partial class PocketArcadeApp
    {
        private static readonly Color SlidePage = new Color32(74, 31, 85, 255);    // recorded #CF806F
        private static readonly Color SlideBoardFill = new Color32(43, 18, 71, 255); // recorded #85555F
        private static readonly Color SlideWell = new Color32(67, 38, 107, 255);    // recorded #9D7576
        private static readonly Color SlidePill = new Color32(67, 40, 122, 255);       // recorded #50312E
        private static readonly Color SlideTealValue = new Color32(54, 199, 181, 255);
        private static readonly Color SlideTealLabel = new Color32(69, 195, 177, 255);
        private static readonly Color SlideDarkInk = new Color32(58, 32, 102, 255);     // recorded #434953
        // APK winScore: easy 1024, medium 2048, hard 2048 (tiers 3-4 independent).
        private static readonly int[] SlideGoals = { 1024, 2048, 2048, 4096, 8192 };
        // APK numUndos per game: easy 2, medium 1, hard 0 (tiers 3-4 independent).
        private static readonly int[] SlideUndos = { 2, 1, 0, 0, 0 };
        private const string SlideUndosKey = "numberslide.undos";

        // APK Z048Controller._types (tile colour, digit colour); the recording
        // matches 2-16 within capture tolerance.
        private static Color SlideRefTileColor(int value)
        {
            switch (value)
            {
                case 2: return new Color32(246, 240, 255, 255);    // #FFF2E2
                case 4: return new Color32(228, 214, 255, 255);    // #FFE9CD
                case 8: return new Color32(255, 194, 61, 255);    // #FFC477
                case 16: return new Color32(255, 159, 76, 255);    // #FFA762
                case 32: return new Color32(255, 122, 107, 255);    // #FF8456
                case 64: return new Color32(240, 80, 138, 255);     // #FF5F57
                case 128: return new Color32(192, 90, 224, 255);  // #C0C87D
                case 256: return new Color32(145, 204, 144, 255);  // #91CC90
                case 512: return new Color32(90, 204, 174, 255);   // #5ACCAE
                case 1024: return new Color32(0, 202, 212, 255);   // #00CAD4
                case 2048: return new Color32(0, 194, 240, 255);   // #00C2F0
                case 4096: return new Color32(66, 73, 82, 255);    // #424952
                case 8192: return new Color32(79, 91, 213, 255);   // #4F5BD5
                case 16384: return new Color32(155, 77, 202, 255); // #9B4DCA
                case 32768: return new Color32(244, 180, 0, 255);  // #F4B400
                case 65536: return new Color32(107, 35, 70, 255);  // #6B2346
                default: return new Color32(23, 23, 28, 255);      // #17171C (131072 and above)
            }
        }

        private static Color SlideRefDigitColor(int value)
        {
            switch (value)
            {
                case 2: case 4: case 8: case 32768: return new Color32(58, 32, 102, 255); // #424952
                case 256: case 512: return new Color32(50, 50, 50, 255);                  // #323232
                case 1024: case 2048: return new Color32(220, 220, 220, 255);             // #DCDCDC
                default: return value >= 131072 ? (Color)new Color32(244, 196, 48, 255) : Color.white; // #F4C430 / white
            }
        }

        private void ShowReferenceNumberSlide()
        {
            int session = ++_screenSession;
            const string id = "73_2048";
            int tier = Mathf.Clamp(ReferenceDifficultyFor(id), 0, SlideGoals.Length - 1);
            int goal = SlideGoals[tier];
            if (_numberSlide == null || _numberSlide.Goal != goal)
            {
                _numberSlide = new NumberSlideBoard(Environment.TickCount, goal);
                var saved = SaveStore.Load<NumberSlideSave>("numberslide.v1");
                if (saved != null)
                    try { _numberSlide.Restore(saved); }
                    catch (ArgumentException error) { Debug.LogWarning("Ignoring invalid Number Slide save: " + error.Message); _numberSlide = new NumberSlideBoard(Environment.TickCount, goal); saved = null; }
                if (saved == null) SaveStore.SetInt(SlideUndosKey, SlideUndos[tier]);
            }
            var board = _numberSlide;
            Action save = () => SaveStore.Write("numberslide.v1", board.Save());
            Action newBoard = () =>
            {
                _numberSlide = new NumberSlideBoard(Environment.TickCount, goal);
                SaveStore.SetInt("numberslide.wonshown", 0);
                SaveStore.SetInt(SlideUndosKey, SlideUndos[tier]);
                SaveStore.Write("numberslide.v1", _numberSlide.Save());
            };
            Action fresh = () => { newBoard(); ShowReferenceNumberSlide(); };
            bool busy = false, finished = false, sparkled = false;
            int moves = 0, bestAtStart = Mathf.Max(0, Best(id + ".score"));
            bool seen4 = false, seen8 = false;
            foreach (var v in board.Cells) { if (v >= 4) seen4 = true; if (v >= 8) seen8 = true; }

            // ---- Page and header (recorded boxes) ----
            var page = ReviewPage(SlidePage, "Reference.NumberSlide");
            _back = () => BackToLobby(id);
            ReviewCircle(page, "NumberSlide.Back", "chevron0", null, 18, 112, 96, Color.white, ReviewPink, () => BackToLobby(id));
            ReviewCircle(page, "NumberSlide.Restart", "restart", null, 606, 112, 96, Color.white, ReviewPink,
                () => { if (!busy) Confirm("New game?", "Replace this board? Your best score is kept.", () => { fresh(); if (finished) AnalyticsNextLevel(id); else AnalyticsRestart(id); }); });
            var pills = ShellModeHeader(page, SortDifficultyNames[tier] + " MODE", board.Score.ToString(), "ALL TIME", Mathf.Max(board.Score, bestAtStart).ToString(), SlidePill, SlideTealValue);
            foreach (var label in pills[1].transform.parent.GetComponentsInChildren<Text>())
                if (label.text == "ALL TIME") label.color = SlideTealLabel;

            // ---- Undo power button (recorded centre (360, 1404), 126 px) ----
            float undoCy = ReviewHeight - 208;
            Action undo = null;
            int undosLeft = Mathf.Clamp(SaveStore.GetInt(SlideUndosKey, SlideUndos[tier]), 0, 9);
            bool undidLast = false;
            var undoView = ShellPower(page, "NumberSlide.Undo", "Undo", "Undo", 360, undoCy, 126, ShellYellow, () => undo(), ShellBadge.Count, undosLeft);
            if (undosLeft <= 0) { AuditVideoBadge(undoView, 126, "NumberSlide.Undo"); MarkRewardedButton(undoView.Button.gameObject); }
            // Inactive look until a move exists, but taps still reach the handler
            // so the APK "No undo is possible right now..." tips can show.
            Action paintUndo = () => { undoView.SetActive(board.CanUndo); undoView.Button.interactable = true; };
            paintUndo();

            // ---- Board (recorded x 15-706, y 463-1151; wells 144 x 143, pitch 166.5 x 165.5) ----
            float top = 230, bottom = undoCy - 93, avail = bottom - top;
            float boardW = Mathf.Min(691, avail), s = boardW / 691f, boardH = 688 * s;
            float bx = (720 - boardW) / 2, by = top + Mathf.Max(0, avail - boardH) * .593f;
            var boardRect = Panel(page, SlideBoardFill); boardRect.name = "NumberSlide.Board";
            Place(boardRect, bx, by, boardW, boardH); ReviewPlate(boardRect, SlideBoardFill, 32 * s);
            GrapeTray(page, bx + 6, by + 6, boardW - 12, boardH - 12, SlideBoardFill, Grape.C(0x8A4FD6), 14, 34).SetSiblingIndex(boardRect.GetSiblingIndex());
            float pad = 24 * s, cellW = 144 * s, cellH = 143 * s, pitchX = 166.5f * s, pitchY = 165.5f * s;
            for (int i = 0; i < 16; i++)
            {
                var well = Panel(boardRect, SlideWell); well.name = "NumberSlide.Cell." + i; well.GetComponent<Image>().raycastTarget = false;
                Place(well, pad + i % 4 * pitchX, pad + i / 4 * pitchY, cellW, cellH); ReviewPlate(well, SlideWell, 6 * s);
            }
            var tileLayer = new GameObject("NumberSlide.Tiles", typeof(RectTransform)).GetComponent<RectTransform>();
            tileLayer.SetParent(boardRect, false); Place(tileLayer, 0, 0, boardW, boardH);
            Func<int, Vector2> anchorOf = i => new Vector2(pad + i % 4 * pitchX + cellW / 2, -(pad + i / 4 * pitchY + cellH / 2));
            var tiles = new RectTransform[16];
            Func<int, int, RectTransform> makeTile = (i, value) =>
            {
                Color face = SlideRefTileColor(value);
                var tile = Panel(tileLayer, face); tile.name = "NumberSlide.Tile." + i; tile.GetComponent<Image>().raycastTarget = false;
                PlaceCentered(tile, pad + i % 4 * pitchX, pad + i / 4 * pitchY, cellW, cellH); ReviewPlate(tile, face, 20 * s);
                GrapeGem(tile, 20 * s, 8);
                string text = value.ToString();
                int size = Mathf.RoundToInt((text.Length <= 2 ? 86 : text.Length == 3 ? 66 : text.Length == 4 ? 52 : 40) * s);
                var digits = ReviewText(tile, text, 0, 2 * s, cellW, cellH, size, SlideRefDigitColor(value));
                digits.alignment = TextAnchor.MiddleCenter;
                return tile;
            };
            Action rebuild = () =>
            {
                for (int i = 0; i < 16; i++) { if (tiles[i] != null) Destroy(tiles[i].gameObject); tiles[i] = null; }
                for (int i = 0; i < 16; i++) if (board.Cells[i] != 0) tiles[i] = makeTile(i, board.Cells[i]);
            };
            rebuild();

            Func<bool> alive = () => session == _screenSession && page != null;
            Action log = () =>
            {
                Debug.Log("ReferenceNumberSlide tier=" + tier + " goal=" + goal + " score=" + board.Score + " best=" + Mathf.Max(0, Best(id + ".score"))
                    + " moves=" + moves + " canUndo=" + board.CanUndo + " undos=" + SaveStore.GetInt(SlideUndosKey, SlideUndos[tier]) + " over=" + !board.HasMoves + " cells=" + string.Join(",", Array.ConvertAll(board.Cells, v => v.ToString())));
            };
            Action updateScores = () =>
            {
                if (board.Score > Best(id + ".score")) RecordBest(id + ".score", board.Score, false);
                pills[0].text = board.Score.ToString();
                AnalyticsScore(id, board.Score);
                pills[1].text = Mathf.Max(0, Best(id + ".score")).ToString();
                if (!sparkled && board.Score > bestAtStart && board.Score > 0)
                {
                    sparkled = true;
                    if (!MotionInstant) NumberSlideSparkle(page, 468, 176);
                }
            };
            Action showGameOver = () =>
            {
                finished = true;
                int score = board.Score, best = Mathf.Max(0, Best(id + ".score"));
                if (board.Won) AnalyticsWin(id, score); else AnalyticsLoss(id, score);
                StartCoroutine(ResultAfter(session, MotionInstant ? 0 : .7f, () => NumberSlideGameOver(session, score, best, score > 0 && score >= best && score > bestAtStart,
                    () => { fresh(); AnalyticsNextLevel(id); }, () => { newBoard(); BackToLobby(id); })));
            };
            Action afterMove = () =>
            {
                undidLast = false; paintUndo();
                updateScores(); save(); log();
                if (board.Won && SaveStore.GetInt("numberslide.wonshown", 0) == 0)
                {
                    SaveStore.SetInt("numberslide.wonshown", 1);
                    Play(Sfx.Win);
                    NumberSlideSuccess(page, boardRect, boardW, boardH, goal, s);
                }
                if (!board.HasMoves) showGameOver();
            };

            Action<SlideDirection> move = direction =>
            {
                if (session != _screenSession || busy || finished || _root.Find("ConfirmationOverlay") != null) return;
                var before = (int[])board.Cells.Clone();
                if (!board.Move(direction)) return;
                moves++; // the tip toast is not dismissed by moves in the recording
                var destination = SlideDestinations(before, direction);
                var merged = (bool[])board.LastMerged.Clone(); int spawn = board.LastSpawn;
                bool ripple4 = false, ripple8 = false; int rippleCell = -1;
                for (int i = 0; i < 16; i++)
                {
                    if (!merged[i]) continue;
                    if (board.Cells[i] == 4 && !seen4) { seen4 = true; ripple4 = true; rippleCell = i; }
                    else if (board.Cells[i] == 8 && !seen8) { seen8 = true; ripple8 = true; rippleCell = i; }
                }
                bool anyMerge = Array.IndexOf(merged, true) >= 0;
                if (MotionInstant)
                {
                    rebuild(); Play(anyMerge ? Sfx.Merge : Sfx.Place); afterMove(); return;
                }
                busy = true;
                var movers = new List<RectTransform>(); var from = new List<Vector2>(); var to = new List<Vector2>(); var spans = new List<float>();
                float slideTime = 0;
                for (int i = 0; i < 16; i++)
                {
                    if (destination[i] < 0 || tiles[i] == null) continue;
                    movers.Add(tiles[i]); from.Add(tiles[i].anchoredPosition); to.Add(anchorOf(destination[i]));
                    if (destination[i] != i) tiles[i].SetAsLastSibling();
                    int cellsMoved = Mathf.Abs(destination[i] % 4 - i % 4) + Mathf.Abs(destination[i] / 4 - i / 4);
                    // Recorded (re-measured 2026-11-27): one cell 0.13 s (12.71-12.84),
                    // two cells 0.19 s (14.30-14.49), near-constant speed with an
                    // eased stop, so longer slides take longer.
                    float span = cellsMoved == 0 ? 0 : .07f + .06f * cellsMoved;
                    spans.Add(span); slideTime = Mathf.Max(slideTime, span);
                }
                StartCoroutine(PetdokuTween(alive, 0, slideTime, t =>
                {
                    float time = t * slideTime;
                    for (int k = 0; k < movers.Count; k++)
                    {
                        if (movers[k] == null) continue;
                        float local = spans[k] <= 0 ? 1 : Mathf.Clamp01(time / spans[k]);
                        movers[k].anchoredPosition = Vector2.Lerp(from[k], to[k], 1 - Mathf.Pow(1 - local, 1.6f));
                    }
                }, () =>
                {
                    rebuild();
                    Play(anyMerge ? Sfx.Merge : Sfx.Place);
                    for (int i = 0; i < 16; i++)
                    {
                        if (tiles[i] == null) continue;
                        var tile = tiles[i];
                        if (merged[i])
                        {
                            // Recorded pop: 146 -> 161 (x1.12) at +0.08 s -> 144 at +0.16 s.
                            StartCoroutine(PetdokuTween(alive, 0, .16f, t =>
                            {
                                if (tile != null) tile.localScale = Vector3.one * (t < .5f ? Mathf.Lerp(1.01f, 1.12f, t * 2) : Mathf.Lerp(1.12f, 1, (t - .5f) * 2));
                            }));
                        }
                        else if (i == spawn)
                        {
                            // Recorded spawn (re-measured): starts ~0.06 s after the slide,
                            // 35/57/84/117/134/143 px every ~0.04 s, i.e. 0.25 s, 1-(1-t)^1.5.
                            tile.localScale = Vector3.zero;
                            StartCoroutine(PetdokuTween(alive, .06f, .25f, t =>
                            {
                                if (tile != null) tile.localScale = Vector3.one * (1 - Mathf.Pow(1 - t, 1.5f));
                            }));
                        }
                    }
                    if ((ripple4 || ripple8) && rippleCell >= 0) NumberSlideRipple(tileLayer, anchorOf(rippleCell), cellW, cellH, s, alive);
                    busy = false;
                    afterMove();
                }));
            };

            undo = () =>
            {
                if (session != _screenSession || busy || finished) return;
                if (!board.CanUndo)
                {
                    var old = page.Find("Shell.Toast"); if (old != null) Destroy(old.gameObject);
                    ShellToast(page, undidLast ? "No undo is possible right now, as you just undid the last move already."
                        : "No undo is possible right now, as you haven't made any moves yet!", null, 2.5f);
                    return;
                }
                // APK numUndos per game; at 0 the original shows the video badge:
                // free undos first, then a rewarded ad in AdMob builds (granted
                // directly where there are no ads).
                int left = Mathf.Clamp(SaveStore.GetInt(SlideUndosKey, SlideUndos[tier]), 0, 9);
                WithRewardedAd(left <= 0, () =>
                {
                    if (busy || finished || !board.Undo()) return;
                    if (left > 0)
                    {
                        left--; SaveStore.SetInt(SlideUndosKey, left);
                        if (undoView.BadgeText != null) undoView.BadgeText.text = left.ToString();
                        if (left == 0) { AuditVideoBadge(undoView, 126, "NumberSlide.Undo"); MarkRewardedButton(undoView.Button.gameObject); }
                    }
                    undidLast = true;
                    Play(Sfx.Tap); rebuild();
                    paintUndo();
                    pills[0].text = board.Score.ToString();
                    AnalyticsScore(id, board.Score);
                    save(); log();
                });
            };

            StartCoroutine(SwipeInput(session, () => boardRect, d => move(d == 0 ? SlideDirection.Left : d == 1 ? SlideDirection.Right : d == 2 ? SlideDirection.Up : SlideDirection.Down)));

            // First-play tip toast (recorded: 3.5 s after the game appears,
            // slides up 0.38 s, holds 4.2 s, fades 0.35 s).
            bool freshBoard = !board.CanUndo && board.Score == 0;
            if (freshBoard && !MotionInstant)
                StartCoroutine(ResultAfter(session, 3.5f, () =>
                {
                    if (moves == 0 && !finished) ShellToast(page, "SWIPE your finger to move all\ntiles in the desired direction\n(up, down, left or right).", "SWIPE", 4.2f);
                }));

            save(); log();
            if (!board.HasMoves) showGameOver();
        }

        // Recorded ripple (14.89-15.04 s after the first 4; 17.08-17.50 s after
        // the first 8): a translucent white square grows from the tile size to
        // about 175 px and fades.
        private void NumberSlideRipple(RectTransform layer, Vector2 centre, float w, float h, float s, Func<bool> alive)
        {
            var ring = Panel(layer, new Color(1, 1, 1, 0)); ring.name = "NumberSlide.Ripple"; ring.GetComponent<Image>().raycastTarget = false;
            ring.anchorMin = ring.anchorMax = new Vector2(0, 1); ring.pivot = new Vector2(.5f, .5f);
            ring.anchoredPosition = centre; ring.sizeDelta = new Vector2(w, h);
            ReviewPlate(ring, new Color(1, 1, 1, 0), 10 * s);
            var image = ring.GetComponent<Image>();
            // Re-measured: starts ~0.35 s after the merge, 144 > 162 > 175 > 179 px
            // over ~0.12 s, gone by ~0.22 s.
            StartCoroutine(PetdokuTween(alive, .35f, .22f, t =>
            {
                if (ring == null) return;
                ring.localScale = Vector3.one * Mathf.Lerp(1, 180f / 144f, 1 - (1 - t) * (1 - t));
                image.color = new Color(1, 1, 1, .5f * (1 - t));
            }, () => { if (ring != null) Destroy(ring.gameObject); }));
        }

        // Recorded starburst over the ALL TIME value at the first record (about 0.6 s).
        private void NumberSlideSparkle(RectTransform page, float x, float y)
        {
            var glow = NutsFxImage(page, Art.Glow, new Color(1, 1, 1, .8f), x, y, 150, 90);
            var glowFx = glow.gameObject.AddComponent<NutsFxParticle>(); glowFx.Life = .6f; glowFx.FadeIn = .08f; glowFx.FadeOut = .4f; glowFx.Grow = .3f;
            for (int k = 0; k < 10; k++)
            {
                float a = k * Mathf.PI * 2 / 10;
                var star = NutsFxStar(page, k % 2 == 0 ? Color.white : (Color)SlideTealValue, x + Mathf.Cos(a) * 18, y - Mathf.Sin(a) * 12, k % 2 == 0 ? 18 : 12);
                var fx = star.gameObject.AddComponent<NutsFxParticle>();
                fx.Velocity = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 120; fx.Life = .6f; fx.FadeOut = .35f; fx.Spin = 180;
            }
        }

        // APK Z048Controller/Canvas/2048Success: large white digits (93 pt
        // canvas). Shown once when the tier's goal tile appears; the digits pop
        // in one after another, hold, and fade; play continues underneath.
        private void NumberSlideSuccess(RectTransform page, RectTransform boardRect, float boardW, float boardH, int goal, float s)
        {
            var layer = new GameObject("NumberSlide.Success", typeof(RectTransform), typeof(CanvasGroup)).GetComponent<RectTransform>();
            layer.SetParent(boardRect, false); Place(layer, 0, 0, boardW, boardH);
            var shade = Panel(layer, new Color(SlideBoardFill.r, SlideBoardFill.g, SlideBoardFill.b, .72f)); Stretch(shade);
            ReviewPlate(shade, new Color(SlideBoardFill.r, SlideBoardFill.g, SlideBoardFill.b, .72f), 14);
            shade.GetComponent<Image>().raycastTarget = false;
            string text = goal.ToString();
            float digitW = Mathf.Min(120, (boardW - 60) / text.Length);
            float left = (boardW - digitW * text.Length) / 2;
            var digits = new List<Text>();
            for (int k = 0; k < text.Length; k++)
            {
                var digit = ReviewText(layer, text[k].ToString(), left + k * digitW, boardH / 2 - 90, digitW, 180, 150, Color.white);
                digit.alignment = TextAnchor.MiddleCenter;
                digits.Add(digit);
            }
            if (MotionInstant) { Destroy(layer.gameObject, .1f); return; }
            // APK 2048Success JTransitions: panel opacity in 0.5 s; each digit
            // rises from 200 canvas units below (canvas 600 high, ~2.7 ref px
            // per unit) and fades in over 0.5 s, delays 0.3/0.4/0.5/0.6 s; on
            // exit the digits move 200 units up and fade (0.5 s delay, 0.2 s)
            // and the panel fades (1.8 s delay, 0.5 s). Four spinning stars
            // fade in over ~2 s. The moment the exit starts is not recorded:
            // here it follows the last digit after a short hold [I].
            var group = layer.GetComponent<CanvasGroup>(); group.alpha = 0;
            float rise = 200 * 2.7f * s, exitAt = 1.4f;
            Func<bool> alive = () => layer != null;
            StartCoroutine(PetdokuTween(alive, 0, .5f, t => group.alpha = t));
            for (int k = 0; k < digits.Count; k++)
            {
                var digit = digits[k]; var rect = digit.rectTransform; Vector2 home = rect.anchoredPosition;
                rect.anchoredPosition = home - new Vector2(0, rise); digit.color = new Color(1, 1, 1, 0);
                StartCoroutine(PetdokuTween(alive, .3f + .1f * Mathf.Min(k, 3), .5f, t =>
                {
                    float e = 1 - (1 - t) * (1 - t);
                    rect.anchoredPosition = home - new Vector2(0, rise * (1 - e)); digit.color = new Color(1, 1, 1, e);
                }));
                StartCoroutine(PetdokuTween(alive, exitAt + .5f, .2f, t =>
                {
                    rect.anchoredPosition = home + new Vector2(0, rise * t * t); digit.color = new Color(1, 1, 1, 1 - t);
                }));
            }
            float[] starX = { 81.6f, 30.5f, -102.2f, -92.6f }, starY = { 131.8f, -100.7f, -143.2f, 191.8f }, starScale = { 1f, .6f, .3f, 1.1f };
            float[] starDelay = { .15f, .1f, .2f, 0f }, starFade = { 2f, .7f, .7f, .7f };
            for (int k = 0; k < 4; k++)
            {
                float size = 40 * 2.7f * s * starScale[k] * .6f;
                var star = NutsFxStar(layer, Color.white, boardW / 2 + starX[k] * 2.7f * s * .6f, boardH / 2 - starY[k] * 2.7f * s * .6f, size);
                var fx = star.gameObject.AddComponent<NutsFxParticle>(); fx.Life = exitAt + 2.3f; fx.FadeIn = starDelay[k] + starFade[k]; fx.FadeOut = .5f; fx.Spin = 120;
            }
            StartCoroutine(PetdokuTween(alive, exitAt + 1.8f, .5f, t => group.alpha = 1 - t, () => { if (layer != null) Destroy(layer.gameObject); }));
        }

        // Score game over (APK: board full -> shell score Game Over; layout
        // follows the recorded shared result screens: plum dim, white title,
        // coral Home and green PLAY AGAIN with darker lips).
        private void NumberSlideGameOver(int session, int score, int best, bool newBest, Action playAgain, Action home)
        {
            if (session != _screenSession) return;
            var existing = _root.Find("NumberSlide.GameOver"); if (existing != null) Destroy(existing.gameObject);
            var overlay = Panel(_root, new Color(53 / 255f, 42 / 255f, 60 / 255f, .95f)); overlay.name = "NumberSlide.GameOver";
            Stretch(overlay); overlay.GetComponent<Image>().raycastTarget = true;
            var layer = new GameObject("NumberSlide.GameOver.Layer", typeof(RectTransform), typeof(CanvasGroup)).GetComponent<RectTransform>();
            layer.SetParent(overlay, false); Place(layer, 0, 0, 720, ReviewHeight); layer.localScale = Vector3.one * (ScreenW / 720f);
            float shift = (ReviewHeight - 1612) * .35f;
            var title = ReviewText(layer, "GAME OVER", 20, 380 + shift, 680, 100, 76, Color.white); title.alignment = TextAnchor.MiddleCenter;
            var scoreLabel = ReviewText(layer, "SCORE", 20, 580 + shift, 680, 44, 34, Color.white); scoreLabel.alignment = TextAnchor.MiddleCenter;
            var scoreValue = ReviewText(layer, score.ToString(), 20, 626 + shift, 680, 110, 96, Color.white); scoreValue.alignment = TextAnchor.MiddleCenter;
            var bestLabel = ReviewText(layer, "ALL TIME", 20, 780 + shift, 680, 40, 30, SlideTealLabel); bestLabel.alignment = TextAnchor.MiddleCenter;
            var bestValue = ReviewText(layer, best.ToString(), 20, 820 + shift, 680, 70, 60, SlideTealValue); bestValue.alignment = TextAnchor.MiddleCenter;
            if (newBest)
            {
                var badge = ReviewText(layer, "NEW BEST!", 20, 900 + shift, 680, 50, 38, new Color32(252, 202, 67, 255)); badge.alignment = TextAnchor.MiddleCenter;
                if (!MotionInstant) UiMotion.Pop(badge, .3f, .3f);
            }
            Action close = () => { if (overlay != null) { overlay.gameObject.SetActive(false); Destroy(overlay.gameObject); } };
            var homeButton = ShellLipButton(layer, "NumberSlide.Home", "", ShellCoral, new Color32(211, 106, 89, 255), 88, 1069 + shift, 119, 119, () => { close(); home(); });
            var house = Art.ReferenceIcon("Home");
            if (house != null)
            {
                var img = new GameObject("HomeIcon", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                img.transform.SetParent(homeButton.transform, false); img.sprite = house; img.preserveAspect = true; img.raycastTarget = false;
                Place(img.rectTransform, 28, 26, 63, 60);
            }
            ShellLipButton(layer, "NumberSlide.PlayAgain", "PLAY AGAIN", ShellGreen, new Color32(34, 157, 58, 255), 242, 1069 + shift, 390, 119, () => { close(); playAgain(); });
            _back = () => { close(); home(); };
            Play(Sfx.Lose);
            if (!MotionInstant) UiMotion.Fade(layer, .25f);
            Debug.Log("ReferenceNumberSlide gameover score=" + score + " best=" + best);
        }
    }
}
