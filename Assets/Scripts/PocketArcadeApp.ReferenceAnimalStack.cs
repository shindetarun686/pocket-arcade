using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace PocketArcade
{
    // Animal Stack (128_ANIMALTOWER) rebuilt as a real-time physics duel on
    // the shared Reference shell. Rules and numbers: AnimalStackRefMatch (APK
    // AnimalTowerSettings / controller data, UIReview/apk-ui-analysis-20261130/
    // 128_ANIMALTOWER.md). Layout follows the prefab [D]: sky page, grassy
    // platform, the animal hovering above the stack, a round DROP button at
    // the bottom (player 1, red) and, in friend mode, one at the top turned
    // round for player 2 (blue), red / blue turn overlays, the best-height
    // dotted line with a trophy, "Bot's turn" notice. Drag left / right to
    // move, tap to turn 30 degrees, DROP to release. Animals are our own
    // convex outlines drawn as UI meshes; wording is ours.
    // Saves: animalstack.ref.v1.<tier> (bot) / animalstack.ref.v1.friend;
    // mode animalstack.ref.mode (Codex's animalstack.v1.* untouched).
    public sealed partial class PocketArcadeApp
    {
        private AnimalStackRefMatch _animalStackRef;
        private const string AnimalStackModeKey = "animalstack.ref.mode";

        private static readonly Color StackBackground = new Color32(37, 48, 110, 255);   // Camera background #636E8A (versus) [D]
        private static readonly Color StackGrassTop = new Color32(63, 208, 138, 255);     // Upper_Grass #B0CF42 [D]
        private static readonly Color StackGrass = new Color32(30, 154, 106, 255);        // Lower_Grass #89B420 [D]
        private static readonly Color StackRed = new Color32(208, 90, 78, 255);           // GameRed #D05A4E [D]
        private static readonly Color StackRedLip = new Color32(192, 81, 70, 255);        // GameRed shadow #C05146 [D]
        private static readonly Color StackBlue = new Color32(9, 117, 166, 255);          // GameBlue #0975A6 [D]
        private static readonly Color StackBlueLip = new Color32(6, 105, 149, 255);       // GameBlue shadow #066995 [D]
        private static readonly Color StackOverlayRed = new Color32(247, 153, 118, 255);  // Overlay Bottom #F79976 [D]
        private static readonly Color StackOverlayBlue = new Color32(100, 173, 205, 255); // Overlay Top #64ADCD [D]
        private static readonly Color StackScoreInk = new Color(0, 37 / 255f, 159 / 255f, .27f);   // Dotted-Line #00259F @ 27 % [D]

        // Main / light / dark tone per animal (AnimalStackRefMatch.Animals order).
        private static readonly Color32[,] StackAnimalTones =
        {
            { new Color32(140, 124, 240, 255), new Color32(207, 198, 255, 255), new Color32(98, 82, 200, 255) },     // Seal
            { new Color32(181, 138, 224, 255), new Color32(228, 204, 255, 255), new Color32(122, 82, 176, 255) },     // Wolf
            { new Color32(169, 180, 232, 255), new Color32(244, 240, 255, 255), new Color32(110, 120, 184, 255) },     // Koala
            { new Color32(63, 208, 138, 255), new Color32(200, 247, 168, 255), new Color32(30, 138, 106, 255) },     // Turtle
            { new Color32(201, 138, 90, 255), new Color32(237, 188, 142, 255), new Color32(138, 74, 50, 255) },     // Capybara
            { new Color32(255, 122, 102, 255), new Color32(255, 192, 168, 255), new Color32(184, 58, 82, 255) },     // Horse
            { new Color32(47, 200, 245, 255), new Color32(184, 238, 255, 255), new Color32(26, 130, 192, 255) },     // Dolphin
            { new Color32(67, 48, 126, 255), new Color32(255, 255, 255, 255), new Color32(44, 30, 88, 255) },     // Orca
            { new Color32(240, 80, 138, 255), new Color32(255, 196, 218, 255), new Color32(154, 42, 102, 255) },     // Ostrich
            { new Color32(255, 224, 102, 255), new Color32(255, 244, 184, 255), new Color32(216, 148, 46, 255) },     // Ounce
            { new Color32(255, 194, 61, 255), new Color32(255, 228, 154, 255), new Color32(224, 102, 46, 255) },     // Giraffe
            { new Color32(127, 196, 245, 255), new Color32(196, 230, 255, 255), new Color32(74, 134, 204, 255) },     // Elephant
            { new Color32(255, 241, 228, 255), new Color32(255, 159, 192, 255), new Color32(122, 58, 138, 255) },     // Cow
            { new Color32(255, 170, 85, 255), new Color32(255, 210, 154, 255), new Color32(216, 112, 46, 255) },     // Camel
            { new Color32(247, 244, 255, 255), new Color32(255, 255, 255, 255), new Color32(74, 44, 134, 255) }     // Panda
        };

        private void SetReferenceAnimalStackMode(bool vsBot) { SaveStore.SetInt(AnimalStackModeKey, vsBot ? 1 : 0); }
        private static string AnimalStackKey(int tier, bool vsBot) { return vsBot ? "animalstack.ref.v2." + tier : "animalstack.ref.v2.friend"; }   // v2: pass-2 animal outlines (v1 stacks used the old shapes)

        // Filled convex polygon (triangle fan around the local origin).
        private sealed class AnimalStackRefPoly : MaskableGraphic
        {
            public Vector2[] Points;
            public bool Shade;             // lighter at the top, a little darker at the bottom
            protected override void OnPopulateMesh(VertexHelper vh)
            {
                vh.Clear();
                if (Points == null || Points.Length < 3) return;
                float low = Points[0].y, high = Points[0].y;
                for (int i = 1; i < Points.Length; i++) { low = Mathf.Min(low, Points[i].y); high = Mathf.Max(high, Points[i].y); }
                Color top = Shade ? Color.Lerp(color, Color.white, .22f) : color, bottom = Shade ? Color.Lerp(color, Color.black, .1f) : color;
                Func<float, Color32> at = y => Color.Lerp(bottom, top, Mathf.InverseLerp(low, high, y));
                vh.AddVert(Vector3.zero, at(0), Vector2.zero);
                for (int i = 0; i < Points.Length; i++) vh.AddVert(Points[i], at(Points[i].y), Vector2.zero);
                for (int i = 0; i < Points.Length; i++) vh.AddTriangle(0, 1 + i, 1 + (i + 1) % Points.Length);
            }
        }

        // Press / drag / release on the play field, in page units.
        private sealed class AnimalStackTouch : MonoBehaviour, IPointerDownHandler, IInitializePotentialDragHandler, IDragHandler, IPointerUpHandler
        {
            public Action<Vector2> Down, Move, Up;
            private int _pointer = int.MinValue;
            private Vector2 Local(PointerEventData data)
            {
                Vector2 p; RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)transform, data.position, data.pressEventCamera, out p);
                return new Vector2(p.x, -p.y);
            }
            public void OnPointerDown(PointerEventData data) { if (_pointer != int.MinValue) return; _pointer = data.pointerId; if (Down != null) Down(Local(data)); }
            public void OnInitializePotentialDrag(PointerEventData data) { data.useDragThreshold = false; }
            public void OnDrag(PointerEventData data) { if (data.pointerId == _pointer && Move != null) Move(Local(data)); }
            public void OnPointerUp(PointerEventData data) { if (data.pointerId != _pointer) return; _pointer = int.MinValue; if (Up != null) Up(Local(data)); }
            private void OnDisable() { _pointer = int.MinValue; }
        }

        private sealed class StackView
        {
            public RectTransform Page, World, Fx, BestLine;
            public float K, BaseY, CamY, CamTarget;
            public readonly Dictionary<int, RectTransform> Bodies = new Dictionary<int, RectTransform>();
            public readonly Dictionary<int, float> ShownAngle = new Dictionary<int, float>();
            public Button DropBottom, DropTop;
            public CanvasGroup OverlayBottom, OverlayTop;
            public Text Height, BestText;
            public RectTransform BotNote;
            public Vector2 Ui(double x, double y) { return new Vector2(360 + (float)x * K, -(BaseY - ((float)y - CamY) * K)); }
            public float CanvasScale;   // prefab canvas 800 x 600, match 0.5 [D]
        }

        private void ShowReferenceAnimalStack()
        {
            int session = ++_screenSession;
            const string id = "128_ANIMALTOWER";
            int tier = Mathf.Clamp(ReferenceDifficultyFor(id), 0, 2);
            bool vsBot = SaveStore.GetInt(AnimalStackModeKey, 1) != 0;
            bool stepMode = MotionInstant && !UiMotion.Reduced;
            bool calm = UiMotion.Reduced;
            string key = AnimalStackKey(tier, vsBot);
            if (_animalStackRef == null || _animalStackRef.VsBot != vsBot || (vsBot && _animalStackRef.Tier != tier) || _animalStackRef.State == AnimalStackRefMatch.Over)
            {
                try { _animalStackRef = AnimalStackRefMatch.FromSave(SaveStore.Load<AnimalStackRefSave>(key)); if (_animalStackRef.VsBot != vsBot || (vsBot && _animalStackRef.Tier != tier)) throw new ArgumentException("mode"); }
                catch (ArgumentException) { _animalStackRef = new AnimalStackRefMatch(tier, vsBot, 0, stepMode ? 1280 + tier : Environment.TickCount); }
            }
            var match = _animalStackRef;
            Action save = () => { if (match.State == AnimalStackRefMatch.Aiming) SaveStore.Write(key, match.ToSave()); };
            Action fresh = () => { _animalStackRef = new AnimalStackRefMatch(tier, vsBot, 0, stepMode ? 1281 + tier : Environment.TickCount); SaveStore.Write(key, _animalStackRef.ToSave()); ShowReferenceAnimalStack(); };
            float H = ReviewHeight;
            bool finished = false, botBusy = false, dragging = false;
            float acc = 0, downTime = 0; Vector2 downAt = Vector2.zero; double downX = 0;
            int seenDrops = match.Drops;

            // ---- page: camera background, thin outlined grass platform (Platform [D]) ----
            var page = ReviewPage(StackBackground, "Reference.AnimalStack");
            // Platform top sits 3.29 units under the camera centre at the start (Platform y -3.5, top +0.225) [D].
            var v = new StackView { Page = page, K = 720f / 6.5f };
            v.BaseY = H / 2 + 3.29f * v.K;
            v.CanvasScale = Mathf.Sqrt(720f / 800f * H / 600f);
            var world = new GameObject("AnimalStack.World", typeof(RectTransform)).GetComponent<RectTransform>();
            world.SetParent(page, false); Place(world, 0, 0, 720, H); v.World = world;
            float pw = (float)AnimalStackRefMatch.PlatformHalf * 2 * v.K, pd = (float)AnimalStackRefMatch.PlatformDepth * v.K, edge = .055f * v.K;
            var platform = new GameObject("AnimalStack.Platform", typeof(RectTransform)).GetComponent<RectTransform>();
            platform.SetParent(world, false); platform.anchorMin = platform.anchorMax = new Vector2(0, 1); platform.pivot = new Vector2(.5f, 1); platform.sizeDelta = new Vector2(pw, pd);
            var outline = Panel(platform, Color.black); outline.name = "AnimalStack.PlatformOutline"; Place(outline, 0, 0, pw, pd); ReviewPlate(outline, Color.black, pd * .3f); outline.GetComponent<Image>().raycastTarget = false;
            var grass = Panel(platform, StackGrass); Place(grass, edge, edge, pw - 2 * edge, pd - 2 * edge); ReviewPlate(grass, StackGrass, (pd - 2 * edge) * .25f); grass.GetComponent<Image>().raycastTarget = false;
            var grassTop = Panel(platform, StackGrassTop); Place(grassTop, edge, edge, pw - 2 * edge, (pd - 2 * edge) * .5f); ReviewPlate(grassTop, StackGrassTop, (pd - 2 * edge) * .25f); grassTop.GetComponent<Image>().raycastTarget = false;
            v.Fx = new GameObject("AnimalStack.Fx", typeof(RectTransform)).GetComponent<RectTransform>();
            v.Fx.SetParent(page, false); Place(v.Fx, 0, 0, 720, H);

            // Best-height dotted line: #00259F @ 27 % dashes, trophy at the left, "All-Time" text (Score/Dotted-Line [D]).
            var bestLine = new GameObject("AnimalStack.BestLine", typeof(RectTransform), typeof(CanvasGroup)).GetComponent<RectTransform>();
            bestLine.SetParent(world, false); bestLine.anchorMin = bestLine.anchorMax = new Vector2(0, 1); bestLine.pivot = new Vector2(0, .5f); bestLine.sizeDelta = new Vector2(720, 40);
            for (float x = 4; x < 716; x += 27)
            {
                var dot = Panel(bestLine, StackScoreInk); dot.GetComponent<Image>().raycastTarget = false;
                PlaceCentered(dot, x, 16, 17, 8); ReviewPlate(dot, StackScoreInk, 4);
            }
            var trophy = Art.ReferenceIcon("Trophy");
            if (trophy != null)
            {
                var cup = new GameObject("Trophy", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                cup.transform.SetParent(bestLine, false); cup.sprite = trophy; cup.color = new Color(0, .15f, .62f, .5f); cup.preserveAspect = true; cup.raycastTarget = false;
                Place(cup.rectTransform, 12, -32, 46, 46);
            }
            v.BestText = ReviewText(bestLine, "", 66, -34, 300, 40, 30, new Color(0, .15f, .62f, .5f)); v.BestText.alignment = TextAnchor.MiddleLeft;
            v.BestLine = bestLine;
            v.Height = ReviewText(world, "", 400, 0, 302, 44, 32, new Color(0, .15f, .62f, .5f)); v.Height.name = "AnimalStack.Height"; v.Height.alignment = TextAnchor.MiddleRight;

            // Turn overlays (red bottom / blue top gradients [D]).
            Func<bool, Color, CanvasGroup> overlay = (bottomSide, tint) =>
            {
                var g = new GameObject(bottomSide ? "AnimalStack.OverlayBottom" : "AnimalStack.OverlayTop", typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
                g.transform.SetParent(page, false);
                var img = g.GetComponent<Image>(); img.sprite = Art.ReferenceIcon("GradienteBiancoVerticale1"); img.color = tint; img.raycastTarget = false;
                float oh = 250 * v.CanvasScale;   // 250 canvas units [D]
                var rt = g.GetComponent<RectTransform>(); Place(rt, 0, bottomSide ? H - oh : 0, 720, oh);
                if (bottomSide) rt.localRotation = Quaternion.Euler(0, 0, 180);
                var cg = g.GetComponent<CanvasGroup>(); cg.alpha = 0; cg.blocksRaycasts = false;
                return cg;
            };
            v.OverlayBottom = overlay(true, StackOverlayRed);
            v.OverlayTop = overlay(false, StackOverlayBlue);

            // ---- header ----
            _back = () => { save(); BackToLobby(id); };
            ReviewCircle(page, "AnimalStack.Back", "chevron0", null, 18, 112, 96, Color.white, ReviewPink, () => { save(); BackToLobby(id); });
            ReviewCircle(page, "AnimalStack.Restart", "restart", null, 606, 112, 96, Color.white, ReviewPink,
                () => { if (!finished && !botBusy) Confirm(Loc.T("New round?"), Loc.T("Clear the platform and start a new round? The round score is kept."), () => { fresh(); AnalyticsRestart(id); }); });
            var scores = ShellVersusBar(page, vsBot ? SortDifficultyNames[tier] : Loc.T("FRIEND"), match.Wins[0], match.Wins[1], vsBot ? "YOU" : "RED", vsBot ? "BOT" : "BLUE");

            Func<bool> alive = () => session == _screenSession && page != null;
            Func<bool> blocked = () => !alive() || finished || _root.Find("ConfirmationOverlay") != null;

            // ---- animal views ----
            Func<AnimalStackRefBody, RectTransform> makeAnimal = body =>
            {
                var an = AnimalStackRefMatch.Animals[body.Kind];
                var root = new GameObject("AnimalStack.Animal." + body.Id, typeof(RectTransform)).GetComponent<RectTransform>();
                root.SetParent(world, false); root.anchorMin = root.anchorMax = new Vector2(0, 1); root.pivot = new Vector2(.5f, .5f); root.sizeDelta = Vector2.zero;
                StackDrawAnimal(root, an, body.Kind, v.K);
                return root;
            };
            Action syncBodies = () =>
            {
                var seen = new HashSet<int>();
                foreach (var b in match.World.Bodies)
                {
                    if (b.Static) continue;
                    seen.Add(b.Id);
                    RectTransform rt;
                    if (!v.Bodies.TryGetValue(b.Id, out rt) || rt == null) { rt = makeAnimal(b); v.Bodies[b.Id] = rt; v.ShownAngle[b.Id] = (float)(b.A * Mathf.Rad2Deg); }
                    rt.anchoredPosition = v.Ui(b.X, b.Y);
                    float target = (float)(b.A * Mathf.Rad2Deg);
                    float shown = v.ShownAngle[b.Id];
                    if (b == match.Current && match.State == AnimalStackRefMatch.Aiming && !calm && !stepMode)
                        shown = Mathf.MoveTowardsAngle(shown, target, 30f / .18f * Time.unscaledDeltaTime);   // rotationDuration 0.18 per 30 degrees [D]
                    else shown = target;
                    v.ShownAngle[b.Id] = shown;
                    rt.localRotation = Quaternion.Euler(0, 0, shown);
                }
                var gone = new List<int>();
                foreach (var pair in v.Bodies) if (!seen.Contains(pair.Key)) gone.Add(pair.Key);
                foreach (int g in gone) { if (v.Bodies[g] != null) Destroy(v.Bodies[g].gameObject); v.Bodies.Remove(g); v.ShownAngle.Remove(g); }
                platform.anchoredPosition = v.Ui(0, 0);
                // Height readout beside the stack and the all-time dotted line.
                float top = (float)match.StackTop();
                v.Height.text = top > .01f ? Loc.T("Height") + " " + match.Score : "";
                var hp = v.Ui(-3.1, top); v.Height.rectTransform.anchoredPosition = new Vector2(400, hp.y + 46);
                int best = Mathf.Max(match.Best, Mathf.Max(0, Best(id + ".ref.height")));
                bestLine.gameObject.SetActive(best >= 50);   // minimumScoreToShowHighScore 50 [D]
                if (best >= 50) { bestLine.anchoredPosition = new Vector2(0, v.Ui(0, best / 10.0).y); v.BestText.text = Loc.T("All-Time") + " " + best; }
            };

            // ---- drop buttons (Button Bottom / Button Top [D]) ----
            Action drop = null;
            Func<bool, Button> dropButton = (bottomSide) =>
            {
                Color fill = bottomSide ? StackRed : StackBlue, lip = bottomSide ? StackRedLip : StackBlueLip;
                float cs = v.CanvasScale * 1.65f, w = 120 * cs, h = 48 * cs, cy = bottomSide ? H * (1 - .164f) + .7f * v.CanvasScale : H * .164f;
                var holder = new GameObject(bottomSide ? "AnimalStack.DropHolder" : "AnimalStack.DropHolderTop", typeof(RectTransform), typeof(CanvasGroup)).GetComponent<RectTransform>();
                holder.SetParent(page, false); Place(holder, 360 - w / 2, cy - h / 2, w, h);
                var b = ShellLipButton(holder, bottomSide ? "AnimalStack.Drop" : "AnimalStack.DropTop", "Drop", fill, lip, 0, 0, w, h, () => drop(), Mathf.RoundToInt(17 * cs));
                ReviewPlate(b.GetComponent<RectTransform>(), fill, h / 2);
                foreach (Transform child in holder) { var im = child.GetComponent<Image>(); if (im != null && child != b.transform) ReviewPlate((RectTransform)child, lip, h / 2); }
                if (!bottomSide) { holder.pivot = new Vector2(.5f, .5f); holder.anchoredPosition += new Vector2(w / 2, -h / 2); holder.localRotation = Quaternion.Euler(0, 0, 180); }
                return b;
            };
            v.DropBottom = dropButton(true);
            if (!vsBot) v.DropTop = dropButton(false);

            Action log = () =>
            {
                string state = match.State == AnimalStackRefMatch.Aiming ? "aiming" : match.State == AnimalStackRefMatch.Falling ? "falling" : "over";
                var cur = match.Current;
                Debug.Log("ReferenceAnimalStack tier=" + tier + " mode=" + (vsBot ? "bot" : "friend") + " turn=" + match.Turn + " state=" + state
                    + " animal=" + (cur != null ? AnimalStackRefMatch.Animals[cur.Kind].Name : "-") + " x=" + (cur != null ? cur.X.ToString("0.00") : "-")
                    + " angle=" + Mathf.RoundToInt((float)match.TargetAngle) + " drops=" + match.Drops + " score=" + match.Score + " best=" + match.Best
                    + " wins=" + match.Wins[0] + "-" + match.Wins[1] + " loser=" + match.Loser + " bodies=" + (match.World.Bodies.Count - 1));
            };

            Action updateTurnUi = () =>
            {
                bool aiming = match.State == AnimalStackRefMatch.Aiming && !finished;
                bool p1 = match.Turn == 0;
                if (v.DropBottom != null) { v.DropBottom.interactable = aiming && p1; v.DropBottom.transform.parent.GetComponent<CanvasGroup>().alpha = aiming && p1 ? 1 : (vsBot ? .35f : .25f); }
                if (v.DropTop != null) { v.DropTop.interactable = aiming && !p1; v.DropTop.transform.parent.GetComponent<CanvasGroup>().alpha = aiming && !p1 ? 1 : .25f; }
                float a = aiming ? 1 : 0;
                if (calm || stepMode) { v.OverlayBottom.alpha = p1 ? a * .9f : 0; v.OverlayTop.alpha = !p1 ? a * .9f : 0; }
                else
                {
                    StartCoroutine(NumbersTween(alive, .2f, t => { v.OverlayBottom.alpha = Mathf.Lerp(v.OverlayBottom.alpha, p1 ? a * .9f : 0, t); v.OverlayTop.alpha = Mathf.Lerp(v.OverlayTop.alpha, !p1 ? a * .9f : 0, t); }));   // tutorialFadeDuration 0.2 [D]
                }
                if (v.BotNote != null) { Destroy(v.BotNote.gameObject); v.BotNote = null; }
                if (match.BotTurn && aiming)
                {
                    var holderNote = new GameObject("AnimalStack.BotTurn", typeof(RectTransform), typeof(CanvasGroup)).GetComponent<RectTransform>();
                    holderNote.SetParent(page, false); Place(holderNote, 110, Mathf.Max(120 * v.CanvasScale, 214), 500, 60 * v.CanvasScale);
                    var t = ReviewText(holderNote, Loc.T("Bot's turn"), 0, 0, 500, 60 * v.CanvasScale, Mathf.RoundToInt(36 * v.CanvasScale), Color.white); t.alignment = TextAnchor.MiddleCenter;
                    t.raycastTarget = false;
                    if (!calm && !stepMode) UiMotion.Fade(holderNote, .2f);
                    v.BotNote = holderNote;
                }
                scores[0].text = match.Wins[0].ToString(); scores[1].text = match.Wins[1].ToString();
            };

            Action finishRound = null;
            Action botMove = null;

            Action afterTurn = () =>
            {
                // A drop settled: stabilisation sparkle, new animal, maybe the bot.
                Play(Sfx.Good);   // stabilizedSound "Success"
                if (match.Best > Best(id + ".ref.height")) RecordBest(id + ".ref.height", match.Best, false);
                if (!calm && !stepMode)
                {
                    var at = v.Ui(0, match.StackTop());
                    var glow = NutsFxImage(v.Fx, Art.Glow, new Color(1, 1, 1, .7f), at.x, -at.y, 300, 160);
                    var g = glow.gameObject.AddComponent<NutsFxParticle>(); g.Life = .5f; g.FadeOut = .35f; g.Grow = .3f;
                    for (int i = 0; i < 8; i++)
                    {
                        float ang = i * Mathf.PI / 4;
                        var star = NutsFxStar(v.Fx, i % 2 == 0 ? Color.white : ReviewGold, at.x, -at.y, 18);
                        var p = star.gameObject.AddComponent<NutsFxParticle>(); p.Velocity = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * 160; p.Life = .5f; p.FadeOut = .3f; p.Spin = 180;
                    }
                }
                save(); updateTurnUi(); log();
                if (match.BotTurn) botMove();
            };

            drop = () =>
            {
                if (blocked() || match.State != AnimalStackRefMatch.Aiming || (match.BotTurn && !botBusy)) return;
                if (!match.Drop()) return;
                Play(Sfx.Place);   // dropSound
                updateTurnUi(); log();
                if (stepMode)
                {
                    match.Settle(25);
                    syncBodies();
                    if (match.State == AnimalStackRefMatch.Over) { finishRound(); return; }
                    seenDrops = match.Drops;
                    afterTurn();
                }
            };

            botMove = () =>
            {
                if (!match.BotTurn || match.State != AnimalStackRefMatch.Aiming || finished) return;
                botBusy = true;
                double tx, ta; match.PlanBot(true, out tx, out ta);
                if (stepMode)
                {
                    match.SetAngle(ta); match.MoveTo(tx); syncBodies(); drop(); botBusy = false; return;
                }
                StartCoroutine(StackBotRoutine(match, alive, tx, ta, syncBodies, () => { drop(); botBusy = false; }));
            };

            finishRound = () =>
            {
                if (finished) return;
                finished = true;
                Play(Sfx.Lose);   // defeatSound
                log();
                updateTurnUi();
                int outcome = match.Loser == 0 ? 2 : 1;
                if (outcome == 1) AnalyticsWin(id); else AnalyticsLoss(id);
                var next = match.Rematch();
                _animalStackRef = next; SaveStore.Write(key, next.ToSave());
                if (!calm && !stepMode) UiMotion.Shake(world);
                Debug.Log("ReferenceAnimalStack result outcome=" + outcome + " loser=" + match.Loser + " wins=" + match.Wins[0] + "-" + match.Wins[1]);
                Action show = () => VersusRoundEnd("AnimalStack", outcome, vsBot, () => { ShowReferenceAnimalStack(); AnalyticsNextLevel(id); }, () => BackToLobby(id));
                if (stepMode) show(); else VersusAfter(session, 1.3f, show);
            };

            // ---- touch: drag to move, tap to rotate ----
            var touch = Panel(page, new Color(0, 0, 0, 0)); touch.name = "AnimalStack.Touch";
            Place(touch, 0, 212, 720, H - 212);
            touch.SetSiblingIndex(v.Fx.GetSiblingIndex());
            var input = UiMotion.Ensure<AnimalStackTouch>(touch.gameObject);
            input.Down = p =>
            {
                if (blocked() || match.State != AnimalStackRefMatch.Aiming || match.BotTurn || match.Current == null) return;
                downAt = p; downTime = Time.unscaledTime; downX = match.Current.X; dragging = false;
            };
            input.Move = p =>
            {
                if (blocked() || match.State != AnimalStackRefMatch.Aiming || match.BotTurn || match.Current == null) return;
                if (Mathf.Abs(p.x - downAt.x) > 10) dragging = true;
                if (dragging) { match.MoveTo(downX + (p.x - downAt.x) / v.K); syncBodies(); }
            };
            input.Up = p =>
            {
                if (blocked() || match.State != AnimalStackRefMatch.Aiming || match.BotTurn || match.Current == null) return;
                if (!dragging && (p - downAt).magnitude < 16 && Time.unscaledTime - downTime < .3f)   // maxHoldTimeForRotation 0.3 [D]
                { match.Rotate(); Play(Sfx.Flip); syncBodies(); }   // rotationSound
                dragging = false; save(); log();
            };

            // Hidden controls for tests (keyboard-free automation).
            Action<string, Action> hidden = (name, action) =>
            {
                var b = ReviewButton(page, name, "", new Color(0, 0, 0, 0), action, 0, 0, 1, 1);
                foreach (var g in b.GetComponentsInChildren<Graphic>()) g.raycastTarget = false;
            };
            hidden("AnimalStack.Left", () => { if (blocked() || match.BotTurn || match.Current == null) return; match.MoveTo(match.Current.X - .5); syncBodies(); log(); });
            hidden("AnimalStack.Right", () => { if (blocked() || match.BotTurn || match.Current == null) return; match.MoveTo(match.Current.X + .5); syncBodies(); log(); });
            hidden("AnimalStack.Rotate", () => { if (blocked() || match.BotTurn) return; match.Rotate(); syncBodies(); log(); });
            hidden("AnimalStack.Edge", () => { if (blocked() || match.BotTurn || match.Current == null) return; match.MoveTo(3.2); syncBodies(); log(); });
            hidden("AnimalStack.Plan", () =>
            {
                if (blocked() || match.State != AnimalStackRefMatch.Aiming) return;
                double tx, ta; match.PlanBot(false, out tx, out ta); match.SetAngle(ta); match.MoveTo(tx); syncBodies(); log();
            });

            // ---- frame loop ----
            Action<float> frame = dt =>
            {
                if (!alive()) return;
                if (!finished && _root.Find("ConfirmationOverlay") == null && match.State == AnimalStackRefMatch.Falling)
                {
                    acc += dt; int steps = 0;
                    while (acc >= AnimalStackRefMatch.StepTime && steps < 4 && match.State == AnimalStackRefMatch.Falling) { match.Step(); acc -= (float)AnimalStackRefMatch.StepTime; steps++; }
                    if (steps == 4) acc = 0;
                }
                else acc = 0;
                // Camera: keep the hovering animal below the header (cameraDurationToMove2Units 1 [D] -> 2 units / s).
                double spawnTop = match.StackTop() + AnimalStackRefMatch.SpawnOffset + 2.3;
                v.CamTarget = Mathf.Max(0, (float)spawnTop - (v.BaseY - 300) / v.K);
                v.CamY = calm || stepMode ? v.CamTarget : Mathf.MoveTowards(v.CamY, v.CamTarget, 2 * dt);
                syncBodies();
                if (finished) return;
                if (match.State == AnimalStackRefMatch.Over) { finishRound(); return; }
                if (match.Drops != seenDrops && match.State == AnimalStackRefMatch.Aiming) { seenDrops = match.Drops; afterTurn(); }
            };

            v.CamY = v.CamTarget = Mathf.Max(0, (float)(match.StackTop() + AnimalStackRefMatch.SpawnOffset + 2.3) - (v.BaseY - 300) / v.K);
            syncBodies(); updateTurnUi(); log();
            if (SaveStore.GetInt("animalstack.ref.tip", 0) == 0 && !stepMode)
            {
                SaveStore.SetInt("animalstack.ref.tip", 1);
                ShellToast(page, Loc.T("Drag to move the animal, tap to turn it, then press DROP"), Loc.T("DROP"), 2.2f);
            }
            if (match.BotTurn) botMove();
            if (!stepMode) StartCoroutine(StackTicker(alive, frame));
        }

        private IEnumerator StackTicker(Func<bool> alive, Action<float> frame)
        {
            while (alive()) { frame(Mathf.Min(Time.unscaledDeltaTime, 1f / 20f)); yield return null; }
        }

        // Bot: turn in 30-degree steps every 0.21 s, glide at 1.5 units / s, drop after 2 s in all [D].
        private IEnumerator StackBotRoutine(AnimalStackRefMatch match, Func<bool> alive, double tx, double ta, Action sync, Action drop)
        {
            float start = Time.unscaledTime;
            yield return new WaitForSeconds(.45f);
            double angle = match.TargetAngle;
            int turns = (int)Math.Round(((ta - angle) % 360 + 360) % 360 / AnimalStackRefMatch.RotateStep);
            if (turns > 6) turns -= 12;
            for (int i = 0; i < Math.Abs(turns); i++)
            {
                if (!alive() || match.State != AnimalStackRefMatch.Aiming) yield break;
                match.SetAngle(match.TargetAngle + Math.Sign(turns) * AnimalStackRefMatch.RotateStep); sync();
                yield return new WaitForSeconds(.21f);
            }
            while (alive() && match.State == AnimalStackRefMatch.Aiming && match.Current != null && Math.Abs(match.Current.X - tx) > .01)
            {
                double step = 1.5 * Mathf.Min(Time.unscaledDeltaTime, 1f / 20f);
                match.MoveTo(match.Current.X + Math.Max(-step, Math.Min(step, tx - match.Current.X)));
                if (Math.Abs(match.Current.X - tx) > .01 && Math.Abs(match.Current.X) >= match.MaxX() - 1e-6) break;
                sync();
                yield return null;
            }
            while (alive() && Time.unscaledTime - start < 2f) yield return null;   // delayForBotPlay 2
            if (!alive() || match.State != AnimalStackRefMatch.Aiming) yield break;
            drop();
        }

        // Our own animal art: every convex part outlined in violet (drawn first,
        // slightly grown), shaded fills, belly, a few markings, big eye and cheek.
        private void StackDrawAnimal(RectTransform root, AnimalStackRefAnimal an, int kind, float k)
        {
            int ti = Mathf.Clamp(kind, 0, StackAnimalTones.GetLength(0) - 1);
            Func<int, Color> tone = t => StackAnimalTones[ti, Mathf.Clamp(t, 0, 2)];
            float ow = .045f * k;
            for (int pass = 0; pass < 2; pass++)
                for (int p = 0; p < an.PS.Length; p++)
                {
                    int s0 = an.PS[p], n = an.PL[p];
                    var pts = new Vector2[n];
                    for (int i = 0; i < n; i++) pts[i] = new Vector2((float)an.X[s0 + i] * k, (float)an.Y[s0 + i] * k);
                    if (pass == 0) StackPoly(root, "Outline", StackGrow(pts, ow), Grape.C(0x2F1D52));
                    else StackPoly(root, "Part" + p, pts, tone(an.Tone[p]), true);
                }
            Func<float, float, float, float, Color, RectTransform> spot = (x, y, w, h, c) =>
            {
                var d = Panel(root, c); d.GetComponent<Image>().sprite = ReviewDisc(); d.GetComponent<Image>().raycastTarget = false;
                PlaceCentered(d, x * k - w * k / 2, -y * k - h * k / 2, w * k, h * k);
                return d;
            };
            // body centre of part 0 for the markings
            float bx = 0, by = 0; int n0 = an.PL[0];
            for (int i = 0; i < n0; i++) { bx += (float)an.X[i]; by += (float)an.Y[i]; }
            bx /= n0; by /= n0;
            string name = an.Name;
            spot(bx, by - .07f, .4f, .18f, tone(1));
            if (name == "Giraffe") { float[] sx = { -.25f, .05f, .3f, -.1f, .18f }, sy = { .05f, .1f, -.02f, -.1f, -.12f }; for (int i = 0; i < sx.Length; i++) spot(bx + sx[i], by + sy[i], .14f, .11f, tone(2)); }
            if (name == "Cow") { spot(bx - .25f, by + .05f, .3f, .22f, tone(2)); spot(bx + .25f, by - .05f, .22f, .18f, tone(2)); }
            if (name == "Panda") { spot((float)an.EyeX - .02f, (float)an.EyeY, .16f, .12f, tone(2)); spot(bx - .3f, by + .08f, .34f, .3f, tone(2)); }
            if (name == "Orca") { spot(bx + .15f, by - .14f, .5f, .14f, tone(1)); spot((float)an.EyeX - .06f, (float)an.EyeY + .03f, .14f, .07f, tone(1)); }
            if (name == "Elephant") spot((float)an.EyeX - .16f, (float)an.EyeY - .06f, .22f, .3f, tone(2));
            if (name == "Turtle") { for (int i = 0; i < 3; i++) spot(bx - .22f + i * .22f, by + .02f, .14f, .1f, tone(2)); }
            if (name == "Capybara" || name == "Ounce" || name == "Horse") spot(bx, by - .08f, .5f, .12f, tone(1));
            // eye and cheek
            float ex = (float)an.EyeX, ey = (float)an.EyeY;
            spot(ex, ey, .19f, .19f, Grape.C(0x2F1D52));
            var eye = spot(ex, ey, .16f, .16f, Color.white); eye.name = "Eye";
            spot(ex + .018f, ey - .008f, .1f, .1f, Grape.C(0x2F1D52));
            spot(ex + .035f, ey + .02f, .04f, .04f, Color.white);
            spot(ex + .03f, ey - .15f, .1f, .08f, Grape.C(0xFF6F9C, 140));
        }

        // Grows a convex outline by w (vertex offset along the averaged edge normals).
        private static Vector2[] StackGrow(Vector2[] pts, float w)
        {
            int n = pts.Length; var o = new Vector2[n];
            for (int i = 0; i < n; i++)
            {
                Vector2 a = pts[(i + n - 1) % n], b = pts[i], c = pts[(i + 1) % n];
                Vector2 e0 = (b - a).normalized, e1 = (c - b).normalized;
                Vector2 n0 = new Vector2(e0.y, -e0.x), n1 = new Vector2(e1.y, -e1.x);
                Vector2 m = (n0 + n1).normalized;
                float d = Mathf.Max(.35f, Vector2.Dot(m, n0));
                o[i] = b + m * (w / d);
            }
            return o;
        }

        private static void StackPoly(RectTransform parent, string name, Vector2[] points, Color tint, bool shade = false)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(AnimalStackRefPoly));
            go.transform.SetParent(parent, false);
            var poly = go.GetComponent<AnimalStackRefPoly>(); poly.Points = points; poly.Shade = shade; poly.color = tint; poly.raycastTarget = false;
            var rt = poly.rectTransform; rt.anchorMin = rt.anchorMax = new Vector2(.5f, .5f); rt.pivot = new Vector2(.5f, .5f); rt.sizeDelta = Vector2.zero; rt.anchoredPosition = Vector2.zero;
            poly.SetVerticesDirty();
        }
    }
}
