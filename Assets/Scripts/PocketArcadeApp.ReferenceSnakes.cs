using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace PocketArcade
{
    // Snakes (136_SNAKES), pass 2: matched to the original prefab and
    // SnakesSimulatorConfig (UIReview/apk-ui-analysis-20261130/136_SNAKES.md).
    // Rules: SnakesRefWorld (SnakesRefModels.cs). All graphics are drawn by our
    // own code in the original's shapes and colours; no APK pixels are imported.
    //  [F] forceDarkMode 1, hideScoreFromTop 1 (no shell score pills: the game's
    //      own centred score with a mode label), hasMinigameSettings 1, solo only.
    //  [D] camera clear colour #2D2F37; arena floor = squiggle pattern tinted
    //      #D6D6D6, tiling 0.08 (one tile = 12.5 units); snakes = shaded round
    //      segments tinted with the 25 BotColors gradients, egg-shaped head with
    //      two white eyes and black pupils, black outline 0.2, soft shadow
    //      #00000066; food = ten FoodColors, bright centre fading to a black rim;
    //      UI canvas 1931 (match height): score 90 white, mode label on a
    //      #00000050 pill, leaderboard top right (rows 45, text #B0B0B0 40/36),
    //      joystick 408.8 (border #FFFFFF31, shadow ring #00000079, knob #FFFFFFB3
    //      on a #00000034 halo) at (520, 550) from the bottom left, boost 388.9
    //      (#FFFFFF31, three #FFFFFF24 chevrons, dark glow #00000060, active glow
    //      #D24CF8) at 357 from the right; leader pointer arrow + crown #FFE900
    //      (silver #C0C0C0) with a black outline; GameOverZoomCurve 1 -> 1.4 in 2 s.
    //  [I] the UI canvas is mapped to the phone's short side (720 / 1931 page
    //      units per canvas unit); gradient period along the body (24 segments);
    //      eye size/placement; pattern drawing; leaderboard moved below the shell
    //      Restart button; arena edge line.
    public sealed partial class PocketArcadeApp
    {
        private SnakesRefWorld _snakesRef;
        private const string SnakesRefGameId = "136_SNAKES";
        public const string SnakesRefFingerKey = "snakes.ref.finger";          // 0 joystick (default), 1 point with a finger
        public const string SnakesRefLeftHandedKey = "snakes.ref.lefthanded";  // 0 joystick left / boost right (default, prefab layout)
        public const string SnakesRefFixedStickKey = "snakes.ref.fixedstick";  // 0 dynamic joystick (default), 1 fixed

        private static readonly Color SnakesCameraBg = new Color32(36, 40, 52, 255);   // paper look: slate arena card
        private static readonly Color SnakesPurple = new Color32(100, 2, 172, 255);    // gameColor [F]
        private static readonly Color[] SnakesFoodColors =
        {
            new Color32(91, 169, 138, 255), new Color32(194, 90, 107, 255), new Color32(233, 222, 195, 255), new Color32(214, 120, 150, 255), new Color32(94, 151, 205, 255),
            new Color32(222, 170, 70, 255), new Color32(143, 123, 196, 255), new Color32(170, 204, 96, 255), new Color32(110, 190, 214, 255), new Color32(236, 140, 70, 255)
        };
        // BotColors gradients [D]: per skin, key times and colours (hex).
        private static readonly string[][] SnakesGradients =
        {
            new[] { "0:4FA283", ".5:86CDAA", "1:4FA283" }, new[] { "0:D45579", ".517:FC86A9", "1:D45579" },
            new[] { "0:DF3B32", ".257:FFBF2F", ".56:00CA47", ".781:067DC1", "1:DF3B32" }, new[] { "0:AF37AF", ".5:FFEA00", "1:AF37AF" },
            new[] { "0:FFBF2F", ".223:06FFCC", ".426:EE5050", ".641:FFBF2F", ".814:06FFCC", "1:FFBF2F" }, new[] { "0:DECBFF", ".512:FF00F9", "1:DECBFF" },
            new[] { "0:0050B4", ".479:00D4D1", "1:0050B4" }, new[] { "0:A300FF", ".165:A300FF", ".321:E033FA", ".5:A300FF", ".669:E033FA", ".847:A300FF", "1:E033FA" },
            new[] { "0:00FFD3", "1:00FFD2" }, new[] { "0:00DEFF", "1:00DEFF" }, new[] { "0:FF365B", "1:FF355B" }, new[] { "0:FFBF2F", ".166:FFBF2F", "1:00CA47" },
            new[] { "0:00CA47", ".104:00CA47", "1:067DC1" }, new[] { "0:FF9B00", ".842:F80078", "1:FF9B00" }, new[] { "0:E54D69", "1:4D8DE5" },
            new[] { "0:00FF61", ".497:FF00E1", "1:00FF61" }, new[] { "0:06FFA6", "1:7B4DE5" }, new[] { "0:4DE58B", ".819:008721", "1:4DE58B" },
            new[] { "0:80E54F", ".312:D54DE5", ".626:00C0FF", "1:81E54D" }, new[] { "0:C8C8C8", ".433:C8C8C8", ".481:00C0FF", ".53:656565", "1:656565" },
            new[] { "0:F5F5F5", ".5:F5F5F5", "1:34383D" }, new[] { "0:FFF700", ".213:FFF700", ".481:00C0FF", ".636:656565", ".993:FFFFFF", "1:FFFFFF" },
            new[] { "0:03FFCC", ".34:FFBF2E", ".749:EE5050", "1:03FFCC" },
            new[] { "0:8464FF", ".174:F6FF64", ".353:656565", ".501:A9FF64", ".657:656565", ".791:F6FD65", ".977:8464FF", "1:8464FF" },
            new[] { "0:FF2FAD", ".37:00C0FF", ".689:FFBF2F", "1:FF2FAD" }
        };
        private static Color[][] _snakesSkinRamps;
        private const int SnakesRampSteps = 24; // segments per gradient period [I]

        private static Color[] SnakesSkinRamp(int skin)
        {
            if (_snakesSkinRamps == null)
            {
                _snakesSkinRamps = new Color[SnakesGradients.Length][];
                for (int g = 0; g < SnakesGradients.Length; g++)
                {
                    var keys = SnakesGradients[g];
                    var times = new float[keys.Length]; var cols = new Color[keys.Length];
                    for (int k = 0; k < keys.Length; k++)
                    {
                        var parts = keys[k].Split(':');
                        times[k] = float.Parse(parts[0], System.Globalization.CultureInfo.InvariantCulture);
                        Color c; ColorUtility.TryParseHtmlString("#" + parts[1], out c); cols[k] = c;
                    }
                    var ramp = new Color[SnakesRampSteps];
                    for (int i = 0; i < SnakesRampSteps; i++)
                    {
                        float t = i / (float)SnakesRampSteps; int k = 1;
                        while (k < times.Length - 1 && t > times[k]) k++;
                        float u = Mathf.Clamp01((t - times[k - 1]) / Mathf.Max(1e-4f, times[k] - times[k - 1]));
                        ramp[i] = Color.Lerp(cols[k - 1], cols[k], u);
                    }
                    _snakesSkinRamps[g] = ramp;
                }
            }
            return _snakesSkinRamps[Mathf.Abs(skin) % _snakesSkinRamps.Length];
        }

        // Player uses gradient 0; bots spread over the other 24 [I].
        private static int SnakesSkinOf(SnakesRefSnake s) { return s.IsBot ? 1 + (s.Id * 5 + s.Skin * 3) % (SnakesGradients.Length - 1) : 0; }

        private sealed class SnakesSlotView
        {
            public SnakesRefBodyGraphic Body;
            public Text Name;
            public SnakesRefSnake Bound;
            public float[] PrevX = new float[SnakesRefWorld.MaxSegments + 1], PrevY = new float[SnakesRefWorld.MaxSegments + 1];
            public int PrevCount;
        }

        private void ShowReferenceSnakes()
        {
            int session = ++_screenSession;
            const string id = SnakesRefGameId;
            int tier = Mathf.Clamp(ReferenceDifficultyFor(id), 0, SnakesRefWorld.Tiers - 1);
            string saveKey = "snakes.ref.v1." + tier;
            var record = SnakesRefWorld.Validate(SaveStore.Load<SnakesRefSave>(saveKey), tier);
            bool manual = SaveStore.UsesIsolatedTestStorage && !_referenceCaptureMotion; // tests step by hand
            var game = _snakesRef = new SnakesRefWorld(tier, manual ? 13600u + (uint)tier : (uint)Environment.TickCount);
            bool finger = SaveStore.GetInt(SnakesRefFingerKey, 0) != 0, leftHanded = SaveStore.GetInt(SnakesRefLeftHandedKey, 0) != 0;
            bool fixedStick = SaveStore.GetInt(SnakesRefFixedStickKey, 0) != 0;
            int bestAtStart = record.best;
            bool finished = false, sparkled = false;
            float H = ReviewHeight, centerY = H * .5f, cu = 720f / 1931f; // UI canvas unit in page units [I mapping]
            float camX = game.Player.HeadX, camY = game.Player.HeadY, zoom = 1, deathClock = -1, logClock = 0, boardClock = 0;
            Action fresh = () => ShowReferenceSnakes();
            Action leave = () => BackToLobby(id);
            Func<float> viewHalf = () => (26f + 5f * (game.Player.Width - 1.4f)) * zoom;

            // ---- Page (camera clear colour) and world ----
            var page = ReviewPage(PaperPage, "Reference.Snakes");
            BoardPaperBackdrop(page, "Snakes.PageColour");
            _back = leave;
            // Rounded arena card (paper look): the world, names and leader pointer are clipped to it. Same coordinates as the page.
            var card = Panel(page, Color.white); card.name = "Snakes.Card";
            Place(card, 8, 198, 704, Mathf.Max(200, H - 198 - 6)); ReviewPlate(card, Color.white, 34);
            card.GetComponent<Image>().raycastTarget = false;
            var cardMask = card.gameObject.AddComponent<Mask>(); cardMask.showMaskGraphic = false;
            var cardWorld = new GameObject("Snakes.CardWorld", typeof(RectTransform)).GetComponent<RectTransform>();
            cardWorld.SetParent(card, false); Place(cardWorld, -8, -198, 720, H);
            var cardFloor = Panel(cardWorld, SnakesCameraBg); cardFloor.name = "Snakes.CardFloor"; Place(cardFloor, 0, 0, 720, H); cardFloor.GetComponent<Image>().raycastTarget = false;
            var world = new GameObject("Snakes.World", typeof(RectTransform)).GetComponent<RectTransform>();
            world.SetParent(cardWorld, false);
            world.anchorMin = world.anchorMax = new Vector2(0, 1); world.pivot = Vector2.zero; world.sizeDelta = Vector2.zero;
            float A = SnakesRefWorld.ArenaHalf;
            // Arena floor: our squiggle pattern, tiled every 12.5 units (tiling 0.08 [D]).
            var pattern = new GameObject("Snakes.Pattern", typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage)).GetComponent<RawImage>();
            pattern.transform.SetParent(world, false); pattern.raycastTarget = false; pattern.texture = SnakesPatternTexture();
            var pr = pattern.rectTransform; pr.anchorMin = pr.anchorMax = new Vector2(.5f, .5f); pr.pivot = new Vector2(.5f, .5f);
            pr.anchoredPosition = Vector2.zero; pr.sizeDelta = new Vector2(2 * A, 2 * A);
            pattern.uvRect = new Rect(0, 0, 2 * A * .08f, 2 * A * .08f);
            Action<string, float, float, float, float, Color> worldRect = (name, x0, y0, x1, y1, tint) =>
            {
                var r = Panel(world, tint); r.name = name; r.GetComponent<Image>().raycastTarget = false;
                r.anchorMin = r.anchorMax = new Vector2(.5f, .5f); r.pivot = Vector2.zero;
                r.anchoredPosition = new Vector2(x0, y0); r.sizeDelta = new Vector2(x1 - x0, y1 - y0);
            };
            var edge = new Color(.43f, .11f, .19f, .95f); // [I] the original's edge is not in the prefab data
            worldRect("Snakes.Edge.L", -A - .5f, -A - .5f, -A, A + .5f, edge);
            worldRect("Snakes.Edge.R", A, -A - .5f, A + .5f, A + .5f, edge);
            worldRect("Snakes.Edge.B", -A, -A - .5f, A, -A, edge);
            worldRect("Snakes.Edge.T", -A, A, A, A + .5f, edge);

            // Food and pickups.
            var food = new GameObject("Snakes.Food", typeof(RectTransform), typeof(CanvasRenderer), typeof(SnakesRefFoodGraphic)).GetComponent<SnakesRefFoodGraphic>();
            food.transform.SetParent(world, false); food.raycastTarget = false;
            var foodRect = food.rectTransform; foodRect.anchorMin = foodRect.anchorMax = new Vector2(.5f, .5f); foodRect.pivot = Vector2.zero;
            foodRect.anchoredPosition = Vector2.zero; foodRect.sizeDelta = new Vector2(2 * A, 2 * A);
            food.World = game; food.Colors = SnakesFoodColors;
            int foodVersion = -1; Vector2 foodCam = new Vector2(9999, 9999); float foodHalf = 0;
            var pickupViews = new List<Image>(); var pickupData = new List<SnakesRefPickup>(); var pickupClock = new List<float>();
            for (int i = 0; i < 24; i++)
            {
                var img = new GameObject("Snakes.Pickup", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                img.transform.SetParent(world, false); img.sprite = SnakesFoodSprite(); img.raycastTarget = false; img.enabled = false;
                var r = img.rectTransform; r.anchorMin = r.anchorMax = new Vector2(.5f, .5f); r.pivot = new Vector2(.5f, .5f);
                pickupViews.Add(img); pickupData.Add(null); pickupClock.Add(-1);
            }

            // Snakes (one mesh per slot; the player is drawn last).
            var slots = new List<SnakesSlotView>();
            for (int i = 0; i < game.Snakes.Count; i++)
            {
                var v = new SnakesSlotView();
                v.Body = new GameObject("Snakes.Snake." + i, typeof(RectTransform), typeof(CanvasRenderer), typeof(SnakesRefBodyGraphic)).GetComponent<SnakesRefBodyGraphic>();
                v.Body.transform.SetParent(world, false); v.Body.raycastTarget = false;
                var r = v.Body.rectTransform; r.anchorMin = r.anchorMax = new Vector2(.5f, .5f); r.pivot = Vector2.zero; r.anchoredPosition = Vector2.zero; r.sizeDelta = Vector2.one;
                slots.Add(v);
            }
            slots[0].Body.transform.SetAsLastSibling();
            var nameLayer = new GameObject("Snakes.Names", typeof(RectTransform)).GetComponent<RectTransform>();
            nameLayer.SetParent(cardWorld, false); Place(nameLayer, 0, 0, 720, H);
            for (int i = 0; i < slots.Count; i++)
            {
                var t = ReviewText(nameLayer, "", 0, 0, 240, 30, 18, new Color(1, 1, 1, .8f), false);
                t.name = "Snakes.Name." + i; t.alignment = TextAnchor.MiddleCenter; t.raycastTarget = false;
                t.rectTransform.pivot = new Vector2(.5f, .5f);
                slots[i].Name = t;
            }
            var crown = SnakesCrown(nameLayer, "Snakes.Crown", 112 * cu, 74 * cu); crown.gameObject.SetActive(false);
            var fxLayer = new GameObject("Snakes.Fx", typeof(RectTransform)).GetComponent<RectTransform>();
            fxLayer.SetParent(page, false); Place(fxLayer, 0, 0, 720, H);

            // ---- Leader pointer (DirectionArrow + crown, black outlines) [D sizes] ----
            var pointer = new GameObject("Snakes.LeaderPointer", typeof(RectTransform)).GetComponent<RectTransform>();
            pointer.SetParent(cardWorld, false); pointer.anchorMin = pointer.anchorMax = new Vector2(0, 1); pointer.pivot = new Vector2(.5f, .5f); pointer.sizeDelta = new Vector2(100 * cu, 100 * cu);
            var arrowBox = FlappyDunkNode(pointer, "Arrow", 39.9f * cu * 1.6f, 37f * cu * 1.6f, 0, 0);
            var arrowImg = arrowBox.gameObject.AddComponent<Image>(); arrowImg.sprite = SnakesArrowSprite(); arrowImg.raycastTarget = false;
            var pointerCrown = SnakesCrown(pointer, "Snakes.LeaderPointer.Crown", 112 * cu, 74 * cu);
            pointerCrown.anchorMin = pointerCrown.anchorMax = new Vector2(.5f, .5f); pointerCrown.anchoredPosition = new Vector2(0, -90.3f * cu);
            pointer.gameObject.SetActive(false);

            // ---- Header: shell Back / Restart + the game's own score (hideScoreFromTop) ----
            float safeTop = 80;
            var figures = BoardPaperBar(page, "Snakes", leave,
                () => { if (!finished) Confirm(Loc.T("New game?"), Loc.T("Start a new game? Your best score is kept."), () => { fresh(); AnalyticsRestart(id); }); },
                PaperT("Score", "SCORE"), "100", null, null, PaperT("All time", "BEST"), record.best.ToString());
            var scoreText = figures[0]; scoreText.name = "Snakes.Score"; var bestText = figures[1]; bestText.name = "Snakes.Best";
            var modePill = Panel(page, new Color(0, 0, 0, 80 / 255f)); modePill.name = "Snakes.ModePill"; modePill.GetComponent<Image>().raycastTarget = false;
            Place(modePill, 52, 222, 232, 46);
            ReviewPlate(modePill, new Color(0, 0, 0, 80 / 255f), 23);
            var mode = ReviewText(page, SortDifficultyNames[tier] + " MODE", 52, 222, 232, 46, 20, Color.white);
            mode.name = "Snakes.Mode"; mode.alignment = TextAnchor.MiddleCenter; mode.raycastTarget = false;
            var bigScore = ReviewText(page, "0", 52, 276, 232, 110, 90, Color.white, true);
            bigScore.name = "Snakes.BigScore"; bigScore.alignment = TextAnchor.MiddleLeft; bigScore.raycastTarget = false;
            bigScore.resizeTextForBestFit = true; bigScore.resizeTextMinSize = 30; bigScore.resizeTextMaxSize = 90;

            // Leaderboard: transparent, grey rows (#B0B0B0), your row highlighted [D style; I position below Restart].
            float rowH = 45 * cu * 1.3f, boardW = 560 * cu * 1.15f, boardX = 688 - 14 - boardW, boardY = 222;
            var board = new GameObject("Snakes.Leaderboard", typeof(RectTransform)).GetComponent<RectTransform>();
            board.SetParent(page, false); Place(board, boardX, boardY, boardW, rowH * 6 + 8);
            var boardArrow = FlappyDunkNode(board, "Snakes.Leaderboard.Arrow", 37.2f * cu * 1.3f, 23f * cu * 1.3f, 0, 0);
            boardArrow.anchorMin = boardArrow.anchorMax = new Vector2(1, 1); boardArrow.anchoredPosition = new Vector2(-6, 12);
            var boardArrowImg = boardArrow.gameObject.AddComponent<Image>(); boardArrowImg.sprite = SnakesArrowSprite(); boardArrowImg.raycastTarget = false;
            boardArrow.gameObject.SetActive(false);
            var rowBg = new Image[6];
            var boardRows = new Text[6, 3];
            Color rowInk = new Color32(176, 176, 176, 255);
            for (int row = 0; row < 6; row++)
            {
                float y = 4 + row * rowH;
                var bg = Panel(board, new Color32(95, 95, 95, 200)); bg.name = "Snakes.Leaderboard.Row." + row; Place(bg, 0, y + 1, boardW, rowH - 2);
                ReviewPlate(bg, new Color32(95, 95, 95, 200), (rowH - 2) * .5f); rowBg[row] = bg.GetComponent<Image>(); rowBg[row].raycastTarget = false; rowBg[row].enabled = false;
                boardRows[row, 0] = ReviewText(board, "", 6, y, 40, rowH, Mathf.RoundToInt(36 * cu * 1.3f), rowInk, false);
                boardRows[row, 1] = ReviewText(board, "", 44, y, boardW - 120, rowH, Mathf.RoundToInt(40.35f * cu * 1.3f), rowInk, false);
                boardRows[row, 2] = ReviewText(board, "", boardW - 86, y, 80, rowH, Mathf.RoundToInt(40.35f * cu * 1.3f), rowInk, false);
                boardRows[row, 2].alignment = TextAnchor.MiddleRight;
                for (int c = 0; c < 3; c++) { boardRows[row, c].name = "Snakes.Leaderboard." + row + "." + c; boardRows[row, c].raycastTarget = false; }
            }
            string lastBoard = "";
            var toast = ReviewText(page, "", 0, 330, 720, 80, 40, Color.white); toast.name = "Snakes.Toast"; toast.alignment = TextAnchor.MiddleCenter; toast.raycastTarget = false;
            var toastOutline = toast.gameObject.AddComponent<Outline>(); toastOutline.effectColor = new Color(0, 0, 0, .8f); toastOutline.effectDistance = new Vector2(2, -2);
            var toastGroup = toast.gameObject.AddComponent<CanvasGroup>(); toastGroup.alpha = 0; float toastClock = -1;
            Action<string> showToast = text => { toast.text = text; toastClock = 0; toastGroup.alpha = 1; if (!MotionInstant) UiMotion.Pop(toast, 0, .2f); };

            // ---- Controls (SnakesGamepad / VirtualJoystick [D]) ----
            float stickX = leftHanded ? 720 - 520 * cu : 520 * cu, boostX = leftHanded ? 357.2f * cu : 720 - 357.2f * cu;
            float stickY = H - 550 * cu, boostY = H - 550 * cu;
            float stickD = 408.8f * cu;
            var stick = new GameObject("Snakes.Joystick", typeof(RectTransform), typeof(CanvasGroup)).GetComponent<RectTransform>();
            stick.SetParent(page, false); stick.anchorMin = stick.anchorMax = new Vector2(0, 1); stick.pivot = new Vector2(.5f, .5f); stick.sizeDelta = new Vector2(stickD, stickD);
            var stickGroup = stick.GetComponent<CanvasGroup>(); stickGroup.blocksRaycasts = false; stickGroup.alpha = finger ? 0 : 1;
            var stickShadow = FlappyDunkNode(stick, "Shadow", stickD + 170.8f * cu, stickD + 170.8f * cu, 0, 0).gameObject.AddComponent<Image>();
            stickShadow.sprite = FlappyDunkRingGlow(); stickShadow.color = new Color(0, 0, 0, 121 / 255f); stickShadow.raycastTarget = false;
            var stickBorder = FlappyDunkDisc(stick, "Border"); stickBorder.rectTransform.sizeDelta = new Vector2(stickD, stickD); stickBorder.color = new Color(1, 1, 1, 49 / 255f);
            var knob = FlappyDunkNode(stick, "Head", 179.5f * cu, 179.5f * cu, 0, 0);
            var knobHalo = knob.gameObject.AddComponent<Image>(); knobHalo.sprite = FlappyDunkRingGlow(); knobHalo.color = new Color(0, 0, 0, 52 / 255f); knobHalo.raycastTarget = false;
            var knobDisc = FlappyDunkDisc(knob, "Knob"); knobDisc.rectTransform.sizeDelta = new Vector2(128 * cu, 128 * cu); knobDisc.color = new Color(1, 1, 1, 179 / 255f);
            Vector2 stickHome = new Vector2(stickX, -stickY), stickAt = stickHome;
            stick.anchoredPosition = stickHome;

            float boostD = 388.9f * cu;
            var boostShadow = NutsFxImage(page, FlappyDunkSoftDisc(), new Color(0, 0, 0, 96 / 255f), boostX, boostY, 823.3f * cu, 821.7f * cu); boostShadow.name = "Snakes.BoostShadow";
            boostShadow.GetComponent<Image>().raycastTarget = false;
            var boostGlow = NutsFxImage(page, FlappyDunkSoftDisc(), new Color32(247, 190, 58, 0), boostX, boostY, boostD * 1.9f, boostD * 1.9f); boostGlow.name = "Snakes.BoostGlow"; // Indicator "Alone" #D24CF8
            boostGlow.GetComponent<Image>().raycastTarget = false;
            var boost = Panel(page, new Color(PaperAccent.r, PaperAccent.g, PaperAccent.b, .94f)); boost.name = "Snakes.Boost";
            var boostImage = boost.GetComponent<Image>(); boostImage.sprite = FlappyDunkSmoothDisc(); boostImage.raycastTarget = true;
            PlaceCentered(boost, boostX - boostD * .5f, boostY - boostD * .5f, boostD, boostD);
            float[] chevronY = { -68f, 16f, 97.7f };
            for (int k = 0; k < 3; k++)
            {
                var chevron = FlappyDunkNode(boost, "Arrow", 66.8f * cu * 2, 50 * cu, 0, chevronY[k] * cu * .8f);
                for (int side = -1; side <= 1; side += 2)
                {
                    var bar = FlappyDunkNode(chevron, "Bar", 33.7f * cu, 80 * cu, side * 16.6f * cu, 0);
                    bar.gameObject.AddComponent<Image>().raycastTarget = false; ReviewPlate(bar, new Color(1, 1, 1, .92f), 16.8f * cu);
                    bar.localRotation = Quaternion.Euler(0, 0, side * 45); // "^" [I angle]
                }
            }
            var boostLabel = ReviewText(boost, PaperT("Boost", "BOOST").ToUpperInvariant(), 0, boostD * .70f, boostD, boostD * .2f, Mathf.Max(14, Mathf.RoundToInt(boostD * .14f)), PaperOnAccent);
            boostLabel.alignment = TextAnchor.MiddleCenter; boostLabel.raycastTarget = false;
            var boostInput = UiMotion.Ensure<SnakesBoostInput>(boost.gameObject);
            bool boostHeld = false, keyBoost = false;
            boostInput.Changed = on => { boostHeld = on; };

            // ---- Logging and scores ----
            Action log = () =>
            {
                var p = game.Player;
                int alive = 0; for (int i = 1; i < game.Snakes.Count; i++) if (!game.Snakes[i].Dead) alive++;
                Debug.Log("ReferenceSnakes tier=" + tier + " score=" + Mathf.FloorToInt(p.Score) + " best=" + Mathf.Max(record.best, Mathf.FloorToInt(p.Score))
                    + " rank=" + game.PlayerRank() + " length=" + p.Count + " width=" + p.Width.ToString("0.00") + " kills=" + game.PlayerKills
                    + " eaten=" + game.FoodEaten + " boost=" + p.Boost + " invulnerable=" + (p.Invulnerable > 0) + " bots=" + alive + " food=" + game.FoodCount
                    + " head=" + p.HeadX.ToString("0.0") + "," + p.HeadY.ToString("0.0") + " control=" + (finger ? "finger" : "joystick")
                    + " dead=" + game.PlayerDead + (game.PlayerDead ? " cause=" + game.DeathCause : "") + " time=" + game.Time.ToString("0.0"));
            };
            int shownScore = -1;
            Action updateScores = () =>
            {
                int score = Mathf.FloorToInt(game.Player.Score);
                if (score == shownScore) return;
                shownScore = score;
                scoreText.text = score.ToString(); bigScore.text = score.ToString();
                bestText.text = Mathf.Max(record.best, score).ToString();
                if (!sparkled && bestAtStart > 0 && score > bestAtStart)
                {
                    sparkled = true;
                    if (!MotionInstant) NumbersSparkle(page, 285, 150, SnakesPurple);
                }
            };
            Action updateBoard = () =>
            {
                var ranking = game.Ranking();
                int me = 0; for (int i = 0; i < ranking.Count; i++) if (ranking[i].Id == 0) { me = i; break; }
                var sb = new System.Text.StringBuilder();
                for (int row = 0; row < 6; row++)
                {
                    int index = row < 5 ? row : me;
                    bool show = row < 5 ? row < ranking.Count : me >= 5;
                    string rank = "", name = "", score = "";
                    bool mine = false;
                    if (show && index < ranking.Count)
                    {
                        var s = ranking[index]; mine = s.Id == 0;
                        rank = (index + 1) + "."; name = s.Name; score = Mathf.FloorToInt(s.Score).ToString();
                    }
                    sb.Append(rank).Append(name).Append(score).Append(mine ? "*" : "").Append('|');
                    boardRows[row, 0].text = rank; boardRows[row, 1].text = name; boardRows[row, 2].text = score;
                    for (int c = 0; c < 3; c++) boardRows[row, c].color = mine ? Color.white : rowInk;
                    rowBg[row].enabled = mine;
                }
                string key = sb.ToString();
                if (key != lastBoard && lastBoard != "") log();
                lastBoard = key;
            };
            Action finishRun = () =>
            {
                if (session != _screenSession) return;
                int score = Mathf.FloorToInt(game.Player.Score);
                int rank = game.PlayerRank();
                AnalyticsLoss(id, score);
                bool newBest = SnakesRefWorld.Record(record, score, rank, game.PlayerKills);
                SaveStore.Write(saveKey, record);
                RecordBest(id + ".score", score, false); // launcher card
                Debug.Log("ReferenceSnakes gameover tier=" + tier + " score=" + score + " best=" + record.best + " rank=" + rank + " kills=" + game.PlayerKills + " cause=" + game.DeathCause + " runs=" + record.runs);
                NumbersGameOver("Snakes", tier, score, record.best, newBest && score > 0, () => { fresh(); AnalyticsNextLevel(id); }, leave);
            };
            Action gameOver = () =>
            {
                if (session != _screenSession || _root.Find("Snakes.SaveMe") != null) return;
                var previousBack = _back;
                var overlay = Panel(_root, new Color(45 / 255f, 38 / 255f, 61 / 255f, .92f)); overlay.name = "Snakes.SaveMe";
                Stretch(overlay); overlay.GetComponent<Image>().raycastTarget = true;
                var layer = new GameObject("Snakes.SaveMe.Layer", typeof(RectTransform), typeof(CanvasGroup)).GetComponent<RectTransform>();
                layer.SetParent(overlay, false); Place(layer, 0, 0, 720, ReviewHeight); layer.localScale = Vector3.one * (ScreenW / 720f);
                float shift = (ReviewHeight - 1612) * .5f;
                var title = ReviewText(layer, Loc.T("Game Over"), 36, 398 + shift, 648, 104, 77, Color.white);
                title.alignment = TextAnchor.MiddleCenter; title.resizeTextForBestFit = true; title.resizeTextMinSize = 40; title.resizeTextMaxSize = 77;
                var body = ReviewText(layer, Loc.T("Tap 'Save Me' to receive an\nextra life to keep playing"), 66, 783 + shift, 588, 122, 38, Color.white);
                body.alignment = TextAnchor.MiddleCenter; body.lineSpacing = .9f; body.resizeTextForBestFit = true; body.resizeTextMinSize = 25; body.resizeTextMaxSize = 38;
                Action close = () =>
                {
                    if (overlay != null) { overlay.gameObject.SetActive(false); Destroy(overlay.gameObject); }
                    _back = previousBack;
                };
                var noThanks = ShellLipButton(layer, "Snakes.NoThanks", "NO\nTHANKS", ShellPurpleButton, new Color32(138, 85, 144, 255), 96, 1060 + shift, 192, 119, () =>
                {
                    close(); finishRun();
                }, 40);
                var noThanksText = noThanks.GetComponentInChildren<Text>(); if (noThanksText != null) noThanksText.lineSpacing = .72f;
                // SAVE ME! is a rewarded ad in AdMob builds (greyed with none
                // loaded); elsewhere the extra life is granted directly.
                var save = ShellLipButton(layer, "Snakes.Save", "", new Color32(37, 201, 65, 255), new Color32(30, 146, 56, 255), 313, 1060 + shift, 311, 119,
                    () => WithRewardedAd(true, () =>
                    {
                        if (overlay == null) return;
                        close();
                        game.RevivePlayer();
                        finished = false; deathClock = -1; zoom = 1;
                        slots[0].Bound = game.Player; slots[0].PrevCount = 0;
                        updateScores(); updateBoard(); log();
                    }));
                MarkRewardedButton(save.gameObject);
                var saveText = ReviewText(save.transform, Loc.T("SAVE ME!"), 100, 0, 205, 114, 40, Color.white);
                saveText.alignment = TextAnchor.MiddleCenter; saveText.raycastTarget = false;
                var disc = Panel(save.transform, Color.white); disc.GetComponent<Image>().sprite = ReviewDisc(); disc.GetComponent<Image>().raycastTarget = false;
                Place(disc, 17, 15, 84, 84);
                var heart = Art.ReferenceIcon("HeartPower") != null ? Art.ReferenceIcon("HeartPower") : Art.ReferenceIcon("Heart");
                if (heart != null)
                {
                    var img = new GameObject("Heart", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                    img.transform.SetParent(disc, false); img.sprite = heart; img.preserveAspect = true; img.color = new Color32(236, 78, 60, 255); img.raycastTarget = false;
                    Place(img.rectTransform, 16, 18, 52, 50);
                }
                _back = () => { close(); finishRun(); };
                if (!MotionInstant) { UiMotion.Fade(overlay, .25f); UiMotion.Pop(title, .05f, .3f); }
            };

            // ---- Steering ----
            int steerPointer = int.MinValue;
            Vector2 steerOrigin = Vector2.zero;
            float knobReach = (stickD - 128 * cu) * .5f;
            Func<Vector2, Camera, Vector2> toPage = (screen, cam) =>
            {
                Vector2 local;
                RectTransformUtility.ScreenPointToLocalPointInRectangle(page, screen, cam, out local);
                var r = page.rect; return new Vector2(local.x - r.xMin, r.yMax - local.y); // page units, y down
            };
            Action<Vector2> steerToward = pagePoint =>
            {
                if (game.PlayerDead) return;
                Vector2 d;
                if (finger)
                {
                    var p = game.Player;
                    float hx = 360 + (p.HeadX - camX) * (H * .5f / viewHalf()), hy = centerY - (p.HeadY - camY) * (H * .5f / viewHalf());
                    d = new Vector2(pagePoint.x - hx, hy - pagePoint.y);
                    if (d.sqrMagnitude < 20 * 20) return;
                }
                else
                {
                    d = new Vector2(pagePoint.x - steerOrigin.x, steerOrigin.y - pagePoint.y);
                    float m = d.magnitude;
                    knob.anchoredPosition = m > knobReach ? d / m * knobReach : d;
                    if (m < 8) return;
                }
                game.Steer(Mathf.Atan2(d.y, d.x));
            };
            var catcher = Panel(page, new Color(0, 0, 0, 0)); catcher.name = "Snakes.Input";
            Place(catcher, 0, 0, 720, H); catcher.GetComponent<Image>().raycastTarget = true;
            catcher.SetSiblingIndex(fxLayer.GetSiblingIndex() + 1);
            var input = UiMotion.Ensure<SnakesSteerInput>(catcher.gameObject);
            input.Down = (pointerId, screen, cam) =>
            {
                if (steerPointer != int.MinValue || session != _screenSession) return;
                steerPointer = pointerId;
                var at = toPage(screen, cam);
                steerOrigin = fixedStick ? new Vector2(stickHome.x, -stickHome.y) : at;
                if (!finger) { stickAt = new Vector2(steerOrigin.x, -steerOrigin.y); stick.anchoredPosition = stickAt; }
                steerToward(at);
            };
            input.Drag = (pointerId, screen, cam) => { if (pointerId == steerPointer) steerToward(toPage(screen, cam)); };
            input.Up = pointerId =>
            {
                if (pointerId != steerPointer) return;
                steerPointer = int.MinValue; knob.anchoredPosition = Vector2.zero;
                if (!finger) { stickAt = stickHome; stick.anchoredPosition = stickHome; }
            };

            // ---- Effects ----
            Action<float, float, int, int> deathBurst = (x, y, skin, count) =>
            {
                if (MotionInstant) return;
                var ramp = SnakesSkinRamp(skin);
                for (int k = 0; k < count; k++)
                {
                    float a = k * Mathf.PI * 2 / count + UnityEngine.Random.value * .3f;
                    var p = CardKitFxSprite(fxLayer, SnakesFoodSprite(), ramp[(k * 5) % ramp.Length], x, y, 22);
                    p.name = "Snakes.Burst"; p.Life = .6f; p.Velocity = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 320; p.Limit = 320; p.LimitEnd = .9f;
                    p.AlphaIn = 0; p.AlphaHold = .35f; p.AlphaOut = 1;
                }
            };

            // ---- Simulation step with interpolation copies ----
            float acc = 0;
            Action stepOnce = () =>
            {
                for (int i = 0; i < slots.Count; i++)
                {
                    var s = game.Snakes[i]; var v = slots[i];
                    if (v.Bound != s) { v.Bound = s; v.PrevCount = 0; }
                    Array.Copy(s.X, v.PrevX, s.Count); Array.Copy(s.Y, v.PrevY, s.Count); v.PrevCount = s.Count;
                }
                int killsBefore = game.PlayerKills;
                bool wasDead = game.PlayerDead;
                var deathsBefore = game.Deaths.Count;
                game.Step();
                float ppuNow = H * .5f / viewHalf();
                for (int i = 0; i < game.Pickups.Count; i++)
                {
                    var pk = game.Pickups[i];
                    if (Mathf.Abs(pk.X - camX) * ppuNow > 420 || Mathf.Abs(pk.Y - camY) * ppuNow > H * .6f) continue;
                    if (pk.Snake == 0) Play(Sfx.Pop);
                    if (MotionInstant) continue;
                    for (int k = 0; k < pickupViews.Count; k++)
                        if (pickupClock[k] < 0) { pickupClock[k] = 0; pickupData[k] = pk; pickupViews[k].enabled = true; pickupViews[k].color = SnakesFoodColors[pk.Color % SnakesFoodColors.Length]; break; }
                }
                if (game.Deaths.Count > deathsBefore)
                    for (int i = deathsBefore; i + 2 < game.Deaths.Count; i += 3)
                    {
                        float dx = (game.Deaths[i] - camX) * ppuNow, dy = (game.Deaths[i + 1] - camY) * ppuNow;
                        if (Mathf.Abs(dx) < 420 && Mathf.Abs(dy) < H * .6f) deathBurst(360 + dx, centerY - dy, 3, 10);
                    }
                if (game.PlayerKills > killsBefore) { Play(Sfx.Win); showToast(Loc.T("Takedown!")); log(); }
                if (!wasDead && game.PlayerDead && !finished)
                {
                    finished = true; deathClock = 0;
                    AnalyticsScore(id, Mathf.FloorToInt(game.Player.Score));
                    Play(Sfx.Lose);
                    deathBurst(360 + (game.Player.HeadX - camX) * ppuNow, centerY - (game.Player.HeadY - camY) * ppuNow, 0, 16);
                    log();
                    if (manual) gameOver();
                }
            };

            // ---- View sync ----
            Action<float> sync = dt =>
            {
                var p = game.Player;
                float t = manual ? 1 : Mathf.Clamp01(acc / SnakesRefWorld.FixedStep);
                float tx = p.HeadX, ty = p.HeadY;
                if (!game.PlayerDead && slots[0].PrevCount > 0) { tx = Mathf.Lerp(slots[0].PrevX[0], p.HeadX, t); ty = Mathf.Lerp(slots[0].PrevY[0], p.HeadY, t); }
                float follow = MotionInstant || dt <= 0 ? 1 : 1 - Mathf.Exp(-dt / .08f);
                camX += (tx - camX) * follow; camY += (ty - camY) * follow;
                if (deathClock >= 0)
                {
                    deathClock += dt;
                    zoom = SnakesGameOverZoom(Mathf.Min(2, deathClock)); // GameOverZoomCurve [D]
                }
                float half = viewHalf(), ppu = H * .5f / half;
                world.anchoredPosition = new Vector2(360 - camX * ppu, -(centerY + camY * ppu));
                world.localScale = new Vector3(ppu, ppu, 1);
                float wUnits = 720 / ppu, hUnits = H / ppu;
                if (foodVersion != game.FoodVersion || Mathf.Abs(camX - foodCam.x) > 3 || Mathf.Abs(camY - foodCam.y) > 3 || Mathf.Abs(foodHalf - half) > 1)
                {
                    foodVersion = game.FoodVersion; foodCam = new Vector2(camX, camY); foodHalf = half;
                    food.ViewMin = new Vector2(camX - wUnits * .5f - 6, camY - hUnits * .5f - 6);
                    food.ViewMax = new Vector2(camX + wUnits * .5f + 6, camY + hUnits * .5f + 6);
                    food.SetVerticesDirty();
                }
                float minX = camX - wUnits * .5f - 4, maxX = camX + wUnits * .5f + 4, minY = camY - hUnits * .5f - 4, maxY = camY + hUnits * .5f + 4;
                var ranking = game.Ranking();
                var leader = ranking.Count > 0 ? ranking[0] : null;
                if (leader != null && leader.Id == 0 && ranking.Count > 1) leader = ranking[1]; // runner-up while you lead
                bool youLead = ranking.Count > 0 && ranking[0].Id == 0;
                for (int i = 0; i < slots.Count; i++)
                {
                    var s = game.Snakes[i]; var v = slots[i];
                    bool visible = false;
                    if (!s.Dead) for (int k = 0; k < s.Count && !visible; k += 3) visible = s.X[k] > minX && s.X[k] < maxX && s.Y[k] > minY && s.Y[k] < maxY;
                    v.Body.enabled = visible;
                    v.Name.enabled = visible && !(i == 0 && game.PlayerDead);
                    if (!visible) continue;
                    var b = v.Body;
                    b.Snake = s; b.PrevX = v.Bound == s ? v.PrevX : null; b.PrevY = v.PrevY; b.PrevCount = v.Bound == s ? v.PrevCount : 0; b.T = t;
                    b.Ramp = SnakesSkinRamp(SnakesSkinOf(s));
                    b.Alpha = s.Invulnerable > 0 && !MotionInstant ? (Mathf.Repeat(Time.unscaledTime * 4, 1) < .5f ? .5f : .85f) : 1;
                    b.SetVerticesDirty();
                    var head = b.HeadNow();
                    float hx = 360 + (head.x - camX) * ppu, hy = centerY - (head.y - camY) * ppu;
                    if (v.Name.text != s.Name) v.Name.text = s.Name;
                    v.Name.rectTransform.anchoredPosition = new Vector2(hx, -(hy - s.Width * ppu * .5f - 20));
                }
                if (leader != null && !leader.Dead && slots[leader.Id].Body.enabled)
                {
                    crown.gameObject.SetActive(true);
                    var n = slots[leader.Id].Name.rectTransform;
                    crown.anchoredPosition = new Vector2(n.anchoredPosition.x, n.anchoredPosition.y + 26);
                    SnakesTintCrown(crown, youLead);
                }
                else crown.gameObject.SetActive(false);
                if (leader != null && !leader.Dead && !slots[leader.Id].Body.enabled && !game.PlayerDead)
                {
                    float dx = leader.HeadX - camX, dy = leader.HeadY - camY;
                    float sx = 360 + dx * ppu, sy = centerY - dy * ppu;
                    float cx = Mathf.Clamp(sx, 50, 670), cy = Mathf.Clamp(sy, 300, H - 330);
                    pointer.gameObject.SetActive(true);
                    pointer.anchoredPosition = new Vector2(cx, -cy);
                    arrowBox.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(dy, dx) * Mathf.Rad2Deg + 90); // ArrowRotationOffset 90; the arrow points down [D]
                    SnakesTintCrown(pointerCrown, youLead);
                }
                else pointer.gameObject.SetActive(false);
                for (int k = 0; k < pickupViews.Count; k++)
                {
                    if (pickupClock[k] < 0) continue;
                    pickupClock[k] += dt / SnakesRefWorld.PickupDuration;
                    var pk = pickupData[k]; var eater = game.Snakes[Mathf.Clamp(pk.Snake, 0, game.Snakes.Count - 1)];
                    float u = Mathf.Clamp01(pickupClock[k]);
                    var r = pickupViews[k].rectTransform;
                    r.anchoredPosition = Vector2.Lerp(new Vector2(pk.X, pk.Y), new Vector2(eater.HeadX, eater.HeadY), u * u);
                    float size = SnakesRefFoodGraphic.RadiusFor(pk.Value) * 2 * (1 - .7f * u);
                    r.sizeDelta = new Vector2(size, size);
                    if (u >= 1) { pickupClock[k] = -1; pickupViews[k].enabled = false; }
                }
                var bg = boostGlow.GetComponent<Image>(); var c0 = bg.color;
                float targetGlow = game.Player.Boost ? .55f : 0; c0.a = MotionInstant ? targetGlow : Mathf.MoveTowards(c0.a, targetGlow, dt * 4); bg.color = c0;
                boost.localScale = Vector3.one * (boostHeld ? .94f : 1);
                if (toastClock >= 0)
                {
                    toastClock += dt;
                    toastGroup.alpha = toastClock < .9f ? 1 : Mathf.Clamp01(1 - (toastClock - .9f) / .3f);
                    if (toastClock > 1.2f) toastClock = -1;
                }
            };

            // Hidden named controls for tests (the original has no such buttons).
            Action<string, Action> hook = (name, action) =>
            {
                var b = ReviewButton(page, name, "", new Color(0, 0, 0, 0), action, 0, 216, 1, 1);
                foreach (var g in b.GetComponentsInChildren<Graphic>()) g.raycastTarget = false;
            };
            Action<int> run = steps =>
            {
                for (int i = 0; i < steps && session == _screenSession; i++) stepOnce();
                updateScores(); updateBoard(); sync(0); log();
            };
            hook("Snakes.Step", () => run(30));
            hook("Snakes.Left", () => { if (!game.PlayerDead) game.Steer(game.Player.Angle + Mathf.PI / 4); run(10); });
            hook("Snakes.Right", () => { if (!game.PlayerDead) game.Steer(game.Player.Angle - Mathf.PI / 4); run(10); });
            hook("Snakes.Boost", () => { game.Player.Score = Mathf.Max(game.Player.Score, 400); game.SetBoost(!game.Player.Boost); keyBoost = game.Player.Boost; run(10); });
            hook("Snakes.Crash", () =>
            {
                if (session != _screenSession || finished) return;
                if (!game.PlayerDead) game.Kill(0, -1, "test");
                finished = true; deathClock = 2.5f; // skip the zoom-out
                updateScores(); log(); gameOver();
            });

            // ---- Real-time loop (coroutine tied to the screen session) ----
            Action<float> frame = dt =>
            {
                if (session != _screenSession || page == null) return;
                bool paused = _root.Find("ConfirmationOverlay") != null || _root.Find("HelpOverlay") != null;
                if (!finished && !paused)
                {
                    float kx = (Input.GetKey(KeyCode.RightArrow) || Input.GetKey(KeyCode.D) ? 1 : 0) - (Input.GetKey(KeyCode.LeftArrow) || Input.GetKey(KeyCode.A) ? 1 : 0);
                    float ky = (Input.GetKey(KeyCode.UpArrow) || Input.GetKey(KeyCode.W) ? 1 : 0) - (Input.GetKey(KeyCode.DownArrow) || Input.GetKey(KeyCode.S) ? 1 : 0);
                    if (kx != 0 || ky != 0) game.Steer(Mathf.Atan2(ky, kx));
                    game.SetBoost(boostHeld || Input.GetKey(KeyCode.Space) || (manual && keyBoost));
                }
                if (!manual && !paused && (!finished || deathClock < 2.2f))
                {
                    acc += dt;
                    int guard = 0;
                    while (acc >= SnakesRefWorld.FixedStep && guard++ < 5) { acc -= SnakesRefWorld.FixedStep; stepOnce(); }
                    if (acc > SnakesRefWorld.FixedStep) acc = 0;
                }
                updateScores();
                boardClock -= dt; if (boardClock <= 0) { boardClock = .5f; updateBoard(); }
                logClock += dt; if (logClock >= 5) { logClock = 0; if (!finished) log(); }
                sync(paused ? 0 : dt);
                if (finished && deathClock >= 1.6f && deathClock - dt < 1.6f && !manual) gameOver();
            };
            StartCoroutine(SnakesLoop(session, page, frame));

            for (int i = 0; i < slots.Count; i++) { slots[i].Bound = game.Snakes[i]; slots[i].PrevCount = 0; }
            updateScores(); updateBoard(); sync(0);
            log();
        }

        private IEnumerator SnakesLoop(int session, RectTransform page, Action<float> frame)
        {
            while (session == _screenSession && page != null)
            {
                frame(Mathf.Min(Time.unscaledDeltaTime, .1f));
                yield return null;
            }
        }

        // GameOverZoomCurve [D]: (0, 1) (0.64, 1.23) (1.15, 1.34) (2, 1.4), read piecewise-linear.
        private static float SnakesGameOverZoom(float t)
        {
            if (t <= .6397f) return Mathf.Lerp(1, 1.2299f, t / .6397f);
            if (t <= 1.1461f) return Mathf.Lerp(1.2299f, 1.3436f, (t - .6397f) / (1.1461f - .6397f));
            return Mathf.Lerp(1.3436f, 1.4f, Mathf.Clamp01((t - 1.1461f) / (2 - 1.1461f)));
        }

        // ---------------- procedural textures (own drawing code) ----------------

        private static Texture2D _snakesPattern, _snakesAtlas;
        private static Sprite _snakesFood, _snakesArrow, _snakesCrownSprite, _flappySoftDisc;

        // Arena floor: dark squiggles (rounded strokes with a darker rim) on #161D24,
        // the original pattern's colours after the #D6D6D6 tint [D colours, own drawing].
        private static Texture2D SnakesPatternTexture()
        {
            if (_snakesPattern != null) return _snakesPattern;
            const int size = 256;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, true);
            tex.wrapMode = TextureWrapMode.Repeat; tex.filterMode = FilterMode.Trilinear; tex.anisoLevel = 2;
            Color baseC = new Color32(22, 29, 36, 255), squig = new Color32(27, 35, 50, 255), rim = new Color32(15, 21, 27, 255);
            // Squiggles: short sine strokes on a jittered grid (wrapping).
            var strokes = new List<float[]>();
            var rnd = new System.Random(136);
            for (int gy = 0; gy < 6; gy++)
                for (int gx = 0; gx < 6; gx++)
                {
                    float cx = (gx + .5f) / 6f + (float)(rnd.NextDouble() - .5) * .07f, cy = (gy + .5f) / 6f + (float)(rnd.NextDouble() - .5) * .07f;
                    float ang = (float)rnd.NextDouble() * Mathf.PI, len = .065f + (float)rnd.NextDouble() * .04f;
                    int kind = rnd.Next(3);
                    var pts = new float[18];
                    for (int i = 0; i < 9; i++)
                    {
                        float u = i / 8f * 2 - 1;
                        float wave = kind == 0 ? Mathf.Sin(u * Mathf.PI * 1.5f) * .025f : kind == 1 ? (Mathf.Abs(u * 2 % 1) - .5f) * .05f : u * u * .04f;
                        float lx = u * len, ly = wave;
                        pts[i * 2] = cx + lx * Mathf.Cos(ang) - ly * Mathf.Sin(ang); pts[i * 2 + 1] = cy + lx * Mathf.Sin(ang) + ly * Mathf.Cos(ang);
                    }
                    strokes.Add(pts);
                }
            var px = new Color32[size * size];
            float aa = 1.5f / size;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float fx = (x + .5f) / size, fy = (y + .5f) / size, d = 9;
                    for (int s = 0; s < strokes.Count; s++)
                        for (int ox = -1; ox <= 1; ox++)
                            for (int oy = -1; oy <= 1; oy++)
                            {
                                var pts = strokes[s];
                                if (Mathf.Abs(pts[8] + ox - fx) > .25f || Mathf.Abs(pts[9] + oy - fy) > .25f) continue;
                                for (int i = 0; i + 3 < pts.Length; i += 2)
                                    d = Mathf.Min(d, FlappyDunkSegDist(fx, fy, pts[i] + ox, pts[i + 1] + oy, pts[i + 2] + ox, pts[i + 3] + oy));
                            }
                    var c = baseC;
                    c = Color.Lerp(c, rim, FlappyDunkCover(d - .040f, aa));
                    c = Color.Lerp(c, squig, FlappyDunkCover(d - .029f, aa));
                    px[y * size + x] = c;
                }
            tex.SetPixels32(px); tex.Apply(true, true);
            return _snakesPattern = tex;
        }

        // Atlas 512 x 128: [0] body segment (white, soft edge shading), [1] head (egg pointing +x),
        // [2] soft shadow, [3] solid disc. Shapes after the Default_* sprites [D look, own drawing].
        private static Texture2D SnakesAtlas()
        {
            if (_snakesAtlas != null) return _snakesAtlas;
            const int cell = 128;
            var tex = new Texture2D(cell * 4, cell, TextureFormat.RGBA32, true);
            tex.wrapMode = TextureWrapMode.Clamp; tex.filterMode = FilterMode.Trilinear;
            var px = new Color32[cell * 4 * cell];
            float aa = 1.5f / cell;
            for (int y = 0; y < cell; y++)
                for (int x = 0; x < cell; x++)
                {
                    float fx = (x + .5f) / cell - .5f, fy = (y + .5f) / cell - .5f, r = Mathf.Sqrt(fx * fx + fy * fy);
                    // Body: radius 0.36 of the cell, white centre shading to #E1E1E1 at the edge.
                    float shade = Mathf.Lerp(1, .88f, Mathf.Clamp01((r - .2f) / .16f));
                    px[y * cell * 4 + x] = new Color(shade, shade, shade, FlappyDunkCover(r - .36f, aa));
                    // Head: egg, wider at the back, pointing +x (to the snake's heading).
                    float ex = fx - .02f, k = ex > 0 ? .47f : .44f;
                    float er = Mathf.Sqrt((ex / k) * (ex / k) + (fy / .38f) * (fy / .38f)) - 1;
                    float hs = Mathf.Lerp(1, .9f, Mathf.Clamp01((er + .25f) / .25f));
                    px[y * cell * 4 + cell + x] = new Color(hs, hs, hs, FlappyDunkCover(er * .4f, aa));
                    // Shadow: blurred disc.
                    px[y * cell * 4 + cell * 2 + x] = new Color(1, 1, 1, Mathf.Clamp01(1 - Mathf.Pow(r / .45f, 2)) * Mathf.Clamp01(1 - Mathf.Pow(r / .45f, 2)));
                    // Solid disc.
                    px[y * cell * 4 + cell * 3 + x] = new Color(1, 1, 1, FlappyDunkCover(r - .48f, aa));
                }
            tex.SetPixels32(px); tex.Apply(true, true);
            return _snakesAtlas = tex;
        }

        // Food pellet: bright centre fading to a black rim (AnotherFood_src look) [D look, own drawing].
        private static Sprite SnakesFoodSprite()
        {
            if (_snakesFood != null) return _snakesFood;
            return _snakesFood = FlappyDunkPaint(128, 128, (x, y, aa) =>
            {
                float r = Mathf.Sqrt((x - .5f) * (x - .5f) + (y - .5f) * (y - .5f)) / .5f;
                float v = r < .45f ? 1 : r < .9f ? Mathf.Lerp(1, .04f, Mathf.SmoothStep(0, 1, (r - .45f) / .45f)) : .04f;
                return new Color(v, v, v, FlappyDunkCover((r - .97f) * .5f, aa));
            });
        }

        // Direction arrow (DirectionArrow look: a thick rounded "V", white with a black outline).
        private static Sprite SnakesArrowSprite()
        {
            if (_snakesArrow != null) return _snakesArrow;
            return _snakesArrow = FlappyDunkPaint(170, 105, (x, y, aa) =>
            {
                float X = x * 1.62f, Y = y;
                float d = Mathf.Min(FlappyDunkSegDist(X, Y, .25f, .72f, .81f, .25f), FlappyDunkSegDist(X, Y, .81f, .25f, 1.37f, .72f)) - .14f;
                var c = FlappyDunkOver(new Color(0, 0, 0, 0), Color.black, FlappyDunkCover(d - .04f, aa));
                return FlappyDunkOver(c, Color.white, FlappyDunkCover(d + .02f, aa));
            });
        }

        // Crown (BackgroundCrown silhouette: band with three points), white fill + black outline; tinted gold/silver.
        private static Sprite SnakesCrownSprite()
        {
            if (_snakesCrownSprite != null) return _snakesCrownSprite;
            return _snakesCrownSprite = FlappyDunkPaint(128, 88, (x, y, aa) =>
            {
                float X = (x - .5f) * 1.45f, Y = y;
                // Crown polygon: base 0.08..0.45, three peaks at x -0.5/0/0.5 reaching 0.92.
                float top = .45f + .47f * Mathf.Max(0, 1 - Mathf.Min(Mathf.Abs(X + .5f), Mathf.Min(Mathf.Abs(X), Mathf.Abs(X - .5f))) / .22f);
                bool inside = Y > .08f && Y < top && Mathf.Abs(X) < .62f;
                float dEdge = Mathf.Min(Mathf.Min(Y - .08f, top - Y), .62f - Mathf.Abs(X));
                float d = inside ? -dEdge : Mathf.Max(Mathf.Max(.08f - Y, Y - top), Mathf.Abs(X) - .62f);
                var c = FlappyDunkOver(new Color(0, 0, 0, 0), Color.black, FlappyDunkCover(d - .05f, aa));
                return FlappyDunkOver(c, Color.white, FlappyDunkCover(d, aa));
            });
        }

        // Soft round glow (CircleGlow / Alone look).
        private static Sprite FlappyDunkSoftDisc()
        {
            if (_flappySoftDisc != null) return _flappySoftDisc;
            return _flappySoftDisc = FlappyDunkPaint(128, 128, (x, y, aa) =>
            {
                float r = Mathf.Sqrt((x - .5f) * (x - .5f) + (y - .5f) * (y - .5f)) / .5f;
                float a = Mathf.Clamp01(1 - r); return new Color(1, 1, 1, a * a);
            });
        }

        private static RectTransform SnakesCrown(Transform parent, string name, float w, float h)
        {
            var crown = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image)).GetComponent<RectTransform>();
            crown.SetParent(parent, false); crown.anchorMin = crown.anchorMax = new Vector2(0, 1); crown.pivot = new Vector2(.5f, .5f); crown.sizeDelta = new Vector2(w, h);
            var img = crown.GetComponent<Image>(); img.sprite = SnakesCrownSprite(); img.raycastTarget = false; img.color = new Color32(255, 233, 0, 255);
            return crown;
        }

        private static void SnakesTintCrown(RectTransform crown, bool silver)
        {
            crown.GetComponent<Image>().color = silver ? new Color32(192, 192, 192, 255) : new Color32(255, 233, 0, 255); // Silver #C0C0C0 / Gold #FFE900 [D]
        }

        // ---------------- meshes ----------------

        private static void SnakesQuad(VertexHelper vh, float x, float y, float r, Color32 c, int cell)
        {
            int i = vh.currentVertCount; float u0 = cell * .25f, u1 = u0 + .25f;
            vh.AddVert(new Vector3(x - r, y - r), c, new Vector2(u0, 0));
            vh.AddVert(new Vector3(x - r, y + r), c, new Vector2(u0, 1));
            vh.AddVert(new Vector3(x + r, y + r), c, new Vector2(u1, 1));
            vh.AddVert(new Vector3(x + r, y - r), c, new Vector2(u1, 0));
            vh.AddTriangle(i, i + 1, i + 2); vh.AddTriangle(i, i + 2, i + 3);
        }

        private static void SnakesQuadRotated(VertexHelper vh, float x, float y, float r, float angle, Color32 c, int cell)
        {
            int i = vh.currentVertCount; float u0 = cell * .25f, u1 = u0 + .25f;
            float ca = Mathf.Cos(angle) * r, sa = Mathf.Sin(angle) * r;
            // Local corners (-1,-1) (-1,1) (1,1) (1,-1) rotated by angle.
            vh.AddVert(new Vector3(x - ca + sa, y - sa - ca), c, new Vector2(u0, 0));
            vh.AddVert(new Vector3(x - ca - sa, y - sa + ca), c, new Vector2(u0, 1));
            vh.AddVert(new Vector3(x + ca - sa, y + sa + ca), c, new Vector2(u1, 1));
            vh.AddVert(new Vector3(x + ca + sa, y + sa - ca), c, new Vector2(u1, 0));
            vh.AddTriangle(i, i + 1, i + 2); vh.AddTriangle(i, i + 2, i + 3);
        }

        // One snake drawn in world units: soft shadow, black outline (0.2), gradient-tinted
        // shaded segments, egg head with eyes looking along the steering direction.
        private sealed class SnakesRefBodyGraphic : MaskableGraphic
        {
            public SnakesRefSnake Snake;
            public float[] PrevX, PrevY; public int PrevCount; public float T = 1;
            public Color[] Ramp; public float Alpha = 1;
            public override Texture mainTexture { get { return SnakesAtlas(); } }

            public float Px(int i) { var s = Snake; return PrevX != null && i < PrevCount ? Mathf.Lerp(PrevX[i], s.X[i], T) : s.X[i]; }
            public float Py(int i) { var s = Snake; return PrevY != null && i < PrevCount ? Mathf.Lerp(PrevY[i], s.Y[i], T) : s.Y[i]; }
            public Vector2 HeadNow() { return Snake == null ? Vector2.zero : new Vector2(Px(0), Py(0)); }

            protected override void OnPopulateMesh(VertexHelper vh)
            {
                vh.Clear();
                var s = Snake;
                if (s == null || s.Dead || s.Count == 0 || Ramp == null) return;
                int n = s.Count;
                float r = s.Width * .5f, q = 1f / .72f; // body cell: radius 0.36 of the quad -> quad half-size = r / 0.72
                byte a = (byte)(255 * Mathf.Clamp01(Alpha));
                Color32 shadow = new Color32(0, 0, 0, (byte)(102 * Alpha)), outline = new Color32(0, 0, 0, a), white = new Color32(255, 255, 255, a), black = new Color32(0, 0, 0, a);
                Func<int, float> radius = i => i >= n - 4 ? r * (.7f + .075f * (n - 1 - i)) : r;
                if (s.Boost)
                {
                    Color glow = Ramp[0]; glow.a = .3f * Alpha;
                    for (int i = n - 1; i >= 0; i -= 2) SnakesQuad(vh, Px(i), Py(i), radius(i) * 1.6f, glow, 2);
                }
                for (int i = n - 1; i >= 0; i--) SnakesQuad(vh, Px(i) + .25f, Py(i) - .3f, (radius(i) + .3f) * 1.25f, shadow, 2);
                for (int i = n - 1; i >= 1; i--) SnakesQuad(vh, Px(i), Py(i), (radius(i) + .2f) / .96f, outline, 3); // OutlineThickness 0.2 [D]
                float ang = s.Angle;
                SnakesQuadRotated(vh, Px(0), Py(0), (r * 1.12f + .2f) / .76f, ang, outline, 1);
                for (int i = n - 1; i >= 1; i--)
                {
                    Color c = Ramp[i % Ramp.Length]; c.a = Alpha;
                    SnakesQuad(vh, Px(i), Py(i), radius(i) * q, c, 0);
                }
                Color hc = Ramp[0]; hc.a = Alpha;
                float hx = Px(0), hy = Py(0), hr = r * 1.12f;
                SnakesQuadRotated(vh, hx, hy, hr / .76f, ang, hc, 1);
                // Eyes (Eyeball white, pupil black, EyeDistance 0.8 [D]); pupils look towards the target heading.
                float fx = Mathf.Cos(ang), fy = Mathf.Sin(ang), sx = -fy, sy = fx, look = s.TargetAngle;
                for (int side = -1; side <= 1; side += 2)
                {
                    float ex = hx + fx * hr * .28f + sx * side * hr * .42f, ey = hy + fy * hr * .28f + sy * side * hr * .42f;
                    SnakesQuad(vh, ex, ey, hr * .36f, black, 3);
                    SnakesQuad(vh, ex, ey, hr * .30f, white, 3);
                    SnakesQuad(vh, ex + Mathf.Cos(look) * hr * .12f, ey + Mathf.Sin(look) * hr * .12f, hr * .16f, black, 3);
                }
            }
        }

        // Visible food pellets (FoodColors, bright centre fading to a black rim).
        private sealed class SnakesRefFoodGraphic : MaskableGraphic
        {
            public SnakesRefWorld World; public Color[] Colors;
            public Vector2 ViewMin, ViewMax;
            public override Texture mainTexture { get { return SnakesFoodSprite().texture; } }
            public static float RadiusFor(int value) { return .4f + .14f * Mathf.Log(value / 10f + 1, 2); }

            protected override void OnPopulateMesh(VertexHelper vh)
            {
                vh.Clear();
                if (World == null || Colors == null) return;
                var list = World.Food;
                int drawn = 0;
                for (int i = 0; i < list.Count && drawn < 900; i++)
                {
                    var f = list[i];
                    if (!f.Alive || f.X < ViewMin.x || f.X > ViewMax.x || f.Y < ViewMin.y || f.Y > ViewMax.y) continue;
                    drawn++;
                    float rr = RadiusFor(f.Value);
                    Color32 c = Colors[f.Color % Colors.Length];
                    int k = vh.currentVertCount;
                    vh.AddVert(new Vector3(f.X - rr, f.Y - rr), c, new Vector2(0, 0));
                    vh.AddVert(new Vector3(f.X - rr, f.Y + rr), c, new Vector2(0, 1));
                    vh.AddVert(new Vector3(f.X + rr, f.Y + rr), c, new Vector2(1, 1));
                    vh.AddVert(new Vector3(f.X + rr, f.Y - rr), c, new Vector2(1, 0));
                    vh.AddTriangle(k, k + 1, k + 2); vh.AddTriangle(k, k + 2, k + 3);
                }
            }
        }

        // Steering pointer (joystick / finger) on the play area.
        private sealed class SnakesSteerInput : MonoBehaviour, IPointerDownHandler, IInitializePotentialDragHandler, IDragHandler, IPointerUpHandler
        {
            public Action<int, Vector2, Camera> Down, Drag;
            public Action<int> Up;
            public void OnPointerDown(PointerEventData data) { if (Down != null) Down(data.pointerId, data.position, data.pressEventCamera); }
            public void OnInitializePotentialDrag(PointerEventData data) { data.useDragThreshold = false; }
            public void OnDrag(PointerEventData data) { if (Drag != null) Drag(data.pointerId, data.position, data.pressEventCamera); }
            public void OnPointerUp(PointerEventData data) { if (Up != null) Up(data.pointerId); }
        }

        // Hold-to-boost button.
        private sealed class SnakesBoostInput : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
        {
            public Action<bool> Changed;
            private int _pointer = int.MinValue;
            public void OnPointerDown(PointerEventData data) { _pointer = data.pointerId; if (Changed != null) Changed(true); }
            public void OnPointerUp(PointerEventData data) { if (data.pointerId != _pointer) return; _pointer = int.MinValue; if (Changed != null) Changed(false); }
            private void OnDisable() { _pointer = int.MinValue; if (Changed != null) Changed(false); }
        }
    }
}
