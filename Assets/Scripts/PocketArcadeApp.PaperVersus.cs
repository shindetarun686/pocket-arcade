using System;
using UnityEngine;
using UnityEngine.UI;

namespace PocketArcade
{
    // Paper look for the two-player board games (Tic Tac Toe, 4 in a Row, Reversi, Dots and Boxes, Checkers, Chess):
    // header with a figures plate, the "You / Your turn / Bot" status card, wooden frames, chess board colours.
    // Presentation only: nothing here reads or changes a game rule, a timing or a save. Reference coordinates are 720 wide.
    public sealed partial class PocketArcadeApp
    {
        // Wood (frame of the boards in the mock-ups) and the two piece colours used by 4 in a Row, Dots and Boxes, Tic Tac Toe.
        private static readonly Color PvWood = new Color32(128, 84, 52, 255);
        private static readonly Color PvWoodDark = new Color32(86, 54, 34, 255);
        private static readonly Color PvWoodLight = new Color32(160, 110, 70, 255);
        private static readonly Color PvInk = new Color32(36, 26, 38, 255);
        private static readonly Color PvCrimson = new Color32(190, 62, 90, 255);
        private static readonly Color PvCrimsonRim = new Color32(128, 34, 58, 255);
        private static readonly Color PvGold = new Color32(232, 192, 72, 255);
        private static readonly Color PvGoldRim = new Color32(170, 128, 30, 255);
        private static readonly Color PvBlue = new Color32(70, 130, 188, 255);

        // What the status card shows. Keep one per screen; null is allowed everywhere (friend mode has no card).
        private sealed class PaperVersusStatus
        {
            public Text Center;
            public Image YouFill, YouRing, BotFill, BotRing;
        }

        // Header: Back left, optional Restart right, and the figures on a plate (label above, bold figure below,
        // tier name and "VS" in the middle). Returns {left figure, right figure}: the same Text objects the games
        // already update. Back and Restart keep their old object names and actions.
        private Text[] PaperVersusHeader(RectTransform page, string prefix, string tier, int left, int right, string leftName, string rightName, Action back, Action restart)
        {
            PaperGameIconButton(page, prefix + ".Back", "PaperBack", 8, 112, 96, 48, PaperText2, back);
            if (restart != null) PaperGameIconButton(page, prefix + ".Restart", "PaperReset", 616, 112, 96, 48, PaperText, restart);
            var plate = PaperGameStatPlate(page, 150, 112, 420, 96);
            Func<string, float, float, float, float, int, Color, bool, Text> put = (value, x, y, w, h, size, tint, bold) =>
            {
                var text = ReviewText(plate, value, x, y, w, h, size, tint, bold);
                text.alignment = TextAnchor.MiddleCenter; text.raycastTarget = false;
                text.resizeTextForBestFit = true; text.resizeTextMinSize = 12; text.resizeTextMaxSize = size;
                text.horizontalOverflow = HorizontalWrapMode.Wrap; text.verticalOverflow = VerticalWrapMode.Truncate;
                return text;
            };
            put(PaperT(PaperMeSentence(leftName), leftName), 14, 8, 130, 30, 22, PaperText2, false);
            put(PaperT(PaperMeSentence(rightName), rightName), 276, 8, 130, 30, 22, PaperText2, false);
            string tierText = string.IsNullOrEmpty(tier) ? "" : PaperT(PaperMeSentence(tier), tier.ToUpperInvariant());
            put(tierText, 150, 8, 120, 30, 22, PaperText2, false);
            put("VS", 150, 38, 120, 50, 36, PaperText3, true);
            var scores = new Text[2];
            scores[0] = put(left.ToString(), 14, 38, 130, 52, 42, PaperAccent, true);
            scores[1] = put(right.ToString(), 276, 38, 130, 52, 42, PaperText, true);
            return scores;
        }

        // Bottom card: a "You" chip on the left, the turn message in the middle, a "Bot" label on the right.
        // youMark / botMark draw a small piece swatch (parent, centre x, centre y relative to the card).
        private PaperVersusStatus PaperVersusStatusCard(RectTransform page, string prefix, Action<Transform, float, float> youMark, Action<Transform, float, float> botMark)
        {
            float y = ReviewHeight - 40 - 112;
            var card = PaperCard(page, 24, y, 672, 112, 36);
            card.name = prefix + ".Status";
            foreach (var image in card.parent.GetComponentsInChildren<Image>(false))
                if (image.name == "Paper.Shadow" || image.name == "Paper.Edge" || image.name == "Paper.Card") image.raycastTarget = false;
            card.GetComponent<Image>().raycastTarget = false;
            var status = new PaperVersusStatus();
            var ring = Panel(card, Color.clear); ring.name = "Paper.Chip.Ring"; Place(ring, 14, 14, 212, 84);
            ReviewPlate(ring, Color.clear, 26); ring.GetComponent<Image>().raycastTarget = false; status.YouRing = ring.GetComponent<Image>();
            var fill = Panel(card, Color.clear); fill.name = "Paper.Chip"; Place(fill, 17, 17, 206, 78);
            ReviewPlate(fill, Color.clear, 23); fill.GetComponent<Image>().raycastTarget = false; status.YouFill = fill.GetComponent<Image>();
            if (youMark != null) youMark(card, 56, 56);
            var you = ReviewText(card, PaperT("You", "YOU"), 92, 14, 120, 84, 30, PaperText, false);
            you.alignment = TextAnchor.MiddleLeft; you.raycastTarget = false;
            var botRing = Panel(card, Color.clear); botRing.name = "Paper.Chip.Ring.Bot"; Place(botRing, 446, 14, 212, 84);
            ReviewPlate(botRing, Color.clear, 26); botRing.GetComponent<Image>().raycastTarget = false; status.BotRing = botRing.GetComponent<Image>();
            var botFill = Panel(card, Color.clear); botFill.name = "Paper.Chip.Bot"; Place(botFill, 449, 17, 206, 78);
            ReviewPlate(botFill, Color.clear, 23); botFill.GetComponent<Image>().raycastTarget = false; status.BotFill = botFill.GetComponent<Image>();
            var bot = ReviewText(card, PaperT("Bot", "BOT"), 462, 14, 120, 84, 30, PaperText, false);
            bot.alignment = TextAnchor.MiddleRight; bot.raycastTarget = false;
            if (botMark != null) botMark(card, 616, 56);
            var center = ReviewText(card, "", 232, 14, 208, 84, 34, PaperText, true);
            center.alignment = TextAnchor.MiddleCenter; center.raycastTarget = false; center.name = prefix + ".Status.Text";
            center.resizeTextForBestFit = true; center.resizeTextMinSize = 18; center.resizeTextMaxSize = 34;
            center.horizontalOverflow = HorizontalWrapMode.Wrap; center.verticalOverflow = VerticalWrapMode.Truncate;
            status.Center = center;
            return status;
        }

        // who: 1 = your turn, 2 = bot's turn, anything else = nobody (game over). text may be empty.
        private static void PaperVersusSetTurn(PaperVersusStatus status, int who, string text)
        {
            if (status == null) return;
            if (status.Center != null) status.Center.text = text ?? "";
            Color fill = new Color(PaperPage.r, PaperPage.g, PaperPage.b, 1), edge = PaperHair2;
            if (status.YouFill != null) status.YouFill.color = who == 1 ? fill : Color.clear;
            if (status.YouRing != null) status.YouRing.color = who == 1 ? edge : Color.clear;
            if (status.BotFill != null) status.BotFill.color = who == 2 ? fill : Color.clear;
            if (status.BotRing != null) status.BotRing.color = who == 2 ? edge : Color.clear;
        }

        // Round piece swatch (4 in a Row, Reversi, Checkers, Chess): rim, face, small highlight.
        private static void PaperVersusDisc(Transform parent, float cx, float cy, float size, Color face, Color rim)
        {
            var back = Panel(parent, rim); back.name = "Paper.Swatch"; back.GetComponent<Image>().sprite = ReviewDisc(); back.GetComponent<Image>().raycastTarget = false;
            Place(back, cx - size / 2, cy - size / 2, size, size);
            var top = Panel(parent, face); top.name = "Paper.Swatch.Face"; top.GetComponent<Image>().sprite = ReviewDisc(); top.GetComponent<Image>().raycastTarget = false;
            float inset = Mathf.Max(2, size * .09f);
            Place(top, cx - size / 2 + inset, cy - size / 2 + inset, size - inset * 2, size - inset * 2);
            var glint = Panel(parent, new Color(1, 1, 1, .45f)); glint.name = "Paper.Swatch.Glint"; glint.GetComponent<Image>().sprite = ReviewDisc(); glint.GetComponent<Image>().raycastTarget = false;
            Place(glint, cx - size * .26f, cy - size * .30f, size * .26f, size * .18f);
        }

        // Rounded square swatch (Dots and Boxes).
        private static void PaperVersusSquare(Transform parent, float cx, float cy, float size, Color face, Color rim)
        {
            var back = Panel(parent, rim); back.name = "Paper.Swatch"; back.GetComponent<Image>().raycastTarget = false;
            Place(back, cx - size / 2, cy - size / 2, size, size); ReviewPlate(back, rim, size * .22f);
            var top = Panel(parent, face); top.name = "Paper.Swatch.Face"; top.GetComponent<Image>().raycastTarget = false;
            Place(top, cx - size / 2 + 5, cy - size / 2 + 5, size - 10, size - 10); ReviewPlate(top, face, size * .14f);
        }

        // Faint squared-paper texture (one 24 unit tile, tiled by the Image). Created once.
        private static Sprite _pvGrid;
        private static Sprite PaperVersusGridSprite()
        {
            if (_pvGrid != null) return _pvGrid;
            const int n = 24;
            var texture = new Texture2D(n, n, TextureFormat.RGBA32, false);
            texture.name = "Paper versus grid"; texture.wrapMode = TextureWrapMode.Repeat; texture.filterMode = FilterMode.Bilinear;
            var pixels = new Color32[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                    pixels[y * n + x] = (x == 0 || y == 0) ? new Color32(140, 182, 216, 80) : new Color32(255, 255, 255, 0);
            texture.SetPixels32(pixels); texture.Apply(false, true);
            _pvGrid = Sprite.Create(texture, new Rect(0, 0, n, n), new Vector2(.5f, .5f), 100, 0, SpriteMeshType.FullRect);
            return _pvGrid;
        }

        // Wooden frame: soft shadow, dark rim, body and a few faint grain lines. Returns the body (children go inside).
        // Everything ignores input.
        private static RectTransform PaperVersusWood(Transform parent, string name, float x, float y, float w, float h, float radius)
        {
            return PaperVersusFrame(parent, name, x, y, w, h, radius, PvWood, PvWoodLight, PvWoodDark);
        }

        // Same frame in any material (the Chess Puzzles board is blue).
        private static RectTransform PaperVersusFrame(Transform parent, string name, float x, float y, float w, float h, float radius, Color bodyColor, Color edgeColor, Color grainColor)
        {
            var shadow = Panel(parent, new Color(.14f, .1f, .15f, ReferenceDarkMode ? 0f : .20f)); shadow.name = name + ".Shadow";
            Place(shadow, x + 2, y + 12, w - 4, h); ReviewPlate(shadow, shadow.GetComponent<Image>().color, radius); shadow.GetComponent<Image>().raycastTarget = false;
            var rim = Panel(parent, PvInk); rim.name = name + ".Rim";
            Place(rim, x - 3, y - 3, w + 6, h + 6); ReviewPlate(rim, PvInk, radius + 3); rim.GetComponent<Image>().raycastTarget = false;
            var body = Panel(parent, bodyColor); body.name = name;
            Place(body, x, y, w, h); ReviewPlate(body, bodyColor, radius); body.GetComponent<Image>().raycastTarget = false;
            var edge = Panel(body, edgeColor); edge.name = "Paper.Wood.Edge";
            Place(edge, 4, 4, w - 8, h - 8); ReviewPlate(edge, edgeColor, Mathf.Max(4, radius - 4)); edge.GetComponent<Image>().raycastTarget = false;
            var inner = Panel(body, bodyColor); inner.name = "Paper.Wood.Inner";
            Place(inner, 7, 7, w - 14, h - 14); ReviewPlate(inner, bodyColor, Mathf.Max(3, radius - 7)); inner.GetComponent<Image>().raycastTarget = false;
            int lines = Mathf.Clamp(Mathf.RoundToInt(h / 22f), 4, 40);
            for (int i = 0; i < lines; i++)
            {
                float t = (i * 0.618034f) % 1f, u = (i * 0.414214f + .13f) % 1f;
                var grain = Panel(inner, new Color(grainColor.r, grainColor.g, grainColor.b, .22f)); grain.name = "Paper.Wood.Grain";
                grain.GetComponent<Image>().raycastTarget = false;
                float gw = (w - 40) * (.35f + .5f * u);
                Place(grain, 10 + (w - 40 - gw) * t, 8 + (h - 30) * ((i + .5f) / lines), gw, 2);
            }
            return body;
        }

        // Shared by Chess and Chess Puzzles: light / dark square pairs, highlight colours and the legal-move dots.
        // Chosen apart: wood squares stay light tan / mid brown; the legal-move dot is dark ink, large and opaque;
        // last move = warm gold, selected = strong orange, hint = green, check = red. Each of these differs in
        // hue AND strength from the dots and from the squares.
        private static readonly Color PvChessLight = new Color32(238, 222, 190, 255);
        private static readonly Color PvChessDark = new Color32(176, 120, 78, 255);
        private static readonly Color PvChessDot = new Color32(48, 34, 40, 200);          // legal move dot (dark ink)
        private static readonly Color PvChessCapture = new Color32(168, 40, 60, 235);     // capture / blocked ring colour
        private static readonly Color PvChessLast = new Color32(232, 196, 60, 175);       // last move: yellow
        private static readonly Color PvChessLastOpp = new Color32(80, 150, 205, 150);    // opponent's last move: blue
        private static readonly Color PvChessSelect = new Color32(238, 112, 40, 235);     // selected: strong orange
        private static readonly Color PvChessHint = new Color32(70, 170, 110, 230);       // hint: green

        // ---- bold tool button (Undo, Hint) -----------------------------------------------------------------

        // Same members the games already call on the old power button (SetActive, BadgeText), so call sites stay as they are.
        private sealed class PaperVersusTool
        {
            public Button Button;
            public Text BadgeText;
            public RectTransform Badge;

            public void SetActive(bool active)
            {
                if (Button == null) return;
                Button.interactable = active;
                var group = Button.GetComponent<CanvasGroup>();
                if (group != null) group.alpha = active ? 1f : .45f;
            }
        }

        // Paper tool face with a heavy line icon, caption below and an optional count / Free / video badge, and the real
        // Button (transparent) on the same rect. The Button object holds every picture, so destroying it removes the whole tool.
        private PaperVersusTool PaperVersusToolButton(Transform parent, string name, string icon, string caption, float cx, float cy, float size,
            Action action, ShellBadge badge, int count)
        {
            var tool = new PaperVersusTool();
            var button = ReviewButton(parent, name, "", Color.clear, action, cx - size / 2, cy - size / 2, size, size);
            var label = button.GetComponentInChildren<Text>();
            if (label != null) UnityEngine.Object.Destroy(label.gameObject);
            button.gameObject.AddComponent<CanvasGroup>();
            tool.Button = button;
            var face = PaperGameToolFace(button.transform, 0, 0, size);
            if (Art.ReferenceIcon(icon) != null)
            {
                float iconSize = size * .5f;
                PaperIcon(face, icon, (size - 6 - iconSize) / 2, (size - 6 - iconSize) / 2, iconSize, PaperGameToolInk);
            }
            if (!string.IsNullOrEmpty(caption)) PaperGameToolCaption(button.transform, Loc.T(caption), 0, size + 10, size);
            if (badge == ShellBadge.Count || badge == ShellBadge.Video)
            {
                var dot = PaperDisc(button.transform, size - 28, -12, 42, PaperAccent);
                dot.name = name + ".Badge"; tool.Badge = dot;
                if (badge == ShellBadge.Count)
                {
                    var number = ReviewText(dot, count.ToString(), 0, 0, 42, 42, 26, PaperOnAccent, true);
                    number.alignment = TextAnchor.MiddleCenter; number.raycastTarget = false; tool.BadgeText = number;
                }
                else PaperIcon(dot, "PaperPlay", 9, 9, 24, PaperOnAccent);
            }
            else if (badge == ShellBadge.Free)
            {
                var pill = Panel(button.transform, PaperAccent); pill.name = name + ".Free";
                Place(pill, size / 2 - 40, -14, 80, 30); ReviewPlate(pill, PaperAccent, 15); pill.GetComponent<Image>().raycastTarget = false;
                var word = ReviewText(pill, Loc.T("Free"), 0, 0, 80, 30, 20, PaperOnAccent, true);
                word.alignment = TextAnchor.MiddleCenter; word.raycastTarget = false; tool.Badge = pill; tool.BadgeText = word;
            }
            return tool;
        }

        // ---- seat strips above and below the board (Chess, Checkers) ----------------------------------------

        private sealed class PaperVersusSeats
        {
            public GameObject YouPill, BotPill;
            public Text YouText, BotText;
        }

        // Bot strip above the board, You strip below it: piece swatch, name and (while it is that side's turn) a burgundy pill.
        private PaperVersusSeats PaperVersusSeatStrips(RectTransform page, string prefix, float botY, float youY,
            Action<Transform, float, float> botMark, Action<Transform, float, float> youMark)
        {
            var seats = new PaperVersusSeats();
            for (int side = 0; side < 2; side++)
            {
                bool bot = side == 0;
                var row = new GameObject(prefix + (bot ? ".Seat.Bot" : ".Seat.You"), typeof(RectTransform)).GetComponent<RectTransform>();
                row.SetParent(page, false); Place(row, 0, bot ? botY : youY, 720, 64);
                var mark = bot ? botMark : youMark;
                if (mark != null) mark(row, 52, 32);
                var who = ReviewText(row, bot ? PaperT("Bot", "BOT") : PaperT("You", "YOU"), 92, 0, 250, 64, 32, PaperText, false);
                who.alignment = TextAnchor.MiddleLeft; who.raycastTarget = false;
                var pill = Panel(row, PaperAccent); pill.name = prefix + ".Seat.Pill";
                Place(pill, 440, 4, 256, 56); ReviewPlate(pill, PaperAccent, 28); pill.GetComponent<Image>().raycastTarget = false;
                var text = ReviewText(pill, "", 8, 0, 240, 56, 28, PaperOnAccent, false);
                text.alignment = TextAnchor.MiddleCenter; text.raycastTarget = false;
                text.resizeTextForBestFit = true; text.resizeTextMinSize = 16; text.resizeTextMaxSize = 28;
                pill.gameObject.SetActive(false);
                if (bot) { seats.BotPill = pill.gameObject; seats.BotText = text; } else { seats.YouPill = pill.gameObject; seats.YouText = text; }
            }
            return seats;
        }

        // who: 1 = your turn, 2 = bot's turn, anything else = nobody.
        private static void PaperVersusSetSeat(PaperVersusSeats seats, int who, string text)
        {
            if (seats == null) return;
            if (seats.YouPill != null) seats.YouPill.SetActive(who == 1);
            if (seats.BotPill != null) seats.BotPill.SetActive(who == 2);
            if (who == 1 && seats.YouText != null) seats.YouText.text = text ?? "";
            if (who == 2 && seats.BotText != null) seats.BotText.text = text ?? "";
        }
    }
}
