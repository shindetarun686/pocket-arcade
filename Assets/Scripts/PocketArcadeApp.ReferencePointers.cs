using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketArcade
{
    // Pointers presentation following the user's recording
    // Screen_Recording_20261124_151334 (Medium Level 1): pale board with a dot
    // grid, bent pointer lines, three hearts, a progress bar and a hint button.
    // A free pointer turns rainbow and slides out head-first leaving sparkles;
    // a blocked one turns red, bumps into its blocker, returns and costs a
    // heart. Lines, hearts and effects are independently drawn.
    public sealed partial class PocketArcadeApp
    {
        private PointerPathBoard _pointerPaths;
        // Columns x rows per tier; Medium is measured from the recording (25 x 21).
        private static readonly int[,] PointerGrid = { { 15, 13 }, { 25, 21 }, { 25, 27 }, { 25, 31 }, { 25, 35 } };
        private const int PointerCoverage = 82;
        private static Color PointerPage { get { return PaperPage; } }
        // Line colours of the paper mock-up (day, night): maroon, blue, green, rose, ink, gold, plum.
        private static readonly Color[] PointerLineDay = { Grape.C(0x7A1F3D), Grape.C(0x4F86B8), Grape.C(0x4F9A7A), Grape.C(0xB0475A), Grape.C(0x241A26), Grape.C(0xC9A24A), Grape.C(0x6E3B5E) };
        private static readonly Color[] PointerLineNight = { Grape.C(0xE0A0B2), Grape.C(0x8FB4D6), Grape.C(0x7FC4A4), Grape.C(0xD9788A), Grape.C(0xF1EAE4), Grape.C(0xE0BE6A), Grape.C(0xC79BC0) };
        private const float PointerBarWidth = 405, PointerBarHeight = 16;

        private PointerPathBoard CreatePointerPaths(int level, int difficulty)
        {
            difficulty = Mathf.Clamp(difficulty, 0, PointerGrid.GetLength(0) - 1);
            int rows = PointerGrid[difficulty, 1] + Mathf.Min(6, (Mathf.Max(1, level) - 1) / 3 * 2);
            return new PointerPathBoard(LevelSeed("141_ARROWS", level) + difficulty * 101, PointerGrid[difficulty, 0], rows, PointerCoverage);
        }

        private void ShowReferencePointers()
        {
            int session = ++_screenSession;
            const string id = "141_ARROWS";
            int difficulty = ReferenceDifficultyFor(id);
            if (_pointerPaths == null)
            {
                var saved = SaveStore.Load<PointerPathSave>("pointers.v2");
                try { _pointerPaths = saved == null ? CreatePointerPaths(Level(id), difficulty) : PointerPathBoard.FromSave(saved); }
                catch (ArgumentException) { _pointerPaths = CreatePointerPaths(Level(id), difficulty); }
            }
            var board = _pointerPaths;
            bool finished = board.IsSolved || SaveStore.GetInt("pointers.lives", 3) <= 0;
            Action<PointerPathBoard> replace = next => { _pointerPaths = next; SaveStore.SetInt("pointers.lives", 3); ShowReferencePointers(); };
            Action retry = () => replace(CreatePointerPaths(Level(id), difficulty));
            Action nextLevel = () => { int level = Level(id) + 1; SetLevel(id, level); replace(CreatePointerPaths(level, difficulty)); };

            PointerPathGraphic.Ink = PaperText;
            var page = ReviewPage(PointerPage, "Reference.Pointers");
            PtrMfPlainPage(page, PointerPage, false);
            _back = () => BackToLobby(id);
            var backButton = ReviewCircle(page, "Pointers.Back", "chevron0", null, 20, 112, 96, Color.white, ReviewPink, _back);
            var restartButton = ReviewCircle(page, "Pointers.Restart", "restart", null, 604, 112, 96, Color.white, ReviewPink,
                () => Confirm("Restart level?", "Put every pointer back?", () => { retry(); AnalyticsRestart(id); }));
            PtrMfRestyleCircle(backButton, "PaperBack");
            PtrMfRestyleCircle(restartButton, "PaperReset");
            // Paper header: muted tier over a bold "Level N" (no plate or pill).
            PtrMfHeaderTexts(page, SortDifficultyNames[Mathf.Clamp(difficulty, 0, SortDifficultyNames.Length - 1)], "Level " + Level(id));

            var hearts = new PointerHeartGraphic[3];
            for (int i = 0; i < 3; i++)
            {
                var heart = new GameObject("Pointers.Heart." + i, typeof(RectTransform), typeof(CanvasRenderer), typeof(PointerHeartGraphic)).GetComponent<PointerHeartGraphic>();
                heart.transform.SetParent(page, false); heart.raycastTarget = false;
                PlaceCentered(heart.rectTransform, 38 + i * 51.5f, 248, 34, 34);
                hearts[i] = heart;
            }
            // Paper progress bar: rounded track, green fill and the percentage on the right.
            var track = Panel(page, ReferenceDarkMode ? Grape.C(0x3A3034) : Grape.C(0xDED6CC)); track.name = "Pointers.Track";
            Place(track, 208, 240, PointerBarWidth, PointerBarHeight); ReviewPlate(track, track.GetComponent<Image>().color, PointerBarHeight / 2); track.GetComponent<Image>().raycastTarget = false;
            var fill = Panel(page, Grape.C(0x4F9A7A)); fill.name = "Pointers.Fill";
            Place(fill, 208, 240, 0, PointerBarHeight); ReviewPlate(fill, Grape.C(0x4F9A7A), PointerBarHeight / 2); fill.GetComponent<Image>().raycastTarget = false;
            var percent = ReviewText(page, "0%", 628, 232, 80, 32, 22, PaperText2, false);
            percent.name = "Pointers.Percent"; percent.alignment = TextAnchor.MiddleRight; percent.raycastTarget = false;
            // APK ArrowsProgressBar: tweenDuration 1.0 s, ease 9 (out-cubic).
            float shownProgress = PointerBarWidth * (board.Count - board.Remaining) / Mathf.Max(1, board.Count);
            fill.sizeDelta = new Vector2(shownProgress, PointerBarHeight);
            int progressToken = 0;
            Action updateHud = () =>
            {
                int lives = Mathf.Clamp(SaveStore.GetInt("pointers.lives", 3), 0, 3);
                for (int i = 0; i < 3; i++) hearts[i].color = i < lives ? (ReferenceDarkMode ? Grape.C(0xE0A0B2) : Grape.C(0x7A1F3D)) : PointerHeartGraphic.LostTint;
                percent.text = Mathf.RoundToInt(100f * (board.Count - board.Remaining) / Mathf.Max(1, board.Count)) + "%";
                float target = PointerBarWidth * (board.Count - board.Remaining) / Mathf.Max(1, board.Count);
                if (MotionInstant || Mathf.Abs(target - fill.sizeDelta.x) < .5f) { fill.sizeDelta = new Vector2(target, PointerBarHeight); return; }
                StartCoroutine(PointerProgressTween(fill, target, ++progressToken, () => progressToken, session));
            };
            updateHud();

            // Board: square cells, centred in the space between header and hint.
            float top = 322, bottom = ReviewHeight - 285, available = Mathf.Max(200, bottom - top);
            float cell = Mathf.Min(640f / board.Columns, available / board.Rows);
            float boardW = board.Columns * cell, boardH = board.Rows * cell;
            var area = Panel(page, new Color(1, 1, 1, 0)); area.name = "Pointers.Board";
            Place(area, (720 - boardW) / 2, top + (available - boardH) / 2, boardW, boardH);
            // Board mat (decoration only): paper card with a hairline edge.
            const float matPad = 14;
            var matEdge = Panel(page, PaperHair2); matEdge.name = "Pointers.MatEdge";
            Place(matEdge, area.anchoredPosition.x - matPad - 2, -area.anchoredPosition.y - matPad - 2, boardW + 2 * matPad + 4, boardH + 2 * matPad + 4);
            ReviewPlate(matEdge, PaperHair2, 38); matEdge.GetComponent<Image>().raycastTarget = false;
            matEdge.SetSiblingIndex(area.GetSiblingIndex());
            var mat = Panel(page, PaperSurface); mat.name = "Pointers.Mat";
            Place(mat, area.anchoredPosition.x - matPad, -area.anchoredPosition.y - matPad, boardW + 2 * matPad, boardH + 2 * matPad); ReviewPlate(mat, PaperSurface, 36); mat.GetComponent<Image>().raycastTarget = false;
            mat.SetSiblingIndex(area.GetSiblingIndex());
            var dots = new GameObject("Pointers.Dots", typeof(RectTransform), typeof(CanvasRenderer), typeof(PointerDotsGraphic)).GetComponent<PointerDotsGraphic>();
            dots.transform.SetParent(area, false); TopLeft(dots.rectTransform, boardW, boardH);
            dots.Columns = board.Columns; dots.Rows = board.Rows; dots.Cell = cell; dots.color = (ReferenceDarkMode ? Grape.C(0x5A4650) : Grape.C(0xDDC6CB)); dots.raycastTarget = false;

            var lines = new PointerPathGraphic[board.Count];
            var exits = new float[board.Count];
            var busy = new bool[board.Count];
            Func<int, Vector2> centre = c => new Vector2((c % board.Columns + .5f) * cell, -(c / board.Columns + .5f) * cell);
            for (int p = 0; p < board.Count; p++)
            {
                if (board.IsRemoved(p)) continue;
                var line = new GameObject("Pointers.Line." + p, typeof(RectTransform), typeof(CanvasRenderer), typeof(PointerPathGraphic)).GetComponent<PointerPathGraphic>();
                line.transform.SetParent(area, false); TopLeft(line.rectTransform, boardW, boardH); line.raycastTarget = false;
                line.Cell = cell; line.color = Color.white;
                var inks = ReferenceDarkMode ? PointerLineNight : PointerLineDay;
                line.Body = inks[p % inks.Length];
                var path = board.Path(p); var points = new List<Vector2>();
                foreach (int c in path) points.Add(centre(c));
                int d = board.Direction(p);
                Vector2 step = new Vector2(PointerPathBoard.Dx[d], -PointerPathBoard.Dy[d]);
                exits[p] = (board.ExitDistance(p) + 3) * cell;
                points.Add(points[points.Count - 1] + step * (exits[p] + 1400));
                line.SetPath(points, path.Length);
                line.Style = board.IsMarked(p) ? PointerPathGraphic.Look.Mistake : PointerPathGraphic.Look.Normal;
                lines[p] = line;
            }
            if (!MotionInstant) StartCoroutine(PointerBoardEntry(area, lines, session));

            // Out of lives: the shared original failure flow (Level Failed ->
            // Save me / No thanks -> LEVEL FAILED with Home / PLAY AGAIN; the
            // APK flag forceShowPlayAgainInGameOver = 1). Save me's rewarded ad is
            // gated by ShowLevelFailed (direct grant where there are no ads).
            Action failed = () => ShowLevelFailed(
                () => { SaveStore.SetInt("pointers.lives", 1); ShowReferencePointers(); },
                null, retry, () => BackToLobby(id));

            Action<int> tap = null;
            tap = p =>
            {
                if (session != _screenSession || finished || p < 0 || busy[p] || board.IsRemoved(p)) return;
                if (SaveStore.GetInt("pointers.lives", 3) <= 0) return;
                var line = lines[p];
                if (board.Remove(p))
                {
                    Play(Sfx.Pop);
                    SaveStore.Write("pointers.v2", board.Save());
                    updateHud();
                    bool solved = board.IsSolved;
                    if (solved) finished = true;
                    if (solved) AnalyticsWin(id);
                    Action done = () =>
                    {
                        if (session != _screenSession) return;
                        if (solved)
                        {
                            // APK: ArrowsController.celebrationParticlesPrefab "Confetti"
                            // in ConfettiContainer before the shared NextLevel
                            // transition (timing not recorded; independently drawn).
                            if (!MotionInstant) PointerConfetti(page);
                            StartCoroutine(ResultAfter(session, MotionInstant ? .25f : .9f, () => ShowResult(true, "Level " + Level(id) + " clear!", "Every pointer found its way out.",
                                new[] { new Stat("Lives left", Mathf.Max(0, SaveStore.GetInt("pointers.lives", 3)) + " / 3") }, "NEXT LEVEL", nextLevel)));
                        }
                    };
                    if (MotionInstant || line == null) { if (line != null) Destroy(line.gameObject); done(); }
                    else { busy[p] = true; StartCoroutine(PointerLeave(line, area, board.Path(p).Length, exits[p], cell, session, done)); }
                    return;
                }
                // Blocked: turn red, bump into the blocker, come back, lose a heart.
                board.Mark(p);
                SaveStore.Write("pointers.v2", board.Save());
                int lives = SaveStore.GetInt("pointers.lives", 3) - 1;
                SaveStore.SetInt("pointers.lives", lives);
                Play(Sfx.Bad);
                if (line != null) line.Style = PointerPathGraphic.Look.Mistake;
                int lost = Mathf.Clamp(lives, 0, 2);
                Action after = () =>
                {
                    if (session != _screenSession) return;
                    updateHud();
                    if (lives <= 0 && !finished)
                    {
                        finished = true;
                        failed();
                    }
                };
                // Recording 26.6-27.45 s: when the red pointer hits its blocker the
                // lost heart swells to ~1.55x (.17 s), then floats up ~70 px and
                // fades (.35 s), leaving a white heart in its slot.
                Action hit = () => { if (session == _screenSession && hearts[lost] != null) { PointerHeartLoss(page, hearts[lost]); hearts[lost].color = PointerHeartGraphic.LostTint; } };
                if (MotionInstant || line == null) after();
                else { busy[p] = true; StartCoroutine(PointerBump(line, Mathf.Max(0, board.BlockDistance(p)) * cell + cell * .3f, session, hit, () => { busy[p] = false; after(); })); }
            };

            // Taps anywhere on a line select it; the nearest line wins near gaps.
            var input = area.gameObject.AddComponent<PointerBoardInput>();
            area.GetComponent<Image>().raycastTarget = true;
            input.Tapped = local =>
            {
                int gx = Mathf.FloorToInt(local.x / cell), gy = Mathf.FloorToInt(-local.y / cell), best = -1;
                float bestDistance = float.MaxValue;
                for (int oy = -1; oy <= 1; oy++)
                for (int ox = -1; ox <= 1; ox++)
                {
                    int x = gx + ox, y = gy + oy;
                    if (x < 0 || y < 0 || x >= board.Columns || y >= board.Rows) continue;
                    int owner = board.PointerAt(y * board.Columns + x);
                    if (owner < 0) continue;
                    float distance = Vector2.Distance(local, centre(y * board.Columns + x));
                    if (distance < bestDistance && distance < cell * 1.1f) { bestDistance = distance; best = owner; }
                }
                tap(best);
            };
            // Invisible head targets (also used by the UI verification).
            for (int p = 0; p < board.Count; p++)
            {
                if (board.IsRemoved(p)) continue;
                int captured = p; Vector2 head = centre(board.Head(p));
                var target = ReviewButton(area, "Pointers.Path." + p, "", new Color(1, 1, 1, 0), () => tap(captured), head.x - cell / 2, -head.y - cell / 2, cell, cell);
                target.transition = Selectable.Transition.None;
            }

            // Recording (Medium Level 1): gold hint, 100 px, centre (625, 1407)
            // with a green rewarded-video badge and no caption. Every hint is a
            // rewarded ad in AdMob builds (granted directly where there are no ads).
            var hint = ShellPower(page, "Pointers.Hint", "Hint", null, 360, ReviewHeight - 205, 100, ReviewGold, () =>
            {
                if (finished) return;
                int h = board.Hint();
                if (h < 0 || lines[h] == null) return;
                // Never ask for another video while the hinted line is still shown.
                if (AdsEnabled && lines[h].Style == PointerPathGraphic.Look.Hint) return;
                WithRewardedAd(true, () =>
                {
                    if (finished || lines[h] == null || board.IsRemoved(h)) return;
                    AnalyticsHint(id);
                    Play(Sfx.Pop);
                    lines[h].Style = PointerPathGraphic.Look.Hint; lines[h].SetVerticesDirty();
                });
            }, ShellBadge.Video);
            hint.Button.interactable = true;
            PtrMfHintSkin(hint, 100, false);
            SaveStore.Write("pointers.v2", board.Save());
            Debug.Log("ReferencePointers level=" + Level(id) + " grid=" + board.Columns + "x" + board.Rows + " pointers=" + board.Count + " remaining=" + board.Remaining
                + " lives=" + SaveStore.GetInt("pointers.lives", 3) + " cell=" + cell.ToString("0.0"));
            if (board.IsSolved) StartCoroutine(ResultAfter(session, .2f, () => ShowResult(true, "Level " + Level(id) + " clear!", "Every pointer found its way out.", null, "NEXT LEVEL", nextLevel)));
            // Re-entering a level whose lives ran out resumes the failure flow.
            else if (SaveStore.GetInt("pointers.lives", 3) <= 0) StartCoroutine(ResultAfter(session, .2f, failed));
        }

        // Recording 151334 3.66-4.27 s: the board zooms in about its centre
        // from ~0.55x to 1x (~0.6 s, ease-out; APK ArrowsPanZoom zoom-in 0.75 s,
        // its start hidden by the splash fade) while every pointer grows back
        // from its arrow head to full length (~0.35 s).
        private IEnumerator PointerBoardEntry(RectTransform area, PointerPathGraphic[] lines, int session)
        {
            if (area == null) yield break;
            Vector2 home = area.anchoredPosition, size = area.sizeDelta;
            const float zoom = .6f, grow = .36f, from = .55f;
            float time = 0;
            while (true)
            {
                if (area == null || session != _screenSession) yield break;
                float z = Mathf.Clamp01(time / zoom), g = Mathf.Clamp01(time / grow);
                float s = Mathf.Lerp(from, 1, 1 - (1 - z) * (1 - z));
                area.localScale = new Vector3(s, s, 1);
                area.anchoredPosition = home + new Vector2(size.x * (1 - s) / 2, -size.y * (1 - s) / 2);
                float reveal = Mathf.Lerp(.15f, 1, 1 - (1 - g) * (1 - g));
                foreach (var line in lines) if (line != null && line.Offset == 0 && line.Style != PointerPathGraphic.Look.Rainbow) { line.Reveal = reveal; line.SetVerticesDirty(); }
                if (z >= 1 && g >= 1) break;
                yield return null;
                time += Time.unscaledDeltaTime;
            }
            area.localScale = Vector3.one; area.anchoredPosition = home;
            foreach (var line in lines) if (line != null && line.Reveal < 1) { line.Reveal = 1; line.SetVerticesDirty(); }
        }

        private IEnumerator PointerProgressTween(RectTransform fill, float target, int token, Func<int> current, int session)
        {
            float from = fill.sizeDelta.x, time = 0;
            while (time < 1f)
            {
                if (fill == null || session != _screenSession || current() != token) yield break;
                time += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(time), e = 1 - (1 - t) * (1 - t) * (1 - t);
                fill.sizeDelta = new Vector2(Mathf.Lerp(from, target, e), PointerBarHeight);
                yield return null;
            }
            if (fill != null && current() == token) fill.sizeDelta = new Vector2(target, PointerBarHeight);
        }

        // Confetti shower from the top of the board (independently drawn).
        private void PointerConfetti(RectTransform page)
        {
            Color[] colors = { new Color32(255, 196, 40, 255), new Color32(23, 178, 183, 255), new Color32(240, 72, 110, 255),
                new Color32(80, 150, 255, 255), new Color32(120, 210, 90, 255), new Color32(190, 110, 240, 255) };
            var random = new System.Random(unchecked((int)(Time.realtimeSinceStartup * 1000)));
            for (int i = 0; i < 44; i++)
            {
                float x = 20 + (float)random.NextDouble() * 680, y = 330 + (float)random.NextDouble() * 80;
                var piece = NutsFxImage(page, i % 4 == 0 ? ReviewDisc() : null, colors[random.Next(colors.Length)], x, y,
                    8 + (float)random.NextDouble() * 6, 14 + (float)random.NextDouble() * 8);
                piece.localRotation = Quaternion.Euler(0, 0, (float)random.NextDouble() * 360);
                var fx = piece.gameObject.AddComponent<NutsFxParticle>();
                fx.Velocity = new Vector2(((float)random.NextDouble() - .5f) * 260, 120 + (float)random.NextDouble() * 260);
                fx.Gravity = 520; fx.Spin = ((float)random.NextDouble() - .5f) * 720; fx.Sway = 30;
                fx.Delay = (float)random.NextDouble() * .15f; fx.Life = 1.3f + (float)random.NextDouble() * .5f; fx.FadeIn = .02f; fx.FadeOut = .4f;
            }
        }

        private static void TopLeft(RectTransform rect, float width, float height)
        {
            rect.anchorMin = rect.anchorMax = new Vector2(0, 1); rect.pivot = new Vector2(0, 1);
            rect.anchoredPosition = Vector2.zero; rect.sizeDelta = new Vector2(width, height);
        }

        // Head-first exit: accelerating slide in rainbow colours with a trail
        // of fading sparkles (recording ~20.0-20.8 s and 23.0-24.8 s).
        private IEnumerator PointerLeave(PointerPathGraphic line, RectTransform area, int cells, float exitDistance, float cell, int session, Action done)
        {
            line.Style = PointerPathGraphic.Look.Rainbow; line.Reveal = 1;
            float travel = line.Length + exitDistance, time = 0, v0 = cell * 12, accel = cell * 80, sparkle = 0;
            bool trail = GameSettingOn(GameSettingPointersSparkle); // setup gear "Sparkle trail"
            var random = new System.Random(unchecked((int)(Time.realtimeSinceStartup * 1000)));
            while (line != null && session == _screenSession && line.Offset < travel)
            {
                float dt = Time.unscaledDeltaTime; time += dt;
                line.Offset = v0 * time + .5f * accel * time * time;
                line.HuePhase = Mathf.Repeat(time * 1.6f, 1);
                line.SetVerticesDirty();
                sparkle += dt;
                while (trail && sparkle > .018f)
                {
                    sparkle -= .018f;
                    Vector2 tangent;
                    // Sparkles fall along the stretch the tail has just left.
                    Vector2 at = line.PointAt(Mathf.Max(0, line.Offset - (float)random.NextDouble() * cell * 3), out tangent);
                    var dot = NutsFxImage(area, ReviewDisc(), Color.HSVToRGB((float)random.NextDouble(), .7f, 1),
                        at.x + ((float)random.NextDouble() - .5f) * cell * .7f, -at.y + ((float)random.NextDouble() - .5f) * cell * .7f, 5 + (float)random.NextDouble() * 4, 5 + (float)random.NextDouble() * 4);
                    var fx = dot.gameObject.AddComponent<NutsFxParticle>();
                    fx.Life = .35f + (float)random.NextDouble() * .3f; fx.FadeOut = .3f; fx.FadeIn = .02f;
                    fx.Velocity = new Vector2(((float)random.NextDouble() - .5f) * 30, ((float)random.NextDouble() - .5f) * 30);
                }
                yield return null;
            }
            if (line != null) Destroy(line.gameObject);
            if (session == _screenSession) done();
        }

        private void PointerHeartLoss(RectTransform page, PointerHeartGraphic slot)
        {
            var ghost = new GameObject("Pointers.HeartLost", typeof(RectTransform), typeof(CanvasRenderer), typeof(PointerHeartGraphic)).GetComponent<PointerHeartGraphic>();
            ghost.transform.SetParent(page, false); ghost.raycastTarget = false; ghost.color = slot.color;
            var rect = ghost.rectTransform; var from = slot.rectTransform;
            rect.anchorMin = from.anchorMin; rect.anchorMax = from.anchorMax; rect.pivot = from.pivot;
            rect.anchoredPosition = from.anchoredPosition; rect.sizeDelta = from.sizeDelta;
            StartCoroutine(PointerHeartLossMotion(rect, ghost, _screenSession));
        }

        private IEnumerator PointerHeartLossMotion(RectTransform rect, Graphic ghost, int session)
        {
            Vector2 home = rect.anchoredPosition; Color tint = ghost.color;
            float time = 0;
            while (time < .52f)
            {
                if (rect == null || session != _screenSession) yield break;
                time += Time.unscaledDeltaTime;
                float g = Mathf.Clamp01(time / .17f), r = Mathf.Clamp01((time - .17f) / .35f);
                rect.localScale = Vector3.one * (1 + .55f * (1 - (1 - g) * (1 - g)));
                rect.anchoredPosition = home + new Vector2(0, 70 * r * r);
                ghost.color = new Color(tint.r, tint.g, tint.b, tint.a * (1 - r));
                yield return null;
            }
            if (rect != null) Destroy(rect.gameObject);
        }

        // Blocked: slide forward to the blocker and back (recording ~26.8-27.3 s).
        private IEnumerator PointerBump(PointerPathGraphic line, float distance, int session, Action hit, Action done)
        {
            float outward = Mathf.Clamp(distance / (line.Cell * 30), .1f, .35f), time = 0;
            line.Reveal = 1;
            while (line != null && session == _screenSession && time < outward * 1.5f + .05f)
            {
                time += Time.unscaledDeltaTime;
                if (hit != null && time >= outward) { hit(); hit = null; }
                // Recording 26.76-27.10 s: out ~.2 s, back about twice as fast.
                float t = time < outward ? time / outward : time < outward + .05f ? 1 : 1 - (time - outward - .05f) / (outward * .5f);
                line.Offset = distance * Mathf.SmoothStep(0, 1, Mathf.Clamp01(t));
                line.SetVerticesDirty();
                yield return null;
            }
            if (line != null) { line.Offset = 0; line.SetVerticesDirty(); }
            if (session == _screenSession) done();
        }
    }
}
