using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketArcade
{
    // Flat quads with per-quad colours (perspective wall/floor stripes, arrows).
    public sealed class DartsQuadGraphic : MaskableGraphic
    {
        public readonly List<Vector2> Corners = new List<Vector2>();
        public readonly List<Color32> Tints = new List<Color32>();

        // Page coordinates (x right, y down from the top-left of the rect).
        public void AddQuad(Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color tint)
        {
            Corners.Add(new Vector2(a.x, -a.y)); Corners.Add(new Vector2(b.x, -b.y));
            Corners.Add(new Vector2(c.x, -c.y)); Corners.Add(new Vector2(d.x, -d.y));
            Tints.Add(tint);
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            for (int q = 0; q < Tints.Count; q++)
            {
                int start = vh.currentVertCount;
                for (int i = 0; i < 4; i++) vh.AddVert(Corners[q * 4 + i], Tints[q], Vector2.zero);
                vh.AddTriangle(start, start + 1, start + 2); vh.AddTriangle(start, start + 2, start + 3);
            }
        }
    }

    // Darts (105_DARTS) rebuilt from the original APK prefab (no recording
    // exists). Evidence sheet: UIReview/apk-ui-analysis-20261126/105_DARTS.md.
    // [D] Scene: perspective camera looking at a striped blue wall (#38627E,
    //   2-px Stripes texture tiled 40x, point filtered: 100 % / 92 % bands
    //   9.375 world units wide) with a #71331F skirting board and a striped
    //   #AA5A41 floor; flat sprite dartboard 370 units away (y +25) with the
    //   decoded slice colours (black / cream singles, red #EB3D45 / green
    //   #0D9739 rings, white bull, red #E72D24 bullseye, black bull frame and
    //   number ring, white numbers), #00000033 board shadow offset down-right.
    //   World-space canvas: horizontal slider under the board, vertical slider
    //   right of it (#372E37 bars, white bull mark, white knob, black lock
    //   marker, #FFFFFF55 when disabled), magnifier button bottom-left,
    //   "BOTS TURN" text over a dark gradient, AimHelper reticle (#446DA8 @ 82 %),
    //   hint labels "1X/2X/3X POINTS", "25/50 POINTS" with arrows, highlight
    //   colour #FFBF2F, invalid score colour #808080, dart rear view (white
    //   body, coloured flights #CC0003, black outline), dart spawn y -17.5 /
    //   bot spawn y +25.07 at depth 140, throw 0.5 s, 1.5 s after a throw,
    //   aiming FOV 35 / throw FOV 45, focus distance 150, one dart per turn.
    // [I] camera follow approximated by a 2D zoom of the scene layer; slider
    //   sweep shape; what the magnifier toggles (here: the hint labels and the
    //   five highlighted regions named by _detailedModeHighlightedColliders);
    //   checkout highlight; score popup wording; particle look; bot timing
    //   between its two slider stops; blue dart colour.
    public sealed partial class PocketArcadeApp
    {
        private DartsRefMatch _dartsRef;
        private DartsView _dartsView;

        private static readonly Color DartsWall = new Color32(62, 44, 36, 255);          // WallMaterial (0.220, 0.384, 0.494)
        private static readonly Color DartsFloor = new Color32(84, 58, 42, 255);         // FloorMaterial (0.667, 0.353, 0.255)
        private static readonly Color DartsBaseboard = new Color32(36, 26, 22, 255);     // BaseboardMaterial (0.443, 0.200, 0.122)
        private static readonly Color DartsBlack = new Color32(30, 22, 25, 255);
        private static readonly Color DartsCream = new Color32(234, 223, 196, 255);       // #FDF7E8
        private static readonly Color DartsRedRing = new Color32(179, 69, 89, 255);       // #EB3D45
        private static readonly Color DartsGreenRing = new Color32(79, 155, 124, 255);     // #0D9739
        private static readonly Color DartsBullseye = new Color32(179, 69, 89, 255);      // #E72D24
        private static readonly Color DartsHighlight = new Color32(255, 191, 47, 255);    // #FFBF2F
        private static readonly Color DartsInvalid = new Color32(128, 128, 128, 255);     // #808080
        private static readonly Color DartsSliderBar = new Color32(42, 35, 38, 255);      // #372E37
        private static readonly Color DartsAim = new Color32(68, 109, 168, 210);          // #446DA8D2
        private static readonly Color DartsHintOutline = new Color32(56, 64, 118, 255);   // #384076
        private static readonly Color DartsRedDart = new Color32(104, 18, 40, 255);         // DartColorMaterial, darkened so it stays visible on the red zones
        private static readonly Color DartsBlueDart = new Color32(74, 127, 181, 255);      // [I]

        // Camera geometry: page px per world unit at depth z is DartsFocal / z
        // (vertical FOV 35 on a 9:19.5 screen 720 px wide).
        private const float DartsFocal = 2475.3f;
        private const float DartsBoardDepth = 370, DartsWallDepth = 377.3f, DartsBoardY = 25, DartsBoardRadius = 27.755f;
        private const float DartsSpawnDepth = 140, DartsSpawnY = -17.5f, DartsBotSpawnY = 25.07f;
        private const float DartsSpan = 8.5f;              // dart rear-view span in world units (~150 px at the spawn)
        private const float DartsSliderSpeed = 2.0f;       // [D] _slidersSpeed (slider units per second)
        private const float DartsThrowTime = .5f, DartsAfterThrow = 1.5f, DartsBotDelay = 1.0f;
        private const float DartsZoom = 1.88f;             // (370 tan 17.5) / (150 tan 22.5)
        private const string DartsModeKey = "darts.v2.mode";
        private static Sprite _dartsBoardSprite;
        private static readonly Dictionary<string, Sprite> DartsOverlays = new Dictionary<string, Sprite>();

        private sealed class DartsSlider
        {
            public RectTransform Root, Knob, Lock;
            public CanvasGroup Group;
            public Image Flash;
            public bool Vertical;
            public float Length;
        }

        private sealed class DartsView
        {
            public int Session;
            public RectTransform Page, World, Effects, Hints;
            public DartsSlider H, V;
            public RectTransform Reticle, ReadyDart, StuckDart, BotsTurn, Zoom, Highlight;
            public Text[] Scores;
            public int Phase;                 // 0 idle, 1 aim horizontal, 2 aim vertical, 3 busy
            public float HValue, VValue, Clock;
            public bool Detail;
            public float Cy;
        }

        // For the lead: PLAY VS. BOT / PLAY VS. FRIEND on the setup screen.
        private void SetReferenceDartsMode(bool vsBot) { SaveStore.SetInt(DartsModeKey, vsBot ? 1 : 0); }

        private static string DartsKey(int tier, bool vsBot) { return vsBot ? "darts.v2.bot." + tier : "darts.v2.friend"; }

        private static int DartsSeed() { return SaveStore.UsesIsolatedTestStorage ? 12345 : Environment.TickCount; }

        private DartsRefMatch DartsLoad(int tier, bool vsBot)
        {
            DartsRefMatch m = null;
            if (_dartsRef != null && _dartsRef.Tier == tier && _dartsRef.VsBot == vsBot) m = _dartsRef;
            else
            {
                try
                {
                    var save = SaveStore.Load<DartsRefSave>(DartsKey(tier, vsBot));
                    if (save != null) m = DartsRefMatch.FromSave(save);
                }
                catch (ArgumentException) { m = null; }
                if (m != null && m.VsBot != vsBot) m = null;
            }
            if (m == null) m = DartsRefMatch.New(tier, vsBot, 0, DartsSeed());
            // A finished match was already presented; the next visit starts a new one.
            if (m.Over) { m.CountResult(); m = m.Rematch(); }
            _dartsRef = m;
            DartsStore();
            return m;
        }

        private void DartsStore()
        {
            if (_dartsRef == null) return;
            SaveStore.Write(DartsKey(_dartsRef.Tier, _dartsRef.VsBot), _dartsRef.ToSave());
        }

        // ---- geometry ----

        private Vector2 DartsProject(DartsView view, float x, float y, float z)
        {
            return new Vector2(360 + x * DartsFocal / z, view.Cy - y * DartsFocal / z);
        }

        private Vector2 DartsBoardCentre(DartsView view) { return DartsProject(view, 0, DartsBoardY, DartsBoardDepth); }
        private static float DartsBoardPx { get { return DartsBoardRadius * DartsFocal / DartsBoardDepth; } }

        private Vector2 DartsBoardPoint(DartsView view, double bx, double by)
        {
            var c = DartsBoardCentre(view);
            return new Vector2(c.x + (float)bx * DartsBoardPx, c.y - (float)by * DartsBoardPx);
        }

        private static RectTransform DartsNode(Transform parent, string name, Sprite sprite, Color tint, float cx, float cy, float w, float h)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.transform.SetParent(parent, false);
            var image = go.GetComponent<Image>(); image.sprite = sprite; image.color = tint; image.raycastTarget = false;
            var rect = (RectTransform)go.transform;
            rect.anchorMin = rect.anchorMax = new Vector2(0, 1); rect.pivot = new Vector2(.5f, .5f);
            rect.anchoredPosition = new Vector2(cx, -cy); rect.sizeDelta = new Vector2(w, h);
            return rect;
        }

        private static RectTransform DartsChild(Transform parent, Sprite sprite, Color tint, float dx, float dy, float w, float h, float angle, float radius)
        {
            var go = new GameObject("Part", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.transform.SetParent(parent, false);
            var image = go.GetComponent<Image>(); image.raycastTarget = false;
            var rect = (RectTransform)go.transform;
            rect.anchorMin = rect.anchorMax = new Vector2(.5f, .5f); rect.pivot = new Vector2(.5f, .5f);
            rect.anchoredPosition = new Vector2(dx, -dy); rect.sizeDelta = new Vector2(w, h);
            rect.localRotation = Quaternion.Euler(0, 0, angle);
            if (radius > 0) ReviewPlate(rect, tint, radius);
            else { image.sprite = sprite; image.color = tint; }
            return rect;
        }

        // ---- screen ----

        private void ShowReferenceDarts()
        {
            int session = ++_screenSession;
            const string id = "105_DARTS";
            const string prefix = "Darts";
            bool vsBot = SaveStore.GetInt(DartsModeKey, 1) != 0;
            int tier = Mathf.Clamp(ReferenceDifficultyFor(id), 0, DartsRefMatch.Tiers - 1);
            var m = DartsLoad(tier, vsBot);
            string tierName = SortDifficultyNames[tier];

            var page = ReviewPage(PaperPage, "Reference.Darts");
            ArcPaperPage(page);
            _versusBlendTokens.Clear();
            var view = new DartsView { Session = session, Page = page, Cy = ReviewHeight / 2 };
            _dartsView = view;

            // Scene layer (zoomed while a dart flies).
            view.World = VersusLayer(page, prefix + ".World");
            DartsBuildScene(view);
            DartsBuildScenery(view);
            DartsBuildBoard(view);
            view.Effects = VersusLayer(view.World, prefix + ".Effects");
            view.Hints = VersusLayer(view.World, prefix + ".Hints");
            DartsBuildHints(view);
            view.Hints.gameObject.SetActive(false);

            // Reticle (AimHelper) above the board.
            view.Reticle = DartsNode(view.World, prefix + ".Reticle", ReviewDisc(), DartsAim, 0, 0, 30, 30);
            var ring = Art.ReferenceIcon("Ring");
            if (ring != null) { var r = DartsChild(view.Reticle, ring, DartsAim, 0, 0, 30, 30, 0, 0); r.name = "Ring"; }
            view.Reticle.gameObject.SetActive(false);

            // Whole-screen tap (APK TouchArea) under the HUD buttons.
            var tap = ReviewButton(page, prefix + ".Tap", "", new Color(1, 1, 1, 0), () => DartsTap(view), 0, 0, 720, ReviewHeight);
            tap.transition = Selectable.Transition.None;

            float cy = view.Cy;
            view.H = DartsMakeSlider(page, prefix + ".SliderH", 360, cy + 26.8f * DartsFocal / DartsBoardDepth, false);
            var bc = DartsBoardCentre(view);
            view.V = DartsMakeSlider(page, prefix + ".SliderV", 360 + 40.8f * DartsFocal / DartsBoardDepth, bc.y, true);

            // "BOTS TURN" over a dark gradient (APK BotsTurnText, canvas y -323.4).
            float botsY = cy + 51.7f * DartsFocal / DartsBoardDepth;
            view.BotsTurn = VersusLayer(page, prefix + ".BotsTurn");
            var gradientSprite = Art.ReferenceIcon("GradienteBiancoVerticale1");
            var band = DartsNode(view.BotsTurn, "Gradient", gradientSprite != null ? gradientSprite : VersusGradient(), new Color(0, 0, 0, .53f), 360, botsY + 30, 760, 287);
            band.localRotation = Quaternion.Euler(0, 0, 180);
            var botsText = ReviewText(view.BotsTurn, Loc.T("BOTS TURN"), 0, botsY - 40, 720, 80, 50, Color.white);
            botsText.alignment = TextAnchor.MiddleCenter; botsText.raycastTarget = false;
            view.BotsTurn.gameObject.SetActive(false);

            // Magnifier (APK MagnifyingButton, bottom-left of the sliders).
            view.Zoom = DartsMagnifier(page, prefix + ".Zoom", 360 - 36.9f * DartsFocal / DartsBoardDepth, cy + 48.8f * DartsFocal / DartsBoardDepth, 80, () =>
            {
                view.Detail = !view.Detail;
                DartsRefreshHints(view);
                Debug.Log("ReferenceDarts detail=" + (view.Detail ? "on" : "off"));
            });

            // Header: Back + Restart and the score bar against the bot; the
            // APK PvP layout (score bottom-left, exit top-right) between friends.
            _back = () => BackToLobby(id);
            if (vsBot)
            {
                var headerBand = Panel(page, PaperPage); headerBand.name = "Darts.HeaderBand";
                Place(headerBand, 0, 0, 720, 208); headerBand.GetComponent<Image>().raycastTarget = false;
                ArcBack(page, prefix + ".Back", () => BackToLobby(id));
                ArcRestart(page, prefix + ".Restart", () =>
                {
                    if (view.Phase == 3 || _dartsRef.Over) return;
                    VersusConfirm(prefix, "Restart game?", "You will lose all your progress!", () =>
                    {
                        var old = _dartsRef;
                        var fresh = DartsRefMatch.New(old.Tier, old.VsBot, old.First, DartsSeed());
                        fresh.Wins = new[] { old.Wins[0], old.Wins[1] };
                        _dartsRef = fresh; DartsStore();
                        ShowReferenceDarts();
                        AnalyticsRestart(id);
                    });
                });
                view.Scores = ArcVersusBar(page, tierName, m.Remaining[0], m.Remaining[1], "YOU", "BOT");
            }
            else view.Scores = VersusFriendHud(page, prefix, 2, 0, m.Remaining[0], m.Remaining[1], () => BackToLobby(id));

            // The last dart thrown stays on the board (max one dart on the board).
            if (m.HasLast) view.StuckDart = DartsStick(view, m.LastPlayer, m.LastX, m.LastY);

            StartCoroutine(DartsAimLoop(view));
            DartsLog(view, "open");
            if (MotionInstant) DartsStartTurn(view);
            else VersusAfter(session, .4f, () => DartsStartTurn(view));
        }

        private void DartsLog(DartsView view, string what)
        {
            var m = _dartsRef;
            string turn = m.Over ? "over" : m.VsBot ? (m.Current == 0 ? "you" : "bot") : (m.Current == 0 ? "red" : "blue");
            string phase = view.Phase == 1 ? "aimH" : view.Phase == 2 ? "aimV" : view.Phase == 3 ? "busy" : "idle";
            Debug.Log("ReferenceDarts " + what + " tier=" + SortDifficultyNames[m.Tier] + " mode=" + (m.VsBot ? "bot" : "friend")
                + " you=" + m.Remaining[0] + " bot=" + m.Remaining[1] + " turn=" + turn + " phase=" + phase + " throws=" + m.Throws
                + " last=" + (m.HasLast ? m.LastPoints + (m.LastBust ? "(bust)" : "") : "-") + " winner=" + m.Winner + " wins=" + m.Wins[0] + "-" + m.Wins[1]);
        }

        // ---- scene drawing ----

        private void DartsBuildScene(DartsView view)
        {
            float cy = view.Cy, h = ReviewHeight;
            var quads = new GameObject("Darts.Scene", typeof(RectTransform), typeof(CanvasRenderer), typeof(DartsQuadGraphic)).GetComponent<DartsQuadGraphic>();
            quads.transform.SetParent(view.World, false); quads.raycastTarget = false;
            Place(quads.rectTransform, 0, 0, 720, h);
            float wallK = DartsFocal / DartsWallDepth;
            float junction = cy + 79.25f * wallK;                 // floor meets the wall (y -79.25)
            float skirtTop = cy + 66.75f * DartsFocal / 376.98f;  // skirting board top (y -66.75)
            float top = -900, bottom = h + 900;
            Color dark = DartsWall * .918f; dark.a = 1;
            // Wall bands (every other 9.375-unit stripe darker).
            for (int i = -60; i < 60; i++)
            {
                if ((i & 1) == 0) continue;
                float x0 = 360 + i * 9.375f * wallK, x1 = 360 + (i + 1) * 9.375f * wallK;
                quads.AddQuad(new Vector2(x0, top), new Vector2(x1, top), new Vector2(x1, junction), new Vector2(x0, junction), dark);
            }
            // Floor: full colour, then darker bands converging to the vanishing point.
            quads.AddQuad(new Vector2(-1200, junction), new Vector2(1920, junction), new Vector2(1920, bottom), new Vector2(-1200, bottom), DartsFloor);
            Color floorDark = DartsFloor * .918f; floorDark.a = 1;
            float depthBottom = 79.25f * DartsFocal / Mathf.Max(1, bottom - cy);
            for (int i = -80; i < 80; i++)
            {
                if ((i & 1) == 0) continue;
                float xw0 = i * 9.375f, xw1 = (i + 1) * 9.375f;
                quads.AddQuad(new Vector2(360 + xw0 * wallK, junction), new Vector2(360 + xw1 * wallK, junction),
                    new Vector2(360 + xw1 * DartsFocal / depthBottom, bottom), new Vector2(360 + xw0 * DartsFocal / depthBottom, bottom), floorDark);
            }
            // Skirting board and its shadow (#000000 @ 12 %).
            quads.AddQuad(new Vector2(-1200, skirtTop), new Vector2(1920, skirtTop), new Vector2(1920, junction), new Vector2(-1200, junction), DartsBaseboard);
            float shadowTop = cy + 76.25f * wallK;
            quads.AddQuad(new Vector2(-1200, shadowTop), new Vector2(1920, shadowTop), new Vector2(1920, junction), new Vector2(-1200, junction), new Color(0, 0, 0, .118f));
            quads.SetVerticesDirty();
        }

        // Brick wall with lamps (its floor line, at 1190 of 1612, meets the scene's) and the wooden
        // surround behind the board. Pictures only; without them the plain scene and a light remain.
        private void DartsBuildScenery(DartsView view)
        {
            float junction = view.Cy + 79.25f * DartsFocal / DartsWallDepth;
            // Dark wooden planks on the wall, a soft pool of light and a dark halo behind the board.
            ArcLayer(view.World, "Darts.WallBase", null, DartsWall, -400, -900, 1520, junction + 900, false).rectTransform.SetAsFirstSibling();
            ArcLayer(view.World, "Darts.Planks", ArcPlankGrainSprite(), new Color(1, 1, 1, .9f), 0, 0, 720, junction, true);
            for (int i = 1; i < 8; i++) ArcLayer(view.World, "Darts.Plank." + i, null, new Color(0, 0, 0, .35f), i * 90 - 1.5f, 0, 3, junction, false);
            var c = DartsBoardCentre(view);
            GrapeGlow(view.World, c.x - 380, c.y - 380, 760, 760, new Color(0, 0, 0, .45f));
        }

        private void DartsBuildBoard(DartsView view)
        {
            var c = DartsBoardCentre(view);
            float r = DartsBoardPx, outer = (float)DartsRefBoard.NumberRing * r;
            // Shadow: Cerchio_1024 #00000033, 3.6 % larger, 1.5 units down-right.
            float shadowOffset = 1.5f * DartsFocal / DartsBoardDepth;
            DartsNode(view.World, "Darts.BoardShadow", ReviewDisc(), new Color(0, 0, 0, .2f), c.x + shadowOffset, c.y + shadowOffset, outer * 2 * 1.0357f, outer * 2 * 1.0357f);
            DartsNode(view.World, "Darts.BoardRim", ReviewDisc(), new Color32(42, 35, 38, 255), c.x, c.y, outer * 2 * 1.035f, outer * 2 * 1.035f);
            DartsNode(view.World, "Darts.Board", DartsBoardSprite(), Color.white, c.x, c.y, outer * 2, outer * 2);
            view.Highlight = DartsNode(view.World, "Darts.Checkout", null, new Color(1, 1, 1, 0), c.x, c.y, outer * 2, outer * 2);
            view.Highlight.gameObject.SetActive(false);
            for (int i = 0; i < 20; i++)
            {
                double a = DartsRefBoard.AngleOf(i) * Math.PI / 180;
                float nx = c.x + (float)(Math.Sin(a) * DartsRefBoard.NumberRadius) * r, ny = c.y - (float)(Math.Cos(a) * DartsRefBoard.NumberRadius) * r;
                var number = ReviewText(view.World, DartsRefBoard.Clockwise[i].ToString(), nx - 40, ny - 26, 80, 52, Mathf.RoundToInt(r * .2f), DartsCream);
                number.alignment = TextAnchor.MiddleCenter; number.raycastTarget = false; number.name = "Darts.Number." + DartsRefBoard.Clockwise[i];
            }
        }

        // Independently drawn board from the decoded geometry (white numbers are text).
        private static Sprite DartsBoardSprite()
        {
            if (_dartsBoardSprite != null) return _dartsBoardSprite;
            const int size = 640;
            var pixels = new Color32[size * size];
            double extent = DartsRefBoard.NumberRing, step = 2 * extent / size;
            for (int py = 0; py < size; py++)
                for (int px = 0; px < size; px++)
                {
                    float rr = 0, gg = 0, bb = 0, aa = 0;
                    for (int s = 0; s < 4; s++)
                    {
                        double x = -extent + (px + .25 + .5 * (s & 1)) * step, y = -extent + (py + .25 + .5 * (s >> 1)) * step;
                        Color col; bool inside = DartsColourAt(x, y, out col);
                        if (!inside) continue;
                        rr += col.r; gg += col.g; bb += col.b; aa += 1;
                    }
                    if (aa <= 0) { pixels[py * size + px] = new Color32(0, 0, 0, 0); continue; }
                    pixels[py * size + px] = new Color32((byte)(255 * rr / aa), (byte)(255 * gg / aa), (byte)(255 * bb / aa), (byte)(255 * aa / 4));
                }
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.name = "Independent darts board"; texture.wrapMode = TextureWrapMode.Clamp; texture.filterMode = FilterMode.Bilinear;
            texture.SetPixels32(pixels); texture.Apply(false, true);
            return _dartsBoardSprite = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(.5f, .5f), 100);
        }

        private static bool DartsColourAt(double x, double y, out Color col)
        {
            double r = Math.Sqrt(x * x + y * y);
            col = DartsBlack;
            if (r > DartsRefBoard.NumberRing) return false;
            var hit = DartsRefBoard.Score(x, y);
            if (hit.Region == DartsRefBoard.RegionBullseye) { col = DartsBullseye; return true; }
            if (hit.Region == DartsRefBoard.RegionBull) { col = DartsGreenRing; return true; }
            if (r <= DartsRefBoard.FrameRadius || hit.Region == DartsRefBoard.RegionNumberRing) { col = DartsBlack; return true; }
            bool even = (hit.SectorIndex & 1) == 0;
            if (hit.Region == DartsRefBoard.RegionTreble || hit.Region == DartsRefBoard.RegionDouble) col = even ? DartsRedRing : DartsGreenRing;
            else col = even ? DartsBlack : DartsCream;
            return true;
        }

        // White mask of the given regions ({region, sectorIndex}) on the board frame.
        private static Sprite DartsOverlay(List<int[]> regions)
        {
            var keys = new List<string>();
            foreach (var g in regions) keys.Add(g[0] + ":" + g[1]);
            keys.Sort();
            string key = string.Join(",", keys.ToArray());
            Sprite cached;
            if (DartsOverlays.TryGetValue(key, out cached)) return cached;
            const int size = 320;
            var pixels = new Color32[size * size];
            double extent = DartsRefBoard.NumberRing, step = 2 * extent / size;
            for (int py = 0; py < size; py++)
                for (int px = 0; px < size; px++)
                {
                    int count = 0;
                    for (int s = 0; s < 4; s++)
                    {
                        double x = -extent + (px + .25 + .5 * (s & 1)) * step, y = -extent + (py + .25 + .5 * (s >> 1)) * step;
                        var hit = DartsRefBoard.Score(x, y);
                        double r = Math.Sqrt(x * x + y * y);
                        foreach (var g in regions)
                            if (g[0] == hit.Region && (g[1] < 0 || g[1] == hit.SectorIndex) && (hit.Region != DartsRefBoard.RegionInnerSingle || r > DartsRefBoard.FrameRadius)) { count++; break; }
                    }
                    pixels[py * size + px] = new Color32(255, 255, 255, (byte)(255 * count / 4));
                }
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.name = "Darts region mask"; texture.wrapMode = TextureWrapMode.Clamp; texture.filterMode = FilterMode.Bilinear;
            texture.SetPixels32(pixels); texture.Apply(false, true);
            var sprite = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(.5f, .5f), 100);
            DartsOverlays[key] = sprite;
            return sprite;
        }

        // Rear view of the dart (APK DartOG: crossed flights in the player
        // colour with black outlines, ringed shaft, black tip).
        private RectTransform DartsMakeDart(Transform parent, string name, Color tint, float cx, float cy, float span)
        {
            var root = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            root.SetParent(parent, false);
            root.anchorMin = root.anchorMax = new Vector2(0, 1); root.pivot = new Vector2(.5f, .5f);
            root.anchoredPosition = new Vector2(cx, -cy); root.sizeDelta = new Vector2(100, 100);
            float k = 100;
            foreach (float angle in new[] { 45f, -45f })
            {
                DartsChild(root, null, DartsBlack, 0, 0, .2f * k, 1.02f * k, angle, .1f * k);
                DartsChild(root, null, tint, 0, 0, .12f * k, .94f * k, angle, .06f * k);
                DartsChild(root, null, new Color(1, 1, 1, .35f), 0, 0, .035f * k, .8f * k, angle, .017f * k);
            }
            var disc = ReviewDisc();
            DartsChild(root, disc, DartsBlack, 0, 0, .36f * k, .36f * k, 0, 0);
            DartsChild(root, disc, tint, 0, 0, .29f * k, .29f * k, 0, 0);
            DartsChild(root, disc, DartsBlack, 0, 0, .22f * k, .22f * k, 0, 0);
            DartsChild(root, disc, Color.white, 0, 0, .16f * k, .16f * k, 0, 0);
            DartsChild(root, disc, DartsBlack, 0, 0, .08f * k, .08f * k, 0, 0);
            float scale = span / k;
            root.localScale = new Vector3(scale, scale, 1);
            return root;
        }

        private RectTransform DartsStick(DartsView view, int player, double bx, double by)
        {
            var p = DartsBoardPoint(view, bx, by);
            float span = DartsSpan * DartsFocal / DartsBoardDepth;
            var holder = new GameObject("Darts.Stuck", typeof(RectTransform)).GetComponent<RectTransform>();
            holder.SetParent(view.World, false); Place(holder, 0, 0, 720, ReviewHeight);
            holder.SetSiblingIndex(view.Effects.GetSiblingIndex());
            // Shadow cast down-right on the board (APK DartShadow, 45 degrees).
            var shadow = new GameObject("Darts.DartShadow", typeof(RectTransform), typeof(CanvasGroup)).GetComponent<RectTransform>();
            shadow.SetParent(holder, false);
            shadow.anchorMin = shadow.anchorMax = new Vector2(0, 1); shadow.pivot = new Vector2(.5f, .5f);
            shadow.anchoredPosition = new Vector2(p.x, -p.y); shadow.sizeDelta = new Vector2(10, 10);
            shadow.GetComponent<CanvasGroup>().alpha = .26f;
            var bar = DartsChild(shadow, null, DartsBlack, span * .62f, 0, span * 1.25f, span * .1f, 0, span * .05f);
            bar.name = "Body";
            DartsChild(shadow, null, DartsBlack, span * 1.3f, 0, span * .36f, span * .52f, 0, span * .08f);
            shadow.localRotation = Quaternion.Euler(0, 0, -45);
            DartsMakeDart(holder, "Darts.Dart", player == 0 ? DartsRedDart : DartsBlueDart, p.x, p.y, span);
            return holder;
        }

        private DartsSlider DartsMakeSlider(RectTransform page, string name, float cx, float cy, bool vertical)
        {
            float length = 57f * DartsFocal / DartsBoardDepth, thick = 3.756f * DartsFocal / DartsBoardDepth;
            var s = new DartsSlider { Vertical = vertical, Length = length };
            s.Root = new GameObject(name, typeof(RectTransform), typeof(CanvasGroup)).GetComponent<RectTransform>();
            s.Root.SetParent(page, false);
            s.Root.anchorMin = s.Root.anchorMax = new Vector2(0, 1); s.Root.pivot = new Vector2(.5f, .5f);
            s.Root.anchoredPosition = new Vector2(cx, -cy); s.Root.sizeDelta = new Vector2(length, thick);
            if (vertical) s.Root.localRotation = Quaternion.Euler(0, 0, 90);
            s.Group = s.Root.GetComponent<CanvasGroup>(); s.Group.blocksRaycasts = false;
            var bg = DartsChild(s.Root, null, DartsSliderBar, 0, 0, length, thick, 0, thick / 2); bg.name = "BG";
            var flash = DartsChild(s.Root, null, new Color(1, 1, 1, 0), 0, 0, length, thick, 0, thick / 2); flash.name = "PressEffect";
            s.Flash = flash.GetComponent<Image>();
            var bull = DartsChild(s.Root, null, Color.white, 0, 0, 4, thick, 0, 0); bull.name = "Bull";
            bull.GetComponent<Image>().sprite = null;
            float markW = 7.3f, markH = 7.38f * DartsFocal / DartsBoardDepth;
            s.Lock = DartsChild(s.Root, null, DartsBlack, 0, 0, markW, markH, 0, markW / 2); s.Lock.name = "HitPlace";
            s.Lock.gameObject.SetActive(false);
            s.Knob = DartsChild(s.Root, null, DartsHighlight, 0, 0, markW, markH, 0, markW / 2); s.Knob.name = "Knob";
            return s;
        }

        private static void DartsSetKnob(DartsSlider s, float value)
        {
            s.Knob.anchoredPosition = new Vector2(value * s.Length / 2, 0);
        }

        private static void DartsSetEnabled(DartsSlider s, bool enabled)
        {
            // Disabled: #FFFFFF55.
            s.Group.alpha = enabled ? 1 : .333f;
        }

        private RectTransform DartsMagnifier(RectTransform page, string name, float cx, float cy, float size, Action action)
        {
            var button = ReviewButton(page, name, "", Grape.PrimaryMid, action, cx - size / 2, cy - size / 2, size, size);
            button.image.sprite = ReviewDisc(); button.image.type = Image.Type.Simple;
            var ring = Art.ReferenceIcon("Ring");
            if (ring != null) DartsChild(button.transform, ring, new Color32(57, 64, 118, 255), 0, 0, size, size, 0, 0);
            // Lens up-left, handle down-right; white glyph with a #384076 outline.
            float g = size / 80f;
            DartsChild(button.transform, null, DartsHintOutline, 13 * g, 13 * g, 13 * g, 30 * g, 45, 6.5f * g);
            DartsChild(button.transform, ReviewDisc(), DartsHintOutline, -6 * g, -6 * g, 40 * g, 40 * g, 0, 0);
            DartsChild(button.transform, null, Color.white, 13 * g, 13 * g, 6.5f * g, 24 * g, 45, 3.25f * g);
            var lensSprite = Art.ReferenceIcon("BordoCircle");
            DartsChild(button.transform, lensSprite != null ? lensSprite : ReviewDisc(), Color.white, -6 * g, -6 * g, 31 * g, 31 * g, 0, 0);
            return (RectTransform)button.transform;
        }

        // Detail mode: the five regions named by _detailedModeHighlightedColliders
        // (inner and outer single 7, treble 2, double 3, bull) with the APK
        // hint labels; arrows point at the region centres.
        private void DartsBuildHints(DartsView view)
        {
            var regions = new List<int[]>
            {
                new[] { DartsRefBoard.RegionInnerSingle, DartsRefBoard.IndexOf(7) },
                new[] { DartsRefBoard.RegionOuterSingle, DartsRefBoard.IndexOf(7) },
                new[] { DartsRefBoard.RegionTreble, DartsRefBoard.IndexOf(2) },
                new[] { DartsRefBoard.RegionDouble, DartsRefBoard.IndexOf(3) },
                new[] { DartsRefBoard.RegionBull, -1 }
            };
            var c = DartsBoardCentre(view);
            float outer = (float)DartsRefBoard.NumberRing * DartsBoardPx;
            var mask = DartsNode(view.Hints, "Darts.HintRegions", DartsOverlay(regions), DartsHighlight, c.x, c.y, outer * 2, outer * 2);
            float u = .33f * .16f * DartsFocal / DartsBoardDepth;   // hint units -> page px
            Action<string, float, float, int, int> label = (text, hx, hy, region, sector) =>
            {
                float lx = 360 + hx * u, ly = view.Cy - hy * u;
                double tx, ty; DartsRefBoard.RegionCentre(region, sector, out tx, out ty);
                var tip = DartsBoardPoint(view, tx, ty);
                Vector2 from = new Vector2(lx, ly + (tip.y < ly ? -22 : 22));
                DartsArrow(view.Hints, from, tip);
                var t = ReviewText(view.Hints, Loc.T(text), lx - 115, ly - 22, 230, 44, Mathf.RoundToInt(95 * u), Color.white);
                t.alignment = TextAnchor.MiddleCenter; t.raycastTarget = false; t.name = "Darts.Hint." + text;
                var outline = t.gameObject.AddComponent<Outline>(); outline.effectColor = DartsHintOutline; outline.effectDistance = new Vector2(2.5f, -2.5f);
            };
            label("1X POINTS", -600, -350, DartsRefBoard.RegionOuterSingle, DartsRefBoard.IndexOf(7));
            label("2X POINTS", 0, -350, DartsRefBoard.RegionDouble, DartsRefBoard.IndexOf(3));
            label("3X POINTS", 600, -350, DartsRefBoard.RegionTreble, DartsRefBoard.IndexOf(2));
            label("25 POINTS", -550, 1250, DartsRefBoard.RegionBull, -1);
            label("50 POINTS", 550, 1250, DartsRefBoard.RegionBullseye, -1);
        }

        private void DartsArrow(Transform parent, Vector2 from, Vector2 to)
        {
            Vector2 d = to - from; float length = d.magnitude; if (length < 1) return;
            float angle = -Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
            Vector2 mid = (from + to) / 2;
            var under = DartsNode(parent, "Darts.ArrowOutline", null, DartsHintOutline, mid.x, mid.y, length, 7);
            under.localRotation = Quaternion.Euler(0, 0, angle); ReviewPlate(under, DartsHintOutline, 3.5f);
            var line = DartsNode(parent, "Darts.Arrow", null, Color.white, mid.x, mid.y, length - 3, 3.5f);
            line.localRotation = Quaternion.Euler(0, 0, angle); ReviewPlate(line, Color.white, 1.75f);
            var head = Art.ReferenceIcon("DirectionArrow");
            if (head != null)
            {
                var tip = DartsNode(parent, "Darts.ArrowHead", head, Color.white, to.x, to.y, 18, 11);
                tip.localRotation = Quaternion.Euler(0, 0, angle + 90);
            }
        }

        private void DartsRefreshHints(DartsView view)
        {
            bool show = view.Detail && view.Phase != 3;
            if (view.Hints != null) view.Hints.gameObject.SetActive(show);
        }

        // Checkout highlight: during your aim, regions that finish exactly. [I]
        private void DartsShowCheckout(DartsView view, int remaining)
        {
            var regions = DartsRefBoard.RegionsScoring(remaining);
            if (regions.Count == 0 || view.Highlight == null) { if (view.Highlight != null) view.Highlight.gameObject.SetActive(false); return; }
            var image = view.Highlight.GetComponent<Image>();
            image.sprite = DartsOverlay(regions); image.color = new Color(DartsHighlight.r, DartsHighlight.g, DartsHighlight.b, .85f);
            view.Highlight.gameObject.SetActive(true);
        }

        // ---- turn flow ----

        private void DartsStartTurn(DartsView view)
        {
            if (view.Session != _screenSession) return;
            var m = _dartsRef;
            if (m.Over) { DartsFinish(view); return; }
            DartsZoomTo(view, 1, Vector2.zero, Vector2.zero);
            bool red = m.Current == 0;
            if (view.ReadyDart != null) { Destroy(view.ReadyDart.gameObject); view.ReadyDart = null; }
            view.H.Lock.gameObject.SetActive(false); view.V.Lock.gameObject.SetActive(false);
            view.H.Group.alpha = 1; view.V.Group.alpha = 1;
            DartsSetKnob(view.H, 0); DartsSetKnob(view.V, 0);
            view.HValue = 0; view.VValue = 0; view.Clock = 0;
            if (m.BotTurn)
            {
                view.Phase = 0;
                DartsSetEnabled(view.H, false); DartsSetEnabled(view.V, false);
                view.BotsTurn.gameObject.SetActive(true);
                // APK BotsTurnText Transizione: alpha 0 -> 1 over 0.495 s with flat
                // tangents (5 s curve, key 0.099), held until it is hidden at the throw.
                if (!MotionInstant)
                {
                    var bots = UiMotion.Ensure<CanvasGroup>(view.BotsTurn.gameObject); bots.alpha = 0;
                    VersusAnimate(view.Session, 0, .495f, t => { if (bots != null) bots.alpha = t * t * (3 - 2 * t); }, null);
                }
                else UiMotion.Ensure<CanvasGroup>(view.BotsTurn.gameObject).alpha = 1;
                view.ReadyDart = DartsMakeDart(view.World, "Darts.ReadyDart", DartsBlueDart, 360, view.Cy - DartsBotSpawnY * DartsFocal / DartsSpawnDepth, DartsSpan * DartsFocal / DartsSpawnDepth);
                view.Reticle.gameObject.SetActive(false);
                DartsLog(view, "turn");
                DartsBotTurn(view);
                return;
            }
            view.BotsTurn.gameObject.SetActive(false);
            view.ReadyDart = DartsMakeDart(view.World, "Darts.ReadyDart", red ? DartsRedDart : DartsBlueDart, 360, view.Cy - DartsSpawnY * DartsFocal / DartsSpawnDepth, DartsSpan * DartsFocal / DartsSpawnDepth);
            DartsSetEnabled(view.H, true); DartsSetEnabled(view.V, false);
            view.Reticle.gameObject.SetActive(true);
            view.Phase = 1;
            DartsPlaceReticle(view, MotionInstant ? 0 : -1, 0);
            DartsShowCheckout(view, m.Remaining[m.Current]);
            DartsRefreshHints(view);
            VersusYourTurn(view.Session, view.Page, red ? VersusArcCoral : VersusArcBlue, .2f, !m.VsBot && !red);
            DartsLog(view, "turn");
        }

        private void DartsPlaceReticle(DartsView view, float h, float v)
        {
            var p = DartsBoardPoint(view, h * DartsRefBoard.SliderReach, v * DartsRefBoard.SliderReach);
            view.Reticle.anchoredPosition = new Vector2(p.x, -p.y);
        }

        // Sliders sweep end to end at _slidersSpeed units per second. [I] shape.
        private static float DartsSweep(float clock)
        {
            float q = Mathf.Repeat(clock * DartsSliderSpeed, 4f);
            return q < 2 ? -1 + q : 3 - q;
        }

        private IEnumerator DartsAimLoop(DartsView view)
        {
            while (view.Session == _screenSession)
            {
                yield return null;
                if (view.Session != _screenSession) yield break;
                if (MotionInstant || (view.Phase != 1 && view.Phase != 2)) continue;
                view.Clock += Time.unscaledDeltaTime;
                float value = DartsSweep(view.Clock);
                if (view.Phase == 1) { view.HValue = value; DartsSetKnob(view.H, value); }
                else { view.VValue = value; DartsSetKnob(view.V, value); }
                DartsPlaceReticle(view, view.HValue, view.VValue);
            }
        }

        private void DartsTap(DartsView view)
        {
            if (view.Session != _screenSession || _dartsRef == null || _dartsRef.Over || _dartsRef.BotTurn) return;
            if (view.Phase == 1)
            {
                VersusDropTurnArc(view.Session, view.Page, .2f);
                DartsLockSlider(view, view.H, MotionInstant ? 0 : view.HValue);
                view.HValue = MotionInstant ? 0 : view.HValue;
                view.Phase = 2; view.Clock = 0;
                DartsSetEnabled(view.V, true);
                if (!MotionInstant) { view.VValue = -1; DartsSetKnob(view.V, -1); }
                Play(Sfx.Tap);
                DartsLog(view, "lockH");
            }
            else if (view.Phase == 2)
            {
                view.Phase = 3;
                float v = MotionInstant ? 0 : view.VValue;
                DartsLockSlider(view, view.V, v);
                view.VValue = v;
                Play(Sfx.Tap);
                DartsLog(view, "lockV");
                float h = view.HValue;
                if (MotionInstant) DartsThrow(view, h, v);
                else VersusAfter(view.Session, .25f, () => DartsThrow(view, h, v));
            }
        }

        private void DartsLockSlider(DartsView view, DartsSlider s, float value)
        {
            DartsSetKnob(s, value);
            s.Lock.anchoredPosition = new Vector2(value * s.Length / 2, 0);
            s.Lock.gameObject.SetActive(true);
            if (MotionInstant) return;
            UiMotion.Pop(s.Knob, 0, .2f);
            // APK PressEffect Transizione: white flash at full alpha fading out
            // over 0.2 s (curve 1 -> 0, flat start, slope -2.39 at the end); its
            // 0.15 s scale-in from the centre covers the slider almost at once.
            s.Flash.color = Color.white;
            float[] fade = { 0, 1, 0, 0, 1, 0, -2.39f, -2.39f };
            VersusAnimate(view.Session, 0, .2f, t => { if (s.Flash != null) s.Flash.color = new Color(1, 1, 1, Mathf.Clamp01(VersusFxParticle.Hermite(fade, t))); }, null);
        }

        // Test hook: one deterministic throw for the human player at board
        // units (x right, y up; 1 = double-ring edge). Uses the normal pipeline.
        private void DartsRefTestThrow(float x, float y)
        {
            var view = _dartsView;
            if (view == null || view.Session != _screenSession || _dartsRef == null || _dartsRef.Over || _dartsRef.BotTurn) return;
            float h = Mathf.Clamp(x / (float)DartsRefBoard.SliderReach, -1, 1), v = Mathf.Clamp(y / (float)DartsRefBoard.SliderReach, -1, 1);
            view.Phase = 3;
            DartsLockSlider(view, view.H, h); DartsLockSlider(view, view.V, v);
            DartsThrow(view, h, v);
        }

        private void DartsBotTurn(DartsView view)
        {
            var m = _dartsRef;
            int session = view.Session;
            VersusAfter(session, DartsBotDelay, () =>
            {
                if (session != _screenSession || !m.BotTurn || m != _dartsRef) return;
                double u, v; m.BotAim(out u, out v);
                float h = (float)u, w = (float)v;
                view.Phase = 3;
                view.Reticle.gameObject.SetActive(true);
                DartsSetEnabled(view.H, true);
                // The bot slides each knob to its stop, then locks it. [I] timing
                VersusAnimate(session, 0, .35f, t => { float x = Mathf.Lerp(0, h, t); DartsSetKnob(view.H, x); DartsPlaceReticle(view, x, 0); }, () =>
                {
                    DartsLockSlider(view, view.H, h);
                    DartsSetEnabled(view.V, true);
                    VersusAnimate(session, .2f, .35f, t => { float y = Mathf.Lerp(0, w, t); DartsSetKnob(view.V, y); DartsPlaceReticle(view, h, y); }, () =>
                    {
                        DartsLockSlider(view, view.V, w);
                        VersusAfter(session, MotionInstant ? 0 : .25f, () => DartsThrow(view, h, w));
                    });
                });
            });
        }

        private void DartsThrow(DartsView view, float h, float v)
        {
            if (view.Session != _screenSession) return;
            var m = _dartsRef;
            if (m.Over) return;
            int player = m.Current;
            double bx = h * DartsRefBoard.SliderReach, by = v * DartsRefBoard.SliderReach;
            var hit = m.Throw(bx, by);
            bool bust = m.LastBust;
            if (m.Over) m.CountResult();
            if (m.Over) { if (m.Winner == 0) AnalyticsWin("105_DARTS", m.Remaining[0]); else AnalyticsLoss("105_DARTS", m.Remaining[0]); }
            DartsStore();
            view.Phase = 3;
            DartsRefreshHints(view);
            view.Highlight.gameObject.SetActive(false);
            view.Reticle.gameObject.SetActive(false);
            view.BotsTurn.gameObject.SetActive(false);
            VersusDropTurnArc(view.Session, view.Page, .2f);
            view.H.Group.alpha = 0; view.V.Group.alpha = 0;
            if (view.StuckDart != null) { Destroy(view.StuckDart.gameObject); view.StuckDart = null; }
            var flying = view.ReadyDart; view.ReadyDart = null;
            DartsLog(view, "throw points=" + hit.Points + " x" + hit.Multiplier + (bust ? " bust" : ""));

            Vector2 target = DartsBoardPoint(view, bx, by);
            Action impact = () =>
            {
                if (view.Session != _screenSession) return;
                if (flying != null) Destroy(flying.gameObject);
                view.StuckDart = DartsStick(view, player, bx, by);
                if (view.Scores != null && view.Scores.Length == 2) { view.Scores[0].text = m.Remaining[0].ToString(); view.Scores[1].text = m.Remaining[1].ToString(); }
                DartsImpactEffects(view, hit, bust, target);
                Play(hit.Points == 0 || bust ? Sfx.Bad : hit.Multiplier >= 2 || hit.Points >= 25 ? Sfx.Good : Sfx.Place);
            };
            Action after = () =>
            {
                if (view.Session != _screenSession) return;
                if (m.Over) DartsFinish(view); else DartsStartTurn(view);
            };
            if (MotionInstant) { impact(); after(); return; }

            float startY = player == 1 && m.VsBot ? DartsBotSpawnY : DartsSpawnY;
            float endX = (float)bx * DartsBoardRadius, endY = DartsBoardY + (float)by * DartsBoardRadius;
            Vector2 centre = new Vector2(360, view.Cy - 40);
            VersusAnimate(view.Session, 0, DartsThrowTime, t =>
            {
                float z = Mathf.Lerp(DartsSpawnDepth, DartsBoardDepth, t);
                // APK _verticalThrowCurve: 0 -> ~0.9 -> 0 (Hermite slopes 3.57 / -3.6).
                float arc = (t * (1 - t) * (1 - t) * 3.572f - t * t * (1 - t) * -3.599f) * 6f;
                float x = Mathf.Lerp(0, endX, t), y = Mathf.Lerp(startY, endY, t) + arc;
                if (flying != null)
                {
                    var p = DartsProject(view, x, y, z);
                    flying.anchoredPosition = new Vector2(p.x, -p.y);
                    float span = DartsSpan * DartsFocal / z / 100f;
                    flying.localScale = new Vector3(span, span, 1);
                }
                float e = 1 - (1 - t) * (1 - t);
                DartsZoomTo(view, Mathf.Lerp(1, DartsZoom, e), target, Vector2.Lerp(target, centre, e));
            }, () =>
            {
                impact();
                VersusAfter(view.Session, DartsAfterThrow, () =>
                {
                    VersusAnimate(view.Session, 0, .45f, t =>
                    {
                        float e = t * t * (3 - 2 * t);
                        DartsZoomTo(view, Mathf.Lerp(DartsZoom, 1, e), target, Vector2.Lerp(centre, target, e));
                    }, after);
                });
            });
        }

        // Scene zoom: page point `focus` is shown at `screen` with scale s.
        private void DartsZoomTo(DartsView view, float s, Vector2 focus, Vector2 screen)
        {
            if (view.World == null) return;
            if (s <= 1.0001f) { view.World.localScale = Vector3.one; view.World.anchoredPosition = Vector2.zero; return; }
            view.World.localScale = new Vector3(s, s, 1);
            view.World.anchoredPosition = new Vector2(screen.x - s * focus.x, -screen.y + s * focus.y);
        }

        private void DartsImpactEffects(DartsView view, DartsRefHit hit, bool bust, Vector2 at)
        {
            if (MotionInstant) return;
            int session = view.Session;
            // Hit flash on the region (APK HitAnimation, #FFBF2F).
            if (hit.Region != DartsRefBoard.RegionWall && hit.Region != DartsRefBoard.RegionNumberRing)
            {
                var c = DartsBoardCentre(view);
                float outer = (float)DartsRefBoard.NumberRing * DartsBoardPx;
                var flash = DartsNode(view.Effects, "Darts.HitFlash", DartsOverlay(new List<int[]> { new[] { hit.Region, hit.SectorIndex } }), DartsHighlight, c.x, c.y, outer * 2, outer * 2);
                var image = flash.GetComponent<Image>();
                image.color = new Color(DartsHighlight.r, DartsHighlight.g, DartsHighlight.b, 0);
                VersusAnimate(session, 0, 1f, t =>
                {
                    if (image == null) return;
                    // APK HitAnimation Transizione: alpha keys over 1.0 s, four quick
                    // blinks (0.095 / 0.209 / 0.371 / 0.485 s) then a 0.5 s fade.
                    image.color = new Color(DartsHighlight.r, DartsHighlight.g, DartsHighlight.b, Mathf.Clamp01(VersusFxParticle.Hermite(DartsHitBlink, t)));
                }, () => { if (flash != null) Destroy(flash.gameObject); });
            }
            DartsHitParticles(view, hit, at);
            // Score popup (APK ScoreText / MultiplierText: white, grey outline;
            // #808080 when not counted). Their Transizione: y-scale 0 -> 1 over
            // 0.3 s with a small overshoot (slopes 2.17 / -1.76) and alpha in over
            // 0.2 s; exit alpha 1 -> 0 over 0.3 s (ease-in) after 0.4 s
            // (multiplier) / 0.7 s (score). No position animation [D]; that the
            // exit is started together with the entry is [I].
            Vector2 screen = new Vector2(view.World.anchoredPosition.x + view.World.localScale.x * at.x, -(view.World.anchoredPosition.y - view.World.localScale.y * at.y));
            var popup = new GameObject("Darts.Score", typeof(RectTransform)).GetComponent<RectTransform>();
            popup.SetParent(view.Page, false);
            popup.anchorMin = popup.anchorMax = new Vector2(0, 1); popup.pivot = new Vector2(.5f, .5f);
            popup.anchoredPosition = new Vector2(screen.x, -(screen.y - 110)); popup.sizeDelta = new Vector2(300, 160);
            Color ink = bust || hit.Points == 0 ? DartsInvalid : Color.white;
            string multi = hit.Region == DartsRefBoard.RegionBullseye ? "BULLSEYE" : hit.Region == DartsRefBoard.RegionBull ? "BULL"
                : hit.Multiplier == 3 ? "x3" : hit.Multiplier == 2 ? "x2" : "";
            float[] grow = { 0, 0, 2.17f, 2.17f, 1, 1, -1.76f, -1.76f }, leave = { 0, 0, 0, 0, 1, 1, 2.66f, 2.66f };
            Action<Text, float> animate = (label, hold) =>
            {
                var rect = label.rectTransform; var group = UiMotion.Ensure<CanvasGroup>(label.gameObject);
                rect.localScale = new Vector3(1, 0, 1); group.alpha = 0;
                VersusAnimate(session, 0, .3f, t =>
                {
                    if (rect == null) return;
                    rect.localScale = new Vector3(1, VersusFxParticle.Hermite(grow, t), 1);
                    if (t <= .2f / .3f) { float a = Mathf.Clamp01(t * 1.5f); group.alpha = a * a * (3 - 2 * a); }
                    else group.alpha = 1;
                }, null);
                VersusAnimate(session, hold, .3f, t => { if (group != null) group.alpha = 1 - Mathf.Clamp01(VersusFxParticle.Hermite(leave, t)); }, null);
            };
            if (multi.Length > 0)
            {
                var mt = ReviewText(popup, Loc.T(multi), 0, 0, 300, 60, 46, ink); mt.alignment = TextAnchor.MiddleCenter; mt.raycastTarget = false;
                var o1 = mt.gameObject.AddComponent<Outline>(); o1.effectColor = new Color(.35f, .35f, .38f, 1); o1.effectDistance = new Vector2(3, -3);
                animate(mt, .4f);
            }
            var st = ReviewText(popup, hit.Points.ToString(), 0, 52, 300, 108, 92, ink); st.alignment = TextAnchor.MiddleCenter; st.raycastTarget = false;
            var o2 = st.gameObject.AddComponent<Outline>(); o2.effectColor = new Color(.35f, .35f, .38f, 1); o2.effectDistance = new Vector2(4, -4);
            animate(st, .7f);
            VersusAfter(session, 1.05f, () => { if (popup != null) Destroy(popup.gameObject); });
        }

        // APK HitAnimation alpha curve (Hermite keys t, value, in, out).
        private static readonly float[] DartsHitBlink = {
            0, 0, 0, 0, .095f, .976f, -7.44f, -7.44f, .187f, .037f, 1.97f, 1.97f, .209f, .986f, 1.54f, 1.54f,
            .309f, .036f, -2.07f, -2.07f, .371f, .986f, .66f, .66f, .454f, .046f, -.35f, -.35f, .485f, .979f, 0, 0, 1, 0, -4.88f, -4.88f };
        // Shared ParticleSystem module curves of the APK hit bursts.
        private static readonly float[] DartsStarSize = { 0, 0, 3.318f, 3.318f, .75f, 1, 0, 0 };   // size over life
        private static readonly float[] DartsStarAlpha = { 0, 0, .503f, 1, .832f, 1, 1, 0 };          // alpha over life
        private static readonly float[] DartsStarLimit = { 0, 1, -5.546f, -5.546f, .5f, 0, 0, 0 };   // clamp-velocity limit
        private static Sprite _dartsStreak, _dartsBurstStar;

        // Hit particles from the decoded APK systems (ControllerDarts
        // _hitParticle1x / 2x / 3x / Bullseye / Miss under "Particles", local
        // scale 30, scaling mode Local, placed on the board plane z 370 -> one
        // particle unit = 30 x focal / 370 = 200.7 px before the follow zoom):
        //  - stars (StarCollect): bursts 3-5 (1x), +2-3 at 0.3 s (2x), 5-7 /
        //    3-5 / 2-3 at 0 / 0.3 / 0.6 s (3x) after a 0.1 s start delay; life
        //    0.5-0.7 s; speed 1.5 / 2.1 / 3.0 clamped by a 1 -> 0 limit over
        //    half the life (dampen 0.1); size 0.15-0.3 growing in over 75 % of
        //    the life; random rotation and +-180 deg/s spin; colour between
        //    #FFBF2F and #FFDD8F; alpha in to 50 %, out after 83 %;
        //    Bullseye: 20/s emission decaying to 0 at 0.75 s, speed 4.5-9, size
        //    0.15-0.45, #FFBF2F / #FF5F57;
        //  - ring (BordoCircle #FFBF2F): life 0.25 s, size 0.8 (1x), 1.8 x
        //    curve at bursts 0 / 0.2 s (2x), 2.7 at 0 / 0.2 / 0.4 (3x), 3.6 x
        //    (1 - t) at 0 / 0.1 / 0.2 / 0.3 / 0.4 turning #FF5F57 (bullseye);
        //    grows 0 -> 1 (ease-out), alpha peaks at 8.5 % of the life;
        //  - flash (HitStar, 8-point star): life 0.1 s, size 0.45 / 0.9 / 1.35 /
        //    1.5 (miss 0.15), #FFDC8D (bullseye #FF261C, miss #D6D6D6), fades;
        //  - lines (HitEffect stretched): bullseye 5-10 at speed 3, life
        //    0.2-0.4, size 0.06-0.15; miss 5-10 grey #DBDBDB at speed 0.2.
        // Which system a 25-point bull uses is not in the data: 2x here [I].
        // The HitStar and HitEffect shapes are drawn independently.
        private void DartsHitParticles(DartsView view, DartsRefHit hit, Vector2 at)
        {
            const float U = 30 * DartsFocal / DartsBoardDepth;
            var random = new System.Random();
            Func<float, float, float> range = (a, b) => a + (float)random.NextDouble() * (b - a);
            var star = Art.ReferenceIcon("StarCollect");
            var ring = Art.ReferenceIcon("BordoCircle");
            Action<Sprite, Color, float, float, float, float, float[], float[]> emit = (sprite, tint, size, speed, life, delay, sizeKeys, alphaKeys) =>
            {
                float angle = range(0, Mathf.PI * 2);
                var rect = NutsFxImage(view.Effects, sprite != null ? sprite : ReviewDisc(), tint, at.x, at.y, size, size);
                rect.GetComponent<Image>().preserveAspect = true;
                rect.localRotation = Quaternion.Euler(0, 0, range(0, 360));
                var p = rect.gameObject.AddComponent<VersusFxParticle>();
                p.Velocity = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * speed; p.Life = life; p.Delay = delay;
                p.SizeKeys = sizeKeys; p.AlphaKeys = alphaKeys;
            };
            Action<Color, Color, float, float, float, float, float> starOne = (a, b, speedMin, speedMax, sizeMin, sizeMax, delay) =>
            {
                emit(star, Color.Lerp(a, b, (float)random.NextDouble()), range(sizeMin, sizeMax) * U, range(speedMin, speedMax) * U, range(.5f, .7f), delay, DartsStarSize, DartsStarAlpha);
                var last = view.Effects.GetChild(view.Effects.childCount - 1).GetComponent<VersusFxParticle>();
                last.Spin = range(-180, 180); last.SpeedLimit = U; last.LimitKeys = DartsStarLimit; last.Dampen = .1f;
            };
            Color gold = DartsHighlight, pale = new Color32(255, 221, 143, 255), red = new Color32(255, 95, 87, 255);
            float[] ringSize = { 0, 0, 2, 2, 1, 1, 0, 0 }, ringAlpha = { 0, 0, .085f, 1, 1, 0 }, fadeOut = { 0, 1, 1, 0 };
            bool miss = hit.Points == 0;
            bool bullseye = hit.Region == DartsRefBoard.RegionBullseye;
            int tier = miss ? 0 : bullseye ? 4 : hit.Multiplier == 3 ? 3 : hit.Multiplier == 2 || hit.Region == DartsRefBoard.RegionBull ? 2 : 1;
            // Flash (HitStar).
            float flashSize = tier == 0 ? .15f : tier == 1 ? .45f : tier == 2 ? .9f : tier == 3 ? 1.35f : 1.5f;
            Color flashTint = tier == 0 ? (Color)new Color32(214, 214, 214, 255) : tier == 4 ? (Color)new Color32(255, 38, 28, 255) : (Color)new Color32(255, 220, 141, 255);
            emit(DartsBurstStar(), flashTint, flashSize * U, 0, .1f, 0, null, fadeOut);
            if (tier == 0)
            {
                int dust = random.Next(5, 11);
                for (int i = 0; i < dust; i++)
                {
                    float s = range(.01f, .02f) * U;
                    emit(DartsStreak(), new Color32(219, 219, 219, 255), s * 2, .2f * U, range(.2f, .4f), 0, DartsStarSize, DartsStarAlpha);
                    var line = view.Effects.GetChild(view.Effects.childCount - 1);
                    ((RectTransform)line).sizeDelta = new Vector2(s * 2, s); line.GetComponent<Image>().preserveAspect = false; line.GetComponent<VersusFxParticle>().AlignToVelocity = true;
                }
                return;
            }
            // Rings (BordoCircle).
            if (tier == 1) emit(ring, gold, .8f * U, 0, .25f, 0, ringSize, ringAlpha);
            else if (tier == 2 || tier == 3)
            {
                float[] curve = { 0, 1, -2, -2, 1, 0, 0, 0 };
                for (int k = 0; k < tier; k++) emit(ring, gold, (tier == 2 ? 1.8f : 2.7f) * VersusFxParticle.Hermite(curve, .2f * k) * U, 0, .25f, .2f * k, ringSize, ringAlpha);
            }
            else for (int k = 0; k < 5; k++) emit(ring, Color.Lerp(gold, red, Mathf.Clamp01(.1f * k / .25f)), 3.6f * (1 - .1f * k) * U, 0, .25f, .1f * k, ringSize, ringAlpha);
            // Stars (StarCollect).
            if (tier == 4)
            {
                float[] rate = { 0, 1, 0, 0, .75f, 0, -3.399f, -3.399f };
                float owed = 0;
                for (float t = 0; t < 1; t += .01f)
                {
                    owed += 20 * Mathf.Max(0, VersusFxParticle.Hermite(rate, t)) * .01f;
                    while (owed >= 1) { owed -= 1; starOne(gold, red, 4.5f, 9, .15f, .45f, t); }
                }
                int lines = random.Next(5, 11);
                for (int i = 0; i < lines; i++)
                {
                    float s = range(.06f, .15f) * U;
                    emit(DartsStreak(), Color.Lerp(gold, red, (float)random.NextDouble()), s * 2, 3 * U, range(.2f, .4f), 0, DartsStarSize, DartsStarAlpha);
                    var line = view.Effects.GetChild(view.Effects.childCount - 1);
                    ((RectTransform)line).sizeDelta = new Vector2(s * 2, s); line.GetComponent<Image>().preserveAspect = false; line.GetComponent<VersusFxParticle>().AlignToVelocity = true;
                }
                return;
            }
            float speed = tier == 1 ? 1.5f : tier == 2 ? 2.1f : 3f;
            int[][] bursts = tier == 1 ? new[] { new[] { 3, 5 } } : tier == 2 ? new[] { new[] { 3, 5 }, new[] { 2, 3 } } : new[] { new[] { 5, 7 }, new[] { 3, 5 }, new[] { 2, 3 } };
            for (int b = 0; b < bursts.Length; b++)
            {
                int count = random.Next(bursts[b][0], bursts[b][1] + 1);
                for (int i = 0; i < count; i++) starOne(gold, pale, speed, speed, .15f, .3f, .1f + .3f * b);
            }
        }

        // Independent 8-point burst star (four long and four short points).
        private static Sprite DartsBurstStar()
        {
            if (_dartsBurstStar != null) return _dartsBurstStar;
            const int n = 96; var pixels = new Color32[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float dx = (x + .5f) / n * 2 - 1, dy = (y + .5f) / n * 2 - 1, r = Mathf.Sqrt(dx * dx + dy * dy), a = Mathf.Atan2(dy, dx);
                    float k = Mathf.Abs(Mathf.Cos(a * 4)), tip = Mathf.Abs(Mathf.Cos(a * 2)) > .7f ? 1f : .62f;
                    float edge = Mathf.Lerp(.42f, tip, Mathf.Pow(k, 6));
                    pixels[y * n + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(255 * Mathf.Clamp01((edge - r) * n * .5f + .5f)));
                }
            var texture = new Texture2D(n, n, TextureFormat.RGBA32, false); texture.wrapMode = TextureWrapMode.Clamp;
            texture.SetPixels32(pixels); texture.Apply(false, true);
            return _dartsBurstStar = Sprite.Create(texture, new Rect(0, 0, n, n), new Vector2(.5f, .5f), 100);
        }

        // Independent streak: a wedge pointing along +x (stretched billboard).
        private static Sprite DartsStreak()
        {
            if (_dartsStreak != null) return _dartsStreak;
            const int w = 64, h = 16; var pixels = new Color32[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float u = (x + .5f) / w, half = (1 - u) * .5f, v = Mathf.Abs((y + .5f) / h - .5f);
                    pixels[y * w + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(255 * Mathf.Clamp01((half - v) * h + .5f)));
                }
            var texture = new Texture2D(w, h, TextureFormat.RGBA32, false); texture.wrapMode = TextureWrapMode.Clamp;
            texture.SetPixels32(pixels); texture.Apply(false, true);
            return _dartsStreak = Sprite.Create(texture, new Rect(0, 0, w, h), new Vector2(.5f, .5f), 100);
        }

        private void DartsFinish(DartsView view)
        {
            if (view.Session != _screenSession) return;
            var m = _dartsRef;
            view.Phase = 3;
            view.Highlight.gameObject.SetActive(false);
            view.Reticle.gameObject.SetActive(false);
            view.BotsTurn.gameObject.SetActive(false);
            view.H.Group.alpha = 0; view.V.Group.alpha = 0;
            int outcome = m.Winner == 0 ? 1 : 2;
            DartsLog(view, "result");
            Action show = () => VersusRoundEnd("Darts", outcome, m.VsBot, () =>
            {
                _dartsRef = m.Rematch(); DartsStore(); ShowReferenceDarts();
                AnalyticsNextLevel("105_DARTS");
            }, () => BackToLobby("105_DARTS"));
            if (MotionInstant) { show(); return; }
            // Win burst: APK _hitParticleWin is the same object as the bullseye
            // burst [D]; played at the board centre here (its position at that
            // moment is not in the data) [I].
            var win = new DartsRefHit(); win.Points = 50; win.Multiplier = 1; win.Region = DartsRefBoard.RegionBullseye; win.SectorIndex = -1; win.Sector = 25;
            DartsHitParticles(view, win, DartsBoardCentre(view));
            VersusAfter(view.Session, .9f, show);
        }
    }
}
