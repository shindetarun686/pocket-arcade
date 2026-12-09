using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace PocketArcade
{
    // Escape (Traffic style) presentation following the user's recording
    // "WhatsApp Video 2026-11-24 at 3.24.34 PM" (Medium Levels 4-5; spec
    // UIReview/specs-20261124/110_UNBLOCKME.md) and the APK UI sheet
    // (apk-ui-analysis-20261124/110_UNBLOCKME.md). Dark page, grey frame with
    // an exit gap and chevrons, top-down vehicles from the APK CAR_* / TRUCK_*
    // / BUS_01 sprites (tinted), the red target truck, swipe-to-slide with an
    // ease-out snap and motion streak, yellow Undo (inactive until the first
    // move) and Hint, the truck's drive-off with a star trail, then the shared
    // level transition with "NEXT LEVEL". Rules: EscapeRefModels.cs. Hint
    // visuals, bushes' drawing and colours beyond the recording are independent.
    public sealed partial class PocketArcadeApp
    {
        private EscapeRefBoard _escapeRef;
        private bool _escapeArrived;
        private const string EscapeRefSaveKey = "escape.v2";
        // Paper theme: cream page, grass frame with a cream ring, dark asphalt, flat tinted vehicles.
        private static readonly Color EscapeFrame = Grape.C(0x6DAE6B);
        private static readonly Color EscapeRing = Grape.C(0xEFE6C6);
        private static readonly Color EscapeCurb = Grape.C(0x2E2733);
        private static readonly Color EscapeAsphalt = Grape.C(0x5B5461);
        private static readonly Color EscapeWell = Grape.C(0x3A3340);
        private static readonly Color EscapeChevron = Grape.C(0xF2A93B);
        private static readonly Color EscapeRed = Grape.C(0xE0564A);
        private static readonly Color EscapeShadow = new Color32(30, 24, 38, 130);
        private static readonly Color[] EscapePalette = {
            Grape.C(0xF4EEDD), Grape.C(0x6D9CD3), Grape.C(0xE0B960), Grape.C(0x6CB892), Grape.C(0x9A3A62), Grape.C(0xE9A38A) };

        private sealed class EscapeVehicleView
        {
            public RectTransform Root;
            public int Version;
        }

        private void ShowReferenceEscape()
        {
            int session = ++_screenSession;
            const string id = "110_UNBLOCKME";
            int tier = Mathf.Clamp(ReferenceDifficultyFor(id), 0, 4);
            int level = Level(id);
            if (_escapeRef == null || _escapeRef.Tier != tier || _escapeRef.Level != level)
            {
                _escapeRef = null;
                var saved = SaveStore.Load<EscapeRefSave>(EscapeRefSaveKey);
                if (saved != null)
                    try { var restored = EscapeRefBoard.FromSave(saved); if (restored.Tier == tier && restored.Level == level) _escapeRef = restored; }
                    catch (ArgumentException) { }
                if (_escapeRef == null) _escapeRef = EscapeRefBoard.Create(tier, level, LevelSeed(id, level) + tier * 101);
            }
            var board = _escapeRef;
            bool arrived = _escapeArrived; _escapeArrived = false;
            bool finished = board.IsSolved, busy = false;
            Action save = () => SaveStore.Write(EscapeRefSaveKey, board.Save());
            Action next = () =>
            {
                AnalyticsWin(id);
                int n = Level(id) + 1; SetLevel(id, n);
                _escapeRef = EscapeRefBoard.Create(tier, n, LevelSeed(id, n) + tier * 101);
                SaveStore.Write(EscapeRefSaveKey, _escapeRef.Save());
                _escapeArrived = true;
                ShowReferenceEscape();
                AnalyticsNextLevel(id);
            };

            // ---- Header (recorded: white circles, dark pill, white Level) ----
            // Built under a plain name so no dark backdrop pattern is drawn, then renamed.
            var page = ReviewPage(PaperPage, "Reference.Escape.Paper");
            page.name = "Reference.Escape";
            _back = () => BackToLobby(id);
            PaperGameIconButton(page, "Escape.Back", "PaperBack", 15, 72, 80, 44, PaperText2, () => BackToLobby(id));
            PaperGameIconButton(page, "Escape.Restart", "PaperReset", 625, 72, 80, 44, PaperText, () =>
            {
                if (busy || finished) return;
                Confirm("Restart level?", "Put every vehicle back where it started?", () => { board.Restart(); save(); ShowReferenceEscape(); AnalyticsRestart(id); });
            });
            var levelText = EscapeHeader(page, SortDifficultyNames[tier], "Level " + level);

            // ---- Board geometry (recorded L4: 5 x 6, pitch 124.6, frame 12 px, centre y ~759) ----
            int w = board.Width, h = board.Height, row = board.ExitRow;
            float controlsCy = ReviewHeight - 267, areaTop = 262, areaBottom = controlsCy - 90;
            float cell = Mathf.Min(655f / w, Mathf.Min(747f, areaBottom - areaTop - 31) / h);
            float wellW = cell * w + 7, wellH = cell * h + 7, outerW = wellW + 24, outerH = wellH + 24;
            float boardCy = (areaTop + areaBottom) / 2, outerX = 360 - outerW / 2, outerY = boardCy - outerH / 2;
            float gridX = outerX + 15.5f, gridY = outerY + 15.5f;
            var frame = Panel(page, EscapeFrame); frame.name = "Escape.Frame"; Place(frame, outerX, outerY, outerW, outerH);
            ReviewPlate(frame, EscapeFrame, 28); frame.GetComponent<Image>().raycastTarget = false;
            GrapeDrop(frame.GetComponent<Image>(), 4);
            var trim = Panel(page, EscapeRing); trim.name = "Escape.Trim"; trim.GetComponent<Image>().raycastTarget = false;
            Place(trim, outerX + 7, outerY + 7, wellW + 10, wellH + 10); ReviewPlate(trim, EscapeRing, 14);
            var well = Panel(page, EscapeCurb); well.name = "Escape.Well"; Place(well, outerX + 12, outerY + 12, wellW, wellH);
            ReviewPlate(well, EscapeCurb, 8); well.GetComponent<Image>().raycastTarget = false;
            var asphalt = Panel(well, EscapeAsphalt); asphalt.name = "Escape.Asphalt"; Place(asphalt, 4, 4, wellW - 8, wellH - 8);
            ReviewPlate(asphalt, EscapeAsphalt, 5); asphalt.GetComponent<Image>().raycastTarget = false;
            // Faint lane lines between the cells (grid origin is gridX/gridY, asphalt starts at outerX/Y + 16).
            for (int g = 1; g < w; g++)
            {
                var line = Panel(asphalt, new Color(1, 1, 1, .07f)); line.name = "Escape.Lane";
                Place(line, gridX + g * cell - (outerX + 16) - .75f, gridY - (outerY + 16), 1.5f, cell * h); line.GetComponent<Image>().raycastTarget = false;
            }
            for (int g = 1; g < h; g++)
            {
                var line = Panel(asphalt, new Color(1, 1, 1, .07f)); line.name = "Escape.Lane";
                Place(line, gridX - (outerX + 16), gridY + g * cell - (outerY + 16) - .75f, cell * w, 1.5f); line.GetComponent<Image>().raycastTarget = false;
            }
            // Exit: a one-cell gap in the right frame on the target's row with three chevrons.
            var gap = Panel(page, EscapeWell); gap.name = "Escape.Exit";
            Place(gap, outerX + 12 + wellW - 8, gridY + row * cell, outerW - wellW - 12 + 28, cell); ReviewPlate(gap, EscapeWell, 8);
            gap.GetComponent<Image>().raycastTarget = false;
            for (int k = 1; k < 2; k++)
            {
                var chevron = new GameObject("Escape.ExitChevron." + k, typeof(RectTransform), typeof(CanvasRenderer), typeof(EscapeChevronGraphic)).GetComponent<EscapeChevronGraphic>();
                chevron.transform.SetParent(page, false); chevron.raycastTarget = false; chevron.color = EscapeChevron;
                PlaceCentered(chevron.rectTransform, outerX + outerW - 4 - 11, gridY + row * cell + cell / 2 + (k - 1) * cell * .27f - 14, 22, 28);
            }
            var area = new GameObject("Escape.Board", typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
            area.SetParent(page, false); Place(area, gridX, gridY, cell * w, cell * h);
            area.GetComponent<Image>().color = new Color(0, 0, 0, 0); area.GetComponent<Image>().raycastTarget = false;
            var streakLayer = new GameObject("Escape.Streaks", typeof(RectTransform)).GetComponent<RectTransform>();
            streakLayer.SetParent(area, false); Place(streakLayer, 0, 0, cell * w, cell * h);
            var shadowLayer = new GameObject("Escape.Shadows", typeof(RectTransform)).GetComponent<RectTransform>();
            shadowLayer.SetParent(area, false); Place(shadowLayer, 0, 0, cell * w, cell * h);
            var vehicleLayer = new GameObject("Escape.Vehicles", typeof(RectTransform)).GetComponent<RectTransform>();
            vehicleLayer.SetParent(area, false); Place(vehicleLayer, 0, 0, cell * w, cell * h);
            var fxLayer = new GameObject("Escape.Fx", typeof(RectTransform)).GetComponent<RectTransform>();
            fxLayer.SetParent(area, false); Place(fxLayer, 0, 0, cell * w, cell * h);

            var views = new EscapeVehicleView[board.Count];
            var shadows = new RectTransform[board.Count];
            Func<int, Vector2> slot = i =>
            {
                var v = board.Vehicle(i);
                return new Vector2(v.X * cell, v.Y * cell);
            };
            Action<int, Vector2> setPosition = (i, topLeft) =>
            {
                views[i].Root.anchoredPosition = new Vector2(topLeft.x, -topLeft.y);
                if (shadows[i] != null) shadows[i].anchoredPosition = new Vector2(topLeft.x + 4, -topLeft.y - 6);
            };

            // ---- Controls ----
            ShellPowerButton undoView = null, hintView = null;
            Action undo = null, hint = null;
            Action buildHint = () =>
            {
                if (hintView != null) Destroy(hintView.Button.gameObject);
                hintView = ColorConnectTool(page, "Escape.Hint", 0, "Hint", 436, controlsCy + 40, 100, () => hint(),
                    board.Hints > 0 ? ShellBadge.Count : ShellBadge.Video, board.Hints);
            };
            undoView = ColorConnectTool(page, "Escape.Undo", 1, "Undo", 284, controlsCy + 40, 100, () => undo());
            buildHint();
            Action paintUndo = () => undoView.SetActive(board.CanUndo && !finished);
            paintUndo();

            Action log = () =>
            {
                var layout = new System.Text.StringBuilder();
                for (int i = 0; i < board.Count; i++)
                {
                    var v = board.Vehicle(i);
                    if (i > 0) layout.Append(';');
                    layout.Append(v.X).Append(',').Append(v.Y).Append(v.Horizontal ? 'h' : 'v').Append(v.Length);
                }
                Debug.Log("ReferenceEscape level=" + level + " tier=" + tier + " size=" + w + "x" + h + " vehicles=" + board.Count + " moves=" + board.Moves
                    + " hints=" + board.Hints + " undo=" + board.CanUndo + " solved=" + board.IsSolved + " cell=" + cell.ToString("0.0") + " layout=" + layout);
            };

            // ---- Hint visuals (not recorded; independent) ----
            RectTransform hintGhost = null;
            Action clearHint = () => { if (hintGhost != null) Destroy(hintGhost.gameObject); hintGhost = null; };

            // ---- Vehicles ----
            Action<int> exitFlow = null;
            Action<int, Vector2, Vector2, float, Action> slide = (i, from, to, duration, done) =>
            {
                views[i].Version++;
                int v = views[i].Version;
                if (MotionInstant) { setPosition(i, to); if (done != null) done(); return; }
                bool horizontal = board.Vehicle(i).Horizontal;
                var vehicle = board.Vehicle(i);
                float thick = cell * .5f;
                RectTransform streak = null;
                if ((to - from).magnitude > cell * .4f)
                {
                    streak = Panel(streakLayer, new Color(.05f, .06f, .07f, .55f)); streak.name = "Escape.MotionStreak";
                    streak.GetComponent<Image>().raycastTarget = false; ReviewPlate(streak, new Color(.05f, .06f, .07f, .55f), thick / 2);
                }
                float length = vehicle.Length * cell;
                Func<bool> alive = () =>
                {
                    bool ok = session == _screenSession && views[i].Version == v;
                    if (!ok && streak != null) { Destroy(streak.gameObject); streak = null; }
                    return ok;
                };
                StartCoroutine(SceTween(alive, 0, duration, t =>
                {
                    float e = 1 - Mathf.Pow(1 - t, 3);
                    var p = Vector2.Lerp(from, to, e);
                    setPosition(i, p);
                    if (streak != null)
                    {
                        float a = horizontal ? Mathf.Min(from.x, p.x) : Mathf.Min(from.y, p.y), b = horizontal ? Mathf.Max(from.x, p.x) : Mathf.Max(from.y, p.y);
                        if (horizontal) Place(streak, a + cell * .2f, p.y + (cell - thick) / 2, b - a + length - cell * .4f, thick);
                        else Place(streak, p.x + (cell - thick) / 2, a + cell * .2f, thick, b - a + length - cell * .4f);
                    }
                }, () =>
                {
                    if (streak != null)
                    {
                        var image = streak.GetComponent<Image>();
                        StartCoroutine(SceTween(() => session == _screenSession && streak != null, 0, .1f, t => { if (image != null) image.color = new Color(.05f, .06f, .07f, .55f * (1 - t)); },
                            () => { if (streak != null) Destroy(streak.gameObject); }));
                    }
                    if (done != null) done();
                }));
            };

            int dragIndex = -1, reachNeg = 0, reachPos = 0;
            float pressAxis = 0, dragDelta = 0;
            Vector2 dragBase = Vector2.zero;
            Action<int, Vector2> dragBegan = (i, local) =>
            {
                if (session != _screenSession || busy || finished || dragIndex >= 0) return;
                var v = board.Vehicle(i);
                if (v.Kind == EscapeRefBoard.KindBush) { if (!MotionInstant) UiMotion.Shake(views[i].Root); return; }
                dragIndex = i; views[i].Version++;
                reachNeg = board.Reach(i, -1); reachPos = board.Reach(i, 1);
                pressAxis = v.Horizontal ? local.x : -local.y; dragDelta = 0; dragBase = slot(i);
            };
            Action<int, Vector2> dragMoved = (i, local) =>
            {
                if (i != dragIndex) return;
                var v = board.Vehicle(i);
                float axis = v.Horizontal ? local.x : -local.y;
                dragDelta = Mathf.Clamp(axis - pressAxis, -reachNeg * cell, reachPos * cell);
                setPosition(i, dragBase + (v.Horizontal ? new Vector2(dragDelta, 0) : new Vector2(0, dragDelta)));
            };
            Action<int, Vector2> dragEnded = (i, velocity) =>
            {
                if (i != dragIndex) return;
                dragIndex = -1;
                var v = board.Vehicle(i);
                float speed = v.Horizontal ? velocity.x : -velocity.y;
                int cells = Mathf.RoundToInt(dragDelta / cell);
                // A quick swipe sends the vehicle as far as it can go.
                if (Mathf.Abs(speed) > 1300 && Mathf.Abs(dragDelta) > cell * .08f) cells = speed > 0 ? reachPos : -reachNeg;
                cells = Mathf.Clamp(cells, -reachNeg, reachPos);
                var current = dragBase + (v.Horizontal ? new Vector2(dragDelta, 0) : new Vector2(0, dragDelta));
                if (cells == 0 || !board.Move(i, cells)) { slide(i, current, slot(i), .12f, null); return; }
                clearHint(); save(); paintUndo(); log();
                if (board.IsSolved) AnalyticsWin(id);
                if (board.IsSolved) { finished = true; paintUndo(); exitFlow(i); return; }
                busy = true;
                slide(i, current, slot(i), .25f, () => { busy = false; Play(Sfx.Place); });
            };

            for (int i = 0; i < board.Count; i++)
            {
                var v = board.Vehicle(i);
                float rw = (v.Horizontal ? v.Length : 1) * cell, rh = (v.Horizontal ? 1 : v.Length) * cell;
                var view = new EscapeVehicleView();
                var root = new GameObject("Escape.Vehicle." + i, typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
                root.SetParent(vehicleLayer, false); Place(root, v.X * cell, v.Y * cell, rw, rh);
                var hit = root.GetComponent<Image>(); hit.color = new Color(0, 0, 0, 0); hit.raycastTarget = true;
                view.Root = root; views[i] = view;
                if (v.Kind == EscapeRefBoard.KindBush) { EscapeBush(root, cell); continue; }
                var sprite = EscapeSprite(v);
                float facing = v.Kind == EscapeRefBoard.KindTarget ? 90 : v.Horizontal ? ((i + v.Style) % 2 == 0 ? 90 : -90) : ((i + v.Style) % 2 == 0 ? 0 : 180);
                float thick = cell * .92f, length = v.Length * cell - cell * .08f;
                Color tint = v.Kind == EscapeRefBoard.KindTarget ? EscapeRed : EscapePalette[Mathf.Abs(v.Style) % EscapePalette.Length];
                var shadow = new GameObject("Escape.Shadow." + i, typeof(RectTransform)).GetComponent<RectTransform>();
                shadow.SetParent(shadowLayer, false); Place(shadow, v.X * cell + 4, v.Y * cell + 6, rw, rh); shadows[i] = shadow;
                EscapeVehicleImage(shadow, sprite, EscapeShadow, rw, rh, thick, length, facing, v);
                EscapeVehicleImage(root, sprite, tint, rw, rh, thick, length, facing, v);
                if (v.Kind == EscapeRefBoard.KindTarget)
                {
                    var emblem = new GameObject("Escape.TargetChevron", typeof(RectTransform), typeof(CanvasRenderer), typeof(EscapeChevronGraphic)).GetComponent<EscapeChevronGraphic>();
                    emblem.transform.SetParent(root, false); emblem.raycastTarget = false; emblem.color = new Color32(222, 62, 54, 255); emblem.Thickness = .34f;
                    PlaceCentered(emblem.rectTransform, rw * .33f - cell * .14f, rh / 2 - cell * .17f, cell * .28f, cell * .34f);
                }
                int captured = i;
                var drag = root.gameObject.AddComponent<EscapeDragInput>();
                drag.Area = area;
                drag.Began = local => dragBegan(captured, local);
                drag.Moved = local => dragMoved(captured, local);
                drag.Ended = velocity => dragEnded(captured, velocity);
            }

            // Recorded drive-off (0.29 s): fast start, slight deceleration, star
            // and smoke trail; the level is complete as soon as it leaves.
            exitFlow = i =>
            {
                Play(Sfx.Good);
                Action complete = () =>
                {
                    if (session != _screenSession) return;
                    Play(Sfx.Win);
                    if (Art.HasReferenceArtwork) ShowLevelPraise(next, "NEXT LEVEL", null, level);
                    else ShowResult(true, "Escaped!", "The red truck is out.", new[] { new Stat("Moves", board.Moves.ToString()) }, "NEXT LEVEL", next);
                };
                if (MotionInstant) { complete(); return; }
                busy = true;
                var root = views[i].Root;
                Vector2 start = new Vector2(root.anchoredPosition.x, -root.anchoredPosition.y);
                float end = 720 - gridX + 40, travel = end - start.x;
                var random = new System.Random(unchecked((int)(Time.realtimeSinceStartup * 1000)));
                float lastStar = start.x;
                Color[] starTints = { new Color32(255, 214, 80, 255), Color.white, new Color32(255, 186, 60, 255) };
                var smokeTop = NutsFxImage(fxLayer, Art.Glow, new Color32(196, 112, 58, 200), start.x, start.y + cell * .12f, 10, cell * .16f);
                var smokeBottom = NutsFxImage(fxLayer, Art.Glow, new Color32(196, 112, 58, 200), start.x, start.y + cell * .88f, 10, cell * .16f);
                StartCoroutine(SceTween(() => session == _screenSession && root != null, 0, .3f, t =>
                {
                    float x = start.x + travel * (1 - Mathf.Pow(1 - t, 1.5f));
                    setPosition(i, new Vector2(x, start.y));
                    float tail = x;
                    while (lastStar < tail - cell * .3f)
                    {
                        lastStar += cell * .3f;
                        var star = NutsFxStar(fxLayer, starTints[random.Next(starTints.Length)], lastStar, start.y + cell * (.25f + (float)random.NextDouble() * .5f), 12 + (float)random.NextDouble() * 12);
                        var fx = star.gameObject.AddComponent<NutsFxParticle>();
                        fx.Life = .3f + (float)random.NextDouble() * .2f; fx.FadeIn = .03f; fx.FadeOut = .2f; fx.Spin = 160; fx.Grow = .3f;
                    }
                    float smokeW = Mathf.Max(10, tail - start.x);
                    foreach (var smoke in new[] { smokeTop, smokeBottom })
                        if (smoke != null) { smoke.sizeDelta = new Vector2(smokeW + cell * .4f, cell * .16f); smoke.anchoredPosition = new Vector2(start.x + smokeW / 2, smoke.anchoredPosition.y); }
                }, () =>
                {
                    foreach (var smoke in new[] { smokeTop, smokeBottom })
                        if (smoke != null) { var fx = smoke.gameObject.AddComponent<NutsFxParticle>(); fx.Life = .3f; fx.FadeIn = .001f; fx.FadeOut = .28f; fx.StartAlpha = .8f; }
                    StartCoroutine(ResultAfter(session, .05f, complete));
                }));
            };

            undo = () =>
            {
                if (session != _screenSession || busy || finished || dragIndex >= 0) return;
                var before = new Vector2[board.Count];
                for (int i = 0; i < board.Count; i++) before[i] = slot(i);
                if (!board.Undo()) return;
                clearHint(); save(); paintUndo(); log();
                for (int i = 0; i < board.Count; i++)
                    if (slot(i) != before[i]) slide(i, before[i], slot(i), .22f, null);
            };

            hint = () =>
            {
                if (session != _screenSession || busy || finished || dragIndex >= 0) return;
                var move = board.Hint(60000);
                if (move == null) return;
                // Free hints first; at 0 the video badge plays a rewarded ad in
                // AdMob builds (granted directly where there are no ads).
                WithRewardedAd(board.Hints <= 0, () =>
                {
                    if (busy || finished || dragIndex >= 0) return;
                    AnalyticsHint(id);
                    if (board.Hints > 0) { board.Hints--; buildHint(); }
                    save(); Play(Sfx.Pop);
                    clearHint();
                    var v = board.Vehicle(move[0]);
                    int dx = v.Horizontal ? move[1] : 0, dy = v.Horizontal ? 0 : move[1];
                    float gw = (v.Horizontal ? v.Length : 1) * cell, gh = (v.Horizontal ? 1 : v.Length) * cell;
                    hintGhost = Panel(fxLayer, new Color(1, 1, 1, .2f)); hintGhost.name = "Escape.HintGhost";
                    Place(hintGhost, (v.X + dx) * cell + cell * .05f, (v.Y + dy) * cell + cell * .05f, gw - cell * .1f, gh - cell * .1f);
                    ReviewPlate(hintGhost, new Color(1, 1, 1, .2f), cell * .16f); hintGhost.GetComponent<Image>().raycastTarget = false;
                    var arrow = Art.ReferenceIcon("DirectionArrow");
                    if (arrow != null)
                    {
                        var icon = new GameObject("Escape.HintArrow", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                        icon.transform.SetParent(hintGhost, false); icon.sprite = arrow; icon.preserveAspect = true; icon.color = Grape.NightReward; icon.raycastTarget = false;
                        PlaceCentered(icon.rectTransform, (gw - cell * .1f) / 2 - cell * .3f, (gh - cell * .1f) / 2 - cell * .2f, cell * .6f, cell * .4f);
                        icon.rectTransform.localRotation = Quaternion.Euler(0, 0, dx > 0 ? 0 : dx < 0 ? 180 : dy > 0 ? -90 : 90);
                    }
                    if (!MotionInstant) { UiMotion.Pulse(views[move[0]].Root); UiMotion.Fade(hintGhost, .2f); }
                    log();
                });
            };

            // The recorded header sparkle around the new "Level N" (NewLevelEffect)
            // is drawn by the shared praise transition (ShellNewLevelEffect); a
            // second, Escape-only ring of stars and a label pulse used to run on
            // top of it here and were removed (2026-11-27 motion audit).

            save(); log();
            if (finished) StartCoroutine(ResultAfter(session, MotionInstant ? 0 : .3f, next));
        }

        private static Sprite EscapeSprite(EscapeRefVehicle v)
        {
            string name;
            if (v.Kind == EscapeRefBoard.KindTarget || v.Kind == EscapeRefBoard.KindTruck) name = "TRUCK_04";
            else if (v.Kind == EscapeRefBoard.KindLong) name = v.Style % 2 == 0 ? "TRUCK_06" : "BUS_01";
            else name = v.Style % 2 == 0 ? "CAR_01" : "CAR_02";
            return Art.ReferenceIcon(name);
        }

        // Vertical sprite rotated into the vehicle's cell span.
        private void EscapeVehicleImage(RectTransform parent, Sprite sprite, Color tint, float rw, float rh, float thick, float length, float facing, EscapeRefVehicle v)
        {
            var image = new GameObject(sprite != null ? sprite.name : "Escape.Body", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            image.transform.SetParent(parent, false); image.raycastTarget = false; image.color = tint;
            PlaceCentered(image.rectTransform, rw / 2 - thick / 2, rh / 2 - length / 2, thick, length);
            image.rectTransform.localRotation = Quaternion.Euler(0, 0, facing);
            if (sprite != null) image.sprite = sprite;
            else ReviewPlate(image.rectTransform, tint, thick * .3f);
        }

        // Independent bush tile: soft shadow and a round green bush with a highlight and two berries.
        private void EscapeBush(RectTransform root, float cell)
        {
            var shadow = NutsFxImage(root, ReviewDisc(), new Color32(30, 24, 38, 90), cell * .5f, cell * .78f, cell * .86f, cell * .3f);
            shadow.name = "Escape.BushShadow";
            float[,] discs = { { .34f, .6f, .46f }, { .66f, .6f, .46f }, { .5f, .38f, .52f } };
            Color[] tints = { Grape.C(0x3F8F58), Grape.C(0x3F8F58), Grape.C(0x5AAE70) };
            for (int k = 0; k < discs.GetLength(0); k++)
            {
                var leaf = NutsFxImage(root, ReviewDisc(), tints[k], cell * discs[k, 0], cell * discs[k, 1], cell * discs[k, 2], cell * discs[k, 2]);
                leaf.name = "Escape.Leaf";
            }
            NutsFxImage(root, ReviewDisc(), Grape.C(0x8CCB98), cell * .42f, cell * .3f, cell * .17f, cell * .17f).name = "Escape.Leaf";
            NutsFxImage(root, ReviewDisc(), Grape.C(0xC4455A), cell * .7f, cell * .5f, cell * .07f, cell * .07f).name = "Escape.Berry";
            NutsFxImage(root, ReviewDisc(), Grape.C(0xC4455A), cell * .22f, cell * .68f, cell * .06f, cell * .06f).name = "Escape.Berry";
        }

        // Small difficulty word over "Level N" (the big label keeps the name the level transition looks for).
        private Text EscapeHeader(RectTransform page, string tier, string level)
        {
            PaperGameStatPlate(page, 210, 60, 300, 100);
            var small = ReviewText(page, PaperMeSentence(Loc.T((tier ?? "").ToUpperInvariant())), 160, 70, 400, 40, 24, PaperText2, false);
            small.name = "Shell.Tier"; small.alignment = TextAnchor.MiddleCenter; small.raycastTarget = false;
            var big = ReviewText(page, Loc.T(level), 130, 92, 460, 70, 46, PaperText);
            big.name = "Shell.Level"; big.alignment = TextAnchor.MiddleCenter; big.raycastTarget = false;
            return big;
        }

        private sealed class EscapeDragInput : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
        {
            public RectTransform Area;
            public Action<Vector2> Began, Moved, Ended;
            private Vector2 _last, _velocity;
            private float _lastTime;
            private bool Local(PointerEventData data, Vector2 screen, out Vector2 local)
            {
                return RectTransformUtility.ScreenPointToLocalPointInRectangle(Area, screen, data.pressEventCamera, out local);
            }
            public void OnBeginDrag(PointerEventData data)
            {
                Vector2 press, now;
                if (!Local(data, data.pressPosition, out press) || !Local(data, data.position, out now)) return;
                _last = now; _velocity = Vector2.zero; _lastTime = Time.unscaledTime;
                if (Began != null) Began(press);
                if (Moved != null) Moved(now);
            }
            public void OnDrag(PointerEventData data)
            {
                Vector2 now;
                if (!Local(data, data.position, out now)) return;
                float dt = Mathf.Max(.001f, Time.unscaledTime - _lastTime);
                _velocity = Vector2.Lerp(_velocity, (now - _last) / dt, .6f);
                _last = now; _lastTime = Time.unscaledTime;
                if (Moved != null) Moved(now);
            }
            public void OnEndDrag(PointerEventData data)
            {
                if (Time.unscaledTime - _lastTime > .12f) _velocity = Vector2.zero;
                if (Ended != null) Ended(_velocity);
            }
        }

        // Grey ">" chevron (exit marks, target emblem).
        private sealed class EscapeChevronGraphic : MaskableGraphic
        {
            public float Thickness = .36f;
            protected override void OnPopulateMesh(VertexHelper vh)
            {
                vh.Clear();
                var r = rectTransform.rect;
                float t = Thickness * .5f;
                SceMesh.Capsule(vh, r, new Vector2(.25f, .9f), new Vector2(.75f, .5f), t, color);
                SceMesh.Capsule(vh, r, new Vector2(.75f, .5f), new Vector2(.25f, .1f), t, color);
            }
        }
    }
}
