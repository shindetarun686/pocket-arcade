using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketArcade
{
    // Nuts and Bolts gameplay. Layout proportions, flow, move timing and the
    // order of effects follow the user's 2026-11-24 gameplay recording
    // (Screen_Recording_20261124_115226; UIReview/nuts-gameplay-analysis-20261124.md).
    // Nuts, bolts, cap and all effects are independently drawn.
    public sealed partial class PocketArcadeApp
    {
        // Colour order follows the APK palette (RingSortShared.allColorsNew:
        // yellow, red, blue, green, orange, pink, cyan); the recording's
        // Level 1 (3 colours) is yellow/red/blue and Level 2 (2) yellow/red.
        // Shades are the recording-tuned values; cyan is the APK value.
        private static readonly Color[] ReferenceNutColors = {
            Grape.C(0xE8B93A), Grape.C(0xD63E3E), Grape.C(0x4682C6), Grape.C(0x3B9468), Grape.C(0xE8772A), Grape.C(0xC9669A), Grape.C(0x3AA9B0) };
        // Yellow sun, red heart, blue drop (recorded); green star, orange triangle, pink diamond, cyan circle.
        private static readonly int[] ReferenceNutSymbols = { NutsSymbols.Sun, NutsSymbols.Heart, NutsSymbols.Drop, NutsSymbols.Leaf, NutsSymbols.Triangle, NutsSymbols.Diamond, NutsSymbols.Circle };

        // ---- Power-button helpers shared by the reference Nuts, Water Sort and
        // Maze Paint screens. APK controllers declare startNumHints = 2 for every
        // tier (plus extraHintEvery* fields whose rule is unknown and is not
        // reproduced). The count is a persistent per-game pool; at 0 the original
        // shows a rewarded-video badge: free hints first, then a rewarded ad in
        // AdMob builds (granted directly where there are no ads).
        private const int PoolStartHints = 2;
        private static int PoolHintsLeft(string id) { return Mathf.Max(0, SaveStore.GetInt("hintpool." + id, PoolStartHints)); }
        private static void PoolSpendHint(string id)
        {
            int left = PoolHintsLeft(id);
            if (left > 0) SaveStore.SetInt("hintpool." + id, left - 1);
        }

        // White count badge with a thin grey ring (recorded 40 px, top right).
        private RectTransform PoolHintCountBadge(Transform button, string name, float size, int count)
        {
            float d = 40;
            var ring = Panel(button, new Color32(205, 205, 210, 255)); ring.name = name;
            Place(ring, size * .845f - d / 2, size * .105f - d / 2, d, d);
            ring.GetComponent<Image>().sprite = ReviewDisc(); ring.GetComponent<Image>().raycastTarget = false;
            var disc = Panel(ring, Color.white); Place(disc, 2, 2, d - 4, d - 4);
            disc.GetComponent<Image>().sprite = ReviewDisc(); disc.GetComponent<Image>().raycastTarget = false;
            var text = ReviewText(disc, count.ToString(), 0, -1, d - 4, d - 4, 26, new Color32(58, 63, 74, 255));
            text.alignment = TextAnchor.MiddleCenter; text.raycastTarget = false;
            return ring;
        }

        // Green rewarded-video badge (recorded about 42 px at the lower right).
        private RectTransform PoolHintVideoBadge(Transform button, string name, float size)
        {
            float d = Mathf.Clamp(size * .4f, 30, 44);
            var badge = Panel(button, Color.white); badge.name = name;
            badge.GetComponent<Image>().sprite = ReviewDisc(); badge.GetComponent<Image>().raycastTarget = false;
            Place(badge, size * .85f - d / 2, size * .85f - d / 2, d, d);
            var green = Panel(badge, Grape.C(0x1D8A60)); green.GetComponent<Image>().sprite = ReviewDisc();
            green.GetComponent<Image>().raycastTarget = false; Place(green, d * .08f, d * .08f, d * .84f, d * .84f);
            var clap = Art.ReferenceIcon("WatchAdIcon");
            if (clap != null)
            {
                var image = new GameObject("WatchAd", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                image.transform.SetParent(green, false); image.sprite = clap; image.preserveAspect = true; image.raycastTarget = false;
                Place(image.rectTransform, d * .84f * .2f, d * .84f * .2f, d * .84f * .6f, d * .84f * .6f);
            }
            return badge;
        }

        // Count badge while hints remain, video badge at 0 (replaces any old one).
        private void PoolHintBadge(Transform button, string name, float size, int hints)
        {
            for (int i = button.childCount - 1; i >= 0; i--)
            {
                var child = button.GetChild(i);
                if (child.name == name + ".Badge" || child.name == name + ".Video") { child.gameObject.SetActive(false); Destroy(child.gameObject); }
            }
            if (hints > 0) PoolHintCountBadge(button, name + ".Badge", size, hints);
            else PoolHintVideoBadge(button, name + ".Video", size);
        }
        private static readonly Color[] NutsConfettiColors = {
            new Color32(255, 214, 0, 255), new Color32(0, 210, 235, 255), new Color32(255, 64, 64, 255),
            new Color32(60, 220, 120, 255), new Color32(255, 140, 30, 255), new Color32(60, 120, 255, 255)
        };
        private static readonly string[] NutsPraise = { "AWESOME!", "OUTSTANDING!", "GREAT!", "AMAZING!", "FANTASTIC!", "EXCELLENT!" };
        private static readonly Color NutsPraiseGold = Grape.C(0xFFC23D);
        private static readonly Color NutsDim = Grape.C(0x2E1B52, 197); // shared praise cover #5C4064 at .77
        // Set by a won level so the next level's first render opens under the
        // praise banner with its nuts dropping in.
        private string _nutsIntroPraise;

        // Board geometry in 720-wide review units (container y grows downward).
        private struct NutsLayout
        {
            public float Spacing, Nut, Pitch, NutHeight, Lift, BoltHeight, RowDistance, TopY, BaseTop;
            public int TopCount, BottomCount;
            public float NutTop(int layer) { return BaseTop - layer * Pitch + Lift - NutHeight; }
            public float StackTop(int stack) { return BaseTop - stack * Pitch; }
            public float TipTop(int stack) { return StackTop(stack) - NutsBoltGraphic.TipExtra(Nut) - NutsBoltGraphic.DomeHeight(Nut); }
            public float LiftedTop(int stack) { return TipTop(stack) - Nut * .1f + Lift - NutHeight; }
        }

        private NutsLayout NutsGeometry(int tubes, int stack)
        {
            var g = new NutsLayout();
            g.TopCount = tubes / 2; g.BottomCount = tubes - g.TopCount;
            // Recording at 720 wide: columns 187 apart, nuts 113 wide, rows 373 apart.
            g.Spacing = Mathf.Min(187, 680f / Mathf.Max(g.TopCount, g.BottomCount));
            float nut = g.Spacing * .6f, actionsY = ReviewHeight - 188;
            for (int pass = 0; pass < 3; pass++)
            {
                g.Nut = nut; g.Pitch = nut * NutsHexGraphic.PitchRatio; g.NutHeight = nut * NutsHexGraphic.HeightRatio;
                g.Lift = nut * .49f * Mathf.Sin(NutsHexGraphic.Elevation * Mathf.Deg2Rad);
                g.BoltHeight = NutsBoltGraphic.Height(nut, stack);
                g.RowDistance = Mathf.Max(nut * 3.3f, g.BoltHeight + nut * .95f);
                float liftRoom = g.NutHeight + nut * .25f, block = g.BoltHeight + g.RowDistance;
                float available = actionsY - 24 - (226 + liftRoom);
                if (block <= available || pass == 2)
                {
                    g.TopY = Mathf.Clamp(ReviewHeight * .49f - block / 2, 226 + liftRoom, Mathf.Max(226 + liftRoom, actionsY - 24 - block));
                    break;
                }
                nut *= available / block;
            }
            g.BaseTop = g.BoltHeight - NutsBoltGraphic.BaseTop(g.Nut);
            return g;
        }

        private void ShowReferenceNuts(ColorSortBoard board, int session, int difficulty, int offset, string track, string saveKey,
            Action<ColorSortBoard> replace, Action restart, Action next)
        {
            int selected = -1, justCompleted = -1;
            bool busy = false, reported = board.IsSolved;
            // Animated move with the current page's views (set by each render).
            Action<int, int> performMove = null;
            Action<SortMove> giveHint = null; Action undoThenHint = null;
            Button hintView = null;
            // APK RingSortController: re-hinting a position already hinted is free
            // (AlreadyHintedPastThisPoint -> SetCanRedoForFree) [O].
            var hintedStates = new HashSet<string>();
            Func<string> stateKey = () =>
            {
                var key = new System.Text.StringBuilder();
                for (int t = 0; t < board.Tubes; t++) { for (int s = 0; s < board.Count(t); s++) key.Append(board.ColorAt(t, s)); key.Append('|'); }
                return key.ToString();
            };
            string intro = MotionInstant ? null : _nutsIntroPraise;
            _nutsIntroPraise = null;
            Action render = null;
            render = () =>
            {
                if (session != _screenSession) return;
                // Paper page, header with the tier above "Level N", blue steel board.
                var page = ReviewPage(PaperPage, "Reference.Nuts");
                var oldBackdrop = page.Find("Grape.Backdrop"); if (oldBackdrop != null) { oldBackdrop.gameObject.SetActive(false); Destroy(oldBackdrop.gameObject); }
                _back = () => BackToLobby("118_RINGSORT");
                var restartButton = WaterHeader(page, "nuts-sort-back", "nuts-sort-restart", SortDifficultyNames[difficulty],
                    "Level " + (board.Level > 0 ? board.Level - offset : Level(track)), _back,
                    () => { if (!busy) Confirm("Restart level?", "Return these nuts to their starting bolts?", () => { restart(); AnalyticsRestart("118_RINGSORT"); }); });
                restartButton.interactable = board.Moves > 0;
                Button undoView = null;

                int count = board.Tubes, stack = board.Height;
                var g = NutsGeometry(count, stack);
                float boxWidth = g.Spacing * .94f, nutX = (boxWidth - g.Nut) / 2;
                var bolts = new RectTransform[count];
                var nutViews = new RectTransform[count][];
                var tips = new NutsBoltGraphic[count];
                // Steel board with four corner screws behind the bolts (decoration; the bolts keep their places).
                var steel = WaterBoard(page, false, 204, ReviewHeight - 202);
                foreach (var screw in new[] { new Vector2(40, 18), new Vector2(644, 18), new Vector2(40, steel.sizeDelta.y - 40), new Vector2(644, steel.sizeDelta.y - 40) })
                {
                    var rivet = Panel(steel, new Color32(150, 166, 184, 255)); rivet.name = "Nuts.Screw";
                    rivet.GetComponent<Image>().sprite = ReviewDisc(); rivet.GetComponent<Image>().raycastTarget = false;
                    Place(rivet, screw.x - 14, screw.y - 4, 22, 22);
                    var hole = Panel(rivet, new Color32(46, 62, 84, 255));
                    hole.GetComponent<Image>().sprite = ReviewDisc(); hole.GetComponent<Image>().raycastTarget = false;
                    Place(hole, 5, 5, 12, 12);
                }
                // Shaft level just under a nut's top face, measured from the base
                // (the same offset the resting tip uses).
                float shaftOffset = g.Nut * .2f * Mathf.Sin(NutsHexGraphic.Elevation * Mathf.Deg2Rad);
                float shaftLimit = stack * g.Pitch + NutsBoltGraphic.TipExtra(g.Nut) + NutsBoltGraphic.DomeHeight(g.Nut);
                var nutGraphics = new List<RectTransform>(); var nutLayers = new List<int>(); var nutTubes = new List<int>();
                performMove = (from, at) =>
                    {
                        if (MotionInstant)
                        {
                            board.Move(from, at); selected = -1; justCompleted = board.IsComplete(at) ? at : -1;
                            Play(justCompleted >= 0 ? Sfx.Good : Sfx.Place); render(); return;
                        }
                        // Recording: Hint and Add stay gold during the flight and
                        // Undo/Restart light up as the first move starts. Input is
                        // held by `busy` only, without greying any control.
                        busy = true;
                        restartButton.interactable = true; if (undoView != null) undoView.interactable = true;
                        // Every matching top nut rises off in turn, travels over
                        // the target and screws down onto it.
                        int fromCount = board.Count(from), toCount = board.Count(at), color = board.ColorAt(from, fromCount - 1), run = 0;
                        while (run < fromCount && board.ColorAt(from, fromCount - 1 - run) == color) run++;
                        int amount = Mathf.Min(run, stack - toCount), pending = amount;
                        Vector3 aboveSource = page.InverseTransformPoint(bolts[from].TransformPoint(new Vector3(nutX, -g.LiftedTop(stack), 0)));
                        Vector3 aboveTarget = page.InverseTransformPoint(bolts[at].TransformPoint(new Vector3(nutX, -g.LiftedTop(stack), 0)));
                        Func<bool> alive = () => session == _screenSession && page != null;
                        for (int k = 0; k < amount; k++)
                        {
                            Vector3 landing = page.InverseTransformPoint(bolts[at].TransformPoint(new Vector3(nutX, -g.NutTop(toCount + k), 0)));
                            int fromLayer = fromCount - 1 - k, toLayer = toCount + k;
                            // The bolt shaft shows through the nut's hole while the nut
                            // rises off the source and while it screws down on the target.
                            var flight = new NutsFlightShafts
                            {
                                Source = NutsShaftOverlay(page, bolts[from], g, stack), Target = NutsShaftOverlay(page, bolts[at], g, stack),
                                SourceAtOrigin = (fromLayer + 1) * g.Pitch - shaftOffset, TargetAtLanding = (toLayer + 1) * g.Pitch - shaftOffset,
                                Limit = shaftLimit, Length = shaftLimit - NutsBoltGraphic.DomeHeight(g.Nut),
                                SourceTip = tips[from], SourceTipAfter = fromLayer * g.Pitch - shaftOffset
                            };
                            StartCoroutine(AnimateReferenceNut(nutViews[from][fromLayer], page, aboveSource, aboveTarget, landing, k == 0 ? 0 : .12f + (k - 1) * .3f, alive, flight, () =>
                            {
                                Play(Sfx.Place);
                                if (--pending > 0) return;
                                board.Move(from, at); busy = false; selected = -1;
                                justCompleted = board.IsComplete(at) ? at : -1;
                                if (justCompleted >= 0) Play(Sfx.Good);
                                render();
                            }));
                        }
                    };
                for (int tube = 0; tube < count; tube++)
                {
                    int at = tube, row = tube < g.TopCount ? 0 : 1, col = row == 0 ? tube : tube - g.TopCount;
                    int inRow = row == 0 ? g.TopCount : g.BottomCount;
                    float x = (720 - inRow * g.Spacing) / 2 + col * g.Spacing + (g.Spacing - boxWidth) / 2, y = g.TopY + row * g.RowDistance;
                    var button = ReviewButton(page, "nuts-sort-container-" + at, "", Color.clear, () =>
                    {
                        if (busy || board.IsSolved) return;
                        if (board.IsLocked(at)) { Confirm("Use the spare bolt?", "Unlock an extra empty bolt for this level?", () => { board.UnlockExtraTube(); render(); }); return; }
                        justCompleted = -1;
                        if (selected == at) { selected = -1; Play(Sfx.Tap); render(); return; }
                        if (selected < 0)
                        {
                            if (board.Count(at) == 0 || board.IsComplete(at)) { UiMotion.Shake(bolts[at]); Play(Sfx.Bad); return; }
                            selected = at; Play(Sfx.Tap); render(); return;
                        }
                        int from = selected;
                        if (!board.CanMove(from, at)) { UiMotion.Shake(bolts[at]); Play(Sfx.Bad); return; }
                        performMove(from, at);
                    }, x, y, boxWidth, g.BoltHeight);
                    bolts[tube] = button.GetComponent<RectTransform>();
                    button.interactable = !board.IsSolved;
                    var bolt = new GameObject("Nuts.Bolt", typeof(RectTransform), typeof(CanvasRenderer), typeof(NutsBoltGraphic)).GetComponent<NutsBoltGraphic>();
                    bolt.transform.SetParent(button.transform, false); Stretch(bolt.rectTransform); bolt.raycastTarget = false;
                    bolt.NutWidth = g.Nut; bolt.Stack = stack; bolt.Locked = board.IsLocked(tube);
                    nutViews[tube] = new RectTransform[stack];
                    for (int layer = 0; layer < board.Count(tube); layer++)
                    {
                        bool lifted = selected == tube && layer == board.Count(tube) - 1;
                        float home = g.NutTop(layer), placed = lifted ? g.LiftedTop(stack) : home;
                        int colorIndex = board.ColorAt(tube, layer);
                        if (lifted) GrapeGlow(button.transform, nutX - g.Nut * .45f, placed - g.NutHeight * .55f, g.Nut * 1.9f, g.NutHeight * 2.1f, Grape.C(0xFFFFFF, 140));
                        var graphic = new GameObject("nuts-sort-color-" + tube + "-" + layer, typeof(RectTransform), typeof(CanvasRenderer), typeof(NutsHexGraphic)).GetComponent<NutsHexGraphic>();
                        graphic.transform.SetParent(button.transform, false); Place(graphic.rectTransform, nutX, placed, g.Nut, g.NutHeight);
                        graphic.color = ReferenceNutColors[colorIndex % ReferenceNutColors.Length]; graphic.raycastTarget = false;
                        graphic.Symbol = ReferenceNutSymbols[colorIndex % ReferenceNutSymbols.Length];
                        nutViews[tube][layer] = graphic.rectTransform;
                        nutGraphics.Add(graphic.rectTransform); nutLayers.Add(layer); nutTubes.Add(tube);
                        if (lifted) { UiMotion.Slide(graphic, new Vector2(0, placed - home), .3f); graphic.Spin(.3f, 720); }
                    }
                    // The shaft tip emerges through the top resting nut's hole.
                    int resting = board.Count(tube) - (selected == tube ? 1 : 0);
                    if (resting > 0 && !board.IsComplete(tube))
                    {
                        var tip = new GameObject("Nuts.BoltTip", typeof(RectTransform), typeof(CanvasRenderer), typeof(NutsBoltGraphic)).GetComponent<NutsBoltGraphic>();
                        tip.transform.SetParent(button.transform, false); Stretch(tip.rectTransform); tip.raycastTarget = false;
                        tip.NutWidth = g.Nut; tip.Stack = stack;
                        tip.ShaftFrom = resting * g.Pitch - g.Nut * .2f * Mathf.Sin(NutsHexGraphic.Elevation * Mathf.Deg2Rad);
                        if (selected == tube) tip.transform.SetSiblingIndex(nutViews[tube][resting].GetSiblingIndex());
                        tips[tube] = tip;
                    }
                    if (board.IsComplete(tube))
                    {
                        var cap = NutsBoltCap(button.transform, boxWidth, g.Nut, g.StackTop(stack));
                        if (justCompleted == tube && !MotionInstant)
                            NutsBoltCompleteEffect(button.GetComponent<RectTransform>(), cap, ReferenceNutColors[board.ColorAt(tube, 0) % ReferenceNutColors.Length],
                                boxWidth, g, stack, nutViews[tube]);
                    }
                }
                float actionsY = ReviewHeight - 188;
                // Recording: the controls keep their gold look through the
                // level-complete effects; taps are ignored while busy/solved.
                var undo = WaterToolButton(page, "nuts-sort-undo", "undo", "Undo", 156, actionsY,
                    () => { if (!busy && !board.IsSolved) { board.Undo(); selected = -1; justCompleted = -1; render(); } });
                undo.interactable = board.CanUndo;
                undoView = undo;
                int hints = PoolHintsLeft("118_RINGSORT");
                var hint = WaterToolButton(page, "nuts-sort-hint", "bulb", "Hint", 308, actionsY, () =>
                {
                    if (busy || board.IsSolved) return;
                    selected = -1; justCompleted = -1;
                    var move = board.Hint();
                    // A hint for an already-hinted position is free; otherwise the
                    // pool is spent first, then a rewarded ad (AdMob builds).
                    if (move.HasValue)
                    {
                        var found = move.Value;
                        WithRewardedAd(PoolHintsLeft("118_RINGSORT") <= 0 && !hintedStates.Contains(stateKey()), () =>
                        {
                            if (busy || board.IsSolved) return;
                            giveHint(found);
                        });
                        return;
                    }
                    if (board.CanUndo)
                    {
                        WithRewardedAd(PoolHintsLeft("118_RINGSORT") <= 0, () =>
                        {
                            if (busy || board.IsSolved) return;
                            undoThenHint();
                        });
                        return;
                    }
                    render(); Toast("Try the spare bolt");
                });
                hint.interactable = true; hintView = hint;
                WaterHintBadge(hint.transform, "nuts-sort-hint", hints);
                if (hints <= 0) MarkRewardedButton(hint.gameObject);
                // APK AddButton: unlocks the spare bolt (a rewarded video in AdMob builds); drawn as a small bolt icon.
                var add = WaterToolButton(page, "nuts-sort-spare", null, "Add", 460, actionsY,
                    () =>
                    {
                        if (busy || board.IsSolved || !board.HasExtraTube || board.ExtraUnlocked) return;
                        // The spare bolt is a rewarded ad in AdMob builds (granted directly elsewhere).
                        Confirm("Use the spare bolt?", "Unlock an extra empty bolt for this level?", () => WithRewardedAd(true, () =>
                        {
                            if (busy || board.IsSolved || !board.HasExtraTube || board.ExtraUnlocked) return;
                            board.UnlockExtraTube(); render();
                        }));
                    });
                NutsBoltIcon(add.transform);
                add.interactable = board.HasExtraTube && !board.ExtraUnlocked;
                if (add.interactable) { PoolHintVideoBadge(add.transform, "nuts-sort-spare.Video", 104); MarkRewardedButton(add.gameObject); }
                SaveStore.Write(saveKey, board.ExportSave());

                float praiseY = g.TopY + g.BoltHeight + (g.RowDistance - g.BoltHeight) / 2 - 65;
                if (intro != null)
                {
                    // New level: opens under the previous level's praise while
                    // its nuts drop onto their bolts, then play begins.
                    // Recording 16.55-18.25 s: each nut fades in just above its
                    // bolt tip and screws down to its slot; layers follow about
                    // .32 s apart, all top-row bolts together (bottom row ~.3 s later).
                    string praise = intro; intro = null; busy = true;
                    float dropEnd = 0;
                    // The resting tip would paint the shaft over the falling nuts;
                    // each nut carries its own shaft piece instead (drawn right
                    // after it, so the nut above still covers it).
                    for (int t = 0; t < count; t++) if (tips[t] != null) tips[t].enabled = false;
                    for (int i = 0; i < nutGraphics.Count; i++)
                    {
                        float delay = .05f + nutLayers[i] * .32f + (nutTubes[i] < g.TopCount ? 0 : .3f);
                        dropEnd = Mathf.Max(dropEnd, delay + .45f);
                        NutsFlightShafts dropShaft = null;
                        if (!board.IsComplete(nutTubes[i]))
                            dropShaft = new NutsFlightShafts
                            {
                                Target = NutsShaftBehind(nutGraphics[i], g, stack), TargetAtLanding = (nutLayers[i] + 1) * g.Pitch - shaftOffset,
                                Limit = shaftLimit, Length = shaftLimit - NutsBoltGraphic.DomeHeight(g.Nut)
                            };
                        StartCoroutine(NutsDropIn(nutGraphics[i], g.NutTop(nutLayers[i]) - g.LiftedTop(stack), delay, .45f, dropShaft));
                    }
                    NutsLabelSparkle(page);
                    StartCoroutine(NutsIntro(page, session, praise, praiseY, dropEnd, () => { busy = false; }));
                }
                if (board.IsSolved && !reported)
                {
                    reported = true; busy = true;
                    if (board.Level > 0) RecordBest("118_RINGSORT.moves." + board.Level, board.Moves, true);
                    int levelNumber = board.Level > 0 ? board.Level - offset : Level(track);
                    AnalyticsWin("118_RINGSORT", null, levelNumber);
                    string praise = NutsPraise[(Mathf.Max(1, levelNumber) - 1) % NutsPraise.Length];
                    var points = new Vector2[count];
                    for (int tube = 0; tube < count; tube++)
                    {
                        var p = bolts[tube].anchoredPosition;
                        points[tube] = new Vector2(p.x + boxWidth / 2, -p.y + g.TipTop(stack) - g.Nut * .55f);
                    }
                    StartCoroutine(NutsLevelWon(page, session, praise, points, praiseY, () => { next(); AnalyticsNextLevel("118_RINGSORT"); }));
                }
                // Layout string (bottom-to-top colours per bolt) lets the browser
                // review script play a level through real pointer input.
                var layout = new System.Text.StringBuilder();
                for (int tube = 0; tube < count; tube++)
                {
                    if (tube > 0) layout.Append('|');
                    for (int layer = 0; layer < board.Count(tube); layer++) layout.Append(board.ColorAt(tube, layer));
                    if (board.IsLocked(tube)) layout.Append('L');
                }
                Debug.Log("ReferenceNuts level=" + board.Level + " tubes=" + board.Tubes + " height=" + board.Height + " moves=" + board.Moves + " selected=" + selected + " hints=" + hints
                    + " board=" + layout + " busy=" + busy + " geometry=" + Mathf.RoundToInt(g.Spacing) + "," + Mathf.RoundToInt(g.TopY) + "," + Mathf.RoundToInt(g.BoltHeight) + "," + Mathf.RoundToInt(g.RowDistance));
            };
            // APK RingSortController.ActuallyGiveHintCoroutine [O]: the hint plays
            // one correct move itself. The source bolt is selected (its top nut
            // lifts), then after the selection time (RingSortShared ~.25 s + .01)
            // the move completes. No arrows. A hint is spent only for a new
            // position; at 0 the original offers a video (gated at the Hint tap).
            giveHint = move =>
            {
                if (session != _screenSession || board.IsSolved) return;
                AnalyticsHint("118_RINGSORT");
                if (hintedStates.Add(stateKey())) PoolSpendHint("118_RINGSORT");
                justCompleted = -1;
                Debug.Log("ReferenceNuts hint from=" + move.From + " to=" + move.To);
                if (MotionInstant) { selected = -1; performMove(move.From, move.To); return; }
                busy = true; selected = move.From; Play(Sfx.Tap); render();
                NutsAfter((.26f), () =>
                {
                    if (session != _screenSession) return;
                    busy = false;
                    if (board.CanMove(move.From, move.To)) performMove(move.From, move.To); else { selected = -1; render(); }
                });
            };
            // APK UndoThenHintCoroutine [O]: from a dead position it shows the
            // "Undoing..." toast, undoes one move at a time (wait 1.3 - .2 s,
            // shortening [I]) until a solution exists, says "Now we can do the
            // hint!", pulses the Hint button, then gives the hint [I: automatic].
            undoThenHint = () =>
            {
                busy = true; selected = -1; justCompleted = -1; render();
                Toast("<color=#DF1B00>Undoing</color>... we first must go back, as from this position there is no solution!");
                float wait = MotionInstant ? 0 : 1.1f;
                Action step = null;
                step = () => NutsAfter((wait), () =>
                {
                    if (session != _screenSession) return;
                    board.Undo(); Play(Sfx.Tap); render();
                    wait = MotionInstant ? 0 : Mathf.Max(.4f, wait - .2f);
                    var found = board.Hint();
                    if (found.HasValue)
                    {
                        Toast("Now we can do the hint!");
                        if (hintView != null && !MotionInstant) UiMotion.Pulse(hintView);
                        NutsAfter((MotionInstant ? 0 : .75f), () => { if (session != _screenSession) return; busy = false; giveHint(found.Value); });
                    }
                    else if (board.CanUndo) step();
                    else { busy = false; render(); Toast("Try the spare bolt"); }
                });
                step();
            };
            render();
        }

        // Small bolt line icon for the Add button (rod, nut, cap and base in ink).
        private static void NutsBoltIcon(Transform button)
        {
            var parts = new[] { new Vector4(47, 22, 6, 54), new Vector4(39, 40, 22, 12), new Vector4(42, 18, 16, 5), new Vector4(34, 74, 32, 5) };
            foreach (var part in parts)
            {
                var piece = Panel(button, PaperGameToolInk); piece.name = "Nuts.BoltIcon";
                Place(piece, part.x, part.y, part.z, part.w); ReviewPlate(piece, PaperGameToolInk, 2.5f); piece.GetComponent<Image>().raycastTarget = false;
            }
        }

        // Recording: the nut rises off the bolt, travels across above the
        // target and screws down while spinning; several nuts of one move start
        // about .22 s apart.
        // Runs `then` after `seconds` (immediately under tests/reduced motion).
        // Own coroutine: Sequence() would cancel or be cancelled by other choreography.
        private void NutsAfter(float seconds, Action then)
        {
            if (MotionInstant || seconds <= 0) { then(); return; }
            StartCoroutine(NutsAfterRoutine(seconds, then));
        }

        private static IEnumerator NutsAfterRoutine(float seconds, Action then)
        {
            float time = 0;
            while (time < seconds) { time += Time.unscaledDeltaTime; yield return null; }
            then();
        }

        // Shaft pieces drawn over one flying nut so the bolt passes through its
        // hole instead of the hole showing the background (user report 2026-11-27).
        private sealed class NutsFlightShafts
        {
            public NutsBoltGraphic Source, Target, SourceTip;
            public float SourceAtOrigin, TargetAtLanding, SourceTipAfter, Limit, Length;
        }

        // Page-level copy of a bolt's shaft (no base), same rect as the bolt.
        private static NutsBoltGraphic NutsShaftOverlay(RectTransform page, RectTransform bolt, NutsLayout g, int stack)
        {
            var shaft = new GameObject("Nuts.FlightShaft", typeof(RectTransform), typeof(CanvasRenderer), typeof(NutsBoltGraphic)).GetComponent<NutsBoltGraphic>();
            shaft.transform.SetParent(page, false); shaft.raycastTarget = false;
            var rect = shaft.rectTransform;
            rect.anchorMin = bolt.anchorMin; rect.anchorMax = bolt.anchorMax; rect.pivot = bolt.pivot;
            rect.anchoredPosition = bolt.anchoredPosition; rect.sizeDelta = bolt.sizeDelta;
            shaft.NutWidth = g.Nut; shaft.Stack = stack; shaft.ShaftFrom = 0; shaft.enabled = false;
            return shaft;
        }

        // Shows `shaft` from the nut's current hole level up to the tip; hidden
        // while the hole is above the dome. Clamped so the strip never inverts.
        private static void NutsUpdateShaft(NutsBoltGraphic shaft, float from, NutsFlightShafts s)
        {
            if (shaft == null) return;
            bool show = from <= s.Limit;
            if (shaft.enabled != show) shaft.enabled = show;
            if (!show) return;
            float value = Mathf.Clamp(from, 0, s.Length);
            if (!Mathf.Approximately(shaft.ShaftFrom, value)) { shaft.ShaftFrom = value; shaft.SetVerticesDirty(); }
        }

        private IEnumerator AnimateReferenceNut(RectTransform nut, RectTransform page, Vector3 aboveSource, Vector3 aboveTarget, Vector3 landing,
            float delay, Func<bool> alive, NutsFlightShafts shafts, Action complete)
        {
            if (nut == null) { if (alive()) complete(); yield break; }
            // A fast second tap may arrive before the selection lift ends.
            // Stop that tween before changing coordinate parents so it cannot
            // compete with the flight or move the ring back to its old bolt.
            foreach (var motion in nut.GetComponents<UiMotion>()) { motion.enabled = false; Destroy(motion); }
            nut.SetParent(page, true); nut.SetAsLastSibling();
            if (shafts != null)
            {
                if (shafts.Source != null) shafts.Source.transform.SetAsLastSibling();
                if (shafts.Target != null) shafts.Target.transform.SetAsLastSibling();
            }
            var graphic = nut.GetComponent<NutsHexGraphic>();
            // A landed nut must stay visible on its new bolt until the board is
            // redrawn after the LAST nut of the run lands (render() clears the page).
            // Destroying it on landing made earlier nuts vanish and reappear.
            bool landed = false;
            try
            {
                float wait = 0;
                while (wait < delay) { if (!alive() || nut == null) yield break; wait += Time.unscaledDeltaTime; yield return null; }
                Vector3 origin = nut.localPosition;
                if (shafts != null && shafts.SourceTip != null)
                {
                    // The nut below is now the top one: the resting tip starts at its hole.
                    shafts.SourceTip.ShaftFrom = Mathf.Max(0, shafts.SourceTipAfter); shafts.SourceTip.SetVerticesDirty();
                }
                // Measured at 24 fps: rise ~.25 s (ease-out), cross ~.12 s,
                // then a steady screw-down of ~.3 s.
                float rise = Vector3.Distance(origin, aboveSource) < 4 ? 0 : .25f;
                float travel = Vector3.Distance(aboveSource, aboveTarget) < 4 ? 0 : .14f;
                float[] durations = { rise, travel, .32f };
                for (int phase = 0; phase < 3; phase++)
                {
                    float time = 0, duration = durations[phase];
                    if (duration <= 0) continue;
                    Vector3 start = phase == 0 ? origin : phase == 1 ? aboveSource : aboveTarget;
                    Vector3 end = phase == 0 ? aboveSource : phase == 1 ? aboveTarget : landing;
                    if (graphic != null) graphic.Spin(duration, phase == 2 ? -900 : phase == 0 ? 720 : 0);
                    float tiltFrom = 0, tiltTo = 0; // user preferred the lifted nut level (no tilt)
                    while (time < duration)
                    {
                        if (!alive() || nut == null) yield break;
                        time += Time.unscaledDeltaTime; float t = Mathf.Clamp01(time / duration);
                        if (graphic != null) graphic.SetTilt(Mathf.Lerp(tiltFrom, tiltTo, phase == 2 ? Mathf.Clamp01(t * 1.6f) : t));
                        float eased = phase == 1 ? t * t * (3 - 2 * t) : phase == 2 ? Mathf.Lerp(t, t * t * (3 - 2 * t), .35f) : 1 - (1 - t) * (1 - t);
                        nut.localPosition = Vector3.Lerp(start, end, eased) + (phase == 1 ? Vector3.up * Mathf.Sin(t * Mathf.PI) * 18 : Vector3.zero);
                        if (shafts != null)
                        {
                            if (phase == 0) NutsUpdateShaft(shafts.Source, shafts.SourceAtOrigin + (nut.localPosition.y - origin.y), shafts);
                            else if (phase == 2) NutsUpdateShaft(shafts.Target, shafts.TargetAtLanding + (nut.localPosition.y - landing.y), shafts);
                        }
                        yield return null;
                    }
                    nut.localPosition = end;
                    if (shafts != null)
                    {
                        if (phase == 0 && shafts.Source != null) shafts.Source.enabled = false;
                        if (phase == 2) NutsUpdateShaft(shafts.Target, shafts.TargetAtLanding, shafts);
                    }
                }
                if (graphic != null) graphic.SetTilt(0);
                landed = true;
                if (alive()) complete();
            }
            finally { if (nut != null && !landed) Destroy(nut.gameObject); }
        }

        // Silver dome that closes a finished bolt (stays while it is complete).
        private RectTransform NutsBoltCap(Transform bolt, float boxWidth, float nut, float stackTop)
        {
            var cap = new GameObject("Nuts.BoltCap", typeof(RectTransform), typeof(CanvasRenderer), typeof(NutsCapGraphic)).GetComponent<NutsCapGraphic>();
            cap.transform.SetParent(bolt, false); cap.raycastTarget = false;
            float w = nut * .6f, h = nut * .32f;
            Place(cap.rectTransform, (boxWidth - w) / 2, stackTop - h * .82f, w, h);
            return cap.rectTransform;
        }

        private static RectTransform NutsFxImage(Transform parent, Sprite sprite, Color tint, float x, float y, float w, float h)
        {
            var go = new GameObject("Nuts.Fx", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.transform.SetParent(parent, false);
            var image = go.GetComponent<Image>(); image.sprite = sprite; image.color = tint; image.raycastTarget = false;
            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = new Vector2(0, 1); rect.pivot = new Vector2(.5f, .5f);
            rect.anchoredPosition = new Vector2(x, -y); rect.sizeDelta = new Vector2(w, h);
            return rect;
        }

        private static RectTransform NutsFxStar(Transform parent, Color tint, float x, float y, float size)
        {
            var go = new GameObject("Nuts.Star", typeof(RectTransform), typeof(CanvasRenderer), typeof(NutsStarGraphic));
            go.transform.SetParent(parent, false);
            var star = go.GetComponent<NutsStarGraphic>(); star.color = tint; star.raycastTarget = false;
            var rect = star.rectTransform;
            rect.anchorMin = rect.anchorMax = new Vector2(0, 1); rect.pivot = new Vector2(.5f, .5f);
            rect.anchoredPosition = new Vector2(x, -y); rect.sizeDelta = new Vector2(size, size);
            return rect;
        }

        // Recording (7.8-9.0 s): the cap drops on, a shine passes up the
        // stack, the stack glows in its colour, tall beams and four-point stars
        // rise, a gold ring flashes round the cap, then the glow fades.
        private void NutsBoltCompleteEffect(RectTransform bolt, RectTransform cap, Color color, float boxWidth, NutsLayout g, int stack, RectTransform[] nuts)
        {
            float cx = boxWidth / 2, top = g.StackTop(stack), height = g.BaseTop - top;
            Color light = Color.Lerp(color, Color.white, .45f);
            // Recording 10.51-11.70 s (24 fps): the cap grows from a dot about
            // 45 px above the stack (.15 s), hovers, drops on at +.47 s; only
            // then do the glow, the rising light beams and the shine start.
            const float capLands = .47f;
            StartCoroutine(NutsCapDrop(cap, g.Nut * .4f, capLands));
            var halo = NutsFxImage(bolt, Art.Glow, color, cx, top + height * .5f, g.Nut * 2.3f, height * 1.7f + g.Nut);
            halo.SetAsFirstSibling();
            var haloFx = halo.gameObject.AddComponent<NutsFxParticle>(); haloFx.Life = 1.1f; haloFx.FadeIn = .12f; haloFx.FadeOut = .65f; haloFx.Delay = capLands;
            var floor = NutsFxImage(bolt, Art.Glow, color, cx, g.BaseTop + g.Nut * .1f, g.Nut * 3f, g.Nut * 1.1f);
            floor.SetAsFirstSibling();
            var floorFx = floor.gameObject.AddComponent<NutsFxParticle>(); floorFx.Life = 1.6f; floorFx.FadeIn = .15f; floorFx.FadeOut = .9f; floorFx.Delay = capLands - .05f;
            // Shine sweeping up across the nuts.
            var shine = NutsFxImage(bolt, Art.Glow, new Color(1, 1, 1, 1), cx, g.BaseTop - g.Pitch * .5f, g.Nut * 1.15f, g.Pitch * .9f);
            var shineFx = shine.gameObject.AddComponent<NutsFxParticle>(); shineFx.Velocity = new Vector2(0, height / .42f); shineFx.Life = .42f; shineFx.Delay = capLands + .05f; shineFx.StartAlpha = .8f; shineFx.FadeOut = .15f;
            var random = new System.Random(unchecked((int)(Time.realtimeSinceStartup * 1000)));
            for (int i = 0; i < 5; i++)
            {
                float x = cx + ((float)random.NextDouble() - .5f) * g.Nut * .8f;
                var beam = NutsFxImage(bolt, Art.Glow, i % 2 == 0 ? light : color, x, top - 60 - (float)random.NextDouble() * 50, 9 + (float)random.NextDouble() * 6, 170 + (float)random.NextDouble() * 130);
                var fx = beam.gameObject.AddComponent<NutsFxParticle>();
                fx.Velocity = new Vector2(0, 90 + (float)random.NextDouble() * 70); fx.Life = .75f + (float)random.NextDouble() * .3f;
                fx.Delay = capLands + i * .06f; fx.FadeIn = .1f; fx.FadeOut = .4f; fx.StartAlpha = .85f;
            }
            // Four-point sparkles rise slowly beside the stack while the cap hovers.
            for (int i = 0; i < 7; i++)
            {
                float x = cx + ((float)random.NextDouble() - .5f) * g.Nut * 1.4f;
                var star = NutsFxStar(bolt, i % 3 == 0 ? Color.white : light, x, top + (float)random.NextDouble() * height * .6f, 14 + (float)random.NextDouble() * 12);
                var fx = star.gameObject.AddComponent<NutsFxParticle>();
                fx.Velocity = new Vector2(0, 110 + (float)random.NextDouble() * 120); fx.Life = .7f + (float)random.NextDouble() * .4f;
                fx.Delay = .05f + (float)random.NextDouble() * .4f; fx.FadeOut = .35f;
            }
            var ring = NutsFxImage(bolt, Art.Glow, new Color32(255, 150, 40, 255), cx, top - g.Nut * .05f, g.Nut * 1.35f, g.Nut * .55f);
            var ringFx = ring.gameObject.AddComponent<NutsFxParticle>(); ringFx.Life = .55f; ringFx.Delay = capLands; ringFx.FadeIn = .08f; ringFx.FadeOut = .3f; ringFx.Grow = .3f;
            foreach (var nut in nuts) if (nut != null) UiMotion.Pulse(nut, capLands + .05f);
        }

        // Cap: grows in place above the stack, hovers, then drops onto the tip.
        private IEnumerator NutsCapDrop(RectTransform cap, float hover, float lands)
        {
            int session = _screenSession;
            if (cap == null) yield break;
            Vector2 home = cap.anchoredPosition, above = home + new Vector2(0, hover);
            cap.anchoredPosition = above; cap.localScale = Vector3.zero;
            float time = 0, grow = .15f, dropAt = lands - .08f;
            while (time < lands)
            {
                if (session != _screenSession || cap == null) yield break;
                time += Time.unscaledDeltaTime;
                float s = Mathf.Clamp01((time - .03f) / grow); s = 1 - (1 - s) * (1 - s);
                cap.localScale = Vector3.one * s;
                float d = Mathf.Clamp01((time - dropAt) / (lands - dropAt));
                cap.anchoredPosition = Vector2.Lerp(above, home, d * d);
                yield return null;
            }
            if (cap != null) { cap.localScale = Vector3.one; cap.anchoredPosition = home; }
        }

        private void NutsLabelSparkle(RectTransform page)
        {
            for (int i = 0; i < 14; i++)
            {
                float a = i * Mathf.PI * 2 / 14;
                var dot = NutsFxImage(page, ReviewDisc(), Color.white, 360 + Mathf.Cos(a) * 110, 176 + Mathf.Sin(a) * 34, 9, 9);
                var fx = dot.gameObject.AddComponent<NutsFxParticle>();
                fx.Velocity = new Vector2(Mathf.Cos(a) * 30, -Mathf.Sin(a) * 12); fx.Life = .9f; fx.Delay = .3f + i * .03f; fx.FadeOut = .4f;
            }
        }

        private IEnumerator NutsWait(float seconds, int session)
        {
            float time = 0;
            while (time < seconds && session == _screenSession) { time += Time.unscaledDeltaTime; yield return null; }
        }

        // Recording (13.8-16.7 s): rockets streak up, burst over every bolt into
        // confetti that drifts down, then the screen dims under a praise word
        // and the next level begins by itself.
        private IEnumerator NutsLevelWon(RectTransform page, int session, string praise, Vector2[] points, float praiseY, Action next)
        {
            if (MotionInstant)
            {
                yield return NutsWait(.25f, session);
                if (session == _screenSession) next();
                yield break;
            }
            // Recording: bursts ~.25 s after the last landing, praise ~2 s after
            // it, next level ~1 s later, play again ~1.5 s after that.
            yield return NutsWait(.3f, session);
            if (session != _screenSession || page == null) yield break;
            Play(Sfx.Win);
            var random = new System.Random(unchecked((int)(Time.realtimeSinceStartup * 1000)));
            for (int i = 0; i < points.Length; i++) NutsFirework(page, points[i], i * .06f, random);
            yield return NutsWait(1.7f, session);
            if (session != _screenSession || page == null) yield break;
            var banner = NutsPraiseBanner(page, praise, praiseY, true);
            // Recording 16.05-16.47 s: under the full cover the finished board
            // (bolts and nuts) fades out, then the next level appears at +1.0 s.
            yield return NutsWait(.5f, session);
            if (session != _screenSession || page == null) yield break;
            var fading = new List<CanvasGroup>();
            for (int i = 0; i < page.childCount; i++)
            {
                var child = page.GetChild(i);
                if (child.name.StartsWith("nuts-sort-container-", StringComparison.Ordinal)) fading.Add(UiMotion.Ensure<CanvasGroup>(child.gameObject));
            }
            float fade = 0;
            while (fade < .42f && session == _screenSession)
            {
                fade += Time.unscaledDeltaTime;
                foreach (var group in fading) if (group != null) group.alpha = 1 - Mathf.Clamp01(fade / .42f);
                yield return null;
            }
            yield return NutsWait(.08f, session);
            if (session != _screenSession) yield break;
            if (banner != null) banner.gameObject.SetActive(false);
            _nutsIntroPraise = praise;
            next();
        }

        private void NutsFirework(RectTransform page, Vector2 center, float delay, System.Random random)
        {
            // Rocket trail rising into the burst point.
            var trail = NutsFxImage(page, Art.Glow, new Color(1, .96f, .85f, 1), center.x, center.y + 150, 5, 70);
            var trailFx = trail.gameObject.AddComponent<NutsFxParticle>(); trailFx.Velocity = new Vector2(0, 600); trailFx.Life = .24f; trailFx.Delay = delay; trailFx.FadeOut = .08f;
            float burst = delay + .22f;
            var flash = NutsFxImage(page, Art.Glow, new Color(1, .95f, .7f, 1), center.x, center.y, 60, 60);
            var flashFx = flash.gameObject.AddComponent<NutsFxParticle>(); flashFx.Life = .3f; flashFx.Grow = 1.8f; flashFx.Delay = burst; flashFx.FadeIn = .03f; flashFx.FadeOut = .22f;
            var star = NutsFxStar(page, Color.white, center.x, center.y, 34);
            var starFx = star.gameObject.AddComponent<NutsFxParticle>(); starFx.Life = .3f; starFx.Grow = .8f; starFx.Delay = burst; starFx.Spin = 200; starFx.FadeOut = .2f;
            for (int i = 0; i < 16; i++)
            {
                float angle = (float)(random.NextDouble() * Mathf.PI * 2), speed = 140 + (float)random.NextDouble() * 220;
                Color tint = NutsConfettiColors[random.Next(NutsConfettiColors.Length)];
                bool round = i % 3 == 0;
                var piece = NutsFxImage(page, round ? ReviewDisc() : null, tint, center.x, center.y, round ? 12 : 8 + (float)random.NextDouble() * 5, round ? 12 : 16 + (float)random.NextDouble() * 6);
                piece.localRotation = Quaternion.Euler(0, 0, (float)random.NextDouble() * 360);
                var fx = piece.gameObject.AddComponent<NutsFxParticle>();
                fx.Velocity = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle) + .35f) * speed; fx.Gravity = 330;
                fx.Spin = ((float)random.NextDouble() - .5f) * 720; fx.Sway = 40;
                fx.Life = 1.5f + (float)random.NextDouble() * .7f; fx.Delay = burst; fx.FadeIn = .02f; fx.FadeOut = .5f;
                if (i % 4 == 0)
                {
                    var streak = NutsFxImage(page, Art.Glow, new Color(1, 1, 1, 1), center.x, center.y, 3, 34);
                    var streakFx = streak.gameObject.AddComponent<NutsFxParticle>();
                    streakFx.Velocity = new Vector2(fx.Velocity.x * .4f, -(200 + (float)random.NextDouble() * 160)); streakFx.Life = .8f; streakFx.Delay = burst + .15f; streakFx.StartAlpha = .55f;
                }
            }
        }

        // Dimmed page with a large gold praise word and twinkling stars.
        private RectTransform NutsPraiseBanner(RectTransform page, string praise, float y, bool animateIn)
        {
            var layer = new GameObject("Nuts.Praise", typeof(RectTransform), typeof(CanvasGroup)).GetComponent<RectTransform>();
            layer.SetParent(page, false); Place(layer, 0, 0, 720, ReviewHeight); layer.SetAsLastSibling();
            // Measured dimmed page (78-80, 51-55, 86-98) over #261541 = the
            // shared praise cover #5C4064 at .77 (same as Water Sort / Maze Paint).
            var dim = Panel(layer, NutsDim); Place(dim, 0, 0, 720, ReviewHeight);
            dim.GetComponent<Image>().raycastTarget = true; // blocks taps while shown
            // Soft darker band behind the word (recording), not an orange glow.
            var glow = NutsFxImage(layer, Art.Glow, new Color32(55, 39, 94, 217), 360, y + 65, 760, 260);
            var shadow = ReviewText(layer, praise, 0, y + 7, 720, 130, 92, new Color32(150, 70, 8, 255)); shadow.alignment = TextAnchor.MiddleCenter;
            var word = ReviewText(layer, praise, 0, y, 720, 130, 92, NutsPraiseGold); word.alignment = TextAnchor.MiddleCenter;
            var outline = word.gameObject.AddComponent<Outline>(); outline.effectColor = new Color32(176, 90, 14, 255); outline.effectDistance = new Vector2(2, -2);
            if (animateIn) StartCoroutine(NutsPraiseReveal(layer, dim.GetComponent<Image>(), glow.GetComponent<Image>(), word, shadow, praise, y + 65));
            var random = new System.Random(unchecked((int)(Time.realtimeSinceStartup * 1000)));
            for (int i = 0; i < 18; i++)
            {
                Color tint = i % 3 == 0 ? (Color)new Color32(255, 110, 230, 255) : i % 3 == 1 ? NutsPraiseGold : Color.white;
                var star = NutsFxStar(layer, tint, 40 + (float)random.NextDouble() * 640, y - 70 + (float)random.NextDouble() * 270, 12 + (float)random.NextDouble() * 12);
                var fx = star.gameObject.AddComponent<NutsFxParticle>();
                fx.Velocity = new Vector2(((float)random.NextDouble() - .5f) * 120, ((float)random.NextDouble() - .5f) * 120);
                fx.Life = .6f + (float)random.NextDouble() * .8f; fx.Delay = (float)random.NextDouble() * .7f; fx.Spin = 180;
            }
            return layer;
        }

        // Recording 15.55-15.80 s: the dim fades in over ~.45 s while a thin
        // magenta streak crosses the word line, a ring of stars bursts outward
        // from the word centre and the letters appear left to right (~.26 s),
        // landing slightly darker and brightening to gold.
        private IEnumerator NutsPraiseReveal(RectTransform layer, Image dim, Image band, Text word, Text shadow, string praise, float centerY)
        {
            int session = _screenSession;
            Color dimColor = dim.color, bandColor = band.color;
            word.supportRichText = shadow.supportRichText = true;
            word.text = shadow.text = RevealText(praise, 0);
            dim.color = new Color(dimColor.r, dimColor.g, dimColor.b, 0); band.color = new Color(bandColor.r, bandColor.g, bandColor.b, 0);
            var streak = NutsFxImage(layer, Art.Glow, new Color32(224, 64, 160, 255), 360, centerY, 720, 26);
            var streakFx = streak.gameObject.AddComponent<NutsFxParticle>(); streakFx.Life = .22f; streakFx.FadeOut = .12f; streakFx.StartAlpha = .8f;
            var random = new System.Random(unchecked((int)(Time.realtimeSinceStartup * 1000) + 17));
            Color[] starColors = { new Color32(255, 200, 58, 255), new Color32(255, 154, 74, 255), new Color32(255, 111, 168, 255), new Color32(210, 60, 240, 255) };
            for (int i = 0; i < 18; i++)
            {
                float a = i * Mathf.PI * 2 / 18 + (float)random.NextDouble() * .25f;
                var star = NutsFxStar(layer, starColors[i % starColors.Length], 360 + Mathf.Cos(a) * 70, centerY - Mathf.Sin(a) * 70, 20 + (float)random.NextDouble() * 12);
                var fx = star.gameObject.AddComponent<NutsFxParticle>();
                fx.Velocity = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 520; fx.Life = .55f; fx.FadeOut = .3f; fx.Spin = 220;
            }
            const float reveal = .26f, dimIn = .45f, total = .7f;
            float time = 0;
            while (time < total)
            {
                if (session != _screenSession || layer == null || word == null) yield break;
                time += Time.unscaledDeltaTime;
                float d = Mathf.Clamp01(time / dimIn);
                dim.color = new Color(dimColor.r, dimColor.g, dimColor.b, dimColor.a * d);
                band.color = new Color(bandColor.r, bandColor.g, bandColor.b, bandColor.a * d);
                word.text = shadow.text = RevealText(praise, Mathf.CeilToInt(praise.Length * Mathf.Clamp01(time / reveal)));
                Color gold = Color.Lerp(NutsPraiseGold * .82f, NutsPraiseGold, Mathf.Clamp01((time - reveal) / .4f)); gold.a = 1;
                word.color = gold;
                yield return null;
            }
            if (word != null) { word.text = shadow.text = praise; word.color = NutsPraiseGold; }
            if (dim != null) dim.color = dimColor;
            if (band != null) band.color = bandColor;
        }

        // Fade-in and screw-down of one nut onto its slot on a new level.
        // Shaft piece inside the nut's bolt, drawn just above the nut itself.
        private static NutsBoltGraphic NutsShaftBehind(RectTransform nut, NutsLayout g, int stack)
        {
            var shaft = new GameObject("Nuts.DropShaft", typeof(RectTransform), typeof(CanvasRenderer), typeof(NutsBoltGraphic)).GetComponent<NutsBoltGraphic>();
            shaft.transform.SetParent(nut.parent, false); shaft.raycastTarget = false;
            var rect = shaft.rectTransform; rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.offsetMin = rect.offsetMax = Vector2.zero;
            shaft.transform.SetSiblingIndex(nut.GetSiblingIndex() + 1);
            shaft.NutWidth = g.Nut; shaft.Stack = stack; shaft.ShaftFrom = 0; shaft.enabled = false;
            return shaft;
        }

        private IEnumerator NutsDropIn(RectTransform nut, float rise, float delay, float duration, NutsFlightShafts shafts = null)
        {
            int session = _screenSession;
            if (nut == null) yield break;
            var graphic = nut.GetComponent<NutsHexGraphic>();
            Vector2 home = nut.anchoredPosition, start = home + new Vector2(0, rise);
            Color tint = graphic != null ? graphic.color : Color.white;
            nut.anchoredPosition = start;
            if (graphic != null) graphic.color = new Color(tint.r, tint.g, tint.b, 0);
            float time = 0;
            while (time < delay) { if (session != _screenSession || nut == null) yield break; time += Time.unscaledDeltaTime; yield return null; }
            if (graphic != null) graphic.Spin(duration, -900);
            time = 0;
            while (time < duration)
            {
                if (session != _screenSession || nut == null) yield break;
                time += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(time / duration), eased = Mathf.Lerp(t, t * t * (3 - 2 * t), .35f);
                nut.anchoredPosition = Vector2.Lerp(start, home, eased);
                if (graphic != null) graphic.color = new Color(tint.r, tint.g, tint.b, tint.a * Mathf.Clamp01(t / .18f));
                if (shafts != null) NutsUpdateShaft(shafts.Target, shafts.TargetAtLanding + (nut.anchoredPosition.y - home.y), shafts);
                yield return null;
            }
            if (nut != null) nut.anchoredPosition = home;
            if (shafts != null) NutsUpdateShaft(shafts.Target, shafts.TargetAtLanding, shafts);
            if (graphic != null) graphic.color = tint;
        }

        // Recording 16.55-18.25 s: the new level opens under the full cover,
        // the cover and word fade out ~1.45 s later (~.25 s), and play resumes
        // once the drop-in has finished.
        private IEnumerator NutsIntro(RectTransform page, int session, string praise, float praiseY, float dropEnd, Action done)
        {
            var banner = NutsPraiseBanner(page, praise, praiseY, false);
            yield return NutsWait(1.45f, session);
            if (session != _screenSession || banner == null) yield break;
            var group = banner.GetComponent<CanvasGroup>();
            float time = 0;
            while (time < .25f && session == _screenSession && group != null)
            {
                time += Time.unscaledDeltaTime; group.alpha = 1 - Mathf.Clamp01(time / .25f); yield return null;
            }
            if (banner != null) Destroy(banner.gameObject);
            yield return NutsWait(dropEnd - 1.7f, session);
            if (session == _screenSession) done();
        }
    }
}
