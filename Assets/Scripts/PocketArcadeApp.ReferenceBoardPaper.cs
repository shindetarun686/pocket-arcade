using System;
using UnityEngine;
using UnityEngine.UI;

namespace PocketArcade
{
    // Paper look shared by the board / dice / arena games (Backgammon, Ludo, Mancala, Dominoes, Sea Battle,
    // Yatzy, Snakes): paper page, header with a stat plate, wooden frames and bold tool buttons. Presentation
    // only: nothing here knows about game rules, and every decoration it draws ignores input.
    public sealed partial class PocketArcadeApp
    {
        private static Sprite[] _boardPaperPlates = new Sprite[3];

        // Plain paper page under everything (replaces the old coloured page paint). The returned Image is a hidden
        // sink for the old per-turn page blends (VersusBlend), so those calls keep working without recolouring the page.
        private Image BoardPaperBackdrop(RectTransform page, string name)
        {
            var old = page.Find("Grape.Backdrop");
            if (old != null) { old.gameObject.SetActive(false); Destroy(old.gameObject); }
            _grapeDarkPage = false;
            var paint = Panel(page, PaperPage); paint.name = name;
            Place(paint, 0, 0, 720, ReviewHeight);
            paint.GetComponent<Image>().raycastTarget = false;
            var sink = new GameObject(name + ".Sink", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            sink.transform.SetParent(page, false); sink.enabled = false; sink.raycastTarget = false;
            return sink;
        }

        // Header: back arrow (left), stat plate with the figures (centre), restart (right). Returns the figure texts:
        // [0] left, [1] right, [2] middle (null when midLabel is null). restart may be null (no button drawn).
        private Text[] BoardPaperBar(RectTransform page, string prefix, Action back, Action restart,
            string leftLabel, string leftValue, string midLabel, string midValue, string rightLabel, string rightValue, float top = 104)
        {
            PaperGameIconButton(page, prefix + ".Back", "PaperBack", 14, top + 2, 84, 40, PaperText, back);
            if (restart != null) PaperGameIconButton(page, prefix + ".Restart", "PaperReset", 622, top + 2, 84, 40, PaperText, restart);
            bool three = midLabel != null;
            float col = three ? 138 : 150, w = col * (three ? 3 : 2) + 24, x = (720 - w) / 2;
            var plate = PaperGameStatPlate(page, x, top, w, 88);
            var result = new Text[3];
            Func<string, string, float, bool, Text> figure = (label, value, cx, quiet) =>
            {
                var caption = ReviewText(plate, PaperMeSentence(label), cx - col / 2, 6, col, 28, 22, PaperText2, false);
                caption.alignment = TextAnchor.MiddleCenter; caption.raycastTarget = false;
                caption.resizeTextForBestFit = true; caption.resizeTextMinSize = 12; caption.resizeTextMaxSize = 22;
                var number = ReviewText(plate, value, cx - col / 2, 32, col, 54, 46, quiet ? PaperText2 : PaperText, true);
                number.alignment = TextAnchor.MiddleCenter; number.raycastTarget = false;
                number.resizeTextForBestFit = true; number.resizeTextMinSize = 20; number.resizeTextMaxSize = 46;
                return number;
            };
            float first = 12 + col / 2;
            result[0] = figure(leftLabel, leftValue, first, false);
            if (three) result[2] = figure(midLabel, midValue, first + col, true);
            result[1] = figure(rightLabel, rightValue, first + col * (three ? 2 : 1), false);
            return result;
        }

        // Rounded plate with a baked material (128 px, sliced). kind 0 = dark walnut, 1 = warm light wood, 2 = rich red wood.
        private static Sprite BoardPaperPlateSprite(int kind)
        {
            if (_boardPaperPlates[kind] != null) return _boardPaperPlates[kind];
            const int size = 128, radius = 40;
            Color32 dark = kind == 0 ? new Color32(88, 56, 40, 255) : kind == 1 ? new Color32(160, 100, 62, 255) : new Color32(112, 52, 56, 255);
            Color32 lightC = kind == 0 ? new Color32(140, 92, 62, 255) : kind == 1 ? new Color32(204, 142, 94, 255) : new Color32(160, 82, 84, 255);
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.wrapMode = TextureWrapMode.Clamp; texture.filterMode = FilterMode.Bilinear;
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float px = x + .5f, py = y + .5f;
                float cx = Mathf.Clamp(px, radius, size - radius), cy = Mathf.Clamp(py, radius, size - radius);
                float d = Vector2.Distance(new Vector2(px, py), new Vector2(cx, cy));
                float inside = d > 0 ? radius - d : Mathf.Min(Mathf.Min(px, size - px), Mathf.Min(py, size - py));
                float alpha = Mathf.Clamp01(inside + .5f);
                float glow = Mathf.Clamp01(1 - Vector2.Distance(new Vector2(px / size, py / size), new Vector2(.5f, .35f)) * 1.3f);
                float noise = (((x * 73856093) ^ (y * 19349663)) & 255) / 255f - .5f;
                Color c = Color.Lerp((Color)dark, (Color)lightC, glow);
                float grain = Mathf.Sin(py * .62f + Mathf.Sin(px * .11f) * 2.4f);
                if (grain > .82f) c *= .86f;
                c = new Color(c.r + noise * .02f, c.g + noise * .02f, c.b + noise * .02f, 1);
                if (inside < 3f) c = Color.Lerp(c, Color.white, .22f);
                else if (inside < 9) c = Color.Lerp(c * .66f, c, (inside - 3f) / 6f);
                c.a = alpha;
                pixels[y * size + x] = c;
            }
            texture.SetPixels32(pixels); texture.Apply(false, true);
            var sprite = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(.5f, .5f), 100, 0, SpriteMeshType.FullRect, new Vector4(radius, radius, radius, radius));
            _boardPaperPlates[kind] = sprite;
            return sprite;
        }

        // Wooden (or other material) rounded plate with a soft shadow under it. Decoration only.
        private static Image BoardPaperWood(Transform parent, string name, float x, float y, float w, float h, float radius, int kind, bool shadow = true)
        {
            if (shadow)
            {
                var drop = Panel(parent, new Color(.14f, .1f, .15f, ReferenceDarkMode ? 0f : .22f)); drop.name = name + ".Shadow";
                Place(drop, x + 2, y + 10, w, h); ReviewPlate(drop, drop.GetComponent<Image>().color, radius); drop.GetComponent<Image>().raycastTarget = false;
            }
            var plate = Panel(parent, Color.white); plate.name = name;
            Place(plate, x, y, w, h);
            var image = plate.GetComponent<Image>();
            image.sprite = BoardPaperPlateSprite(kind); image.type = Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = 40f / Mathf.Max(8, radius); image.raycastTarget = false;
            return image;
        }

        // Bold tool button (Undo ...): paper face with accent ring and line icon, caption under it, the real transparent
        // Button on top with the same rect. The holder carries a CanvasGroup so DiceKitEnable dims face, icon and caption.
        private Button BoardPaperTool(Transform parent, string name, string icon, string caption, float cx, float cy, float size, Action action)
        {
            var holder = new GameObject(name + ".Holder", typeof(RectTransform), typeof(CanvasGroup)).GetComponent<RectTransform>();
            holder.SetParent(parent, false); PlaceCentered(holder, cx - size / 2, cy - size / 2, size, size + 44);
            PaperGameToolFace(holder, 0, 0, size);
            var glyph = Glyph(holder, icon, PaperGameToolInk, size * .27f, size * .27f, size * .46f, size * .46f);
            glyph.Weight = size * .055f; glyph.raycastTarget = false;
            if (!string.IsNullOrEmpty(caption)) PaperGameToolCaption(holder, caption, 0, size + 10, size);
            var button = ReviewButton(holder, name, "", Color.clear, () => { if (action != null) action(); }, 0, 0, size, size);
            var label = button.GetComponentInChildren<Text>();
            if (label != null) UnityEngine.Object.Destroy(label.gameObject);
            button.transition = Selectable.Transition.None;
            return button;
        }

        // Makes a DiceKitPill look like the paper primary button: flat burgundy, no pressed under-plate, slab caption.
        private static void BoardPaperPrimary(Button pill, string english = null, string oldKey = null)
        {
            if (pill == null) return;
            var under = pill.transform.parent != null ? pill.transform.parent.Find("Under") : null;
            if (under != null) { under.gameObject.SetActive(false); Destroy(under.gameObject); }
            pill.image.color = PaperAccent;
            var text = pill.transform.Find("Label");
            if (text != null) { var t = text.GetComponent<Text>(); if (t != null) { t.color = PaperOnAccent; if (english != null) t.text = PaperT(english, oldKey); } }
        }

        // Outlined paper button look (Play, secondary actions): paper fill with a hairline ring and ink caption.
        private static void BoardPaperOutline(Button pill)
        {
            if (pill == null) return;
            var holder = pill.transform.parent;
            var under = holder != null ? holder.Find("Under") : null;
            if (under != null) { under.gameObject.SetActive(false); Destroy(under.gameObject); }
            var rect = pill.GetComponent<RectTransform>();
            if (holder != null)
            {
                var ring = Panel(holder, PaperHair2); ring.name = "Paper.Ring";
                Place(ring, -2, -2, rect.sizeDelta.x + 4, rect.sizeDelta.y + 4); ReviewPlate(ring, PaperHair2, rect.sizeDelta.y / 2 + 2);
                ring.GetComponent<Image>().raycastTarget = false; ring.SetAsFirstSibling();
            }
            pill.image.color = PaperSurface;
            var text = pill.transform.Find("Label");
            if (text != null) { var t = text.GetComponent<Text>(); if (t != null) t.color = PaperText; }
        }

        // Friend-mode HUD decoration: a disc of each side's real piece colour behind the two rotated score numbers that
        // VersusFriendHud draws (inserted under the number texts, never intercepts input). Own files only.
        private void BoardPaperFriendSwatches(RectTransform page, string prefix, int scorePosition, Color a, Color b)
        {
            var holder = page != null ? page.Find(prefix + ".FriendScore") as RectTransform : null;
            var scores = new Text[2];
            if (holder == null) return;
            scores[0] = holder.Find(prefix + ".FriendScore.Red") != null ? holder.Find(prefix + ".FriendScore.Red").GetComponent<Text>() : null;
            scores[1] = holder.Find(prefix + ".FriendScore.Blue") != null ? holder.Find(prefix + ".FriendScore.Blue").GetComponent<Text>() : null;
            float u = VersusUnit;
            float sy = scorePosition == 0 ? 50 * u : scorePosition == 1 ? ReviewHeight / 2 : ReviewHeight - 50 * u;
            Color[] cols = { a, b };
            for (int i = 0; i < 2; i++)
            {
                float y = sy + (i == 0 ? 15 : -15) * u;
                var ring = DiceKitDisc(holder, prefix + ".Swatch.Ring." + i, Color.white, 11.5f * u, y, 22 * u);
                var disc = DiceKitDisc(holder, prefix + ".Swatch." + i, cols[i], 11.5f * u, y, 19 * u);
                ring.transform.SetSiblingIndex(2 + i * 2); disc.transform.SetSiblingIndex(3 + i * 2);
                if (scores[i] != null)
                {
                    float lum = cols[i].r * .3f + cols[i].g * .59f + cols[i].b * .11f;
                    scores[i].color = lum > .55f ? new Color32(38, 28, 40, 255) : Color.white;
                }
            }
        }
    }
}
