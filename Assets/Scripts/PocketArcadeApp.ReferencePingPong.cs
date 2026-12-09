using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace PocketArcade
{
    // Ping Pong (1_PINGPONG) rebuilt from the original APK prefab
    // (UIReview/apk-ui-analysis-20261126/1_PINGPONG.md). The original is a
    // flat top-down scene: an orthographic camera (size 20, looking straight
    // down, clear colour #FBCF6E, dark mode #3D3729) over sprites lying on the
    // table plane, so it is drawn here in uGUI at ReviewHeight / 40 px per
    // world unit: black table frame 12.27 x 22.05, green #76CA3E surface
    // 10.97 x 20.76, white centre line 0.64, black/white net 0.80 / 0.20,
    // red #FF5F57 (you, south, z -12) and blue #00D0FF (bot or friend, north,
    // z +12, turned 180 degrees) Racchetta sprites drawn above the ball, a
    // black-rimmed white ball (1.86 / 1.02) that grows to 1.4x when high and
    // shrinks to 0.7x when it falls to the floor, 20 % black shadows (rackets
    // +0.5 to the right and the ball on the table, clipped to the table; the
    // ball's floor shadow under it) and the white 0.3 s ball trail. The finger
    // moves the racket (bottom half; top half for the friend's racket), the
    // racket's swing over the last 0.2 s sets the shot's power, direction and
    // spin. First to 7 points; the shell's YOU vs BOT bar (or the friend PvP
    // layout) shows the points and the shared versus result screen ends the
    // match. Rules: PingPongRefBoard (save pingpong.v2, Codex's
    // pingpong.v1.<tier> saves untouched).
    public sealed partial class PocketArcadeApp
    {
        private PingPongRefBoard _pingPongRef;
        private Func<bool> _pingPongRefHit;          // test hook: one assisted player contact
        private const string PingPongRefKey = "pingpong.v2";
        private const string PingPongModeKey = "pingpong.v2.mode";
        private static readonly Color PingPongPage = new Color32(42, 24, 96, 255);      // camera lightColor [D]
        private static readonly Color PingPongPageDark = new Color32(21, 14, 34, 255);  // camera darkColor [D]
        private static readonly Color PingPongTableGreen = new Color32(58, 104, 150, 255); // table blue (name kept), darker than the racket
        private static readonly Color PingPongRed = new Color32(184, 58, 86, 255);       // RacchettaROSSA sprite [D]
        private static readonly Color PingPongBlue = new Color32(112, 168, 222, 255);      // RacchettaBLU sprite [D]
        private static readonly Color PingPongShade = new Color(0, 0, 0, .2f);                // shadows #00000033 [D]
        private const int PingPongTrailLength = 18;                                           // TrailRenderer time 0.3 s at 60 Hz [D]
        private static Sprite _pingPongRacketSprite;

        // For the lead: PLAY VS. BOT / PLAY VS. FRIEND on the setup screen.
        private void SetReferencePingPongMode(bool vsBot)
        {
            SaveStore.SetInt(PingPongModeKey, vsBot ? 1 : 0);
            if (_pingPongRef != null && _pingPongRef.VsBot != vsBot) _pingPongRef = null;
        }

        // Test hook: serve / return once with an assisted racket. True when the south player hit.
        private bool PingPongRefTestMove()
        {
            return _pingPongRefHit != null && _pingPongRefHit();
        }

        private static Sprite PingPongRacketSprite()
        {
            if (_pingPongRacketSprite != null) return _pingPongRacketSprite;
            var texture = Resources.Load<Texture2D>("PingPong/Racchetta");
            if (texture == null) return null;
            _pingPongRacketSprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(.5f, .5f), 100, 0, SpriteMeshType.FullRect);
            return _pingPongRacketSprite;
        }

        // ScalaInBaseAdAltezza: 1.0 -> 1.4 between heights 1 and 5, 1.0 -> 0.7 between -1 and -5 [D].
        private static float PingPongBallScale(float h)
        {
            if (h > 1) return 1 + .4f * Mathf.Clamp01((h - 1) / 4f);
            if (h < -1) return 1 - .3f * Mathf.Clamp01((-h - 1) / 4f);
            return 1;
        }

        private static string PingPongPhaseName(int phase)
        {
            switch (phase)
            {
                case PingPongRefBoard.Serve: return "serve";
                case PingPongRefBoard.Flight: return "flight";
                case PingPongRefBoard.Rebound: return "rebound";
                case PingPongRefBoard.Dead: return "point";
                default: return "over";
            }
        }

        private void ShowReferencePingPong()
        {
            int session = ++_screenSession;
            const string id = "1_PINGPONG";
            const string prefix = "PingPong";
            int tier = Mathf.Clamp(ReferenceDifficultyFor(id), 0, PingPongRefBoard.Tiers - 1);
            bool vsBot = SaveStore.GetInt(PingPongModeKey, 1) != 0;
            bool stepMode = MotionInstant && !UiMotion.Reduced;   // tests: no real-time loop, driven by the hidden buttons
            bool fxOn = !MotionInstant;                            // decorative motion (trail, pops, hint hand)
            if (_pingPongRef == null || _pingPongRef.Tier != tier || _pingPongRef.VsBot != vsBot || _pingPongRef.Phase == PingPongRefBoard.Over)
            {
                PingPongRefBoard loaded = null;
                try { loaded = PingPongRefBoard.FromSave(SaveStore.Load<PingPongRefSave>(PingPongRefKey)); }
                catch (ArgumentException) { loaded = null; }
                if (loaded == null || loaded.Tier != tier || loaded.VsBot != vsBot || loaded.Phase == PingPongRefBoard.Over)
                    loaded = new PingPongRefBoard(tier, vsBot, stepMode ? 4100 + tier : Environment.TickCount);
                _pingPongRef = loaded;
            }
            var board = _pingPongRef;
            SaveStore.Write(PingPongRefKey, board.Save());

            float H = ReviewHeight, k = H / 40f;                 // orthographic size 20 -> 40 units tall
            float halfView = 360f / k;
            Func<float, float> px = x => 360 + x * k;
            Func<float, float> py = z => H / 2 - z * k;
            string tierName = SortDifficultyNames[tier];

            var page = ReviewPage(PaperPage, "Reference.PingPong");
            ArcPaperPage(page);
            _back = () => BackToLobby(id);
            var world = VersusLayer(page, prefix + ".World");

            // ---- Table (Tavolo): frame, surface, centre line, net ----
            // Brick surround behind the table (decoration only).
            float cardH = Mathf.Min(22.05f * k + 120, 2 * (H / 2 - 204)), cardY = H / 2 - cardH / 2;
            ArcShadow(world, 32, cardY, 656, cardH, 44);
            var brickCard = ArcRounded(world, prefix + ".Surround", ReferenceDarkMode ? (Color)new Color32(120, 104, 80, 255) : (Color)new Color32(208, 184, 142, 255), 32, cardY, 656, cardH, 44);
            ArcLayer(brickCard, prefix + ".Bricks", ArcBrickSprite(), new Color(1, 1, 1, .9f), 0, 0, 656, cardH, true);
            var floorShadow = NutsFxImage(world, ReviewDisc(), PingPongShade, 0, 0, 1.23f * k, 1.23f * k);    // OmbraPallinaSotto: Cerchio_1024 x0.12
            floorShadow.name = prefix + ".BallFloorShadow";
            NutsFxImage(world, null, new Color32(36, 74, 112, 255), 360, H / 2, 12.27f * k, 22.05f * k).name = prefix + ".TableFrame";   // Campo_Bordo 8.18 x 14.7 x1.5
            NutsFxImage(world, null, PingPongTableGreen, 360, H / 2, 10.969f * k, 20.756f * k).name = prefix + ".Table";
            var tableShade = NutsFxImage(world, ArcShadeSprite(), Color.white, 360, H / 2, 10.969f * k, 20.756f * k); tableShade.name = prefix + ".TableShade";
            float lineIn = 1.0f * k, lineT = .16f * k, tw = 10.969f * k, th = 20.756f * k;
            NutsFxImage(world, null, Color.white, 360, H / 2 - th / 2 + lineIn, tw - 2 * lineIn, lineT).name = prefix + ".EdgeLine.Top";
            NutsFxImage(world, null, Color.white, 360, H / 2 + th / 2 - lineIn, tw - 2 * lineIn, lineT).name = prefix + ".EdgeLine.Bottom";
            NutsFxImage(world, null, Color.white, 360 - tw / 2 + lineIn, H / 2, lineT, th - 2 * lineIn).name = prefix + ".EdgeLine.Left";
            NutsFxImage(world, null, Color.white, 360 + tw / 2 - lineIn, H / 2, lineT, th - 2 * lineIn).name = prefix + ".EdgeLine.Right";
            NutsFxImage(world, null, Color.white, 360, H / 2, .64f * k, 20.756f * k).name = prefix + ".CentreLine";   // LineaBianca 4 x 129.7 Quad
            NutsFxImage(world, null, new Color32(120, 140, 166, 255), 360, H / 2, 10.99f * k, .805f * k).name = prefix + ".Net";
            NutsFxImage(world, null, new Color32(36, 28, 40, 255), 360 - 5.7f * k, H / 2, .7f * k, 1.9f * k).name = prefix + ".NetPost.Left";
            NutsFxImage(world, null, new Color32(36, 28, 40, 255), 360 + 5.7f * k, H / 2, .7f * k, 1.9f * k).name = prefix + ".NetPost.Right";          // ReteBordo 68.68 x 5.03 Quad
            NutsFxImage(world, null, Color.white, 360, H / 2, 10.99f * k, .199f * k).name = prefix + ".NetCore";      // ReteInterno 68.68 x 1.24 Quad

            // ---- Trail (TrailPallina: width 1.5 -> 0, alpha 0 -> 1 at 57 %, white) ----
            var trailLayer = VersusLayer(world, prefix + ".Trail");
            var trail = new RectTransform[fxOn ? PingPongTrailLength : 0];
            var trailImages = new Image[trail.Length];
            for (int i = 0; i < trail.Length; i++)
            {
                trail[i] = NutsFxImage(trailLayer, ReviewDisc(), new Color(1, 1, 1, 0), -100, -100, 10, 10);
                trailImages[i] = trail[i].GetComponent<Image>();
            }
            var trailX = new float[PingPongTrailLength]; var trailZ = new float[PingPongTrailLength];
            int trailCount = 0, trailHead = 0;

            // ---- Shadows on the table (SpriteMask: only visible over the surface) ----
            float maskX = 360 - 10.969f * k / 2, maskY = H / 2 - 20.756f * k / 2;
            var mask = new GameObject(prefix + ".TableShadows", typeof(RectTransform), typeof(RectMask2D)).GetComponent<RectTransform>();
            mask.SetParent(world, false); Place(mask, maskX, maskY, 10.969f * k, 20.756f * k);
            var sprite = PingPongRacketSprite();
            float racketW = 4.14f * k, racketH = 5.42f * k;      // Racchetta 414 x 542 px at 100 px/unit
            Func<Transform, Color, string, RectTransform> makeRacket = (parent, tint, name) =>
            {
                RectTransform rect;
                if (sprite != null)
                {
                    rect = NutsFxImage(parent, sprite, tint, 0, 0, racketW, racketH);
                    rect.GetComponent<Image>().preserveAspect = true;
                }
                else
                {
                    // Fallback drawing of the outlined paddle (round head + handle).
                    rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
                    rect.SetParent(parent, false); rect.anchorMin = rect.anchorMax = new Vector2(0, 1); rect.pivot = new Vector2(.5f, .5f);
                    rect.sizeDelta = new Vector2(racketW, racketH);
                    bool shade = tint.a < 1;
                    NutsFxImage(rect, null, shade ? tint : Color.black, racketW / 2, racketH * .8f, racketW * .3f, racketH * .4f);
                    NutsFxImage(rect, ReviewDisc(), shade ? tint : Color.black, racketW / 2, racketW / 2, racketW, racketW);
                    if (!shade) NutsFxImage(rect, ReviewDisc(), tint, racketW / 2, racketW / 2, racketW * .82f, racketW * .82f);
                }
                rect.name = name;
                return rect;
            };
            var racketShadows = new RectTransform[2];
            for (int p = 0; p < 2; p++) racketShadows[p] = makeRacket(mask, PingPongShade, prefix + ".RacketShadow." + p);
            var ballShadow = NutsFxImage(mask, ReviewDisc(), PingPongShade, 0, 0, 2.05f * k, 2.05f * k);       // OmbraPallina: Cerchio_128 x0.2
            ballShadow.name = prefix + ".BallShadow";

            // ---- Ball (Bordo black ring 1.86, Dentro white 1.02) and rackets (drawn above the ball) ----
            float ballOuter = 1.86f * k, ballInner = 1.02f * k;
            var ball = NutsFxImage(world, ReviewDisc(), new Color32(196, 190, 176, 255), 0, 0, ballOuter, ballOuter); ball.name = prefix + ".Ball";
            NutsFxImage(ball, ReviewDisc(), new Color32(250, 247, 238, 255), ballOuter / 2, ballOuter / 2, ballInner, ballInner).name = prefix + ".BallCore";
            var rackets = new RectTransform[2];
            rackets[0] = makeRacket(world, PingPongRed, prefix + ".Racket.Red");
            rackets[1] = makeRacket(world, PingPongBlue, prefix + ".Racket.Blue");
            rackets[1].localRotation = racketShadows[1].localRotation = Quaternion.Euler(0, 0, 180);
            var pulse = new float[2];

            // ---- Touch: TriggerGiocatoreSUD (bottom half) / NORD (top half, friend) ----
            var touchRect = Panel(page, new Color(0, 0, 0, 0)); touchRect.name = prefix + ".Touch"; Place(touchRect, 0, 0, 720, H);
            var touch = UiMotion.Ensure<PingPongTouch>(touchRect.gameObject);
            var pointerOwner = new Dictionary<int, int>();
            Action<int, Vector2> follow = (owner, pos) => board.SetTarget(owner, Mathf.Clamp((pos.x - 360) / k, -halfView, halfView), (H / 2 - pos.y) / k);

            // ---- HUD: Back + YOU vs BOT bar, or the friend PvP layout (pvpScorePosition 1, pvpExitPosition 1) ----
            Text[] scores;
            if (vsBot)
            {
                ArcBack(page, prefix + ".Back", () => BackToLobby(id));
                scores = ArcVersusBar(page, tierName, board.Red, board.Blue, "YOU", "BOT");
            }
            else scores = VersusFriendHud(page, prefix, 1, 1, board.Red, board.Blue, () => BackToLobby(id));

            // First-serve helper (independent): the tutorial hand swipes up behind the red racket.
            RectTransform hand = null; float handClock = 0;
            var handSprite = Art.ReferenceIcon("Mano");
            if (fxOn && handSprite != null && board.Red + board.Blue == 0 && board.Server == 0 && board.Phase == PingPongRefBoard.Serve)
            {
                hand = NutsFxImage(page, handSprite, Color.white, px(.8f), py(-13), 1.9f * k, 2.9f * k);
                hand.GetComponent<Image>().preserveAspect = true; hand.name = prefix + ".Hint";
                UiMotion.Ensure<CanvasGroup>(hand.gameObject).blocksRaycasts = false;
            }

            Action log = () => Debug.Log("ReferencePingPong tier=" + tier + " mode=" + (vsBot ? "bot" : "friend") + " score=" + board.Red + "-" + board.Blue
                + " phase=" + PingPongPhaseName(board.Phase) + " server=" + (board.Server == 0 ? "red" : "blue") + " rally=" + board.Rally + " hits=" + board.Hits
                + " d=" + board.Difficulty.ToString("0.00") + " winner=" + board.Winner);

            Action draw = () =>
            {
                for (int p = 0; p < 2; p++)
                {
                    float rx = px(board.RacketX[p]), ry = py(board.RacketZ[p]);
                    rackets[p].anchoredPosition = new Vector2(rx, -ry);
                    float s = 1 + .08f * Mathf.Clamp01(pulse[p] / .15f);
                    rackets[p].localScale = new Vector3(s, s, 1);
                    racketShadows[p].anchoredPosition = new Vector2(rx + .5f * k - maskX, -(ry - maskY));   // OmbraRacchetta local x +0.5 [D]
                }
                var b = board.Ball;
                float bx = px(b.X), by = py(b.Z), scale = PingPongBallScale(b.H);
                ball.anchoredPosition = new Vector2(bx, -by);
                ball.localScale = new Vector3(scale, scale, 1);
                bool onTable = b.H > -.5f;
                ballShadow.gameObject.SetActive(onTable);
                if (onTable) ballShadow.anchoredPosition = new Vector2(bx + .25f * Mathf.Max(0, b.H) * k - maskX, -(by - maskY));
                floorShadow.anchoredPosition = new Vector2(bx + .3f * k, -by);                          // OmbraPallinaSotto local x +0.3 [D]
                for (int i = 0; i < trail.Length; i++)
                {
                    if (i >= trailCount) { trailImages[i].color = new Color(1, 1, 1, 0); continue; }
                    int index = (trailHead - 1 - i + PingPongTrailLength * 2) % PingPongTrailLength;
                    float age = (i + 1) / (float)PingPongTrailLength;
                    float width = 1.5f * (1 - age) * k;
                    trail[i].anchoredPosition = new Vector2(px(trailX[index]), -py(trailZ[index]));
                    trail[i].sizeDelta = new Vector2(width, width);
                    trailImages[i].color = new Color(1, 1, 1, Mathf.Clamp01(age / .57f) * .9f);
                }
            };

            Action recordTrail = () =>
            {
                if (trail.Length == 0) return;
                int mode = board.Ball.Mode;
                if (mode == PingPongRefBall.Held || board.Phase == PingPongRefBoard.Serve) { trailCount = 0; return; }
                if (mode == PingPongRefBall.Resting) { if (trailCount > 0) trailCount--; return; }
                trailX[trailHead] = board.Ball.X; trailZ[trailHead] = board.Ball.Z;
                trailHead = (trailHead + 1) % PingPongTrailLength;
                trailCount = Mathf.Min(PingPongTrailLength, trailCount + 1);
            };

            int seenHits = board.Hits, seenPoints = board.PointsPlayed, seenServeOf = board.PointsPlayed;
            bool finished = false;
            Action events = () =>
            {
                if (board.Hits != seenHits)
                {
                    seenHits = board.Hits;
                    Play(Sfx.Tap);                                   // Pallina.suoniPallina: one short clip "PingPong1" [D]
                    if (board.Hitter >= 0) pulse[board.Hitter] = fxOn ? .15f : 0;
                    if (hand != null && board.Hitter == 0) { Destroy(hand.gameObject); hand = null; }
                    log();
                }
                if (board.PointsPlayed != seenPoints)
                {
                    seenPoints = board.PointsPlayed;
                    scores[0].text = board.Red.ToString(); scores[1].text = board.Blue.ToString();
                    AnalyticsScore(id, board.Red);
                    var scored = scores[board.LastPointWinner == 0 ? 0 : 1];
                    if (fxOn) UiMotion.Pop(scored.rectTransform, 0, .25f);
                    Play(!vsBot || board.LastPointWinner == 0 ? Sfx.Good : Sfx.Bad);
                    SaveStore.Write(PingPongRefKey, board.Save());
                    log();
                }
                if (board.Phase == PingPongRefBoard.Serve && seenServeOf != board.PointsPlayed)
                {
                    seenServeOf = board.PointsPlayed;
                    SaveStore.Write(PingPongRefKey, board.Save());
                    log();
                }
                if (board.Phase == PingPongRefBoard.Over && !finished)
                {
                    finished = true;
                    string who = vsBot ? (board.Winner == 0 ? "you" : "bot") : (board.Winner == 0 ? "red" : "blue");
                    string winsKey = PingPongRefKey + ".wins." + who;
                    SaveStore.SetInt(winsKey, SaveStore.GetInt(winsKey, 0) + 1);
                    SaveStore.Write(PingPongRefKey, board.Save());
                    log();
                    Action playAgain = () =>
                    {
                        _pingPongRef = new PingPongRefBoard(tier, vsBot, stepMode ? 4200 + tier + board.Seed % 97 : Environment.TickCount);
                        SaveStore.Write(PingPongRefKey, _pingPongRef.Save());
                        ShowReferencePingPong();
                        AnalyticsNextLevel(id);
                    };
                    Action home = () => BackToLobby(id);
                    int outcome = board.Winner == 0 ? 1 : 2;
                    if (outcome == 1) AnalyticsWin(id, board.Red); else AnalyticsLoss(id, board.Red);
                    if (MotionInstant) VersusRoundEnd(prefix, outcome, vsBot, playAgain, home);
                    else VersusAfter(session, .6f, () => VersusRoundEnd(prefix, outcome, vsBot, playAgain, home));
                }
            };

            Action<int> steps = n =>
            {
                for (int i = 0; i < n && board.Phase != PingPongRefBoard.Over; i++)
                {
                    board.Tick();
                    recordTrail();
                    if (board.Hits != seenHits || board.PointsPlayed != seenPoints) events();
                }
                events();
            };

            // One assisted contact for the human who is due to hit next (serve or
            // return); against the bot it first lets the bot play its shot.
            Func<bool> assistedHit = () =>
            {
                if (session != _screenSession || board.Phase == PingPongRefBoard.Over) return false;
                bool hit = false;
                for (int round = 0; round < 4 && !hit && board.Phase != PingPongRefBoard.Over; round++)
                {
                    if (board.Phase == PingPongRefBoard.Dead) { board.AdvanceToNextPoint(200); continue; }
                    int due = board.Phase == PingPongRefBoard.Serve ? board.Server : board.Receiver;
                    if (due < 0) { board.Advance(1); continue; }
                    if (!board.IsHuman(due)) { board.AdvanceUntilHit(due, 400); continue; }   // the bot serves or returns
                    if (board.Assist(due)) { hit = board.AdvanceUntilHit(due, 400); break; }
                    board.AdvanceToNextPoint(400);                                          // the incoming ball will not arrive legally
                }
                trailCount = 0;
                events(); draw();
                return hit;
            };
            _pingPongRefHit = assistedHit;

            touch.Down = (pointer, pos) =>
            {
                if (session != _screenSession || board.Phase == PingPongRefBoard.Over) return;
                int owner = vsBot || pos.y >= H / 2 ? 0 : 1;
                pointerOwner[pointer] = owner;
                follow(owner, pos);
                if (stepMode) draw();
            };
            touch.Drag = (pointer, pos) =>
            {
                int owner;
                if (session != _screenSession || !pointerOwner.TryGetValue(pointer, out owner)) return;
                follow(owner, pos);
            };
            touch.Up = pointer => pointerOwner.Remove(pointer);

            // Hidden controls for tests and automation (not drawn, no raycasts).
            Action<string, Action> hidden = (name, action) =>
            {
                var button = ReviewButton(page, name, "", new Color(0, 0, 0, 0), action, 0, 0, 1, 1);
                foreach (var g in button.GetComponentsInChildren<Graphic>()) g.raycastTarget = false;
            };
            hidden(prefix + ".Start", () =>
            {
                if (session != _screenSession || board.Phase != PingPongRefBoard.Serve) return;
                int server = board.Server;
                if (board.IsHuman(server)) { if (board.Assist(server)) board.AdvanceUntilHit(server, 30); }
                else board.AdvanceUntilHit(server, 240);
                trailCount = 0; events(); draw(); log();
            });
            hidden(prefix + ".Hit", () => { assistedHit(); log(); });
            hidden(prefix + ".Step", () => { if (session == _screenSession && board.Phase != PingPongRefBoard.Over) { steps(30); draw(); log(); } });

            // ---- Real-time driver: fixed 60 Hz ticks, keyboard play ----
            float jab = 0;
            if (!stepMode)
            {
                var driver = page.gameObject.AddComponent<PingPongRefDriver>();
                float accumulator = 0;
                driver.Tick = dt =>
                {
                    if (session != _screenSession || finished) return;
                    if (_root.Find("ConfirmationOverlay") != null || _root.Find(prefix + ".Confirm") != null) return;
                    // Keyboard: arrows move the red racket, Space swings it forward.
                    float kx = (Input.GetKey(KeyCode.RightArrow) ? 1 : 0) - (Input.GetKey(KeyCode.LeftArrow) ? 1 : 0);
                    if (kx != 0) board.SetTarget(0, board.TargetX[0] + kx * 14 * dt, board.TargetZ[0]);
                    if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.UpArrow)) { jab = .18f; board.SetTarget(0, board.TargetX[0], -7); }
                    if (jab > 0) { jab -= dt; if (jab <= 0) board.SetTarget(0, board.TargetX[0], -PingPongRefBoard.RacketLine); }
                    accumulator = Mathf.Min(accumulator + dt, .1f);
                    int n = 0;
                    while (accumulator >= PingPongRefBoard.Dt && n < 6) { accumulator -= PingPongRefBoard.Dt; n++; }
                    for (int p = 0; p < 2; p++) pulse[p] = Mathf.Max(0, pulse[p] - dt);
                    if (n > 0) steps(n);
                    if (hand != null)
                    {
                        if (board.Phase != PingPongRefBoard.Serve || board.Server != 0) { Destroy(hand.gameObject); hand = null; }
                        else
                        {
                            // Swipe up from below the racket towards the ball, fade at the top.
                            handClock = (handClock + dt) % 1.3f;
                            float t = Mathf.Clamp01(handClock / 1f), e = 1 - (1 - t) * (1 - t);
                            hand.anchoredPosition = new Vector2(px(.8f), -py(-15f + 5.5f * e));
                            hand.GetComponent<CanvasGroup>().alpha = handClock < 1 ? 1 - Mathf.Clamp01((t - .7f) / .3f) : 0;
                        }
                    }
                    draw();
                };
            }

            draw();
            log();
            if (board.Phase == PingPongRefBoard.Over) events();
        }

        // Full-page pointer surface; reports page coordinates (x right, y down).
        private sealed class PingPongTouch : MonoBehaviour, IPointerDownHandler, IInitializePotentialDragHandler, IDragHandler, IPointerUpHandler
        {
            public Action<int, Vector2> Down, Drag;
            public Action<int> Up;

            private bool Local(PointerEventData data, out Vector2 page)
            {
                Vector2 p;
                bool ok = RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)transform, data.position, data.pressEventCamera, out p);
                page = new Vector2(p.x, -p.y);
                return ok;
            }

            public void OnPointerDown(PointerEventData data) { Vector2 p; if (Down != null && Local(data, out p)) Down(data.pointerId, p); }
            public void OnInitializePotentialDrag(PointerEventData data) { data.useDragThreshold = false; }
            public void OnDrag(PointerEventData data) { Vector2 p; if (Drag != null && Local(data, out p)) Drag(data.pointerId, p); }
            public void OnPointerUp(PointerEventData data) { if (Up != null) Up(data.pointerId); }
        }

        private sealed class PingPongRefDriver : MonoBehaviour
        {
            public Action<float> Tick;

            private void Update()
            {
                if (Tick != null) Tick(Mathf.Min(Time.unscaledDeltaTime, .1f));
            }

            private void OnDestroy() { Tick = null; }
        }
    }
}
