using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace PocketArcade
{
    // Flappy jump (72_FLAPPYDUNK), pass 2: matched to the original prefab
    // (UIReview/apk-ui-analysis-20261130/72_FLAPPYDUNK.md, pass-2 section).
    // Rules: FlappyDunkRefRun (FlappyDunkRefModels.cs). All graphics are drawn
    // by our own code (procedural textures / meshes) in the original's shapes,
    // sizes and colours; no APK pixels are imported.
    //  [D] camera: ortho size 5 (the screen height is 10 world units), the
    //      camera 1.5 units ahead of the ball; "2 Yellow Desert" backdrop: sky
    //      quad #E3E0C4, clouds #F1EFD9, dunes (9.39-unit circles) and cacti
    //      #D3CAA5, pattern period 13.4 units, parallax 0.4 (dunes, "-4") and
    //      0.3 (cacti, "-1"); floor/roof #93462E from +-3.70 with a black
    //      0.06-unit edge line; BackgroundCover colour steps at 50..350 points
    //      (0.5 s); ball #FF8B36 0.525 units with a black outline and seams,
    //      wings 0.343 x 0.236 at (-0.183, 0.10) / (-0.057, 0.179), flap 60 deg;
    //      hoop #FF5F57 (inverted #00C2F0) ring 1.92 units wide with a black
    //      outline, back half behind / front half over the ball; hazard saw
    //      blades, shield icon + cyan glow (#00FFDF); trail 0.4 s, width 0.7,
    //      white alpha 0.31; jump effect two white 2 x 0.5 ellipses (0.1 s apart,
    //      0.5 s, alpha 0.5); score burst 15-20 white dots, speed 2-4, size
    //      0.3-0.7 shrinking, life 0.4-0.5; swish/shield texts scale 0.3 -> 1 in
    //      0.2 s (canvas 915 x 1931, y +338 / +564); failed X #C03737A5 246 units,
    //      scale 0 -> 1 in 0.5 s; game-over card 0.91 s later.
    //  [I] shading details of the redrawn sprites, the cloud layer speed (0.1),
    //      the cover drawn between dunes and cacti, ease curves, pill colour.
    public sealed partial class PocketArcadeApp
    {
        private FlappyDunkRefRun _flappyDunkRef;
        private const string FlappyDunkRefGameId = "72_FLAPPYDUNK";

        private static readonly Color FlappyDunkSky = new Color32(39, 21, 92, 255);      // Quad #E3E0C4
        private static readonly Color FlappyDunkCloud = new Color32(78, 58, 134, 255);    // #F1EFD9
        private static readonly Color FlappyDunkSand = new Color32(106, 46, 102, 255);     // #D3CAA5
        private static readonly Color FlappyDunkGround = new Color32(51, 26, 78, 255);     // #93462E
        private static readonly int[] FlappyDunkSkyScores = { 50, 100, 150, 200, 250, 300, 350 };
        private static readonly Color[] FlappyDunkSkyColors = { new Color32(46, 26, 102, 255), new Color32(64, 30, 108, 255), new Color32(85, 32, 106, 255), new Color32(106, 36, 98, 255), new Color32(53, 32, 110, 255), new Color32(32, 32, 98, 255), new Color32(24, 14, 72, 255) };
        private static readonly Color FlappyDunkHoopRed = new Color32(255, 79, 120, 255);    // #FF5F57
        private static readonly Color FlappyDunkHoopCyan = new Color32(47, 200, 245, 255);   // _colorInverted #00C2F0
        private static readonly Color FlappyDunkShieldTint = new Color32(0, 255, 223, 255); // #00FFDF
        private static readonly Color FlappyDunkShieldText = new Color32(0, 255, 188, 255); // #00FFBC
        private static readonly Color FlappyDunkBallOrange = new Color32(255, 139, 54, 255); // #FF8B36
        private static readonly Color FlappyDunkBallPink = new Color32(255, 66, 163, 255);   // swishBallColor1
        private static readonly Color FlappyDunkBallNavy = new Color32(44, 78, 120, 255);    // swishBallColor2
        private static readonly Color FlappyDunkLine = new Color32(247, 152, 119, 255);      // LineRenderer #F79877
        private static readonly Color FlappyDunkFailed = new Color32(192, 55, 55, 165);      // #C03737A5
        private static readonly Color FlappyDunkPill = new Color32(67, 40, 122, 255);        // [I] darker floor tone

        // Backdrop pattern (one 13.4-unit period, world units, y up) [D].
        private static readonly float[] FlappyDunkDunes = { -6.70f, -5.11f, -1.49f, -5.36f, 1.88f, -6.10f, 6.70f, -5.11f }; // circles d 9.39
        private static readonly float[] FlappyDunkClouds =
        {
            // main x, y, d; puff x, y, d; base x, y, w, h
            -0.24f, 0.46f, 0.90f, 0.33f, 0.34f, 0.67f, 0.06f, 0.09f, 1.55f, 0.17f,
            3.81f, 1.64f, 0.90f, 3.23f, 1.52f, 0.67f, 3.51f, 1.27f, 1.55f, 0.17f,
            3.22f, -0.31f, 1.46f, 4.15f, -0.51f, 1.08f, 3.70f, -0.91f, 2.51f, 0.27f,
            6.40f, 1.26f, 1.26f, 7.21f, 1.09f, 0.93f, 6.82f, 0.75f, 2.17f, 0.24f,
            -2.44f, 1.70f, 1.46f, -3.37f, 1.50f, 1.08f, -2.92f, 1.10f, 2.51f, 0.27f,
            -3.67f, -0.93f, 0.90f, -4.25f, -1.06f, 0.67f, -3.97f, -1.30f, 1.55f, 0.17f
        };
        private static readonly float[] FlappyDunkCacti =
        {
            // capsules x, y, w, h
            5.72f, -0.25f, 0.50f, 1.12f, 5.39f, -0.16f, 0.35f, 0.15f, 5.32f, -0.10f, 0.21f, 0.27f, 6.05f, -0.30f, 0.35f, 0.15f, 6.13f, -0.24f, 0.21f, 0.27f,
            -1.98f, -0.46f, 0.35f, 1.12f, -2.19f, -0.30f, 0.28f, 0.12f, -2.28f, -0.25f, 0.14f, 0.22f
        };
        private const float FlappyDunkPeriod = 13.4f;

        private sealed class FlappyDunkHoopView
        {
            public RectTransform Back, Front, Glow, Shield, BladeL, BladeR, Line;
            public FlappyDunkRefArc BackOutline, BackRing, BackShine, FrontOutline, FrontRing, FrontShade;
            public int Index = -1;
            public float FireClock;
        }

        private void ShowReferenceFlappyDunk()
        {
            int session = ++_screenSession;
            const string id = FlappyDunkRefGameId;
            int tier = Mathf.Clamp(ReferenceDifficultyFor(id), 0, FlappyDunkRefRun.Tiers - 1);
            string saveKey = "flappydunk.ref.v1." + tier;
            var record = FlappyDunkRefRun.Validate(SaveStore.Load<FlappyDunkRefSave>(saveKey), tier);
            bool manual = SaveStore.UsesIsolatedTestStorage && !_referenceCaptureMotion; // tests step by hand
            var run = _flappyDunkRef = new FlappyDunkRefRun(tier, manual ? 7200u + (uint)tier : (uint)Environment.TickCount);
            int bestAtStart = record.best;
            bool finished = false, sparkled = false;
            float H = ReviewHeight;
            float ppu = H / 10f, centerY = H * .5f; // camera ortho size 5 [D]
            Action fresh = () => ShowReferenceFlappyDunk();
            Action leave = () => BackToLobby(id);
            Func<float, float> py = y => centerY - y * ppu;

            // ---- Page and desert backdrop ----
            var page = ReviewPage(FlappyDunkSky, "Reference.FlappyDunk");
            _back = leave;
            Func<string, RectTransform> layerOf = name =>
            {
                var r = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
                r.SetParent(page, false); Place(r, 0, 0, 720, H); return r;
            };
            var sky = Panel(page, FlappyDunkSky); sky.name = "FlappyDunk.Sky"; Place(sky, -10, -10, 740, H + 20); sky.GetComponent<Image>().raycastTarget = false;
            GrapeGlow(sky, -250, H * .45f, 1240, H * .8f, Grape.C(0xF5917A, 215));   // dusk light along the horizon
            // Each layer: three copies of the 13.4-unit pattern, moved as one.
            Func<string, Action<RectTransform>, RectTransform[]> backdrop = (name, build) =>
            {
                var layer = layerOf(name);
                var tiles = new RectTransform[3];
                for (int i = 0; i < 3; i++)
                {
                    var t = new GameObject(name + ".Tile", typeof(RectTransform)).GetComponent<RectTransform>();
                    t.SetParent(layer, false); t.anchorMin = t.anchorMax = new Vector2(0, 1); t.pivot = Vector2.zero; t.sizeDelta = Vector2.zero;
                    build(t); tiles[i] = t;
                }
                return tiles;
            };
            Action<RectTransform, float, float, float, float, Color> oval = (parent, x, y, w, h, tint) =>
            {
                var img = FlappyDunkNode(parent, "Oval", w * ppu, h * ppu, x * ppu, y * ppu).gameObject.AddComponent<Image>();
                img.sprite = FlappyDunkSmoothDisc(); img.color = tint; img.raycastTarget = false;
            };
            Action<RectTransform, float, float, float, float, Color> capsule = (parent, x, y, w, h, tint) =>
            {
                var r = FlappyDunkNode(parent, "Capsule", w * ppu, h * ppu, x * ppu, y * ppu);
                var img = r.gameObject.AddComponent<Image>(); img.raycastTarget = false;
                ReviewPlate(r, tint, Mathf.Min(w, h) * ppu * .5f);
            };
            var clouds = backdrop("FlappyDunk.Clouds", t =>
            {
                for (int i = 0; i < FlappyDunkClouds.Length; i += 10)
                {
                    var c = FlappyDunkClouds;
                    capsule(t, c[i + 6], c[i + 7], c[i + 8], c[i + 9], FlappyDunkCloud);
                    oval(t, c[i], c[i + 1], c[i + 2], c[i + 2], FlappyDunkCloud);
                    oval(t, c[i + 3], c[i + 4], c[i + 5], c[i + 5], FlappyDunkCloud);
                }
            });
            var dunes = backdrop("FlappyDunk.Dunes", t =>
            {
                for (int i = 0; i < FlappyDunkDunes.Length; i += 2) oval(t, FlappyDunkDunes[i], FlappyDunkDunes[i + 1], 9.39f, 9.39f, FlappyDunkSand);
            });
            // BackgroundCover: plain colour that fades in at 50 points [D colours / 0.5 s; I layer order].
            var cover = Panel(page, new Color(1, 1, 1, 0)); cover.name = "FlappyDunk.Cover"; Place(cover, -10, -10, 740, H + 20);
            var coverImage = cover.GetComponent<Image>(); coverImage.raycastTarget = false;
            var cacti = backdrop("FlappyDunk.Cacti", t =>
            {
                for (int i = 0; i < FlappyDunkCacti.Length; i += 4) capsule(t, FlappyDunkCacti[i], FlappyDunkCacti[i + 1], FlappyDunkCacti[i + 2], FlappyDunkCacti[i + 3], FlappyDunkSand);
            });
            Color coverFrom = new Color(1, 1, 1, 0), coverTo = coverFrom; float coverClock = 1;

            // ---- Layers ----
            var world = layerOf("FlappyDunk.World");
            var lineLayer = layerOf("FlappyDunk.Lines"); lineLayer.SetParent(world, false);
            var backLayer = layerOf("FlappyDunk.HoopBacks"); backLayer.SetParent(world, false);
            var trailLayer = layerOf("FlappyDunk.Trail"); trailLayer.SetParent(world, false);
            var ballLayer = layerOf("FlappyDunk.BallLayer"); ballLayer.SetParent(world, false);
            var frontLayer = layerOf("FlappyDunk.HoopFronts"); frontLayer.SetParent(world, false);
            var fx = layerOf("FlappyDunk.Fx"); fx.SetParent(world, false);

            // ---- Roof / floor bands [D] ----
            var roof = Panel(page, FlappyDunkGround); roof.name = "FlappyDunk.Roof"; roof.GetComponent<Image>().raycastTarget = false;
            var roofLine = Panel(page, Color.black); roofLine.name = "FlappyDunk.RoofLine"; roofLine.GetComponent<Image>().raycastTarget = false;
            var floor = Panel(page, FlappyDunkGround); floor.name = "FlappyDunk.Floor"; floor.GetComponent<Image>().raycastTarget = false;
            var floorLine = Panel(page, Color.black); floorLine.name = "FlappyDunk.FloorLine"; floorLine.GetComponent<Image>().raycastTarget = false;
            float lastWall = -1;
            Action layoutWalls = () =>
            {
                float off = run.WallOffset;
                if (Mathf.Abs(off - lastWall) < .0005f) return;
                lastWall = off;
                float roofEdge = py(3.70f - off), floorEdge = py(-3.70f + off), line = Mathf.Max(2, .06f * ppu);
                Place(roof, -20, -60, 760, roofEdge + 60); Place(roofLine, -20, roofEdge - line * .5f, 760, line);
                Place(floor, -20, floorEdge, 760, H - floorEdge + 60); Place(floorLine, -20, floorEdge - line * .5f, 760, line);
            };

            // ---- Hoop pool ----
            var hoopViews = new List<FlappyDunkHoopView>();
            Func<FlappyDunkHoopView> makeHoop = () =>
            {
                var v = new FlappyDunkHoopView();
                v.Line = FlappyDunkNode(lineLayer, "FlappyDunk.Hoop.Line", 10, 10, 0, 0); v.Line.anchorMin = v.Line.anchorMax = new Vector2(0, 1);
                var lineImg = v.Line.gameObject.AddComponent<Image>(); lineImg.raycastTarget = false; ReviewPlate(v.Line, FlappyDunkLine, .05f * ppu);
                v.Back = FlappyDunkNode(backLayer, "FlappyDunk.Hoop.Back", 10, 10, 0, 0);
                v.Front = FlappyDunkNode(frontLayer, "FlappyDunk.Hoop.Front", 10, 10, 0, 0);
                v.Back.anchorMin = v.Back.anchorMax = new Vector2(0, 1); v.Front.anchorMin = v.Front.anchorMax = new Vector2(0, 1);
                v.Glow = FlappyDunkNode(v.Back, "ShieldGlow", 10, 10, 0, 0);
                var glow = v.Glow.gameObject.AddComponent<Image>(); glow.sprite = FlappyDunkRingGlow(); glow.raycastTarget = false; glow.color = FlappyDunkShieldTint;
                v.BackOutline = FlappyDunkArc(v.Back, "BackOutline", 0, 180); v.BackOutline.color = Color.black;
                v.BackRing = FlappyDunkArc(v.Back, "BackRing", 0, 180);
                v.BackShine = FlappyDunkArc(v.Back, "BackShine", 118, 150); v.BackShine.color = new Color(1, 1, 1, .77f); // RingHighlightSmall #FFFFFFC5
                v.FrontOutline = FlappyDunkArc(v.Front, "FrontOutline", 180, 360); v.FrontOutline.color = Color.black;
                v.FrontRing = FlappyDunkArc(v.Front, "FrontRing", 180, 360);
                v.FrontShade = FlappyDunkArc(v.Front, "FrontShade", 190, 350);
                v.BladeL = FlappyDunkBlade(v.Front, "BladeL"); v.BladeR = FlappyDunkBlade(v.Front, "BladeR");
                v.Shield = FlappyDunkNode(v.Front, "ShieldIcon", 10, 10, 0, 0);
                var shield = v.Shield.gameObject.AddComponent<Image>(); shield.sprite = FlappyDunkShieldSprite(); shield.raycastTarget = false;
                hoopViews.Add(v);
                return v;
            };
            Action<FlappyDunkHoopView, FlappyDunkRefHoop> styleHoop = (v, h) =>
            {
                float s = h.Scale * ppu;
                // Ring: outer 0.958 x 0.30, inner 0.606 x 0.13 (hoop units), outline 0.03 [D sprite proportions].
                Color main = h.Inverted ? FlappyDunkHoopCyan : FlappyDunkHoopRed;
                Action<FlappyDunkRefArc, float, float, float, float> ring = (a, ox, oy, ix, iy) =>
                {
                    a.OuterX = ox * s; a.OuterY = oy * s; a.InnerX = ix * s; a.InnerY = iy * s;
                    a.rectTransform.sizeDelta = new Vector2(ox * s * 2, oy * s * 2); a.SetVerticesDirty();
                };
                ring(v.BackOutline, .958f, .30f, .606f, .13f); ring(v.FrontOutline, .958f, .30f, .606f, .13f);
                ring(v.BackRing, .928f, .27f, .636f, .16f); ring(v.FrontRing, .928f, .27f, .636f, .16f);
                ring(v.BackShine, .86f, .235f, .80f, .205f);
                ring(v.FrontShade, .928f, .27f, .86f, .205f);
                v.BackRing.color = main; v.FrontRing.color = main;
                v.FrontShade.color = new Color(main.r * .78f, main.g * .78f, main.b * .78f, 1);
                float rimX = .775f * s, rimY = .016f * s;
                v.BladeL.gameObject.SetActive(h.Hazard); v.BladeR.gameObject.SetActive(h.Hazard);
                v.BladeL.anchoredPosition = new Vector2(-rimX, rimY); v.BladeR.anchoredPosition = new Vector2(rimX, rimY);
                v.BladeL.sizeDelta = v.BladeR.sizeDelta = Vector2.one * .436f * s; // BeyBlade 5.66 x 0.077 [D]
                v.Shield.gameObject.SetActive(h.Shield); v.Glow.gameObject.SetActive(h.Shield);
                v.Shield.sizeDelta = new Vector2(.557f * s, .634f * s); v.Shield.anchoredPosition = new Vector2(-.216f * s, -.267f * s);
                v.Glow.sizeDelta = Vector2.one * 1.28f * s * 1.1f;
                v.Line.gameObject.SetActive(h.Moving);
                v.Index = h.Index; v.FireClock = 0;
            };

            // ---- Ball (own drawing in the original's proportions) ----
            float ballD = .525f * ppu; // Ball sprite 204 px / 350 ppu x 0.9 [D]
            var ball = FlappyDunkNode(ballLayer, "FlappyDunk.Ball", ballD, ballD, 0, 0); ball.anchorMin = ball.anchorMax = new Vector2(0, 1);
            Func<string, Vector2, RectTransform> wing = (name, at) =>
            {
                var w = FlappyDunkNode(ball, name, .343f * ppu, .236f * ppu, at.x * ppu, at.y * ppu);
                w.pivot = new Vector2(.82f, .4f);
                var img = w.gameObject.AddComponent<Image>(); img.sprite = FlappyDunkWingSprite(); img.raycastTarget = false;
                return w;
            };
            var wingBack = wing("WingBack", new Vector2(-.057f, .179f));
            var ballImage = FlappyDunkNode(ball, "Body", ballD, ballD, 0, 0).gameObject.AddComponent<Image>();
            ballImage.sprite = FlappyDunkBallSprite(); ballImage.raycastTarget = false; ballImage.color = FlappyDunkBallOrange;
            var wingFront = wing("WingFront", new Vector2(-.183f, .100f));
            var shieldGlow = FlappyDunkNode(ball, "Shield", 1.152f * ppu, 1.152f * ppu, 0, 0).gameObject.AddComponent<Image>(); // CircleBlur 1.28 x 0.9 [D]
            shieldGlow.sprite = FlappyDunkRingGlow(); shieldGlow.color = FlappyDunkShieldTint; shieldGlow.raycastTarget = false; shieldGlow.gameObject.SetActive(false);
            var ballGroup = ball.gameObject.AddComponent<CanvasGroup>(); ballGroup.blocksRaycasts = false; ballGroup.interactable = false;
            float wingClock = 1;

            // Trail [D]: 0.4 s, width 0.7 units tapering to 0, white alpha 0.31.
            var trail = new List<Image>(); var trailPos = new List<Vector3>();
            for (int i = 0; i < 16; i++)
            {
                var t = NutsFxImage(trailLayer, FlappyDunkSmoothDisc(), Color.white, -100, -100, ballD, ballD); t.name = "FlappyDunk.Trail";
                var img = t.GetComponent<Image>(); img.raycastTarget = false; trail.Add(img);
            }

            // ---- Header (shell) ----
            ReviewCircle(page, "FlappyDunk.Back", "chevron0", null, 18, 112, 96, Color.white, ReviewPink, leave);
            ReviewCircle(page, "FlappyDunk.Restart", "restart", null, 606, 112, 96, Color.white, ReviewPink,
                () => { if (!finished) Confirm(Loc.T("New run?"), Loc.T("Start a new run? Your best score is kept."), () => { fresh(); AnalyticsRestart(id); }); });
            var pills = ShellModeHeader(page, SortDifficultyNames[tier] + " MODE", "0", "ALL TIME", record.best.ToString(), FlappyDunkPill);
            // Swish / combo / shield texts (canvas 915 x 1931, match width [D]).
            float cu = 720f / 915f;
            Func<string, float, Color, Text> bannerText = (name, canvasY, tint) =>
            {
                var t = ReviewText(page, "", 0, centerY - canvasY * cu - 283.3f * cu * .5f, 720, 283.3f * cu, Mathf.RoundToInt(99.59f * cu), tint);
                t.name = name; t.alignment = TextAnchor.MiddleCenter; t.raycastTarget = false;
                t.resizeTextForBestFit = true; t.resizeTextMinSize = 20; t.resizeTextMaxSize = Mathf.RoundToInt(99.59f * cu);
                var o = t.gameObject.AddComponent<Outline>(); o.effectColor = new Color32(40, 30, 30, 255); o.effectDistance = new Vector2(3, -3);
                var o2 = t.gameObject.AddComponent<Outline>(); o2.effectColor = new Color32(40, 30, 30, 255); o2.effectDistance = new Vector2(-3, 3);
                t.rectTransform.pivot = new Vector2(.5f, .5f); t.rectTransform.anchoredPosition = new Vector2(360, -(centerY - canvasY * cu));
                t.gameObject.SetActive(false);
                return t;
            };
            var swishText = bannerText("FlappyDunk.Praise", 338f, Color.white);
            var comboText = bannerText("FlappyDunk.Combo", 338f, Color.white);
            var shieldText = bannerText("FlappyDunk.ShieldText", 564f, FlappyDunkShieldText);
            float swishClock = -1, comboClock = -1, shieldClock = -1;
            Action<Text> popIn = t =>
            {
                t.gameObject.SetActive(true);
                if (!MotionInstant) FlappyDunkScaleIn(t.rectTransform, .3f, .2f); // JTransition SCALE 0.3 -> 1, 0.2 s [D]
            };

            // ---- Effects [D parameters] ----
            Action<float, float> jumpPuff = (x, y) =>
            {
                if (MotionInstant) return;
                for (int k = 0; k < 2; k++)
                {
                    var p = CardKitFxSprite(fx, FlappyDunkSmoothDisc(), new Color(1, 1, 1, .5f), x, y, 2 * ppu);
                    p.GetComponent<Image>().preserveAspect = false; p.GetComponent<RectTransform>().sizeDelta = new Vector2(2 * ppu, .5f * ppu);
                    p.name = "FlappyDunk.JumpRing"; p.Life = .5f; p.Delay = k * .1f; p.Velocity = new Vector2(0, .25f * ppu);
                    p.Size = new AnimationCurve(new Keyframe(0, 0, 1, 1), new Keyframe(1, 1, 1, 1));
                    p.AlphaIn = 0; p.AlphaHold = 0; p.AlphaOut = 1;
                }
            };
            Action<float, float, bool> scoreBurst = (x, y, swish) =>
            {
                if (MotionInstant) return;
                int count = 15 + UnityEngine.Random.Range(0, 6);
                for (int k = 0; k < count; k++)
                {
                    float a = UnityEngine.Random.value * Mathf.PI * 2, speed = (2 + UnityEngine.Random.value * 2) * ppu;
                    var s = CardKitFxSprite(fx, FlappyDunkSmoothDisc(), Color.white, x, y, (.3f + UnityEngine.Random.value * .4f) * ppu);
                    s.name = swish ? "FlappyDunk.SwishBurst" : "FlappyDunk.ScoreBurst";
                    s.Life = .4f + UnityEngine.Random.value * .1f;
                    s.Velocity = new Vector2(Mathf.Cos(a) * speed, Mathf.Sin(a) * speed * .34f + .35f * speed); // cone tilted 70 deg
                    s.Size = new AnimationCurve(new Keyframe(0, 1, -1, -1), new Keyframe(1, 0, -1, -1));
                    s.AlphaIn = 0; s.AlphaHold = 1; s.AlphaOut = 1;
                }
            };
            Action<float, float, Color> burst = (x, y, tint) =>
            {
                if (MotionInstant) return;
                for (int k = 0; k < 12; k++)
                {
                    float a = k * Mathf.PI / 6;
                    var s = CardKitFxSprite(fx, FlappyDunkSmoothDisc(), tint, x, y, .25f * ppu);
                    s.name = "FlappyDunk.Burst"; s.Life = .5f; s.Velocity = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 2.5f * ppu;
                    s.Size = new AnimationCurve(new Keyframe(0, 1, -1, -1), new Keyframe(1, 0, -1, -1)); s.AlphaIn = 0; s.AlphaHold = 1; s.AlphaOut = 1;
                }
            };
            Action<FlappyDunkRefHoop> fireRings = h =>
            {
                if (MotionInstant) return;
                // Hoop "Particle System": 1.8 x 0.6 white ellipses rising 1.5 u/s, life 1 s, alpha 0.39, size -> 0.73 [D].
                float x = 360 + (h.X - run.CameraX) * ppu, y = py(h.Y);
                var p = CardKitFxSprite(fx, FlappyDunkRingGlow(), new Color(1, 1, 1, .39f), x, y, 1.8f * h.Scale * ppu);
                p.GetComponent<Image>().preserveAspect = false; p.GetComponent<RectTransform>().sizeDelta = new Vector2(1.8f * h.Scale * ppu, .6f * h.Scale * ppu);
                p.name = "FlappyDunk.FireRing"; p.Life = 1; p.Velocity = new Vector2(0, 1.5f * ppu);
                p.Size = new AnimationCurve(new Keyframe(0, 1), new Keyframe(1, .73f)); p.AlphaIn = 0; p.AlphaHold = 0; p.AlphaOut = 1;
            };
            Action showFailed = () =>
            {
                // Tris_X #C03737A5, 246.3 canvas units, scale 0 -> 1 in 0.5 s [D].
                float size = 246.3f * cu;
                var mark = FlappyDunkNode(page, "FlappyDunk.Failed", size, size, 0, 0); mark.anchorMin = mark.anchorMax = new Vector2(0, 1);
                mark.anchoredPosition = new Vector2(360, -centerY);
                for (int side = -1; side <= 1; side += 2)
                {
                    var bar = FlappyDunkNode(mark, "Cross", size * .24f, size, 0, 0);
                    bar.gameObject.AddComponent<Image>().raycastTarget = false; ReviewPlate(bar, FlappyDunkFailed, size * .12f);
                    bar.localRotation = Quaternion.Euler(0, 0, side * 45);
                }
                if (!MotionInstant) FlappyDunkScaleIn(mark, 0, .5f);
            };

            // ---- Logging / scores ----
            Action log = () =>
            {
                var h = run.NextHoop();
                Debug.Log("ReferenceFlappyDunk tier=" + tier + " started=" + run.Started + " score=" + run.Score + " best=" + Mathf.Max(record.best, run.Score)
                    + " streak=" + run.Streak + " hoops=" + run.HoopsScored + " swishes=" + run.Swishes + " shield=" + run.HasShield
                    + " walls=" + run.WallPhase + " ball=" + run.BallX.ToString("0.00") + "," + run.BallY.ToString("0.00")
                    + " next=" + (h == null ? "-" : h.Index + "@" + h.X.ToString("0.0") + "," + h.Y.ToString("0.00") + (h.Inverted ? ":inv" : "") + (h.Hazard ? ":hazard" : "") + (h.Shield ? ":shield" : "") + (h.Moving ? ":moving" : "") + (h.Tilted ? ":tilt" : ""))
                    + " over=" + run.Over + (run.Over ? " cause=" + run.DeathCause : ""));
            };
            int shownScore = -1;
            Action updateScores = () =>
            {
                if (run.Score == shownScore) return;
                shownScore = run.Score;
                pills[0].text = run.Score.ToString();
                pills[1].text = Mathf.Max(record.best, run.Score).ToString();
                if (!sparkled && bestAtStart > 0 && run.Score > bestAtStart)
                {
                    sparkled = true;
                    if (!MotionInstant) NumbersSparkle(page, 468, 176, FlappyDunkHoopRed);
                }
                // BackgroundCover colour steps, 0.5 s [D].
                Color target = new Color(1, 1, 1, 0);
                for (int i = 0; i < FlappyDunkSkyScores.Length; i++) if (run.Score >= FlappyDunkSkyScores[i]) target = FlappyDunkSkyColors[i];
                if (target != coverTo) { coverFrom = coverImage.color; if (coverFrom.a <= 0) coverFrom = new Color(target.r, target.g, target.b, 0); coverTo = target; coverClock = MotionInstant ? 1 : 0; }
            };
            Action gameOver = () =>
            {
                if (session != _screenSession) return;
                int score = run.Score;
                bool newBest = FlappyDunkRefRun.Record(record, score, run.BestStreak);
                SaveStore.Write(saveKey, record);
                RecordBest(id + ".score", score, false); // launcher card
                Debug.Log("ReferenceFlappyDunk gameover tier=" + tier + " score=" + score + " best=" + record.best + " cause=" + run.DeathCause + " hoops=" + run.HoopsScored + " runs=" + record.runs);
                NumbersGameOver("FlappyDunk", tier, score, record.best, newBest && score > 0, () => { fresh(); AnalyticsNextLevel(id); }, leave);
            };

            // ---- View sync (positions only) ----
            var visible = new List<FlappyDunkRefHoop>();
            float trailClock = 0;
            Action<float> sync = dt =>
            {
                float camX = run.CameraX;
                Func<float, float> px = x => 360 + (x - camX) * ppu;
                // Backdrop parallax: the backdrop rides with the camera; each layer slides back by its factor.
                Action<RectTransform[], float> scroll = (tiles, factor) =>
                {
                    float off = -((camX * factor) % FlappyDunkPeriod);
                    for (int i = 0; i < tiles.Length; i++) tiles[i].anchoredPosition = new Vector2(360 + (off + (i - 1) * FlappyDunkPeriod) * ppu, -centerY);
                };
                scroll(clouds, .1f); scroll(dunes, .4f); scroll(cacti, .3f);
                if (coverClock < 1) { coverClock = Mathf.Min(1, coverClock + dt / .5f); coverImage.color = Color.Lerp(coverFrom, coverTo, coverClock); }
                layoutWalls();
                // Hoops: keep each view on its hoop; hand free views to newly visible hoops.
                visible.Clear();
                for (int i = 0; i < run.Hoops.Count; i++) { float hx = px(run.Hoops[i].X); if (hx > -260 && hx < 980) visible.Add(run.Hoops[i]); }
                for (int k = 0; k < hoopViews.Count; k++)
                {
                    bool keep = false;
                    for (int i = 0; i < visible.Count && !keep; i++) keep = visible[i].Index == hoopViews[k].Index;
                    if (!keep) hoopViews[k].Index = -1;
                    hoopViews[k].Back.gameObject.SetActive(keep); hoopViews[k].Front.gameObject.SetActive(keep);
                    if (!keep) hoopViews[k].Line.gameObject.SetActive(false);
                }
                for (int i = 0; i < visible.Count; i++)
                {
                    var h = visible[i];
                    FlappyDunkHoopView v = null;
                    for (int k = 0; k < hoopViews.Count && v == null; k++) if (hoopViews[k].Index == h.Index) v = hoopViews[k];
                    if (v == null)
                    {
                        for (int k = 0; k < hoopViews.Count && v == null; k++) if (hoopViews[k].Index < 0) v = hoopViews[k];
                        if (v == null) v = makeHoop();
                        styleHoop(v, h);
                    }
                    v.Back.gameObject.SetActive(true); v.Front.gameObject.SetActive(true);
                    var pos = new Vector2(px(h.X), -py(h.Y));
                    v.Back.anchoredPosition = v.Front.anchoredPosition = pos;
                    v.Back.localRotation = v.Front.localRotation = Quaternion.Euler(0, 0, h.Angle);
                    if (h.Moving)
                    {
                        // Moving hoops show their track (LineRenderer #F79877, width 0.1) [D colour/width, I use].
                        float lw = .1f * ppu;
                        if (h.Horizontal) { v.Line.sizeDelta = new Vector2(h.MoveDist * ppu + lw, lw); v.Line.anchoredPosition = new Vector2(px(h.BaseX + h.MoveDist * .5f), -py(h.BaseY)); }
                        else { v.Line.sizeDelta = new Vector2(lw, h.MoveDist * ppu + lw); v.Line.anchoredPosition = new Vector2(px(h.BaseX), -py(h.BaseY)); }
                    }
                    if (h.Hazard && !MotionInstant)
                    {
                        float spin = Time.unscaledTime * 540f;
                        v.BladeL.localRotation = Quaternion.Euler(0, 0, spin); v.BladeR.localRotation = Quaternion.Euler(0, 0, spin);
                    }
                    if (h.Fire && !h.Scored && dt > 0)
                    {
                        v.FireClock += dt;
                        if (v.FireClock >= .25f) { v.FireClock = 0; fireRings(h); } // rate 4 / s [D]
                    }
                }
                // Ball.
                float bx = px(run.BallX), by = py(run.BallY);
                ball.anchoredPosition = new Vector2(bx, -by);
                if (wingClock < 1)
                {
                    wingClock = Mathf.Min(1, wingClock + dt / .25f);
                    float flap = 60 * Mathf.Sin(wingClock * Mathf.PI); // FlapRotation 60 [D]
                    wingFront.localRotation = Quaternion.Euler(0, 0, flap); wingBack.localRotation = Quaternion.Euler(0, 0, flap * .85f);
                }
                int level = run.ComboLevel;
                ballImage.color = level == 2 ? FlappyDunkBallNavy : level == 1 ? FlappyDunkBallPink : FlappyDunkBallOrange;
                shieldGlow.gameObject.SetActive(run.HasShield);
                ballGroup.alpha = run.Invincible > 0 && !MotionInstant ? (Mathf.Repeat(run.Invincible * 12.5f, 1) < .5f ? .35f : 1) : 1; // 50 blinks in 2 s [D]
                // Trail: samples of the last 0.4 s.
                trailClock += dt;
                if (run.Started && !run.Over && dt > 0) trailPos.Insert(0, new Vector3(run.BallX, run.BallY, trailClock));
                while (trailPos.Count > 0 && (trailClock - trailPos[trailPos.Count - 1].z > .4f || trailPos.Count > 120)) trailPos.RemoveAt(trailPos.Count - 1);
                int stride = Mathf.Max(1, trailPos.Count / trail.Count);
                for (int i = 0; i < trail.Count; i++)
                {
                    var img = trail[i]; int k = i * stride;
                    if (k >= trailPos.Count || MotionInstant) { img.enabled = false; continue; }
                    img.enabled = true;
                    float u = Mathf.Clamp01((trailClock - trailPos[k].z) / .4f);
                    img.rectTransform.anchoredPosition = new Vector2(px(trailPos[k].x), -py(trailPos[k].y));
                    img.rectTransform.sizeDelta = Vector2.one * .7f * ppu * (1 - u);
                    var tint = level == 2 ? FlappyDunkBallNavy : level == 1 ? FlappyDunkBallPink : Color.white;
                    img.color = new Color(tint.r, tint.g, tint.b, .31f * (1 - u));
                }
                // Banner texts hold ~0.8 s, then go.
                if (swishClock >= 0) { swishClock += dt; if (swishClock > .8f) { swishText.gameObject.SetActive(false); swishClock = -1; } }
                if (comboClock >= 0) { comboClock += dt; if (comboClock > .8f) { comboText.gameObject.SetActive(false); comboClock = -1; } }
                if (shieldClock >= 0) { shieldClock += dt; if (shieldClock > 1.2f) { shieldText.gameObject.SetActive(false); shieldClock = -1; } }
                Color wallTint = run.WallsDeadly ? Color.Lerp(FlappyDunkGround, new Color32(214, 60, 60, 255), MotionInstant ? .5f : .35f + .25f * Mathf.Sin(Time.unscaledTime * 8)) : FlappyDunkGround;
                roof.GetComponent<Image>().color = floor.GetComponent<Image>().color = wallTint;
            };

            // ---- Events from the model ----
            Action handleEvents = () =>
            {
                int ev = run.TakeEvents();
                if (ev == 0) return;
                float bx = 360 - FlappyDunkRefRun.CameraLead * ppu, by = py(run.BallY);
                if ((ev & FlappyDunkRefRun.EvJump) != 0) { Play(Sfx.Tap); wingClock = 0; jumpPuff(bx, by); }
                if ((ev & FlappyDunkRefRun.EvRim) != 0) Play(Sfx.Flip);
                if ((ev & FlappyDunkRefRun.EvScore) != 0)
                {
                    bool swish = (ev & FlappyDunkRefRun.EvSwish) != 0;
                    Play(swish ? Sfx.Good : Sfx.Place);
                    FlappyDunkRefHoop scoredHoop = null;
                    for (int i = 0; i < run.Hoops.Count; i++) if (run.Hoops[i].Index == run.LastHoop) scoredHoop = run.Hoops[i];
                    if (scoredHoop != null) scoreBurst(360 + (scoredHoop.X - run.CameraX) * ppu, py(scoredHoop.Y), swish);
                    if (swish)
                    {
                        swishText.text = Loc.T("PERFECT"); swishClock = 0; popIn(swishText);
                        if (run.Streak > 1) { comboText.text = "x" + run.Streak; comboClock = -.45f; }
                        if (!MotionInstant && run.Streak >= 3) UiMotion.Shake(world);
                    }
                    updateScores(); log();
                }
                if ((ev & FlappyDunkRefRun.EvShieldGain) != 0) { Play(Sfx.Win); shieldText.text = Loc.T("Shield on!"); shieldClock = 0; popIn(shieldText); }
                if ((ev & FlappyDunkRefRun.EvShieldLost) != 0) { Play(Sfx.Pop); burst(bx, by, FlappyDunkShieldTint); log(); }
                if ((ev & FlappyDunkRefRun.EvWallsClose) != 0) { Play(Sfx.Bad); if (!MotionInstant) UiMotion.Shake(world); log(); }
                if ((ev & FlappyDunkRefRun.EvDeath) != 0 && !finished)
                {
                    finished = true;
                    AnalyticsLoss(id, run.Score);
                    Play(Sfx.Lose);
                    showFailed(); log();
                    StartCoroutine(ResultAfter(session, MotionInstant ? 0 : FlappyDunkRefRun.GameOverDelay, gameOver));
                }
            };

            Action tap = () =>
            {
                if (session != _screenSession || finished || run.Over) return;
                if (_root.Find("ConfirmationOverlay") != null || _root.Find("HelpOverlay") != null) return;
                bool first = !run.Started;
                run.Jump();
                if (first) log();
                if (manual) { handleEvents(); sync(0); }
            };

            // ---- Input: tap anywhere (sits under the header buttons) ----
            var catcher = Panel(page, new Color(0, 0, 0, 0)); catcher.name = "FlappyDunk.Input";
            Place(catcher, 0, 0, 720, H); catcher.GetComponent<Image>().raycastTarget = true;
            catcher.SetSiblingIndex(floorLine.GetSiblingIndex() + 1);
            var input = UiMotion.Ensure<FlappyDunkTapInput>(catcher.gameObject);
            input.Pressed = tap;

            // Hidden named controls for tests (no raycast; the original has no buttons).
            Action<string, Action> hook = (name, action) =>
            {
                var b = ReviewButton(page, name, "", new Color(0, 0, 0, 0), action, 0, 216, 1, 1);
                foreach (var g in b.GetComponentsInChildren<Graphic>()) g.raycastTarget = false;
            };
            hook("FlappyDunk.Tap", tap);
            hook("FlappyDunk.Step", () => { if (session != _screenSession || finished) return; run.Start(); for (int i = 0; i < 25 && !run.Over; i++) { run.Step(); handleEvents(); } sync(0); log(); });
            hook("FlappyDunk.Auto", () =>
            {
                if (session != _screenSession || finished) return;
                for (int i = 0; i < 200 && !run.Over; i++) { if (run.AutoWantsJump()) run.Jump(); run.Step(); handleEvents(); }
                sync(0); log();
            });
            hook("FlappyDunk.Crash", () =>
            {
                if (session != _screenSession || finished) return;
                run.Start();
                for (int i = 0; i < 1500 && !run.Over; i++) { run.HasShield = false; run.Step(); handleEvents(); }
                sync(0);
            });

            // ---- Real-time loop (coroutine tied to the screen session) ----
            Action<float> frame = dt =>
            {
                if (session != _screenSession || page == null) return;
                if (!finished && (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W))) tap();
                bool paused = _root.Find("ConfirmationOverlay") != null || _root.Find("HelpOverlay") != null;
                if (!manual && !paused && run.Started) { run.Advance(dt); handleEvents(); }
                if (comboClock < 0 && comboClock > -1 && !paused)
                {
                    comboClock += dt;
                    if (comboClock >= 0) { swishText.gameObject.SetActive(false); swishClock = -1; comboClock = 0; popIn(comboText); }
                }
                sync(paused ? 0 : dt);
            };
            StartCoroutine(FlappyDunkLoop(session, page, frame));

            sync(0); updateScores();
            log();
        }

        private IEnumerator FlappyDunkLoop(int session, RectTransform page, Action<float> frame)
        {
            while (session == _screenSession && page != null)
            {
                frame(Mathf.Min(Time.unscaledDeltaTime, .1f));
                yield return null;
            }
        }

        // JTransition-like entry: scale from `from` to 1 with a soft overshoot.
        private void FlappyDunkScaleIn(RectTransform target, float from, float duration)
        {
            StartCoroutine(FlappyDunkScaleRoutine(target, from, duration));
        }

        private static IEnumerator FlappyDunkScaleRoutine(RectTransform target, float from, float duration)
        {
            float t = 0;
            while (target != null && t < duration)
            {
                t += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(t / duration), c = 1.70158f;
                float back = 1 + (c + 1) * Mathf.Pow(u - 1, 3) + c * Mathf.Pow(u - 1, 2); // ease-out-back [I curve]
                target.localScale = Vector3.one * Mathf.LerpUnclamped(from, 1, back);
                yield return null;
            }
            if (target != null) target.localScale = Vector3.one;
        }

        // ---------------- drawing helpers ----------------

        // Centre-anchored node (x right, y up).
        private static RectTransform FlappyDunkNode(Transform parent, string name, float w, float h, float x, float y)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, .5f);
            rect.sizeDelta = new Vector2(w, h); rect.anchoredPosition = new Vector2(x, y);
            return rect;
        }

        private static Image FlappyDunkDisc(Transform parent, string name)
        {
            var img = FlappyDunkNode(parent, name, 10, 10, 0, 0).gameObject.AddComponent<Image>();
            img.sprite = FlappyDunkSmoothDisc(); img.raycastTarget = false;
            return img;
        }

        private static FlappyDunkRefArc FlappyDunkArc(Transform parent, string name, float from, float to)
        {
            var arc = FlappyDunkNode(parent, name, 10, 10, 0, 0).gameObject.AddComponent<FlappyDunkRefArc>();
            arc.From = from; arc.To = to; arc.raycastTarget = false; arc.color = Color.white;
            return arc;
        }

        // Saw blade (hazard): white 14-tooth star with a black outline and a grey hub [D look, own mesh].
        private static RectTransform FlappyDunkBlade(Transform parent, string name)
        {
            var blade = FlappyDunkNode(parent, name, 60, 60, 0, 0);
            var outline = FlappyDunkNode(blade, "Outline", 0, 0, 0, 0).gameObject.AddComponent<FlappyDunkRefStar>();
            outline.rectTransform.anchorMin = Vector2.zero; outline.rectTransform.anchorMax = Vector2.one; outline.rectTransform.sizeDelta = Vector2.zero;
            outline.color = Color.black; outline.Outer = .5f; outline.Inner = .36f; outline.raycastTarget = false;
            var fill = FlappyDunkNode(blade, "Fill", 0, 0, 0, 0).gameObject.AddComponent<FlappyDunkRefStar>();
            fill.rectTransform.anchorMin = Vector2.zero; fill.rectTransform.anchorMax = Vector2.one; fill.rectTransform.sizeDelta = Vector2.zero;
            fill.color = Color.white; fill.Outer = .43f; fill.Inner = .31f; fill.raycastTarget = false;
            var ring = FlappyDunkDisc(blade, "HubRing"); ring.color = Color.black; ring.rectTransform.anchorMin = new Vector2(.3f, .3f); ring.rectTransform.anchorMax = new Vector2(.7f, .7f); ring.rectTransform.sizeDelta = Vector2.zero;
            var hub = FlappyDunkDisc(blade, "Hub"); hub.color = new Color32(200, 200, 200, 255); hub.rectTransform.anchorMin = new Vector2(.35f, .35f); hub.rectTransform.anchorMax = new Vector2(.65f, .65f); hub.rectTransform.sizeDelta = Vector2.zero;
            blade.gameObject.SetActive(false);
            return blade;
        }

        // ---------------- procedural sprites (own drawing code) ----------------

        private static Sprite _flappyDisc, _flappyBall, _flappyWing, _flappyShield, _flappyGlow;

        private delegate Color FlappyDunkPainter(float x, float y, float aa);

        private static Sprite FlappyDunkPaint(int w, int h, FlappyDunkPainter paint)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, true);
            tex.wrapMode = TextureWrapMode.Clamp; tex.filterMode = FilterMode.Trilinear; tex.anisoLevel = 2;
            var px = new Color32[w * h];
            float aa = 1.5f / Mathf.Max(w, h);
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    px[y * w + x] = paint((x + .5f) / w, (y + .5f) / h, aa);
            tex.SetPixels32(px); tex.Apply(true, true);
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(.5f, .5f), 100);
        }

        private static float FlappyDunkCover(float d, float aa) { return Mathf.Clamp01(.5f - d / aa); } // signed distance -> coverage
        private static Color FlappyDunkOver(Color under, Color over, float a)
        {
            a *= over.a;
            float outA = a + under.a * (1 - a);
            if (outA <= 0) return new Color(0, 0, 0, 0);
            return new Color((over.r * a + under.r * under.a * (1 - a)) / outA, (over.g * a + under.g * under.a * (1 - a)) / outA, (over.b * a + under.b * under.a * (1 - a)) / outA, outA);
        }
        private static float FlappyDunkSegDist(float x, float y, float ax, float ay, float bx, float by)
        {
            float dx = bx - ax, dy = by - ay, t = Mathf.Clamp01(((x - ax) * dx + (y - ay) * dy) / Mathf.Max(1e-6f, dx * dx + dy * dy));
            float ex = x - (ax + dx * t), ey = y - (ay + dy * t);
            return Mathf.Sqrt(ex * ex + ey * ey);
        }
        private static float FlappyDunkPolyDist(float x, float y, float[] pts)
        {
            float best = 9;
            for (int i = 0; i + 3 < pts.Length; i += 2) best = Mathf.Min(best, FlappyDunkSegDist(x, y, pts[i], pts[i + 1], pts[i + 2], pts[i + 3]));
            return best;
        }

        // Anti-aliased white disc (smoother than the shared 128 px one at large sizes).
        private static Sprite FlappyDunkSmoothDisc()
        {
            if (_flappyDisc != null) return _flappyDisc;
            return _flappyDisc = FlappyDunkPaint(256, 256, (x, y, aa) =>
            {
                float d = Mathf.Sqrt((x - .5f) * (x - .5f) + (y - .5f) * (y - .5f)) - .5f + aa;
                return new Color(1, 1, 1, FlappyDunkCover(d, aa));
            });
        }

        // Basketball: white fill (tinted #FF8B36 by the Image), black outline about
        // 10 % of the diameter, inner shade lower right, black seams like the original.
        private static readonly float[] FlappyDunkSeamV = { .60f, .97f, .57f, .78f, .53f, .55f, .49f, .32f, .45f, .05f };
        private static readonly float[] FlappyDunkSeamTop = { .06f, .62f, .25f, .66f, .45f, .68f, .62f, .74f, .78f, .86f };
        private static readonly float[] FlappyDunkSeamLow = { .05f, .33f, .22f, .44f, .40f, .50f, .58f, .47f, .74f, .38f, .95f, .42f };
        private static Sprite FlappyDunkBallSprite()
        {
            if (_flappyBall != null) return _flappyBall;
            return _flappyBall = FlappyDunkPaint(256, 256, (x, y, aa) =>
            {
                float dx = x - .5f, dy = y - .5f, r = Mathf.Sqrt(dx * dx + dy * dy);
                var c = new Color(0, 0, 0, 0);
                c = FlappyDunkOver(c, Color.black, FlappyDunkCover(r - .5f + aa, aa));
                float inner = FlappyDunkCover(r - .40f, aa);
                if (inner > 0)
                {
                    // Inner shade (Shadow #0000003A crescent at the lower right).
                    float sx = x - .43f, sy = y - .57f;
                    float shade = Mathf.Sqrt(sx * sx + sy * sy) > .38f ? .23f : 0;
                    var fill = Color.Lerp(Color.white, Color.black, shade);
                    c = FlappyDunkOver(c, fill, inner);
                    float seam = Mathf.Min(FlappyDunkPolyDist(x, y, FlappyDunkSeamV), Mathf.Min(FlappyDunkPolyDist(x, y, FlappyDunkSeamTop), FlappyDunkPolyDist(x, y, FlappyDunkSeamLow)));
                    c = FlappyDunkOver(c, Color.black, FlappyDunkCover(seam - .035f, aa) * inner);
                }
                return c;
            });
        }

        // Wing (141 x 97 px original): two rounded lobes pointing left, white with a black outline.
        private static Sprite FlappyDunkWingSprite()
        {
            if (_flappyWing != null) return _flappyWing;
            Func<float, float, float, float, float, float, float, float> box = (x, y, x0, y0, x1, y1, rad) =>
            {
                float cx = Mathf.Clamp(x, x0 + rad, x1 - rad), cy = Mathf.Clamp(y, y0 + rad, y1 - rad);
                return Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy)) - rad;
            };
            return _flappyWing = FlappyDunkPaint(282, 194, (x, y, aa) =>
            {
                // y up; lobes in 0..1 space (the texture is 1.45 : 1).
                float X = x * 1.45f, Y = y;
                float top = box(X, Y, .05f, .45f, 1.38f, .95f, .25f), low = box(X, Y, .30f, .08f, 1.38f, .55f, .22f);
                float d = Mathf.Min(top, low);
                var c = FlappyDunkOver(new Color(0, 0, 0, 0), Color.black, FlappyDunkCover(d, aa));
                return FlappyDunkOver(c, Color.white, FlappyDunkCover(d + .085f, aa));
            });
        }

        // Shield icon (174 x 186 px original): rounded top, pointed bottom, cyan with a
        // lighter left half and a black outline.
        private static Sprite FlappyDunkShieldSprite()
        {
            if (_flappyShield != null) return _flappyShield;
            return _flappyShield = FlappyDunkPaint(174, 186, (x, y, aa) =>
            {
                float X = (x - .5f) * .935f, Y = y;
                float halfW = Y > .45f ? .46f - Mathf.Max(0, Y - .82f) * .6f : .46f * Mathf.Sqrt(Mathf.Clamp01(Y / .45f));
                float top = Y - (.92f - .05f * (X * X * 4));
                float d = Mathf.Max(Mathf.Abs(X) - halfW, Mathf.Max(top, -Y + .03f));
                var c = FlappyDunkOver(new Color(0, 0, 0, 0), Color.black, FlappyDunkCover(d, aa));
                var fill = X < 0 ? new Color32(108, 255, 236, 255) : new Color32(0, 255, 223, 255);
                return FlappyDunkOver(c, fill, FlappyDunkCover(d + .06f, aa));
            });
        }

        // Soft glowing ring (like a blurred circle outline), white; tinted by the Image.
        private static Sprite FlappyDunkRingGlow()
        {
            if (_flappyGlow != null) return _flappyGlow;
            return _flappyGlow = FlappyDunkPaint(256, 256, (x, y, aa) =>
            {
                float r = Mathf.Sqrt((x - .5f) * (x - .5f) + (y - .5f) * (y - .5f));
                float a = Mathf.Exp(-Mathf.Pow((r - .36f) / .07f, 2)) + .25f * Mathf.Clamp01(1 - r / .36f) * Mathf.Exp(-Mathf.Pow((r - .36f) / .18f, 2));
                return new Color(1, 1, 1, Mathf.Clamp01(a));
            });
        }

        // Elliptical ring (or arc) mesh; angles in degrees, 0 = right, counter-clockwise.
        // OuterX/OuterY/InnerX/InnerY give the band; when unset the band is Radius -+ Thickness / 2.
        private sealed class FlappyDunkRefArc : MaskableGraphic
        {
            public float RadiusX = 40, RadiusY = 12, Thickness = 8, From, To = 360;
            public float OuterX = -1, OuterY = -1, InnerX = -1, InnerY = -1;
            public int Segments = 48;

            protected override void OnPopulateMesh(VertexHelper vh)
            {
                vh.Clear();
                Color32 tint = color;
                int n = Mathf.Max(4, Segments);
                float half = Thickness * .5f;
                float ox = OuterX >= 0 ? OuterX : RadiusX + half, oy = OuterY >= 0 ? OuterY : RadiusY + half;
                float ix = InnerX >= 0 ? InnerX : Mathf.Max(0, RadiusX - half), iy = InnerY >= 0 ? InnerY : Mathf.Max(0, RadiusY - half);
                for (int i = 0; i <= n; i++)
                {
                    float a = Mathf.Lerp(From, To, i / (float)n) * Mathf.Deg2Rad;
                    float c = Mathf.Cos(a), s = Mathf.Sin(a);
                    vh.AddVert(new Vector2(c * ox, s * oy), tint, Vector2.zero);
                    vh.AddVert(new Vector2(c * ix, s * iy), tint, Vector2.zero);
                }
                for (int i = 0; i < n; i++)
                {
                    int o = i * 2;
                    vh.AddTriangle(o, o + 2, o + 1);
                    vh.AddTriangle(o + 1, o + 2, o + 3);
                }
            }
        }

        // Star (saw blade) mesh filling its rect; Outer/Inner as fractions of the rect width.
        private sealed class FlappyDunkRefStar : MaskableGraphic
        {
            public float Outer = .5f, Inner = .35f; public int Teeth = 14;

            protected override void OnPopulateMesh(VertexHelper vh)
            {
                vh.Clear();
                Color32 tint = color;
                var r = rectTransform.rect; float size = Mathf.Min(r.width, r.height);
                vh.AddVert(r.center, tint, Vector2.zero);
                int n = Teeth * 2;
                for (int i = 0; i <= n; i++)
                {
                    float a = i * Mathf.PI * 2 / n + (i % 2 == 0 ? 0 : .12f);
                    float rad = (i % 2 == 0 ? Outer : Inner) * size;
                    vh.AddVert(r.center + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * rad, tint, Vector2.zero);
                }
                for (int i = 1; i <= n; i++) vh.AddTriangle(0, i, i + 1);
            }
        }

        // One tap = one jump; reacts on press for responsiveness.
        private sealed class FlappyDunkTapInput : MonoBehaviour, IPointerDownHandler
        {
            public Action Pressed;
            public void OnPointerDown(PointerEventData data) { if (Pressed != null) Pressed(); }
        }
    }
}
