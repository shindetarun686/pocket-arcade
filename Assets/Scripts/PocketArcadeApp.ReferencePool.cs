using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace PocketArcade
{
    // Pool (3_POOL): 8-ball with red and blue groups against a bot or a friend.
    // Gameplay follows the original APK as a guide only (rules, tiers, bot
    // settings, physics constants, control modes; see PoolRefModels.cs and
    // UIReview/apk-ui-analysis-20261127/3_POOL.md). Everything visible is our
    // own procedural art in the Pocket Arcade style: no original sprites,
    // textures, fonts or strings.
    // Controls (both original control modes, chosen in the game settings):
    //   classic  - press anywhere, drag away from the white ball to set power,
    //              move the finger to aim, release to shoot (drag back to the
    //              start to cancel);
    //   split    - drag on the table to swing the cue around the white ball,
    //              pull the power bar to shoot ("cue on the left" mirrors it).
    // Match pass 2026-11-30 (UIReview/apk-ui-analysis-20261130/3_POOL-match.md):
    //   table fills the width as with the original ortho-22 camera (split
    //   controls zoom out to 25.54 and lay the power bar over the rail at
    //   (+-9.5, -8.93)); power bar only in split mode; decoded table colours;
    //   cue 14.13 units with 6.5 units of pull-back; classic input line;
    //   yellow ball-in-hand disc; foul sign at the rack end with the decoded
    //   0.5 s scale-in / 0.2 s fade-in / 0.5 s fade-out; no tracker dots
    //   (the original has none; the score bar counts the pots).
    // UI/UX Pro Max checks applied: 96 px header buttons and a >= 48 px power
    // bar, 8+ px gaps, groups told apart by pattern as well as colour (blue
    // balls carry a white band, the black a white disc), live power and aim
    // feedback, one or two animated elements at a time, MotionInstant =
    // reduced motion (final state immediately).
    public sealed partial class PocketArcadeApp
    {
        private const string PoolModeKey = "pool.v1.mode";
        public const string GameSettingPoolGuideline = "pref.pool.guideline";      // 1 = aim guide with prediction lines (default on)
        public const string GameSettingPoolSplit = "pref.pool.splitControls";      // 1 = cue + separate power bar (default off)
        public const string GameSettingPoolCueLeft = "pref.pool.cueLeft";          // 1 = power bar on the left (default off)

        // Colour mood from the decoded prefab [D] (our own drawing): camera
        // clear #7D7D7D, wood #93523D, rail #00743A, cushions #08A444 with a
        // #02BB48 face lip and #016934 shadow, felt #3D9A49, wood strip
        // #67392A, pocket rim #673829, cue tint you #F2544C / bot #0389D5.
        private static readonly Color PoolPage = new Color32(31, 22, 72, 255);
        private static readonly Color PoolWood = new Color32(142, 94, 62, 255);
        private static readonly Color PoolWoodLight = new Color32(108, 68, 42, 255);
        private static readonly Color PoolRail = new Color32(31, 80, 54, 255);
        private static readonly Color PoolCushion = new Color32(30, 110, 66, 255);
        private static readonly Color PoolCushionLip = new Color32(40, 130, 80, 255);
        private static readonly Color PoolCushionShadow = new Color32(22, 84, 52, 255);
        private static readonly Color PoolFelt = new Color32(30, 122, 70, 255);
        private static readonly Color PoolRed = new Color32(176, 56, 84, 255);
        private static readonly Color PoolBlue = new Color32(74, 127, 181, 255);
        private static readonly Color PoolCueRed = new Color32(242, 84, 76, 255);
        private static readonly Color PoolCueBlue = new Color32(3, 137, 213, 255);
        private static readonly Color PoolGold = new Color32(255, 196, 64, 255);

        private PoolRefMatch _poolRef;
        private PoolView _poolView;
        private static readonly Dictionary<string, Sprite> PoolSprites = new Dictionary<string, Sprite>();

        private sealed class PoolView
        {
            public int Session;
            public RectTransform Page, Table, BallLayer, Fx, Guide, Zone, Cue, PowerRoot, PowerFill, PowerKnob;
            public RectTransform[] Balls, Shadows;
            public Text[] Scores;
            public RectTransform HandRing;            // ball-in-hand highlight around the white ball
            public float K, Cx, Cy;                    // px per world unit, table centre on the page
            public float PowerX, PowerTop, PowerLen;
            public double Aim = 90;                    // degrees
            public float Power;                        // 0..1 while charging
            public int Drag;                           // 0 none, 1 aim+power (classic), 2 aim (split), 3 power bar, 4 cue ball
            public Vector2 Press, Finger;
            public bool Busy;                          // ball motion or bot
            public PoolRefSim Sim;
            public double Clock;
            public int SeenPotted;
            public bool Split, Guideline, CueLeft;
        }

        // For the lead: PLAY VS. BOT / PLAY VS. FRIEND on the setup screen.
        private void SetReferencePoolMode(bool vsBot) { SaveStore.SetInt(PoolModeKey, vsBot ? 1 : 0); }

        private static string PoolKey(int tier, bool vsBot) { return vsBot ? "pool.v1." + tier : "pool.v1.friend"; }
        private static int PoolSeed() { return SaveStore.UsesIsolatedTestStorage ? 4242 : Environment.TickCount; }

        private PoolRefMatch PoolLoad(int tier, bool vsBot)
        {
            PoolRefMatch m = null;
            if (_poolRef != null && _poolRef.VsBot == vsBot && (_poolRef.Tier == tier || !vsBot)) m = _poolRef;
            else
            {
                try { var save = SaveStore.Load<PoolRefSave>(PoolKey(tier, vsBot)); if (save != null) m = PoolRefMatch.FromSave(save); }
                catch (ArgumentException) { m = null; }
                if (m != null && m.VsBot != vsBot) m = null;
            }
            if (m == null) m = PoolRefMatch.New(tier, vsBot, 0, PoolSeed());
            if (m.Over) m = m.Rematch();
            _poolRef = m;
            PoolStore();
            return m;
        }

        private void PoolStore()
        {
            if (_poolRef == null) return;
            SaveStore.Write(PoolKey(_poolRef.Tier, _poolRef.VsBot), _poolRef.ToSave());
        }

        // ---- procedural art ----

        private static Sprite PoolSprite(string key, int size, Func<float, float, Color> shade)
        {
            Sprite cached;
            if (PoolSprites.TryGetValue(key, out cached) && cached != null) return cached;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.name = "Pool " + key; texture.wrapMode = TextureWrapMode.Clamp; texture.filterMode = FilterMode.Bilinear;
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
                    if (sum.a <= 0) { pixels[y * size + x] = new Color32(0, 0, 0, 0); continue; }
                    pixels[y * size + x] = new Color(sum.r / sum.a, sum.g / sum.a, sum.b / sum.a, sum.a / 4);
                }
            texture.SetPixels32(pixels); texture.Apply(false, true);
            var sprite = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(.5f, .5f), 100);
            PoolSprites[key] = sprite;
            return sprite;
        }

        // Shaded ball: base colour, optional white band (blue group), optional
        // white disc (black), soft light from the top-left.
        private static Sprite PoolBallSprite(int kind)
        {
            Color baseColor = kind == PoolRefBall.Cue ? new Color32(255, 240, 206, 255) : kind == PoolRefBall.Red ? PoolRed : kind == PoolRefBall.Blue ? PoolBlue : new Color32(28, 30, 36, 255);
            return PoolSprite("ball" + kind, 96, (u, v) =>
            {
                float r2 = u * u + v * v;
                if (r2 > 1) return new Color(0, 0, 0, 0);
                Color c = baseColor;
                if (kind == PoolRefBall.Blue && Mathf.Abs(v) < .34f) c = new Color(.97f, .97f, .95f);
                if (kind == PoolRefBall.Black && (u * u + (v - .05f) * (v - .05f)) < .19f) c = new Color(.97f, .97f, .95f);
                if (kind == PoolRefBall.Black && (u * u + (v - .05f) * (v - .05f)) < .045f) c = new Color(.11f, .12f, .14f);
                float z = Mathf.Sqrt(1 - r2);
                float light = Mathf.Clamp01(.55f + .45f * (-.45f * u + .5f * v + .74f * z));
                c = new Color(c.r * light, c.g * light, c.b * light, 1);
                float spec = Mathf.Pow(Mathf.Clamp01(1 - ((u + .38f) * (u + .38f) + (v - .42f) * (v - .42f)) * 7), 2);
                c = Color.Lerp(c, Color.white, spec * .85f);
                float edge = Mathf.Clamp01((1 - Mathf.Sqrt(r2)) * 48);
                c.a = edge;
                return c;
            });
        }

        private static Sprite PoolRingSprite()
        {
            return PoolSprite("ring", 128, (u, v) =>
            {
                float r = Mathf.Sqrt(u * u + v * v);
                float a = Mathf.Clamp01((1 - r) * 40) * Mathf.Clamp01((r - .8f) * 40);
                return new Color(1, 1, 1, a);
            });
        }

        private static Sprite PoolSoftSprite()
        {
            return PoolSprite("soft", 64, (u, v) =>
            {
                float r = Mathf.Sqrt(u * u + v * v);
                return new Color(1, 1, 1, Mathf.Clamp01(1 - r) * Mathf.Clamp01(1 - r));
            });
        }

        private RectTransform PoolNode(Transform parent, string name, Sprite sprite, Color tint, float cx, float cy, float w, float h)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.transform.SetParent(parent, false);
            var image = go.GetComponent<Image>(); image.sprite = sprite; image.color = tint; image.raycastTarget = false;
            var rect = (RectTransform)go.transform;
            rect.anchorMin = rect.anchorMax = new Vector2(0, 1); rect.pivot = new Vector2(.5f, .5f);
            rect.anchoredPosition = new Vector2(cx, -cy); rect.sizeDelta = new Vector2(w, h);
            return rect;
        }

        private RectTransform PoolBox(Transform parent, string name, Color tint, float cx, float cy, float w, float h, float radius)
        {
            var rect = PoolNode(parent, name, null, tint, cx, cy, w, h);
            if (radius > 0) ReviewPlate(rect, tint, radius);
            rect.GetComponent<Image>().raycastTarget = false;
            return rect;
        }

        private Vector2 PoolToPage(PoolView v, double x, double y) { return new Vector2(v.Cx + (float)x * v.K, v.Cy - (float)y * v.K); }
        private void PoolToWorld(PoolView v, Vector2 page, out double x, out double y) { x = (page.x - v.Cx) / v.K; y = (v.Cy - page.y) / v.K; }

        // ---- screen ----

        private void ShowReferencePool()
        {
            int session = ++_screenSession;
            const string id = "3_POOL";
            const string prefix = "Pool";
            bool vsBot = SaveStore.GetInt(PoolModeKey, 1) != 0;
            int tier = Mathf.Clamp(ReferenceDifficultyFor(id), 0, PoolRefMatch.Tiers - 1);
            var m = PoolLoad(tier, vsBot);
            string tierName = SortDifficultyNames[m.Tier];

            var page = ReviewPage(PaperPage, "Reference.Pool");
            ArcPaperPage(page);
            _versusBlendTokens.Clear();
            var v = new PoolView { Session = session, Page = page };
            v.Split = SaveStore.GetInt(GameSettingPoolSplit, 0) != 0;
            v.Guideline = SaveStore.GetInt(GameSettingPoolGuideline, 1) != 0;
            v.CueLeft = SaveStore.GetInt(GameSettingPoolCueLeft, 0) != 0;
            _poolView = v;
            float H = ReviewHeight;

            // Geometry [D]: the classic camera (ortho 22) shows the table wood
            // (20.94 x 38.61 units) edge to edge across the width, centred 1.4
            // units below the screen middle; split controls zoom out to ortho
            // 25.54 and put the power bar over the right (or left) rail at
            // (+-9.5, -8.93), 14.78 x 1.64 units. Ours keeps the table below our
            // header (y 206).
            float top = 206, bottom = 10;
            float kc = Mathf.Min(716f / 20.94f, (H - top - bottom) / 38.61f);
            float k = v.Split ? kc * 22f / 25.54f : kc;
            v.K = k;
            float tableW = 20.94f * k;
            v.Cx = 360;
            v.Cy = Mathf.Max(top + 38.61f * k / 2, Mathf.Min(H / 2 + 1.4f * k, H - bottom - 38.61f * k / 2));
            v.PowerX = v.Cx + (v.CueLeft ? -9.5f : 9.5f) * k;

            // Soft vignette behind the table.
            var glow = PoolNode(page, "Pool.Glow", PoolSoftSprite(), new Color(0, 0, 0, .18f), v.Cx + .3f * k, v.Cy + .3f * k, tableW * 1.25f, 38.61f * k * 1.12f);
            glow.GetComponent<Image>().raycastTarget = false;
            v.Table = VersusLayer(page, "Pool.Table");
            PoolBuildTable(v);
            v.Zone = PoolNode(v.Table, "Pool.HeadZone", PoolSoftSprite(), new Color(1, 1, 1, .0f), v.Cx, v.Cy + 10 * k, 10 * k, 10 * k);
            // [D] BilliardWhite InputFeedback: translucent yellow disc (#F3FF5170) round the white ball.
            v.HandRing = PoolNode(v.Table, "Pool.HandRing", ReviewDisc(), new Color32(243, 255, 81, 112), 0, 0, 3.9f * k * .82f, 3.9f * k * .82f);
            v.Guide = VersusLayer(page, "Pool.Guide");
            v.BallLayer = VersusLayer(page, "Pool.Balls");
            v.Fx = VersusLayer(page, "Pool.Fx");
            v.Balls = new RectTransform[m.Balls.Length]; v.Shadows = new RectTransform[m.Balls.Length];
            for (int i = 0; i < m.Balls.Length; i++)
            {
                var b = m.Balls[i];
                float d = (float)(2 * b.R) * k;
                v.Shadows[i] = PoolNode(v.BallLayer, "Pool.BallShadow." + i, ReviewDisc(), new Color(0, 0, 0, .28f), 0, 0, d * 1.04f, d * 1.04f);
            }
            for (int i = 0; i < m.Balls.Length; i++)
            {
                var b = m.Balls[i];
                float d = (float)(2 * b.R) * k;
                v.Balls[i] = PoolNode(v.BallLayer, "Pool.Ball." + i, PoolBallSprite(b.Kind), Color.white, 0, 0, d, d);
            }
            v.Cue = PoolBuildCue(v);

            // Input surface (whole page below the header buttons).
            var touchGo = new GameObject("Pool.Touch", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(PoolTouch));
            touchGo.transform.SetParent(page, false);
            var touchRect = (RectTransform)touchGo.transform; Place(touchRect, 0, 0, 720, H);
            touchGo.GetComponent<Image>().color = new Color(0, 0, 0, 0);
            var touch = touchGo.GetComponent<PoolTouch>();
            touch.Down = p => PoolPress(v, p);
            touch.Drag = p => PoolMove(v, p);
            touch.Up = () => PoolRelease(v);

            PoolBuildPower(v);

            // Header.
            _back = () => BackToLobby(id);
            if (vsBot)
            {
                ArcBack(page, prefix + ".Back", () => BackToLobby(id));
                ArcRestart(page, prefix + ".Restart", () =>
                {
                    if (v.Busy || _poolRef.Over) return;
                    VersusConfirm(prefix, "Restart game?", "The current rack will be lost.", () =>
                    {
                        var old = _poolRef;
                        var fresh = PoolRefMatch.New(old.Tier, old.VsBot, old.First, PoolSeed());
                        fresh.Wins = new[] { old.Wins[0], old.Wins[1] };
                        _poolRef = fresh; PoolStore(); ShowReferencePool();
                        AnalyticsRestart("3_POOL");
                    });
                });
                v.Scores = ArcVersusBar(page, tierName, m.Score(0), m.Score(1), "YOU", "BOT");
            }
            else v.Scores = VersusFriendHud(page, prefix, 2, 0, m.Score(0), m.Score(1), () => BackToLobby(id));

            touchGo.transform.SetSiblingIndex(v.Fx.GetSiblingIndex() + 1);
            var driver = touchGo.AddComponent<PoolDriver>();
            driver.Tick = dt => PoolTick(v, dt);

            v.Aim = m.Current == 1 && m.VsBot ? 270 : 90;
            PoolDraw(v);
            PoolLog(v, "open");
            if (MotionInstant) PoolStartTurn(v);
            else VersusAfter(session, .35f, () => PoolStartTurn(v));
        }

        private void PoolBuildTable(PoolView v)
        {
            float k = v.K;
            // [D] layers: black outer border, wood frame 20.94 x 38.61, rail
            // 19.56 x 37.17, felt 16 x 33.6 (our own flat drawing).
            float wx = 20.94f * k, wy = 38.61f * k;
            PoolBox(v.Table, "Pool.WoodShadow", new Color(0, 0, 0, .28f), v.Cx + .25f * k, v.Cy + .35f * k, wx + .5f * k, wy + .5f * k, 1.3f * k);
            PoolBox(v.Table, "Pool.Border", new Color32(20, 16, 16, 255), v.Cx, v.Cy, wx + .4f * k, wy + .4f * k, 1.3f * k);
            PoolBox(v.Table, "Pool.Wood", PoolWood, v.Cx, v.Cy, wx, wy, 1.15f * k);
            ArcLayer(v.Table, "Pool.WoodGrain", ArcWoodGrainSprite(), new Color(1, 1, 1, .55f), v.Cx - wx / 2 + 1.1f * k, v.Cy - wy / 2 + 1.1f * k, wx - 2.2f * k, wy - 2.2f * k, true);
            PoolBox(v.Table, "Pool.Rail", PoolRail, v.Cx, v.Cy, 19.56f * k, 37.17f * k, .5f * k);
            PoolBox(v.Table, "Pool.Felt", PoolFelt, v.Cx, v.Cy, (float)PoolRefTable.FaceX * 2 * k, (float)PoolRefTable.FaceY * 2 * k, 0);
            ArcLayer(v.Table, "Pool.FeltGrain", ArcGrainSprite(), new Color(1, 1, 1, .45f), v.Cx - (float)PoolRefTable.FaceX * k, v.Cy - (float)PoolRefTable.FaceY * k, (float)PoolRefTable.FaceX * 2 * k, (float)PoolRefTable.FaceY * 2 * k, true);
            var sheen = PoolNode(v.Table, "Pool.Sheen", PoolSoftSprite(), new Color(1, 1, 1, .07f), v.Cx, v.Cy, (float)PoolRefTable.FaceX * 2.4f * k, (float)PoolRefTable.FaceY * 1.6f * k);
            sheen.GetComponent<Image>().raycastTarget = false;
            // Cushions [D]: dark wood strip on the outside, #08A444 body, a 0.18
            // #02BB48 lip on the face and a 0.2 #016934 shadow on the felt.
            const float depth = 1.157f;
            for (int sy = -1; sy <= 1; sy += 2)
                PoolCushionStrip(v, 0, sy * PoolRefTable.FaceY, (float)PoolRefTable.EndX * 2, depth, 0, -sy);
            for (int sx = -1; sx <= 1; sx += 2)
                for (int sy = -1; sy <= 1; sy += 2)
                {
                    double mid = (PoolRefTable.SideNear + PoolRefTable.SideFar) / 2;
                    PoolCushionStrip(v, sx * PoolRefTable.FaceX, sy * mid, (float)(PoolRefTable.SideFar - PoolRefTable.SideNear), depth, -sx, 0);
                }
            // Pockets [D]: black holes with a #673829 rim.
            for (int p = 0; p < PoolRefTable.PocketX.Length; p++)
            {
                var c = PoolToPage(v, PoolRefTable.PocketX[p], PoolRefTable.PocketY[p]);
                float d = (float)(PoolRefTable.PocketR[p] + PoolRefTable.BallR) * 2 * k * .92f;
                PoolNode(v.Table, "Pool.PocketRim." + p, ReviewDisc(), new Color32(103, 56, 41, 255), c.x, c.y, d * 1.17f, d * 1.17f);
                PoolNode(v.Table, "Pool.Pocket." + p, ReviewDisc(), new Color32(0, 0, 0, 255), c.x, c.y, d, d);
            }
            // Spots and rail diamonds (decoration).
            foreach (var spot in new[] { PoolToPage(v, 0, PoolRefTable.RackY[0]), PoolToPage(v, 0, PoolRefTable.CueSpotY) })
                PoolNode(v.Table, "Pool.Spot", ReviewDisc(), new Color(1, 1, 1, .35f), spot.x, spot.y, .28f * k, .28f * k);
            float railMid = (float)(PoolRefTable.RailX + .3);
            for (int i = -3; i <= 3; i++)
            {
                if (i == 0) continue;
                for (int sx = -1; sx <= 1; sx += 2)
                {
                    var c = PoolToPage(v, sx * railMid, i * 4.3);
                    PoolNode(v.Table, "Pool.Diamond", ReviewDisc(), new Color(1, .94f, .82f, .95f), c.x, c.y, .22f * k, .22f * k);
                }
            }
            for (int i = -1; i <= 1; i++)
                for (int sy = -1; sy <= 1; sy += 2)
                {
                    var c = PoolToPage(v, i * 4.2, sy * (PoolRefTable.RailY - .07));
                    PoolNode(v.Table, "Pool.Diamond", ReviewDisc(), new Color(1, .94f, .82f, .95f), c.x, c.y, .22f * k, .22f * k);
                }
        }

        // One cushion: (cx, cy) the middle of its face line in world units,
        // (nx, ny) the direction into the table.
        private void PoolCushionStrip(PoolView v, double cx, double cy, float along, float deep, int nx, int ny)
        {
            float k = v.K;
            bool horizontal = ny != 0;
            Func<double, Vector2> at = off => PoolToPage(v, cx - nx * off, cy - ny * off);
            float w = horizontal ? along * k : deep * k, h = horizontal ? deep * k : along * k;
            var bar = at(deep - .13);
            PoolBox(v.Table, "Pool.CushionBar", PoolWoodLight, bar.x, bar.y, horizontal ? (along + .6f) * k : .26f * k, horizontal ? .26f * k : (along + .6f) * k, 0);
            var shadow = at(deep / 2 - .2);
            PoolBox(v.Table, "Pool.CushionShadow", PoolCushionShadow, shadow.x, shadow.y, w, h, .25f * k);
            var body = at(deep / 2);
            PoolBox(v.Table, "Pool.Cushion", PoolCushionLip, body.x, body.y, w, h, .25f * k);
            var inside = at(deep / 2 + .09);
            PoolBox(v.Table, "Pool.CushionInside", PoolCushion, inside.x, inside.y, horizontal ? w - .1f * k : w - .18f * k, horizontal ? h - .18f * k : h - .1f * k, .22f * k);
        }

        // Cue stick: pivot at the tip, long axis along local -x (drawn behind the ball).
        private RectTransform PoolBuildCue(PoolView v)
        {
            // [D] cue 14.13 units long, about 0.48 at the butt; player-tinted ring.
            float k = v.K, len = 14.13f * k, thick = .4f * k;
            var root = new GameObject("Pool.Cue", typeof(RectTransform), typeof(CanvasGroup)).GetComponent<RectTransform>();
            root.SetParent(v.BallLayer, false);
            root.anchorMin = root.anchorMax = new Vector2(0, 1); root.pivot = new Vector2(1, .5f);
            root.sizeDelta = new Vector2(len, thick * 2);
            root.GetComponent<CanvasGroup>().blocksRaycasts = false;
            Func<float, float, float, Color, RectTransform> part = (x0, x1, h, tint) =>
            {
                var r = Panel(root, tint); r.GetComponent<Image>().raycastTarget = false;
                r.anchorMin = r.anchorMax = new Vector2(0, .5f); r.pivot = new Vector2(0, .5f);
                r.anchoredPosition = new Vector2(x0, 0); r.sizeDelta = new Vector2(x1 - x0, h);
                ReviewPlate(r, tint, h / 2);
                return r;
            };
            part(0, len, thick * 1.25f, new Color(0, 0, 0, .22f)).anchoredPosition = new Vector2(.2f * k, -.18f * k);
            part(0, len * .38f, thick * 1.12f, new Color32(74, 40, 26, 255)).name = "Butt";
            part(len * .38f, len - .3f * k, thick * .92f, new Color32(236, 200, 144, 255)).name = "Shaft";
            var ring = part(len * .34f, len * .38f, thick * 1.14f, PoolCueRed); ring.name = "PlayerRing";
            part(len - .55f * k, len - .3f * k, thick * .9f, Color.white).name = "Ferrule";
            part(len - .32f * k, len, thick * .82f, new Color32(70, 110, 160, 255)).name = "Tip";
            return root;
        }

        private void PoolBuildPower(PoolView v)
        {
            // [D] CuePowerController (split controls only): 14.78 x 1.64 units
            // centred at (+-9.5, -8.93) over the rail, dark #414141 body, frame
            // in the player colour, six bands from #FFBF2F (top, soft) to
            // #E50B00 (bottom, full) with black dividers; pull down for power.
            float H = ReviewHeight, k = v.K;
            float barW = Mathf.Max(48, 1.64f * k);
            v.PowerLen = 14.78f * k - barW; v.PowerTop = v.Cy + 8.93f * k - v.PowerLen / 2;
            v.PowerRoot = new GameObject("Pool.Power", typeof(RectTransform), typeof(CanvasGroup)).GetComponent<RectTransform>();
            v.PowerRoot.SetParent(v.Page, false); Place(v.PowerRoot, 0, 0, 720, H);
            v.PowerRoot.GetComponent<CanvasGroup>().blocksRaycasts = false;
            float cy = v.PowerTop + v.PowerLen / 2;
            var shade = PoolNode(v.PowerRoot, "Pool.Power.Shadow", PoolSoftSprite(), new Color(0, 0, 0, .55f), v.PowerX, cy, barW * 2.4f, v.PowerLen + barW * 2.4f);
            shade.GetComponent<Image>().raycastTarget = false;
            PoolBox(v.PowerRoot, "Pool.Power.Frame", PoolCueRed, v.PowerX, cy, barW + 6, v.PowerLen + barW + 6, (barW + 6) / 2).name = "Pool.Power.Frame";
            PoolBox(v.PowerRoot, "Pool.Power.Track", new Color32(65, 65, 65, 255), v.PowerX, cy, barW, v.PowerLen + barW, barW / 2);
            Color[] heat = { new Color32(255, 191, 47, 255), new Color32(255, 143, 47, 255), new Color32(255, 105, 47, 255), new Color32(255, 79, 47, 255), new Color32(255, 57, 47, 255), new Color32(229, 11, 0, 255) };
            for (int i = 0; i < 6; i++)
            {
                float segH = v.PowerLen / 6;
                PoolBox(v.PowerRoot, "Pool.Power.Band" + i, new Color(heat[i].r, heat[i].g, heat[i].b, .3f), v.PowerX, v.PowerTop + segH * (i + .5f), barW - 12, segH - 3, 0);
                if (i > 0) PoolBox(v.PowerRoot, "Pool.Power.Line" + i, Color.black, v.PowerX, v.PowerTop + segH * i, barW - 12, 2, 0);
            }
            v.PowerFill = PoolBox(v.PowerRoot, "Pool.Power.Fill", heat[5], v.PowerX, v.PowerTop, barW - 12, 0, 0);
            v.PowerFill.pivot = new Vector2(.5f, 1);
            v.PowerKnob = PoolBox(v.PowerRoot, "Pool.Power.Knob", new Color32(236, 200, 144, 255), v.PowerX, v.PowerTop, barW - 6, 18, 9);
            var label = ReviewText(v.PowerRoot, Loc.T("POWER"), v.PowerX - 60, v.PowerTop - barW / 2 - 40, 120, 32, 22, new Color(1, 1, 1, .85f));
            label.alignment = TextAnchor.MiddleCenter; label.raycastTarget = false; label.name = "Pool.Power.Label";
            v.PowerRoot.gameObject.SetActive(v.Split);
        }

        private void PoolLog(PoolView v, string what)
        {
            var m = _poolRef;
            string turn = m.Over ? "over" : m.VsBot ? (m.Current == 0 ? "you" : "bot") : (m.Current == 0 ? "red" : "blue");
            Debug.Log("ReferencePool " + what + " tier=" + SortDifficultyNames[m.Tier] + " mode=" + (m.VsBot ? "bot" : "friend") + " red=" + m.Score(0) + " blue=" + m.Score(1)
                + " turn=" + turn + " shots=" + m.Shots + " broken=" + (m.Broken ? 1 : 0) + " inHand=" + (m.BallInHand ? 1 : 0) + " event=" + (m.LastEvent == "" ? "-" : m.LastEvent)
                + " controls=" + (v.Split ? "split" : "classic") + " guide=" + (v.Guideline ? "on" : "off") + " winner=" + m.Winner + " wins=" + m.Wins[0] + "-" + m.Wins[1]);
        }

        // ---- drawing ----

        private void PoolDraw(PoolView v)
        {
            var m = _poolRef;
            float k = v.K;
            for (int i = 0; i < m.Balls.Length; i++)
            {
                var b = m.Balls[i];
                bool show = !b.Potted;
                v.Balls[i].gameObject.SetActive(show); v.Shadows[i].gameObject.SetActive(show);
                if (!show) continue;
                var p = PoolToPage(v, b.X, b.Y);
                v.Balls[i].anchoredPosition = new Vector2(p.x, -p.y);
                v.Balls[i].localScale = Vector3.one;
                v.Shadows[i].anchoredPosition = new Vector2(p.x + .14f * k, -(p.y + .2f * k));
            }
            if (v.Scores != null)
            {
                if (v.Scores.Length > 0 && v.Scores[0] != null) v.Scores[0].text = m.Score(0).ToString();
                if (v.Scores.Length > 1 && v.Scores[1] != null) v.Scores[1].text = m.Score(1).ToString();
            }
            bool human = !m.Over && !v.Busy && (!m.VsBot || m.Current == 0);
            // Cue stick and guide only while a human aims.
            v.Cue.gameObject.SetActive(human);
            var ring = v.Cue.Find("PlayerRing");
            if (ring != null) ring.GetComponent<Image>().color = m.Current == 0 ? PoolCueRed : PoolCueBlue;
            if (human) PoolPlaceCue(v, v.Aim, v.Power);
            PoolDrawGuide(v, human);
            v.Zone.GetComponent<Image>().color = new Color(1, 1, 1, human && m.BallInHand ? .12f : 0);
            v.HandRing.gameObject.SetActive(human && m.BallInHand);
            if (human && m.BallInHand) { var cp = PoolToPage(v, m.CueBall.X, m.CueBall.Y); v.HandRing.anchoredPosition = new Vector2(cp.x, -cp.y); }
            float shown = human ? v.Power : 0;
            v.PowerFill.sizeDelta = new Vector2(v.PowerFill.sizeDelta.x, shown * v.PowerLen);
            v.PowerKnob.anchoredPosition = new Vector2(v.PowerX, -(v.PowerTop + shown * v.PowerLen));
            v.PowerRoot.GetComponent<CanvasGroup>().alpha = human ? 1 : .45f;
        }

        private void PoolPlaceCue(PoolView v, double angle, float power)
        {
            var cue = _poolRef.CueBall;
            float k = v.K;
            double a = angle * Math.PI / 180;
            double back = cue.R + .25 + power * 6.5;            // [D] maxChargeDelta: 6.5 units back at full power
            var tip = PoolToPage(v, cue.X - Math.Cos(a) * back, cue.Y - Math.Sin(a) * back);
            v.Cue.anchoredPosition = new Vector2(tip.x, -tip.y);
            v.Cue.localRotation = Quaternion.Euler(0, 0, (float)angle);
        }

        // Aim guide: line to the first contact, ghost ball, and short lines for
        // the object ball and the white ball after contact (3 units, [D] length).
        private void PoolDrawGuide(PoolView v, bool show)
        {
            for (int i = v.Guide.childCount - 1; i >= 0; i--) Destroy(v.Guide.GetChild(i).gameObject);
            if (!show) return;
            var m = _poolRef;
            var cue = m.CueBall;
            double a = v.Aim * Math.PI / 180, dx = Math.Cos(a), dy = Math.Sin(a);
            int hit; double t; double nx, ny;
            PoolRay(m, cue.X, cue.Y, dx, dy, cue.R, out hit, out t, out nx, out ny);
            double gx = cue.X + dx * t, gy = cue.Y + dy * t;
            float k = v.K;
            float alpha = v.Guideline ? .85f : .55f;
            double shown = v.Guideline ? t : Math.Min(t, 3.0);
            PoolLine(v.Guide, "Pool.Guide.Aim", PoolToPage(v, cue.X + dx * cue.R, cue.Y + dy * cue.R), PoolToPage(v, cue.X + dx * shown, cue.Y + dy * shown), .1f * k, new Color(1, 1, 1, alpha));
            // [D] classic controls draw an input line from the press to the finger.
            if (v.Drag == 1) PoolLine(v.Guide, "Pool.InputLine", v.Press, v.Finger, 5, new Color(1, 1, 1, .45f));
            if (!v.Guideline) return;
            var g = PoolToPage(v, gx, gy);
            var ghost = PoolNode(v.Guide, "Pool.Guide.Ghost", PoolRingSprite(), new Color(1, 1, 1, .8f), g.x, g.y, (float)(2 * cue.R) * k, (float)(2 * cue.R) * k);
            ghost.GetComponent<Image>().raycastTarget = false;
            if (hit > 0)
            {
                var target = m.Balls[hit];
                double ox = target.X - gx, oy = target.Y - gy, ol = Math.Sqrt(ox * ox + oy * oy);
                if (ol > 1e-6)
                {
                    ox /= ol; oy /= ol;
                    bool legal = target.Kind == m.TargetKind(m.Current) || !m.Broken;
                    Color tint = legal ? new Color(1, 1, 1, .85f) : new Color(1, .45f, .4f, .9f);
                    PoolLine(v.Guide, "Pool.Guide.Target", PoolToPage(v, target.X, target.Y), PoolToPage(v, target.X + ox * 3, target.Y + oy * 3), .1f * k, tint);
                    // White ball deflects along the tangent, scaled by the cut.
                    double cut = Math.Abs(dx * oy - dy * ox);
                    double tx = dx - (dx * ox + dy * oy) * ox, ty = dy - (dx * ox + dy * oy) * oy, tl = Math.Sqrt(tx * tx + ty * ty);
                    if (tl > 1e-6 && cut > .05)
                        PoolLine(v.Guide, "Pool.Guide.Cue", g, PoolToPage(v, gx + tx / tl * 3 * cut, gy + ty / tl * 3 * cut), .07f * k, new Color(1, 1, 1, .45f));
                    if (!legal)
                    {
                        var warn = PoolNode(v.Guide, "Pool.Guide.Wrong", PoolRingSprite(), new Color(1, .35f, .3f, .95f), g.x, g.y, (float)(2 * cue.R) * k * 1.25f, (float)(2 * cue.R) * k * 1.25f);
                        warn.GetComponent<Image>().raycastTarget = false;
                    }
                }
            }
        }

        // First contact of a moving ball of radius r: ball index (>0) or 0 for a cushion.
        private static void PoolRay(PoolRefMatch m, double x, double y, double dx, double dy, double r, out int hit, out double t, out double nx, out double ny)
        {
            hit = 0; nx = 0; ny = 0;
            double lim = PoolRefTable.FaceX - r, limY = PoolRefTable.FaceY - r;
            double tx = dx > 1e-9 ? (lim - x) / dx : dx < -1e-9 ? (-lim - x) / dx : double.MaxValue;
            double ty = dy > 1e-9 ? (limY - y) / dy : dy < -1e-9 ? (-limY - y) / dy : double.MaxValue;
            t = Math.Max(0, Math.Min(tx, ty));
            for (int i = 1; i < m.Balls.Length; i++)
            {
                var b = m.Balls[i];
                if (b.Potted) continue;
                double fx = x - b.X, fy = y - b.Y, rr = r + b.R;
                double bq = fx * dx + fy * dy, c = fx * fx + fy * fy - rr * rr;
                double disc = bq * bq - c;
                if (disc < 0) continue;
                double s = -bq - Math.Sqrt(disc);
                if (s < 0 || s >= t) continue;
                t = s; hit = i;
            }
        }

        private void PoolLine(Transform parent, string name, Vector2 a, Vector2 b, float thick, Color tint)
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

        // ---- input ----

        private bool PoolHumanTurn(PoolView v)
        {
            var m = _poolRef;
            return v.Session == _screenSession && !m.Over && !v.Busy && (!m.VsBot || m.Current == 0);
        }

        private void PoolPress(PoolView v, Vector2 p)
        {
            if (!PoolHumanTurn(v)) return;
            var m = _poolRef;
            double wx, wy; PoolToWorld(v, p, out wx, out wy);
            v.Press = p; v.Finger = p; v.Power = 0;
            VersusDropTurnArc(v.Session, v.Page, .2f);
            var cue = m.CueBall;
            double cdx = wx - cue.X, cdy = wy - cue.Y;
            if (m.BallInHand && cdx * cdx + cdy * cdy < (cue.R * 2.2) * (cue.R * 2.2)) { v.Drag = 4; return; }
            if (v.Split)
            {
                if (Mathf.Abs(p.x - v.PowerX) < 44 && p.y > v.PowerTop - 50 && p.y < v.PowerTop + v.PowerLen + 50) { v.Drag = 3; return; }
                v.Drag = 2; PoolAimAt(v, wx, wy);
            }
            else { v.Drag = 1; PoolAimAt(v, wx, wy); }
            PoolDraw(v);
        }

        // The stick sits where the finger is: shot direction = finger -> white ball.
        private void PoolAimAt(PoolView v, double wx, double wy)
        {
            var cue = _poolRef.CueBall;
            double dx = cue.X - wx, dy = cue.Y - wy;
            if (dx * dx + dy * dy < .04) return;
            v.Aim = Math.Atan2(dy, dx) * 180 / Math.PI;
        }

        private void PoolMove(PoolView v, Vector2 p)
        {
            if (!PoolHumanTurn(v) || v.Drag == 0) return;
            var m = _poolRef;
            double wx, wy; PoolToWorld(v, p, out wx, out wy);
            switch (v.Drag)
            {
                case 1:
                {
                    v.Finger = p;
                    PoolAimAt(v, wx, wy);
                    // Drag distance on the table counts half ([D] onBillardDragRatio 0.5).
                    double units = (p - v.Press).magnitude / v.K * .5;
                    v.Power = (float)(PoolRefMatch.SpeedForDrag(units) / PoolRefTable.MaxSpeed);
                    break;
                }
                case 2: PoolAimAt(v, wx, wy); break;
                case 3: v.Power = Mathf.Clamp01((p.y - v.Press.y) / v.PowerLen); break;
                case 4:
                {
                    double x = Math.Max(-PoolRefTable.FaceX + m.CueBall.R, Math.Min(PoolRefTable.FaceX - m.CueBall.R, wx));
                    double y = Math.Max(-PoolRefTable.FaceY + m.CueBall.R, Math.Min(PoolRefTable.FaceY - m.CueBall.R, wy));
                    m.PlaceCue(x, y);
                    break;
                }
            }
            PoolDraw(v);
        }

        private void PoolRelease(PoolView v)
        {
            int mode = v.Drag; v.Drag = 0;
            if (!PoolHumanTurn(v)) return;
            if ((mode == 1 || mode == 3) && v.Power > .02f)
            {
                float power = v.Power; v.Power = 0;
                PoolShoot(v, v.Aim, power * PoolRefTable.MaxSpeed);
                return;
            }
            if (mode == 4) PoolStore();
            v.Power = 0;
            PoolDraw(v);
        }

        // Test hook: one human shot (angle in degrees, power 0..1), resolved at once under MotionInstant.
        private void PoolRefTestShot(float angle, float power)
        {
            var v = _poolView;
            if (v == null || !PoolHumanTurn(v)) return;
            v.Aim = angle;
            PoolShoot(v, angle, Mathf.Clamp01(power) * PoolRefTable.MaxSpeed);
        }

        // ---- shots ----

        private void PoolShoot(PoolView v, double angle, double speed)
        {
            var m = _poolRef;
            if (m.Over || speed <= 0) return;
            v.Busy = true;
            v.Aim = angle;
            Play(Sfx.Tap);
            v.Sim = m.Begin(angle, speed);
            v.SeenPotted = 0; v.Clock = 0;
            VersusDropTurnArc(v.Session, v.Page, .15f);
            PoolLog(v, "shot angle=" + angle.ToString("0.0") + " speed=" + speed.ToString("0.0"));
            PoolDraw(v);
            if (MotionInstant)
            {
                v.Sim.RunToRest(20000);
                PoolFinishShot(v);
            }
        }

        private void PoolTick(PoolView v, float dt)
        {
            if (v.Session != _screenSession || v.Sim == null || MotionInstant) return;
            v.Clock += dt;
            int steps = 0;
            bool moving = true;
            while (v.Clock >= PoolRefTable.Step && steps < 12)
            {
                v.Clock -= PoolRefTable.Step; steps++;
                int hitsBefore = v.Sim.Shot.BallHits;
                moving = v.Sim.Step();
                if (v.Sim.Shot.BallHits > hitsBefore && v.Sim.Shot.BallHits < 40) Play(Sfx.Pop);
                if (!moving) break;
            }
            // Pocket effects for newly potted balls.
            while (v.SeenPotted < v.Sim.Shot.Potted.Count)
            {
                int index = v.Sim.Shot.Potted[v.SeenPotted++];
                PoolPocketFx(v, index);
            }
            PoolDraw(v);
            if (!moving) PoolFinishShot(v);
        }

        // [D] pocket effect: three shrinking rings (bursts at 0 / 0.1 / 0.2 s,
        // life 0.5 s, size 5 -> 0, alpha in by 16 %) plus one growing ring
        // (life 0.4 s, size 0.3 -> 1 of 5 units), tinted white / grey for the
        // white and black balls; ball colours otherwise [I].
        private void PoolPocketFx(PoolView v, int index)
        {
            var m = _poolRef;
            var b = m.Balls[index];
            Play(Sfx.Place);
            if (MotionInstant) return;
            var at = PoolToPage(v, PoolRefTable.PocketX[b.Pocket], PoolRefTable.PocketY[b.Pocket]);
            Color tint = b.Kind == PoolRefBall.Cue ? new Color32(226, 226, 226, 255) : b.Kind == PoolRefBall.Black ? new Color32(128, 128, 128, 255) : b.Kind == PoolRefBall.Red ? PoolRed : PoolBlue;
            float size = 5 * v.K * .55f;
            for (int i = 0; i < 3; i++)
            {
                var ring = PoolNode(v.Fx, "Pool.Fx.Ring", PoolRingSprite(), new Color(tint.r, tint.g, tint.b, 0), at.x, at.y, size, size);
                var img = ring.GetComponent<Image>();
                VersusAnimate(v.Session, .1f * i, .5f, t =>
                {
                    if (ring == null) return;
                    float s = 1 - t;
                    ring.localScale = new Vector3(s, s, 1);
                    float a = t < .16f ? t / .16f : 1 - (t - .16f) / .84f;
                    img.color = new Color(tint.r, tint.g, tint.b, a);
                }, () => { if (ring != null) Destroy(ring.gameObject); });
            }
            var grow = PoolNode(v.Fx, "Pool.Fx.Goal", PoolRingSprite(), new Color(tint.r, tint.g, tint.b, 0), at.x, at.y, size, size);
            var gimg = grow.GetComponent<Image>();
            VersusAnimate(v.Session, 0, .4f, t =>
            {
                if (grow == null) return;
                float s = Mathf.Lerp(.3f, 1, t);
                grow.localScale = new Vector3(s, s, 1);
                float a = t < .16f ? t / .16f : 1 - (t - .16f) / .84f;
                gimg.color = new Color(tint.r, tint.g, tint.b, a);
            }, () => { if (grow != null) Destroy(grow.gameObject); });
        }

        private void PoolFinishShot(PoolView v)
        {
            var m = _poolRef;
            var sim = v.Sim;
            if (sim == null) return;
            if (MotionInstant) foreach (int index in sim.Shot.Potted) PoolPocketFx(v, index);
            v.Sim = null;
            bool again = m.Resolve(sim);
            PoolStore();
            PoolLog(v, "resolved again=" + (again ? 1 : 0));
            v.Busy = false;
            v.Power = 0;
            // Re-aim from the new white-ball position toward the table centre line.
            PoolDraw(v);
            string ev = m.LastEvent;
            if (ev == PoolRefMatch.EventFoulNoHit || ev == PoolRefMatch.EventFoulWrong || ev == PoolRefMatch.EventScratch)
            {
                Play(Sfx.Bad);
                PoolBanner(v, Loc.T("FOUL"), Loc.T(ev == PoolRefMatch.EventScratch ? "White ball potted - ball in hand" : ev == PoolRefMatch.EventFoulNoHit ? "No ball was hit" : "Wrong ball hit first"), PoolRed);
            }
            if (m.Over) { PoolFinishMatch(v); return; }
            float wait = ev == PoolRefMatch.EventPotted ? .25f : .55f;
            if (ev.StartsWith("foul")) wait = 1.1f;
            if (MotionInstant) PoolStartTurn(v);
            else
            {
                v.Busy = true;
                VersusAfter(v.Session, wait, () => { v.Busy = false; PoolStartTurn(v); });
            }
        }

        // [D] FoulCelebration: a soft dark glow (about 23 x 5 units) with the
        // text, centred 13.43 units above the table middle (the rack end);
        // children scale 0.7 -> 1 over 0.5 s (fast ease-out) and fade in over
        // 0.2 s; after the 1 s entry they fade out over 0.5 s. Our wording.
        private void PoolBanner(PoolView v, string title, string detail, Color tint)
        {
            var old = v.Page.Find("Pool.Banner"); if (old != null) Destroy(old.gameObject);
            var holder = new GameObject("Pool.Banner", typeof(RectTransform), typeof(CanvasGroup)).GetComponent<RectTransform>();
            holder.SetParent(v.Page, false);
            float cy = v.Cy - 13.43f * v.K;
            PlaceCentered(holder, 0, cy - 120, 720, 240);
            holder.GetComponent<CanvasGroup>().blocksRaycasts = false;
            var glow = PoolNode(holder, "Pool.Banner.Plate", PoolSoftSprite(), new Color(0, 0, 0, .9f), 360, 120, Mathf.Min(23.3f * v.K, 900), 5.3f * v.K * 1.25f);
            glow.GetComponent<Image>().raycastTarget = false;
            var head = ReviewText(holder, title, 60, 40, 600, 90, 72, tint);
            head.alignment = TextAnchor.MiddleCenter; head.raycastTarget = false; head.name = "Pool.Banner.Title"; ShellHeavy(head);
            var sub = ReviewText(holder, detail, 60, 128, 600, 56, 30, Color.white);
            sub.alignment = TextAnchor.MiddleCenter; sub.raycastTarget = false; sub.name = "Pool.Banner.Detail";
            Debug.Log("ReferencePool banner=" + title + " detail=" + detail);
            if (MotionInstant) return;
            var group = holder.GetComponent<CanvasGroup>(); group.alpha = 0;
            holder.localScale = new Vector3(.7f, .7f, 1);
            VersusAnimate(v.Session, 0, .5f, t =>
            {
                if (holder == null) return;
                float e = 1 - Mathf.Pow(1 - t, 4);
                float sc = Mathf.Lerp(.7f, 1, e); holder.localScale = new Vector3(sc, sc, 1);
                group.alpha = Mathf.Clamp01(t / .4f);
            }, null);
            VersusFade(v.Session, group, 0, .5f, 1f, true);
        }

        private void PoolStartTurn(PoolView v)
        {
            if (v.Session != _screenSession) return;
            var m = _poolRef;
            if (m.Over) { PoolFinishMatch(v); return; }
            bool bot = m.VsBot && m.Current == 1;
            if (!bot)
            {
                // Aim toward the nearest legal ball as a helpful default.
                v.Aim = PoolDefaultAim(m);
                PoolDraw(v);
                VersusYourTurn(v.Session, v.Page, m.Current == 0 ? VersusArcCoral : VersusArcBlue, .2f, !m.VsBot && m.Current == 1);
                if (m.BallInHand) ShellToast(v.Page, Loc.T("Ball in hand: drag the white ball"), Loc.T("Ball in hand"), 1.6f);
                PoolLog(v, "turn");
                return;
            }
            v.Busy = true;
            PoolDraw(v);
            var thinking = VersusBotThinking(v.Session, v.Page, ShellTurnBot, .2f, 0);
            float think = MotionInstant ? 0 : .8f;
            VersusAfter(v.Session, think, () =>
            {
                if (v.Session != _screenSession) return;
                VersusEndThinking(v.Session, thinking, .2f, 0);
                if (m.BallInHand) { m.PlaceCueForBot(); PoolDraw(v); }
                PoolRefAim ideal;
                var aim = m.PlanBot(out ideal);
                PoolLog(v, "bot plan angle=" + aim.Angle.ToString("0.0") + " speed=" + aim.Speed.ToString("0.0") + " ideal=" + ideal.Angle.ToString("0.0"));
                if (MotionInstant) { v.Busy = false; PoolShoot(v, aim.Angle, aim.Speed); return; }
                // Show the cue swinging to the aim, pulling back, then striking.
                v.Cue.gameObject.SetActive(true);
                var ring = v.Cue.Find("PlayerRing"); if (ring != null) ring.GetComponent<Image>().color = PoolCueBlue;
                double from = v.Aim, to = aim.Angle;
                double delta = ((to - from) % 360 + 540) % 360 - 180;
                float pull = (float)(aim.Speed / PoolRefTable.MaxSpeed);
                VersusAnimate(v.Session, 0, .45f, t =>
                {
                    float e = 1 - (1 - t) * (1 - t);
                    PoolPlaceCue(v, from + delta * e, 0);
                }, () =>
                {
                    VersusAnimate(v.Session, .1f, .35f, t => PoolPlaceCue(v, to, pull * t), () =>
                    {
                        VersusAnimate(v.Session, 0, .08f, t => PoolPlaceCue(v, to, pull * (1 - t)), () =>
                        {
                            v.Busy = false;
                            PoolShoot(v, to, aim.Speed);
                        });
                    });
                });
            });
        }

        private static double PoolDefaultAim(PoolRefMatch m)
        {
            var cue = m.CueBall;
            if (!m.Broken) return 90;
            int target = m.TargetKind(m.Current);
            double best = double.MaxValue, aim = 90;
            foreach (var b in m.Balls)
            {
                if (b.Potted || b.Kind != target) continue;
                double dx = b.X - cue.X, dy = b.Y - cue.Y, d = dx * dx + dy * dy;
                if (d < best) { best = d; aim = Math.Atan2(dy, dx) * 180 / Math.PI; }
            }
            return aim;
        }

        private void PoolFinishMatch(PoolView v)
        {
            var m = _poolRef;
            v.Busy = true;
            PoolDraw(v);
            PoolLog(v, "result");
            if (m.Winner == 0) AnalyticsWin("3_POOL"); else AnalyticsLoss("3_POOL");
            int outcome = m.Winner == 0 ? 1 : 2;
            if (m.LastEvent == PoolRefMatch.EventBlackEarly || m.LastEvent == PoolRefMatch.EventBlackFoul)
                PoolBanner(v, Loc.T("BLACK DOWN"), Loc.T(m.LastEvent == PoolRefMatch.EventBlackEarly ? "The 8 ball dropped too soon" : "The 8 ball went down with a foul"), PoolGold);
            Action show = () => VersusRoundEnd("Pool", outcome, m.VsBot, () =>
            {
                _poolRef = m.Rematch(); PoolStore(); ShowReferencePool();
                AnalyticsNextLevel("3_POOL");
            }, () => BackToLobby("3_POOL"));
            if (MotionInstant) { show(); return; }
            if (m.LastEvent == PoolRefMatch.EventWin) PoolWinBurst(v);
            VersusAfter(v.Session, 1.2f, show);
        }

        private void PoolWinBurst(PoolView v)
        {
            var rng = new System.Random(7);
            for (int i = 0; i < 18; i++)
            {
                double a = rng.NextDouble() * Math.PI * 2;
                float speed = 380 + (float)rng.NextDouble() * 320;
                var star = NutsFxStar(v.Fx, i % 2 == 0 ? PoolGold : Color.white, v.Cx, v.Cy, 26 + (float)rng.NextDouble() * 18);
                var fx = star.gameObject.AddComponent<NutsFxParticle>();
                fx.Velocity = new Vector2((float)Math.Cos(a) * speed, (float)Math.Sin(a) * speed);
                fx.Gravity = 600; fx.Spin = (i % 2 == 0 ? 1 : -1) * 200; fx.Life = .9f;
            }
        }

        // ---- helpers ----

        private sealed class PoolTouch : MonoBehaviour, IPointerDownHandler, IInitializePotentialDragHandler, IDragHandler, IPointerUpHandler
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

        private sealed class PoolDriver : MonoBehaviour
        {
            public Action<float> Tick;
            private void Update() { if (Tick != null) Tick(Mathf.Min(Time.unscaledDeltaTime, .1f)); }
            private void OnDestroy() { Tick = null; }
        }
    }
}
