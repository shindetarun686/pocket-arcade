using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace PocketArcade
{
    // Ball Run (132_SLOPE) rebuilt as a real 3D scene from the original APK
    // prefab data (UIReview/apk-ui-analysis-20261125/132_SLOPE.md): a glossy
    // magenta ball rolling down a 15-degree slope of dark navy platforms with
    // neon blue tile lines, magenta death blocks, half-pipe tunnels with cyan
    // speed arrows, ramps, side towers and black distance fog; perspective
    // camera FOV 65 at offset (0, 2.3, -3) pitched 25 degrees, far clip 120;
    // drag left/right to steer; "Speed Up" text on speed panels; score + ALL
    // TIME header and the score Game Over card (the original has no revive).
    // A dedicated camera (own layer 30) renders into a RenderTexture shown by a
    // RawImage behind the HUD; every 3D object lives under one root that is
    // destroyed with the page (the texture is released too). Rules:
    // BallRunRefRun (ballrun.v2 holds the per-tier best scores).
    public sealed partial class PocketArcadeApp
    {
        private static readonly Color BallRunFloorFace = Grape.C(0x6E9CC8);
        private static readonly Color BallRunFloorLine = Grape.C(0x3F6C96);
        private static readonly Color BallRunDeathFace = Grape.C(0xC95A6C);
        private static readonly Color BallRunDeathLine = Grape.C(0xF0B0B8);
        private static readonly Color BallRunTowerFace = Grape.C(0xC9A24A);
        private static readonly Color BallRunTowerLine = Grape.C(0xE6CC86);
        private static readonly Color BallRunTunnelFace = Grape.C(0x3F6A92);
        private static readonly Color BallRunRimFace = Grape.C(0xB98A3A);
        private static readonly Color BallRunRimLine = Grape.C(0xF0DDA0);
        private static readonly Color BallRunArrow = Grape.C(0xF6F0DC);
        private static readonly Color BallRunBallUp = Grape.C(0xC24A72);
        private static readonly Color BallRunBallDown = Grape.C(0x5A1230);
        private static readonly Color BallRunBallRim = Grape.C(0xF0B4C8);
        private static readonly Color BallRunTrail = Grape.C(0xD97C98);
        private static readonly Color BallRunHelperBg = Grape.C(0xFBF8F2, 160);   // Player_Helper BG #FCADFF67
        private static readonly Color BallRunHelperInk = Grape.C(0xD9D2C8);
        private static readonly Color BallRunPill = Grape.C(0x251A3A, 225);          // designed: header pills on the night scene
        private const float BallRunTile = 2.7f;                                            // Platform_36x3: 100 x 8 floor = 36 x 3 tiles
        private const float BallRunCameraFov = 65f;                                        // defaultCameraFOV
        private static readonly Vector3 BallRunCameraOffset = new Vector3(0, 2.3f, -3f);   // cameraOffset
        private const float BallRunCameraPitch = 25f;                                      // GameCamera rotation x
        private const float BallRunFarClip = 120f;                                         // GameCamera far clip
        private const int BallRunLayer = 30;                                               // own layer (unused in TagManager; Tower uses 31)

        private sealed class BallRunPlaced
        {
            public Transform T;
            public float X, H, S;
            public BallRunObstacle Mover;
            public int PieceId = -1;
        }

        // Owns the 3D scene; destroyed (with everything it created) together with the page.
        private sealed class BallRunWorld : MonoBehaviour
        {
            public GameObject Root;
            public Transform Track, Ball, BallVisual;
            public Camera Camera;
            public RawImage View;
            public RenderTexture Rt;
            public int RtW, RtH;
            public TrailRenderer Trail;
            public Material Floor, Death, Tower, Tunnel, Rim, Arrow, BallMat, TrailMat;
            public readonly List<UnityEngine.Object> Owned = new List<UnityEngine.Object>();
            public readonly Dictionary<string, Mesh> Meshes = new Dictionary<string, Mesh>();
            public readonly List<BallRunPlaced> Placed = new List<BallRunPlaced>();
            public readonly HashSet<int> Built = new HashSet<int>();
            public readonly Stack<GameObject> TowerPool = new Stack<GameObject>();
            public float OriginS, OriginH, NextTowerS = -12, CamX, CamY, BumpTime = -1, Fov = BallRunCameraFov, Rolled;
            public int TowerIndex;
            public bool CameraReady;

            private void OnDisable() { Dispose(); }
            private void OnDestroy() { Dispose(); }

            // The camera renders into a texture shown by a RawImage on the page
            // (the app canvas is opaque, so drawing behind it is invisible).
            public void EnsureTexture()
            {
                if (Camera == null || View == null) return;
                int sw = Mathf.Max(64, Screen.width), sh = Mathf.Max(64, Screen.height);
                if (Rt != null && sw == RtW && sh == RtH) return;
                RtW = sw; RtH = sh;
                float scale = Reference3DTextureScale(sw, sh);
                var next = new RenderTexture(Mathf.Max(32, Mathf.RoundToInt(sw * scale)), Mathf.Max(32, Mathf.RoundToInt(sh * scale)), 24, RenderTextureFormat.ARGB32);
                next.name = "BallRun.RT"; next.antiAliasing = 4; next.Create();
                Camera.targetTexture = next; View.texture = next;
                if (Rt != null) { Rt.Release(); Destroy(Rt); }
                Rt = next;
            }

            public void Dispose()
            {
                if (Camera != null) Camera.targetTexture = null;
                if (View != null) View.texture = null;
                if (Rt != null) { Rt.Release(); Destroy(Rt); }
                Rt = null;
                if (Root != null) Destroy(Root);
                Root = null;
                foreach (var o in Owned) if (o != null) Destroy(o);
                Owned.Clear(); Meshes.Clear(); Placed.Clear(); Built.Clear(); TowerPool.Clear();
            }
        }

        // Drag left/right (TouchScroll), or hold still on the left/right half
        // (the original's tap controls) as a single-pointer alternative.
        private sealed class BallRunInput : MonoBehaviour, IPointerDownHandler, IInitializePotentialDragHandler, IDragHandler, IPointerUpHandler
        {
            public Action Pressed;
            public int HoldDir;
            private float _drag, _downTime;
            private int _pointer = int.MinValue;
            private Vector2 _down, _last;
            private bool _moved;

            private bool Local(PointerEventData data, out Vector2 p)
            {
                return RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)transform, data.position, data.pressEventCamera, out p);
            }

            public float TakeDrag() { float d = _drag; _drag = 0; return d; }

            public void OnPointerDown(PointerEventData data)
            {
                if (_pointer != int.MinValue) return;
                Vector2 p;
                if (!Local(data, out p)) return;
                _pointer = data.pointerId; _down = _last = p; _downTime = Time.unscaledTime; _moved = false; HoldDir = 0;
                if (Pressed != null) Pressed();
            }

            public void OnInitializePotentialDrag(PointerEventData data) { data.useDragThreshold = false; }

            public void OnDrag(PointerEventData data)
            {
                if (data.pointerId != _pointer) return;
                Vector2 p;
                if (!Local(data, out p)) return;
                _drag += p.x - _last.x; _last = p;
                if (Mathf.Abs(p.x - _down.x) > 12) { _moved = true; HoldDir = 0; }
            }

            public void OnPointerUp(PointerEventData data)
            {
                if (data.pointerId != _pointer) return;
                _pointer = int.MinValue; HoldDir = 0;
            }

            private void Update()
            {
                if (_pointer == int.MinValue || _moved || Time.unscaledTime - _downTime < .25f) return;
                HoldDir = _down.x < ((RectTransform)transform).rect.width / 2 ? -1 : 1;
            }

            private void OnDisable() { _pointer = int.MinValue; HoldDir = 0; _drag = 0; }
        }

        private void ShowReferenceBallRun()
        {
            int session = ++_screenSession;
            const string id = "132_SLOPE";
            const string saveKey = "ballrun.v2";
            int tier = Mathf.Clamp(ReferenceDifficultyFor(id), 0, 4);
            bool stepMode = MotionInstant && !UiMotion.Reduced;   // tests: no real-time loop, advanced by BallRun.Step
            bool calm = UiMotion.Reduced;                          // reduced motion: no bumps, zooms or particles
            BallRunRefSave record;
            try { record = BallRunRefRun.Validate(SaveStore.Load<BallRunRefSave>(saveKey)); }
            catch (ArgumentException) { record = BallRunRefRun.NewSave(); }
            var run = new BallRunRefRun(stepMode ? 1320 + tier : Environment.TickCount, tier);
            int bestAtStart = BallRunRefRun.BestFor(record, tier);
            bool finished = false, sparkled = false, helperGone = false;
            float H = ReviewHeight, k = 720f / 966f;   // original canvas (1920 x 1080, match 0.5) on a phone ~966 units wide
            int seenLand = 0, seenLaunch = 0, seenBoost = 0, lastLoggedScore = 0;
            float speedUpClock = -1, helperClock = -1, deathClock = -1;

            // ---- Page (transparent: the 3D camera renders behind it) ----
            var page = ReviewPage(new Color(0, 0, 0, 0), "Reference.BallRun");
            _back = () => BackToLobby(id);
            var world = page.gameObject.AddComponent<BallRunWorld>();
            // Paper page, then the rounded scene card: sky, hills, clouds and fields drawn behind the 3D view
            // (the camera clears to transparent). Order is paper, card (sky .. view), touch surface, HUD.
            var paper = Panel(page, PaperPage); paper.name = "BallRun.Paper"; Place(paper, 0, 0, 720, H); paper.GetComponent<Image>().raycastTarget = false;
            const float cardX = 32, cardY = 164;
            float cardH = Mathf.Max(400, H - cardY - 60);
            var cardShadow = Panel(page, new Color(.14f, .1f, .15f, ReferenceDarkMode ? 0f : .20f)); cardShadow.name = "BallRun.CardShadow";
            Place(cardShadow, cardX, cardY + 10, 656, cardH); ReviewPlate(cardShadow, cardShadow.GetComponent<Image>().color, 44); cardShadow.GetComponent<Image>().raycastTarget = false;
            var card = Panel(page, Color.white); card.name = "BallRun.Card"; Place(card, cardX, cardY, 656, cardH); ReviewPlate(card, Color.white, 44);
            card.GetComponent<Image>().raycastTarget = false; card.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            var scene = new GameObject("BallRun.Scene", typeof(RectTransform)).GetComponent<RectTransform>();
            scene.SetParent(card, false); Place(scene, -cardX, -cardY, 720, H);
            float horizon = H * .36f;
            var skyImage = GrapeImage(scene, "BallRun.Sky", BallRunSkySprite(), Color.white);
            Place(skyImage.rectTransform, 0, 0, 720, horizon + 40);
            BallRunScenery(scene, horizon, H);
            var view = new GameObject("BallRun.View", typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage)).GetComponent<RawImage>();
            view.transform.SetParent(scene, false); view.raycastTarget = false; view.color = Color.white; Place(view.rectTransform, 0, 0, 720, H);
            world.View = view;
            var touch = Panel(page, new Color(0, 0, 0, 0)); touch.name = "BallRun.Touch"; Place(touch, 0, 0, 720, H);
            var input = UiMotion.Ensure<BallRunInput>(touch.gameObject);
            Func<bool> alive = () => session == _screenSession && page != null && world != null && world.Root != null;
            Action fresh = () => ShowReferenceBallRun();
            PaperGameIconButton(page, "BallRun.Back", "PaperBack", 8, 64, 96, 44, PaperText, () => BackToLobby(id));
            PaperGameIconButton(page, "BallRun.Restart", "PaperReset", 616, 64, 96, 44, PaperText,
                () => { if (!finished) Confirm(Loc.T("New run?"), Loc.T("Start a new run? Your best score is kept."), () => { fresh(); AnalyticsRestart(id); }); });
            var tierName = SortDifficultyNames[Mathf.Clamp(tier, 0, SortDifficultyNames.Length - 1)];
            var tierLabel = ReviewText(page, PaperT(PaperMeSentence(tierName), tierName), 180, 34, 360, 26, 20, PaperText2, false);
            tierLabel.name = "BallRun.Tier"; tierLabel.alignment = TextAnchor.MiddleCenter; tierLabel.raycastTarget = false;
            var pills = WordKitHeader(page, new[] { PaperT("Score", "SCORE"), PaperT("Best", "ALL TIME") },
                new[] { "0", bestAtStart.ToString() }, new[] { PaperText, PaperText }, new[] { 170f, 170f });

            // "Speed Up" (Speed_Up_TEXT: white, 150 pt, 0, -700 from the centre, Scala 0 -> 1.1 -> 0).
            var speedUp = ReviewText(page, Loc.T("Speed Up"), 0, H / 2 + 700 * k - 75, 720, 150, Mathf.RoundToInt(150 * k), Color.white);
            speedUp.name = "BallRun.SpeedUp"; speedUp.alignment = TextAnchor.MiddleCenter; speedUp.raycastTarget = false;
            speedUp.resizeTextForBestFit = true; speedUp.resizeTextMinSize = 40; speedUp.resizeTextMaxSize = Mathf.RoundToInt(150 * k);
            var speedOutline = speedUp.gameObject.AddComponent<Outline>(); speedOutline.effectColor = Grape.C(0x221535, 200); speedOutline.effectDistance = new Vector2(3, -3);
            speedUp.gameObject.SetActive(false);

            // Player_Helper_Alternative: pink rounded plate, slider with two arrows, moving hand, "Drag your finger to move".
            var helper = new GameObject("BallRun.Helper", typeof(RectTransform), typeof(CanvasGroup)).GetComponent<RectTransform>();
            helper.SetParent(page, false); Place(helper, 0, 0, 720, H);
            var helperGroup = helper.GetComponent<CanvasGroup>(); helperGroup.blocksRaycasts = false; helperGroup.interactable = false;
            var plate = Panel(helper, BallRunHelperBg); plate.name = "BallRun.Helper.Plate"; Place(plate, 40, H / 2 - 235, 640, 470);
            ReviewPlate(plate, BallRunHelperBg, 44); plate.GetComponent<Image>().raycastTarget = false;
            var slider = Panel(helper, BallRunHelperInk); slider.name = "BallRun.Helper.Slider";
            PlaceCentered(slider, 360 - 3000 * .23f * k / 2, H / 2 - 214 * k - 128 * .23f * k / 2, 3000 * .23f * k, 128 * .23f * k);
            ReviewPlate(slider, BallRunHelperInk, 14); slider.GetComponent<Image>().raycastTarget = false;
            var arrowSprite = Art.ReferenceIcon("DirectionArrow");
            for (int side = -1; side <= 1; side += 2)
            {
                var arrow = Panel(helper, PaperText2); arrow.name = side < 0 ? "BallRun.Helper.ArrowL" : "BallRun.Helper.ArrowR";
                var img = arrow.GetComponent<Image>(); img.sprite = arrowSprite; img.preserveAspect = true; img.raycastTarget = false;
                if (arrowSprite == null) img.sprite = ReviewDisc();
                PlaceCentered(arrow, 360 + side * 400 * k - 180 * k / 2, H / 2 - 214 * k - 86 * k / 2, 180 * k, 86 * k);
                arrow.localRotation = Quaternion.Euler(0, 0, side < 0 ? -90 : 90);
            }
            RectTransform hand = null;
            var mano = Art.ReferenceIcon("Mano");
            if (mano != null)
            {
                hand = Panel(helper, PaperAccent); hand.name = "BallRun.Helper.Hand";
                var img = hand.GetComponent<Image>(); img.sprite = mano; img.preserveAspect = true; img.raycastTarget = false;
                PlaceCentered(hand, 360 + 58 * k - 111.7f * 1.5f * k / 2, H / 2 - 129 * 1.5f * k / 2, 111.7f * 1.5f * k, 129 * 1.5f * k);
                hand.localRotation = Quaternion.Euler(0, 0, 30);
            }
            var drag = ReviewText(helper, Loc.T("Drag your finger to move"), 60, H / 2 + 215.5f * k - 70, 600, 140, Mathf.RoundToInt(72 * k), PaperText2);
            drag.name = "BallRun.Helper.Text"; drag.alignment = TextAnchor.MiddleCenter; drag.raycastTarget = false;
            drag.resizeTextForBestFit = true; drag.resizeTextMinSize = 28; drag.resizeTextMaxSize = Mathf.RoundToInt(72 * k);
            var dragOutline = drag.gameObject.AddComponent<Outline>(); dragOutline.effectColor = new Color(0, 0, 0, 0); dragOutline.effectDistance = new Vector2(2, -2);
            float handX = hand != null ? hand.anchoredPosition.x : 0;

            // ---- 3D scene ----
            BallRunBuildScene(world, run);

            Action log = () =>
            {
                Debug.Log("ReferenceBallRun tier=" + tier + " started=" + run.Started + " distance=" + Mathf.RoundToInt(run.Distance) + " score=" + run.Score
                    + " best=" + Mathf.Max(BallRunRefRun.BestFor(record, tier), run.Score) + " speed=" + run.EffectiveSpeed.ToString("0.0")
                    + " boost=" + (run.BoostTimer > 0) + " x=" + run.X.ToString("0.00") + " grounded=" + run.Grounded
                    + " pieces=" + run.Pieces.Count + " over=" + !run.Alive + (run.Alive ? "" : " cause=" + run.DeathCause));
            };

            Action updateScores = () =>
            {
                pills[0].text = run.Score.ToString();
                pills[1].text = Mathf.Max(BallRunRefRun.BestFor(record, tier), run.Score).ToString();
                if (!sparkled && bestAtStart > 0 && run.Score > bestAtStart)
                {
                    sparkled = true;
                    if (!MotionInstant) NumbersSparkle(page, 451, 110, BallRunTrail);
                }
            };

            Action start = () =>
            {
                if (finished || run.Started || !alive()) return;
                if (_root.Find("ConfirmationOverlay") != null) return;
                run.Start(); helperClock = 0;
                if (stepMode) { helper.gameObject.SetActive(false); helperGone = true; }
                log();
            };
            input.Pressed = start;

            Action gameOver = () =>
            {
                if (!alive()) return;
                int score = run.Score;
                bool newBest = BallRunRefRun.RecordRun(record, tier, score);
                SaveStore.Write(saveKey, record);
                RecordBest(id + ".score", score, false);
                int best = BallRunRefRun.BestFor(record, tier);
                Debug.Log("ReferenceBallRun gameover tier=" + tier + " score=" + score + " best=" + best + " cause=" + run.DeathCause + " distance=" + Mathf.RoundToInt(run.Distance));
                NumbersGameOver("BallRun", tier, score, best, newBest && score > 0, () => { fresh(); AnalyticsNextLevel(id); }, () => BackToLobby(id));
            };

            Action onDeath = () =>
            {
                finished = true; deathClock = 0;
                AnalyticsLoss(id, run.Score);
                Play(Sfx.Pop); // destroySound "Pop"
                updateScores(); log();
                if (world.Trail != null) world.Trail.emitting = false;
                if (stepMode || calm) { if (world.BallVisual != null) world.BallVisual.localScale = Vector3.zero; }
                else BallRunBurst(world, alive);
                if (stepMode) gameOver();
                else StartCoroutine(ResultAfter(session, 1.0f, gameOver));
            };

            // One simulation + view frame.
            Action<float, bool> frame = (dt, simulate) =>
            {
                if (!alive()) return;
                if (simulate && run.Alive && run.Started)
                {
                    float units = input.TakeDrag() / 720f * 6f * 2.2f;   // touchDragMultiplier 6; 13 world units per page width (designed)
                    if (units != 0) run.Drag(units);
                    int keys = (Input.GetKey(KeyCode.LeftArrow) || Input.GetKey(KeyCode.A) ? -1 : 0) + (Input.GetKey(KeyCode.RightArrow) || Input.GetKey(KeyCode.D) ? 1 : 0);
                    run.HoldDir = keys != 0 ? keys : input.HoldDir;
                    run.Step(dt);
                }
                else input.TakeDrag();
                BallRunSync(world, run, dt, calm || stepMode);
                if (run.LandCount != seenLand)
                {
                    seenLand = run.LandCount; Play(Sfx.Place); // floorLandSound "Tum"
                    if (!calm && !stepMode) world.BumpTime = 0;
                }
                if (run.LaunchCount != seenLaunch) { seenLaunch = run.LaunchCount; Play(Sfx.Flip); } // hittingRampSound "Swish"
                if (run.BoostCount != seenBoost)
                {
                    seenBoost = run.BoostCount; Play(Sfx.Good); // speedUpSound
                    speedUp.gameObject.SetActive(true); speedUpClock = 0;
                    if (stepMode) speedUp.rectTransform.localScale = Vector3.one;
                    log();
                }
                if (speedUpClock >= 0 && !stepMode)
                {
                    // Scala: 0 -> 1.1 -> 0 over 2 s (velocita 0.5); reduced motion: hold at 1 then hide.
                    speedUpClock += dt;
                    float t = Mathf.Clamp01(speedUpClock / 2f);
                    speedUp.rectTransform.localScale = Vector3.one * (calm ? 1 : 1.1f * Mathf.Sin(t * Mathf.PI));
                    if (t >= 1) { speedUp.gameObject.SetActive(false); speedUpClock = -1; }
                }
                // Helpers: shown until the first touch, gone 2 s later (helpersDisappearDelay 2).
                if (!helperGone)
                {
                    if (helperClock >= 0)
                    {
                        helperClock += dt;
                        helperGroup.alpha = Mathf.Clamp01(1 - (helperClock - 1.6f) / .4f);
                        if (helperClock >= 2) { helper.gameObject.SetActive(false); helperGone = true; }
                    }
                    if (hand != null && !calm && !stepMode)
                    {
                        // Muovi: +-200 px, velocita 0.6, curve 0 -> 1 -> 0 -> -1 -> 0.
                        float phase = Time.unscaledTime * .6f;
                        hand.anchoredPosition = new Vector2(handX + 200 * k * Mathf.Sin(phase * Mathf.PI * 2), hand.anchoredPosition.y);
                    }
                }
                if (run.Score != lastLoggedScore && run.Score % 20 == 0) { lastLoggedScore = run.Score; log(); }
                updateScores();
                if (!run.Alive && !finished) onDeath();
                if (deathClock >= 0) deathClock += dt;
            };

            // Hidden controls for tests and keyboard-free automation (not drawn).
            Action<string, Action> hidden = (name, action) =>
            {
                var b = ReviewButton(page, name, "", new Color(0, 0, 0, 0), action, 0, 0, 1, 1);
                foreach (var g in b.GetComponentsInChildren<Graphic>()) g.raycastTarget = false;
            };
            hidden("BallRun.Start", () => start());
            hidden("BallRun.Step", () => { if (!finished) { start(); for (int i = 0; i < 15; i++) frame(1f / 30f, true); log(); } });
            hidden("BallRun.Auto", () => { if (!finished) { start(); for (int i = 0; i < 15; i++) { run.AutoSteer(); frame(1f / 30f, true); } log(); } });
            hidden("BallRun.Left", () => { if (!finished) { start(); run.Drag(-2f); frame(0, false); log(); } });
            hidden("BallRun.Right", () => { if (!finished) { start(); run.Drag(2f); frame(0, false); log(); } });

            touch.SetAsFirstSibling();
            card.SetAsFirstSibling();            // the scene card (sky, 3D view) behind the touch surface and the HUD
            cardShadow.SetAsFirstSibling();
            paper.SetAsFirstSibling();
            frame(0, false);
            updateScores(); log();
            if (!stepMode) StartCoroutine(BallRunTicker(alive, () => _root != null && _root.Find("ConfirmationOverlay") != null, frame));
        }

        private static Sprite _ballRunSky;

        // Sky gradient (blue at the top, pale at the horizon), generated once and cached.
        private static Sprite BallRunSkySprite()
        {
            if (_ballRunSky != null) return _ballRunSky;
            const int h = 64;
            var texture = new Texture2D(1, h, TextureFormat.RGBA32, false);
            texture.wrapMode = TextureWrapMode.Clamp; texture.filterMode = FilterMode.Bilinear;
            var top = new Color(.57f, .72f, .84f, 1f); var bottom = new Color(.84f, .89f, .90f, 1f);
            var pixels = new Color32[h];
            for (int y = 0; y < h; y++) pixels[y] = Color.Lerp(bottom, top, y / (float)(h - 1));
            texture.SetPixels32(pixels); texture.Apply(false, true);
            return _ballRunSky = Sprite.Create(texture, new Rect(0, 0, 1, h), new Vector2(.5f, .5f), 100);
        }

        // Hills, clouds and striped fields behind the 3D track (drawing only, all ignore input).
        private static void BallRunScenery(RectTransform scene, float horizon, float height)
        {
            var disc = ReviewDisc();
            var far = Panel(scene, new Color32(168, 200, 176, 255)); far.name = "BallRun.HillFar"; far.GetComponent<Image>().sprite = disc; far.GetComponent<Image>().raycastTarget = false;
            Place(far, 300, horizon - 200, 700, 400);
            var near = Panel(scene, new Color32(140, 182, 156, 255)); near.name = "BallRun.HillNear"; near.GetComponent<Image>().sprite = disc; near.GetComponent<Image>().raycastTarget = false;
            Place(near, -160, horizon - 150, 820, 330);
            var cloudA = HangCloud(scene, 130, horizon - 360, 190, 80); cloudA.name = "BallRun.CloudA";
            var cloudB = HangCloud(scene, 560, horizon - 280, 200, 84); cloudB.name = "BallRun.CloudB";
            var ground = Panel(scene, new Color32(188, 214, 166, 255)); ground.name = "BallRun.Ground"; ground.GetComponent<Image>().raycastTarget = false;
            Place(ground, 0, horizon, 720, height - horizon);
            var strip = Panel(scene, new Color32(232, 218, 186, 255)); strip.name = "BallRun.Horizon"; strip.GetComponent<Image>().raycastTarget = false;
            Place(strip, 0, horizon, 720, 18);
            float y = horizon + 18, band = 16;
            while (y < height)
            {
                var stripe = Panel(scene, new Color(.45f, .62f, .35f, .12f)); stripe.name = "BallRun.Stripe"; stripe.GetComponent<Image>().raycastTarget = false;
                Place(stripe, 0, y + band, 720, band * 1.0f);
                y += band * 2; band *= 1.35f;
            }
        }

        private IEnumerator BallRunTicker(Func<bool> alive, Func<bool> paused, Action<float, bool> frame)
        {
            while (alive())
            {
                float dt = Mathf.Min(Time.unscaledDeltaTime, 1f / 20f);
                frame(dt, !paused());
                yield return null;
            }
        }

        // ---------------- Scene construction ----------------
        private void BallRunBuildScene(BallRunWorld w, BallRunRefRun run)
        {
            w.Root = new GameObject("BallRun.World");
            w.Root.transform.position = new Vector3(-5000, -2000, 0);   // far from Tower's world (5000, 0, 0)
            w.Root.layer = BallRunLayer;
            var track = new GameObject("BallRun.Track").transform; track.gameObject.layer = BallRunLayer;
            track.SetParent(w.Root.transform, false);
            track.localRotation = Quaternion.Euler(BallRunRefRun.SlopeDegrees, 0, 0);   // All_Pivot pitch 15
            w.Track = track;

            var camObject = new GameObject("BallRun.Camera"); camObject.layer = BallRunLayer;
            camObject.transform.SetParent(w.Root.transform, false);
            var cam = camObject.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0, 0, 0, 0);   // transparent: the sky and fields are drawn behind the view
            cam.fieldOfView = BallRunCameraFov; cam.nearClipPlane = .3f; cam.farClipPlane = BallRunFarClip;
            cam.allowHDR = false; cam.allowMSAA = true; cam.useOcclusionCulling = false; cam.depth = -40; cam.cullingMask = 1 << BallRunLayer;
            // Headless runs (-nographics Unity tests) have a null graphics device; off-screen rendering there crashes.
            if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null) cam.enabled = false;
            w.Camera = cam;
            w.EnsureTexture();

            Shader grid = Resources.Load<Shader>("BallRun/BallRunGrid");
            Shader ball = Resources.Load<Shader>("BallRun/BallRunBall");
            w.Floor = BallRunMaterial(w, grid, BallRunFloorFace, BallRunFloorLine, .045f);
            w.Death = BallRunMaterial(w, grid, BallRunDeathFace, BallRunDeathLine, .05f);
            w.Tower = BallRunMaterial(w, grid, BallRunTowerFace, BallRunTowerLine, .045f);
            w.Tunnel = BallRunMaterial(w, grid, BallRunTunnelFace, BallRunTowerLine, .045f);
            w.Rim = BallRunMaterial(w, grid, BallRunRimFace, BallRunRimLine, .08f);
            w.Arrow = BallRunMaterial(w, grid, BallRunArrow, BallRunArrow, 0);
            if (ball != null && ball.isSupported)
            {
                w.BallMat = new Material(ball); w.BallMat.SetColor("_ColorUp", BallRunBallUp); w.BallMat.SetColor("_ColorDown", BallRunBallDown);
                w.BallMat.SetColor("_RimColor", BallRunBallRim);
            }
            else w.BallMat = BallRunMaterial(w, null, BallRunBallUp, BallRunBallRim, 0);
            w.Owned.Add(w.BallMat);
            var sprites = Shader.Find("Sprites/Default");
            if (sprites != null) { w.TrailMat = new Material(sprites); w.Owned.Add(w.TrailMat); }

            // Ball: Player scale 0.75 x 0.5, collider radius 1.08 -> radius 0.405.
            var ballRoot = new GameObject("BallRun.Ball").transform; ballRoot.gameObject.layer = BallRunLayer;
            ballRoot.SetParent(track, false); w.Ball = ballRoot;
            var sphereMesh = BallRunSphereMesh(); w.Owned.Add(sphereMesh);
            var sphere = BallRunRenderer(ballRoot, "BallRun.Ball.Visual", sphereMesh, w.BallMat);
            sphere.transform.localScale = Vector3.one * BallRunRefRun.BallRadius * 2;
            w.BallVisual = sphere.transform;
            if (w.TrailMat != null)
            {
                // Ball_Trail: time 0.3, width 0.717 -> 1 (x ball diameter), #EE5CFF -> transparent white.
                var trail = ballRoot.gameObject.AddComponent<TrailRenderer>();
                trail.sharedMaterial = w.TrailMat; trail.time = .3f; trail.minVertexDistance = .1f;
                trail.widthCurve = new AnimationCurve(new Keyframe(0, .717f), new Keyframe(.58f, 1f), new Keyframe(1, 1f));
                trail.widthMultiplier = BallRunRefRun.BallRadius * 2;
                var gradient = new Gradient();
                gradient.SetKeys(new[] { new GradientColorKey(BallRunTrail, 0), new GradientColorKey(Color.white, 1) },
                    new[] { new GradientAlphaKey(.85f, 0), new GradientAlphaKey(0, 1) });
                trail.colorGradient = gradient;
                trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; trail.receiveShadows = false;
                trail.emitting = false;
                w.Trail = trail;
            }
        }

        private static Material BallRunMaterial(BallRunWorld w, Shader grid, Color face, Color line, float lineWidth)
        {
            Material m;
            if (grid != null && grid.isSupported)
            {
                m = new Material(grid);
                m.SetColor("_FaceColor", face); m.SetColor("_LineColor", line); m.SetFloat("_LineWidth", lineWidth);
                m.SetColor("_FogColor", Grape.C(0xCFDDD0));   // far track fades into the pale horizon haze, not black
                m.SetFloat("_FogStart", 70); m.SetFloat("_FogEnd", BallRunFarClip - 2);
            }
            else
            {
                // Fallback (shader missing): always-included sprite shader with a baked tile texture, no fog.
                m = new Material(Shader.Find("Sprites/Default"));
                const int size = 64;
                var tex = new Texture2D(size, size, TextureFormat.RGBA32, true);
                var pixels = new Color32[size * size];
                int px = Mathf.Max(lineWidth > 0 ? 2 : 0, Mathf.RoundToInt(lineWidth * size));
                for (int y = 0; y < size; y++)
                    for (int x = 0; x < size; x++)
                    {
                        bool edge = x < px || y < px || x >= size - px || y >= size - px;
                        pixels[y * size + x] = edge ? (Color32)line : (Color32)face;
                    }
                tex.SetPixels32(pixels); tex.wrapMode = TextureWrapMode.Repeat; tex.filterMode = FilterMode.Trilinear; tex.Apply(true, false);
                m.mainTexture = tex; w.Owned.Add(tex);
            }
            w.Owned.Add(m);
            return m;
        }

        private static GameObject BallRunRenderer(Transform parent, string name, Mesh mesh, Material material, params Material[] more)
        {
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            go.layer = BallRunLayer;
            go.transform.SetParent(parent, false);
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.GetComponent<MeshRenderer>();
            if (more != null && more.Length > 0)
            {
                var all = new Material[more.Length + 1]; all[0] = material; Array.Copy(more, 0, all, 1, more.Length);
                r.sharedMaterials = all;
            }
            else r.sharedMaterial = material;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
            r.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off; r.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
            return go;
        }

        private static BallRunPlaced BallRunPlace(BallRunWorld w, Transform t, float x, float h, float s, int pieceId)
        {
            var p = new BallRunPlaced { T = t, X = x, H = h, S = s, PieceId = pieceId };
            w.Placed.Add(p);
            return p;
        }

        private void BallRunBuildPiece(BallRunWorld w, BallRunPiece p)
        {
            var root = new GameObject("BallRun.Piece." + p.Id + "." + p.Name).transform; root.gameObject.layer = BallRunLayer;
            root.SetParent(w.Track, false);
            root.localRotation = Quaternion.Euler(0, 0, p.Roll);
            BallRunPlace(w, root, p.X, p.H, p.S0, p.Id);

            // Floor slab (1 unit thick, top at the surface), curves follow the S-shaped centre line.
            float tileW = p.Width / Mathf.Max(1, Mathf.Round(p.Width / BallRunTile));
            float tileL = p.Length / Mathf.Max(1, Mathf.Round(p.Length / BallRunTile));
            string key = "slab." + p.Kind + "." + p.Length + "." + p.Width + "." + p.FloorShift + "." + p.CurveAmp;
            Mesh slab;
            if (!w.Meshes.TryGetValue(key, out slab))
            {
                slab = BallRunSlabMesh(p, tileW, tileL); w.Meshes[key] = slab; w.Owned.Add(slab);
            }
            BallRunRenderer(root, "Floor", slab, w.Floor);
            float endShift = p.CenterAt(p.S1) - p.X;
            if (p.Ramp)
            {
                // Ramp at the end of the platform, pitched up by the serialized ramp angle.
                var pivot = new GameObject("RampPivot").transform; pivot.gameObject.layer = BallRunLayer; pivot.SetParent(root, false);
                pivot.localPosition = new Vector3(endShift, 0, p.Length); pivot.localRotation = Quaternion.Euler(-BallRunRefRun.RampDegrees, 0, 0);
                var ramp = BallRunRenderer(pivot, "Ramp", BallRunBoxMesh(w, p.RampWidth, 1, BallRunRefRun.RampLength, BallRunTile), w.Floor);
                ramp.transform.localPosition = new Vector3(0, -.5f, BallRunRefRun.RampLength / 2);
            }
            if (p.Kind == BallRunPiece.Tunnel)
            {
                string tk = "tunnel." + p.Length;
                Mesh arch;
                if (!w.Meshes.TryGetValue(tk, out arch)) { arch = BallRunArchMesh(p.Length); w.Meshes[tk] = arch; w.Owned.Add(arch); }
                var tunnel = BallRunRenderer(root, "Tunnel", arch, w.Tunnel, w.Rim);
                tunnel.transform.localPosition = new Vector3(p.FloorShift, 0, 0);
            }
            if (p.Boost > 0)
            {
                // Speed_Up: six cyan chevrons 5 units apart (scale 0.65).
                Mesh chevron;
                if (!w.Meshes.TryGetValue("chevron", out chevron)) { chevron = BallRunChevronMesh(); w.Meshes["chevron"] = chevron; w.Owned.Add(chevron); }
                for (int i = 0; i < 6; i++)
                {
                    float s = p.SpeedS0 - p.S0 + 2 + i * 5;
                    if (s > p.Length - 1) break;
                    var a = BallRunRenderer(root, "SpeedArrow." + i, chevron, w.Arrow);
                    a.transform.localPosition = new Vector3(p.FloorShift, .03f, s);
                }
            }
            if (p.RoofS1 > p.RoofS0)
            {
                // Fake tunnel roof (Floor_Tunnel 3 x 3 x 20 above the gap between the walls).
                float len = p.RoofS1 - p.RoofS0;
                var roof = BallRunRenderer(root, "Roof", BallRunBoxMesh(w, 3, 3, len, BallRunTile), w.Floor);
                roof.transform.localPosition = new Vector3(p.FloorShift, 4f, p.RoofS0 - p.S0 + len / 2);
            }
            // Death blocks (stacks of cubes, long walls) placed in track space.
            foreach (var o in p.Obstacles)
            {
                for (int level = 0; level < o.Stack; level++)
                {
                    var block = BallRunRenderer(w.Track, "BallRun.Block", BallRunBoxMesh(w, o.Size, o.Size, o.Length, 0), w.Death).transform;
                    var placed = BallRunPlace(w, block, o.X, p.H + o.Size * (level + .5f), o.S, p.Id);
                    placed.Mover = o.MoveAmp > 0 ? o : null;
                }
            }
        }

        // Cached box mesh: centred, tile <= 0 gives one tile per face (death cubes).
        private static Mesh BallRunBoxMesh(BallRunWorld w, float x, float y, float z, float tile)
        {
            string key = "box." + x + "." + y + "." + z + "." + tile;
            Mesh mesh;
            if (w.Meshes.TryGetValue(key, out mesh)) return mesh;
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
            Vector3 hx = new Vector3(x / 2, 0, 0), hy = new Vector3(0, y / 2, 0), hz = new Vector3(0, 0, z / 2);
            Func<float, float> tiles = size => tile > 0 ? Mathf.Max(1, Mathf.Round(size / tile)) : 1;
            BallRunFace(v, uv, t, hy, hx, hz, tiles(x), tiles(z));
            BallRunFace(v, uv, t, -hy, hx, -hz, tiles(x), tiles(z));
            BallRunFace(v, uv, t, hx, hz, hy, tiles(z), tiles(y));
            BallRunFace(v, uv, t, -hx, -hz, hy, tiles(z), tiles(y));
            BallRunFace(v, uv, t, hz, -hx, hy, tiles(x), tiles(y));
            BallRunFace(v, uv, t, -hz, hx, hy, tiles(x), tiles(y));
            mesh = BallRunMesh("BallRunBox", v, uv, t, null);
            w.Meshes[key] = mesh; w.Owned.Add(mesh);
            return mesh;
        }

        // Face centred at c with half-axes u (right) and v (up); cross(v, u) is the outward normal.
        private static void BallRunFace(List<Vector3> v, List<Vector2> uv, List<int> t, Vector3 c, Vector3 u, Vector3 up, float tilesU, float tilesV)
        {
            BallRunQuad(v, uv, t, c - u - up, c - u + up, c + u + up, c + u - up,
                new Vector2(0, 0), new Vector2(0, tilesV), new Vector2(tilesU, tilesV), new Vector2(tilesU, 0), Vector3.Cross(up, u));
        }

        // Adds a quad a-b-c-d, flipping the winding so the face looks along `normal`.
        private static void BallRunQuad(List<Vector3> v, List<Vector2> uv, List<int> t, Vector3 a, Vector3 b, Vector3 c, Vector3 d,
            Vector2 ua, Vector2 ub, Vector2 uc, Vector2 ud, Vector3 normal)
        {
            int i = v.Count;
            v.Add(a); v.Add(b); v.Add(c); v.Add(d);
            uv.Add(ua); uv.Add(ub); uv.Add(uc); uv.Add(ud);
            if (Vector3.Dot(Vector3.Cross(b - a, c - a), normal) >= 0) { t.Add(i); t.Add(i + 1); t.Add(i + 2); t.Add(i); t.Add(i + 2); t.Add(i + 3); }
            else { t.Add(i); t.Add(i + 2); t.Add(i + 1); t.Add(i); t.Add(i + 3); t.Add(i + 2); }
        }

        private static Mesh BallRunMesh(string name, List<Vector3> v, List<Vector2> uv, List<int> t, List<int> second)
        {
            var mesh = new Mesh { name = name };
            mesh.SetVertices(v); mesh.SetUVs(0, uv);
            var colors = new List<Color32>(v.Count); for (int i = 0; i < v.Count; i++) colors.Add(new Color32(255, 255, 255, 255));
            mesh.SetColors(colors);
            if (second != null) { mesh.subMeshCount = 2; mesh.SetTriangles(t, 0); mesh.SetTriangles(second, 1); }
            else mesh.SetTriangles(t, 0);
            mesh.RecalculateNormals(); mesh.RecalculateBounds();
            return mesh;
        }

        // Floor slab in piece space: top at y = 0, s from 0 to Length, centre line from the piece.
        private static Mesh BallRunSlabMesh(BallRunPiece p, float tileW, float tileL)
        {
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
            int n = p.Kind == BallRunPiece.Curve ? 48 : 1;
            float half = p.Width / 2, depth = 1;
            for (int i = 0; i < n; i++)
            {
                float s0 = p.Length * i / n, s1 = p.Length * (i + 1) / n;
                float c0 = p.CenterAt(p.S0 + s0) - p.X, c1 = p.CenterAt(p.S0 + s1) - p.X;
                Vector3 l0 = new Vector3(c0 - half, 0, s0), r0 = new Vector3(c0 + half, 0, s0), l1 = new Vector3(c1 - half, 0, s1), r1 = new Vector3(c1 + half, 0, s1);
                Vector3 down = new Vector3(0, -depth, 0);
                float u0 = s0 / tileL, u1 = s1 / tileL, wv = p.Width / tileW, dv = depth / tileW;
                BallRunQuad(v, uv, t, l0, l1, r1, r0, new Vector2(0, u0), new Vector2(0, u1), new Vector2(wv, u1), new Vector2(wv, u0), Vector3.up);
                BallRunQuad(v, uv, t, l0 + down, r0 + down, r1 + down, l1 + down, new Vector2(0, u0), new Vector2(wv, u0), new Vector2(wv, u1), new Vector2(0, u1), Vector3.down);
                BallRunQuad(v, uv, t, r0 + down, r0, r1, r1 + down, new Vector2(u0, 0), new Vector2(u0, dv), new Vector2(u1, dv), new Vector2(u1, 0), Vector3.right);
                BallRunQuad(v, uv, t, l1 + down, l1, l0, l0 + down, new Vector2(u1, 0), new Vector2(u1, dv), new Vector2(u0, dv), new Vector2(u0, 0), Vector3.left);
                if (i == 0) BallRunQuad(v, uv, t, l0 + down, l0, r0, r0 + down, new Vector2(0, 0), new Vector2(0, dv), new Vector2(wv, dv), new Vector2(wv, 0), Vector3.back);
                if (i == n - 1) BallRunQuad(v, uv, t, r1 + down, r1, l1, l1 + down, new Vector2(0, 0), new Vector2(0, dv), new Vector2(wv, dv), new Vector2(wv, 0), Vector3.forward);
            }
            return BallRunMesh("BallRunSlab", v, uv, t, null);
        }

        // Half-pipe tunnel (Tunnel 1: 9.2 wide, ~6.7 high): inner and outer grid
        // surfaces (sub-mesh 0) and magenta entrance/exit rims (sub-mesh 1).
        private static Mesh BallRunArchMesh(float length)
        {
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>(); var rims = new List<int>();
            const int segments = 18;
            const float a = 4.6f, b = 6.7f, thick = .45f, drop = -.6f;
            float arc = 0;
            Func<float, float, Vector3> at = (theta, grow) => new Vector3((a + grow) * Mathf.Cos(theta), (b + grow) * Mathf.Sin(theta) + drop, 0);
            for (int j = 0; j < segments; j++)
            {
                float t0 = Mathf.PI * j / segments, t1 = Mathf.PI * (j + 1) / segments;
                Vector3 i0 = at(t0, 0), i1 = at(t1, 0), o0 = at(t0, thick), o1 = at(t1, thick);
                Vector3 mid = (i0 + i1) / 2, inward = new Vector3(-mid.x, -(mid.y - drop), 0).normalized;
                float step = (i1 - i0).magnitude / BallRunTile;
                Vector3 len = new Vector3(0, 0, length);
                float lv = length / BallRunTile;
                BallRunQuad(v, uv, t, i0, i0 + len, i1 + len, i1, new Vector2(arc, 0), new Vector2(arc, lv), new Vector2(arc + step, lv), new Vector2(arc + step, 0), inward);
                BallRunQuad(v, uv, t, o0, o1, o1 + len, o0 + len, new Vector2(arc, 0), new Vector2(arc + step, 0), new Vector2(arc + step, lv), new Vector2(arc, lv), -inward);
                arc += step;
                int before = t.Count;
                BallRunQuad(v, uv, t, i0, o0, o1, i1, new Vector2(0, 0), new Vector2(0, .4f), new Vector2(1, .4f), new Vector2(1, 0), Vector3.back);
                BallRunQuad(v, uv, t, i0 + len, i1 + len, o1 + len, o0 + len, new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, .4f), new Vector2(0, .4f), Vector3.forward);
                for (int r = before; r < t.Count; r++) rims.Add(t[r]);
                t.RemoveRange(before, t.Count - before);
            }
            return BallRunMesh("BallRunTunnel", v, uv, t, rims);
        }

        // Unit-diameter UV sphere (our own mesh; avoids CreatePrimitive and the physics module).
        private static Mesh BallRunSphereMesh()
        {
            const int rings = 16, sectors = 24;
            var v = new List<Vector3>(); var n = new List<Vector3>(); var t = new List<int>();
            for (int r = 0; r <= rings; r++)
            {
                float phi = Mathf.PI * r / rings;
                for (int sct = 0; sct <= sectors; sct++)
                {
                    float theta = 2 * Mathf.PI * sct / sectors;
                    var dir = new Vector3(Mathf.Sin(phi) * Mathf.Cos(theta), Mathf.Cos(phi), Mathf.Sin(phi) * Mathf.Sin(theta));
                    v.Add(dir * .5f); n.Add(dir);
                }
            }
            for (int r = 0; r < rings; r++)
                for (int sct = 0; sct < sectors; sct++)
                {
                    int a = r * (sectors + 1) + sct, b = a + sectors + 1;
                    // Outward-facing (clockwise seen from outside).
                    t.Add(a); t.Add(a + 1); t.Add(b);
                    t.Add(a + 1); t.Add(b + 1); t.Add(b);
                }
            var mesh = new Mesh { name = "BallRunSphere" };
            mesh.SetVertices(v); mesh.SetNormals(n); mesh.SetTriangles(t, 0); mesh.RecalculateBounds();
            return mesh;
        }

        // Speed-up chevron lying on the floor, pointing down the slope (+S).
        private static Mesh BallRunChevronMesh()
        {
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
            const float span = 2.2f, half = .32f;
            Vector3 tip = new Vector3(0, 0, span);
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 foot = new Vector3(side * span, 0, 0);
                Vector3 dir = (tip - foot).normalized, across = new Vector3(dir.z, 0, -dir.x) * half;
                BallRunQuad(v, uv, t, foot - across, tip - across, tip + across, foot + across,
                    Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero, Vector3.up);
            }
            return BallRunMesh("BallRunChevron", v, uv, t, null);
        }

        // ---------------- Per-frame view sync ----------------
        private void BallRunSync(BallRunWorld w, BallRunRefRun run, float dt, bool still)
        {
            if (w == null || w.Root == null) return;
            w.EnsureTexture();   // recreated when the screen size changes
            // Re-base the drawing origin every 256 units so far-away coordinates stay precise.
            float targetS = Mathf.Floor(run.S / 256f) * 256f;
            if (targetS != w.OriginS)
            {
                float newH = Mathf.Round(run.H / 32f) * 32f;
                Vector3 shift = w.Track.TransformVector(new Vector3(0, w.OriginH - newH, w.OriginS - targetS));
                w.OriginS = targetS; w.OriginH = newH;
                if (w.Trail != null)
                {
                    var points = new Vector3[w.Trail.positionCount];
                    int count = w.Trail.GetPositions(points);
                    for (int i = 0; i < count; i++) points[i] += shift;
                    w.Trail.SetPositions(points);
                }
                if (w.Camera != null) w.Camera.transform.position += shift;
                w.CamX += shift.x; w.CamY += shift.y;
            }
            // New pieces and buildings.
            foreach (var p in run.Pieces)
                if (!w.Built.Contains(p.Id)) { w.Built.Add(p.Id); BallRunBuildPiece(w, p); }
            BallRunTowers(w, run);
            // Drop objects of forgotten pieces.
            for (int i = w.Placed.Count - 1; i >= 0; i--)
            {
                var placed = w.Placed[i];
                bool gone = placed.T == null || (placed.PieceId >= 0 && run.PieceById(placed.PieceId) == null) || (placed.PieceId == -2 && placed.S < run.S - 40);
                if (!gone) continue;
                if (placed.T != null)
                {
                    if (placed.PieceId == -2) { placed.T.gameObject.SetActive(false); w.TowerPool.Push(placed.T.gameObject); }
                    else Destroy(placed.T.gameObject);
                }
                w.Placed.RemoveAt(i);
            }
            foreach (var placed in w.Placed)
            {
                float x = placed.Mover != null ? run.ObstacleX(placed.Mover, run.Time) : placed.X;
                placed.T.localPosition = new Vector3(x, placed.H - w.OriginH, placed.S - w.OriginS);
            }

            // Ball: rolls with the distance travelled, tilts with the bank.
            w.Ball.localPosition = new Vector3(run.X, run.H + BallRunRefRun.BallRadius - w.OriginH, run.S - w.OriginS);
            float rolled = run.S - w.Rolled; w.Rolled = run.S;
            if (run.Alive && w.BallVisual != null) w.BallVisual.Rotate(Vector3.right, rolled / BallRunRefRun.BallRadius * Mathf.Rad2Deg, Space.Self);
            if (w.Trail != null && run.Started && run.Alive && !w.Trail.emitting) w.Trail.emitting = true;

            // Camera: cameraOffset (0, 2.3, -3) in world space, pitch 25, eased sideways/vertically.
            Vector3 ballWorld = w.Ball.position;
            Vector3 target = ballWorld + BallRunCameraOffset;
            if (!w.CameraReady || dt <= 0) { w.CamX = target.x; w.CamY = target.y; w.CameraReady = true; }
            else
            {
                w.CamX = Mathf.Lerp(w.CamX, target.x, 1 - Mathf.Exp(-10 * dt));
                w.CamY = Mathf.Lerp(w.CamY, target.y, 1 - Mathf.Exp(-9 * dt));
            }
            float bump = 0;
            if (w.BumpTime >= 0 && !still)
            {
                // hittingGroundCameraBumpDuration 0.2, intensity 2, curve 0 -> 1 (0.25) -> 0.
                w.BumpTime += dt;
                float u = Mathf.Clamp01(w.BumpTime / .2f);
                bump = (u < .25f ? u / .25f : 1 - (u - .25f) / .75f) * .06f * 2;
                if (u >= 1) w.BumpTime = -1;
            }
            w.Camera.transform.position = new Vector3(w.CamX, w.CamY - bump, target.z);
            w.Camera.transform.rotation = Quaternion.Euler(BallRunCameraPitch, 0, 0);
            float fov = BallRunCameraFov + (!still && run.BoostTimer > 0 ? 6 : 0);   // designed zoom during boosts (ZoomDuringBoost)
            w.Fov = dt > 0 ? Mathf.Lerp(w.Fov, fov, 1 - Mathf.Exp(-6 * dt)) : fov;
            w.Camera.fieldOfView = w.Fov;
        }

        // Side towers (Chunk1/Chunk2: 8 x 160 x 8 blocks tilted -30 degrees, pairs
        // 13.8 apart, 25 +- 1 units from the middle).
        private void BallRunTowers(BallRunWorld w, BallRunRefRun run)
        {
            while (w.NextTowerS < run.S + 130)
            {
                float s = w.NextTowerS;
                float centre = 0, top = run.H;
                foreach (var p in run.Pieces)
                    if (s >= p.S0 - 10 && s <= p.End + 10) { centre = p.CenterAt(Mathf.Clamp(s, p.S0, p.S1)); top = p.H; break; }
                for (int side = -1; side <= 1; side += 2)
                {
                    bool high = (w.TowerIndex + (side > 0 ? 1 : 0)) % 2 == 0;
                    float x = centre + side * (25 + UnityEngine.Random.Range(-1f, 1f) + (high ? 4 : -4));
                    GameObject tower;
                    if (w.TowerPool.Count > 0) { tower = w.TowerPool.Pop(); tower.SetActive(true); }
                    else
                    {
                        tower = new GameObject("BallRun.Tower"); tower.layer = BallRunLayer;
                        tower.transform.SetParent(w.Track, false);
                        tower.transform.localRotation = Quaternion.Euler(-30 - BallRunRefRun.SlopeDegrees, 0, 0);
                        var body = BallRunRenderer(tower.transform, "Body", BallRunBoxMesh(w, 8, 160, 8, BallRunTile), w.Tower);
                        body.transform.localPosition = new Vector3(0, -80, 0);
                    }
                    BallRunPlace(w, tower.transform, x, top + 6 + (high ? 10 : 0), s, -2);
                }
                w.TowerIndex++;
                w.NextTowerS += 13.8f;
            }
        }

        // Render-texture scale for the full-screen 3D views (Ball Run, Tower): the
        // view covers the whole screen, so the texture matches the real screen
        // pixels (long side capped at 2400) on devices; WebGL keeps its 1600 px
        // budget.
        private static float Reference3DTextureScale(int screenW, int screenH)
        {
#if UNITY_WEBGL
            const float cap = 1600f;
#else
            const float cap = 2400f;
#endif
            return Mathf.Min(1f, cap / Mathf.Max(1, Mathf.Max(screenW, screenH)));
        }

        // VFX_Ball_Destroyed [D] (Player scale 0.75, VFX scale 0.47, billboards in
        // a plane facing the camera, no gravity): the ball shrinks in 0.2 s
        // (deathScaleDownDuration); after 0.1 s a "Bordo" square frame grows to
        // 4.5 x 0.47 = 2.1 units (size curve 0 -> 1 at 50 % of 0.5 s), tinted
        // white -> #ED93ED (57 %) -> white, opaque to 58 %, gone at 79 %; after
        // 0.3 s 12 flat pieces burst from the ball's rim: 2 purple frames
        // #F57FF5 (0.32), 3 pink squares #F16EF2 (0.25), 5 cyan #2BFEFF and 2
        // white (0.1-0.21), start speed 30 / 20-25 / 10-15 x 0.35 quickly
        // damped by the speed limit (1.23 easing to 0 at 75 %, dampen 0.46,
        // drag 1.36), life 0.5-1 s, opaque to 42 %. Opaque materials: the fade is
        // drawn as a shrink [I].
        private sealed class BallRunBurstPiece
        {
            public Transform T; public Vector2 Pos, Vel; public float Size, Life, Delay, Age; public bool Frame;
        }

        private void BallRunBurst(BallRunWorld w, Func<bool> alive)
        {
            if (w == null || w.Root == null || w.Camera == null) return;
            var grid = Resources.Load<Shader>("BallRun/BallRunGrid");
            var holder = new GameObject("BallRun.Burst").transform; holder.gameObject.layer = BallRunLayer;
            holder.SetParent(w.Root.transform, false); holder.position = w.Ball.position; holder.rotation = w.Camera.transform.rotation;
            var unit = BallRunBoxMesh(w, 1, 1, .02f, 0);
            Func<Transform, Material, Transform> frame = (parent, mat) =>
            {
                // Hollow square (Bordo: border 20 % of the side) from four bars, unit size.
                var f = new GameObject("Frame").transform; f.gameObject.layer = BallRunLayer; f.SetParent(parent, false);
                for (int i = 0; i < 4; i++)
                {
                    var bar = BallRunRenderer(f, "Bar", unit, mat).transform;
                    bool horizontal = i < 2; float sign = i % 2 == 0 ? 1 : -1;
                    bar.localPosition = horizontal ? new Vector3(0, sign * .4f, 0) : new Vector3(sign * .4f, 0, 0);
                    bar.localScale = horizontal ? new Vector3(1, .2f, 1) : new Vector3(.2f, .6f, 1);
                }
                return f;
            };
            var flashMat = BallRunMaterial(w, grid, Color.white, Color.white, 0);
            var flash = frame(holder, flashMat); flash.localScale = Vector3.zero;
            var pieces = new List<BallRunBurstPiece>();
            Action<Color, int, float, float, float, float, bool> add = (tint, count, sizeMin, sizeMax, speedMin, speedMax, isFrame) =>
            {
                var mat = BallRunMaterial(w, grid, tint, tint, 0);
                for (int i = 0; i < count; i++)
                {
                    float a = UnityEngine.Random.value * Mathf.PI * 2; var dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                    var t = isFrame ? frame(holder, mat) : BallRunRenderer(holder, "Quad", unit, mat).transform;
                    t.localScale = Vector3.zero;
                    pieces.Add(new BallRunBurstPiece { T = t, Pos = dir * .145f, Vel = dir * Mathf.Lerp(speedMin, speedMax, UnityEngine.Random.value) * .35f,
                        Size = Mathf.Lerp(sizeMin, sizeMax, UnityEngine.Random.value) * .35f, Life = .5f + UnityEngine.Random.value * .5f, Delay = .3f, Frame = isFrame });
                }
            };
            add(new Color32(245, 127, 245, 255), 2, .9f, .9f, 30, 30, true);
            add(new Color32(241, 110, 242, 255), 3, .72f, .72f, 20, 25, false);
            add(new Color32(43, 254, 255, 255), 5, .3f, .6f, 10, 15, false);
            add(Color.white, 2, .3f, .6f, 10, 15, false);
            StartCoroutine(BallRunBurstPlay(w, alive, holder, flash, flashMat, pieces));
        }

        private IEnumerator BallRunBurstPlay(BallRunWorld w, Func<bool> alive, Transform holder, Transform flash, Material flashMat, List<BallRunBurstPiece> pieces)
        {
            float time = 0; Color pink = new Color32(237, 147, 237, 255);
            while (time < 1.35f && alive() && holder != null)
            {
                float dt = Mathf.Min(Time.unscaledDeltaTime, 1f / 20f); time += dt;
                if (w.BallVisual != null) w.BallVisual.localScale = Vector3.one * BallRunRefRun.BallRadius * 2 * Mathf.Clamp01(1 - time / .2f);
                if (w.Camera != null) holder.rotation = w.Camera.transform.rotation;
                // Main frame: delay 0.1, life 0.5.
                float u = Mathf.Clamp01((time - .1f) / .5f);
                if (flash != null)
                {
                    float grow = Mathf.SmoothStep(0, 1, Mathf.Clamp01(u / .5f)), fade = u < .58f ? 1 : Mathf.Clamp01(1 - (u - .58f) / .21f);
                    flash.localScale = time < .1f || u >= 1 ? Vector3.zero : new Vector3(2.1f * grow, 2.1f * grow, 1) * fade;
                    var tint = u < .57f ? Color.Lerp(Color.white, pink, u / .57f) : Color.Lerp(pink, Color.white, (u - .57f) / .43f);
                    if (flashMat != null) { flashMat.color = tint; if (flashMat.HasProperty("_FaceColor")) { flashMat.SetColor("_FaceColor", tint); flashMat.SetColor("_LineColor", tint); } }
                }
                foreach (var p in pieces)
                {
                    if (p.T == null) continue;
                    if (time < p.Delay) continue;
                    p.Age += dt; float k = p.Age / p.Life;
                    if (k >= 1) { p.T.localScale = Vector3.zero; continue; }
                    float limit = 1.23f * .35f * Mathf.Clamp01(1 - k / .75f), speed = p.Vel.magnitude;
                    if (speed > limit && speed > 0) p.Vel *= Mathf.Lerp(1, limit / speed, 1 - Mathf.Pow(1 - .46f, dt * 30));
                    p.Vel *= Mathf.Exp(-1.36f * dt);
                    p.Pos += p.Vel * dt;
                    float visible = k < .42f ? 1 : Mathf.Clamp01(1 - (k - .42f) / .58f);
                    p.T.localPosition = new Vector3(p.Pos.x, p.Pos.y, -.05f);
                    p.T.localScale = new Vector3(p.Size, p.Size, 1) * visible;
                }
                yield return null;
            }
            if (holder != null) Destroy(holder.gameObject);
        }
    }
}
