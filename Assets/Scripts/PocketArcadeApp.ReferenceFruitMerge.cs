using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketArcade
{
    // Fruit merge (95_WATERMELON) on the shared Reference shell, pass 2 (2026-12-01):
    // geometry, colours and proportions follow the decoded 95_WATERMELON prefab
    // (UIReview/apk-ui-analysis-20261130/95_WATERMELON.md; scratch reference render
    // drop/p2/ref/ref_fruit_start.png). The prefab is a world-space scene shown by a
    // camera 17.25 units wide (GameScaler, MaxCameraAspect 0.465) centred on the
    // origin [D]; we map the same world units onto the 720-unit page:
    //   sage camera background #C0DDBE, cream arena #FFEAB0 with the two-way
    //   #FFC578 @ 22 % checker bands (AlternatingColoursGrid), terracotta #CA6442
    //   walls and floor with #E27C58 @ 24 % inner shadows, the dotted top line
    //   (#E37A58 rounded dashes 1.2 units apart), Sweep / Undo power buttons at
    //   (-6.53, 10.7) / (-2.64, 10.7), the glass preview ring (#AFD4AF) at
    //   (6.72, 11.03), the green evolution pill (#D1E7CF / #AFD4AF) at y -15.9,
    //   BoardFull (#594064 @ 67 %) and WatermelonCreated (#FF7739 @ 70 %, glow
    //   #F5FF58, rotating stars) popups.
    // Fruit art is our own procedural redraw of the eleven obj1-obj11 fruits
    // (blueberry, strawberry, raspberry, peach, lemon, plum, orange, apple,
    // pineapple, melon, watermelon): flat colours, dark outline, simple faces.
    // No original pixels are used. Saves: fruitmerge.ref.v1.<tier>.
    public sealed partial class PocketArcadeApp
    {
        private FruitMergeRefGame _fruitMergeRef;
        private static Sprite[] _fruitRefSprites;
        private static Sprite _fruitRefRing;

        private static readonly Color FruitRefPage = new Color32(31, 74, 82, 255);     // Main Camera background #C0DDBE [D]
        private static readonly Color FruitRefPill = new Color32(67, 40, 122, 255);     // [I] shell pills, darker sage
        private static readonly Color FruitRefArena = new Color32(252, 245, 228, 255);    // glass jar interior (paper theme)
        private static readonly Color FruitRefBand = new Color32(214, 186, 130, 20);      // faint warm bands
        private static readonly Color FruitRefWall = new Color32(228, 218, 200, 255);     // glass wall (dark outline added)
        private static readonly Color FruitRefFloor = new Color32(107, 70, 48, 255);      // wooden base
        private static readonly Color FruitRefShadow = new Color32(120, 90, 60, 40);      // inner shadows
        private static readonly Color FruitRefDash = new Color32(176, 64, 88, 255);       // limit line
        private static readonly Color FruitRefSage = new Color32(206, 190, 160, 255);     // preview ring / evolution rim
        private static readonly Color FruitRefSageFill = new Color32(250, 246, 236, 255); // evolution strip fill
        private static readonly Color FruitRefPinkButton = new Color32(222, 102, 158, 255); // PowerButton Pink #DE669E [D]
        private static readonly Color FruitRefDanger = new Color32(235, 64, 52, 255);

        // Fruit.dotColor per kind [D]: tint of the merge particles.
        private static readonly Color[] FruitRefDot =
        {
            new Color(.0824f, .3882f, .6902f), new Color(.7882f, .0902f, .0863f), new Color(.7137f, .0078f, .2235f), new Color(.9882f, .3686f, .3176f),
            new Color(.9255f, .6314f, 0), new Color(.4078f, .1451f, .2392f), new Color(.7922f, .2078f, .0039f), new Color(.6314f, .0157f, .0196f),
            new Color(.9216f, .5255f, .0078f), new Color(.5059f, .5843f, 0), new Color(.0118f, .3765f, .0078f)
        };
        // Evolution bar fruit centres (world x) and diameters (world units), from the FruitEvolution children [D].
        private static readonly float[] FruitRefEvoX = { -7.1f, -5.92f, -4.71f, -3.48f, -2.18f, -.78f, .68f, 2.21f, 3.8f, 5.44f, 7.14f };
        private static readonly float[] FruitRefEvoD = { .96f, 1.1f, 1.15f, 1.15f, 1.2f, 1.2f, 1.3f, 1.34f, 1.48f, 1.48f, 1.58f };

        private static string FruitRefKey(int tier) { return "fruitmerge.ref.v1." + tier; }

        private sealed class FruitRefView
        {
            public RectTransform Page, World, Fruits, Fx, Hand, Popup;
            public float K, H;   // page units per world unit; page height
            public readonly Dictionary<int, RectTransform> Views = new Dictionary<int, RectTransform>();
            public readonly Dictionary<int, Image> Warn = new Dictionary<int, Image>();
            public readonly List<RectTransform> Dots = new List<RectTransform>();
            public readonly List<Image> Dashes = new List<Image>();
            public RectTransform[] Preview;
            // world -> page (top-left anchored, y down as negative)
            public Vector2 W(double wx, double wy) { return new Vector2(360 + (float)wx * K, -(H / 2 - (float)wy * K)); }
            // model px -> page
            public Vector2 Ui(double x, double y) { return W((x - FruitMergeRefGame.Width / 2) / FruitMergeRefGame.Unit, y / FruitMergeRefGame.Unit + FruitMergeRefGame.FloorY); }
            public float Px(double modelPx) { return (float)(modelPx / FruitMergeRefGame.Unit) * K; }
            public float PageY(double wy) { return H / 2 - (float)wy * K; }
        }

        private RectTransform FruitRefRect(Transform parent, string name, Color tint, Sprite sprite, float x0, float y0, float x1, float y1)
        {
            var img = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            img.transform.SetParent(parent, false); img.color = tint; img.sprite = sprite; img.raycastTarget = false;
            Place(img.rectTransform, x0, y0, x1 - x0, y1 - y0);
            return img.rectTransform;
        }

        private void ShowReferenceFruitMerge()
        {
            int session = ++_screenSession;
            const string id = "95_WATERMELON";
            int tier = Mathf.Clamp(ReferenceDifficultyFor(id), 0, 2);
            bool stepMode = MotionInstant && !UiMotion.Reduced;   // tests: no frame loop, hidden step buttons
            bool calm = UiMotion.Reduced;
            string key = FruitRefKey(tier);
            if (_fruitMergeRef == null || _fruitMergeRef.Tier != tier)
            {
                try { _fruitMergeRef = FruitMergeRefGame.FromSave(SaveStore.Load<FruitMergeRefSave>(key)); if (_fruitMergeRef.Tier != tier || _fruitMergeRef.Over) throw new ArgumentException("stale"); }
                catch (ArgumentException) { _fruitMergeRef = new FruitMergeRefGame(tier, stepMode ? 950 + tier : Environment.TickCount); }
            }
            var game = _fruitMergeRef;
            string bestKey = id + ".ref." + tier;
            int bestAtStart = Mathf.Max(0, Best(bestKey));
            bool finished = false, sparkled = false;
            float acc = 0, handIn = 1, lastSave = 0;
            Action save = () => SaveStore.Write(key, game.ToSave());
            Action newGame = () => { _fruitMergeRef = new FruitMergeRefGame(tier, stepMode ? 951 + tier : Environment.TickCount); SaveStore.Write(key, _fruitMergeRef.ToSave()); };
            Action fresh = () => { newGame(); ShowReferenceFruitMerge(); };
            float H = ReviewHeight;

            var page = BlockPaperPage("Reference.FruitMerge");
            var v = new FruitRefView { Page = page, H = H, K = Mathf.Min(720f / 17.25f, H / (17.25f / .465f)) };
            float K = v.K;
            var world = new GameObject("FruitMerge.World", typeof(RectTransform)).GetComponent<RectTransform>();
            world.SetParent(page, false); Place(world, 0, 0, 720, H); v.World = world;
            Func<double, float> X = wx => 360 + (float)wx * K;
            Func<double, float> Y = wy => v.PageY(wy);
            var rounded = LauncherRounded();

            // ---- arena (Arena + AlternatingColoursGrid [D]) ----
            const double inner = 7.82, wallOut = 8.62, floorY = FruitMergeRefGame.FloorY, arenaTop = FruitMergeRefGame.ArenaTopY;
            FruitRefRect(world, "FruitMerge.Arena", FruitRefArena, null, X(-inner), Y(arenaTop), X(inner), Y(floorY));
            for (int i = 0; i < 8; i++)   // vertical bands, 1 unit wide, centred on odd x
            {
                double cx = -7 + 2 * i;
                FruitRefRect(world, "FruitMerge.BandV", FruitRefBand, null, X(Math.Max(-inner, cx - .5)), Y(arenaTop), X(Math.Min(inner, cx + .5)), Y(floorY));
            }
            for (int i = 0; i < 10; i++)  // horizontal bands centred on -1.4 + odd
            {
                double cy = -1.4 + 7 - 2 * i;
                FruitRefRect(world, "FruitMerge.BandH", FruitRefBand, null, X(-inner), Y(Math.Min(arenaTop, cy + .5)), X(inner), Y(Math.Max(floorY, cy - .5)));
            }
            FruitRefRect(world, "FruitMerge.BandTop", FruitRefBand, null, X(-inner), Y(arenaTop), X(inner), Y(arenaTop - .16));
            // inner shadows (Shadow / ShadowBottom #E27C58 @ 24 %)
            FruitRefRect(world, "FruitMerge.ShadowL", FruitRefShadow, null, X(-inner), Y(arenaTop), X(-inner + .36), Y(floorY));
            FruitRefRect(world, "FruitMerge.ShadowR", FruitRefShadow, null, X(inner - .36), Y(arenaTop), X(inner), Y(floorY));
            FruitRefRect(world, "FruitMerge.ShadowB", FruitRefShadow, null, X(-inner + .36), Y(floorY + .48), X(inner - .36), Y(floorY));
            // walls: rounded terracotta bars up to y 8, floor slab 1 unit deep across the screen
            foreach (int side in new[] { -1, 1 })
            {
                var bar = FruitRefRect(world, side < 0 ? "FruitMerge.WallL" : "FruitMerge.WallR", FruitRefWall, rounded,
                    X(side < 0 ? -wallOut : inner), Y(8.05), X(side < 0 ? -inner : wallOut), Y(floorY - .5));
                bar.GetComponent<Image>().type = Image.Type.Sliced; bar.GetComponent<Image>().pixelsPerUnitMultiplier = 40f / Mathf.Max(1, .4f * K);
                var wallOutline = bar.gameObject.AddComponent<Outline>(); wallOutline.effectColor = new Color32(42, 31, 38, 255); wallOutline.effectDistance = new Vector2(2, -2);
            }
            var floorBar = FruitRefRect(world, "FruitMerge.Floor", FruitRefFloor, null, X(-wallOut - 1), Y(floorY), X(wallOut + 1), Y(floorY - 1.0));
            var floorOutline = floorBar.gameObject.AddComponent<Outline>(); floorOutline.effectColor = new Color32(42, 31, 38, 255); floorOutline.effectDistance = new Vector2(2, -2);
            WoodGrain(world, X(-wallOut - 1), Y(floorY) + 3, X(wallOut + 1) - X(-wallOut - 1), Y(floorY - 1.0) - Y(floorY) - 6, .6f);

            // ---- dotted top line (DashedLineShowingTop: 13 rounded dashes 1.2 apart [D]) ----
            double lineY = game.Line / FruitMergeRefGame.Unit + floorY;
            for (int i = 0; i <= 12; i++)
            {
                double cx = -7.2 + 1.2 * i;
                var dash = FruitRefRect(world, "FruitMerge.Dash", FruitRefDash, rounded, X(cx - .45), Y(lineY + .12), X(cx + .45), Y(lineY - .12));
                var img = dash.GetComponent<Image>(); img.type = Image.Type.Sliced; img.pixelsPerUnitMultiplier = 40f / Mathf.Max(1, .12f * K);
                v.Dashes.Add(img);
            }

            v.Fruits = new GameObject("FruitMerge.Fruits", typeof(RectTransform)).GetComponent<RectTransform>();
            v.Fruits.SetParent(world, false); Place(v.Fruits, 0, 0, 720, H);
            for (int i = 0; i < 48; i++)
            {
                var dot = Panel(v.Fruits, new Color(FruitRefDash.r, FruitRefDash.g, FruitRefDash.b, .6f)); dot.name = "FruitMerge.GuideDot";
                dot.GetComponent<Image>().sprite = ReviewDisc(); dot.GetComponent<Image>().raycastTarget = false;
                dot.anchorMin = dot.anchorMax = new Vector2(0, 1); dot.pivot = new Vector2(.5f, .5f); dot.sizeDelta = new Vector2(.2f * K, .2f * K);
                v.Dots.Add(dot);
            }
            v.Fx = new GameObject("FruitMerge.Fx", typeof(RectTransform)).GetComponent<RectTransform>();
            v.Fx.SetParent(page, false); Place(v.Fx, 0, 0, 720, H);

            // ---- evolution pill (FruitEvolution [D]) ----
            float evoCy = Y(-15.88), evoH = 2.08f * K;
            var evoRing = FruitRefRect(world, "FruitMerge.EvolutionRing", FruitRefSage, rounded, X(-8.13), evoCy - evoH / 2, X(8.13), evoCy + evoH / 2);
            evoRing.GetComponent<Image>().type = Image.Type.Sliced; evoRing.GetComponent<Image>().pixelsPerUnitMultiplier = 40f / (evoH / 2);
            var evo = FruitRefRect(world, "FruitMerge.Evolution", FruitRefSageFill, rounded, X(-8.13) + .16f * K, evoCy - evoH / 2 + .16f * K, X(8.13) - .16f * K, evoCy + evoH / 2 - .16f * K);
            evo.GetComponent<Image>().type = Image.Type.Sliced; evo.GetComponent<Image>().pixelsPerUnitMultiplier = 40f / (evoH / 2 - .16f * K);
            for (int k = 0; k < FruitMergeRefGame.Kinds; k++)
            {
                float d = FruitRefEvoD[k] * K / .86f;
                var icon = new GameObject("FruitMerge.Evolution." + k, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                icon.transform.SetParent(world, false); icon.sprite = FruitRefSprite(k); icon.raycastTarget = false;
                PlaceCentered(icon.rectTransform, X(FruitRefEvoX[k]) - d / 2, evoCy - d / 2, d, d);
            }

            // ---- shell header ----
            _back = () => { save(); BackToLobby(id); };
            PaperGameIconButton(page, "FruitMerge.Back", "PaperBack", 18, 112, 96, 52, PaperText2, () => { save(); BackToLobby(id); });
            PaperGameIconButton(page, "FruitMerge.Restart", "PaperReset", 606, 112, 96, 52, PaperText2,
                () => { if (!finished) Confirm(Loc.T("New game?"), Loc.T("Empty the box and start again? Your best score is kept."), () => { fresh(); AnalyticsRestart(id); }); });
            BlockPaperTierLabel(page, tier, " MODE");
            var pills = BlockPaperFigures(page, new[] { PaperT("Score", "SCORE"), PaperT("All time", "ALL TIME") },
                new[] { game.Score.ToString(), Mathf.Max(game.Score, bestAtStart).ToString() }, 150);

            // ---- power buttons (PowerButtonSweep / PowerButtonUndo, pink, 2.49 units [D]) ----
            Action sweep = null, undo = null;
            float power = 2.49f * K, rowCy = Mathf.Max(Y(10.7f), 214 + power / 2 + 6);
            var sweepView = BlockPaperTool(page, "FruitMerge.Sweep", "Broom", "Sweep", X(-6.53), rowCy, power, () => sweep(), ShellBadge.Count, game.SweepsLeft);
            var undoView = BlockPaperTool(page, "FruitMerge.Undo", "Undo", "Undo", X(-2.64), rowCy, power, () => undo(), ShellBadge.Count, game.UndosLeft);

            // ---- glass preview rings (PreviewArea: Glas / InnerRing / OuterRing / highlight [D]) ----
            int previews = FruitMergeRefGame.PreviewCount[tier];
            v.Preview = new RectTransform[previews];
            for (int i = 0; i < previews; i++)
            {
                float d = (i == 0 ? 2.93f : 2.2f) * K, cx = X(6.72 - 1.8 * i - (i > 0 ? .35 : 0)), cy = rowCy;
                var bubble = new GameObject("FruitMerge.NextBubble." + i, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                bubble.transform.SetParent(page, false); bubble.sprite = ReviewDisc(); bubble.color = new Color(1, 1, 1, 56 / 255f); bubble.raycastTarget = false;
                PlaceCentered(bubble.rectTransform, cx - d / 2, cy - d / 2, d, d);
                var outer = new GameObject("OuterRing", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                outer.transform.SetParent(bubble.transform, false); outer.sprite = FruitRefRingSprite(); outer.color = FruitRefSage; outer.raycastTarget = false; Stretch(outer.rectTransform);
                var innerRing = new GameObject("InnerRing", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                innerRing.transform.SetParent(bubble.transform, false); innerRing.sprite = FruitRefRingSprite(); innerRing.color = new Color(1, 1, 1, 65 / 255f); innerRing.raycastTarget = false;
                Stretch(innerRing.rectTransform); innerRing.rectTransform.offsetMin = new Vector2(d * .05f, d * .05f); innerRing.rectTransform.offsetMax = new Vector2(-d * .05f, -d * .05f);
                var shine = new GameObject("Highlight", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                shine.transform.SetParent(bubble.transform, false); shine.sprite = ReviewDisc(); shine.color = new Color(1, 1, 1, 177 / 255f); shine.raycastTarget = false;
                Place(shine.rectTransform, d * .2f, d * .14f, d * .16f, d * .09f); shine.rectTransform.localRotation = Quaternion.Euler(0, 0, 35);
                v.Preview[i] = bubble.rectTransform;
            }

            Func<bool> alive = () => session == _screenSession && page != null;

            Func<int, RectTransform> makeFruit = kind =>
            {
                var img = new GameObject("FruitMerge.Fruit", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                img.transform.SetParent(v.Fruits, false); img.sprite = FruitRefSprite(kind); img.raycastTarget = false;
                var rt = img.rectTransform; rt.anchorMin = rt.anchorMax = new Vector2(0, 1); rt.pivot = new Vector2(.5f, .5f);
                float d = v.Px(FruitMergeRefGame.Sizes[kind]) / .86f; rt.sizeDelta = new Vector2(d, d);   // body circle = collider
                return rt;
            };
            Action makeHand = () =>
            {
                if (v.Hand != null) Destroy(v.Hand.gameObject);
                if (finished) { v.Hand = null; return; }
                v.Hand = makeFruit(game.Current); v.Hand.name = "FruitMerge.Current";
            };

            Action updatePreview = () =>
            {
                for (int i = 0; i < v.Preview.Length; i++)
                {
                    var bubble = v.Preview[i];
                    foreach (Transform child in bubble) if (child.name == "Fruit") Destroy(child.gameObject);
                    if (i >= game.Queue.Count) continue;
                    var img = new GameObject("Fruit", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                    img.transform.SetParent(bubble, false); img.sprite = FruitRefSprite(game.Queue[i]); img.raycastTarget = false;
                    float frac = Mathf.Lerp(.5f, .82f, game.Queue[i] / 4f);
                    Stretch(img.rectTransform); float inset = bubble.sizeDelta.x * (1 - frac) / 2;
                    img.rectTransform.offsetMin = new Vector2(inset, inset); img.rectTransform.offsetMax = new Vector2(-inset, -inset);
                    img.transform.SetSiblingIndex(1);
                    if (!calm && !stepMode && i == game.Queue.Count - 1) { img.transform.localScale = Vector3.zero; var t = img.transform; StartCoroutine(NumbersTween(() => t != null, .3f, e => { if (t != null) t.localScale = Vector3.one * NumbersEaseOutBack(e); }, .4f)); }   // newPreviewFruitDelay 0.4, scale-in 0.3 [D]
                }
            };

            Action updateScores = () =>
            {
                if (game.Score > Best(bestKey)) RecordBest(bestKey, game.Score, false);
                pills[0].text = game.Score.ToString();
                pills[1].text = Mathf.Max(0, Best(bestKey)).ToString();
                if (!sparkled && bestAtStart > 0 && game.Score > bestAtStart) { sparkled = true; if (!calm && !stepMode) NumbersSparkle(page, 447, 172, new Color32(54, 199, 181, 255)); }
                sweepView.SetActive(game.CanSweep && !finished);
                undoView.SetActive(game.CanUndo && !finished);
                if (sweepView.BadgeText != null) sweepView.BadgeText.text = game.SweepsLeft.ToString();
                if (undoView.BadgeText != null) undoView.BadgeText.text = game.UndosLeft.ToString();
            };

            Action log = () =>
            {
                Debug.Log("ReferenceFruitMerge tier=" + tier + " score=" + game.Score + " best=" + Mathf.Max(0, Best(bestKey)) + " fruits=" + game.Fruits.Count
                    + " current=" + game.Current + " next=" + (game.Queue.Count > 0 ? game.Queue[0] : -1) + " highest=" + game.Highest + " drops=" + game.Drops
                    + " undos=" + game.UndosLeft + " sweeps=" + game.SweepsLeft + " watermelons=" + game.Watermelons
                    + " warning=" + game.Warning.ToString("0.00") + " aim=" + Mathf.RoundToInt((float)game.Aim) + " over=" + game.Over);
            };

            Action sync = () =>
            {
                var seen = new HashSet<int>();
                foreach (var f in game.Fruits)
                {
                    seen.Add(f.Id);
                    RectTransform rt;
                    if (!v.Views.TryGetValue(f.Id, out rt) || rt == null) { rt = makeFruit(f.Kind); rt.name = "FruitMerge.Fruit." + f.Id; v.Views[f.Id] = rt; }
                    rt.anchoredPosition = v.Ui(f.X, f.Y);
                    rt.localRotation = Quaternion.Euler(0, 0, (float)(f.Angle * Mathf.Rad2Deg));
                    // outOfBoundsWarningCircle [D]: a pulsing red glow behind fruit over the line.
                    Image warn;
                    v.Warn.TryGetValue(f.Id, out warn);
                    if (f.OutTime > 0 && !finished)
                    {
                        if (warn == null)
                        {
                            warn = new GameObject("FruitMerge.Warn", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                            warn.transform.SetParent(rt, false); warn.sprite = Art.Glow; warn.raycastTarget = false; Stretch(warn.rectTransform);
                            warn.rectTransform.offsetMin = new Vector2(-16, -16); warn.rectTransform.offsetMax = new Vector2(16, 16); warn.transform.SetAsFirstSibling();
                            v.Warn[f.Id] = warn;
                        }
                        float pulse = calm || stepMode ? .7f : .45f + .45f * Mathf.Sin(Time.unscaledTime * 10f);
                        warn.color = new Color(FruitRefDanger.r, FruitRefDanger.g, FruitRefDanger.b, pulse);
                    }
                    else if (warn != null) { Destroy(warn.gameObject); v.Warn.Remove(f.Id); }
                }
                var gone = new List<int>();
                foreach (var pair in v.Views) if (!seen.Contains(pair.Key)) gone.Add(pair.Key);
                foreach (int g in gone) { if (v.Views[g] != null) Destroy(v.Views[g].gameObject); v.Views.Remove(g); v.Warn.Remove(g); }

                bool armed = !finished && game.CanDrop;
                double ax = game.ClampAim(game.Aim), hr = FruitMergeRefGame.Radius(game.Current);
                if (v.Hand != null)
                {
                    v.Hand.gameObject.SetActive(!finished);
                    v.Hand.anchoredPosition = v.Ui(ax, game.SpawnY);
                    v.Hand.localScale = Vector3.one * (armed ? Mathf.Min(1, handIn) : .001f);
                }
                // VerticalDottedLine [D]: dots from the fruit in hand down to the first fruit or the floor.
                double floor = 0;
                foreach (var f in game.Fruits)
                {
                    double dx = Math.Abs(f.X - ax);
                    if (dx < f.R) { double top = f.Y + Math.Sqrt(Math.Max(0, f.R * f.R - dx * dx)); if (top > floor && f.Y < game.SpawnY - hr) floor = top; }
                }
                Vector2 from = v.Ui(ax, game.SpawnY - hr), to = v.Ui(ax, floor);
                float step = .5f * K;
                for (int i = 0; i < v.Dots.Count; i++)
                {
                    float y = from.y - step * (i + .6f);
                    bool show = armed && y > to.y;
                    v.Dots[i].gameObject.SetActive(show);
                    if (show) v.Dots[i].anchoredPosition = new Vector2(from.x, y);
                }
                double warnLevel = game.Warning;
                foreach (var dash in v.Dashes)
                    dash.color = warnLevel > 0 ? new Color(FruitRefDanger.r, FruitRefDanger.g, FruitRefDanger.b, calm || stepMode ? 1f : .6f + .4f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 6f))) : FruitRefDash;
            };

            Action finishGame = null;
            Action effects = () =>
            {
                if (game.Events.Count == 0) return;
                foreach (var ev in game.Events)
                {
                    Play(ev.Kind >= FruitMergeRefGame.Kinds - 1 ? Sfx.Good : Sfx.Merge);   // mergeSound "Bolla"; watermelon: newHighSound
                    if (stepMode) continue;
                    Vector2 at = v.Ui(ev.X, ev.Y);
                    int kind = Math.Min(ev.Kind, FruitMergeRefGame.Kinds - 1);
                    Color tint = FruitRefDot[kind];
                    float d = v.Px(FruitMergeRefGame.Sizes[kind]);
                    if (!calm)
                    {
                        var glow = NutsFxImage(v.Fx, Art.Glow, new Color(1, 1, 1, .9f), at.x, -at.y, d * 1.4f, d * 1.4f);
                        var g = glow.gameObject.AddComponent<NutsFxParticle>(); g.Life = .35f; g.FadeIn = .03f; g.FadeOut = .25f; g.Grow = .5f;
                        int n = 12;
                        for (int i = 0; i < n; i++)
                        {
                            float a = i * Mathf.PI * 2 / n + ev.Kind * .37f;
                            float sz = d * (.1f + .05f * (i % 3));
                            var drop = NutsFxImage(v.Fx, ReviewDisc(), i % 4 == 0 ? Color.white : tint, at.x + Mathf.Cos(a) * d * .35f, -at.y - Mathf.Sin(a) * d * .35f, sz, sz);
                            var p = drop.gameObject.AddComponent<NutsFxParticle>();
                            p.Velocity = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (140 + d * 1.1f); p.Gravity = 500; p.Life = .5f; p.FadeOut = .3f; p.Grow = -.5f;
                        }
                    }
                    NumbersFlyText(v.Fx, "+" + ev.Points, at + new Vector2(0, d * .2f), Color.white, 34);
                    RectTransform made;   // mergeZoomInTime 0.15 [D]
                    if (ev.NewId >= 0 && v.Views.TryGetValue(ev.NewId, out made) && made != null && !calm) UiMotion.Pop(made, 0, .15f);
                    if (ev.Kind >= FruitMergeRefGame.Kinds - 1) FruitRefWatermelon(v, calm);
                }
                game.Events.Clear();
                updateScores(); log();
                AnalyticsScore(id, game.Score);
            };

            Action afterChange = () => { sync(); updateScores(); updatePreview(); save(); log(); AnalyticsScore(id, game.Score); };

            Func<bool> blocked = () => !alive() || finished || _root.Find("ConfirmationOverlay") != null;
            Action drop = () =>
            {
                if (blocked() || !game.CanDrop) return;
                var f = game.Drop();
                if (f == null) return;
                Play(Sfx.Pop);   // ballDropSound "Pop"
                if (v.Hand != null) { Destroy(v.Hand.gameObject); v.Hand = null; }
                RectTransform rt = makeFruit(f.Kind); rt.name = "FruitMerge.Fruit." + f.Id; v.Views[f.Id] = rt;
                makeHand(); handIn = 0;
                if (stepMode) { game.Settle(6); effects(); }
                afterChange();
                if (game.Over) finishGame();
            };
            undo = () =>
            {
                if (blocked() || !game.Undo()) return;
                Play(Sfx.Tap);   // undoSound "Terra_1"
                foreach (var rt in v.Views.Values) if (rt != null) Destroy(rt.gameObject);
                v.Views.Clear(); v.Warn.Clear();
                makeHand(); handIn = 1; afterChange();
            };
            sweep = () =>
            {
                if (blocked() || !game.CanSweep) return;
                var ids = game.Sweep();
                Play(Sfx.Good);   // rewardedSweepSound
                for (int i = 0; i < ids.Count; i++)   // sweepFruitsDelayPerFruit 0.2 [D]
                {
                    RectTransform rt;
                    if (!v.Views.TryGetValue(ids[i], out rt) || rt == null) continue;
                    v.Views.Remove(ids[i]);
                    rt.name = "FruitMerge.Swept";
                    if (stepMode || calm) { Destroy(rt.gameObject); continue; }
                    var target = rt; float delay = i * .2f;
                    StartCoroutine(NumbersTween(() => target != null, .22f, t => { if (target != null) target.localScale = Vector3.one * (1 - t); }, delay, () => { if (target != null) Destroy(target.gameObject); }));
                    var at = target.anchoredPosition;
                    StartCoroutine(NumbersTween(alive, .01f, t => { }, delay, () =>
                    {
                        var glow = NutsFxImage(v.Fx, Art.Glow, new Color(1, 1, 1, .8f), at.x, -at.y, 120, 120);
                        var g = glow.gameObject.AddComponent<NutsFxParticle>(); g.Life = .35f; g.FadeOut = .25f; g.Grow = .4f;
                    }));
                }
                afterChange();
            };

            finishGame = () =>
            {
                if (finished) return;
                finished = true;
                updateScores(); sync(); log();
                int score = game.Score;
                AnalyticsLoss(id, score);
                RecordBest(bestKey, score, false);
                int best = Mathf.Max(0, Best(bestKey));
                Debug.Log("ReferenceFruitMerge gameover tier=" + tier + " score=" + score + " best=" + best + " fruits=" + game.Fruits.Count);
                newGame();
                FruitRefBoardFull(v, calm || stepMode);
                Play(Sfx.Bad);
                Action show = () => NumbersGameOver("FruitMerge", tier, score, best, score > 0 && score >= best && score > bestAtStart, () => { ShowReferenceFruitMerge(); AnalyticsNextLevel(id); }, () => BackToLobby(id));
                if (stepMode) show(); else StartCoroutine(ResultAfter(session, 1.6f, show));
            };

            // ---- touch: drag across the arena to aim, release to drop (tutorial step 1) ----
            var touch = Panel(page, new Color(0, 0, 0, 0)); touch.name = "FruitMerge.Touch";
            float touchTop = rowCy + power / 2 + 8;
            Place(touch, 0, touchTop, 720, Y(floorY - 1) - touchTop);
            var input = UiMotion.Ensure<NumbersDragInput>(touch.gameObject);
            Func<Vector2, double> toModel = p => (p.x - 360) / K * FruitMergeRefGame.Unit + FruitMergeRefGame.Width / 2;
            bool pressing = false;
            input.Down = p => { if (blocked()) return; pressing = true; game.SetAim(toModel(p)); sync(); };
            input.Move = p => { if (blocked() || !pressing) return; game.SetAim(toModel(p)); sync(); };
            input.Up = p => { if (!pressing) return; pressing = false; if (blocked()) return; game.SetAim(toModel(p)); drop(); };
            touch.SetSiblingIndex(v.Fx.GetSiblingIndex());

            Action<string, Action> hidden = (name, action) =>
            {
                var b = ReviewButton(page, name, "", new Color(0, 0, 0, 0), action, 0, 0, 1, 1);
                foreach (var g in b.GetComponentsInChildren<Graphic>()) g.raycastTarget = false;
            };
            for (int i = 0; i < 9; i++)
            {
                double frac = i / 8.0;
                hidden("FruitMerge.DropAt." + i, () => { if (blocked()) return; game.SetAim(FruitMergeRefGame.Width * frac); if (!game.CanDrop) game.Advance(FruitMergeRefGame.DropCooldown); drop(); });
            }
            hidden("FruitMerge.Settle", () => { if (blocked()) return; game.Settle(6); effects(); afterChange(); if (game.Over) finishGame(); });

            Action<float> frame = dt =>
            {
                if (!alive() || finished) return;
                if (_root.Find("ConfirmationOverlay") == null)
                {
                    acc += dt; int steps = 0;
                    while (acc >= FruitMergeRefGame.FixedStep && steps < 6) { game.Step(); acc -= (float)FruitMergeRefGame.FixedStep; steps++; }
                    if (steps == 6) acc = 0;
                    if (handIn < 1 && game.CanDrop) handIn = calm ? 1 : Mathf.Min(1, handIn + dt / .3f);   // newPreviewFruitScaleInTime 0.3 [D]
                    if (!game.CanDrop) handIn = 0;
                }
                effects();
                sync();
                lastSave += dt;
                if (lastSave > 2) { lastSave = 0; save(); }
                if (game.Over) finishGame();
            };

            makeHand(); sync(); updateScores(); updatePreview(); log();
            if (game.Over) { finishGame(); return; }
            if (!stepMode) StartCoroutine(FruitRefTicker(alive, frame));
        }

        private IEnumerator FruitRefTicker(Func<bool> alive, Action<float> frame)
        {
            while (alive()) { frame(Mathf.Min(Time.unscaledDeltaTime, 1f / 20f)); yield return null; }
        }

        // Screen-space popups. The prefab canvas is 800 x 600 matched on height,
        // so one canvas unit is H / 600 page units [D].
        private RectTransform FruitRefOverlay(FruitRefView v, string name, Color cover, Color glow, float glowW, float glowH, bool instant, float hold)
        {
            if (v.Popup != null) Destroy(v.Popup.gameObject);
            float u = v.H / 600f;
            var layer = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(CanvasGroup)).GetComponent<RectTransform>();
            layer.SetParent(v.Page, false); Place(layer, 0, 0, 720, v.H); v.Popup = layer;
            var img = layer.GetComponent<Image>(); img.color = cover; img.raycastTarget = false;
            layer.GetComponent<CanvasGroup>().blocksRaycasts = false;
            var halo = new GameObject("Glow", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            halo.transform.SetParent(layer, false); halo.sprite = Art.Glow; halo.color = glow; halo.raycastTarget = false;
            PlaceCentered(halo.rectTransform, 360 - glowW * u / 2, v.H / 2 - glowH * u / 2, glowW * u, glowH * u);
            if (instant) { Destroy(layer.gameObject, hold); return layer; }
            UiMotion.Fade(layer, .25f);
            StartCoroutine(ShellFadeAway(layer.GetComponent<CanvasGroup>(), hold, .35f));
            return layer;
        }

        // BoardFull: #594064 @ AC cover, #43213E glow 440 x 164, one line of text [D].
        private void FruitRefBoardFull(FruitRefView v, bool instant)
        {
            float u = v.H / 600f;
            var layer = FruitRefOverlay(v, "FruitMerge.BoardFull", new Color32(89, 64, 100, 172), new Color32(67, 33, 62, 255), 440, 164, instant, 1.4f);
            var t = ReviewText(layer, Loc.T("Box full!"), 0, v.H / 2 - 31 * u, 720, 62 * u, Mathf.RoundToInt(40 * u), Color.white); t.alignment = TextAnchor.MiddleCenter;
            t.resizeTextForBestFit = true; t.resizeTextMinSize = 30; t.resizeTextMaxSize = Mathf.RoundToInt(40 * u); ShellHeavy(t);
            if (!instant) UiMotion.Pop(t, .05f, .3f);
        }

        // WatermelonCreated: #FF7739 @ B3 cover, #F5FF58 glow 529 x 543, title, description and four rotating stars [D].
        private void FruitRefWatermelon(FruitRefView v, bool instant)
        {
            float u = v.H / 600f;
            var layer = FruitRefOverlay(v, "FruitMerge.Watermelon", new Color32(255, 119, 57, 179), new Color32(245, 255, 88, 255), 529, 543, instant, 1.6f);
            var t = ReviewText(layer, Loc.T("Watermelon!"), 0, v.H / 2 - (50 + 31) * u, 720, 62 * u, Mathf.RoundToInt(40 * u), Color.white); t.alignment = TextAnchor.MiddleCenter;
            t.resizeTextForBestFit = true; t.resizeTextMinSize = 30; t.resizeTextMaxSize = Mathf.RoundToInt(40 * u); ShellHeavy(t);
            var b = ReviewText(layer, Loc.T("You grew the biggest fruit"), 60, v.H / 2 + (41 - 71) * u, 600, 142 * u, Mathf.RoundToInt(22 * u), Color.white); b.alignment = TextAnchor.MiddleCenter;
            b.resizeTextForBestFit = true; b.resizeTextMinSize = 18; b.resizeTextMaxSize = Mathf.RoundToInt(22 * u);
            float[] sx = { 50, 70.2f, -64.7f, -97.1f }, sy = { -140.1f, 127.7f, 101.2f, -125.3f };
            for (int i = 0; i < 4; i++)
            {
                var star = NutsFxStar(layer, Color.white, 360 + sx[i] * u, v.H / 2 - sy[i] * u, 40 * u);
                if (instant) continue;
                var p = star.gameObject.AddComponent<NutsFxParticle>(); p.Spin = 90; p.Life = 1.8f; p.FadeIn = .15f; p.FadeOut = .4f;
            }
            if (!instant) { UiMotion.Pop(t, .05f, .3f); UiMotion.Pop(b, .15f, .3f); }
        }

        private static Sprite FruitRefRingSprite()
        {
            if (_fruitRefRing != null) return _fruitRefRing;
            const int size = 256;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { name = "FruitRef.Ring", wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float r = new Vector2(x + .5f - size / 2f, y + .5f - size / 2f).magnitude;
                    float a = Mathf.Clamp01(Mathf.Min(size / 2f - r, r - (size / 2f - 12)) + .5f);
                    px[y * size + x] = new Color32(255, 255, 255, (byte)(255 * a));
                }
            tex.SetPixels32(px); tex.Apply(false, true);
            return _fruitRefRing = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(.5f, .5f), size);
        }

        // ---------------- procedural fruit art (own redraw) ----------------

        // Tiny signed-distance painter: coordinates -1..1, y up; shapes are
        // blended over with one pixel of anti-aliasing.
        private sealed class FruitRefPainter
        {
            public readonly int N; public readonly Color[] Px;
            public FruitRefPainter(int n) { N = n; Px = new Color[n * n]; }
            public void Fill(Func<float, float, float> sdf, Color c, float x0, float y0, float x1, float y1, Func<float, float, bool> clip = null)
            {
                int i0 = Mathf.Max(0, (int)((x0 + 1) / 2 * N) - 2), i1 = Mathf.Min(N - 1, (int)((x1 + 1) / 2 * N) + 2);
                int j0 = Mathf.Max(0, (int)((y0 + 1) / 2 * N) - 2), j1 = Mathf.Min(N - 1, (int)((y1 + 1) / 2 * N) + 2);
                float px = 2f / N;
                for (int j = j0; j <= j1; j++)
                    for (int i = i0; i <= i1; i++)
                    {
                        float u = (i + .5f) * px - 1, w = (j + .5f) * px - 1;
                        if (clip != null && !clip(u, w)) continue;
                        float cov = Mathf.Clamp01(.5f - sdf(u, w) / px);
                        if (cov <= 0) continue;
                        float a = cov * c.a;
                        var d = Px[j * N + i];
                        float oa = a + d.a * (1 - a);
                        if (oa <= 0) continue;
                        Px[j * N + i] = new Color((c.r * a + d.r * d.a * (1 - a)) / oa, (c.g * a + d.g * d.a * (1 - a)) / oa, (c.b * a + d.b * d.a * (1 - a)) / oa, oa);
                    }
            }
            public void Disc(float cx, float cy, float r, Color c) { Fill((u, w) => Mathf.Sqrt((u - cx) * (u - cx) + (w - cy) * (w - cy)) - r, c, cx - r, cy - r, cx + r, cy + r); }
            public void Ellipse(float cx, float cy, float rx, float ry, float deg, Color c)
            {
                float a = deg * Mathf.Deg2Rad, cs = Mathf.Cos(a), sn = Mathf.Sin(a), m = Mathf.Max(rx, ry);
                Fill((u, w) => { float x = (u - cx) * cs + (w - cy) * sn, y = -(u - cx) * sn + (w - cy) * cs; float k = Mathf.Sqrt(x * x / (rx * rx) + y * y / (ry * ry)); return (k - 1) * Mathf.Min(rx, ry); }, c, cx - m, cy - m, cx + m, cy + m);
            }
            public void Capsule(float ax, float ay, float bx, float by, float r, Color c)
            {
                Fill((u, w) => { float px = u - ax, py = w - ay, dx = bx - ax, dy = by - ay; float h = Mathf.Clamp01((px * dx + py * dy) / Mathf.Max(1e-6f, dx * dx + dy * dy)); float qx = px - dx * h, qy = py - dy * h; return Mathf.Sqrt(qx * qx + qy * qy) - r; },
                    c, Mathf.Min(ax, bx) - r, Mathf.Min(ay, by) - r, Mathf.Max(ax, bx) + r, Mathf.Max(ay, by) + r);
            }
            // Arc of radius r (thickness t) from angle a0 to a1 (degrees, CCW from +x).
            public void Arc(float cx, float cy, float r, float a0, float a1, float t, Color c)
            {
                int n = 12;
                for (int k = 0; k < n; k++)
                {
                    float b0 = Mathf.Lerp(a0, a1, k / (float)n) * Mathf.Deg2Rad, b1 = Mathf.Lerp(a0, a1, (k + 1) / (float)n) * Mathf.Deg2Rad;
                    Capsule(cx + Mathf.Cos(b0) * r, cy + Mathf.Sin(b0) * r, cx + Mathf.Cos(b1) * r, cy + Mathf.Sin(b1) * r, t, c);
                }
            }
            // Leaf: pointed ellipse along an angle.
            public void Leaf(float cx, float cy, float len, float wid, float deg, Color fill, Color edge)
            {
                Ellipse(cx, cy, len + .035f, wid + .035f, deg, edge);
                Ellipse(cx, cy, len, wid, deg, fill);
            }
        }

        private static Color FruitRefHex(string hex) { Color c; ColorUtility.TryParseHtmlString(hex, out c); return c; }

        private static Sprite FruitRefSprite(int kind)
        {
            if (_fruitRefSprites == null) _fruitRefSprites = new Sprite[FruitMergeRefGame.Kinds];
            kind = Mathf.Clamp(kind, 0, FruitMergeRefGame.Kinds - 1);
            if (_fruitRefSprites[kind] != null) return _fruitRefSprites[kind];
            const int size = 256;
            var p = new FruitRefPainter(size);
            FruitRefDraw(p, kind);
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, true) { name = "FruitRef." + kind, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear };
            tex.SetPixels(p.Px); tex.Apply(true, true);
            return _fruitRefSprites[kind] = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(.5f, .5f), size);
        }

        // Body circle radius 0.86 (= collider); outline, flat fill, a darker
        // crescent bottom-right, a soft highlight, details and a face.
        private static void FruitRefDraw(FruitRefPainter p, int kind)
        {
            const float R = .86f, O = .075f;
            Func<string, Color> H = FruitRefHex;
            Action<string, string, string> body = (fill, shade, edge) =>
            {
                p.Disc(0, 0, R, H(edge));
                p.Disc(0, 0, R - O, H(shade));
                p.Fill((u, w) => Mathf.Sqrt((u + .07f) * (u + .07f) + (w - .08f) * (w - .08f)) - (R - O - .06f), H(fill), -1, -1, 1, 1);
            };
            Action<float, float, float, Color> shine = (x, y, s, c) => { p.Ellipse(x, y, .2f * s, .11f * s, 35, c); };
            Action<float, float, float, Color> eyesV = (dx, y, h, c) => { p.Capsule(-dx, y - h, -dx, y + h, .045f, c); p.Capsule(dx, y - h, dx, y + h, .045f, c); };
            Action<float, float, Color> smile = (y, r, c) => p.Arc(0, y + r, r, 200, 340, .04f, c);
            switch (kind)
            {
                case 0: // blueberry
                    body("#3E8FE6", "#2E74C9", "#1C5AA8");
                    p.Disc(0, .55f, .2f, H("#1C5AA8")); p.Disc(0, .55f, .12f, H("#2A6BBE"));
                    shine(-.4f, .35f, 1, new Color(1, 1, 1, .45f));
                    p.Disc(-.22f, .02f, .065f, H("#0E3A72")); p.Disc(.22f, .02f, .065f, H("#0E3A72"));
                    smile(-.12f, .13f, H("#0E3A72"));
                    break;
                case 1: // strawberry
                    p.Ellipse(0, -.04f, R, R * .98f, 0, H("#C3281A"));
                    p.Ellipse(0, -.04f, R - O, R * .98f - O, 0, H("#F04A2E"));
                    p.Fill((u, w) => Mathf.Sqrt((u - .1f) * (u - .1f) + (w + .12f) * (w + .12f)) - .62f, H("#FF5A38"), -1, -1, 1, 1, (u, w) => u * u + (w + .04f) * (w + .04f) < (R - O) * (R - O));
                    for (int i = 0; i < 9; i++) { float a = i * 2.4f, rr = .35f + .25f * (i % 3) / 2f; p.Ellipse(Mathf.Cos(a) * rr, -.2f + Mathf.Sin(a) * rr * .7f, .035f, .06f, a * 30, H("#FFB48A")); }
                    p.Leaf(-.32f, .62f, .26f, .11f, 20, H("#8DCB2F"), H("#4E9A1E")); p.Leaf(.32f, .62f, .26f, .11f, -20, H("#8DCB2F"), H("#4E9A1E"));
                    p.Leaf(0, .66f, .3f, .12f, 0, H("#9AD63A"), H("#4E9A1E"));
                    p.Capsule(0, .66f, .06f, .92f, .045f, H("#4E9A1E"));
                    eyesV(.25f, .08f, .07f, H("#5B1A12")); smile(-.04f, .12f, H("#5B1A12"));
                    break;
                case 2: // raspberry: clustered drupelets
                {
                    float[] cx = { 0, -.42f, .42f, -.24f, .24f, 0, -.5f, .5f, -.22f, .22f }, cy = { .02f, .1f, .1f, -.38f, -.38f, -.58f, -.2f, -.2f, .38f, .38f };
                    for (int i = 0; i < cx.Length; i++) p.Disc(cx[i], cy[i], .34f, H("#B2103F"));
                    for (int i = 0; i < cx.Length; i++) p.Disc(cx[i], cy[i], .28f, H("#E2245C"));
                    for (int i = 0; i < cx.Length; i++) p.Disc(cx[i] - .05f, cy[i] + .06f, .12f, new Color(1, .45f, .6f, .45f));
                    p.Leaf(-.3f, .66f, .26f, .1f, 25, H("#93D62F"), H("#4E9A1E")); p.Leaf(.3f, .66f, .26f, .1f, -25, H("#93D62F"), H("#4E9A1E"));
                    p.Capsule(0, .62f, -.04f, .92f, .045f, H("#4E9A1E"));
                    Color ink = H("#6A0A28");
                    p.Arc(-.25f, -.02f, .11f, 20, 160, .035f, ink); p.Arc(.25f, -.02f, .11f, 20, 160, .035f, ink);
                    smile(-.2f, .14f, ink);
                    break;
                }
                case 3: // peach
                    body("#FF9C7E", "#F2836A", "#F05A48");
                    p.Disc(-.22f, .05f, .5f, new Color(1, .76f, .64f, .6f));
                    p.Arc(.55f, .25f, .62f, 150, 215, .035f, H("#F07A62"));
                    p.Capsule(.02f, .7f, .1f, .98f, .05f, H("#B9652E"));
                    p.Leaf(.32f, .86f, .2f, .09f, 20, H("#6FC03A"), H("#3E8A22"));
                    shine(-.38f, .42f, .9f, new Color(1, 1, 1, .45f));
                    eyesV(.28f, .05f, .08f, H("#A3302A")); smile(-.1f, .12f, H("#A3302A"));
                    break;
                case 4: // lemon with nubs
                    p.Ellipse(.66f, .5f, .14f, .1f, 40, H("#EFA516")); p.Ellipse(-.68f, -.48f, .14f, .1f, 40, H("#EFA516"));
                    p.Ellipse(0, 0, R, R * .93f, 40, H("#EFA516"));
                    p.Ellipse(.66f, .5f, .08f, .05f, 40, H("#FFE235")); p.Ellipse(-.68f, -.48f, .08f, .05f, 40, H("#FFE235"));
                    p.Ellipse(0, 0, R - O, R * .93f - O, 40, H("#FFE235"));
                    for (int i = 0; i < 8; i++) { float a = i * 2.39f; p.Disc(.28f + Mathf.Cos(a) * .2f * (1 + i % 2), -.3f + Mathf.Sin(a) * .14f * (1 + i % 2), .035f + .015f * (i % 3), H("#F5C02A")); }
                    shine(-.36f, .4f, 1, new Color(1, 1, 1, .5f));
                    p.Arc(-.25f, .08f, .1f, 20, 160, .035f, H("#C4580E")); p.Arc(.25f, .08f, .1f, 20, 160, .035f, H("#C4580E"));
                    p.Fill((u, w) => Mathf.Sqrt(u * u + (w + .08f) * (w + .08f)) - .11f, H("#C4580E"), -.2f, -.25f, .2f, 0, (u, w) => w < -.08f);
                    p.Fill((u, w) => Mathf.Max(Mathf.Abs(u) - .04f, Mathf.Abs(w + .12f) - .035f), Color.white, -.1f, -.2f, .1f, 0);
                    break;
                case 5: // plum
                    body("#B33C6C", "#93295A", "#6C2242");
                    p.Capsule(0, .72f, -.05f, .95f, .05f, H("#B9652E"));
                    shine(-.42f, .38f, 1, new Color(1, 1, 1, .35f));
                    Color pk = H("#3A0E1E");
                    p.Capsule(-.36f, .05f, -.2f, .0f, .04f, pk); p.Capsule(-.2f, .0f, -.2f, -.1f, .04f, pk);   // wink "7"
                    p.Capsule(.28f, .14f, .32f, .04f, .04f, pk);
                    p.Arc(.08f, -.06f, .16f, 210, 320, .04f, pk);
                    break;
                case 6: // orange
                    body("#FF8C00", "#F07300", "#D04A00");
                    p.Arc(0, .74f, .08f, 200, 340, .03f, H("#C25000"));
                    for (int i = 0; i < 7; i++) p.Disc(.25f + (i % 3) * .14f, -.3f - (i / 3) * .12f, .035f, H("#F27A00"));
                    shine(-.4f, .38f, 1, new Color(1, 1, 1, .4f));
                    eyesV(.3f, .02f, .08f, H("#7A2A00")); smile(-.12f, .14f, H("#7A2A00"));
                    break;
                case 7: // apple
                    body("#F43C2C", "#D52A1C", "#9E1610");
                    p.Capsule(-.02f, .62f, -.12f, .95f, .05f, H("#7A3A20"));
                    p.Leaf(.22f, .82f, .2f, .09f, 25, H("#77C23A"), H("#3E8A22"));
                    shine(-.42f, .35f, 1, new Color(1, 1, 1, .45f));
                    p.Disc(-.27f, .03f, .085f, H("#5A0E0A")); p.Disc(.27f, .03f, .085f, H("#5A0E0A"));
                    smile(-.12f, .14f, H("#5A0E0A"));
                    break;
                case 8: // pineapple
                    body("#FFD80A", "#F7C400", "#E99A00");
                    for (int i = -4; i <= 4; i++)
                    {
                        float o = i * .22f;
                        p.Fill((u, w) => Mathf.Abs((u - w) * .7071f - o) - .015f, H("#F2B000"), -1, -1, 1, 1, (u, w) => u * u + w * w < (R - O) * (R - O));
                        p.Fill((u, w) => Mathf.Abs((u + w) * .7071f - o) - .015f, H("#F2B000"), -1, -1, 1, 1, (u, w) => u * u + w * w < (R - O) * (R - O));
                    }
                    p.Leaf(-.24f, .78f, .2f, .08f, 140, H("#6CBF34"), H("#3E8A22")); p.Leaf(.24f, .78f, .2f, .08f, 40, H("#6CBF34"), H("#3E8A22"));
                    p.Leaf(-.1f, .8f, .2f, .09f, 110, H("#7AD03A"), H("#3E8A22")); p.Leaf(.1f, .8f, .2f, .09f, 70, H("#7AD03A"), H("#3E8A22"));
                    eyesV(.28f, .0f, .08f, H("#6A3A00")); smile(-.14f, .14f, H("#6A3A00"));
                    break;
                case 9: // melon: net and stem
                    body("#BAD500", "#A5C000", "#86A000");
                    for (int i = 0; i < 6; i++)
                    {
                        float a = i * 1.05f;
                        p.Arc(Mathf.Cos(a) * .9f, Mathf.Sin(a) * .9f, .7f, a * Mathf.Rad2Deg + 140, a * Mathf.Rad2Deg + 220, .022f, H("#D9EC6E"));
                    }
                    p.Capsule(0, .72f, 0, .96f, .045f, H("#7E9A00")); p.Capsule(-.1f, .96f, .1f, .96f, .04f, H("#7E9A00"));
                    p.Disc(-.3f, .02f, .09f, H("#3C4A00")); p.Disc(.3f, .02f, .09f, H("#3C4A00"));
                    p.Arc(-.07f, -.12f, .07f, 200, 360, .035f, H("#3C4A00")); p.Arc(.07f, -.12f, .07f, 180, 340, .035f, H("#3C4A00"));
                    break;
                default: // watermelon
                    body("#0FB51E", "#079A14", "#04630A");
                    for (int i = -3; i <= 3; i++)
                    {
                        float o = i * .26f;
                        p.Fill((u, w) => Mathf.Abs(u - o - .08f * Mathf.Sin(w * 9 + i)) - .05f, H("#037A0B"), -1, -1, 1, 1, (u, w) => u * u + w * w < (R - O) * (R - O));
                    }
                    Color wi = H("#062E08");
                    p.Capsule(-.42f, .1f, -.3f, .24f, .05f, wi); p.Capsule(-.3f, .24f, -.18f, .1f, .05f, wi);
                    p.Capsule(.18f, .1f, .3f, .24f, .05f, wi); p.Capsule(.3f, .24f, .42f, .1f, .05f, wi);
                    p.Arc(0, .12f, .36f, 215, 325, .06f, wi);
                    break;
            }
        }
    }
}
