using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace PocketArcade
{
    // Soccer Pool (82_SOCCERSTARS): turn-based disc football against a bot or
    // a friend. Gameplay follows the original APK as a guide only (rules,
    // tiers, bot angle error, physics constants, timings; see
    // SoccerRefModels.cs and UIReview/apk-ui-analysis-20261130/82_SOCCERSTARS.md).
    // Everything visible is our own procedural art and wording.
    // Controls: press one of your discs, pull back (up to 4 units, [D]
    // maxDragDistance) and let go; the disc flies the opposite way. The dotted
    // front line shows direction and strength (up to 6 units, [D]
    // maxFrontLength) and turns from green to red with power. Pulling back
    // inside the disc cancels.
    // UI/UX Pro Max checks applied: 2 x 1.01-unit discs (>= 70 px, well over
    // 48 dp) as touch targets with a 1.35 x grab radius, 96 px header buttons,
    // teams told apart by emblem as well as colour (star vs ring), live aim and
    // power feedback while dragging, one or two animated elements at a time
    // (ball trail, goal burst), MotionInstant = reduced motion.
    public sealed partial class PocketArcadeApp
    {
        private const string SoccerRefModeKey = "soccer.ref.v1.mode";

        // Pass 2 (2026-11-30): colours are the serialized SpriteRenderer / material values [D].
        private static readonly Color SoccerRefPageColor = new Color32(0x51, 0xB1, 0x44, 255);   // field Background #51B144 (camera clear colour unknown [?])
        private static readonly Color SoccerRefBoards = Color.white;                             // Limits walls #FFFFFF
        private static readonly Color SoccerRefGrass = new Color32(0x51, 0xB1, 0x44, 255);       // Background #51B144
        private static readonly Color SoccerRefGrassAlt = new Color32(0x4D, 0xA7, 0x41, 255);    // Erba bands #4DA741
        private static readonly Color SoccerRefRed = new Color32(0xFF, 0x5F, 0x57, 255);         // bottom Player Circle #FF5F57
        private static readonly Color SoccerRefBlue = new Color32(0x00, 0xC2, 0xF0, 255);        // top Player Circle #00C2F0
        private static readonly Color SoccerRefRedNet = new Color32(0xFE, 0x5F, 0x57, 255);      // FloorGoalBackground #FE5F57
        private static readonly Color SoccerRefRedNetBack = new Color32(0xE2, 0x43, 0x3B, 255);  // FloorGoalDarkerBack #E2433B
        private static readonly Color SoccerRefBlueNet = new Color32(0x04, 0xC2, 0xF0, 255);     // CeilingGoalBackground #04C2F0
        private static readonly Color SoccerRefBlueNetBack = new Color32(0x01, 0xA9, 0xD1, 255); // Ceiling GoalRightStroke #01A9D1
        private static readonly Color SoccerRefNetLine = new Color32(255, 255, 255, 0x63);      // net Quads #FFFFFF63
        private static readonly Color SoccerRefGold = new Color32(0xFF, 0xBF, 0x2F, 255);        // swap Dots #FFBF2F
        private static readonly Color SoccerRefSwap = new Color32(0xFE, 0xC6, 0x43, 255);        // PlayerSwapEffect #FEC643
        private static readonly Color SoccerRefWeak = new Color32(0x3E, 0xCA, 0x79, 0x96);       // SoccerPlayer.weakColor
        private static readonly Color SoccerRefStrong = new Color32(0xC3, 0x4C, 0x60, 0x96);     // SoccerPlayer.strongColor

        private SoccerRefMatch _soccerRef;
        private SoccerRefView _soccerRefView;
        private static readonly Dictionary<string, Sprite> SoccerRefSprites = new Dictionary<string, Sprite>();

        private sealed class SoccerRefView
        {
            public int Session;
            public RectTransform Page, Field, Discs, Aim, Fx, Over;
            public RectTransform[] Disc, Shadow, Halo, Trail;
            public RectTransform Ball, BallShadow, BallGlow, Banner;
            public RectTransform AimBack, AimFront, AimCircle;
            public float BallSpin;
            public Text[] Scores;
            public float K, Cx, Cy;
            public int Drag = -1;                  // disc being aimed, -1 none
            public double AimAngle, AimPower;      // shot direction (deg) and power 0..1
            public Vector2 AimBackPoint;           // finger, page px
            public int AimDisc = -1;
            public bool Busy;
            public SoccerRefSim Sim;
            public double Clock, LastPop;
            public int SeenBallHits, SeenDiscHits;
            public bool GoalShown;
            public double[] FromX, FromY;          // reset glide start
            public float Glide = 1;
            public readonly List<Vector2> TrailPoints = new List<Vector2>();
            public readonly List<double> TrailTimes = new List<double>();
            public float Spin;
        }

        // For the lead: PLAY VS. BOT / PLAY VS. FRIEND on the setup screen.
        private void SetReferenceSoccerMode(bool vsBot) { SaveStore.SetInt(SoccerRefModeKey, vsBot ? 1 : 0); }

        private static string SoccerRefKey(int tier, bool vsBot) { return vsBot ? "soccer.ref.v1." + tier : "soccer.ref.v1.friend"; }
        private static int SoccerRefSeed() { return SaveStore.UsesIsolatedTestStorage ? 8282 : Environment.TickCount; }

        private SoccerRefMatch SoccerRefLoad(int tier, bool vsBot)
        {
            SoccerRefMatch m = null;
            if (_soccerRef != null && _soccerRef.VsBot == vsBot && (_soccerRef.Tier == tier || !vsBot)) m = _soccerRef;
            else
            {
                try { var save = SaveStore.Load<SoccerRefSave>(SoccerRefKey(tier, vsBot)); if (save != null) m = SoccerRefMatch.FromSave(save); }
                catch (ArgumentException) { m = null; }
                if (m != null && m.VsBot != vsBot) m = null;
            }
            if (m == null) m = SoccerRefMatch.New(tier, vsBot, 0, SoccerRefSeed());
            if (m.Over) m = m.Rematch();
            _soccerRef = m;
            SoccerRefStore();
            return m;
        }

        private void SoccerRefStore()
        {
            if (_soccerRef == null) return;
            SaveStore.Write(SoccerRefKey(_soccerRef.Tier, _soccerRef.VsBot), _soccerRef.ToSave());
        }

        // ---- procedural art (own drawings) ----

        private static Sprite SoccerRefSprite(string key, int size, Func<float, float, Color> shade)
        {
            Sprite cached;
            if (SoccerRefSprites.TryGetValue(key, out cached) && cached != null) return cached;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.name = "Soccer " + key; texture.wrapMode = TextureWrapMode.Clamp; texture.filterMode = FilterMode.Bilinear;
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    Color sum = new Color(0, 0, 0, 0);
                    for (int s = 0; s < 4; s++)
                    {
                        float u = ((x + .25f + .5f * (s & 1)) / size) * 2 - 1, v = ((y + .25f + .5f * (s >> 1)) / size) * 2 - 1;
                        Color c = shade(u, v);
                        sum.r += c.r * c.a; sum.g += c.g * c.a; sum.b += c.b * c.a; sum.a += c.a;
                    }
                    pixels[y * size + x] = sum.a <= 0 ? new Color32(0, 0, 0, 0) : (Color32)new Color(sum.r / sum.a, sum.g / sum.a, sum.b / sum.a, sum.a / 4);
                }
            texture.SetPixels32(pixels); texture.Apply(false, true);
            var sprite = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(.5f, .5f), 100);
            SoccerRefSprites[key] = sprite;
            return sprite;
        }

        private static bool SoccerRefInStar(float u, float v, float outer, float inner)
        {
            // Point in a five-pointed star (one point up), by its ten-vertex outline.
            bool inside = false;
            for (int i = 0, j = 9; i < 10; j = i++)
            {
                float ai = Mathf.PI / 2 + i * Mathf.PI / 5, aj = Mathf.PI / 2 + j * Mathf.PI / 5;
                float ri = i % 2 == 0 ? outer : inner, rj = j % 2 == 0 ? outer : inner;
                float xi = Mathf.Cos(ai) * ri, yi = Mathf.Sin(ai) * ri, xj = Mathf.Cos(aj) * rj, yj = Mathf.Sin(aj) * rj;
                if ((yi > v) != (yj > v) && u < (xj - xi) * (v - yi) / (yj - yi) + xi) inside = !inside;
            }
            return inside;
        }

        // Team disc, redrawn in the original's proportions [D]: flat face in the
        // team colour (Circle, diameter 2.02), black outer band from 0.748 to 1.0
        // of the radius (BordoCircle 278 px with a 208 px hole), white five-point
        // star about half the disc wide, nudged 0.02 up (StarCollect x 0.44).
        // Flat colours, no shading, like the original sprites. Own pixels.
        private static Sprite SoccerRefDiscSprite(int team)
        {
            Color face = team == 0 ? SoccerRefRed : SoccerRefBlue;
            return SoccerRefSprite("disc2." + team, 256, (u, v) =>
            {
                float r = Mathf.Sqrt(u * u + v * v);
                if (r > 1) return new Color(0, 0, 0, 0);
                Color c = r > .748f ? Color.black : face;
                if (r < .748f && SoccerRefInStar(u, v - .04f, .52f, .225f)) c = Color.white;
                c.a = Mathf.Clamp01((1 - r) * 128);
                return c;
            });
        }

        // Ball [D: "Ball White" / "Ball Black" materials with a black outline]:
        // white ball, black patches, thin black rim. The pattern turns as it rolls.
        private static Sprite SoccerRefBallSprite()
        {
            return SoccerRefSprite("ball2", 128, (u, v) =>
            {
                float r = Mathf.Sqrt(u * u + v * v);
                if (r > 1) return new Color(0, 0, 0, 0);
                Color c = Color.white;
                if (r > .86f) c = Color.black;
                else
                {
                    bool patch = SoccerRefInPentagon(u, v, 0, 0, .3f, 0);
                    for (int i = 0; i < 5 && !patch; i++)
                    {
                        float a = Mathf.PI / 2 + i * Mathf.PI * 2 / 5;
                        patch = SoccerRefInPentagon(u, v, Mathf.Cos(a) * .86f, Mathf.Sin(a) * .86f, .3f, Mathf.PI);
                    }
                    if (patch) c = Color.black;
                }
                c.a = Mathf.Clamp01((1 - r) * 96);
                return c;
            });
        }

        private static bool SoccerRefInPentagon(float u, float v, float cx, float cy, float radius, float turn)
        {
            float dx = u - cx, dy = v - cy;
            float a = Mathf.Atan2(dy, dx) - Mathf.PI / 2 - turn;
            float sector = Mathf.PI * 2 / 5;
            float local = Mathf.Repeat(a + sector / 2, sector) - sector / 2;
            float apothem = radius * Mathf.Cos(sector / 2);
            return Mathf.Sqrt(dx * dx + dy * dy) * Mathf.Cos(local) <= apothem;
        }

        // "Your piece" marker [D ActivePiece 185 px x 0.74 of the disc scale ->
        // 1.37 x the disc]: eight black rounded dashes on a thin ring. Own pixels.
        private const float SoccerRefHaloScale = 1.369f;
        private static Sprite SoccerRefHaloSprite()
        {
            return SoccerRefSprite("halo", 192, (u, v) =>
            {
                float r = Mathf.Sqrt(u * u + v * v);
                float band = Mathf.Abs(r - .95f);
                float ang = Mathf.Atan2(v, u) / (Mathf.PI * 2) * 8 + .25f;
                float f = Mathf.Abs((ang - Mathf.Floor(ang)) - .5f) * 2;          // 0 at dash centre .. 1 at gap centre
                float arc = f * Mathf.PI / 8 * .95f;                               // half-distance along the ring (in radius units)
                float gapEdge = .55f * Mathf.PI / 8 * .95f;
                float dist = arc > gapEdge ? Mathf.Sqrt((arc - gapEdge) * (arc - gapEdge) + band * band) : band;
                return new Color(0, 0, 0, Mathf.Clamp01((.045f - dist) * 120));
            });
        }

        // Thin ring; dashed = 10 gaps.
        private static Sprite SoccerRefRingSprite(bool dashed, float inner)
        {
            return SoccerRefSprite("ring" + (dashed ? "d" : "s") + inner.ToString("0.00"), 128, (u, v) =>
            {
                float r = Mathf.Sqrt(u * u + v * v);
                float a = Mathf.Clamp01((1 - r) * 50) * Mathf.Clamp01((r - inner) * 50);
                if (dashed)
                {
                    float ang = Mathf.Atan2(v, u) / (Mathf.PI * 2) * 10;
                    float f = ang - Mathf.Floor(ang);
                    a *= Mathf.Clamp01((.62f - Mathf.Abs(f - .5f) * 2 + .3f) * 8);
                }
                return new Color(1, 1, 1, a);
            });
        }

        private static Sprite SoccerRefSoftSprite()
        {
            return SoccerRefSprite("soft", 64, (u, v) =>
            {
                float r = Mathf.Sqrt(u * u + v * v);
                return new Color(1, 1, 1, Mathf.Clamp01(1 - r) * Mathf.Clamp01(1 - r));
            });
        }

        private RectTransform SoccerRefNode(Transform parent, string name, Sprite sprite, Color tint, float cx, float cy, float w, float h)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.transform.SetParent(parent, false);
            var image = go.GetComponent<Image>(); image.sprite = sprite; image.color = tint; image.raycastTarget = false;
            var rect = (RectTransform)go.transform;
            rect.anchorMin = rect.anchorMax = new Vector2(0, 1); rect.pivot = new Vector2(.5f, .5f);
            rect.anchoredPosition = new Vector2(cx, -cy); rect.sizeDelta = new Vector2(w, h);
            return rect;
        }

        private RectTransform SoccerRefBox(Transform parent, string name, Color tint, float cx, float cy, float w, float h, float radius)
        {
            var rect = SoccerRefNode(parent, name, null, tint, cx, cy, w, h);
            if (radius > 0) ReviewPlate(rect, tint, radius);
            rect.GetComponent<Image>().raycastTarget = false;
            return rect;
        }

        // World box (x0..x1, y0..y1) -> page node.
        private RectTransform SoccerRefWorldBox(SoccerRefView v, Transform parent, string name, Color tint, double x0, double y0, double x1, double y1, float radius)
        {
            var a = SoccerRefToPage(v, (x0 + x1) / 2, (y0 + y1) / 2);
            return SoccerRefBox(parent, name, tint, a.x, a.y, (float)Math.Abs(x1 - x0) * v.K, (float)Math.Abs(y1 - y0) * v.K, radius * v.K);
        }

        private void SoccerRefLine(Transform parent, string name, Vector2 a, Vector2 b, float thick, Color tint)
        {
            var d = b - a;
            float len = d.magnitude;
            if (len < 1) return;
            var line = Panel(parent, tint); line.name = name; line.GetComponent<Image>().raycastTarget = false;
            line.anchorMin = line.anchorMax = new Vector2(0, 1); line.pivot = new Vector2(0, .5f);
            line.anchoredPosition = new Vector2(a.x, -a.y); line.sizeDelta = new Vector2(len, thick);
            line.localRotation = Quaternion.Euler(0, 0, -Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
            ReviewPlate(line, tint, thick / 2);
        }

        private Vector2 SoccerRefToPage(SoccerRefView v, double x, double y) { return new Vector2(v.Cx + (float)x * v.K, v.Cy - (float)y * v.K); }
        private void SoccerRefToWorld(SoccerRefView v, Vector2 page, out double x, out double y) { x = (page.x - v.Cx) / v.K; y = (v.Cy - page.y) / v.K; }

        // ---- screen ----

        private void ShowReferenceSoccer()
        {
            int session = ++_screenSession;
            const string id = "82_SOCCERSTARS";
            const string prefix = "Soccer";
            bool vsBot = SaveStore.GetInt(SoccerRefModeKey, 1) != 0;
            int tier = Mathf.Clamp(ReferenceDifficultyFor(id), 0, SoccerRefMatch.Tiers - 1);
            var m = SoccerRefLoad(tier, vsBot);
            string tierName = SortDifficultyNames[m.Tier];

            var page = ReviewPage(SoccerRefPageColor, "Reference.Soccer");
            _versusBlendTokens.Clear();
            var v = new SoccerRefView { Session = session, Page = page };
            _soccerRefView = v;
            float H = ReviewHeight;

            // [D] camera: CameraTargetWidth 19 with the aspect clamped to 0.4 ->
            // orthographic size 23.75 -> 33.94 px per unit on a 720 x 1612 page,
            // centred on the screen. [I] the pitch is pushed below the shell's
            // score bar when the screen is too short to keep the original centre.
            float top = 215, bottom = 16;
            v.K = Mathf.Min(720f / 21.22f, (H - top - bottom) / 37.72f);
            v.Cx = 360; v.Cy = Mathf.Max(H / 2, top + 18.86f * v.K);

            v.Field = VersusLayer(page, "Soccer.Field");
            SoccerRefBuildField(v);
            v.Aim = VersusLayer(page, "Soccer.Aim");
            v.Discs = VersusLayer(page, "Soccer.Discs");
            v.Over = VersusLayer(page, "Soccer.Nets");
            SoccerRefBuildNets(v);
            v.Fx = VersusLayer(page, "Soccer.Fx");
            SoccerRefBuildPieces(v, m);
            SoccerRefBuildAim(v);

            // Input surface over the pitch.
            var touchGo = new GameObject("Soccer.Touch", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(SoccerRefTouch));
            touchGo.transform.SetParent(page, false);
            Place((RectTransform)touchGo.transform, 0, 0, 720, H);
            touchGo.GetComponent<Image>().color = new Color(0, 0, 0, 0);
            var touch = touchGo.GetComponent<SoccerRefTouch>();
            touch.Down = p => SoccerRefPress(v, p);
            touch.Drag = p => SoccerRefMove(v, p);
            touch.Up = () => SoccerRefRelease(v);

            // Header.
            _back = () => BackToLobby(id);
            if (vsBot)
            {
                ReviewCircle(page, prefix + ".Back", "chevron0", null, 19, 112, 96, Color.white, ReviewPink, () => BackToLobby(id));
                ReviewCircle(page, prefix + ".Restart", "restart", null, 605, 112, 96, Color.white, ReviewPink, () =>
                {
                    if (v.Busy || _soccerRef.Over) return;
                    VersusConfirm(prefix, "Restart game?", "The current match will be lost.", () =>
                    {
                        var old = _soccerRef;
                        var fresh = SoccerRefMatch.New(old.Tier, old.VsBot, old.First, SoccerRefSeed());
                        fresh.Wins = new[] { old.Wins[0], old.Wins[1] };
                        _soccerRef = fresh; SoccerRefStore(); ShowReferenceSoccer();
                        AnalyticsRestart(id);
                    });
                });
                v.Scores = VersusScoreBar(page, tierName, m.Score[0], m.Score[1], "YOU", "BOT");
            }
            else v.Scores = VersusFriendHud(page, prefix, 2, 0, m.Score[0], m.Score[1], () => BackToLobby(id));

            touchGo.transform.SetSiblingIndex(v.Fx.GetSiblingIndex() + 1);
            var driver = touchGo.AddComponent<SoccerRefDriver>();
            driver.Tick = dt => SoccerRefTick(v, dt);

            SoccerRefDraw(v);
            SoccerRefLog(v, "open");
            if (MotionInstant) SoccerRefStartTurn(v);
            else VersusAfter(session, .35f, () => SoccerRefStartTurn(v));
        }

        // Pitch from the decoded GameFieldShapes / Limits sprites [D]: grass
        // 19.48 x 32.3 (#51B144), five 3.2-unit bands + one 1.15-unit band
        // (#4DA741), 0.304-thick white lines, centre ring 3.64 across, penalty
        // boxes 10.41 wide ending 12.92 from the centre, penalty arcs (ring 3.94
        // across at 13.7) showing only outside the box [I mask reading], white
        // boards 0.8 thick, goals tinted with the defending team's colour.
        private void SoccerRefBuildField(SoccerRefView v)
        {
            Transform f = v.Field;
            float k = v.K;
            SoccerRefWorldBox(v, f, "Soccer.Grass", SoccerRefGrass, -9.74, -16.15, 9.74, 16.15, 0);
            foreach (double cy in new[] { 13.39, 7.39, 1.39, -4.61, -10.61 })
                SoccerRefWorldBox(v, f, "Soccer.Band", SoccerRefGrassAlt, -9.74, cy - 1.6, 9.74, cy + 1.6, 0);
            SoccerRefWorldBox(v, f, "Soccer.Band", SoccerRefGrassAlt, -9.74, -15.58 - .574, 9.74, -15.58 + .574, 0);
            // Goal backgrounds sit under the discs (sorting order 0); nets and frames go above (order 499).
            for (int sy = -1; sy <= 1; sy += 2)
            {
                bool topGoal = sy > 0;
                SoccerRefWorldBox(v, f, "Soccer.GoalBack", topGoal ? SoccerRefBlueNet : SoccerRefRedNet, -3.45, sy * 16.15, 3.45, sy * 18.81, 0);
                if (topGoal) SoccerRefWorldBox(v, f, "Soccer.GoalDeep", SoccerRefBlueNetBack, -3.555, 17.035, 3.555, 18.725, 0);
                else SoccerRefWorldBox(v, f, "Soccer.GoalDeep", SoccerRefRedNetBack, -3.48, -17.055, 3.48, -18.605, 0);
            }
            // Markings.
            Color line = Color.white;
            SoccerRefWorldBox(v, f, "Soccer.Line.Centre", line, -9.74, -.152, 9.74, .152, 0);
            var centre = SoccerRefToPage(v, 0, 0);
            float cd = 3.64f * k;
            SoccerRefNode(f, "Soccer.Line.Circle", SoccerRefRingSprite(false, .85f), line, centre.x, centre.y, cd, cd);
            for (int sy = -1; sy <= 1; sy += 2)
            {
                SoccerRefWorldBox(v, f, "Soccer.Line.Box", line, -5.205, sy * 12.768, 5.205, sy * 13.072, 0);
                for (int sx = -1; sx <= 1; sx += 2)
                    SoccerRefWorldBox(v, f, "Soccer.Line.Box", line, sx * 4.908, sy * 13.025, sx * 5.212, sy * 16.575, 0);
                // Penalty arc: only the part outside the box shows.
                var clipTop = SoccerRefToPage(v, -2.2, sy > 0 ? 12.768 : -11.6);
                var clip = new GameObject("Soccer.Line.ArcClip", typeof(RectTransform), typeof(RectMask2D)).GetComponent<RectTransform>();
                clip.SetParent(f, false);
                float clipH = (float)(12.768 - 11.6) * k;
                Place(clip, clipTop.x, clipTop.y, 4.4f * k, clipH);
                var arcCentre = SoccerRefToPage(v, 0, sy * 13.7);
                float ad = 3.94f * k;
                SoccerRefNode(clip, "Soccer.Line.Arc", SoccerRefRingSprite(false, .85f), line, arcCentre.x - clipTop.x, arcCentre.y - clipTop.y, ad, ad);
            }
            // Boards: side walls x +-9.32..10.12 and end boards from x 3.12 out, 0.8 thick.
            for (int sx = -1; sx <= 1; sx += 2)
            {
                SoccerRefWorldBox(v, f, "Soccer.Board", SoccerRefBoards, sx * 9.32, -16.55, sx * 10.12, 16.55, 0);
                for (int sy = -1; sy <= 1; sy += 2)
                    SoccerRefWorldBox(v, f, "Soccer.Board", SoccerRefBoards, sx * 3.12, sy * 15.9, sx * 10.12, sy * 16.7, 0);
            }
        }

        // Nets and goal frames above the discs and ball [D sorting order 499]:
        // three horizontal and sixteen vertical 0.118-thick lines (#FFFFFF63),
        // white back bar, side bars, posts, crossbar line (0.17) and goal line (0.304).
        private void SoccerRefBuildNets(SoccerRefView v)
        {
            Transform f = v.Over;
            for (int sy = -1; sy <= 1; sy += 2)
            {
                foreach (double y in new[] { 17.4, 17.8, 18.2 })
                    SoccerRefWorldBox(v, f, "Soccer.NetLine", SoccerRefNetLine, -3.38, sy * (y - .059), 3.38, sy * (y + .059), 0);
                for (int i = 0; i < 16; i++)
                {
                    double x = -3.0 + i * .4;
                    SoccerRefWorldBox(v, f, "Soccer.NetLine", SoccerRefNetLine, x - .059, sy * 17.11, x + .059, sy * 18.47, 0);
                }
                SoccerRefWorldBox(v, f, "Soccer.GoalFrame", Color.white, -3.64, sy * 18.48, 3.64, sy * 18.86, 0);
                for (int sx = -1; sx <= 1; sx += 2)
                {
                    SoccerRefWorldBox(v, f, "Soccer.GoalFrame", Color.white, sx * 3.38, sy * 17.12, sx * 3.78, sy * 18.86, 0);
                    SoccerRefWorldBox(v, f, "Soccer.Post", Color.white, sx * 3.31, sy * 16.165, sx * 3.71, sy * 17.155, .2f);
                }
                SoccerRefWorldBox(v, f, "Soccer.CrossBar", Color.white, -3.64, sy * 16.945, 3.64, sy * 17.115, 0);
                SoccerRefWorldBox(v, f, "Soccer.GoalLine", Color.white, -3.665, sy * 15.898, 3.665, sy * 16.202, 0);
            }
        }

        private void SoccerRefBuildPieces(SoccerRefView v, SoccerRefMatch m)
        {
            float k = v.K;
            int n = m.Discs.Length;
            v.Disc = new RectTransform[n]; v.Shadow = new RectTransform[n]; v.Halo = new RectTransform[10];
            // [D] disc shadow #0000003F the disc's size, offset (0.28, -0.28); ball
            // shadow #00000022 1.05 across offset (0.18, -0.21) and a yellow glow
            // #F9FF0022 2.7 across round the ball.
            float glow = 2.7f * k;
            v.BallGlow = SoccerRefNode(v.Discs, "Soccer.BallGlow", ReviewDisc(), new Color32(0xF9, 0xFF, 0x00, 0x22), 0, 0, glow, glow);
            for (int i = 0; i < n; i++)
            {
                bool ball = i == SoccerRefField.Ball;
                float d = ball ? 1.05f * k : (float)(2 * m.Discs[i].R) * k;
                v.Shadow[i] = SoccerRefNode(v.Discs, "Soccer.Shadow." + i, ReviewDisc(), ball ? new Color32(0, 0, 0, 0x22) : new Color32(0, 0, 0, 0x3F), 0, 0, d, d);
            }
            for (int i = 0; i < 10; i++)
            {
                // [D] ActivePiece marker on each disc of the side to play: spins, scales in over 0.4 s.
                float d = (float)(2 * m.Discs[i].R) * k * SoccerRefHaloScale;
                v.Halo[i] = SoccerRefNode(v.Discs, "Soccer.Halo." + i, SoccerRefHaloSprite(), Color.white, 0, 0, d, d);
                v.Halo[i].gameObject.SetActive(false);
            }
            v.Trail = new RectTransform[14];
            for (int i = 0; i < v.Trail.Length; i++)
            {
                var seg = Panel(v.Discs, Color.white); seg.name = "Soccer.Trail." + i; seg.GetComponent<Image>().raycastTarget = false;
                seg.anchorMin = seg.anchorMax = new Vector2(0, 1); seg.pivot = new Vector2(0, .5f);
                seg.gameObject.SetActive(false);
                v.Trail[i] = seg;
            }
            for (int i = 0; i < 10; i++)
            {
                float d = (float)(2 * m.Discs[i].R) * k;
                v.Disc[i] = SoccerRefNode(v.Discs, "Soccer.Disc." + i, SoccerRefDiscSprite(SoccerRefMatch.TeamOf(i)), Color.white, 0, 0, d, d);
            }
            float bd = .95f * k;
            v.Ball = SoccerRefNode(v.Discs, "Soccer.Ball", SoccerRefBallSprite(), Color.white, 0, 0, bd, bd);
            v.Disc[SoccerRefField.Ball] = v.Ball;
            v.BallShadow = v.Shadow[SoccerRefField.Ball];
        }

        // Aim [D]: "Aim/Circle" (white Circle under the disc, up to maxCircleScale 4),
        // "Triangle Back" (LineRenderer width 1 -> 0, white fading out) toward the
        // finger and "Line Front" (width 1, white fading out) up to 6 units ahead,
        // tinted from weakColor #3ECA7996 to strongColor #C34C6096 by power.
        private void SoccerRefBuildAim(SoccerRefView v)
        {
            v.AimCircle = SoccerRefNode(v.Aim, "Soccer.AimCircle", ReviewDisc(), Color.white, 0, 0, 10, 10);
            v.AimBack = SoccerRefNode(v.Aim, "Soccer.AimBack", SoccerRefTriangleSprite(), Color.white, 0, 0, 10, 10);
            v.AimBack.pivot = new Vector2(0, .5f);
            v.AimFront = SoccerRefNode(v.Aim, "Soccer.AimFront", SoccerRefFadeSprite(), Color.white, 0, 0, 10, 10);
            v.AimFront.pivot = new Vector2(0, .5f);
            v.Aim.gameObject.SetActive(false);
        }

        // Band fading from opaque (left) to clear (right).
        private static Sprite SoccerRefFadeSprite()
        {
            return SoccerRefSprite("fade", 64, (u, v) => new Color(1, 1, 1, Mathf.Clamp01((1 - u) / 2) * Mathf.Clamp01((1 - Mathf.Abs(v)) * 40)));
        }

        // Triangle from full width (left) to a point (right), fading out.
        private static Sprite SoccerRefTriangleSprite()
        {
            return SoccerRefSprite("tri", 64, (u, v) =>
            {
                float t = (u + 1) / 2, half = 1 - t;
                return new Color(1, 1, 1, Mathf.Clamp01((half - Mathf.Abs(v)) * 40) * (1 - t));
            });
        }

        private void SoccerRefLog(SoccerRefView v, string what)
        {
            var m = _soccerRef;
            string turn = m.Over ? "over" : m.VsBot ? (m.Current == 0 ? "you" : "bot") : (m.Current == 0 ? "red" : "blue");
            Debug.Log("ReferenceSoccer " + what + " tier=" + SortDifficultyNames[m.Tier] + " mode=" + (m.VsBot ? "bot" : "friend") + " score=" + m.Score[0] + "-" + m.Score[1]
                + " turn=" + turn + " shots=" + m.Shots + " formation=" + m.FormationOf[0] + "/" + m.FormationOf[1] + " event=" + (m.LastEvent == "" ? "-" : m.LastEvent)
                + " ball=" + m.Ball.X.ToString("0.0") + "," + m.Ball.Y.ToString("0.0") + " winner=" + m.Winner + " wins=" + m.Wins[0] + "-" + m.Wins[1]);
        }

        // ---- drawing ----

        private bool SoccerRefHumanTurn(SoccerRefView v)
        {
            var m = _soccerRef;
            return v.Session == _screenSession && !m.Over && !v.Busy && (!m.VsBot || m.Current == 0);
        }

        private void SoccerRefDraw(SoccerRefView v)
        {
            var m = _soccerRef;
            float k = v.K;
            float g = v.Glide < 1 ? 1 - (1 - v.Glide) * (1 - v.Glide) : 1;
            for (int i = 0; i < m.Discs.Length; i++)
            {
                var d = m.Discs[i];
                double x = d.X, y = d.Y;
                if (v.Glide < 1 && v.FromX != null) { x = v.FromX[i] + (d.X - v.FromX[i]) * g; y = v.FromY[i] + (d.Y - v.FromY[i]) * g; }
                var p = SoccerRefToPage(v, x, y);
                v.Disc[i].anchoredPosition = new Vector2(p.x, -p.y);
                if (d.IsBall)
                {
                    // [D] ball shadow offset (0.18, -0.21), glow centred; the pattern turns as it rolls.
                    v.Shadow[i].anchoredPosition = new Vector2(p.x + .18f * k, -(p.y + .21f * k));
                    v.BallGlow.anchoredPosition = new Vector2(p.x, -p.y);
                    v.Ball.localRotation = Quaternion.Euler(0, 0, v.BallSpin);
                    continue;
                }
                // [D] disc shadow offset (0.14, -0.14) x 2.02.
                v.Shadow[i].anchoredPosition = new Vector2(p.x + .283f * k, -(p.y + .283f * k));
                bool mine = SoccerRefMatch.TeamOf(i) == m.Current;
                v.Halo[i].anchoredPosition = new Vector2(p.x, -p.y);
                bool halo = mine && !m.Over && !v.Busy && v.Sim == null && (!m.VsBot || m.Current == 0) && (v.Drag < 0 || v.Drag == i);
                if (halo && !v.Halo[i].gameObject.activeSelf)
                {
                    v.Halo[i].gameObject.SetActive(true);
                    // [D] ActivePiece Transizione: scale in from 0 over 0.4 s.
                    if (!MotionInstant) { var h = v.Halo[i]; h.localScale = Vector3.zero; VersusAnimate(v.Session, 0, .4f, t => { if (h != null) { float s = 1 - (1 - t) * (1 - t); h.localScale = new Vector3(s, s, 1); } }, null); }
                }
                else if (!halo && v.Halo[i].gameObject.activeSelf) v.Halo[i].gameObject.SetActive(false);
            }
            if (v.Scores != null)
            {
                if (v.Scores.Length > 0 && v.Scores[0] != null) v.Scores[0].text = m.Score[0].ToString();
                if (v.Scores.Length > 1 && v.Scores[1] != null) v.Scores[1].text = m.Score[1].ToString();
            }
            SoccerRefDrawAim(v);
        }

        private void SoccerRefDrawAim(SoccerRefView v)
        {
            bool show = v.AimDisc >= 0 && v.AimPower > 0;
            v.Aim.gameObject.SetActive(show);
            if (!show) return;
            var m = _soccerRef;
            var disc = m.Discs[v.AimDisc];
            float k = v.K;
            var c = SoccerRefToPage(v, disc.X, disc.Y);
            float p = (float)v.AimPower;
            Color tint = Color.Lerp(SoccerRefWeak, SoccerRefStrong, p);
            // Power circle under the disc, growing toward maxCircleScale 4 [D]; translucent tint [I].
            float circle = (float)(2 * disc.R) * k * (1 + 3 * p);
            v.AimCircle.anchoredPosition = new Vector2(c.x, -c.y);
            v.AimCircle.sizeDelta = new Vector2(circle, circle);
            v.AimCircle.GetComponent<Image>().color = new Color(tint.r, tint.g, tint.b, tint.a * .45f);
            // Triangle back toward the finger (width 1 -> 0, up to maxDragDistance 4).
            double a = v.AimAngle * Math.PI / 180;
            float dx = (float)Math.Cos(a), dy = (float)Math.Sin(a);
            float back = p * (float)SoccerRefField.MaxDrag * k;
            v.AimBack.anchoredPosition = new Vector2(c.x, -c.y);
            v.AimBack.sizeDelta = new Vector2(Mathf.Max(1, back), 1f * k);
            v.AimBack.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(-dy, -dx) * Mathf.Rad2Deg);
            v.AimBack.GetComponent<Image>().color = Color.white;
            // Front line in the shot direction (width 1, up to maxFrontLength 6), tinted by power.
            float front = p * (float)SoccerRefField.FrontLength * k;
            var start = SoccerRefToPage(v, disc.X + dx * disc.R, disc.Y + dy * disc.R);
            v.AimFront.anchoredPosition = new Vector2(start.x, -start.y);
            v.AimFront.sizeDelta = new Vector2(Mathf.Max(1, front), 1f * k);
            v.AimFront.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(dy, dx) * Mathf.Rad2Deg);
            v.AimFront.GetComponent<Image>().color = new Color(tint.r, tint.g, tint.b, Mathf.Clamp01(tint.a * 1.5f));
        }

        // ---- input ----

        private void SoccerRefPress(SoccerRefView v, Vector2 p)
        {
            if (!SoccerRefHumanTurn(v)) return;
            var m = _soccerRef;
            double wx, wy; SoccerRefToWorld(v, p, out wx, out wy);
            int best = -1; double bd = double.MaxValue;
            for (int i = m.Current * 5; i < m.Current * 5 + 5; i++)
            {
                var d = m.Discs[i];
                double dx = wx - d.X, dy = wy - d.Y, dist = dx * dx + dy * dy, grab = d.R * 1.35;
                if (dist < grab * grab && dist < bd) { bd = dist; best = i; }
            }
            if (best < 0) return;
            v.Drag = best; v.AimDisc = best; v.AimPower = 0; v.AimBackPoint = p;
            VersusDropTurnArc(v.Session, v.Page, .2f);
            Play(Sfx.Tap);
            SoccerRefDraw(v);
        }

        private void SoccerRefMove(SoccerRefView v, Vector2 p)
        {
            if (!SoccerRefHumanTurn(v) || v.Drag < 0) return;
            var disc = _soccerRef.Discs[v.Drag];
            double wx, wy; SoccerRefToWorld(v, p, out wx, out wy);
            double dx = wx - disc.X, dy = wy - disc.Y, dist = Math.Sqrt(dx * dx + dy * dy);
            v.AimBackPoint = p;
            v.AimPower = SoccerRefField.SpeedForDrag(dist) / SoccerRefField.MaxSpeed;
            if (dist > 1e-6) v.AimAngle = Math.Atan2(-dy, -dx) * 180 / Math.PI;
            SoccerRefDrawAim(v);
        }

        private void SoccerRefRelease(SoccerRefView v)
        {
            int disc = v.Drag; v.Drag = -1;
            if (!SoccerRefHumanTurn(v) || disc < 0) { v.AimDisc = -1; if (v.Session == _screenSession) SoccerRefDrawAim(v); return; }
            double power = v.AimPower;
            v.AimPower = 0; v.AimDisc = -1;
            if (power > 0) { SoccerRefKickStart(v, disc, v.AimAngle, power); return; }
            SoccerRefDraw(v);
        }

        // Test hook: one human kick (disc index, angle in degrees, power 0..1), resolved at once under MotionInstant.
        private void SoccerRefTestKick(int disc, float angle, float power)
        {
            var v = _soccerRefView;
            if (v == null || !SoccerRefHumanTurn(v) || !_soccerRef.CanKick(disc)) return;
            SoccerRefKickStart(v, disc, angle, Mathf.Clamp01(power));
        }

        // ---- kicks ----

        private void SoccerRefKickStart(SoccerRefView v, int disc, double angle, double power)
        {
            var m = _soccerRef;
            if (m.Over || power <= 0 || !m.CanKick(disc)) return;
            v.Busy = true;
            Play(Sfx.Place);
            v.Sim = m.Begin(disc, angle, power);
            v.Clock = 0; v.SeenBallHits = 0; v.SeenDiscHits = 0; v.GoalShown = false; v.LastPop = -1;
            SoccerRefClearTrail(v);
            VersusDropTurnArc(v.Session, v.Page, .15f);
            SoccerRefLog(v, "kick disc=" + disc + " angle=" + angle.ToString("0.0") + " power=" + power.ToString("0.00"));
            SoccerRefDraw(v);
            if (MotionInstant)
            {
                v.Sim.RunToEnd(20000);
                SoccerRefFinishKick(v);
            }
        }

        private void SoccerRefTick(SoccerRefView v, float dt)
        {
            if (v.Session != _screenSession) return;
            // Rotating "your piece" markers ([D] ActivePiece circle with a rotation component).
            v.Spin = (v.Spin + dt * 54) % 360;          // [I] reading of Rotazione z 0.9 per frame
            for (int i = 0; i < 10; i++) if (v.Halo[i].gameObject.activeSelf) v.Halo[i].localRotation = Quaternion.Euler(0, 0, -v.Spin);
            if (v.Sim == null || MotionInstant) return;
            v.Clock += dt;
            int steps = 0; bool running = true;
            while (v.Clock >= SoccerRefField.Step && steps < 12)
            {
                v.Clock -= SoccerRefField.Step; steps++;
                running = v.Sim.Step();
                if (!running) break;
            }
            var shot = v.Sim.Shot;
            if (shot.BallHits > v.SeenBallHits)
            {
                v.SeenBallHits = shot.BallHits;
                if (shot.Time - v.LastPop > .08) { Play(Sfx.Pop); v.LastPop = shot.Time; SoccerRefHitFx(v); }
            }
            if (shot.DiscHits > v.SeenDiscHits) { v.SeenDiscHits = shot.DiscHits; Play(Sfx.Tap); }
            if (shot.Goal >= 0 && !v.GoalShown) { v.GoalShown = true; SoccerRefGoalFx(v, shot.Goal, shot.Goal != SoccerRefMatch.TeamOf(shot.Kicker)); }
            v.BallSpin -= (float)(_soccerRef.Ball.VX * dt * 140);
            SoccerRefTrail(v);
            SoccerRefDraw(v);
            if (!running) SoccerRefFinishKick(v);
        }

        // Ball trail [D TrailRenderer: time 0.25 s, width 1 -> 0, white alpha 1 -> 0]:
        // segments between the ball positions of the last quarter second.
        private void SoccerRefTrail(SoccerRefView v)
        {
            var ball = _soccerRef.Ball;
            var p = SoccerRefToPage(v, ball.X, ball.Y);
            double now = v.Sim != null ? v.Sim.Shot.Time : 0;
            if (v.TrailPoints.Count == 0 || (v.TrailPoints[0] - p).magnitude > .1f * v.K) { v.TrailPoints.Insert(0, p); v.TrailTimes.Insert(0, now); }
            while (v.TrailTimes.Count > 0 && now - v.TrailTimes[v.TrailTimes.Count - 1] > .25) { v.TrailTimes.RemoveAt(v.TrailTimes.Count - 1); v.TrailPoints.RemoveAt(v.TrailPoints.Count - 1); }
            while (v.TrailPoints.Count > v.Trail.Length + 1) { v.TrailPoints.RemoveAt(v.TrailPoints.Count - 1); v.TrailTimes.RemoveAt(v.TrailTimes.Count - 1); }
            for (int i = 0; i < v.Trail.Length; i++)
            {
                bool on = i + 1 < v.TrailPoints.Count;
                v.Trail[i].gameObject.SetActive(on);
                if (!on) continue;
                Vector2 a = v.TrailPoints[i], b = v.TrailPoints[i + 1];
                float age = (float)((now - v.TrailTimes[i]) / .25);
                float w = Mathf.Max(1, (1 - age) * 1f * v.K * .95f);
                var d = b - a;
                v.Trail[i].anchoredPosition = new Vector2(a.x, -a.y);
                v.Trail[i].sizeDelta = new Vector2(d.magnitude + w * .5f, w);
                v.Trail[i].localRotation = Quaternion.Euler(0, 0, -Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
                v.Trail[i].GetComponent<Image>().color = new Color(1, 1, 1, Mathf.Clamp01(1 - age) * .9f);
            }
        }

        private void SoccerRefClearTrail(SoccerRefView v)
        {
            v.TrailPoints.Clear(); v.TrailTimes.Clear();
            foreach (var t in v.Trail) t.gameObject.SetActive(false);
        }

        // Small white burst where a disc meets the ball ([D] BallHit object; its particle values are not in this prefab [?]).
        private void SoccerRefHitFx(SoccerRefView v)
        {
            if (MotionInstant) return;
            var ball = _soccerRef.Ball;
            var p = SoccerRefToPage(v, ball.X, ball.Y);
            for (int i = 0; i < 6; i++)
            {
                double a = i * Math.PI / 3 + .4;
                var dot = NutsFxImage(v.Fx, ReviewDisc(), Color.white, p.x, p.y, .22f * v.K, .22f * v.K);
                var fx = dot.gameObject.AddComponent<NutsFxParticle>();
                fx.Velocity = new Vector2((float)Math.Cos(a) * 4 * v.K, (float)Math.Sin(a) * 4 * v.K);
                fx.Life = .3f; fx.FadeOut = .25f;
            }
        }

        // Turn change [D PlayerSwapEffect on each disc of the side to play]: a
        // #FEC643 flash growing 0.29 -> 1 over 0.4 s, seven white puffs (alpha
        // 0.38 -> 0, 1-1.5 s) drifting out, five #FFBF2F dots drawn in from 1.17
        // disc-scales over 0.68 s. Spatial mapping of the particle values is [I].
        private void SoccerRefSwapFx(SoccerRefView v, int team)
        {
            if (MotionInstant) return;
            var m = _soccerRef;
            float k = v.K;
            var rng = new System.Random(m.Shots * 7 + team);
            for (int i = team * 5; i < team * 5 + 5; i++)
            {
                var d = m.Discs[i];
                var c = SoccerRefToPage(v, d.X, d.Y);
                float size = (float)(2 * d.R) * k * 1.43f;
                var flash = NutsFxImage(v.Fx, ReviewDisc(), new Color(SoccerRefSwap.r, SoccerRefSwap.g, SoccerRefSwap.b, 0), c.x, c.y, size, size);
                var img = flash.GetComponent<Image>();
                VersusAnimate(v.Session, 0, .4f, t =>
                {
                    if (flash == null) return;
                    float s = Mathf.Lerp(.292f, 1, t);
                    flash.localScale = new Vector3(s, s, 1);
                    img.color = new Color(SoccerRefSwap.r, SoccerRefSwap.g, SoccerRefSwap.b, t < .47f ? .85f : .85f * (1 - (t - .47f) / .53f));
                }, () => { if (flash != null) Destroy(flash.gameObject); });
                for (int n = 0; n < 7; n++)
                {
                    double a = rng.NextDouble() * Math.PI * 2;
                    var puff = NutsFxImage(v.Fx, ReviewDisc(), new Color(1, 1, 1, .38f), c.x, c.y, size * .5f, size * .5f);
                    var fx = puff.gameObject.AddComponent<NutsFxParticle>();
                    float sp = (1.2f + (float)rng.NextDouble()) * k;
                    fx.Velocity = new Vector2((float)Math.Cos(a) * sp, (float)Math.Sin(a) * sp);
                    fx.Life = 1f + (float)rng.NextDouble() * .5f; fx.Grow = 1; fx.FadeIn = .01f; fx.FadeOut = .9f; fx.StartAlpha = .38f;
                }
                for (int n = 0; n < 5; n++)
                {
                    double a = n * Math.PI * 2 / 5 + rng.NextDouble();
                    float r = (float)(1.17 * 2 * d.R) * k;
                    var dot = NutsFxImage(v.Fx, ReviewDisc(), SoccerRefGold, c.x + (float)Math.Cos(a) * r, c.y - (float)Math.Sin(a) * r, .45f * k, .45f * k);
                    var fx = dot.gameObject.AddComponent<NutsFxParticle>();
                    fx.Velocity = new Vector2(-(float)Math.Cos(a) * r / .68f, -(float)Math.Sin(a) * r / .68f);
                    fx.Life = .68f; fx.FadeIn = .2f; fx.FadeOut = .3f;
                }
            }
        }

        // Goal [D]: GoalInfo - a black band (Square #000000, 9.05 units deep across
        // the pitch) fading in over 2 s and the white goal word growing from 0
        // over 2 s with a shake - plus GoalEffect/Finish streams from both posts
        // (14/s for 1 s, speed 16-48, life 0.5-1, size 0.2-1, white, 25 degree cone).
        private void SoccerRefGoalFx(SoccerRefView v, int scorer, bool own)
        {
            var m = _soccerRef;
            Play(own ? Sfx.Bad : Sfx.Good);
            SoccerRefBanner(v, own ? Loc.T("OWN GOAL!") : Loc.T("GOAL!"));
            Debug.Log("ReferenceSoccer goal scorer=" + scorer + " own=" + (own ? 1 : 0));
            if (MotionInstant) return;
            double sy = scorer == 0 ? 1 : -1;      // team 0 scores in the top net
            var rng = new System.Random(m.Shots * 13 + scorer);
            float k = v.K;
            for (int side = -1; side <= 1; side += 2)
            {
                var at = SoccerRefToPage(v, side * 3.5, sy * 16.84);
                for (int i = 0; i < 14; i++)
                {
                    double a = (sy > 0 ? -Math.PI / 2 : Math.PI / 2) + (rng.NextDouble() - .5) * (50 * Math.PI / 180);
                    float speed = (16 + (float)rng.NextDouble() * 32) * k;
                    float size = (.2f + (float)rng.NextDouble() * .8f) * k;
                    var bit = NutsFxImage(v.Fx, ReviewDisc(), Color.white, at.x + (float)(rng.NextDouble() - .5) * 2.58f * k, at.y, size, size);
                    var fx = bit.gameObject.AddComponent<NutsFxParticle>();
                    fx.Velocity = new Vector2((float)Math.Cos(a) * speed, (float)Math.Sin(a) * speed);
                    fx.Delay = i / 14f; fx.Life = .5f + (float)rng.NextDouble() * .5f; fx.FadeIn = .01f; fx.FadeOut = .15f;
                }
            }
        }

        private void SoccerRefBanner(SoccerRefView v, string title)
        {
            if (v.Banner != null) Destroy(v.Banner.gameObject);
            var holder = new GameObject("Soccer.Banner", typeof(RectTransform), typeof(CanvasGroup)).GetComponent<RectTransform>();
            holder.SetParent(v.Page, false); Place(holder, 0, 0, 720, ReviewHeight);
            holder.GetComponent<CanvasGroup>().blocksRaycasts = false;
            v.Banner = holder;
            float band = 9.05f * v.K;
            var plate = SoccerRefBox(holder, "Soccer.Banner.Plate", new Color(0, 0, 0, 0), 360, v.Cy, 720, band, 0);
            var plateImage = plate.GetComponent<Image>();
            var words = new GameObject("Soccer.Banner.Words", typeof(RectTransform)).GetComponent<RectTransform>();
            words.SetParent(holder, false); PlaceCentered(words, 0, v.Cy - band / 2, 720, band);
            var head = ReviewText(words, title, 20, 0, 680, band, 150, Color.white);
            head.alignment = TextAnchor.MiddleCenter; head.raycastTarget = false; head.name = "Soccer.Banner.Title";
            head.resizeTextForBestFit = true; head.resizeTextMinSize = 40; head.resizeTextMaxSize = 150;
            if (MotionInstant) { plateImage.color = new Color(0, 0, 0, .85f); Destroy(holder.gameObject, .1f); v.Banner = null; return; }
            words.localScale = Vector3.zero;
            VersusAnimate(v.Session, 0, (float)SoccerRefField.GoalDelay, t =>
            {
                if (holder == null) return;
                // Fast-in curves [I]: the band darkens quickly, the word overshoots then settles, shaking a little.
                plateImage.color = new Color(0, 0, 0, .85f * Mathf.Clamp01(t * 4));
                float e = Mathf.Clamp01(t * 3), s = 1 + 2.2f * Mathf.Pow(e - 1, 3) + 1.2f * Mathf.Pow(e - 1, 2);
                words.localScale = new Vector3(s, s, 1);
                words.anchoredPosition = new Vector2(360 + Mathf.Sin(t * 90) * 4 * (1 - t), -v.Cy + Mathf.Cos(t * 70) * 3 * (1 - t));
            }, null);
            VersusFade(v.Session, holder.GetComponent<CanvasGroup>(), 0, .25f, (float)SoccerRefField.GoalDelay + .3f, true);
        }

        private void SoccerRefFinishKick(SoccerRefView v)
        {
            var m = _soccerRef;
            var sim = v.Sim;
            if (sim == null) return;
            v.Sim = null;
            if (MotionInstant && sim.Shot.Goal >= 0) SoccerRefGoalFx(v, sim.Shot.Goal, sim.Shot.Goal != SoccerRefMatch.TeamOf(sim.Shot.Kicker));
            var before = m.CopyDiscs();
            bool goal = m.Resolve(sim);
            SoccerRefStore();
            SoccerRefLog(v, "resolved goal=" + (goal ? 1 : 0));
            SoccerRefClearTrail(v);
            if (m.Over) { SoccerRefFinishMatch(v); return; }
            if (!goal || MotionInstant)
            {
                v.Busy = false;
                SoccerRefDraw(v);
                if (MotionInstant) SoccerRefStartTurn(v);
                else { v.Busy = true; VersusAfter(v.Session, .2f, () => { v.Busy = false; SoccerRefStartTurn(v); }); }
                return;
            }
            // After a goal every disc glides back to its new formation ([D] 0.5 s).
            v.FromX = new double[before.Length]; v.FromY = new double[before.Length];
            for (int i = 0; i < before.Length; i++) { v.FromX[i] = before[i].X; v.FromY[i] = before[i].Y; }
            v.Glide = 0;
            VersusAnimate(v.Session, 0, (float)SoccerRefField.MoveDuration, t => { v.Glide = t; SoccerRefDraw(v); }, () =>
            {
                v.Glide = 1; v.FromX = null; v.Busy = false;
                SoccerRefDraw(v);
                SoccerRefStartTurn(v);
            });
        }

        private void SoccerRefStartTurn(SoccerRefView v)
        {
            if (v.Session != _screenSession) return;
            var m = _soccerRef;
            if (m.Over) { SoccerRefFinishMatch(v); return; }
            bool bot = m.VsBot && m.Current == 1;
            SoccerRefSwapFx(v, m.Current);
            if (!bot)
            {
                SoccerRefDraw(v);
                VersusYourTurn(v.Session, v.Page, m.Current == 0 ? VersusArcCoral : VersusArcBlue, .2f, !m.VsBot && m.Current == 1);
                if (m.Shots == 0) ShellToast(v.Page, Loc.T("Pull back from one of your discs and let go"), Loc.T("Pull back"), 1.6f);
                SoccerRefLog(v, "turn");
                return;
            }
            v.Busy = true;
            SoccerRefDraw(v);
            var thinking = VersusBotThinking(v.Session, v.Page, ShellTurnBot, .2f, 0);
            VersusAfter(v.Session, MotionInstant ? 0 : .7f, () =>
            {
                if (v.Session != _screenSession) return;
                VersusEndThinking(v.Session, thinking, .2f, 0);
                SoccerRefKick ideal;
                var kick = m.PlanBot(out ideal);
                SoccerRefLog(v, "bot plan disc=" + kick.Disc + " angle=" + kick.Angle.ToString("0.0") + " power=" + kick.Power.ToString("0.00") + " ideal=" + ideal.Angle.ToString("0.0"));
                if (MotionInstant) { v.Busy = false; SoccerRefKickStart(v, kick.Disc, kick.Angle, kick.Power); return; }
                // Show the bot lining up: the aim line grows to its power, then the kick.
                v.AimDisc = kick.Disc; v.AimAngle = kick.Angle;
                VersusAnimate(v.Session, .1f, .55f, t =>
                {
                    v.AimPower = kick.Power * (1 - (1 - t) * (1 - t));
                    SoccerRefDrawAim(v);
                }, () =>
                {
                    VersusAfter(v.Session, .15f, () =>
                    {
                        v.AimDisc = -1; v.AimPower = 0; v.Busy = false;
                        SoccerRefKickStart(v, kick.Disc, kick.Angle, kick.Power);
                    });
                });
            });
        }

        private void SoccerRefFinishMatch(SoccerRefView v)
        {
            var m = _soccerRef;
            v.Busy = true;
            SoccerRefDraw(v);
            SoccerRefLog(v, "result");
            if (m.Winner == 0) AnalyticsWin("82_SOCCERSTARS", m.Score[0]); else AnalyticsLoss("82_SOCCERSTARS", m.Score[0]);
            int outcome = m.Winner == 0 ? 1 : 2;
            Action show = () => VersusRoundEnd("Soccer", outcome, m.VsBot, () =>
            {
                _soccerRef = m.Rematch(); SoccerRefStore(); ShowReferenceSoccer();
                AnalyticsNextLevel("82_SOCCERSTARS");
            }, () => BackToLobby("82_SOCCERSTARS"));
            if (MotionInstant) { show(); return; }
            // [D] delayBetweenLastGoalAndVictoryScreen 1.5 s.
            VersusAfter(v.Session, (float)SoccerRefField.VictoryDelay, show);
        }

        // ---- helpers ----

        private sealed class SoccerRefTouch : MonoBehaviour, IPointerDownHandler, IInitializePotentialDragHandler, IDragHandler, IPointerUpHandler
        {
            public Action<Vector2> Down, Drag;
            public Action Up;
            private int _pointer = int.MinValue;

            private bool Local(PointerEventData data, out Vector2 page)
            {
                Vector2 p;
                bool ok = RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)transform, data.position, data.pressEventCamera, out p);
                page = new Vector2(p.x, -p.y);
                return ok;
            }

            public void OnPointerDown(PointerEventData data)
            {
                if (_pointer != int.MinValue) return;
                Vector2 p; if (!Local(data, out p)) return;
                _pointer = data.pointerId;
                if (Down != null) Down(p);
            }
            public void OnInitializePotentialDrag(PointerEventData data) { data.useDragThreshold = false; }
            public void OnDrag(PointerEventData data)
            {
                if (data.pointerId != _pointer) return;
                Vector2 p; if (Drag != null && Local(data, out p)) Drag(p);
            }
            public void OnPointerUp(PointerEventData data)
            {
                if (data.pointerId != _pointer) return;
                _pointer = int.MinValue;
                if (Up != null) Up();
            }
        }

        private sealed class SoccerRefDriver : MonoBehaviour
        {
            public Action<float> Tick;
            private void Update() { if (Tick != null) Tick(Mathf.Min(Time.unscaledDeltaTime, .1f)); }
            private void OnDestroy() { Tick = null; }
        }
    }
}
